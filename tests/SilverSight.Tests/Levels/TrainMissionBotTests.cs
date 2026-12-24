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
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>
/// TRAIN walked whole, from the berth to the snow, with nothing skipped: every door opened by Use, the
/// papers and the key picked up by walking to them, the release and the brake held, the side door and
/// its steps. Everyone aboard is in their place and on their beat, bodies in the aisles and all.
/// </summary>
/// <remarks>
/// What this does not prove: that it can be survived. The soldiers here are made to take no notice of
/// the player (<see cref="Guards.Unsuspecting"/>), so nothing fights. It is the test the second review
/// asked for, which would have caught a door that did not open, a release worked through a wall, and a
/// box in the tender. The cover's cost has its own tests, with their eyes open.
/// </remarks>
public sealed class TrainMissionBotTests(ITestOutputHelper output)
{
    private const float Step = 1f / 60f;

    private static float X(int car, float along) => Train.Span(car).X0 + along;

    private sealed class Walker(GameSim sim, ITestOutputHelper output)
    {
        private readonly WalkerBot _bot = new(sim);

        public void Go(CommandButtons hold, params (float X, float Z)[] points)
        {
            foreach ((float x, float z) in points)
            {
                Assert.True(_bot.WalkTo(x, z, hold, seconds: 30f), $"Stopped short of ({x:0.0}, {z:0.0}) at {sim.Player.Position} in {_bot.Room} after {sim.Seconds:0} s.");
            }
        }

        public void Go(params (float X, float Z)[] points) => Go(CommandButtons.None, points);

        public string Room => _bot.Room;

        public void Hold(float yaw, float seconds, CommandButtons buttons)
        {
            sim.Step(PlayerCommand.Idle with { LookYaw = MathF.IEEERemainder(yaw - sim.Player.Yaw, MathF.Tau) }, Step);
            for (int i = 0; i < seconds / Step; i++)
            {
                sim.Step(PlayerCommand.Idle with { Buttons = buttons }, Step);
            }
        }

        public void Note(string what) => output.WriteLine($"{sim.Seconds,6:0.0} s  {what}");
    }

    /// <summary>The way through one carriage, from its east end to its west: a sleeper by its corridor, anything else by its aisle.</summary>
    private static (float X, float Z)[] Westward(int car, float aisle = 0.2f)
    {
        float z = Train.DoorZ;
        return car is Train.SleeperOne or Train.SleeperTwo or Train.SleeperThree
            ? [(X(car, 20.6f), z), (X(car, 19f), z), (X(car, 1f), z), (X(car, -0.65f), z)]
            : [(X(car, 20.6f), z), (X(car, 19.1f), z), (X(car, 18.8f), aisle), (X(car, 1.2f), aisle), (X(car, 0.9f), z), (X(car, -0.65f), z)];
    }

    private static (float X, float Z)[] Eastward(int car, float aisle = 0.2f) => [.. Westward(car, aisle).Reverse()];

    [Theory]
    [InlineData("agent")]
    [InlineData("secret")]
    [InlineData("covert")]
    public void BerthToSnow_ByTheInsideOfTheTrain_WithNothingSkipped(string clearance)
    {
        Level level = Bays.BuildRig(Train.Bay, RigTime.Night, -1, []);
        GameSim sim = Bays.NewSim(level, Train.Bay, Difficulty.Find(clearance));
        sim.Guards.Unsuspecting = true;
        Walker bot = new(sim, output);
        bool papers = clearance != "agent";
        float z = Train.DoorZ, berth = X(Train.SleeperTwo, Train.BerthMiddle(2));

        // Out of the berth and back along the train to the second day coach.
        bot.Go((berth, 0.2f), (berth, -1.2f), (X(Train.SleeperTwo, 19f), z), (X(Train.SleeperTwo, 20.6f), z));
        bot.Go(Eastward(Train.SleeperThree)[1..]);
        bot.Go(Eastward(Train.DayOne)[1..]);
        bot.Go(Eastward(Train.DayTwo)[1..^2]);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("dossier"));
        bot.Note("at the release");

