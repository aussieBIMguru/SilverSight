using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Art;
using SilverSight.Sim;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Rendering;

/// <summary>
/// Draws the level's speedboats (<see cref="SpeedboatDef"/>) where the sim has them. Gavin, 29 Dec 2026, of the grey boxes that were there:
/// "can they be more like speed boats". Long, low and sharp, with a raked screen and two big outboards; under way it has its bow up,
/// slaps over the swell with its men holding on, and leaves a wake. One design, and our own.
/// </summary>
public sealed class SpeedboatView : IDisposable
{
    /// <summary>How far away one can still be drawn, in metres.</summary>
    private const float SeenMetres = 260f;

    /// <summary>How far its bow comes up under way, how far it pitches as it slaps, in radians, and how many slaps a second. First guesses.</summary>
    private const float BowUp = 0.1f, SlapPitch = 0.035f, SlapsASecond = 1.7f;

    /// <summary>The water's height on the hull, from the middle of the box that stands for it.</summary>
    private const float WaterLine = -0.27f;

    private static readonly Vector3 TowardsSun = Vector3.Normalize(new Vector3(-0.8f, 0.55f, 0.25f));
    private static readonly Vector3 Paint = new(1.15f, 1.08f, 0.98f), Foam = new(1.25f, 1.2f, 1.1f);

    private readonly record struct Part(Texture2D Texture, Mesh Mesh);

    private readonly record struct Now(bool There, Vector3 At, float Yaw, bool UnderWay);

    private readonly Now[] _now;
    private readonly Part[] _boat, _crew, _wake;

    /// <summary>Builds the one model. A level with no speedboats draws nothing.</summary>
    public SpeedboatView(GraphicsDevice device, Level level, TextureSet textures)
    {
        _now = new Now[level.Def.Speedboats.Count];
        Part[] Made(VehicleModel model) => _now.Length == 0 ? [] : [.. model.Builders.Select(pair => new Part(textures.Get(pair.Key), pair.Value.Upload(device)))];
        _boat = Made(Boat());
        _crew = Made(Crew());
        _wake = Made(Wake());
    }

    /// <summary>Takes from the sim where each is. Called before every redraw.</summary>
    public void Read(GameSim sim)
    {
        for (int i = 0; i < _now.Length; i++)
        {
            bool there = sim.SpeedboatAt(i, out N.Vector3 middle, out float yaw, out bool underWay);
            _now[i] = new Now(there, middle.ToXna(), yaw, underWay);
        }
    }

    /// <summary>Draws every one there is. Returns the triangles drawn.</summary>
    public int Draw(GraphicsDevice device, WorldEffect world, PortalView inView, Fog fog, N.Vector3 eye, double simSeconds)
    {
        int triangles = 0;
        for (int i = 0; inView.SeesSky && i < _now.Length; i++)
        {
            Now now = _now[i];
            if (!now.There || Vector3.Distance(now.At, eye.ToXna()) > SeenMetres)
            {
                continue;
            }

            Matrix heading = Matrix.CreateRotationY(now.Yaw) * Matrix.CreateTranslation(now.At), placed = heading;
            if (now.UnderWay)
            {
                // Up on its stern, and off the top of one swell on to the next.
                float slap = MathF.Sin((float)(simSeconds * SlapsASecond * MathHelper.TwoPi % MathHelper.TwoPi) + i * 2f);
                placed = Matrix.CreateTranslation(0f, 0f, -1.6f) * Matrix.CreateRotationX(BowUp + slap * SlapPitch) * Matrix.CreateTranslation(0f, 0.12f + MathF.Abs(slap) * 0.1f, 1.6f) * heading;
            }

            world.SetFog(fog);
            world.SetFacingLight(TowardsSun, 0.45f);
            triangles += Draw(device, world, _boat, placed, Paint);
            if (now.UnderWay)
            {
                triangles += Draw(device, world, _crew, placed, Paint);
                world.SetFacingLight(Vector3.Up, 0f);
                triangles += Draw(device, world, _wake, heading, Foam);
            }
        }

        world.SetFacingLight(Vector3.Up, 0f);
        world.SetTint(Vector3.One);
        world.SetWorld(Matrix.Identity);
        return triangles;
    }

