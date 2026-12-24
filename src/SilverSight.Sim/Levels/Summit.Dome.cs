using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The dome: a square concrete base with an eight-sided room in it, a white twelve-sided drum on the
// base and a stepped white cap on that with a dark slit up its north side; the telescope on its pier
// inside; and a gallery either side of the door for the marksmen.
public static partial class Summit
{
    /// <summary>The height of the galleries' floor.</summary>
    public const float GalleryY = SummitY + WallTop;

    /// <summary>The middle of the dome in plan, and the radius of its drum.</summary>
    public static Vector2 DomeAt => new((DomeBox.X0 + DomeBox.X1) / 2f, (DomeBox.Z0 + DomeBox.Z1) / 2f);

    /// <inheritdoc cref="DomeAt"/>
    public const float DomeRadius = 10.6f;

    /// <summary>How many flat sides the drum and the cap have.</summary>
    public const int DomeSides = 12;

    private const float DomeCut = 6.5f, DomeHigh = 7.4f;

    private static readonly (float X0, float Z0, float X1, float Z1)[] GalleryBoxes = [(22.7f, 119f, 30f, 122.7f), (38f, 119f, 45.3f, 122.7f)];

    // Locked with no reader: the mission lets it go when the dish is down (MissionDef.Unlocks).
    private static readonly DoorDef DomeLeaf = new(DoorKind.Slide, "door_blast", OpenSeconds: 0.9f, HoldSeconds: 0f, Locked: true);

    private static void BuildDome(Site s)
    {
        LevelBuilder b = s.Builder;
        (float x0, float z0, float x1, float z1) = DomeBox;
        float y = SummitY;

        // Eight sides: the square of the base with its corners cut.
        b.Room(new RoomDef
        {
            Id = Dome,
            Outline =
            [
                new(x0 + DomeCut, z0), new(x1 - DomeCut, z0), new(x1, z0 + DomeCut), new(x1, z1 - DomeCut),
                new(x1 - DomeCut, z1), new(x0 + DomeCut, z1), new(x0, z1 - DomeCut), new(x0, z0 + DomeCut),
            ],
            FloorY = y,
            CeilingY = y + DomeHigh,
            FloorAnchor = new Vector2(x0, z0),
            Look = DomeLook,
            Ambient = new Vector3(0.15f, 0.16f, 0.19f),
            TextureMetres = 2.5f,
        });
        Enter(s, Dome, Dome, DomeDoor, DomeLeaf, 1.7f, 2.3f);

        // The telescope: a pier, a fork on it, and the tube in four lengths climbing towards the slit.
        float cx = DomeAt.X, cz = DomeAt.Y;
        b.Prop("dome.pier", Dome, new Vector3(cx - 1.3f, y, cz - 1.3f), new Vector3(cx + 1.3f, y + 1.7f, cz + 1.3f), "concrete_wall", 1.5f);
        b.Scenery("dome.fork.west", Dome, new Vector3(cx - 1.15f, y + 1.7f, cz - 0.4f), new Vector3(cx - 0.85f, y + 4.2f, cz + 0.4f), "hull_rust", 1.5f);
        b.Scenery("dome.fork.east", Dome, new Vector3(cx + 0.85f, y + 1.7f, cz - 0.4f), new Vector3(cx + 1.15f, y + 4.2f, cz + 0.4f), "hull_rust", 1.5f);
        for (int i = 0; i < 5; i++)
        {
            // From the eyepiece, low at the south, to the mouth, high at the north.
            float south = cz + 3.2f - i * 1.5f, low = y + 1.9f + i * 0.75f, half = 0.62f + (i >= 3 ? 0.12f : 0f);
            b.Scenery($"dome.tube.{i + 1}", Dome, new Vector3(cx - half, low, south - 1.5f), new Vector3(cx + half, low + 1.3f + (i >= 3 ? 0.2f : 0f), south), i == 4 ? "hull_plate" : "dome_white", 1.5f);
        }

        b.Scenery("dome.tube.eye", Dome, new Vector3(cx - 0.25f, y + 1.6f, cz + 3.2f), new Vector3(cx + 0.25f, y + 2.5f, cz + 3.7f), "gun_steel", 1f);
        b.Scenery("dome.tube.finder", Dome, new Vector3(cx + 0.66f, y + 3.6f, cz - 2.4f), new Vector3(cx + 0.9f, y + 3.84f, cz + 0.6f), "gun_black", 1f);

        // The slit, from inside: a dark strip across the ceiling from over the telescope to the north
        // wall and down it to the door's head.
        b.Scenery("dome.slit.roof", Dome, new Vector3(cx - 1.1f, y + DomeHigh - 0.06f, z0 + 0.05f), new Vector3(cx + 1.1f, y + DomeHigh - 0.01f, cz + 1f), "window_dark", 2f);
        b.Scenery("dome.slit.wall", Dome, new Vector3(cx - 1.1f, y + 2.7f, z0 + 0.02f), new Vector3(cx + 1.1f, y + DomeHigh, z0 + 0.07f), "window_dark", 2f);

        // Consoles along the east wall, racks along the west, cover for her last men, and at the back her desk.
        b.Prop("dome.consoles", Dome, new Vector3(x1 - 1.4f, y, cz - 4f), new Vector3(x1 - 0.2f, y + 1.2f, cz + 4f), "console", 1.2f);
        b.Scenery("dome.screens", Dome, new Vector3(x1 - 0.12f, y + 1.3f, cz - 4f), new Vector3(x1 - 0.05f, y + 2.2f, cz + 4f), "monitors", 1.2f);
        b.Prop("dome.racks", Dome, new Vector3(x0 + 0.2f, y, cz - 4f), new Vector3(x0 + 1f, y + 1.9f, cz + 4f), "card_index", 1.2f);
        b.Prop("dome.cover.west", Dome, new Vector3(cx - 6f, y, z0 + 5.6f), new Vector3(cx - 2.6f, y + 1.05f, z0 + 6.4f), "crate_metal", 1f);
        b.Prop("dome.cover.east", Dome, new Vector3(cx + 2.6f, y, z0 + 5.6f), new Vector3(cx + 6f, y + 1.05f, z0 + 6.4f), "crate_metal", 1f);
        b.Prop("dome.steps", Dome, new Vector3(cx + 1.6f, y, cz + 1.6f), new Vector3(cx + 2.8f, y + 0.9f, cz + 3.4f), "grating", 1f);
        b.Prop("dome.desk", Dome, new Vector3(cx - 1.6f, y, z1 - 3.4f), new Vector3(cx + 1.6f, y + 0.8f, z1 - 2.3f), "wood_polished", 1f);
        b.Item(Letter, Dome, new Vector3(cx + 1.1f, y + 0.86f, z1 - 2.8f), ItemKind.Quest);
        b.Lamp("dome.lamp.front", Dome, new Vector3(cx, y + DomeHigh - 0.4f, z0 + 4f), new Vector3(1.5f, 1.55f, 1.65f), 17f);
        b.Lamp("dome.lamp.back", Dome, new Vector3(cx, y + DomeHigh - 0.4f, z1 - 5f), WarmLamp * 1.4f, 15f);
        b.Lamp("dome.lamp.desk", Dome, new Vector3(cx - 1f, y + 1.5f, z1 - 2.8f), WarmLamp, 5f);

        BuildDomeShell(s);
        BuildGalleries(s);
    }

