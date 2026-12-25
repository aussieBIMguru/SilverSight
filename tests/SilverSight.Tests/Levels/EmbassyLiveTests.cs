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
/// EMBASSY with everyone and everything live (R19, after its first hostile review). That review's
/// complaint about the first tests was that they sent the guards away and paused the cameras: these do
/// neither. A guest can be a guest; a trespasser is told to go before anyone fires; a camera's alarm does
/// not undo the cover on the drive; the gallery's camera has dead ground; the study is locked; the jacket
/// can be got and is worth getting; reserves and frightened guests behave; and the hardest clearance can
/// be done, telephone and all, by two of the ways up.
/// </summary>
public sealed class EmbassyLiveTests(ITestOutputHelper output)
{
    private const float Step = 1f / 60f;
    private const float Up = Embassy.UpperY;

    private static Level Build() => Bays.BuildRig(Embassy.Bay, RigTime.Night, -1, []);

    private static void Hold(GameSim sim, CommandButtons buttons, float seconds, Func<bool>? until = null)
    {
        for (int i = 0; i < seconds * 60f && until?.Invoke() != true; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = buttons }, Step);
        }
    }

    private static void Face(GameSim sim, float yaw) => sim.Step(PlayerCommand.Idle with { LookYaw = MathF.IEEERemainder(yaw - sim.Player.Yaw, MathF.Tau) }, Step);

    private static GuardState Guard(GameSim sim, string id) => sim.Guards.All.First(guard => guard.Id == id);

    [Theory]
    [InlineData(19.5f, 1.6f, "by the man at the door")]
    [InlineData(22f, 7f, "at the foot of the stair")]
    [InlineData(10f, 17.3f, "in the ballroom, where security walks")]
    [InlineData(19.6f, 28.9f, "on the terrace")]
    [InlineData(22f, -12.6f, "between the two at the gate")]
    public void AGuestCanStandAnywhereDownstairs_BesideSecurity_ForAsLongAsTheyLike(float x, float z, string where)
    {
        // Fails without the crowd rule: on the hardest setting a guest stood at any of these was
        // challenged in under two seconds and shot dead in under ten.
        Level level = Build();
        GameSim sim = Bays.NewSimAt(level, Embassy.Bay, Difficulty.CovertAgent, new Vector3(x, 0f, z), 0f);
        float health = sim.Vitals.Health;
        bool challenged = false;
        for (int i = 0; i < 60 * 90; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
            challenged |= sim.Guards.Challenged;
        }

        Assert.False(challenged, $"A guest was challenged {where}.");
        Assert.DoesNotContain(sim.Guards.All, guard => guard.HasSpotted);
        Assert.Equal(health, sim.Vitals.Health);
        Assert.True(sim.Guards.Disguised);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("unchallenged"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AGuestWhereTheyMayNotBe_IsToldToGoOnce_AndOnlyDealtWithIfTheyStay(bool leaves)
    {
        // In the kitchen, a few metres from the man whose round it is, on the easiest setting.
        Level level = Build();
        GameSim sim = Bays.NewSimAt(level, Embassy.Bay, Difficulty.Agent, new Vector3(35.5f, 0f, 15.4f), MathF.PI);
        GuardState man = Guard(sim, "sec.service");
        Hold(sim, CommandButtons.None, 30f, () => man.Warned);
        Assert.True(man.Warned, "Nobody told a guest in the kitchen to leave.");
        Assert.Contains(sim.Guards.Spoken, line => GuardLines.Trespass.Contains(line.Text));
        Assert.False(man.HasSpotted);
        Assert.InRange(man.WarnLeft, sim.Guards.Tuning.TrespassWarnSeconds - 0.2f, sim.Guards.Tuning.TrespassWarnSeconds);
        float health = sim.Vitals.Health;

        if (leaves)
        {
            // Back through the door into the dining room, well inside the time given.
            WalkerBot bot = new(sim);
            Assert.True(bot.WalkTo(35.5f, 12.4f, seconds: 5f), $"Could not leave the kitchen from {sim.Player.Position}.");
            Hold(sim, CommandButtons.None, 20f);
            Assert.False(man.HasSpotted);
            Assert.DoesNotContain(sim.Guards.All, guard => guard.HasSpotted);
            Assert.Equal(health, sim.Vitals.Health);
            Assert.True(sim.Guards.Disguised);
        }
        else
        {
            // Stood there past the warning, they are an intruder like any other.
            Hold(sim, CommandButtons.None, sim.Guards.Tuning.TrespassWarnSeconds - 1f);
            Assert.False(man.HasSpotted);
            Hold(sim, CommandButtons.None, 6f, () => man.HasSpotted);
            Assert.True(man.HasSpotted);
        }
    }

    [Fact]
    public void AnAlarmNobodysEyesCaused_SendsMenUpstairs_AndAGuestOnTheDriveIsStillAGuest()
    {
        // Fails without the rule: any alarm ended the cover everywhere, and the gate guards shot a guest
        // who had not moved.
        Level level = Build();
        GameSim sim = Bays.NewSimAt(level, Embassy.Bay, Difficulty.CovertAgent, new Vector3(22f, 0f, -9.6f), MathF.PI);
        Hold(sim, CommandButtons.None, 1f);
        sim.Guards.RaiseAlarmAt(new Vector3(30f, Up, 18.65f), level.RoomIndex(Embassy.Gallery), sim.Events);
        float health = sim.Vitals.Health;
        Hold(sim, CommandButtons.None, 45f);
        Assert.True(sim.Guards.AlarmOn || sim.Mission.Stats.Alarms > 0);
        Assert.True(sim.Guards.Disguised);
        Assert.DoesNotContain(sim.Guards.All, guard => guard.HasSpotted);
        Assert.Equal(health, sim.Vitals.Health);
        Assert.DoesNotContain("THEY KNOW YOUR FACE NOW", sim.Messages);

        // The men it brings come out of the lodge with its door shut behind them, not out of thin air at the gate.
        GuardState[] reserves = [.. sim.Guards.All.Where(guard => guard.Id.StartsWith("reserve.gate", StringComparison.Ordinal))];
        Assert.Equal(3, reserves.Length);
        Assert.All(reserves, guard => Assert.Equal(Embassy.Lodge, guard.Def.Route is null ? level.Figures[guard.Figure].Def.Room : level.Figures[guard.Figure].Def.Room));
        Assert.All(sim.Guards.All.Where(guard => guard.Id.StartsWith("reserve.lane", StringComparison.Ordinal)), guard => Assert.Equal(Embassy.Shed, level.Figures[guard.Figure].Def.Room));
        Assert.DoesNotContain(Embassy.Lodge, level.Def.Mission!.Objectives.First(objective => objective.Kind == ObjectiveKind.Escape).Targets);
    }

    [Fact]
    public void TheGalleryCamera_SeesTheOfficeEnd_AndNotTheWayFromTheStairToTheStudy()
    {
        // Cameras live, nobody about. From the head of the grand stair west to the study's door: nothing.
        Level level = Build();
        GameSim sim = Bays.NewSimAt(level, Embassy.Bay, Difficulty.Agent, new Vector3(22f, Up, 16f), MathF.PI);
        foreach (GuardState guard in sim.Guards.All)
        {
            sim.Figures.States[guard.Figure].Absent = true;
        }

        WalkerBot bot = new(sim);
        Assert.True(bot.WalkTo(22f, 18.65f) && bot.WalkTo(13f, 18.5f) && bot.WalkTo(22f, 18.65f) && bot.WalkTo(26.35f, 18.5f) && bot.WalkTo(26.35f, 15f), $"Stopped at {sim.Player.Position}.");
        Hold(sim, CommandButtons.None, 12f);
        Assert.False(sim.Guards.AlarmOn, "The camera saw the way from the stair to the study or to the passage.");

        // Stood in the middle of the gallery outside the office for a whole sweep, it has you.
        Assert.True(bot.WalkTo(26.35f, 18.65f) && bot.WalkTo(34f, 18.65f, seconds: 6f));
        Hold(sim, CommandButtons.None, 12f, () => sim.Guards.AlarmOn);
        Assert.True(sim.Guards.AlarmOn);
        // Noticed below stairs, as a line on the screen, since the briefing stopped saying how (R35).
        Assert.Contains(level.Def.Mission!.Cues, cue => cue.Seen && cue.Line.Contains("box in the wine cellar", StringComparison.Ordinal));
    }

    [Fact]
    public void TheStudyIsLocked_TheKeyIsOnTheOfficeDesk_AndTheDoorOpensByHandFromInside()
    {
        Level level = Build();
        int door = Devices.DoorNear(level, new Vector2(12f, 17.15f));
        ItemDef key = level.Def.Items.Single(item => item.Id == Embassy.StudyKey);
        Assert.Equal(Embassy.Office, key.Room);

        GameSim sim = Bays.NewSimAt(level, Embassy.Bay, Difficulty.Agent, new Vector3(12f, Up, 18.6f), 0f);
        sim.Guards.Frozen = true;
        sim.Devices.Paused = true;
        Assert.True(sim.State.DoorLocked[door]);
        Assert.False(sim.Devices.MayOpen(door, level.RoomIndex(Embassy.Gallery), new Vector2(12f, 18f), out string why));
        Assert.Equal("LOCKED", why);
        Assert.True(sim.Devices.MayOpen(door, level.RoomIndex(Embassy.Study), new Vector2(12f, 16.4f), out _));
        WalkerBot bot = new(sim);
        bot.WalkTo(12f, 16f, seconds: 4f);
        Assert.Equal(Embassy.Gallery, bot.Room);
    }

    [Fact]
    public void OnTheEasiestSetting_ASprintForTheSafe_IsNoLongerHalfAMinutesWork()
    {
        // The first build: start, smoking room, grand stair, safe, photograph, gate, complete in 33 s with
        // an alarm ringing. Now the study is locked, its key is in the office, and the safe and the
        // ledger each take seconds. The same dash, everything live, by the shortest way there is.
        Level level = Build();
        GameSim sim = Bays.NewSim(level, Embassy.Bay, Difficulty.Agent);
        WalkerBot bot = new(sim);
        int safe = Enumerable.Range(0, level.Def.Devices.Count).First(i => level.Def.Devices[i].Id == Embassy.Safe);
        int ledger = Enumerable.Range(0, level.Def.Devices.Count).First(i => level.Def.Devices[i].Id == Embassy.Ledger);
        int door = Devices.DoorNear(level, new Vector2(12f, 17.15f));
        (float X, float Z)[] toKey =
        [
            (22f, -3f), (22f, 1.6f), (17.4f, 7.5f), (14.6f, 7.5f), (11.8f, 8.4f), (11.8f, 12.5f), (13.7f, 12.75f), (11.8f, 12.5f), (11.8f, 8.4f), (14.6f, 7.5f), (17.4f, 7.5f),
            (21f, 8f), (21f, 14.8f), (22f, 16f), (22f, 18.65f), (35f, 18.5f), (35f, 16.4f), (35.6f, 12.4f), (35.6f, 10.5f), (35f, 16.4f), (35f, 18.5f), (12.9f, 18.3f),
        ];
        bool there = toKey.All(point => !sim.PlayerDead && bot.WalkTo(point.X, point.Z, seconds: 12f));
        if (there && !sim.PlayerDead)
        {
            Face(sim, 0f);
            Hold(sim, CommandButtons.Use, 3f, () => !sim.State.DoorLocked[door]);
            there = bot.WalkTo(12f, 18.4f, seconds: 5f) && bot.WalkTo(12f, 16.2f, seconds: 5f) && bot.WalkTo(9f, 14.15f, seconds: 5f) && bot.WalkTo(7.3f, 14.15f, seconds: 5f);
            Face(sim, MathF.PI / 2f);
            Hold(sim, CommandButtons.Use, Embassy.SafeSeconds + 1f, () => sim.Devices.Status[safe].Opened || sim.PlayerDead);
            Hold(sim, CommandButtons.Use, Embassy.LedgerSeconds + 1f, () => sim.Devices.Status[ledger].Planted || sim.PlayerDead);
        }

        output.WriteLine($"At {sim.Mission.Stats.Seconds:0.0} s: reached the study {there}, dead {sim.PlayerDead}, ledger {sim.Mission.StateOf("ledger")}, alarms {sim.Mission.Stats.Alarms}, health {sim.Vitals.Health:0}.");
        Assert.NotEqual(MissionOutcome.Complete, sim.Mission.Outcome);
        Assert.True(sim.PlayerDead || sim.Mission.StateOf("ledger") != ObjectiveState.Done || sim.Mission.Stats.Seconds > 50f,
            $"The ledger was photographed {sim.Mission.Stats.Seconds:0.0} s in, with the way out still to run.");
    }

    [Fact]
    public void TheJacketIsTwoStepsInsideTheServiceDoor_AndInItTheStaffsRoomsAndTheBackStairAreYours()
    {
        Level level = Build();
        ItemDef jacket = level.Def.Items.Single(item => item.Id == Embassy.Jacket);
        Assert.Equal(Embassy.ServiceCorridor, jacket.Room);
        Assert.InRange(Vector2.Distance(new Vector2(jacket.Position.X, jacket.Position.Z), new Vector2(28.15f, 21f)), 0.5f, 2f);

        GameSim sim = Bays.NewSimAt(level, Embassy.Bay, Difficulty.Agent, new Vector3(27.2f, 0f, 21f), -MathF.PI / 2f);
        sim.Guards.Frozen = true;
        sim.Devices.Paused = true;
        sim.Step(PlayerCommand.Idle, Step);
        foreach (string room in (string[])[Embassy.Kitchen, Embassy.ServiceCorridor, Embassy.WineCellar, Embassy.BackLanding, Embassy.Gallery, Embassy.Office])
        {
            Assert.True(sim.Guards.IsRestricted(level.RoomIndex(room)), $"A guest should have no business in '{room}'.");
        }

        WalkerBot bot = new(sim);
        Assert.True(bot.WalkTo(28.9f, 20.9f, seconds: 6f) && bot.WalkTo(28.8f, 20.1f, seconds: 4f), $"Stopped at {sim.Player.Position} in {bot.Room}.");
        Hold(sim, CommandButtons.None, 0.2f);
        Assert.True(sim.Devices.HasUniform);
        Assert.Contains("WAITER'S JACKET: THE STAFF'S ROOMS ARE YOURS", sim.Messages);
        foreach (string room in (string[])[Embassy.Kitchen, Embassy.ServiceCorridor, Embassy.WineCellar, Embassy.BackLanding])
        {
            Assert.False(sim.Guards.IsRestricted(level.RoomIndex(room)), $"A waiter should be let alone in '{room}'.");
        }

        Assert.True(sim.Guards.IsRestricted(level.RoomIndex(Embassy.Gallery)));
        Assert.True(sim.Guards.IsRestricted(level.RoomIndex(Embassy.Office)));
    }

    [Fact]
    public void ThePistolCannotBeSeenFromTheCloakroomDoor_AndTakingItSaysWhatItIs()
    {
        Level level = Build();
        ItemDef pistol = level.Def.Items.Single(item => item.Id == Embassy.Pistol);
        Vector3 lying = pistol.Position + Vector3.UnitY * 0.1f;
        foreach (Vector3 eye in (Vector3[])[new(15.2f, 1.7f, 3f), new(14.4f, 1.7f, 2.2f), new(14.4f, 1.7f, 4.8f), new(13.6f, 1.7f, 5.2f)])
        {
            Assert.False(level.HasLineOfSight(null, eye, lying, level.RoomIndex(Embassy.Cloakroom)), $"The pistol can be seen from {eye}.");
        }

        GameSim sim = Bays.NewSimAt(level, Embassy.Bay, Difficulty.Agent, new Vector3(7.6f, 0f, 3.8f), 0f);
        sim.Guards.Frozen = true;
        WalkerBot bot = new(sim);
        Assert.True(bot.WalkTo(7.15f, 4.25f, seconds: 5f), $"Stopped at {sim.Player.Position}.");
        Hold(sim, CommandButtons.None, 0.3f);
        Assert.Contains("TAKEN: HALDEN S", sim.Messages);
        Assert.Contains(sim.Weapons.Slots, slot => slot.Definition.Id == "halden_s");
    }

    [Fact]
    public void AGunInTheBallroom_SendsTheGuestsOutOfIt_NotDownOnItsFloor()
    {
        Level level = Build();
        GameSim sim = Bays.NewSimAt(level, Embassy.Bay, Difficulty.Agent, new Vector3(17f, 0f, 20.5f), 0f);
        sim.Guards.Frozen = true;
        int[] standing = [.. Enumerable.Range(0, level.Figures.Count).Where(i => level.Figures[i].Def is { Role: FigureRole.Civilian, Clip: not "sit", Room: Embassy.Ballroom })];
        Assert.True(standing.Length >= 20);
        sim.People.OnGunshot(sim.Player.Position);
        Hold(sim, CommandButtons.None, 30f);
        int left = standing.Count(figure => level.Rooms[sim.Figures.States[figure].Room].Def.Id != Embassy.Ballroom);
        output.WriteLine($"{left} of {standing.Length} who were on their feet in the ballroom have left it.");
        Assert.True(left >= standing.Length * 3 / 4, $"Only {left} of {standing.Length} left the ballroom.");
    }
}
