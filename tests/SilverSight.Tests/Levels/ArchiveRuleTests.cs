using System.Numerics;
using SilverSight.Game;
using SilverSight.Game.Audio;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>
/// ARCHIVE's rules, each as settled with Gavin on 24 Dec 2026: staff cover on two floors only; guards
/// who catch and never shoot; walked back once on Agent and failed at once above it; Marsh speaking
/// for you once; any alarm a failure; a grid that can be put out for a minute; the cricket.
/// </summary>
public sealed class ArchiveRuleTests(ITestOutputHelper output)
{
    private const float Step = 1f / 60f;
    private const float F1 = Archive.FirstY, F2 = Archive.SecondY;

    private static GameSim Live(Level level, string difficulty, Vector3 at, float yaw = 0f)
    {
        GameSim sim = Bays.NewSimAt(level, Archive.Bay, Difficulty.Find(difficulty), at, yaw);
        sim.Devices.Paused = true;
        return sim;
    }

    private static void Run(GameSim sim, float seconds, Func<bool>? until = null)
    {
        for (int i = 0; i < seconds * 60f && until?.Invoke() != true; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }
    }

    private static string RoomOf(GameSim sim) => sim.Player.Room >= 0 ? sim.Level.Rooms[sim.Player.Room].Def.Id : "nowhere";

    [Fact]
    public void ItIsTheRegistryAtNight_YouComeInAsStaff_WithNoGun()
    {
        Level level = ArchiveTests.Build();
        MissionDef mission = level.Def.Mission!;
        Assert.Equal("Archive", mission.Title);
        Assert.True(mission.PassengerCover && mission.CrowdCover);
        Assert.Equal("STAFF", mission.CoverName);
        Assert.NotNull(mission.Escort);

        // Ground and first floor are yours; everything else is not.
        foreach (string room in new[] { Archive.Street, Archive.Counter, Archive.Hall, Archive.Post, Archive.GroundCorridor, Archive.Typing, Archive.MarshRoom, Archive.HaskRoom, Archive.FirstCorridor })
        {
            Assert.DoesNotContain(room, mission.Restricted);
        }

        foreach (string room in new[] { Archive.Reading, Archive.Index, Archive.Chief, Archive.SecondCorridor, Archive.Roof, Archive.Boiler, Archive.DeadFiles, Archive.Duty, Archive.Lobby, Archive.CellarHead, Archive.Cage, Archive.Watch, Archive.FloorSouth, Archive.MiddleWest, Archive.TopNorth, "lift.2", "bs.g" })
        {
            Assert.Contains(room, mission.Restricted);
        }

        // Ten of the night staff, men and women in blue; Marsh, the Chief and two more working late.
        FigureDef[] guards = [.. level.Def.Figures.Where(figure => figure.Guard is not null)];
        Assert.Equal(10, guards.Length);
        Assert.All(guards, guard => Assert.StartsWith("registry", guard.Outfit));
        Assert.Contains(guards, guard => guard.Outfit == "registry_woman");
        Assert.Equal(4, level.Def.Figures.Count(figure => figure.Role == FigureRole.Civilian));
        Assert.Equal((Archive.Chief, "chief"), level.Def.Figures.Where(figure => figure.Id == Archive.TheChief).Select(figure => (figure.Room, figure.Outfit)).Single());

        // Everyone who walks a round carries a torch; those sat at a post do not.
        Assert.All(guards, guard => Assert.Equal(!guard.Guard!.Seated, guard.Guard.Torch));
        FigureDef marsh = level.Def.Figures.Single(figure => figure.Id == Archive.Marsh);
        Assert.Equal((Archive.MarshRoom, "marsh", "sit"), (marsh.Room, marsh.Outfit, marsh.Clip));
        Assert.Empty(level.Def.Buttons);

        // No gun. On Agent the cricket, the Nightcap and the Blinker are issued; above it only the
        // cricket, and the other two are in the tin on the roof.
        GameSim sim = ArchiveTests.Quiet(level);
        Assert.Equal(Archive.Street, RoomOf(sim));
        Assert.Equal(["cricket", "nightcap", "blinker"], sim.Weapons.Slots.Select(slot => slot.Definition.Id));
        Assert.True(sim.Devices.HasCopier);
        Assert.Equal(CardLevel.None, sim.Devices.Card);
        int[] drops = [.. Enumerable.Range(0, level.Def.Items.Count).Where(i => level.Def.Items[i].Id is Archive.DropStun or Archive.DropJammer)];
        Assert.Equal(2, drops.Length);
        Assert.All(drops, drop => Assert.Equal(Archive.Roof, level.Def.Items[drop].Room));
        Assert.All(drops, drop => Assert.True(sim.Devices.ItemTaken[drop], "On Agent the drop should not also be on the roof."));
        foreach (string above in new[] { "secret", "covert" })
        {
            GameSim higher = ArchiveTests.Quiet(level, above);
            Assert.Equal(["cricket"], higher.Weapons.Slots.Select(slot => slot.Definition.Id));
            Assert.All(drops, drop => Assert.False(higher.Devices.ItemTaken[drop]));
        }

        // Objectives by clearance.
        Assert.Equal(["file", "nobody", "quiet", "caught", "out"], new Mission(level, Difficulty.Agent).Objectives.Select(o => o.Id));
        Assert.Equal(["drop", "file", "log", "nobody", "quiet", "caught", "out"], new Mission(level, Difficulty.SecretAgent).Objectives.Select(o => o.Id));
        Assert.Equal(["drop", "file", "log", "tapes", "nobody", "quiet", "caught", "trace", "out"], new Mission(level, Difficulty.CovertAgent).Objectives.Select(o => o.Id));
        Assert.Equal((Music.ArchiveCalm, Music.ArchiveTense), Music.ThemeOf(Archive.Bay));
    }

