using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Design;
using SilverSight.Sim.Input;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Levels;

/// <summary>
/// A scripted player for WORKSHOP with live attackers (after <see cref="SafehouseFightRun"/>): it walks
/// planned routes from errand to errand, stops when anyone has sight of it, and each man who has had
/// sight of it for <see cref="EngageSeconds"/> goes down, as if the fight with him took that long. It
/// is kept alive. What it counts is how the siege's time was spent: fighting, on an errand (walking to
/// one or holding Use at it), or with nothing to do: stood at its post with nobody in sight.
/// </summary>
internal sealed class WorkshopRun(GameSim sim, Level level, float engageSeconds = WorkshopRun.QuickHandSeconds)
{
    /// <summary>
    /// Seconds a man has sight of the player before he is put down: how long one fight is taken to
    /// last. Two is SAFEHOUSE's yardstick, a quick hand; five is a slower one.
    /// </summary>
    public const float QuickHandSeconds = 2f, SlowHandSeconds = 5f;

    /// <inheritdoc cref="QuickHandSeconds"/>
    public float EngageSeconds { get; } = engageSeconds;

    private const float Step = 1f / 60f, Arrived = 0.3f, MaxTurnPerStep = 0.25f;

    private readonly RoutePlanner _planner = new(level, new BodyShape(0.3f, 1.8f, 0.4f));
    private readonly RoutePath _path = new();
    private readonly float[] _seen = new float[sim.Guards.All.Count];
    private long _steps;
    private bool _onErrand;

    /// <summary>Seconds of the siege in which at least one man on his feet had sight of the player.</summary>
    public float Fighting { get; private set; }

    /// <summary>Seconds of the siege spent on an errand with nobody in sight: walking to it, or holding Use at it.</summary>
    public float Errands { get; private set; }

    /// <summary>Seconds of the siege with nothing to do: no errand in hand and nobody in sight.</summary>
    public float Idle { get; private set; }

    /// <summary>
    /// Whether it tries any shut door it walks up to. Off while it works along a wall with a gate in it
    /// that it means to leave shut: a walker that tries every door in reach opens the gate it came to bar.
    /// </summary>
    public bool OpensDoors { get; set; } = true;

    /// <summary>How many men have been fought and put down by the player (not by a trap).</summary>
    public int Met { get; private set; }

    /// <summary>One step of the sim with a command, then the count.</summary>
    public void StepOnce(PlayerCommand command)
    {
        bool siege = !sim.SiegeOver;
        sim.Step(command, Step);
        sim.Vitals.Heal(100f);
        bool any = false;
        for (int i = 0; i < _seen.Length; i++)
        {
            GuardState guard = sim.Guards.All[i];
            FigureState body = sim.Figures.States[guard.Figure];
            if (body.IsDown || body.Absent || guard.Mind is GuardMind.Reserve or GuardMind.Down || !guard.SeesPlayer)
            {
                continue;
            }

            any = true;
            _seen[i] += Step;
            if (_seen[i] >= EngageSeconds)
            {
                sim.Figures.Hurt(guard.Figure, 10000f, sim.Seconds, sim.Events);
                Met++;
            }
        }

        if (siege)
        {
            Fighting += any ? Step : 0f;
            Errands += !any && _onErrand ? Step : 0f;
            Idle += !any && !_onErrand ? Step : 0f;
        }
    }

    /// <summary>True while any man on his feet has sight of the player.</summary>
    private bool Seen()
    {
        foreach (GuardState guard in sim.Guards.All)
        {
            FigureState body = sim.Figures.States[guard.Figure];
            if (!body.IsDown && !body.Absent && guard.Mind is not (GuardMind.Reserve or GuardMind.Down) && guard.SeesPlayer)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Stands with nothing to do for some seconds, or until something is so.</summary>
    public void Wait(float seconds, Func<bool>? until = null)
    {
        _onErrand = false;
        for (int i = 0; i < seconds * 60f && until?.Invoke() != true; i++)
        {
            StepOnce(PlayerCommand.Idle);
        }
    }

    /// <summary>Turns to face a point and holds Use on whatever is there, as part of an errand.</summary>
    public void Work(Vector3 point, float seconds)
    {
        _onErrand = true;
        Vector3 to = point - sim.Player.Position;
        StepOnce(PlayerCommand.Idle with { LookYaw = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - sim.Player.Yaw, MathF.Tau) });
        StepOnce(PlayerCommand.Idle);
        for (int i = 0; i < seconds * 60f; i++)
        {
            StepOnce(PlayerCommand.Idle with { Buttons = CommandButtons.Use });
        }

        StepOnce(PlayerCommand.Idle);
        _onErrand = false;
    }

    /// <summary>Walks to a place by the planner's route as an errand, standing to fight whenever seen. False if it could not get there in the time.</summary>
    public bool Go(Vector3 to, string room, float seconds = 120f)
    {
        _onErrand = true;
        float left = seconds;
        for (int tries = 0; tries < 8 && left > 0f; tries++)
        {
            if (!_planner.Plan(sim.Player.Position, sim.Player.Room, to, level.RoomIndex(room), _path))
            {
                StepOnce(PlayerCommand.Idle);
                left -= Step;
                continue;
            }

            bool stuck = false;
            for (int i = 0; i < _path.Count && !stuck; i++)
            {
                Vector3 point = _path.Point(i);
                float leg = 0f;
                while (true)
                {
                    Vector2 off = new(point.X - sim.Player.Position.X, point.Z - sim.Player.Position.Z);
                    if (off.Length() < Arrived)
                    {
                        break;
                    }

                    if (leg > 10f || left <= 0f)
                    {
                        stuck = true;
                        break;
                    }

                    if (Seen())
                    {
                        StepOnce(PlayerCommand.Idle);
                        left -= Step;
                        continue;
                    }

                    float turnTo = MathF.IEEERemainder(MathF.Atan2(-off.X, -off.Y) - sim.Player.Yaw, MathF.Tau);
                    CommandButtons buttons = CommandButtons.None;
                    _steps++;
                    int door = sim.Doors.FindUsable(sim.Player.Eye, sim.Player.Yaw, sim.Player.Room, sim.Player.Tuning.UseReach, sim.Player.Tuning.UseConeCosine);
                    if (OpensDoors && door >= 0 && sim.Doors.Phase(door) == DoorPhase.Closed && _steps % 20 == 0)
                    {
                        buttons |= CommandButtons.Use;
                    }

                    StepOnce(new PlayerCommand(MathF.Abs(turnTo) < 0.5f ? new Vector2(0f, 1f) : Vector2.Zero, Math.Clamp(turnTo, -MaxTurnPerStep, MaxTurnPerStep), 0f, buttons));
                    leg += Step;
                    left -= Step;
                }
            }

            if (!stuck)
            {
                _onErrand = false;
                return true;
            }
        }

        _onErrand = false;
        return false;
    }
}
