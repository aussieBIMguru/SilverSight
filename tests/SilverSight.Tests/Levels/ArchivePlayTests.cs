using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>
/// ARCHIVE walked: the ways between its floors, the book lift's shaft, the errands in order, and the
/// whole mission on each clearance by a scripted player. The guards stand still for these: they say
/// the mission can be done, and nothing about whether it is hard.
/// </summary>
public sealed class ArchivePlayTests(ITestOutputHelper output)
{
    private const float Step = 1f / 60f;
    private const float F1 = Archive.FirstY, F2 = Archive.SecondY, Below = Archive.BelowY, Top = Archive.TopTierY, Floor = Archive.StacksY;

    /// <summary>A scripted player: walks a list of points, turns to face things, holds Use.</summary>
    private sealed class Player(GameSim sim)
    {
        private readonly WalkerBot _bot = new(sim);

        public string Room => _bot.Room;

        /// <summary>Walks through each point in turn. Fails the test, saying where, if one is not reached.</summary>
        public void Walk(CommandButtons hold, params (float X, float Z)[] points)
        {
            foreach ((float x, float z) in points)
            {
                Assert.True(_bot.WalkTo(x, z, hold, seconds: 20f), $"Stopped short of ({x}, {z}) at {sim.Player.Position} in {Room}.");
            }
        }

        public void Walk(params (float X, float Z)[] points) => Walk(CommandButtons.None, points);

        /// <summary>Turns to face a plan point, then holds Use until a condition holds or time runs out.</summary>
        public void UseAt(float x, float z, float seconds, Func<bool> until)
        {
            for (int i = 0; i < 90; i++)
            {
                Vector2 to = new Vector2(x, z) - new Vector2(sim.Player.Position.X, sim.Player.Position.Z);
                float off = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Y) - sim.Player.Yaw, MathF.Tau);
                if (MathF.Abs(off) < 0.02f)
                {
                    break;
                }

                sim.Step(new PlayerCommand(Vector2.Zero, Math.Clamp(off, -0.2f, 0.2f), 0f, CommandButtons.None), Step);
            }

