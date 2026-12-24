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
using SilverSight.Tests.Support;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>
/// EMBASSY on the hardest clearance, played through by a scripted player with every guard, guest and
/// camera live (R19, first hostile review: "Covert looks impossible with the telephone", "0 of 30 clean
/// on any of the three ways up"). Each run does everything Covert asks: the ledger, the telephone, no
/// guest hurt, never challenged, and out by the gate. The player waits and times as a person would, by
/// where the men are; nothing is frozen, moved or sent away.
/// </summary>
public sealed class EmbassyCovertTests(ITestOutputHelper output)
{
    private const float Step = 1f / 60f;
    private const float Up = Embassy.UpperY;

    /// <summary>One played evening: the sim, the walker, and a check after every leg that nothing has gone wrong.</summary>
    private sealed class Evening(ITestOutputHelper output, Level level)
    {
        public GameSim Sim { get; } = Bays.NewSim(level, Embassy.Bay, Difficulty.CovertAgent);

        private WalkerBot? _bot;
        private float _lastGalleryX = float.NaN;

        private WalkerBot Bot => _bot ??= new WalkerBot(Sim);

        public GuardState Man(string id) => Sim.Guards.All.First(guard => guard.Id == id);

        public Vector3 Where(string id) => Sim.Figures.States[Man(id).Figure].Position;

        public string RoomOf(string id) => level.Rooms[Sim.Figures.States[Man(id).Figure].Room].Def.Id;

        /// <summary>True on a step when the gallery man is east of a line and still going east.</summary>
        public bool GalleryManGoingEastPast(float x)
        {
            float now = Where("sec.gallery").X;
            bool east = !float.IsNaN(_lastGalleryX) && now > _lastGalleryX + 1e-4f && now > x;
            _lastGalleryX = now;
            return east;
        }

        public void Check(string after)
        {
            GuardState most = Sim.Guards.All.MaxBy(guard => guard.Notice)!;
            string state = $"after '{after}' at {Sim.Mission.Stats.Seconds:0.0} s, player at {Sim.Player.Position} in {Bot.Room}; most suspicious {most.Id} ({most.Notice:0.00}, sees {most.SeesPlayer}, {most.Mind}) at {Sim.Figures.States[most.Figure].Position}; fault {Sim.Guards.Fault}";
            output.WriteLine(state);
            if (Sim.Mission.StateOf("unchallenged") == ObjectiveState.Failed)
            {
                foreach (GuardState guard in Sim.Guards.All.Where(guard => guard.Mind is not (GuardMind.Reserve or GuardMind.Post or GuardMind.Patrol or GuardMind.Chat) || guard.Warned || guard.Notice > 0f || guard.LastLine.Length > 0))
                {
                    output.WriteLine($"   {guard.Id}: {guard.Mind}, notice {guard.Notice:0.00}, warned {guard.Warned}, said '{guard.LastLine}', at {Sim.Figures.States[guard.Figure].Position}, door state player room {Bot.Room}");
                }
            }
            Assert.True(Sim.Mission.StateOf("unchallenged") != ObjectiveState.Failed, "Challenged " + state);
            Assert.False(Sim.Guards.AlarmOn, "The alarm rang " + state);
            Assert.False(Sim.PlayerDead, "Dead " + state);
            Assert.DoesNotContain(Sim.Guards.All, guard => guard.HasSpotted);
        }

        public void Leg(string name, bool crouched, params (float X, float Z)[] points)
        {
            foreach ((float x, float z) in points)
            {
                Assert.True(Bot.WalkTo(x, z, crouched ? CommandButtons.Crouch : CommandButtons.None, seconds: 30f), $"'{name}': stopped short of ({x}, {z}) at {Sim.Player.Position} in {Bot.Room}.");
            }

            Check(name);
        }

        public void Wait(string name, Func<bool> until, float seconds = 90f, bool crouched = false)
        {
            bool came = false;
            for (int i = 0; i < seconds * 60f && !came; i++)
            {
                Sim.Step(PlayerCommand.Idle with { Buttons = crouched ? CommandButtons.Crouch : CommandButtons.None }, Step);
                came = until();
            }

            Assert.True(came, $"'{name}' never came in {seconds:0} s.");
            Check(name);
        }

