using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The trucks (Gavin, 28 Dec 2026: "the trucks look a bit odd as a texture, can they be 3D'd up a bit"): round wheels, sloped
// trays, bonnets and screens, made of flat panels round the plain boxes that stop bodies and rounds.
public static partial class Quarry
{
    private const string Tyre = "tyre_wall", Olive = "paint_olive", Canvas = "cloth_khaki";

    /// <summary>Where a point of a vehicle is, given forward from its nose, up from the ground and across from its left side.</summary>
    private delegate Vector3 Place(float forward, float up, float across);

    /// <summary>A shape cut out of flat sheet, seen from the side, and given a width: both its sides and all round its edge.</summary>
    /// <param name="b">The level being written.</param>
    /// <param name="id">Its name.</param>
    /// <param name="room">The ground it stands on.</param>
    /// <param name="at">The vehicle it is part of.</param>
    /// <param name="side">Its outline, forward and up, in order.</param>
    /// <param name="near">Where across the vehicle it begins.</param>
    /// <param name="far">Where across it ends.</param>
    /// <param name="texture">What it is made of.</param>
    /// <param name="metres">Metres for a repeat of that.</param>
    /// <param name="edge">What its edge is made of, if not the same.</param>
    private static void Cut(LevelBuilder b, string id, string room, Place at, (float Forward, float Up)[] side, float near, float far, string texture, float metres, string? edge = null)
    {
        (float Forward, float Up) middle = (side.Average(point => point.Forward), side.Average(point => point.Up));
        Vector3 centre = at(middle.Forward, middle.Up, (near + far) / 2f), across = at(0f, 0f, 1f) - at(0f, 0f, 0f);
        b.Panel(new PanelDef($"{id}.near", room, [.. side.Select(point => at(point.Forward, point.Up, near))], -across, texture, metres));
        b.Panel(new PanelDef($"{id}.far", room, [.. side.Select(point => at(point.Forward, point.Up, far))], across, texture, metres));
        for (int i = 0; i < side.Length; i++)
        {
            (float Forward, float Up) p = side[i], q = side[(i + 1) % side.Length];
            Vector3[] strip = [at(p.Forward, p.Up, near), at(q.Forward, q.Up, near), at(q.Forward, q.Up, far), at(p.Forward, p.Up, far)];
            Vector3 out1 = (strip[0] + strip[2]) / 2f - centre;
            b.Panel(new PanelDef($"{id}.edge.{i + 1}", room, strip, out1 - across * Vector3.Dot(out1, across), edge ?? texture, metres));
        }
    }

    /// <summary>A round wheel: a tyre with ten sides, a hub picture on its outer face, and a box inside it that stops things.</summary>
    private static void Wheel(LevelBuilder b, string id, string room, Place at, float forward, float across, float high, float thick, bool outerIsNear)
    {
        const int sides = 10;
        float r = high / 2f, box = r * 0.66f;
        (float, float)[] round = [.. Enumerable.Range(0, sides).Select(i => (forward + r * MathF.Cos((i + 0.5f) * MathF.Tau / sides), r + r * MathF.Sin((i + 0.5f) * MathF.Tau / sides)))];
        Cut(b, id, room, at, round, across, across + thick, Tyre, 0.8f);
        Vector3 out1 = at(0f, 0f, outerIsNear ? -1f : 1f) - at(0f, 0f, 0f);
        float face = outerIsNear ? across - 0.012f : across + thick + 0.012f;
        float hub = r * 0.62f;
        b.Panel(new PanelDef($"{id}.hub", room, [.. Enumerable.Range(0, sides).Select(i => at(forward + hub * MathF.Cos(i * MathF.Tau / sides), r + hub * MathF.Sin(i * MathF.Tau / sides), face))], out1, "wheel_hub", hub * 2f) { Centred = true });
        Solid(b, id + ".solid", room, at, (forward - box, r - box, across + 0.03f), (forward + box, r + box, across + thick - 0.03f), "gun_black");
    }

