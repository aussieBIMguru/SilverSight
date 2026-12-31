using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Levels;

/// <summary>TRIAL for its tests: the level, somebody who can shoot a board in the head, and somebody who looks before crossing a beam.</summary>
internal static class TrialRun
{
    public const float Step = 1f / 60f;

    public static Level Build() => Bays.BuildRig(Trial.Bay, RigTime.Night, -1, []);

    public static GameSim NewSim(string clearance = "secret") => Bays.NewSim(Build(), Trial.Bay, Difficulty.Find(clearance));

    public static GameSim NewSimAt(string clearance, float x, float z, float yaw = 0f) => Bays.NewSimAt(Build(), Trial.Bay, Difficulty.Find(clearance), new Vector3(x, 0f, z), yaw);

    /// <summary>Shoots boards in the head until a round is over, letting some go by.</summary>
    /// <param name="sim">The game, with the player at the counter.</param>
    /// <param name="lets">Which of the boards that come up to leave alone, counted from 0.</param>
    /// <param name="over">Whether it is over.</param>
    /// <param name="low">True to hit them in the chest instead.</param>
    /// <param name="seconds">The longest it may take.</param>
    public static void Shoot(GameSim sim, Func<int, bool> lets, Func<bool> over, bool low = false, float seconds = 90f)
    {
        int seen = -1, last = -1;
        for (int i = 0; i < seconds * 60f && !over(); i++)
        {
            int up = Enumerable.Range(0, sim.BoardsUp.Count).FirstOrDefault(board => sim.BoardsUp[board] > 0.95f, -1);
            seen += up >= 0 && last < 0 ? 1 : 0;
            last = up;
            if (up < 0 || lets(seen))
            {
                sim.Step(PlayerCommand.Idle, Step);
                continue;
            }

            Vector3 to = sim.BoardHead(up) - (low ? Vector3.UnitY * 0.7f : Vector3.Zero) - sim.Player.Eye;
            float yaw = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - sim.Player.Yaw, MathF.Tau);
            float pitch = MathF.Atan2(to.Y, new Vector2(to.X, to.Z).Length()) - sim.Player.Pitch;
            bool on = sim.Weapons.Current is { Magazine: > 0 } && MathF.Abs(yaw) < 0.004f && MathF.Abs(pitch) < 0.004f && i % 20 == 0;
            sim.Step(new PlayerCommand(Vector2.Zero, Math.Clamp(yaw, -0.2f, 0.2f), Math.Clamp(pitch, -0.2f, 0.2f), on ? CommandButtons.Fire : CommandButtons.None), Step);
        }
    }

    /// <summary>Walks to a point in the grid, stopping whenever the next half second of it would meet a beam.</summary>
    public static void Thread(GameSim sim, float x, float z, bool crouch = false, float seconds = 60f)
    {
        CommandButtons low = crouch ? CommandButtons.Crouch : CommandButtons.None;
        for (int i = 0; i < seconds * 60f; i++)
        {
            Vector3 at = sim.Player.Position;
            Vector2 to = new(x - at.X, z - at.Z);
            if (to.Length() < 0.12f)
            {
                return;
            }

            float off = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Y) - sim.Player.Yaw, MathF.Tau);
            Vector2 way = Vector2.Normalize(to);
            float speed = crouch ? 1.8f : 5.8f, height = crouch ? 1.05f : 1.8f;
            bool clear = MathF.Abs(off) < 0.05f && (!crouch || sim.Player.Height < 1.04f);
            for (float t = 0f; t <= 0.7f && clear; t += 0.05f)
            {
                float far = MathF.Min(speed * t, to.Length());
                clear = !MeetsAt(sim, at + new Vector3(way.X * far, 0f, way.Y * far), height, t);
            }

            sim.Step(new PlayerCommand(clear ? new Vector2(0f, 1f) : Vector2.Zero, Math.Clamp(off, -0.2f, 0.2f), 0f, low), Step);
        }

        Assert.Fail($"Not at ({x}, {z}) but {sim.Player.Position}.");
    }

    private static bool MeetsAt(GameSim sim, Vector3 feet, float height, float t)
    {
        foreach (LaserDef beam in sim.Level.Def.Lasers)
        {
            if (SilverSight.Sim.Gear.Devices.Touches(SilverSight.Sim.Gear.Devices.BeamAt(beam, sim.Seconds + t), feet, height, steppingOver: false))
            {
                return true;
            }
        }

        return false;
    }
    /// <summary>Points what is in hand at something from a crouch, and pulls the trigger once it is on it.</summary>
    public static void PointLow(GameSim sim, Vector3 target, Func<bool> until, float seconds)
    {
        for (int i = 0; i < seconds * 60f && !until(); i++)
        {
            Vector3 to = target - sim.ViewEye;
            float yaw = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - sim.Player.Yaw, MathF.Tau);
            float pitch = MathF.Atan2(to.Y, new Vector2(to.X, to.Z).Length()) - sim.Player.Pitch;
            bool on = MathF.Abs(yaw) < 0.02f && MathF.Abs(pitch) < 0.02f && i % 12 < 3;
            sim.Step(new PlayerCommand(Vector2.Zero, Math.Clamp(yaw, -0.15f, 0.15f), Math.Clamp(pitch, -0.15f, 0.15f), CommandButtons.Crouch | (on ? CommandButtons.Fire : CommandButtons.None)), Step);
        }
    }

    /// <summary>Takes something in hand, by its id.</summary>
    public static void Draw(GameSim sim, string id)
    {
        sim.Step(PlayerCommand.Idle with { SelectWeapon = sim.Weapons.SlotOf(id) + 1, Buttons = CommandButtons.Crouch }, Step);
        ChambersRun.Run(sim, 1.2f, held: CommandButtons.Crouch);
        Assert.Equal(id, sim.Weapons.Current?.Definition.Id);
    }

    /// <summary>The rescue under way, and the player put somewhere in it.</summary>
    public static GameSim AtTheRescue(string clearance, float x, float z, Func<string, bool>? stays = null)
    {
        GameSim sim = NewSimAt(clearance, 8f, -3f);
        Shoot(sim, _ => false, () => sim.Mission.StateOf(Trial.RangeTest) == ObjectiveState.Done);
        foreach ((float px, float pz, string room) in ((float, float, string)[])[(9f, -31.4f, Trial.Mat), (39.4f, -31.4f, Trial.Tray), (36f, -7f, Trial.Passage), (36f, 6f, Trial.Last), (x, z, string.Empty)])
        {
            sim.Player.Place(sim.Level, new Vector3(px, 0f, pz), 0f);
            ChambersRun.Run(sim, 0.2f);
            if (room == Trial.Last)
            {
                Assert.True(sim.Mission.StateOf("last") == ObjectiveState.Done, "Not at the last test.");
                ChambersRun.Clear(sim, stays ?? (_ => false));
            }
        }

        return sim;
    }
}
