using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The second pass over the rooms: what makes a records office look worked in. Runners and pictures in
// the corridors, benches where people are kept waiting, bins and trolleys, the brass by the front door,
// the rolling ladders in the stacks. None of it is in the way of a door or a round (the level's own
// tests walk every route with it in place), and nothing hangs in the air or across a window.
public static partial class Archive
{
    private static void Dress(Plan plan)
    {
        LevelBuilder b = plan.Builder;
        DressStreet(b);
        DressCorridors(b);
        DressRooms(b);
        DressStacks(b);
    }

    private static void DressStreet(LevelBuilder b)
    {
        // The front: two steps' worth of stone either side of the door, area railings, the plate, a
        // pillar box, and a bench under the lamp across the way.
        Stand(b, Street, 0f, 3.4f, -0.9f, 4f, -0.32f, 0.9f, "wall_stone", 1f);
        Stand(b, Street, 0f, 6f, -0.9f, 6.6f, -0.32f, 0.9f, "wall_stone", 1f);
        Stand(b, Street, 0f, 7f, -0.5f, 16f, -0.42f, 1.1f, "railing", 1.1f);
        Stand(b, Street, 0f, 18f, -0.5f, 29.6f, -0.42f, 1.1f, "railing", 1.1f);
        Stand(b, Street, 0f, -3.6f, -0.5f, 3f, -0.42f, 1.1f, "railing", 1.1f);
        Hang(b, Street, "sign_registry", new Vector3(6.25f, 1.5f, -0.36f), new Vector3(7.45f, 1.8f, -0.32f), 1.2f);
        Stand(b, Street, 0f, 16.7f, -1.1f, 17.3f, -0.5f, 1.4f, "dress_red", 0.8f);
        Stand(b, Street, 0f, 22.6f, -6.9f, 25.4f, -6.4f, 0.45f, "wood_dark", 1f);
        Stand(b, Street, 0f, 30.6f, -6.6f, 31.2f, -6f, 1f, "crate_metal", 1f);
    }

    private static void DressCorridors(LevelBuilder b)
    {
        // Each corridor: a runner down the middle, pictures between the doors, something to sit on.
        (string Room, float Y, string Runner)[] corridors =
        [
            (GroundCorridor, 0f, "rug"), (FirstCorridor, FirstY, "rug"), (SecondCorridor, SecondY, "carpet_red"),
        ];
        foreach ((string room, float y, string runner) in corridors)
        {
            Hang(b, room, runner, new Vector3(3f, y + 0.005f, 12f), new Vector3(27f, y + 0.02f, 13f), runner == "rug" ? 6f : 1f);
            Hang(b, room, "picture", new Vector3(8.2f, y + 1.3f, 11.32f), new Vector3(9.2f, y + 2.1f, 11.36f), 1f);
            Hang(b, room, "painting_landscape", new Vector3(18.4f, y + 1.3f, 11.32f), new Vector3(20.4f, y + 2.3f, 11.36f), 2f);
            Hang(b, room, "picture", new Vector3(21.6f, y + 1.3f, 11.32f), new Vector3(22.6f, y + 2.1f, 11.36f), 1f);
        }

        Stand(b, GroundCorridor, 0f, 4f, 13.3f, 6.4f, 13.66f, 0.45f, "wood_polished", 1f);
        Stand(b, GroundCorridor, 0f, 16.4f, 13.1f, 17.3f, 13.66f, 0.9f, "crate_metal", 0.9f);
        On(b, GroundCorridor, 0.9f, 16.5f, 13.2f, 17.2f, 13.6f, 0.25f, "box_files", 0.7f);
        Hang(b, GroundCorridor, "notice_board", new Vector3(22.4f, 1.1f, 13.64f), new Vector3(24f, 2.1f, 13.68f), 1.6f);
        Hang(b, GroundCorridor, "sign_danger", new Vector3(12.3f, 1.5f, 13.64f), new Vector3(12.8f, 2f, 13.68f), 0.5f);

        Stand(b, FirstCorridor, FirstY, 12.6f, 13.3f, 15f, 13.66f, 0.45f, "wood_polished", 1f);
        Stand(b, FirstCorridor, FirstY, 16.2f, 13.2f, 16.7f, 13.66f, 0.9f, "hedge", 0.6f);
        Hang(b, FirstCorridor, "notice_board", new Vector3(2.4f, FirstY + 1.1f, 13.64f), new Vector3(4f, FirstY + 2.1f, 13.68f), 1.6f);

        Stand(b, SecondCorridor, SecondY, 12.4f, 13.28f, 14.6f, 13.66f, 0.8f, "wood_polished", 1.2f);
        On(b, SecondCorridor, SecondY + 0.8f, 13.3f, 13.38f, 13.6f, 13.6f, 0.4f, "brass", 0.3f);
        Hang(b, SecondCorridor, "painting_portrait", new Vector3(16.6f, SecondY + 1.2f, 13.64f), new Vector3(17.8f, SecondY + 2.6f, 13.68f), 1.4f);

        // Below stairs: pipes along the corridor's ceiling, crates outside the stores, a fire bucket.
        Hang(b, BelowCorridor, "pipes", new Vector3(0.2f, BelowCeiling - 0.5f, 13.6f), new Vector3(29.8f, BelowCeiling - 0.02f, 13.68f), 1.2f);
        b.Crate("b.corridor.crate.1", BelowCorridor, new Vector3(1f, BelowY, 13f), new Vector3(1.7f, BelowY + 0.7f, 13.66f));
        b.Crate("b.corridor.crate.2", BelowCorridor, new Vector3(1.8f, BelowY, 13f), new Vector3(2.5f, BelowY + 0.7f, 13.66f));
        Stand(b, BelowCorridor, BelowY, 16f, 13.3f, 16.35f, 13.66f, 0.4f, "dress_red", 0.4f);
        Hang(b, BelowCorridor, "sign_danger", new Vector3(3.3f, BelowY + 1.5f, 11.32f), new Vector3(3.8f, BelowY + 2f, 11.36f), 0.5f);
    }