    private static int Draw(GraphicsDevice device, WorldEffect world, Part[] parts, Matrix placed, Vector3 tint)
    {
        int triangles = 0;
        foreach (Part part in parts)
        {
            world.SetWorld(placed);
            world.SetTexture(part.Texture);
            world.SetTint(tint);
            world.Draw(device, part.Mesh);
            triangles += part.Mesh.TriangleCount;
        }

        return triangles;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (Part part in (Part[])[.. _boat, .. _crew, .. _wake])
        {
            part.Mesh.Dispose();
        }
    }

    // ---- The model, about the middle of the box that stands for it: bow to -Z, metres.

    // White-hulled, with the dark paint on top: the other way round, they were two smudges on the sea from the chair.
    private const string Side = "jacket_white", Deck = "car_paint", Stripe = "cloth_red", Glass = "glass_dark", Dark = "gun_black", Steel = "gun_steel";

    /// <summary>A slice across the hull: how far along, half its width at the rail and at the waterline, and the heights of its keel, its chine and its rail.</summary>
    private readonly record struct Rib(float Z, float Rail, float Chine, float Keel, float ChineY, float RailY);

    private static readonly Rib[] Hull =
    [
        new(-3.15f, 0.03f, 0.02f, 0.46f, 0.52f, 0.72f), new(-2.5f, 0.5f, 0.2f, 0.02f, 0.2f, 0.7f), new(-1.5f, 0.95f, 0.62f, -0.36f, 0f, 0.64f), new(-0.2f, 1.18f, 0.96f, -0.5f, -0.12f, 0.57f),
        new(1.4f, 1.22f, 1.06f, -0.52f, -0.16f, 0.52f), new(2.75f, 1.14f, 1.02f, -0.5f, -0.16f, 0.5f),
    ];

    /// <summary>Where the open well for the men begins and ends, half how wide it is, and its floor.</summary>
    private const float WellFront = -0.2f, WellBack = 2.45f, WellHalf = 0.88f, WellFloor = 0.02f;

