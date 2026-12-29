using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// More in the larger rooms, which were sparse (Gavin, 29 Dec 2026: "e.g. the torture room"). Everything keeps to the walls and
// corners, off the ways through and clear of wherever anybody stands.
public static partial class Underworks
{
    private static void FurnishBigRooms(LevelBuilder b)
    {
        FurnishLab(b);
        FurnishPlanning(b);

        // The pumps: what they are mended with, what they are switched by, and the main that joins them overhead.
        new Fitter(b, Pumps).Solid(151f, 53.9f, 153.4f, 54.6f, 2.1f, "console", 2.1f).Solid(153.2f, 70.6f, 155f, 71.5f, 0.9f, "desk_green", 1f).Show(153.3f, 70.7f, 154.9f, 71.4f, 0.9f, 0.92f, "bench_clutter", 0.9f)
            .Solid(131.4f, 70.8f, 132.8f, 72.2f, 0.95f, "drum", 0.95f).Solid(132.9f, 71.6f, 133.6f, 72.3f, 0.95f, "drum", 0.95f).Solid(137.2f, 71.4f, 138.6f, 72.4f, 1.3f, "wagon_wood", 1.3f)
            .Show(133f, 60.5f, 147.6f, 60.9f, 3.6f, 4f, "pipes", 1.2f).Solid(147.2f, 60.4f, 147.6f, 60.9f, 4f, "boiler_grey", 1.2f);

        // The generators: a board of switches, drums of oil, and the cable they feed the place through.
        new Fitter(b, Generators).Solid(161.6f, 77f, 165.2f, 77.7f, 2.1f, "console", 2.1f).Solid(156.8f, 75.6f, 158.2f, 77f, 0.95f, "drum", 0.95f).Solid(158.3f, 76.3f, 159f, 77f, 0.95f, "drum", 0.95f)
            .Crate(172.2f, 75.8f, 1.2f, 7f).Crate(170.6f, 76.6f, 1f, -12f).Show(156.4f, 65.1f, 173.6f, 65.5f, 5f, 5.4f, "pipes", 1.2f);

        // Either side of the ravine, and by the first way up: what has been carried this far.
        new Fitter(b, RavineNear).Solid(78.6f, 29.6f, 79.7f, 31f, 1f, "wagon_wood", 1f);
        new Fitter(b, RavineFar).Solid(116.2f, 31.6f, 117.5f, 32.9f, 1.2f, "crate_stencil", 1.2f);
        new Fitter(b, FirstWest).Solid(35f, -7.3f, 36.7f, -5.9f, 1.4f, "cargo_case", 1.4f).Show(34.9f, -7.4f, 36.8f, -5.8f, 1.4f, 1.48f, "hatch_tarp", 1.4f);

        // The ready room: spare boxes, what they shoot at when they are bored, and where they are told to stand.
        new Fitter(b, Ready).Solid(268.4f, 60.1f, 269.6f, 61.3f, 1.2f, "crate_stencil", 1.2f).Hang(Wall.West, 69.6f, 1f, 1f, 2.2f, "target_board").Hang(Wall.West, 62.6f, 1.2f, 1.1f, 2.1f, "floor_plan").Solid(277.1f, 70.4f, 277.9f, 71.4f, 0.95f, "drum", 0.95f);
    }

    /// <summary>The white room: a place somebody works in, tidily. What it is for is left to whoever looks round it; nothing is shown being used.</summary>
    private static void FurnishLab(LevelBuilder b) => new Fitter(b, Lab)
        // A second couch with its sheet pulled straight, and a screen on a rail that half hides it.
        .Solid(138.9f, 19.4f, 139.8f, 21.5f, 0.7f, "metal_panel", 1f).Show(138.86f, 19.36f, 139.84f, 21.54f, 0.7f, 0.78f, "cloth_white", 1f).Show(139f, 19.45f, 139.7f, 19.85f, 0.78f, 0.88f, "cloth_white", 0.5f)
        .Solid(140.8f, 21.9f, 143.2f, 21.96f, 1.85f, "cloth_white", 0.9f, 0.25f).Show(140.76f, 21.88f, 140.82f, 21.98f, 0f, 1.95f, "metal_panel", 0.4f).Show(143.18f, 21.88f, 143.24f, 21.98f, 0f, 1.95f, "metal_panel", 0.4f)

