using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What makes the rooms lived in and worked in (Gavin, 1 Jan 2027: "some of the rooms feel ever so slightly plain"). What decides how a room
// is crossed is in Carrier.Bow.cs, Carrier.Quarters.cs and Carrier.Command.cs; this is the rest of what is in it.
public static partial class Carrier
{
    private const string More = "more.";

    /// <summary>Two beds in a steel frame: a post to each corner, a rail to keep whoever is on top from rolling out, rungs at the foot, a pillow on each, and a kit box under the lower.</summary>
    private static void Bunk(RoomFitter room, float x, float z)
    {
        const float post = 0.03f, high = 1.95f;
        foreach (float end in (float[])[-1f, 1f])
        {
            foreach (float side in (float[])[-1f, 1f])
            {
                float px = x + side * (BunkHalf + post), pz = z + end * (BunkLong + post);
                room.Show(px - post, pz - post, px + post, pz + post, 0f, high, "gun_steel", 0.6f);
            }

            foreach (float up in (float[])[0.9f, 1.2f, high - 0.06f])
            {
                room.Show(x - BunkHalf, z + end * (BunkLong + post) - 0.02f, x + BunkHalf, z + end * (BunkLong + post) + 0.02f, up, up + 0.05f, "gun_steel", 0.6f);
            }
        }

        foreach (float side in (float[])[-1f, 1f])
        {
            room.Show(x + side * (BunkHalf + post) - 0.015f, z - 0.55f, x + side * (BunkHalf + post) + 0.015f, z + BunkLong, 1.62f, 1.66f, "gun_steel", 0.6f);
        }

        foreach (float mattress in (float[])[BunkLow, BunkHigh])
        {
            room.Show(x - 0.32f, z - BunkLong + 0.05f, x + 0.32f, z - BunkLong + 0.38f, mattress, mattress + 0.1f, "cloth_white", 0.6f);
        }

        // The sheet turned down over the blanket on top.
        room.Show(x - BunkHalf - 0.01f, z - 0.55f, x + BunkHalf + 0.01f, z - 0.3f, BunkHigh, BunkHigh + 0.02f, "cloth_white", 0.6f);
    }

    /// <summary>Sheets pegged to a line that runs from wall to wall and is held up from overhead: three of them, no two hanging quite alike, and nobody seen through them.</summary>
    private static void Washing(RoomFitter room, float z, float x0, float x1, string cloth)
    {
        const float line = 2.06f, thick = 0.05f;
        float wide = (x1 - x0) / 3f;
        room.Show(-16f, z - 0.012f, -4f, z + 0.012f, line, line + 0.025f, "gun_steel", 0.5f);
        for (int i = 0; i < 3; i++)
        {
            // They overlap by a little, one before and one behind, so that there is no gap to be seen through.
            float from = x0 + i * wide, off = i % 2 == 0 ? 0f : thick, hem = 0.3f + 0.09f * (i * 2 % 3);
            room.Solid(from - 0.04f, z - thick + off, from + wide + 0.04f, z + off, line, i == 1 && cloth != "cloth_white" ? "cloth_white" : cloth, 2f, hem);
            room.Show(from - 0.03f, z - thick + off - 0.006f, from + wide + 0.03f, z + off + 0.006f, hem, hem + 0.05f, "cloth_grey", 0.4f);
            foreach (float peg in (float[])[0.12f, wide - 0.12f])
            {
                room.Show(from + peg - 0.02f, z - 0.07f, from + peg + 0.02f, z + 0.07f, line - 0.06f, line + 0.07f, "maple_pale", 0.3f);
            }
        }

        foreach (float hook in (float[])[x0, (x0 + x1) / 2f, x1])
        {
            room.Show(hook - 0.015f, z - 0.015f, hook + 0.015f, z + 0.015f, line, LowTop - LowY, "gun_steel", 0.5f);
        }
    }

    /// <summary>A canvas bin on wheels, heaped.</summary>
    private static void LaundryBin(RoomFitter room, float x, float z, string heap) =>
        room.Solid(x - 0.5f, z - 0.35f, x + 0.5f, z + 0.35f, 0.82f, "cloth_khaki", 1f, 0.12f).Show(x - 0.42f, z - 0.28f, x + 0.42f, z + 0.28f, 0.82f, 0.98f, heap, 0.7f).Show(x - 0.28f, z - 0.2f, x + 0.3f, z + 0.16f, 0.98f, 1.1f, heap, 0.7f)
            .Show(x - 0.45f, z - 0.3f, x - 0.33f, z + 0.3f, 0f, 0.12f, "gun_black", 0.4f).Show(x + 0.33f, z - 0.3f, x + 0.45f, z + 0.3f, 0f, 0.12f, "gun_black", 0.4f);

    /// <summary>A wheel on a valve: a stem out of a wall or a casing, and the wheel on the end of it, turned towards X.</summary>
    private static void Valve(RoomFitter room, float x, float up, float z, float towards) =>
        room.Show(MathF.Min(x, x + towards * 0.2f), z - 0.04f, MathF.Max(x, x + towards * 0.2f), z + 0.04f, up - 0.04f, up + 0.04f, "gun_steel", 0.4f).Show(MathF.Min(x + towards * 0.2f, x + towards * 0.25f), z - 0.24f, MathF.Max(x + towards * 0.2f, x + towards * 0.25f), z + 0.24f, up - 0.24f, up + 0.24f, "wheel_hub", 0.48f);

    /// <summary>Plates in a pile, one put down a little off the rest: round, as near as boxes go (three, crossed), with the edge of every plate to be seen and the top one's face.</summary>
    /// <param name="room">The room.</param>
    /// <param name="x">The pile's middle.</param>
    /// <param name="z">The pile's middle.</param>
    /// <param name="up">How high over the floor it stands.</param>
    /// <param name="plates">How many there are; an even number.</param>
    private static void PlatePile(RoomFitter room, float x, float z, float up, int plates)
    {
        const float half = 0.13f, thick = 0.02f, askew = 0.012f;
        float middle = up + plates / 2 * thick, top = up + plates * thick;
        foreach ((float from, float to, float off) in ((float, float, float)[])[(up, middle, 0f), (middle, top, askew)])
        {
            foreach ((float wide, float deep) in ((float, float)[])[(half, half * 0.42f), (half * 0.74f, half * 0.74f), (half * 0.42f, half)])
            {
                room.Show(x + off - wide, z + off - deep, x + off + wide, z + off + deep, from, to, "plate_edges", thick * 8f);
            }
        }

        room.Show(x + askew - half, z + askew - half, x + askew + half, z + askew + half, top, top + 0.006f, "plain_plate", half * 2f);
    }

