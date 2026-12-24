using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The second layer of furnishing: what makes a ballroom read as a ballroom and a kitchen as a kitchen.
// Chandeliers, pictures, a bar, the band's corner, a laid table, pots and a hood, cases of wine, desks
// with things on them, a flag. Nothing here is needed to play; all of it is there to be believed.
public static partial class Embassy
{
    /// <summary>A picture in a gilt frame, flat on a wall: square, so the frame fits it exactly.</summary>
    /// <param name="centre">Its middle, on the wall's face.</param>
    /// <param name="alongX">True for a wall that runs east and west.</param>
    private static void Picture(LevelBuilder b, string id, string room, Vector3 centre, float size, bool alongX, string texture)
    {
        Vector3 half = alongX ? new Vector3(size / 2f, size / 2f, 0.025f) : new Vector3(0.025f, size / 2f, size / 2f);
        b.Prop(id, room, centre - half, centre + half, texture, size);
    }

    /// <summary>A chandelier: a brass stem from the ceiling, a ring, and four candle lamps on it. The light itself is a lamp set elsewhere.</summary>
    private static void HangChandelier(LevelBuilder b, string id, string room, float x, float z, float ceilingY)
    {
        b.Prop(id + ".stem", room, new Vector3(x - 0.04f, ceilingY - 0.5f, z - 0.04f), new Vector3(x + 0.04f, ceilingY, z + 0.04f), "brass", 0.4f);
        b.Prop(id + ".ring.x", room, new Vector3(x - 0.55f, ceilingY - 0.6f, z - 0.05f), new Vector3(x + 0.55f, ceilingY - 0.5f, z + 0.05f), "brass", 0.4f);
        b.Prop(id + ".ring.z", room, new Vector3(x - 0.05f, ceilingY - 0.6f, z - 0.55f), new Vector3(x + 0.05f, ceilingY - 0.5f, z + 0.55f), "brass", 0.4f);
        foreach ((float dx, float dz) in new[] { (-0.5f, 0f), (0.5f, 0f), (0f, -0.5f), (0f, 0.5f) })
        {
            b.Prop($"{id}.candle.{dx + dz * 2f:0.0}", room, new Vector3(x + dx - 0.04f, ceilingY - 0.5f, z + dz - 0.04f), new Vector3(x + dx + 0.04f, ceilingY - 0.36f, z + dz + 0.04f), "lamp_glow", 0.2f);
        }
    }

    /// <summary>A small thing stood on something: a box by its middle, its foot and its size.</summary>
    private static void Small(LevelBuilder b, string id, string room, float x, float z, float y, float width, float height, string texture) =>
        b.Prop(id, room, new Vector3(x - width / 2f, y, z - width / 2f), new Vector3(x + width / 2f, y + height, z + width / 2f), texture, MathF.Max(0.2f, width));

    private static void Dress(Plan plan)
    {
        LevelBuilder b = plan.Builder;
        DressParty(b);
        DressStaff(b);
        DressUpstairs(b);
        DressOutside(b);
    }

