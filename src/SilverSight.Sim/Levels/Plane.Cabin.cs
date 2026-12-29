using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The three bays, and where in them a man can get down behind something. Every seat faces the nose, so its back is towards
// whoever comes up from the tail: that is what the men forward of it are behind.
public static partial class Plane
{
    /// <summary>The middle of each aisle, either side of the middle of the plane, and half its width.</summary>
    public const float Aisle = 2.1f, AisleHalf = 0.6f;

    /// <summary>How high the back of a seat is: over a man who is down, and under the chin of one who is up.</summary>
    public const float SeatHigh = 1.27f;

    /// <summary>How deep a row is, from the back of its back to the front of its cushion, and how far in front of its back a man gets down.</summary>
    private const float RowDeep = 0.62f, PostAhead = 1.12f;

    /// <summary>Where the rows of the first bay and the second are: the back of each.</summary>
    private static readonly float[] RowsOne = [63.7f, 65.35f, 67f, 68.65f, 71.9f, 73.55f, 75.2f, 76.85f], RowsTwo = [86.9f, 89.1f, 91.3f, 94.6f, 96.8f, 99f], RowsThree = [108.1f, 109.75f, 111.4f];

    /// <summary>The freight the last of them are behind: where the aft face of each lot is.</summary>
    private static readonly float[] FreightRows = [118f, 120.9f, 123.3f];

    /// <summary>Everywhere in the third bay with nothing to hold on to: the two aisles, the space across from the door as far as the freight, and the bare floor past the last of it. Tight in behind the freight is as good as between the seats.</summary>
    private static readonly float[][] OpenFloor =
    [
        [106.8f, -Aisle - AisleHalf, 126f, -Aisle + AisleHalf], [106.8f, Aisle - AisleHalf, 126f, Aisle + AisleHalf], [113f, -Half, 118f, Half], [125f, -Half, 126f, Half],
    ];

    private static void FurnishBays(LevelBuilder b, List<CoverPostDef> posts)
    {
        // The first: rows of three, five and three in tired blue, as they came with it.
        Fitter one = new(b, BayOne, "seats");
        foreach (float x in RowsOne)
        {
            Row(one, x, -Half + 0.02f, -2.75f, 3, "seat_blue");
            Row(one, x, -1.45f, 1.45f, 5, "seat_blue");
            Row(one, x, 2.75f, Half - 0.02f, 3, "seat_blue");
            Posts(posts, BayOne, x + PostAhead, (-3.5f, -Aisle), (-0.75f, -Aisle), (0.75f, Aisle), (3.5f, Aisle));
        }

        Shell(b, BayOne, 63f, 79.4f, 1.65f);

        // The second: fewer, wider and in leather, with a table to every other pair.
        Fitter two = new(b, BayTwo, "seats");
        for (int i = 0; i < RowsTwo.Length; i++)
        {
            float x = RowsTwo[i];
            Row(two, x, -Half + 0.02f, -2.95f, 2, "seat_tan", 0.72f);
            Row(two, x, -1.2f, 1.2f, 2, "seat_tan", 0.72f);
            Row(two, x, 2.95f, Half - 0.02f, 2, "seat_tan", 0.72f);
            Posts(posts, BayTwo, x + PostAhead + 0.2f, (-3.6f, -Aisle), (-0.6f, -Aisle), (0.6f, Aisle), (3.6f, Aisle));
            if (i % 2 == 0)
            {
                two.Show(x + 0.95f, -1.15f, x + 1.3f, -0.3f, 0.66f, 0.7f, "wood_polished", 0.8f).Show(x + 0.95f, 0.3f, x + 1.3f, 1.15f, 0.66f, 0.7f, "wood_polished", 0.8f);
            }
        }

        Shell(b, BayTwo, 86f, 101.4f, 2.2f);

        // The third was stripped for freight half way along: three rows left, the side door, and then what they have dug in behind.
        Fitter three = new(b, BayThree, "seats");
        foreach (float x in RowsThree)
        {
            Row(three, x, -Half + 0.02f, -2.75f, 3, "seat_blue");
            Row(three, x, -1.45f, 1.45f, 5, "seat_blue");
            Row(three, x, 2.75f, Half - 0.02f, 3, "seat_blue");
        }

        Fitter freight = new(b, BayThree, "freight");
        foreach (float x in FreightRows)
        {
            bool cases = x < 120f || x > 123f;
            freight.Solid(x, -Half + 0.05f, x + 0.8f, -2.75f, SeatHigh, cases ? "cargo_case" : "crate_stencil", 1.3f).Solid(x, -1.45f, x + 0.8f, 1.45f, SeatHigh, cases ? "crate_stencil" : "cargo_case", 1.3f)
                .Solid(x, 2.75f, x + 0.8f, Half - 0.05f, SeatHigh, cases ? "cargo_case" : "crate_stencil", 1.3f);
            Posts(posts, BayThree, x + 1.24f, (-3.5f, -Aisle), (-0.8f, -Aisle), (0.8f, Aisle), (3.5f, Aisle));
        }

        // Rails in the floor where the seats were, and the stripes round the door.
        three.Show(113.1f, -1.3f, 117.9f, -1.2f, 0f, 0.02f, "metal_panel", 1f).Show(113.1f, 1.2f, 117.9f, 1.3f, 0f, 0.02f, "metal_panel", 1f).Show(113.1f, -3.4f, 117.9f, -3.3f, 0f, 0.02f, "metal_panel", 1f)
            .Show(SideDoor.X - 1.1f, 3.5f, SideDoor.X + 1.1f, 3.62f, 0f, 0.02f, "hazard_stripes", 0.8f)
            .Show(SideDoor.X - 1.14f, Half - 0.05f, SideDoor.X - SideDoorHalf, Half, 0f, 2.25f, "hazard_stripes", 0.8f).Show(SideDoor.X + SideDoorHalf, Half - 0.05f, SideDoor.X + 1.14f, Half, 0f, 2.25f, "hazard_stripes", 0.8f)
            .Show(SideDoor.X - 0.3f, Half - 0.06f, SideDoor.X + 0.3f, Half, 2.14f, 2.3f, "lamp_red_glow", 0.6f);
        Shell(b, BayThree, 107.4f, 112.6f, 1.65f);
        Shell(b, BayThree, 117.4f, 125.4f, 1.65f, bins: false);
    }

