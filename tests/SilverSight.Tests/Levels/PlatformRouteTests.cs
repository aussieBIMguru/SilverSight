using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;

namespace SilverSight.Tests.Levels;

/// <summary>
/// A body walks Gavin's route through the platform, and into every other room, with the plain commands a
/// person sends. The second hostile review (24 Dec 2026) found that no test did: a painted strip on the
/// stair's top tread had stopped the player two steps short of the hub, and every test passed. Dressing is
/// what breaks a route, so this is the test that dressing has to pass.
/// </summary>
public sealed class PlatformRouteTests
{
    private const float Step = 1f / 60f;

    private static Level Build() => Bays.BuildRig(PlatformRig.Bay, RigTime.Night, -1, []);

    /// <summary>A sim with every guard taken out of it, so that only the level is being walked.</summary>
    private static (GameSim Sim, WalkerBot Bot) Alone(Level level, Vector3? at = null)
    {
        GameSim sim = at is Vector3 where
            ? Bays.NewSimAt(level, PlatformRig.Bay, Difficulty.Agent, where, 0f)
            : Bays.NewSim(level, PlatformRig.Bay, Difficulty.Agent);
        foreach (GuardState guard in sim.Guards.All)
        {
            sim.Figures.States[guard.Figure].Absent = true;
        }

        sim.Guards.Frozen = true;
        return (sim, new WalkerBot(sim));
    }

    /// <summary>Walks a list of points, each ending in a room; says where it stopped if it did.</summary>
    private static void Walk(GameSim sim, WalkerBot bot, params (float X, float Z, string Room)[] legs)
    {
        foreach ((float x, float z, string room) in legs)
        {
            Assert.True(bot.WalkTo(x, z, seconds: 20f), $"Stopped short of ({x}, {z}) at {sim.Player.Position} in {bot.Room}.");
            Assert.True(room == bot.Room, $"At ({x}, {z}) the player is in '{bot.Room}', not '{room}'.");
        }
    }

    [Fact]
    public void TheWholeOfHisRoute_FromTheBoatUpTheLegOverTheGantriesThroughTheLowerRoomsAndUpTheStairToTheHelipad()
    {
        Level level = Build();
        (GameSim sim, WalkerBot bot) = Alone(level);
        Assert.Equal(PlatformRig.BoatRoom, bot.Room);

        // Up the leg by its ladder.
        Assert.True(bot.WalkTo(-3f, 20.4f, seconds: 8f));
        Assert.True(bot.WalkTo(-3f, 19f, seconds: 20f), $"Stopped on the ladder at {sim.Player.Position} in {bot.Room}.");
        Assert.Equal("gantry.head", bot.Room);
        Assert.InRange(sim.Player.Position.Y, PlatformRig.LowerY - 0.05f, PlatformRig.LowerY + 0.3f);

        Walk(sim, bot,
            (4f, 19f, "gantry.a"), (10.5f, 19f, "gantry.b"), (10.5f, 16.8f, "gantry.spur"),
            (10.5f, 13.6f, "under.lobby"), (6.3f, 13.2f, "under.lobby"), (6.3f, 10.3f, "under.store"),
            (10.5f, 10.3f, "stair.foot"), (10.5f, 2.4f, "stair.top"), (10.5f, 0f, "hub"),
            (21f, 0f, "hub"), (24.5f, 0f, "deck.main"), (36f, 0f, PlatformRig.PadRoom));
        Assert.InRange(sim.Player.Position.Y, -0.05f, 0.1f);

        // And back the way he came, down the stair and the ladder, to the boat.
        Walk(sim, bot,
            (24.5f, 0f, "deck.main"), (21f, 0f, "hub"), (10.5f, 0f, "hub"), (10.5f, 2.4f, "stair.top"),
            (10.5f, 10.3f, "stair.foot"), (10.5f, 13.6f, "under.lobby"), (10.5f, 16.8f, "gantry.spur"),
            (10.5f, 19f, "gantry.b"), (-3f, 19f, "gantry.head"));
        Assert.True(bot.WalkTo(-3f, 21.5f, seconds: 20f), $"Stopped on the way down at {sim.Player.Position} in {bot.Room}.");
        Assert.Equal(PlatformRig.BoatRoom, bot.Room);
        Assert.False(sim.PlayerDead);
    }

