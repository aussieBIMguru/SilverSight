using SilverSight.Sim.Input;

namespace SilverSight.Sim.Weapons;

// The sword (R62): a tap of the trigger slashes, holding it cuts heavily, and holding Aim puts the blade up
// against another. Every number is a first guess until played.
public sealed partial class PlayerWeapons
{
    /// <summary>Seconds the trigger is held before a slash becomes a heavy cut, which then falls by itself.</summary>
    public const float HeavyHoldSeconds = 0.35f;

    /// <summary>Seconds a heavy cut takes, swing and recovery: longer than a slash, and that is its price.</summary>
    public const float HeavyStrikeSeconds = 0.85f;

    /// <summary>Seconds into a heavy cut when it connects.</summary>
    public const float HeavyLandsSeconds = 0.2f;

    private bool _heavy;
    private bool _aimHeld;

    /// <summary>True when the strike under way is a sword's heavy cut.</summary>
    public bool StrikeIsHeavy => _heavy && StrikeIsSlash;

    /// <summary>How many different slashes a tap has. They come in turn, and differ only to look at.</summary>
    public const int SwingKinds = 3;

    /// <summary>Which of them the last slash was: 0 to <see cref="SwingKinds"/> less one.</summary>
    public int Swing { get; private set; } = SwingKinds - 1;

    /// <summary>True while a sword is held up against another: the trigger is free and Aim is held. It stops no bullets.</summary>
    public bool Blocking => _aimHeld && Phase == WeaponPhase.Ready && Current?.Definition.Kind == WeaponKind.Sword;

    /// <summary>Seconds the strike under way takes, start to finish.</summary>
    public float StrikeLength => StrikeIsHeavy ? HeavyStrikeSeconds : StrikeSeconds;

    /// <summary>Seconds into the strike under way when it connects.</summary>
    public float StrikeLands => StrikeIsHeavy ? HeavyLandsSeconds : StrikeLandsSeconds;

    /// <summary>The blade is back: let go and it slashes; hold on and the heavy cut falls.</summary>
    private WeaponSignal WindUpStep(bool fireHeld)
    {
        bool held = PhaseSeconds >= HeavyHoldSeconds;
        if (fireHeld && !held)
        {
            return WeaponSignal.None;
        }

        _heavy = held;
        Swing = held ? Swing : (Swing + 1) % SwingKinds;
        _struck = false;
        Enter(WeaponPhase.Striking);
        return WeaponSignal.StrikeStarted;
    }

    private void NoteAim(in PlayerCommand command) => _aimHeld = command.IsHeld(CommandButtons.Aim);
}