    private static void DressChainRoom(LevelBuilder b)
    {
        RoomFitter room = new(b, ChainRoom, More);

        // Her frames, along the wall that is her bow, and what a deck party leaves about.
        foreach (float x in (float[])[-8.6f, -7f, -2.4f, 2.4f, 7f, 8.6f])
        {
            room.Show(x - 0.1f, -246.7f, x + 0.1f, -246.36f, 0f, 3.2f, "hull_rust", 1f);
        }

        room.Show(-9f, -246.4f, 9f, -246.2f, 2.5f, 2.8f, "pipes", 1f).Show(-9f, -238.9f, 9f, -238.6f, 2.85f, 3.05f, "gun_steel", 1f);
        room.Solid(-8.9f, -234.8f, -5.4f, -234.1f, 0.95f, "maple_pale", 1.2f).Show(-8.6f, -234.7f, -7.6f, -234.3f, 0.95f, 1.05f, "bench_clutter", 0.8f).Hang(South, -7.2f, 2.2f, 1.2f, 2.1f, "toolboard", 2.2f);
        room.Solid(8.1f, -245.9f, 8.9f, -244.9f, 0.5f, "rope_rail", 0.5f).Solid(8.2f, -244.6f, 8.9f, -243.8f, 0.9f, "drum", 0.9f).Solid(8.2f, -243.7f, 8.9f, -243f, 0.35f, "rope_rail", 0.4f);
        room.Hang(East, -240.4f, 2.4f, 1f, 2f, "vest_orange", 0.8f, 0.14f).Hang(East, -240.4f, 2.6f, 2f, 2.06f, "gun_steel", 1f, 0.16f).Hang(East, -236.9f, 0.7f, 1.2f, 1.9f, "sign_danger", 0.7f).Hang(West, -238.6f, 1.4f, 0.9f, 1.9f, "relay_front", 1.4f, 0.14f);
        Valve(room, -9f, 1.2f, -245f, 1f);
        Valve(room, -9f, 1.9f, -245.4f, 1f);
        room.Show(-1.4f, -241.6f, 0.9f, -239.8f, 0f, 0.012f, "puddle", 2.3f).Show(2f, -237.2f, 3.3f, -236.2f, 0f, 0.012f, "puddle", 1.3f);

        // A hazard line round each windlass.
        foreach (float x in (float[])[-4.4f, 4.4f])
        {
            room.Show(x - 1.9f, -243.8f, x - 1.75f, -240f, 0f, 0.014f, "hazard_stripes", 0.6f).Show(x + 1.75f, -243.8f, x + 1.9f, -240f, 0f, 0.014f, "hazard_stripes", 0.6f).Show(x - 1.9f, -240.1f, x + 1.9f, -239.95f, 0f, 0.014f, "hazard_stripes", 0.6f);
        }
    }

