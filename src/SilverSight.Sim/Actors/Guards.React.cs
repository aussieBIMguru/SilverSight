using System.Numerics;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

// Reactions to being hit, and the falls. Guns that leave a hand are in Guards.Guns.cs.
public sealed partial class Guards
{
    /// <summary>How much of a shot's line must point along his facing for it to count as from behind, or (negated) from the front.</summary>
    private const float BehindCosine = 0.35f;

    /// <summary>How near a wall must be behind him for him to slide down it, in metres.</summary>
    private const float WallBehindMetres = 0.75f;

    /// <summary>Height on the torso, from its joint, below which a hit counts as the stomach.</summary>
    private const float StomachBelow = 0.2f;

    /// <summary>How heavy a reaction a bullet in the head that didn't kill is: nothing interrupts it.</summary>
    internal const int StaggerWeight = 4;

    /// <summary>The least time between one man complaining of being shot by his own side and the next who does, in seconds: in a crowd it was all that was ever said.</summary>
    public const double ComplaintGapSeconds = 25.0;

    /// <summary>
    /// One in this many of those who are shot dead has a word to say, and never within so many seconds of the last who did
    /// ("maybe 1 in 4 ... and theres a timer that stops another playing too soon in case were mowing some down": Gavin, 1 Jan 2027).
    /// Everyone else only cries out. The seconds are a first guess.
    /// </summary>
    public const int LastWordsEvery = 4;

    /// <inheritdoc cref="LastWordsEvery"/>
    public const double LastWordsGapSeconds = 20.0;

    private int _shotDead = LastWordsEvery / 2;
    private double _nextLastWords;
    private double _nextComplaint;
    private readonly PoseClip[] _falls = new PoseClip[8];
    private int _lastFall = -1;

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
    /// True when it was not the player's round. He reacts and can die of it like any hit, but nobody hunts the player for it.
    /// </param>
    /// <param name="ownSide">
    /// True when one of his own side fired it, by accident: he has a word for him. Not for a round from the player's side (Gavin,
    /// 30 Dec 2026: "when hakced guns hit eneies they say wtach your shots").
    /// </param>
    public void OnShot(
        int figure, in FigureHit hit, BodyPart part, Vector3 localPoint, Vector3 shotDirection, Vector3 shotFrom,
        float roundDamage, List<SimEvent> events, bool byGuard = false, bool ownSide = false)
    {
        int index = GuardOf(figure);
        if (index < 0 || InTheScene(index))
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
            PoseClip fall = ChooseFall(body, hit.Zone, part, localPoint, along, big);
            if (HasLastWords(index, body, forward, big))
            {
                // Down on their knees first, whatever they were hit in: there is time to say it.
                fall = ReactionClips.DeathKnees;
                _lastFall = FallNumber(fall);
                Say(index, Pick(GuardLines.LastWords), shout: true);
            }

            _figures.Play(figure, fall, 0.08f);

            // A man who slumps in his seat is not shoved along the floor by the round.
            if (body.DownClip is null)
            {
                guard.Knock += push * (big ? Tuning.BigKnockMetres : Tuning.KnockMetres);
            }

            DropGun(index, push, nearby: true, events);
            if (!byGuard)
            {
                RouseNear(index, shotFrom, fell: true, victimAnswers: false);
            }

            return;
        }

        if (body.IsDown)
        {
            return;
        }

        if (ownSide && _now >= _nextComplaint)
        {
            _nextComplaint = _now + ComplaintGapSeconds;
            Say(index, Pick(GuardLines.WatchIt), shout: true);
        }

        if (!byGuard)
        {
            NoteHurt(index, shotFrom);
            PutUnderFire(guard, guard.Interest, guard.InterestRoom);
            RouseNear(index, shotFrom, fell: false, victimAnswers: !hit.Staggered);
        }

        guard.HeadStaggered |= hit.Staggered;
        ReactionKind kind = hit.Staggered ? ReactionKind.HeadStagger
            : hit.Zone == HitZone.Hat ? ReactionKind.HatOff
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
        if (guard.Drop == DropStage.Hanging || guard.Ride != RideSeat.None)
        {
            // He is not on his legs, and his gun is on its strap: a hit only holds his fire (Guards.Hang.cs).
            return;
        }

