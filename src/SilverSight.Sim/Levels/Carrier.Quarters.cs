using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// Where the crew live: one long red passage with the mess, the galley and a cabin off it, and beside it the dark way through the berths,
// the washroom and the laundry.
public static partial class Carrier
{
    /// <summary>Where the bunks in the berths stand, by the middle of each: two high, along the walls and back to back down the middle.</summary>
    private static readonly (float X, float Z)[] Bunks = [(-15.5f, -200f), (-15.5f, -195.6f), (-15.5f, -191.2f), (-15.5f, -186.8f), (-10f, -198f), (-10f, -193.4f), (-10f, -188.8f), (-4.5f, -197.8f), (-4.5f, -193.4f), (-4.5f, -189f)];

    /// <summary>Half a bunk's width and length, and how high its two mattresses are.</summary>
    private const float BunkHalf = 0.45f, BunkLong = 1f, BunkLow = 0.5f, BunkHigh = 1.45f;

    private static void BuildQuarters(LevelBuilder b, List<string> trouble)
    {
        Func<RoomDef, RoomDef> passage = Below(0.13f), lit = Below(0.24f);
        b.Box(Alley, -1.5f, -203f, 1.5f, -160f, LowY, PassageTop, PassageLook, passage);
        b.Box(Cross, -14f, -159.7f, 10f, -157f, LowY, PassageTop, PassageLook, passage);
        Cut(b, trouble, EnginesAft, Alley, 0f, -203.15f, door: SteelDoor);
        Cut(b, trouble, Alley, Cross, 0f, -159.85f, 1.3f);

        RoomFitter alley = new(b, Alley);
        for (int i = 0; i < 6; i++)
        {
            // Frames every few metres: something to stand in behind, and what makes a passage a ship's.
            float z = -198.4f + i * 7f;
            alley.Solid(-1.5f, z - 0.25f, -1.08f, z + 0.25f, 2.6f, "haze_grey", 1f).Solid(1.08f, z - 0.25f, 1.5f, z + 0.25f, 2.6f, "haze_grey", 1f).Show(-1.5f, z - 0.25f, 1.5f, z + 0.25f, 2.25f, 2.6f, "haze_grey", 1f);
            if (i < 5)
            {
                alley.Lamp(RedLamp, 5.5f, (0f, z + 3.5f));
            }
        }

        alley.Show(-1.5f, -203f, -1.2f, -160f, 2.2f, 2.46f, "pipes", 0.9f).Hang(West, -179.4f, 0.9f, 1.1f, 1.8f, "fire_point", 1f).Hang(West, -186.2f, 1.1f, 1.2f, 1.9f, "notice_board", 1.1f).Hang(East, -193f, 0.5f, 1.3f, 1.8f, "notice_no_entry", 0.6f).Beacon(0f, 2.4f, -181.5f);
        Locker(b, Cross, 8.2f, -159.7f, 10f, -159f);
        new RoomFitter(b, Cross).Solid(-8.4f, -159.7f, -7f, -158.9f, 1.15f, "crate_stencil", 1.2f).Lamp(RedLamp, 6f, (5f, -158.3f), (-5f, -158.3f)).Hang(North, 4f, 1f, 1.2f, 1.9f, "deck_plan", 1f).Beacon(2f, 2.4f, -158.2f);
        b.Button("alarm.cross", Cross, new Vector3(9.97f, LowY + 1.3f, -158f), ButtonAction.Alarm, "button_hurt");

        BuildBerths(b, trouble);
        BuildMess(b, trouble, lit);
    }

