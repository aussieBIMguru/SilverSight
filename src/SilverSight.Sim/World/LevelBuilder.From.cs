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

    /// <summary>Adds a lamp as it stands.</summary>
    public void Add(LampDef lamp) => _lamps.Add(lamp);
}
