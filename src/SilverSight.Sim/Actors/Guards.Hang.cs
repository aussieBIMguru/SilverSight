using System.Numerics;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;

namespace SilverSight.Sim.Actors;

// Men who stop part of the way down a rope and fight from it, over a drop (R50, UNDERWORKS; DropLine.HangsAtY).
// How they come down it is Guards.Drop.cs; here is what one does while he hangs, and how he falls. He never
// lets go: he turns on the rope to face the player and fires one-handed, with the same eyes, bursts and
// turns as any man on the floor. Killed, he falls the whole way, and is gone at the bottom of it.
public sealed partial class Guards
{
    /// <summary>The fastest a man falls down a long drop, in metres a second. A first guess: a real fall is over too soon to be heard.</summary>
    public const float LongFallMostSpeed = 17f;

    /// <summary>Seconds the next man on a rope waits once the one before him is off it.</summary>
    public const float NextOnRopeSeconds = 1.4f;

    /// <summary>How much of his usual aim a man has, one-handed and turning on a rope. A first guess: at his full aim they cost more than anybody else in the level.</summary>
    public const float HangingHitScale = 0.4f;

    /// <summary>How many men have been killed on a rope over a drop, and have fallen from it.</summary>
    public int LongFalls { get; private set; }

    /// <summary>Seconds a fall of so many metres takes.</summary>
    public static float LongFallSeconds(float metres)
    {
        float toMost = LongFallMostSpeed * LongFallMostSpeed / (2f * DeadFallGravity);
        return metres <= toMost ? MathF.Sqrt(2f * MathF.Max(0f, metres) / DeadFallGravity) : LongFallMostSpeed / DeadFallGravity + (metres - toMost) / LongFallMostSpeed;
    }

    /// <summary>Whether somebody else is still on the rope that a man who hangs on his is waiting for.</summary>
    private bool RopeTaken(int index)
    {
        if (_guards[index].DropHangY is null)
        {
            return false;
        }

        for (int i = 0; i < _guards.Length; i++)
        {
            if (i != index && _guards[i].DropLine == _guards[index].DropLine && _guards[i].Drop is DropStage.Sliding or DropStage.Hanging)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>He has come as far as he is coming.</summary>
    private void BeginHanging(int index)
    {
        GuardState guard = _guards[index];
        guard.Drop = DropStage.Hanging;
        guard.Alert = true;
        SpotFromRope(index);
        _figures.SetArms(guard.Figure, guard.Armed ? BreachClips.RopeAimArms : null);
    }

    private void SpotFromRope(int index)
    {
        GuardState guard = _guards[index];
        guard.HasSpotted = true;
        guard.Notice = 1f;
        guard.UnseenSeconds = 0f;
        SetMind(index, GuardMind.Spotted);
        StartFight(index);
    }

    /// <summary>One step of a man hanging on a rope.</summary>
    private void StepHanging(int index, in PlayerSeen player, float stepSeconds, List<SimEvent> events)
    {
        GuardState guard = _guards[index];
        FigureState body = _figures.States[guard.Figure];
        guard.MindSeconds += stepSeconds;
        guard.BlindLeft = MathF.Max(0f, guard.BlindLeft - stepSeconds);
        guard.UnderFireLeft = MathF.Max(0f, guard.UnderFireLeft - stepSeconds);

        // He swings round to the player as fast as any man turns.
        float turn = guard.Facing ? MathF.IEEERemainder(guard.FaceYaw - body.Yaw, MathF.Tau) : 0f;
        float most = Tuning.TurnDegreesPerSecond * MathF.PI / 180f * stepSeconds;
        _figures.Place(guard.Figure, guard.DropTop with { Y = guard.DropHangY ?? body.Position.Y }, body.Yaw + Math.Clamp(turn, -most, most), guard.DropRoom);
        if (guard.ReactionLeft > 0f)
        {
            return;
        }

        _figures.Play(guard.Figure, BreachClips.RopeWait, 0.2f, restart: false);
        if (Frozen || guard.Blind || InSmoke(index) || guard.Mind == GuardMind.HandsUp)
        {
            StopFiring(guard);
            return;
        }

        Sense(index, player, stepSeconds, _now);
        StepReload(guard, stepSeconds, events);
        if (guard.HasSpotted && player.Alive)
        {
            // He was sent down for them, and swings to where they are whichever way the rope has turned him.
            Face(index, player.Feet);
        }

        if (!guard.SeesPlayer || !player.Alive)
        {
            // Nowhere to go and look from here. Given long enough he takes it that they have gone.
            StopFiring(guard);
            if (guard.HasSpotted && (guard.UnseenSeconds >= Tuning.LoseSeconds || !player.Alive))
            {
                guard.HasSpotted = false;
                guard.Notice = 0f;
                SetMind(index, GuardMind.Post);
            }

            return;
        }

        if (!guard.HasSpotted)
        {
            SpotFromRope(index);
        }

        guard.ReactionDelay -= stepSeconds;
        if (Tuning.Shoots && !CatchesNotShoots && guard.Armed && guard.ReactionDelay <= 0f && guard.ReloadLeft <= 0f)
        {
            FireInBursts(index, player, Vector3.Distance(body.Position, player.Feet), stepSeconds, events);
        }
    }

    /// <summary>One step of a man falling from a rope over a drop. True once he is at the bottom of it.</summary>
    private bool StepLongFall(GuardState guard, FigureState body, float stepSeconds, List<SimEvent> events)
    {
        if (guard.DropFall <= 0f)
        {
            _figures.Play(guard.Figure, BreachClips.LongFall, 0.12f);

            // Out cold he falls as far, but not screaming.
            if (!body.IsAlive)
            {
                LongFalls++;
                events.Add(new SimEvent(SimEventKind.FallScream, guard.Figure, body.Position + Vector3.UnitY * Tuning.EyeHeight, LongFallSeconds(body.Position.Y - guard.DropFloorY)));
            }
        }

        guard.DropFall = MathF.Min(LongFallMostSpeed, guard.DropFall + DeadFallGravity * stepSeconds);
        float y = body.Position.Y - guard.DropFall * stepSeconds;
        bool down = y <= guard.DropFloorY;
        _figures.Place(guard.Figure, body.Position with { Y = down ? guard.DropFloorY : y }, body.Yaw, body.Room);
        return down;
    }
}
