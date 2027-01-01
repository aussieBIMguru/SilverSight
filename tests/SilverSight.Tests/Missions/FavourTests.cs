using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Player;
using SilverSight.Sim.World;
using SilverSight.Tests.Actors;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Missions;

/// <summary>Favours called in from a partner (R63, D-652): look, press, and one is done; or the reason why not, and it is kept.</summary>
public class FavourTests
{
    private static readonly PlayerCommand Call = PlayerCommand.Idle with { Buttons = CommandButtons.Favour };

    /// <summary>A hall with a man 12 m ahead of the player, who looks east at his chest.</summary>
    private static GameSim Hall(FavoursDef favours, Action<LevelBuilder>? extras = null, Difficulty? difficulty = null)
    {
        Level level = GuardWorld.Hall(b =>
        {
            b.Guard("man", "hall", new Vector3(17f, 0f, 5f), -90f, Soldier());
            extras?.Invoke(b);
            b.Mission = new MissionDef("TEST") { Favours = favours, DroneGuns = b.Mission?.DroneGuns ?? [] };
        });
        GameSim sim = Start(level, new Vector3(5f, 0f, 5f), yawDegrees: -90f, difficulty: difficulty);
        sim.Guards.Frozen = true;
        return sim;
    }

    private static void LookAt(GameSim sim, Vector3 point)
    {
        Vector3 to = Vector3.Normalize(point - sim.Player.Eye);
        float yaw = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - sim.Player.Yaw, MathF.Tau);
        sim.Step(PlayerCommand.Idle with { LookYaw = yaw, LookPitch = MathF.Asin(to.Y) - sim.Player.Pitch }, Step);
    }

    private static Vector3 ChestOf(GameSim sim, int guard) => Body(sim, guard).Position + Vector3.UnitY * 1.2f;

    /// <summary>Holds the key, points at a favour on the wheel by its place on it, and lets go.</summary>
    private static void Ask(GameSim sim, int which = 0)
    {
        sim.Step(Call, Step);
        sim.Step(Pointing(sim, which, Call.Buttons), Step);
        Run(sim, GameSim.FavourTapSeconds + 0.05f, Call);
        Run(sim, Step);
    }

    private static PlayerCommand Pointing(GameSim sim, int which, CommandButtons buttons)
    {
        float angle = which * MathF.Tau / sim.Level.Def.Mission!.Favours!.Kinds.Length;
        return PlayerCommand.Idle with { Buttons = buttons, LookYaw = -MathF.Sin(angle) * 0.06f, LookPitch = MathF.Cos(angle) * 0.06f };
    }

    [Theory]
    [InlineData(0, 4)]
    [InlineData(1, 3)]
    [InlineData(2, 2)]
    public void ThereAreFewerAtEachClearance(int rank, int expected) =>
        Assert.Equal(expected, Hall(new FavoursDef(Favour.Shot), difficulty: Difficulty.All[rank]).FavoursLeft);

    [Fact]
    public void OneShot_TakesTheManLookedAt_AfterItsTune_AndIsCounted()
    {
        GameSim sim = Hall(new FavoursDef(Favour.Shot), b => b.Guard("other", "hall", new Vector3(17f, 0f, 8f), -90f, Soldier()));
        LookAt(sim, ChestOf(sim, 0));
        Ask(sim);
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.FavourAsked);
        Assert.False(Body(sim, 0).IsDown);
        Run(sim, 1.3f);
        Assert.True(Body(sim, 0).IsDown);
        Assert.False(Body(sim, 1).IsDown);
        Assert.Equal(2, sim.FavoursLeft);
    }

    [Fact]
    public void ThreeShots_TakeHisNeighboursToo_ButNobodyTheMissionNeeds()
    {
        GameSim sim = Hall(new FavoursDef(Favour.ThreeShots) { Never = ["needed"] }, b =>
        {
            b.Guard("needed", "hall", new Vector3(17f, 0f, 6.5f), -90f, Soldier());
            b.Guard("second", "hall", new Vector3(18f, 0f, 3f), -90f, Soldier());
            b.Guard("third", "hall", new Vector3(18f, 0f, 8f), -90f, Soldier());
            b.Guard("fourth", "hall", new Vector3(26f, 0f, 8f), -90f, Soldier());
        });
        LookAt(sim, ChestOf(sim, 0));
        Ask(sim);
        Run(sim, 1.3f);
        Assert.Equal([true, false, true, true, false], Enumerable.Range(0, 5).Select(guard => Body(sim, guard).IsDown));
    }

    [Fact]
    public void AskedForWhatItCantDo_ItSaysWhy_AndIsKept()
    {
        GameSim sim = Hall(new FavoursDef(Favour.Shot) { Never = ["man"] });
        LookAt(sim, new Vector3(5f, 1.5f, 0f));
        Ask(sim);
        Run(sim, 1.5f);
        Assert.Contains(sim.Messages, m => m.StartsWith("RADIO: ", StringComparison.Ordinal));
        LookAt(sim, ChestOf(sim, 0));
        Ask(sim);
        Run(sim, 1.5f);
        Assert.False(Body(sim, 0).IsDown);
        Assert.Equal(3, sim.FavoursLeft);
    }

    [Fact]
    public void AManAlreadyDownWhenItLands_CostsNothing()
    {
        GameSim sim = Hall(new FavoursDef(Favour.Shot));
        LookAt(sim, ChestOf(sim, 0));
        Ask(sim);
        sim.Figures.KnockOut(0, sim.Seconds, null);
        Run(sim, 1.5f);
        Assert.Equal(3, sim.FavoursLeft);
    }

    [Fact]
    public void TheNextHasToWait_AndWhenTheyAreGoneTheyAreGone()
    {
        GameSim sim = Hall(new FavoursDef(Favour.Smoke) { Counts = [2, 2, 2], WaitSeconds = 3f });
        LookAt(sim, new Vector3(39f, 1.5f, 2f));
        Ask(sim);
        Run(sim, 1.5f);
        Ask(sim);
        Assert.Contains("NOT YET", sim.Messages);
        Assert.Equal(1, sim.FavoursLeft);
        Run(sim, 3f);
        Ask(sim);
        Run(sim, 5f);
        Assert.Equal(0, sim.FavoursLeft);
        Ask(sim);
        Assert.Contains("NO FAVOURS LEFT", sim.Messages);
    }

    [Fact]
    public void Held_TheWheelIsPointedAt_WithTheViewStill_AndLettingGoAsks()
    {
        GameSim sim = Hall(new FavoursDef(Favour.Shot, Favour.Lights, Favour.Smoke));
        LookAt(sim, ChestOf(sim, 0));
        (float yaw, float pitch) = (sim.Player.Yaw, sim.Player.Pitch);
        sim.Step(Call, Step);
        Assert.True(sim.FavourWheelOpen);
        Assert.Equal(-1, sim.FavourPicked);
        for (int which = 0; which < 3; which++)
        {
            // Each from wherever the one before left the pointer.
            sim.Step(Pointing(sim, which, Call.Buttons), Step);
            sim.Step(Pointing(sim, which, Call.Buttons), Step);
            sim.Step(Pointing(sim, which, Call.Buttons), Step);
            Assert.Equal(which, sim.FavourPicked);
        }

        Run(sim, GameSim.FavourTapSeconds, Call);
        Run(sim, 1.4f);
        Assert.False(sim.FavourWheelOpen);
        Assert.Equal((yaw, pitch), (sim.Player.Yaw, sim.Player.Pitch));
        Assert.True(sim.State.SmokeHides(0));
        Assert.False(Body(sim, 0).IsDown);
    }

    [Theory]
    [InlineData(CommandButtons.Fire, true)]
    [InlineData(CommandButtons.Favour, true)]
    [InlineData(CommandButtons.Aim, false)]
    public void Tapped_TheWheelStaysUp_UntilTheTriggerOrTheKeyAsks_OrAimPutsItAway(CommandButtons button, bool asks)
    {
        GameSim sim = Hall(new FavoursDef(Favour.Shot, Favour.Smoke));
        TakeInHand(sim, "wren9");
        Run(sim, 1.5f);
        LookAt(sim, ChestOf(sim, 0));
        int rounds = sim.Weapons.Current!.Magazine;
        sim.Step(Call, Step);
        Run(sim, 1f);
        Assert.True(sim.FavourWheelOpen);
        sim.Step(Pointing(sim, 0, CommandButtons.None), Step);
        Run(sim, 0.3f, PlayerCommand.Idle with { Buttons = button });
        Assert.False(sim.FavourWheelOpen);
        Assert.Equal(rounds, sim.Weapons.Current!.Magazine);
        Assert.Equal(0f, sim.Aim.Zoom);
        Assert.Equal(asks, sim.Events.Any(e => e.Kind == SimEventKind.FavourAsked));
    }

    [Fact]
    public void LetGoWithNothingPickedOut_NothingIsAsked()
    {
        GameSim sim = Hall(new FavoursDef(Favour.Shot));
        LookAt(sim, ChestOf(sim, 0));
        Run(sim, 0.6f, Call);
        Run(sim, 1.5f);
        Assert.False(sim.FavourWheelOpen);
        Assert.Equal(3, sim.FavoursLeft);
        Assert.Empty(sim.Messages);
    }

    [Fact]
    public void TheLastLampBrokenWhileItWasOnItsWay_CostsNothing()
    {
        GameSim sim = Hall(new FavoursDef(Favour.Lights), b => b.Lamp("only", "hall", new Vector3(20f, 3.9f, 5f), Vector3.One, 8f));
        LookAt(sim, new Vector3(39f, 1.5f, 2f));
        Ask(sim);
        sim.BreakLamp(0);
        Run(sim, 1.5f);
        Assert.Equal(3, sim.FavoursLeft);
    }

    [Fact]
    public void TheLightsGoOut_AndComeBack_ButABrokenLampDoesNot()
    {
        GameSim sim = Hall(new FavoursDef(Favour.Lights), b =>
        {
            b.Lamp("good", "hall", new Vector3(20f, 3.9f, 5f), Vector3.One, 8f);
            b.Lamp("broken", "hall", new Vector3(30f, 3.9f, 5f), Vector3.One, 8f);
        });
        sim.BreakLamp(1);
        LookAt(sim, new Vector3(39f, 1.5f, 2f));
        Ask(sim);
        Run(sim, 1.5f);
        Assert.False(sim.State.LampLit[0]);
        Assert.True(sim.State.AmbientShare[0] < 1f);
        Run(sim, GameSim.LightsOutSeconds);
        Assert.True(sim.State.LampLit[0]);
        Assert.False(sim.State.LampLit[1]);
        Assert.Equal(1f, sim.State.AmbientShare[0]);
    }

    [Fact]
    public void ACameraGoesBlind_AndComesBack()
    {
        Vector3 at = new(30f, 2.7f, 5f);
        GameSim sim = Hall(new FavoursDef(Favour.Camera), b => b.Device(new DeviceDef { Id = "cam", Room = "hall", Position = at, Kind = DeviceKind.Camera, YawDegrees = 90f, RangeMetres = 9f }));
        LookAt(sim, at);
        Ask(sim);
        Run(sim, 1.5f);
        Assert.Equal(DeviceState.Jammed, sim.Devices.Status[0].State);
        Run(sim, GameSim.CameraBlindSeconds);
        Assert.Equal(DeviceState.Working, sim.Devices.Status[0].State);
    }

    [Fact]
    public void ADoorIsLocked_AndUnlocksItself()
    {
        Level level = TwoHalls(new DoorDef(DoorKind.Swing, "door_wood"), b => b.Mission = new MissionDef("TEST") { Favours = new FavoursDef(Favour.Lock) });
        GameSim sim = Start(level, new Vector3(9f, 0f, 5f), yawDegrees: -90f);
        Ask(sim);
        Run(sim, 1.5f);
        Assert.True(sim.State.DoorBarred[0]);
        Run(sim, GameSim.DoorLockedSeconds);
        Assert.False(sim.State.DoorBarred[0]);
    }

    [Fact]
    public void ATelephoneDrawsTheNearestMan()
    {
        Vector3 telephone = new(35f, 1f, 5f);
        GameSim sim = Hall(new FavoursDef(Favour.Telephone) { Telephones = [telephone] });
        LookAt(sim, telephone);
        Ask(sim);
        sim.Guards.Frozen = false;
        Run(sim, 1.3f);
        Assert.True(Vector3.Distance(sim.Guards.All[0].Interest, telephone) < 0.1f);
        Assert.True(RunUntil(sim, () => sim.Guards.All[0].Mind == GuardMind.Investigate, 3f) > 0f);
    }

    [Fact]
    public void ADroneGunIsOurs_ForAWhile()
    {
        Vector3 pivot = new(30f, 1.5f, 5f);
        GameSim sim = Hall(new FavoursDef(Favour.DroneGun), b => b.Mission = new MissionDef("GUN") { DroneGuns = [new DroneGunDef("gun", "hall", pivot) { RestYawDegrees = 90f, RangeMetres = 30f }] });
        sim.Guards.Frozen = true;
        Assert.True(RunUntil(sim, () => sim.DroneGuns[0].Stage is not (DroneGunStage.Hidden or DroneGunStage.Emerging), 5f) > 0f);
        LookAt(sim, pivot);
        Ask(sim);
        Run(sim, 1.5f);
        Assert.True(sim.DroneGuns[0].Friend);
        Run(sim, GameSim.GunOursSeconds);
        Assert.False(sim.DroneGuns[0].Friend);
    }

    [Fact]
    public void WithNoPartner_TheKeyDoesNothing()
    {
        GameSim sim = Start(GuardWorld.Hall(_ => { }), new Vector3(5f, 0f, 5f));
        Run(sim, 1f, Call);
        Run(sim, 0.5f);
        Assert.Equal(-1, sim.FavoursLeft);
        Assert.False(sim.FavourWheelOpen);
        Assert.Empty(sim.Messages);
    }
}