    private static void Solid(LevelBuilder b, string id, string room, Place at, (float F, float U, float A) from, (float F, float U, float A) to, string texture, float metres = 1f)
    {
        Vector3 a = at(from.F, from.U, from.A), c = at(to.F, to.U, to.A);
        b.Prop(id, room, Vector3.Min(a, c), Vector3.Max(a, c), texture, metres);
    }

    private static void Bolted(LevelBuilder b, string id, string room, Place at, (float F, float U, float A) from, (float F, float U, float A) to, string texture, float metres = 1f)
    {
        Vector3 a = at(from.F, from.U, from.A), c = at(to.F, to.U, to.A);
        b.Scenery(id, room, Vector3.Min(a, c), Vector3.Max(a, c), texture, metres);
    }

    /// <summary>A dump truck stood where it was left on the last day: round wheels, a cab with a raked screen, and a tray full of stone that slopes up at its tail and has a lip over the cab.</summary>
    private static void DumpTruck(LevelBuilder b, string id, string room, float x, float y, float z, float wide, float deep)
    {
        const float wheel = 1.36f, tyre = 0.5f;
        bool along = wide > deep;
        float length = along ? wide : deep, width = along ? deep : wide;

        // Written nose to the west; turned a quarter for one that points north.
        Vector3 At(float forward, float up, float across) => along ? new Vector3(x - length / 2f + forward, y + up, z - width / 2f + across) : new Vector3(x - width / 2f + across, y + up, z - length / 2f + forward);
        Solid(b, id, room, At, (0.35f, 0.45f, tyre), (length - 0.35f, 1.2f, width - tyre), "gun_black", 2f);
        foreach (float axle in (float[])[1.05f, length - 1.35f])
        {
            Wheel(b, $"{id}.wheel.{axle:0}.near", room, At, axle, 0f, wheel, tyre, outerIsNear: true);
            Wheel(b, $"{id}.wheel.{axle:0}.far", room, At, axle, width - tyre, wheel, tyre, outerIsNear: false);
        }

        // The cab: a bonnet, a raked screen, and a roof under the tray's lip.
        Cut(b, $"{id}.cab", room, At, [(0.16f, 0.85f), (0.16f, 1.5f), (0.5f, 1.62f), (0.82f, 2.4f), (1.72f, 2.4f), (1.72f, 0.85f)], 0.42f, width - 0.42f, Yellow, 2f);
        Solid(b, $"{id}.cab.solid", room, At, (0.55f, 1.2f, 0.45f), (1.7f, 2.3f, width - 0.45f), "gun_black", 2f);
        b.Panel(new PanelDef($"{id}.screen", room, [At(0.535f, 1.72f, 0.56f), At(0.775f, 2.29f, 0.56f), At(0.775f, 2.29f, width - 0.56f), At(0.535f, 1.72f, width - 0.56f)], At(-1f, 0.4f, 0f) - At(0f, 0f, 0f), DarkGlass, 1.4f));
        foreach ((string side, float across, float faces) in ((string, float, float)[])[("near", 0.405f, -1f), ("far", width - 0.405f, 1f)])
        {
            b.Panel(new PanelDef($"{id}.window.{side}", room, [At(0.74f, 1.72f, across), At(0.96f, 2.28f, across), At(1.58f, 2.28f, across), At(1.58f, 1.72f, across)], At(0f, 0f, faces) - At(0f, 0f, 0f), DarkGlass, 1.4f));
        }

        Bolted(b, $"{id}.grille", room, At, (0.1f, 0.92f, 0.8f), (0.16f, 1.42f, width - 0.8f), "gun_black", 0.5f);
        Bolted(b, $"{id}.bumper", room, At, (0f, 0.5f, 0.15f), (0.2f, 0.8f, width - 0.15f), "hazard_stripes", 1f);

        // The tray, with ribs down its sides, and the load in it.
        float rim = 2.55f;
        Cut(b, $"{id}.tray", room, At, [(1.86f, 1.3f), (1.86f, rim), (length, rim), (length, 2.05f), (length - 0.8f, 1.3f)], 0.04f, width - 0.04f, Yellow, 2f);
        Solid(b, $"{id}.tray.solid", room, At, (1.95f, 1.32f, 0.1f), (length - 0.75f, rim - 0.05f, width - 0.1f), "gun_black", 2f);
        Cut(b, $"{id}.lip", room, At, [(0.3f, rim + 0.02f), (0.3f, rim + 0.14f), (1.95f, rim + 0.06f), (1.95f, rim - 0.1f)], 0.1f, width - 0.1f, Yellow, 2f);
        for (int i = 0; i < 3; i++)
        {
            float rib = 2.5f + i * (length - 3.6f) / 2.6f;
            Bolted(b, $"{id}.rib.{i + 1}.near", room, At, (rib, 1.4f, -0.02f), (rib + 0.14f, rim, 0.04f), Yellow, 2f);
            Bolted(b, $"{id}.rib.{i + 1}.far", room, At, (rib, 1.4f, width - 0.04f), (rib + 0.14f, rim, width + 0.02f), Yellow, 2f);
        }

        // Four slopes of rubble to a ridge.
        Vector3 nose = At(2.9f, rim + 0.5f, width / 2f), tail = At(length - 1.2f, rim + 0.42f, width / 2f);
        Vector3 a0 = At(1.95f, rim - 0.02f, 0.14f), a1 = At(length - 0.1f, rim - 0.02f, 0.14f), c0 = At(1.95f, rim - 0.02f, width - 0.14f), c1 = At(length - 0.1f, rim - 0.02f, width - 0.14f);
        b.Panel(new PanelDef($"{id}.load.near", room, [a0, a1, tail, nose], Vector3.UnitY, LitRock, 2.6f));
        b.Panel(new PanelDef($"{id}.load.far", room, [c0, c1, tail, nose], Vector3.UnitY, PlainRock, 2.6f));
        b.Panel(new PanelDef($"{id}.load.nose", room, [a0, c0, nose], Vector3.UnitY, PlainRock, 2.6f));
        b.Panel(new PanelDef($"{id}.load.tail", room, [a1, c1, tail], Vector3.UnitY, PlainRock, 2.6f));
        ShadowOf(b, id, room, x + wide / 2f, z, deep, 2.6f);
    }