    private static void DressParty(LevelBuilder b)
    {
        // The hall: a chandelier, a long-case clock, pictures, two chairs by the pantry door, posts at the stair's foot.
        HangChandelier(b, "hall.chandelier", Hall, 22f, 4.5f, Ceiling);
        b.Prop("hall.clock", Hall, new Vector3(16.05f, 0f, 0.5f), new Vector3(16.45f, 2.2f, 1f), "wood_polished", 1f);
        Small(b, "hall.clock.face", Hall, 16.47f, 0.75f, 1.6f, 0.3f, 0.3f, "brass");
        Picture(b, "hall.picture.w", Hall, new Vector3(16.03f, 2f, 5f), 1.1f, alongX: false, "painting_portrait");
        Picture(b, "hall.picture.e", Hall, new Vector3(27.97f, 2f, 3.2f), 1.2f, alongX: false, "painting_landscape");
        Chair(b, "hall.chair.1", Hall, 27.6f, 2.6f, FaceWest);
        Chair(b, "hall.chair.2", Hall, 27.6f, 3.8f, FaceWest);
        Small(b, "hall.post.w", Hall, 19.4f, 8.7f, 0f, 0.12f, 1f, "brass");
        Small(b, "hall.post.e", Hall, 24.6f, 8.7f, 0f, 0.12f, 1f, "brass");
        Small(b, "hall.book.open", Hall, 16.55f, 5f, 0.9f, 0.4f, 0.04f, "cloth_white");

        // The cloakroom: hats on a shelf over the coats, a bell on the counter, cases left to be called for.
        b.Prop("cloak.shelf", Cloakroom, new Vector3(8.2f, 1.85f, 0.3f), new Vector3(11.6f, 1.92f, 0.9f), "wood_polished", 1f);
        for (int i = 0; i < 4; i++)
        {
            Small(b, $"cloak.hat.{i + 1}", Cloakroom, 8.7f + i * 0.8f, 0.6f, 1.92f, 0.32f, 0.14f, i % 2 == 0 ? "cloth_black" : "cloth_grey");
        }

        Small(b, "cloak.bell", Cloakroom, 13f, 3.7f, 1f, 0.12f, 0.08f, "brass");
        b.Prop("cloak.case.1", Cloakroom, new Vector3(7.2f, 0f, 0.4f), new Vector3(7.9f, 0.55f, 0.9f), "wood_polished", 0.7f);
        b.Prop("cloak.case.2", Cloakroom, new Vector3(13.6f, 0f, 0.4f), new Vector3(14.6f, 0.4f, 1f), "luggage", 0.8f);

        // The smoking room: a picture and a clock over the fire, a card table, decanters, a standing lamp.
        Picture(b, "smoking.picture", Smoking, new Vector3(6.53f, 2.3f, 9.85f), 1.2f, alongX: false, "painting_landscape");
        Small(b, "smoking.clock", Smoking, 6.3f, 9.85f, 1.5f, 0.24f, 0.26f, "brass");
        b.Prop("smoking.cards", Smoking, new Vector3(13.2f, 0f, 10.2f), new Vector3(14.2f, 0.75f, 11.2f), "cloth_green", 1f);
        Chair(b, "smoking.cards.chair.w", Smoking, 12.65f, 10.7f, FaceEast, cloth: "cloth_green");
        Chair(b, "smoking.cards.chair.e", Smoking, 14.75f, 10.7f, FaceWest, cloth: "cloth_green");
        Small(b, "smoking.decanter.1", Smoking, 13.3f, 13.35f, 1.1f, 0.14f, 0.3f, "glass");
        Small(b, "smoking.decanter.2", Smoking, 14.1f, 13.35f, 1.1f, 0.14f, 0.26f, "glass");
        Small(b, "smoking.ashtray", Smoking, 9.6f, 10f, 0.45f, 0.2f, 0.05f, "brass");
        Small(b, "smoking.lamp.pole", Smoking, 15.3f, 6.7f, 0f, 0.08f, 1.5f, "brass");
        b.Lamp("smoking.lamp.standing", Smoking, new Vector3(15.3f, 1.55f, 6.7f), Lantern, 5f);
        Picture(b, "smoking.picture.s", Smoking, new Vector3(9.5f, 2f, 13.67f), 1.1f, alongX: true, "painting_still");

        // The dining room: chandeliers, the table laid, candlesticks down it, the sideboard dressed, pictures.
        HangChandelier(b, "dining.chandelier.n", Dining, 35.5f, 4f, Ceiling);
        HangChandelier(b, "dining.chandelier.s", Dining, 35.5f, 10f, Ceiling);
        for (int i = 0; i < 4; i++)
        {
            float z = 3.6f + i * 2.2f;
            Small(b, $"dining.plate.w{i + 1}", Dining, 34.65f, z, 0.8f, 0.44f, 0.015f, "place_setting");
            Small(b, $"dining.plate.e{i + 1}", Dining, 36.35f, z, 0.8f, 0.44f, 0.015f, "place_setting");
        }

        foreach (float z in (float[])[4.7f, 6.9f, 9.1f])
        {
            Small(b, $"dining.candlestick.{z:0}", Dining, 35.5f, z, 0.8f, 0.07f, 0.36f, "brass");
        }

        Small(b, "dining.bottle.1", Dining, 35.2f, 5.8f, 0.8f, 0.09f, 0.3f, "glass");
        Small(b, "dining.bottle.2", Dining, 35.8f, 8f, 0.8f, 0.09f, 0.3f, "glass");
        Small(b, "dining.tureen.1", Dining, 34.2f, 0.42f, 1f, 0.4f, 0.24f, "brass");
        Small(b, "dining.tureen.2", Dining, 36.8f, 0.42f, 1f, 0.4f, 0.24f, "brass");
        Picture(b, "dining.picture.n", Dining, new Vector3(31.03f, 2f, 2.2f), 1.2f, alongX: false, "painting_still");
        Picture(b, "dining.picture.s", Dining, new Vector3(31.03f, 2f, 10.8f), 1.2f, alongX: false, "painting_landscape");

        // The ballroom: chandeliers, more chairs along the north wall, a bar at the east end, the band's
        // corner filled out, the buffet dressed, pictures.
        HangChandelier(b, "ballroom.chandelier.w", Ballroom, 11.5f, 20.7f, Ceiling);
        HangChandelier(b, "ballroom.chandelier.e", Ballroom, 22.5f, 20.7f, Ceiling);
        for (int i = 0; i < 4; i++)
        {
            Chair(b, $"ballroom.chair.w{i + 1}", Ballroom, 10.5f + i * 1.13f, 15.25f, FaceSouth);
        }

        b.Prop("ballroom.bar", Ballroom, new Vector3(26.5f, 0f, 16.3f), new Vector3(27.05f, 1.05f, 19.7f), "wood_polished", 1.1f);
        b.Prop("ballroom.bar.shelf", Ballroom, new Vector3(27.72f, 0.9f, 16.3f), new Vector3(27.96f, 2.1f, 19.7f), "wine_rack", 1.2f);
        for (int i = 0; i < 4; i++)
        {
            Small(b, $"ballroom.bar.bottle.{i + 1}", Ballroom, 26.78f, 16.8f + i * 0.8f, 1.05f, 0.09f, 0.28f, "glass");
        }

        // A double bass leant in the corner, a cello against its player's knee, and two music stands.
        b.Prop("ballroom.bass", Ballroom, new Vector3(6.2f, Dais, 20.3f), new Vector3(6.75f, Dais + 1.15f, 20.65f), "wood_polished", 0.9f, 12f);
        b.Prop("ballroom.bass.neck", Ballroom, new Vector3(6.4f, Dais + 1.15f, 20.42f), new Vector3(6.5f, Dais + 1.85f, 20.52f), "cloth_black", 0.4f, 12f);
        b.Prop("ballroom.cello", Ballroom, new Vector3(8.05f, Dais, 23.45f), new Vector3(8.4f, Dais + 0.8f, 23.7f), "wood_polished", 0.7f, -20f);
        b.Prop("ballroom.cello.neck", Ballroom, new Vector3(8.19f, Dais + 0.8f, 23.54f), new Vector3(8.26f, Dais + 1.3f, 23.61f), "cloth_black", 0.3f);
        foreach ((string id, float x, float z) in new[] { ("1", 8.95f, 21.3f), ("2", 8.7f, 22.7f) })
        {
            Small(b, $"ballroom.stand.{id}.post", Ballroom, x, z, Dais, 0.05f, 1.15f, "brass");
            b.Prop($"ballroom.stand.{id}.desk", Ballroom, new Vector3(x - 0.03f, Dais + 1.1f, z - 0.2f), new Vector3(x + 0.03f, Dais + 1.4f, z + 0.2f), "cloth_white", 0.4f);
        }

        Chair(b, "ballroom.cello.chair", Ballroom, 7.7f, 23.2f, FaceEast, Dais, "cloth_black");
        foreach ((string id, float x) in new[] { ("1", 19.5f), ("2", 21f), ("3", 24.2f) })
        {
            Small(b, $"ballroom.tureen.{id}", Ballroom, x, 26.2f, 0.9f, 0.42f, 0.22f, "brass");
        }

        Small(b, "ballroom.cake.base", Ballroom, 22.6f, 26.2f, 0.9f, 0.5f, 0.16f, "cloth_white");
        Small(b, "ballroom.cake.top", Ballroom, 22.6f, 26.2f, 1.06f, 0.3f, 0.14f, "cloth_red");
        Small(b, "ballroom.buffet.bottle.1", Ballroom, 25.3f, 26.15f, 0.9f, 0.09f, 0.3f, "glass");
        Small(b, "ballroom.buffet.bottle.2", Ballroom, 25.7f, 26.25f, 0.9f, 0.09f, 0.3f, "glass");
        Picture(b, "ballroom.picture.w1", Ballroom, new Vector3(6.03f, 2.1f, 22f), 1.3f, alongX: false, "painting_portrait");
        Picture(b, "ballroom.picture.w2", Ballroom, new Vector3(6.03f, 2.1f, 24.2f), 1.3f, alongX: false, "painting_still");
        Picture(b, "ballroom.picture.n", Ballroom, new Vector3(8f, 2.1f, 14.73f), 1.3f, alongX: true, "painting_landscape");
        Picture(b, "ballroom.picture.e", Ballroom, new Vector3(27.97f, 2.1f, 24f), 1.3f, alongX: false, "painting_landscape");
    }

