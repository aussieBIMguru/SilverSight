using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SilverSight.Engine.Rendering;

namespace SilverSight.Game.Rendering;

/// <summary>
/// What comes down behind the plane at the end of HAVEN (R57), and what it does: a spark falling out of the sky, a ball of fire, a wall of
/// snow running out along the ground from it, and a cloud that climbs and rolls over at the top. It is part of the sky, drawn after it and
/// before all else, so that the land stands in front of its foot and the fog that hides anything so far off has no say in it. Flat
/// pictures that face the eye, worked out afresh from the clock at every redraw. Every number is a first guess until seen.
/// </summary>
public sealed class BlastView : IDisposable
{
    /// <summary>Seconds before it lands that it is first seen, how high it is then, and how far to one side, in metres.</summary>
    public const float SeenBefore = 4.5f, FallsFrom = 190f, FallsAcross = 120f;

    /// <summary>How high the cloud climbs, how wide its head gets and how wide its stem is, in metres; and over how many seconds it does most of it.</summary>
    /// <remarks>No higher than can be seen from the hold, under the roof and the tail: at 215 m only its stem was.</remarks>
    public const float CloudTall = 82f, CloudWide = 66f, StemWide = 24f, CloudSeconds = 5f;

    /// <summary>How much it goes on growing by, each second; and how far under the ground its foot is, in metres: the land is not drawn as far off as this is, and it hung in the air.</summary>
    private const float StillGrows = 0.05f, FootBelow = 110f;

    /// <summary>Seconds the ball of fire is seen, and how wide it gets, in metres.</summary>
    public const float FireSeconds = 4.5f, FireWide = 95f;

    /// <summary>Seconds the flash fills the sky.</summary>
    public const float FlashSeconds = 1.6f;

    /// <summary>How far off everything is really drawn, in metres: inside the dome of the sky, and as big as it would look where it is.</summary>
    private const float DrawnAt = 120f;

    private const int StemPuffs = 26, HeadRound = 14, WavePuffs = 34, TrailPuffs = 16, Most = 160;

    private static readonly Color Ember = new(255, 132, 44), Soot = new(74, 66, 70), Snow = new(176, 182, 206), White = new(255, 250, 226);

    private readonly DynamicMesh _solid, _glow;
    private readonly Texture2D _lump, _halo;

    /// <summary>Makes the pictures it is made of.</summary>
    /// <param name="device">The graphics device.</param>
    public BlastView(GraphicsDevice device)
    {
        _solid = new DynamicMesh(device, Most);
        _glow = new DynamicMesh(device, Most);
        _lump = Picture(device, soft: false);
        _halo = Picture(device, soft: true);
    }

    /// <summary>Seconds since it landed, below 0 for how long until it does; null and nothing is drawn. Set before each draw.</summary>
    public float? Since { get; set; }

    /// <summary>Where it lands, and how fast the wave runs out from there, in metres a second.</summary>
    public Vector3 Lands { get; set; }

    /// <inheritdoc cref="Lands"/>
    public float WaveSpeed { get; set; } = 170f;

    /// <summary>How brightly the flash lights the sky so long after the landing, 0 to 1: all at once, and gone in a second or two. Pure.</summary>
    public static float FlashAt(float? since) => since is >= 0f and < FlashSeconds ? (1f - since.Value / FlashSeconds) * (1f - since.Value / FlashSeconds) : 0f;

    /// <summary>How much of its height the cloud has, 0 to 1. Pure.</summary>
    public static float GrownAt(float since) => since <= 0f ? 0f : 1f - MathF.Exp(-since / CloudSeconds * 1.6f);