    [Theory]
    [InlineData(15f, 0f, 7f, DisguiseFault.None)]
    [InlineData(5f, F1, 9.4f, DisguiseFault.None)]
    [InlineData(15f, F2, 12.5f, DisguiseFault.OffLimits)]
    [InlineData(15f, Archive.BelowY, 12.5f, DisguiseFault.OffLimits)]
    [InlineData(15f, Archive.StacksY, 15f, DisguiseFault.OffLimits)]
    public void TheCover_HoldsOnTheGroundAndFirstFloors_AndNowhereElse(float x, float y, float z, DisguiseFault expected)
    {
        Level level = ArchiveTests.Build();
        GameSim sim = Live(level, "agent", new Vector3(x, y, z));
        sim.Guards.Frozen = true;
        Run(sim, 0.3f);
        Assert.True(sim.Guards.Disguised);
        Assert.Equal(expected, sim.Guards.Fault);
    }

    [Fact]
    public void AGuardWhoFindsYouUpstairs_WarnsYou_ThenComesForYou_AndWalksYouBackToTheDesk_AndNobodyFires()
    {
        Level level = ArchiveTests.Build();
        GameSim sim = Live(level, "agent", new Vector3(26.6f, F2, 12.5f), MathF.PI / 2f);
        Run(sim, 40f, () => sim.TimesCaught == 1);
        output.WriteLine($"Caught after {sim.Seconds:0.0} s. Said: {string.Join(" / ", sim.Guards.Spoken.Select(line => line.Text))}");
        Assert.Equal(1, sim.TimesCaught);

        // Stood in front of the night desk, the clock charged, everyone back on their rounds, no alarm.
        Assert.Equal(Archive.Hall, RoomOf(sim));
        PadDef desk = level.FindPad(Archive.DeskPad)!;
        Assert.True(Vector3.Distance(sim.Player.Position, desk.Position) < 0.5f);
        Assert.True(sim.Mission.Stats.Seconds > sim.Seconds + level.Def.Mission!.Escort!.PenaltySeconds - 1f);
        Assert.Contains(sim.Messages, message => message.StartsWith("CAUGHT", StringComparison.Ordinal));
        Assert.All(sim.Guards.All, guard => Assert.False(guard.HasSpotted));
        Assert.False(sim.Guards.AlarmOn);
        Assert.DoesNotContain(sim.Events, e => e.Kind == SimEventKind.GuardFired);
        Assert.Equal(100f, sim.Vitals.Health);

        // On Agent that is forgiven once: the mission can still be done.
        Run(sim, 1f);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("caught"));
        Assert.True(sim.Mission.CanBeCompleted);

