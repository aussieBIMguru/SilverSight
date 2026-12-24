using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What the first hostile review of EMBASSY asked for, room by room (R19): the rooms it called bare
// dressed as what they are, a roof on the house and windows down its blind side, a gate that is a gate,
// lamps that stand on or hang from something, and more people with somewhere to be. Nothing here blocks
// a door, a stair or a guard's beat; most of it is only looked at.
public static partial class Embassy
{
    /// <summary>A flat thing on a floor that is only looked at: a rug, a runner.</summary>
    private static void Rug(LevelBuilder b, string id, string room, float x0, float z0, float x1, float z1, float y, string texture = "rug") =>
        b.Scenery(id, room, new Vector3(x0, y + 0.005f, z0), new Vector3(x1, y + 0.02f, z1), texture, MathF.Min(x1 - x0, z1 - z0));

    /// <summary>A curtain drawn back against a wall that runs east and west.</summary>
    private static void Curtain(LevelBuilder b, string id, string room, float x, float wallZ, float y, bool wallToSouth) =>
        b.Scenery(id, room, new Vector3(x, y, wallToSouth ? wallZ - 0.08f : wallZ + 0.02f), new Vector3(x + 0.7f, y + 2.6f, wallToSouth ? wallZ - 0.02f : wallZ + 0.08f), "cloth_red", 0.7f);

    /// <summary>A lamp on a brass standard, with the standard drawn.</summary>
    private static void Standard(LevelBuilder b, string id, string room, float x, float z, float height, Vector3 colour, float radius, float y = 0f)
    {
        Small(b, id + ".post", room, x, z, y, 0.08f, height - 0.15f, "brass");
        b.Lamp(id, room, new Vector3(x + 0.12f, y + height, z), colour, radius);
    }

    private static void DressMore(Plan plan)
    {
        LevelBuilder b = plan.Builder;
        MoreParty(b);
        MoreStaff(b);
        MoreUpstairs(b);
        MoreOutside(b);
        MorePeople(b);
    }

    private static void MoreParty(LevelBuilder b)
    {
        // The smoking room: the lamp that floated now stands on a table, and a sconce lights the decanters.
        b.Prop("smoking.lamp.table", Smoking, new Vector3(10.5f, 0f, 13f), new Vector3(11.1f, 0.75f, 13.6f), "wood_polished", 0.7f);
        Small(b, "smoking.lamp.base", Smoking, 10.8f, 13.3f, 0.75f, 0.12f, 0.5f, "brass");
        Small(b, "smoking.sconce", Smoking, 13.9f, 13.63f, 1.95f, 0.12f, 0.2f, "brass");
        b.Lamp("smoking.sconce.light", Smoking, new Vector3(13.9f, 2.05f, 13.4f), WarmLamp, 3.5f);
        Rug(b, "smoking.rug", Smoking, 8f, 8f, 11.4f, 12f, 0f);

        // The ballroom: pilasters down the north wall, a rug before the bar.
        foreach (float x in (float[])[7f, 15.2f, 19.6f, 24.6f])
        {
            b.Scenery($"ballroom.pilaster.{x:0}", Ballroom, new Vector3(x - 0.18f, 0f, 14.71f), new Vector3(x + 0.18f, Ceiling, 14.82f), "ceiling_plaster", 1.2f);
        }

        foreach (float x in (float[])[8.4f, 13f, 22f])
        {
            b.Scenery($"ballroom.pilaster.s{x:0}", Ballroom, new Vector3(x - 0.18f, 0f, 26.58f), new Vector3(x + 0.18f, Ceiling, 26.69f), "ceiling_plaster", 1.2f);
        }

        // The hall: a runner from the door to the stair, and the cloakroom's ticket board.
        Rug(b, "hall.runner", Hall, 20.8f, 0.6f, 23.2f, 8.4f, 0f, "carpet_red");
        b.Scenery("cloak.tickets", Cloakroom, new Vector3(13.25f, 1.3f, 0.4f), new Vector3(13.29f, 1.9f, 1.3f), "cloth_green", 0.6f);
    }

