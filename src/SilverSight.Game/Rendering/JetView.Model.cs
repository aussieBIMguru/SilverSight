using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;
using SilverSight.Sim;

namespace SilverSight.Game.Rendering;

// The jet's model: nose to -Z, metres, from the point on the deck under its middle. The pilot's eyes are at GameSim.JetEye.
public sealed partial class JetView
{
    private const string Skin = "jet_skin", Steel = "gun_steel", Glass = "glass_dark", Dark = "cloth_black", Tyre = "cloth_black", Pad = "cloth_charcoal", Glove = "cloth_grey", Shell = "cockpit_shell";

    /// <summary>How many metres one repeat of the skin covers.</summary>
    private const float SkinMetres = 2.6f;

    /// <summary>The cockpit's opening: its front, its back, half its width at each, and the height of its sill.</summary>
    private const float GlassFront = -5.5f, GlassBack = -2.6f, HalfFront = 0.86f, HalfBack = 1.12f, SillY = 2.32f;

    /// <summary>The cockpit's floor, and where its board of screens stands.</summary>
    private const float FloorY = 1.42f, BoardZ = -4.98f;

    /// <summary>The top of the console between the seats, and how far along it the throttles stand with the engines idling. High and well forward, so that the hand on them is in the pilot's view.</summary>
    private const float ConsoleY = 2.13f, LeverZ = -4.62f;

    /// <summary>The middle of the seat the player isn't in.</summary>
    private static readonly float OtherSeatX = -GameSim.JetEye.X;

    /// <summary>What the player's stick turns about.</summary>
    private static readonly Vector3 StickFoot = new(GameSim.JetEye.X, FloorY + 0.09f, -4.68f);

    /// <summary>A slice across the body: how far along, half its width at the edge and across its flat top, and the heights of its belly, its edge and its top.</summary>
    private readonly record struct Rib(float Z, float Edge, float Top, float Belly, float EdgeY, float TopY);

    private static readonly Rib[] Body =
    [
        new(-8.6f, 0.04f, 0.02f, 1.62f, 1.68f, 1.7f), new(GlassFront, 1.25f, HalfFront, 1.3f, 1.74f, SillY), new(GlassBack, 2.1f, HalfBack, 1.16f, 1.8f, SillY),
        new(0.6f, 2.7f, 1.2f, 1.1f, 1.8f, 2.72f), new(4.6f, 2.7f, 1.3f, 1.16f, 1.78f, 2.46f), new(7.2f, 2.3f, 1.5f, 1.5f, 1.76f, 1.98f),
    ];

    /// <summary>
    /// One flat facet of three corners or more, in order, seen from the side <paramref name="outward"/> points to. The paint is laid on
    /// square to the facet and runs along the jet, so that it is never stretched and its seams follow the flow.
    /// </summary>
    private static void Facet(VehicleModel model, string texture, Vector3 outward, float metres, params ReadOnlySpan<Vector3> corners)
    {
        Vector3 normal = Vector3.Zero;
        for (int i = 1; i + 1 < corners.Length; i++)
        {
            normal += Vector3.Cross(corners[i] - corners[0], corners[i + 1] - corners[0]);
        }

        normal.Normalize();
        bool turned = Vector3.Dot(normal, outward) < 0f;
        Vector3 along = MathF.Abs(normal.Z) > 0.85f ? Vector3.UnitY : Vector3.UnitZ;
        Vector3 v = Vector3.Normalize(along - normal * Vector3.Dot(along, normal)), u = Vector3.Cross(v, normal);
        Vector2 Uv(Vector3 at) => new(Vector3.Dot(at, u) / metres, Vector3.Dot(at, v) / metres);
        MeshBuilder mesh = model.In(texture);
        for (int i = 1; i + 1 < corners.Length; i++)
        {
            Vector3 a = corners[0], b = corners[turned ? i + 1 : i], c = corners[turned ? i : i + 1];
            mesh.AddTriangle(a, b, c, Uv(a), Uv(b), Uv(c), Color.White);
        }
    }

