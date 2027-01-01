using SilverSight.Sim.World;

namespace SilverSight.Game.Rendering;

/// <summary>
/// Which rooms look different since the lamps were last looked at. When lights are switched, a room's own or a whole building's, only
/// those need baking again. (Every room in the level was, whatever had been switched: in CARRIER, putting the lights out in one room
/// baked 148, and the picture stuttered as they went off and again as they came on. Gavin, 1 Jan 2027.) It holds no device.
/// </summary>
public sealed class LightChanges
{
    private readonly Level _level;
    private readonly LevelState _state;
    private readonly bool[] _lit;
    private readonly float[] _share;
    private readonly bool[] _switched;

    /// <summary>Starts from how things are now.</summary>
    public LightChanges(Level level, LevelState state)
    {
        (_level, _state) = (level, state);
        _lit = [.. state.LampLit];
        _share = [.. state.AmbientShare];
        _switched = new bool[_lit.Length];
    }

    /// <summary>A lamp has been dealt with by itself: broken, or caught fire.</summary>
    public void Seen(int lamp) => _lit[lamp] = _state.LampLit[lamp];

    /// <summary>Notes each room whose own light, or that of a lamp that reaches it, is not what it was the last time this was asked.</summary>
    /// <param name="note">Told each of them.</param>
    public void Find(Action<int> note)
    {
        for (int lamp = 0; lamp < _lit.Length; lamp++)
        {
            _switched[lamp] = _lit[lamp] != _state.LampLit[lamp];
            _lit[lamp] = _state.LampLit[lamp];
        }

        for (int room = 0; room < _share.Length; room++)
        {
            bool changed = _share[room] != _state.AmbientShare[room];
            _share[room] = _state.AmbientShare[room];
            foreach (int lamp in _level.Rooms[room].LightSources)
            {
                changed |= _switched[lamp];
            }

            if (changed)
            {
                note(room);
            }
        }
    }
}
