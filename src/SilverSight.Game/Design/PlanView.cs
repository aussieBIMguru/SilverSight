using SilverSight.Sim.Design;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Design;

/// <summary>
/// Where the plan view is looking: which point of the level is in the middle of the panel, and how many
/// pixels a metre is. X runs right and Z runs down the screen, north at the top. Pure: no window.
/// </summary>
public sealed class PlanCamera
{
    /// <summary>The fewest and most pixels a metre may be.</summary>
    public const float LeastZoom = 2f;

    /// <inheritdoc cref="LeastZoom"/>
    public const float MostZoom = 400f;

    /// <summary>The plan point in the middle of the view.</summary>
    public N.Vector2 Centre { get; set; }

    /// <summary>Pixels to the metre.</summary>
    public float Zoom { get; private set; } = 24f;

    /// <summary>Where a plan point is in the panel, given the panel's top-left corner and size in pixels.</summary>
    public N.Vector2 ToScreen(N.Vector2 world, N.Vector2 origin, N.Vector2 size) => origin + size / 2f + (world - Centre) * Zoom;

    /// <summary>The plan point under a pixel of the panel.</summary>
    public N.Vector2 ToWorld(N.Vector2 screen, N.Vector2 origin, N.Vector2 size) => Centre + (screen - origin - size / 2f) / Zoom;

    /// <summary>Slides the view by a drag of the pointer, in pixels.</summary>
    public void Pan(N.Vector2 pixels) => Centre -= pixels / Zoom;

    /// <summary>
    /// Zooms by a factor, keeping the plan point under the pointer under the pointer: what a wheel should do.
    /// </summary>
    public void ZoomAt(N.Vector2 screen, N.Vector2 origin, N.Vector2 size, float factor)
    {
        N.Vector2 under = ToWorld(screen, origin, size);
        Zoom = Math.Clamp(Zoom * factor, LeastZoom, MostZoom);
        Centre = under - (screen - origin - size / 2f) / Zoom;
    }

    /// <summary>Shows the whole of a level, with a margin, in a panel of a size.</summary>
    public void Fit(LevelDef level, N.Vector2 size)
    {
        if (level.Rooms.Count == 0 || size.X < 8f || size.Y < 8f)
        {
            Centre = N.Vector2.Zero;
            Zoom = 24f;
            return;
        }

        N.Vector2 min = new(float.MaxValue), max = new(float.MinValue);
        foreach (RoomDef room in level.Rooms)
        {
            foreach (N.Vector2 corner in room.Outline)
            {
                min = N.Vector2.Min(min, corner);
                max = N.Vector2.Max(max, corner);
            }
        }

        N.Vector2 extent = N.Vector2.Max(max - min, new N.Vector2(1f));
        Centre = (min + max) / 2f;
        Zoom = Math.Clamp(MathF.Min(size.X / extent.X, size.Y / extent.Y) * 0.9f, LeastZoom, MostZoom);
    }
}

/// <summary>
/// The storey the plan is showing: rooms whose floors lie between two heights. A building is drawn floor by
/// floor (BRIEF §13); showing every floor at once is one storey that spans them all.
/// </summary>
/// <param name="Low">Lowest floor height shown.</param>
/// <param name="High">Floors at or above this are not shown.</param>
public readonly record struct Storey(float Low, float High)
{
    /// <summary>Every floor at once.</summary>
    public static Storey All => new(float.NegativeInfinity, float.PositiveInfinity);

    /// <summary>True if a room has a floor on this storey.</summary>
    public bool Shows(RoomDef room)
    {
        // A sloping floor is on every storey it passes through: lowest and highest corner.
        float lowest = float.MaxValue, highest = float.MinValue;
        foreach (N.Vector2 corner in room.Outline)
        {
            float floor = room.FloorY + N.Vector2.Dot(room.FloorGradient, corner - room.FloorAnchor);
            lowest = MathF.Min(lowest, floor);
            highest = MathF.Max(highest, floor);
        }

        return lowest < High && highest >= Low;
    }

    /// <summary>True if a thing is on this storey: its room is.</summary>
    public bool Shows(LevelDef level, ThingRef thing)
    {
        if (thing.Kind == ThingKind.Room)
        {
            int index = LevelEdit.RoomIndex(level, thing.Id);
            return index >= 0 && Shows(level.Rooms[index]);
        }

        if (thing.Kind == ThingKind.Portal)
        {
            return level.Portals.FirstOrDefault(portal => portal.Id == thing.Id) is PortalDef portal && portal.SillY < High && portal.SillY >= Low - 0.01f;
        }

        string? room = LevelEdit.RoomOf(level, thing);
        int owner = room is null ? -1 : LevelEdit.RoomIndex(level, room);
        return owner < 0 || Shows(level.Rooms[owner]);
    }
}

