using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SilverSight.Engine.Rendering;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Rendering;

// What an explosion looks like (R14 play-test: "can grenades and small explosions of things actually make an
// explosion/smoke effect"): a ball of fire that swells and is gone in half a second, and smoke that rises
// out of it and thins. Flat pictures that always face the eye, as the period did it. Sized by the blast, so
// an alarm button's pop is small and a fuel drum is not. All first guesses, seen only in stills.
public sealed partial class EffectsView
{
    /// <summary>Most pieces of fire and of smoke alive at once; the oldest is replaced.</summary>
    public const int MaxFire = 112;

    /// <inheritdoc cref="MaxFire"/>
    public const int MaxSmoke = 144;

    /// <summary>Pieces of fire and of smoke an explosion throws out.</summary>
    public const int FirePerBlast = 6;

    /// <inheritdoc cref="FirePerBlast"/>
    public const int SmokePerBlast = 9;

    /// <summary>Seconds the fire lasts, and the smoke.</summary>
    public const float FireSeconds = 0.5f;

    /// <inheritdoc cref="FireSeconds"/>
    public const float SmokeSeconds = 3.2f;

    /// <summary>How wide the fire gets, and the smoke, as a share of the blast's radius.</summary>
    public const float FireShare = 0.5f;

    /// <inheritdoc cref="FireShare"/>
    public const float SmokeShare = 0.45f;

    /// <summary>Metres a second smoke rises.</summary>
    public const float SmokeRise = 0.7f;

    /// <summary>How solid smoke is when it is thickest, 0 to 1. It is drawn in three thicknesses.</summary>
    public const float SmokeThickest = 0.6f;

    private const int SmokeLevels = 3;

    private struct Puff
    {
        public N.Vector3 Position;
        public N.Vector3 Velocity;
        public float Age;
        public float Life;
        public float From;
        public float To;
        public Color Light;

        // Light with no heat in it (a flash, a splinter of glass): white, and it only fades.
        public bool Cold;
    }

    private readonly Puff[] _fire = new Puff[MaxFire];
    private readonly Puff[] _smoke = new Puff[MaxSmoke];
    private readonly DynamicMesh[] _smokeMeshes = new DynamicMesh[SmokeLevels];
    private readonly BlendState[] _smokeBlends = new BlendState[SmokeLevels];
    private DynamicMesh _fireMesh = null!;
    private Texture2D _puff = null!;
    private int _nextFire;
    private int _nextSmoke;
    private uint _puffSeed = 0x9E3779B9;

    /// <summary>Pieces of fire and smoke in the air now.</summary>
    public int PuffCount
    {
        get
        {
            int alive = 0;
            foreach (Puff puff in _fire)
            {
                alive += puff.Age < puff.Life ? 1 : 0;
            }

            foreach (Puff puff in _smoke)
            {
                alive += puff.Age < puff.Life ? 1 : 0;
            }

            return alive;
        }
    }

    /// <summary>An explosion: fire at once, smoke out of it. Sized by the blast's radius.</summary>
    public void AddExplosion(Level level, LevelState state, N.Vector3 position, float radius)
    {
        int room = level.FindRoom(position);
        Color light = room >= 0 ? LightSampler.At(level, state, position, N.Vector3.UnitY, room).ToColour() : Color.Gray;

        // Smoke is never darker than this, or in a dark room there would be nothing to see.
        Color smoke = new(Math.Max((int)light.R, 70), Math.Max((int)light.G, 70), Math.Max((int)light.B, 72));
        for (int i = 0; i < FirePerBlast; i++)
        {
            N.Vector3 out3 = Scatter();
            float wide = radius * FireShare * (0.7f + 0.3f * Chance());
            _fire[_nextFire] = new Puff
            {
                Position = position + out3 * radius * 0.12f, Velocity = out3 * radius * 0.5f + N.Vector3.UnitY * radius * 0.25f,
                Age = -0.03f * i, Life = FireSeconds * (0.7f + 0.3f * Chance()), From = wide * 0.35f, To = wide, Light = Color.White,
            };
            _nextFire = (_nextFire + 1) % MaxFire;
        }

        for (int i = 0; i < SmokePerBlast; i++)
        {
            N.Vector3 out3 = Scatter();
            float wide = radius * SmokeShare * (0.7f + 0.3f * Chance());
            _smoke[_nextSmoke] = new Puff
            {
                Position = position + out3 * radius * 0.15f, Velocity = out3 * radius * 0.3f + N.Vector3.UnitY * SmokeRise * (0.6f + 0.6f * Chance()),
                Age = -0.12f - 0.05f * i, Life = SmokeSeconds * (0.6f + 0.4f * Chance()), From = wide * 0.4f, To = wide, Light = smoke,
            };
            _nextSmoke = (_nextSmoke + 1) % MaxSmoke;
        }
    }

