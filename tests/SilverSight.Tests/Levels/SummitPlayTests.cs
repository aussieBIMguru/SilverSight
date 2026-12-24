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
/// holds Use and fires the detonator as a person would. The contractors are taken out of it but for the
/// three who carry the gates' cards, who lie where they stood (and Ellery, who is as she is): this proves
/// the road, the three gates, the charge, the dome's door, the copier and the ending, not the fight.
/// </summary>
public sealed class SummitPlayTests(ITestOutputHelper output)
{
    /// <summary>Takes every contractor out of the level before it starts, the parties as well. Ellery stays, and anyone named.</summary>
    internal static void SendContractorsAway(GameSim sim, params string[] keep)
    {
        foreach (GuardState guard in sim.Guards.All)
        {
            if (guard.Id == Summit.Ellery || Array.IndexOf(keep, guard.Id) >= 0)
            {
                continue;
            }

            sim.Mission.NoteGuardHit(guard.Figure, sim.Tick + 1);
            sim.Figures.States[guard.Figure].Health = 0f;
            sim.Figures.States[guard.Figure].Absent = true;
        }
    }

    /// <summary>Puts someone down where they stand, as nobody's doing: what they carried lies beside them.</summary>
    internal static void PutDown(GameSim sim, string id)
    {
        int figure = SummitTests.Figure(sim.Level, id);
        sim.Mission.NoteGuardHit(figure, sim.Tick + 1);
        sim.Figures.Hurt(figure, 1000f, sim.Seconds, sim.Events);
    }

    // Out of the station and along the forecourt to where the gate's sergeant fell, by the gatehouse.
    internal static readonly (float X, float Z)[] ToTheFirstCard = [(24f, 11f), (27f, 11f), (28.5f, 9.4f), (55.6f, 9.4f), (55.6f, 12.4f)];

    // To the first gate's reader, and then through it, up the ramp, west along the first leg, up the
    // second ramp, east along the second leg through the tunnel, up the third ramp, and west along the
    // third leg to where the road's sergeant fell.
    internal static readonly (float X, float Z)[] ToTheFirstReader = [(58f, 13.4f), (62.6f, 15f), (63.2f, 20.3f)];

    internal static readonly (float X, float Z)[] UpTheRoad =
    [
        (62.6f, 18f), (66.5f, 18f), (72f, 18f), (84f, 20f), (86f, 30f), (84f, 37f), (22f, 37f), (4f, 37f), (4f, 44f),
        (12f, 50.8f), (20f, 50.8f), (24f, 47.6f), (30f, 46f), (35f, 47f), (57f, 47f), (58.6f, 47.9f), (62.8f, 47.5f), (68.6f, 47f),
        (74f, 44.8f), (77.4f, 44.8f), (84f, 47f), (86f, 58f), (80f, 61f), (74f, 55.2f), (62f, 55.2f), (60f, 59.2f), (40f, 59.2f),
        (36f, 56.6f), (30.5f, 56.6f),
    ];

    internal static readonly (float X, float Z)[] ToTheSecondReader = [(26.6f, 57.6f), (25.4f, 62.3f)];

    // Through the second gate, up the fourth ramp onto the terrace, and along its north side to the dish.
    internal static readonly (float X, float Z)[] ToTheDish = [(25.6f, 60f), (22f, 60f), (4f, 60f), (4f, 70f), (10f, 70.5f), (46f, 70.5f), (47.2f, 73f), (47.2f, 80f)];

    // From the staff block's door to the last gate's reader, through it, up the last ramp, along the
    // summit and in at the dome's door.
    internal static readonly (float X, float Z)[] ToTheLastReader = [(40f, 95.2f), (57f, 95.2f), (62f, 95.2f), (63.6f, 100f), (65f, 103.3f)];

    internal static readonly (float X, float Z)[] ToTheDome =
    [
        (64.6f, 101f), (68.5f, 101f), (72f, 101f), (86f, 102f), (86f, 112f), (84f, 117.6f), (34f, 117.6f), (34f, 121.6f), (34f, 125.2f), (34f, 130.4f),
    ];