    /// <summary>
    /// What stands above the base, only looked at: a drum and a cap of flat panels set round a circle,
    /// each ring of the cap smaller than the one below as a dome's is, and the slit up the north side.
    /// </summary>
    private static void BuildDomeShell(Site s)
    {
        LevelBuilder b = s.Builder;
        string front = s.At(DomeAt.X, DomeBox.Z0 - 6f, "dome.front");
        float foot = SummitY + WallTop;

        // The base's roof, which the drum stands on, under snow.
        b.Scenery("dome.base.roof", front, new Vector3(DomeBox.X0 - Wall, foot - 0.02f, DomeBox.Z0 - Wall), new Vector3(DomeBox.X1 + Wall, foot + 0.2f, DomeBox.Z1 + Wall), "snow_fresh", 3f);
        b.Scenery("dome.base.band", front, new Vector3(DomeBox.X0 - Wall - 0.06f, foot - 0.5f, DomeBox.Z0 - Wall - 0.06f), new Vector3(DomeBox.X1 + Wall + 0.06f, foot, DomeBox.Z1 + Wall + 0.06f), "hull_plate", 3f);

        // Rings, as height above the base's roof and radius: the drum, then the cap closing in.
        (float Low, float High, float Radius, string Texture)[] rings =
        [
            (0.2f, 2.6f, DomeRadius, "dome_white"), (2.6f, 4.6f, DomeRadius - 0.25f, "dome_white"), (4.6f, 6.5f, DomeRadius - 1.2f, "dome_white"),
            (6.5f, 8.2f, DomeRadius - 2.8f, "dome_white"), (8.2f, 9.5f, DomeRadius - 5f, "dome_white"), (9.5f, 10.3f, DomeRadius - 7.6f, "dome_white"),
        ];
        for (int ring = 0; ring < rings.Length; ring++)
        {
            (float low, float high, float radius, string texture) = rings[ring];
            Ring(b, $"dome.ring.{ring + 1}", front, foot + low, foot + high, radius, texture, DomeAt, DomeSides);

            // The slit: dark, a little proud of each ring, up the north side and over the top.
            float proud = radius * MathF.Cos(MathF.PI / DomeSides) + 0.1f;
            b.Scenery($"dome.slit.{ring + 1}", front, new Vector3(DomeAt.X - 1.15f, foot + low + (ring == 0 ? 1.2f : 0f), DomeAt.Y - proud), new Vector3(DomeAt.X + 1.15f, foot + high + 0.06f, DomeAt.Y - proud + 0.5f), "window_dark", 2f);
        }

        // The base is not a blank block: a row of small lit windows high on the sides you pass, and a rail round its roof.
        string east = s.At(DomeBox.X1 + Wall + 0.6f, DomeAt.Y, "dome.base.east");
        foreach (float z in (float[])[DomeBox.Z0 + 3f, DomeAt.Y - 0.6f, DomeBox.Z1 - 4.2f])
        {
            b.Scenery($"dome.window.east.{z:0}", east, new Vector3(DomeBox.X1 + Wall, SummitY + 3.4f, z), new Vector3(DomeBox.X1 + Wall + 0.06f, SummitY + 4.3f, z + 1.2f), "window_lit", 1.2f);
        }

        b.Scenery("dome.base.rail.east", east, new Vector3(DomeBox.X1 + Wall - 0.06f, foot + 0.2f, DomeBox.Z0 - Wall), new Vector3(DomeBox.X1 + Wall, foot + 1.2f, DomeBox.Z1 + Wall), "railing", 1.1f);
        b.Scenery("dome.base.rail.north", front, new Vector3(DomeBox.X0 - Wall, foot + 0.2f, DomeBox.Z0 - Wall), new Vector3(DomeBox.X1 + Wall, foot + 1.2f, DomeBox.Z0 - Wall + 0.06f), "railing", 1.1f);
        b.Scenery("dome.slit.top", front, new Vector3(DomeAt.X - 1.15f, foot + 10.3f, DomeAt.Y - 3.2f), new Vector3(DomeAt.X + 1.15f, foot + 10.42f, DomeAt.Y + 1f), "window_dark", 2f);
        b.Lamp("dome.door.lamp", s.At(DomeAt.X, DomeBox.Z0 - Wall - 0.6f, "dome.door.lamp"), new Vector3(DomeAt.X, SummitY + 3.1f, DomeBox.Z0 - Wall - 0.25f), new Vector3(1.2f, 0.3f, 0.25f), 6f);
    }