    /// <summary>One puff of a trail, and a lick of flame in it if it burns.</summary>
    public void AddSmoke(N.Vector3 position, float wide, float seconds, Color colour, bool burning)
    {
        _smoke[_nextSmoke] = new Puff { Position = position, Velocity = Scatter() * 0.35f + N.Vector3.UnitY * SmokeRise, Life = seconds * (0.7f + 0.3f * Chance()), From = wide * 0.35f, To = wide, Light = colour };
        _nextSmoke = (_nextSmoke + 1) % MaxSmoke;
        if (burning)
        {
            _fire[_nextFire] = new Puff { Position = position, Velocity = Scatter() * 0.6f + N.Vector3.UnitY, Life = FireSeconds * 0.8f, From = wide * 0.3f, To = wide * 0.5f, Light = Color.White };
            _nextFire = (_nextFire + 1) % MaxFire;
        }
    }

    /// <summary>
    /// Draws the fire and the smoke, facing the eye. Fire is added to what is behind it; smoke covers it,
    /// thinner as it ages. Neither writes depth. Returns the triangles drawn.
    /// </summary>
    /// <param name="device">The device.</param>
    /// <param name="world">The world effect, with its camera and look set.</param>
    /// <param name="right">The eye's right, a unit vector.</param>
    /// <param name="up">The eye's up, a unit vector.</param>
    public int DrawPuffs(GraphicsDevice device, WorldEffect world, Vector3 right, Vector3 up)
    {
        _fireMesh.Clear();
        foreach (DynamicMesh mesh in _smokeMeshes)
        {
            mesh.Clear();
        }

        for (int i = 0; i < MaxSmoke; i++)
        {
            ref Puff puff = ref _smoke[i];
            if (puff.Age < 0f || puff.Age >= puff.Life)
            {
                continue;
            }

            // Thickest young, thinnest old: three steps, so three draws.
            float gone = puff.Age / puff.Life;
            int level = Math.Min(SmokeLevels - 1, (int)(gone * SmokeLevels));
            AddPuff(_smokeMeshes[level], puff, gone, right, up, puff.Light);
        }

        for (int i = 0; i < MaxFire; i++)
        {
            ref Puff puff = ref _fire[i];
            if (puff.Age < 0f || puff.Age >= puff.Life)
            {
                continue;
            }

            // White-hot, then orange, then a dull red as it goes out.
            float gone = puff.Age / puff.Life;
            Color heat = puff.Cold ? puff.Light : gone < 0.25f
                ? Color.Lerp(new Color(255, 250, 220), new Color(255, 190, 70), gone / 0.25f)
                : Color.Lerp(new Color(255, 190, 70), new Color(120, 24, 8), (gone - 0.25f) / 0.75f);
            AddPuff(_fireMesh, puff, gone, right, up, heat * (1f - gone * gone));
        }

        int triangles = DrawGrit(device, world, right, up) + DrawCases(device, world, right, up);
        if (_fireMesh.Count == 0 && _smokeMeshes[0].Count + _smokeMeshes[1].Count + _smokeMeshes[2].Count == 0)
        {
            return triangles;
        }

        BlendState blend = device.BlendState;
        DepthStencilState depth = device.DepthStencilState;
        device.DepthStencilState = DepthStencilState.DepthRead;
        world.SetWorld(Matrix.Identity);
        world.SetTint(Vector3.One);
        world.SetTexture(_puff);
        for (int level = 0; level < SmokeLevels; level++)
        {
            if (_smokeMeshes[level].Count > 0)
            {
                device.BlendState = _smokeBlends[level];
                triangles += world.Draw(device, _smokeMeshes[level]);
            }
        }

        if (_fireMesh.Count > 0)
        {
            device.BlendState = BlendState.Additive;
            triangles += world.Draw(device, _fireMesh);
        }

        device.BlendState = blend;
        device.DepthStencilState = depth;
        return triangles;
    }

