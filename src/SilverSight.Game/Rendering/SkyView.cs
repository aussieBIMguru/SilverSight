using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Art;
using SilverSight.Sim.World;

namespace SilverSight.Game.Rendering;

/// <summary>
/// The sky and the sea, drawn first whenever an open-sky room is in view (D-51). The sky is a dome of plain
/// colour, horizon to zenith, that travels with the eye; the sea is a flat textured sheet that fades into the
/// outdoor fog, which is the horizon colour.
/// </summary>
public sealed class SkyView : IDisposable
{
    private const int Sides = 16;
    private const float DomeRadius = 150f;
    private const float SeaHalfSize = 320f;
    private const float SeaTextureMetres = 12f;

    /// <summary>Times the cloud texture repeats round the horizon.</summary>
    private const int CloudRepeats = 4;

    /// <summary>The colour lightning turns the sky and the far murk. A first guess.</summary>
    public static readonly Color LightningColour = new(196, 206, 236);

    /// <summary>How much of the sky's own colour a full flash replaces with <see cref="LightningColour"/>, 0 to 1.</summary>
    public const float LightningSkyAmount = 0.8f;

    /// <summary>The colour a blizzard's whiteout turns the sky and everything far off: the level's own (<see cref="Sim.World.BlizzardDef.White"/>).</summary>
    public Color WhiteoutColour { get; init; }

    // Degrees above the horizon of each ring of the dome, and how far towards the zenith colour it is.
    private static readonly (float Elevation, float Blend)[] Rings =
        [(-12f, 0f), (0f, 0f), (8f, 0.25f), (22f, 0.6f), (45f, 0.9f), (90f, 1f)];

    private readonly GraphicsDevice _device;
    private readonly Mesh _dome;
    private readonly Mesh _sea;
    private readonly Texture2D _clouds;
    private readonly Texture2D _seaTexture;
    private readonly float _seaLevel;
    private readonly System.Numerics.Vector2 _seaFlow;
    private readonly Vector3 _seaTint;
    private readonly SeaSwayDef? _sway;
    private readonly AuroraView? _aurora;
    private readonly RidgeView? _ridge;

    /// <summary>Builds the dome and sea for a level.</summary>
    public SkyView(GraphicsDevice device, SkyDef sky, TextureSet textures)
    {
        _device = device;
        _clouds = textures.Get(sky.SkyTexture);
        _seaTexture = textures.Get(sky.SeaTexture);
        _seaLevel = sky.SeaLevel;
        _seaFlow = sky.SeaFlow;
        _seaTint = new Vector3(sky.SeaTint.X, sky.SeaTint.Y, sky.SeaTint.Z);
        _sway = sky.SeaSway;
        _aurora = sky.Aurora is System.Numerics.Vector3 light ? new AuroraView(device, light.ToXna()) : null;
        _ridge = sky.Ridge is string rock ? new RidgeView(device, textures.Get(rock)) : null;

        MeshBuilder dome = new();
        for (int ring = 0; ring + 1 < Rings.Length; ring++)
        {
            for (int side = 0; side < Sides; side++)
            {
                Vector3 lowLeft = OnDome(side, Rings[ring].Elevation), lowRight = OnDome(side + 1, Rings[ring].Elevation);
                Vector3 highLeft = OnDome(side, Rings[ring + 1].Elevation), highRight = OnDome(side + 1, Rings[ring + 1].Elevation);
                Color low = System.Numerics.Vector3.Lerp(sky.Horizon, sky.Zenith, Rings[ring].Blend).ToColour();
                Color high = System.Numerics.Vector3.Lerp(sky.Horizon, sky.Zenith, Rings[ring + 1].Blend).ToColour();
                // The cloud texture wraps round the dome a few times, its bottom row at the horizon.
                Vector2 uvLowLeft = DomeUv(side, Rings[ring].Elevation), uvLowRight = DomeUv(side + 1, Rings[ring].Elevation);
                Vector2 uvHighLeft = DomeUv(side, Rings[ring + 1].Elevation), uvHighRight = DomeUv(side + 1, Rings[ring + 1].Elevation);
                AddInward(dome, lowLeft, lowRight, highRight, uvLowLeft, uvLowRight, uvHighRight, low, low, high);
                AddInward(dome, lowLeft, highRight, highLeft, uvLowLeft, uvHighRight, uvHighLeft, low, high, high);
            }
        }

        _dome = dome.Upload(device);

        MeshBuilder sea = new();
        sea.AddQuadFacing(
            new Vector3(-SeaHalfSize, 0f, -SeaHalfSize), new Vector3(-SeaHalfSize, 0f, SeaHalfSize),
            new Vector3(SeaHalfSize, 0f, SeaHalfSize), new Vector3(SeaHalfSize, 0f, -SeaHalfSize),
            Color.White, Vector3.UnitY, SeaTextureMetres);
        _sea = sea.Upload(device);
    }

    /// <summary>Triangles drawn by <see cref="Draw"/>.</summary>
    public int TriangleCount => _dome.TriangleCount + _sea.TriangleCount + (_aurora?.TriangleCount ?? 0) + (_ridge?.TriangleCount ?? 0) + _blastTriangles;

