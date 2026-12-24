using System.Numerics;

namespace SilverSight.Sim.World;

// The things a built level holds besides rooms, each with its ids resolved to indices.

/// <summary>A portal, ready for queries.</summary>
public sealed class Portal
{
    internal Portal(int index, PortalDef def, int roomA, int roomB, int edgeA, int edgeB, int door)
    {
        Index = index;
        Def = def;
        RoomA = roomA;
        RoomB = roomB;
        EdgeA = edgeA;
        EdgeB = edgeB;
        Door = door;
    }

    /// <summary>Position in <see cref="Level.Portals"/>.</summary>
    public int Index { get; }

    /// <summary>The data it was built from.</summary>
    public PortalDef Def { get; }

    /// <summary>Room index on one side.</summary>
    public int RoomA { get; }

    /// <summary>Room index on the other side.</summary>
    public int RoomB { get; }

    /// <summary>Which edge of <see cref="RoomA"/> it opens.</summary>
    public int EdgeA { get; }

    /// <summary>Which edge of <see cref="RoomB"/> it opens.</summary>
    public int EdgeB { get; }

    /// <summary>Index into <see cref="Level.Doors"/>, or −1 for an open portal.</summary>
    public int Door { get; }

    /// <summary>One end in plan.</summary>
    public Vector2 A => Def.A;

    /// <summary>The other end in plan.</summary>
    public Vector2 B => Def.B;

    /// <summary>Bottom of the opening.</summary>
    public float Sill => Def.SillY;

    /// <summary>Top of the opening.</summary>
    public float Head => Def.HeadY;

    /// <summary>The room on the far side from <paramref name="room"/>.</summary>
    public int Other(int room) => room == RoomA ? RoomB : RoomA;
}

/// <summary>A prop with its room resolved.</summary>
/// <param name="Def">The data.</param>
/// <param name="Room">Index of the owning room.</param>
public sealed record Prop(PropDef Def, int Room);

/// <summary>A ladder with its room and facing resolved.</summary>
/// <param name="Def">The data.</param>
/// <param name="Room">Index of the room you climb it from.</param>
/// <param name="IntoWall">Unit plan direction from the room into the wall it is fixed to.</param>
public sealed record Ladder(LadderDef Def, int Room, Vector2 IntoWall);

/// <summary>A lamp with its room resolved.</summary>
/// <param name="Def">The data.</param>
/// <param name="Room">Index of the room it hangs in.</param>
public sealed record Lamp(LampDef Def, int Room);

/// <summary>A moving light with its room and reach resolved.</summary>
/// <param name="Def">The data.</param>
/// <param name="Room">Index of the room it is mounted in.</param>
/// <param name="Reaches">
/// Indices of the rooms its light can fall in: its own, and those within range through doorless portals.
/// It is never drawn in any other room, which is what stops it shining through walls.
/// </param>
public sealed record MovingLight(MovingLightDef Def, int Room, IReadOnlyList<int> Reaches);

/// <summary>A posed character with its room resolved.</summary>
/// <param name="Def">The data.</param>
/// <param name="Room">Index of the room it stands in.</param>
public sealed record Figure(FigureDef Def, int Room);
