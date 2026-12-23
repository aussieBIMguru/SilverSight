using System.Numerics;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

/// <summary>A gun lying on the floor: shot out of a guard's hand, or let go as he fell.</summary>
/// <param name="GunId">Which gun.</param>
/// <param name="Position">Where it lies.</param>
/// <param name="Yaw">Which way it points.</param>
/// <param name="Owner">The guard who dropped it.</param>
/// <param name="There">False once someone has picked it up.</param>
public readonly record struct LooseGun(string GunId, Vector3 Position, float Yaw, int Owner, bool There);

public sealed partial class Guards
{
    /// <summary>How much of a shot's line must point along his facing for it to count as from behind, or (negated) from the front.</summary>
    private const float BehindCosine = 0.35f;

    /// <summary>How near a wall must be behind him for him to slide down it, in metres.</summary>
    private const float WallBehindMetres = 0.75f;

    /// <summary>Height on the torso, from its joint, below which a hit counts as the stomach.</summary>
    private const float StomachBelow = 0.2f;

    private readonly PoseClip[] _falls = new PoseClip[8];
    private LooseGun[] _looseGuns = [];
    private int _looseCount;
    private int _lastFall = -1;

    /// <summary>Guns on the floor, including ones already picked up (see <see cref="LooseGun.There"/>).</summary>
    public ReadOnlySpan<LooseGun> LooseGuns => _looseGuns.AsSpan(0, _looseCount);

    /// <summary>
    /// A shot has struck a figure. If it is a guard: he falls the right way for where and from where he was
    /// hit, or reacts to it, and is knocked away from the shot.
    /// </summary>
    /// <param name="figure">The figure struck.</param>
    /// <param name="hit">What the shot did.</param>
    /// <param name="part">The part struck.</param>
    /// <param name="localPoint">Where on the part, in its own space.</param>
    /// <param name="shotDirection">The way the shot was travelling.</param>
    /// <param name="shotFrom">Where it was fired from.</param>
    /// <param name="roundDamage">
    /// What the round does to a torso, before the zone it struck is counted. A heavy round is one that is
    /// heavy wherever it lands; a pistol shot to the head is deadly but not heavy.
    /// </param>
    /// <param name="events">Where to report what happens.</param>
    /// <param name="byGuard">
    /// True when another guard fired it by accident. He reacts and can die of it like any hit, but nobody
    /// takes it for the enemy's work: no hunt for the shooter, and a word for him instead.
    /// </param>
    public void OnShot(
        int figure, in FigureHit hit, BodyPart part, Vector3 localPoint, Vector3 shotDirection, Vector3 shotFrom,
        float roundDamage, List<SimEvent> events, bool byGuard = false)
    {
        int index = GuardOf(figure);
        if (index < 0)
        {
            return;
        }

        GuardState guard = _guards[index];
        FigureState body = _figures.States[figure];
        Vector2 push = new(shotDirection.X, shotDirection.Z);
        push = push.LengthSquared() > 1e-6f ? Vector2.Normalize(push) : Vector2.Zero;
        Vector2 forward = new(-MathF.Sin(body.Yaw), -MathF.Cos(body.Yaw));
        float along = Vector2.Dot(push, forward);
        bool big = roundDamage >= Tuning.BigHitDamage;

        if (hit.WentDown)
        {
            _figures.Play(figure, ChooseFall(body, hit.Zone, part, localPoint, along, big), 0.08f);
            guard.Knock += push * (big ? Tuning.BigKnockMetres : Tuning.KnockMetres);
            DropGun(index, push, nearby: true, events);
            if (!byGuard)
            {
                WitnessFall(index, shotFrom, _level.FindRoom(shotFrom, body.Room));
            }

            return;
        }

        if (body.IsDown)
        {
            return;
        }

        if (byGuard)
        {
            Say(index, Pick(GuardLines.WatchIt), shout: true);
        }
        else
        {
            NoteHurt(index, shotFrom);
        }
        ReactionKind kind = hit.Zone == HitZone.Hat ? ReactionKind.HatOff
            : big ? ReactionKind.BigHit
            : part switch
            {
                BodyPart.UpperArmRight or BodyPart.LowerArmRight or BodyPart.HandRight => ReactionKind.GunArm,
                BodyPart.UpperArmLeft or BodyPart.LowerArmLeft or BodyPart.HandLeft => ReactionKind.OffArm,
                BodyPart.UpperLegLeft or BodyPart.LowerLegLeft or BodyPart.FootLeft => ReactionKind.Leg,
                BodyPart.UpperLegRight or BodyPart.LowerLegRight or BodyPart.FootRight => ReactionKind.Leg,
                _ when along > BehindCosine => ReactionKind.Behind,
                BodyPart.Pelvis => ReactionKind.Stomach,
                BodyPart.Torso when localPoint.Y < StomachBelow => ReactionKind.Stomach,
                _ => ReactionKind.Chest,
            };

        // A leg hit puts down the knee of the leg that was hit; everything else alternates.
        bool leftLeg = part is BodyPart.UpperLegLeft or BodyPart.LowerLegLeft or BodyPart.FootLeft;
        if (!StartReaction(index, kind, kind == ReactionKind.Leg ? (leftLeg ? 1 : 0) : -1, events))
        {
            return;
        }

        guard.Knock += push * (big ? Tuning.BigKnockMetres : Tuning.KnockMetres);
        if (kind == ReactionKind.Leg)
        {
            guard.KneeLeft = Tuning.KneeSeconds;
            guard.Limping = true;
            guard.Stance = leftLeg ? ReactionClips.KneeLeft : ReactionClips.KneeRight;
        }
        else if (kind == ReactionKind.GunArm && guard.Armed && _random.NextFloat() < Tuning.DropGunChance)
        {
            DropGun(index, push, nearby: false, events);
        }
    }

