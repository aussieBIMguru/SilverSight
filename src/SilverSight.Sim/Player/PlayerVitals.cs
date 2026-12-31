using System.Numerics;
using SilverSight.Sim.Core;

namespace SilverSight.Sim.Player;

/// <summary>
/// The player's health and armour (BRIEF §5): two separate bars. Armour soaks damage first; health never
/// refills by itself. After a hit there is a short window of reduced damage, so one burst can't delete you.
/// </summary>
public sealed class PlayerVitals
{
    /// <summary>Full health.</summary>
    public const float MaxHealth = 100f;

    /// <summary>A full vest.</summary>
    public const float MaxArmour = 100f;

    /// <summary>
    /// Seconds after a hit during which further hits do less: long enough to cover the next round of the
    /// same burst (an eighth of a second apart), and no longer. At half a second, as first guessed, three
    /// guards firing in turn kept the window open for good and every bullet did half (R6's fairness run).
    /// </summary>
    public const float ShieldedSeconds = 0.15f;

    /// <summary>Share of damage taken during that window.</summary>
    public const float ShieldedScale = 0.5f;

    private float _sinceHit = float.MaxValue;

    /// <summary>Health, 0 to <see cref="MaxHealth"/>.</summary>
    public float Health { get; private set; } = MaxHealth;

    /// <summary>Armour, 0 to <see cref="MaxArmour"/>.</summary>
    public float Armour { get; private set; }

    /// <summary>True once health has run out. Death itself arrives with M4.</summary>
    public bool IsDown => Health <= 0f;

    /// <summary>Counts time since the last hit.</summary>
    public void Step(float stepSeconds) => _sinceHit += stepSeconds;

    /// <summary>
    /// Takes damage: armour first, then health. Returns what was actually taken after the after-hit window.
    /// </summary>
    /// <param name="amount">Damage before any reduction.</param>
    /// <param name="towardsHarm">Direction from the player towards where it came from, for the HUD's edge flash.</param>
    /// <param name="position">Where the player is, for the event.</param>
    /// <param name="events">Where to report it; may be null.</param>
    public float Hurt(float amount, Vector3 towardsHarm, Vector3 position, List<SimEvent>? events = null)
    {
        if (amount <= 0f)
        {
            return 0f;
        }

        float taken = _sinceHit < ShieldedSeconds ? amount * ShieldedScale : amount;
        _sinceHit = 0f;

        float soaked = MathF.Min(Armour, taken);
        Armour -= soaked;
        Health = MathF.Max(0f, Health - (taken - soaked));
        events?.Add(new SimEvent(SimEventKind.PlayerHurt, -1, position, taken, towardsHarm));
        return taken;
    }

    /// <summary>Takes health and nothing else: harm that a vest is no help against and that comes from no direction (a live rail).</summary>
    public void Shock(float amount, Vector3 position, List<SimEvent> events)
    {
        float taken = Math.Clamp(amount, 0f, Health);
        Health -= taken;
        events.Add(new SimEvent(SimEventKind.PlayerHurt, -1, position, taken));
    }

    /// <summary>Restores health, up to full.</summary>
    public void Heal(float amount) => Health = Math.Clamp(Health + MathF.Max(0f, amount), 0f, MaxHealth);

    /// <summary>Adds armour, up to a full vest.</summary>
    public void AddArmour(float amount) => Armour = Math.Clamp(Armour + MathF.Max(0f, amount), 0f, MaxArmour);
}