    /// <summary>A wing or a fin: sharp at both edges, with a ridge along the middle of each side, and shut at its tip.</summary>
    private static void Blade(VehicleModel model, Vector3 rootFront, Vector3 rootBack, Vector3 tipFront, Vector3 tipBack, Vector3 up, float thick)
    {
        Vector3 Ridge(Vector3 front, Vector3 back, float side, float share) => Vector3.Lerp(front, back, 0.4f) + up * (side * thick * share / 2f);
        foreach (float side in (float[])[1f, -1f])
        {
            Vector3 root = Ridge(rootFront, rootBack, side, 1f), tip = Ridge(tipFront, tipBack, side, 0.4f);
            Facet(model, Skin, up * side, SkinMetres, rootFront, root, tip, tipFront);
            Facet(model, Skin, up * side, SkinMetres, root, rootBack, tipBack, tip);
        }

        Facet(model, Skin, (tipFront + tipBack) - (rootFront + rootBack), SkinMetres, tipFront, Ridge(tipFront, tipBack, 1f, 0.4f), tipBack, Ridge(tipFront, tipBack, -1f, 0.4f));
    }

    /// <summary>A wheel standing on the deck, across the jet: a tyre of ten sides with a steel hub let into it.</summary>
    private static void Wheel(VehicleModel model, float x, float z, float radius, float half)
    {
        const int sides = 10;
        Vector3 Rim(int i, float at, float across)
        {
            (float sin, float cos) = MathF.SinCos(i * MathF.Tau / sides);
            return new Vector3(x + across, radius + cos * at, z + sin * at);
        }

        for (int i = 0; i < sides; i++)
        {
            Vector3 outward = Rim(i, 1f, 0f) + Rim(i + 1, 1f, 0f) - 2f * new Vector3(x, radius, z);
            Facet(model, Tyre, outward, 0.5f, Rim(i, radius, -half), Rim(i, radius, half), Rim(i + 1, radius, half), Rim(i + 1, radius, -half));
            foreach (float side in (float[])[-1f, 1f])
            {
                Facet(model, Tyre, Vector3.UnitX * side, 0.5f, Rim(i, radius, half * side), Rim(i + 1, radius, half * side), Rim(i + 1, radius * 0.55f, half * side), Rim(i, radius * 0.55f, half * side));
                Facet(model, Steel, Vector3.UnitX * side, 0.5f, Rim(i, radius * 0.55f, half * side), Rim(i + 1, radius * 0.55f, half * side), new Vector3(x + half * side * 0.6f, radius, z));
            }
        }
    }

