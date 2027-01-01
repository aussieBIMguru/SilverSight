using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Art;
using SilverSight.Sim;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Rendering;

/// <summary>
/// Draws the level's jet (<see cref="JetDef"/>) where the sim has it, from outside and from the pilot's seat. One design, and our own: a
/// flat black dart for two who sit side by side, all facets, with its engines buried in its back and two fins that lean in.
/// </summary>
public sealed class JetView : IDisposable
{
    /// <summary>How far the canopy is raised while nobody is in it, in radians, and how long after they are in it takes to come down, in seconds. First guesses.</summary>
    private const float CanopyUp = 0.75f, CanopySeconds = 1.3f;

    private static readonly Vector3 TowardsMoon = Vector3.Normalize(new Vector3(0.5f, 0.8f, 0.3f));
    private static readonly Vector3 Night = new(0.42f, 0.45f, 0.54f), Inside = new(0.75f, 0.82f, 0.85f);

    private readonly record struct Part(Texture2D Texture, Mesh Mesh, bool Glow);

    private readonly Part[] _hull, _canopy, _cockpit, _flame;
    private readonly bool _any;
    private Matrix _turn = Matrix.Identity;
    private Vector3 _foot;
    private float _canopyUp, _throttle;
    private bool _aboard, _moving, _wrecked;

    /// <summary>Builds the one model. A level with no jet draws nothing.</summary>
    public JetView(GraphicsDevice device, Level level, TextureSet textures)
    {
        _any = level.Def.Mission?.Jet is not null;
        Part[] Made(VehicleModel model) => !_any ? [] : [.. model.Builders.Select(pair => new Part(textures.Get(pair.Key), pair.Value.Upload(device), pair.Key.EndsWith(RoomMeshBuilder.GlowSuffix, StringComparison.OrdinalIgnoreCase)))];
        _hull = Made(Hull());
        _canopy = Made(Canopy());
        _cockpit = Made(Cockpit());
        _flame = Made(Flame());
    }

    /// <summary>How far the eye is drawn from where the last step left it, for whoever is in it; see <see cref="GearView.WithTheEye"/>.</summary>
    public N.Vector3 WithTheEye { get; set; }

    /// <summary>How far up the canopy is, 0 to 1. Pure.</summary>
    public static float CanopyOf(JetStage stage, float seconds) => stage switch
    {
        JetStage.Parked or JetStage.Mounting => 1f,
        JetStage.Seated => 1f - Math.Clamp(seconds / CanopySeconds, 0f, 1f),

        // Started at once, it has not quite shut.
        _ => 0f,
    };

    /// <summary>Takes from the sim where it is. Called before every redraw.</summary>
    public void Read(GameSim sim)
    {
        if (!_any)
        {
            return;
        }

        _turn = Matrix.CreateFromYawPitchRoll(sim.JetYaw, sim.JetPitch, sim.JetRoll);
        _foot = sim.JetFoot.ToXna();
        _aboard = sim.InJet;
        _moving = sim.JetStage is JetStage.Rolling or JetStage.Airborne or JetStage.Over or JetStage.Falling;
        _wrecked = sim.JetStage == JetStage.Ditched;
        _throttle = sim.JetThrottle;
        _canopyUp += (CanopyOf(sim.JetStage, sim.JetSeconds) * CanopyUp - _canopyUp) * (sim.JetStage == JetStage.Parked ? 1f : 0.12f);
    }

    /// <summary>Draws it. Returns the triangles drawn.</summary>
    public int Draw(GraphicsDevice device, WorldEffect world, PortalView inView, Fog fog)
    {
        if (!_any || !inView.SeesSky || _wrecked)
        {
            return 0;
        }

        Matrix placed = _turn * Matrix.CreateTranslation(_aboard ? _foot + WithTheEye.ToXna() : _foot);
        world.SetFog(fog);
        world.SetFacingLight(TowardsMoon, 0.5f);
        int triangles = Draw(device, world, _hull, placed, Night);

        // The canopy turns about its back edge.
        Vector3 hinge = new(0f, SillY, GlassBack);
        triangles += Draw(device, world, _canopy, Matrix.CreateTranslation(-hinge) * Matrix.CreateRotationX(_canopyUp) * Matrix.CreateTranslation(hinge) * placed, Night);
        world.SetFacingLight(Vector3.Up, 0f);
        triangles += Draw(device, world, _cockpit, placed, Inside);
        if (_moving && _throttle > 0f)
        {
            triangles += Draw(device, world, _flame, placed, Vector3.One);
        }

        world.SetTint(Vector3.One);
        world.SetWorld(Matrix.Identity);
        return triangles;
    }

