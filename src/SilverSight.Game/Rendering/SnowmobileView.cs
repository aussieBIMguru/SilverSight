using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Art;
using SilverSight.Sim;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Rendering;

/// <summary>
/// Draws the level's snowmobiles (<see cref="SnowmobileDef"/>) where the sim has them: a long cowl over two skis, a screen, bars to hold,
/// a bench for two and a track behind. One that has been blown up is what is left of that, burnt. One design, and our own.
/// </summary>
public sealed class SnowmobileView : IDisposable
{
    /// <summary>How far away one can still be drawn, in metres.</summary>
    private const float SeenMetres = 90f;

    /// <summary>The same for one with men on it who fight from it (<see cref="SledDef"/>): they come from far off over open snow.</summary>
    private const float SledSeenMetres = 220f;

    /// <summary>How far one under way shakes, in metres and radians, and how many times a second. First guesses.</summary>
    private const float ShakeMetres = 0.012f, ShakeRoll = 0.012f, ShakesASecond = 9f;

    private static readonly Vector3 Burnt = new(0.3f, 0.28f, 0.27f);

    private readonly record struct Part(Texture2D Texture, Mesh Mesh);

    private readonly record struct Now(N.Vector3 At, float Yaw, bool Wrecked, bool UnderWay, float Pitch = 0f, bool There = true, bool Shakes = false);

    // The level's own that stand about, and then those with men on them.
    private readonly Now[] _now;
    private readonly int _standing;
    private readonly Part[] _whole, _wreck, _sled, _sledWreck;

    /// <summary>Builds the model, whole and burnt. A level with none draws nothing.</summary>
    public SnowmobileView(GraphicsDevice device, Level level, TextureSet textures)
    {
        _standing = level.Def.Snowmobiles.Count;
        int sleds = level.Def.Sleds.Count;
        _now = new Now[_standing + sleds];
        Part[] Made(bool wanted, Func<VehicleModel> model) => !wanted ? [] : [.. model().Builders.Select(pair => new Part(textures.Get(pair.Key), pair.Value.Upload(device)))];
        _whole = Made(_standing > 0, static () => Whole(Paint));
        _wreck = Made(_standing > 0, static () => Wreck(Paint));
        _sled = Made(sleds > 0, static () => Whole(SledPaint));
        _sledWreck = Made(sleds > 0, static () => Wreck(SledPaint));
    }

    /// <summary>How far the eye is drawn from where the last step left it, for the machine being ridden; see <see cref="GearView.WithTheEye"/>.</summary>
    public N.Vector3 WithTheEye { get; set; }

    /// <summary>
    /// Where a machine is drawn. One under way keeps time with the eye of whoever is on it, which is drawn between steps: without that it
    /// shook against the view by up to a step's travel, 0.23 m at full speed. Pure.
    /// </summary>
    public static N.Vector3 DrawnAt(N.Vector3 foot, bool underWay, N.Vector3 withTheEye) => underWay ? foot + withTheEye : foot;

    /// <summary>Takes from the sim where each is. Called before every redraw.</summary>
    public void Read(GameSim sim)
    {
        string? sentOff = sim.SceneSledHull >= 0 ? sim.Level.Props[sim.SceneSledHull].Def.Id : null;
        for (int i = _standing; i < _now.Length; i++)
        {
            SledSeen sled = sim.SledAt(i - _standing);
            _now[i] = new Now(sled.At, sled.Yaw, sled.Stage == SledStage.Wrecked, false, sled.Pitch, sled.Stage is not (SledStage.Waiting or SledStage.Gone), sled.Speed > 0f);
        }

        for (int i = 0; i < _standing; i++)
        {
            sim.SnowmobileAt(i, out N.Vector3 foot, out float yaw, out bool wrecked);
            _now[i] = new Now(foot, yaw, wrecked, sim.Riding && sim.RideSpeed > 0f && sim.Level.Def.Snowmobiles[i].Hull == sim.Level.Def.Mission?.RideOut?.Hull, Shakes: sentOff == sim.Level.Def.Snowmobiles[i].Hull);
        }
    }