    /// <summary>A bar of four sides from one point to another, and shut at both ends.</summary>
    private static void Bar(VehicleModel model, string texture, Vector3 from, Vector3 to, float half)
    {
        Vector3 along = Vector3.Normalize(to - from), across = Vector3.Normalize(Vector3.Cross(along, MathF.Abs(along.Y) > 0.9f ? Vector3.UnitX : Vector3.UnitY)) * half, up = Vector3.Cross(across, along);
        Vector3[] ring = [across + up, across - up, -across - up, -across + up];
        for (int i = 0; i < 4; i++)
        {
            Vector3 a = ring[i], b = ring[(i + 1) % 4];
            Facet(model, texture, a + b, 0.5f, from + a, from + b, to + b, to + a);
        }

        Facet(model, texture, -along, 0.5f, from + ring[0], from + ring[1], from + ring[2], from + ring[3]);
        Facet(model, texture, along, 0.5f, to + ring[0], to + ring[1], to + ring[2], to + ring[3]);
    }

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
                Facet(model, Skin, new Vector3(side * 0.5f, 1f, 0f), SkinMetres, Top(front), Edge(front), Edge(back), Top(back));
                Facet(model, Skin, new Vector3(side, -1f, 0f), SkinMetres, Edge(front), Belly(front), Belly(back), Edge(back));
                if (!open)
                {
                    // The top is two facets with a ridge between, but for where the two of them sit.
                    Vector3 Ridge(Rib rib) => new(0f, rib.TopY + (rib.Z > GlassBack + 0.1f ? 0.16f : 0.03f), rib.Z);
                    Facet(model, Skin, Vector3.UnitY, SkinMetres, Ridge(front), Top(front), Top(back), Ridge(back));
                }
            }

            Facet(model, Skin, -Vector3.UnitY, SkinMetres, new(-front.Edge * 0.55f, front.Belly, front.Z), new(front.Edge * 0.55f, front.Belly, front.Z), new(back.Edge * 0.55f, back.Belly, back.Z), new(-back.Edge * 0.55f, back.Belly, back.Z));
        }

        // Shut across the back, with two flat slots for what comes out of it.
        Rib stern = Body[^1];
        Facet(model, Skin, Vector3.UnitZ, SkinMetres, new(-stern.Edge, stern.EdgeY, stern.Z), new(-stern.Top, stern.TopY, stern.Z), new(stern.Top, stern.TopY, stern.Z), new(stern.Edge, stern.EdgeY, stern.Z), new(stern.Edge * 0.55f, stern.Belly, stern.Z), new(-stern.Edge * 0.55f, stern.Belly, stern.Z));
        foreach (float side in (float[])[-1f, 1f])
        {
            // A wing swept well back with its end cut off on the slant, and a tail fin that leans in.
            Blade(model, new(side * 1.9f, 1.8f, -2.9f), new(side * 2.3f, 1.78f, 6.2f), new(side * 6.4f, 1.72f, 3.6f), new(side * 6.1f, 1.72f, 5.5f), Vector3.UnitY, 0.34f);
            Blade(model, new(side * 1.75f, 1.98f, 4.0f), new(side * 1.75f, 1.9f, 7.1f), new(side * 1.1f, 3.7f, 6.5f), new(side * 1.1f, 3.66f, 7.5f), Vector3.Normalize(new Vector3(side, 0.36f, 0f)), 0.2f);
            Mouth(model, side);

            // The slot: a dark throat, and a steel lip over and under it that stands out behind.
            float x = side * 0.95f;
            Facet(model, Dark, Vector3.UnitZ, 1f, new(x - 0.52f, 1.68f, 7.215f), new(x + 0.52f, 1.68f, 7.215f), new(x + 0.52f, 1.86f, 7.215f), new(x - 0.52f, 1.86f, 7.215f));
            model.Box(Steel, x - 0.56f, 1.86f, 6.9f, x + 0.56f, 1.9f, 7.36f);
            model.Box(Steel, x - 0.56f, 1.64f, 6.9f, x + 0.56f, 1.68f, 7.44f);

            // The main wheels, under the wings' roots, each on a leg with a door to it.
            Wheel(model, side * 1.7f, 1.6f, 0.38f, 0.14f);
            Bar(model, Steel, new(side * 1.48f, 0.38f, 1.6f), new(side * 1.48f, 1.4f, 1.6f), 0.07f);
            Bar(model, Steel, new(side * 1.48f, 0.7f, 1.6f), new(side * 1.3f, 1.3f, 0.9f), 0.04f);
            model.Box(Skin, side * 1.98f - 0.025f, 0.72f, 1.1f, side * 1.98f + 0.025f, 1.4f, 2.1f);
        }

        foreach (float side in (float[])[-1f, 1f])
        {
            Wheel(model, side * 0.14f, -5f, 0.28f, 0.08f);
            model.Box(Skin, side * 0.34f - 0.02f, 0.84f, -5.4f, side * 0.34f + 0.02f, 1.38f, -4.5f);
        }

        Bar(model, Steel, new(0f, 0.28f, -5f), new(0f, 1.4f, -5f), 0.06f);
        Bar(model, Steel, new(0f, 0.66f, -5f), new(0f, 1.3f, -4.35f), 0.035f);
        return model;
    }

    /// <summary>An engine's mouth on the shoulder: a hood of three facets that sinks back into the body, cut off on the slant, with the dark inside it.</summary>
    private static void Mouth(VehicleModel model, float side)
    {
        Vector3 S(float x, float y, float z) => new(side * x, y, z);
        Vector3 innerLow = S(1.16f, 2.44f, -1.3f), innerHigh = S(1.26f, 2.9f, -0.85f), outerHigh = S(1.98f, 2.5f, -0.95f), outerLow = S(2.24f, 1.86f, -1.5f);
        Vector3 backInner = S(1.24f, 2.6f, 3f), backOuter = S(2.1f, 2.1f, 3.2f);
        Facet(model, Skin, Vector3.UnitY, SkinMetres, innerHigh, outerHigh, backOuter, backInner);
        Facet(model, Skin, new Vector3(side, 0.3f, 0f), SkinMetres, outerHigh, outerLow, backOuter);
        Facet(model, Skin, new Vector3(-side, 0.3f, 0f), SkinMetres, innerHigh, innerLow, backInner);

        // The lip's own thickness, and the throat a little way in.
        Vector3 middle = (innerLow + innerHigh + outerHigh + outerLow) / 4f, inward = new(0f, 0f, 0.3f);
        Vector3[] lip = [innerLow, innerHigh, outerHigh, outerLow];
        Vector3 Within(Vector3 at) => Vector3.Lerp(at, middle, 0.12f);
        for (int i = 0; i < 4; i++)
        {
            Vector3 a = lip[i], b = lip[(i + 1) % 4];
            Facet(model, Skin, new Vector3(0f, 0.3f, -1f), SkinMetres, a, b, Within(b), Within(a));
            Facet(model, Pad, middle - (a + b) / 2f, 1f, Within(a), Within(b), Within(b) + inward, Within(a) + inward);
        }

        Facet(model, Dark, -Vector3.UnitZ, 1f, Within(lip[0]) + inward, Within(lip[1]) + inward, Within(lip[2]) + inward, Within(lip[3]) + inward);
    }

    private static readonly Vector3 CanopyFront = new(0.5f, 3.08f, -4.55f), CanopyBack = new(0.66f, 3.14f, -3.1f);
    private static readonly Vector3 SillFront = new(HalfFront, SillY, GlassFront), SillBack = new(HalfBack, SillY, GlassBack);

    /// <summary>The glass over the two seats, and its frame. The glass is seen only from outside, so that it is clear from in it.</summary>
    internal static VehicleModel Canopy()
    {
        VehicleModel model = new();
        Panes(model, outside: true);
        foreach (float side in (float[])[-1f, 1f])
        {
            Vector3 S(Vector3 at) => at with { X = at.X * side };
            Bar(model, Skin, S(SillFront), S(CanopyFront), 0.035f);
            Bar(model, Skin, S(CanopyFront), S(CanopyBack), 0.035f);
            Bar(model, Skin, S(CanopyBack), S(SillBack), 0.045f);
            Bar(model, Skin, S(SillFront) + Vector3.UnitY * 0.02f, S(SillBack) + Vector3.UnitY * 0.02f, 0.04f);
        }

        Bar(model, Skin, CanopyFront with { X = -CanopyFront.X }, CanopyFront, 0.035f);
        Bar(model, Skin, CanopyBack with { X = -CanopyBack.X }, CanopyBack, 0.045f);
        return model;
    }

    /// <summary>The inside of the same glass, for when it is raised.</summary>
    internal static VehicleModel Lining()
    {
        VehicleModel model = new();
        Panes(model, outside: false);
        return model;
    }

    private static void Panes(VehicleModel model, bool outside)
    {
        float way = outside ? 1f : -1f;
        Vector3 M(Vector3 at) => at with { X = -at.X };
        Facet(model, Glass, new Vector3(0f, 0.5f, -1f) * way, 1.4f, M(CanopyFront), M(SillFront), SillFront, CanopyFront);
        Facet(model, Glass, Vector3.UnitY * way, 1.4f, M(CanopyFront), CanopyFront, CanopyBack, M(CanopyBack));
        Facet(model, outside ? Skin : Pad, new Vector3(0f, 0.6f, 1f) * way, SkinMetres, M(CanopyBack), CanopyBack, SillBack, M(SillBack));
        foreach (float side in (float[])[-1f, 1f])
        {
            Vector3 S(Vector3 at) => at with { X = at.X * side };
            Facet(model, Glass, new Vector3(side, 0.3f, 0f) * way, 1.4f, S(CanopyFront), S(SillFront), S(SillBack), S(CanopyBack));
        }
    }

    /// <summary>What they sit in: a tub, two seats, a sloping board of screens under a hood, a console between, and the other seat's stick.</summary>
    internal static VehicleModel Cockpit()
    {
        VehicleModel model = new();
        Facet(model, Shell, Vector3.UnitY, 1.2f, new(-HalfFront, FloorY, GlassFront), new(HalfFront, FloorY, GlassFront), new(HalfBack, FloorY, GlassBack), new(-HalfBack, FloorY, GlassBack));
        Facet(model, Shell, -Vector3.UnitZ, 1.2f, new(-HalfBack, SillY, GlassBack), new(HalfBack, SillY, GlassBack), new(HalfBack, FloorY, GlassBack), new(-HalfBack, FloorY, GlassBack));
        foreach (float side in (float[])[-1f, 1f])
        {
            Facet(model, Shell, new Vector3(-side, 0f, 0f), 1.2f, new(side * HalfFront, SillY, GlassFront), new(side * HalfFront, FloorY, GlassFront), new(side * HalfBack, FloorY, GlassBack), new(side * HalfBack, SillY, GlassBack));

            // A shelf of switches outside each of them.
            model.Box(Dark, side * 0.96f - 0.1f, 1.95f, BoardZ, side * 0.96f + 0.1f, 2.04f, -3.1f);
            model.In("cockpit_switches_glow").AddQuadFacing(new(side * 0.96f - 0.085f, 2.045f, BoardZ + 0.1f), new(side * 0.96f - 0.085f, 2.045f, -3.7f), new(side * 0.96f + 0.085f, 2.045f, -3.7f), new(side * 0.96f + 0.085f, 2.045f, BoardZ + 0.1f), Color.White, Vector3.UnitY, 0.5f);
            Seat(model, side * -GameSim.JetEye.X);
        }

        StickAt(model, StickFoot with { X = -StickFoot.X });

        // The board leans back from its foot, and the hood over it keeps its light off the glass.
        Vector3 lowLeft = new(-0.9f, 1.98f, BoardZ + 0.14f), lowRight = new(0.9f, 1.98f, BoardZ + 0.14f), highLeft = new(-0.88f, 2.4f, BoardZ - 0.02f), highRight = new(0.88f, 2.4f, BoardZ - 0.02f);
        Facet(model, Dark, Vector3.UnitZ, 1f, highLeft, lowLeft, lowRight, highRight);
        Vector3 On(float across, float up) => Vector3.Lerp(Vector3.Lerp(lowLeft, lowRight, across), Vector3.Lerp(highLeft, highRight, across), up) + Vector3.UnitZ * 0.006f;
        foreach ((string screen, float from, float to) in ((string, float, float)[])[("jet_board_glow", 0.06f, 0.37f), ("jet_engines_glow", 0.42f, 0.58f), ("jet_board_glow", 0.63f, 0.94f)])
        {
            const float low = 0.1f, high = 0.92f;
            model.In(screen).AddTriangle(On(from, high), On(from, low), On(to, low), new(0f, 0f), new(0f, 1f), new(1f, 1f), Color.White).AddTriangle(On(from, high), On(to, low), On(to, high), new(0f, 0f), new(1f, 1f), new(1f, 0f), Color.White);
        }

        // The hood: a brow over each of them with a dip between, and a padded edge.
        ReadOnlySpan<(float X, float Y)> brow = [(-0.9f, 2.36f), (-0.78f, 2.45f), (-0.24f, 2.45f), (-0.14f, 2.41f), (0.14f, 2.41f), (0.24f, 2.45f), (0.78f, 2.45f), (0.9f, 2.36f)];
        for (int i = 0; i + 1 < brow.Length; i++)
        {
            Vector3 a = new(brow[i].X, brow[i].Y, BoardZ + 0.12f), b = new(brow[i + 1].X, brow[i + 1].Y, BoardZ + 0.12f), ahead = new(0f, -0.05f, -0.6f), lip = new(0f, -0.045f, 0.02f);
            Facet(model, Pad, Vector3.UnitY, 1f, a, b, b + ahead, a + ahead);
            Facet(model, Dark, Vector3.UnitZ, 1f, a, b, b + lip, a + lip);
            Facet(model, Dark, -Vector3.UnitY, 1f, a + lip, b + lip, b + ahead, a + ahead);
        }

        // Between them, the console the throttles slide along.
        model.Box(Dark, -0.15f, FloorY, BoardZ + 0.1f, 0.15f, ConsoleY, -3.9f);
        model.Box(Steel, -0.09f, ConsoleY, -4.85f, 0.09f, ConsoleY + 0.01f, -4.5f);
        return model;
    }

    /// <summary>A seat: a cushion, a back with a wing to each side, a padded head-rest, and two straps over it.</summary>
    private static void Seat(VehicleModel model, float x)
    {
        model.Box(Pad, x - 0.25f, FloorY, -4.15f, x + 0.25f, 1.86f, -3.55f);
        model.Box(Pad, x - 0.23f, 1.86f, -3.6f, x + 0.23f, 2.58f, -3.42f);
        model.Box(Dark, x - 0.15f, 2.58f, -3.6f, x + 0.15f, 2.86f, -3.44f);
        foreach (float side in (float[])[-1f, 1f])
        {
            model.Box(Dark, x + side * 0.26f - 0.03f, 1.7f, -3.72f, x + side * 0.26f + 0.03f, 2.5f, -3.4f);
            model.Box(Glove, x + side * 0.11f - 0.025f, 1.87f, -3.615f, x + side * 0.11f + 0.025f, 2.585f, -3.6f);
        }

        model.Box(Steel, x - 0.28f, 1.5f, -3.4f, x + 0.28f, 2.9f, -3.36f);
    }

    /// <summary>Whoever is in the other seat (Eagle): strapped in, helmet on and visor down, with a hand on each knee and nothing to do.</summary>
    internal static VehicleModel Passenger()
    {
        VehicleModel model = new();
        float x = OtherSeatX;
        model.Box(Pad, x - 0.19f, 1.86f, -3.86f, x + 0.19f, 2.42f, -3.62f);
        model.Box(Glove, x - 0.06f, 2.42f, -3.79f, x + 0.06f, 2.5f, -3.68f);
        model.Box(Dark, x - 0.13f, 2.48f, -3.88f, x + 0.13f, 2.76f, -3.6f);
        model.Box("glass_dark", x - 0.11f, 2.55f, -3.9f, x + 0.11f, 2.66f, -3.86f);
        model.Box(Steel, x - 0.05f, 2.46f, -3.93f, x + 0.05f, 2.54f, -3.86f);
        foreach (float side in (float[])[-1f, 1f])
        {
            Vector3 shoulder = new(x + side * 0.23f, 2.34f, -3.74f), elbow = new(x + side * 0.27f, 2.06f, -3.86f), hand = new(x + side * 0.12f, 2.02f, -4.14f), hip = new(x + side * 0.1f, 1.94f, -3.8f), knee = new(x + side * 0.12f, 1.95f, -4.24f);
            Bar(model, Pad, shoulder, elbow, 0.06f);
            Bar(model, Pad, elbow, hand, 0.045f);
            Bar(model, Pad, hip, knee, 0.085f);
            Bar(model, Pad, knee, new Vector3(knee.X, FloorY + 0.05f, -4.34f), 0.065f);
            model.Box(Glove, hand.X - 0.05f, hand.Y - 0.01f, hand.Z - 0.07f, hand.X + 0.05f, hand.Y + 0.05f, hand.Z + 0.05f);
            model.Box(Steel, x + side * 0.1f - 0.022f, 1.96f, -3.875f, x + side * 0.1f + 0.022f, 2.42f, -3.855f);
        }

        return model;
    }

    private static void StickAt(VehicleModel model, Vector3 foot)
    {
        Bar(model, Steel, foot, foot + new Vector3(0f, 0.72f, 0f), 0.018f);
        Bar(model, Dark, foot + new Vector3(0f, 0.7f, 0f), foot + new Vector3(0f, 0.9f, 0.03f), 0.027f);
        model.Box("cloth_red", foot.X - 0.012f, foot.Y + 0.9f, foot.Z + 0.01f, foot.X + 0.012f, foot.Y + 0.915f, foot.Z + 0.035f);
    }

    /// <summary>The player's own stick.</summary>
    internal static VehicleModel Stick()
    {
        VehicleModel model = new();
        StickAt(model, StickFoot);
        return model;
    }

    /// <summary>The player's left hand, closed round it, with the forearm going back to the elbow.</summary>
    internal static VehicleModel StickHand()
    {
        VehicleModel model = new();
        Vector3 grip = StickFoot + new Vector3(0f, 0.82f, 0.02f);
        model.Box(Glove, grip.X - 0.05f, grip.Y - 0.05f, grip.Z - 0.05f, grip.X + 0.04f, grip.Y + 0.045f, grip.Z + 0.06f);
        model.Box(Glove, grip.X + 0.02f, grip.Y + 0.02f, grip.Z - 0.045f, grip.X + 0.05f, grip.Y + 0.065f, grip.Z + 0.03f);
        Bar(model, Pad, grip + new Vector3(-0.01f, -0.01f, 0.06f), grip + new Vector3(-0.16f, -0.16f, 0.5f), 0.045f);
        return model;
    }

    /// <summary>The two throttles, with the engines idling.</summary>
    internal static VehicleModel Throttles()
    {
        VehicleModel model = new();
        foreach (float side in (float[])[-1f, 1f])
        {
            Bar(model, Steel, new(side * 0.05f, ConsoleY - 0.02f, LeverZ), new(side * 0.05f, ConsoleY + 0.13f, LeverZ - 0.02f), 0.014f);
            model.Box(Dark, side * 0.05f - 0.04f, ConsoleY + 0.12f, LeverZ - 0.055f, side * 0.05f + 0.04f, ConsoleY + 0.165f, LeverZ + 0.015f);
        }

        return model;
    }

    /// <summary>The player's right hand over them both, and its forearm.</summary>
    internal static VehicleModel ThrottleHand()
    {
        VehicleModel model = new();
        const float top = ConsoleY + 0.145f;
        model.Box(Glove, -0.085f, top, LeverZ - 0.07f, 0.06f, top + 0.06f, LeverZ + 0.05f);
        model.Box(Glove, -0.08f, top - 0.035f, LeverZ - 0.095f, 0.055f, top + 0.035f, LeverZ - 0.055f);
        Bar(model, Pad, new(-0.03f, top + 0.025f, LeverZ + 0.05f), new(-0.2f, top - 0.16f, LeverZ + 0.5f), 0.045f);
        return model;
    }

    /// <summary>What comes out of the back with the throttle open: a flat blue-white tongue from each slot.</summary>
    private static VehicleModel Flame()
    {
        VehicleModel model = new();
        foreach (float side in (float[])[-1f, 1f])
        {
            Vector3 P(float x, float y, float z) => new(side * 0.95f + x, y, z);
            model.Skin("flame_glow", P(-0.45f, 1.78f, 7.35f), P(-0.12f, 1.76f, 10.4f), P(0.12f, 1.76f, 10.4f), P(0.45f, 1.78f, 7.35f));
            model.Skin("flame_glow", P(0f, 1.85f, 7.35f), P(0f, 1.78f, 10f), P(0f, 1.74f, 10f), P(0f, 1.69f, 7.35f));
        }

        return model;
    }
}