    /// <summary>The hall: boilers with fire in them along one wall, switchboards on the end ones, ducts as wide as a man is tall overhead, and on each turbine its dials, wheels and lamps.</summary>
    private static void DressEngines(LevelBuilder b)
    {
        RoomFitter hall = new(b, Engines, More);
        foreach (float x in (float[])[-6.2f, 3f])
        {
            foreach ((float face, float away) in ((float, float)[])[(x, -1f), (x + 4f, 1f)])
            {
                float near = MathF.Min(face, face + away * 0.1f), far = MathF.Max(face, face + away * 0.1f);
                hall.Show(near, -219.8f, far, -217.4f, 1f, 2f, "pump_gauges", 1.2f).Show(near, -224.2f, far, -222.4f, 0.5f, 1.7f, "vent_grille", 1f).Show(near, -215.6f, far, -213.6f, 0.5f, 1.7f, "vent_grille", 1f);
                Valve(hall, face, 1.5f, -221.9f, away);
                Valve(hall, face, 1.5f, -216f, away);
                for (int i = 0; i < 4; i++)
                {
                    hall.Show(near, -219.6f + i * 0.5f, far + 0.01f, -219.46f + i * 0.5f, 2.14f, 2.28f, i == 2 ? "lamp_red_glow" : "lamp_green_glow", 0.2f);
                }

                // Where nobody is to stand.
                float line = face + away * 0.7f;
                hall.Show(line - 0.08f, -225.3f, line + 0.08f, -211.9f, 0f, 0.014f, "hazard_stripes", 0.7f);
            }

            // Steam, up out of each casing and away through the roof, and a collar where each pipe joins it.
            foreach (float z in (float[])[-222.4f, -215f])
            {
                hall.Show(x + 1.2f, z - 0.4f, x + 2f, z + 0.4f, 3.6f, 8.2f, "pipes", 1f).Show(x + 1.05f, z - 0.55f, x + 2.15f, z + 0.55f, 3.6f, 3.85f, "gun_steel", 0.8f).Show(x + 1.05f, z - 0.55f, x + 2.15f, z + 0.55f, 6.4f, 6.6f, "gun_steel", 0.8f);
            }

            hall.Show(x + 2.6f, -223.4f, x + 3.3f, -213.8f, 3.6f, 3.95f, "metal_panel", 1f);
        }

        // Two ducts from side to side, hung from the deck overhead.
        foreach (float z in (float[])[-225.6f, -211.2f])
        {
            hall.Show(-10f, z - 0.7f, 13.5f, z + 0.7f, 6.7f, 7.7f, "vent_grille", 1.4f);
            foreach (float x in (float[])[-7.5f, -1f, 5f, 11f])
            {
                hall.Show(x - 0.05f, z - 0.78f, x + 0.05f, z + 0.78f, 6.62f, 8.2f, "gun_steel", 0.8f);
            }
        }

        // Boilers, with a door in each and what is behind it showing.
        foreach (float z in (float[])[-225.4f, -222.3f])
        {
            // Well back, and the fire low: the way from the ladder goes by them, and it was narrowed and lit.
            hall.Solid(12.75f, z - 1.1f, 13.5f, z + 1.1f, 3.6f, "boiler_grey", 1.8f).Show(12.6f, z - 1.16f, 13.5f, z - 1f, 0f, 3.7f, "gun_steel", 1f).Show(12.6f, z + 1f, 13.5f, z + 1.16f, 0f, 3.7f, "gun_steel", 1f);
            hall.Show(12.67f, z - 0.42f, 12.75f, z + 0.42f, 0.7f, 1.35f, "gun_black", 0.8f).Show(12.64f, z - 0.3f, 12.68f, z + 0.3f, 0.82f, 1.12f, "flame_glow", 0.6f).Show(12.63f, z - 0.35f, 12.75f, z + 0.35f, 1.75f, 2.3f, "pump_gauges", 0.7f);
            hall.Show(12.85f, z - 0.3f, 13.45f, z + 0.3f, 3.6f, 8.2f, "pipes", 1f).Glow(12.3f, 0.8f, z, new Vector3(1f, 0.42f, 0.12f) * 0.4f, 1.8f);
        }

        hall.Hang(North, 1f, 4.4f, 0.4f, 2.6f, "relay_front", 2.2f, 0.3f).Hang(North, 6.2f, 2.4f, 1.1f, 2.3f, "pump_gauges", 1.2f, 0.12f).Hang(North, -6.8f, 1.2f, 1.1f, 2f, "notice_board", 1.2f)
            .Hang(South, -6.4f, 3.6f, 0.4f, 2.6f, "relay_front", 2.2f, 0.3f).Hang(South, 1f, 2.4f, 1.1f, 2.1f, "blueprint", 1.2f).Hang(South, 4.6f, 0.9f, 2.4f, 3.3f, "wall_clock", 0.9f).Hang(South, 7.6f, 3f, 0.8f, 2.4f, "pipes", 0.8f, 0.3f)
            .Hang(West, -217.2f, 2.2f, 1.1f, 2.1f, "toolboard", 2.2f).Solid(-10f, -218.3f, -9.2f, -216f, 0.95f, "maple_pale", 1.2f).Show(-9.9f, -218.1f, -9.3f, -216.8f, 0.95f, 1.06f, "bench_clutter", 0.8f).Hang(East, -210.2f, 1.2f, 1.1f, 1.9f, "fire_point", 1.2f)
            .Solid(-9.9f, -210.3f, -8.9f, -209.2f, 0.9f, "drum", 0.9f).Solid(-8.8f, -210f, -8f, -209.2f, 0.9f, "drum", 0.9f).Show(-8.4f, -222.8f, -7.2f, -221.6f, 0f, 0.012f, "puddle", 1.2f).Show(8f, -215.4f, 9.8f, -213.8f, 0f, 0.012f, "puddle", 1.8f);

        // The ways over it: pipes at hand height, what fights a fire, and a wheel or two.
        RoomFitter fore = new(b, EnginesFore, More), aft = new(b, EnginesAft, More), walk = new(b, Catwalk, More);
        // Between the door from the chain room and the catwalk, as high as a man: to look out from behind, wherever the watchman on it is.
        fore.Solid(-4.6f, -233.7f, -4.2f, -229.2f, 2.1f, "relay_front", 2.1f);
        fore.Hang(North, -7f, 5f, 2.3f, 2.9f, "pipes", 0.9f, 0.3f).Hang(North, -5f, 0.7f, 1.2f, 1.9f, "ship_sign_ears", 0.7f).Hang(West, -229f, 1f, 1.1f, 2f, "junction_box", 1f, 0.16f).Solid(2.9f, -233.6f, 3.9f, -232.9f, 0.9f, "drum", 0.9f);
        aft.Hang(South, -1.8f, 1.1f, 1.1f, 1.9f, "deck_plan", 1.1f).Hang(South, 1.9f, 1.8f, 0.9f, 1.9f, "relay_front", 1.8f, 0.14f).Hang(West, -206.2f, 2.4f, 2.2f, 2.8f, "pipes", 0.9f, 0.3f).Hang(West, -206.2f, 0.9f, 1.1f, 1.8f, "fire_point", 0.9f).Hang(South, -5.9f, 0.7f, 1.2f, 1.9f, "ship_sign_head", 0.7f);
        walk.Hang(West, -223.6f, 7f, 2.3f, 2.9f, "pipes", 0.9f, 0.3f).Hang(West, -213.4f, 7f, 2.3f, 2.9f, "pipes", 0.9f, 0.3f).Hang(West, -215.4f, 1f, 1.1f, 1.8f, "pump_gauges", 1f, 0.1f);
        Valve(walk, -12f, 1.2f, -224.8f, 1f);
        Valve(walk, -12f, 1.2f, -212f, 1f);

        RoomFitter stores = new(b, Stores, More);
        stores.Solid(13.9f, -226f, 14.9f, -224.9f, 1f, "crate_wood", 1f).Solid(13.8f, -224.9f, 14.4f, -224.2f, 0.7f, "cargo_case", 0.7f).Solid(15f, -225.9f, 15.9f, -225.2f, 0.6f, "crate_metal", 0.8f).Show(14f, -225.8f, 14.7f, -225.1f, 1f, 1.6f, "crate_stencil", 0.7f)
            .Hang(North, 16.2f, 1.4f, 1.1f, 2f, "duty_board", 1.4f).Hang(South, 15.6f, 2.2f, 0.9f, 2.3f, "shelf_stores", 2f, 0.3f).Solid(18.1f, -221.2f, 18.95f, -219.8f, 1.3f, "filing_cabinet", 1.2f).Show(13.8f, -226f, 19f, -225.8f, 2.5f, 2.75f, "pipes", 0.8f).Show(15.3f, -223.85f, 16.1f, -223.3f, 2.1f, 2.5f, "cargo_case", 0.8f).Show(16.5f, -221.3f, 17.4f, -220.8f, 2.1f, 2.55f, "crate_wood", 0.9f);
    }

