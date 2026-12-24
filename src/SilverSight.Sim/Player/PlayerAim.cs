using System.Numerics;
using SilverSight.Sim.Input;
using SilverSight.Sim.Weapons;

namespace SilverSight.Sim.Player;

/// <summary>Feel numbers for precision aim. All first guesses.</summary>
public sealed record AimTuning
{
    /// <summary>The defaults.</summary>
    public static AimTuning Default { get; } = new();

    /// <summary>Field of view from the hip, in degrees. The view uses the same number.</summary>
    public float HipFieldOfViewDegrees { get; init; } = 60f;

    /// <summary>Width over height of the picture the crosshair moves on.</summary>
    public float Aspect { get; init; } = 426f / 240f;

    /// <summary>How far towards the edge of the screen the crosshair goes before the view turns instead, 0 to 1.</summary>
    public float FreeArea { get; init; } = 0.62f;

    /// <summary>Seconds to zoom in or out.</summary>
    public float ZoomSeconds { get; init; } = 0.14f;

    /// <summary>Movement speed while aiming, as a share of normal.</summary>
    public float MoveScale { get; init; } = 0.4f;
}

/// <summary>
/// Precision aim (BRIEF §5): while Aim is held, movement slows, the view zooms, and look moves a crosshair
/// freely over the middle of the screen; pushing it against the edge of that area turns the view. Shots go
/// where the crosshair points.
/// </summary>
public sealed class PlayerAim
{
    private readonly AimTuning _tuning;
    private CommandButtons _previousButtons;

    /// <summary>Creates the aim state.</summary>
    public PlayerAim(AimTuning? tuning = null) => _tuning = tuning ?? AimTuning.Default;

    /// <summary>Feel numbers in use.</summary>
    public AimTuning Tuning => _tuning;

    /// <summary>True while Aim is held with a gun up.</summary>
    public bool Aiming { get; private set; }

    /// <summary>
    /// Where the crosshair is, as the tangent of its angle off the view's centre: X to the right, Y up.
    /// Zero from the hip.
    /// </summary>
    public Vector2 Offset { get; private set; }

    /// <summary>How far zoomed in the view is, 0 (hip) to 1 (fully aimed), eased.</summary>
    public float Zoom { get; private set; }

    /// <summary>True when the gun's second, closer zoom is chosen.</summary>
    public bool SecondZoom { get; private set; }

    /// <summary>The field of view to draw with now, in degrees.</summary>
    public float FieldOfViewDegrees { get; private set; } = AimTuning.Default.HipFieldOfViewDegrees;

    /// <summary>
    /// Advances one step. Returns the command for the body and the gun to act on: while aiming, look has
    /// been turned into crosshair movement (only the part that pushes past the free area is left to turn
    /// the view), and the weapon-change buttons have been used up changing zoom.
    /// </summary>
    /// <param name="command">What the player asks for.</param>
    /// <param name="gun">The gun in hand and ready to aim, or null.</param>
    /// <param name="stepSeconds">Length of the step.</param>
    public PlayerCommand Step(in PlayerCommand command, WeaponDefinition? gun, float stepSeconds)
    {
        CommandButtons pressed = command.Buttons & ~_previousButtons;
        _previousButtons = command.Buttons;

        bool wasAiming = Aiming;
        Aiming = gun is not null && command.IsHeld(CommandButtons.Aim);
        if (Aiming && !wasAiming)
        {
            SecondZoom = false;
        }

        float aimFov = gun is null ? _tuning.HipFieldOfViewDegrees
            : SecondZoom && gun.SecondAimFieldOfViewDegrees > 0f ? gun.SecondAimFieldOfViewDegrees
            : gun.AimFieldOfViewDegrees;
        float towards = Aiming ? 1f : 0f;
        float change = stepSeconds / MathF.Max(_tuning.ZoomSeconds, 0.001f);
        Zoom = Math.Clamp(Zoom + Math.Clamp(towards - Zoom, -change, change), 0f, 1f);
        FieldOfViewDegrees = _tuning.HipFieldOfViewDegrees + (aimFov - _tuning.HipFieldOfViewDegrees) * Zoom;

        if (!Aiming)
        {
            Offset = Vector2.Zero;
            return command;
        }

        // The wheel changes zoom while aiming, on a gun that has two.
        CommandButtons wheel = CommandButtons.NextWeapon | CommandButtons.PreviousWeapon;
        if ((pressed & wheel) != 0 && gun!.SecondAimFieldOfViewDegrees > 0f)
        {
            SecondZoom = !SecondZoom;
        }

        (Vector2 offset, float yaw, float pitch) = ApplyLook(
            Offset, command.LookYaw, command.LookPitch, FieldOfViewDegrees, _tuning, HasFreeCrosshair(gun!));
        Offset = offset;
        return command with { LookYaw = yaw, LookPitch = pitch, Buttons = command.Buttons & ~wheel };
    }