        // A second time is one too many.
        sim.Player.Place(level, new Vector3(26.6f, F2, 12.5f), MathF.PI / 2f);
        Run(sim, 60f, () => sim.TimesCaught == 2);
        Run(sim, 0.2f);
        Assert.Equal(2, sim.TimesCaught);
        Assert.Equal(ObjectiveState.Failed, sim.Mission.StateOf("caught"));
        Assert.False(sim.Mission.CanBeCompleted);
        Assert.DoesNotContain(sim.Events, e => e.Kind == SimEventKind.GuardFired);
    }

    [Theory]
    [InlineData("secret")]
    [InlineData("covert")]
    public void AboveAgent_BeingCaughtOnce_FailsTheMission(string difficulty)
    {
        Level level = ArchiveTests.Build();
        GameSim sim = Live(level, difficulty, new Vector3(26.6f, F2, 12.5f), MathF.PI / 2f);
        Run(sim, 40f, () => sim.TimesCaught == 1);
        Run(sim, 0.2f);
        Assert.Equal(1, sim.TimesCaught);
        Assert.Equal(ObjectiveState.Failed, sim.Mission.StateOf("caught"));
    }

    [Fact]
    public void Marsh_SpeaksForYouOnce_IfYouAreCaughtInHerRoom()
    {
        Level level = ArchiveTests.Build();
        GameSim sim = Live(level, "agent", new Vector3(15.5f, F1, 6.5f));
        sim.Guards.Frozen = true;
        sim.Guards.CaughtBy = 2;
        Run(sim, 0.1f);
        Assert.True(sim.Vouched);
        Assert.Equal(0, sim.TimesCaught);
        Assert.Equal(Archive.MarshRoom, RoomOf(sim));
        Assert.Contains(sim.Messages, message => message.StartsWith("MARSH:", StringComparison.Ordinal));

        // The next time she has nothing to say.
        sim.Guards.CaughtBy = 2;
        Run(sim, 0.1f);
        Assert.Equal(1, sim.TimesCaught);
        Assert.Equal(Archive.Hall, RoomOf(sim));

        // And from a floor away she never did.
        GameSim far = Live(level, "agent", new Vector3(15.5f, F2, 6.5f));
        far.Guards.Frozen = true;
        far.Guards.CaughtBy = 3;
        Run(far, 0.1f);
        Assert.False(far.Vouched);
        Assert.Equal(1, far.TimesCaught);
    }

    [Theory]
    [InlineData(Archive.GridSwitch, 27f, 0.9f, 27f, 0f)]
    [InlineData(Archive.FuseBoard, 8.9f, 7f, 9.67f, 7f)]
    public void TheSwitch_PutsTheGridOutForAMinute_AndThenItComesBack(string device, float x, float z, float faceX, float faceZ)
    {
        Level level = ArchiveTests.Build();
        float yaw = MathF.Atan2(-(faceX - x), -(faceZ - z));
        GameSim sim = Live(level, "agent", new Vector3(x, Archive.BelowY, z), yaw);
        sim.Guards.Frozen = true;
        ArchiveTests.SendGuardsAway(sim);
        int index = Enumerable.Range(0, level.Def.Devices.Count).First(i => level.Def.Devices[i].Id == device);
        Assert.Equal(Archive.GridOutSeconds, level.Def.Devices[index].RestoreSeconds);
        ArchiveTests.Hold(sim, CommandButtons.Use, 4f, () => sim.Devices.LaserIsOff(0));
        Assert.All(Enumerable.Range(0, level.Def.Lasers.Count), beam => Assert.True(sim.Devices.LaserIsOff(beam)));
        Assert.InRange(sim.Devices.RestoreLeft(index), Archive.GridOutSeconds - 1f, Archive.GridOutSeconds);

        Run(sim, Archive.GridOutSeconds - 2f);
        Assert.True(sim.Devices.LaserIsOff(0));
        Run(sim, 3f);
        Assert.All(Enumerable.Range(0, level.Def.Lasers.Count), beam => Assert.False(sim.Devices.LaserIsOff(beam)));
        Assert.Contains("POWER BACK ON", sim.Messages);
    }

    [Fact]
    public void TheNightStaff_WalkTheirRounds_AndTakeNoNoticeOfSomeoneWorkingLate()
    {
        Level level = ArchiveTests.Build();

        // Stood in the hall in front of the night desk, where anyone working late might be.
        GameSim sim = Live(level, "covert", new Vector3(15f, 0f, 7.5f));
        Dictionary<string, HashSet<string>> reached = sim.Guards.All.ToDictionary(guard => guard.Id, _ => new HashSet<string>());
        for (int i = 0; i < 200 * 60; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
            if (i % 15 != 0)
            {
                continue;
            }

            foreach (GuardState guard in sim.Guards.All)
            {
                Vector3 at = sim.Figures.States[guard.Figure].Position;
                foreach (string pad in guard.Def.Route ?? [])
                {
                    if (level.FindPad(pad) is PadDef post && Vector3.Distance(post.Position, at) < 0.7f)
                    {
                        reached[guard.Id].Add(pad);
                    }
                }
            }
        }

        foreach (GuardState guard in sim.Guards.All)
        {
            int posts = (guard.Def.Route ?? []).Distinct().Count();
            output.WriteLine($"{guard.Id}: {reached[guard.Id].Count} of {posts} posts in 200 s.");
            if (guard.Def.Seated)
            {
                Assert.True(guard.Seated, $"{guard.Id} got up for no reason.");
            }
            else
            {
                Assert.True(reached[guard.Id].Count >= Math.Min(posts, 2), $"{guard.Id} reached {reached[guard.Id].Count} of {posts} posts.");
            }
        }

        // Nobody looked twice, nobody challenged, and the rule that nobody may is still kept.
        Assert.True(sim.Guards.Disguised);
        Assert.All(sim.Guards.All, guard => Assert.False(guard.HasSpotted));
        Assert.False(sim.Guards.AlarmOn);
        Assert.Equal(0, sim.TimesCaught);
        Assert.True(sim.Mission.CanBeCompleted);
    }
}