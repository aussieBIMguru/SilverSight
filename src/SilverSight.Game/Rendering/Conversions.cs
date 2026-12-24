using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Rendering;

/// <summary>
/// Turns the sim's <c>System.Numerics</c> values into MonoGame's for drawing. Both use row vectors, so
/// matrices copy across field for field.
/// </summary>
public static class Conversions
{
    /// <summary>A sim vector as a MonoGame vector.</summary>
    public static Vector3 ToXna(this N.Vector3 v) => new(v.X, v.Y, v.Z);

    /// <summary>A sim colour (0..1 per channel) as a MonoGame colour.</summary>
    public static Color ToColour(this N.Vector3 v) => new(new Vector3(v.X, v.Y, v.Z));

    /// <summary>A sim matrix as a MonoGame matrix.</summary>
    public static Matrix ToXna(this N.Matrix4x4 m) => new(
        m.M11, m.M12, m.M13, m.M14,
        m.M21, m.M22, m.M23, m.M24,
        m.M31, m.M32, m.M33, m.M34,
        m.M41, m.M42, m.M43, m.M44);

    /// <summary>A MonoGame vector as a sim vector.</summary>
    public static N.Vector3 ToNumerics(this Vector3 v) => new(v.X, v.Y, v.Z);

    /// <summary>A room's fog as the renderer's fog.</summary>
    public static Fog ToFog(this FogDef fog) => new(fog.Colour.ToColour(), fog.Start, fog.End);
}
