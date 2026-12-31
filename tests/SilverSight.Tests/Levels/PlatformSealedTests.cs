using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>
/// PLATFORM: a card reader shot off the wall with work still to do behind its door fails the mission at
/// once and says so (Gavin, 24 Dec 2026: "It should fail the mission yes"); with that work already done,
/// or another way round still open, it fails nothing. The campaign's own readers have been steel since R61, so this is the rule for one
/// that isn't, on PLATFORM with the steel taken off.
/// </summary>
public sealed class PlatformSealedTests(ITestOutputHelper output)
{
    private const float Step = 1f / 60f;

    private static GameSim Start(string difficulty, out Level level)
    {
        level = Level.Build(WithoutSteel(Bays.BuildRig(PlatformRig.Bay, RigTime.Night, -1, []).Def));
        GameSim sim = Bays.NewSim(level, PlatformRig.Bay, Difficulty.Find(difficulty));
        sim.Guards.Frozen = true;
        sim.Step(PlayerCommand.Idle, Step);
        return sim;
    }

    /// <summary>A level whose readers and locks can be shot off the wall.</summary>
    internal static LevelDef WithoutSteel(LevelDef level) => level with { Devices = [.. level.Devices.Select(device => device with { Armoured = false })] };

    /// <summary>A stray shot can no longer lock anybody out: every reader and lock with a door is steel, or is opened by shooting it (Gavin, R61: "this makes every needed one safe").</summary>
    [Fact]
    public void NoReaderInTheCampaign_CanBeShotOffTheWall_AndSealItsDoor()
    {
        List<string> soft = [];
        int seen = 0;
        IEnumerable<object[]> levels = Screens.DossierLayoutTests.BuiltLevels;
        foreach (string bay in levels.Select(row => (string)row[0]).Where(bay => bay != "all"))
        {
            foreach (DeviceDef device in Bays.BuildRig(bay, RigTime.Night, -1, []).Def.Devices.Where(one => one.Kind is DeviceKind.CardReader or DeviceKind.KeyLock && one.Door is not null))
            {
                seen++;
                if (!device.Armoured && !device.ShotOpens)
                {
                    soft.Add($"{bay}: {device.Id}");
                }
            }
        }

        Assert.True(seen > 20, $"only {seen} readers were found");
        Assert.True(soft.Count == 0, string.Join(", ", soft));
    }

    private static void Break(GameSim sim, Level level, string reader)
    {
        int index = level.Def.Devices.ToList().FindIndex(device => device.Id == reader);
        Assert.True(sim.Devices.OnBlast(index, sim.Events, sim.Messages));
        sim.Step(PlayerCommand.Idle, Step);
    }

    [Theory]
    [InlineData("reader.blue", "agent")]
    [InlineData("reader.amber", "agent")]
    [InlineData("reader.vault", "agent")]
    [InlineData("reader.blue", "covert")]
    [InlineData("reader.amber", "covert")]
    [InlineData("reader.vault", "covert")]
    public void WhatEachReaderCutsOff_IsSaidAtOnce(string reader, string difficulty)
    {
        GameSim sim = Start(difficulty, out Level level);
        Assert.True(sim.Mission.CanBeCompleted);

        Break(sim, level, reader);

        string failed = string.Join(", ", sim.Mission.Objectives.Where(o => sim.Mission.StateOf(o.Id) == ObjectiveState.Failed).Select(o => o.Id));
        output.WriteLine($"{reader} on {difficulty}: failed [{failed}]");

        // Whatever it failed, it said so; and it never fails the mission in silence or speaks of failure for nothing.
        Assert.Equal(!sim.Mission.CanBeCompleted, sim.Messages.Contains(Mission.SealedOutMessage));
        Assert.Equal(Expected(reader, difficulty), failed);

        // And the reason stays to be read for as long as the player goes on: the first thing that failed, and why.
        Assert.Equal(sim.Mission.CanBeCompleted, sim.Mission.FailedBecause is null);
        if (sim.Mission.FailedBecause is string why)
        {
            Assert.EndsWith(": SEALED OUT BY A DESTROYED READER", why, StringComparison.Ordinal);
            Assert.StartsWith(sim.Mission.Objectives.First(o => sim.Mission.StateOf(o.Id) == ObjectiveState.Failed).Text.ToUpperInvariant(), why, StringComparison.Ordinal);
        }
    }

    /// <summary>What lies behind each reader's door and nowhere else, by the level's plan.</summary>
    private static string Expected(string reader, string difficulty) => (reader, difficulty) switch
    {
        // The blue door and the amber door are each the only way west: the files' terminal is beyond both,
        // and so is the vault with the ledger, which is only asked for from Secret up.
        ("reader.blue" or "reader.amber", "agent") => "files",
        ("reader.blue" or "reader.amber", _) => "files, ledger",

        // The vault's own reader is not the only way in: the terminal in the west wing opens that door too.
        _ => string.Empty,
    };

    [Fact]
    public void WithTheWorkBehindItDone_ADestroyedReaderFailsNothing()
    {
        GameSim sim = Start("agent", out Level level);

        // The files are behind the blue door and the amber. Copied already, nothing is left there to want.
        sim.Devices.Give(ItemKind.Quest, key: "platform.files");
        sim.Step(PlayerCommand.Idle, Step);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("files"));

        Break(sim, level, "reader.amber");

        Assert.Contains("READER DESTROYED: THE DOOR IS SEALED", sim.Messages);
        Assert.True(sim.Mission.CanBeCompleted);
        Assert.DoesNotContain(Mission.SealedOutMessage, sim.Messages);
    }
}