    /// <summary>What comes down behind the plane at the end of HAVEN; null in any level with no such end. It is this view's to dispose of.</summary>
    public BlastView? Blast { get; init; }

    private int _blastTriangles;

    /// <summary>Draws the sky, then the sea. Leaves the effect's world matrix at identity and its fog changed.</summary>
    /// <param name="world">The world shader, with camera and look already set.</param>
    /// <param name="eye">Where the camera is.</param>
    /// <param name="look">The picture switches in use.</param>
    /// <param name="outdoorFog">The fog of the open-sky room in view.</param>
    /// <param name="drift">How far the ground has slid along X, in metres: for a level meant to be moving.</param>
    /// <param name="flash">How brightly lightning lights the sky just now, 0 to 1.</param>
    /// <param name="white">How far a blizzard has closed in just now, 0 to 1.</param>
    /// <param name="seconds">The level's clock: a sea with a flow runs by it.</param>
    public void Draw(WorldEffect world, Vector3 eye, WorldLook look, Fog outdoorFog, float drift = 0f, float flash = 0f, float white = 0f, double seconds = 0.0)
    {
        // The dome: no fog, and no depth, so everything else draws over it. Lightning is a fog of its own
        // colour over the whole dome: a night sky is too dark for a tint to lift, so the light is mixed in.
        _device.DepthStencilState = DepthStencilState.None;
        world.SetLook(look with { FogEnabled = flash > 0f || white > 0f });
        if (flash > 0f)
        {
            world.SetFog(new Fog(LightningColour, 0f, DomeRadius / MathF.Min(1f, flash * LightningSkyAmount)));
        }
        else if (white > 0f)
        {
            world.SetFog(new Fog(WhiteoutColour, 0f, DomeRadius / MathF.Min(1f, white)));
        }

        // Seen from a ship that rolls, the sky leans and the sea leans and lifts with it (SeaSwayDef).
        float roll = _sway?.RollAt(seconds) ?? 0f;
        world.SetWorld(roll == 0f ? Matrix.CreateTranslation(eye) : Matrix.CreateRotationX(-roll) * Matrix.CreateTranslation(eye));
        world.SetTexture(_clouds);
        world.Draw(_device, _dome);
        _ridge?.Draw(_device, world);
        _aurora?.Draw(_device, world, eye, seconds);
        if (Blast is not null)
        {
            world.SetLook(look with { FogEnabled = false });
            _blastTriangles = Blast.Draw(_device, world, eye);
        }

        _device.DepthStencilState = DepthStencilState.Default;

        // The sea slides under the eye in whole texture repeats, so it never seems to move.
        float snapX = MathF.Floor(eye.X / SeaTextureMetres) * SeaTextureMetres + drift % SeaTextureMetres;
        float snapZ = MathF.Floor(eye.Z / SeaTextureMetres) * SeaTextureMetres;
        world.SetLook(look);
        world.SetFog(outdoorFog);
        world.SetWorld(_sway is null
            ? Matrix.CreateTranslation(snapX, _seaLevel, snapZ)
            : Matrix.CreateTranslation(snapX, 0f, snapZ - _sway.AxisZ) * Matrix.CreateRotationX(-roll) * Matrix.CreateTranslation(0f, _seaLevel + _sway.HeaveAt(seconds), _sway.AxisZ));
        world.SetTexture(_seaTexture);
        world.SetTint(_seaTint);
        world.SetScroll(WaterFlow.Scroll(_seaFlow, seconds, SeaTextureMetres));
        world.Draw(_device, _sea);
        world.SetScroll(Vector2.Zero);
        world.SetTint(Vector3.One);
        world.SetWorld(Matrix.Identity);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _dome.Dispose();
        _sea.Dispose();
        _aurora?.Dispose();
        _ridge?.Dispose();
        Blast?.Dispose();
    }

    private static Vector3 OnDome(int side, float elevationDegrees)
    {
        float around = MathHelper.TwoPi * side / Sides;
        float up = MathHelper.ToRadians(elevationDegrees);
        return new Vector3(MathF.Cos(around) * MathF.Cos(up), MathF.Sin(up), MathF.Sin(around) * MathF.Cos(up)) * DomeRadius;
    }

    /// <summary>Adds a triangle with a colour per corner, wound to face the middle of the dome.</summary>
    internal static void AddInward(
        MeshBuilder builder, Vector3 a, Vector3 b, Vector3 c, Vector2 uvA, Vector2 uvB, Vector2 uvC,
        Color colourA, Color colourB, Color colourC)
    {
        bool facesIn = Vector3.Dot(Vector3.Cross(b - a, c - a), -(a + b + c)) >= 0f;
        if (facesIn)
        {
            builder.AddTriangle(a, b, c, uvA, uvB, uvC, colourA, colourB, colourC);
        }
        else
        {
            builder.AddTriangle(a, c, b, uvA, uvC, uvB, colourA, colourC, colourB);
        }
    }

    private static Vector2 DomeUv(int side, float elevationDegrees) =>
        new(side * CloudRepeats / (float)Sides, 1f - Math.Clamp(elevationDegrees / 90f, 0f, 1f));
}