    /// <summary>
    /// A blow has landed on a figure. Someone unaware, or with his hands up, is knocked out: down for good,
    /// alive. A guard who has noticed the striker is only hurt and staggered (D-81). Returns true if it
    /// knocked him out.
    /// </summary>
    /// <param name="figure">The figure struck.</param>
    /// <param name="from">Where the striker stands.</param>
    /// <param name="seconds">Sim time.</param>
    /// <param name="events">Where to report what happens.</param>
    public bool OnStruck(int figure, Vector3 from, double seconds, List<SimEvent> events)
    {
        int index = GuardOf(figure);
        if (index < 0)
        {
            return _figures.KnockOut(figure, seconds, events);
        }

        GuardState guard = _guards[index];
        FigureState body = _figures.States[figure];
        if (body.IsDown)
        {
            return false;
        }

        Vector2 push = new(body.Position.X - from.X, body.Position.Z - from.Z);
        push = push.LengthSquared() > 1e-6f ? Vector2.Normalize(push) : Vector2.Zero;
        Vector2 forward = new(-MathF.Sin(body.Yaw), -MathF.Cos(body.Yaw));

        if (!guard.HasSpotted || guard.Mind == GuardMind.HandsUp)
        {
            _figures.KnockOut(figure, seconds, events);

            // Struck from behind he pitches forward; from the front or side his legs just go.
            PoseClip fall = Vector2.Dot(push, forward) > BehindCosine && ClearAhead(body, forward) >= ReactionClips.RoomInFront(ReactionClips.KnockedOutFront)
                ? ReactionClips.KnockedOutFront
                : ReactionClips.KnockedOutSide;
            _figures.Play(figure, fall, 0.08f);
            guard.Knock += push * Tuning.KnockMetres;
            DropGun(index, push, nearby: true, events);
            return true;
        }

        NoteHurt(index, from);
        if (_figures.Hurt(figure, Tuning.StrikeDamage, seconds, events))
        {
            _figures.Play(figure, ReactionClips.DeathCrumple, 0.08f);
            DropGun(index, push, nearby: true, events);
        }
        else if (StartReaction(index, ReactionKind.Struck, -1, events))
        {
            guard.Knock += push * Tuning.KnockMetres * 2f;
        }

        return false;
    }

