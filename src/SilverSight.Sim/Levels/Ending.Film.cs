using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What the screen beside the councillor shows (R59; Gavin: "sparrow and eaglet running through the base, shooting and tampering with the
// rockets", then "faces of agency members on the screen, with sparrow and eaglet as mystery figures with question marks"; and "should look like
// ingame characters ... not comical and silly"). Every picture is a small set with the game's own people in it, filmed as FORTRESS's are.
public static partial class Ending
{
    /// <summary>When the film begins, in seconds of the scene: as the picture goes over to the hall.</summary>
    public const float FilmFrom = 15f;

    private const string FilmRunners = "film.run.goes.", FilmSparrow = "film.fight.sparrow", FilmEaglet = "film.fight.eaglet", FilmGuard = "film.fight.guard.";

    /// <summary>Where the sets are: well away from the hall, to the west of it.</summary>
    private const float FilmX = -60f;

    private const float FacesZ = 54f, FaceApart = 5f;

    /// <summary>
    /// Whose faces are shown, in order: Ellery only if she was taken alive, since nobody hunts the dead. Hask is first and Quill last, because they have
    /// the same hair and moustache. Pemberton stands as the rest do: his wave got a laugh in the middle of an accusation.
    /// </summary>
    private static (string Name, string Outfit)[] Faces(EndingFacts facts) =>
        [("hask", "hask"), ("marsh", "marsh"), .. facts.ElleryAlive ? [("ellery", "chief")] : ((string, string)[])[], ("pemberton", "pemberton"), ("quill", "quill")];

    /// <summary>The film: the raid, the faces, and the two with none.</summary>
    private static LiveFeedDef NewsFilm(EndingFacts facts)
    {
        List<FeedCutDef> cuts =
        [
            new FeedCutDef("run", new Vector3(FilmX + 15.4f, 2.35f, 1.1f), new Vector3(FilmX + 7f, 1f, 2.3f))
            {
                Seconds = 3.2f, Moves = FilmRunners, Travel = new Vector3(11.5f, 0f, 0f), Guns = [new FeedGunDef(FilmRunners + "sparrow", "krieg_s"), new FeedGunDef(FilmRunners + "eaglet", "krieg")],
            },
            new FeedCutDef("fight", new Vector3(FilmX + 1f, 2.3f, 19.4f), new Vector3(FilmX + 7.4f, 0.95f, 14.6f))
            {
                Seconds = 3.9f,
                Guns = [new FeedGunDef(FilmSparrow, "krieg_s", 0.7f, 0.82f, 0.94f, 2.5f, 2.62f), new FeedGunDef(FilmEaglet, "krieg", 1.3f, 1.42f, 1.54f, 2.9f, 3.02f)],
                Falls = [new FeedFallDef(FilmGuard + "1", 0.95f, "death_back"), new FeedFallDef(FilmGuard + "2", 1.56f, "death_spin"), new FeedFallDef(FilmGuard + "3", 3.02f, "death_crumple")],
            },
            new FeedCutDef("rocket", new Vector3(FilmX + 3.6f, 2.2f, 39.3f), new Vector3(FilmX + 7.1f, 1.35f, 35.7f)) { Seconds = 3.2f },
        ];
        (string Name, string Outfit)[] faces = Faces(facts);
        for (int i = 0; i < faces.Length; i++)
        {
            Vector3 at = FaceAt(i);
            cuts.Add(new FeedCutDef("face." + faces[i].Name, at + new Vector3(0f, 1.58f, 1.55f), at + new Vector3(0f, 1.5f, 0f)) { Seconds = 1.45f });
        }

        Vector3 both = FaceAt(faces.Length);
        cuts.Add(new FeedCutDef("unknown", both + new Vector3(0f, 1.45f, 2.35f), both + new Vector3(0f, 1.36f, 0f)));
        return new LiveFeedDef(default, string.Empty)
        {
            CutsFrom = FilmFrom, Once = true, CutSeconds = 4f, ViewDegrees = 44f, PixelsWide = 320, Glow = 1.05f, Cuts = [.. cuts],
            Screens = [new LiveScreenDef("hall.screen", NewsHall, HallScreen, Vector2.UnitY, HallScreenWide)],
        };
    }

    private static Vector3 FaceAt(int which) => new(FilmX + 2f + which * FaceApart, 0f, FacesZ);

    private static void BuildFilmSets(LevelBuilder b, EndingFacts facts)
    {
        RoomLook white = new("lab_panel", "terrazzo", "lab_ceiling"), raw = new("silo_wall", "gantry_grate", "silo_wall");
        Vector3 alarm = new(1.5f, 0.2f, 0.12f), work = new(1f, 0.86f, 0.62f), strip = new(0.8f, 0.86f, 0.9f);

        // A corridor of Haven's, white, with the alarm on; and two people running out of it.
        string run = b.Box("film.run", FilmX, 0f, FilmX + 16f, 4f, 0f, 3.2f, white, room => room with { Ambient = new Vector3(0.46f, 0.45f, 0.47f), Fog = Indoors, TextureMetres = 2.4f, SceneryInside = true });
        new RoomFitter(b, run).Hang(LevelBuilder.West, 2f, 1.8f, 0f, 2.4f, "door_side", 2.4f).Hang(LevelBuilder.North, FilmX + 5f, 1.4f, 0.9f, 2.2f, "poster_haven").Stripe(LevelBuilder.North, FilmX + 6.5f, FilmX + 15f)
            .Lamp(strip, 6f, (FilmX + 4f, 2f), (FilmX + 12f, 2f)).Glow(FilmX + 8f, 2.6f, 2f, alarm, 6f).Glow(FilmX + 14f, 2.6f, 2f, alarm, 5f);
        b.Figure(FilmRunners + "sparrow", run, new Vector3(FilmX + 2.6f, 0f, 1.7f), FaceEast, "guard_run", "sparrow_hooded");
        b.Figure(FilmRunners + "eaglet", run, new Vector3(FilmX + 1f, 0f, 2.9f), FaceEast, "guard_run", "eaglet");

        // A store room: the two of them behind crates, and three men who came in at the other end.
        string fight = b.Box("film.fight", FilmX, 10f, FilmX + 15f, 20f, 0f, 3.8f, new RoomLook("concrete_wall", "concrete_floor", "concrete_wall"), room => room with { Ambient = new Vector3(0.38f, 0.38f, 0.42f), Fog = Indoors, TextureMetres = 2.6f, SceneryInside = true });
        new RoomFitter(b, fight).Hang(LevelBuilder.East, 14.6f, 2f, 0f, 2.6f, "hazard_door", 2.6f).Solid(FilmX + 5f, 12.4f, FilmX + 5.9f, 13.6f, 0.95f, "crate_metal").Solid(FilmX + 5f, 15.8f, FilmX + 5.9f, 17f, 0.95f, "crate_metal").Solid(FilmX + 9.4f, 10.2f, FilmX + 11.4f, 11.6f, 1.7f, "crate_metal")
            .Solid(FilmX + 12.6f, 17.4f, FilmX + 14.4f, 19.2f, 1.3f, "crate_metal").Lamp(work, 7f, (FilmX + 5f, 14.6f), (FilmX + 11f, 14.6f)).Glow(FilmX + 13f, 2.8f, 14.6f, alarm, 6f);
        b.Figure(FilmSparrow, fight, new Vector3(FilmX + 4.3f, 0f, 13f), FaceEast, "idle", "sparrow_hooded");
        b.Figure(FilmEaglet, fight, new Vector3(FilmX + 4.3f, 0f, 16.4f), FaceEast, "idle", "eaglet");
        b.Figure(FilmGuard + "1", fight, new Vector3(FilmX + 10f, 0f, 13.1f), FaceWest, "aim", "shadow");
        b.Figure(FilmGuard + "2", fight, new Vector3(FilmX + 11.6f, 0f, 16.2f), FaceWest, "aim", "shadow");
        b.Figure(FilmGuard + "3", fight, new Vector3(FilmX + 12.4f, 0f, 14.6f), FaceWest, "aim", "shadow");

        // The foot of a missile on a gantry, its hatch open, one of them at it and the other watching the way in.
        string silo = b.Box("film.silo", FilmX, 30f, FilmX + 12f, 42f, 0f, 11f, raw, room => room with { Ambient = new Vector3(0.4f, 0.4f, 0.44f), Fog = Indoors, TextureMetres = 2.4f, SceneryInside = true });
        Vector3 stands = new(FilmX + 6.6f, 0f, 34f);
        foreach ((string id, float from, float to, float half, string skin, float metres) in ((string, float, float, float, string, float)[])
            [("foot", 0f, 0.5f, 1.75f, "gun_steel", 2f), ("band", 0.5f, 1.1f, 1.62f, "hazard_stripes", 1f), ("body", 1.1f, 7.4f, 1.5f, "missile_skin", 2.4f), ("red", 4.6f, 5.1f, 1.53f, "cloth_red", 1f), ("neck", 7.4f, 8.8f, 1.2f, "missile_nose", 2.4f), ("nose", 8.8f, 10.2f, 0.7f, "missile_nose", 2.4f)])
        {
            float face = half * MathF.Tan(MathF.PI / 8f);
            foreach (float yaw in (float[])[0.01f, 45f, 90f, 135f])
            {
                b.Scenery($"film.missile.{id}.{yaw:0}", silo, stands + new Vector3(-face, from, -half), stands + new Vector3(face, to, half), skin, metres, yaw);
            }
        }

        Vector3 hatch = stands + new Vector3(0f, 1.42f, 1.5f);
        b.Scenery("film.hatch", silo, hatch + new Vector3(-0.34f, -0.3f, 0f), hatch + new Vector3(0.34f, 0.3f, 0.05f), "junction_box", 0.68f);
        b.Scenery("film.hatch.door", silo, hatch + new Vector3(0.36f, -0.3f, 0.02f), hatch + new Vector3(0.4f, 0.3f, 0.5f), "metal_panel", 0.6f);
        new RoomFitter(b, silo).Glow(FilmX + 3f, 3.2f, 38.4f, work, 7f).Glow(FilmX + 9.4f, 5f, 37.6f, new Vector3(0.4f, 0.55f, 0.75f), 7f).Glow(FilmX + 6.6f, 1.7f, 36.5f, new Vector3(0.9f, 1.5f, 1f), 3f).Glow(FilmX + 10.4f, 1.8f, 34.6f, new Vector3(0.9f, 1.05f, 1.3f), 5f).Solid(FilmX + 9.6f, 39f, FilmX + 11.2f, 40.4f, 1.1f, "crate_metal");
        b.Figure("film.silo.eaglet", silo, new Vector3(stands.X, 0f, stands.Z + 2.05f), FaceNorth, "at_panel", "eaglet");
        b.Figure("film.silo.sparrow", silo, new Vector3(stands.X + 1.9f, 0f, stands.Z + 2.9f), 215f, "idle", "sparrow_hooded");

        BuildFaces(b, facts);
    }

    /// <summary>The faces, each in a booth against the same dull blue, with a red band across the foot of the picture; and one booth for two, whose faces are not known.</summary>
    private static void BuildFaces(LevelBuilder b, EndingFacts facts)
    {
        (string Name, string Outfit)[] faces = Faces(facts);
        for (int i = 0; i <=faces.Length; i++)
        {
            Vector3 at = FaceAt(i);
            bool unknown = i == faces.Length;
            string booth = b.Box($"film.face.{i + 1}", at.X - 2f, at.Z - 1f, at.X + 2f, at.Z + 3f, 0f, 3f, new RoomLook("cloth_slate", "carpet_grey", "cloth_slate"), room => room with
            {
                Ambient = unknown ? new Vector3(0.62f, 0.78f, 1f) : new Vector3(0.52f, 0.53f, 0.57f), Fog = Indoors, LightCell = 0.5f,
            });
            if (unknown)
            {
                // Two people in black, whose faces are black too, on a light wall: two shapes, and a question over each.
                foreach (float side in (float[])[-1f, 1f])
                {
                    string who = side < 0f ? "sparrow" : "eaglet";
                    b.Figure("film.unknown." + who, booth, at + new Vector3(side * 0.5f, 0f, 0f), FaceSouth, "idle", side < 0f ? "sparrow_shaded" : "eaglet");

                    // In front of the head as the lens sees it, and so nearer the middle than the head is: it is nearer the lens.
                    Fitted(b, booth, "film.question." + who, at + new Vector3(side * 0.41f - 0.2f, 1.38f, 0.42f), at + new Vector3(side * 0.41f + 0.2f, 1.78f, 0.43f), "question_glow");
                }
            }
            else
            {
                b.Figure("film.face." + faces[i].Name, booth, at, FaceSouth, "idle", faces[i].Outfit);
                b.BareLamp($"film.face.lamp.{i + 1}", booth, at + new Vector3(-0.8f, 2.2f, 1.6f), new Vector3(0.7f, 0.68f, 0.64f), 3.4f);
            }

            Vector3 band = unknown ? at + new Vector3(0f, 0.95f, 0.8f) : at + new Vector3(0f, 1.18f, 0.5f);
            float half = unknown ? 1.3f : 0.9f;
            Fitted(b, booth, $"film.wanted.{i + 1}", band + new Vector3(-half, -0.075f, 0f), band + new Vector3(half, 0.075f, 0.01f), "news_wanted");
        }
    }
}