    private static VehicleModel Boat()
    {
        VehicleModel model = new();
        for (int i = 0; i + 1 < Hull.Length; i++)
        {
            Rib front = Hull[i], back = Hull[i + 1];
            foreach (float side in (float[])[-1f, 1f])
            {
                Vector3 At(Rib rib, float half, float y) => new(side * half, y, rib.Z);
                Vector3 outward = new(side, -0.1f, 0f);
                float Mid(Rib rib, float up) => rib.ChineY + (rib.RailY - rib.ChineY) * up;
                float Wide(Rib rib, float up) => rib.Chine + (rib.Rail - rib.Chine) * up;

                // The bottom, the side, and one stripe along it.
                model.In(Dark).AddQuadFacing(At(front, front.Chine, front.ChineY), At(front, 0f, front.Keel), At(back, 0f, back.Keel), At(back, back.Chine, back.ChineY), Color.White, new Vector3(side, -1f, 0f), 1.4f);
                foreach ((string texture, float low, float high) in ((string, float, float)[])[(Side, 0f, 0.55f), (Stripe, 0.55f, 0.74f), (Side, 0.74f, 1f)])
                {
                    model.In(texture).AddQuadFacing(At(front, Wide(front, high), Mid(front, high)), At(front, Wide(front, low), Mid(front, low)), At(back, Wide(back, low), Mid(back, low)), At(back, Wide(back, high), Mid(back, high)), Color.White, outward, 1.4f);
                }

                // The deck: whole as far back as the well, and a strip down each side of it.
                bool open = back.Z > WellFront;
                float inFront = open ? WellHalf : 0f, inBack = open ? WellHalf : 0f;
                model.In(Deck).AddQuadFacing(At(front, inFront, front.RailY + (open ? 0f : 0.09f)), At(front, front.Rail, front.RailY), At(back, back.Rail, back.RailY), At(back, inBack, back.RailY + (open ? 0f : 0.09f)), Color.White, Vector3.UnitY, 1.4f);
            }
        }

        // The well: floor, sides, and the bulkhead under the dash.
        float rail = 0.55f;
        model.In(Steel).AddQuadFacing(new(-WellHalf, WellFloor, WellFront), new(-WellHalf, WellFloor, WellBack), new(WellHalf, WellFloor, WellBack), new(WellHalf, WellFloor, WellFront), Color.White, Vector3.UnitY, 1f);
        model.In(Dark).AddQuadFacing(new(-WellHalf, 0.66f, WellFront), new(-WellHalf, WellFloor, WellFront), new(WellHalf, WellFloor, WellFront), new(WellHalf, 0.66f, WellFront), Color.White, Vector3.UnitZ, 1f);
        foreach (float side in (float[])[-1f, 1f])
        {
            model.In(Deck).AddQuadFacing(new(side * WellHalf, rail, WellFront), new(side * WellHalf, WellFloor, WellFront), new(side * WellHalf, WellFloor, WellBack), new(side * WellHalf, rail - 0.04f, WellBack), Color.White, new Vector3(-side, 0f, 0f), 1.4f);
        }

        // The stern: a transom, and a shelf the engines hang from.
        Rib stern = Hull[^1];
        model.In(Side).AddQuadFacing(new(-stern.Rail, stern.RailY, stern.Z), new(-stern.Chine, stern.ChineY, stern.Z), new(stern.Chine, stern.ChineY, stern.Z), new(stern.Rail, stern.RailY, stern.Z), Color.White, Vector3.UnitZ, 1.4f);
        model.In(Dark).AddTriangle(new(-stern.Chine, stern.ChineY, stern.Z), new(0f, stern.Keel, stern.Z), new(stern.Chine, stern.ChineY, stern.Z), Vector2.Zero, Vector2.UnitY, Vector2.One, Color.White);
        model.Box(Deck, -1.1f, 0.3f, WellBack, 1.1f, 0.51f, stern.Z);

        // The screen, raked well back and wrapped round, with a rail along its top; the dash and the wheel behind it.
        Vector3 lowMid = new(0f, 0.68f, -1.05f), lowSide = new(0.92f, 0.6f, -0.35f), lowEnd = new(1.02f, 0.56f, 0.45f), highMid = new(0f, 1.13f, -0.42f), highSide = new(0.8f, 1.09f, 0.08f), highEnd = new(0.98f, 0.72f, 0.62f);
        foreach (float side in (float[])[-1f, 1f])
        {
            Vector3 S(Vector3 at) => at with { X = at.X * side };
            model.Sheet(Glass, S(highMid), S(lowMid), S(lowSide), S(highSide));
            model.Sheet(Glass, S(highSide), S(lowSide), S(lowEnd), S(highEnd));
            model.Sheet(Steel, S(highMid) + Vector3.UnitY * 0.05f, S(highMid), S(highSide), S(highSide) + Vector3.UnitY * 0.05f);
        }

        model.Box(Dark, -0.86f, 0.5f, -0.2f, 0.86f, 0.74f, 0.1f);
        model.Box(Steel, 0.2f, 0.62f, 0.1f, 0.6f, 0.92f, 0.16f);

        // Two seats, and a bench across the back.
        foreach (float x in (float[])[-0.45f, 0.4f])
        {
            model.Box(Stripe, x - 0.27f, WellFloor, 0.62f, x + 0.27f, 0.36f, 1.08f);
            model.Box(Stripe, x - 0.27f, 0.36f, 0.98f, x + 0.27f, 0.84f, 1.12f);
        }

        model.Box(Stripe, -0.85f, WellFloor, 1.85f, 0.85f, 0.38f, 2.42f);

        // Two outboards: a tall cowl leaning back, a red band, the leg, and the plate over the propeller.
        foreach (float x in (float[])[-0.42f, 0.42f])
        {
            model.Box(Dark, x - 0.22f, 0.36f, 2.72f, x + 0.22f, 1.02f, 3.3f);
            model.Box(Dark, x - 0.18f, 1.02f, 2.8f, x + 0.18f, 1.12f, 3.24f);
            model.Box(Stripe, x - 0.23f, 0.72f, 2.71f, x + 0.23f, 0.8f, 3.31f);
            model.Box(Steel, x - 0.09f, -0.6f, 2.84f, x + 0.09f, 0.36f, 3.12f);
            model.Box(Steel, x - 0.16f, -0.32f, 2.8f, x + 0.16f, -0.28f, 3.36f);
        }

        // Rails either side of the foredeck, meeting at the bow.
        foreach (float side in (float[])[-1f, 1f])
        {
            Vector3 fore = new(0f, 0.98f, -2.95f), aft = new(side * 0.84f, 0.92f, -1.35f);
            model.Sheet(Steel, fore + Vector3.UnitY * 0.04f, fore, aft, aft + Vector3.UnitY * 0.04f);
            model.Box(Steel, side * 0.84f - 0.02f, 0.6f, -1.37f, side * 0.84f + 0.02f, 0.94f, -1.33f);
            model.Box(Steel, side * 0.44f - 0.02f, 0.66f, -2.17f, side * 0.44f + 0.02f, 0.95f, -2.13f);
        }

        return model;
    }