    private static void DressStaff(LevelBuilder b)
    {
        // The pantry: a table of trays by the back stair.
        b.Prop("pantry.table", Pantry, new Vector3(28.35f, 0f, 7f), new Vector3(28.8f, 0.85f, 8.2f), "wood_polished", 0.9f);
        Small(b, "pantry.tray", Pantry, 28.58f, 7.6f, 0.85f, 0.36f, 0.03f, "brass");

        // The service corridor: jackets on pegs, baskets of linen.
        b.Prop("corridor.jackets", ServiceCorridor, new Vector3(30.52f, 1f, 24.4f), new Vector3(30.68f, 1.8f, 26.2f), "cloth_white", 0.8f);
        b.Prop("corridor.basket.1", ServiceCorridor, new Vector3(30.1f, 0f, 14.6f), new Vector3(30.6f, 0.6f, 15.4f), "crate_wood", 0.7f);
        b.Prop("corridor.basket.2", ServiceCorridor, new Vector3(28.4f, 0f, 17f), new Vector3(28.9f, 0.5f, 17.7f), "crate_wood", 0.7f);

        // The kitchen: a hood over the ranges and pots on them, a second worktop, a rack of pans over
        // the table, things on the table, vegetables by the garden door, an icebox.
        b.Prop("kitchen.hood", Kitchen, new Vector3(39.1f, 1.95f, 14.6f), new Vector3(39.95f, 2.45f, 20.4f), "metal_panel", 1.2f);
        foreach (float z in (float[])[15.6f, 17.3f, 19.4f])
        {
            Small(b, $"kitchen.pot.{z:0}", Kitchen, 39.5f, z, 0.95f, 0.34f, 0.26f, "brass");
        }

        b.Prop("kitchen.worktop", Kitchen, new Vector3(32.2f, 0f, 14.05f), new Vector3(34.6f, 0.9f, 14.7f), "metal_panel", 1f);
        Small(b, "kitchen.worktop.bowl", Kitchen, 33f, 14.4f, 0.9f, 0.36f, 0.16f, "brass");
        b.Prop("kitchen.rack", Kitchen, new Vector3(34.6f, 2.15f, 18.6f), new Vector3(36.4f, 2.2f, 21.4f), "door_frame", 1f);
        for (int i = 0; i < 4; i++)
        {
            Small(b, $"kitchen.pan.{i + 1}", Kitchen, 34.9f + i * 0.4f, 19.2f + i * 0.5f, 1.85f, 0.26f, 0.3f, "brass");
        }

        Small(b, "kitchen.loaf", Kitchen, 35f, 18.6f, 0.9f, 0.4f, 0.14f, "crate_wood");
        Small(b, "kitchen.platter", Kitchen, 36f, 20.4f, 0.9f, 0.5f, 0.05f, "brass");
        Small(b, "kitchen.bottle", Kitchen, 35.6f, 21.6f, 0.9f, 0.09f, 0.3f, "glass");
        b.Crate("kitchen.veg.1", Kitchen, new Vector3(33f, 0f, 25.8f), new Vector3(34.2f, 0.6f, 26.5f));
        b.Crate("kitchen.veg.2", Kitchen, new Vector3(37.3f, 0f, 25.8f), new Vector3(38.3f, 0.5f, 26.5f));
        b.Prop("kitchen.icebox", Kitchen, new Vector3(39.1f, 0f, 24.9f), new Vector3(39.9f, 1.9f, 26.4f), "metal_panel", 1f);

        // The cellar: cases stacked by the door, a barrel in the corner, coal at the stair's foot.
        b.Crate("cellar.cases.1", WineCellar, new Vector3(38.6f, CellarY, 20.2f), new Vector3(39.8f, CellarY + 0.8f, 21.6f));
        b.Crate("cellar.cases.2", WineCellar, new Vector3(38.7f, CellarY + 0.8f, 20.5f), new Vector3(39.7f, CellarY + 1.4f, 21.4f));
        b.Prop("cellar.barrel", WineCellar, new Vector3(31.2f, CellarY, 14.2f), new Vector3(32f, CellarY + 1f, 14.9f), "crate_wood", 0.9f);
        b.Prop("cellar.coal", "svc.cellar.foot", new Vector3(40.4f, CellarY, 14.1f), new Vector3(41.4f, CellarY + 0.7f, 14.7f), "coal", 0.8f);
        b.Crate("lane.crates", Lane, new Vector3(46.6f, CellarY, 6.4f), new Vector3(47.8f, CellarY + 1f, 7.6f));
        b.Lamp("lane.lamp.south", Lane, new Vector3(47.7f, CellarY + 2.6f, 28.6f), Lantern, 6f);
    }

