using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;

namespace SilverSight.Tests.Levels;

/// <summary>
/// TRAIN after its second hostile review (24 Dec 2026): each thing it found broken, as a test that fails
/// without the fix; the cost the passenger's cover now has; and the whole mission walked from the berth
/// to the snow.
/// </summary>
public sealed class TrainSecondReviewTests
{
    private const float Step = 1f / 60f;
    private const float West = MathF.PI / 2f, East = -MathF.PI / 2f, North = 0f, South = MathF.PI;

    private static Level Build() => Bays.BuildRig(Train.Bay, RigTime.Night, -1, []);

    private static float X(int car, float along) => Train.Span(car).X0 + along;

    private static void Face(GameSim sim, float yaw) => sim.Step(PlayerCommand.Idle with { LookYaw = MathF.IEEERemainder(yaw - sim.Player.Yaw, MathF.Tau) }, Step);

    private static void Run(GameSim sim, float seconds, CommandButtons held = CommandButtons.None)
    {
        for (int i = 0; i < seconds / Step; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = held }, Step);
        }
    }

    /// <summary>Takes everyone but the named guards out of play, truly: not seeing, not walking, not there.</summary>
    private static void Only(GameSim sim, params string[] keep)
    {
        for (int g = 0; g < sim.Guards.All.Count; g++)
        {
            if (!keep.Contains(sim.Guards.All[g].Id))
            {
                sim.Figures.States[sim.Guards.All[g].Figure].Absent = true;
                sim.Guards.CarryAway(g);
            }
        }
    }

    [Fact]
    public void TheFirstDoorForward_OpensWhenYouFaceItAndPressUse_FromEitherSide()
    {
        // Fails without the rule: the alarm button on that door's leaf took every press, and with no
        // alarm ringing did nothing with it. It is the only inside way from your berth to the front.
        Level level = Build();
        foreach ((float along, float yaw) in new[] { (1.1f, West), (-0.65f, East) })
        {
            GameSim sim = Bays.NewSimAt(level, Train.Bay, Difficulty.Agent, new Vector3(X(Train.SleeperOne, along), 0f, Train.DoorZ), yaw);
            sim.Guards.Frozen = true;
            Run(sim, 0.2f);
            int door = sim.Doors.FindUsable(sim.Player.Eye, sim.Player.Yaw, sim.Player.Room, sim.Player.Tuning.UseReach, sim.Player.Tuning.UseConeCosine);
            Assert.True(door >= 0, $"No door ahead from along {along}.");
            Assert.Equal(DoorPhase.Closed, sim.Doors.Phase(door));
            sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Use }, Step);
            Run(sim, 0.1f);
            Assert.NotEqual(DoorPhase.Closed, sim.Doors.Phase(door));
        }
    }

    [Fact]
    public void TheRelease_CannotBeWorkedFromTheGangwayItDrops_ThroughTheDoorsGlassOrWithTheDoorOpen()
    {
        // Fails without the rule: from the gangway behind the day coach the prompt was UNCOUPLE, through
        // the shut door's window, and holding it dropped the rear with the player standing on it.
        Level level = Build();
        GameSim sim = Bays.NewSimAt(level, Train.Bay, Difficulty.Agent, new Vector3(Train.Span(Train.DayTwo).X1 + 0.45f, 0f, -1.45f), West);
        Only(sim);
        Assert.Equal(Train.GangwayNorth(Train.DayTwo), level.Rooms[sim.Player.Room].Def.Id);
        Vector3 lever = level.Def.Devices.First(device => device.Id == Train.Coupling).Position;
        Vector3 to = lever - sim.Player.Position;
        Face(sim, MathF.Atan2(-to.X, -to.Z));
        Run(sim, 0.2f);
        Assert.NotEqual("UNCOUPLE", sim.Devices.Prompt.Text);
        Run(sim, 3f, CommandButtons.Use);
        Assert.NotEqual(ObjectiveState.Done, sim.Mission.StateOf("uncouple"));
        Assert.False(sim.State.RoomGone[sim.Player.Room]);

        // The same press opened the door, as it should. Now the lever can be seen and reached at: it refuses.
        Face(sim, West);
        for (int i = 0; i < 90 && !sim.State.DoorOpen.Any(open => open > 0.9f); i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = i % 20 == 0 ? CommandButtons.Use : CommandButtons.None }, Step);
        }

        Face(sim, MathF.Atan2(-to.X, -to.Z));
        Run(sim, 3f, CommandButtons.Use);
        Assert.NotEqual(ObjectiveState.Done, sim.Mission.StateOf("uncouple"));
        Assert.False(sim.State.RoomGone[sim.Player.Room]);

        // From inside the coach, beside it, it works as before.
        GameSim inside = Bays.NewSimAt(level, Train.Bay, Difficulty.Agent, new Vector3(X(Train.DayTwo, 19.1f), 0f, -1.3f), North);
        Only(inside);
        Run(inside, 0.2f);
        Assert.Equal("UNCOUPLE", inside.Devices.Prompt.Text);
        Run(inside, 2.5f, CommandButtons.Use);
        Assert.Equal(ObjectiveState.Done, inside.Mission.StateOf("uncouple"));
    }

    [Fact]
    public void TheTendersWayThrough_IsOpenToABody_FromTheWagonToTheFootplate()
    {
        // Fails without the fix: a water filler on the floor 0.4 m from the end of the coal stopped
        // every body there. The only inside way to the cab.
        Level level = Build();
        GameSim sim = Bays.NewSimAt(level, Train.Bay, Difficulty.Agent, new Vector3(X(Train.Flat, 1.2f), 0f, 0f), West);
        Only(sim);
        WalkerBot bot = new(sim);
        foreach ((float x, float z) in new[] { (X(Train.Tender, 19.5f), 0f), (X(Train.Tender, 10f), 0f), (X(Train.Tender, 0.5f), 0f), (X(Train.Engine, 20.6f), Train.DoorZ), (X(Train.Engine, 18.8f), Train.DoorZ) })
        {
            Assert.True(bot.WalkTo(x, z, seconds: 15f), $"Stopped short of ({x:0.0}, {z:0.0}) at {sim.Player.Position} in {bot.Room}.");
        }

        Assert.Equal(Train.Cab, bot.Room);
    }

    [Fact]
    public void ASearcher_KnowsAPassengerWhoStaysOnTheirFeetNearHim_AndWalksByOneWhoHasSatDown()
    {
        // The cost of the cover (Gavin: "take a seat when guards haven't seen you and they can walk by
        // you"). Before it, an Agent ran the length of the train with empty hands and nobody looked.
        Level level = Build();
        SeatDef want = level.Def.Seats.First(seat => seat.Id == $"car.{Train.DayTwo}.seat.s2.w.aisle");
        foreach (bool sits in (bool[])[false, true])
        {
            GameSim sim = Bays.NewSimAt(level, Train.Bay, Difficulty.Agent, new Vector3(want.Position.X + 0.9f, 0f, 0.3f), 0f);
            Only(sim, "search.rear.1");
            GuardState searcher = sim.Guards.All.First(guard => guard.Id == "search.rear.1");
            Assert.True(searcher.Def.ChecksFaces);
            Vector3 to = want.Position - sim.Player.Position;
            Face(sim, MathF.Atan2(-to.X, -to.Z));
            Run(sim, 0.1f);
            Assert.True(sim.Guards.Disguised);
            if (sits)
            {
                Assert.Equal("SIT DOWN", sim.SitPrompt.Text);
                sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Use }, Step);
                Run(sim, 0.5f);
                Assert.True(sim.PlayerSeated);
            }

            // Ninety seconds: his beat brings him down this aisle and back, past this bay, twice.
            float nearest = float.MaxValue;
            bool challenged = false, checkedOnFeet = false;
            for (int i = 0; i < 60 * 90 && !searcher.HasSpotted; i++)
            {
                sim.Vitals.Heal(100f);
                sim.Step(PlayerCommand.Idle, Step);
                nearest = MathF.Min(nearest, Vector3.Distance(sim.Figures.States[searcher.Figure].Position, sim.Player.Position));
                challenged |= sim.Guards.Challenged;
                checkedOnFeet |= sim.Guards.Fault == DisguiseFault.BeingChecked;
            }

            if (sits)
            {
                Assert.True(nearest < 2.5f, $"He never came by: nearest {nearest:0.0} m.");
                Assert.False(searcher.HasSpotted);
                Assert.False(challenged);
                Assert.True(sim.PlayerSeated);
            }
            else
            {
                Assert.True(checkedOnFeet);
                Assert.True(searcher.HasSpotted, $"On their feet {nearest:0.0} m from him and never known: notice {searcher.Notice:0.00}.");
            }
        }
    }

    [Fact]
    public void RunningTheTrainWithEmptyHands_NeverSitting_IsNoLongerFree_OnTheEasiestClearance()
    {
        // Fails without the searchers' rule: the second review's bot ran berth to dining car and on to
        // the snow in 102 seconds on Agent with nobody troubling it.
        Level level = Build();
        GameSim sim = Bays.NewSim(level, Train.Bay, Difficulty.Agent);
        WalkerBot bot = new(sim);
        float z = Train.DoorZ, berth = X(Train.SleeperTwo, Train.BerthMiddle(2));
        (float X, float Z)[] east =
        [
            (berth, 0.2f), (berth, -1.2f), (X(Train.SleeperTwo, 19f), z), (X(Train.SleeperThree, -0.6f), z), (X(Train.SleeperThree, 1f), z), (X(Train.SleeperThree, 19f), z),
            (X(Train.DayOne, -0.6f), z), (X(Train.DayOne, 0.9f), z), (X(Train.DayOne, 1.2f), 0.2f), (X(Train.DayOne, 18.8f), 0.2f),
        ];
        bool known = false;
        foreach ((float x, float pz) in east)
        {
            bot.WalkTo(x, pz, seconds: 12f);
            sim.Vitals.Heal(100f);
            known |= sim.Guards.All.Any(guard => guard.HasSpotted);
        }

        Assert.True(known, "Nobody knew a passenger who ran two sleepers and a day coach past two searchers.");
        Assert.True(sim.Guards.All.Where(guard => guard.HasSpotted).All(guard => guard.Def.ChecksFaces || guard.Alert));
    }

    [Fact]
    public void TheyComeThroughYourOwnSleeper_InsideTheFirstMinute_AndABerthDoorShutOnThemIsEnough()
    {
        Level level = Build();
        GameSim sim = Bays.NewSim(level, Train.Bay, Difficulty.SecretAgent);
        GuardState searcher = sim.Guards.All.First(guard => guard.Id == "search.rear.2");
        int corridor = level.RoomIndex(Train.Inside(Train.SleeperTwo));
        float came = -1f;
        for (int i = 0; i < 60 * 150; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
            if (came < 0f && sim.Figures.States[searcher.Figure].Room == corridor)
            {
                came = i * Step;
            }
        }

        Assert.InRange(came, 5f, 60f);
        Assert.DoesNotContain(sim.Guards.All, guard => guard.HasSpotted);
        Assert.False(sim.Guards.AlarmOn);
    }

    [Fact]
    public void TheReleaseGoingOver_IsHeard_AndTheManSatBesideItGetsUp()
    {
        // Fails at the old loudness: the noise was worth 0.6 of a second's footsteps and he stayed sat.
        Level level = Build();
        GameSim sim = Bays.NewSimAt(level, Train.Bay, Difficulty.Agent, new Vector3(X(Train.DayTwo, 19.1f), 0f, -1.3f), North);
        Only(sim, "seat.day2");
        GuardState sitter = sim.Guards.All.First(guard => guard.Id == "seat.day2");
        Run(sim, 0.3f);
        Assert.True(sitter.Seated);
        Run(sim, 2.5f, CommandButtons.Use);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("uncouple"));
        Run(sim, 1f);
        Assert.False(sitter.Seated, $"He stayed in his seat: notice {sitter.Notice:0.00}.");
    }

    [Fact]
    public void WithTheTelegramStillInTheVan_TheFirstPullOnlyWarns_AndTheSecondDropsItForGood()
    {
        Level level = Build();
        GameSim sim = Bays.NewSimAt(level, Train.Bay, Difficulty.SecretAgent, new Vector3(X(Train.DayTwo, 19.1f), 0f, -1.3f), North);
        Only(sim);
        Run(sim, 0.3f);
        Run(sim, 2.5f, CommandButtons.Use);
        Assert.Contains("SOMETHING YOU STILL NEED IS BACK THERE: PULL AGAIN TO DROP IT", sim.Messages);
        Assert.NotEqual(ObjectiveState.Done, sim.Mission.StateOf("uncouple"));
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("route"));
        Run(sim, 0.2f);
        Run(sim, 2.5f, CommandButtons.Use);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("uncouple"));
        Run(sim, 0.2f);
        Assert.Equal(ObjectiveState.Failed, sim.Mission.StateOf("route"));

        // On Agent nothing aboard is wanted, and it goes at the first pull.
        GameSim agent = Bays.NewSimAt(level, Train.Bay, Difficulty.Agent, new Vector3(X(Train.DayTwo, 19.1f), 0f, -1.3f), North);
        Only(agent);
        Run(agent, 0.3f);
        Run(agent, 2.5f, CommandButtons.Use);
        Assert.Equal(ObjectiveState.Done, agent.Mission.StateOf("uncouple"));
    }

    [Fact]
    public void SomeAreAsleepOnTheirBunks_AndTheKeySaysWhichKeyItIs_AndACrouchedManIsNotNaggedAboutGantries()
    {
        Level level = Build();
        int[] asleep = [.. Enumerable.Range(0, level.Figures.Count).Where(i => level.Figures[i].Def.Clip == "asleep")];
        Assert.Equal(4, asleep.Length);
        GameSim sim = Bays.NewSimAt(level, Train.Bay, Difficulty.Agent, new Vector3(X(Train.Dining, 6f), 0f, 0.2f), West);
        Only(sim);
        Run(sim, 0.2f);
        Assert.All(asleep, figure => Assert.Equal("asleep", sim.Figures.States[figure].ClipName));
        Assert.All(asleep, figure => Assert.Equal(0.45f, sim.Figures.States[figure].Position.Y, 2));
        new WalkerBot(sim).WalkTo(X(Train.Dining, 4.85f), 0.45f, seconds: 8f);
        Run(sim, 0.3f);
        Assert.Contains("train.steward_key", sim.Devices.Keys);
        Assert.Contains("TAKEN: STEWARD KEY", sim.Messages);

        GameSim roof = Bays.NewSimAt(level, Train.Bay, Difficulty.Agent, new Vector3(X(Train.Saloon, 10f), Train.RoofY, -1f), West);
        Only(roof);
        Run(roof, 1.5f, CommandButtons.Crouch);
        roof.Messages.Clear();
        Run(roof, 20f, CommandButtons.Crouch);
        Assert.DoesNotContain("GANTRY AHEAD: GET DOWN", roof.Messages);
        Assert.DoesNotContain("STRUCK BY A GANTRY", roof.Messages);
        Assert.True(Train.VentHeight > roof.Player.Height && Train.RoofY + Train.VentHeight < Train.GantryClearY);
    }
}
