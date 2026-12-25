using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>
/// WORKSHOP played through by a scripted player with everyone in it (R32): to Quill for the gun, round
/// the benches, each gadget to its place, the bars, the envelope where it is asked for, a post in the
/// yard until the last wave is done, and out to the car. It is kept alive, and a man who has had sight
/// of it for two seconds goes down, so it says the mission can be done and how its time is spent, not
/// whether a person would win it.
/// </summary>
public sealed class WorkshopPlayTests(ITestOutputHelper output)
{
    /// <summary>The most seconds of the siege the scripted player may spend with nothing to do. SAFEHOUSE's was most of four minutes.</summary>
    public const float MostIdleSeconds = 45f;

    [Theory]
    [InlineData("agent", WorkshopRun.QuickHandSeconds)]
    [InlineData("secret", WorkshopRun.QuickHandSeconds)]
    [InlineData("covert", WorkshopRun.QuickHandSeconds)]
    [InlineData("agent", WorkshopRun.SlowHandSeconds)]
    [InlineData("secret", WorkshopRun.SlowHandSeconds)]
    public void AScriptedPlayer_HoldsTheArch_SetsTheTraps_AndGetsToTheCar_WithLittleTimeIdle(string difficulty, float engageSeconds)
    {
        Level level = WorkshopTests.Build();
        GameSim sim = Bays.NewSim(level, Workshop.Bay, Difficulty.Find(difficulty));
        WorkshopRun run = new(sim, level, engageSeconds);
        bool covert = difficulty == "covert";
        List<string> log = [];
        void Note(string what) => log.Add($"{sim.Seconds,5:0.0} s  {what}");

        void Go(float x, float y, float z, string room) =>
            Assert.True(run.Go(new Vector3(x, y, z), room), $"Stopped short of ({x}, {z}) in {room}: at {sim.Player.Position} in {level.Rooms[sim.Player.Room].Def.Id}.\n{string.Join('\n', log)}");

        void Set(string spot, float x, float y, float z)
        {
            DeviceDef place = WorkshopTests.Device(level, spot);
            Go(x, y, z, place.Room);
            run.Work(place.Position, Devices.TrapSetSeconds + 0.3f);
            Assert.True(sim.Devices.Status[WorkshopTests.IndexOf(level, spot)].Opened, $"'{spot}' was not set: '{sim.Devices.Prompt.Text}'.\n{string.Join('\n', log)}");
            Note($"set {spot}");
        }

        // To Quill, for the gun; then round the benches.
        Assert.Empty(sim.Weapons.Slots);
        Go(6.2f, 0f, 8.2f, Workshop.Shop);
        run.Work(new Vector3(7.2f, 0f, 9.2f), 0.2f);
        Assert.Contains("harrow12", sim.Weapons.Slots.Select(slot => slot.Definition.Id));
        Note("has the gun");
        Go(1.4f, 0f, 9.3f, Workshop.Shop);
        Go(1.4f, 0f, 4.3f, Workshop.Shop);
        Go(1.4f, 0f, 1.6f, Workshop.Shop);
        Go(7f, 0f, 1.4f, Workshop.Shop);
        Assert.Equal(4, sim.Devices.Quest.Count);
        Note("has the four gadgets");

        // The kettle in the range door, and the guns off the range's table on the way.
        Go(12.9f, 0f, 13.8f, Workshop.Range);
        Assert.Contains("kolt_varga_74", sim.Weapons.Slots.Select(slot => slot.Definition.Id));
        Set(Workshop.KettleSpot, 12.2f, 0f, 15.1f);
        if (!covert)
        {
            // The hook, up in the loft. (At Covert Agent clearance the loft is left: nobody is to follow you in.)
            Set(Workshop.HookSpot, Workshop.MainDoor.X, Workshop.LoftY, 15.1f);
        }

        // Out into the yard: the nightingale at the stage, the door-knocker and the bar at the gate.
        Set(Workshop.NightingaleSpot, Workshop.StageX1 - 0.6f, 0f, Workshop.StageZ1 + 0.9f);
        run.OpensDoors = false;
        Set(Workshop.KnockerSpot, WorkshopTests.Device(level, Workshop.KnockerSpot).Position.X, 0f, Workshop.YardZ1 - 0.9f);
        run.OpensDoors = true;

        if (difficulty != "agent")
        {
            ItemDef envelope = level.Def.Items.Single(item => item.Id == Workshop.Envelope);
            Go(envelope.Position.X + 0.5f, 0f, envelope.Position.Z, Workshop.Cabin);
            Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("envelope"));
            Note("has the envelope");
        }

        // A post in the yard, between the doors and the gate, until they have no more to send.
        Go(4.6f, 0f, 20.6f, Workshop.YardMain);
        Note("at the post");
        run.Wait(400f, () => sim.SiegeOver);
        Assert.True(sim.SiegeOver, $"The siege never ended.\n{string.Join('\n', log)}");
        Note("the siege is over");
        float siege = sim.SiegeSeconds;

        // To the car.
        Go(Workshop.LaneCarX0 + 1.5f, 0f, 23f, Workshop.LaneCar);
        foreach (string line in log)
        {
            output.WriteLine(line);
        }

        output.WriteLine($"{difficulty}, a fight of {engageSeconds:0} s a man: the siege took {siege:0} s; the whole mission {sim.Seconds:0} s. Fighting {run.Fighting:0.0} s, on errands {run.Errands:0.0} s, with nothing to do {run.Idle:0.0} s.");
        output.WriteLine($"Put down by the player {run.Met}, by traps {sim.DownedByTraps}; traps sprung {sim.TrapsSprung} of {sim.Devices.TrapsSet} set; bars dropped {sim.Devices.BarsDropped}, broken {sim.Devices.BarsBroken}; ground lost {sim.FloorsLost}.");
        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);
        Assert.Equal(0, sim.FloorsLost);
        Assert.True(run.Idle <= MostIdleSeconds, $"The scripted player had nothing to do for {run.Idle:0} s of a {siege:0} s siege.");
        Assert.True(siege <= 260f, $"The siege ran {siege:0} s: it is meant to be about four minutes at most.");
        Assert.True(sim.TrapsSprung >= 1, "No trap was sprung.");
    }
}
