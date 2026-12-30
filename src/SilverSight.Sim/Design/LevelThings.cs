using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Design;

/// <summary>The kinds of thing in a level that have a name and a place.</summary>
public enum ThingKind
{
    /// <summary>A room.</summary>
    Room,
    /// <summary>A box prop, a pane of glass or a fuel drum.</summary>
    Prop,
    /// <summary>A pad: a start point, a guard's post.</summary>
    Pad,
    /// <summary>A fixed lamp.</summary>
    Lamp,
    /// <summary>A posed figure or a guard.</summary>
    Figure,
    /// <summary>A device: reader, lock, camera, terminal, safe and the rest.</summary>
    Device,
    /// <summary>Something to pick up.</summary>
    Item,
    /// <summary>A wall button.</summary>
    Button,
    /// <summary>A laser beam.</summary>
    Laser,
    /// <summary>A searchlight, beacon or spotlight.</summary>
    MovingLight,
    /// <summary>A ladder.</summary>
    Ladder,
    /// <summary>A portal.</summary>
    Portal,
}

/// <summary>One thing in a level, by kind and id.</summary>
/// <param name="Kind">What it is.</param>
/// <param name="Id">Its stable name.</param>
public readonly record struct ThingRef(ThingKind Kind, string Id);

/// <summary>Finding things in a level by kind and name, for <see cref="LevelCheck"/> to say what is at fault and where.</summary>
internal static class LevelThings
{
    /// <summary>The ids of everything of a kind, in the level's order.</summary>
    public static IEnumerable<string> Ids(LevelDef level, ThingKind kind) => kind switch
    {
        ThingKind.Room => level.Rooms.Select(thing => thing.Id),
        ThingKind.Prop => level.Props.Select(thing => thing.Id),
        ThingKind.Pad => level.Pads.Select(thing => thing.Id),
        ThingKind.Lamp => level.Lamps.Select(thing => thing.Id),
        ThingKind.Figure => level.Figures.Select(thing => thing.Id),
        ThingKind.Device => level.Devices.Select(thing => thing.Id),
        ThingKind.Item => level.Items.Select(thing => thing.Id),
        ThingKind.Button => level.Buttons.Select(thing => thing.Id),
        ThingKind.Laser => level.Lasers.Select(thing => thing.Id),
        ThingKind.MovingLight => level.MovingLights.Select(thing => thing.Id),
        ThingKind.Ladder => level.Ladders.Select(thing => thing.Id),
        ThingKind.Portal => level.Portals.Select(thing => thing.Id),
        _ => [],
    };

    /// <summary>
    /// Where a thing is: its own position, the middle of a prop, a beam or a ladder, the middle of a room's
    /// floor or of a portal's sill. Null if the level has no such thing.
    /// </summary>
    public static Vector3? PositionOf(LevelDef level, ThingRef thing)
    {
        string id = thing.Id;
        switch (thing.Kind)
        {
            case ThingKind.Room when level.Rooms.FirstOrDefault(room => room.Id == id) is RoomDef def:
                Room room = new(-1, def);
                return new Vector3(room.Centre.X, room.FloorAt(room.Centre), room.Centre.Y);
            case ThingKind.Prop when level.Props.FirstOrDefault(prop => prop.Id == id) is PropDef prop:
                return (prop.Min + prop.Max) / 2f;
            case ThingKind.Pad when level.Pads.FirstOrDefault(pad => pad.Id == id) is PadDef pad:
                return pad.Position;
            case ThingKind.Lamp when level.Lamps.FirstOrDefault(lamp => lamp.Id == id) is LampDef lamp:
                return lamp.Position;
            case ThingKind.Figure when level.Figures.FirstOrDefault(figure => figure.Id == id) is FigureDef figure:
                return figure.Position;
            case ThingKind.Device when level.Devices.FirstOrDefault(device => device.Id == id) is DeviceDef device:
                return device.Position;
            case ThingKind.Item when level.Items.FirstOrDefault(item => item.Id == id) is ItemDef item:
                return item.Position;
            case ThingKind.Button when level.Buttons.FirstOrDefault(button => button.Id == id) is ButtonDef button:
                return button.Position;
            case ThingKind.Laser when level.Lasers.FirstOrDefault(laser => laser.Id == id) is LaserDef laser:
                return (laser.From + laser.To) / 2f;
            case ThingKind.MovingLight when level.MovingLights.FirstOrDefault(light => light.Id == id) is MovingLightDef light:
                return light.Position;
            case ThingKind.Ladder when level.Ladders.FirstOrDefault(ladder => ladder.Id == id) is LadderDef ladder:
                Vector2 foot = (ladder.A + ladder.B) / 2f;
                return new Vector3(foot.X, ladder.BottomY, foot.Y);
            case ThingKind.Portal when level.Portals.FirstOrDefault(portal => portal.Id == id) is PortalDef portal:
                Vector2 middle = (portal.A + portal.B) / 2f;
                return new Vector3(middle.X, portal.SillY, middle.Y);
            default:
                return null;
        }
    }

    /// <summary>Position of a room in the level's list, or −1.</summary>
    public static int RoomIndex(LevelDef level, string roomId)
    {
        for (int i = 0; i < level.Rooms.Count; i++)
        {
            if (level.Rooms[i].Id == roomId)
            {
                return i;
            }
        }

        return -1;
    }
}
