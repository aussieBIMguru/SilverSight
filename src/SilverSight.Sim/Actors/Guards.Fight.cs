using System.Numerics;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

/// <summary>
/// A shot a guard has fired, for the sim to trace. It is an ordinary ray: whatever it meets first stops
/// it, whether that is the player, a crate, a lamp or another guard.
/// </summary>
/// <param name="Guard">Who fired.</param>
/// <param name="Origin">The muzzle.</param>
/// <param name="Direction">The way it goes.</param>
/// <param name="Damage">What it does to the player, after difficulty.</param>
/// <param name="GunId">The gun.</param>
/// <param name="Wide">Whether it is sure to miss the player, however near: see <see cref="GuardDef.Aim"/>.</param>
public readonly record struct GuardShot(int Guard, Vector3 Origin, Vector3 Direction, float Damage, string GunId, bool Wide = false);

// The fight (R6): what a guard who has spotted you does when he can shoot. Classic with better senses:
// stand, kneel, sidestep, roll, advance. No cover and no flanking.
public sealed partial class Guards
{
    /// <summary>Height of a guard's gun above his feet when he fires, and how far in front of him the muzzle is.</summary>
    private const float MuzzleHeight = 1.42f;
    private const float MuzzleForward = 0.55f;

    /// <summary>Rounds a second in a guard's burst, and rounds in each gun.</summary>
    private const float BurstRate = 8f;
    private const int RifleRounds = 30;
    private const int PistolRounds = 7;

    private int _firing;
    private double _now;
    private double _officerDownAt = double.NegativeInfinity;
    private Vector3 _lastKnownPlayer;
    private int _lastKnownRoom = -1;

    /// <summary>Shots guards have fired this step, for the sim to trace and then empty.</summary>
    public List<GuardShot> Shots { get; } = new(8);

    /// <summary>How many guards have their turn to fire right now.</summary>
    public int FiringNow => _firing;

    /// <summary>A guard's chance to hit with one shot at a distance, before anything else is counted.</summary>
    public float HitChanceAt(float metres)
    {
        float[] at = Tuning.HitAtMetres, chance = Tuning.HitChance;
        if (metres <= at[0])
        {
            return chance[0];
        }

        for (int i = 1; i < at.Length; i++)
        {
            if (metres <= at[i])
            {
                float share = (metres - at[i - 1]) / (at[i] - at[i - 1]);
                return chance[i - 1] + (chance[i] - chance[i - 1]) * share;
            }
        }

        return chance[^1];
    }

    /// <summary>Where a guard's muzzle is when he fires.</summary>
    public Vector3 MuzzleOf(int guard)
    {
        FigureState body = _figures.States[_guards[guard].Figure];
        float height = _guards[guard].Move == FightMove.Kneel || _guards[guard].KneeLeft > 0f ? MuzzleHeight - 0.4f : MuzzleHeight;
        return body.Position + new Vector3(-MathF.Sin(body.Yaw) * MuzzleForward, height, -MathF.Cos(body.Yaw) * MuzzleForward);
    }

    /// <summary>A guard starts a fight: his gun comes up, and the clock starts on his first shot.</summary>
    private void StartFight(int index)
    {
        GuardState guard = _guards[index];
        guard.ReactionDelay = Tuning.ReactionSeconds + (guard.WasStartled ? 0f : guard.Def.StartledSeconds);
        guard.WasStartled = true;
        guard.FirstShot = true;
        guard.BurstLeft = 0;
        guard.PauseLeft = 0f;
        guard.MoveLeft = 0f;
        guard.Move = FightMove.Stand;
        if (guard.Magazine <= 0 && guard.ReloadLeft <= 0f)
        {
            guard.Magazine = guard.FullMagazine;
        }
    }

    /// <summary>He gives up his turn to fire, if he had it.</summary>
    private void StopFiring(GuardState guard)
    {
        if (guard.Firing)
        {
            guard.Firing = false;
            _firing--;
        }

        guard.BurstLeft = 0;
    }

