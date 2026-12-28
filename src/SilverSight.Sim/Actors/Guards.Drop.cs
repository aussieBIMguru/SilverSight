using System.Numerics;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;

namespace SilverSight.Sim.Actors;

/// <summary>How far a man has got with coming down a rope from overhead.</summary>
public enum DropStage
{
    /// <summary>He isn't.</summary>
    None,
    /// <summary>Up out of sight, waiting for his turn.</summary>
    Above,
    /// <summary>On the rope.</summary>
    Sliding,
    /// <summary>On the floor, letting go of it.</summary>
    Down,
    /// <summary>Stopped part of the way, over a drop, and fighting from there: he comes no further (Guards.Hang.cs).</summary>
    Hanging,
}

// Men who come down ropes from overhead (R46; DropDef). GameSim.Drops.cs says when, and each step where
// each man's rope hangs and where its foot is, which may move; here is one man's way down it. He thinks
// nothing until he has let go, but he is there to be hit all the way, and killed on the rope he falls.
public sealed partial class Guards
{
    /// <summary>How fast a man slides, in metres a second, and how hard he brakes at the bottom, in metres a second squared. First guesses.</summary>
    public const float SlideSpeed = 6.5f, SlideBraking = 11f;

    /// <summary>How fast he is still going as his boots touch.</summary>
    public const float SlideTouchSpeed = 1.6f;

    /// <summary>How far off the floor he stops if somebody is stood where he would land, and the longest he will wait there for the player to move, in seconds.</summary>
    public const float SlideHoldMetres = 2.3f, SlideHoldSeconds = 1.5f;

    /// <summary>Seconds on the floor before he can do anything.</summary>
    public const float DropDownSeconds = 0.5f;

    /// <summary>Puts a hidden man at the top of a rope. He starts down it <paramref name="inSeconds"/> later.</summary>
    /// <param name="index">Which guard.</param>
    /// <param name="line">Which rope, among all that are out.</param>
    /// <param name="inSeconds">How long until he starts down.</param>
    /// <param name="hunts">Whether he has come for the player.</param>
    internal void BeginDrop(int index, int line, float inSeconds, bool hunts)
    {
        GuardState guard = _guards[index];
        guard.Mind = GuardMind.Post;
        guard.Drop = DropStage.Above;
        guard.DropLine = line;
        guard.DropIn = inSeconds;
        guard.DropHunts = hunts;
        guard.DropHeld = 0f;
        guard.DropFall = 0f;
    }

    /// <summary>Tells a man on a rope where it hangs from now, where its foot is, whether anybody is stood there, and the height he hangs at if he is not to come all the way.</summary>
    internal void SetRope(int index, Vector3 top, float floorY, int room, bool taken, float? hangY = null)
    {
        GuardState guard = _guards[index];
        (guard.DropTop, guard.DropFloorY, guard.DropRoom, guard.DropTaken, guard.DropHangY) = (top, floorY, room, taken, hangY);
    }

    /// <summary>One step of a man on his way down.</summary>
    private void StepDrop(int index, in PlayerSeen player, float stepSeconds, List<SimEvent> events)
    {
        GuardState guard = _guards[index];
        FigureState body = _figures.States[guard.Figure];
        guard.SinceReaction += stepSeconds;
        guard.ReactionLeft = MathF.Max(0f, guard.ReactionLeft - stepSeconds);
        guard.Knock = default;
        switch (guard.Drop)
        {
            case DropStage.Above:
                guard.DropIn -= stepSeconds;
                if (RopeTaken(index))
                {
                    guard.DropIn = MathF.Max(guard.DropIn, NextOnRopeSeconds);
                }

                if (guard.DropIn <= 0f)
                {
                    guard.Drop = DropStage.Sliding;
                    body.Absent = false;
                    Hang(guard, guard.DropTop.Y);
                    _figures.RememberPlace(guard.Figure);
                    _figures.SetArms(guard.Figure, null);
                    _figures.Play(guard.Figure, BreachClips.RopeWait, 0f);
                    events.Add(new SimEvent(SimEventKind.RopeSlide, guard.Figure, guard.DropTop));
                }

                break;

            case DropStage.Sliding:
                // Fast, then braking so that he touches down on his feet. Somebody underneath stops him short.
                float foot = guard.DropHangY ?? guard.DropFloorY;
                float left = body.Position.Y - foot;
                float speed = MathF.Min(SlideSpeed, MathF.Sqrt(SlideTouchSpeed * SlideTouchSpeed + 2f * SlideBraking * MathF.Max(0f, left)));
                float next = left - speed * stepSeconds;
                if (guard.DropTaken && guard.DropHangY is null && next <= SlideHoldMetres && guard.DropHeld < SlideHoldSeconds)
                {
                    guard.DropHeld += stepSeconds;
                    next = MathF.Min(left, SlideHoldMetres);
                }

                Hang(guard, foot + MathF.Max(0f, next));
                if (next <= 0f && guard.DropHangY is not null)
                {
                    BeginHanging(index);
                }
                else if (next <= 0f)
                {
                    guard.Drop = DropStage.Down;
                    guard.DropIn = DropDownSeconds;
                    _figures.Play(guard.Figure, Idle, 0.2f);
                    CarryGunFor(index);
                    events.Add(new SimEvent(SimEventKind.BreachLanded, guard.Figure, body.Position));
                }

                break;

            case DropStage.Hanging:
                StepHanging(index, player, stepSeconds, events);
                break;

            default:
                if (guard.DropHunts)
                {
                    Face(index, player.Feet);
                }

                Move(index, player, 0f, stepSeconds, events);
                guard.DropIn -= stepSeconds;
                if (guard.DropIn <= 0f)
                {
                    guard.Drop = DropStage.None;
                    if (guard.DropHunts && player.Alive)
                    {
                        Hunt(index, player.Feet, player.Room);
                    }
                }

                break;
        }
    }

    /// <summary>One step of a man killed or put down on the rope: he falls to its foot.</summary>
    private void FallFromDrop(int index, float stepSeconds, List<SimEvent> events)
    {
        GuardState guard = _guards[index];
        FigureState body = _figures.States[guard.Figure];
        guard.Knock = default;
        if (guard.DropHangY is not null && guard.Drop is DropStage.Sliding or DropStage.Hanging)
        {
            // Over a drop: a long way down, and at the bottom of it he is gone (Guards.Hang.cs).
            if (StepLongFall(guard, body, stepSeconds, events))
            {
                guard.Drop = DropStage.None;
                body.Absent = true;
            }

            return;
        }

        guard.DropFall += DeadFallGravity * stepSeconds;
        float y = body.Position.Y - guard.DropFall * stepSeconds;
        if (guard.Drop != DropStage.Sliding || y <= guard.DropFloorY)
        {
            y = guard.Drop == DropStage.Sliding ? guard.DropFloorY : body.Position.Y;
            guard.Drop = DropStage.None;
            if (guard.DropFall > 1f)
            {
                FellFromRope.Add(body.Position with { Y = y });
            }
        }

        _figures.Place(guard.Figure, body.Position with { Y = y }, body.Yaw, body.Room);
    }

    /// <summary>Where men killed on a rope have struck the floor since the sim last emptied this list.</summary>
    internal List<Vector3> FellFromRope { get; } = new(4);

    private void Hang(GuardState guard, float feetY) =>
        _figures.Place(guard.Figure, guard.DropTop with { Y = feetY }, _figures.States[guard.Figure].Yaw, guard.DropRoom);
}
