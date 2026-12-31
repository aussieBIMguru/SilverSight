namespace SilverSight.Sim.World;

// Starting a level from one that is already built, so that a second level can be the same place later on
// (SIEGE is ARCHIVE's house, R41). What LevelCuts takes away is taken away first; the builder then adds.
public sealed partial class LevelBuilder
{
    /// <summary>
    /// Starts a level from everything in another: its rooms, openings, furniture, lamps, people and
    /// things. Its mission, its sky and what else belongs to the level as a whole are not brought along.
    /// </summary>
    /// <param name="id">The new level's id.</param>
    /// <param name="start">The level to start from. It is not changed.</param>
    public LevelBuilder(string id, LevelDef start)
        : this(id)
    {
        foreach (RoomDef room in start.Rooms)
        {
            Room(room);
        }

        foreach (PortalDef portal in start.Portals)
        {
            if (_rooms.ContainsKey(portal.RoomA) && _rooms.ContainsKey(portal.RoomB))
            {
                _portals.Add(portal);
            }
            else
            {
                _problems.Add($"Opening '{portal.Id}' joins a room the level does not have.");
            }
        }

        _props.AddRange(start.Props);
        _pads.AddRange(start.Pads);
        _ladders.AddRange(start.Ladders);
        _seats.AddRange(start.Seats);
        _lamps.AddRange(start.Lamps);
        _movingLights.AddRange(start.MovingLights);
        _figures.AddRange(start.Figures);
        _buttons.AddRange(start.Buttons);
        _devices.AddRange(start.Devices);
        _items.AddRange(start.Items);
        _lasers.AddRange(start.Lasers);
    }

    /// <summary>Adds a prop as it stands: one brought over from another level.</summary>
    public void Add(PropDef prop) => _props.Add(prop);

    /// <summary>What stands in a room so far: a copy, so that more may be added while going through it.</summary>
    public IReadOnlyList<PropDef> PropsOf(string room) => [.. _props.Where(prop => prop.Room == room)];

    /// <summary>Adds a hostage with a name, who goes to safety by themselves once freed (<see cref="HeldDef"/>).</summary>
    public void Held(string id, string room, System.Numerics.Vector3 position, float yawDegrees, string outfit, string? captor, HeldDef held) =>
        _figures.Add(new FigureDef(id, room, position, yawDegrees, "held", outfit) { Role = FigureRole.Hostage, Captor = captor, Follows = false, Held = held });

    /// <summary>Everywhere somebody stands, is sent, or fetches something from, so far: what nothing grown by rule is to be grown over.</summary>
    public IReadOnlyList<System.Numerics.Vector3> Standing => [.. _figures.Select(figure => figure.Position), .. _pads.Select(pad => pad.Position), .. _items.Select(item => item.Position), .. _devices.Select(device => device.Position)];

    /// <summary>Adds something to pick up as it stands.</summary>
    public void Add(ItemDef item) => _items.Add(item);

    /// <summary>Adds a lamp as it stands.</summary>
    public void Add(LampDef lamp) => _lamps.Add(lamp);
}
