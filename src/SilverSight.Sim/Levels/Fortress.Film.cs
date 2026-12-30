using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What the main laboratory's screen shows (Gavin: "a screen ... with 3 scenes"): a tank taken from one lab to the next, a room of prisoners
// when what is in the tanks is let into it, and the tanks going aboard an aeroplane. Each is a set: a room with no way in, west of the laboratory,
// with real people in it, filmed by the camera that the screen is fed from (LiveFeedDef.Cuts).
public static partial class Fortress
{
    /// <summary>The three sets.</summary>
    public const string FilmPassage = "film.passage", FilmWard = "film.ward", FilmHangar = "film.hangar";

    /// <summary>What goes along in the first and the last: a trolley with a tank on it, and the two with it.</summary>
    private const string Wheeled = "film.passage.goes.", Loaded = "film.hangar.goes.";

    /// <summary>The aeroplane in the hangar: where its hold opens, the middle of it, and how high the hold's floor is over the ground.</summary>
    private const float HoldX = -112f, HoldZ = -6f, HoldHigh = 1.2f, FilmRamp = 5.8f;

    private static readonly string[] FilmPrisoners = ["film.ward.1", "film.ward.2", "film.ward.3", "film.ward.4", "film.ward.5"];

    private static LiveFeedDef Film => new(default, string.Empty)
    {
        CutSeconds = 6f,
        ViewDegrees = 52f,
        PixelsWide = 256,
        Glow = 1.05f,
        Screens = [new LiveScreenDef("lab.screen", MainLab, new Vector3(-29.97f, LabY + 3.15f, -6f), Vector2.UnitX, 5f)],
        Cuts =
        [
            new FeedCutDef("tanks", new Vector3(-64.5f, LabY + 2.7f, -4.4f), new Vector3(-70f, LabY + 0.9f, -6.2f)) { Moves = Wheeled, Travel = new Vector3(5.6f, 0f, 0f) },
            new FeedCutDef("ward", new Vector3(-82.4f, LabY + 2.5f, -2.4f), new Vector3(-86.6f, LabY + 0.7f, -5.4f))
            {
                Gas = 0.93f, GasSeconds = 4.5f,
                Falls =
                [
                    new FeedFallDef(FilmPrisoners[0], 1.6f, "death_knees"), new FeedFallDef(FilmPrisoners[1], 2.2f, "death_fold"), new FeedFallDef(FilmPrisoners[2], 2.7f, "death_crumple"),
                    new FeedFallDef(FilmPrisoners[3], 3.3f, "death_knees"), new FeedFallDef(FilmPrisoners[4], 4f, "death_fold"),
                ],
            },
            new FeedCutDef("plane", new Vector3(-101.4f, LabY + 3.2f, -1.6f), new Vector3(-109.5f, LabY + 2f, -6f)) { Moves = Loaded, Travel = new Vector3(-FilmRamp, HoldHigh, 0f) },
        ],
    };