    /// <summary>
    /// An explosion has caught a figure. A guard it kills is thrown off his feet, where there is room; one it
    /// doesn't is knocked about as by a heavy round, and knows something is very wrong.
    /// </summary>
    /// <param name="figure">The figure caught.</param>
    /// <param name="from">Where the blast was.</param>
    /// <param name="died">Whether it killed him.</param>
    /// <param name="events">Where to report what happens.</param>
    public void OnBlast(int figure, Vector3 from, bool died, List<SimEvent> events)
    {
        int index = GuardOf(figure);
        if (index < 0)
        {
            return;
        }

        GuardState guard = _guards[index];
        FigureState body = _figures.States[figure];
        Vector2 push = new(body.Position.X - from.X, body.Position.Z - from.Z);
        push = push.LengthSquared() > 1e-6f ? Vector2.Normalize(push) : new Vector2(MathF.Sin(body.Yaw), MathF.Cos(body.Yaw));
        Vector2 forward = new(-MathF.Sin(body.Yaw), -MathF.Cos(body.Yaw));
        guard.Knock += push * Tuning.BigKnockMetres;
        if (died)
        {
            _figures.Play(figure, ChooseFall(body, HitZone.Torso, BodyPart.Torso, new Vector3(0f, 0.3f, 0f), Vector2.Dot(push, forward), big: true), 0.08f);
            DropGun(index, push, nearby: false, events);
            return;
        }

        NoteHurt(index, from);
        StartReaction(index, ReactionKind.BigHit, -1, events);
    }

    /// <summary>
    /// Takes the nearest gun on the floor within the player's reach. Returns false if there is none.
    /// </summary>
    public bool TakeGunNear(Vector3 feet, out string gunId)
    {
        gunId = string.Empty;
        int nearest = -1;
        float best = Tuning.PlayerPickUpMetres * Tuning.PlayerPickUpMetres;
        for (int i = 0; i < _looseCount; i++)
        {
            Vector3 to = _looseGuns[i].Position - feet;
            float distance = to.X * to.X + to.Z * to.Z;
            if (_looseGuns[i].There && MathF.Abs(to.Y) < 1f && distance < best)
            {
                best = distance;
                nearest = i;
            }
        }

        if (nearest < 0)
        {
            return false;
        }

        gunId = _looseGuns[nearest].GunId;
        _looseGuns[nearest] = _looseGuns[nearest] with { There = false };

        // Its owner has no gun on the floor any more. Left pointing at the slot, he would go on deciding
        // about a gun that isn't there, or go to fetch the next man's when the slot is used again.
        int owner = _looseGuns[nearest].Owner;
        if (owner >= 0 && owner < _guards.Length && _guards[owner].DroppedGun == nearest)
        {
            _guards[owner].DroppedGun = -1;
        }

        return true;
    }

    /// <summary>Holds a guard in one moment of a clip and stops him doing anything else: for pictures of clips.</summary>
    /// <param name="guard">Which guard.</param>
    /// <param name="clip">The clip.</param>
    /// <param name="share">How far through it, 0..1.</param>
    public void HoldForPicture(int guard, PoseClip clip, float share)
    {
        GuardState state = _guards[guard];
        state.Posed = true;
        _figures.Play(state.Figure, clip, 0f);
        _figures.SetClipRate(state.Figure, 0f);
        _figures.States[state.Figure].ClipTime = Math.Clamp(share, 0f, 1f) * clip.Length;
    }

    /// <summary>
    /// Counts down the reaction he is playing and the time he spends on one knee. Returns true while he is
    /// reacting: he does nothing else until it is over.
    /// </summary>
    private bool StepReaction(int index, float stepSeconds)
    {
        GuardState guard = _guards[index];
        if (guard.KneeLeft > 0f)
        {
            guard.KneeLeft -= stepSeconds;
            if (guard.KneeLeft <= 0f)
            {
                guard.Stance = null;
            }
        }

        if (guard.ReactionLeft <= 0f)
        {
            return false;
        }

        guard.ReactionLeft -= stepSeconds;
        if (guard.ReactionLeft <= 0f)
        {
            guard.ReactionWeight = 0;
            _figures.Play(guard.Figure, guard.Stance ?? Idle, 0.3f);
        }

        return true;
    }

