using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>What Gavin found playing RAID (28 Dec 2026), each point with what keeps it fixed.</summary>
public sealed class RaidFeedbackTests(ITestOutputHelper output)
{
    /// <summary>Runs back from the vault at the last beam, a low one, and jumps so far before it. True if it was cleared.</summary>
    private static bool JumpsTheLowBeam(float before)
    {
        const float z = 16.25f;
        float beam = Raid.BeamXs[^1];
        GameSim sim = Bays.NewSimAt(RaidRun.Build(), Raid.Bay, Difficulty.Find("agent"), new Vector3(33f, Raid.FloorY(Raid.VaultFloor), z), MathF.PI / 2f);
        TowerTests.SendGuardsAway(sim);
        for (int i = 0; i < 240 && sim.Player.Position.X > beam - 0.5f; i++)
        {
            CommandButtons jump = sim.Player.Position.X <= beam + before ? CommandButtons.Jump : CommandButtons.None;
            sim.Step(PlayerCommand.Idle with { Move = new Vector2(0f, 1f), Buttons = jump }, RaidRun.Step);
        }

        Assert.True(sim.Player.Position.X <= beam - 0.5f, "Never got there.");
        return sim.Devices.LaserTrips == 0;
    }

    /// <summary>"The low level lasers were hard to jump over": a beam touched you when it passed well under your feet, so a running jump all but never cleared one.</summary>
    [Fact]
    public void ALowBeam_CanBeJumpedAtARun_WithoutTimingItToTheStep()
    {
        float[] clear = [.. Enumerable.Range(4, 24).Select(i => i * 0.1f).Where(JumpsTheLowBeam)];
        output.WriteLine($"Clears it from {clear.Length} of 24 places: {string.Join(", ", clear.Select(at => at.ToString("0.0")))} m before.");
        Assert.True(clear.Length >= 12, $"Only from {clear.Length} places in 24, 10 cm apart.");
    }

    [Fact]
    public void ABeamYouRunInto_StillTouchesYou() => Assert.False(JumpsTheLowBeam(-10f));

    /// <summary>"The files are just called 2, 3 etc.": a thing is called by the last part of its id, so in no level may that be a bare number.</summary>
    [Theory]
    [MemberData(nameof(SilverSight.Tests.World.FloatingThingsTests.Bays), MemberType = typeof(SilverSight.Tests.World.FloatingThingsTests))]
    public void NothingYouTakeIsCalledByANumberAlone(string bay)
    {
        LevelDef level = Bays.BuildRig(bay, RigTime.Night, -1, []).Def;
        foreach (string id in level.Items.Where(item => item.Kind is ItemKind.Quest or ItemKind.Key).Select(item => item.Id).Concat(level.Devices.Select(device => device.Holds).OfType<string>()))
        {
            Assert.Contains(Devices.QuestName(id), char.IsLetter);
        }
    }

    [Fact]
    public void TheFourFiles_AreCalledDataFiles_AndTheCopyIntel()
    {
        Assert.Equal(["DATA FILE #1", "DATA FILE #2", "DATA FILE #3", "DATA FILE #4"], Raid.Files.Select(Devices.QuestName));
        Assert.Equal("INTEL", Devices.QuestName(Raid.Intel));
    }

    /// <summary>"Too much body armor too close together. First and last one are OK".</summary>
    [Fact]
    public void ArmourIsInLiftControlAndTheArmoury_AndNowhereElse() =>
        Assert.Equal([Raid.Control, Raid.Armoury], Raid.Build().Items.Where(item => item.Kind == ItemKind.Armour).Select(item => item.Room).Order(StringComparer.Ordinal));

    /// <summary>"A bit light on guards on upper floors on agent, secret was OK": who is standing on floors ten to thirteen, before anybody is sent for.</summary>
    [Theory]
    [InlineData("agent", 15)]
    [InlineData("secret", 18)]
    public void MenStandOnTheUpperFloors(string clearance, int expected)
    {
        GameSim sim = RaidRun.NewSim(Difficulty.Find(clearance));
        Assert.Equal(expected, sim.Guards.All.Count(guard => guard.Mind != SilverSight.Sim.Actors.GuardMind.Reserve && !sim.Figures.States[guard.Figure].Absent
            && sim.Figures.States[guard.Figure].Position.Y is float y && y >= Raid.FloorY(Raid.Offices) - 0.5f && y < Raid.FloorY(Raid.Roof) - 0.5f));
    }

    /// <summary>"A bit light on decorations": no room the player goes through is left with bare walls.</summary>
    [Fact]
    public void EveryRoomUpstairs_AndBothOfTheLiftsStops_HaveThingsInThem()
    {
        LevelDef level = Raid.Build();
        string[] rooms = [Raid.Dock, Raid.Dispatch, Raid.Control, Raid.Bunks, Raid.Shelves, .. level.Rooms.Select(room => room.Id).Where(id => id.StartsWith('f') && id.Count(c => c == '.') == 1 && !id.EndsWith(".west") && !id.EndsWith(".east"))];
        Assert.True(rooms.Length > 15);
        Assert.All(rooms, room => Assert.True(level.Props.Count(prop => prop.Room == room) >= 5, $"{room}: {level.Props.Count(prop => prop.Room == room)}"));
    }

    /// <summary>The dressing put the bench 5,800 flat triangles over its budget of 20,000 until its light was cut coarser than a floor's.</summary>
    [Fact]
    public void WhatIsOnlyLookedAt_IsCutCoarserThanAFloor() =>
        Assert.All(Raid.Build().Rooms.Where(room => room.Id.StartsWith('f') || room.Id == Raid.Dock), room => Assert.True(room.OpenSky || room.SceneryCell > room.LightCell, room.Id));
}
