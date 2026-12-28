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
        sim.Explode(new Vector3(98f, 0.6f, 72f), 3f, 500f, planted: true);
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
    public void CaughtOnTheWayDown_MenComeOutOfTheTunnels_NoHelicopterDoes_AndNothingFails()
    {
        GameSim sim = At(new Vector3(94f, 0f, 56f), clearance: "agent", alone: false);
        for (float t = 0f; t < 60f && sim.MouthMenSent == 0; t += Step)
        {
            sim.Vitals.Heal(100f);
            Run(sim, Step / 2f);
        }

        Assert.True(sim.Guards.AlarmOn);
        Assert.True(sim.MouthMenSent > 0);
        for (int i = 0; i < 200; i++)
        {
            sim.Vitals.Heal(100f);
            Run(sim, 0.1f);
        }

        Assert.Equal(HelicopterStage.Waiting, sim.HelicopterDoing(0));
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("bearings"));
        Assert.Equal(MissionOutcome.Playing, sim.Mission.Outcome);
    }

    [Fact]
    public void ThereAreFiveRockets_AndWithThemGoneAHelicopterCanStillBeBroughtDown()
    {
        GameSim sim = At(new Vector3(24.2f, Quarry.MiddleY, 63f));
        Run(sim, 1.5f);
        SilverSight.Sim.Weapons.WeaponSlot anvil = sim.Weapons.Slots[sim.Weapons.SlotOf("anvil")];
        Assert.Equal(5, anvil.Magazine + anvil.Reserve);
        sim.Player.Place(sim.Level, new Vector3(28f, Quarry.MiddleY, 40f), 0f);
        sim.Step(PlayerCommand.Idle with { SelectWeapon = sim.Weapons.SlotOf("anvil") + 1 }, Step);
        Run(sim, 2f);
        for (float t = 0f; t < 40f && sim.RocketsFired < 5; t += 0.1f)
        {
            Run(sim, 0.05f, CommandButtons.Fire);
            Run(sim, 0.05f);
        }

        Assert.Equal(5, sim.RocketsFired);
        Run(sim, 5f);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("helicopter"));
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
    public void TheBearingsBringThreeHelicopters_OneAfterTheOther_EveryManLands_AndEachStaysToFight()
    {
        GameSim sim = At(AtTheRelay);
        Run(sim, 1f);
        Copy(sim);

        // On the high bench, where all three will come.
        sim.Player.Place(sim.Level, new Vector3(144f, Quarry.HighY, 30f), 0f);
        for (int craft = 0; craft < 3; craft++)
        {
            for (float t = 0f; t < 60f && sim.HelicopterDoing(craft) != HelicopterStage.Attacking; t += Step)
            {
                sim.Vitals.Heal(100f);
                Run(sim, Step / 2f);
                Assert.All(Enumerable.Range(craft + 1, 2 - craft), later => Assert.Equal(HelicopterStage.Waiting, sim.HelicopterDoing(later)));
            }

            Assert.Equal(HelicopterStage.Attacking, sim.HelicopterDoing(craft));

            // It is there for good: it is still there half a minute on, and has been firing.
            for (float t = 0f; t < 30f; t += Step)
            {
                sim.Vitals.Heal(100f);
                Run(sim, Step / 2f);
            }

            Assert.Equal(HelicopterStage.Attacking, sim.HelicopterDoing(craft));
            Assert.True(sim.CrewOf(craft)!.Shots > 20, $"Helicopter {craft + 1} fired {sim.CrewOf(craft)!.Shots} rounds in half a minute.");
            ShootThePilotOf(sim, craft);
            Assert.Equal(craft + 1, sim.HelicoptersDowned);
        }

        Assert.All(sim.Guards.All.Where(guard => guard.Wave is >= Quarry.FirstLot and <= Quarry.ThirdLot), guard =>
        {
            Assert.False(sim.Figures.States[guard.Figure].Absent);
            Assert.Equal(DropStage.None, guard.Drop);
        });
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("helicopter"));
    }

    /// <summary>Points the player's own gun at the pilot, and keeps firing until it falls.</summary>
    private static void ShootThePilotOf(GameSim sim, int craft)
    {
        sim.Step(PlayerCommand.Idle with { SelectWeapon = sim.Weapons.SlotOf("krieg") + 1 }, Step);
        for (float t = 0f; t < 30f && sim.HelicopterDoing(craft) == HelicopterStage.Attacking; t += Step)
        {
            sim.Vitals.Heal(100f);
            Vector3 to = Vector3.Normalize(sim.HelicopterPoint(craft, GameSim.PilotSeat) - sim.ViewEye);
            float yaw = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - sim.Player.Yaw, MathF.Tau);
            sim.Step(new PlayerCommand(Vector2.Zero, yaw, MathF.Asin(to.Y) - sim.Player.Pitch, (int)(t * 60f) % 12 < 2 ? CommandButtons.Fire : CommandButtons.None), Step);
        }

        Assert.Equal(HelicopterStage.Falling, sim.HelicopterDoing(craft));
    }

    [Fact]
    public void TheMouthsSendMenWhileTheAlarmIsOn_OneAtATime_AndOnlyWhereYouAre()
    {
        GameSim sim = At(new Vector3(134f, Quarry.MiddleY, 90f));
        Run(sim, 20f);
        Assert.Equal(0, sim.MouthMenSent);
        sim.Guards.RaiseAlarmAt(sim.Player.Position, sim.Player.Room, []);
        List<int> sent = [];
        for (float t = 0f; t < 25f; t += Step)
        {
            sim.Vitals.Heal(100f);
            int before = sim.MouthMenSent;
            Run(sim, Step / 2f);
            Assert.InRange(sim.MouthMenSent - before, 0, 1);
        }

        // Any more than that and somebody has been left behind.
        Assert.InRange(sim.MouthMenSent, 2, GameSim.MostOutOfMouths + 1);
        int[] out1 = [.. sim.Guards.All.Where(guard => guard.Wave >= Quarry.FirstMouth && guard.Mind != GuardMind.Reserve).Select(guard => guard.Wave)];
        Assert.All(out1, wave => Assert.InRange(MathF.Abs(sim.Level.Def.Mission!.Mouths.Single(mouth => mouth.Wave == wave).At.Y - Quarry.MiddleY), 0f, 7f));
    }

    [Fact]
    public void TheOldWorkingsCanBeWalkedRightThrough_AndTheChargesAreInThem()
    {
        GameSim sim = At(new Vector3(25f, Quarry.MiddleY, 45.5f), 90f);
        foreach ((float x, float z) in ((float, float)[])[(19f, 45.5f), (14.6f, 45.5f), (14.2f, 52f), (13.5f, 70f), (12f, 74.4f), (12.2f, 77.4f), (13.9f, 78.1f), (12.2f, 77f), (12.4f, 73.2f), (18.6f, 72.6f), (18.8f, 75.6f), (28.4f, 75.4f), (28.4f, 67.4f), (37f, 67.4f)])
        {
            WalkTo(sim, x, z);
        }

        Assert.InRange(sim.Player.Position.Y, Quarry.LowY - 0.05f, Quarry.LowY + 0.05f);
        Assert.Equal(1, sim.Devices.Charges);
        Assert.False(sim.PlayerDead);
    }

    [Fact]
    public void OverATunnelsMouth_TheEdgeOfTheBenchIsStillAnEdge_AndItsWallAWall()
    {
        // On the high bench over the way in: off the edge you go, and land on the step below.
        GameSim sim = At(new Vector3(20f, Quarry.HighY, 45.5f), -90f);
        WalkTo(sim, 24f, 45.5f);
        Run(sim, 1.5f);
        Assert.InRange(sim.Player.Position.Y, Quarry.MiddleY - 0.05f, Quarry.MiddleY + 0.05f);

        // And beside the mouth there is rock.
        GameSim beside = At(new Vector3(24f, Quarry.MiddleY, 49.5f), 90f);
        for (float t = 0f; t < 3f; t += Step)
        {
            beside.Step(new PlayerCommand(new Vector2(0f, 1f), 0f, 0f, CommandButtons.None), Step);
        }

        Assert.True(beside.Player.Position.X > Quarry.MiddleIn, $"Walked into the rock at {beside.Player.Position}.");
    }

    private static void WalkTo(GameSim sim, float x, float z)
    {
        for (float t = 0f; t < 20f; t += Step)
        {
            Vector2 to = new(x - sim.Player.Position.X, z - sim.Player.Position.Z);
            if (to.Length() < 0.3f)
            {
                return;
            }

            sim.Step(new PlayerCommand(new Vector2(0f, 1f), MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Y) - sim.Player.Yaw, MathF.Tau), 0f, CommandButtons.None), Step);
        }

        Assert.Fail($"Stuck at {sim.Player.Position} on the way to ({x}, {z}).");
    }

    [Fact]
    public void WhileItIsStillLettingItsMenDown_TheLauncherCanAlreadyLockOnToIt()
    {
        GameSim sim = At(new Vector3(24.2f, Quarry.MiddleY, 63f));
        Run(sim, 1.5f);
        sim.Player.Place(sim.Level, AtTheRelay, MathF.PI);
        Copy(sim);
        sim.Player.Place(sim.Level, new Vector3(98f, 0f, 68f), 0f);
        for (float t = 0f; t < 30f && sim.HelicopterDoing(0) != HelicopterStage.Hovering; t += Step)
        {
            sim.Vitals.Heal(100f);
            Run(sim, Step / 2f);
        }

        sim.Step(PlayerCommand.Idle with { SelectWeapon = sim.Weapons.SlotOf("anvil") + 1 }, Step);
        for (float t = 0f; t < 4f && !sim.Locked; t += Step)
        {
            sim.Vitals.Heal(100f);
            Vector3 to = Vector3.Normalize(sim.HelicopterAt(0) - sim.ViewEye), aim = sim.Aim.Direction(sim.Player.Yaw, sim.Player.Pitch);
            sim.Step(new PlayerCommand(Vector2.Zero, MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - MathF.Atan2(-aim.X, -aim.Z), MathF.Tau), MathF.Asin(to.Y) - MathF.Asin(aim.Y), CommandButtons.Aim), Step);
        }

        Vector3 way = sim.HelicopterAt(0) - sim.ViewEye;
        bool blocked = sim.Level.RayCast(sim.State, sim.ViewEye, Vector3.Normalize(way), way.Length(), sim.Player.Room, out RayHit hit);
        Assert.True(sim.Locked, $"{sim.HelicopterDoing(0)} {way.Length():0.0} m off, blocked {blocked} at {hit.Distance:0.0} {hit.Kind}, aiming {sim.Aim.Aiming}, {sim.Weapons.Phase}, share {sim.LockShare:0.00}");
    }
    [Fact]
    public void ABulletDoesNothingToTheRelaysGenerator_ItWantsACharge()
    {
        GameSim sim = At(new Vector3(98f, 0f, 68f), clearance: "agent");
        Run(sim, 1f);
        for (float t = 0f; t < 3f; t += Step)
        {
            Vector3 to = Vector3.Normalize(new Vector3(98f, 0.6f, 72f) - sim.ViewEye);
            sim.Step(new PlayerCommand(Vector2.Zero, MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - sim.Player.Yaw, MathF.Tau), MathF.Asin(to.Y) - sim.Player.Pitch, (int)(t * 60f) % 14 < 2 ? CommandButtons.Fire : CommandButtons.None), Step);
        }

        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("relay"));
    }

    [Fact]
    public void ARocketOrAGrenadeDoesNothingToItEither_SoTheTunnelsCannotBeSkipped()
    {
        GameSim sim = At(new Vector3(60f, 0f, 55f));
        Run(sim, 0.5f);
        sim.Explode(new Vector3(98f, 0.6f, 71f), 5f, 500f);
        Run(sim, 0.2f);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("relay"));
    }

    [Theory]
    [InlineData("agent")]
    [InlineData("secret")]
    [InlineData("covert")]
    public void FromTheMagazineToTheTruck_TheWholeMissionCanBeWon(string clearance)
    {
        GameSim sim = At(new Vector3(24.2f, Quarry.MiddleY, 63f), clearance: clearance);
        Run(sim, 1f);
        sim.Player.Place(sim.Level, new Vector3(13.9f, Quarry.LowY, 77.4f), 0f);
        WalkTo(sim, 13.9f, 78f);
        Run(sim, 0.5f);
        Assert.Equal(1, sim.Devices.Charges);
        Copy(sim);
        sim.Guards.Frozen = true;
        Plant(sim);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("relay"));
        sim.Guards.Frozen = false;
        if (clearance == "covert")
        {
            sim.Player.Place(sim.Level, new Vector3(110f, 0f, 60f), 0f);
            for (float t = 0f; t < 60f && sim.HelicopterDoing(0) != HelicopterStage.Attacking; t += Step)
            {
                sim.Vitals.Heal(100f);
                Run(sim, Step / 2f);
            }

            for (int i = 0; i < 80; i++)
            {
                sim.Vitals.Heal(100f);
                Run(sim, 0.1f);
            }

            ShootThePilotOf(sim, 0);
        }

        sim.Vitals.Heal(100f);
        sim.Player.Place(sim.Level, new Vector3(7f, Quarry.RimY, 60f), 0f);
        Run(sim, 1f);
        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);
    }

    /// <summary>Takes hold of the relay's charge spot, plants, and stands well back until it has gone off.</summary>
    private static void Plant(GameSim sim)
    {
        sim.Player.Place(sim.Level, new Vector3(98.1f, 0f, 70.9f), 65f * MathF.PI / 180f + MathF.PI / 2f);
        for (float t = 0f; t < 8f && sim.Devices.ChargesWaiting == 0; t += Step)
        {
            sim.Vitals.Heal(100f);
            Vector3 to = new Vector3(97.06f, 1.1f, 71.4f) - sim.Player.Eye;
            sim.Step(new PlayerCommand(Vector2.Zero, MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - sim.Player.Yaw, MathF.Tau), MathF.Atan2(to.Y, new Vector2(to.X, to.Z).Length()) - sim.Player.Pitch, t < 0.2f ? CommandButtons.None : CommandButtons.Use), Step);
        }

        sim.Player.Place(sim.Level, new Vector3(60f, 0f, 55f), 0f);
        for (int i = 0; i < 120; i++)
        {
            sim.Vitals.Heal(100f);
            Run(sim, 0.1f);
        }
    }

    [Fact]
    public void TheHelicopters_FightOverTheMiddleOfThePit() =>
        Assert.All(Build().Def.Helicopters, craft => Assert.Equal(new Vector3(80f, 0f, 65f), craft.Round));

    [Fact]
    public void AsItFights_ItKeepsClearOfTheMast()
    {
        GameSim sim = At(AtTheRelay);
        Run(sim, 1f);
        Copy(sim);
        sim.Player.Place(sim.Level, new Vector3(113f, 0f, 64f), 0f);
        float nearest = float.MaxValue;
        for (float t = 0f; t < 70f; t += Step)
        {
            sim.Vitals.Heal(100f);
            Run(sim, Step / 2f);
            if (sim.HelicopterDoing(0) == HelicopterStage.Attacking)
            {
                nearest = MathF.Min(nearest, Vector2.Distance(new(sim.HelicopterAt(0).X, sim.HelicopterAt(0).Z), new(92.4f, 72f)));
            }
        }

        Assert.InRange(nearest, 7.9f, 60f);
    }

    [Fact]
    public void MenLeftBehind_DoNotKeepTheOtherTunnelsQuiet()
    {
        GameSim sim = At(new Vector3(85.5f, 0f, 74f));
        Run(sim, 0.5f);
        sim.Guards.RaiseAlarmAt(sim.Player.Position, sim.Player.Room, []);
        for (float t = 0f; t < 50f && sim.MouthMenSent < 2; t += Step)
        {
            sim.Vitals.Heal(100f);
            Run(sim, Step / 2f);
        }

        Assert.Equal(2, sim.MouthMenSent);

        // Up on the high bench, with both still on their feet below.
        sim.Player.Place(sim.Level, new Vector3(45f, Quarry.HighY, 20f), 0f);
        for (float t = 0f; t < 12f && sim.MouthMenSent < 3; t += Step)
        {
            sim.Vitals.Heal(100f);
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.True(sim.MouthMenSent >= 3);
    }

    [Theory]
    [InlineData(10f, 88f, Quarry.RimY)]
    [InlineData(22f, 78f, Quarry.MiddleY)]
    public void TheLaddersOnTheWestSide_ArePassedUnderSomebodysEye(float x, float z, float y)
    {
        GameSim sim = At(new Vector3(60f, 0f, 55f), clearance: "agent", alone: false);
        Assert.Contains(sim.Guards.All, guard => guard.Wave == 0 && Vector3.Distance(sim.Figures.States[guard.Figure].Position, new Vector3(x, y, z)) < 12f);
    }

    [Fact]
    public void TheRelayBlownFirst_CanStillHaveItsBearingsCopied()
    {
        GameSim sim = At(AtTheRelay);
        Run(sim, 1f);
        sim.Explode(new Vector3(98f, 0.6f, 72f), 3f, 500f, planted: true);
        Run(sim, 0.2f);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("relay"));
        sim.Vitals.Heal(100f);
        Copy(sim);
    }
    [Theory]
    [InlineData("agent")]
    [InlineData("secret")]
    [InlineData("covert")]
    public void TheTruckIsNoUseBeforeTheBearings_NorWithTheRelayStillStanding(string clearance)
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

        // With the relay still standing: that is asked for at every clearance now.
        Assert.Equal(MissionOutcome.Playing, sim.Mission.Outcome);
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
            sim.Vitals.Heal(100f);
            Run(sim, Step / 2f);
        }

        Vector3 to = Vector3.Normalize(sim.HelicopterAt(0) - sim.Player.Eye);
        sim.Step(new PlayerCommand(Vector2.Zero, MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - sim.Player.Yaw, MathF.Tau), MathF.Asin(to.Y) - sim.Player.Pitch, CommandButtons.None), Step);
        Run(sim, 0.05f, CommandButtons.Fire);
        for (int i = 0; i < 90; i++)
        {
            sim.Vitals.Heal(100f);
            Run(sim, 0.1f);
        }

        Assert.Equal(1, sim.HelicoptersDowned);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("helicopter"));
        sim.Vitals.Heal(100f);
        sim.Guards.Frozen = true;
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