        // By the chair: a trolley, a drip on its stand, and tape machines to take down whatever is said.
        .Solid(147.3f, 19.2f, 148.2f, 19.8f, 0.86f, "metal_panel", 0.8f).Show(147.4f, 19.25f, 148.1f, 19.75f, 0.86f, 0.88f, "bench_clutter", 0.7f)
        .Show(150.28f, 20.38f, 150.32f, 20.42f, 0f, 1.9f, "metal_panel", 0.4f).Show(150.2f, 20.32f, 150.4f, 20.48f, 1.5f, 1.85f, "glass_wall", 0.4f).Show(150.1f, 20.2f, 150.5f, 20.6f, 0f, 0.05f, "metal_panel", 0.4f)
        .Solid(147f, 17.62f, 148.7f, 18.2f, 1.9f, "tape_drive", 1.4f)

        // Where it is watched from, with a dark window on the corridor's side, and where hands are washed.
        .Desk(139.6f, 29.8f, 142f, 30.7f, "papers_loose").Show(139.8f, 30.35f, 141f, 30.65f, 0.8f, 1.35f, "monitors", 1f).Chair(140.8f, 29.2f, Wall.North).Hang(Wall.West, 28f, 2f, 1.1f, 2.1f, "glass_dark").Hang(Wall.South, 143.2f, 0.6f, 1.9f, 2.5f, "wall_clock")
        .Hang(Wall.East, 22.6f, 0.9f, 1.2f, 2.1f, "trial_xray").Hang(Wall.East, 23.7f, 0.9f, 1.2f, 2.1f, "trial_xray").Show(151.6f, 17.7f, 151.95f, 30.9f, 2.75f, 3.05f, "pipes", 1f).Solid(149.6f, 30.3f, 151.6f, 30.95f, 0.9f, "metal_panel", 1f).Hang(Wall.South, 150.6f, 1.2f, 1.2f, 2f, "glass_dark")
        .Show(144.6f, 23.6f, 145.4f, 24.4f, 0.005f, 0.02f, "vent_grille", 0.8f);

    /// <summary>The planning room: desks for the people who drew it up, and an airliner's cabin in tape and chairs, to practise in.</summary>
    private static void FurnishPlanning(LevelBuilder b)
    {
        Fitter planning = new Fitter(b, Planning).Desk(236.4f, 57.4f, 237.3f, 60f, "papers_loose").Show(236.42f, 57.8f, 236.7f, 59.6f, 0.8f, 1.4f, "monitors", 1.1f).Chair(237.9f, 58.7f, Wall.East)
            .Desk(236.4f, 62f, 237.3f, 64.6f, "papers_loose").Show(236.42f, 62.4f, 236.7f, 64.2f, 0.8f, 1.4f, "monitors", 1.1f).Chair(237.9f, 63.3f, Wall.East).Hang(Wall.West, 61f, 1.4f, 1.5f, 2.6f, "blueprint")
            .Solid(238.6f, 56.05f, 240.9f, 56.7f, 1.35f, "filing_cabinet", 1.35f).Hang(Wall.West, 65.8f, 1f, 1.1f, 2.1f, "manifest").Solid(245.2f, 73.2f, 246.8f, 73.95f, 0.9f, "luggage", 0.9f);

        // Four seats to a row and a way up the middle.
        foreach (float line in (float[])[248.2f, 249.78f, 250.3f, 251.86f])
        {
            planning.Show(line, 64f, line + 0.05f, 68.4f, 0f, 0.012f, "cloth_yellow", 0.5f);
        }

        foreach (float z in (float[])[64.8f, 66.1f, 67.4f])
        {
            planning.Chair(248.6f, z, Wall.South).Chair(249.3f, z, Wall.South).Chair(250.8f, z, Wall.South).Chair(251.5f, z, Wall.South);
        }
    }
}
