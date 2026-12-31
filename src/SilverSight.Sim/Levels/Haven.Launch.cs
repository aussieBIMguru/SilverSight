using System.Numerics;
using SilverSight.Sim.Gear;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The three hatches, and what happens when the third dose is in: a shield comes down across the last gantry, and all three go.
public static partial class Haven
{
    /// <summary>The console clamped at the rail by each missile's hatch, in the order they are come to.</summary>
    public static IReadOnlyList<string> Hatches { get; } = ["hatch.1", "hatch.2", "hatch.3"];

    /// <summary>Seconds of holding Use for a dose; from the third to the engines; and how long a missile takes to be out of sight. First guesses.</summary>
    public const float DoseSeconds = 3.5f, FiresAfter = 4.5f, GoneSeconds = 8f;

    /// <summary>Seconds more that the second takes, with men on the ladders and nothing to stand behind. A first guess.</summary>
    private const float StiffHatchSeconds = 2f;

    /// <summary>Seconds after the third dose that the shield is down and the way on is open: long enough to have watched it go.</summary>
    public const float WayOnAfter = 11f;

    /// <summary>Half how wide a missile's flame is where it leaves the engine, and how long it is, in metres. First guesses.</summary>
    private const float FlameHalf = 0.9f, FlameLong = 6f;

    private const float LaunchClimbs = 62f, ShieldUp = 3.2f, HatchHigh = 1.15f;

    private static string FlameOf(int cylinder) => $"flame.{cylinder}.";

    private const string Shield = "silo.3.shield.";

    private static void BuildHatches(LevelBuilder b)
    {
        string[] cities = ["NEW YORK", "BEIJING", "SINGAPORE"];
        for (int i = 0; i < Hatches.Count; i++)
        {
            // Which side of the shaft its gantry is on: the last is entered from the other side.
            int cylinder = i + 1;
            float s = i == 2 ? 1f : -1f, y = HatchFloors[i], x = Cylinders[i].X, z = Cylinders[i].Y, rail = z + s * ShaftHalf;
            string gantry = HatchRooms[i], shaft = ShaftOf(cylinder);
            Vector3 Low(float x0, float y0, float a, float c) => new(x + x0, y + y0, MathF.Min(a, c));
            Vector3 Top(float x1, float y1, float a, float c) => new(x + x1, y + y1, MathF.Max(a, c));

            b.Prop($"hatch.stand.{cylinder}", gantry, Low(-0.45f, 0f, rail + s * 0.05f, rail + s * 0.45f), Top(0.45f, 0.95f, rail + s * 0.05f, rail + s * 0.45f), "gun_steel", 1f);
            b.Scenery($"hatch.desk.{cylinder}", gantry, Low(-0.42f, 0.95f, rail + s * 0.05f, rail + s * 0.4f), Top(0.42f, 1.32f, rail + s * 0.05f, rail + s * 0.4f), "console", 0.84f);

            // On the console's foot, and not over it: there it stood between the player and the missile.
            b.Scenery($"hatch.sign.{cylinder}", gantry, Low(-0.4f, 0.3f, rail + s * 0.45f, rail + s * 0.47f), Top(0.4f, 0.75f, rail + s * 0.45f, rail + s * 0.47f), "sign_danger", 0.9f);

            // The arm across the gap, and the open hatch it reaches into, with the light on inside.
            b.Staged($"hatch.arm.{cylinder}", shaft, Low(-0.07f, HatchHigh - 0.07f, rail, z + s * 2.2f), Top(0.07f, HatchHigh + 0.07f, rail, z + s * 2.2f), "gun_silver", 0.6f);
            string port = MissileOf(cylinder) + "port.";
            b.Staged(port + "frame", shaft, Low(-0.55f, HatchHigh - 0.6f, z + s * 1f, z + s * 2.2f), Top(0.55f, HatchHigh + 0.6f, z + s * 1f, z + s * 2.2f), "gun_steel", 1.1f);
            b.Staged(port + "light", shaft, Low(-0.42f, HatchHigh - 0.46f, z + s * 2.2f, z + s * 2.23f), Top(0.42f, HatchHigh + 0.46f, z + s * 2.2f, z + s * 2.23f), "lamp_green_glow", 0.9f);
            b.Staged(port + "door", shaft, Low(0.55f, HatchHigh - 0.55f, z + s * 2.12f, z + s * 2.2f), Top(1.55f, HatchHigh + 0.55f, z + s * 2.12f, z + s * 2.2f), "hatch_steel", 1.1f);
            b.BareLamp($"hatch.lamp.{cylinder}", gantry, new Vector3(x, y + 2.1f, rail + s * 0.5f), new Vector3(0.5f, 1.2f, 0.6f), 5f);

            b.Device(new DeviceDef
            {
                Id = Hatches[i], Room = gantry, Position = new Vector3(x, y + HatchHigh, rail + s * 0.42f), Kind = DeviceKind.Recorder, UseSeconds = DoseSeconds + (i == 1 ? StiffHatchSeconds : 0f), Armoured = true, Needed = true,
                Says = new DeviceWords($"PUT THE COMPOUND IN: {cities[i]}", $"{cities[i]}: COMPOUND IN", "COMPOUND IN"),
            });

            // What it stands on, once it is standing on it. Only where it is: what is seen there is fire and smoke thrown off it all the
            // way up (GamePresenter.LaunchTrail). It was two boxes with a flame painted on them, and looked it (Gavin, 31 Dec 2026).
            float foot = y - MissileUnder;
            b.Add(new PropDef(FlameOf(cylinder) + "1", shaft, new Vector3(x - FlameHalf, foot - 1f - FlameLong, z - FlameHalf), new Vector3(x + FlameHalf, foot - 1f, z + FlameHalf), "flame_glow", 2.4f, Scenery: true, Breaks: LevelBuilder.BarrierShots) { Model = PropModels.Unseen });
        }

        // Across the last gantry's rail, waiting above it: thick glass on a steel foot, to watch it go through.
        float line = Cylinders[2].Y + ShaftHalf, high = Bottom + ShieldUp;
        void Leaf(string id, float from, float to, string texture, float metres) => b.Staged(Shield + id, ShaftOf(3), new Vector3(-ShaftHalf, high + from, line - 0.14f), new Vector3(ShaftHalf, high + to, line - 0.02f), texture, metres);
        Leaf("low", 0f, 0.9f, "blast_shield", 0.9f);
        Leaf("glass", 0.9f, ShieldUp - 0.12f, "armoured_glass", 1.4f);
        Leaf("high", ShieldUp - 0.12f, ShieldUp, "gun_steel", 1f);
    }