    /// <summary>Draws every one in a room that is in view, in that room's light. Returns the triangles drawn.</summary>
    public int Draw(GraphicsDevice device, WorldEffect world, Level level, LevelState state, PortalView inView, Func<int, Fog> fogOf, N.Vector3 eye, double simSeconds)
    {
        int triangles = 0;
        for (int i = 0; i < _now.Length; i++)
        {
            Now now = _now[i];
            now = now with { At = DrawnAt(now.At, now.UnderWay, WithTheEye) };
            N.Vector3 middle = now.At + N.Vector3.UnitY * 0.6f;
            bool manned = i >= _standing;
            int room = now.There && N.Vector3.Distance(middle, eye) < (manned ? SledSeenMetres : SeenMetres) ? level.FindRoom(middle) : -1;
            if (room < 0 || !inView.IsVisible(room))
            {
                continue;
            }

            float shake = now.UnderWay || now.Shakes ?MathF.Sin((float)(simSeconds * ShakesASecond * MathHelper.TwoPi % MathHelper.TwoPi)) : 0f;
            world.SetWorld(Matrix.CreateRotationZ(shake * ShakeRoll) * Matrix.CreateRotationX(now.Pitch) * Matrix.CreateRotationY(now.Yaw) * Matrix.CreateTranslation(now.At.ToXna() + Vector3.UnitY * MathF.Abs(shake) * ShakeMetres));
            world.SetFog(fogOf(room));
            Vector3 light = LightSampler.At(level, state, middle + N.Vector3.UnitY * 0.5f, N.Vector3.UnitY, room).ToXna();
            world.SetTint(now.Wrecked ? light * Burnt : light);
            foreach (Part part in manned ? (now.Wrecked ? _sledWreck : _sled) : now.Wrecked ? _wreck : _whole)
            {
                world.SetTexture(part.Texture);
                world.Draw(device, part.Mesh);
                triangles += part.Mesh.TriangleCount;
            }
        }

        world.SetTint(Vector3.One);
        world.SetWorld(Matrix.Identity);
        return triangles;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (Part part in (Part[])[.. _whole, .. _wreck, .. _sled, .. _sledWreck])
        {
            part.Mesh.Dispose();
        }
    }

    // ---- The model, on the ground under its middle: nose to -Z, metres.

    private const string Paint = "plant_yellow", SledPaint = "cloth_orange", Dark = "gun_black", Steel = "gun_steel", Glass = "glass_dark", Track = "rubber_tyre", Lamp = "lamp_glow", Red = "lamp_red_glow";

    /// <summary>A slice across the cowl: how far along, half its width low down and at its shoulder, and the heights of its bottom, its shoulder and its ridge.</summary>
    private readonly record struct Rib(float Z, float Low, float Shoulder, float Bottom, float ShoulderY, float Ridge);

    private static readonly Rib[] Cowl =
    [
        new(-1.38f, 0.1f, 0.14f, 0.34f, 0.42f, 0.46f), new(-1.12f, 0.3f, 0.32f, 0.26f, 0.52f, 0.62f), new(-0.72f, 0.42f, 0.42f, 0.24f, 0.62f, 0.78f), new(-0.34f, 0.44f, 0.36f, 0.24f, 0.7f, 0.86f), new(0.02f, 0.36f, 0.24f, 0.26f, 0.68f, 0.76f),
    ];

    private static VehicleModel Whole(string paint)
    {
        VehicleModel model = new();
        Body(model, paint);
        Skis(model);

        // The screen, raked back over the bars, and the bars themselves with a grip at each end.
        foreach (float side in (float[])[-1f, 1f])
        {
            Vector3 S(float x, float y, float z) => new(side * x, y, z);
            model.Skin(Glass, S(0f, 1.12f, -0.36f), S(0f, 0.84f, -0.6f), S(0.33f, 0.74f, -0.42f), S(0.27f, 1.04f, -0.24f));
            model.Box(Steel, MathF.Min(0f, side * 0.36f), 0.94f, -0.12f, MathF.Max(0f, side * 0.36f), 0.975f, -0.08f);
            model.Box(Dark, MathF.Min(side * 0.24f, side * 0.4f), 0.925f, -0.135f, MathF.Max(side * 0.24f, side * 0.4f), 0.99f, -0.065f);
            model.Box(Lamp, side * 0.17f - 0.08f, 0.44f, -1.2f, side * 0.17f + 0.08f, 0.53f, -1.13f);
        }

        model.Box(Steel, -0.03f, 0.7f, -0.14f, 0.03f, 0.95f, -0.08f);
        model.Box(Dark, -0.13f, 0.86f, -0.34f, 0.13f, 0.93f, -0.24f);

        // The bench, a back to it, and a rack with a can behind.
        model.Box(Dark, -0.2f, 0.52f, 0.04f, 0.2f, 0.7f, 1.02f);
        model.Box(Dark, -0.19f, 0.7f, 0.92f, 0.19f, 0.94f, 1.02f);
        model.Box(Steel, -0.24f, 0.56f, 1.02f, 0.24f, 0.6f, 1.38f);
        model.Box(paint, -0.14f, 0.6f, 1.08f, 0.14f, 0.82f, 1.32f);
        model.Box(Red, -0.1f, 0.48f, 1.38f, 0.1f, 0.54f, 1.4f);
        return model;
    }

