using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Design;
using SilverSight.Sim.Input;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Levels;

/// <summary>
/// A scripted player for measuring a mission with live attackers: it walks a planned route, stops when
/// anyone has sight of it, and each man who has had sight of it for <see cref="EngageSeconds"/> goes
/// down, as if the fight with him took that long. It is kept alive. What it counts is how much of the
/// time someone was being fought, and how many were met: a measure of how busy a stretch is, not of
/// whether a person would win it.
/// </summary>
internal sealed class SafehouseFightRun(GameSim sim, Level level)
{
    /// <summary>Seconds a man has sight of the player before he is put down: how long one fight is taken to last.</summary>
    public const float EngageSeconds = 2f;

    private const float Step = 1f / 60f, Arrived = 0.3f, MaxTurnPerStep = 0.25f;

    private readonly RoutePlanner _planner = new(level, new BodyShape(0.3f, 1.8f, 0.4f));
    private readonly RoutePath _path = new();
    private readonly float[] _seen = new float[sim.Guards.All.Count];
    private readonly bool[] _wasAbsent = new bool[sim.Guards.All.Count];
    private long _steps;

    /// <summary>Seconds in which at least one man on his feet had sight of the player.</summary>
    public float Fighting { get; private set; }

    /// <summary>How many men have been fought and put down.</summary>
    public int Met { get; private set; }

    /// <summary>The ids of men who came into the level in the player's sight; it should stay empty.</summary>
    public List<string> AppearedInView { get; } = [];

    /// <summary>One step of the sim with a command, then the count.</summary>
    public void StepOnce(PlayerCommand command)
    {
        for (int i = 0; i < _seen.Length; i++)
        {
            _wasAbsent[i] = sim.Figures.States[sim.Guards.All[i].Figure].Absent;
        }

        sim.Step(command, Step);
        sim.Vitals.Heal(100f);
        bool any = false;
        for (int i = 0; i < _seen.Length; i++)
        {
            GuardState guard = sim.Guards.All[i];
            FigureState body = sim.Figures.States[guard.Figure];
            if (_wasAbsent[i] && !body.Absent && guard.Wave == SiegeDef.LateWave
                && level.HasLineOfSight(sim.State, body.Position + Vector3.UnitY * 1.5f, sim.Player.Eye, body.Room))
            {
                AppearedInView.Add(level.Def.Figures[guard.Figure].Id);
            }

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

        Fighting += any ? Step : 0f;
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

    /// <summary>Stands for some seconds, or until something is so.</summary>
    public void Wait(float seconds, Func<bool>? until = null, CommandButtons hold = CommandButtons.None)
    {
        for (int i = 0; i < seconds * 60f && until?.Invoke() != true; i++)
        {
            StepOnce(PlayerCommand.Idle with { Buttons = hold });
        }
    }

    /// <summary>Turns to face a point.</summary>
    public void Face(Vector3 point)
    {
        Vector3 to = point - sim.Player.Position;
        StepOnce(PlayerCommand.Idle with { LookYaw = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - sim.Player.Yaw, MathF.Tau) });
    }

    /// <summary>Walks to a place by the planner's route, standing to fight whenever seen. False if it could not get there in the time.</summary>
    public bool Go(Vector3 to, string room, float seconds = 240f)
    {
        float left = seconds;
        for (int tries = 0; tries < 8 && left > 0f; tries++)
        {
            if (!_planner.Plan(sim.Player.Position, sim.Player.Room, to, level.RoomIndex(room), _path))
            {
                Wait(1f);
                left -= 1f;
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
                    if (door >= 0 && sim.Doors.Phase(door) == DoorPhase.Closed && _steps % 20 == 0)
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
                return true;
            }
        }

        return false;
    }
}