    private static void BuildFilmSets(LevelBuilder b)
    {
        const float y = LabY;

        // The passage: a door at each end, and somebody to see it by.
        b.Box(FilmPassage, -76f, -8f, -64f, -4f, y, y + LabHigh, White, Sterile);
        new RoomFitter(b, FilmPassage).Hang(LevelBuilder.West, -6f, 1.8f, 0f, 2.4f, "door_metal", 2.4f).Hang(LevelBuilder.North, -72f, 1.4f, 1f, 2.2f, "notice_no_entry").Stripe(LevelBuilder.North, -76f, -73f).Stripe(LevelBuilder.North, -71f, -64f).Solid(-75.9f, -8f, -74.7f, -7.1f, 1.2f, "cargo_case")
            .Lamp(StripLight, 7f, (-73f, -6f), (-67f, -6f));
        Trolley(b, Wheeled, FilmPassage, -72f, y, -6f);
        b.Figure(Wheeled + "1", FilmPassage, new Vector3(-73.4f, y, -6f), FaceEast, "walk", "hazmat");
        b.Figure(Wheeled + "2", FilmPassage, new Vector3(-71.6f, y, -7f), FaceEast, "walk", "hazmat");
        b.Figure("film.passage.guard", FilmPassage, new Vector3(-69.4f, y, -4.6f), FaceNorth, "idle", "hazmat");

        // The ward: tiles, a bench, and five who were not told.
        b.Box(FilmWard, -90f, -8f, -82f, -2f, y, y + 2.8f, Tiled, room => Sterile(room) with { TextureMetres = 1.6f, Ambient = new Vector3(0.42f, 0.44f, 0.46f) });
        new RoomFitter(b, FilmWard).Hang(LevelBuilder.West, -5f, 1.1f, 0f, 2.2f, "door_metal", 2.2f).Solid(-88.6f, -8f, -84.6f, -7.4f, 0.45f, "prison_bay").Lamp(StripLight * 0.8f, 6f, (-88f, -5f), (-84f, -5f));
        (float X, float Z, float Yaw, string Clip, string Outfit)[] cast =
        [
            (-85.6f, -4f, FaceEast, "idle", "prisoner"), (-87f, -5.8f, FaceSouth, "idle", "crew_woman"), (-88.4f, -3.6f, FaceNorth, "idle", "prisoner"), (-85f, -6.4f, FaceWest, "idle", "prisoner"), (-88.6f, -6.6f, FaceEast, "idle", "prisoner"),
        ];
        for (int i = 0; i < cast.Length; i++)
        {
            b.Figure(FilmPrisoners[i], FilmWard, new Vector3(cast[i].X, y, cast[i].Z), cast[i].Yaw, cast[i].Clip, cast[i].Outfit);
        }

        BuildHangar(b);
    }

    /// <summary>A hangar with the back of a freight aeroplane in it, its ramp down and its hold lit.</summary>
    private static void BuildHangar(LevelBuilder b)
    {
        const float y = LabY, floor = y + HoldHigh, half = 1.9f, tall = 2.9f, wall = 0.4f;
        b.Box(FilmHangar, -126f, -16f, -100f, 4f, y, y + 8f, Plant, room => room with
        {
            Ambient = new Vector3(0.36f, 0.38f, 0.44f), Fog = new FogDef(NightAir, 20f, 90f), LightCell = 1.6f, SceneryCell = 6f, SceneryInside = true,
        });

        int count = 0;
        void Part(float x0, float x1, float y0, float y1, float z0, float z1, string texture, float metres = 2f) =>
            b.Scenery($"film.plane.{++count}", FilmHangar, new Vector3(HoldX + x0, floor + y0, HoldZ + z0), new Vector3(HoldX + x1, floor + y1, HoldZ + z1), texture, metres);
        void Both(float x0, float x1, float y0, float y1, float z0, float z1, string texture, float metres = 2f)
        {
            Part(x0, x1, y0, y1, z0, z1, texture, metres);
            Part(x0, x1, y0, y1, -z1, -z0, texture, metres);
        }

        // The hold, and the skin round it.
        const string skin = "plane_skin";
        Part(-9f, 0f, -0.12f, 0f, -half, half, "hold_floor");
        Both(-9f, 0f, 0f, tall, half, half + 0.1f, "hold_ribs", 2.9f);
        Part(-9f, 0f, tall, tall + 0.1f, -half, half, "hold_ribs", 2.9f);
        Part(-9.1f, -9f, 0f, tall, -half, half, "hull_plate");
        Both(-13f, 0.1f, -0.7f, tall + 0.1f, half + 0.1f, half + wall, skin, 5f);
        Part(-13f, 0.4f, tall + 0.1f, tall + 0.8f, -half - wall, half + wall, skin, 5f);
        Part(-13f, 0f, -0.75f, -0.12f, -half - 0.1f, half + 0.1f, skin, 5f);

        // The tail over the ramp, with a level one across the end of it; and the wing.
        Part(0.4f, 6.5f, tall + 0.6f, tall + 1.9f, -1.1f, 1.1f, skin, 5f);
        Part(3.6f, 6.4f, tall + 1.9f, tall + 2.2f, -6f, 6f, skin, 5f);
        Part(3f, 6f, tall + 2.2f, 8f - HoldHigh, -0.25f, 0.25f, skin, 5f);
        Part(-9f, -5.4f, tall + 0.8f, tall + 1.2f, -9.4f, 9.4f, skin, 5f);
        Both(-7f, -4.2f, tall - 0.5f, tall + 0.8f, 5.6f, 6.9f, "metal_panel");
        Both(-7f, -5.6f, -HoldHigh, -0.4f, half + wall, half + wall + 0.5f, "tyre", 1.2f);

        // The ramp, in slabs, and what is aboard already.
        const int slabs = 12;
        for (int i = 0; i < slabs; i++)
        {
            float x = FilmRamp * i / slabs, down = -HoldHigh * (i + 1) / slabs;
            Part(x, x + FilmRamp / slabs, down - 0.08f, down + HoldHigh / slabs * 0.5f, -half, half, i % 3 == 0 ? "metal_panel" : "hold_floor");
        }

        foreach (float across in (float[])[-1f, 1f])
        {
            Part(-6.8f, -5.8f, 0.3f, 1.9f, across - 0.5f, across + 0.5f, "tank_cyan_glow", TankWide);
            Part(-6.9f, -5.7f, 0f, 0.3f, across - 0.6f, across + 0.6f, "metal_panel");
            Part(-6.9f, -5.7f, 1.9f, 2.1f, across - 0.6f, across + 0.6f, "metal_panel");
        }

        Part(-3.2f, -2.8f, tall - 0.06f, tall, -0.35f, 0.35f, "lamp_white_glow", 0.7f);
        b.BareLamp("film.hangar.hold", FilmHangar, new Vector3(HoldX - 3f, floor + 2.4f, HoldZ), new Vector3(1.4f, 1.3f, 1.05f), 9f);
        b.BareLamp("film.hangar.glow", FilmHangar, new Vector3(HoldX - 5f, floor + 1.2f, HoldZ), TankLight, 5f);
        b.BareLamp("film.hangar.apron", FilmHangar, new Vector3(-104f, y + 5.5f, -3f), StripLight * 1.4f, 14f);

        Trolley(b, Loaded, FilmHangar, HoldX + FilmRamp + 0.2f, y + 0.12f, HoldZ);
        b.Figure(Loaded + "1", FilmHangar, new Vector3(HoldX + FilmRamp + 1.5f, y, HoldZ - 0.5f), FaceWest, "walk", "hazmat");
        b.Figure(Loaded + "2", FilmHangar, new Vector3(HoldX + FilmRamp + 1.5f, y, HoldZ + 0.5f), FaceWest, "walk", "hazmat");
        b.Figure("film.hangar.guard.1", FilmHangar, new Vector3(-105.6f, y, -9.2f), FaceSouth, "idle", "night_guard");
        b.Figure("film.hangar.guard.2", FilmHangar, new Vector3(-108.4f, y, -2.6f), FaceEast, "idle", "night_guard");
    }