    private static void DressUpstairs(LevelBuilder b)
    {
        // The study: his desk in use, a cabinet, a chair to read in, pictures either side of the door.
        b.Prop("study.blotter", Study, new Vector3(12.9f, UpperY + 0.85f, 11.65f), new Vector3(13.9f, UpperY + 0.87f, 12.35f), "cloth_green", 0.8f);
        Small(b, "study.papers", Study, 14.3f, 12f, UpperY + 0.85f, 0.32f, 0.04f, "cloth_white");
        Small(b, "study.inkstand", Study, 12.4f, 12f, UpperY + 0.85f, 0.2f, 0.1f, "brass");
        b.Prop("study.cabinet", Study, new Vector3(6.1f, UpperY, 9.6f), new Vector3(6.7f, UpperY + 1.4f, 10.8f), "filing_cabinet", 0.7f);
        Chair(b, "study.armchair", Study, 17.2f, 15.6f, FaceWest, UpperY, "cloth_green");
        b.Prop("study.sidetable", Study, new Vector3(17.6f, UpperY, 14.2f), new Vector3(18.2f, UpperY + 0.6f, 14.8f), "wood_polished", 0.7f);
        Small(b, "study.sidetable.glass", Study, 17.9f, 14.5f, UpperY + 0.6f, 0.1f, 0.24f, "glass");
        Picture(b, "study.picture.w", Study, new Vector3(8.6f, UpperY + 1.9f, 16.97f), 1.1f, alongX: true, "painting_portrait");
        Picture(b, "study.picture.e", Study, new Vector3(15.4f, UpperY + 1.9f, 16.97f), 1.1f, alongX: true, "painting_landscape");

        // The office: the flag behind his desk, the desk in use, a pair of chairs for visitors, a picture.
        Small(b, "office.flag.pole", Office, 33.3f, 6.6f, UpperY, 0.07f, 2.5f, "brass");
        b.Prop("office.flag", Office, new Vector3(33.34f, UpperY + 1.5f, 6.57f), new Vector3(34.24f, UpperY + 2.4f, 6.62f), "flag_house", 0.9f);
        b.Prop("office.blotter", Office, new Vector3(35.9f, UpperY + 0.85f, 9f), new Vector3(36.8f, UpperY + 0.87f, 9.7f), "cloth_green", 0.8f);
        Small(b, "office.papers", Office, 34.5f, 9.3f, UpperY + 0.85f, 0.32f, 0.05f, "cloth_white");
        Small(b, "office.inkstand", Office, 36.9f, 9.3f, UpperY + 0.85f, 0.2f, 0.1f, "brass");
        Chair(b, "office.visitor.1", Office, 34.8f, 11.2f, FaceNorth, UpperY, "cloth_green");
        Chair(b, "office.visitor.2", Office, 36.4f, 11.2f, FaceNorth, UpperY, "cloth_green");
        Picture(b, "office.picture", Office, new Vector3(37f, UpperY + 2f, 6.33f), 1.2f, alongX: true, "painting_portrait");
        Picture(b, "office.picture.e", Office, new Vector3(39.97f, UpperY + 2f, 13.5f), 1.2f, alongX: false, "painting_landscape");

        // The gallery: pictures down both walls, two console tables, a tub at the east end.
        (float X, bool North, string Texture)[] hung =
        [
            (8f, true, "painting_landscape"), (15.5f, true, "painting_still"), (18.4f, true, "painting_portrait"), (30f, true, "painting_landscape"),
            (32.6f, true, "painting_still"), (38f, true, "painting_portrait"), (14f, false, "painting_portrait"), (18f, false, "painting_landscape"),
            (26f, false, "painting_still"), (31f, false, "painting_portrait"), (35.5f, false, "painting_landscape"),
        ];
        foreach ((float x, bool north, string texture) in hung)
        {
            Picture(b, $"gallery.picture.{(north ? "n" : "s")}{x:0}", Gallery, new Vector3(x, UpperY + 1.9f, north ? 17.33f : 19.97f), 1f, alongX: true, texture);
        }

        foreach ((string id, float x) in new[] { ("w", 16f), ("e", 28.5f) })
        {
            b.Prop($"gallery.console.{id}", Gallery, new Vector3(x - 0.6f, UpperY, 19.55f), new Vector3(x + 0.6f, UpperY + 0.85f, 19.95f), "wood_polished", 0.9f);
            Small(b, $"gallery.vase.{id}", Gallery, x, 19.75f, UpperY + 0.85f, 0.2f, 0.34f, "brass");
        }

        b.Prop("gallery.tub", Gallery, new Vector3(39.2f, UpperY, 19.3f), new Vector3(39.8f, UpperY + 1.4f, 19.9f), "hedge", 0.9f);
        b.Prop("landing.tub.w", Landing, new Vector3(19.7f, UpperY, 16.3f), new Vector3(20.3f, UpperY + 1.4f, 16.9f), "hedge", 0.9f);
        b.Prop("landing.tub.e", Landing, new Vector3(23.7f, UpperY, 16.3f), new Vector3(24.3f, UpperY + 1.4f, 16.9f), "hedge", 0.9f);
        b.Prop("pass.console", "up.pass", new Vector3(25.6f, UpperY, 6.4f), new Vector3(27.1f, UpperY + 0.85f, 6.85f), "wood_polished", 0.9f);
        Small(b, "pass.vase", "up.pass", 26.35f, 6.6f, UpperY + 0.85f, 0.2f, 0.3f, "brass");
        Picture(b, "pass.picture", "up.pass", new Vector3(24.73f, UpperY + 1.9f, 11.5f), 1.1f, alongX: false, "painting_still");

        // The guest rooms: bedside tables, a dressing table with its glass, cases, a chair by the balcony door.
        b.Prop("guest.1.bedside", "up.guest.1", new Vector3(8.7f, UpperY, 24.4f), new Vector3(9.3f, UpperY + 0.6f, 25f), "wood_polished", 0.7f);
        b.Prop("guest.1.dresser", "up.guest.1", new Vector3(9.8f, UpperY, 24.6f), new Vector3(11.4f, UpperY + 0.8f, 25.1f), "wood_polished", 0.9f);
        b.Prop("guest.1.glass", "up.guest.1", new Vector3(10.1f, UpperY + 0.8f, 25.12f), new Vector3(11.1f, UpperY + 1.8f, 25.17f), "glass", 1f);
        b.Prop("guest.1.case", "up.guest.1", new Vector3(6.4f, UpperY, 20.6f), new Vector3(7.2f, UpperY + 0.5f, 21.1f), "wood_polished", 0.7f);
        Picture(b, "guest.1.picture", "up.guest.1", new Vector3(6.03f, UpperY + 1.9f, 23.6f), 1f, alongX: false, "painting_landscape");
        b.Prop("guest.2.bedside", GuestRoom, new Vector3(19f, UpperY, 24.4f), new Vector3(19.6f, UpperY + 0.6f, 25f), "wood_polished", 0.7f);
        Chair(b, "guest.2.chair", GuestRoom, 25.6f, 24.3f, FaceWest, UpperY, "cloth_green");
        b.Prop("guest.2.case", GuestRoom, new Vector3(20.2f, UpperY, 20.6f), new Vector3(21f, UpperY + 0.5f, 21.1f), "wood_polished", 0.7f);
        Picture(b, "guest.2.picture", GuestRoom, new Vector3(16.33f, UpperY + 1.9f, 21.6f), 1f, alongX: false, "painting_still");
        b.Prop("balcony.urn.e", Balcony, new Vector3(26.2f, UpperY, 25.7f), new Vector3(26.8f, UpperY + 0.9f, 26.3f), "wall_stone", 0.8f);
    }