        if (papers)
        {
            // On through their own coach to the guard's van for the telegram, and back.
            bot.Go(Eastward(Train.DayTwo)[^2..]);
            bot.Go(Eastward(Train.Troop)[1..]);
            bot.Go(Eastward(Train.Van)[1..3]);
            bot.Go((X(Train.Van, 4f), 0.1f), (X(Train.Van, 13.4f), 0.1f), (X(Train.Van, 14.4f), 0.85f));
            Assert.Contains(Train.Telegram, sim.Devices.Quest);
            bot.Note("has the telegram");
            bot.Go((X(Train.Van, 13.4f), 0.1f), (X(Train.Van, 1.2f), 0.1f), (X(Train.Van, 0.9f), z), (X(Train.Van, -0.65f), z));
            bot.Go(Westward(Train.Troop)[1..]);
            bot.Go((X(Train.DayTwo, 19.1f), z));
        }

        // The release, from inside the coach.
        bot.Go((X(Train.DayTwo, 19.1f), -1.3f));
        bot.Hold(0f, 2.6f, CommandButtons.Use);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("uncouple"));
        Assert.DoesNotContain("SOMETHING YOU STILL NEED IS BACK THERE: PULL AGAIN TO DROP IT", sim.Messages);
        bot.Note("rear dropped");

        // Forward the whole length of the train.
        bot.Go((X(Train.DayTwo, 18.8f), 0.2f), (X(Train.DayTwo, 1.2f), 0.2f), (X(Train.DayTwo, 0.9f), z), (X(Train.DayTwo, -0.65f), z));
        foreach (int car in (int[])[Train.DayOne, Train.SleeperThree, Train.SleeperTwo, Train.SleeperOne, Train.Saloon])
        {
            bot.Go(Westward(car)[1..]);
        }

        // The dining car: the officers' list off their table, and the steward's key from the end of his counter.
        bot.Go(Westward(Train.Dining)[1..3]);
        if (papers)
        {
            bot.Go((X(Train.Dining, Train.BayMiddle(Train.Dining, 1)), -0.4f));
            Assert.Contains(Train.PassengerList, sim.Devices.Quest);
            Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("route"));
        }

        bot.Go((X(Train.Dining, 6f), 0.2f), (X(Train.Dining, 4.35f), 0.4f));
        Assert.True(sim.Devices.Keys.Contains("train.steward_key"), $"No key at {sim.Player.Position} in {bot.Room}; dining starts {X(Train.Dining, 0f)}; messages: {string.Join(" | ", sim.Messages.TakeLast(6))}");
        bot.Go((X(Train.Dining, 1.2f), 0.1f), (X(Train.Dining, 0.9f), z), (X(Train.Dining, -0.65f), z));
        bot.Note("through the dining car with the key");

        // The mail van's locked door (the key turns in it), the baggage car's, then the open wagons.
        bot.Go((X(Train.Baggage, 19.1f), z), (X(Train.Baggage, 18.8f), -0.1f), (X(Train.Baggage, 1.2f), -0.1f), (X(Train.Baggage, 0.9f), z), (X(Train.Baggage, -0.65f), z));
        bot.Go((X(Train.Mail, 19.1f), z), (X(Train.Mail, 18.8f), -0.2f), (X(Train.Mail, 1.2f), -0.2f), (X(Train.Mail, 0.9f), z), (X(Train.Mail, -0.65f), z));
        bot.Go(
            (X(Train.Flat, 19f), 0f), (X(Train.Flat, 17.2f), 0.9f), (X(Train.Flat, 15f), 0f), (X(Train.Flat, 13.6f), -0.95f), (X(Train.Flat, 11.9f), 0f), (X(Train.Flat, 10.2f), 0.95f),
            (X(Train.Flat, 8.6f), 0f), (X(Train.Flat, 7f), -0.95f), (X(Train.Flat, 5.3f), 0f), (X(Train.Flat, 3.6f), 0.95f), (X(Train.Flat, 1.4f), 0f));
        bot.Go((X(Train.Tender, 19.5f), 0f), (X(Train.Tender, 0.5f), 0f), (X(Train.Engine, 20.6f), z), (X(Train.Engine, 18.9f), z));
        Assert.Equal(Train.Cab, bot.Room);
        bot.Note("on the footplate");

        // The brake, by the side door; then wait for her to stop, and down the steps.
        bot.Go((X(Train.Engine, 18.6f), 1.1f));
        bot.Hold(MathF.PI, 1.6f, CommandButtons.Use);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("brake"));
        bot.Hold(MathF.PI, 9f, CommandButtons.None);
        Assert.Contains("STOPPED: THE SIDE DOOR IS UNLOCKED", sim.Messages);
        bot.Go((X(Train.Engine, 17f), 1.2f), (X(Train.Engine, 17f), Train.Out + 2.6f));
        Assert.Equal(Train.Trackside, bot.Room);
        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);
        Assert.False(sim.Guards.AlarmOn);
        bot.Note($"on the snow: {clearance}");
    }

    [Fact]
    public void ForwardOverTheRoofs_CrouchedForTheGantries_ThenTheWagonsAndTheSnow()
    {
        Level level = Bays.BuildRig(Train.Bay, RigTime.Night, -1, []);
        GameSim sim = Bays.NewSim(level, Train.Bay, Difficulty.Agent);
        sim.Guards.Unsuspecting = true;
        Walker bot = new(sim, output);
        float z = Train.DoorZ, berth = X(Train.SleeperTwo, Train.BerthMiddle(2));
        bot.Go((berth, 0.2f), (berth, -1.2f), (X(Train.SleeperTwo, 19f), z), (X(Train.SleeperTwo, 20.6f), z));
        bot.Go(Eastward(Train.SleeperThree)[1..]);
        bot.Go(Eastward(Train.DayOne)[1..]);
        bot.Go(Eastward(Train.DayTwo)[1..^2]);
        bot.Go((X(Train.DayTwo, 19.1f), -1.3f));
        bot.Hold(0f, 2.6f, CommandButtons.Use);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("uncouple"));

        // Out at the day coach's front end, and up the ladder there onto its roof.
        bot.Go((X(Train.DayTwo, 18.8f), 0.2f), (X(Train.DayTwo, 1.2f), 0.2f), (X(Train.DayTwo, 0.9f), z), (X(Train.DayTwo, -0.6f), z), (X(Train.DayTwo, -0.6f), 0.6f));
        float foot = sim.Player.Position.Y;
        for (int i = 0; i < 60 * 8 && sim.Player.Position.Y < Train.RoofY - 0.05f; i++)
        {
            // Into the ladder on the day coach's end, looking up it.
            float off = MathF.IEEERemainder(-MathF.PI / 2f - sim.Player.Yaw, MathF.Tau);
            sim.Step(new PlayerCommand(new Vector2(0f, 1f), Math.Clamp(off, -0.25f, 0.25f), i < 10 ? 0.08f : 0f, CommandButtons.None), Step);
        }

        Assert.True(sim.Player.Position.Y > foot + 2.5f, $"Did not get up the ladder: {sim.Player.Position}, on a ladder {sim.Player.OnLadder}.");
        bot.Note("on the roof");

        // West along the roofs, low, by the planks on the north side, to the mail van's.
        bot.Go(CommandButtons.Crouch, (X(Train.DayTwo, 2f), -1.3f));
        for (int car = Train.DayOne; car >= Train.Mail; car--)
        {
            bot.Go(CommandButtons.Crouch, (X(car, 20.6f), -1.3f), (X(car, 18f), -1.3f), (X(car, 2f), -1.3f));
        }

        Assert.Equal(Train.Roof(Train.Mail), bot.Room);
        Assert.DoesNotContain("STRUCK BY A GANTRY", sim.Messages);

        // Down at its front end onto the gangway, and on by the wagons.
        bot.Go(CommandButtons.Crouch, (X(Train.Mail, 0.4f), 0.6f), (X(Train.Mail, -0.6f), 0.6f));
        bot.Go((X(Train.Flat, 20.6f), 0.6f));
        Assert.True(sim.Player.Position.Y < 0.5f, $"Still up there: {sim.Player.Position}.");
        bot.Go(
            (X(Train.Flat, 19f), 0f), (X(Train.Flat, 17.2f), 0.9f), (X(Train.Flat, 15f), 0f), (X(Train.Flat, 13.6f), -0.95f), (X(Train.Flat, 11.9f), 0f), (X(Train.Flat, 10.2f), 0.95f),
            (X(Train.Flat, 8.6f), 0f), (X(Train.Flat, 7f), -0.95f), (X(Train.Flat, 5.3f), 0f), (X(Train.Flat, 3.6f), 0.95f), (X(Train.Flat, 1.4f), 0f));
        bot.Go((X(Train.Tender, 19.5f), 0f), (X(Train.Tender, 0.5f), 0f), (X(Train.Engine, 20.6f), z), (X(Train.Engine, 18.9f), z), (X(Train.Engine, 18.6f), 1.1f));
        bot.Hold(MathF.PI, 1.6f, CommandButtons.Use);
        bot.Hold(MathF.PI, 9f, CommandButtons.None);
        bot.Go((X(Train.Engine, 17f), 1.2f), (X(Train.Engine, 17f), Train.Out + 2.6f));
        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);
        bot.Note("on the snow by the roofs");
    }
}
