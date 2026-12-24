using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>
/// SHIPYARD walked: what is on the quay, the three ways east, what can be seen from where, and the whole
/// mission on each clearance by a scripted player. In the whole-mission runs the nests are live and are
/// cleared with the rifle as the level means them to be; the patrols on the ground are sent away, so the
/// runs say the mission can be done and nothing about how hard the patrols make it.
/// </summary>
public sealed class ShipyardPlayTests(ITestOutputHelper output)
{
    private static int DeviceIndex(Level level, string id) => Enumerable.Range(0, level.Def.Devices.Count).First(i => level.Def.Devices[i].Id == id);

    [Fact]
    public void ItIsAQuayInAStorm_WithFiveNests_ElevenOnTheGround_AndALoudRifle()
    {
        Level level = ShipyardTests.Build();
        LevelDef def = level.Def;
        Assert.NotNull(def.Storm);
        Assert.True(def.Storm!.Rain);

        List<FigureDef> guards = [.. def.Figures.Where(figure => figure.Guard is not null)];
        Assert.Equal(3, guards.Count(figure => figure.Guard!.Nest?.Kind == NestKind.Sniper));
        Assert.Equal(2, guards.Count(figure => figure.Guard!.Nest?.Kind == NestKind.Spotter));
        Assert.Equal(11, guards.Count(figure => figure.Guard!.Nest is null));
        Assert.All(guards, figure => Assert.Equal("rain_cape", figure.Outfit));

        // Every nest is somewhere you have to climb to, and every spotter has a working searchlight.
        foreach (FigureDef nest in guards.Where(figure => figure.Guard!.Nest is not null))
        {
            Assert.True(nest.Position.Y >= Shipyard.OfficeRoofY, $"{nest.Id} is on the ground.");
            Assert.True(nest.Guard!.Dummy);
        }

        foreach (string light in Shipyard.Spotlights)
        {
            Assert.Contains(def.MovingLights, moving => moving.Id == light && moving.Spotlight);
            Assert.Contains(guards, figure => figure.Guard!.Nest?.Light == light);
        }

        // You start on the warehouse roof with the loud rifle in your hands, a quiet pistol and a knife.
        GameSim sim = Bays.NewSim(level, Shipyard.Bay, Difficulty.Agent);
        Assert.Equal(Shipyard.WarehouseRoof, level.Rooms[sim.Player.Room].Def.Id);
        Assert.Equal([Arsenal.Longacre.Id, Arsenal.HaldenS.Id, Arsenal.Knife.Id], sim.Weapons.Slots.Select(slot => slot.Definition.Id));
        Assert.True(Arsenal.Longacre.NoiseMetres > 40f);
        Assert.Equal(1, sim.Devices.Trackers);
        Assert.True(sim.Devices.HasCamera);

        // Nine ladders: two off the warehouse, three on the long shed, one up each crane, the office and her bridge.
        Assert.Equal(9, def.Ladders.Count);

        // What each clearance is asked for.
        string[] Asked(Difficulty difficulty) => [.. new Mission(level, difficulty).Objectives.Select(objective => objective.Id)];
        Assert.Equal(["tracker", "out"], Asked(Difficulty.Agent));
        Assert.Equal(["tracker", "cargo", "cameras", "out"], Asked(Difficulty.SecretAgent));
        Assert.Equal(["tracker", "cargo", "cameras", "spotters", "unheard", "out"], Asked(Difficulty.CovertAgent));

        // The evidence the story's page asks for is in the level to be found.
        Assert.Contains(def.Items, item => item.Id == SilverSight.Sim.Story.StoryBook.EvidenceItem(7) && item.Kind == ItemKind.Quest);
    }

    [Fact]
    public void ThereAreThreeWaysEast_TheApron_TheLanes_AndTheShedsRoof()
    {
        Level level = ShipyardTests.Build();

        // The apron, along the water, from under the warehouse to the gangway's head.
        GameSim apron = ShipyardTests.Quiet(level, at: new Vector3(20f, 0f, 46f), yaw: -MathF.PI / 2f);
        ShipyardTests.SendGuardsAway(apron);
        ShipyardRun walk = new(apron);
        walk.Walk((40f, 50f), (116f, 50f), (160f, 50f), (199f, 50f), (199f, 29.5f), (210f, 29.5f));
        Assert.Equal(Shipyard.GangwayHead, walk.Room);
        Assert.InRange(apron.Player.Position.Y, Shipyard.DeckY - 0.05f, Shipyard.DeckY + 0.1f);

        // The lanes: the road, a cross lane, between the goods vans, between the east rows, and round to the gangway.
        GameSim lanes = ShipyardTests.Quiet(level, at: new Vector3(38f, 0f, 12f), yaw: -MathF.PI / 2f);
        ShipyardTests.SendGuardsAway(lanes);
        walk = new ShipyardRun(lanes);
        walk.Walk((59.5f, 12f), (59.5f, 24f), (74.5f, 24f), (74.5f, 34f), (93f, 34f), (93f, 24f), (128f, 24f), (148f, 24f), (165.5f, 24f), (165.5f, 12f), (198f, 12f), (199f, 29.5f), (205f, 29.5f));
        Assert.StartsWith("gangway", walk.Room);

        // The high road: down the warehouse's east ladder, up the shed's west end, along its roof and down its east end.
        GameSim roof = ShipyardTests.Quiet(level);
        ShipyardTests.SendGuardsAway(roof);
        walk = new ShipyardRun(roof);
        walk.Walk((35.4f, 20f), (38.5f, 20f));
        walk.Wait(3f, () => roof.Player.Grounded && roof.Player.Position.Y < 0.1f);
        Assert.InRange(roof.Player.Position.Y, -0.05f, 0.1f);
        Assert.True(roof.Vitals.Health > 99f, "The ladder down from the warehouse is a fall.");
        walk.Walk((41f, 6f), (46f, 6f));
        Assert.Equal(Shipyard.ShedRoof, walk.Room);
        Assert.InRange(roof.Player.Position.Y, Shipyard.ShedRoofY - 0.05f, Shipyard.ShedRoofY + 0.1f);
        walk.Walk((100f, 6.8f), (198f, 6.8f), (199.4f, 6f), (202f, 6f));
        walk.Wait(3f, () => roof.Player.Grounded && roof.Player.Position.Y < 0.1f);
        Assert.InRange(roof.Player.Position.Y, -0.05f, 0.1f);
        Assert.True(roof.Vitals.Health > 99f);
    }

