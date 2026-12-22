using Microsoft.Xna.Framework;
using SilverSight.Sim.Player;

namespace SilverSight.Game.Rendering;

/// <summary>Turns a spectator's sim state into a view matrix for drawing.</summary>
public static class CameraView
{
    /// <summary>
    /// The view between the last two steps, with look not yet handed to the sim added on top, so the picture
    /// moves smoothly and the mouse never lags.
    /// </summary>
    /// <param name="spectator">The camera's sim state.</param>
    /// <param name="alpha">How far through the current step we are, 0 to 1.</param>
    /// <param name="pendingYaw">Turn gathered since the last step.</param>
    /// <param name="pendingPitch">Tilt gathered since the last step.</param>
    public static Matrix FromSpectator(Spectator spectator, float alpha, float pendingYaw, float pendingPitch)
    {
        System.Numerics.Vector3 position =
            System.Numerics.Vector3.Lerp(spectator.PreviousPosition, spectator.Position, alpha);
        float yaw = spectator.Yaw + pendingYaw;
        float pitch = Math.Clamp(spectator.Pitch + pendingPitch, -spectator.MaxPitch, spectator.MaxPitch);
        System.Numerics.Vector3 forward = Spectator.Forward(yaw, pitch);

        Vector3 eye = new(position.X, position.Y, position.Z);
        return Matrix.CreateLookAt(eye, eye + new Vector3(forward.X, forward.Y, forward.Z), Vector3.Up);
    }
}
