using System.Numerics;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;

namespace SilverSight.Sim.Actors;

/// <summary>How far a man has got with coming in through a window.</summary>
public enum BreachStage
{
    /// <summary>He isn't.</summary>
    None,
    /// <summary>Outside, on the rope, coming down to the glass.</summary>
    Rope,
    /// <summary>Swinging at the glass.</summary>
    Swing,
    /// <summary>Through it, and in the air.</summary>
    Flight,
    /// <summary>On the floor, going over.</summary>
    Roll,
    /// <summary>On his feet, finding his aim.</summary>
    Up,
}

/// <summary>The way in for one man.</summary>
/// <param name="Hang">Where his feet are as he hangs on the rope.</param>
/// <param name="Glass">Where his feet are as he goes through the glass.</param>
/// <param name="Touch">Where he meets the floor.</param>
/// <param name="Land">Where he ends up.</param>
/// <param name="Yaw">The way he faces: in.</param>
/// <param name="Pane">The pane's place among the level's props.</param>
/// <param name="Air">The room outside the glass.</param>
/// <param name="Room">The room inside it.</param>
public readonly record struct BreachPath(Vector3 Hang, Vector3 Glass, Vector3 Touch, Vector3 Land, float Yaw, int Pane, int Air, int Room);

// Men who come in through the windows (R40; BreachDef). GameSim.Breach.cs says when, breaks the glass and
// picks a free place to land; here is one man's way in. Until he is on his feet he is carried along it and
// thinks nothing, but he is there to be hit all the way, and a man killed in the air goes on through.
public sealed partial class Guards
{
    /// <summary>Seconds of the swing from the rope to the glass, of the flight from the glass to the floor, and of the somersault. The last two are ACT2's 0.9.</summary>
    public const float BreachSwingSeconds = 0.3f;

    /// <inheritdoc cref="BreachSwingSeconds"/>
    public const float BreachFlightSeconds = 0.3f;

    /// <inheritdoc cref="BreachSwingSeconds"/>
    public const float BreachRollSeconds = 0.6f;

    /// <summary>Seconds on his feet before he can do anything about the player.</summary>
    public const float BreachUpSeconds = 0.5f;

    /// <summary>How far above his place on the rope he first comes into being, in metres, and the most seconds he takes to come down it.</summary>
    public const float RopeDropMetres = 2.6f, RopeDropSeconds = 0.6f;

    /// <summary>How fast a man killed outside falls away, and how far he falls before he is gone.</summary>
    private const float DeadFallGravity = 14f, DeadFallMetres = 7f;

    /// <summary>The guards who went through their glass at the last step, for the sim to break it and be heard.</summary>
    public List<int> ThroughGlass { get; } = new(8);

    /// <summary>
    /// Puts a hidden man on his rope. He swings in <paramref name="warnSeconds"/> later.
    /// </summary>
    public void BeginBreach(int index, in BreachPath path, float warnSeconds, List<SimEvent> events)
    {
        GuardState guard = _guards[index];
        guard.Mind = GuardMind.Post;
        guard.Alert = true;
        guard.Breach = BreachStage.Rope;
        guard.BreachPath = path;
        guard.BreachIn = guard.BreachFor = warnSeconds;
        FigureState body = _figures.States[guard.Figure];
        body.Absent = false;
        _figures.Place(guard.Figure, OnRope(guard), path.Yaw, path.Air);
        _figures.RememberPlace(guard.Figure);
        _figures.SetArms(guard.Figure, null);
        _figures.Play(guard.Figure, BreachClips.RopeWait, 0f);
        events.Add(new SimEvent(SimEventKind.RopeDown, guard.Figure, path.Hang, warnSeconds));
    }

    /// <summary>Changes where a man in the air will come down.</summary>
    internal void LandElsewhere(int index, Vector3 touch, Vector3 land) =>
        _guards[index].BreachPath = _guards[index].BreachPath with { Touch = touch, Land = land };

    /// <summary>Coming down the rope: quickly at first, and stopped a moment before he swings.</summary>
    private static Vector3 OnRope(GuardState guard)
    {
        float drop = MathF.Min(RopeDropSeconds, guard.BreachFor * 0.75f);
        float left = Math.Clamp(1f - (guard.BreachFor - guard.BreachIn) / MathF.Max(drop, 0.01f), 0f, 1f);
        return guard.BreachPath.Hang + Vector3.UnitY * (RopeDropMetres * left * left);
    }

