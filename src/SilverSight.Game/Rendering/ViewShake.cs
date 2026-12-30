using SilverSight.Sim.Core;
using N = System.Numerics;

namespace SilverSight.Game.Rendering;

/// <summary>
/// The jolt to the player's view when something goes off (R36 made it a rule of its own; it was a few
/// lines in the presenter that knew only explosions and hits). It is driven by what the sim reports and
/// by nothing else: an explosion jolts by how near it is, a hit by how hard, a piece of roof landing by
/// how near, and a place shuddering (<see cref="SimEventKind.Rumble"/>) by how hard wherever the player
/// is. Each is a pulse: the view wobbles twice and settles in about half a second, and a new pulse while
/// one is dying only ever makes it stronger. The player's setting that turns flashes off turns this off
/// too (<see cref="Calm"/>). Every number is a first guess.
/// </summary>
public sealed class ViewShake
{
    /// <summary>How long a pulse lasts at its strongest, in seconds, and how far it tips the view at full strength, in radians.</summary>
    public const float Seconds = 0.6f, Radians = 0.035f;

    /// <summary>How hard a hit of <see cref="HitJoltDamage"/> jolts the view, as a share of an explosion's worst.</summary>
    public const float HitJolt = 0.55f, HitJoltDamage = 20f;

    /// <summary>A piece of roof landing jolts as an explosion of this radius would: it is felt along a corridor, not across a level.</summary>
    public const float LandingRadius = 3.5f;

    /// <summary>The whole place going (a clock that kills, a missile leaving) jolts at full strength.</summary>
    public const float Whole = 1f;

    /// <summary>HAVEN going, some way behind the plane: felt, before its wave arrives and is felt a good deal more.</summary>
    public const float LandingJolt = 0.6f;

    private float _clock;

    /// <summary>How strong the pulse is now, 0 to 1.</summary>
    public float Strength { get; private set; }

    /// <summary>True when the player has turned flashes and shake off: nothing jolts the view.</summary>
    public bool Calm { get; set; }

    /// <summary>How hard an explosion jolts the view, 0 to 1: full within its radius, fading to nothing at four times that.</summary>
    public static float ForBlast(float distance, float radius) =>
        radius <= 0f ? 0f : Math.Clamp((radius * 4f - distance) / (radius * 3f), 0f, 1f);

    /// <summary>How hard a hit jolts the view: harder for a harder hit, never nothing, never the worst.</summary>
    public static float ForHit(float damage) => Math.Clamp(HitJolt * damage / HitJoltDamage, HitJolt * 0.5f, 0.9f);

    /// <summary>
    /// How hard one of the sim's events jolts a view at a place, 0 to 1; 0 for an event that does not.
    /// </summary>
    /// <param name="simEvent">What happened.</param>
    /// <param name="eye">Where the player's eye is.</param>
    public static float For(in SimEvent simEvent, N.Vector3 eye) => simEvent.Kind switch
    {
        SimEventKind.Explosion => ForBlast(N.Vector3.Distance(simEvent.Position, eye), simEvent.Amount),
        SimEventKind.IceBroken or SimEventKind.Geyser => ForBlast(N.Vector3.Distance(simEvent.Position, eye), simEvent.Amount * 2f),
        SimEventKind.PlayerHurt => ForHit(simEvent.Amount),
        SimEventKind.RockFell => ForBlast(N.Vector3.Distance(simEvent.Position, eye), LandingRadius),
        SimEventKind.Rumble => Math.Clamp(simEvent.Amount, 0f, 1f),
        SimEventKind.ClockRanOut or SimEventKind.BlastWave => Whole,
        SimEventKind.MissileLanded => LandingJolt,
        _ => 0f,
    };

    /// <summary>Starts a pulse, or strengthens the one that is dying.</summary>
    public void Jolt(float strength) => Strength = MathF.Max(Strength, Math.Clamp(strength, 0f, 1f));

    /// <summary>Lets the pulse die away by one frame.</summary>
    public void Update(float frameSeconds)
    {
        Strength = MathF.Max(0f, Strength - frameSeconds / Seconds);
        _clock += frameSeconds;
    }

    /// <summary>How far the view is turned and tipped by it at this moment, in radians: two quick wobbles that die away.</summary>
    public (float Yaw, float Pitch) Offset
    {
        get
        {
            float jolt = Calm ? 0f : Strength * Strength * Radians;
            return (jolt * MathF.Sin(_clock * 47f), jolt * MathF.Sin(_clock * 61f));
        }
    }
}