        if (kind == ReactionKind.Leg)
        {
            guard.KneeLeft = Tuning.KneeSeconds;
            guard.Limping = true;
            guard.Stance = leftLeg ? ReactionClips.KneeLeft : ReactionClips.KneeRight;
        }
        else if (kind == ReactionKind.GunArm && guard.Armed && !NeverPutDown(index) && _random.NextFloat() < Tuning.DropGunChance)
        {
            DropGun(index, push, nearby: false, events);
        }
    }

    /// <summary>
    /// Somebody has been shot dead: whether they have last words, as some do now and then. They go down on their knees to say them, a head
    /// shot too (Gavin, 1 Jan 2027), so there must be room ahead for that, and nobody does who is thrown off their feet by a heavy round,
    /// or is in a seat. Only from a round, so never for a knock-out, a blade or a blast; and not for a duellist, who has lines of their
    /// own. All of them count towards the next. Called out, not talked: at a talking level they were lost under the gun.
    /// </summary>
    private bool HasLastWords(int index, FigureState body, Vector2 forward, bool big)
    {
        GuardState guard = _guards[index];
        if (index == _duellist || guard.Def.Dummy || guard.Def.Watcher || ++_shotDead < LastWordsEvery || _now < _nextLastWords
            || big || body.DownClip is not null || guard.Drop == DropStage.Hanging || guard.Ride != RideSeat.None
            || ClearAhead(body, forward) < ReactionClips.RoomInFront(ReactionClips.DeathKnees))
        {
            return false;
        }

        _shotDead = 0;
        _nextLastWords = _now + LastWordsGapSeconds;
        return true;
    }

    /// <summary>
    /// A blow has landed on a figure. Someone unaware, unarmed or with his hands up is knocked out: down for good,
    /// alive. A guard who has noticed the striker is only hurt and staggered (D-81), until one is the last he can take, and that knocks him out too (D-722). Returns true if it
    /// knocked him out.
    /// </summary>
    /// <param name="figure">The figure struck.</param>
    /// <param name="from">Where the striker stands.</param>
    /// <param name="seconds">Sim time.</param>
    /// <param name="events">Where to report what happens.</param>
    /// <param name="certain">True for a blow that puts anyone down, seen coming or not: the stun device.</param>
    public bool OnStruck(int figure, Vector3 from, double seconds, List<SimEvent> events, bool certain = false)
    {
        int index = GuardOf(figure);
        if (index < 0)
        {
            return _figures.KnockOut(figure, seconds, events);
        }

        GuardState guard = _guards[index];
        FigureState body = _figures.States[figure];
        if (body.IsDown || TwinStruckByHand(index, events) || NeverPutDown(index))
        {
            return false;
        }

        Vector2 push = new(body.Position.X - from.X, body.Position.Z - from.Z);
        push = push.LengthSquared() > 1e-6f ? Vector2.Normalize(push) : Vector2.Zero;
        Vector2 forward = new(-MathF.Sin(body.Yaw), -MathF.Cos(body.Yaw));

        // Somebody with nothing in his hands can't fend it off; and the blow that would have finished anybody else puts him out, and doesn't kill:
        // sailors in CARRIER were beaten to death by a player who had run out of darts and only wanted them quiet.
        if (certain || !guard.HasSpotted || guard.Blind || guard.Lost || guard.Mind == GuardMind.HandsUp || guard.Def.Unarmed || body.Health <= Tuning.StrikeDamage)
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
    /// A dart is in somebody: they sway on their feet, a hand to the head, and do nothing else until they drop (Gavin, 1 Jan 2027: "a pose
    /// of going groggy ... before collapsing"). Nobody lying down or in a seat, and nobody a staged scene holds.
    /// </summary>
    internal void OnDarted(int figure, List<SimEvent> events)
    {
        int index = GuardOf(figure);
        if (index >= 0 && !InTheScene(index) && !_guards[index].Posed && !_guards[index].Seated && !NeverPutDown(index))
        {
            StartReaction(index, ReactionKind.Groggy, -1, events);
        }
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
        if (index < 0 || InTheScene(index))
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
            if (guard.ReactionWeight >= StaggerWeight)
            {
                // His head clears: the gun comes up again.
                CarryGunFor(index);
            }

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
            ReactionKind.HeadStagger or ReactionKind.Groggy => StaggerWeight,
            ReactionKind.BigHit => 3,
            ReactionKind.Stomach or ReactionKind.Leg => 2,
            _ => 1,
        };

        bool interrupts = guard.ReactionLeft > 0f && weight > guard.ReactionWeight;
        if (weight < StaggerWeight && !interrupts && (guard.Staggered || guard.SinceReaction < Tuning.ReactionLockSeconds))
        {
            // Nothing lighter cuts a stagger short: it is the time you have to fire again.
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

        // A guard hit in the middle of a burst stops firing, and one with his sword up loses his swing.
        StopFiring(guard);
        PutSwordAway(index);
        guard.LastReaction = (int)kind * 2 + version;
        PoseClip clip = guard.Drop == DropStage.Hanging ? BreachClips.RopeHit : guard.Ride != RideSeat.None ? RideClips.Hit : versions[version];
        guard.ReactionLeft = clip.Length;
        guard.ReactionWeight = weight;
        guard.SinceReaction = 0f;
        _figures.Play(guard.Figure, clip, 0.07f);
        if (weight >= StaggerWeight)
        {
            // Both hands are free to go to his head.
            _figures.SetArms(guard.Figure, null);
        }

        // A dart hurts nobody, so nobody cries out at one.
        if (kind != ReactionKind.Groggy)
        {
            events.Add(new SimEvent(SimEventKind.FigureFlinched, guard.Figure, _figures.States[guard.Figure].Position, Detail: (int)kind));
        }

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

}