    private static void AddPuff(DynamicMesh mesh, in Puff puff, float gone, Vector3 right, Vector3 up, Color colour)
    {
        // Swells fast at first and then slowly, as a cloud does.
        float half = MathHelper.Lerp(puff.From, puff.To, MathF.Sqrt(gone)) / 2f;
        Vector3 centre = puff.Position.ToXna(), across = right * half, upward = up * half;
        mesh.AddQuad(centre - across + upward, centre - across - upward, centre + across - upward, centre + across + upward, colour);
    }

    private void MakePuffs(GraphicsDevice device)
    {
        _fireMesh = new DynamicMesh(device, MaxFire);
        for (int level = 0; level < SmokeLevels; level++)
        {
            _smokeMeshes[level] = new DynamicMesh(device, MaxSmoke);

            // The world's shader writes no alpha, so how solid the smoke is comes from the blend itself.
            byte solid = (byte)(255f * SmokeThickest * (SmokeLevels - level) / SmokeLevels);
            _smokeBlends[level] = new BlendState
            {
                ColorSourceBlend = Blend.BlendFactor, AlphaSourceBlend = Blend.BlendFactor, ColorDestinationBlend = Blend.InverseBlendFactor,
                AlphaDestinationBlend = Blend.InverseBlendFactor, BlendFactor = new Color(solid, solid, solid, solid),
            };
        }

        // The one picture both use: a lumpy round cloud, bright in the middle, cut out at its ragged edge.
        const int size = 32;
        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                float angle = MathF.Atan2(dy, dx), distance = MathF.Sqrt(dx * dx + dy * dy);
                float edge = 0.8f + 0.1f * MathF.Sin(angle * 5f + 0.6f) + 0.07f * MathF.Sin(angle * 9f + 2.1f);
                if (distance > edge)
                {
                    pixels[y * size + x] = Color.Transparent;
                    continue;
                }

                // Lumps inside it, and darker towards the edge.
                float lump = 0.5f + 0.5f * MathF.Sin(dx * 7f + 1.3f) * MathF.Sin(dy * 6f + 0.4f);
                float bright = Math.Clamp(1f - 0.55f * (distance / edge) * (distance / edge) - 0.12f * lump, 0.2f, 1f);
                pixels[y * size + x] = new Color(bright, bright, bright, 1f);
            }
        }

        _puff = new Texture2D(device, size, size);
        _puff.SetData(pixels);
    }

    private void UpdatePuffs(float frameSeconds)
    {
        for (int i = 0; i < MaxFire; i++)
        {
            ref Puff puff = ref _fire[i];
            puff.Age += frameSeconds;
            if (puff.Age > 0f && puff.Age < puff.Life)
            {
                puff.Position += puff.Velocity * frameSeconds;
                puff.Velocity *= MathF.Max(0f, 1f - 4f * frameSeconds);
            }
        }

        for (int i = 0; i < MaxSmoke; i++)
        {
            ref Puff puff = ref _smoke[i];
            puff.Age += frameSeconds;
            if (puff.Age > 0f && puff.Age < puff.Life)
            {
                // Thrown outwards at first, then only rising.
                puff.Position += puff.Velocity * frameSeconds;
                float keep = MathF.Max(0f, 1f - 2.5f * frameSeconds);
                puff.Velocity = new N.Vector3(puff.Velocity.X * keep, puff.Velocity.Y + (SmokeRise - puff.Velocity.Y) * 2f * frameSeconds, puff.Velocity.Z * keep);
            }
        }
    }

    private void DisposePuffs()
    {
        _fireMesh.Dispose();
        _puff.Dispose();
        for (int level = 0; level < SmokeLevels; level++)
        {
            _smokeMeshes[level].Dispose();
            _smokeBlends[level].Dispose();
        }
    }

    /// <summary>A number from 0 to 1. Only for how an effect looks: nothing in the game depends on it.</summary>
    private float Chance()
    {
        _puffSeed ^= _puffSeed << 13;
        _puffSeed ^= _puffSeed >> 17;
        _puffSeed ^= _puffSeed << 5;
        return (_puffSeed >> 8) / 16777216f;
    }

    private N.Vector3 Scatter()
    {
        N.Vector3 direction = new(Chance() * 2f - 1f, Chance() * 1.2f - 0.2f, Chance() * 2f - 1f);
        return direction.LengthSquared() > 1e-4f ? N.Vector3.Normalize(direction) : N.Vector3.UnitY;
    }
}