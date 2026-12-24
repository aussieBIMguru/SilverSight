using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Design;

/// <summary>What a point snapped to.</summary>
public enum SnapKind
{
    /// <summary>Nothing: the point is where the pointer was.</summary>
    None,
    /// <summary>The grid.</summary>
    Grid,
    /// <summary>A corner of a room.</summary>
    Corner,
    /// <summary>A wall of a room: the nearest point along it.</summary>
    Wall,
    /// <summary>A wall's thickness out from a wall of a room: where the next room's wall goes.</summary>
    WallGap,
}

/// <summary>How points are snapped while drawing.</summary>
/// <param name="Grid">Grid step in metres; 0 switches the grid off.</param>
/// <param name="Reach">How near a corner or a wall the pointer must be to snap to it, in metres.</param>
/// <param name="ToRooms">Whether to snap to corners and walls at all.</param>
/// <param name="WallThickness">The gap left for a wall, in metres: a point this far outside a wall snaps there.</param>
public readonly record struct SnapSettings(float Grid = 0.1f, float Reach = 0.25f, bool ToRooms = true, float WallThickness = 0.3f)
{
    /// <summary>
    /// The usual settings: a 10 cm grid, corners and walls within 25 cm, walls 30 cm thick. Ask for this by
    /// name: a bare <c>new()</c> of a struct is all zeros, which is every kind of snapping switched off.
    /// </summary>
    public static SnapSettings Standard => new(0.1f, 0.25f, true, 0.3f);
}

/// <summary>A snapped point and what it snapped to.</summary>
/// <param name="Point">The point to use.</param>
/// <param name="Kind">What it snapped to.</param>
public readonly record struct Snapped(Vector2 Point, SnapKind Kind);

/// <summary>
/// Snapping for the plan view (R11): corners first, then a wall's thickness off a wall, then walls, then the
/// grid. The order is what someone drawing a building wants: a new room's corner lands exactly on an old
/// one's, or exactly a wall away from it, before it lands on a round number. Pure.
/// </summary>
public static class Snap
{
    /// <summary>Snaps a plan point.</summary>
    /// <param name="level">The level, for its rooms' corners and walls.</param>
    /// <param name="point">Where the pointer is.</param>
    /// <param name="settings">How to snap.</param>
    /// <param name="skipRoom">A room to leave out: the one being dragged, which must not snap to itself.</param>
    public static Snapped Point(LevelDef level, Vector2 point, in SnapSettings settings, string? skipRoom = null)
    {
        if (settings.ToRooms)
        {
            // The nearest corner within reach wins outright.
            Vector2 corner = default;
            float nearest = settings.Reach;
            foreach (RoomDef room in level.Rooms)
            {
                if (room.Id == skipRoom)
                {
                    continue;
                }

                foreach (Vector2 at in room.Outline)
                {
                    float distance = Vector2.Distance(at, point);
                    if (distance < nearest)
                    {
                        nearest = distance;
                        corner = at;
                    }
                }
            }

            if (nearest < settings.Reach)
            {
                return new Snapped(corner, SnapKind.Corner);
            }

            // Then a wall, or the line a wall's thickness outside it. Along the wall the grid still applies.
            Snapped best = default;
            nearest = settings.Reach;
            foreach (RoomDef def in level.Rooms)
            {
                if (def.Id == skipRoom)
                {
                    continue;
                }

                Room room = new(-1, def);
                foreach (RoomEdge edge in room.Edges)
                {
                    float along = Math.Clamp(Vector2.Dot(point - edge.A, edge.Direction), 0f, edge.Length);
                    float alongSnapped = settings.Grid > 0f ? Math.Clamp(MathF.Round(along / settings.Grid) * settings.Grid, 0f, edge.Length) : along;
                    Vector2 onWall = edge.A + edge.Direction * alongSnapped;
                    float outside = Vector2.Dot(point - edge.A, -edge.InwardNormal);

                    float toGap = MathF.Abs(outside - settings.WallThickness);
                    if (settings.WallThickness > 0f && toGap < nearest && Vector2.Distance(point, edge.A + edge.Direction * along) < settings.WallThickness + settings.Reach)
                    {
                        nearest = toGap;
                        best = new Snapped(onWall - edge.InwardNormal * settings.WallThickness, SnapKind.WallGap);
                    }

                    float toWall = MathF.Abs(outside);
                    if (toWall < nearest && Vector2.Distance(point, edge.A + edge.Direction * along) < settings.Reach)
                    {
                        nearest = toWall;
                        best = new Snapped(onWall, SnapKind.Wall);
                    }
                }
            }

            if (best.Kind != SnapKind.None)
            {
                return best;
            }
        }

        return settings.Grid > 0f ? new Snapped(ToGrid(point, settings.Grid), SnapKind.Grid) : new Snapped(point, SnapKind.None);
    }

    /// <summary>The nearest grid point.</summary>
    public static Vector2 ToGrid(Vector2 point, float step) =>
        step <= 0f ? point : new Vector2(ToGrid(point.X, step), ToGrid(point.Y, step));

    /// <summary>The nearest multiple of a step, tidied so 0.1 steps don't drift into 0.30000001.</summary>
    public static float ToGrid(float value, float step) =>
        step <= 0f ? value : MathF.Round(MathF.Round(value / step) * step, 4);
}
