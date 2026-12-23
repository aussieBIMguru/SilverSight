using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The train from outside (first review, 24 Dec 2026: from the snow where the mission ends the cab was a
// doll's house, every carriage showed its inside from the north, and the whole train floated). Each
// carriage gets a painted skin down both sides with its windows left open in it, an underframe, two
// bogies and their wheels; the van gets a rear; the locomotive gets a smokebox, a dome, a running plate,
// driving wheels, a buffer beam and a headlamp; and there are rails under all of it. Everything here is
// only looked at. Each carriage's share is hung on its own roof, so it falls away with it when uncoupled.
public static partial class Train
{
    /// <summary>How thick a carriage's skin is drawn, and how far below the floor its side comes down.</summary>
    private const float Skin = 0.05f, SkirtY = -0.6f;

    private static void BuildOutside(LevelBuilder b)
    {
        for (int car = 0; car < Carriages; car++)
        {
            (float x0, float x1) = Span(car);
            string room = HasRoof(car) ? Roof(car) : Inside(car);
            bool footboard = car is >= FirstFootboard and <= LastFootboard;
            if (car == Engine)
            {
                BuildLocomotive(b, x0);
            }
            else if (car is Tender or Flat)
            {
                // Open wagons: plank sides to the height their rooms' walls are, and nothing over them.
                float top = car == Tender ? 1.4f : 0.35f;
                b.Scenery($"car.{car}.side.n", room, new Vector3(x0, SkirtY, -Out), new Vector3(x1, top, -In), car == Tender ? "hull_plate" : "timber_wall", 2f);
                b.Scenery($"car.{car}.side.s", room, new Vector3(x0, SkirtY, In), new Vector3(x1, top, Out), car == Tender ? "hull_plate" : "timber_wall", 2f);
            }
            else
            {
                Side(b, room, car, x0, x1, south: false, WindowsOf(car));
                if (!footboard)
                {
                    Side(b, room, car, x0, x1, south: true, WindowsOf(car));
                }

                // The ends, either side of the gangway doors, down to the skirt.
                foreach ((string end, float x) in new[] { ("w", x0), ("e", x1 - Skin) })
                {
                    b.Scenery($"car.{car}.end.{end}.skirt", room, new Vector3(x, SkirtY, -Out), new Vector3(x + Skin, 0f, Out), "livery", 2.4f);
                }
            }

            if (car == Van)
            {
                b.Scenery("van.rear", room, new Vector3(x1, SkirtY, -Out), new Vector3(x1 + Skin, RoofY, Out), "livery", RoofY - SkirtY);
                b.Scenery("van.rear.lamp", room, new Vector3(x1 + Skin, 1.2f, 1.2f), new Vector3(x1 + Skin + 0.12f, 1.5f, 1.5f), "sign_danger", 0.3f);
            }

            Underframe(b, room, car, x0, x1);
        }

        // The rails: they do not move, being the same all the way along.
        string anywhere = Roof(SleeperTwo);
        float from = -LandBefore, to = Carriages * Pitch + LandBefore;
        foreach (float z in (float[])[-0.82f, 0.74f])
        {
            b.Scenery($"rail.{(z < 0f ? "n" : "s")}", anywhere, new Vector3(from, -1.58f, z), new Vector3(to, -1.44f, z + 0.08f), "gun_steel", 1f);
        }

        b.Scenery("rail.bed", anywhere, new Vector3(from, -1.62f, -1.5f), new Vector3(to, -1.57f, 1.5f), "coal", 3f);
    }

    /// <summary>
    /// One side of a carriage: a band below the window sills, a band above their heads, and the wall
    /// between one window and the next. The windows themselves are left open, since they are real.
    /// </summary>
    private static void Side(LevelBuilder b, string room, int car, float x0, float x1, bool south, float[] windows)
    {
        string id = $"car.{car}.skin.{(south ? "s" : "n")}";
        float z0 = south ? Out - Skin : -Out, z1 = south ? Out : -Out + Skin, tile = RoofY - SkirtY;
        b.Scenery($"{id}.low", room, new Vector3(x0, SkirtY, z0), new Vector3(x1, WindowSill, z1), "livery", tile);
        b.Scenery($"{id}.high", room, new Vector3(x0, WindowHead, z0), new Vector3(x1, RoofY, z1), "livery", tile);
        float from = x0;
        for (int i = 0; i <= windows.Length; i++)
        {
            float until = i < windows.Length ? x0 + windows[i] - WindowWidth / 2f : x1;
            if (until > from + 0.01f)
            {
                b.Scenery($"{id}.pier.{i}", room, new Vector3(from, WindowSill, z0), new Vector3(until, WindowHead, z1), "livery", tile);
            }

            from = i < windows.Length ? x0 + windows[i] + WindowWidth / 2f : x1;
        }
    }

    /// <summary>What a carriage rides on: a frame under the floor, a bogie at each end, and four wheels to a bogie.</summary>
    private static void Underframe(LevelBuilder b, string room, int car, float x0, float x1)
    {
        if (car == Engine)
        {
            return;
        }

        b.Scenery($"car.{car}.frame", room, new Vector3(x0 + 0.4f, -1.05f, -1.3f), new Vector3(x1 - 0.4f, SkirtY, 1.3f), "hull_plate", 2f);
        foreach ((string end, float x) in new[] { ("w", x0 + 1.6f), ("e", x1 - 4.6f) })
        {
            b.Scenery($"car.{car}.bogie.{end}", room, new Vector3(x, -1.3f, -1f), new Vector3(x + 3f, -1.05f, 1f), "hull_rust", 1.5f);
            foreach (float along in (float[])[0.4f, 2f])
            {
                foreach (float z in (float[])[-0.92f, 0.72f])
                {
                    b.Scenery($"car.{car}.wheel.{end}.{along:0.0}.{(z < 0f ? "n" : "s")}", room, new Vector3(x + along, -1.44f, z), new Vector3(x + along + 0.7f, -0.74f, z + 0.2f), "gun_black", 0.7f);
                }
            }
        }
    }

    /// <summary>
    /// The locomotive ahead of its cab: boiler and smokebox, chimney and dome, a running plate along each
    /// side over three driving wheels, the buffer beam and a headlamp; and the cab's own outside, with
    /// its side door and window left open in it and a roof that overhangs the footplate.
    /// </summary>
    private static void BuildLocomotive(LevelBuilder b, float e0)
    {
        string room = Cab;
        b.Scenery("engine.boiler", room, new Vector3(e0 + 1.6f, 0.3f, -1.35f), new Vector3(e0 + 14f, 2.5f, 1.35f), "hull_plate", 2f);
        b.Scenery("engine.smokebox", room, new Vector3(e0 + 0.6f, 0.2f, -1.45f), new Vector3(e0 + 1.6f, 2.6f, 1.45f), "gun_black", 1.5f);
        b.Scenery("engine.chimney", room, new Vector3(e0 + 1.1f, 2.6f, -0.35f), new Vector3(e0 + 1.8f, 3.7f, 0.35f), "gun_black", 1f);
        b.Scenery("engine.chimney.lip", room, new Vector3(e0 + 1f, 3.7f, -0.45f), new Vector3(e0 + 1.9f, 3.85f, 0.45f), "hull_rust", 1f);
        b.Scenery("engine.dome", room, new Vector3(e0 + 6.4f, 2.5f, -0.5f), new Vector3(e0 + 7.6f, 3.15f, 0.5f), "gun_steel", 1f);
        b.Scenery("engine.safety", room, new Vector3(e0 + 10.6f, 2.5f, -0.3f), new Vector3(e0 + 11.2f, 2.95f, 0.3f), "hull_rust", 1f);
        b.Scenery("engine.beam", room, new Vector3(e0 + 0.2f, -0.9f, -1.7f), new Vector3(e0 + 0.6f, -0.3f, 1.7f), "hazard_stripes", 0.6f);
        b.Scenery("engine.headlamp", room, new Vector3(e0 + 0.35f, 2.65f, -0.25f), new Vector3(e0 + 0.75f, 3.05f, 0.25f), "lamp_glow", 0.5f);
        b.Scenery("engine.frame", room, new Vector3(e0 + 0.6f, -1.05f, -1.3f), new Vector3(e0 + 20f, 0f, 1.3f), "hull_plate", 2f);
        foreach ((string side, float z) in new[] { ("n", -1.75f), ("s", 1.35f) })
        {
            b.Scenery($"engine.plate.{side}", room, new Vector3(e0 + 0.6f, 0.15f, z), new Vector3(e0 + 14f, 0.3f, z + 0.4f), "deck_plate", 1f);
            for (int wheel = 0; wheel < 3; wheel++)
            {
                float x = e0 + 4.2f + wheel * 2.6f;
                b.Scenery($"engine.wheel.{side}.{wheel}", room, new Vector3(x, -1.44f, z + 0.05f), new Vector3(x + 2f, 0.1f, z + 0.3f), "gun_black", 1f);
            }

            b.Scenery($"engine.rod.{side}", room, new Vector3(e0 + 4.6f, -0.75f, z), new Vector3(e0 + 11f, -0.6f, z + 0.06f), "gun_steel", 1f);
        }

        // The cab from outside. North: a wall with its window. South: a wall either side of the door and over it.
        float c0 = e0 + 14f, c1 = e0 + CarLength, door0 = e0 + 16.5f, door1 = e0 + 17.5f, tile = Ceiling - SkirtY;
        Side(b, room, Engine, c0, c1, south: false, [17f - 14f]);
        b.Scenery("cab.skin.s.west", room, new Vector3(c0, SkirtY, Out - Skin), new Vector3(door0, Ceiling, Out), "livery", tile);
        b.Scenery("cab.skin.s.east", room, new Vector3(door1, SkirtY, Out - Skin), new Vector3(c1, Ceiling, Out), "livery", tile);
        b.Scenery("cab.skin.s.over", room, new Vector3(door0, 2f, Out - Skin), new Vector3(door1, Ceiling, Out), "livery", tile);
        b.Scenery("cab.skin.s.sill", room, new Vector3(door0, SkirtY, Out - Skin), new Vector3(door1, -0.02f, Out), "livery", tile);
        b.Scenery("cab.roof", room, new Vector3(c0 - 0.4f, Ceiling, -Out - 0.15f), new Vector3(c1 + 0.5f, Ceiling + 0.15f, Out + 0.15f), "hull_plate", 2f);
        b.Scenery("cab.front.n", room, new Vector3(c0 - Skin, 0f, -Out), new Vector3(c0, Ceiling, -1.35f), "livery", tile);
        b.Scenery("cab.front.s", room, new Vector3(c0 - Skin, 0f, 1.35f), new Vector3(c0, Ceiling, Out), "livery", tile);
        b.Scenery("cab.rear", room, new Vector3(c1 - Skin, SkirtY, -Out), new Vector3(c1, 0f, Out), "livery", tile);
    }
}