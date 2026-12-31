using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>
/// Cuts made in a finished level to turn it into another: rooms taken out with everything in them, a long
/// room parted by a fall of rubble. SIEGE is ARCHIVE's house after such cuts (R41), so the two can never
/// drift apart and the first is never touched. Every cut returns a new level; the one given is left alone.
/// </summary>
public static class LevelCuts
{
    /// <summary>A level without some of its rooms, the openings into them, and whatever was in them.</summary>
    /// <param name="level">The level.</param>
    /// <param name="gone">True for the id of a room that goes.</param>
    public static LevelDef WithoutRooms(this LevelDef level, Func<string, bool> gone) => level with
    {
        Rooms = [.. level.Rooms.Where(room => !gone(room.Id))],
        Portals = [.. level.Portals.Where(portal => !gone(portal.RoomA) && !gone(portal.RoomB))],
        Props = [.. level.Props.Where(prop => !gone(prop.Room))],
        Pads = [.. level.Pads.Where(pad => !gone(pad.Room))],
        Ladders = [.. level.Ladders.Where(ladder => !gone(ladder.Room))],
        Seats = [.. level.Seats.Where(seat => !gone(seat.Room))],
        Lamps = [.. level.Lamps.Where(lamp => !gone(lamp.Room))],
        MovingLights = [.. level.MovingLights.Where(light => !gone(light.Room))],
        Figures = [.. level.Figures.Where(figure => !gone(figure.Room))],
        Buttons = [.. level.Buttons.Where(button => !gone(button.Room))],
        Devices = [.. level.Devices.Where(device => !gone(device.Room))],
        Items = [.. level.Items.Where(item => !gone(item.Room))],
        Lasers = [.. level.Lasers.Where(laser => !gone(laser.Room))],
    };

    /// <summary>A level with nobody in it, nothing to use, find or trip over, no lamps and nothing to do: the house and its furniture.</summary>
    public static LevelDef Emptied(this LevelDef level) => level with
    {
        Pads = [], Seats = [], Lamps = [], MovingLights = [], Figures = [], Buttons = [], Devices = [], Items = [], Lasers = [], Mission = null,
    };

    /// <summary>
    /// Parts a rectangular room in two, with a stretch between them that is no room at all: a corridor
    /// blocked by a fall. The pieces are <c>id.w</c> and <c>id.e</c>. What was in the room goes to the piece
    /// it stands in; what stood in the gap or lay across it is gone, as is any opening that did.
    /// </summary>
    /// <param name="level">The level.</param>
    /// <param name="id">The room.</param>
    /// <param name="west">Where the west piece ends, along X.</param>
    /// <param name="east">Where the east piece begins.</param>
    /// <param name="fall">The texture of the two faces of the fall.</param>
    public static LevelDef Parted(this LevelDef level, string id, float west, float east, string fall)
    {
        RoomDef? whole = level.Rooms.FirstOrDefault(room => room.Id == id);
        if (whole is null || west >= east)
        {
            return level;
        }

        float x0 = whole.Outline.Min(p => p.X), x1 = whole.Outline.Max(p => p.X), z0 = whole.Outline.Min(p => p.Y), z1 = whole.Outline.Max(p => p.Y);
        string westId = id + ".w", eastId = id + ".e";
        RoomDef Piece(string name, float from, float to, int face)
        {
            string?[] textures = new string?[4];
            textures[face] = fall;
            return whole with { Id = name, Outline = [new(from, z0), new(to, z0), new(to, z1), new(from, z1)], EdgeTextures = textures };
        }

        // Which piece a stretch along X falls in: null if it is not wholly in either.
        string? Side(float from, float to) => to <= west + Level.OnEdgeTolerance ? westId : from >= east - Level.OnEdgeTolerance ? eastId : null;
        PortalDef? Rehung(PortalDef portal)
        {
            if (portal.RoomA != id && portal.RoomB != id)
            {
                return portal;
            }

            return Side(MathF.Min(portal.A.X, portal.B.X), MathF.Max(portal.A.X, portal.B.X)) is string side
                ? portal with { RoomA = portal.RoomA == id ? side : portal.RoomA, RoomB = portal.RoomB == id ? side : portal.RoomB }
                : null;
        }

        return level with
        {
            Rooms = [.. level.Rooms.SelectMany(room => room.Id == id ? (RoomDef[])[Piece(westId, x0, west, LevelBuilder.East), Piece(eastId, east, x1, LevelBuilder.West)] : [room])],
            Portals = [.. level.Portals.Select(Rehung).OfType<PortalDef>()],
            Props = [.. level.Props.Where(prop => prop.Room != id || Side(prop.Min.X, prop.Max.X) is not null)
                .Select(prop => prop.Room == id ? prop with { Room = Side(prop.Min.X, prop.Max.X)! } : prop)],
            Lamps = [.. level.Lamps.Where(lamp => lamp.Room != id || Side(lamp.Position.X, lamp.Position.X) is not null)
                .Select(lamp => lamp.Room == id ? lamp with { Room = Side(lamp.Position.X, lamp.Position.X)! } : lamp)],
            Pads = [.. level.Pads.Where(pad => pad.Room != id || Side(pad.Position.X, pad.Position.X) is not null)
                .Select(pad => pad.Room == id ? pad with { Room = Side(pad.Position.X, pad.Position.X)! } : pad)],
        };
    }

    /// <summary>A level with a doorway's own door changed, or taken off its hinges (null). Every opening between the two rooms, or the halves of the doorway between them, is looked at.</summary>
    /// <param name="level">The level.</param>
    /// <param name="roomA">The room the doorway was made from: the first name given to <see cref="LevelBuilder.Doorway"/>.</param>
    /// <param name="roomB">The room it was made to.</param>
    /// <param name="door">The door it is to have.</param>
    public static LevelDef Rehung(this LevelDef level, string roomA, string roomB, DoorDef? door)
    {
        string near = $"door.{roomA}.{roomB}.a", far = $"door.{roomA}.{roomB}.b";
        return level with { Portals = [.. level.Portals.Select(portal => portal.RoomA == near && portal.RoomB == far ? portal with { Door = door } : portal)] };
    }

    /// <summary>Whether a room is part of the doorway made between two others, whole or in its two halves.</summary>
    public static bool IsDoorway(string room, string roomA, string roomB) =>
        room == $"door.{roomA}.{roomB}" || room == $"door.{roomA}.{roomB}.a" || room == $"door.{roomA}.{roomB}.b";
}
