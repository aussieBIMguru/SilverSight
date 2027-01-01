using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// Puts things in one rectangular room, so that a room's list reads as what is in it. Places are the world's own X and Z; heights are
/// above the room's floor. Everything it adds is named after the room and numbered.
/// </summary>
/// <param name="b">The level being built.</param>
/// <param name="room">The id of the room, which is there already.</param>
/// <param name="list">Tells a second list for the same room from the first; empty for the first.</param>
internal sealed class RoomFitter(LevelBuilder b, string room, string list = "")
{
    private readonly RoomDef _room = b.RoomOf(room) ?? throw new InvalidOperationException($"no room '{room}' to furnish");
    private int _count;

    private string Next() => $"{room}.{list}fit.{++_count}";

    /// <summary>Something to walk round, and to get behind.</summary>
    public RoomFitter Solid(float x0, float z0, float x1, float z1, float high, string texture, float metres = 1f, float from = 0f)
    {
        b.Prop(Next(), room, new Vector3(x0, _room.FloorY + from, z0), new Vector3(x1, _room.FloorY + high, z1), texture, metres);
        return this;
    }

    /// <summary>Something only looked at.</summary>
    public RoomFitter Show(float x0, float z0, float x1, float z1, float from, float to, string texture, float metres = 1f)
    {
        b.Scenery(Next(), room, new Vector3(x0, _room.FloorY + from, z0), new Vector3(x1, _room.FloorY + to, z1), texture, metres);
        return this;
    }

    /// <summary>Something flat on one of the room's walls, <paramref name="at"/> along it to its middle.</summary>
    /// <param name="wall"><see cref="LevelBuilder.North"/> and the rest.</param>
    /// <param name="at">An X for the north and south walls, a Z for the east and west.</param>
    public RoomFitter Hang(int wall, float at, float wide, float from, float to, string texture, float metres = 0f, float thick = 0.05f)
    {
        Vector2 low = _room.Outline[0], high = _room.Outline[2];
        float size = metres > 0f ? metres : MathF.Max(wide, to - from), a = at - wide / 2f, z = at + wide / 2f;
        return wall switch
        {
            LevelBuilder.North => Show(a, low.Y, z, low.Y + thick, from, to, texture, size),
            LevelBuilder.South => Show(a, high.Y - thick, z, high.Y, from, to, texture, size),
            LevelBuilder.West => Show(low.X, a, low.X + thick, z, from, to, texture, size),
            _ => Show(high.X - thick, a, high.X, z, from, to, texture, size),
        };
    }

    /// <summary>A painted line along part of a wall, at hand height. Never across a doorway: what hangs on a wall is solid, and it would bar the way.</summary>
    public RoomFitter Stripe(int wall, float from, float to) => Hang(wall, (from + to) / 2f, to - from, 1f, 1.14f, "cloth_teal", 1f, 0.03f);

    /// <summary>Lamps under the ceiling, with their fittings.</summary>
    public RoomFitter Lamp(Vector3 colour, float reach, params (float X, float Z)[] at)
    {
        foreach ((float x, float z) in at)
        {
            b.Lamp($"{room}.{list}lamp.{++_count}", room, new Vector3(x, _room.CeilingY - 0.15f, z), colour, reach);
        }

        return this;
    }

    /// <summary>A light with nothing drawn for it: what it shines from is put there by hand.</summary>
    public RoomFitter Glow(float x, float up, float z, Vector3 colour, float reach)
    {
        b.BareLamp($"{room}.{list}glow.{++_count}", room, new Vector3(x, _room.FloorY + up, z), colour, reach);
        return this;
    }

    /// <summary>A lantern on a post, to be walked round.</summary>
    public RoomFitter Lantern(float x, float z, Vector3 colour, float reach)
    {
        // A lamp with its own fitting, so that it goes dark with the power, and when it is shot.
        Solid(x - 0.14f, z - 0.14f, x + 0.14f, z + 0.14f, 0.9f, "sandstone_blocks", 1.2f).Show(x - 0.05f, z - 0.05f, x + 0.05f, z + 0.05f, 0.9f, 2.3f, "gun_black");
        b.Lamp($"{room}.lamp.{++_count}", room, new Vector3(x, _room.FloorY + 2.36f, z), colour, reach);
        return this;
    }

    /// <summary>A red beacon that turns while the alarm rings.</summary>
    public RoomFitter Beacon(float x, float up, float z)
    {
        Show(x - 0.09f, z - 0.09f, x + 0.09f, z + 0.09f, up - 0.1f, up + 0.08f, "lamp_red_glow", 0.4f);
        b.MovingLight(new MovingLightDef
        {
            Id = $"{room}.beacon.{++_count}", Room = room, Position = new Vector3(x, _room.FloorY + up, z), Kind = MovingLightKind.Spin, Colour = new Vector3(1.5f, 0.12f, 0.08f),
            Range = 13f, ConeDegrees = 80f, PitchDegrees = -22f, PeriodSeconds = 1.5f + 0.11f * (_count % 5), OnAlarm = true,
        });
        return this;
    }