    private static void MoreStaff(LevelBuilder b)
    {
        // The pantry: china on the east wall and plates stacked on the table.
        b.Prop("pantry.china", Pantry, new Vector3(30.35f, 0f, 3.7f), new Vector3(30.65f, 1.9f, 5.3f), "wood_polished", 0.9f);
        for (int i = 0; i < 3; i++)
        {
            Small(b, $"pantry.plates.{i + 1}", Pantry, 28.58f, 7.2f + i * 0.02f, 0.88f + i * 0.04f, 0.28f, 0.04f, "cloth_white");
        }

        // The service corridor: a notice board, the bells, a mop and bucket.
        b.Scenery("corridor.notices", ServiceCorridor, new Vector3(30.66f, 1.2f, 17.2f), new Vector3(30.69f, 1.9f, 18.4f), "cloth_green", 0.8f);
        b.Scenery("corridor.bells", ServiceCorridor, new Vector3(28.31f, 1.7f, 22.6f), new Vector3(28.34f, 2.05f, 23.8f), "brass", 0.4f);
        Small(b, "corridor.bucket", ServiceCorridor, 30.4f, 26.35f, 0f, 0.3f, 0.32f, "hull_plate");
        Small(b, "corridor.mop", ServiceCorridor, 30.55f, 26.5f, 0f, 0.05f, 1.4f, "wood_polished");

        // The kitchen: a cloth and things on the table, a dresser of plates, a clock.
        b.Prop("kitchen.dresser", Kitchen, new Vector3(36.6f, 0f, 14.05f), new Vector3(38.8f, 2f, 14.5f), "wood_polished", 1f);
        for (int i = 0; i < 4; i++)
        {
            Small(b, $"kitchen.setting.{i + 1}", Kitchen, 34.8f + i % 2 * 1.4f, 18.4f + i / 2 * 2.6f, 0.9f, 0.4f, 0.015f, "place_setting");
        }

        // The lane's van, with wheels and a windscreen.
        foreach ((string id, float x, float z) in new[] { ("fl", 45.1f, 26.9f), ("fr", 47f, 26.9f), ("rl", 45.1f, 22.2f), ("rr", 47f, 22.2f) })
        {
            b.Scenery($"lane.van.wheel.{id}", Lane, new Vector3(x, CellarY, z), new Vector3(x + 0.3f, CellarY + 0.7f, z + 0.7f), "cloth_black", 0.6f);
        }

        b.Scenery("lane.van.screen", Lane, new Vector3(45.45f, CellarY + 0.95f, 27.9f), new Vector3(46.95f, CellarY + 1.45f, 27.94f), "glass", 1f);
        b.Prop("lane.bicycle", Lane, new Vector3(43.15f, CellarY, 10f), new Vector3(43.35f, CellarY + 1f, 11.7f), "gun_black", 0.6f);

        // The lodge by the gate and the shed down the lane: where the guard waits, a bench and a rack each.
        b.Prop("lodge.bench", Lodge, new Vector3(13.2f, 0f, -19.8f), new Vector3(16.6f, 0.45f, -19.3f), "wood_polished", 1f);
        b.Prop("lodge.rack", Lodge, new Vector3(13.1f, 0f, -15.2f), new Vector3(15.4f, 1.6f, -14.6f), "gun_black", 0.8f);
        b.Prop("shed.bench", Shed, new Vector3(51.9f, CellarY, 22.4f), new Vector3(52.4f, CellarY + 0.45f, 27.4f), "wood_polished", 1f);
    }