    [Fact]
    public void EveryOtherRoom_CanBeWalkedInto_AndOutOf()
    {
        Level level = Build();

        // Both gantry platforms, from the ladder's head.
        (GameSim sim, WalkerBot bot) = Alone(level, new Vector3(-3f, PlatformRig.LowerY, 19f));
        Walk(sim, bot,
            (-5f, 19f, "gantry.corner.w"), (-5f, 12f, "gantry.west"), (-5f, 5.5f, "gantry.plat.w.a"), (-8f, 6f, "gantry.plat.w"),
            (-5f, 5.5f, "gantry.plat.w.a"), (-5f, 19f, "gantry.corner.w"), (16f, 19.4f, "gantry.c"), (21f, 19f, "gantry.corner.e"),
            (21f, 12f, "gantry.east"), (21f, 5.5f, "gantry.plat.e.a"), (24f, 6f, "gantry.plat.e"));

        // The generator room, by both its doors.
        (sim, bot) = Alone(level, new Vector3(10.5f, PlatformRig.LowerY, 13.6f));
        Walk(sim, bot, (14.6f, 13.2f, "under.lobby"), (14.6f, 9.6f, "under.plant"), (13.2f, 10.3f, "under.plant"), (10.5f, 10.3f, "stair.foot"));

        // The two rooms north of the hub.
        (sim, bot) = Alone(level, new Vector3(10.5f, 0f, 0f));
        Walk(sim, bot,
            (3.5f, 0f, "hub"), (3.5f, -4f, "hub.held"), (3.5f, 0f, "hub"), (15f, 0f, "hub"), (15f, -3.2f, "hub.guards"),
            (20f, -3.4f, "hub.guards"), (10f, -6.6f, "hub.guards"), (15f, -3.2f, "hub.guards"), (15f, 0f, "hub"));

        // Behind the blue door: the barracks and the two rooms off it, and out again by the latch.
        (sim, bot) = Alone(level, new Vector3(-5f, 0f, 2.6f));
        Walk(sim, bot,
            (-8.6f, -1.5f, "barracks"), (-13f, -1.5f, "west.lab"), (-8.6f, -1.5f, "barracks"), (-8.6f, 3.6f, "barracks"),
            (-13f, 3.6f, "west.held"), (-8.6f, 3.6f, "barracks"), (-3f, 0f, "barracks"), (2f, 0f, "hub"));

        // Behind the amber door: the anteroom, the terminal room and the post, and back out by the latch.
        (sim, bot) = Alone(level, new Vector3(-13.8f, 0f, -6.5f));
        Walk(sim, bot,
            (-21f, -6.5f, "west.terminal.room"), (-28.4f, -6.5f, "west.post"), (-21f, -6.5f, "west.terminal.room"),
            (-13.8f, -6.5f, "west.ante"), (-8.6f, -6.5f, "barracks"));

        // The vault, and out of it by the latch on its inside.
        (sim, bot) = Alone(level, new Vector3(-28.4f, 0f, 5.6f));
        sim.Devices.Paused = true;
        Walk(sim, bot, (-28.4f, -3f, "vault"), (-28.4f, -6f, "west.post"));
    }