/// <summary>What the pointer is over in the plan.</summary>
public enum PlanHitKind
{
    /// <summary>Nothing.</summary>
    None,
    /// <summary>A thing in a room: a prop, a pad, a guard, a device.</summary>
    Thing,
    /// <summary>A corner of a room.</summary>
    Corner,
    /// <summary>A wall of a room.</summary>
    Wall,
    /// <summary>The floor of a room.</summary>
    Room,
    /// <summary>A portal between two rooms.</summary>
    Portal,
}

/// <summary>What the pointer is over.</summary>
/// <param name="Kind">What sort of thing.</param>
/// <param name="Thing">The thing: for a corner or a wall, the room it belongs to.</param>
/// <param name="Index">For a corner or a wall, which one of the room's.</param>
public readonly record struct PlanHit(PlanHitKind Kind, ThingRef Thing = default, int Index = -1)
{
    /// <summary>Nothing under the pointer.</summary>
    public static PlanHit Nothing => default;
}

/// <summary>
/// Working out what the pointer is over in the plan (R11): the nearest thing within reach, then a corner,
/// then a wall, then the floor of a room. Small things win over big ones, or a pad in a room could never be
/// picked. Pure.
/// </summary>
public static class PlanPick
{
    /// <summary>The kinds of thing that sit in rooms and are picked as a point.</summary>
    private static readonly ThingKind[] PointKinds =
    [
        ThingKind.Pad, ThingKind.Figure, ThingKind.Device, ThingKind.Item, ThingKind.Button, ThingKind.Lamp, ThingKind.MovingLight,
        ThingKind.Laser, ThingKind.Ladder, ThingKind.Prop,
    ];

