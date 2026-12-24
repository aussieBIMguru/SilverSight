using System.Numerics;
using SilverSight.Engine.Audio;
using SilverSight.Game;
using SilverSight.Game.Audio;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Design;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>
/// EMBASSY (R19): the level is sound and is what was agreed with Gavin: a residence with a party
/// downstairs where you pass for a guest, private rooms upstairs reached three ways, a ledger to
/// photograph in a safe whose combination is downstairs, a telephone to bug, a waiter's jacket that makes
/// the staff's rooms safe, a limit on guests killed, and a Covert rule that nobody may challenge you.
/// </summary>
public sealed class EmbassyTests(ITestOutputHelper output)
{
    private const float Step = 1f / 60f;
    private const float Up = Embassy.UpperY;

    private static Level Build(out List<string> problems)
    {
        problems = [];
        return Bays.BuildRig(Embassy.Bay, RigTime.Night, -1, problems);
    }

    /// <summary>A sim in which nobody senses or walks, and no camera watches: for trying the place itself.</summary>
    private static GameSim Quiet(Level level, string difficulty = "agent", Vector3? at = null, float yaw = 0f)
    {
        GameSim sim = at is Vector3 where
            ? Bays.NewSimAt(level, Embassy.Bay, Difficulty.Find(difficulty), where, yaw)
            : Bays.NewSim(level, Embassy.Bay, Difficulty.Find(difficulty));
        sim.Guards.Frozen = true;
        sim.Devices.Paused = true;
        return sim;
    }

    private static void SendGuardsAway(GameSim sim)
    {
        foreach (GuardState guard in sim.Guards.All)
        {
            sim.Figures.States[guard.Figure].Absent = true;
        }
    }

    private static int DeviceIndex(Level level, string id) => Enumerable.Range(0, level.Def.Devices.Count).First(i => level.Def.Devices[i].Id == id);

