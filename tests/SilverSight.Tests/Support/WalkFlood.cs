using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Support;

/// <summary>
/// Asks of a built level what the level check's point-walk cannot: whether a body, with its width, can
/// get from every way into a room to every other way out of it, round whatever stands in the room.
/// Everything that stops a body counts, whatever it was added as: a box put in as "scenery" is as solid
/// as any other (TRAIN's tender was plugged by one, 24 Dec 2026).
/// </summary>
internal static class WalkFlood
{
    /// <summary>The body asked about: a guard's or the player's width, and what it steps over.</summary>
    public const float Radius = 0.3f, StepUp = 0.4f, Height = 1.7f;

    private const float Cell = 0.1f;

    /// <summary>
    /// Every pair of openings in one room that a body cannot get between, as words. Empty means the
    /// level has no plugged way.
    /// </summary>
    public static List<string> Plugs(Level level)
    {
        List<string> plugs = [];
        foreach (Room room in level.Rooms)
        {
            List<int> ways = [.. room.Portals.Where(index => Walkable(level, room, level.Portals[index]))];
            if (ways.Count < 2)
            {
                continue;
            }

            int width = (int)MathF.Ceiling((room.BoundsMax.X - room.BoundsMin.X) / Cell) + 1, depth = (int)MathF.Ceiling((room.BoundsMax.Y - room.BoundsMin.Y) / Cell) + 1;
            if ((long)width * depth > 6_000_000)
            {
                continue;
            }

            bool[] free = new bool[width * depth];
            for (int z = 0; z < depth; z++)
            {
                for (int x = 0; x < width; x++)
                {
                    Vector2 at = room.BoundsMin + new Vector2(x, z) * Cell;
                    free[z * width + x] = Stands(level, room, at);
                }
            }

            int[] group = new int[free.Length];
            int groups = 0;
            Queue<int> queue = new();
            int[] groupOf = new int[ways.Count];
            for (int w = 0; w < ways.Count; w++)
            {
                int start = NearestFree(level, room, level.Portals[ways[w]], free, width, depth);
                if (start < 0)
                {
                    groupOf[w] = -1 - w;
                    continue;
                }

                if (group[start] == 0)
                {
                    group[start] = ++groups;
                    queue.Enqueue(start);
                    while (queue.Count > 0)
                    {
                        int cell = queue.Dequeue(), cx = cell % width, cz = cell / width;
                        foreach ((int dx, int dz) in ((int, int)[])[(1, 0), (-1, 0), (0, 1), (0, -1)])
                        {
                            int nx = cx + dx, nz = cz + dz, next = nz * width + nx;
                            if (nx >= 0 && nz >= 0 && nx < width && nz < depth && free[next] && group[next] == 0)
                            {
                                group[next] = groups;
                                queue.Enqueue(next);
                            }
                        }
                    }
                }

                groupOf[w] = group[start];
            }

            for (int w = 1; w < ways.Count; w++)
            {
                if (groupOf[w] != groupOf[0])
                {
                    Portal a = level.Portals[ways[0]], b = level.Portals[ways[w]];
                    plugs.Add($"In '{room.Def.Id}' a body cannot get from the opening at ({Mid(a).X:0.0}, {Mid(a).Y:0.0}) to the one at ({Mid(b).X:0.0}, {Mid(b).Y:0.0}).");
                }
            }
        }

        return plugs;
    }

    private static Vector2 Mid(Portal portal) => (portal.A + portal.B) / 2f;

    /// <summary>An opening a body goes through on foot: not a fence or window, wide enough, and with no sill to climb.</summary>
    private static bool Walkable(Level level, Room room, Portal portal)
    {
        Room other = level.Rooms[portal.Other(room.Index)];
        Vector2 mid = Mid(portal);
        float here = room.FloorAt(mid), there = other.FloorAt(mid);
        return !portal.Def.Fence && Vector2.Distance(portal.A, portal.B) >= Radius * 2f
            && portal.Def.SillY <= MathF.Min(here, there) + StepUp && MathF.Abs(here - there) <= StepUp
            && portal.Def.HeadY >= MathF.Max(here, there) + 1.2f;
    }

    /// <summary>Whether a body's middle can be at a point of a room: inside it, clear of its walls and of everything solid in it.</summary>
    private static bool Stands(Level level, Room room, Vector2 at)
    {
        if (!room.ContainsPlan(at))
        {
            return false;
        }

        // Clear of the walls: near an edge only where a walkable opening is.
        for (int e = 0; e < room.Edges.Length; e++)
        {
            RoomEdge edge = room.Edges[e];
            float off = Vector2.Dot(at - edge.A, edge.InwardNormal), along = Vector2.Dot(at - edge.A, edge.Direction);
            if (off >= Radius || along < -Radius || along > edge.Length + Radius)
            {
                continue;
            }

            bool open = false;
            foreach (int index in room.Portals)
            {
                Portal portal = level.Portals[index];
                int onEdge = portal.RoomA == room.Index ? portal.EdgeA : portal.EdgeB;
                if (onEdge != e || !Walkable(level, room, portal))
                {
                    continue;
                }

                float a = Vector2.Dot(portal.A - edge.A, edge.Direction), b = Vector2.Dot(portal.B - edge.A, edge.Direction);
                open |= along >= MathF.Min(a, b) + Radius * 0.6f && along <= MathF.Max(a, b) - Radius * 0.6f;
            }

            if (!open)
            {
                return false;
            }
        }

        float floor = room.FloorAt(at);
        foreach (int index in room.Props)
        {
            PropDef prop = level.Props[index].Def;
            if (prop.Ghost)
            {
                continue;
            }

            // A barrier is a plug on purpose, until it is blown up (LevelBuilder.Barrier): glass and it are let off.
                if (prop.Glass || prop.Passing || prop.Breaks >= LevelBuilder.BarrierShots || prop.Max.Y <= floor + StepUp || prop.Min.Y >= floor + Height)
            {
                continue;
            }

            Vector2 here = PropShape.ToLocal(prop, at);
            Vector2 closest = Vector2.Clamp(here, new Vector2(prop.Min.X, prop.Min.Z), new Vector2(prop.Max.X, prop.Max.Z));
            if (Vector2.DistanceSquared(closest, here) < (Radius - 0.02f) * (Radius - 0.02f))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>The free cell just inside a room from the middle of one of its openings, or −1 if there is none within reach.</summary>
    private static int NearestFree(Level level, Room room, Portal portal, bool[] free, int width, int depth)
    {
        RoomEdge edge = room.Edges[portal.RoomA == room.Index ? portal.EdgeA : portal.EdgeB];
        Vector2 inside = Mid(portal) + edge.InwardNormal * (Radius + 0.05f);
        int best = -1;
        float nearest = 0.45f * 0.45f;
        int x0 = (int)((inside.X - room.BoundsMin.X) / Cell), z0 = (int)((inside.Y - room.BoundsMin.Y) / Cell);
        for (int z = Math.Max(0, z0 - 6); z <= Math.Min(depth - 1, z0 + 6); z++)
        {
            for (int x = Math.Max(0, x0 - 6); x <= Math.Min(width - 1, x0 + 6); x++)
            {
                float away = Vector2.DistanceSquared(room.BoundsMin + new Vector2(x, z) * Cell, inside);
                if (free[z * width + x] && away < nearest)
                {
                    nearest = away;
                    best = z * width + x;
                }
            }
        }

        return best;
    }
}
