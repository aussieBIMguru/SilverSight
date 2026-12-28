using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Levels;

/// <summary>CHAMBERS for its tests: the level, the way through it, and a steady hand for the one shot that matters.</summary>
internal static class ChambersRun
{
    public const float Step = 1f / 60f;

    public static readonly (float X, float Z)[] YardToPassage = [(-56f, 36f), (-52f, 38f), (-46f, 38f), (-43f, 30f), (-39.6f, 30f), (-36f, 29.1f), (-30.6f, 29.1f), (-25.4f, 29.1f)];

    public static readonly (float X, float Z)[] PassageToPanel = [(-25.4f, 18f), (-32.7f, 18f), (-32.7f, 27.6f), (-30f, 29f), (-25.6f, 29f), (-18f, 28.8f), (-12f, 28.4f), (-4f, 28.4f), (1.6f, 27.3f)];

    public static readonly (float X, float Z)[] PanelToSupplies = [(0f, 27.6f), (0f, 24.6f), (-6.6f, 24f), (-8.6f, 14f), (-12.4f, 14f), (-16f, 12.4f), (-16f, 14f), (-16f, 15.6f)];

    public static readonly (float X, float Z)[] SuppliesToBreaker = [(-12.4f, 14f), (-8.6f, 14f), (-6.6f, 24f), (6.6f, 24f), (8.6f, 14f), (12.4f, 14f), (17f, 14f)];

    public static readonly (float X, float Z)[] BreakerToStairTop = [(12.4f, 14f), (8.6f, 14f), (6.6f, 24f), (0f, 24.6f), (0f, 28.4f), (12f, 28.4f), (25.4f, 27.2f), (28.4f, 27f), (28.4f, 15.8f), (32.7f, 15.8f), (32.7f, 24.8f), (30.6f, 26.6f)];

    public static readonly (float X, float Z)[] StairTopToEastWing = [(30.6f, 30f), (29.4f, 40f), (23f, 40f), (23f, 36f)];

    public static readonly (float X, float Z)[] EastWingToWest = [(23f, 40f), (-23f, 40f), (-23f, 36f)];

    public static readonly (float X, float Z)[] WestWingToHall = [(-23f, 40f), (-28.6f, 40f), (-28.4f, 37f), (-28.4f, 30f), (-25.4f, 29.1f), (-23f, 32.2f), (-17.2f, 32.2f)];

    public static Level Build() => Bays.BuildRig(Chambers.Bay, RigTime.Night, -1, []);

    public static GameSim NewSim(string clearance = "secret") => Bays.NewSim(Build(), Chambers.Bay, Difficulty.Find(clearance));

    public static int Figure(GameSim sim, string id) => Enumerable.Range(0, sim.Level.Figures.Count).First(i => sim.Level.Figures[i].Def.Id == id);

    public static void Run(GameSim sim, float seconds, Func<bool>? until = null, CommandButtons held = CommandButtons.None)
    {
        for (int i = 0; i < (int)MathF.Round(seconds / Step) && until?.Invoke() != true; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = held }, Step);
        }
    }

    /// <summary>Puts figures down as the player's own doing would.</summary>
    public static void Drop(GameSim sim, params string[] ids)
    {
        foreach (string id in ids)
        {
            sim.Figures.Hurt(Figure(sim, id), 1000f, sim.Seconds, null);
        }
    }

    /// <summary>Takes away everybody who is not part of what a test is about, as if they had never come.</summary>
    public static void Clear(GameSim sim, Func<string, bool> stays)
    {
        foreach (GuardState guard in sim.Guards.All.Where(guard => !stays(guard.Id)))
        {
            sim.Figures.States[guard.Figure].Absent = true;
            sim.Figures.States[guard.Figure].Health = 0f;

            // Out of everybody's sight, or the others find a man down.
            sim.Figures.States[guard.Figure].Position = new Vector3(0f, -100f, 0f);
        }
    }

    /// <summary>Everyone the hall is about: its rows, its stage and its galleries.</summary>
    public static bool OfTheHall(string id) => id == Chambers.Leader || Chambers.StageMen.Contains(id) || Chambers.RowMen.Contains(id) || Chambers.Snipers.Contains(id);

    /// <summary>In the hall's middle aisle, with the galleries and (if asked) the rows dealt with.</summary>
    public static GameSim InTheHall(string clearance, bool rowsDown = true, float z = 20f)
    {
        GameSim sim = Bays.NewSimAt(Build(), Chambers.Bay, Difficulty.Find(clearance), new Vector3(0f, 0f, z), 0f);
        Clear(sim, id => id == Chambers.Leader || Chambers.StageMen.Contains(id) || (!rowsDown && Chambers.RowMen.Contains(id)));
        Run(sim, 0.1f);
        return sim;
    }

    public static Vector3 ScreenMiddle(GameSim sim, string id)
    {
        PropDef screen = sim.Level.Props.First(prop => prop.Def.Id == id).Def;
        return (screen.Min + screen.Max) / 2f;
    }

    /// <summary>Brings the sights to a point and keeps them there until a moment, then fires until something is so.</summary>
    public static void ShootAt(GameSim sim, Vector3 target, Func<bool> when, Func<bool> until, float seconds = 60f)
    {
        for (int i = 0; i < seconds / Step && !until(); i++)
        {
            Vector3 to = target - sim.ViewEye;
            float yaw = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - sim.Player.Yaw, MathF.Tau);
            float pitch = MathF.Atan2(to.Y, new Vector2(to.X, to.Z).Length()) - sim.Player.Pitch;
            sim.Step(new PlayerCommand(Vector2.Zero, Math.Clamp(yaw, -0.1f, 0.1f), Math.Clamp(pitch, -0.1f, 0.1f), when() && i % 12 < 3 ? CommandButtons.Fire : CommandButtons.None), Step);
        }
    }

    public static bool ScreenOut(GameSim sim, string id) => sim.State.PropGone[Enumerable.Range(0, sim.Level.Props.Count).First(i => sim.Level.Props[i].Def.Id == id)];
}