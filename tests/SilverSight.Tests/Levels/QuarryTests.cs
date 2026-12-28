using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Levels;

/// <summary>QUARRY's ground, its relay, and what the bearings bring (R48).</summary>
public sealed class QuarryTests
{
    private const float Step = 1f / 60f;

    /// <summary>In front of the three switches, facing the cabin.</summary>
    private static readonly Vector3 AtTheRelay = new(90.8f, 0f, 68.8f);

    private static Level Build()
    {
        List<string> problems = [];
        Level level = Bays.BuildRig(Quarry.Bay, RigTime.Day, -1, problems);
        Assert.Empty(problems);
        return level;
    }

    private static GameSim At(Vector3 at, float yaw = 180f, string clearance = "covert", bool alone = true)
    {
        // Alone, but for the men in the helicopters: a sentry only hidden would still shoot.
        Level level = Build();
        level = alone ? Level.Build(level.Def with { Figures = [.. level.Def.Figures.Where(figure => figure.Guard is not { Wave: 0 })] }) : level;
        return Bays.NewSimAt(level, Quarry.Bay, Difficulty.Find(clearance), at, yaw * MathF.PI / 180f);
    }

    private static List<string> Run(GameSim sim, float seconds, CommandButtons hold = CommandButtons.None)
    {
        List<string> said = [];
        for (float t = 0f; t < seconds; t += Step)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = hold }, Step);
            said.AddRange(sim.Messages);
            sim.Messages.Clear();
        }

        return said;
    }

    private static void Throw(GameSim sim, string id)
    {
        ButtonDef button = sim.Level.Def.Buttons.Single(one => one.Id == id);
        sim.Player.Place(sim.Level, new Vector3(button.Position.X, 0f, AtTheRelay.Z), MathF.PI);
        Run(sim, 0.1f);
        Run(sim, 0.05f, CommandButtons.Use);
        Run(sim, 0.1f);
    }

    private static void Copy(GameSim sim)
    {
        foreach (string id in (string[])[Quarry.Green, Quarry.Blue, Quarry.Red, Quarry.Green])
        {
            Throw(sim, id);
        }

        Assert.Equal(4, sim.HackStepsDone);
        sim.Player.Place(sim.Level, new Vector3(94.6f, 0f, AtTheRelay.Z), MathF.PI);
        Run(sim, 0.1f);
        Run(sim, 5.5f, CommandButtons.Use);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("bearings"));
    }

    [Fact]
    public void EveryPieceOfGroundIsWhereItShouldBe_AndTheRoadGoesAllTheWayDown()
    {
        Level level = Build();
        Assert.Equal(Quarry.RimY, level.Rooms[level.RoomIndex("rim.s")].Def.FloorY);
        Assert.Equal(0f, level.Rooms[level.RoomIndex("floor")].Def.FloorY);
        foreach ((string ramp, float head, float foot) in ((string, float, float)[])
            [("high.s.ramp", Quarry.RimY, Quarry.HighY), ("middle.n.ramp", Quarry.HighY, Quarry.MiddleY), ("low.s.ramp", Quarry.MiddleY, Quarry.LowY), ("floor.ramp", Quarry.LowY, 0f)])
        {
            Room[] pieces = [.. level.Rooms.Where(room => room.Def.Id.StartsWith(ramp + ".", StringComparison.Ordinal))];
            float[] heights = [.. pieces.SelectMany(room => room.Def.Outline.Select(room.FloorAt))];
            Assert.Equal(head, heights.Max(), 2);
            Assert.Equal(foot, heights.Min(), 2);
        }
    }

    [Fact]
    public void AfterAWrongSwitch_TheColourIsSaidAgain_AndASecondPressOfARightOneIsNoMistake()
    {
        GameSim sim = At(AtTheRelay);
        Run(sim, 1f);
        Throw(sim, Quarry.Green);
        Throw(sim, Quarry.Green);
        Assert.True(sim.HackOn);
        Assert.Equal(1, sim.HackStepsDone);
        Throw(sim, Quarry.Red);
        Assert.False(sim.HackOn);
        Assert.Contains(Run(sim, 9f), line => line.Contains("BLUE. HE WAS VERY CLEAR"));
    }

    [Fact]
    public void PembertonTapsAtLength_BeforeHeIsPutIntoWords()
    {
        GameSim sim = At(AtTheRelay);
        int taps = 0;
        for (float t = 0f; t < 3f; t += Step)
        {
            sim.Step(PlayerCommand.Idle, Step);
            taps += sim.Events.Count(happened => happened.Kind == SimEventKind.RadioTap);
            sim.Events.Clear();
        }

        Assert.Equal(4, taps);
    }

    [Fact]
    public void TheMissionEndsAtTheTruck_NotAtTheFarEndOfTheRim()
    {
        GameSim sim = At(AtTheRelay, clearance: "agent");
        Run(sim, 1f);
        Copy(sim);
        sim.Player.Place(sim.Level, new Vector3(8f, Quarry.RimY, 115f), 0f);
        Run(sim, 0.5f);
        Assert.Equal(MissionOutcome.Playing, sim.Mission.Outcome);
        sim.Player.Place(sim.Level, new Vector3(8f, Quarry.RimY, 62f), 0f);
        Run(sim, 0.5f);
        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);
    }

    [Fact]
    public void TheAlarmBringsTheNearestThree_AndLeavesTheRestAtTheirPosts()
    {
        GameSim sim = At(new Vector3(155f, Quarry.RimY, 20f), alone: false);
        Run(sim, 0.5f);
        sim.Guards.RaiseAlarmAt(AtTheRelay, sim.Level.RoomIndex("floor"), []);
        sim.Guards.SendNearest(3, AtTheRelay, sim.Level.RoomIndex("floor"));
        Assert.Equal(3, sim.Guards.All.Count(guard => guard.Mind == GuardMind.Investigate));
        Assert.Contains(sim.Guards.All, guard => guard.Mind is GuardMind.Post or GuardMind.Patrol);
    }

    [Fact]
    public void CaughtOnTheWayDown_TheAlarmAndTheFirstHelicopterComeEarly_AndNothingFails()
    {
        GameSim sim = At(new Vector3(94f, 0f, 56f), clearance: "agent", alone: false);
        for (float t = 0f; t < 60f && sim.HelicopterDoing(0) == HelicopterStage.Waiting; t += Step)
        {
            sim.Vitals.Heal(100f);
            Run(sim, Step / 2f);
        }

        Assert.True(sim.Guards.AlarmOn);
        Assert.Equal(HelicopterStage.Coming, sim.HelicopterDoing(0));
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("bearings"));
        Assert.Equal(MissionOutcome.Playing, sim.Mission.Outcome);
    }

    [Fact]
    public void WithBothRocketsGone_TheHelicopterObjectiveSaysSo_AndFails()
    {
        GameSim sim = At(new Vector3(24.2f, Quarry.MiddleY, 63f));
        Run(sim, 1.5f);
        sim.Player.Place(sim.Level, new Vector3(28f, Quarry.MiddleY, 40f), 0f);
        sim.Step(PlayerCommand.Idle with { SelectWeapon = sim.Weapons.SlotOf("anvil") + 1 }, Step);
        Run(sim, 2f);
        for (float t = 0f; t < 25f && sim.RocketsFired < 2; t += 0.1f)
        {
            Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("helicopter"));
            Run(sim, 0.05f, CommandButtons.Fire);
            Run(sim, 0.05f);
        }

        Assert.Equal(2, sim.RocketsFired);
        Run(sim, 5f);
        Assert.Equal(ObjectiveState.Failed, sim.Mission.StateOf("helicopter"));
        Assert.Contains(GameSim.NoRocketsLeft, sim.Mission.FailedBecause);
    }

    [Theory]
    [InlineData("agent")]
    [InlineData("covert")]
    public void TakingTheLauncher_IsRemarkedOnAtEveryClearance_AndTheStoreIsNotOfferedAfter(string clearance)
    {
        GameSim sim = At(new Vector3(24.2f, Quarry.MiddleY, 63f), clearance: clearance);
        List<string> said = Run(sim, 12f);
        Assert.Contains(said, line => line.Contains("OH, AN ANVIL"));
        sim.Player.Place(sim.Level, new Vector3(13f, Quarry.HighY, 60f), 0f);
        Assert.DoesNotContain(Run(sim, 12f), line => line.Contains("BLASTING STORE") || line.Contains("BANG IN IT"));
    }

    [Fact]
    public void TheConveyorCanBeWalkedUp()
    {
        GameSim sim = At(new Vector3(98f, 0f, 79.2f), -90f);
        for (float t = 0f; t < 12f && sim.Player.Position.Y < Quarry.LowY - 0.05f; t += Step)
        {
            sim.Step(new PlayerCommand(new Vector2(0f, 1f), 0f, 0f, CommandButtons.None), Step);
        }

        Assert.InRange(sim.Player.Position.Y, Quarry.LowY - 0.05f, Quarry.LowY + 0.1f);
    }

    [Fact]
    public void PembertonTaps_AndTheSwitchesGoInTheOrderHeGives()
    {
        GameSim sim = At(AtTheRelay);
        Assert.Contains(Run(sim, 9f), line => line.Contains("THE GREEN ONE"));
        Assert.True(sim.HackOn);

        // A wrong one costs a little time and nothing else.
        Throw(sim, Quarry.Red);
        Assert.False(sim.HackOn);
        Assert.Equal(0, sim.HackStepsDone);
        Throw(sim, Quarry.Green);
        Assert.Equal(0, sim.HackStepsDone);
        Run(sim, 5f);
        Assert.True(sim.HackOn);
        Assert.Equal(MissionOutcome.Playing, sim.Mission.Outcome);

        Copy(sim);
        Assert.True(sim.Guards.AlarmOn);
    }

    [Fact]
    public void TheCopierWaitsForTheSwitches()
    {
        GameSim sim = At(new Vector3(94.6f, 0f, AtTheRelay.Z));
        Run(sim, 6f, CommandButtons.Use);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("bearings"));
        Assert.False(sim.Guards.AlarmOn);
    }

    [Fact]
    public void TheBearingsBringBothHelicopters_OneAfterTheOther_AndEveryManLands()
    {
        GameSim sim = At(AtTheRelay);
        Run(sim, 1f);
        Copy(sim);

        // Out of the way, where nobody comes down.
        sim.Player.Place(sim.Level, new Vector3(155f, Quarry.RimY, 20f), 0f);
        bool together = false;
        for (float t = 0f; t < 90f && sim.HelicopterDoing(1) != HelicopterStage.Left; t += Step)
        {
            sim.Vitals.Heal(100f);
            Run(sim, Step / 2f);
            together |= Flying(sim, 0) && Flying(sim, 1);
        }

        Assert.False(together);
        Assert.Equal(HelicopterStage.Left, sim.HelicopterDoing(0));
        Assert.Equal(HelicopterStage.Left, sim.HelicopterDoing(1));
        Assert.All(sim.Guards.All.Where(guard => guard.Wave > 0), guard =>
        {
            Assert.False(sim.Figures.States[guard.Figure].Absent);
            Assert.Equal(DropStage.None, guard.Drop);
        });
        Assert.Equal(ObjectiveState.Failed, sim.Mission.StateOf("helicopter"));
    }

    [Theory]
    [InlineData("agent")]
    [InlineData("secret")]
    [InlineData("covert")]
    public void TheTruckIsNoUseBeforeTheBearings_AndEndsItAfter(string clearance)
    {
        Vector3 truck = new(7f, Quarry.RimY, 60f);
        GameSim early = At(truck, clearance: clearance);
        Run(early, 1f);
        Assert.Equal(MissionOutcome.Playing, early.Mission.Outcome);

        GameSim sim = At(AtTheRelay, clearance: clearance);
        Run(sim, 1f);
        Copy(sim);
        sim.Player.Place(sim.Level, truck, 0f);
        Run(sim, 0.5f);

        // What the clearance asks for besides is still to do on the higher two.
        Assert.Equal(clearance == "agent" ? MissionOutcome.Complete : MissionOutcome.Playing, sim.Mission.Outcome);
    }

    [Fact]
    public void ARocketFromTheStore_BringsTheFirstOneDown_OnEmptyGround()
    {
        GameSim sim = At(new Vector3(24.2f, Quarry.MiddleY, 63f));
        Run(sim, 1.5f);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("launcher"));
        int slot = sim.Weapons.SlotOf("anvil");
        Assert.True(slot >= 0);
        sim.Player.Place(sim.Level, AtTheRelay, MathF.PI);
        Copy(sim);
        sim.Player.Place(sim.Level, new Vector3(130f, Quarry.MiddleY, 50f), 0f);
        sim.Step(PlayerCommand.Idle with { SelectWeapon = slot + 1 }, Step);
        for (float t = 0f; t < 30f && sim.HelicopterDoing(0) != HelicopterStage.Hovering; t += Step)
        {
            Run(sim, Step / 2f);
        }

        Vector3 to = Vector3.Normalize(sim.HelicopterAt(0) - sim.Player.Eye);
        sim.Step(new PlayerCommand(Vector2.Zero, MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - sim.Player.Yaw, MathF.Tau), MathF.Asin(to.Y) - sim.Player.Pitch, CommandButtons.None), Step);
        Run(sim, 0.05f, CommandButtons.Fire);
        Run(sim, 6f);
        Assert.Equal(1, sim.HelicoptersDowned);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("helicopter"));
        Assert.DoesNotContain(Run(sim, 12f), line => line.Contains("IF YOU HAPPEN TO HAVE AN ANVIL"));
        Assert.Equal(HelicopterStage.Down, sim.HelicopterDoing(0));
        Assert.False(sim.PlayerDead);
    }

    [Theory]
    [InlineData(113.4f, 64.35f, -90f, 0f, 6f)]
    [InlineData(125.4f, 70.35f, -90f, 6f, 12f)]
    [InlineData(22.6f, 78.35f, 90f, 12f, 18f)]
    [InlineData(10.6f, 88.35f, 90f, 18f, 24f)]
    public void EveryLadder_GoesUpABench(float x, float z, float yaw, float foot, float head)
    {
        GameSim sim = At(new Vector3(x, foot, z), yaw);
        for (float t = 0f; t < 12f && sim.Player.Position.Y < head - 0.05f; t += Step)
        {
            sim.Step(new PlayerCommand(new Vector2(0f, 1f), 0f, 0f, CommandButtons.None), Step);
        }

        Assert.InRange(sim.Player.Position.Y, head - 0.05f, head + 0.3f);
    }

    [Fact]
    public void AChargeAtTheRelay_TakesItOffTheAir()
    {
        GameSim sim = At(new Vector3(98f, 0f, 70f), clearance: "secret");
        sim.Devices.Give(ItemKind.Charge);
        sim.Player.Place(sim.Level, new Vector3(98.1f, 0f, 70.9f), 65f * MathF.PI / 180f + MathF.PI / 2f);
        for (float t = 0f; t < 8f && sim.Devices.ChargesWaiting == 0; t += Step)
        {
            Vector3 to = new Vector3(97.06f, 1.1f, 71.4f) - sim.Player.Eye;
            sim.Step(new PlayerCommand(Vector2.Zero, MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - sim.Player.Yaw, MathF.Tau), MathF.Atan2(to.Y, new Vector2(to.X, to.Z).Length()) - sim.Player.Pitch, t < 0.2f ? CommandButtons.None : CommandButtons.Use), Step);
        }

        sim.Player.Place(sim.Level, new Vector3(60f, 0f, 55f), 0f);
        Run(sim, 12f);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("relay"));
    }

    [Theory]
    [InlineData(18f, true)]
    [InlineData(26f, false)]
    public void TheDustHidesWhoeverKeepsTheirDistance(float metres, bool madeOut)
    {
        // One man on the high bench, looking east along it.
        Level level = Build();
        FigureDef man = level.Def.Figures.Single(figure => figure.Id == "high.3") with { YawDegrees = -90f };
        level = Level.Build(level.Def with { Figures = [man] });
        GameSim sim = Bays.NewSimAt(level, Quarry.Bay, Difficulty.CovertAgent, man.Position + new Vector3(metres, 0f, 0f), 0f);
        Run(sim, 5f);
        Assert.Equal(madeOut, sim.Guards.All.Any(guard => guard.HasSpotted));
    }

    [Fact]
    public void BeingStoodSomewhereLower_IsNotAFall()
    {
        GameSim sim = At(new Vector3(155f, Quarry.RimY, 20f));
        Run(sim, 0.5f);
        float before = sim.Vitals.Health;
        sim.Player.Place(sim.Level, AtTheRelay, MathF.PI);
        Run(sim, 0.5f);
        Assert.Equal(before, sim.Vitals.Health);
        Assert.False(sim.PlayerDead);
    }

    [Fact]
    public void NobodyIsLookingAtYouAsYouArrive()
    {
        GameSim sim = Bays.NewSim(Build(), Quarry.Bay, Difficulty.Find("covert"));
        Run(sim, 8f);
        Assert.False(sim.Guards.Hunting);
        Assert.False(sim.PlayerDead);
    }

    private static bool Flying(GameSim sim, int index) => sim.HelicopterDoing(index) is HelicopterStage.Coming or HelicopterStage.Hovering;
}
