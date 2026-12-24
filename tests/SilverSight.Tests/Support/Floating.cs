using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Support;

/// <summary>
/// Asks of a built level whether anything in it hangs in the air (Gavin, 24 Dec 2026: "some floating
/// objects in rooms, like on the roof or in the three-door compound"). A box, a lamp's fitting or a
/// thing to pick up is held up if it reaches a floor, is fixed to a wall or a ceiling, or touches
/// something that is itself held up. Whatever is left is listed.
/// </summary>
internal static class Floating
{
    /// <summary>How far short of a floor, or of a thing below, still counts as standing on it, in metres.</summary>
    public const float Rest = 0.06f;

    /// <summary>How near a wall or another thing counts as fixed to it, in metres.</summary>
    public const float Touch = 0.1f;

    /// <summary>How near a wall, a ceiling or a post a lamp's fitting must be, in metres: a bracket's length.</summary>
    public const float Bracket = 0.3f;

    private readonly record struct Box(string Name, Vector3 Min, Vector3 Max, PropDef? Prop);

    /// <summary>Everything in the level that nothing holds up, as words. Empty means nothing floats.</summary>
    public static List<string> Things(Level level)
    {
        List<Box> boxes = [];
        foreach (Prop prop in level.Props)
        {
            PropDef def = prop.Def;
            if (def.Passing)
            {
                continue;
            }

            (Vector2 low, Vector2 high) = PropShape.Bounds(def);
            boxes.Add(new Box($"'{def.Id}'", new Vector3(low.X, def.Min.Y, low.Y), new Vector3(high.X, def.Max.Y, high.Y), def));
        }

        int props = boxes.Count;
        foreach (Lamp lamp in level.Lamps)
        {
            // What is drawn for a lamp that is not bare: a small panel just above where the light is.
            LampDef def = lamp.Def;
            if (!def.Bare)
            {
                boxes.Add(new Box($"the lamp '{def.Id}'", def.Position - new Vector3(0.15f, 0f, 0.15f), def.Position + new Vector3(0.15f, 0.12f, 0.15f), null));
            }
        }

        bool[] held = new bool[boxes.Count];
        for (int i = 0; i < boxes.Count; i++)
        {
            float reach = i < props ? Touch : Bracket;
            held[i] = (i < props && OnAFloor(level, boxes[i])) || OnAWall(level, boxes[i], reach) || UnderACeiling(level, boxes[i], i < props ? Rest : Bracket)
                || (i < props && OnTheGroundBeyond(level, boxes[i]));
        }

        // Whatever touches something held up is held up: a lantern on its neck on its post, goods on a stall.
        for (bool changed = true; changed;)
        {
            changed = false;
            for (int i = 0; i < boxes.Count; i++)
            {
                for (int other = 0; other < props && !held[i]; other++)
                {
                    if (other != i && held[other] && Near(boxes[i], boxes[other], i < props ? Touch : Bracket))
                    {
                        held[i] = changed = true;
                    }
                }
            }
        }

        List<string> floating = [];
        for (int i = 0; i < boxes.Count; i++)
        {
            if (!held[i])
            {
                Vector3 middle = (boxes[i].Min + boxes[i].Max) / 2f;
                floating.Add($"{boxes[i].Name} hangs in the air at ({middle.X:0.0}, {middle.Z:0.0}), its foot at {boxes[i].Min.Y:0.00}.");
            }
        }

        // Things to pick up lie on a floor or on top of something.
        foreach (ItemDef item in level.Def.Items)
        {
            if (item.CarriedBy is not null || level.RoomIndex(item.Room) is not (>= 0 and int room))
            {
                continue;
            }

            Vector2 plan = new(item.Position.X, item.Position.Z);
            bool lies = item.Position.Y <= level.Rooms[room].FloorAt(plan) + Rest * 2f;
            for (int other = 0; other < props && !lies; other++)
            {
                Box under = boxes[other];
                lies = plan.X >= under.Min.X - 0.05f && plan.X <= under.Max.X + 0.05f && plan.Y >= under.Min.Z - 0.05f && plan.Y <= under.Max.Z + 0.05f
                    && MathF.Abs(under.Max.Y - item.Position.Y) <= Rest * 2f;
            }

            if (!lies)
            {
                floating.Add($"The item '{item.Id}' lies on nothing at ({plan.X:0.0}, {plan.Y:0.0}), {item.Position.Y:0.00} up.");
            }
        }

        return floating;
    }