    [Theory]
    [InlineData("agent")]
    [InlineData("secret")]
    [InlineData("covert")]
    public void TheWholeMission_IsDone_FromTheCableCarToTheDome_ByAScriptedPlayer(string clearance)
    {
        Level level = SummitTests.Build();
        GameSim sim = Bays.NewSim(level, Summit.Bay, Difficulty.Find(clearance));
        SendContractorsAway(sim, [.. Summit.CardHolders]);
        foreach (string holder in Summit.CardHolders)
        {
            PutDown(sim, holder);
        }

        JunglePlayTests.Player player = new(sim);
        bool secret = clearance != "agent";
        Assert.Equal(Summit.ChargesIssued, sim.Devices.Charges);
        Assert.Equal(CardLevel.None, sim.Devices.Card);

        // The first gate: its sergeant's card, the reader, and through.
        player.Walk(ToTheFirstCard);
        player.Wait(0.5f);
        Assert.Equal(CardLevel.Blue, sim.Devices.Card);
        player.Walk(ToTheFirstReader);
        player.UseAt(Summit.GateStationX, 20.3f, 4f, () => sim.Devices.Status[SummitTests.Device(level, Summit.StationReader)].Opened);

        // The road, all three legs of it, to the second card and the second gate.
        player.Walk(UpTheRoad);
        Assert.Equal(Summit.LegCY, sim.Player.Position.Y, 0.2f);
        player.Wait(0.5f);
        Assert.Equal(CardLevel.Amber, sim.Devices.Card);
        player.Walk(ToTheSecondReader);
        player.UseAt(Summit.GateRoadX + Summit.GateThick, 62.3f, 4f, () => sim.Devices.Status[SummitTests.Device(level, Summit.RoadReader)].Opened);
        player.Walk(ToTheDish);
        Assert.Equal(Summit.TerraceY, sim.Player.Position.Y, 0.2f);

        // The dish: a charge on its mount, back out of the way, and the detonator. The dome lets go.
        int spot = SummitTests.Device(level, Summit.DishCharge);
        player.UseAt(Summit.DishAt.X, Summit.DishAt.Y, 5f, () => sim.Devices.Status[spot].Planted);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("uplink"));
        Assert.Equal(0, sim.DoorsLetGo);
        player.Walk((44f, 84f), (39f, 86f), (38.6f, 93f));
        player.Detonate();
        player.Wait(1f);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("uplink"));
        Assert.Equal(1, sim.DoorsLetGo);
        Assert.Contains(Summit.DomeOpens, sim.Messages);
        Assert.True(sim.Vitals.Health > 99f, "The dish's charge hurt the one who set it off from the staff block's door.");

        // Into the staff block for the last card, where its officer fell; and on Secret the copier.
        player.Walk((37.6f, 93f), (34f, 93f), (24.6f, 93f));
        player.Wait(0.5f);
        Assert.Equal(CardLevel.Red, sim.Devices.Card);
        if (secret)
        {
            int copier = SummitTests.Device(level, Summit.GuidanceSpot);
            player.Walk((16f, 93f), (14.3f, 96f));
            player.UseAt(13f, 96f, 5f, () => sim.Devices.Status[copier].Planted);
            player.Press(SilverSight.Sim.Input.CommandButtons.None);
            player.Wait(SilverSight.Sim.Gear.Devices.CopierSeconds + 1f, () => sim.Devices.Status[copier].Ready);
            player.UseAt(13f, 96f, 5f, () => sim.Devices.Quest.Contains(Summit.Guidance));
            Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("data"));
            player.Walk((16f, 93f));
        }

        player.Walk((34f, 93f), (38.6f, 93f));
        player.Walk(ToTheLastReader);
        player.UseAt(Summit.GateTerraceX, 103.3f, 4f, () => sim.Devices.Status[SummitTests.Device(level, Summit.TerraceReader)].Opened);

        // Up the last ramp, along the summit, in at the dome's door and up to her desk.
        player.Walk(ToTheDome);
        Assert.Equal(Summit.Dome, level.Rooms[sim.Player.Room].Def.Id);
        Assert.DoesNotContain(Summit.Name, sim.Devices.Quest);
        player.Walk((31.2f, 131.6f), (31.2f, 137.4f), (34f, 140.4f));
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