        public void Use(string name, float yaw, float seconds, Func<bool> until, bool crouched = false)
        {
            CommandButtons held = crouched ? CommandButtons.Crouch : CommandButtons.None;
            Sim.Step(PlayerCommand.Idle with { LookYaw = MathF.IEEERemainder(yaw - Sim.Player.Yaw, MathF.Tau), Buttons = held }, Step);
            for (int i = 0; i < 12; i++)
            {
                Sim.Step(PlayerCommand.Idle with { Buttons = held }, Step);
            }

            string prompt = Sim.Devices.Prompt.Text;
            for (int i = 0; i < seconds * 60f && !until(); i++)
            {
                Sim.Step(PlayerCommand.Idle with { Buttons = held | CommandButtons.Use }, Step);
            }

            for (int i = 0; i < 6; i++)
            {
                Sim.Step(PlayerCommand.Idle with { Buttons = held }, Step);
            }

            Assert.True(until(), $"'{name}' did not work from {Sim.Player.Position}: the prompt was '{prompt}'.");
            Check(name);
        }
    }

    /// <summary>As a guest: the smoking room for his combination, then the ballroom and the jacket, then the cellar for the cameras.</summary>
    private static void GuestThenWaiterThenTheBreaker(Evening evening, Level level)
    {
        GameSim sim = evening.Sim;
        evening.Leg("up the drive and into the smoking room", false, (22f, -3f), (22f, 1.6f), (17.4f, 7.5f), (14.6f, 7.5f), (11.8f, 8.4f), (11.8f, 12.5f), (13.7f, 12.75f));
        Assert.Contains(Embassy.Combination, sim.Devices.Keys);
        evening.Leg("through the hall to the service door", false, (11.8f, 12.5f), (11.8f, 8.4f), (14.6f, 7.5f), (17.4f, 7.5f), (17.65f, 12f), (17.65f, 16.4f), (19.6f, 21f), (27.2f, 21f));

        // The jacket is two steps inside a door no guest should open: wait until its man is in the kitchen.
        evening.Wait("the service man in the kitchen", () => evening.RoomOf("sec.service") == Embassy.Kitchen && evening.Where("sec.service").X > 32.2f);
        evening.Leg("the jacket", false, (28.9f, 20.9f), (28.8f, 20.1f));
        Assert.True(sim.Devices.HasUniform);

        // In it the kitchen and the cellar are a waiter's: down to the box the cameras run from.
        evening.Leg("the kitchen and down to the cellar", false, (29.9f, 21f), (32f, 21f), (32.6f, 23.4f), (38.5f, 23.2f), (39.6f, 23f), (41.5f, 23f), (41.5f, 21.2f), (41.5f, 17.2f), (41.5f, 15.5f), (39f, 15.6f), (39f, 18.9f), (32f, 18.9f), (31.8f, 19.3f));
        int breaker = Enumerable.Range(0, level.Def.Devices.Count).First(i => level.Def.Devices[i].Id == "cellar.breaker");
        evening.Use("the breaker", MathF.PI / 2f, 3f, () => sim.Devices.Status[breaker].State == DeviceState.Off);
    }

    /// <summary>In the office: the bug on his telephone, and the study's key off his desk, behind his man's back.</summary>
    private static void TheOffice(Evening evening, Level level)
    {
        GameSim sim = evening.Sim;
        int phone = Enumerable.Range(0, level.Def.Devices.Count).First(i => level.Def.Devices[i].Id == Embassy.Phone);
        evening.Leg("into the office behind his man", true, (30.2f, 15.5f), (31.6f, 15.5f), (32.4f, 13.2f), (33.4f, 10.5f), (35.6f, 10.5f));
        evening.Use("the bug", 0f, 4f, () => sim.Devices.Status[phone].Planted, crouched: true);
        Assert.Contains(Embassy.StudyKey, sim.Devices.Keys);
        evening.Leg("out of the office", true, (33.4f, 10.5f), (32.4f, 13.2f), (31.6f, 15.5f), (29.5f, 15.5f));
    }