    /// <summary>A motor car on the drive, nose to the house: a long dark body, a glazed cabin, four wheels and two lamps.</summary>
    private static void Car(LevelBuilder b, string id, float x, float z, string paint)
    {
        b.Prop($"car.{id}", Forecourt, new Vector3(x, 0.28f, z), new Vector3(x + 1.9f, 0.95f, z + 4.7f), paint, 1.5f);
        b.Prop($"car.{id}.cab", Forecourt, new Vector3(x + 0.12f, 0.95f, z + 1.1f), new Vector3(x + 1.78f, 1.5f, z + 3.3f), "glass", 1f);
        b.Prop($"car.{id}.roof", Forecourt, new Vector3(x + 0.08f, 1.5f, z + 1.05f), new Vector3(x + 1.82f, 1.58f, z + 3.35f), paint, 1.5f);
        foreach ((string wheel, float wx, float wz) in new[] { ("fl", -0.04f, 3.5f), ("fr", 1.64f, 3.5f), ("rl", -0.04f, 0.5f), ("rr", 1.64f, 0.5f) })
        {
            b.Prop($"car.{id}.wheel.{wheel}", Forecourt, new Vector3(x + wx, 0f, z + wz), new Vector3(x + wx + 0.3f, 0.62f, z + wz + 0.7f), "cloth_black", 0.6f);
        }

        Small(b, $"car.{id}.lamp.l", Forecourt, x + 0.35f, z + 4.72f, 0.6f, 0.2f, 0.2f, "lamp_glow");
        Small(b, $"car.{id}.lamp.r", Forecourt, x + 1.55f, z + 4.72f, 0.6f, 0.2f, 0.2f, "lamp_glow");
    }