    /// <summary>
    /// Whether a box is a far building standing on the ground the level draws beyond its rooms: no room
    /// over or under any part of it, and its foot down at that ground (a skyline seen from a roof).
    /// </summary>
    private static bool OnTheGroundBeyond(Level level, Box box)
    {
        if (box.Min.Y > level.Def.Sky.SeaLevel + 0.5f)
        {
            return false;
        }

        foreach (Room room in level.Rooms)
        {
            if (box.Max.X > room.BoundsMin.X && box.Min.X < room.BoundsMax.X && box.Max.Z > room.BoundsMin.Y && box.Min.Z < room.BoundsMax.Y)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Whether a box reaches the floor of a room it stands over.</summary>
    private static bool OnAFloor(Level level, Box box)
    {
        Span<Vector2> at = stackalloc Vector2[5];
        Samples(box, at);
        foreach (Room room in level.Rooms)
        {
            foreach (Vector2 plan in at)
            {
                if (room.ContainsPlan(plan, 0.02f) && box.Min.Y <= room.FloorAt(plan) + Rest && box.Max.Y >= room.FloorAt(plan) - Rest)
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Whether a box is against a stretch of wall: an edge of a room with no opening there, at a height the wall is drawn to.</summary>
    private static bool OnAWall(Level level, Box box, float reach)
    {
        Span<Vector2> at = stackalloc Vector2[5];
        Samples(box, at);
        foreach (Room room in level.Rooms)
        {
            if (box.Min.X > room.BoundsMax.X + reach || box.Max.X < room.BoundsMin.X - reach || box.Min.Z > room.BoundsMax.Y + reach || box.Max.Z < room.BoundsMin.Y - reach)
            {
                continue;
            }

            float top = room.Def.CeilingY;
            if (box.Min.Y > top + Rest || box.Max.Y < room.FloorMin - Rest)
            {
                continue;
            }

            foreach (RoomEdge edge in room.Edges)
            {
                foreach (Vector2 plan in at)
                {
                    float along = Math.Clamp(Vector2.Dot(plan - edge.A, edge.Direction), 0f, edge.Length);
                    Vector2 nearest = edge.A + edge.Direction * along;
                    if (Vector2.Distance(nearest, Vector2.Clamp(nearest, new Vector2(box.Min.X, box.Min.Z), new Vector2(box.Max.X, box.Max.Z))) > reach)
                    {
                        continue;
                    }

                    bool open = false;
                    foreach (EdgeOpening opening in edge.Openings)
                    {
                        Portal portal = level.Portals[opening.Portal];
                        open |= along > opening.T0 && along < opening.T1 && box.Min.Y >= portal.Def.SillY - Rest && box.Max.Y <= portal.Def.HeadY + Rest;
                    }

                    if (!open)
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    /// <summary>Whether a box reaches up to the ceiling of a roofed room it is in.</summary>
    private static bool UnderACeiling(Level level, Box box, float reach)
    {
        Vector2 plan = new((box.Min.X + box.Max.X) / 2f, (box.Min.Z + box.Max.Z) / 2f);
        foreach (Room room in level.Rooms)
        {
            if (!room.Def.OpenSky && room.ContainsPlan(plan) && box.Max.Y >= room.Def.CeilingY - reach && box.Min.Y <= room.Def.CeilingY)
            {
                return true;
            }
        }

        return false;
    }

    private static bool Near(Box a, Box b, float reach) =>
        a.Min.X <= b.Max.X + reach && a.Max.X >= b.Min.X - reach && a.Min.Y <= b.Max.Y + reach && a.Max.Y >= b.Min.Y - reach
        && a.Min.Z <= b.Max.Z + reach && a.Max.Z >= b.Min.Z - reach;

    /// <summary>The middle of a box in plan and its four corners, as the thing really stands.</summary>
    private static void Samples(Box box, Span<Vector2> at)
    {
        at[0] = new Vector2((box.Min.X + box.Max.X) / 2f, (box.Min.Z + box.Max.Z) / 2f);
        if (box.Prop is PropDef prop)
        {
            PropShape.Corners(prop, at[1..]);
            return;
        }

        at[1] = new Vector2(box.Min.X, box.Min.Z);
        at[2] = new Vector2(box.Max.X, box.Min.Z);
        at[3] = new Vector2(box.Max.X, box.Max.Z);
        at[4] = new Vector2(box.Min.X, box.Max.Z);
    }
}
