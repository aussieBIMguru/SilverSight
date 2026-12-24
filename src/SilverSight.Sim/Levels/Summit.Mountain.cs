using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The mountain itself, which is only looked at: snow on top of everything the bands above look down on,
// the cliff under every rail, the flank rising east of the road and the crest behind the dome, peaks
// across the valley in the haze, and the cable car's ropes going down into the cloud.
public static partial class Summit
{
    private static void BuildMountain(Site s)
    {
        LevelBuilder b = s.Builder;
        string far = s.Far;

        // Tops: every rock and roof stands under the eyes of the band above, so each has one, in snow.
        foreach ((string id, float x0, float z0, float x1, float z1, float top, string texture, bool northFace) in s.Topped)
        {
            string beside = Beside(s, x0, z0, x1, z1);
            if (id != Dome)
            {
                b.Scenery(id + ".top", beside, new Vector3(x0, top - 0.03f, z0), new Vector3(x1, top + (x1 - x0 < 1f ? 0.14f : 0.24f), z1), "snow_fresh", 3f);
            }

            // Standing on its band's north edge, its outer face shows above what the band below draws.
            if (northFace)
            {
                string below = s.Ground((x0 + x1) / 2f, z0 - 0.5f) is { Length: > 0 } ground ? ground : far;
                b.Scenery(id + ".face", below, new Vector3(x0, top - Rise - 0.05f, z0 - 0.08f), new Vector3(x1, top, z0), texture, 3f);
            }
        }

        // The tunnel's rock stands two metres over the third leg, which looks at its south face across a rail.
        b.Scenery("rock.tunnel.south.back", s.At(46f, Z3 + 1f, "rock.tunnel.south.back"), new Vector3(TunnelWest, LegCY - 0.05f, Z3 - 0.1f), new Vector3(TunnelEast, LegBY + WallTop, Z3 - 0.02f), "rock_snow", 3f);

        // The cliff under each rail: three ledges, each lower and further out, and then the cloud.
        (float Out0, float Out1, float Drop)[] ledges = [(0.02f, 1.3f, 0.7f), (1.3f, 4.4f, 6f), (4.4f, 10f, 15f), (10f, 18f, 27f)];
        foreach (Band band in Bands)
        {
            for (int i = 0; i < ledges.Length; i++)
            {
                (float near, float out1, float drop) = ledges[i];
                b.Scenery($"cliff.west.{band.Id}.{i + 1}", far, new Vector3(-out1, CloudY, band.Z0), new Vector3(-near, band.Y - drop, band.Z1), "rock_snow", 4f);
            }
        }

        for (int i = 0; i < ledges.Length; i++)
        {
            (float near, float out1, float drop) = ledges[i];
            b.Scenery($"cliff.north.{i + 1}", far, new Vector3(-out1, CloudY, -out1), new Vector3(LandX, StationY - drop, -near), "rock_snow", 4f);
            b.Scenery($"cliff.south.{i + 1}", far, new Vector3(-out1, CloudY, LandZ + near), new Vector3(60f, SummitY - drop, LandZ + out1), "rock_snow", 4f);
        }

        // The flank east of the road: above each band's own rock wall it goes on up in broken steps,
        // no two the same, each under snow.
        foreach (Band band in Bands)
        {
            float foot = band.Y + WallTop, back = 0.05f, low = foot - 0.1f;
            for (int i = 0; i < 6; i++)
            {
                float deep = 3f + Jitter(band.Y + i * 7f) * 5f, high = 3.5f + Jitter(band.Y * 3f + i) * 5.5f;
                float north = band.Z0 + Jitter(i * 13f + band.Y) * (band.Z1 - band.Z0) * 0.5f - 3f;
                float south = band.Z1 - Jitter(i * 5f + band.Y * 2f) * (band.Z1 - band.Z0) * 0.4f + 4f;
                Crag(b, far, $"flank.{band.Id}.{i + 1}", LandX + back, north, LandX + back + deep + 26f, south, low, low + high);
                back += deep;
                low += high;
            }
        }
        // More of the same on what already stands: the shoulder by the first gate, the bluff over the terrace, the crest.
        Crag(b, far, "shoulder.2", 63f, -6f, LandX + 4f, 8.6f, StationY + WallTop - 0.1f, StationY + 11f);
        Crag(b, far, "shoulder.3", 74f, -6f, LandX + 4f, 6.4f, StationY + 11f, StationY + 17f);
        Crag(b, far, "bluff.2", 71f, 69f, LandX + 4f, 91.6f, TerraceY + WallTop - 0.1f, TerraceY + 11f);
        Crag(b, far, "bluff.3", 79f, 71f, LandX + 4f, 87f, TerraceY + 11f, TerraceY + 17f);
        Crag(b, far, "crest.2", 65f, 131f, LandX + 6f, LandZ + 12f, SummitY + WallTop - 0.1f, SummitY + 12f);
        Crag(b, far, "crest.3", 73f, 136f, LandX + 6f, LandZ + 12f, SummitY + 12f, SummitY + 19f);
        Crag(b, far, "crest.4", 81f, 141f, LandX + 6f, LandZ + 10f, SummitY + 19f, SummitY + 25f);

        // Peaks across the valley, west and north: far enough to be shapes in the haze and no more.
        Peak(b, far, "peak.west.1", new Vector2(-96f, 30f), 38f, 62f);
        Peak(b, far, "peak.west.2", new Vector2(-118f, 96f), 50f, 96f);
        Peak(b, far, "peak.west.3", new Vector2(-92f, 158f), 34f, 70f);
        Peak(b, far, "peak.north.1", new Vector2(30f, -98f), 40f, 58f);
        Peak(b, far, "peak.north.2", new Vector2(96f, -104f), 46f, 80f);
        Peak(b, far, "peak.north.3", new Vector2(-60f, -84f), 34f, 50f);

        // The cable car: two ropes from the station's roof out over the edge and down, in lengths, to a
        // pylon standing up out of the cloud; and a second car on its way up.
        const float UpX = 12f, DownX = 15f, RopeTop = StationY + 4.1f;
        for (int i = 0; i < 6; i++)
        {
            float north = 4f - (i + 1) * 8f, south = 4f - i * 8f, high = RopeTop - i * 2.3f;
            foreach ((string side, float x) in ((string, float)[])[("up", UpX), ("down", DownX)])
            {
                b.Scenery($"rope.{side}.{i + 1}", far, new Vector3(x - 0.04f, high - 0.08f, north), new Vector3(x + 0.04f, high, south), "gun_steel", 1f);
            }
        }

        float carRope = RopeTop - 2.3f, carZ = -8f;
        b.Scenery("car.out.hanger", far, new Vector3(UpX - 0.1f, carRope - 1.6f, carZ - 0.1f), new Vector3(UpX + 0.1f, carRope, carZ + 0.1f), "gun_steel", 1f);
        b.Scenery("car.out.truck", far, new Vector3(UpX - 0.25f, carRope - 0.2f, carZ - 0.8f), new Vector3(UpX + 0.25f, carRope + 0.12f, carZ + 0.8f), "hull_rust", 1f);
        b.Scenery("car.out", far, new Vector3(UpX - 1.5f, carRope - 3.9f, carZ - 1.4f), new Vector3(UpX + 1.5f, carRope - 1.6f, carZ + 1.4f), "container_red", 2.2f);
        b.Scenery("car.out.windows", far, new Vector3(UpX - 1.53f, carRope - 2.9f, carZ - 1.43f), new Vector3(UpX + 1.53f, carRope - 2.1f, carZ + 1.43f), "window_glow", 1.2f);
        b.Scenery("car.out.snow", far, new Vector3(UpX - 1.5f, carRope - 1.6f, carZ - 1.4f), new Vector3(UpX + 1.5f, carRope - 1.5f, carZ + 1.4f), "snow_fresh", 2f);
        foreach (float x in (float[])[UpX - 0.9f, DownX + 0.5f])
        {
            b.Scenery($"pylon.out.leg.{x:0}", far, new Vector3(x, CloudY, -29f), new Vector3(x + 0.4f, RopeTop - 8.4f, -28.6f), "mast_lattice", 3f);
        }

        b.Scenery("pylon.out.head", far, new Vector3(UpX - 1.4f, RopeTop - 8.4f, -29.2f), new Vector3(DownX + 1.4f, RopeTop - 7.9f, -28.4f), "hull_rust", 2f);
    }