    /// <summary>The three passages: between each frame and the next, something a ship has on her walls.</summary>
    private static void DressPassages(LevelBuilder b)
    {
        RoomFitter alley = new(b, Alley, More), cross = new(b, Cross, More);
        alley.Hang(West, -200.6f, 0.9f, 1f, 1.9f, "junction_box", 0.9f, 0.12f).Hang(East, -200.4f, 0.8f, 1.1f, 1.7f, "duty_board", 0.8f).Hang(West, -193.6f, 1.1f, 1f, 1.9f, "deck_plan", 1f).Hang(East, -184.4f, 0.8f, 1f, 1.9f, "fire_point", 0.9f).Hang(West, -172.6f, 0.9f, 1f, 1.9f, "junction_box", 0.9f, 0.12f)
            .Hang(East, -171f, 0.8f, 1.1f, 1.9f, "aircraft_chart", 0.8f).Hang(West, -166.6f, 0.9f, 1.1f, 1.8f, "lifebelt", 0.8f, 0.1f).Hang(East, -179f, 0.7f, 1.15f, 1.85f, "ship_sign_mess", 0.7f).Show(1.24f, -203f, 1.5f, -160f, 2.28f, 2.44f, "gun_steel", 0.8f).Show(-1.1f, -203f, -0.95f, -160f, 2.48f, 2.58f, "gun_steel", 0.8f);
        cross.Hang(South, -5f, 1.4f, 1f, 1.9f, "notice_board", 1.1f).Hang(North, -3.4f, 0.9f, 1f, 1.9f, "junction_box", 0.9f, 0.12f).Hang(South, 4.2f, 0.8f, 1.1f, 1.8f, "fire_point", 0.8f).Hang(South, 7f, 1f, 1.1f, 1.9f, "lifebelt", 0.8f, 0.1f).Hang(West, -158.3f, 0.8f, 1.1f, 1.9f, "poster_ship", 0.8f)
            .Show(-14f, -157.25f, 10f, -157f, 2.2f, 2.46f, "pipes", 0.9f);
    }

    private static void DressBerths(LevelBuilder b)
    {
        RoomFitter room = new(b, Berths, More);

        // The card table, its stools and the one lamp that is on.
        room.Solid(CardsX - 0.5f, CardsZ - 0.5f, CardsX + 0.5f, CardsZ + 0.5f, 0.76f, "maple_pale", 1f).Show(CardsX - 0.22f, CardsZ - 0.18f, CardsX + 0.16f, CardsZ + 0.16f, 0.76f, 0.775f, "card_index", 0.3f).Show(CardsX + 0.24f, CardsZ + 0.16f, CardsX + 0.36f, CardsZ + 0.28f, 0.76f, 0.87f, "cloth_white", 0.3f)
            .Show(CardsX - 0.4f, CardsZ - 0.4f, CardsX - 0.28f, CardsZ - 0.28f, 0.76f, 0.87f, "cloth_blue", 0.3f).Show(CardsX - 0.1f, CardsZ + 0.3f, CardsX + 0.02f, CardsZ + 0.42f, 0.76f, 1.02f, "lamp_glow", 0.3f).Glow(CardsX, 1.5f, CardsZ, WarmLamp * 1.2f, 4.2f)
            .Show(-16f, -199.3f, -15.88f, -199f, 1.9f, 2f, "lamp_glow", 0.3f).Glow(-15.3f, 1.9f, -199.2f, WarmLamp * 0.6f, 3f).Show(-4.12f, -197.3f, -4f, -197f, 1.9f, 2f, "lamp_glow", 0.3f).Glow(-4.7f, 1.9f, -197.2f, WarmLamp * 0.6f, 3f);
        foreach (float side in (float[])[-0.95f, 0.95f])
        {
            room.Solid(CardsX + side - 0.2f, CardsZ - 0.2f, CardsX + side + 0.2f, CardsZ + 0.2f, 0.45f, "cloth_slate", 0.5f);
        }

        // What each of them keeps: a box at the foot of every other bunk, clothes over its end, boots under it, pictures by it.
        string[] clothes = ["cloth_blue", "cloth_white", "cloth_sky", "cloth_ink"];
        for (int i = 0; i < Bunks.Length; i++)
        {
            (float x, float z) = Bunks[i];
            room.Show(x - 0.38f, z - 0.75f, x + 0.38f, z - 0.15f, 0f, 0.3f, "cabin_locker", 0.8f).Show(x - 0.2f, z + 0.5f, x + 0.2f, z + 0.82f, 0f, 0.26f, "ship_boot", 0.4f);
            room.Show(x - 0.28f, z + BunkLong + 0.02f, x + 0.18f, z + BunkLong + 0.09f, 1.05f, 1.97f, clothes[i % clothes.Length], 0.9f);
            if (i % 3 == 0)
            {
                room.Solid(x - 0.42f, z + BunkLong + 0.14f, x + 0.42f, z + BunkLong + 0.58f, 0.42f, "crate_metal", 0.8f);
            }
        }

        string[] pictures = ["poster_seaside", "painting_landscape", "aircraft_chart", "picture", "poster_ship"];
        for (int i = 0; i < 5; i++)
        {
            room.Hang(i % 2 == 0 ? West : East, -199.4f + i * 2.7f, 0.5f, 1.55f, 2.1f, pictures[i], 0.55f, 0.02f);
        }

        room.Show(-16f, -203f, -15.7f, -184f, 2.7f, 2.95f, "pipes", 0.9f).Show(-12.9f, -203f, -12.5f, -184f, 2.85f, 3.1f, "vent_grille", 0.8f).Solid(-5.4f, -202.9f, -4.1f, -202.2f, 2f, "lockers", 2f).Hang(North, -10.6f, 1.2f, 1.1f, 1.9f, "duty_board", 1.2f).Hang(South, -10.6f, 0.7f, 1.1f, 1.8f, "ship_sign_quiet", 0.7f)
            .Show(-13.3f, -200.8f, -12.1f, -187f, 0f, 0.014f, "cloth_slate", 1.2f);
    }