    /// <summary>One step of a man on his way in.</summary>
    private void StepBreach(int index, in PlayerSeen player, float stepSeconds, List<SimEvent> events)
    {
        GuardState guard = _guards[index];
        BreachPath path = guard.BreachPath;
        guard.BreachIn -= stepSeconds;
        guard.SinceReaction += stepSeconds;
        guard.ReactionLeft = MathF.Max(0f, guard.ReactionLeft - stepSeconds);
        guard.Knock = default;
        float through = Math.Clamp(1f - guard.BreachIn / MathF.Max(guard.BreachFor, 0.01f), 0f, 1f);
        switch (guard.Breach)
        {
            case BreachStage.Rope:
                Carry(guard, OnRope(guard), path.Air);
                if (guard.BreachIn <= 0f)
                {
                    Next(guard, BreachStage.Swing, BreachSwingSeconds);
                    _figures.Play(guard.Figure, BreachClips.RopeSwing, 0.1f);
                }

                break;

            case BreachStage.Swing:
                // Out from the wall is spent already: he comes at it faster and faster, dipping as he does.
                Vector3 swing = Vector3.Lerp(path.Hang, path.Glass, through * through);
                Carry(guard, swing - Vector3.UnitY * (0.25f * MathF.Sin(through * MathF.PI)), path.Air);
                if (guard.BreachIn <= 0f)
                {
                    ThroughGlass.Add(index);
                    Next(guard, BreachStage.Flight, BreachFlightSeconds);
                }

                break;

            case BreachStage.Flight:
                Vector3 flight = Vector3.Lerp(path.Glass, path.Touch, through);
                flight.Y = path.Glass.Y + (path.Touch.Y - path.Glass.Y) * through * through;
                Carry(guard, flight, path.Room);
                if (guard.BreachIn <= 0f)
                {
                    Next(guard, BreachStage.Roll, BreachRollSeconds);
                    _figures.Play(guard.Figure, BreachClips.Roll, 0.05f);
                    events.Add(new SimEvent(SimEventKind.BreachLanded, guard.Figure, path.Touch));
                }

                break;

            case BreachStage.Roll:
                Carry(guard, Vector3.Lerp(path.Touch, path.Land, through), path.Room);
                if (guard.BreachIn <= 0f)
                {
                    Next(guard, BreachStage.Up, BreachUpSeconds);
                    _figures.Play(guard.Figure, Idle, 0.25f);
                    CarryGunFor(index);
                }

                break;

            default:
                // Up: he turns to where the player is, and then he is a guard like any other.
                Face(index, player.Feet);
                Move(index, player, 0f, stepSeconds, events);
                if (guard.BreachIn <= 0f)
                {
                    guard.Breach = BreachStage.None;
                    if (player.Alive)
                    {
                        Hunt(index, player.Feet, player.Room);
                    }
                }

                break;
        }
    }

    /// <summary>One step of a man killed or put down on his way in: from the rope he drops out of sight, and from the glass on he comes down in the room.</summary>
    private void FallFromBreach(int index, float stepSeconds)
    {
        GuardState guard = _guards[index];
        FigureState body = _figures.States[guard.Figure];
        BreachPath path = guard.BreachPath;
        guard.Knock = default;
        if (guard.Breach == BreachStage.Rope)
        {
            guard.BreachFall += DeadFallGravity * stepSeconds;
            Carry(guard, body.Position - Vector3.UnitY * (guard.BreachFall * stepSeconds), path.Air);
            if (body.Position.Y < path.Hang.Y - DeadFallMetres)
            {
                body.Absent = true;
                guard.Breach = BreachStage.None;
            }

            return;
        }

        if (guard.Breach == BreachStage.Swing)
        {
            // He had already let go: he goes through the glass dead.
            guard.BreachIn -= stepSeconds;
            Carry(guard, Vector3.Lerp(body.Position, path.Glass, Math.Clamp(stepSeconds / MathF.Max(guard.BreachIn, stepSeconds), 0f, 1f)), path.Air);
            if (guard.BreachIn <= 0f)
            {
                ThroughGlass.Add(index);
                guard.Breach = BreachStage.Flight;
            }

            return;
        }

        Vector3 to = path.Touch - body.Position;
        Vector2 plan = new(to.X, to.Z);
        float far = plan.Length();
        guard.BreachFall += DeadFallGravity * stepSeconds;
        float along = far > 0.01f ? MathF.Min(1f, Vector3.Distance(path.Glass, path.Touch) / BreachFlightSeconds * stepSeconds / far) : 1f;
        float y = MathF.Max(path.Touch.Y, body.Position.Y - guard.BreachFall * stepSeconds);
        if (guard.Breach >= BreachStage.Roll)
        {
            along = 0f;
        }

        Carry(guard, new Vector3(body.Position.X + to.X * along, y, body.Position.Z + to.Z * along), path.Room);
        if (y <= path.Touch.Y && (along >= 1f || guard.Breach >= BreachStage.Roll))
        {
            guard.Breach = BreachStage.None;
        }
    }

    private static void Next(GuardState guard, BreachStage stage, float seconds)
    {
        guard.Breach = stage;
        guard.BreachIn = guard.BreachFor = seconds;
    }

    private void Carry(GuardState guard, Vector3 to, int room) => _figures.Place(guard.Figure, to, guard.BreachPath.Yaw, room);
}