    /// <summary>From the back landing: up the passage to wait, along the dark of the gallery behind its man, into the study, the safe, and back.</summary>
    private static void TheStudyAndBack(Evening evening, Level level)
    {
        GameSim sim = evening.Sim;
        int door = Devices.DoorNear(level, new Vector2(12f, 17.15f));
        int safe = Enumerable.Range(0, level.Def.Devices.Count).First(i => level.Def.Devices[i].Id == Embassy.Safe);
        int ledger = Enumerable.Range(0, level.Def.Devices.Count).First(i => level.Def.Devices[i].Id == Embassy.Ledger);
        evening.Leg("up the passage to wait", true, (27.4f, 15.5f), (26.35f, 15.2f), (26.35f, 9.5f));
        evening.Wait("the gallery man going east past the passage", () => evening.GalleryManGoingEastPast(28f), 120f, crouched: true);
        evening.Leg("down the gallery behind him to the study's lock", true, (26.35f, 18.5f), (12.9f, 18.3f));
        evening.Use("the study's lock", 0f, 3f, () => !sim.State.DoorLocked[door], crouched: true);
        evening.Leg("into the study", true, (12f, 18.4f), (12f, 16.2f), (9f, 14.15f), (7.3f, 14.15f));
        evening.Use("the safe", MathF.PI / 2f, Embassy.SafeSeconds + 2f, () => sim.Devices.Status[safe].Opened);
        evening.Use("the ledger", MathF.PI / 2f, Embassy.LedgerSeconds + 2f, () => sim.Devices.Status[ledger].Planted);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("ledger"));