    /// <summary>
    /// A guard who has spotted you and has a gun. He picks a move every second or two, fires in bursts when
    /// it is his turn and nobody is in the way, reloads, and loses you if you stay out of sight.
    /// </summary>
    private void ThinkFight(int index, in PlayerSeen player, float stepSeconds, List<SimEvent> events)
    {
        GuardState guard = _guards[index];
        FigureState body = _figures.States[guard.Figure];
        guard.Notice = 1f;
        StepReload(guard, stepSeconds, events);
        if (!player.Alive)
        {
            // Nothing left to shoot at.
            StopFiring(guard);
            PutSwordAway(index);
            guard.HasSpotted = false;
            guard.Notice = 0f;
            ReturnToPost(index);
            return;
        }

        if (CatchesNotShoots)
        {
            ThinkCatch(index, player);
            return;
        }

        if (ThinkSword(index, player, stepSeconds, events))
        {
            return;
        }

        if (FightsFromCover(index, player, stepSeconds, events))
        {
            return;
        }

        if (!guard.SeesPlayer)
        {
            StopFiring(guard);
            guard.Stance = null;
            if (ThinkAboutGrenade(index, stepSeconds, events))
            {
                return;
            }

            if (guard.UnseenSeconds >= Tuning.LoseSeconds)
            {
                StartSearch(index, Tuning.SearchPlaces);
            }
            else if (guard.ReplanIn <= 0f)
            {
                // Out of sight for a moment: go to where he last saw you.
                guard.ReplanIn = ChaseReplanSeconds;
                GoTo(index, guard.Interest, guard.Limping ? Tuning.LimpSpeed : Tuning.WarySpeed);
            }

            return;
        }

        _lastKnownPlayer = player.Feet;
        _lastKnownRoom = player.Room;
        Face(index, player.Feet);
        guard.ReactionDelay -= stepSeconds;
        guard.MoveLeft -= stepSeconds;
        float distance = Vector3.Distance(body.Position, player.Feet);
        if (guard.MoveLeft <= 0f && guard.BurstLeft == 0)
        {
            ChooseMove(index, player, distance);
        }

        ContinueMove(index, player, distance);
        if (guard.ReactionDelay > 0f || guard.ReloadLeft > 0f)
        {
            return;
        }

        FireInBursts(index, player, distance, stepSeconds, events);
    }

    /// <summary>Whatever he is loading: a magazine, in its own time.</summary>
    private void StepReload(GuardState guard, float stepSeconds, List<SimEvent> events)
    {
        if (guard.ReloadLeft <= 0f)
        {
            return;
        }

        guard.ReloadLeft -= stepSeconds;
        if (guard.ReloadLeft <= 0f)
        {
            guard.Magazine = guard.FullMagazine;
            events.Add(new SimEvent(SimEventKind.GuardReloaded, guard.Figure, _figures.States[guard.Figure].Position));
        }
    }