    private static void MoreUpstairs(LevelBuilder b)
    {
        // The study: a brass surround to the safe, a fireplace, a globe, a map table, a rug, two more pictures.
        b.Scenery("study.safe.frame", Study, new Vector3(6.005f, UpperY + 0.8f, 13.55f), new Vector3(6.02f, UpperY + 1.6f, 14.75f), "brass", 0.5f);
        b.Prop("study.fireplace", Study, new Vector3(6.05f, UpperY, 11.2f), new Vector3(6.45f, UpperY + 1.3f, 12.9f), "wall_stone", 1.2f);
        Small(b, "study.globe.stand", Study, 8.2f, 15.9f, UpperY, 0.1f, 0.8f, "brass");
        Small(b, "study.globe", Study, 8.2f, 15.9f, UpperY + 0.8f, 0.46f, 0.46f, "sea");
        b.Prop("study.maps", Study, new Vector3(13.7f, UpperY, 15.7f), new Vector3(15.3f, UpperY + 0.8f, 16.6f), "wood_polished", 0.9f);
        Small(b, "study.maps.sheet", Study, 14.5f, 16.15f, UpperY + 0.8f, 0.7f, 0.012f, "cloth_white");
        Rug(b, "study.rug", Study, 10.2f, 10.2f, 16.4f, 14.4f, UpperY);
        Picture(b, "study.picture.sw", Study, new Vector3(6.03f, UpperY + 2f, 15.9f), 1f, alongX: false, "painting_still");
        Picture(b, "study.picture.fire", Study, new Vector3(6.47f, UpperY + 2.05f, 12.05f), 1f, alongX: false, "painting_portrait");

        // The office: a rug under the desk, a sofa and a low table, curtains on the north wall.
        Rug(b, "office.rug", Office, 33f, 7.4f, 38.2f, 12.4f, UpperY);
        b.Prop("office.sofa", Office, new Vector3(32.2f, UpperY, 16.1f), new Vector3(34.2f, UpperY + 0.45f, 16.8f), "cloth_green", 0.8f);
        b.Prop("office.sofa.back", Office, new Vector3(32.2f, UpperY, 16.8f), new Vector3(34.2f, UpperY + 0.95f, 16.96f), "cloth_green", 0.8f);
        b.Prop("office.lowtable", Office, new Vector3(32.6f, UpperY, 14.8f), new Vector3(33.8f, UpperY + 0.4f, 15.4f), "wood_polished", 0.8f);
        Curtain(b, "office.curtain.w", Office, 32f, 6.3f, UpperY, wallToSouth: false);
        Curtain(b, "office.curtain.e", Office, 38.4f, 6.3f, UpperY, wallToSouth: false);

        // The passage: a runner, two chairs against the west wall, two more pictures.
        Rug(b, "pass.runner", "up.pass", 25.75f, 7.2f, 26.95f, 16.6f, UpperY);
        Chair(b, "pass.chair.1", "up.pass", 25.2f, 9.6f, FaceEast, UpperY, "cloth_green");
        Chair(b, "pass.chair.2", "up.pass", 25.2f, 13.2f, FaceEast, UpperY, "cloth_green");
        Picture(b, "pass.picture.e1", "up.pass", new Vector3(27.97f, UpperY + 1.9f, 9f), 1f, alongX: false, "painting_landscape");
        Picture(b, "pass.picture.e2", "up.pass", new Vector3(27.97f, UpperY + 1.9f, 12.4f), 1f, alongX: false, "painting_portrait");

        // The guest rooms: curtains at the windows the outside shows, rugs, a lamp by each bed, a chair.
        foreach (float x in (float[])[7.4f, 11.6f, 13.9f])
        {
            Curtain(b, $"guest.1.curtain.{x:0.0}", "up.guest.1", x, 25.2f, UpperY, wallToSouth: true);
        }

        foreach (float x in (float[])[17.4f, 21.4f, 23.9f, 26.4f])
        {
            Curtain(b, $"guest.2.curtain.{x:0.0}", GuestRoom, x, 25.2f, UpperY, wallToSouth: true);
        }

        Rug(b, "guest.1.rug", "up.guest.1", 9.4f, 21.2f, 13.4f, 23.8f, UpperY);
        Rug(b, "guest.2.rug", GuestRoom, 20f, 21.6f, 25f, 24f, UpperY);
        Small(b, "guest.1.lamp.base", "up.guest.1", 9f, 24.7f, UpperY + 0.6f, 0.12f, 0.3f, "brass");
        b.Lamp("guest.1.bedside.lamp", "up.guest.1", new Vector3(9f, UpperY + 1f, 24.6f), Lantern, 3.5f);
        Small(b, "guest.2.lamp.base", GuestRoom, 19.3f, 24.7f, UpperY + 0.6f, 0.12f, 0.3f, "brass");
        b.Lamp("guest.2.bedside.lamp", GuestRoom, new Vector3(19.3f, UpperY + 1f, 24.6f), Lantern, 3.5f);
        Chair(b, "guest.1.chair", "up.guest.1", 13.4f, 21f, FaceSouth, UpperY, "cloth_green");
        Small(b, "guest.1.pillow", "up.guest.1", 6.9f, 24.5f, UpperY + 0.55f, 0.5f, 0.12f, "cloth_red");
        Small(b, "guest.2.pillow", GuestRoom, 17.2f, 24.5f, UpperY + 0.55f, 0.5f, 0.12f, "cloth_red");

        // The balcony's front rail, either side of the gap the trellis comes up to.
        b.Scenery("balcony.rail.w", Balcony, new Vector3(19f, UpperY, 26.9f), new Vector3(24.5f, UpperY + 1f, 26.96f), "railing", 1f);
        b.Scenery("balcony.rail.e", Balcony, new Vector3(25.5f, UpperY, 26.9f), new Vector3(27f, UpperY + 1f, 26.96f), "railing", 1f);
        b.Scenery("balcony.w.rail", BalconyWest, new Vector3(12.3f, UpperY, 26.9f), new Vector3(15.1f, UpperY + 1f, 26.96f), "railing", 1f);
        b.Prop("balcony.w.urn", BalconyWest, new Vector3(14.3f, UpperY, 25.7f), new Vector3(14.9f, UpperY + 0.9f, 26.3f), "wall_stone", 0.8f);
    }