    private static void DressRooms(LevelBuilder b)
    {
        // The hall: a stand for umbrellas by the way in, a table of the day's papers, a clock case.
        Stand(b, Hall, 0f, 10.3f, 3.6f, 10.7f, 4f, 0.7f, "brass", 0.5f);
        Stand(b, Hall, 0f, 16.4f, 9.9f, 18.2f, 10.6f, 0.76f, "wood_polished", 1.2f);
        On(b, Hall, 0.76f, 16.7f, 10.05f, 17.3f, 10.45f, 0.04f, "paper", 0.5f);
        Stand(b, Hall, 0f, 19f, 3.2f, 19.5f, 3.8f, 2.1f, "wood_dark", 1.2f);

        // The counter: a bin, a rack of forms on the wall, a clerk's stool.
        Stand(b, Counter, 0f, 6.6f, 7.5f, 6.95f, 7.85f, 0.4f, "metal_panel", 0.5f);
        Stand(b, Counter, 0f, 3.2f, 5f, 3.6f, 5.4f, 0.7f, "wood_dark", 0.5f);
        Hang(b, Counter, "mailboxes", new Vector3(9.6f, 1f, 7.6f), new Vector3(9.66f, 2.2f, 9.8f), 1.4f);

        // The post room: a second table of parcels, string and a scale.
        Stand(b, Post, 0f, 26.3f, 9.5f, 28.2f, 10.5f, 0.9f, "wood_dark", 1.2f);
        On(b, Post, 0.9f, 26.5f, 9.7f, 27.2f, 10.3f, 0.35f, "crate_wood", 0.7f);
        On(b, Post, 0.9f, 27.6f, 9.7f, 28f, 10.1f, 0.3f, "brass", 0.3f);

        // The typing pool: a bin to a row, the supervisor's desk on the east side, a stationery cupboard.
        foreach (float z in new[] { 3.3f, 6.2f, 9.1f })
        {
            Stand(b, Typing, FirstY, 2.7f, z, 3f, z + 0.3f, 0.35f, "metal_panel", 0.4f);
        }

        Stand(b, Typing, FirstY, 0.25f, 6.2f, 0.75f, 7.6f, 1.9f, "joinery", 1.4f);
        Hang(b, Typing, "picture", new Vector3(9.6f, FirstY + 1.3f, 1.4f), new Vector3(9.66f, FirstY + 2.1f, 2.4f), 1f);

        // Marsh's room: a hat stand, a table with a decanter of something for people who have earned it.
        Stand(b, MarshRoom, FirstY, 10.3f, 0.3f, 10.7f, 0.7f, 1.8f, "wood_dark", 1f);
        Stand(b, MarshRoom, FirstY, 11.4f, 9.8f, 12.6f, 10.5f, 0.7f, "wood_polished", 1f);
        On(b, MarshRoom, FirstY + 0.7f, 11.7f, 10f, 11.9f, 10.2f, 0.3f, "glass", 0.3f);

        // Hask's office: a second bookcase and a chart table.
        Stand(b, HaskRoom, FirstY, 28f, 0.25f, 29.6f, 0.65f, 2.3f, "bookshelf", 1.6f);
        Stand(b, HaskRoom, FirstY, 21f, 6.6f, 23f, 7.8f, 0.9f, "wood_dark", 1.2f);
        On(b, HaskRoom, FirstY + 0.9f, 21.2f, 6.8f, 22.8f, 7.6f, 0.03f, "paper", 1.6f);

        // The reading room: a step-stool, a newspaper rack, a catalogue desk by the door.
        Stand(b, Reading, SecondY, 1f, 9.6f, 1.6f, 10.2f, 0.5f, "wood_dark", 0.6f);
        Stand(b, Reading, SecondY, 6.4f, 0.3f, 7.9f, 0.8f, 0.8f, "wood_polished", 1f);
        On(b, Reading, SecondY + 0.8f, 6.6f, 0.4f, 7.7f, 0.7f, 0.1f, "paper", 1f);

        // The card index: a stool, and a table of drawers taken out and not put back.
        Stand(b, Index, SecondY, 12.6f, 9.4f, 13.1f, 9.9f, 0.5f, "wood_dark", 0.6f);
        Stand(b, Index, SecondY, 17.6f, 9.6f, 19.4f, 10.4f, 0.76f, "wood_dark", 1.2f);
        On(b, Index, SecondY + 0.76f, 17.8f, 9.8f, 18.3f, 10.2f, 0.12f, "card_index", 0.5f);
        On(b, Index, SecondY + 0.76f, 18.6f, 9.8f, 19.1f, 10.2f, 0.12f, "card_index", 0.5f);

        // The Chief's office: a cabinet of bottles, a globe, a table by the window.
        Stand(b, Chief, SecondY, 28.6f, 8.6f, 29.6f, 10.6f, 1.1f, "wood_polished", 1.2f);
        On(b, Chief, SecondY + 1.1f, 28.9f, 9f, 29.1f, 9.2f, 0.3f, "glass", 0.3f);
        Stand(b, Chief, SecondY, 22.2f, 9.4f, 22.9f, 10.1f, 1.1f, "brass", 0.6f);

        // The stair landings: a notice at each, a fire bucket at the foot.
        Stand(b, "g.stairfoot", 0f, 0.25f, 15.3f, 0.6f, 15.65f, 0.4f, "dress_red", 0.4f);
        Hang(b, "f1.landing", "notice_board", new Vector3(9.64f, FirstY + 1.1f, 15f), new Vector3(9.68f, FirstY + 2.1f, 16.6f), 1.6f);
        Hang(b, "f2.landing", "sign_exit", new Vector3(0.02f, SecondY + 1.9f, 15.6f), new Vector3(0.06f, SecondY + 2.3f, 16.4f), 0.8f);

        // The dead files' corridor end and the boiler room: sacks of waste paper, a barrow.
        Stand(b, DeadFiles, BelowY, 10.3f, 9.2f, 11f, 10.6f, 0.7f, "blanket", 0.8f);
        Stand(b, DeadFiles, BelowY, 18.9f, 9.4f, 19.5f, 10.4f, 0.6f, "blanket", 0.8f);
        Stand(b, Boiler, BelowY, 4.6f, 2f, 5.8f, 2.8f, 0.7f, "crate_metal", 0.9f);

        // The lobby: the watch's table and the book he signs.
        Stand(b, Lobby, BelowY, 16f, 19.6f, 17.1f, 20.2f, 0.76f, "wood_dark", 1f);
        On(b, Lobby, BelowY + 0.76f, 16.2f, 19.75f, 16.7f, 20.1f, 0.04f, "paper", 0.5f);
        Hang(b, Lobby, "sign_danger", new Vector3(19.6f, BelowY + 1.5f, 20.24f), new Vector3(20.1f, BelowY + 2f, 20.28f), 0.5f);
    }

