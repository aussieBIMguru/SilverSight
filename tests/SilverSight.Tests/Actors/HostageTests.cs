using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Actors;

/// <summary>
/// Hostages and civilians (R12 P2, BRIEF §9): every change of state, the captor's clock, and the count the
/// mission keeps of who got out.
/// </summary>
public sealed class HostageTests
{
    private static readonly PlayerCommand HoldUse = PlayerCommand.Idle with { Buttons = CommandButtons.Use };
    private static readonly Vector3 HostageAt = new(3f, 0f, 3f);

    /// <summary>
    /// Two rooms with a door between. West: a hostage held in the corner, her captor two metres off with
    /// his back to the room, a doctor, and the player by the door. East is the way out.
    /// </summary>
    private static GameSim World(bool follows = true, string difficulty = "secret", bool captor = true, bool guardsThink = false, Vector3? playerAt = null)
    {
        Level level = TwoHalls(new DoorDef(DoorKind.Slide, "door_metal"), b =>
        {
            b.Guard("captor", "west", new Vector3(5f, 0f, 3f), 90f, new GuardDef());
            b.Person("hostage", "west", HostageAt, -90f, "crew_woman", FigureRole.Hostage, captor ? "captor" : null, follows);
            b.Person("doctor", "west", new Vector3(8f, 0f, 8.5f), 180f, "coat_woman", FigureRole.Civilian);
            b.Mission = new MissionDef("Test")
            {
                Objectives =
                [
                    new ObjectiveDef("rescue", ObjectiveKind.Rescue, "Get the hostage out"),
                    new ObjectiveDef("leave", ObjectiveKind.Escape, "Leave") { Targets = ["east"] },
                ],
            };
        });
        GameSim sim = new(level, playerAt ?? new Vector3(9f, 0f, 5f), 90f * MathF.PI / 180f, difficulty: Difficulty.Find(difficulty), guardTuning: Quiet);
        sim.Guards.Frozen = !guardsThink;
        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Holster }, Step);
        Run(sim, 0.5f);
        Clear(sim);
        return sim;
    }

    private static Person Hostage(GameSim sim) => sim.People.All.Single(person => person.Def.Id == "hostage");

    private static Person Doctor(GameSim sim) => sim.People.All.Single(person => person.Def.Id == "doctor");

    private static FigureState BodyOf(GameSim sim, Person person) => sim.Figures.States[person.Figure];

    private static void Face(GameSim sim, Vector3 point)
    {
        Vector3 to = point - sim.Player.Position;
        sim.Step(PlayerCommand.Idle with { LookYaw = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - sim.Player.Yaw, MathF.Tau) }, Step);
    }

    /// <summary>Walks to the hostage, faces her, and holds Use until she is free.</summary>
    private static void FreeHer(GameSim sim)
    {
        Assert.True(new WalkerBot(sim).WalkTo(HostageAt.X + 1.1f, HostageAt.Z + 0.6f));
        Face(sim, HostageAt);
        Run(sim, People.FreeSeconds + 0.1f, HoldUse);
        sim.Step(PlayerCommand.Idle, Step);
    }

    [Fact]
    public void AHostage_IsHeldUntilFreed_ByHoldingUseBesideHer_AndOneHoldFreesOne()
    {
        GameSim sim = World();
        Person hostage = Hostage(sim);
        Assert.Equal(PersonState.Held, hostage.State);
        Assert.Equal("held", BodyOf(sim, hostage).ClipName);
        Assert.Equal(1, sim.People.Hostages);

        // Across the room, Use does nothing to her and there is nothing to say.
        Run(sim, 2f, HoldUse);
        Assert.Equal(PersonState.Held, hostage.State);
        Assert.Equal(UsePrompt.None, sim.People.Prompt);

        Assert.True(new WalkerBot(sim).WalkTo(HostageAt.X + 1.1f, HostageAt.Z + 0.6f));
        Face(sim, HostageAt);
        Assert.Equal(new UsePrompt("FREE HOSTAGE", 0f, true), sim.People.Prompt);

        // Half the time, then letting go: nothing, and the count starts again.
        Run(sim, People.FreeSeconds * 0.5f, HoldUse);
        Assert.Equal("FREEING", sim.People.Prompt.Text);
        Assert.InRange(sim.People.Prompt.Progress, 0.4f, 0.6f);
        Run(sim, 0.2f);
        Assert.Equal(0f, hostage.FreeProgress);

        Clear(sim);
        Run(sim, People.FreeSeconds + 0.1f, HoldUse);
        Assert.Equal(PersonState.Following, hostage.State);
        Assert.Contains("HOSTAGE FREED: THEY WILL FOLLOW YOU", sim.Messages);
        Assert.True(BodyOf(sim, hostage).GivesWay);
    }

    [Fact]
    public void AFreedHostage_FollowsThroughTheDoor_IsSafeAtTheWayOut_AndTheMissionIsWon()
    {
        GameSim sim = World();
        FreeHer(sim);
        Person hostage = Hostage(sim);

        WalkerBot bot = new(sim);
        Assert.True(bot.WalkTo(11f, 5f));
        Assert.True(bot.WalkTo(18f, 5f));
        float took = RunUntil(sim, () => hostage.State == PersonState.Safe, 15f);

        Assert.True(took >= 0f || hostage.State == PersonState.Safe, $"She never got there: she is at {BodyOf(sim, hostage).Position}, {hostage.State}.");
        Assert.Equal("east", sim.Level.Rooms[BodyOf(sim, hostage).Room].Def.Id);
        Assert.Equal(1, sim.People.HostagesSafe);
        Run(sim, 2 * Step);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("rescue"));
        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);
        Assert.Equal(1, sim.Mission.Stats.HostagesSaved);
    }

    [Fact]
    public void AFollower_StopsAFewPacesBehind_AndThePlayerWalksThroughHerButNotThroughSomeoneHeld()
    {
        GameSim sim = World();
        Person hostage = Hostage(sim);

        // Held: she is solid. Walking at her stops short.
        new WalkerBot(sim).WalkTo(HostageAt.X, HostageAt.Z, seconds: 4f);
        Assert.True(PlanDistance(sim.Player.Position, HostageAt) > 0.5f);

        Face(sim, HostageAt);
        Run(sim, People.FreeSeconds + 0.1f, HoldUse);
        Assert.Equal(PersonState.Following, hostage.State);

        // Following: the player can walk straight through where she stands.
        Vector3 where = BodyOf(sim, hostage).Position;
        Assert.True(new WalkerBot(sim).WalkTo(where.X - 0.8f, where.Z - 0.8f, seconds: 4f));

        // Out in the room she comes after, and stops short of the player.
        Assert.True(new WalkerBot(sim).WalkTo(8f, 6f));
        Run(sim, 4f);
        float gap = PlanDistance(sim.Player.Position, BodyOf(sim, hostage).Position);
        Assert.InRange(gap, 1f, People.FollowGap + 0.3f);
        Assert.Equal("idle", BodyOf(sim, hostage).ClipName);
    }

    [Fact]
    public void WithThePlayerStandingJustInsideTheWayOut_AFollowerComesAllTheWayIn()
    {
        // Found by the bot on the rig: it stood on the helipad, the crew stopped their usual few paces
        // behind it on the ramp, and nobody was ever safe.
        GameSim sim = World();
        FreeHer(sim);
        Person hostage = Hostage(sim);

        // A pace inside the east room: nearer the doorway than a follower's gap.
        WalkerBot bot = new(sim);
        Assert.True(bot.WalkTo(11f, 5f));
        Assert.True(bot.WalkTo(13.2f, 5f));
        float took = RunUntil(sim, () => hostage.State == PersonState.Safe, 15f);

        Assert.True(took >= 0f, $"She stopped at {BodyOf(sim, hostage).Position} in {sim.Level.Rooms[BodyOf(sim, hostage).Room].Def.Id}, {hostage.State}.");
    }

    [Fact]
    public void TwoFollowers_DoNotEndUpStandingInOneAnother()
    {
        Level level = TwoHalls(null, b =>
        {
            b.Person("one", "west", new Vector3(3f, 0f, 3f), 0f, "crew", FigureRole.Hostage);
            b.Person("two", "west", new Vector3(3f, 0f, 4.2f), 0f, "crew_woman", FigureRole.Hostage);
        });
        GameSim sim = new(level, new Vector3(4.2f, 0f, 3.6f), 90f * MathF.PI / 180f, guardTuning: Quiet);
        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Holster }, Step);

        // Free one, then the other.
        foreach (Person person in sim.People.All)
        {
            Face(sim, sim.Figures.States[person.Figure].Position);
            Run(sim, People.FreeSeconds + 0.1f, HoldUse);
            sim.Step(PlayerCommand.Idle, Step);
            Assert.Equal(PersonState.Following, person.State);
        }

        // Lead them across the room and stop.
        Assert.True(new WalkerBot(sim).WalkTo(10f, 7f));
        Run(sim, 5f);

        float between = PlanDistance(sim.Figures.States[sim.People.All[0].Figure].Position, sim.Figures.States[sim.People.All[1].Figure].Position);
        Assert.True(between > Figures.BodyRadius * 1.5f, $"They are {between:0.00} m apart.");
    }

    [Fact]
    public void AHostageSetToLeaveAlone_OpensTheDoorAndRunsForTheWayOut()
    {
        GameSim sim = World(follows: false);
        FreeHer(sim);
        Person hostage = Hostage(sim);
        Assert.Equal(PersonState.Leaving, hostage.State);
        Assert.Contains("HOSTAGE FREED: THEY ARE MAKING FOR THE WAY OUT", sim.Messages);

        // The player stays where they are.
        float took = RunUntil(sim, () => hostage.State == PersonState.Safe, 20f);

        Assert.True(took >= 0f, $"She never got there: she is at {BodyOf(sim, hostage).Position}.");
        Assert.Equal("west", sim.Level.Rooms[sim.Player.Room].Def.Id);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("rescue"));
        Assert.Contains("HOSTAGE SAFE: 1 OF 1", sim.Messages);
    }

    [Theory]
    [InlineData("agent", People.WarningSecondsEasy)]
    [InlineData("secret", People.WarningSeconds)]
    [InlineData("covert", People.WarningSeconds)]
    public void ACaptorWhoSeesYou_ShoutsTurnsOnHisHostageAndCounts_ThenShoots_AndItIsNotYourKill(string difficulty, float seconds)
    {
        GameSim sim = World(difficulty: difficulty, guardsThink: true);
        Person hostage = Hostage(sim);
        GuardState captor = sim.Guards.All[hostage.Captor];

        // Unseen, nothing happens however long you wait.
        Run(sim, 3f);
        Assert.Equal(0f, hostage.WarningLeft);
        Assert.False(captor.TurnedOnHostage);

        captor.HasSpotted = true;
        Run(sim, 2 * Step);
        Assert.True(captor.TurnedOnHostage);
        Assert.Contains(sim.Guards.Spoken, line => line.Shout && line.Text == People.HostageThreat[0]);
        Assert.Contains("A HOSTAGE IS IN DANGER", sim.Messages);
        Assert.Equal(seconds, hostage.WarningLeft, 1);

        // He stands and counts: a clock, not a coin toss. She is alive to the last moment.
        Run(sim, seconds - 0.3f);
        Assert.True(BodyOf(sim, hostage).IsAlive);
        Assert.Equal(PersonState.Held, hostage.State);

        Run(sim, 0.5f);
        Assert.False(BodyOf(sim, hostage).IsAlive);
        Assert.Equal(PersonState.Dead, hostage.State);
        Assert.False(captor.TurnedOnHostage);
        Assert.Equal(1, sim.People.HostagesDead);
        Assert.Equal(0, sim.Mission.Stats.Kills);
        Assert.Equal(0, sim.Mission.Stats.CiviliansHarmed);
        Assert.Equal(1, sim.Mission.Stats.HostagesLost);
        Assert.Equal(ObjectiveState.Failed, sim.Mission.StateOf("rescue"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void StoppingTheCaptorInTime_SavesHer_AndHeDoesNotStartAgain(bool handsUp)
    {
        GameSim sim = World(guardsThink: true);
        Person hostage = Hostage(sim);
        GuardState captor = sim.Guards.All[hostage.Captor];
        captor.HasSpotted = true;
        Run(sim, 1.5f);
        Assert.True(captor.TurnedOnHostage);

        if (handsUp)
        {
            captor.Mind = GuardMind.HandsUp;
        }
        else
        {
            sim.Figures.KnockOut(captor.Figure, sim.Seconds, sim.Events);
        }

        Run(sim, People.WarningSeconds + 2f);

        Assert.True(BodyOf(sim, hostage).IsAlive);
        Assert.Equal(PersonState.Held, hostage.State);
        Assert.False(captor.TurnedOnHostage);
        Assert.Equal(0f, hostage.WarningLeft);
    }

    [Fact]
    public void TheAlarm_StartsTheClockToo_ButAHostageWithNoCaptorIsInNoDanger()
    {
        GameSim sim = World(guardsThink: true);
        sim.Guards.RaiseAlarmAt(new Vector3(20f, 0f, 5f), sim.Level.RoomIndex("east"), sim.Events);
        Run(sim, 2 * Step);
        Assert.True(Hostage(sim).WarningLeft > 0f);

        GameSim alone = World(captor: false, guardsThink: true);
        alone.Guards.RaiseAlarmAt(new Vector3(20f, 0f, 5f), alone.Level.RoomIndex("east"), alone.Events);
        alone.Guards.All[0].HasSpotted = true;
        Run(alone, People.WarningSeconds + 2f);
        Assert.True(BodyOf(alone, Hostage(alone)).IsAlive);
    }

    [Fact]
    public void WithThePlayerElsewhere_NeitherAnAlarmNorASighting_StartsTheClock_UntilTheyComeIntoTheRoom()
    {
        // Gavin, 23 Dec 2026: an alarm anywhere on the rig had both hostages shot before he got near them.
        GameSim sim = World(playerAt: new Vector3(18f, 0f, 5f));
        Person hostage = Hostage(sim);
        GuardState captor = sim.Guards.All[hostage.Captor];
        sim.Guards.RaiseAlarmAt(new Vector3(20f, 0f, 5f), sim.Level.RoomIndex("east"), sim.Events);
        captor.HasSpotted = true;

        Run(sim, People.WarningSeconds + 3f);
        Assert.Equal(0f, hostage.WarningLeft);
        Assert.False(captor.TurnedOnHostage);
        Assert.True(BodyOf(sim, hostage).IsAlive);
        Assert.DoesNotContain("A HOSTAGE IS IN DANGER", sim.Messages);

        // Through the door: now he shouts, and the count gives time to stop him.
        WalkerBot bot = new(sim);
        Assert.True(bot.WalkTo(13.5f, 5f));
        bot.WalkTo(10.5f, 5f, seconds: 4f);
        Assert.Equal("west", sim.Level.Rooms[sim.Player.Room].Def.Id);
        Assert.True(captor.TurnedOnHostage);
        Assert.InRange(hostage.WarningLeft, 0.5f, People.WarningSeconds);
        Assert.True(BodyOf(sim, hostage).IsAlive);
    }

    [Fact]
    public void AShotNearby_DropsAFollowerToTheFloor_AndSheGetsUpWhenItIsQuiet_OrWhenCalmed()
    {
        GameSim sim = World();
        FreeHer(sim);
        Person hostage = Hostage(sim);

        sim.People.OnGunshot(sim.Player.Position);
        Run(sim, Step);
        Assert.Equal(PersonState.Cowering, hostage.State);
        Assert.Equal("cower", BodyOf(sim, hostage).ClipName);

        // More shooting keeps her down; quiet lets her up.
        Run(sim, People.FrightSeconds - 0.5f);
        sim.People.OnGunshot(sim.Player.Position);
        Run(sim, People.FrightSeconds - 0.5f);
        Assert.Equal(PersonState.Cowering, hostage.State);
        Run(sim, 1f);
        Assert.Equal(PersonState.Following, hostage.State);

        // Use beside her gets her up at once.
        sim.People.OnGunshot(sim.Player.Position);
        Run(sim, Step);
        Assert.True(new WalkerBot(sim).WalkTo(BodyOf(sim, hostage).Position.X + 1f, BodyOf(sim, hostage).Position.Z, seconds: 4f));
        Face(sim, BodyOf(sim, hostage).Position);
        Assert.Equal("CALM THEM", sim.People.Prompt.Text);
        Run(sim, 2 * Step, HoldUse);
        Assert.Equal(PersonState.Following, hostage.State);

        // A shot far away frightens nobody.
        sim.People.OnGunshot(new Vector3(23f, 0f, 9f) + Vector3.UnitX * People.ShotFrightMetres);
        Run(sim, Step);
        Assert.Equal(PersonState.Following, hostage.State);
    }

    [Fact]
    public void ACivilian_CowersAtAGunPointedHerWay_OrAShot_ButNotAtAGunPutAway()
    {
        GameSim sim = World();
        Person doctor = Doctor(sim);
        Vector3 her = BodyOf(sim, doctor).Position;
        Assert.Equal(PersonState.Calm, doctor.State);

        // Gun away, facing her from three metres: she carries on.
        Assert.True(new WalkerBot(sim).WalkTo(her.X, her.Z - 3f));
        Face(sim, her);
        Run(sim, 1f);
        Assert.Equal(PersonState.Calm, doctor.State);

        // Gun drawn and pointed at her: down she goes.
        Run(sim, 1.5f, PlayerCommand.Idle with { SelectWeapon = 1 });
        Assert.Equal(PersonState.Cowering, doctor.State);
        Assert.Equal("cower", BodyOf(sim, doctor).ClipName);

        // She stays down while it is on her, and is counted as unharmed.
        Run(sim, People.FrightSeconds + 1f);
        Assert.Equal(PersonState.Cowering, doctor.State);
        Assert.Equal(0, sim.Mission.Stats.CiviliansHarmed);

        // A second world: gun drawn but pointed away. Only a shot moves her.
        GameSim other = World();
        Person second = Doctor(other);
        Assert.True(new WalkerBot(other).WalkTo(her.X, her.Z - 3f));
        Face(other, her + new Vector3(0f, 0f, -20f));
        Run(other, 1.5f, PlayerCommand.Idle with { SelectWeapon = 1 });
        Assert.Equal(PersonState.Calm, second.State);
        Run(other, 2 * Step, PlayerCommand.Idle with { Buttons = CommandButtons.Fire });
        Assert.Equal(PersonState.Cowering, second.State);
    }

    [Fact]
    public void HelpWithTheAim_NeverPullsOntoAHostageOrACivilian_AndShootingOneIsCounted()
    {
        GameSim sim = World();
        sim.AutoAim = 1f;
        Person hostage = Hostage(sim);
        Vector3 eye = sim.Player.Eye;
        Vector3 atHer = Vector3.Normalize(sim.Figures.StrikePoint(hostage.Figure) - eye);
        Vector3 nearlyAtHer = Vector3.Normalize(atHer + new Vector3(0f, 0f, 0.02f));

        Assert.Equal(nearlyAtHer, sim.AutoAimed(eye, nearlyAtHer, sim.Player.Room));

        // The captor beside her is fair game for it.
        Vector3 atHim = Vector3.Normalize(sim.Figures.StrikePoint(sim.Guards.All[0].Figure) - eye);
        Vector3 nearlyAtHim = Vector3.Normalize(atHim + new Vector3(0f, 0f, 0.02f));
        Assert.NotEqual(nearlyAtHim, sim.AutoAimed(eye, nearlyAtHim, sim.Player.Room));

        sim.Figures.Hurt(hostage.Figure, 1000f, sim.Seconds, sim.Events);
        Run(sim, 2 * Step);
        Assert.Equal(PersonState.Dead, hostage.State);
        Assert.Equal(1, sim.Mission.Stats.Kills);
        Assert.Equal(1, sim.Mission.Stats.CiviliansHarmed);
        Assert.Equal(ObjectiveState.Failed, sim.Mission.StateOf("rescue"));
    }

    [Fact]
    public void AFollowerOnTheMove_CostsTheHeapNothing()
    {
        GameSim sim = World();
        FreeHer(sim);
        Assert.True(new WalkerBot(sim).WalkTo(9f, 7f));
        Run(sim, 0.5f);
        Clear(sim);

        // Once through to warm up, then measured: the first pass may make things that are made only once.
        long allocated = 0;
        for (int pass = 0; pass < 2; pass++)
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 300; i++)
            {
                // The lists are emptied each step, as the game does: left to fill, their own growth would be counted.
                sim.Step(PlayerCommand.Idle with { Move = new Vector2(0f, i < 150 ? 1f : -1f) }, Step);
                sim.Events.Clear();
                sim.Messages.Clear();
            }

            allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        }

        Assert.Equal(0, allocated);
        Assert.Equal(PersonState.Following, Hostage(sim).State);
    }
}