    /// <summary>
    /// Starts a reaction unless one at least as heavy is still playing or began too recently: automatic fire
    /// must not freeze him for ever, and a bigger hit always interrupts a smaller one.
    /// </summary>
    /// <param name="index">Which guard.</param>
    /// <param name="kind">Which reaction.</param>
    /// <param name="version">Which version, or −1 to take a different one from last time.</param>
    /// <param name="events">Where to report it.</param>
    private bool StartReaction(int index, ReactionKind kind, int version, List<SimEvent> events)
    {
        GuardState guard = _guards[index];
        int weight = kind switch
        {
            ReactionKind.BigHit => 3,
            ReactionKind.Stomach or ReactionKind.Leg => 2,
            _ => 1,
        };

        bool interrupts = guard.ReactionLeft > 0f && weight > guard.ReactionWeight;
        if (!interrupts && guard.SinceReaction < Tuning.ReactionLockSeconds)
        {
            return false;
        }

        IReadOnlyList<PoseClip> versions = ReactionClips.Versions(kind);
        if (version < 0)
        {
            version = _random.NextFloat() < 0.5f ? 0 : 1;
            if ((int)kind * 2 + version == guard.LastReaction)
            {
                version = 1 - version;
            }
        }

        // A guard hit in the middle of a burst stops firing.
        StopFiring(guard);
        guard.LastReaction = (int)kind * 2 + version;
        guard.ReactionLeft = versions[version].Length;
        guard.ReactionWeight = weight;
        guard.SinceReaction = 0f;
        _figures.Play(guard.Figure, versions[version], 0.07f);
        events.Add(new SimEvent(SimEventKind.FigureFlinched, guard.Figure, _figures.States[guard.Figure].Position, Detail: (int)kind));
        return true;
    }

    /// <summary>
    /// Picks a fall by where he was hit and from which side, leaving out any that would put him through a
    /// wall, and never the one the last man did.
    /// </summary>
    private PoseClip ChooseFall(FigureState body, HitZone zone, BodyPart part, Vector3 localPoint, float along, bool big)
    {
        Vector2 forward = new(-MathF.Sin(body.Yaw), -MathF.Cos(body.Yaw));
        float clearAhead = ClearAhead(body, forward), clearBehind = ClearAhead(body, -forward);
        bool fromBehind = along > BehindCosine, fromFront = along < -BehindCosine;
        bool low = part == BodyPart.Pelvis || (part == BodyPart.Torso && localPoint.Y < StomachBelow);

        int count = 0;
        void Offer(PoseClip fall) => _falls[count++] = fall;
        if (big)
        {
            Offer(ReactionClips.DeathThrown);
            Offer(ReactionClips.DeathSpin);
            Offer(ReactionClips.DeathBack);
        }
        else if (fromBehind)
        {
            Offer(ReactionClips.DeathFront);
            Offer(ReactionClips.DeathKnees);
            Offer(ReactionClips.DeathCrumple);
        }
        else if (!fromFront)
        {
            Offer(ReactionClips.DeathSpin);
            Offer(ReactionClips.DeathCrumple);
            Offer(ReactionClips.DeathFold);
        }
        else if (zone == HitZone.Head)
        {
            Offer(ReactionClips.DeathHead);
            Offer(ReactionClips.DeathBack);
            Offer(ReactionClips.DeathSpin);
        }
        else if (zone == HitZone.Limb)
        {
            Offer(ReactionClips.DeathCrumple);
            Offer(ReactionClips.DeathKnees);
            Offer(ReactionClips.DeathRadio);
        }
        else if (low)
        {
            Offer(ReactionClips.DeathFold);
            Offer(ReactionClips.DeathCrumple);
            Offer(ReactionClips.DeathRadio);
            Offer(ReactionClips.DeathKnees);
        }
        else
        {
            Offer(ReactionClips.DeathBack);
            Offer(ReactionClips.DeathCrumple);
            Offer(ReactionClips.DeathRadio);
            Offer(ReactionClips.DeathSpin);
        }

        // A wall right behind a man shot from the front: he slides down it, whatever else was on offer.
        if (!fromBehind && clearBehind < WallBehindMetres && _lastFall != FallNumber(ReactionClips.DeathWall))
        {
            _lastFall = FallNumber(ReactionClips.DeathWall);
            return ReactionClips.DeathWall;
        }

        int kept = 0;
        for (int i = 0; i < count; i++)
        {
            PoseClip fall = _falls[i];
            bool fits = ReactionClips.RoomBehind(fall) <= clearBehind && ReactionClips.RoomInFront(fall) <= clearAhead;
            if (fits && FallNumber(fall) != _lastFall)
            {
                _falls[kept++] = fall;
            }
        }

        // The list is in order of how well each fall suits the hit: the first is three times as likely as
        // the last, so the fitting one is usual and the others still turn up.
        PoseClip chosen = ReactionClips.DeathCrumple;
        if (kept > 0)
        {
            float total = 0f;
            for (int i = 0; i < kept; i++)
            {
                total += FallWeight(i);
            }

            float pick = _random.NextFloat() * total;
            chosen = _falls[kept - 1];
            for (int i = 0; i < kept; i++)
            {
                pick -= FallWeight(i);
                if (pick < 0f)
                {
                    chosen = _falls[i];
                    break;
                }
            }
        }

        _lastFall = FallNumber(chosen);
        return chosen;
    }