    private static void BuildBerths(LevelBuilder b, List<string> trouble)
    {
        b.Box(Berths, -16f, -203f, -4f, -184f, LowY, LowTop, RoomsLook, Below(0.1f));
        b.Box(Washroom, -16f, -183.7f, -4f, -174f, LowY, LowTop, TiledLook, Below(0.22f));
        b.Box(Laundry, -16f, -173.7f, -4f, -160f, LowY, LowTop, RoomsLook, Below(0.15f, 0.6f));
        Cut(b, trouble, EnginesAft, Berths, -8f, -203.15f, door: SteelDoor);
        Cut(b, trouble, Berths, Washroom, -12.8f, -183.85f, door: WoodDoor);
        Cut(b, trouble, Washroom, Laundry, -6.4f, -173.85f, door: WoodDoor);
        Cut(b, trouble, Laundry, Cross, -12f, -159.85f, door: SteelDoor);

        RoomFitter berths = new(b, Berths);
        foreach ((float x, float z) in Bunks)
        {
            berths.Solid(x - BunkHalf, z - BunkLong, x + BunkHalf, z + BunkLong, BunkLow, "blanket", 1f);
            berths.Solid(x - BunkHalf, z - BunkLong, x + BunkHalf, z + BunkLong, BunkHigh, "blanket", 1f, BunkHigh - 0.14f);
            foreach (float end in (float[])[-1f, 1f])
            {
                berths.Show(x - BunkHalf, z + end * BunkLong - 0.03f, x + BunkHalf, z + end * BunkLong + 0.03f, 0f, 1.9f, "railing", 1.9f);
            }

            berths.Show(x - 0.3f, z - BunkLong + 0.06f, x + 0.3f, z - BunkLong + 0.4f, BunkHigh, BunkHigh + 0.09f, "cloth_white", 0.6f);
        }

        Locker(b, Berths, -16f, -184.9f, -14.2f, -184f);
        Locker(b, Berths, -8.6f, -184.8f, -6.8f, -184f, 2);
        berths.Show(-9.4f, -202f, -9f, -201.3f, 0f, 0.3f, "ship_boot", 0.5f).Hang(North, -13f, 1f, 1.1f, 1.8f, "poster_seaside", 1f)
            .Lamp(RedLamp * 0.45f, 5f, (-7f, -186f)).Glow(-15.3f, 1.9f, -189f, WarmLamp * 0.35f, 2.6f);

        // Basins along one wall, showers behind a partition along the other.
        RoomFitter wash = new(b, Washroom);
        for (int i = 0; i < 4; i++)
        {
            float z = -181.8f + i * 1.8f;
            wash.Solid(-16f, z - 0.3f, -15.4f, z + 0.3f, 0.85f, "metal_panel", 0.8f).Hang(West, z, 0.6f, 1.2f, 1.8f, "crystal", 1f);
            wash.Solid(-5.7f, z - 0.95f, -5.6f, z - 0.85f, 2f, "metal_panel", 1f).Show(-5.66f, z - 0.85f, -5.62f, z + 0.5f, 0.35f, 1.95f, "cloth_white", 1f);
        }

        wash.Solid(-11f, -180.6f, -10.7f, -176.4f, 1.95f, "wall_tiles", 2f).Hang(North, -8f, 0.7f, 1.3f, 1.8f, "sign_wash", 0.7f).Lamp(WhiteLamp * 0.75f, 7f, (-13.4f, -179f)).Lamp(WhiteLamp * 0.3f, 4f, (-8f, -176f));

        // Washing machines, and sheets hung in rows right across: what is behind one is not seen from the next.
        RoomFitter laundry = new(b, Laundry);
        for (int i = 0; i < 4; i++)
        {
            float z = -171.6f + i * 1.3f;
            laundry.Solid(-16f, z - 0.55f, -15.1f, z + 0.55f, 1.2f, "metal_panel", 1.1f).Show(-15.12f, z - 0.3f, -15.06f, z + 0.3f, 0.35f, 0.95f, "ship_port", 0.6f);
        }

        laundry.Solid(-12.6f, -170.6f, -6.8f, -170.5f, 2f, "cloth_white", 2f, 0.3f).Solid(-10.6f, -167f, -4.6f, -166.9f, 2f, "cloth_sky", 2f, 0.3f).Solid(-13.4f, -163.6f, -7.4f, -163.5f, 2f, "cloth_white", 2f, 0.3f)
            .Solid(-5.6f, -163.4f, -4f, -161f, 0.85f, "maple_pale", 1f).Show(-5.4f, -163f, -4.3f, -162f, 0.85f, 1.15f, "cloth_white", 0.8f).Lamp(WarmLamp * 0.75f, 7f, (-14f, -168.6f)).Lamp(RedLamp * 0.7f, 5f, (-8f, -161.6f));
    }