    /// <summary>
    /// A tank on a trolley: everything of it is named so as to be moved together. Staged, since plain scenery is drawn as part of its room and
    /// stays where it was built, whatever the sim says: the crew walked on through it.
    /// </summary>
    private static void Trolley(LevelBuilder b, string id, string room, float x, float y, float z)
    {
        void Part(string part, float x0, float x1, float y0, float y1, float z0, float z1, string texture, float metres = 1f) =>
            b.Staged(id + part, room, new Vector3(x + x0, y + y0, z + z0), new Vector3(x + x1, y + y1, z + z1), texture, metres);
        Part("bed", -0.8f, 0.8f, 0.26f, 0.36f, -0.55f, 0.55f, "metal_panel");
        Part("glass", -0.45f, 0.45f, 0.5f, 1.7f, -0.45f, 0.45f, "tank_cyan_glow", 0.9f);
        Part("foot", -0.52f, 0.52f, 0.36f, 0.5f, -0.52f, 0.52f, "metal_panel");
        Part("cap", -0.52f, 0.52f, 1.7f, 1.86f, -0.52f, 0.52f, "metal_panel");
        foreach ((string wheel, float along, float across) in ((string, float, float)[])[("wheel.1", -0.6f, -0.5f), ("wheel.2", 0.6f, -0.5f), ("wheel.3", -0.6f, 0.5f), ("wheel.4", 0.6f, 0.5f)])
        {
            Part(wheel, along - 0.13f, along + 0.13f, 0f, 0.26f, across - 0.05f, across + 0.05f, "tyre", 0.5f);
        }
    }
}