    /// <summary>Three men holding on: one at the wheel, one beside him, one at the back. Boxes, as men are.</summary>
    private static VehicleModel Crew()
    {
        VehicleModel model = new();
        foreach ((float x, float z, float y) in ((float, float, float)[])[(0.4f, 0.72f, 0.36f), (-0.45f, 0.76f, 0.4f), (0.1f, 2.06f, 0.38f)])
        {
            model.Box("cloth_black", x - 0.23f, y, z - 0.14f, x + 0.23f, y + 0.62f, z + 0.16f);
            model.Box("skin", x - 0.1f, y + 0.64f, z - 0.13f, x + 0.1f, y + 0.86f, z + 0.11f);
            model.Box("cap_black", x - 0.12f, y + 0.8f, z - 0.15f, x + 0.12f, y + 0.93f, z + 0.13f);
            model.Box("cloth_black", x - 0.27f, y + 0.36f, z - 0.52f, x - 0.15f, y + 0.5f, z);
            model.Box("cloth_black", x + 0.15f, y + 0.36f, z - 0.52f, x + 0.27f, y + 0.5f, z);
        }

        return model;
    }

    /// <summary>What it does to the water: a sheet of spray thrown off each side of the bow, a boil under the engines, and a wake that widens.</summary>
    private static VehicleModel Wake()
    {
        const string foam = "river_foam";
        const float y = WaterLine + 0.05f;
        VehicleModel model = new();
        foreach (float side in (float[])[-1f, 1f])
        {
            Vector3 P(float x, float up, float z) => new(side * x, y + up, z);
            model.Sheet(foam, P(1.5f, 0.55f, 0.2f), P(0.5f, 0f, -1.6f), P(1.05f, 0f, 2.6f), P(2.5f, 0.12f, 3f));
            model.Sheet(foam, P(1f, 0.02f, 2.4f), P(3.9f, 0.02f, 16f), P(5.4f, 0.02f, 16f), P(2.4f, 0.02f, 2.4f));
        }

        model.Sheet(foam, new(-1f, y + 0.03f, 2.8f), new(-1.5f, y + 0.03f, 13f), new(1.5f, y + 0.03f, 13f), new(1f, y + 0.03f, 2.8f));

        // The rooster tail: two sheets crossed, leaning back off the propellers.
        model.Sheet(foam, new(-0.7f, y, 3.2f), new(-1.1f, y + 1.15f, 5.2f), new(1.1f, y + 1.15f, 5.2f), new(0.7f, y, 3.2f));
        model.Sheet(foam, new(-1f, y + 1.15f, 5.2f), new(-1.3f, y, 7.4f), new(1.3f, y, 7.4f), new(1f, y + 1.15f, 5.2f));
        return model;
    }
}
