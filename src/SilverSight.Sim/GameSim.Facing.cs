using System.Numerics;

namespace SilverSight.Sim;

// Turning the player to look at something (R36). One rule for every moment that does it: a mission's
// staged end, with the hands off the controls (GameSim.Finale.cs), and someone speaking on a ride, with
// the player still free to look a little either way (GameSim.Ride.cs). Both are PlayerBody.TurnTowards.
public sealed partial class GameSim
{
    /// <summary>
    /// Turns the player's view towards a point, by no more than a rate allows this step. With a free
    /// angle the view is left alone while it is within that of the point, and brought back to the edge
    /// of it when it strays: the player may look about, but not away.
    /// </summary>
    /// <param name="point">What to look at.</param>
    /// <param name="degreesPerSecond">The fastest the view is turned.</param>
    /// <param name="stepSeconds">The length of the step.</param>
    /// <param name="freeDegrees">How far to either side of the point the view may stay; 0 to look straight at it.</param>
    /// <param name="freePitchDegrees">How far above or below.</param>
    private void TurnPlayerTo(Vector3 point, float degreesPerSecond, float stepSeconds, float freeDegrees = 0f, float freePitchDegrees = 0f)
    {
        Vector3 to = point - Player.Eye;
        float flat = MathF.Sqrt(to.X * to.X + to.Z * to.Z);
        if (flat <= 0.05f)
        {
            return;
        }

        const float radians = MathF.PI / 180f;
        float yaw = MathF.Atan2(-to.X, -to.Z), pitch = MathF.Atan2(to.Y, flat);
        float offYaw = MathF.IEEERemainder(Player.Yaw - yaw, MathF.Tau), offPitch = Player.Pitch - pitch;
        float free = MathF.Max(0f, freeDegrees) * radians, freePitch = MathF.Max(0f, freePitchDegrees) * radians;
        Player.TurnTowards(yaw + Math.Clamp(offYaw, -free, free), pitch + Math.Clamp(offPitch, -freePitch, freePitch), degreesPerSecond * radians * stepSeconds);
    }
}
