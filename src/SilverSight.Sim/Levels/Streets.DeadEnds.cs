using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// A shut door or a pair of yard gates wherever a side street, a lane or a passage stops (Gavin: "any dead
// ends should end in a door of some sort so they dont look so odd"). Only looked at: men arrive near them,
// out of sight, and nobody opens one.
public static partial class Streets
{
    /// <summary>
    /// A shut door at a dead end. The wall it is on runs along X at Z = <paramref name="Face"/>, or the other
    /// way about, and the open side is up the axis (1) or down it (-1).
    /// </summary>
    /// <param name="Id">Its name.</param>
    /// <param name="Room">The room it is seen from, or null out of doors.</param>
    /// <param name="AlongX">Whether the wall runs along X.</param>
    /// <param name="At">Where its middle is along the wall.</param>
    /// <param name="Face">Where the wall's face is.</param>
    /// <param name="Outwards">Which way the open side lies.</param>
    /// <param name="Kind">What sort it is.</param>
    public readonly record struct DeadEnd(string Id, string? Room, bool AlongX, float At, float Face, float Outwards, DeadEndKind Kind)
    {
        /// <summary>A place in plan so far out in front of it (or, below 0, behind it).</summary>
        public Vector2 Before(float metres) => AlongX ? new Vector2(At, Face + Outwards * metres) : new Vector2(Face + Outwards * metres, At);
    }

    /// <summary>What sort of door shuts a dead end.</summary>
    public enum DeadEndKind
    {
        /// <summary>Somebody's front or back door.</summary>
        House,
        /// <summary>A steel service door.</summary>
        Service,
        /// <summary>A pair of timber gates to a yard, the width of a cart.</summary>
        Gates,
    }

    /// <summary>Every dead end, in the order the way comes to them.</summary>
    public static readonly DeadEnd[] DeadEnds =
    [
        new("street.registry", null, false, 9f, 0f, 1f, DeadEndKind.House), new("street.east", null, false, 12f, 62f, -1f, DeadEndKind.Gates),
        new("street.south", null, true, 4f, 34f, -1f, DeadEndKind.House), new("street.back", null, false, 31f, 16f, -1f, DeadEndKind.Service),
        new("street.roped", null, true, 28.5f, -10f, 1f, DeadEndKind.Gates), new("street.roped.end", null, false, -8f, 40f, -1f, DeadEndKind.Service),
        new("market.west.wall", "market.west", false, 53f, 24f, 1f, DeadEndKind.Service), new("market.west.end", "market.west.end", true, 26f, 62f, -1f, DeadEndKind.Service),
        new("market.south.wall", "market.south", true, 44f, 67.5f, -1f, DeadEndKind.Service), new("market.south.end", "market.south.end", false, 65.5f, 53f, -1f, DeadEndKind.Service),
        new("bay.wall", "bay.in", true, 81f, 36f, 1f, DeadEndKind.Service), new("bay.end", "bay.end", false, 38f, 91f, -1f, DeadEndKind.Service),
        new("delivery.corner", null, false, 65f, 66.3f, 1f, DeadEndKind.Service),
        new("square.west", null, false, 83f, 50f, 1f, DeadEndKind.Gates), new("square.west.end", null, true, 52f, 72f, 1f, DeadEndKind.House),
        new("square.south", null, false, 102f, 62f, 1f, DeadEndKind.Gates),
        new("square.east", null, false, 91f, 128f, -1f, DeadEndKind.Gates), new("square.east.end", null, true, 126f, 104f, -1f, DeadEndKind.House),
        new("park.south", null, true, 85f, 180f, -1f, DeadEndKind.Gates), new("park.south.end", null, false, 177f, 96f, -1f, DeadEndKind.House),
        new("park.east", null, false, 153f, 126f, -1f, DeadEndKind.Gates), new("park.east.end", null, true, 124f, 166f, -1f, DeadEndKind.House),
        new("lane.court.wall", null, false, 159f, 26f, 1f, DeadEndKind.House), new("lane.court.end", null, true, 27.5f, 148f, 1f, DeadEndKind.Service),
        new("lane.north", null, false, 139.8f, 52f, -1f, DeadEndKind.House), new("lane.north.end", null, true, 50f, 128f, 1f, DeadEndKind.Service),
        new("lane.west", null, false, 139.8f, 2f, 1f, DeadEndKind.House), new("lane.west.end", null, true, 3.75f, 152f, -1f, DeadEndKind.Service),
    ];

    /// <summary>Hangs them. Before the shop fronts go up, so that none is laid across one.</summary>
    private static void BuildDeadEnds(City c)
    {
        const float back = 0.05f, proud = 0.08f;
        foreach (DeadEnd end in DeadEnds)
        {
            (float wide, float high, string texture) = end.Kind switch
            {
                DeadEndKind.Gates => (3f, 2.8f, "gate_timber"),
                DeadEndKind.Service => (1.2f, 2.2f, "door_metal"),
                _ => (1.1f, 2.2f, "door_panel"),
            };

            // Out of doors the walls have windows painted on them: a single door's surround is broad enough to cover one it cuts into.
            float surround = end.Room is null && end.Kind != DeadEndKind.Gates ? 0.42f : 0.16f;
            c.Shut(end.AlongX, end.At, end.Face, wide);
            c.Flat($"end.{end.Id}.frame", end.AlongX, end.At - wide / 2f - surround, end.At + wide / 2f + surround, end.Face, end.Face + end.Outwards * back, 0f, high + surround, "wall_stone", 1.2f, end.Room);

            // Gates hang in two leaves.
            int leaves = end.Kind == DeadEndKind.Gates ? 2 : 1;
            for (int i = 0; i < leaves; i++)
            {
                float from = end.At - wide / 2f + i * wide / leaves;
                c.Flat($"end.{end.Id}.{i + 1}", end.AlongX, from + 0.01f, from + wide / leaves - 0.01f, end.Face, end.Face + end.Outwards * proud, 0.02f, high, texture, high, end.Room);
            }
        }
    }
}