    /// <summary>How likely the fall at a place in the list of candidates is, against the others: 3, 2, then 1.</summary>
    private static float FallWeight(int place) => MathF.Max(1f, 3f - place);

    private static int FallNumber(PoseClip fall)
    {
        for (int i = 0; i < ReactionClips.Deaths.Count; i++)
        {
            if (ReferenceEquals(ReactionClips.Deaths[i], fall))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>How far it is clear from his chest in a direction across the floor, up to three metres.</summary>
    private float ClearAhead(FigureState body, Vector2 direction)
    {
        const float look = 3f;
        Vector3 chest = body.Position + Vector3.UnitY;
        return _level.RayCast(_state, chest, new Vector3(direction.X, 0f, direction.Y), look, body.Room, out RayHit hit) ? hit.Distance : look;
    }

    /// <summary>
    /// His gun leaves his hand and lands on the floor: a metre or two off when shot out of it, at his feet
    /// when he falls. It stays where it lands.
    /// </summary>
    private void DropGun(int index, Vector2 push, bool nearby, List<SimEvent> events)
    {
        GuardState guard = _guards[index];
        FigureState body = _figures.States[guard.Figure];
        if (!guard.Armed || body.Gun is null)
        {
            return;
        }

        // Off to one side of the shot's line, so it doesn't always land straight behind him.
        float turn = (_random.NextFloat() - 0.5f) * 1.8f;
        Vector2 way = push == Vector2.Zero ? new Vector2(MathF.Sin(body.Yaw), MathF.Cos(body.Yaw)) : push;
        way = new Vector2(way.X * MathF.Cos(turn) - way.Y * MathF.Sin(turn), way.X * MathF.Sin(turn) + way.Y * MathF.Cos(turn));
        float distance = nearby
            ? 0.55f
            : Tuning.DropGunMinMetres + (Tuning.DropGunMaxMetres - Tuning.DropGunMinMetres) * _random.NextFloat();

        // Keep it in his room, clear of the wall: come nearer until it is.
        Room room = _level.Rooms[body.Room];
        Vector2 feet = new(body.Position.X, body.Position.Z);
        Vector2 lands = feet + way * distance;
        for (int tries = 0; tries < 4 && !room.ContainsPlan(lands, -0.15f); tries++)
        {
            distance *= 0.5f;
            lands = feet + way * distance;
        }

        if (!room.ContainsPlan(lands))
        {
            lands = feet;
        }

        // A slot whose gun has been picked up is used again, so the list never grows past what it was given.
        int slot = -1;
        for (int i = 0; i < _looseCount && slot < 0; i++)
        {
            if (!_looseGuns[i].There)
            {
                slot = i;
            }
        }

        if (slot < 0)
        {
            if (_looseCount >= _looseGuns.Length)
            {
                return;
            }

            slot = _looseCount++;
        }

        Vector3 position = new(lands.X, room.FloorAt(lands), lands.Y);
        guard.DroppedGun = slot;
        guard.Armed = false;
        _looseGuns[slot] = new LooseGun(body.Gun, position, _random.NextFloat() * MathF.Tau, index, There: true);
        _figures.SetGun(guard.Figure, null);
        _figures.SetArms(guard.Figure, null);
        events.Add(new SimEvent(SimEventKind.GunDropped, guard.Figure, position));
    }

    /// <summary>He picks his gun back up, if it is still where it fell.</summary>
    private bool RetrieveGun(int index, List<SimEvent> events)
    {
        GuardState guard = _guards[index];
        if (guard.DroppedGun < 0 || !_looseGuns[guard.DroppedGun].There)
        {
            return false;
        }

        LooseGun gun = _looseGuns[guard.DroppedGun];
        _looseGuns[guard.DroppedGun] = gun with { There = false };
        guard.DroppedGun = -1;
        guard.Armed = true;
        _figures.SetGun(guard.Figure, gun.GunId);
        events.Add(new SimEvent(SimEventKind.GunRetrieved, guard.Figure, gun.Position));
        return true;
    }
}