    private static void DressWashroom(LevelBuilder b)
    {
        RoomFitter room = new(b, Washroom, More);
        for (int i = 0; i < 4; i++)
        {
            // Taps, a soap dish, a lamp over each glass, a towel between; and a head over each shower.
            float z = -181.8f + i * 1.8f;
            room.Show(-15.95f, z - 0.05f, -15.75f, z + 0.05f, 0.85f, 1.02f, "brass", 0.3f).Show(-15.85f, z - 0.2f, -15.5f, z + 0.2f, 0.84f, 0.862f, "gun_steel", 0.4f).Show(-16f, z - 0.22f, -15.9f, z + 0.22f, 1.88f, 1.96f, "lamp_white_glow", 0.4f)
                .Show(-16f, z + 0.66f, -15.92f, z + 1.02f, 0.95f, 1.6f, i % 2 == 0 ? "cloth_sky" : "cloth_white", 0.7f).Show(-4.5f, z - 0.06f, -4f, z + 0.06f, 2.05f, 2.12f, "gun_steel", 0.3f).Show(-4.62f, z - 0.12f, -4.4f, z + 0.12f, 1.98f, 2.06f, "gun_steel", 0.3f);
        }

        room.Glow(-15.2f, 1.9f, -179f, WhiteLamp * 0.35f, 2.6f).Show(-16f, -183f, -15.84f, -175f, 0.45f, 0.58f, "pipes", 0.5f).Show(-4.24f, -183f, -4f, -175f, 2.3f, 2.48f, "pipes", 0.6f)
            .Solid(-10.5f, -180.2f, -10.1f, -176.9f, 0.45f, "maple_pale", 1f).Show(-10.45f, -179.6f, -10.15f, -179.1f, 0.45f, 0.58f, "cloth_white", 0.4f).Show(-10.4f, -178f, -10.15f, -177.6f, 0f, 0.26f, "ship_boot", 0.4f)
            .Solid(-9.6f, -174.7f, -8.9f, -174.05f, 0.8f, "drum", 0.8f).Show(-8f, -179.4f, -6.8f, -178f, 0f, 0.012f, "puddle", 1.3f).Show(-14.6f, -180.9f, -13.4f, -179.9f, 0f, 0.012f, "puddle", 1.2f).Hang(South, -13.4f, 0.7f, 1.2f, 1.9f, "ship_sign_water", 0.7f).Show(-16f, -183.7f, -4f, -183.45f, 2.7f, 2.95f, "pipes", 0.9f);
    }

    private static void DressLaundry(LevelBuilder b)
    {
        RoomFitter room = new(b, Laundry, More);
        for (int i = 0; i < 4; i++)
        {
            float z = -171.6f + i * 1.3f;
            room.Show(-15.14f, z - 0.45f, -15.08f, z + 0.45f, 1f, 1.16f, "pump_gauges", 0.9f).Show(-16f, z - 0.1f, -15.7f, z + 0.1f, 1.2f, 2.7f, "pipes", 0.5f);
        }

        // Boxes of powder on top of the machines, the big pipe they all run into, bins, a press, and shelves of what is done.
        room.Show(-15.6f, -171.8f, -15.3f, -171.4f, 1.2f, 1.5f, "cargo_case", 0.4f).Show(-15.6f, -169.2f, -15.25f, -168.8f, 1.2f, 1.45f, "cloth_white", 0.5f).Hang(West, -169.6f, 6.6f, 2.5f, 2.9f, "pipes", 1f, 0.4f).Show(-14.9f, -171f, -13.9f, -169.9f, 0f, 0.012f, "puddle", 1.1f);
        LaundryBin(room, -9.4f, -172.6f, "cloth_white");
        LaundryBin(room, -15.2f, -165.4f, "cloth_blue");
        LaundryBin(room, -4.9f, -169.2f, "cloth_sky");
        room.Solid(-15.9f, -164.2f, -15.2f, -161.4f, 2.1f, "metal_panel", 1f).Show(-15.22f, -164.1f, -15.16f, -161.5f, 0.3f, 1f, "cloth_white", 0.7f).Show(-15.22f, -164.1f, -15.16f, -161.5f, 1.15f, 1.9f, "cloth_sky", 0.8f)
            .Solid(-10.2f, -161f, -8.4f, -160.2f, 0.9f, "metal_panel", 1f).Show(-10.1f, -160.95f, -8.5f, -160.25f, 0.9f, 0.98f, "cloth_white", 1f).Show(-10.1f, -160.4f, -8.5f, -160.2f, 0.98f, 1.5f, "gun_steel", 0.8f)
            .Hang(East, -166f, 0.9f, 1.1f, 2f, "duty_board", 0.9f).Hang(North, -10f, 0.8f, 1.1f, 1.9f, "ship_sign_pockets", 0.8f).Hang(East, -171.6f, 2.4f, 0.9f, 2.1f, "cloth_ink", 1f, 0.12f).Hang(East, -171.6f, 2.6f, 2.1f, 2.16f, "gun_steel", 1f, 0.16f).Show(-10.6f, -173.7f, -10.1f, -160f, 2.9f, 3.2f, "vent_grille", 1f);
    }