    [Fact]
    public void WhatCanBeSeenFromWhere_IsWhatTheLevelIsBuiltOn()
    {
        Level level = ShipyardTests.Build();
        GameSim sim = ShipyardTests.Quiet(level);
        Vector3 Chest(string id) => sim.Figures.StrikePoint(ShipyardTests.FigureOf(level, id));
        bool Sees(Vector3 from, Vector3 to) => level.HasLineOfSight(sim.State, from, to);

        // From the south-east of the warehouse roof, the west crane's man can be shot: the first thing to do.
        Vector3 corner = new(33.2f, Shipyard.WarehouseRoofY + 1.6f, 33.2f);
        Assert.True(Sees(corner, Chest(Shipyard.Snipers[0])));
        Assert.True(Sees(Chest(Shipyard.Snipers[0]), corner));

        // He has the west apron under him, lamp after lamp, and nothing of a lane behind a stack.
        Vector3 eye = Chest(Shipyard.Snipers[0]) + Vector3.UnitY * 0.07f;
        Assert.True(Sees(eye, new Vector3(46f, 1f, 52.6f)));
        Assert.True(Sees(eye, new Vector3(20f, 1f, 50f)));
        Assert.False(Sees(eye, new Vector3(52f, 1f, 24f)), "The west crane sees into the lanes between the stacks.");
        Assert.False(Sees(eye, new Vector3(70f, 1f, 12f)), "The west crane sees the road behind the rows.");

        // The east crane has the apron past the office; her bridge has the east end and the gangway.
        Assert.True(Sees(Chest(Shipyard.Snipers[1]), new Vector3(140f, 1f, 50f)));
        Assert.True(Sees(Chest(Shipyard.Snipers[2]), new Vector3(190f, 1f, 48f)));
        Assert.True(Sees(Chest(Shipyard.Snipers[2]), new Vector3(205.5f, 1.6f, 29.5f)), "Her bridge cannot see her own gangway.");

        // Each nest can be reached with a rifle from open ground, which is how the whole-mission run clears them.
        Assert.True(Sees(new Vector3(100f, 1.6f, 34f), Chest(Shipyard.Spotters[0])));
        Assert.True(Sees(new Vector3(110f, 1.6f, 50f), Chest(Shipyard.Snipers[1])));
        Assert.True(Sees(new Vector3(186f, 1.6f, 48f), Chest(Shipyard.Snipers[2])));

        // Standing at the lamp bay nobody is told about the far jetty: that is for the east end.
        GameSim lamp = Bays.NewSim(level, Shipyard.LampBay, Difficulty.Agent);
        lamp.Guards.Frozen = true;
        ShipyardTests.Idle(lamp, 0.5f);
        Assert.DoesNotContain(lamp.Messages, message => message.Contains("JETTY", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("agent")]
    [InlineData("secret")]
    [InlineData("covert")]
    public void TheWholeMission_ByThunderAndThenTheSilencer_NestByNest_ToTheFreighterAndOut(string clearance)
    {
        // The nests are live. The patrols are not there and the cameras are off: see the summary.
        Level level = ShipyardTests.BuildNestsOnly();
        Difficulty difficulty = Difficulty.Find(clearance);
        GameSim sim = Bays.NewSim(level, Shipyard.Bay, difficulty);
        bool secret = difficulty != Difficulty.Agent, covert = difficulty == Difficulty.CovertAgent;
        sim.Devices.Paused = true;

        ShipyardRun run = new(sim);
        int Figure(string id) => ShipyardTests.FigureOf(level, id);
        void Clear(string id)
        {
            Assert.True(level.HasLineOfSight(sim.State, sim.ViewEye, sim.Figures.StrikePoint(Figure(id)), sim.Player.Room), $"No line to {id} from {sim.Player.Position}.");
            Assert.True(run.Drop(Figure(id)), $"{id} is still up after a round from {sim.Player.Position}.");
        }

        // The west crane, from the roof, under the first thunder.
        run.Walk((33.2f, 33.2f));
        run.WaitForThunder();
        Clear(Shipyard.Snipers[0]);
        Assert.Equal(0, sim.ShotsHeard);

        // Down the east ladder and along the road behind the rows, to the open container and the silencer.
        run.Walk((35.4f, 20f), (38.5f, 20f));
        run.Wait(3f, () => sim.Player.Grounded && sim.Player.Position.Y < 0.1f);
        run.Walk((42.5f, 20f), (42.5f, 12f), (90f, 12f), (90f, 30.75f), (86.5f, 30.75f), (79.2f, 30.9f));
        run.Take(Arsenal.LongacreQuiet.Id);

        // The office's searchlight man, from the rail yard.
        run.Walk((86.5f, 30.75f), (90f, 30.75f), (93f, 34f), (100f, 34f));
        Clear(Shipyard.Spotters[0]);
        int officeLight = Enumerable.Range(0, level.MovingLights.Count).First(i => level.MovingLights[i].Def.Id == Shipyard.Spotlights[0]);
        Assert.True(sim.State.MovingLightOff[officeLight]);

        if (secret)
        {
            // Into the harbour office, through to the back room, and the cameras' breaker.
            int breaker = DeviceIndex(level, "office.breaker.cameras");
            run.Walk((121f, 34.5f), (121f, 38f), (123f, 41f), (126.5f, 41f), (128.7f, 40.4f), (128.7f, 38.9f));
            run.UseAt(129.42f, 38.8f, 4f, () => sim.Devices.Status[breaker].State == SilverSight.Sim.Gear.DeviceState.Off, height: 1.4f);
            Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("cameras"));
            run.Walk((128.7f, 40.4f), (126.5f, 41f), (123f, 41f), (121f, 38f), (121f, 34.5f));
        }

        // The east crane, from the dark of the rail yard: the apron's lamps are his, and after him her
        // bridge's, so the apron is no way east. On by the lanes, between the east rows.
        run.Walk((132f, 34.5f), (140f, 30f));
        Clear(Shipyard.Snipers[1]);
        run.Walk((148f, 24f), (165.5f, 24f), (180.5f, 24f));

        if (secret)
        {
            // The open crate in the east rows.
            int cargo = DeviceIndex(level, Shipyard.CargoSpot);
            run.Walk((180.5f, 26.25f), (184f, 26.25f), (186.3f, 25.85f));
            run.UseAt(186.3f, 26.8f, 4f, () => sim.Devices.Status[cargo].Planted, height: 0.9f);
            Assert.Contains(Shipyard.CargoPhoto, sim.Devices.Quest);
            run.Walk((184f, 26.25f), (180.5f, 26.25f));
        }

        // The shed's searchlight man first, from under him at the east end of the rows: his light sweeps
        // the ground her bridge is shot from, and would show you to it.
        run.Walk((180.5f, 24f), (196.2f, 24f), (196.2f, 26f));
        Clear(Shipyard.Spotters[1]);

        // Then her bridge, from the dark ground short of the last lamp's pool.
        run.Walk((196.2f, 34f), (188.8f, 44.6f));
        run.Wait(0.3f);
        Assert.True(sim.Guards.PlayerDarkness > 0.55f, $"The ground the bridge is shot from is lit: darkness {sim.Guards.PlayerDarkness:0.00}.");
        Clear(Shipyard.Snipers[2]);
        if (covert)
        {
            Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("spotters"));
            Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("unheard"));
        }

