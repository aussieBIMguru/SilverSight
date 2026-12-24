using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>
/// CAVES walked end to end by a scripted player sending plain commands: off the beach, through the sea
/// cave and the gallery, a charge on the rockfall, over the chasm's two spans, through the crystal and
/// to the door, its charge, the wait, and in. The soldiers are not there: this is the place and the
/// mission's working, not the fight, which nobody has played.
/// </summary>
public sealed class CavesPlayTests(ITestOutputHelper output)
{
    // From the boat up the beach and into the cave mouth.
    internal static readonly (float X, float Z)[] UpTheBeach = [(10f, 46f), (30f, 36f), (38.4f, 35.6f), (44f, 34f), (50f, 36f)];

    // Through the sea cave: between the sandbags, round the post's lantern, and out by its east bay.
    internal static readonly (float X, float Z)[] ThroughTheCave = [(55f, 37f), (64f, 35.6f), (68.6f, 35.6f), (71.6f, 37.8f), (78f, 33f), (82f, 32.5f)];

    // Along the gallery, round its two bends, to the west face of the rockfall.
    internal static readonly (float X, float Z)[] AlongTheGallery = [(88.4f, 32.6f), (88.6f, 45.6f), (101.5f, 45.6f), (101.4f, 31f), (113.6f, 31f), (116.3f, 31f)];

    // Up out of the water, over the chasm by its two spans, and up to the crystal chamber.
    internal static readonly (float X, float Z)[] OverTheChasm =
    [
        (118.6f, 31f), (124f, 31f), (131f, 31f), (139f, 30f), (142.6f, 27f), (145.6f, 26.9f), (153.6f, 26.9f), (157f, 30f), (157f, 44.9f), (159.6f, 44.9f),
        (167.6f, 44.9f), (170.4f, 44.9f), (175f, 45f), (181f, 45f), (184f, 45f),
    ];

    // Through the crystal and along to the door.
    internal static readonly (float X, float Z)[] ToTheDoor = [(190f, 43.8f), (196f, 43.8f), (203f, 43.8f), (207f, 41f), (212f, 41f), (219f, 41f), (224f, 42.6f), (233f, 41.8f), (235.3f, 41f)];

    [Theory]
    [InlineData("agent")]
    [InlineData("secret")]
    [InlineData("covert")]
    public void TheWholeMission_IsDone_FromTheBoatToTheBackDoor_ByAScriptedPlayer(string clearance)
    {
        Level level = CavesTests.Build();
        GameSim sim = Bays.NewSim(level, Caves.Bay, Difficulty.Find(clearance));
        CavesRun run = new(sim);
        run.SendSoldiersAway();
        bool secret = clearance != "agent", covert = clearance == "covert";
        Assert.Equal(Caves.ChargesIssued, sim.Devices.Charges);
        Assert.False(sim.TideTurned);

        if (covert)
        {
            // The signal lamp first, from the beach, before anything else is done.
            MovingLight lamp = level.MovingLights.First(light => light.Def.Id == Caves.SignalLamp);
            int light = Enumerable.Range(0, level.MovingLights.Count).First(i => level.MovingLights[i].Def.Id == Caves.SignalLamp);
            run.Walk((12f, 44f), (22f, 24f), (28.4f, 17.4f));
            run.FireAt(lamp.Def.Position + new Vector3(0.3f, 0f, 0f), 6, () => sim.State.MovingLightOff[light]);
            run.Wait(0.3f);
            Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("lamp"));
            run.Walk((30f, 36f));
        }

        run.Walk(UpTheBeach);
        Assert.True(sim.TideTurned, "The tide did not turn on coming into the sea cave.");
        if (secret)
        {
            // The manifest, on the crate at the edge of the jetty.
            run.Walk((55f, 37f), (63.5f, 26f), (63.5f, 21.3f));
            run.UseAt(63.5f, 20.57f, 6f, () => sim.Devices.Quest.Contains(Caves.ManifestPhoto), height: 1.3f);
            Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("manifest"));
            run.Walk((63.5f, 26f));
        }

        run.Walk(ThroughTheCave);
        run.Walk(AlongTheGallery);

        // The rockfall: it is in the way, a charge on it, back round the last lantern, and the detonator.
        Assert.False(run.Try(119.4f, 31f, 3f), "Walked through the rockfall.");
        run.Walk((116.3f, 31f));
        run.UseAt(Caves.RockfallX, 31f, 5f, () => sim.Devices.Status[CavesRun.Device(level, Caves.RockfallCharge)].Planted, height: 1.4f);
        run.Walk((106f, 30.8f));
        float before = sim.Vitals.Health;
        run.Detonate();
        run.Wait(0.5f);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("rockfall"));
        Assert.Equal(before, sim.Vitals.Health);
        run.Take(Arsenal.KoltVarga74.Id);

        run.Walk((113.6f, 31f));
        run.Walk(OverTheChasm);
        Assert.Equal(Caves.CrystalY, sim.Player.Position.Y, 0.3f);
        Assert.False(sim.TideHeld);

        run.Walk(ToTheDoor);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("reach"));

        // The door: its charge, back across the chamber, and the fuse.
        run.UseAt(Caves.DoorX, Caves.DoorZ, 5f, () => sim.Devices.Status[CavesRun.Device(level, Caves.DoorCharge)].Planted);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("fuse"));
        double set = sim.Seconds;
        run.Walk((233f, 41.8f), (224f, 42.6f), (221f, 46f));
        run.Wait(Caves.DoorFuseSeconds + 3f, () => sim.Mission.StateOf("door") == ObjectiveState.Done);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("door"));
        Assert.InRange(sim.Seconds - set, Caves.DoorFuseSeconds - 0.5, Caves.DoorFuseSeconds + 0.5);
        Assert.Equal(before, sim.Vitals.Health);
        Assert.Equal(MissionOutcome.Playing, sim.Mission.Outcome);

        // And in.
        run.Walk((224f, 42.6f), (233f, 41.4f), (235.6f, 41f), (239f, 41f));
        run.Wait(0.5f);
        output.WriteLine($"{clearance}: done in {sim.Mission.Stats.Seconds:0} s at a run, the soldiers absent; the water at {sim.TideY:0.00}, health {sim.Vitals.Health:0}. "
            + string.Join("; ", sim.Mission.Objectives.Select((o, i) => $"{o.Id}={sim.Mission.StateOf(i)}")));
        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);
    }
}