    [Fact]
    public void NothingThatIsOnlyLookedAt_LiesWhereABodyWalks()
    {
        // Scenery listed under a room is solid to a body in that room, whatever its builder meant. So in
        // this level a piece of scenery inside a room it is listed under must be out of a body's way:
        // above head height, standing on something else, or flat against a wall.
        Level level = Build();
        foreach (PropDef prop in level.Def.Props.Where(prop => prop.Scenery))
        {
            Room room = level.Rooms[level.RoomIndex(prop.Room)];
            Vector2 middle = new((prop.Min.X + prop.Max.X) / 2f, (prop.Min.Z + prop.Max.Z) / 2f);
            float floor = room.Def.FloorY;
            // Paint a finger thick on the floor is stepped over (the route test walks across all of it).
            bool inside = room.ContainsPlan(middle) && prop.Max.Y > floor + 0.05f && prop.Min.Y < floor + 1.9f;
            if (!inside)
            {
                continue;
            }

            // On the floor it must hug a wall (its middle within 0.45 m of one) or stand on a solid thing.
            bool onSomething = level.Def.Props.Any(under => !under.Scenery && under.Room == prop.Room
                && under.Min.X <= middle.X && under.Max.X >= middle.X && under.Min.Z <= middle.Y && under.Max.Z >= middle.Y
                && MathF.Abs(under.Max.Y - prop.Min.Y) < 0.06f);

            // Or it is fixed to the face of one: a panel on a machine, a back on a chair.
            onSomething |= level.Def.Props.Any(beside => !beside.Scenery && beside.Room == prop.Room
                && beside.Min.X - 0.12f <= middle.X && beside.Max.X + 0.12f >= middle.X && beside.Min.Z - 0.12f <= middle.Y && beside.Max.Z + 0.12f >= middle.Y);
            float toWall = float.MaxValue;
            foreach (RoomEdge edge in room.Edges)
            {
                toWall = MathF.Min(toWall, BodyCollider.DistanceToSegment(middle, edge.A, edge.A + edge.Direction * edge.Length));
            }

            Assert.True(onSomething || toWall < 0.45f || prop.Min.Y >= floor + 0.3f && toWall < 0.6f,
                $"'{prop.Id}' is scenery in the middle of '{prop.Room}' at {middle}, {toWall:0.00} m from a wall: a body would walk into it.");
        }
    }

    [Fact]
    public void EveryManAnAlarmBrings_LeavesWhereHeWasWaiting_AndTheOnePostMenAreAtTheirPosts()
    {
        Level level = Build();
        GameSim sim = Bays.NewSimAt(level, PlatformRig.Bay, Difficulty.SecretAgent, new Vector3(-28.4f, 0f, 5.6f), 0f);
        sim.Devices.Paused = true;

        // The men with one post stand at it: a captor by his hostage, a man at the table.
        for (int i = 0; i < 60 * 20; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        foreach (GuardState guard in sim.Guards.All.Where(guard => guard.Def is { Wave: 0, Route.Length: 1 }))
        {
            PadDef post = level.FindPad(guard.Def.Route![0])!;
            Assert.True(Vector3.Distance(post.Position, sim.Figures.States[guard.Figure].Position) < 0.6f, $"'{guard.Id}' is not at his one post.");
        }

        // The alarm: both lots come out, and every man of them leaves the place he was held in.
        GuardState[] reserves = [.. sim.Guards.All.Where(guard => guard.Def.Wave > 0)];
        Assert.Equal(6, reserves.Length);
        Vector3[] held = [.. reserves.Select(guard => sim.Figures.States[guard.Figure].Position)];
        sim.Guards.RaiseAlarmAt(new Vector3(21.9f, 0f, 1.1f), level.RoomIndex("hub"), sim.Events);
        float[] furthest = new float[reserves.Length];
        for (int i = 0; i < 60 * 90; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
            for (int r = 0; r < reserves.Length && i % 30 == 0; r++)
            {
                furthest[r] = MathF.Max(furthest[r], Vector3.Distance(held[r], sim.Figures.States[reserves[r].Figure].Position));
            }
        }

        for (int r = 0; r < reserves.Length; r++)
        {
            Assert.False(sim.Figures.States[reserves[r].Figure].Absent, $"'{reserves[r].Id}' never came out.");
            Assert.True(furthest[r] > 6f, $"'{reserves[r].Id}' went only {furthest[r]:0.0} m from where he was held.");
        }
    }
}
