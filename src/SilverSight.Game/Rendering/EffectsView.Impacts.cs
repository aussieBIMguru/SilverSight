using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SilverSight.Engine.Rendering;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Rendering;

// What a round throws off whatever it strikes: a small puff, and a few bits that fall (Gavin, 1 Jan 2027). Gone in half a second. The
// numbers are first guesses, seen only in stills.
public sealed partial class EffectsView
{
    /// <summary>Most bits in the air at once; the oldest is replaced. They are their own, so a burst of fire doesn't use up an explosion's smoke.</summary>
    public const int MaxGrit = 128;

    /// <summary>How fast bits fall, in metres a second each second: a little over the world's own, so that they are soon gone.</summary>
    private const float GritFalls = 11f;

    /// <summary>A splash this far off, in metres, is drawn at its own size; further, it is drawn larger so as to be seen, up to so many times.</summary>
    private const float SplashFullMetres = 12f, SplashLargest = 4f;

    /// <summary>No bit is darker than this, out of 255, or in a dark room there would be nothing to see.</summary>
    private const int GritDarkest = 48;

    /// <summary>How one look is thrown.</summary>
    /// <param name="Bits">How many bits.</param>
    /// <param name="Speed">How fast they leave, in metres a second.</param>
    /// <param name="Seconds">How long one lasts at the most.</param>
    /// <param name="Wide">How wide one is, in metres.</param>
    /// <param name="Colour">Their colour, in full light.</param>
    /// <param name="Puff">How wide the puff gets, in metres; 0 for none.</param>
    /// <param name="PuffColour">Its colour, in full light.</param>
    /// <param name="Lit">False for what shines by itself.</param>
    /// <param name="Glow">How much brighter than the light on it, so that white shows against white.</param>
    private readonly record struct Throw(int Bits, float Speed, float Seconds, float Wide, Color Colour, float Puff, Color PuffColour, bool Lit = true, float Glow = 1f);

    private readonly Puff[] _grit = new Puff[MaxGrit];
    private readonly DynamicMesh _gritMesh;
    private int _nextGrit;

    private static Throw ThrowOf(ImpactLook look) => look switch
    {
        ImpactLook.Body => new Throw(3, 1.5f, 0.28f, 0.03f, new Color(150, 28, 26), 0.22f, new Color(140, 38, 36)),
        ImpactLook.Sparks => new Throw(5, 4.2f, 0.28f, 0.028f, new Color(255, 214, 120), 0.14f, new Color(120, 120, 124), Lit: false),
        ImpactLook.Splinters => new Throw(4, 2.6f, 0.5f, 0.04f, new Color(196, 150, 96), 0.2f, new Color(170, 146, 116)),
        ImpactLook.Shards => new Throw(5, 2.4f, 0.5f, 0.034f, new Color(226, 240, 255), 0f, default, Lit: false),
        ImpactLook.Snow => new Throw(4, 2f, 0.45f, 0.045f, new Color(255, 255, 255), 0.42f, new Color(255, 255, 255), Glow: 1.35f),
        ImpactLook.Earth => new Throw(5, 2.8f, 0.5f, 0.045f, new Color(120, 94, 66), 0.3f, new Color(132, 112, 88)),
        ImpactLook.Leaves => new Throw(4, 1.8f, 0.6f, 0.05f, new Color(96, 138, 66), 0f, default),
        ImpactLook.Lint => new Throw(2, 1.4f, 0.4f, 0.03f, new Color(190, 186, 180), 0.16f, new Color(170, 166, 162)),
        ImpactLook.Splash => new Throw(6, 3.2f, 0.55f, 0.045f, new Color(214, 232, 244), 0.26f, new Color(206, 226, 240)),
        ImpactLook.Embers => new Throw(6, 3.6f, 0.6f, 0.05f, new Color(255, 170, 60), 0f, default, Lit: false),
        _ => new Throw(4, 2.6f, 0.42f, 0.035f, new Color(196, 192, 184), 0.34f, new Color(186, 182, 174)),
    };

    /// <summary>Bits in the air now.</summary>
    public int GritCount => _grit.Count(bit => bit.Age < bit.Life);

