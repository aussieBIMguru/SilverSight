using Microsoft.Xna.Framework;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Rendering;

// What Act Two's thrown things and a window coming in look like (R40), out of the same puffs as an
// explosion. All first guesses, seen only in stills.
public sealed partial class EffectsView
{
    /// <summary>How wide a flashbang's flash gets and a stun grenade's, in metres, and the seconds each lasts.</summary>
    public const float FlashWide = 3.2f, StunWide = 1.8f, FlashPuffSeconds = 0.35f;

    /// <summary>Puffs of smoke from a smoke bomb: they roll out, and the room's fog takes over from them.</summary>
    public const int SmokeBombPuffs = 24;

    /// <summary>How wide each of those gets, in metres, how fast the first are thrown out, in metres a second, and the longest one lasts.</summary>
    public const float SmokeBombWide = 2.6f, SmokeBombSpeed = 3.4f, SmokeBombSeconds = 4.5f;

    /// <summary>Splinters of light from a pane that is crashed through, how big each is in metres, and how long they show.</summary>
    public const int ShardCount = 26;

    /// <inheritdoc cref="ShardCount"/>
    public const float ShardWide = 0.09f, ShardSeconds = 0.55f;

    /// <summary>Lights in a pulse disc's ring, and the seconds it takes to get as far as it goes.</summary>
    public const int PulseSparks = 28;

    /// <inheritdoc cref="PulseSparks"/>
    public const float PulseRingSeconds = 0.4f;

    /// <summary>Something of Act Two's or Three's going off, by its kind.</summary>
    public void AddBurst(Level level, LevelState state, N.Vector3 position, BurstKind kind, float reach)
    {
        N.Vector3 at = position + N.Vector3.UnitY * 0.25f;
        if (kind == BurstKind.Smoke)
        {
            for (int i = 0; i < SmokeBombPuffs; i++)
            {
                N.Vector3 out3 = Scatter();
                AddSmoke(at, out3 * SmokeBombSpeed * (0.4f + 0.6f * Chance()), 0.04f * i, SmokeBombSeconds * (0.6f + 0.4f * Chance()), 0.5f, SmokeBombWide * (0.7f + 0.3f * Chance()), PaleSmoke);
            }

            return;
        }

        if (kind == BurstKind.Pulse)
        {
            // A ring of cold light, out along the floor as far as it reaches and gone (R62). No smoke: nothing has burnt.
            for (int i = 0; i < PulseSparks; i++)
            {
                float round = MathF.Tau * i / PulseSparks;
                AddLight(at, new N.Vector3(MathF.Cos(round), 0f, MathF.Sin(round)) * (reach / PulseRingSeconds), 0f, PulseRingSeconds, 0.16f, 0.5f);
            }

            AddLight(at, N.Vector3.Zero, 0f, PulseRingSeconds * 0.5f, 0.3f, 1.4f);
            return;
        }

        float wide = kind == BurstKind.Flash ? FlashWide : StunWide;
        for (int i = 0; i < FirePerBlast; i++)
        {
            float mine = wide * (0.6f + 0.4f * Chance());
            AddLight(at + Scatter() * 0.15f, Scatter() * reach * 0.1f, 0f, FlashPuffSeconds * (0.6f + 0.4f * Chance()), mine * 0.5f, mine);
        }

        for (int i = 0; i < SmokePerBlast / 2; i++)
        {
            N.Vector3 out3 = Scatter();
            AddSmoke(at + out3 * 0.2f, out3 * 0.8f, 0.05f * i, SmokeSeconds * 0.5f, 0.3f, wide * 0.4f, PaleSmoke);
        }
    }

    /// <summary>The pane a man has come through: bright splinters thrown in with him. They hurt nobody.</summary>
    /// <param name="level">The level.</param>
    /// <param name="state">What has changed in it.</param>
    /// <param name="position">The middle of the pane.</param>
    /// <param name="inward">The way he came.</param>
    public void AddShards(Level level, LevelState state, N.Vector3 position, N.Vector3 inward)
    {
        N.Vector3 across = N.Vector3.Cross(inward, N.Vector3.UnitY);
        for (int i = 0; i < ShardCount; i++)
        {
            N.Vector3 from = position + across * (Chance() - 0.5f) * 1.5f + N.Vector3.UnitY * (Chance() - 0.5f) * 1.6f;
            N.Vector3 thrown = inward * (3f + 5f * Chance()) + across * (Chance() - 0.5f) * 3f - N.Vector3.UnitY * (1f + 3f * Chance());
            AddLight(from, thrown, 0f, ShardSeconds * (0.5f + 0.5f * Chance()), ShardWide * (0.5f + Chance()), ShardWide * 0.4f);
        }
    }

    private static readonly Color PaleSmoke = new(150, 152, 156), ColdLight = new(225, 238, 255);

    /// <summary>A puff of white light, not of fire.</summary>
    private void AddLight(N.Vector3 at, N.Vector3 velocity, float wait, float life, float from, float to)
    {
        _fire[_nextFire] = new Puff { Position = at, Velocity = velocity, Age = -wait, Life = life, From = from, To = to, Light = ColdLight, Cold = true };
        _nextFire = (_nextFire + 1) % MaxFire;
    }

    private void AddSmoke(N.Vector3 at, N.Vector3 velocity, float wait, float life, float from, float to, Color light)
    {
        _smoke[_nextSmoke] = new Puff { Position = at, Velocity = velocity, Age = -wait, Life = life, From = from, To = to, Light = light };
        _nextSmoke = (_nextSmoke + 1) % MaxSmoke;
    }
}