    private static int Draw(GraphicsDevice device, WorldEffect world, Part[] parts, Matrix placed, Vector3 tint)
    {
        int triangles = 0;
        world.SetWorld(placed);
        foreach (Part part in parts)
        {
            world.SetTexture(part.Texture);
            world.SetTint(part.Glow ? Vector3.One : tint);
            world.Draw(device, part.Mesh);
            triangles += part.Mesh.TriangleCount;
        }

        return triangles;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (Part part in (Part[])[.. _hull, .. _canopy, .. _cockpit, .. _flame])
        {
            part.Mesh.Dispose();
        }
    }

    // ---- The model: nose to -Z, metres, from the point on the deck under its middle. The pilot's eyes are at GameSim.JetEye.

    private const string Skin = "plane_skin", Under = "cloth_charcoal", Steel = "gun_steel", Glass = "glass_dark", Dark = "cloth_black", Tyre = "cloth_black";

    /// <summary>The cockpit's opening: its front, its back, half its width at each, and the height of its sill.</summary>
    private const float GlassFront = -5.5f, GlassBack = -2.6f, HalfFront = 0.86f, HalfBack = 1.12f, SillY = 2.32f;

    /// <summary>A slice across the body: how far along, half its width at the edge and across its flat top, and the heights of its belly, its edge and its top.</summary>
    private readonly record struct Rib(float Z, float Edge, float Top, float Belly, float EdgeY, float TopY);

    private static readonly Rib[] Body =
    [
        new(-8.6f, 0.04f, 0.02f, 1.62f, 1.68f, 1.7f), new(GlassFront, 1.25f, HalfFront, 1.3f, 1.74f, SillY), new(GlassBack, 2.1f, HalfBack, 1.16f, 1.8f, SillY),
        new(0.6f, 2.7f, 1.2f, 1.1f, 1.8f, 2.72f), new(4.6f, 2.7f, 1.3f, 1.16f, 1.78f, 2.46f), new(7.2f, 2.3f, 1.5f, 1.5f, 1.76f, 1.98f),
    ];

    /// <summary>The body, the wings, the fins, the engines' mouths and ends, and what it stands on.</summary>
    internal static VehicleModel Hull()
    {
        VehicleModel model = new();
        for (int i = 0; i + 1 < Body.Length; i++)
        {
            Rib front = Body[i], back = Body[i + 1];
            bool open = front.Z == GlassFront;
            foreach (float side in (float[])[-1f, 1f])
            {
                Vector3 Edge(Rib rib) => new(side * rib.Edge, rib.EdgeY, rib.Z);
                Vector3 Top(Rib rib) => new(side * rib.Top, rib.TopY, rib.Z);
                Vector3 Belly(Rib rib) => new(side * rib.Edge * 0.55f, rib.Belly, rib.Z);
                model.Plate(Skin, Top(front), Edge(front), Edge(back), Top(back), new Vector3(side * 0.5f, 1f, 0f), 2.4f);
                model.Plate(Under, Edge(front), Belly(front), Belly(back), Edge(back), new Vector3(side, -1f, 0f), 2.4f);
                if (!open)
                {
                    // The top is two facets with a ridge between, but for where the two of them sit.
                    Vector3 Ridge(Rib rib) => new(0f, rib.TopY + (rib.Z > GlassBack + 0.1f ? 0.16f : 0.03f), rib.Z);
                    model.Plate(Skin, Ridge(front), Top(front), Top(back), Ridge(back), Vector3.UnitY, 2.4f);
                }
            }

            model.Plate(Under, new(-front.Edge * 0.55f, front.Belly, front.Z), new(front.Edge * 0.55f, front.Belly, front.Z), new(back.Edge * 0.55f, back.Belly, back.Z), new(-back.Edge * 0.55f, back.Belly, back.Z), -Vector3.UnitY, 2.4f);
        }

        // Shut across the back, with two flat slots for what comes out of it.
        Rib stern = Body[^1];
        model.Plate(Under, new(-stern.Edge, stern.EdgeY, stern.Z), new(-stern.Top, stern.TopY, stern.Z), new(stern.Top, stern.TopY, stern.Z), new(stern.Edge, stern.EdgeY, stern.Z), Vector3.UnitZ);
        model.Plate(Under, new(-stern.Edge, stern.EdgeY, stern.Z), new(stern.Edge, stern.EdgeY, stern.Z), new(stern.Edge * 0.55f, stern.Belly, stern.Z), new(-stern.Edge * 0.55f, stern.Belly, stern.Z), Vector3.UnitZ);

        foreach (float side in (float[])[-1f, 1f])
        {
            // A wing swept well back with its end cut off on the slant, a tail fin that leans in, and an engine's mouth on the shoulder.
            model.Wing(Skin, new(side * 1.9f, 1.8f, -2.9f), new(side * 2.5f, 1.78f, 5.4f), new(side * 6.4f, 1.72f, 3.6f), new(side * 6.1f, 1.72f, 5.6f), Vector3.UnitY, 0.3f);
            model.Skin(Skin, new(side * 1.75f, 2.1f, 4.2f), new(side * 1.05f, 3.75f, 6.4f), new(side * 1.05f, 3.75f, 7.3f), new(side * 1.75f, 1.95f, 7.0f), 2.4f);
            model.Box(Under, side * 1.66f - 0.5f, 2.12f, -1.2f, side * 1.66f + 0.5f, 2.62f, 1.6f);
            model.Box(Steel, side * 0.95f - 0.55f, 1.66f, 7.1f, side * 0.95f + 0.55f, 1.86f, 7.34f);

            // The main wheels, under the wings' roots.
            model.Box(Steel, side * 1.7f - 0.08f, 0.5f, 1.52f, side * 1.7f + 0.08f, 1.4f, 1.68f);
            model.Box(Tyre, side * 1.7f - 0.16f, 0f, 1.2f, side * 1.7f + 0.16f, 0.76f, 2f);
        }

        model.Box(Steel, -0.07f, 0.4f, -5.08f, 0.07f, 1.4f, -4.94f);
        model.Box(Tyre, -0.2f, 0f, -5.3f, 0.2f, 0.58f, -4.72f);
        return model;
    }