            for (int i = 0; i < seconds * 60f && !until(); i++)
            {
                sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Use }, Step);
            }

            sim.Step(PlayerCommand.Idle, Step);
            Assert.True(until(), $"Use at ({x}, {z}) did nothing in {seconds} s, from {sim.Player.Position} in {Room}. Prompt: '{sim.Devices.Prompt.Text}'.");
        }

        public void Wait(float seconds)
        {
            for (int i = 0; i < seconds * 60f; i++)
            {
                sim.Step(PlayerCommand.Idle, Step);
            }
        }
    }

    private static int DeviceIndex(Level level, string id) => Enumerable.Range(0, level.Def.Devices.Count).First(i => level.Def.Devices[i].Id == id);

    [Fact]
    public void EveryFloor_IsJoinedToTheNext_ByAStairAWalkerCanFind()
    {
        Level level = ArchiveTests.Build();
        RoutePlanner planner = new(level, new BodyShape(0.3f, 1.8f, 0.4f));
        RoutePath path = new();
        (string Room, Vector3 At)[] places =
        [
            (Archive.Street, new Vector3(5f, 0f, -4f)), (Archive.Hall, new Vector3(15f, 0f, 7f)), (Archive.MarshRoom, new Vector3(15f, F1, 7f)),
            (Archive.Index, new Vector3(13f, F2, 9.8f)), (Archive.Chief, new Vector3(22f, F2, 8f)), (Archive.DeadFiles, new Vector3(15f, Below, 9.6f)),
            (Archive.Duty, new Vector3(22f, Below, 8f)), (Archive.Boiler, new Vector3(5f, Below, 9f)), (Archive.Lobby, new Vector3(13f, Below, 19.3f)),
            (Archive.TopEast, new Vector3(26.3f, Top, 15f)), (Archive.TopWest, new Vector3(3.7f, Top, 15f)), (Archive.MiddleWest, new Vector3(7.3f, Archive.MiddleTierY, 15f)),
            (Archive.FloorSouth, new Vector3(15f, Floor, 15f)), (Archive.FloorNorth, new Vector3(15f, Floor, 4.6f)), (Archive.Cage, new Vector3(15f, Floor, 9.6f)),
        ];
        for (int i = 1; i < places.Length; i++)
        {
            Assert.True(
                planner.Plan(places[i - 1].At, level.RoomIndex(places[i - 1].Room), places[i].At, level.RoomIndex(places[i].Room), path),
                $"No way from {places[i - 1].Room} to {places[i].Room}.");
        }

        // And back up by the back stair, whose doors open from inside it.
        Assert.True(planner.Plan(new Vector3(21f, Below, 15f), level.RoomIndex("bs.foot"), new Vector3(28.5f, F2, 16f), level.RoomIndex("bs.2"), path));
    }

    [Fact]
    public void TheBookLift_IsClimbedFromThePostRoom_DownToTheStacks_AndUpToTheChiefsOffice()
    {
        Level level = ArchiveTests.Build();
        Assert.Equal(5, level.Def.Ladders.Count);
        GameSim sim = ArchiveTests.Quiet(level, at: new Vector3(28.6f, 0f, 4.4f), yaw: -MathF.PI / 2f);
        ArchiveTests.SendGuardsAway(sim);
        Player player = new(sim);

        // In by the post room's hatch, on hands and knees; then down two ladders to the top tier.
        player.Walk(CommandButtons.Crouch, (30.9f, 4.4f));
        Assert.Equal("lift.2", player.Room);
        player.Walk((30.9f, 2.95f));
        player.Wait(1f);
        Assert.InRange(sim.Player.Position.Y, Below - 0.05f, Below + 0.2f);
        player.Walk((30.9f, 1.75f));
        player.Wait(1f);
        Assert.InRange(sim.Player.Position.Y, Top - 0.05f, Top + 0.2f);
        player.Walk(CommandButtons.Crouch, (29.2f, 2f));
        Assert.Equal(Archive.TopEast, player.Room);

        // Back in, and up four ladders to the second floor, where the hatch opens from the shaft only.
        player.Walk(CommandButtons.Crouch, (30.9f, 2f));
        player.Walk((30.9f, 3.2f), (30.9f, 4.4f), (30.9f, 5.6f), (30.9f, 6.8f));
        Assert.Equal("lift.4", player.Room);
        Assert.InRange(sim.Player.Position.Y, F2 - 0.05f, F2 + 0.2f);
        player.Walk(CommandButtons.Crouch, (28.8f, 6.8f));
        Assert.Equal(Archive.Chief, player.Room);

        // From the office side the hatch has no handle.
        player.Wait(8f);
        Assert.False(new WalkerBot(sim).WalkTo(30.9f, 6.8f, CommandButtons.Crouch, seconds: 4f));
        Assert.Equal(Archive.Chief, player.Room);
    }

    /// <summary>The errands, in the order the briefing gives them, by the stairs; then out by the back stair.</summary>
    private void RunMission(string difficulty)
    {
        Level level = ArchiveTests.Build();
        GameSim sim = ArchiveTests.Quiet(level, difficulty);
        sim.Devices.Paused = false;
        ArchiveTests.SendGuardsAway(sim);
        Player player = new(sim);
        Assert.Equal(Archive.Street, player.Room);

        // In at the front, through the counter and the hall, and up the main stair to Marsh's room.
        player.Walk((5f, -1.5f), (5f, 2.4f), (8.6f, 2.4f), (8.6f, 5.5f), (11.5f, 5.5f), (15f, 9.5f), (15f, 12.5f), (1f, 12.5f), (1f, 14.9f), (8.5f, 14.9f), (8.5f, 12.5f), (15f, 12.5f), (15f, 9.5f), (15.05f, 3.5f));
        Assert.Contains(Archive.ChiefKey, level.Def.Items.Where((_, i) => sim.Devices.ItemTaken[i]).Select(item => item.Id));

        if (difficulty != "agent")
        {
            // The duty log: the copier goes on the registry terminal now, and is collected on the way out.
            player.Walk((17.6f, 8.1f));
            int spot = DeviceIndex(level, Archive.DutyLogSpot);
            player.UseAt(18.66f, 8.1f, 4f, () => sim.Devices.Status[spot].Planted);
        }

        // Up to the second floor: the shelf mark from the card index, then the Chief's card.
        player.Walk((15f, 9.5f), (15f, 12.5f), (8.5f, 12.5f), (8.5f, 17.1f), (1f, 17.1f), (1f, 12.5f), (15f, 12.5f), (15f, 9.6f), (16.85f, 9.6f), (16.85f, 2f));
        player.Walk((16.85f, 9.6f), (15f, 9.6f), (15f, 12.5f), (24.2f, 12.5f));
        int chiefLock = DeviceIndex(level, "chief.lock");
        player.UseAt(25.9f, 11.3f, 4f, () => sim.Devices.Status[chiefLock].Opened);
        player.Walk((25f, 12.5f), (25f, 9.6f), (27.6f, 5f), (27.35f, 3.5f));
        Assert.Equal(CardLevel.Red, sim.Devices.Card);

        // Down: the main stair, the cellar door, the dead files' corridor, the lobby, the stair to the stacks.
        player.Walk((25f, 9.6f), (25f, 12.5f), (1f, 12.5f), (1f, 17.1f), (8.5f, 17.1f), (8.5f, 14.9f), (1f, 14.9f), (1f, 12.5f), (11.6f, 12.5f), (11.6f, 17.1f), (19f, 17.1f), (19.05f, 12.5f));
        Assert.Equal(Archive.BelowCorridor, player.Room);

        // The fuse board in the boiler room: the grid and both cameras are out for a minute. Then the
        // lobby and down, without stopping.
        player.Walk((5f, 12.5f), (5f, 9.6f), (8.9f, 7f));
        int firstBeam = Enumerable.Range(0, level.Def.Lasers.Count).First(i => level.Def.Lasers[i].Id == Archive.Grid[0]);
        player.UseAt(9.67f, 7f, 4f, () => sim.Devices.LaserIsOff(firstBeam));
        player.Walk((5f, 9.6f), (5f, 12.5f), (11.5f, 12.5f), (11.5f, 19.3f), (26.8f, 19.3f), (26.8f, 16.5f));
        Assert.Equal(Archive.TopEast, player.Room);

        // Round the top tier to the iron stair, down it to the floor, and in at the cage.
        player.Walk((26.3f, 1.2f), (26.3f, -0.7f), (3.7f, -0.7f), (3.7f, 16.8f), (1.5f, 16.8f), (1.5f, 19.2f), (14.5f, 19.2f), (14.5f, 16.5f), (10.4f, 14f), (10.4f, 5f), (15f, 5f));
        Assert.Equal(Archive.FloorNorth, player.Room);
        Assert.True(sim.Devices.LaserIsOff(firstBeam), $"The grid came back on after {sim.Mission.Stats.Seconds:0} s, before the cage was reached.");
        int reader = DeviceIndex(level, Archive.CageReader);
        player.UseAt(16f, 6.2f, 4f, () => sim.Devices.Status[reader].Opened);
        player.Walk((15f, 7f), (15f, 9.9f));
        Assert.Equal(Archive.Cage, player.Room);
        player.UseAt(15f, 10.72f, 6f, () => sim.Devices.Quest.Contains(Archive.WardenFile));
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("file"));
        Assert.Equal(0, sim.Devices.LaserTrips);

        // Out: back up the iron stair and the stair to the lobby, and up the back stair to the first floor.
        player.Walk((15f, 5f), (10.4f, 5f), (10.4f, 14f), (14.5f, 16.5f), (14.5f, 19.2f), (1.5f, 19.2f), (1.5f, 16.8f), (3.7f, 16.8f), (3.7f, -0.7f), (26.3f, -0.7f), (26.8f, 16.5f), (26.8f, 19.3f), (11.5f, 19.3f), (11.5f, 12.5f), (21f, 12.5f), (21f, 14.9f), (28.5f, 14.9f));
        Assert.Equal("bs.g", player.Room);
        if (difficulty != "agent")
        {
            player.Walk((28.5f, 17.1f), (20.85f, 17.1f), (20.85f, 12.5f), (15f, 12.5f), (15f, 9.5f), (17.6f, 8.1f));
            player.UseAt(18.66f, 8.1f, 30f, () => sim.Devices.Quest.Contains(Archive.DutyLog));
            Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("log"));
            player.Walk((15f, 9.5f), (15f, 12.5f), (8.5f, 12.5f), (8.5f, 14.9f), (1f, 14.9f), (1f, 12.5f), (15f, 12.5f));
        }
        else
        {
            player.Walk((28.5f, 12.5f), (15f, 12.5f));
        }

        // And out at the front, past the night desk.
        player.Walk((15f, 9.5f), (11.5f, 5.5f), (8.6f, 5.5f), (8.6f, 2.4f), (5f, 2.4f), (5f, -2f));
        player.Wait(0.5f);
        output.WriteLine($"{difficulty}: {sim.Mission.Stats.Seconds:0} s, outcome {sim.Mission.Outcome}, in {player.Room}. " + string.Join("; ", sim.Mission.Objectives.Select((o, i) => $"{o.Id}={sim.Mission.StateOf(i)}")) + " | " + string.Join(" / ", sim.Messages.TakeLast(6)));
        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);
        Assert.Equal(0, sim.TimesCaught);
        Assert.Equal(0, sim.Mission.Stats.Kills);
    }

    [Theory]
    [InlineData("agent")]
    [InlineData("secret")]
    [InlineData("covert")]
    public void TheWholeMission_CanBeDone_OnEachClearance(string difficulty) => RunMission(difficulty);
}