    private static void MoreOutside(LevelBuilder b)
    {
        const float top = UpperCeiling + 0.5f;

        // A roof over the house, so nothing is seen down into from above; windows down the east face.
        b.Scenery("house.roof", Forecourt, new Vector3(5.5f, top + 0.3f, -0.5f), new Vector3(40.5f, top + 0.44f, 25.2f), "roof_felt", 3f);
        b.Scenery("house.roof.east", Lane, new Vector3(40.5f, top + 0.3f, -0.5f), new Vector3(43.1f, top + 0.44f, 27.2f), "roof_felt", 3f);
        foreach (float z in (float[])[3f, 9.5f, 16f, 22.5f])
        {
            b.Scenery($"house.east.window.up.{z:0}", Lane, new Vector3(43f, UpperY + 0.9f, z), new Vector3(43.03f, UpperY + 2.3f, z + 1.2f), "window_glow", 1.4f);
            b.Scenery($"house.east.window.{z:0}", Lane, new Vector3(43f, 0.9f, z), new Vector3(43.03f, 2.3f, z + 1.2f), z > 12f ? "window_glow" : "window_pane", 1.4f);
        }

        // The gate: its iron leaves swung back against the walls, and a sentry box.
        b.Scenery("gate.leaf.w", Gate, new Vector3(19.02f, 0f, -16.3f), new Vector3(19.08f, 2.7f, -14.2f), "railing", 1f);
        b.Scenery("gate.leaf.e", Gate, new Vector3(24.92f, 0f, -16.3f), new Vector3(24.98f, 2.7f, -14.2f), "railing", 1f);
        b.Prop("gate.sentrybox", Gate, new Vector3(23.9f, 0f, -19.7f), new Vector3(24.85f, 2.3f, -18.8f), "timber_wall", 1.2f);

        // The drive: a lamp standard between each pair of cars.
        Standard(b, "forecourt.standard.w", Forecourt, 17.4f, -8.6f, 3f, WarmLamp, 7.5f);
        Standard(b, "forecourt.standard.e", Forecourt, 28.6f, -8.6f, 3f, WarmLamp, 7.5f);

        // The trellis: a climber on the wall behind it, so it is a trellis and not a ladder up bare stone.
        b.Scenery("trellis.climber", Terrace, new Vector3(23.6f, 0f, 27f), new Vector3(26.4f, UpperY, 27.03f), "ivy", 1.6f);

        // The ivy at the west end: wider than what can be climbed. No higher than the balcony's floor:
        // anything above it there would stand in the way of whoever tops out.
        b.Scenery("ivy.growth", TerraceWest, new Vector3(11f, 0f, 27f), new Vector3(12.55f, UpperY, 27.03f), "ivy", 1.6f);

        // The garden: water in the fountain, lanterns on short posts along the paths.
        b.Scenery("garden.fountain.water", Garden, new Vector3(16f, 0.5f, 38f), new Vector3(18f, 0.53f, 40f), "sea", 2f);
        foreach ((string id, float x, float z) in new[] { ("nw", 13f, 35.6f), ("ne", 21f, 35.6f), ("sw", 13f, 42.3f), ("se", 21f, 42.3f) })
        {
            Standard(b, $"garden.path.{id}", Garden, x, z, 1.2f, Lantern, 4f);
        }
    }