    /// <summary>The glass over the two seats: three panes ahead, one to a side, and a solid back. Seen only from outside, so that it is clear from in it.</summary>
    internal static VehicleModel Canopy()
    {
        VehicleModel model = new();
        Vector3 topFront = new(0.5f, 3.08f, -4.55f), topBack = new(0.66f, 3.14f, -3.1f);
        Vector3 lowFront = new(HalfFront, SillY, GlassFront), lowBack = new(HalfBack, SillY, GlassBack);
        Vector3 M(Vector3 at) => at with { X = -at.X };
        model.Plate(Glass, M(topFront), M(lowFront), lowFront, topFront, new Vector3(0f, 0.5f, -1f));
        model.Plate(Glass, M(topFront), topFront, topBack, M(topBack), Vector3.UnitY);
        model.Plate(Skin, M(topBack), topBack, lowBack, M(lowBack), new Vector3(0f, 0.6f, 1f));
        foreach (float side in (float[])[-1f, 1f])
        {
            Vector3 S(Vector3 at) => at with { X = at.X * side };
            model.Plate(Glass, S(topFront), S(lowFront), S(lowBack), S(topBack), new Vector3(side, 0.3f, 0f));

            // The frame, which is what the two of them see of it: up each front corner, and back along the top.
            Strut(model, S(lowFront), S(topFront), 0.035f);
            Strut(model, S(topFront), S(topBack), 0.035f);
        }

        Strut(model, M(topFront), topFront, 0.035f);
        return model;
    }

    /// <summary>A bar from one point to another, seen from every side.</summary>
    private static void Strut(VehicleModel model, Vector3 from, Vector3 to, float half)
    {
        Vector3 along = Vector3.Normalize(to - from), across = Vector3.Normalize(Vector3.Cross(along, MathF.Abs(along.Y) > 0.9f ? Vector3.UnitX : Vector3.UnitY)) * half, up = Vector3.Cross(across, along);
        model.Skin(Dark, from + across, to + across, to - across, from - across);
        model.Skin(Dark, from + up, to + up, to - up, from - up);
    }