    private static void DressMess(LevelBuilder b)
    {
        RoomFitter mess = new(b, Mess, More), galley = new(b, Galley, More);
        foreach (float z in (float[])[-193.2f, -188f, -182.9f])
        {
            // Legs and a rim, and on every table a jug, a sauce bottle, and somebody's tray.
            mess.Show(6.95f, z - 0.5f, 14.05f, z + 0.5f, 0.74f, 0.79f, "maple_pale", 1f).Show(8f, z - 0.08f, 8.16f, z + 0.08f, 0.79f, 1.02f, "gun_steel", 0.3f).Show(8.3f, z - 0.04f, 8.38f, z + 0.04f, 0.79f, 0.98f, "cloth_red", 0.2f).Show(12.4f, z - 0.08f, 12.56f, z + 0.08f, 0.79f, 1.02f, "gun_steel", 0.3f)
                .Show(12.9f, z + 0.1f, 13.35f, z + 0.42f, 0.79f, 0.81f, "gun_steel", 0.6f);
            foreach ((float x, float off) in ((float, float)[])[(7.5f, -0.24f), (9f, -0.22f), (9.7f, 0.25f), (10.8f, 0.22f), (11.6f, -0.24f), (12f, 0.24f), (13.12f, 0.26f)])
            {
                // A plate, and a fork and a knife to either side of it.
                mess.Show(x - 0.13f, z + off - 0.13f, x + 0.13f, z + off + 0.13f, 0.81f, 0.822f, "plain_plate", 0.26f).Show(x - 0.18f, z + off - 0.09f, x - 0.16f, z + off + 0.09f, 0.79f, 0.8f, "gun_steel", 0.3f).Show(x + 0.16f, z + off - 0.09f, x + 0.18f, z + off + 0.09f, 0.79f, 0.8f, "gun_steel", 0.3f);
            }
        }

        // Two of her frames come down through the room, each enough to stand behind.
        foreach (float z in (float[])[-191f, -185.2f])
        {
            mess.Solid(5f, z - 0.24f, 5.48f, z + 0.24f, 3.2f, "haze_grey", 1f).Show(4.94f, z - 0.3f, 5.54f, z + 0.3f, 0f, 0.3f, "gun_steel", 0.8f).Show(4.98f, z - 0.26f, 5.5f, z + 0.26f, 1.15f, 1.3f, "hazard_stripes", 0.4f);
        }

        mess.Show(4.9f, -196f, 5.6f, -180f, 2.9f, 3.2f, "haze_grey", 1f).Show(16.95f, -191.6f, 17.6f, -190.6f, 1.1f, 1.7f, "gun_steel", 0.6f).Show(17f, -189.6f, 17.7f, -186.6f, 1.1f, 1.24f, "produce", 1f).Hang(East, -188f, 7f, 1.9f, 2.5f, "shelf_goods", 1.6f, 0.4f)
            .Show(16.9f, -192f, 17f, -184f, 1.1f, 1.16f, "gun_steel", 1f).Solid(2f, -182.4f, 2.7f, -181.6f, 0.85f, "drum", 0.85f).Hang(North, 5.6f, 1f, 1.3f, 2f, "wall_clock", 0.7f).Hang(South, 6.6f, 3f, 1.3f, 2.2f, "notice_board", 1.5f).Hang(West, -192.4f, 0.8f, 1.2f, 2f, "aircraft_chart", 0.8f).Show(1.8f, -180.4f, 18f, -180f, 2.7f, 3f, "pipes", 1f)
            .Solid(16f, -196f, 17.9f, -195.3f, 0.9f, "metal_panel", 1f).Show(16f, -196f, 17.9f, -195.94f, 0.9f, 1.95f, "metal_panel", 1f).Show(16f, -196f, 17.9f, -195.45f, 1.38f, 1.42f, "gun_steel", 0.8f).Show(16f, -196f, 17.9f, -195.45f, 1.9f, 1.95f, "gun_steel", 0.8f)
            .Show(16f, -196f, 16.05f, -195.45f, 0.9f, 1.95f, "gun_steel", 0.8f).Show(17.85f, -196f, 17.9f, -195.45f, 0.9f, 1.95f, "gun_steel", 0.8f);
        foreach ((float x, float up, int plates) in ((float, float, int)[])[(16.3f, 0.9f, 16), (16.7f, 0.9f, 20), (17.1f, 0.9f, 12), (17.6f, 0.9f, 18), (16.4f, 1.42f, 14), (17f, 1.42f, 18), (17.4f, 1.42f, 8)])
        {
            // The rack they are kept in: the same plates again, on two shelves.
            PlatePile(mess, x, -195.66f, up, plates);
        }

        galley.Show(4.8f, -175.64f, 8.4f, -175.6f, 2.16f, 2.2f, "gun_steel", 0.6f).Hang(North, 5f, 2.6f, 0f, 1.9f, "shelf_goods", 1.9f, 0.4f).Hang(East, -175.4f, 3f, 1.4f, 2.3f, "shelf_stores", 1.6f, 0.3f).Solid(4.6f, -172f, 6.2f, -171f, 0.95f, "metal_panel", 1f).Show(4.7f, -171.9f, 5.3f, -171.3f, 0.95f, 1.3f, "gun_steel", 0.5f)
            .Solid(8.2f, -172f, 10.4f, -171.05f, 1.05f, "metal_panel", 1f).Show(8.3f, -172.04f, 9.2f, -172f, 0.25f, 0.8f, "gun_black", 0.8f).Show(8.45f, -172.06f, 9.05f, -172.03f, 0.38f, 0.66f, "flame_glow", 0.6f).Show(8.3f, -171.9f, 8.9f, -171.2f, 1.05f, 1.45f, "gun_steel", 0.5f).Show(9.4f, -171.8f, 10f, -171.2f, 1.05f, 1.3f, "gun_steel", 0.5f).Glow(8.8f, 0.7f, -172.6f, new Vector3(1f, 0.42f, 0.12f) * 0.5f, 2f)
            .Solid(2f, -179.6f, 3.4f, -178.9f, 0.6f, "sandbags", 0.7f).Hang(South, 7.2f, 0.7f, 1.3f, 2f, "ship_sign_hands", 0.7f).Hang(West, -177f, 1f, 1.1f, 1.9f, "fire_point", 0.9f);

        // Clean plates: by the trays on the counter, and waiting on the galley's middle bench.
        foreach ((float z, int plates) in ((float, int)[])[(-185.6f, 14), (-185.28f, 10), (-184.96f, 16)])
        {
            PlatePile(mess, 17.3f, z, 1.1f, plates);
        }

        foreach ((float x, float z, int plates) in ((float, float, int)[])[(6.02f, -176.25f, 12), (6.34f, -176.25f, 8), (6.02f, -175.93f, 6), (6.68f, -176.22f, 14)])
        {
            PlatePile(galley, x, z, 0.95f, plates);
        }

        for (int i = 0; i < 5; i++)
        {
            // Pans on hooks over the middle bench.
            float x = 5f + i * 0.72f, drop = 0.24f + 0.07f * (i % 3);
            galley.Show(x - 0.015f, -175.635f, x + 0.015f, -175.605f, 2.16f - 0.1f, 2.16f, "gun_steel", 0.3f).Show(x - 0.15f, -175.66f, x + 0.15f, -175.58f, 2.06f - drop, 2.06f, i % 2 == 0 ? "gun_steel" : "brass", 0.4f);
        }
    }