    /// <summary>A round has struck something: what flies off it.</summary>
    /// <param name="level">The level.</param>
    /// <param name="state">Its state.</param>
    /// <param name="position">Where.</param>
    /// <param name="normal">The way the surface faces. Water throws upwards whichever way that is.</param>
    /// <param name="look">What it is thrown as.</param>
    /// <param name="away">How far off the eye is, in metres: a splash out at sea is drawn larger.</param>
    public void AddImpact(Level level, LevelState state, N.Vector3 position, N.Vector3 normal, ImpactLook look, float away)
    {
        Throw thrown = ThrowOf(look);
        bool water = look is ImpactLook.Splash or ImpactLook.Embers;
        N.Vector3 outward = water ? N.Vector3.UnitY : normal, at = position + outward * 0.03f;
        float size = water ? Math.Clamp(away / SplashFullMetres, 1f, SplashLargest) : 1f;
        int room = thrown.Lit ? level.FindRoom(at) : -1;
        Vector3 light = !thrown.Lit ? Vector3.One : room >= 0 ? LightSampler.At(level, state, at, outward, room).ToXna() : new Vector3(0.7f);
        light *= thrown.Glow;
        for (int i = 0; i < thrown.Bits; i++)
        {
            // Mostly straight off it, and a drop goes nearly straight up.
            N.Vector3 way = outward + Scatter() * (water ? 0.35f : 0.75f);
            _grit[_nextGrit] = new Puff
            {
                Position = at, Velocity = way * (thrown.Speed * size * (0.45f + 0.55f * Chance())), Life = thrown.Seconds * MathF.Sqrt(size) * (0.6f + 0.4f * Chance()),
                From = thrown.Wide * size * (0.7f + 0.6f * Chance()), To = thrown.Wide * size * 0.6f, Light = LitBy(thrown.Colour, light),
            };
            _nextGrit = (_nextGrit + 1) % MaxGrit;
        }

        if (thrown.Puff > 0f)
        {
            float wide = thrown.Puff * size;
            AddSmoke(at + outward * wide * 0.3f, outward * (water ? 2.2f * size : 0.9f), 0f, 0.42f * MathF.Sqrt(size), wide * 0.4f, wide, LitBy(thrown.PuffColour, light));
        }
    }

    private static Color LitBy(Color colour, Vector3 light) => new(
        Math.Clamp((int)(colour.R * light.X), GritDarkest * colour.R / 255, 255), Math.Clamp((int)(colour.G * light.Y), GritDarkest * colour.G / 255, 255), Math.Clamp((int)(colour.B * light.Z), GritDarkest * colour.B / 255, 255));

    /// <summary>
    /// Where a round that left the level went into the sea beyond it, or the lava; or null if it stopped before, or what is out there
    /// is ground. The sea is only a picture, so nothing in the sim strikes it.
    /// </summary>
    /// <param name="sky">What is beyond the level.</param>
    /// <param name="from">Where the round set out.</param>
    /// <param name="direction">Its way, a unit vector.</param>
    /// <param name="flew">How far it flew.</param>
    /// <param name="seconds">The level's clock, for a sea that heaves.</param>
    public static N.Vector3? SeaMetBy(SkyDef sky, N.Vector3 from, N.Vector3 direction, float flew, double seconds)
    {
        if (direction.Y >= -1e-3f || !(Surfaces.IsWater(sky.SeaTexture) || ImpactLooks.Of(sky.SeaTexture, SurfaceKind.Water) == ImpactLook.Embers))
        {
            return null;
        }

        float reach = (sky.SeaLevel - from.Y) / direction.Y;
        if (sky.SeaSway is SeaSwayDef sway)
        {
            // It leans, so how high it is depends on where it is met: near enough, from where it would be if it lay flat.
            reach = (sky.SeaLevel + sway.LiftAt(from.Z + direction.Z * reach, seconds) - from.Y) / direction.Y;
        }

        return reach > 0f && reach < flew ? from + direction * reach : null;
    }

    private void UpdateGrit(float frameSeconds)
    {
        for (int i = 0; i < MaxGrit; i++)
        {
            ref Puff bit = ref _grit[i];
            if (bit.Age < bit.Life)
            {
                bit.Age += frameSeconds;
                bit.Position += bit.Velocity * frameSeconds;
                bit.Velocity.Y -= GritFalls * frameSeconds;
            }
        }
    }

    private int DrawGrit(GraphicsDevice device, WorldEffect world, Vector3 right, Vector3 up)
    {
        _gritMesh.Clear();
        for (int i = 0; i < MaxGrit; i++)
        {
            ref Puff bit = ref _grit[i];
            if (bit.Age < bit.Life)
            {
                AddPuff(_gritMesh, bit, bit.Age / bit.Life, right, up, bit.Light);
            }
        }

        if (_gritMesh.Count == 0)
        {
            return 0;
        }

        world.SetWorld(Matrix.Identity);
        world.SetTint(Vector3.One);
        world.SetTexture(_puff);
        return world.Draw(device, _gritMesh);
    }
}