    /// <summary>One ring of flat panels round the dome's middle: twelve, each turned to face out.</summary>
    private static void Ring(LevelBuilder b, string id, string room, float low, float high, float radius, string texture, Vector2 centre, int sides)
    {
        float apothem = radius * MathF.Cos(MathF.PI / sides), half = radius * MathF.Sin(MathF.PI / sides) + 0.03f;
        for (int i = 0; i < sides; i++)
        {
            // A panel's length runs along its own X; turned by ninety degrees less its bearing, its
            // thickness then lies along the line out from the middle (PropShape.Turn).
            float bearing = MathF.Tau * (i + 0.5f) / sides;
            Vector2 at = centre + new Vector2(MathF.Cos(bearing), MathF.Sin(bearing)) * (apothem - 0.12f);
            b.Scenery($"{id}.{i + 1}", room, new Vector3(at.X - half, low, at.Y - 0.12f), new Vector3(at.X + half, high, at.Y + 0.12f), texture, 2.2f, 90f - bearing * 180f / MathF.PI);
        }
    }

    /// <summary>The galleries: open to the sky on top of their blocks and joined to the ground round them, so sight and shot pass. Nobody climbs to them.</summary>
    private static void BuildGalleries(Site s)
    {
        LevelBuilder b = s.Builder;
        for (int i = 0; i < GalleryBoxes.Length; i++)
        {
            (float x0, float z0, float x1, float z1) = GalleryBoxes[i];
            string room = b.Box(Galleries[i], x0, z0, x1, z1, GalleryY, GalleryY + 0.3f, new RoomLook("concrete_wall", "grating", "grating"), Open);
            foreach (string ground in s.Around(x0, z0, x1, z1))
            {
                b.Link(ground, room);
            }

            // A parapet along the front and the outer end, low enough to shoot over.
            b.Prop(Galleries[i] + ".parapet", room, new Vector3(x0 + 0.02f, GalleryY, z0 + 0.02f), new Vector3(x1 - 0.02f, GalleryY + 0.3f, z0 + 0.27f), "concrete_wall", 1.5f);
        }
    }
}
