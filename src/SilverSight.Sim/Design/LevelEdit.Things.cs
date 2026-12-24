using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Design;

// The things in rooms: props, pads, lamps, figures and guards, devices, items, buttons, lasers, moving lights,
// ladders. Adding, changing, moving and deleting them, and keeping what refers to them in step.
public static partial class LevelEdit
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

    /// <summary>True if the level holds the thing.</summary>
    public static bool Exists(LevelDef level, ThingRef thing) => Ids(level, thing.Kind).Contains(thing.Id);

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

    /// <summary>The id of the room a thing belongs to, or null (a room, a portal, or nothing of that name).</summary>
    public static string? RoomOf(LevelDef level, ThingRef thing)
    {
        string id = thing.Id;
        return thing.Kind switch
        {
            ThingKind.Prop => level.Props.FirstOrDefault(prop => prop.Id == id)?.Room,
            ThingKind.Pad => level.Pads.FirstOrDefault(pad => pad.Id == id)?.Room,
            ThingKind.Lamp => level.Lamps.FirstOrDefault(lamp => lamp.Id == id)?.Room,
            ThingKind.Figure => level.Figures.FirstOrDefault(figure => figure.Id == id)?.Room,
            ThingKind.Device => level.Devices.FirstOrDefault(device => device.Id == id)?.Room,
            ThingKind.Item => level.Items.FirstOrDefault(item => item.Id == id)?.Room,
            ThingKind.Button => level.Buttons.FirstOrDefault(button => button.Id == id)?.Room,
            ThingKind.Laser => level.Lasers.FirstOrDefault(laser => laser.Id == id)?.Room,
            ThingKind.MovingLight => level.MovingLights.FirstOrDefault(light => light.Id == id)?.Room,
            ThingKind.Ladder => level.Ladders.FirstOrDefault(ladder => ladder.Id == id)?.Room,
            _ => null,
        };
    }

    /// <summary>
    /// Adds a box prop standing on the floor of whatever room its middle is over. For a pane of glass or a
    /// fuel drum, set the flags on <paramref name="prop"/>.
    /// </summary>
    public static Edit AddProp(LevelDef level, PropDef prop) =>
        Place(level, ThingKind.Prop, prop.Id, (prop.Min + prop.Max) / 2f, prop.Room, (id, room) => level with { Props = [.. level.Props, prop with { Id = id, Room = room }] });

    /// <summary>Adds a pad: a start point, a post, a patrol stop.</summary>
    public static Edit AddPad(LevelDef level, PadDef pad) =>
        Place(level, ThingKind.Pad, pad.Id, pad.Position + Vector3.UnitY * 0.5f, pad.Room, (id, room) => level with { Pads = [.. level.Pads, pad with { Id = id, Room = room }] });

    /// <summary>Adds a lamp.</summary>
    public static Edit AddLamp(LevelDef level, LampDef lamp) =>
        Place(level, ThingKind.Lamp, lamp.Id, lamp.Position, lamp.Room, (id, room) => level with { Lamps = [.. level.Lamps, lamp with { Id = id, Room = room }] });

    /// <summary>Adds a posed figure, or a guard if it has a <see cref="FigureDef.Guard"/>.</summary>
    public static Edit AddFigure(LevelDef level, FigureDef figure) =>
        Place(level, ThingKind.Figure, figure.Id, figure.Position + Vector3.UnitY * 0.5f, figure.Room, (id, room) => level with { Figures = [.. level.Figures, figure with { Id = id, Room = room }] });

    /// <summary>Adds a guard standing at a point, facing a way, with a patrol of pads if he has one.</summary>
    public static Edit AddGuard(LevelDef level, Vector3 position, float yawDegrees, GuardDef? guard = null, string? id = null)
    {
        GuardDef what = guard ?? new GuardDef();
        return AddFigure(level, new FigureDef(id ?? string.Empty, string.Empty, position, yawDegrees, "idle", what.Kind == GuardKind.Officer ? "officer" : "guard", what));
    }

    /// <summary>Adds a device.</summary>
    public static Edit AddDevice(LevelDef level, DeviceDef device) =>
        Place(level, ThingKind.Device, device.Id, device.Position, device.Room, (id, room) => level with { Devices = [.. level.Devices, device with { Id = id, Room = room }] });

    /// <summary>Adds something to pick up.</summary>
    public static Edit AddItem(LevelDef level, ItemDef item) =>
        Place(level, ThingKind.Item, item.Id, item.Position + Vector3.UnitY * 0.3f, item.Room, (id, room) => level with { Items = [.. level.Items, item with { Id = id, Room = room }] });

    /// <summary>Adds a wall button.</summary>
    public static Edit AddButton(LevelDef level, ButtonDef button) =>
        Place(level, ThingKind.Button, button.Id, button.Position, button.Room, (id, room) => level with { Buttons = [.. level.Buttons, button with { Id = id, Room = room }] });

    /// <summary>Adds a laser beam.</summary>
    public static Edit AddLaser(LevelDef level, LaserDef laser) =>
        Place(level, ThingKind.Laser, laser.Id, (laser.From + laser.To) / 2f, laser.Room, (id, room) => level with { Lasers = [.. level.Lasers, laser with { Id = id, Room = room }] });

    /// <summary>Adds a searchlight, a beacon or a spotlight.</summary>
    public static Edit AddMovingLight(LevelDef level, MovingLightDef light) =>
        Place(level, ThingKind.MovingLight, light.Id, light.Position, light.Room, (id, room) => level with { MovingLights = [.. level.MovingLights, light with { Id = id, Room = room }] });

    /// <summary>Adds a ladder on a room's wall.</summary>
    public static Edit AddLadder(LevelDef level, LadderDef ladder)
    {
        if (RoomIndex(level, ladder.Room) < 0)
        {
            return new Edit(level, $"A ladder needs the room it is climbed from; there is no room '{ladder.Room}'.");
        }

        string id = FreshOrGiven(level, ThingKind.Ladder, ladder.Id, out string? clash);
        return clash is not null ? new Edit(level, clash) : new Edit(level with { Ladders = [.. level.Ladders, ladder with { Id = id }] }, Made: [id]);
    }

    /// <summary>Changes a prop.</summary>
    public static Edit ChangeProp(LevelDef level, string id, Func<PropDef, PropDef> change) =>
        Swap(level, level.Props, id, prop => prop.Id, change, (prop, name) => prop with { Id = name }, list => level with { Props = list }, "prop");

    /// <summary>Changes a pad.</summary>
    public static Edit ChangePad(LevelDef level, string id, Func<PadDef, PadDef> change) =>
        Swap(level, level.Pads, id, pad => pad.Id, change, (pad, name) => pad with { Id = name }, list => level with { Pads = list }, "pad");

    /// <summary>Changes a lamp.</summary>
    public static Edit ChangeLamp(LevelDef level, string id, Func<LampDef, LampDef> change) =>
        Swap(level, level.Lamps, id, lamp => lamp.Id, change, (lamp, name) => lamp with { Id = name }, list => level with { Lamps = list }, "lamp");

    /// <summary>Changes a figure or a guard.</summary>
    public static Edit ChangeFigure(LevelDef level, string id, Func<FigureDef, FigureDef> change) =>
        Swap(level, level.Figures, id, figure => figure.Id, change, (figure, name) => figure with { Id = name }, list => level with { Figures = list }, "figure");

    /// <summary>Changes a device.</summary>
    public static Edit ChangeDevice(LevelDef level, string id, Func<DeviceDef, DeviceDef> change) =>
        Swap(level, level.Devices, id, device => device.Id, change, (device, name) => device with { Id = name }, list => level with { Devices = list }, "device");

    /// <summary>Changes an item.</summary>
    public static Edit ChangeItem(LevelDef level, string id, Func<ItemDef, ItemDef> change) =>
        Swap(level, level.Items, id, item => item.Id, change, (item, name) => item with { Id = name }, list => level with { Items = list }, "item");

    /// <summary>Changes a button.</summary>
    public static Edit ChangeButton(LevelDef level, string id, Func<ButtonDef, ButtonDef> change) =>
        Swap(level, level.Buttons, id, button => button.Id, change, (button, name) => button with { Id = name }, list => level with { Buttons = list }, "button");

    /// <summary>Changes a laser beam.</summary>
    public static Edit ChangeLaser(LevelDef level, string id, Func<LaserDef, LaserDef> change) =>
        Swap(level, level.Lasers, id, laser => laser.Id, change, (laser, name) => laser with { Id = name }, list => level with { Lasers = list }, "laser");

    /// <summary>Changes a moving light.</summary>
    public static Edit ChangeMovingLight(LevelDef level, string id, Func<MovingLightDef, MovingLightDef> change) =>
        Swap(level, level.MovingLights, id, light => light.Id, change, (light, name) => light with { Id = name }, list => level with { MovingLights = list }, "moving light");

    /// <summary>
    /// Moves a thing. It then belongs to whatever room it is in; moved into no room it keeps the one it had,
    /// and the checker will say so. Rooms are moved with <see cref="MoveRoom"/>; portals are not moved by hand.
    /// </summary>
    public static Edit Move(LevelDef level, ThingRef thing, Vector3 by)
    {
        if (thing.Kind == ThingKind.Room)
        {
            return MoveRoom(level, thing.Id, by);
        }

        if (thing.Kind == ThingKind.Portal || !Exists(level, thing))
        {
            return new Edit(level, thing.Kind == ThingKind.Portal ? "A portal moves with its rooms." : $"There is no {thing.Kind} '{thing.Id}'.");
        }

        LevelDef moved = MoveOne(level, thing, by);
        Vector3 at = PositionOf(moved, thing) ?? default;
        float lift = thing.Kind is ThingKind.Pad or ThingKind.Figure or ThingKind.Item ? 0.4f : 0f;
        string? room = RoomAt(moved, at + Vector3.UnitY * lift);
        return new Edit(room is null || thing.Kind == ThingKind.Ladder ? moved : SetRoom(moved, thing, room));
    }

    /// <summary>
    /// Deletes a thing, and takes its name out of whatever referred to it: a pad out of patrols, a device out
    /// of links, a guard out of his friend's chat. A room goes with everything in it.
    /// </summary>
    public static Edit Delete(LevelDef level, ThingRef thing)
    {
        if (!Exists(level, thing))
        {
            return new Edit(level, $"There is no {thing.Kind} '{thing.Id}'.");
        }

        string id = thing.Id;
        return thing.Kind switch
        {
            ThingKind.Room => DeleteRoom(level, id),
            ThingKind.Portal => new Edit(level, "A portal is there because two rooms touch. Move them apart, or delete one."),
            ThingKind.Prop => new Edit(level with { Props = [.. level.Props.Where(prop => prop.Id != id)] }),
            ThingKind.Pad => new Edit(WithoutPad(level, id)),
            ThingKind.Lamp => new Edit(level with { Lamps = [.. level.Lamps.Where(lamp => lamp.Id != id)] }),
            ThingKind.Figure => new Edit(WithoutFigure(level, id)),
            ThingKind.Device => new Edit(WithoutLinked(level with { Devices = [.. level.Devices.Where(device => device.Id != id)] }, id)),
            ThingKind.Item => new Edit(level with { Items = [.. level.Items.Where(item => item.Id != id)] }),
            ThingKind.Button => new Edit(level with { Buttons = [.. level.Buttons.Where(button => button.Id != id)] }),
            ThingKind.Laser => new Edit(WithoutLinked(level with { Lasers = [.. level.Lasers.Where(laser => laser.Id != id)] }, id)),
            ThingKind.MovingLight => new Edit(WithoutLinked(level with { MovingLights = [.. level.MovingLights.Where(light => light.Id != id)] }, id)),
            ThingKind.Ladder => new Edit(level with { Ladders = [.. level.Ladders.Where(ladder => ladder.Id != id)] }),
            _ => new Edit(level, "That can't be deleted."),
        };
    }

    /// <summary>
    /// Renames a room, and every mention of it: its portals, and whatever stands in it. Refused if the name
    /// is taken or empty.
    /// </summary>
    public static Edit RenameRoom(LevelDef level, string roomId, string newId)
    {
        if (RoomIndex(level, roomId) < 0 || string.IsNullOrWhiteSpace(newId))
        {
            return new Edit(level, "A room needs a name.");
        }

        if (newId == roomId)
        {
            return new Edit(level);
        }

        if (RoomIndex(level, newId) >= 0)
        {
            return new Edit(level, $"There is already a room called '{newId}'.");
        }

        string As(string room) => room == roomId ? newId : room;
        return new Edit(level with
        {
            Rooms = [.. level.Rooms.Select(room => room.Id == roomId ? room with { Id = newId } : room)],
            Portals = [.. level.Portals.Select(portal => portal with { RoomA = As(portal.RoomA), RoomB = As(portal.RoomB) })],
            Props = [.. level.Props.Select(prop => prop with { Room = As(prop.Room) })],
            Pads = [.. level.Pads.Select(pad => pad with { Room = As(pad.Room) })],
            Lamps = [.. level.Lamps.Select(lamp => lamp with { Room = As(lamp.Room) })],
            Figures = [.. level.Figures.Select(figure => figure with { Room = As(figure.Room) })],
            Devices = [.. level.Devices.Select(device => device with { Room = As(device.Room) })],
            Items = [.. level.Items.Select(item => item with { Room = As(item.Room) })],
            Buttons = [.. level.Buttons.Select(button => button with { Room = As(button.Room) })],
            Lasers = [.. level.Lasers.Select(laser => laser with { Room = As(laser.Room) })],
            MovingLights = [.. level.MovingLights.Select(light => light with { Room = As(light.Room) })],
            Ladders = [.. level.Ladders.Select(ladder => ladder with { Room = As(ladder.Room) })],
        });
    }

    /// <summary>Adds a pad to the end of a guard's patrol, or takes his patrol away (null).</summary>
    public static Edit SetPatrol(LevelDef level, string guardId, IReadOnlyList<string>? pads)
    {
        if (pads is not null && pads.FirstOrDefault(pad => level.Pads.All(known => known.Id != pad)) is string missing)
        {
            return new Edit(level, $"There is no pad '{missing}' to walk to.");
        }

        return ChangeFigure(level, guardId, figure => figure.Guard is null ? figure : figure with { Guard = figure.Guard with { Route = pads is null ? null : [.. pads] } });
    }

    /// <summary>Links a device to another thing by name (a breaker to a camera, a terminal to a beam), or unlinks it if it is linked.</summary>
    public static Edit ToggleLink(LevelDef level, string deviceId, string targetId)
    {
        bool known = level.Devices.Any(device => device.Id == targetId) || level.Lasers.Any(laser => laser.Id == targetId)
            || level.MovingLights.Any(light => light.Id == targetId);
        if (!known || deviceId == targetId)
        {
            return new Edit(level, $"'{targetId}' is not something a device can be linked to.");
        }

        return ChangeDevice(level, deviceId, device => device with
        {
            Links = device.Links.Contains(targetId) ? [.. device.Links.Where(link => link != targetId)] : [.. device.Links, targetId],
        });
    }

    /// <summary>Adds a thing at a point: gives it a name if it has none, and the room it is in if it names none.</summary>
    private static Edit Place(LevelDef level, ThingKind kind, string givenId, Vector3 at, string givenRoom, Func<string, string, LevelDef> add)
    {
        string? room = string.IsNullOrEmpty(givenRoom) ? RoomAt(level, at) : givenRoom;
        if (room is null || RoomIndex(level, room) < 0)
        {
            return new Edit(level, $"A {kind.ToString().ToLowerInvariant()} must be put in a room; there is none there.");
        }

        string id = FreshOrGiven(level, kind, givenId, out string? clash);
        return clash is not null ? new Edit(level, clash) : new Edit(add(id, room), Made: [id]);
    }

    private static string FreshOrGiven(LevelDef level, ThingKind kind, string given, out string? clash)
    {
        clash = null;
        if (string.IsNullOrEmpty(given))
        {
            return NewId(level, kind);
        }

        if (Ids(level, kind).Contains(given))
        {
            clash = $"There is already a {kind.ToString().ToLowerInvariant()} called '{given}'.";
        }

        return given;
    }

    private static Edit Swap<T>(
        LevelDef level, IReadOnlyList<T> list, string id, Func<T, string> idOf, Func<T, T> change, Func<T, string, T> withId,
        Func<List<T>, LevelDef> put, string what)
    {
        List<T> changed = [.. list];
        int index = changed.FindIndex(thing => idOf(thing) == id);
        if (index < 0)
        {
            return new Edit(level, $"There is no {what} '{id}'.");
        }

        // A change never renames: names are what everything else refers to.
        changed[index] = withId(change(changed[index]), id);
        return new Edit(put(changed));
    }

    private static LevelDef MoveOne(LevelDef level, ThingRef thing, Vector3 by)
    {
        string id = thing.Id;
        Vector2 plan = new(by.X, by.Z);
        return thing.Kind switch
        {
            ThingKind.Prop => level with { Props = [.. level.Props.Select(prop => prop.Id == id ? prop with { Min = prop.Min + by, Max = prop.Max + by } : prop)] },
            ThingKind.Pad => level with { Pads = [.. level.Pads.Select(pad => pad.Id == id ? pad with { Position = pad.Position + by } : pad)] },
            ThingKind.Lamp => level with { Lamps = [.. level.Lamps.Select(lamp => lamp.Id == id ? lamp with { Position = lamp.Position + by } : lamp)] },
            ThingKind.Figure => level with { Figures = [.. level.Figures.Select(figure => figure.Id == id ? figure with { Position = figure.Position + by } : figure)] },
            ThingKind.Device => level with { Devices = [.. level.Devices.Select(device => device.Id == id ? device with { Position = device.Position + by } : device)] },
            ThingKind.Item => level with { Items = [.. level.Items.Select(item => item.Id == id ? item with { Position = item.Position + by } : item)] },
            ThingKind.Button => level with { Buttons = [.. level.Buttons.Select(button => button.Id == id ? button with { Position = button.Position + by } : button)] },
            ThingKind.Laser => level with { Lasers = [.. level.Lasers.Select(laser => laser.Id == id ? laser with { From = laser.From + by, To = laser.To + by } : laser)] },
            ThingKind.MovingLight => level with { MovingLights = [.. level.MovingLights.Select(light => light.Id == id ? light with { Position = light.Position + by } : light)] },
            ThingKind.Ladder => level with
            {
                Ladders = [.. level.Ladders.Select(ladder => ladder.Id == id
                    ? ladder with { A = ladder.A + plan, B = ladder.B + plan, BottomY = ladder.BottomY + by.Y, TopY = ladder.TopY + by.Y }
                    : ladder)],
            },
            _ => level,
        };
    }

    private static LevelDef SetRoom(LevelDef level, ThingRef thing, string room)
    {
        string id = thing.Id;
        return thing.Kind switch
        {
            ThingKind.Prop => level with { Props = [.. level.Props.Select(prop => prop.Id == id ? prop with { Room = room } : prop)] },
            ThingKind.Pad => level with { Pads = [.. level.Pads.Select(pad => pad.Id == id ? pad with { Room = room } : pad)] },
            ThingKind.Lamp => level with { Lamps = [.. level.Lamps.Select(lamp => lamp.Id == id ? lamp with { Room = room } : lamp)] },
            ThingKind.Figure => level with { Figures = [.. level.Figures.Select(figure => figure.Id == id ? figure with { Room = room } : figure)] },
            ThingKind.Device => level with { Devices = [.. level.Devices.Select(device => device.Id == id ? device with { Room = room } : device)] },
            ThingKind.Item => level with { Items = [.. level.Items.Select(item => item.Id == id ? item with { Room = room } : item)] },
            ThingKind.Button => level with { Buttons = [.. level.Buttons.Select(button => button.Id == id ? button with { Room = room } : button)] },
            ThingKind.Laser => level with { Lasers = [.. level.Lasers.Select(laser => laser.Id == id ? laser with { Room = room } : laser)] },
            ThingKind.MovingLight => level with { MovingLights = [.. level.MovingLights.Select(light => light.Id == id ? light with { Room = room } : light)] },
            _ => level,
        };
    }

    /// <summary>Everything that names a room as its own, moved with it.</summary>
    private static LevelDef MoveContents(LevelDef level, string roomId, Vector3 by)
    {
        Vector2 plan = new(by.X, by.Z);
        return level with
        {
            Props = [.. level.Props.Select(prop => prop.Room == roomId ? prop with { Min = prop.Min + by, Max = prop.Max + by } : prop)],
            Pads = [.. level.Pads.Select(pad => pad.Room == roomId ? pad with { Position = pad.Position + by } : pad)],
            Lamps = [.. level.Lamps.Select(lamp => lamp.Room == roomId ? lamp with { Position = lamp.Position + by } : lamp)],
            Figures = [.. level.Figures.Select(figure => figure.Room == roomId ? figure with { Position = figure.Position + by } : figure)],
            Devices = [.. level.Devices.Select(device => device.Room == roomId ? device with { Position = device.Position + by } : device)],
            Items = [.. level.Items.Select(item => item.Room == roomId ? item with { Position = item.Position + by } : item)],
            Buttons = [.. level.Buttons.Select(button => button.Room == roomId ? button with { Position = button.Position + by } : button)],
            Lasers = [.. level.Lasers.Select(laser => laser.Room == roomId ? laser with { From = laser.From + by, To = laser.To + by } : laser)],
            MovingLights = [.. level.MovingLights.Select(light => light.Room == roomId ? light with { Position = light.Position + by } : light)],
            Ladders =
            [
                .. level.Ladders.Select(ladder => ladder.Room == roomId
                    ? ladder with { A = ladder.A + plan, B = ladder.B + plan, BottomY = ladder.BottomY + by.Y, TopY = ladder.TopY + by.Y }
                    : ladder),
            ],
        };
    }

    /// <summary>Everything that names a room as its own, deleted with it, and their names taken out of what referred to them.</summary>
    private static LevelDef DeleteContents(LevelDef level, string roomId)
    {
        LevelDef without = level;
        foreach (string pad in level.Pads.Where(pad => pad.Room == roomId).Select(pad => pad.Id).ToList())
        {
            without = WithoutPad(without, pad);
        }

        foreach (string figure in level.Figures.Where(figure => figure.Room == roomId).Select(figure => figure.Id).ToList())
        {
            without = WithoutFigure(without, figure);
        }

        foreach (string linked in level.Devices.Where(device => device.Room == roomId).Select(device => device.Id)
            .Concat(level.Lasers.Where(laser => laser.Room == roomId).Select(laser => laser.Id))
            .Concat(level.MovingLights.Where(light => light.Room == roomId).Select(light => light.Id)).ToList())
        {
            without = WithoutLinked(without, linked);
        }

        return without with
        {
            Props = [.. without.Props.Where(prop => prop.Room != roomId)],
            Lamps = [.. without.Lamps.Where(lamp => lamp.Room != roomId)],
            Devices = [.. without.Devices.Where(device => device.Room != roomId)],
            Items = [.. without.Items.Where(item => item.Room != roomId)],
            Buttons = [.. without.Buttons.Where(button => button.Room != roomId)],
            Lasers = [.. without.Lasers.Where(laser => laser.Room != roomId)],
            MovingLights = [.. without.MovingLights.Where(light => light.Room != roomId)],
            Ladders = [.. without.Ladders.Where(ladder => ladder.Room != roomId)],
        };
    }

    private static LevelDef WithoutPad(LevelDef level, string padId) => level with
    {
        Pads = [.. level.Pads.Where(pad => pad.Id != padId)],
        Figures =
        [
            .. level.Figures.Select(figure => figure.Guard?.Route is string[] route && route.Contains(padId)
                ? figure with { Guard = figure.Guard with { Route = [.. route.Where(stop => stop != padId)] } }
                : figure),
        ],
    };

    private static LevelDef WithoutFigure(LevelDef level, string figureId) => level with
    {
        Figures =
        [
            .. level.Figures.Where(figure => figure.Id != figureId)
                .Select(figure => figure.Guard?.ChatsWith == figureId ? figure with { Guard = figure.Guard with { ChatsWith = null } } : figure),
        ],
    };

    private static LevelDef WithoutLinked(LevelDef level, string id) => level with
    {
        Devices = [.. level.Devices.Select(device => device.Links.Contains(id) ? device with { Links = [.. device.Links.Where(link => link != id)] } : device)],
    };
}