    /// <summary>What they sit in: a tub, two seats, a sloping board of dials under a hood, a console between, and a stick each.</summary>
    internal static VehicleModel Cockpit()
    {
        const float floor = 1.42f, board = -4.98f;
        VehicleModel model = new();
        model.Plate("cockpit_shell", new(-HalfFront, floor, GlassFront), new(HalfFront, floor, GlassFront), new(HalfBack, floor, GlassBack), new(-HalfBack, floor, GlassBack), Vector3.UnitY);
        model.Plate("cockpit_shell", new(-HalfBack, SillY, GlassBack), new(HalfBack, SillY, GlassBack), new(HalfBack, floor, GlassBack), new(-HalfBack, floor, GlassBack), -Vector3.UnitZ);
        foreach (float side in (float[])[-1f, 1f])
        {
            model.Plate("cockpit_shell", new(side * HalfFront, SillY, GlassFront), new(side * HalfFront, floor, GlassFront), new(side * HalfBack, floor, GlassBack), new(side * HalfBack, SillY, GlassBack), new Vector3(-side, 0f, 0f));

            // A shelf of switches outside each of them, and a padded sill over it.
            model.Box(Dark, side * 0.96f - 0.1f, 1.95f, board, side * 0.96f + 0.1f, 2.04f, -3.1f);
            model.In("cockpit_switches_glow").AddQuadFacing(new(side * 0.96f - 0.085f, 2.045f, board + 0.1f), new(side * 0.96f - 0.085f, 2.045f, -3.7f), new(side * 0.96f + 0.085f, 2.045f, -3.7f), new(side * 0.96f + 0.085f, 2.045f, board + 0.1f), Color.White, Vector3.UnitY, 0.5f);

            // The seat, its back and its head-rest; and the stick in front of it.
            float x = side * -GameSim.JetEye.X;
            model.Box(Dark, x - 0.25f, floor, -4.15f, x + 0.25f, 1.86f, -3.55f);
            model.Box(Dark, x - 0.25f, 1.86f, -3.6f, x + 0.25f, 2.62f, -3.42f);
            model.Box(Steel, x - 0.13f, 2.62f, -3.58f, x + 0.13f, 2.84f, -3.44f);
            model.Box(Steel, x - 0.022f, 1.7f, -4.5f, x + 0.022f, 2.08f, -4.456f);
            model.Box(Dark, x - 0.036f, 2.06f, -4.52f, x + 0.036f, 2.2f, -4.44f);
        }

        // The board leans back from its foot, and the hood over it keeps its light off the glass.
        Vector3 lowLeft = new(-0.9f, 1.98f, board + 0.14f), lowRight = new(0.9f, 1.98f, board + 0.14f), highLeft = new(-0.88f, 2.4f, board - 0.02f), highRight = new(0.88f, 2.4f, board - 0.02f);
        model.Plate(Dark, highLeft, lowLeft, lowRight, highRight, Vector3.UnitZ);
        Vector3 On(float across, float up) => Vector3.Lerp(Vector3.Lerp(lowLeft, lowRight, across), Vector3.Lerp(highLeft, highRight, across), up) + Vector3.UnitZ * 0.006f;
        foreach ((string screen, float from, float to, float low, float high) in ((string, float, float, float, float)[])
        [
            ("cockpit_flight_glow", 0.05f, 0.4f, 0.16f, 0.9f), ("cockpit_engines_glow", 0.43f, 0.57f, 0.16f, 0.9f), ("cockpit_flight_glow", 0.6f, 0.95f, 0.16f, 0.9f),
        ])
        {
            model.In(screen).AddTriangle(On(from, high), On(from, low), On(to, low), new(0f, 0f), new(0f, 1f), new(1f, 1f), Color.White).AddTriangle(On(from, high), On(to, low), On(to, high), new(0f, 0f), new(1f, 1f), new(1f, 0f), Color.White);
        }

        model.Skin(Dark, highLeft + new Vector3(-0.02f, -0.02f, -0.5f), highLeft + new Vector3(-0.02f, 0.03f, 0.08f), highRight + new Vector3(0.02f, 0.03f, 0.08f), highRight + new Vector3(0.02f, -0.02f, -0.5f));

        // Between them: the two throttles on a console.
        model.Box(Dark, -0.15f, floor, board + 0.1f, 0.15f, 1.96f, -3.4f);
        model.Box(Steel, -0.07f, 1.96f, -4.14f, -0.03f, 2.12f, -4.1f);
        model.Box(Steel, 0.03f, 1.96f, -4.14f, 0.07f, 2.12f, -4.1f);
        model.Box("cloth_red", -0.1f, 2.11f, -4.16f, 0.1f, 2.16f, -4.08f);
        return model;
    }

    /// <summary>What comes out of the back with the throttle open: a flat blue-white tongue from each slot.</summary>
    private static VehicleModel Flame()
    {
        VehicleModel model = new();
        foreach (float side in (float[])[-1f, 1f])
        {
            Vector3 P(float x, float y, float z) => new(side * 0.95f + x, y, z);
            model.Skin("flame_glow", P(-0.45f, 1.76f, 7.35f), P(-0.12f, 1.74f, 10.4f), P(0.12f, 1.74f, 10.4f), P(0.45f, 1.76f, 7.35f));
            model.Skin("flame_glow", P(0f, 1.85f, 7.35f), P(0f, 1.76f, 10f), P(0f, 1.72f, 10f), P(0f, 1.67f, 7.35f));
        }

        return model;
    }
}
