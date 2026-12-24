using SilverSight.Sim.Player;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Rendering;

/// <summary>
/// Turns sim state into a camera for drawing: blended between the last two steps, with look that hasn't
/// reached the sim yet added on top, so the picture moves smoothly and the mouse never lags.
/// </summary>
public static class CameraView
{
    /// <summary>The player's eye.</summary>
    /// <param name="level">The level, to find the room the eye is in.</param>
    /// <param name="player">The player's body.</param>
    /// <param name="alpha">How far through the current step we are, 0 to 1.</param>
    /// <param name="pendingYaw">Turn gathered since the last step.</param>
    /// <param name="pendingPitch">Tilt gathered since the last step.</param>
    public static CameraPose FromPlayer(Level level, PlayerBody player, float alpha, float pendingYaw, float pendingPitch)
    {
        N.Vector3 eye = N.Vector3.Lerp(player.PreviousEye, player.Eye, alpha);
        float maxPitch = player.Tuning.MaxPitch;
        return new CameraPose(
            eye, player.Yaw + pendingYaw, Math.Clamp(player.Pitch + pendingPitch, -maxPitch, maxPitch),
            level.FindRoom(eye, player.Room));
    }

    /// <summary>The free camera.</summary>
    /// <param name="level">The level, to find the room the eye is in; −1 outside it, which draws everything.</param>
    /// <param name="spectator">The free camera's sim state.</param>
    /// <param name="alpha">How far through the current step we are, 0 to 1.</param>
    /// <param name="pendingYaw">Turn gathered since the last step.</param>
    /// <param name="pendingPitch">Tilt gathered since the last step.</param>
    /// <param name="roomHint">The room it was in at the last redraw, or −1.</param>
    public static CameraPose FromSpectator(
        Level level, Spectator spectator, float alpha, float pendingYaw, float pendingPitch, int roomHint)
    {
        N.Vector3 eye = N.Vector3.Lerp(spectator.PreviousPosition, spectator.Position, alpha);
        return new CameraPose(
            eye, spectator.Yaw + pendingYaw,
            Math.Clamp(spectator.Pitch + pendingPitch, -spectator.MaxPitch, spectator.MaxPitch),
            level.FindRoom(eye, roomHint, belowFloor: 0f));
    }
}