        // Aboard, and the tracker onto her deck cargo.
        int spot = DeviceIndex(level, Shipyard.TrackerSpot);
        run.Walk((199f, 44f), (199f, 29.5f), (205.5f, 29.5f), (210f, 29.5f), (213.5f, 26.9f), (220.6f, 26.9f), (220.6f, 24.2f));
        run.UseAt(221.8f, 24f, 4f, () => sim.Devices.Status[spot].Planted, height: 0.9f);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("tracker"));

        // And away by the east boat.
        run.Walk((220.6f, 26.9f), (213.5f, 26.9f), (210f, 29.5f), (205.5f, 29.5f), (199f, 29.5f), (199f, 50f), (197.5f, 55.5f), (197.5f, 58f), (197.5f, 61.5f));
        run.Wait(0.5f);
        output.WriteLine($"{clearance}: {sim.Mission.Stats.Seconds:0} s, outcome {sim.Mission.Outcome}, in {run.Room}, health {sim.Vitals.Health:0}, heard {sim.ShotsHeard}. "
            + string.Join("; ", sim.Mission.Objectives.Select((o, i) => $"{o.Id}={sim.Mission.StateOf(i)}")));
        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);
        Assert.Equal(0, sim.ShotsHeard);
        Assert.Equal(PlayerVitals_Full, sim.Vitals.Health);
    }

    private const float PlayerVitals_Full = SilverSight.Sim.Player.PlayerVitals.MaxHealth;
}