    /// <summary>An army lorry with a canvas back, nose to the south and ready to go.</summary>
    private static void BuildTruck(LevelBuilder b)
    {
        const float x0 = 2.4f, wide = 2.4f, nose = 64.8f, length = 7.2f, wheel = 1.02f;
        Vector3 At(float forward, float up, float across) => new(x0 + across, RimY + up, nose - forward);
        Solid(b, "truck.chassis", Yard, At, (0.2f, 0.5f, 0.4f), (length - 0.1f, 0.85f, wide - 0.4f), "gun_black", 2f);
        foreach (float at in (float[])[0.95f, 4.9f, 6.1f])
        {
            Wheel(b, $"truck.wheel.{at:0}.near", Yard, At, at, 0.02f, wheel, 0.36f, outerIsNear: true);
            Wheel(b, $"truck.wheel.{at:0}.far", Yard, At, at, wide - 0.38f, wheel, 0.36f, outerIsNear: false);
        }

        // Bonnet and cab in one: down at the nose, a raked screen, a flat roof.
        Cut(b, "truck.bonnet", Yard, At, [(0.08f, 0.75f), (0.08f, 1.4f), (1.3f, 1.62f), (1.3f, 0.75f)], 0.42f, wide - 0.42f, Olive, 1.6f);
        Solid(b, "truck.bonnet.solid", Yard, At, (0.12f, 0.85f, 0.46f), (1.3f, 1.38f, wide - 0.46f), "gun_black", 2f);
        Cut(b, "truck.cab", Yard, At, [(1.24f, 0.75f), (1.24f, 1.64f), (1.56f, 2.42f), (2.75f, 2.42f), (2.75f, 0.75f)], 0.1f, wide - 0.1f, Olive, 1.6f);
        Solid(b, "truck.cab.solid", Yard, At, (1.6f, 0.85f, 0.14f), (2.72f, 2.36f, wide - 0.14f), "gun_black", 2f);
        b.Panel(new PanelDef("truck.screen", Yard, [At(1.265f, 1.73f, 0.24f), At(1.505f, 2.32f, 0.24f), At(1.505f, 2.32f, wide - 0.24f), At(1.265f, 1.73f, wide - 0.24f)], new Vector3(0f, 0.4f, 1f), DarkGlass, 1.2f));
        foreach ((string side, float across, float faces) in ((string, float, float)[])[("near", 0.085f, -1f), ("far", wide - 0.085f, 1f)])
        {
            b.Panel(new PanelDef($"truck.window.{side}", Yard, [At(1.52f, 1.7f, across), At(1.72f, 2.28f, across), At(2.55f, 2.28f, across), At(2.55f, 1.7f, across)], new Vector3(faces, 0f, 0f), DarkGlass, 1.2f));
        }

        foreach ((string side, float a0) in ((string, float)[])[("near", 0.02f), ("far", wide - 0.44f)])
        {
            Cut(b, $"truck.guard.{side}", Yard, At, [(0.3f, 0.98f), (0.42f, 1.14f), (1.4f, 1.14f), (1.75f, 0.72f), (1.62f, 0.68f), (1.32f, 1.04f), (0.5f, 1.04f)], a0, a0 + 0.42f, Olive, 1.6f);
            Bolted(b, $"truck.lamp.{side}", Yard, At, (0.02f, 1.02f, a0 + 0.44f - (side == "far" ? 0.38f : 0f)), (0.08f, 1.28f, a0 + 0.76f - (side == "far" ? 0.38f : 0f)), "lamp_glow", 0.3f);
        }

        Bolted(b, "truck.grille", Yard, At, (0.05f, 0.85f, 0.88f), (0.08f, 1.34f, wide - 0.88f), "gun_black", 0.5f);
        Bolted(b, "truck.bumper", Yard, At, (-0.08f, 0.52f, 0.1f), (0.08f, 0.76f, wide - 0.1f), Olive, 1.6f);

        // The back: a drop-sided bed, and canvas over hoops.
        Solid(b, "truck.bed", Yard, At, (2.85f, 0.85f, 0f), (length, 1.42f, wide), Olive, 1.6f);
        (float Across, float Up)[] hoop = [(0.06f, 1.42f), (0.06f, 2.35f), (0.4f, 2.78f), (1.2f, 2.94f), (2f, 2.78f), (2.34f, 2.35f), (2.34f, 1.42f)];
        Solid(b, "truck.canvas.solid", Yard, At, (3f, 1.42f, 0.12f), (length - 0.1f, 2.4f, wide - 0.12f), "gun_black", 2f);
        for (int i = 0; i + 1 < hoop.Length; i++)
        {
            Vector3 out1 = At(0f, (hoop[i].Up + hoop[i + 1].Up) / 2f, (hoop[i].Across + hoop[i + 1].Across) / 2f) - At(0f, 1.9f, 1.2f);
            b.Panel(new PanelDef($"truck.canvas.{i + 1}", Yard, [At(2.9f, hoop[i].Up, hoop[i].Across), At(length - 0.04f, hoop[i].Up, hoop[i].Across), At(length - 0.04f, hoop[i + 1].Up, hoop[i + 1].Across), At(2.9f, hoop[i + 1].Up, hoop[i + 1].Across)], out1, Canvas, 1.4f));
        }

        b.Panel(new PanelDef("truck.canvas.front", Yard, [.. hoop.Select(point => At(2.9f, point.Up, point.Across))], Vector3.UnitZ, Canvas, 1.4f));
        b.Panel(new PanelDef("truck.canvas.back", Yard, [.. hoop.Select(point => At(length - 0.04f, point.Up, point.Across))], -Vector3.UnitZ, "gun_black", 1.4f));
        ShadowOf(b, "truck", Yard, x0 + wide, nose - length / 2f, length, 2.9f);
    }
}