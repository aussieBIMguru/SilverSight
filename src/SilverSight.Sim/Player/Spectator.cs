using System.Numerics;
using SilverSight.Sim.Input;

namespace SilverSight.Sim.Player;

/// <summary>Feel numbers for the free camera. All first guesses until played.</summary>
/// <param name="RunSpeed">Metres per second normally.</param>
/// <param name="WalkSpeed">Metres per second with Walk held.</param>
/// <param name="ClimbSpeed">Metres per second straight up (Jump) or down (Crouch).</param>
/// <param name="MaxPitch">How far up or down the view can tilt, in radians.</param>
public sealed record SpectatorTuning(float RunSpeed, float WalkSpeed, float ClimbSpeed, float MaxPitch)
{
    /// <summary>The defaults: brisk enough to cross a room in a couple of seconds.</summary>
    public static SpectatorTuning Default { get; } = new(RunSpeed: 6f, WalkSpeed: 2f, ClimbSpeed: 4f, MaxPitch: 1.5f);
}

/// <summary>
/// A free-flying camera with no collision, for looking round a room before the player body exists.
/// Axes: +Y up; at yaw 0 the view faces −Z and +X is to the right.
/// </summary>
public sealed class Spectator
{
    private readonly SpectatorTuning _tuning;

    /// <summary>Creates a spectator at a position and facing.</summary>
    public Spectator(Vector3 position, float yaw, float pitch, SpectatorTuning? tuning = null)
    {
        _tuning = tuning ?? SpectatorTuning.Default;
        Position = position;
        PreviousPosition = position;
        Yaw = yaw;
        Pitch = Math.Clamp(pitch, -_tuning.MaxPitch, _tuning.MaxPitch);
    }

    /// <summary>Where the eye is now.</summary>
    public Vector3 Position { get; private set; }

    /// <summary>Where the eye was one step ago, for smooth drawing between steps.</summary>
    public Vector3 PreviousPosition { get; private set; }

    /// <summary>Turn in radians; positive is to the left.</summary>
    public float Yaw { get; private set; }

    /// <summary>Tilt in radians; positive is up.</summary>
    public float Pitch { get; private set; }

    /// <summary>The tilt limit from the tuning.</summary>
    public float MaxPitch => _tuning.MaxPitch;

    /// <summary>Advances one fixed step.</summary>
    public void Step(in PlayerCommand command, float stepSeconds)
    {
        PreviousPosition = Position;
        Yaw = WrapAngle(Yaw + command.LookYaw);
        Pitch = Math.Clamp(Pitch + command.LookPitch, -_tuning.MaxPitch, _tuning.MaxPitch);

        float speed = command.IsHeld(CommandButtons.Walk) ? _tuning.WalkSpeed : _tuning.RunSpeed;
        Vector3 travel = (Forward(Yaw, Pitch) * command.Move.Y + Right(Yaw) * command.Move.X) * speed;

        if (command.IsHeld(CommandButtons.Jump))
        {
            travel.Y += _tuning.ClimbSpeed;
        }

        if (command.IsHeld(CommandButtons.Crouch))
        {
            travel.Y -= _tuning.ClimbSpeed;
        }

        Position += travel * stepSeconds;
    }

    /// <summary>The direction the view faces.</summary>
    public static Vector3 Forward(float yaw, float pitch)
    {
        float cosPitch = MathF.Cos(pitch);
        return new Vector3(-MathF.Sin(yaw) * cosPitch, MathF.Sin(pitch), -MathF.Cos(yaw) * cosPitch);
    }

    /// <summary>The level direction to the view's right.</summary>
    public static Vector3 Right(float yaw) => new(MathF.Cos(yaw), 0f, -MathF.Sin(yaw));

    /// <summary>Keeps an angle in −π..π so it never loses precision over a long session.</summary>
    private static float WrapAngle(float radians) => MathF.IEEERemainder(radians, MathF.Tau);
}
