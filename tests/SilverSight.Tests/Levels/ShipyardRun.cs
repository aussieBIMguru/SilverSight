using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Input;
using SilverSight.Sim.Weapons;
using SilverSight.Tests.Support;

namespace SilverSight.Tests.Levels;

/// <summary>
/// A scripted player for SHIPYARD: walks a list of points (ladders included, by walking at them), turns
/// to face a point in the air, waits for the thunder, fires, and holds Use. It sends the plain commands a
/// person would.
/// </summary>
internal sealed class ShipyardRun(GameSim sim)
{
    private const float Step = 1f / 60f;
    private readonly WalkerBot _bot = new(sim);

    public string Room => _bot.Room;

    /// <summary>Walks through each point in turn. Fails the test, saying where, if one is not reached.</summary>
    public void Walk(params (float X, float Z)[] points)
    {
        foreach ((float x, float z) in points)
        {
            Assert.True(_bot.WalkTo(x, z, seconds: 40f), $"Stopped short of ({x}, {z}) at {sim.Player.Position} in {Room}: health {sim.Vitals.Health:0}, darkness {sim.Guards.PlayerDarkness:0.00}, last said: {string.Join(" / ", sim.Messages.TakeLast(3))}.");
        }
    }

    /// <summary>Tries to walk to a point, and says whether it was reached: for proving that something is in the way.</summary>
    public bool TryWalk(float x, float z, float seconds = 6f) => _bot.WalkTo(x, z, seconds: seconds);

    /// <summary>
    /// Goes through one of the quay's three gates from its west side (R29): up to the reader on the pier,
    /// the card held to it, a moment for the gate to slide, and through.
    /// </summary>
    public void ThroughGate(int gate)
    {
        float x = SilverSight.Sim.Levels.Shipyard.FenceX[gate];
        int reader = Enumerable.Range(0, sim.Level.Def.Devices.Count).First(i => sim.Level.Def.Devices[i].Id == SilverSight.Sim.Levels.Shipyard.GateReaders[gate]);
        Walk((x - 1.1f, 39.6f));
        UseAt(x - 0.03f, 39.1f, 4f, () => sim.Devices.Status[reader].Opened, height: 1.3f);
        Wait(1.6f);
        Walk((x - 1.6f, 41f), (x + 2.4f, 41f));
    }

    public void Wait(float seconds, Func<bool>? until = null)
    {
        for (int i = 0; i < seconds * 60f && until?.Invoke() != true; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }
    }

    /// <summary>Brings a carried weapon to hand, by its id, and waits for it to be ready.</summary>
    public void Take(string weapon)
    {
        int slot = sim.Weapons.SlotOf(weapon);
        Assert.True(slot >= 0, $"Not carrying '{weapon}'.");
        sim.Step(PlayerCommand.Idle with { SelectWeapon = slot + 1 }, Step);
        Wait(2f, () => sim.Weapons.CurrentIndex == slot && sim.Weapons.Phase == WeaponPhase.Ready);
        Assert.Equal(weapon, sim.Weapons.Current?.Definition.Id);
    }

    /// <summary>Turns the view until it points at a place, holding some buttons the while.</summary>
    public void Face(Vector3 target, CommandButtons hold = CommandButtons.None)
    {
        for (int i = 0; i < 400; i++)
        {
            Vector3 to = Vector3.Normalize(target - sim.ViewEye);
            float yawOff = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - sim.Player.Yaw, MathF.Tau);
            float pitchOff = MathF.Asin(Math.Clamp(to.Y, -1f, 1f)) - sim.Player.Pitch;
            if (MathF.Abs(yawOff) < 0.0004f && MathF.Abs(pitchOff) < 0.0004f)
            {
                return;
            }

            sim.Step(new PlayerCommand(Vector2.Zero, Math.Clamp(yawOff, -0.2f, 0.2f), Math.Clamp(pitchOff, -0.2f, 0.2f), hold), Step);
        }

        Assert.Fail($"Could not turn to face {target} from {sim.ViewEye}: yaw {sim.Player.Yaw}, pitch {sim.Player.Pitch}.");
    }

    /// <summary>Aims down the sight at a place and fires once. Returns once the round has gone.</summary>
    public void Shoot(Vector3 target)
    {
        Wait(2f, () => sim.Weapons.Phase == WeaponPhase.Ready);
        Face(target, CommandButtons.Aim);
        for (int i = 0; i < 20; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Aim }, Step);
        }

        Face(target, CommandButtons.Aim);
        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Aim | CommandButtons.Fire }, Step);
        for (int i = 0; i < 6; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Aim }, Step);
        }
    }

    /// <summary>How far above a standing man's feet his head is aimed at, in metres.</summary>
    public const float HeadHeight = 1.69f;

    /// <summary>
    /// Shoots a standing figure through the head, where one round is enough on any clearance, and says
    /// whether it went down.
    /// </summary>
    public bool Drop(int figure)
    {
        Shoot(sim.Figures.States[figure].Position + Vector3.UnitY * HeadHeight);
        Wait(0.3f);
        return sim.Figures.States[figure].IsDown;
    }

    /// <summary>Waits for the thunder to begin, as a player counts from the flash.</summary>
    public void WaitForThunder()
    {
        Wait(60f, () => sim.Thunder);
        Assert.True(sim.Thunder, "No thunder in a minute.");
    }

    /// <summary>Waits for a moment with no thunder, and none about to start.</summary>
    public void WaitForQuiet()
    {
        Wait(60f, () => !sim.Thunder && sim.ThunderIn == 0f && sim.LightningNow is false);
    }

    /// <summary>Turns to face a plan point at chest height, then holds Use until a condition holds or time runs out.</summary>
    public void UseAt(float x, float z, float seconds, Func<bool> until, float height = 1f)
    {
        Face(new Vector3(x, sim.Player.Position.Y + height, z));
        for (int i = 0; i < seconds * 60f && !until(); i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Use }, Step);
        }

        sim.Step(PlayerCommand.Idle, Step);
        Assert.True(until(), $"Use at ({x}, {z}) did nothing in {seconds} s, from {sim.Player.Position} in {Room}. Prompt: '{sim.Devices.Prompt.Text}'.");
    }
}