    private static void Hold(GameSim sim, CommandButtons buttons, float seconds, Func<bool>? until = null)
    {
        for (int i = 0; i < seconds * 60f && until?.Invoke() != true; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = buttons }, Step);
        }
    }

    [Fact]
    public void TheLevel_BuildsWithNoTrouble_AndTheCheckerFindsItPlayable()
    {
        LevelDef def = Embassy.Build(out IReadOnlyList<string> builderProblems);
        Level level = Level.Build(def);
        List<CheckProblem> found = LevelCheck.Problems(def);
        foreach (string problem in builderProblems.Concat(level.Problems).Concat(found.Select(p => $"{p.Severity}: {p.Text}")))
        {
            output.WriteLine(problem);
        }

        output.WriteLine($"{def.Rooms.Count} rooms, {def.Portals.Count} portals, {def.Figures.Count} figures, {def.Seats.Count} seats, {def.Props.Count} props, {def.Lamps.Count} lamps.");
        Assert.Empty(builderProblems);
        Assert.Empty(level.Problems);
        Assert.DoesNotContain(found, problem => problem.Severity == CheckSeverity.Error);
        Assert.DoesNotContain(found, problem => problem.Text.Contains("stands in the way", StringComparison.Ordinal));
        Assert.Empty(SilverSight.Sim.Gear.LockCheck.Problems(level, Embassy.StartPad));
        Assert.Empty(new Mission(level, Difficulty.CovertAgent).Problems);
    }

    [Fact]
    public void ItIsAPartyAtAResidence_YouArriveOnTheDriveWithACameraAndABug_AndNothingElse()
    {
        Level level = Build(out _);
        MissionDef mission = level.Def.Mission!;
        Assert.Equal("Embassy", mission.Title);
        Assert.True(mission.PassengerCover);
        Assert.Equal("GUEST", mission.CoverName);
        Assert.Equal("WAITER", mission.UniformName);

        // The party: a crowd of guests and staff, house security in plain clothes and the guard in uniform.
        FigureDef[] civilians = [.. level.Def.Figures.Where(figure => figure.Role == FigureRole.Civilian)];
        FigureDef[] guards = [.. level.Def.Figures.Where(figure => figure.Guard is { Wave: 0 })];
        Assert.True(civilians.Length >= 55, $"Only {civilians.Length} guests and staff.");
        Assert.True(civilians.Count(figure => figure.Room == Embassy.Ballroom) >= 25);
        Assert.Equal(13, guards.Length);
        Assert.Equal(6, level.Def.Figures.Count(figure => figure.Guard is { Hidden: true }));
        Assert.True(level.Def.Seats.Count >= 40);
        Assert.Equal(3, level.Def.Devices.Count(device => device.Kind == DeviceKind.Camera));
        Assert.All(Embassy.Cameras, id => Assert.Contains(level.Def.Devices, device => device.Id == id && device.Position.Y > Up));

        // Upstairs and below stairs are out of bounds for a guest; a waiter is only barred from upstairs.
        Assert.Contains(Embassy.Study, mission.Restricted);
        Assert.Contains(Embassy.Kitchen, mission.Restricted);
        Assert.DoesNotContain(Embassy.Ballroom, mission.Restricted);
        Assert.DoesNotContain(Embassy.Pantry, mission.Restricted);
        Assert.Contains(Embassy.Office, mission.UniformRestricted!);
        Assert.DoesNotContain(Embassy.Kitchen, mission.UniformRestricted!);

        // The back stair and its landing are the staff's: no guest's business, and a waiter's way up.
        Assert.Contains(Embassy.BackLanding, mission.Restricted);
        Assert.DoesNotContain(Embassy.BackLanding, mission.UniformRestricted!);
        Assert.True(mission.CrowdCover);

        GameSim sim = Quiet(level);
        Assert.Equal(Embassy.Forecourt, level.Rooms[sim.Player.Room].Def.Id);
        Assert.Equal(["camera"], sim.Weapons.Slots.Select(slot => slot.Definition.Id));
        Assert.True(sim.Devices.HasCamera);
        Assert.Equal(1, sim.Devices.Bugs);
        Assert.False(sim.Devices.HasUniform);
        Assert.Contains(level.Def.Items, item => item.Id == Embassy.Pistol && item.Room == Embassy.Cloakroom && item.Weapon == "halden_s");
        Assert.Contains(level.Def.Items, item => item.Id == Embassy.Combination && item.Room == Embassy.Smoking);
        Assert.Contains(level.Def.Items, item => item.Id == Embassy.Jacket && item.Kind == ItemKind.Uniform);
    }

    [Fact]
    public void ThreeWaysUp_TheGrandStair_TheBackStair_AndTheTrellis_EachJoinUp()
    {
        Level level = Build(out _);
        RoutePlanner planner = new(level, new BodyShape(0.3f, 1.8f, 0.4f));
        RoutePath path = new();
        Vector3 gallery = new(22f, Up, 18.65f);

        // The grand stair from the hall, and the back stair from the pantry: a walker finds each.
        Assert.True(planner.Plan(new Vector3(22f, 0f, 4f), level.RoomIndex(Embassy.Hall), gallery, level.RoomIndex(Embassy.Gallery), path));
        Assert.True(planner.Plan(new Vector3(29.5f, 0f, 6f), level.RoomIndex(Embassy.Pantry), new Vector3(29.5f, Up, 15.6f), level.RoomIndex(Embassy.BackLanding), path));

        // The trellis is a ladder: climbed from the terrace onto the balcony, then in by the guest room.
        Assert.Equal(2, level.Def.Ladders.Count);
        LadderDef trellis = level.Def.Ladders.Single(ladder => ladder.Id == "trellis");
        Assert.Equal((Embassy.Terrace, 0f, Up), (trellis.Room, trellis.BottomY, trellis.TopY));
        GameSim sim = Quiet(level, at: new Vector3(25f, 0f, 28.6f));
        SendGuardsAway(sim);
        WalkerBot bot = new(sim);
        Assert.True(bot.WalkTo(25f, 26.2f, seconds: 14f), $"Stopped on the trellis at {sim.Player.Position} in {bot.Room}.");
        Assert.Equal(Embassy.Balcony, bot.Room);
        Assert.InRange(sim.Player.Position.Y, Up - 0.05f, Up + 0.3f);
        Assert.True(bot.WalkTo(23f, 26.2f) && bot.WalkTo(23f, 24.4f) && bot.WalkTo(22f, 21.2f) && bot.WalkTo(22f, 18.9f), $"Stopped at {sim.Player.Position} in {bot.Room}.");
        Assert.Equal(Embassy.Gallery, bot.Room);
    }

    /// <summary>
    /// Play-test: "vines you can climb outside embassy to climb up to that level maybe as another route".
    /// The ivy at the west end of the terrace goes up to the west guest room's balcony, which is across
    /// the gallery from the study. A guest at its foot is a guest; at its head, an intruder.
    /// </summary>
    [Fact]
    public void TheIvy_IsClimbedFromTheTerraceToTheWestBalcony_AndComesInOppositeTheStudy()
    {
        Level level = Build(out _);
        LadderDef ivy = level.Def.Ladders.Single(ladder => ladder.Id == "ivy");
        Assert.Equal((Embassy.TerraceWest, 0f, Up, "ivy"), (ivy.Room, ivy.BottomY, ivy.TopY, ivy.Texture));
        Assert.Contains(Embassy.BalconyWest, level.Def.Mission!.Restricted);
        Assert.Contains(Embassy.BalconyWest, level.Def.Mission!.UniformRestricted!);
        Assert.DoesNotContain(Embassy.TerraceWest, level.Def.Mission!.Restricted);

        GameSim sim = Quiet(level, at: new Vector3(11.8f, 0f, 28.6f));
        sim.Guards.Frozen = false;
        SendGuardsAway(sim);
        WalkerBot bot = new(sim);
        Hold(sim, CommandButtons.None, 0.5f);
        Assert.Equal(DisguiseFault.None, sim.Guards.Fault);
        Assert.True(sim.Guards.Disguised);

        Assert.True(bot.WalkTo(11.8f, 26.2f, seconds: 14f), $"Stopped on the ivy at {sim.Player.Position} in {bot.Room}.");
        Assert.Equal(Embassy.BalconyWest, bot.Room);
        Assert.InRange(sim.Player.Position.Y, Up - 0.05f, Up + 0.3f);
        Assert.Equal(DisguiseFault.OffLimits, sim.Guards.Fault);

        // In by the glazed door, across the guest room, and out of its door: the study's is a step away.
        Assert.True(bot.WalkTo(13.1f, 26.2f) && bot.WalkTo(13.1f, 24.2f) && bot.WalkTo(11f, 21.2f) && bot.WalkTo(11f, 18.9f), $"Stopped at {sim.Player.Position} in {bot.Room}.");
        Assert.Equal(Embassy.Gallery, bot.Room);
        Assert.True(Vector2.Distance(new Vector2(sim.Player.Position.X, sim.Player.Position.Z), new Vector2(12f, 17.15f)) < 2.6f);

        // And down again the same way.
        Assert.True(bot.WalkTo(11f, 21.2f) && bot.WalkTo(13.1f, 24.2f) && bot.WalkTo(13.1f, 26.2f) && bot.WalkTo(11.8f, 26.3f), $"Stopped at {sim.Player.Position} in {bot.Room}.");
        Assert.True(bot.WalkTo(11.8f, 28.6f, seconds: 14f), $"Stopped coming down at {sim.Player.Position} in {bot.Room}.");
        Assert.InRange(sim.Player.Position.Y, -0.05f, 0.3f);
        Assert.Equal(Embassy.TerraceWest, bot.Room);

        // Men sent after someone up there go round by the stairs: nobody is left pressed against the wall under the ivy.
        RoutePlanner planner = new(level, new BodyShape(0.3f, 1.8f, 0.4f));
        RoutePath path = new();
        Assert.True(planner.Plan(new Vector3(9f, 0f, 29f), level.RoomIndex(Embassy.TerraceWest), new Vector3(13f, Up, 26.2f), level.RoomIndex(Embassy.BalconyWest), path));
        output.WriteLine($"A guard's way from the terrace to the west balcony: {path.Count} points.");
    }

    [Theory]
    [InlineData("agent")]
    [InlineData("covert")]
    public void HandsEmptyDownstairs_NobodyChallengesAGuest_AndAFreeChairCanBeTaken(string difficulty)
    {
        Level level = Build(out _);
        GameSim sim = Bays.NewSim(level, Embassy.Bay, Difficulty.Find(difficulty));
        sim.Devices.Paused = true;
        WalkerBot bot = new(sim);

        // Up the drive past the gate guards, in at the door past the man by it, and through to the ballroom.
        (float X, float Z)[] way = [(22f, -3f), (22f, 1.6f), (18.2f, 7.6f), (17.65f, 12f), (17.65f, 16.6f), (21.43f, 17.4f), (21.43f, 16.3f)];
        foreach ((float x, float z) in way)
        {
            Assert.True(bot.WalkTo(x, z, seconds: 20f), $"Stopped short of ({x}, {z}) at {sim.Player.Position} in {bot.Room}.");
            GuardState most = sim.Guards.All.MaxBy(guard => guard.Notice)!;
            output.WriteLine($"({x}, {z}): {most.Id} notice {most.Notice:0.00}, sees {most.SeesPlayer}, fault {sim.Guards.Fault}, rule {sim.Mission.StateOf("unchallenged")}");
        }

        Assert.Equal(Embassy.Ballroom, bot.Room);
        Assert.True(sim.Guards.Disguised);
        Assert.False(sim.Guards.AlarmOn);
        Assert.DoesNotContain(sim.Guards.All, guard => guard.HasSpotted);

        // Facing the free chairs under the stair: sit, and stay sat for half a minute of the party.
        sim.Step(PlayerCommand.Idle with { LookYaw = MathF.IEEERemainder(0f - sim.Player.Yaw, MathF.Tau) }, Step);
        Hold(sim, CommandButtons.None, 0.1f);
        Assert.Equal("SIT DOWN", sim.SitPrompt.Text);
        Hold(sim, CommandButtons.Use, 0.05f);
        Hold(sim, CommandButtons.None, 30f);
        Assert.True(sim.PlayerSeated);
        Assert.False(sim.Guards.Challenged);
        Assert.False(sim.Guards.AlarmOn);
        Assert.DoesNotContain(sim.Guards.All, guard => guard.HasSpotted);
        Assert.True(sim.Guards.Doubt < 0.3f, $"Doubt reached {sim.Guards.Doubt:0.00} sat among the guests.");

        // On Covert the rule against being challenged is still kept: walking in like a guest must never break it.
        Assert.Equal(difficulty == "covert" ? ObjectiveState.Open : ObjectiveState.Waiting, sim.Mission.StateOf("unchallenged"));
    }

    [Theory]
    [InlineData("covert", ObjectiveState.Failed)]
    [InlineData("agent", ObjectiveState.Waiting)]
    public void Upstairs_AGuestIsChallenged_WhichFailsTheCovertRule_AndNoOther(string difficulty, ObjectiveState rule)
    {
        Level level = Build(out _);
        GameSim sim = Bays.NewSimAt(level, Embassy.Bay, Difficulty.Find(difficulty), new Vector3(15f, Up, 18.65f), MathF.PI / 2f);
        sim.Devices.Paused = true;
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("ledger"));
        Assert.Equal(difficulty == "covert" ? ObjectiveState.Open : ObjectiveState.Waiting, sim.Mission.StateOf("unchallenged"));

        // The man who walks the gallery starts six metres off, looking this way.
        bool challenged = false;
        for (int i = 0; i < 60 * 20 && !challenged; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
            challenged = sim.Guards.Challenged;
        }

        Assert.True(challenged, "Nobody challenged a guest stood in the gallery.");
        sim.Step(PlayerCommand.Idle, Step);
        Assert.Equal(rule, sim.Mission.StateOf("unchallenged"));
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("ledger"));
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void BelowStairs_AGuestIsOutOfPlace_AndAWaitersJacketMakesItSafe(bool jacket, bool challenged)
    {
        Level level = Build(out _);
        GameSim sim = Quiet(level, at: new Vector3(36f, 0f, 24.4f), yaw: MathF.PI / 2f);
        if (jacket)
        {
            sim.Devices.Give(ItemKind.Uniform, key: Embassy.Jacket);
        }

        sim.Step(PlayerCommand.Idle, Step);
        Assert.Equal(!jacket, sim.Guards.IsRestricted(level.RoomIndex(Embassy.Kitchen)));
        Assert.True(sim.Guards.IsRestricted(level.RoomIndex(Embassy.Gallery)));

        // The man from the service corridor is brought to stand four metres off in the kitchen, looking at you.
        GuardState watcher = sim.Guards.All.First(guard => guard.Id == "sec.service");
        bool was = false;
        for (int i = 0; i < 60 * 15; i++)
        {
            sim.Guards.Frozen = true;
            sim.Figures.Place(watcher.Figure, new Vector3(32.4f, 0f, 24.4f), -MathF.PI / 2f, sim.Player.Room);
            sim.Guards.Frozen = false;
            sim.Step(PlayerCommand.Idle, Step);
            was |= sim.Guards.Challenged;
        }

        Assert.True(watcher.SeesPlayer || was);
        Assert.Equal(challenged, was);
    }

    [Fact]
    public void TheCombinationOpensTheSafe_TheLedgerIsPhotographedAndLeft_ByHoldingUseOrByTheShutter()
    {
        Level level = Build(out _);
        int safe = DeviceIndex(level, Embassy.Safe), ledger = DeviceIndex(level, Embassy.Ledger);

        foreach (bool shutter in (bool[])[false, true])
        {
            GameSim sim = Quiet(level, at: new Vector3(7.3f, Up, 14.15f), yaw: MathF.PI / 2f);
            SendGuardsAway(sim);
            Hold(sim, CommandButtons.None, 0.2f);

            // Without the slip it is a safe to crack, and what is in it cannot be got at.
            Assert.Equal("CRACK SAFE", sim.Devices.Prompt.Text);
            sim.Devices.Give(ItemKind.Code, key: Embassy.Combination);
            Hold(sim, CommandButtons.None, 0.1f);
            Assert.Equal("OPEN SAFE", sim.Devices.Prompt.Text);
            // It takes real seconds, with the slip in hand: this was a two-second job in a thirty-second mission.
            Hold(sim, CommandButtons.Use, Embassy.SafeSeconds - 0.5f);
            Assert.False(sim.Devices.Status[safe].Opened);
            Hold(sim, CommandButtons.Use, 2f, () => sim.Devices.Status[safe].Opened);
            Assert.True(sim.Devices.Status[safe].Opened);
            Hold(sim, CommandButtons.None, 0.2f);
            Assert.Equal("PHOTOGRAPH", sim.Devices.Prompt.Text);
            Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("ledger"));

            if (shutter)
            {
                // The camera in the hand: one press of the shutter is not the whole ledger.
                sim.Step(PlayerCommand.Idle with { SelectWeapon = 1 }, Step);
                Hold(sim, CommandButtons.None, 1.5f);
                Assert.Equal("camera", sim.Weapons.Current?.Definition.Id);
                Hold(sim, CommandButtons.Fire, 0.05f);
                Hold(sim, CommandButtons.None, 0.2f);
                Assert.Contains("MANY PAGES: HOLD USE TO PHOTOGRAPH THEM", sim.Messages);
                Assert.False(sim.Devices.Status[ledger].Planted);
            }

            Hold(sim, CommandButtons.Use, Embassy.LedgerSeconds - 0.5f);
            Assert.False(sim.Devices.Status[ledger].Planted);
            Hold(sim, CommandButtons.Use, 2f, () => sim.Devices.Status[ledger].Planted);
            Hold(sim, CommandButtons.None, 0.1f);
            Assert.True(sim.Devices.Status[ledger].Planted);
            Assert.Contains(Embassy.Photographs, sim.Devices.Quest);
            Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("ledger"));

            // After that the shutter finds nothing more to photograph.
            if (shutter)
            {
                Hold(sim, CommandButtons.None, 1f);
                sim.Messages.Clear();
                Hold(sim, CommandButtons.Fire, 0.05f);
                Hold(sim, CommandButtons.None, 0.2f);
                Assert.Contains("NOTHING HERE TO PHOTOGRAPH", sim.Messages);
            }
        }
    }

    [Theory]
    [InlineData("secret", ObjectiveState.Done)]
    [InlineData("agent", ObjectiveState.Waiting)]
    public void TheAmbassadorsTelephone_CanBeBugged_WhichSecretAsksFor(string difficulty, ObjectiveState after)
    {
        Level level = Build(out _);
        GameSim sim = Quiet(level, difficulty, new Vector3(35.4f, Up, 10.75f));
        SendGuardsAway(sim);
        int phone = DeviceIndex(level, Embassy.Phone);
        Hold(sim, CommandButtons.None, 0.2f);
        Assert.Equal("PLANT BUG", sim.Devices.Prompt.Text);
        Hold(sim, CommandButtons.Use, 4f, () => sim.Devices.Status[phone].Planted);
        Hold(sim, CommandButtons.None, 0.1f);
        Assert.True(sim.Devices.Status[phone].Planted);
        Assert.Equal(0, sim.Devices.Bugs);
        Assert.Equal(after, sim.Mission.StateOf("phone"));
    }

    [Theory]
    [InlineData("agent", 5)]
    [InlineData("secret", 3)]
    [InlineData("covert", 0)]
    public void YouMayKillSoManyGuestsAndStaff_AndNoMore_AndWhatAGuardsBulletDoesIsNotCounted(string difficulty, int allowed)
    {
        Level level = Build(out _);
        GameSim sim = Quiet(level, difficulty);
        int[] guests = [.. Enumerable.Range(0, level.Figures.Count).Where(i => level.Figures[i].Def.Role == FigureRole.Civilian)];

        sim.Mission.NoteGuardHit(guests[^1], sim.Tick + 1);
        sim.Figures.Hurt(guests[^1], 1000f, sim.Seconds, sim.Events);
        sim.Step(PlayerCommand.Idle, Step);
        Assert.Equal(0, sim.Mission.Stats.CiviliansKilled);

        for (int i = 0; i < allowed; i++)
        {
            sim.Figures.Hurt(guests[i], 1000f, sim.Seconds, sim.Events);
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.Equal(allowed, sim.Mission.Stats.CiviliansKilled);
        Assert.NotEqual(ObjectiveState.Failed, sim.Mission.StateOf("guests"));
        sim.Figures.Hurt(guests[allowed], 1000f, sim.Seconds, sim.Events);
        sim.Step(PlayerCommand.Idle, Step);
        Assert.Equal(ObjectiveState.Failed, sim.Mission.StateOf("guests"));
    }

    /// <summary>Walks a list of points in order, saying where it stuck if it does.</summary>
    private static void Walk(GameSim sim, WalkerBot bot, params (float X, float Z)[] points)
    {
        foreach ((float x, float z) in points)
        {
            Assert.True(bot.WalkTo(x, z, seconds: 25f), $"Stopped short of ({x}, {z}) at {sim.Player.Position} in {bot.Room}.");
        }
    }

    /// <summary>With the key in the pocket: to the plate beside the study door, and Use.</summary>
    private static void UnlockTheStudy(GameSim sim, Level level, WalkerBot bot)
    {
        int door = SilverSight.Sim.Gear.Devices.DoorNear(level, new Vector2(12f, 17.15f));
        Assert.True(door >= 0 && sim.State.DoorLocked[door], "The study door should be locked.");
        Assert.True(bot.WalkTo(12.9f, 18.3f, seconds: 20f), $"Stopped short of the study's lock at {sim.Player.Position}.");
        sim.Step(PlayerCommand.Idle with { LookYaw = MathF.IEEERemainder(0f - sim.Player.Yaw, MathF.Tau) }, Step);
        Hold(sim, CommandButtons.None, 0.2f);
        // A key in the pocket also opens the door when it is tried (VIENNA's rule), so the plate may
        // already say so if the walk here brushed the door.
        Assert.Contains(sim.Devices.Prompt.Text, (string[])["USE KEY", "UNLOCKED"]);
        Hold(sim, CommandButtons.Use, 3f, () => !sim.State.DoorLocked[door]);
        Assert.False(sim.State.DoorLocked[door]);
    }

    private static void OpenSafeAndPhotograph(GameSim sim, Level level)
    {
        int safe = DeviceIndex(level, Embassy.Safe), ledger = DeviceIndex(level, Embassy.Ledger);
        sim.Step(PlayerCommand.Idle with { LookYaw = MathF.IEEERemainder(MathF.PI / 2f - sim.Player.Yaw, MathF.Tau) }, Step);
        Hold(sim, CommandButtons.None, 0.2f);
        Hold(sim, CommandButtons.Use, Embassy.SafeSeconds + 2f, () => sim.Devices.Status[safe].Opened);
        Hold(sim, CommandButtons.None, 0.2f);
        Hold(sim, CommandButtons.Use, Embassy.LedgerSeconds + 2f, () => sim.Devices.Status[ledger].Planted);
        Hold(sim, CommandButtons.None, 0.2f);
        Assert.True(sim.Devices.Status[ledger].Planted, $"The ledger was not photographed from {sim.Player.Position}: '{sim.Devices.Prompt.Text}'.");
    }

    [Fact]
    public void TheWholeEvening_InByTheFrontDoor_UpTheGrandStair_AndOutByTheGate()
    {
        // The place itself, with nobody about and no camera watching.
        Level level = Build(out _);
        GameSim sim = Quiet(level);
        SendGuardsAway(sim);
        sim.Devices.Give(ItemKind.Key, key: Embassy.StudyKey);
        WalkerBot bot = new(sim);

        // The drive, the hall, the smoking room for his combination; then the stair, the gallery, the study.
        Walk(sim, bot, (22f, -3f), (22f, 1.6f), (17.4f, 7.5f), (14.6f, 7.5f), (11.8f, 8.4f), (11.8f, 12.5f), (13.7f, 12.75f));
        Assert.Contains(Embassy.Combination, sim.Devices.Keys);
        Assert.Contains(sim.Messages, message => message.Contains("22-9-35", StringComparison.Ordinal) && message.Contains("STUDY SAFE", StringComparison.Ordinal));
        Walk(sim, bot, (11.8f, 12.5f), (11.8f, 8.4f), (14.6f, 7.5f), (17.4f, 7.5f), (21f, 8f), (21f, 14.8f), (22f, 16f), (22f, 18.65f), (13.4f, 18.5f));
        UnlockTheStudy(sim, level, bot);
        Walk(sim, bot, (12f, 18.4f), (12f, 16.2f), (9f, 14.15f), (7.3f, 14.15f));
        Assert.Equal(Embassy.Study, bot.Room);
        OpenSafeAndPhotograph(sim, level);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("ledger"));

        // Back the way you came, and out between the gate piers.
        Walk(sim, bot, (12f, 16.2f), (12f, 18.65f), (22f, 18.65f), (22f, 16f), (21f, 14f), (21f, 8f), (22f, 1.6f), (22f, -3f), (22f, -12f), (22f, -15.5f));
        Assert.Equal(Embassy.Gate, bot.Room);
        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);


    }

    [Fact]
    public void TheOtherWay_ThroughTheBallroom_UpTheTrellis_DownTheBackStair_AndOutByTheLane()
    {
        Level level = Build(out _);
        GameSim sim = Quiet(level);
        SendGuardsAway(sim);
        sim.Devices.Give(ItemKind.Code, key: Embassy.Combination);
        sim.Devices.Give(ItemKind.Key, key: Embassy.StudyKey);
        WalkerBot bot = new(sim);

        // Through the hall and the ballroom's crowd, out of a garden door, along the terrace and up the trellis.
        Walk(sim, bot, (22f, -3f), (22f, 1.6f), (22.6f, 7f), (26.35f, 8.6f), (26.35f, 15.6f), (23.4f, 20.6f), (17.2f, 24.6f), (16f, 26f), (16f, 28.3f), (25f, 28.3f));
        Assert.True(bot.WalkTo(25f, 26.2f, seconds: 14f), $"Stopped on the trellis at {sim.Player.Position} in {bot.Room}.");
        Walk(sim, bot, (23f, 26.2f), (23f, 24.4f), (22f, 21.2f), (22f, 18.65f), (13.4f, 18.5f));
        UnlockTheStudy(sim, level, bot);
        Walk(sim, bot, (12f, 18.4f), (12f, 16.2f), (9f, 14.15f), (7.3f, 14.15f));
        OpenSafeAndPhotograph(sim, level);

        // Along the gallery to the passage, down the back stair to the pantry, through the dining room
        // and the kitchen, down to the cellar, and out by the staff door into the lane.
        Walk(sim, bot, (12f, 16.2f), (12f, 18.65f), (26.35f, 18.65f), (26.35f, 15.5f), (29.5f, 15.5f), (29.5f, 8f), (29.5f, 6f), (32.2f, 6f), (32.6f, 12.4f), (35.5f, 12.6f), (35.5f, 15.6f),
            (37.9f, 16.2f), (37.9f, 23f), (41.5f, 23f), (41.5f, 16f), (41.5f, 15.5f), (44.4f, 15.5f), (44.4f, 20.6f), (44.2f, 29f), (45.5f, 32.5f));
        Assert.Equal(Embassy.LaneEnd, bot.Room);
        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);
    }

    [Fact]
    public void LeftAlone_EveryManOnARoundWalksIt_AndAGuestOnTheDriveIsNobodysBusiness()
    {
        Level level = Build(out _);
        GameSim sim = Bays.NewSim(level, Embassy.Bay, Difficulty.SecretAgent);
        sim.Devices.Paused = true;
        GuardState[] walkers = [.. sim.Guards.All.Where(guard => guard.Def is { Wave: 0, Route.Length: > 1 })];
        Vector3[] began = [.. walkers.Select(guard => sim.Figures.States[guard.Figure].Position)];
        float[] furthest = new float[walkers.Length];
        for (int i = 0; i < 60 * 75; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
            for (int w = 0; w < walkers.Length && i % 30 == 0; w++)
            {
                furthest[w] = MathF.Max(furthest[w], Vector3.Distance(began[w], sim.Figures.States[walkers[w].Figure].Position));
            }
        }

        Assert.Equal(8, walkers.Length);
        for (int w = 0; w < walkers.Length; w++)
        {
            output.WriteLine($"{walkers[w].Id}: {furthest[w]:0.0} m");
            Assert.True(furthest[w] > 3f, $"'{walkers[w].Id}' never got far from his post: {furthest[w]:0.0} m.");
        }

        Assert.False(sim.Guards.AlarmOn);
        Assert.DoesNotContain(sim.Guards.All, guard => guard.HasSpotted);
        Assert.True(sim.Guards.All.Single(guard => guard.Id == "sec.office").Seated);
    }

    [Fact]
    public void WaitersAndGuestsWithSomewhereToBe_WalkTheirRounds_AndStopForAFright()
    {
        Level level = Build(out _);
        GameSim sim = Quiet(level);
        int[] strollers = [.. Enumerable.Range(0, level.Figures.Count).Where(i => level.Figures[i].Def.Round.Length > 1)];
        Assert.Equal(11, strollers.Length);
        Vector3[] began = [.. strollers.Select(figure => sim.Figures.States[figure].Position)];
        float[] furthest = new float[strollers.Length];
        for (int i = 0; i < 60 * 80; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
            for (int s = 0; s < strollers.Length && i % 20 == 0; s++)
            {
                furthest[s] = MathF.Max(furthest[s], Vector3.Distance(began[s], sim.Figures.States[strollers[s]].Position));
            }
        }

        for (int s = 0; s < strollers.Length; s++)
        {
            output.WriteLine($"{level.Figures[strollers[s]].Def.Id}: {furthest[s]:0.0} m");
            Assert.True(furthest[s] > 4f, $"'{level.Figures[strollers[s]].Def.Id}' got no further than {furthest[s]:0.0} m.");
        }

        // A shot ends the round: they run for one of the refuges and go down there, not where they stood.
        sim.People.OnGunshot(sim.Figures.States[strollers[0]].Position);
        sim.Step(PlayerCommand.Idle, Step);
        Vector3 startled = sim.Figures.States[strollers[0]].Position;
        Assert.True(sim.People.PersonOf(strollers[0])!.Fleeing);
        Hold(sim, CommandButtons.None, 45f, () => !sim.People.PersonOf(strollers[0])!.Fleeing);
        Assert.Equal(PersonState.Cowering, sim.People.PersonOf(strollers[0])!.State);
        Vector3 ended = sim.Figures.States[strollers[0]].Position;
        Assert.True(Vector3.Distance(startled, ended) > 4f, $"He went {Vector3.Distance(startled, ended):0.0} m from the fright.");
        Assert.True(level.Def.Mission!.FleeTo.Any(id => Vector3.Distance(level.FindPad(id)!.Position, ended) < 3.5f), $"He ended at {ended} in {level.Rooms[sim.Figures.States[strollers[0]].Room].Def.Id}, fleeing {sim.People.PersonOf(strollers[0])!.Fleeing}.");
        Vector3 rests = ended;
        Hold(sim, CommandButtons.None, 2f);
        Assert.True(Vector3.Distance(rests, sim.Figures.States[strollers[0]].Position) < 0.1f);
    }

    [Fact]
    public void ItsThemeIsAWaltzAtABreakbeatsPace_TwoLoopsOfOneLength_TheSecondTheHarder()
    {
        short[] calm = Music.RenderEmbassyCalm(), tense = Music.RenderEmbassyTense();
        Assert.Equal((Music.EmbassyCalm, Music.EmbassyTense), Music.ThemeOf(Embassy.Bay));
        Assert.Equal(calm.Length, tense.Length);
        Assert.Equal((int)MathF.Round(Music.EmbassyBeats * 60f / Music.EmbassyTempo * Synth.DefaultSampleRate), calm.Length);
        Assert.Equal(0, Music.EmbassyBeats % 3);
        Assert.All((short[][])[calm, tense], loop => Assert.Contains(loop, sample => Math.Abs((int)sample) > 3000));
        Assert.All((short[][])[calm, tense], loop => Assert.DoesNotContain(loop, sample => Math.Abs((int)sample) > 30500));

        static double Level(short[] samples) => Math.Sqrt(samples.Sum(sample => (double)sample * sample) / samples.Length);
        output.WriteLine($"calm {Level(calm):0}, tense {Level(tense):0}");
        Assert.True(Level(tense) > Level(calm) * 1.25, $"Calm {Level(calm):0}, tense {Level(tense):0}.");
    }
}
