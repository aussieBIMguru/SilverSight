namespace SilverSight.Sim.World;

/// <summary>
/// What a room sounds like (BRIEF §12): how much it rings, and what is heard in it when nothing is happening.
/// Worked out from the room itself, so a level needs no second description of its spaces.
/// </summary>
public static class RoomSound
{
    /// <summary>The floor area, in square metres, at which a hard-walled room rings fully.</summary>
    public const float RingsFullyAtSquareMetres = 220f;

    /// <summary>The least any roofed room with hard walls rings.</summary>
    public const float LeastEcho = 0.12f;

    /// <summary>
    /// How much a room rings, 0 to 1. Under open sky nothing comes back. Indoors it grows with the room's
    /// size; wooden walls soak up half of it. A level may set its own value instead.
    /// </summary>
    public static float EchoOf(Room room)
    {
        RoomDef def = room.Def;
        if (def.Echo >= 0f)
        {
            return MathF.Min(1f, def.Echo);
        }

        if (def.OpenSky)
        {
            return 0f;
        }

        float size = Math.Clamp(Area(def) / RingsFullyAtSquareMetres, 0f, 1f);
        float ring = LeastEcho + (1f - LeastEcho) * MathF.Sqrt(size);
        return Surfaces.FromTexture(def.Look.Wall) == SurfaceKind.Wood ? ring * 0.5f : ring;
    }

    /// <summary>What is underfoot in a room, for the sound of a step.</summary>
    public static SurfaceKind FloorOf(Room room) => Surfaces.FromTexture(room.Def.Look.Floor);

    /// <summary>The area of a room's floor in plan, in square metres.</summary>
    public static float Area(RoomDef def)
    {
        float twice = 0f;
        for (int i = 0; i < def.Outline.Length; i++)
        {
            System.Numerics.Vector2 a = def.Outline[i], b = def.Outline[(i + 1) % def.Outline.Length];
            twice += a.X * b.Y - b.X * a.Y;
        }

        return MathF.Abs(twice) / 2f;
    }
}