    /// <summary>What is under a plan point.</summary>
    /// <param name="level">The level.</param>
    /// <param name="point">The plan point under the pointer.</param>
    /// <param name="reach">How near counts, in metres: a few pixels at the plan's zoom.</param>
    /// <param name="storey">The storey showing; nothing on another is picked.</param>
    public static PlanHit At(LevelDef level, N.Vector2 point, float reach, Storey storey)
    {
        // Things first, the nearest. A prop is picked anywhere on it; the rest by their middle.
        PlanHit best = PlanHit.Nothing;
        float nearest = reach;
        foreach (ThingKind kind in PointKinds)
        {
            foreach (string id in LevelEdit.Ids(level, kind))
            {
                ThingRef thing = new(kind, id);
                if (!storey.Shows(level, thing))
                {
                    continue;
                }

                float distance = DistanceTo(level, thing, point);
                if (distance < nearest)
                {
                    nearest = distance;
                    best = new PlanHit(PlanHitKind.Thing, thing);
                }
            }
        }

        if (best.Kind != PlanHitKind.None)
        {
            return best;
        }

        nearest = reach;
        foreach (RoomDef room in level.Rooms)
        {
            if (!storey.Shows(room))
            {
                continue;
            }

            for (int i = 0; i < room.Outline.Length; i++)
            {
                float distance = N.Vector2.Distance(room.Outline[i], point);
                if (distance < nearest)
                {
                    nearest = distance;
                    best = new PlanHit(PlanHitKind.Corner, new ThingRef(ThingKind.Room, room.Id), i);
                }
            }
        }

        if (best.Kind != PlanHitKind.None)
        {
            return best;
        }

        nearest = reach;
        foreach (RoomDef room in level.Rooms)
        {
            if (!storey.Shows(room))
            {
                continue;
            }

            for (int i = 0; i < room.Outline.Length; i++)
            {
                float distance = Polygons.DistanceToSegment(point, room.Outline[i], room.Outline[(i + 1) % room.Outline.Length]);
                if (distance < nearest)
                {
                    nearest = distance;
                    best = new PlanHit(PlanHitKind.Wall, new ThingRef(ThingKind.Room, room.Id), i);
                }
            }
        }

        if (best.Kind != PlanHitKind.None)
        {
            return best;
        }

        // The floor of a room: where storeys overlap in the view, the smallest room is the one meant.
        float smallest = float.MaxValue;
        foreach (RoomDef room in level.Rooms)
        {
            float area = MathF.Abs(Polygons.SignedArea(room.Outline));
            if (storey.Shows(room) && area < smallest && Polygons.Contains(room.Outline, point))
            {
                smallest = area;
                best = new PlanHit(PlanHitKind.Room, new ThingRef(ThingKind.Room, room.Id));
            }
        }

        return best;
    }

    /// <summary>The portal nearest a plan point within reach, on the storey showing; nothing if none.</summary>
    public static PlanHit PortalAt(LevelDef level, N.Vector2 point, float reach, Storey storey)
    {
        PlanHit best = PlanHit.Nothing;
        float nearest = reach;
        foreach (PortalDef portal in level.Portals)
        {
            ThingRef thing = new(ThingKind.Portal, portal.Id);
            float distance = Polygons.DistanceToSegment(point, portal.A, portal.B);
            if (distance < nearest && storey.Shows(level, thing))
            {
                nearest = distance;
                best = new PlanHit(PlanHitKind.Portal, thing);
            }
        }

        return best;
    }

    /// <summary>
    /// The room whose floor a new thing put down at a plan point would stand on: of the rooms showing that
    /// hold the point, the one with the highest floor. Null if there is no room there.
    /// </summary>
    public static (string Room, float FloorY, float CeilingY)? FloorAt(LevelDef level, N.Vector2 point, Storey storey)
    {
        (string, float, float)? best = null;
        float highest = float.NegativeInfinity;
        foreach (RoomDef def in level.Rooms)
        {
            if (!storey.Shows(def) || !Polygons.Contains(def.Outline, point))
            {
                continue;
            }

            float floor = def.FloorY + N.Vector2.Dot(def.FloorGradient, point - def.FloorAnchor);
            if (floor > highest)
            {
                highest = floor;
                best = (def.Id, floor, def.CeilingY);
            }
        }

        return best;
    }

    private static float DistanceTo(LevelDef level, ThingRef thing, N.Vector2 point)
    {
        if (thing.Kind == ThingKind.Prop && level.Props.FirstOrDefault(prop => prop.Id == thing.Id) is PropDef prop)
        {
            N.Vector2 min = new(prop.Min.X, prop.Min.Z), max = new(prop.Max.X, prop.Max.Z);
            return N.Vector2.Distance(point, N.Vector2.Clamp(point, min, max));
        }

        if (thing.Kind == ThingKind.Laser && level.Lasers.FirstOrDefault(laser => laser.Id == thing.Id) is LaserDef laser)
        {
            return Polygons.DistanceToSegment(point, new N.Vector2(laser.From.X, laser.From.Z), new N.Vector2(laser.To.X, laser.To.Z));
        }

        return LevelEdit.PositionOf(level, thing) is N.Vector3 at ? N.Vector2.Distance(point, new N.Vector2(at.X, at.Z)) : float.MaxValue;
    }
}