    /// <summary>What is left: the frame, the track, one ski out sideways, and the bars leaning over.</summary>
    private static VehicleModel Wreck(string paint)
    {
        VehicleModel model = new();
        Tunnel(model);
        model.Box(Steel, -0.3f, 0.2f, -0.9f, 0.3f, 0.5f, -0.1f);
        model.Box(Dark, -0.16f, 0.4f, 0.1f, 0.2f, 0.52f, 0.9f);
        model.Box(Steel, 0.05f, 0.5f, -0.3f, 0.1f, 0.78f, -0.24f);
        model.Box(Steel, -0.12f, 0.74f, -0.31f, 0.34f, 0.78f, -0.26f);
        model.Sheet("scorch", new(-0.5f, 0.02f, -1.3f), new(-0.9f, 0.02f, 0.9f), new(0.9f, 0.02f, 1.1f), new(0.7f, 0.02f, -1.2f));
        model.Sheet(paint, new(-0.44f, 0.56f, -0.95f), new(-0.5f, 0.12f, -0.9f), new(-0.52f, 0.14f, -0.2f), new(-0.4f, 0.66f, -0.3f));
        model.Box(Dark, 0.42f, 0.02f, -1.1f, 0.95f, 0.07f, -0.95f);
        return model;
    }

    private static void Body(VehicleModel model, string paint)
    {
        for (int i = 0; i + 1 < Cowl.Length; i++)
        {
            Rib front = Cowl[i], back = Cowl[i + 1];
            foreach (float side in (float[])[-1f, 1f])
            {
                Vector3 At(float x, float y, float z) => new(side * x, y, z);
                model.Skin(paint, At(front.Shoulder, front.ShoulderY, front.Z), At(front.Low, front.Bottom, front.Z), At(back.Low, back.Bottom, back.Z), At(back.Shoulder, back.ShoulderY, back.Z));
                model.Skin(paint, At(0f, front.Ridge, front.Z), At(front.Shoulder, front.ShoulderY, front.Z), At(back.Shoulder, back.ShoulderY, back.Z), At(0f, back.Ridge, back.Z));
            }
        }

        // The nose is shut, a black bumper goes round it, and the vents are down each flank.
        model.Box(Dark, -0.16f, 0.3f, -1.46f, 0.16f, 0.4f, -1.36f);
        foreach (float side in (float[])[-1f, 1f])
        {
            for (int i = 0; i < 3; i++)
            {
                model.Box(Dark, side * 0.435f - 0.02f, 0.36f + i * 0.08f, -0.68f, side * 0.435f + 0.02f, 0.4f + i * 0.08f, -0.42f);
            }
        }

        Tunnel(model);
    }

    /// <summary>The part the track runs in, with a board either side for the feet.</summary>
    private static void Tunnel(VehicleModel model)
    {
        model.Box(Track, -0.22f, 0.02f, -0.1f, 0.22f, 0.36f, 1.34f);
        model.Box(Dark, -0.24f, 0.36f, -0.05f, 0.24f, 0.52f, 1.38f);
        model.Box(Steel, -0.46f, 0.24f, -0.1f, -0.24f, 0.28f, 1.05f);
        model.Box(Steel, 0.24f, 0.24f, -0.1f, 0.46f, 0.28f, 1.05f);
    }

    private static void Skis(VehicleModel model)
    {
        foreach (float side in (float[])[-1f, 1f])
        {
            float x = side * 0.42f;
            model.Box(Dark, x - 0.07f, 0.02f, -1.25f, x + 0.07f, 0.06f, -0.2f);
            model.Sheet(Dark, new(x - 0.07f, 0.24f, -1.52f), new(x - 0.07f, 0.04f, -1.25f), new(x + 0.07f, 0.04f, -1.25f), new(x + 0.07f, 0.24f, -1.52f));
            model.Box(Steel, x - 0.03f, 0.06f, -0.82f, x + 0.03f, 0.34f, -0.74f);
        }
    }
}