    /// <summary>A piece of ground beside a block, for its top to be lit by; the far ground if there is none.</summary>
    private static string Beside(Site s, float x0, float z0, float x1, float z1)
    {
        float x = (x0 + x1) / 2f, z = (z0 + z1) / 2f;
        foreach ((float px, float pz) in ((float, float)[])[(x0 - 0.4f, z), (x1 + 0.4f, z), (x, z1 + 0.4f), (x, z0 - 0.4f)])
        {
            if (px > 0f && px < LandX && pz > 0f && pz < LandZ && s.Ground(px, pz) is { Length: > 0 } ground)
            {
                return ground;
            }
        }

        return s.Far;
    }

    /// <summary>A mass of rock with snow lying on it.</summary>
    private static void Crag(LevelBuilder b, string room, string id, float x0, float z0, float x1, float z1, float low, float high)
    {
        b.Scenery(id, room, new Vector3(x0, low, z0), new Vector3(x1, high, z1), "rock_snow", 5f);
        b.Scenery(id + ".snow", room, new Vector3(x0, high, z0), new Vector3(x1, high + 0.3f, z1), "snow_fresh", 4f);
    }

    /// <summary>A number from 0 to 1 that depends only on what it is given: for rock that should not look ruled.</summary>
    private static float Jitter(float seed)
    {
        float value = MathF.Sin(seed * 12.9898f + 4.1f) * 43758.547f;
        return value - MathF.Floor(value);
    }

    /// <summary>
    /// A far peak: ten courses of rock, each narrower than the one below, turned against it and a little
    /// off its middle, so that the outline is a mountain's and not a tower's; the top four under snow.
    /// </summary>
    private static void Peak(LevelBuilder b, string room, string id, Vector2 at, float half, float high)
    {
        const int Courses = 14;
        for (int i = 0; i < Courses; i++)
        {
            float from = i / (float)Courses, to = (i + 1) / (float)Courses;

            // A straight slope from a broad foot to a narrow top, each course a little off the last.
            float reach = half * 1.5f * (1f - from) + 2.5f;
            Vector2 middle = at + new Vector2(Jitter(at.X + i * 3.1f) - 0.5f, Jitter(at.Y + i * 1.7f) - 0.5f) * half * 0.22f * from;
            float low = CloudY + (high - CloudY) * from, top = CloudY + (high - CloudY) * to;
            b.Scenery($"{id}.{i + 1}", room, new Vector3(middle.X - reach, low, middle.Y - reach * 0.8f), new Vector3(middle.X + reach, top, middle.Y + reach * 0.8f),
                i >= Courses - 5 ? "snow_fresh" : "rock_snow", 8f);
        }
    }
}