    /// <summary>Draws it, with nothing written to depth. Returns the triangles drawn.</summary>
    /// <param name="device">The graphics device.</param>
    /// <param name="world">The world shader, with its fog off.</param>
    /// <param name="eye">Where the camera is.</param>
    public int Draw(GraphicsDevice device, WorldEffect world, Vector3 eye)
    {
        if (Since is not float since || since < -SeenBefore)
        {
            return 0;
        }

        _solid.Clear();
        _glow.Clear();
        if (since < 0f)
        {
            Falling(eye, since);
        }
        else
        {
            Wave(eye, since);
            Cloud(eye, since);
            if (since < FireSeconds)
            {
                float gone = since / FireSeconds, wide = FireWide * MathF.Sqrt(MathF.Min(1f, since / 1.4f));
                Vector3 at = Lands + Vector3.UnitY * (wide * 0.25f + since * 14f);
                Add(_glow, eye, at, wide * 1.9f, Ember * (0.75f * (1f - gone)));
                Add(_glow, eye, at, wide, Color.Lerp(White, Ember, MathF.Min(1f, gone * 1.6f)) * (1f - gone * gone));
            }
        }

        BlendState blend = device.BlendState;
        world.SetWorld(Matrix.Identity);
        world.SetTint(Vector3.One);
        world.SetTexture(_lump);
        device.BlendState = BlendState.Opaque;
        int triangles = world.Draw(device, _solid);
        world.SetTexture(_halo);
        device.BlendState = BlendState.Additive;
        triangles += world.Draw(device, _glow);
        device.BlendState = blend;
        return triangles;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _solid.Dispose();
        _glow.Dispose();
        _lump.Dispose();
        _halo.Dispose();
    }

    /// <summary>On its way down: a hot spark, and the smoke it has left behind it.</summary>
    private void Falling(Vector3 eye, float since)
    {
        for (int i = TrailPuffs; i > 0; i--)
        {
            float then = since - i * 0.11f;
            if (then >= -SeenBefore)
            {
                Add(_solid, eye, FallingAt(then), 3.5f + i * 0.55f, Color.Lerp(Snow, Soot, 0.35f));
            }
        }

        Add(_glow, eye, FallingAt(since), 34f, Ember * 0.8f);
        Add(_glow, eye, FallingAt(since), 13f, White);
    }

    private Vector3 FallingAt(float since)
    {
        // It comes down faster and straighter as it goes.
        float up = -since / SeenBefore;
        return Lands + new Vector3(0f, FallsFrom * up, FallsAcross * up * up);
    }

    /// <summary>The wall of snow running out along the ground, until it is over the eye.</summary>
    private void Wave(Vector3 eye, float since)
    {
        float out3 = WaveSpeed * since, away = Vector2.Distance(new Vector2(eye.X, eye.Z), new Vector2(Lands.X, Lands.Z));
        if (out3 > away)
        {
            return;
        }

        float facing = MathF.Atan2(eye.Z - Lands.Z, eye.X - Lands.X);
        for (int i = 0; i < WavePuffs; i++)
        {
            // Only the half of it that is coming this way: the rest is behind the cloud.
            float round = facing + ((i + 0.5f) / WavePuffs - 0.5f) * MathF.PI * 1.1f, tall = 16f + 20f * MathF.Min(1f, since) + 9f * Rough(i, 1);
            Vector3 at = Lands + new Vector3(MathF.Cos(round) * out3, tall * 0.2f, MathF.Sin(round) * out3);
            Add(_solid, eye, at, tall, Color.Lerp(Snow, Ember, 0.45f * MathF.Max(0f, 1f - since)));
        }
    }