    /// <summary>One block of a row: cushions on a base, backs, a white cloth on each headrest, and an arm at each end.</summary>
    private static void Row(Fitter fit, float x, float z0, float z1, int seats, string cloth, float deep = RowDeep)
    {
        const float back = 0.14f;
        fit.Solid(x, z0, x + back, z1, SeatHigh, cloth, 1.27f).Solid(x + back, z0, x + deep, z1, 0.46f, cloth, 1.27f);
        float wide = (z1 - z0) / seats;
        for (int i = 0; i < seats; i++)
        {
            float middle = z0 + wide * (i + 0.5f);
            fit.Show(x - 0.015f, middle - 0.15f, x + back + 0.015f, middle + 0.15f, SeatHigh - 0.24f, SeatHigh + 0.012f, "cloth_white", 0.6f);

            // A pocket on the back of it, with a card in it nobody has read.
            fit.Show(x - 0.025f, middle - 0.17f, x, middle + 0.17f, 0.42f, 0.7f, "seat_pocket", 0.34f);
        }

        fit.Show(x + 0.1f, z0 - 0.01f, x + deep - 0.08f, z0 + 0.05f, 0.46f, 0.66f, "metal_panel", 0.6f).Show(x + 0.1f, z1 - 0.05f, x + deep - 0.08f, z1 + 0.01f, 0.46f, 0.66f, "metal_panel", 0.6f);
    }

    /// <summary>Places to fight from, a row of them: where each man gets down, and which aisle he can lean out into.</summary>
    private static void Posts(List<CoverPostDef> posts, string room, float x, params (float Z, float BesideZ)[] at)
    {
        foreach ((float z, float beside) in at)
        {
            posts.Add(new CoverPostDef(room, new Vector3(x, UpperY, z), -Vector2.UnitX) { Beside = new Vector2(x, beside) });
        }
    }

    /// <summary>What a bay is wrapped in: a window to every row, lockers over the seats, and a line of light along each aisle's floor.</summary>
    private static void Shell(LevelBuilder b, string room, float x0, float x1, float pitch, bool bins = true)
    {
        Fitter fit = new(b, room, $"shell.{x0:0}");
        for (float x = x0 + pitch * 0.5f; x < x1; x += pitch)
        {
            // Not where there is a door.
            fit.Hang(Wall.North, x, 0.42f, 0.98f, 1.54f, "cabin_window_glow", 0.56f, 0.03f);
            if (room != BayThree || MathF.Abs(x - SideDoor.X) > 1.5f)
            {
                fit.Hang(Wall.South, x, 0.42f, 0.98f, 1.54f, "cabin_window_glow", 0.56f, 0.03f);
            }
        }

        if (bins)
        {
            fit.Show(x0, -Half, x1, -3.35f, 1.93f, 2.36f, "cabin_locker", 1.1f).Show(x0, 3.35f, x1, Half, 1.93f, 2.36f, "cabin_locker", 1.1f).Show(x0, -0.75f, x1, 0.75f, 2.02f, 2.4f, "cabin_locker", 1.1f);
        }

        foreach (float z in (float[])[-Aisle - AisleHalf, -Aisle + AisleHalf - 0.05f, Aisle - AisleHalf, Aisle + AisleHalf - 0.05f])
        {
            fit.Show(x0, z, x1, z + 0.05f, 0f, 0.015f, "aisle_light_glow", 0.8f);
        }
    }
}