    /// <summary>One step of firing at a player he can see: he waits his turn, fires a burst, and passes the turn on.</summary>
    private void FireInBursts(int index, in PlayerSeen player, float distance, float stepSeconds, List<SimEvent> events)
    {
        GuardState guard = _guards[index];
        FigureState body = _figures.States[guard.Figure];
        if (guard.BurstLeft == 0)
        {
            guard.PauseLeft -= stepSeconds;
            if (guard.PauseLeft > 0f || guard.Move is FightMove.Sidestep or FightMove.Roll || _firing >= Tuning.MaxFiring)
            {
                return;
            }

            // His turn. A friend in the lane means step aside, not shoot.
            if (!LaneIsClear(index, player.Feet))
            {
                guard.MoveLeft = 0f;
                guard.LastMove = FightMove.Stand;
                guard.PauseLeft = 0.3f;
                return;
            }

            guard.Firing = true;
            _firing++;
            guard.BurstLeft = guard.Def.Kind == GuardKind.Officer
                ? 1
                : Tuning.BurstMin + (int)(_random.NextFloat() * (Tuning.BurstMax - Tuning.BurstMin + 1)) % (Tuning.BurstMax - Tuning.BurstMin + 1);
            guard.BurstLeft = Math.Min(guard.BurstLeft, guard.Magazine);
            guard.ShotIn = 0f;
        }

        guard.ShotIn -= stepSeconds;
        if (guard.ShotIn > 0f)
        {
            return;
        }

        Fire(index, player, distance, events);
        guard.ShotIn = 1f / BurstRate;
        guard.BurstLeft--;
        guard.Magazine--;
        if (guard.BurstLeft <= 0)
        {
            // The turn passes on after a burst, so pressure comes in waves.
            StopFiring(guard);
            guard.PauseLeft = Tuning.BurstGapMin + (Tuning.BurstGapMax - Tuning.BurstGapMin) * _random.NextFloat();
            guard.PauseLeft *= Shaken ? 1.5f : 1f;

            // A magnum takes longer to bring back down between shots.
            guard.PauseLeft *= guard.HeavyGun ? Tuning.MagnumPauseScale : 1f;
        }

        if (guard.Magazine <= 0)
        {
            StopFiring(guard);
            guard.ReloadLeft = Tuning.ReloadSeconds;
            events.Add(new SimEvent(SimEventKind.GuardReloading, guard.Figure, body.Position));
        }
    }

    /// <summary>True for a while after an officer goes down: the rest are slower and wilder.</summary>
    internal bool Shaken => _now - _officerDownAt < Tuning.ShakenSeconds;

    /// <summary>
    /// One shot. The dice choose hit or miss; then a real shot is fired, at you or near you. Either way it is
    /// a ray like any other, so a crate still saves you and a miss still breaks a lamp or finds a friend.
    /// </summary>
    private void Fire(int index, in PlayerSeen player, float distance, List<SimEvent> events)
    {
        GuardState guard = _guards[index];
        bool officer = guard.Def.Kind == GuardKind.Officer;

        float chance = HitChanceAt(distance) * Tuning.AccuracyScale * guard.Def.Aim;
        chance *= officer ? Tuning.OfficerHitScale : 1f;
        chance *= player.Speed > Tuning.RunningAbove ? Tuning.RunningHitScale : player.Speed > 1f ? Tuning.StrafingHitScale : 1f;
        chance *= player.Crouched ? Tuning.CrouchedHitScale : 1f;
        chance *= player.Leaning ? Tuning.LeaningHitScale : 1f;
        chance *= guard.Move == FightMove.Kneel || guard.KneeLeft > 0f ? Tuning.KneelingHitScale : 1f;
        chance *= guard.Speed > StandsBelow ? Tuning.MovingHitScale : 1f;
        chance *= guard.SinceReaction < Tuning.JustHitSeconds ? Tuning.JustHitScale : 1f;
        chance *= Shaken ? Tuning.ShakenHitScale : 1f;
        chance *= guard.Drop == DropStage.Hanging ? HangingHitScale : guard.Ride != RideSeat.None ? RidingHitScale : 1f;
        chance = index == _duellist ? MathF.Min(DuelMostHitChance, chance * _duelHitScale) : chance;

        // The first shot after spotting you always misses: close enough to hear.
        bool hit = !guard.FirstShot && _random.NextFloat() < chance;
        guard.FirstShot = false;

        // Aim at a part of you he can actually see: chest if he can, else head, else legs.
        int part = (guard.ClearRays & 2) != 0 ? 1 : (guard.ClearRays & 1) != 0 ? 0 : 2;
        Vector3 target = part == 0 ? player.Eye - Vector3.UnitY * 0.08f : player.Feet + Vector3.UnitY * (player.Height * SightHeights[part]);
        Vector3 muzzle = MuzzleOf(index);
        Vector3 aim = Vector3.Normalize(target - muzzle);
        if (!hit && index == _duellist && _duelTrail.Length > 0)
        {
            aim = PulledAim(muzzle, target, player.Feet);
        }
        else if (!hit)
        {
            // Past you on one side or the other, and a little high or low.
            Vector3 side = Vector3.Normalize(Vector3.Cross(aim, Vector3.UnitY));
            float off = Tuning.MissMinMetres + (Tuning.MissMaxMetres - Tuning.MissMinMetres) * _random.NextFloat();
            float sign = _random.NextFloat() < 0.5f ? -1f : 1f;
            float lift = (_random.NextFloat() - 0.35f) * 0.6f;
            aim = Vector3.Normalize(target + side * (off * sign) + Vector3.UnitY * lift - muzzle);
        }

        float damage = (officer ? Tuning.PistolDamage : Tuning.RifleDamage) * Tuning.DamageScale * (index == _duellist ? _duelDamageScale : 1f);

        // A magnum's round is heavier. Not a duellist's: what his rounds do is the duel's own number.
        damage *= guard.HeavyGun && index != _duellist ? Tuning.MagnumDamageScale : 1f;
        // Pressed up against you his muzzle is past your side, and a shot aimed to miss hits all the same. Not from one whose aim is
        // poorer than the rest: on ESCAPE's walls that killed people who were doing as they were told.
        Shots.Add(new GuardShot(index, muzzle, aim, damage, guard.Gun, Wide: !hit && guard.Def.Aim < 1f));
        events.Add(new SimEvent(SimEventKind.GuardFired, guard.Figure, muzzle, hit ? 1f : 0f, aim, officer ? 0 : 1));
    }

