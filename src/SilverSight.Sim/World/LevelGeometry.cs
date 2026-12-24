using System.Numerics;

namespace SilverSight.Sim.World;

// Geometry helpers used while a level is built from its data.
public sealed partial class Level
{
    /// <summary>Walks out from a room through doorless portals and notes each lamp near enough to light it.</summary>
    private void FindLightSources(Room room)
    {
        List<(int Room, int Hops)> reached = [(room.Index, 0)];
        for (int i = 0; i < reached.Count; i++)
        {
            (int current, int hops) = reached[i];
            foreach (int lampIndex in _rooms[current].Lamps)
            {
                LampDef lamp = _lamps[lampIndex].Def;
                Vector2 plan = new(lamp.Position.X, lamp.Position.Z);
                Vector2 nearest = Vector2.Clamp(plan, room.BoundsMin, room.BoundsMax);
                if (Vector2.Distance(plan, nearest) < lamp.Radius)
                {
                    room.LightSources.Add(lampIndex);
                }
            }

            if (hops == MaxLightHops)
            {
                continue;
            }

            foreach (int portalIndex in _rooms[current].Portals)
            {
                Portal portal = _portals[portalIndex];
                int next = portal.Other(current);
                if (portal.Door < 0 && !reached.Exists(r => r.Room == next))
                {
                    reached.Add((next, hops + 1));
                }
            }
        }
    }

    /// <summary>
    /// The rooms a light at a point can fall in: its own, then outwards through doorless portals for as long
    /// as the next room's bounds are within range.
    /// </summary>
    public List<int> RoomsInReach(int room, Vector3 position, float range)
    {
        List<int> reached = [room];
        Vector2 plan = new(position.X, position.Z);
        for (int i = 0; i < reached.Count; i++)
        {
            foreach (int portalIndex in _rooms[reached[i]].Portals)
            {
                Portal portal = _portals[portalIndex];
                int next = portal.Other(reached[i]);
                if (portal.Door >= 0 || reached.Contains(next))
                {
                    continue;
                }

                Room candidate = _rooms[next];
                if (Vector2.Distance(plan, Vector2.Clamp(plan, candidate.BoundsMin, candidate.BoundsMax)) < range)
                {
                    reached.Add(next);
                }
            }
        }

        return reached;
    }

    /// <summary>The edge of a room that a plan segment lies along, with the span it covers, or −1.</summary>
    private static int FindEdge(Room room, Vector2 a, Vector2 b, out float t0, out float t1)
    {
        for (int i = 0; i < room.Edges.Length; i++)
        {
            RoomEdge edge = room.Edges[i];
            float offA = MathF.Abs(Vector2.Dot(a - edge.A, edge.InwardNormal));
            float offB = MathF.Abs(Vector2.Dot(b - edge.A, edge.InwardNormal));
            float alongA = Vector2.Dot(a - edge.A, edge.Direction);
            float alongB = Vector2.Dot(b - edge.A, edge.Direction);
            float low = MathF.Min(alongA, alongB), high = MathF.Max(alongA, alongB);
            if (offA <= OnEdgeTolerance && offB <= OnEdgeTolerance &&
                low >= -OnEdgeTolerance && high <= edge.Length + OnEdgeTolerance)
            {
                t0 = MathF.Max(0f, low);
                t1 = MathF.Min(edge.Length, high);
                return i;
            }
        }

        t0 = t1 = 0f;
        return -1;
    }

    private static bool IsConvex(Room room)
    {
        // Every corner must lie on the inner side of every edge.
        foreach (Vector2 corner in room.Outline)
        {
            if (!room.ContainsPlan(corner, OnEdgeTolerance))
            {
                return false;
            }
        }

        return true;
    }
}