    private static void BuildMess(LevelBuilder b, List<string> trouble, Func<RoomDef, RoomDef> lit)
    {
        b.Box(Mess, 1.8f, -196f, 18f, -180f, LowY, LowTop, RoomsLook, lit);
        b.Box(Galley, 1.8f, -179.7f, 12f, -171f, LowY, LowTop, TiledLook, lit);
        b.Box(Cabin, 1.8f, -170.7f, 9f, -161f, LowY, LowTop, new RoomLook("ship_cabin", "carpet_cabin", "carrier_overhead"), Below(0.13f));
        Cut(b, trouble, Alley, Mess, 1.65f, -188f, door: SteelDoor);
        Cut(b, trouble, Mess, Galley, 9.4f, -179.85f, door: WoodDoor);
        Cut(b, trouble, Alley, Galley, 1.65f, -174.6f, door: WoodDoor);
        Cut(b, trouble, Alley, Cabin, 1.65f, -166f, door: WoodDoor);

        // Long tables with a bench to each side.
        RoomFitter mess = new(b, Mess);
        foreach (float z in (float[])[-193.2f, -188f, -182.9f])
        {
            mess.Table(7f, z - 0.45f, 14f, z + 0.45f, "place_setting", "metal_panel").Solid(7.2f, z - 1.15f, 13.8f, z - 0.8f, 0.45f, "maple_pale", 1f).Solid(7.2f, z + 0.8f, 13.8f, z + 1.15f, 0.45f, "maple_pale", 1f);
        }

        mess.Solid(16.9f, -192f, 18f, -184f, 1.1f, "galley_front", 1.6f).Hang(North, 10f, 2.4f, 1.1f, 2.4f, "poster_zoo", 2f).Hang(North, 13.4f, 1f, 1.2f, 1.9f, "poster_tea", 1f).Hang(West, -184f, 1.2f, 1.2f, 2f, "duty_board", 1.2f)
            .Hang(South, 14f, 1.5f, 1.2f, 1.9f, "sign_canteen", 1.5f).Lamp(WarmLamp, 9f, (10.5f, -191f), (10.5f, -184f)).Beacon(4.4f, 2.8f, -195.4f);
        Locker(b, Mess, 1.8f, -196f, 2.6f, -193.6f);
        Locker(b, Cabin, 1.8f, -170.7f, 2.6f, -169.1f);
        b.Button("alarm.mess", Mess, new Vector3(3.6f, LowY + 1.3f, -180.03f), ButtonAction.Alarm, "button_hurt");

        new RoomFitter(b, Galley).Solid(4.6f, -176.6f, 8.6f, -174.6f, 0.95f, "metal_panel", 1.2f).Solid(11f, -178.4f, 12f, -172.4f, 1f, "metal_panel", 1.2f).Solid(1.9f, -172f, 4.2f, -171f, 1.9f, "metal_panel", 1.4f).Show(5f, -176.2f, 5.6f, -175.6f, 0.95f, 1.3f, "gun_steel", 0.5f).Show(7f, -175.8f, 8f, -175f, 0.95f, 1.05f, "produce", 0.8f)
            .Show(4.6f, -176.6f, 8.6f, -174.6f, 2.3f, 2.8f, "metal_panel", 1.4f).Lamp(WhiteLamp, 8f, (6.6f, -173f)).Lamp(WarmLamp * 0.6f, 5f, (10.4f, -178f));

        // An officer's cabin: asleep in his bunk, with a good deal he should not have locked in his desk.
        new RoomFitter(b, Cabin).Solid(6.9f, -170.6f, 8.9f, -169.6f, 0.55f, "blanket", 1.2f).Show(8.4f, -170.5f, 8.8f, -169.7f, 0.55f, 0.66f, "cloth_white", 0.6f).Table(7.6f, -164.4f, 9f, -162f, "papers_loose", "wood_polished").Chair(7.2f, -163.2f, West, "cloth_slate")            .Rug(4f, -167.6f, 7f, -164.6f).Hang(East, -166.6f, 1f, 1.3f, 1.9f, "ship_port", 1f).Hang(South, 5.4f, 1.2f, 1.2f, 1.9f, "ship_chart", 1.2f).Glow(8.6f, 1.15f, -162.3f, WarmLamp * 0.9f, 3.6f).Show(8.5f, -162.4f, 8.7f, -162.2f, 0.78f, 1.1f, "lamp_glow", 0.3f);
    }
}