    private static void DressCabin(LevelBuilder b) =>
        new RoomFitter(b, Cabin, More).Solid(2.9f, -170.7f, 4.5f, -170.1f, 2f, "joinery", 1.2f).Hang(North, 5.5f, 1.3f, 1f, 2.1f, "bookshelf", 1.1f, 0.25f).Hang(South, 3f, 0.9f, 1f, 2f, "greatcoat", 1f, 0.14f).Hang(South, 3f, 0.5f, 2f, 2.2f, "hat_on_hook", 0.5f, 0.1f).Hang(South, 7.6f, 0.9f, 1.2f, 1.9f, "painting_portrait", 0.8f)
            .Hang(West, -164f, 1f, 1.2f, 1.9f, "wall_clock", 0.7f).Show(7.75f, -162.7f, 8.05f, -162.3f, 0.78f, 1f, "globe", 0.3f).Show(7.9f, -164.3f, 8.5f, -164.1f, 0.78f, 1.02f, "books", 0.5f).Show(6.95f, -170.55f, 7.45f, -169.65f, 0.55f, 0.58f, "cloth_white", 0.6f).Solid(6.2f, -170.6f, 6.75f, -170f, 0.55f, "joinery", 0.6f).Show(6.35f, -170.45f, 6.6f, -170.2f, 0.55f, 0.8f, "picture", 0.3f)
            .Solid(8.3f, -169.2f, 8.95f, -168.2f, 0.85f, "metal_panel", 0.8f).Hang(East, -168.7f, 0.5f, 1.2f, 1.8f, "crystal", 0.8f).Show(1.8f, -170.7f, 9f, -170.45f, 2.75f, 2.95f, "pipes", 0.8f);