        // Out when he has gone by towards the office again, and back the way a waiter goes.
        // Wait well back from the door, so it stays shut until he has gone by.
        evening.Leg("to wait inside the study", true, (9f, 14.15f), (10.4f, 14.4f));
        evening.Wait("the gallery man going east past the stair", () => evening.GalleryManGoingEastPast(21f), 120f, crouched: true);
        evening.Leg("back along the gallery and the passage", true, (12f, 16.3f), (12f, 18.5f), (26.35f, 18.5f), (26.35f, 15.5f), (29.5f, 15.5f));
        evening.Leg("down the back stair and out by the hall", false, (29.5f, 13.6f), (29.5f, 8f), (29.5f, 6f), (27.4f, 6f), (22.6f, 5f), (22f, 1.6f), (22f, -3f), (22f, -12f), (22f, -15.5f));
    }

    private void Finish(Evening evening, string way)
    {
        GameSim sim = evening.Sim;
        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("phone"));
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("unchallenged"));
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("guests"));
        Assert.Equal(0, sim.Mission.Stats.Alarms);
        Assert.Equal(0, sim.Mission.Stats.Kills + sim.Mission.Stats.KnockOuts);
        output.WriteLine($"Covert by {way}: {sim.Mission.Stats.Seconds:0} s.");

        // The par is a careful player's time by the quicker way, with a little in hand.
        Assert.InRange(sim.Level.Def.Mission!.TargetSeconds, sim.Mission.Stats.Seconds * 0.6f, sim.Mission.Stats.Seconds * 1.6f);
    }

    [Fact]
    public void Covert_ByTheBackStairInAWaitersJacket_TheTelephoneAndTheLedger_NeverChallenged()
    {
        Level level = Bays.BuildRig(Embassy.Bay, RigTime.Night, -1, []);
        Evening evening = new(output, level);
        GuestThenWaiterThenTheBreaker(evening, level);
        evening.Leg("back up through the kitchen and the dining room to the pantry", false,
            (32f, 18.9f), (39f, 18.9f), (39f, 15.6f), (41.5f, 15.5f), (41.5f, 17.2f), (41.5f, 21.2f), (41.5f, 23f), (38.5f, 23.2f), (37.9f, 16.2f), (35.5f, 15.2f), (35.5f, 12.6f), (32.6f, 12.4f), (32.2f, 6f), (29.5f, 6f));
        evening.Leg("up the back stair", false, (29.5f, 8.8f), (29.5f, 14.3f), (29.5f, 15.5f));
        TheOffice(evening, level);
        TheStudyAndBack(evening, level);
        Finish(evening, "the back stair");
    }

    [Fact]
    public void Covert_ByTheTrellis_TheTelephoneAndTheLedger_NeverChallenged()
    {
        Level level = Bays.BuildRig(Embassy.Bay, RigTime.Night, -1, []);
        Evening evening = new(output, level);
        GameSim sim = evening.Sim;
        GuestThenWaiterThenTheBreaker(evening, level);

        // Out by the kitchen's garden door and along the terrace: a waiter may. Up the trellis when the
        // terrace man has turned his back on it and is walking away.
        evening.Leg("up from the cellar and out into the garden", false,
            (32f, 18.9f), (39f, 18.9f), (39f, 15.6f), (41.5f, 15.5f), (41.5f, 17.2f), (41.5f, 21.2f), (41.5f, 23f), (38.5f, 23.4f), (36f, 25.6f), (36f, 28.2f), (29f, 29.4f));
        evening.Wait("the terrace man walking away west", () => evening.Where("sec.terrace").X < 17.5f && evening.Where("sec.terrace").X > 12f && evening.Man("sec.terrace").Speed > 0.5f
            && Vector3.Distance(evening.Where("walk.garden"), new Vector3(25f, 0f, 27f)) > 16f, 180f);
        evening.Leg("to the foot of the trellis", false, (25f, 28.4f));
        WalkerBot climber = new(sim);
        Assert.True(climber.WalkTo(25f, 26.2f, seconds: 14f), $"Stopped on the trellis at {sim.Player.Position}.");
        evening.Leg("in by the guest room", true, (23f, 26.2f), (23f, 24.4f), (22f, 21.2f));
        Assert.InRange(sim.Player.Position.Y, Up - 0.05f, Up + 0.3f);

        // Out of the guest room when the gallery man has gone by towards the office; behind him to the
        // passage, and round by the back landing to the office's other door.
        evening.Wait("the gallery man going east past the guest room", () => evening.GalleryManGoingEastPast(28f), 120f, crouched: true);
        evening.Leg("across the gallery to the passage and the back landing", true, (22f, 18.9f), (26.35f, 18.5f), (26.35f, 15.5f), (29.5f, 15.5f));
        TheOffice(evening, level);
        TheStudyAndBack(evening, level);
        Finish(evening, "the trellis");
    }

    /// <summary>Play-test: "vines you can climb outside embassy": the same evening by the ivy at the terrace's west end.</summary>
    [Fact]
    public void Covert_ByTheIvy_TheTelephoneAndTheLedger_NeverChallenged()
    {
        Level level = Bays.BuildRig(Embassy.Bay, RigTime.Night, -1, []);
        Evening evening = new(output, level);
        GameSim sim = evening.Sim;
        GuestThenWaiterThenTheBreaker(evening, level);

        // Out by the kitchen's garden door and along the terrace to its west end. The terrace man turns
        // at the ivy's foot: up it when he has started back east and is well gone.
        evening.Leg("up from the cellar and out into the garden", false,
            (32f, 18.9f), (39f, 18.9f), (39f, 15.6f), (41.5f, 15.5f), (41.5f, 17.2f), (41.5f, 21.2f), (41.5f, 23f), (38.5f, 23.4f), (36f, 25.6f), (36f, 28.2f), (29f, 29.4f));
        evening.Leg("along the terrace", false, (20f, 30.6f), (14f, 30.4f));
        float lastX = float.NaN;
        evening.Wait("the terrace man walking away east", () =>
        {
            float x = evening.Where("sec.terrace").X;
            bool goingEast = !float.IsNaN(lastX) && x > lastX + 1e-4f;
            lastX = x;
            return goingEast && x > 17f && Vector3.Distance(evening.Where("walk.garden"), new Vector3(11.8f, 0f, 27f)) > 14f;
        }, 180f);
        evening.Leg("to the foot of the ivy", false, (11.8f, 28.4f));
        WalkerBot climber = new(sim);
        Assert.True(climber.WalkTo(11.8f, 26.2f, seconds: 14f), $"Stopped on the ivy at {sim.Player.Position}.");
        evening.Leg("in by the west guest room", true, (13.1f, 26.2f), (13.1f, 24.2f), (11f, 21.2f));
        Assert.InRange(sim.Player.Position.Y, Up - 0.05f, Up + 0.3f);

        // The key is in the office, at the far end: behind the gallery man when he has gone by east.
        evening.Wait("the gallery man going east past the stair", () => evening.GalleryManGoingEastPast(24f), 120f, crouched: true);
        evening.Leg("along the gallery to the passage and the back landing", true, (11f, 18.6f), (26.35f, 18.5f), (26.35f, 15.5f), (29.5f, 15.5f));
        TheOffice(evening, level);
        TheStudyAndBack(evening, level);
        Finish(evening, "the ivy");
    }
}
