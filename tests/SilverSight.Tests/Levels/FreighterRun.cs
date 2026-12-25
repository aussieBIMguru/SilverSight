using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Input;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;

namespace SilverSight.Tests.Levels;

/// <summary>
/// A scripted player for FREIGHTER: walks a list of points, turns to face a point in the air, holds Use,
/// fires. It sends the plain commands a person would.
/// </summary>
internal sealed class FreighterRun(GameSim sim)
{
    private const float Step = FreighterTests.Step;
    private readonly WalkerBot _bot = new(sim);

    public string Room => _bot.Room;

    /// <summary>Walks through each point in turn. Fails the test, saying where, if one is not reached.</summary>
    public void Walk(params (float X, float Z)[] points)
    {
        foreach ((float x, float z) in points)
        {
            Assert.True(_bot.WalkTo(x, z, seconds: 30f), $"Stopped short of ({x}, {z}) at {sim.Player.Position} in {Room}: health {sim.Vitals.Health:0}.");
        }
    }

    /// <summary>Tries to walk to a point, and says whether it was reached.</summary>
    public bool Try(float x, float z, float seconds = 6f) => _bot.WalkTo(x, z, seconds: seconds);

    public void Wait(float seconds, Func<bool>? until = null) => FreighterTests.Run(sim, seconds, until);

    /// <summary>Turns the view until it points at a place, holding some buttons the while.</summary>
    public void Face(Vector3 target, CommandButtons hold = CommandButtons.None)
    {
        for (int i = 0; i < 400; i++)
        {
            Vector3 to = Vector3.Normalize(target - sim.ViewEye);
            float yawOff = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - sim.Player.Yaw, MathF.Tau);
            float pitchOff = MathF.Asin(Math.Clamp(to.Y, -1f, 1f)) - sim.Player.Pitch;
            if (MathF.Abs(yawOff) < 0.0006f && MathF.Abs(pitchOff) < 0.0006f)
            {
                return;
            }

            sim.Step(new PlayerCommand(Vector2.Zero, Math.Clamp(yawOff, -0.2f, 0.2f), Math.Clamp(pitchOff, -0.2f, 0.2f), hold), Step);
        }

        Assert.Fail($"Could not turn to face {target} from {sim.ViewEye}.");
    }

    /// <summary>Turns to face a point at a height above the feet, then holds Use until a condition holds or time runs out.</summary>
    public void UseAt(float x, float z, float seconds, Func<bool> until, float height = 1.2f)
    {
        Face(new Vector3(x, sim.Player.Position.Y + height, z));
        for (int i = 0; i < seconds * 60f && !until(); i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Use }, Step);
        }

        sim.Step(PlayerCommand.Idle, Step);
        Assert.True(until(), $"Use at ({x}, {z}) did nothing in {seconds} s, from {sim.Player.Position} in {Room}. Prompt: '{sim.Devices.Prompt.Text}'.");
    }

    /// <summary>Brings a carried weapon to hand, by its id, and waits for it to be ready.</summary>
    public void Take(string weapon)
    {
        int slot = sim.Weapons.SlotOf(weapon);
        Assert.True(slot >= 0, $"Not carrying '{weapon}'.");
        if (sim.Weapons.CurrentIndex != slot)
        {
            sim.Step(PlayerCommand.Idle with { SelectWeapon = slot + 1 }, Step);
        }

        Wait(2f, () => sim.Weapons.CurrentIndex == slot && sim.Weapons.Phase == WeaponPhase.Ready);
        Assert.Equal(weapon, sim.Weapons.Current?.Definition.Id);
    }

    /// <summary>Fires once from the hip, the way the view points.</summary>
    public void Fire()
    {
        Wait(2f, () => sim.Weapons.Phase == WeaponPhase.Ready);
        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Fire }, Step);
        sim.Step(PlayerCommand.Idle, Step);
    }

    /// <summary>
    /// Takes the crew out of the level, the pairs who come forward as well: gone, and counted as nobody's
    /// doing. Anyone named stays.
    /// </summary>
    public void SendCrewAway(params string[] keep)
    {
        foreach (GuardState guard in sim.Guards.All)
        {
            if (Array.IndexOf(keep, guard.Id) >= 0)
            {
                continue;
            }

            sim.Mission.NoteGuardHit(guard.Figure, sim.Tick + 1);
            sim.Figures.States[guard.Figure].Health = 0f;
            sim.Figures.States[guard.Figure].Absent = true;
        }
    }

    /// <summary>Puts someone down where they stand, as nobody's doing: what they carried lies beside them.</summary>
    public void PutDown(string id)
    {
        int figure = Figure(sim.Level, id);
        sim.Mission.NoteGuardHit(figure, sim.Tick + 1);
        sim.Figures.Hurt(figure, 1000f, sim.Seconds, sim.Events);
    }

    /// <summary>The place of a device in the level's list.</summary>
    public static int Device(Level level, string id) => Enumerable.Range(0, level.Def.Devices.Count).First(i => level.Def.Devices[i].Id == id);

    /// <summary>The place of a prop in the level's list.</summary>
    public static int Prop(Level level, string id) => Enumerable.Range(0, level.Props.Count).First(i => level.Props[i].Def.Id == id);

    /// <summary>The place of a figure in the level's list.</summary>
    public static int Figure(Level level, string id) => Enumerable.Range(0, level.Figures.Count).First(i => level.Figures[i].Def.Id == id);

    /// <summary>The place of a door in the level's list: the one nearest a point in plan at a height.</summary>
    public static int Door(Level level, Vector2 at, float y) => SilverSight.Sim.Gear.Devices.DoorNear(level, at, y);
}