    /// <summary>
    /// Whether a gun's crosshair floats free of the view's centre when aimed. A scoped gun's doesn't: the
    /// scope is the view, so look turns the view itself.
    /// </summary>
    public static bool HasFreeCrosshair(WeaponDefinition gun) => gun.SecondAimFieldOfViewDegrees <= 0f;

    /// <summary>
    /// How much slower look is at a field of view than from the hip: the ratio of what the two views take in.
    /// Zoomed in, the same hand movement then moves the picture the same distance on screen, instead of
    /// jumping several pixels for every count of the mouse.
    /// </summary>
    public static float LookScale(float fieldOfViewDegrees, AimTuning tuning) =>
        MathF.Tan(fieldOfViewDegrees * MathF.PI / 360f) / MathF.Tan(tuning.HipFieldOfViewDegrees * MathF.PI / 360f);

    /// <summary>
    /// Turns a look input into crosshair movement and view turn while aiming. Look is first slowed to suit the
    /// zoom. Then, with a free crosshair, it moves the crosshair and only what pushes past its area turns
    /// the view; without one (a scope) all of it turns the view. Used by the sim each step and by the view
    /// between steps, so what is seen follows the mouse at once and agrees with the sim.
    /// </summary>
    public static (Vector2 Offset, float Yaw, float Pitch) ApplyLook(
        Vector2 offset, float lookYaw, float lookPitch, float fieldOfViewDegrees, AimTuning tuning, bool freeCrosshair)
    {
        float scale = LookScale(fieldOfViewDegrees, tuning);
        lookYaw *= scale;
        lookPitch *= scale;
        return freeCrosshair
            ? MoveCrosshair(offset, lookYaw, lookPitch, fieldOfViewDegrees, tuning)
            : (Vector2.Zero, lookYaw, lookPitch);
    }

    /// <summary>
    /// Moves a crosshair by a look input and says how much of the input is left over to turn the view.
    /// Callers go through <see cref="ApplyLook"/>, which slows look for the zoom first.
    /// </summary>
    /// <param name="offset">Where the crosshair is, as tangents.</param>
    /// <param name="lookYaw">Radians of turn asked for; positive is left.</param>
    /// <param name="lookPitch">Radians of tilt asked for; positive is up.</param>
    /// <param name="fieldOfViewDegrees">The view's field of view now.</param>
    /// <param name="tuning">Feel numbers.</param>
    public static (Vector2 Offset, float Yaw, float Pitch) MoveCrosshair(
        Vector2 offset, float lookYaw, float lookPitch, float fieldOfViewDegrees, AimTuning tuning)
    {
        float halfHeight = MathF.Tan(fieldOfViewDegrees * MathF.PI / 360f);
        Vector2 limit = new Vector2(halfHeight * tuning.Aspect, halfHeight) * tuning.FreeArea;

        // Small angles: a turn of this many radians moves the crosshair about this far in tangent units.
        Vector2 wanted = offset + new Vector2(-lookYaw, lookPitch);
        Vector2 held = Vector2.Clamp(wanted, -limit, limit);
        Vector2 over = wanted - held;
        return (held, -over.X, over.Y);
    }

    /// <summary>The direction a shot leaves in: straight ahead from the hip, through the crosshair when aiming.</summary>
    /// <param name="yaw">The view's turn.</param>
    /// <param name="pitch">The view's tilt.</param>
    public Vector3 Direction(float yaw, float pitch) => Direction(yaw, pitch, Offset);

    /// <summary>The direction through a crosshair offset.</summary>
    public static Vector3 Direction(float yaw, float pitch, Vector2 offset)
    {
        Vector3 forward = Spectator.Forward(yaw, pitch);
        Vector3 right = Spectator.Right(yaw);
        Vector3 up = Vector3.Cross(right, forward);
        return Vector3.Normalize(forward + right * offset.X + up * offset.Y);
    }
}
