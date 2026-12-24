using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>
/// SUMMIT played from the cable car to the dome by a scripted player, at each clearance. It walks, turns,
/// holds Use and fires the detonator as a person would. The contractors are taken out of it (Ellery is
/// not): this proves the road, the charge, the copier and the ending, not the fight.
/// </summary>
public sealed class SummitPlayTests(ITestOutputHelper output)
{
    /// <summary>Takes every contractor out of the level before it starts, the parties as well. Ellery stays.</summary>
    internal static void SendContractorsAway(GameSim sim)
    {
        foreach (GuardState guard in sim.Guards.All)
        {
            if (guard.Id == Summit.Ellery)
            {
                continue;
            }

            sim.Mission.NoteGuardHit(guard.Figure, sim.Tick + 1);
            sim.Figures.States[guard.Figure].Health = 0f;
            sim.Figures.States[guard.Figure].Absent = true;
        }
    }

    // Out of the station, up the first ramp, west along the first leg, up the second ramp, east along
    // the second leg through the tunnel, and up the third ramp onto the terrace.
    internal static readonly (float X, float Z)[] UpTheRoad =
    [
        (22f, 11f), (28f, 11f), (48f, 15.5f), (63f, 17f), (63f, 31f), (63f, 35.9f), (9f, 35.9f), (9f, 49.6f),
        (15f, 57.6f), (21f, 57.6f), (28f, 54f), (63f, 54f), (63f, 68f),
    ];

    // From the staff block's door to the dome's, by the fourth ramp.
    internal static readonly (float X, float Z)[] ToTheDome = [(33f, 93f), (12f, 97f), (9f, 100f), (9f, 112f), (15f, 112.6f), (26f, 118.2f), (34f, 118.2f), (37f, 123f), (37f, 132f)];

    [Theory]
    [InlineData("agent")]
    [InlineData("secret")]
    [InlineData("covert")]
    public void TheWholeMission_IsDone_FromTheCableCarToTheDome_ByAScriptedPlayer(string clearance)
    {
        Level level = SummitTests.Build();
        GameSim sim = Bays.NewSim(level, Summit.Bay, Difficulty.Find(clearance));
        SendContractorsAway(sim);
        JunglePlayTests.Player player = new(sim);
        bool secret = clearance != "agent";
        Assert.Equal(Summit.ChargesIssued, sim.Devices.Charges);

        player.Walk(UpTheRoad);
        Assert.Equal(Summit.TerraceY, sim.Player.Position.Y, 0.2f);

        // The dish: a charge on its mount, back out of the way, and the detonator.
        int spot = SummitTests.Device(level, Summit.DishCharge);
        player.Walk((60f, 78f), (Summit.DishAt.X, Summit.DishAt.Y - 2.2f));
        player.UseAt(Summit.DishAt.X, Summit.DishAt.Y, 5f, () => sim.Devices.Status[spot].Planted);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("uplink"));
        player.Walk((46f, 83f), (34f, 83f));
        player.Detonate();
        player.Wait(1f);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("uplink"));
        Assert.True(sim.Vitals.Health > 99f, "The dish's charge hurt the one who set it off from the staff block's door.");

        if (secret)
        {
            // Into the staff block, the copier onto the terminal, and wait for it.
            int copier = SummitTests.Device(level, Summit.GuidanceSpot);
            player.Walk((28f, 83f), (10f, 83f), (8.3f, 86f));
            player.UseAt(7f, 86f, 5f, () => sim.Devices.Status[copier].Planted);
            player.Press(SilverSight.Sim.Input.CommandButtons.None);
            player.Wait(SilverSight.Sim.Gear.Devices.CopierSeconds + 1f, () => sim.Devices.Status[copier].Ready);
            player.UseAt(7f, 86f, 5f, () => sim.Devices.Quest.Contains(Summit.Guidance));
            Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("data"));
            player.Walk((10f, 83f), (28f, 83f), (34f, 83f));
        }

        // Up the last ramp, across the summit, in at the dome's door and up to her desk.
        player.Walk(ToTheDome);
        Assert.Equal(Summit.Dome, level.Rooms[sim.Player.Room].Def.Id);
        Assert.DoesNotContain(Summit.Name, sim.Devices.Quest);
        player.Walk((33.6f, 137.6f), (33.6f, 144f), (37f, 145.4f));
        player.Wait(1f, () => sim.HandedOver(0));
        Assert.True(sim.HandedOver(0), $"She said nothing to someone stood at {sim.Player.Position}.");
        Assert.Contains(Summit.Name, sim.Devices.Quest);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("ellery"));

        // Nothing left but to hear her out: it ends by itself, as done, and she is alive.
        Assert.True(sim.Mission.OnlyFinaleLeft);
        player.Wait(40f, () => sim.Mission.Outcome != MissionOutcome.Playing);
        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);
        Assert.True(sim.Figures.States[SummitTests.Figure(level, Summit.Ellery)].IsAlive);
        output.WriteLine($"{clearance}: done in {sim.Mission.Stats.Seconds:0} s at a run, the contractors absent. "
            + string.Join("; ", sim.Mission.Objectives.Select((o, i) => $"{o.Id}={sim.Mission.StateOf(i)}")));
    }
}