    /// <summary>The cloud: a stem of lumps, and a ring of them at the top that rolls outwards and under.</summary>
    private void Cloud(Vector3 eye, float since)
    {
        // It goes on growing after the first rush, faster than the plane leaves it behind.
        float still = 1f + since * StillGrows, grown = GrownAt(since), top = CloudTall * grown * still, heat = MathF.Exp(-since / 3.2f), wide = CloudWide * MathF.Pow(grown, 0.8f) * still;
        for (int i = 0; i < StemPuffs; i++)
        {
            // Broad at the foot, narrow in the middle, and climbing: each lump goes up into the head and starts again below.
            float up = (i / (float)StemPuffs + since * 0.09f) % 1f, foot = (1f - up) * (1f - up);
            Vector3 at = Lands + new Vector3((Rough(i, 2) - 0.5f) * StemWide * 0.5f, (top + FootBelow) * up - FootBelow,(Rough(i, 3) - 0.5f) * StemWide * 0.5f);
            Add(_solid, eye, at, StemWide * (0.9f + 1.5f * foot) * (0.35f + 0.65f * grown), Shade(heat * (0.5f + 0.5f * up), 0.8f + 0.2f * Rough(i, 4)));
        }

        // The far side of the ring first, and the near side over it.
        float facing = MathF.Atan2(eye.Z - Lands.Z, eye.X - Lands.X);
        for (int step = 0; step < HeadRound * 2; step++)
        {
            int place = step / 2;
            float from = (place + 0.5f) / HeadRound * MathF.PI, round = facing + MathF.PI + (step % 2 == 0 ? from : -from);
            float roll = since * 0.9f + Rough(step, 5) * MathHelper.TwoPi, ring = wide * (0.62f + 0.24f * MathF.Cos(roll));
            Vector3 at = Lands + new Vector3(MathF.Cos(round) * ring, top + wide * 0.22f * MathF.Sin(roll), MathF.Sin(round) * ring);
            Add(_solid, eye, at, wide * (0.62f + 0.2f * Rough(step, 6)), Shade(heat, 0.72f + 0.28f * (MathF.Sin(roll) * 0.5f + 0.5f)));
        }

        Add(_solid, eye, Lands + Vector3.UnitY * (top + wide * 0.34f), wide * 1.15f, Shade(heat, 1f));

        // Fire still inside it, showing through the underside.
        Add(_glow, eye, Lands + Vector3.UnitY * (top - wide * 0.12f), wide * 1.9f, Ember * (0.55f * heat));
    }

    private static Color Shade(float heat, float light) => Color.Lerp(new Color(Soot.ToVector3() * light * 1.5f), Color.Lerp(Ember, White, heat * 0.5f), MathF.Min(1f, heat * 0.9f));

    /// <summary>One picture, as wide as it would look where it is, but drawn on a sphere round the eye.</summary>
    private static void Add(DynamicMesh mesh, Vector3 eye, Vector3 at, float wide, Color colour)
    {
        Vector3 to = at - eye;
        float away = to.Length();
        if (away < 1f)
        {
            return;
        }

        Vector3 towards = to / away, right = Vector3.Cross(towards, Vector3.UnitY);
        if (right.LengthSquared() < 1e-4f)
        {
            return;
        }

        right.Normalize();
        float half = wide / 2f * (DrawnAt / away);
        Vector3 middle = eye + towards * DrawnAt, up = Vector3.Cross(right, towards) * half;
        right *= half;
        mesh.AddQuad(middle - right + up, middle - right - up, middle + right - up, middle + right + up, colour);
    }

    /// <summary>A number from 0 to 1 that is always the same for the same lump.</summary>
    private static float Rough(int index, int salt)
    {
        uint h = (uint)(index * 374761393 + salt * 668265263);
        h = (h ^ (h >> 13)) * 1274126177u;
        return ((h ^ (h >> 16)) & 0xFFFFFF) / 16777216f;
    }

    /// <summary>A lump of cloud with a ragged edge, lit from above; or a round glow that fades to nothing.</summary>
    private static Texture2D Picture(GraphicsDevice device, bool soft)
    {
        const int size = 64;
        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f, distance = MathF.Sqrt(dx * dx + dy * dy), angle = MathF.Atan2(dy, dx);
                if (soft)
                {
                    float glow = MathF.Max(0f, 1f - distance);
                    pixels[y * size + x] = new Color(new Vector4(glow * glow * (3f - 2f * glow)) { W = 1f });
                    continue;
                }

                float edge = 0.82f + 0.08f * MathF.Sin(angle * 5f + 0.6f) + 0.06f * MathF.Sin(angle * 9f + 2.1f) + 0.03f * MathF.Sin(angle * 17f);
                float lump = MathF.Sin(dx * 7f + 1.3f) * MathF.Sin(dy * 6f + 0.4f) + 0.5f * MathF.Sin(dx * 15f) * MathF.Sin(dy * 13f + 1f);
                float bright = Math.Clamp(0.74f - 0.26f * dy - 0.2f * distance * distance + 0.12f * lump, 0.2f, 1f);
                pixels[y * size + x] = distance > edge ? Color.Transparent : new Color(bright, bright, bright, 1f);
            }
        }

        Texture2D picture = new(device, size, size);
        picture.SetData(pixels);
        return picture;
    }
}