    private static void DressStacks(LevelBuilder b)
    {
        // Rolling ladders against the ends of some bays: iron frames a little taller than the shelves.
        void RollingLadder(string room, float y, float x, float z, bool alongX)
        {
            Vector3 size = alongX ? new Vector3(0.7f, 2.5f, 0.12f) : new Vector3(0.12f, 2.5f, 0.7f);
            b.Prop(FormattableString.Invariant($"{room}.rolling.{x:0.#}.{z:0.#}"), room, new Vector3(x, y, z), new Vector3(x, y, z) + size, "ladder", 0.7f);
        }

        RollingLadder(TopWest, TopTierY, 3.02f, 4.2f, alongX: false);
        RollingLadder(TopWest, TopTierY, 3.02f, 11.7f, alongX: false);
        RollingLadder(TopEast, TopTierY, 26.86f, 6.7f, alongX: false);
        RollingLadder(TopEast, TopTierY, 26.86f, 14.2f, alongX: false);
        RollingLadder(MiddleWest, MiddleTierY, 6.62f, 7.7f, alongX: false);
        RollingLadder(MiddleEast, MiddleTierY, 23.26f, 12.7f, alongX: false);
        RollingLadder(TopNorth, TopTierY, 11.6f, -1.38f, alongX: true);
        RollingLadder(TopNorth, TopTierY, 20.6f, -1.38f, alongX: true);
        RollingLadder(MiddleNorth, MiddleTierY, 14.6f, 2.02f, alongX: true);

        // A reading desk and lamp on each upper tier, and trolleys of what was being shelved.
        Stand(b, TopWest, TopTierY, 0.3f, 15.2f, 1.9f, 15.9f, 0.76f, "wood_dark", 1.2f);
        b.BareLamp("stacks.desk.lamp.w", TopWest, new Vector3(1.1f, TopTierY + 1.25f, 15.5f), GreenLamp, 4f);
        On(b, TopWest, TopTierY + 0.76f, 1f, 15.4f, 1.2f, 15.6f, 0.42f, "brass", 0.3f);
        Stand(b, MiddleEast, MiddleTierY, 23.6f, 16.9f, 25.2f, 17.6f, 0.76f, "wood_dark", 1.2f);
        b.BareLamp("stacks.desk.lamp.e", MiddleEast, new Vector3(24.4f, MiddleTierY + 1.25f, 17.2f), GreenLamp, 4f);
        On(b, MiddleEast, MiddleTierY + 0.76f, 24.3f, 17.1f, 24.5f, 17.3f, 0.42f, "brass", 0.3f);
        Stand(b, TopNorth, TopTierY, 1.2f, -3.2f, 2f, -2.2f, 0.9f, "crate_metal", 0.9f);
        On(b, TopNorth, TopTierY + 0.9f, 1.3f, -3.1f, 1.9f, -2.4f, 0.3f, "box_files", 0.7f);
        Stand(b, TopNorth, TopTierY, 27.6f, -3.2f, 28.4f, -2.2f, 0.9f, "crate_metal", 0.9f);
        Stand(b, MiddleNorth, MiddleTierY, 5f, 0.3f, 5.8f, 1.3f, 0.9f, "crate_metal", 0.9f);
        On(b, MiddleNorth, MiddleTierY + 0.9f, 5.1f, 0.4f, 5.7f, 1.1f, 0.3f, "books", 0.7f);

        // On the floor: a hand barrow of boxes by the stair, and a notice on the cage's pier.
        Stand(b, FloorSouth, StacksY, 12.2f, 16.4f, 13.2f, 17.4f, 0.5f, "crate_metal", 0.9f);
        On(b, FloorSouth, StacksY + 0.5f, 12.3f, 16.5f, 13.1f, 17.3f, 0.5f, "box_files", 0.8f);
        Hang(b, FloorNorth, "sign_danger", new Vector3(13.2f, StacksY + 1.4f, 6.14f), new Vector3(13.8f, StacksY + 2f, 6.18f), 0.6f);
    }
}