    /// <summary>Where the ship is run from: what hangs over the tables, and who has sat at them.</summary>
    private static void DressCommand(LevelBuilder b)
    {
        RoomFitter passage = new(b, Passage, More);
        passage.Hang(East, -153.6f, 0.9f, 1f, 1.9f, "junction_box", 0.9f, 0.12f).Hang(West, -148.6f, 0.9f, 1f, 1.8f, "fire_point", 0.9f).Hang(East, -140.6f, 1f, 1.1f, 1.9f, "duty_board", 1f).Hang(West, -129.8f, 0.9f, 1f, 1.9f, "junction_box", 0.9f, 0.12f).Hang(East, -125.4f, 0.9f, 1.1f, 1.8f, "lifebelt", 0.8f, 0.1f).Hang(West, -122.2f, 0.8f, 1.1f, 1.9f, "ship_sign_crew", 0.8f).Show(-1.5f, -156.7f, -1.3f, -120f, 2.3f, 2.44f, "gun_steel", 0.8f);

        RoomFitter operations = new(b, Operations, More);
        for (int i = 0; i < 4; i++)
        {
            float z = -150.4f + i * 3.4f;
            operations.Solid(14.45f, z - 0.24f, 14.95f, z + 0.24f, 0.47f, "cloth_slate", 0.5f).Show(14.45f, z - 0.24f, 14.52f, z + 0.24f, 0.47f, 1f, "cloth_slate", 0.5f).Show(16.1f, z - 1.05f, 16.45f, z + 1.05f, 1.1f, 1.13f, "avionics", 0.7f);
        }

        // Rows of little lamps over the scopes, a clear board with the night's plot on it, a rail of telephones, cables along the floor.
        operations.Show(16.6f, -152f, 17f, -138.6f, 2.15f, 2.6f, "relay_front", 1.2f).Show(3.4f, -152.9f, 3.46f, -150.6f, 0.9f, 2.3f, "blueprint", 1.6f).Hang(North, 13.9f, 2.4f, 1f, 2.4f, "monitors", 1.4f, 0.2f).Glow(13.9f, 1.6f, -151.9f, ScopeGlow * 0.7f, 3.2f).Hang(West, -142.6f, 2.6f, 1f, 2f, "plans_map", 1.6f).Hang(South, 14.8f, 1.1f, 1.1f, 2f, "ship_chart", 1.1f)
            .Solid(5.2f, -152.9f, 7.4f, -152.3f, 0.95f, "console", 1.2f).Show(5.4f, -152.85f, 5.7f, -152.5f, 0.95f, 1.15f, "wireless", 0.3f).Show(6.2f, -152.85f, 6.5f, -152.5f, 0.95f, 1.15f, "wireless", 0.3f).Show(10.9f, -146.2f, 15.9f, -146f, 0f, 0.06f, "rubber_tyre", 0.5f).Show(6.9f, -146.9f, 7.15f, -146.65f, 0.98f, 1.1f, "cloth_white", 0.3f).Show(10f, -144.4f, 10.5f, -143.9f, 0.98f, 1f, "papers_loose", 0.5f)
            .Show(6.6f, -147.4f, 10.8f, -143.4f, 2.75f, 2.95f, "gun_steel", 1f).Show(8.4f, -145.7f, 9f, -145.1f, 2.5f, 2.75f, "lamp_green_glow", 0.5f);

        new RoomFitter(b, FlagOffice, More).Hang(West, -131.6f, 1f, 0.9f, 2.3f, "painting_portrait", 1.1f).Solid(3.2f, -136.6f, 4f, -135.8f, 0.8f, "wood_dark", 0.8f).Show(3.35f, -136.45f, 3.85f, -135.95f, 0.8f, 1.3f, "globe", 0.5f).Hang(East, -131.4f, 2.2f, 1.1f, 2.1f, "flag_garrison", 2f).Hang(East, -128.6f, 1f, 1.3f, 1.9f, "ship_port", 1f).Hang(North, 6.4f, 2.4f, 0.9f, 2.2f, "bookshelf", 1.4f, 0.3f)
            .Show(7.6f, -131.8f, 8.1f, -131.5f, 0.8f, 0.94f, "phone_box", 0.4f).Show(9f, -132.7f, 9.5f, -132.3f, 0.8f, 0.9f, "box_files", 0.4f).Solid(10.9f, -128f, 11.9f, -127.1f, 1.1f, "joinery", 1f).Show(11.1f, -127.8f, 11.7f, -127.3f, 1.1f, 1.5f, "crystal", 0.5f).Hang(South, 4.5f, 2.2f, 1.2f, 2f, "window_sea_glow", 2f, 0.06f);

        RoomFitter computers = new(b, Computers, More);
        foreach (float x in (float[])[-15f, -11.4f, -7.8f, -4.4f])
        {
            // Cable trays over each row, and lamps along the top of it.
            computers.Show(x - 0.3f, -149.6f, x + 0.3f, -132.6f, 2.55f, 2.7f, "pipes", 0.8f);
            foreach ((float from, float to) in ((float, float)[])[(-147.6f, -142.4f), (-138f, -134.6f)])
            {
                computers.Show(x - 0.51f, from, x + 0.51f, to, 2.1f, 2.13f, "lamp_blue_glow", 0.4f);
            }
        }

        computers.Show(-17.9f, -147.4f, -2f, -146.9f, 2.7f, 3.1f, "vent_grille", 1f).Show(-17.9f, -138.9f, -2f, -138.4f, 2.7f, 3.1f, "vent_grille", 1f).Hang(South, -6.6f, 2f, 0f, 2f, "vent_grille", 1.2f, 0.4f).Hang(South, -14.4f, 0.8f, 1.1f, 1.9f, "ship_sign_drinks", 0.8f).Hang(East, -141.4f, 2.4f, 0.5f, 2.2f, "relay_front", 1.7f, 0.25f).Hang(North, -16f, 1.6f, 1f, 2f, "blueprint", 1.4f)
            .Solid(-3.2f, -149.9f, -2f, -148.9f, 0.76f, "desk_green", 1f).Show(-2.9f, -149.7f, -2.3f, -149.3f, 0.76f, 1.2f, "terminal_night_glow", 0.6f).Show(-13.3f, -149.8f, -13.1f, -132.4f, 0f, 0.05f, "rubber_tyre", 0.5f).Show(-9.7f, -132.5f, -9.5f, -149.6f, 0f, 0.012f, "hazard_stripes", 0.5f);

        new RoomFitter(b, ReadyRoom, More).Hang(South, -6.4f, 5f, 0.9f, 1.9f, "vest_orange", 0.8f, 0.16f).Hang(South, -6.4f, 5.2f, 1.9f, 1.97f, "gun_steel", 1f, 0.18f).Hang(South, -10.6f, 1.4f, 0.8f, 1.9f, "greatcoat", 1.1f, 0.14f).Hang(West, -125f, 1.2f, 1.1f, 2f, "plans_map", 1.2f).Hang(North, -10f, 1.2f, 1.1f, 1.9f, "deck_plan", 1.2f).Hang(North, -3.2f, 1f, 1.1f, 2.1f, "aircraft_chart", 1f)
            .Show(-8.3f, -128.8f, -7.9f, -128.4f, 0.78f, 0.98f, "helmet_steel", 0.4f).Show(-6.4f, -128.6f, -5.9f, -128.1f, 0.78f, 0.8f, "papers_loose", 0.5f).Show(-6.9f, -128.9f, -6.78f, -128.78f, 0.78f, 0.9f, "cloth_white", 0.2f).Solid(-8.2f, -130.1f, -5.8f, -129.7f, 0.45f, "cloth_slate", 0.8f).Solid(-3f, -125f, -1.9f, -124.1f, 0.95f, "crate_metal", 1f).Show(-12f, -131.7f, -1.8f, -131.45f, 2.75f, 3f, "pipes", 0.9f);

        new RoomFitter(b, Trunk, More).Hang(South, 1.5f, 1f, 1f, 1.9f, "junction_box", 1f, 0.14f).Hang(North, 5f, 1f, 1.1f, 1.8f, "fire_point", 0.9f).Hang(South, 7f, 1.2f, 1.1f, 1.9f, "deck_plan", 1.2f).Hang(North, 9.4f, 0.9f, 1.1f, 1.8f, "sign_stair_up", 0.8f).Show(-1.5f, -117.9f, 14f, -117.7f, 2.25f, 2.4f, "gun_steel", 0.8f);

        // The foot of the tower: what a deck party puts on, and where its chief stands.
        new RoomFitter(b, Island, More).Hang(North, 15.2f, 3.6f, 0.9f, 1.9f, "vest_yellow", 0.8f, 0.16f).Hang(North, 15.2f, 3.8f, 1.9f, 1.97f, "gun_steel", 1f, 0.18f).Solid(13f, -117.1f, 17f, -116.7f, 0.45f, "maple_pale", 1f).Show(13.3f, -117.05f, 13.6f, -116.75f, 0.45f, 0.71f, "ship_boot", 0.35f).Show(15.6f, -117.05f, 15.95f, -116.75f, 0.45f, 0.68f, "helmet_steel", 0.35f)
            .Show(12.3f, -117.7f, 23.7f, -117.45f, 2.2f, 2.45f, "pipes", 0.8f).Hang(West, -111.9f, 0.7f, 1f, 1.9f, "junction_box", 0.8f, 0.12f).Show(22.8f, -114.5f, 23.1f, -114.1f, 0.95f, 1.18f, "wireless", 0.3f).Show(22.8f, -113.2f, 23.3f, -112.5f, 0.95f, 0.97f, "papers_loose", 0.5f).Show(12.4f, -113.55f, 13.3f, -112.45f, 0f, 0.012f, "hazard_stripes", 0.6f).Hang(South, 18.9f, 0.5f, 1.35f, 1.85f, "ship_sign_deck", 0.5f);
    }
}