    /// <summary>All that the third dose sets off.</summary>
    private static SceneChangeDef[] Launches(LevelBuilder b)
    {
        string[] Named(string start) => [.. Enumerable.Range(1, 3).SelectMany(n => b.PropsOf(ShaftOf(n))).Select(prop => prop.Id).Where(id => id.StartsWith(start, StringComparison.Ordinal))];

        // Whether the third dose was in or the count ran out first, they go, and it is seen, heard and felt.
        SceneChangeDef then = new(DoseThree) { AfterSeconds = FiresAfter, WhenClockOut = LaunchClock };
        string[] missiles = [.. Named("missile.1."), .. Named("missile.2."), .. Named("missile.3.")], flames = Named("flame.");
        return
        [
            then with { AfterSeconds = 1.6f, Moves = Named(Shield), Travel = new Vector3(0f, -ShieldUp, 0f), TravelSeconds = 1.3f, Rumble = 0.3f },
            then with { Shows = flames, Hides = [.. Named("missile.stop."), .. Named("hatch.arm.")], Rumble = 1f },
            then with { AfterSeconds = FiresAfter + 0.8f, Moves = [.. missiles, .. flames], Travel = new Vector3(0f, LaunchClimbs, 0f), TravelSeconds = GoneSeconds, Quickens = true, Hides = [.. missiles, .. flames], Rumble = 0.9f },
            then with { AfterSeconds = FiresAfter + 2.4f, Rumble = 0.8f },
            then with { AfterSeconds = FiresAfter + 4f, Rumble = 0.6f },
            .. Wrecked(b),
        ];
    }
}