    /// <summary>Whether no other guard on his feet stands in the half-metre lane between him and you.</summary>
    private bool LaneIsClear(int index, Vector3 playerFeet)
    {
        FigureState body = _figures.States[_guards[index].Figure];
        Vector2 from = new(body.Position.X, body.Position.Z), to = new(playerFeet.X, playerFeet.Z);
        IReadOnlyList<FigureState> all = _figures.States;
        for (int i = 0; i < all.Count; i++)
        {
            FigureState other = all[i];
            if (i == _guards[index].Figure || !other.Solid || GuardOf(i) < 0 || FiredPast(i) || MathF.Abs(other.Position.Y - body.Position.Y) > 1.2f)
            {
                continue;
            }

            Vector2 at = new(other.Position.X, other.Position.Z);
            if (BodyCollider.DistanceToSegment(at, from, to) < Tuning.LaneMetres + Figures.BodyRadius * 0.5f && Vector2.Distance(at, to) > 0.8f)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Picks what to do for the next second or two, by how far you are and what he did last. He never rolls
    /// twice running, and never steps or rolls where there is no floor to take it.
    /// </summary>
    private void ChooseMove(int index, in PlayerSeen player, float distance)
    {
        GuardState guard = _guards[index];
        FigureState body = _figures.States[guard.Figure];
        if (!Tuning.FightMoves)
        {
            guard.Move = FightMove.Stand;
            guard.MoveLeft = Tuning.MoveGapMax;
            Halt(index);
            return;
        }

        bool mobile = guard.KneeLeft <= 0f && !guard.Limping;
        bool far = distance > Tuning.AdvanceToMetres + 4f, near = distance <= Tuning.AdvanceToMetres;

        Span<float> weight = stackalloc float[5];
        weight[(int)FightMove.Stand] = far ? 2f : 3f;
        weight[(int)FightMove.Kneel] = far ? 2f : 3f;
        weight[(int)FightMove.Sidestep] = !mobile ? 0f : far ? 1f : near ? 3f : 2f;

        // What he is doing now is what he "did last" by the time the new choice starts.
        weight[(int)FightMove.Roll] = !mobile || far || guard.Move == FightMove.Roll ? 0f : near ? 0.7f : 0.5f;
        weight[(int)FightMove.Advance] = !mobile || near ? 0f : far ? 5f : 2f;
        weight[(int)guard.Move] *= 0.4f;

        // A step or a roll needs somewhere to go: try one side, then the other.
        Vector2 toPlayer = new(player.Feet.X - body.Position.X, player.Feet.Z - body.Position.Z);
        toPlayer = toPlayer.LengthSquared() > 1e-4f ? Vector2.Normalize(toPlayer) : Vector2.UnitX;
        Vector2 side = new Vector2(-toPlayer.Y, toPlayer.X) * (_random.NextFloat() < 0.5f ? -1f : 1f);
        float room = MathF.Max(ClearAhead(body, side), 0f);
        if (room < Tuning.SidestepMin + Figures.BodyRadius)
        {
            side = -side;
            room = ClearAhead(body, side);
        }

        if (room < Tuning.SidestepMin + Figures.BodyRadius)
        {
            weight[(int)FightMove.Sidestep] = 0f;
        }

        if (room < Tuning.RollMetres + Figures.BodyRadius || TrainDueOver(body, side * Tuning.RollMetres))
        {
            weight[(int)FightMove.Roll] = 0f;
        }

        float total = 0f;
        foreach (float w in weight)
        {
            total += w;
        }

        float pick = _random.NextFloat() * total;
        FightMove move = FightMove.Stand;
        for (int i = 0; i < weight.Length; i++)
        {
            pick -= weight[i];
            if (pick < 0f)
            {
                move = (FightMove)i;
                break;
            }
        }

        guard.LastMove = guard.Move;
        guard.Move = move;
        guard.MoveLeft = Tuning.MoveGapMin + (Tuning.MoveGapMax - Tuning.MoveGapMin) * _random.NextFloat();
        guard.Stance = null;
        switch (move)
        {
            case FightMove.Kneel:
                Halt(index);
                guard.Stance = Poses.Find("kneel");
                break;

            case FightMove.Sidestep:
            {
                float step = MathF.Min(room - Figures.BodyRadius, Tuning.SidestepMin + (Tuning.SidestepMax - Tuning.SidestepMin) * _random.NextFloat());
                Vector3 to = body.Position + new Vector3(side.X, 0f, side.Y) * step;
                if (!GoTo(index, to, Tuning.WarySpeed))
                {
                    guard.Move = FightMove.Stand;
                }

                break;
            }

            case FightMove.Roll:
                // Played like a reaction: for its length he does nothing else, and is carried to one side.
                StopFiring(guard);
                Halt(index);
                guard.ReactionLeft = GuardClips.Roll.Length;
                guard.ReactionWeight = 1;
                guard.Knock += side * Tuning.RollMetres;
                _figures.Play(guard.Figure, GuardClips.Roll, 0.08f);
                break;

            case FightMove.Advance:
            {
                Vector3 to = player.Feet - new Vector3(toPlayer.X, 0f, toPlayer.Y) * Tuning.AdvanceToMetres;
                if (!GoTo(index, to, Tuning.WarySpeed))
                {
                    guard.Move = FightMove.Stand;
                }

                break;
            }

            default:
                Halt(index);
                break;
        }
    }

    /// <summary>Keeps the move he chose going: mostly, stops him once a step or an advance has got where it was going.</summary>
    private void ContinueMove(int index, in PlayerSeen player, float distance)
    {
        GuardState guard = _guards[index];
        if (guard.Move is FightMove.Sidestep or FightMove.Advance && (guard.Path.Done || (guard.Move == FightMove.Advance && distance <= Tuning.AdvanceToMetres)))
        {
            Halt(index);
            guard.Move = FightMove.Stand;
        }

        // GoTo lets him face the way he walks; in a fight he keeps facing you.
        Face(index, player.Feet);
    }

    /// <summary>An officer has gone down: for a while the rest are slower and wilder.</summary>
    private void NoteOfficerDown() => _officerDownAt = _now;
}