    /// <summary>More people, and most of them moving: the review counted four walkers among seventy.</summary>
    private static void MorePeople(LevelBuilder b)
    {
        string Stop(string id, string room, float x, float z, float facing)
        {
            b.Pad(id, room, new Vector3(x, 0f, z), facing);
            return id;
        }

        // Two waiters with trays, round the ballroom in opposite ways.
        b.Stroller("waiter.round.1", Ballroom, new Vector3(12f, 0f, 24.8f), FaceEast, "waiter",
            Stop("round.w1.a", Ballroom, 12f, 24.8f, FaceEast), Stop("round.w1.b", Ballroom, 17.4f, 23.8f, FaceNorth), Stop("round.w1.c", Ballroom, 25.2f, 23.2f, FaceWest), Stop("round.w1.d", Ballroom, 17f, 16.6f, FaceSouth));
        b.Stroller("waiter.round.2", Ballroom, new Vector3(25f, 0f, 23.6f), FaceWest, "waiter",
            Stop("round.w2.a", Ballroom, 25f, 23.6f, FaceWest), Stop("round.w2.b", Ballroom, 14.6f, 16.8f, FaceSouth), Stop("round.w2.c", "pass.west", 17.6f, 12f, FaceNorth), Stop("round.w2.d", Hall, 18.4f, 6.8f, FaceEast));

        // A couple taking the air: ballroom, terrace, and back.
        b.Stroller("stroll.a", Ballroom, new Vector3(14f, 0f, 23.2f), FaceSouth, "guest",
            Stop("round.sa.1", Ballroom, 14f, 23.2f, FaceSouth), Stop("round.sa.2", Terrace, 15f, 29.4f, FaceSouth), Stop("round.sa.3", TerraceWest, 10.6f, 30.9f, FaceSouth));
        b.Stroller("stroll.b", Ballroom, new Vector3(14.8f, 0f, 23.5f), FaceSouth, "evening_dress_red",
            Stop("round.sb.1", Ballroom, 14.8f, 23.5f, FaceSouth), Stop("round.sb.2", Terrace, 15.9f, 29.6f, FaceSouth), Stop("round.sb.3", TerraceWest, 11.5f, 31f, FaceSouth));

        // A man between the smoking room and the bar; a chauffeur who cannot stand still; a maid between kitchen and dining room.
        b.Stroller("guest.brandy", Smoking, new Vector3(12f, 0f, 7.6f), FaceEast, "guest_dark",
            Stop("round.brandy.1", Smoking, 12f, 7.6f, FaceEast), Stop("round.brandy.2", Ballroom, 25.2f, 19.6f, FaceEast));
        b.Stroller("chauffeur.pace", Forecourt, new Vector3(29f, 0f, -6f), FaceSouth, "clerk",
            Stop("round.pace.1", Forecourt, 29f, -6f, FaceSouth), Stop("round.pace.2", Forecourt, 29f, -11.6f, FaceNorth));
        b.Stroller("maid.dining", Kitchen, new Vector3(37.4f, 0f, 24.8f), FaceNorth, "coat_woman",
            Stop("round.maid.1", Kitchen, 37.4f, 24.8f, FaceNorth), Stop("round.maid.2", Dining, 38.4f, 9f, FaceWest));

        // And a few more standing about where it was thin: the garden, the drive.
        (string Id, string Room, float X, float Z, float Yaw, string Outfit)[] more =
        [
            ("garden.pair.a", Garden, 11.6f, 39.6f, FaceEast, "guest"), ("garden.pair.b", Garden, 12.5f, 39.9f, FaceWest, "evening_dress"),
            ("garden.pair.c", Garden, 24.6f, 36.2f, FaceSouth, "guest_dark"), ("garden.pair.d", Garden, 24.9f, 37.2f, FaceNorth, "evening_dress_red"),
            ("garden.waiter", Garden, 19.4f, 35.6f, FaceSouth, "waiter"), ("drive.footman", Forecourt, 20f, -1.5f, FaceNorth, "waiter"),
        ];
        foreach ((string id, string room, float x, float z, float yaw, string outfit) in more)
        {
            b.Person(id, room, new Vector3(x, 0f, z), yaw, outfit, FigureRole.Civilian);
        }
    }
}