    private static void DressOutside(LevelBuilder b)
    {
        // The drive: five cars drawn up either side, the house's flag over the door, urns by the gate.
        Car(b, "1", 8.2f, -11.4f, "cloth_black");
        Car(b, "2", 11.6f, -11.6f, "hull_plate");
        Car(b, "3", 15f, -11.3f, "cloth_black");
        Car(b, "4", 30.6f, -11.5f, "cloth_black");
        Car(b, "5", 34.2f, -11.3f, "cloth_red");
        b.Scenery("portico.flagpole", Forecourt, new Vector3(21.96f, GardenWall + 0.45f, -2.3f), new Vector3(22.04f, GardenWall + 3f, -2.22f), "brass", 0.4f);
        b.Scenery("portico.flag", Forecourt, new Vector3(22.04f, GardenWall + 1.9f, -2.28f), new Vector3(23.14f, GardenWall + 3f, -2.24f), "flag_house", 1.1f);
        b.Prop("forecourt.urn.w", Forecourt, new Vector3(18.6f, 0f, -12.8f), new Vector3(19.2f, 1f, -12.2f), "wall_stone", 0.8f);
        b.Prop("forecourt.urn.e", Forecourt, new Vector3(24.8f, 0f, -12.8f), new Vector3(25.4f, 1f, -12.2f), "wall_stone", 0.8f);
        b.Prop("portico.tub.w", Forecourt, new Vector3(19.3f, 0f, -1.1f), new Vector3(19.9f, 1.3f, -0.5f), "hedge", 0.9f);
        b.Prop("portico.tub.e", Forecourt, new Vector3(24.1f, 0f, -1.1f), new Vector3(24.7f, 1.3f, -0.5f), "hedge", 0.9f);

        // The terrace: a third table, and lamps on standards at its corners.
        b.Prop("terrace.table.far", Terrace, new Vector3(24.4f, 0f, 29.8f), new Vector3(25.2f, 0.75f, 30.6f), "cloth_white", 0.8f);
        Chair(b, "terrace.chair.5", Terrace, 23.7f, 30.2f, FaceEast, cloth: "cloth_white");
        Chair(b, "terrace.chair.6", Terrace, 25.9f, 30.2f, FaceWest, cloth: "cloth_white");
        foreach ((string id, string room, float x, float z) in new[] { ("1", TerraceWest, 8.9f, 29.5f), ("2", Terrace, 20f, 30f), ("3", Terrace, 24.8f, 30.2f) })
        {
            Small(b, $"terrace.glass.{id}", room, x, z, 0.75f, 0.09f, 0.22f, "glass");
        }

        // The garden: beds round the fountain, a statue, a small pavilion with a seat in it, more trees.
        foreach ((string id, float x0, float z0, float x1, float z1) in new[] { ("n", 15.4f, 36.4f, 18.6f, 37f), ("s", 15.4f, 41f, 18.6f, 41.6f), ("w", 13.8f, 37.6f, 14.4f, 40.4f), ("e", 19.6f, 37.6f, 20.2f, 40.4f) })
        {
            b.Prop($"garden.bed.{id}", Garden, new Vector3(x0, 0f, z0), new Vector3(x1, 0.45f, z1), "hedge", 0.9f);
        }

        b.Prop("garden.statue.plinth", "garden.east", new Vector3(33.1f, 0f, 37.2f), new Vector3(33.9f, 1f, 38f), "wall_stone", 0.8f);
        b.Prop("garden.statue.figure", "garden.east", new Vector3(33.3f, 1f, 37.4f), new Vector3(33.7f, 2.2f, 37.8f), "ceiling_plaster", 0.8f);
        Small(b, "garden.statue.head", "garden.east", 33.5f, 37.6f, 2.2f, 0.26f, 0.28f, "ceiling_plaster");
        foreach ((string id, float x, float z) in new[] { ("nw", 35.6f, 41.2f), ("ne", 38.8f, 41.2f), ("sw", 35.6f, 44.6f), ("se", 38.8f, 44.6f) })
        {
            Small(b, $"pavilion.post.{id}", "garden.east", x, z, 0f, 0.16f, 2.5f, "ceiling_plaster");
        }

        b.Scenery("pavilion.roof", "garden.east", new Vector3(35.3f, 2.5f, 40.9f), new Vector3(39.1f, 2.75f, 44.9f), "ceiling_plaster", 1.5f);
        Chair(b, "pavilion.seat.1", "garden.east", 36.7f, 44.2f, FaceNorth, cloth: "wood_polished");
        Chair(b, "pavilion.seat.2", "garden.east", 37.7f, 44.2f, FaceNorth, cloth: "wood_polished");
        b.Lamp("pavilion.lamp", "garden.east", new Vector3(37.2f, 2.3f, 42.9f), Lantern, 5f);
        foreach ((string id, string room, float x, float z) in new[] { ("far.w", Garden, 12.4f, 45.2f), ("far.e", Garden, 24.5f, 45.2f), ("east", "garden.east", 31f, 45.1f) })
        {
            b.Prop($"garden.tree.{id}", room, new Vector3(x - 0.2f, 0f, z - 0.2f), new Vector3(x + 0.2f, 2.2f, z + 0.2f), "timber_wall", 0.8f);
                        b.Scenery($"garden.tree.{id}.crown", room, new Vector3(x - 1.3f, 2f, z - 1.3f), new Vector3(x + 1.3f, 3.5f, z + 1.3f), "hedge", 1.6f);
            b.Scenery($"garden.tree.{id}.top", room, new Vector3(x - 0.8f, 3.5f, z - 0.8f), new Vector3(x + 0.8f, 4.7f, z + 0.8f), "hedge", 1.6f);
        }
    }
}