    /// <summary>A column on a square foot, wide enough to stand behind.</summary>
    public RoomFitter Column(float x, float z, float high, string texture = "marble_wall", float half = 0.42f) =>
        Solid(x - half, z - half, x + half, z + half, high, texture, 1.4f).Show(x - half - 0.12f, z - half - 0.12f, x + half + 0.12f, z + half + 0.12f, 0f, 0.3f, texture, 1.4f).Show(x - half - 0.12f, z - half - 0.12f, x + half + 0.12f, z + half + 0.12f, high - 0.25f, high, texture, 1.4f);

    /// <summary>A clipped hedge, or a bed of one in a stone border.</summary>
    public RoomFitter Hedge(float x0, float z0, float x1, float z1, float high = 1.5f) => Solid(x0, z0, x1, z1, high, "hedge", 1.6f).Show(x0 - 0.12f, z0 - 0.12f, x1 + 0.12f, z1 + 0.12f, 0f, 0.28f, "limestone", 1.2f);

    /// <summary>A cypress in a stone pot: tall, dark and narrow.</summary>
    public RoomFitter Cypress(float x, float z, float high) =>
        Solid(x - 0.4f, z - 0.4f, x + 0.4f, z + 0.4f, 0.7f, "limestone", 0.8f).Solid(x - 0.34f, z - 0.34f, x + 0.34f, z + 0.34f, high * 0.72f, "hedge", 1.3f, 0.7f).Show(x - 0.2f, z - 0.2f, x + 0.2f, z + 0.2f, high * 0.72f, high, "hedge", 1.3f);

    /// <summary>A palm or a fern in a pot.</summary>
    public RoomFitter Plant(float x, float z, float high = 1.8f) =>
        Solid(x - 0.24f, z - 0.24f, x + 0.24f, z + 0.24f, 0.5f, "marble_dark", 0.6f).Show(x - 0.5f, z - 0.01f, x + 0.5f, z + 0.01f, 0.5f, high, "fern", 1.3f).Show(x - 0.01f, z - 0.5f, x + 0.01f, z + 0.5f, 0.5f, high, "fern", 1.3f);

    /// <summary>A chair with its back along one side.</summary>
    /// <param name="back">Which side its back is on: <see cref="LevelBuilder.North"/> and the rest.</param>
    public RoomFitter Chair(float x, float z, int back, string cloth = "cloth_red")
    {
        const float half = 0.25f, seat = 0.46f, high = 1.05f, thick = 0.07f;
        Solid(x - half, z - half, x + half, z + half, seat, cloth, 0.6f);
        return back switch
        {
            LevelBuilder.North => Show(x - half, z - half, x + half, z - half + thick, seat, high, "joinery", 0.8f),
            LevelBuilder.South => Show(x - half, z + half - thick, x + half, z + half, seat, high, "joinery", 0.8f),
            LevelBuilder.West => Show(x - half, z - half, x - half + thick, z + half, seat, high, "joinery", 0.8f),
            _ => Show(x + half - thick, z - half, x + half, z + half, seat, high, "joinery", 0.8f),
        };
    }

    /// <summary>A sofa along X with its back to the north or the south, high enough to crouch behind.</summary>
    public RoomFitter Sofa(float x0, float z0, float x1, float z1, bool backNorth, string cloth) =>
        Solid(x0, z0, x1, z1, 0.45f, cloth, 1f).Solid(x0, backNorth ? z0 : z1 - 0.22f, x1, backNorth ? z0 + 0.22f : z1, 0.98f, cloth, 1f, 0.45f).Show(x0, z0, x0 + 0.18f, z1, 0.45f, 0.68f, cloth).Show(x1 - 0.18f, z0, x1, z1, 0.45f, 0.68f, cloth);

    /// <summary>A rug or a carpet.</summary>
    public RoomFitter Rug(float x0, float z0, float x1, float z1, string texture = "rug", float metres = 0f) => Show(x0, z0, x1, z1, 0f, 0.02f, texture, metres > 0f ? metres : MathF.Max(x1 - x0, z1 - z0));

    /// <summary>A table with something on it.</summary>
    public RoomFitter Table(float x0, float z0, float x1, float z1, string top, string wood = "wood_polished", float high = 0.78f) =>
        Solid(x0, z0, x1, z1, high, wood, 1.2f).Show(x0 + 0.1f, z0 + 0.1f, x1 - 0.1f, z1 - 0.1f, high, high + 0.015f, top, 1f);

    /// <summary>A laboratory bench in white, with its things on it.</summary>
    public RoomFitter Bench(float x0, float z0, float x1, float z1) =>
        Solid(x0, z0, x1, z1, 0.95f, "lab_panel", 1.2f).Show(x0 - 0.04f, z0 - 0.04f, x1 + 0.04f, z1 + 0.04f, 0.95f, 1f, "metal_panel", 1f).Show(x0 + 0.3f, z0 + 0.25f, x0 + 0.75f, z0 + 0.7f, 1f, 1.42f, "monitors", 0.5f).Show(x1 - 0.8f, z1 - 0.6f, x1 - 0.3f, z1 - 0.3f, 1f, 1.22f, "cold_case", 0.6f);
}
