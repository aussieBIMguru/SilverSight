using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Levels;

/// <summary>What Gavin found playing RAID (28 Dec 2026), each point with what keeps it fixed.</summary>
public sealed class RaidFeedbackTests
{
    /// <summary>
    /// "Can we just lose foot level laser beams, theyre too hard to get right in first person", and then "foot
    /// level beams should be out generally": no level has a beam lying low, at any moment, or two so close
    /// that there is nowhere to stand between. ARCHIVE's stand upright: they are walked between.
    /// </summary>
    [Theory]
    [InlineData("all")]
    [MemberData(nameof(SilverSight.Tests.World.FloatingThingsTests.Bays), MemberType = typeof(SilverSight.Tests.World.FloatingThingsTests))]
    public void NoBeamComesDownToYourFeet_AndThereIsRoomToStandBetweenThem(string bay)
    {
        LevelDef level = Bays.BuildRig(bay, RigTime.Night, -1, []).Def;
        LaserDef[] lying = [.. level.Lasers.Where(beam => MathF.Abs(beam.From.Y - beam.To.Y) < 1f)];
        foreach (LaserDef beam in lying)
        {
            float lowest = Enumerable.Range(0, 200).Min(i => Devices.BeamAt(beam, i * 0.05).From.Y) - level.Rooms.Single(room => room.Id == beam.Room).FloorY;
            Assert.True(lowest > Devices.StepOverMetres + 0.2f, $"{beam.Id} comes down to {lowest:0.00} m.");
            Assert.All(lying.Where(other => other != beam && other.Room == beam.Room), other =>
                Assert.True(Vector3.Distance(beam.From with { Y = 0f }, other.From with { Y = 0f }) >= 1.65f, $"{beam.Id} and {other.Id} are too close."));
        }

        Assert.Equal(bay switch { "all" or Raid.Bay or PlatformRig.Bay => 4, Trial.Bay => 5, Tower.Bay => 2, _ => 0 }, lying.Length);
    }
    /// <summary>"Make the rappel ropes stop at the roof": wherever men come in by a window from a roof the player stands on, the rope is fixed under that roof's own edge.</summary>
    [Theory]
    [InlineData("raid")]
    [InlineData("siege")]
    [InlineData("streets")]
    public void RopesStopAtTheEdgeOfTheRoofAboveTheWindow(string bay)
    {
        Level level = Bays.BuildRig(bay, RigTime.Night, -1, []);
        foreach (BreachDef breach in level.Def.Mission!.Breaches)
        {
            foreach (BreachWay way in breach.Ways)
            {
                PropDef pane = level.Props.Single(prop => prop.Def.Id == way.Pane).Def;
                PadDef pad = level.FindPad(way.Landing)!;
                Vector3 glass = (pane.Min + pane.Max) / 2f, inward = Vector3.Normalize((pad.Position - glass) with { Y = 0f });
                float edge = Assert.NotNull(breach.RopesFrom);
                int roof = level.FindRoom((glass + inward * 0.5f) with { Y = bay == "siege" ? edge + 0.5f : edge - 0.6f });
                Assert.True(roof >= 0 && level.Def.Rooms[roof].OpenSky, $"{way.Pane}: no roof over it at {edge:0.0} m.");
                
                // SIEGE's roof has a railing, which holds nothing up: there it is the roof itself.
                Assert.Equal(bay == "siege" ? level.Def.Rooms[roof].FloorY : level.Def.Rooms[roof].CeilingY, edge, 0.02f);
            }
        }
    }

    [Fact]
    public void ARopeIsFixedToTheWall_AndNothingOfItShowsOverTheEdge()
    {
        GameSim sim = Bays.NewSimAt(RaidRun.Build(), Raid.Bay, Difficulty.Find("agent"), new Vector3(20f, Raid.FloorY(Raid.Directors), 14.5f), MathF.PI);
        TowerTests.Run(sim, 4f, () => sim.Ropes.Count > 0);
        Assert.NotEmpty(sim.Ropes);
        float edge = Raid.FloorY(Raid.Roof) + Raid.Parapet;
        Assert.All(sim.Ropes, rope =>
        {
            Assert.InRange(rope.Top.Y, edge - 0.5f, edge - 0.1f);
            Assert.InRange(rope.FixedAt!.Value.Z, Raid.Depth + 0.05f, Raid.Depth + 0.2f);
        });
    }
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
