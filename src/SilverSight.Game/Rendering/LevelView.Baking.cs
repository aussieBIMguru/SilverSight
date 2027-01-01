using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SilverSight.Engine.Rendering;
using SilverSight.Sim.World;

namespace SilverSight.Game.Rendering;

// A room's light is baked into its mesh, so it has to be built again whenever a lamp that reaches it changes. One lamp shot out is
// done there and then, or the dark would come late; a whole building's lamps, or a fire catching, are done behind the picture
// (BakeQueue).
public sealed partial class LevelView
{
    /// <summary>A room's meshes with their light in them, not yet on the graphics card.</summary>
    private sealed record BakedRoom(List<(string Texture, MeshBuilder Mesh)> Room, List<(string Texture, MeshBuilder Mesh)> Scenery);

    private readonly LightChanges _lightChanges;
    private BakeQueue<BakedRoom>? _bakes;

    private BakeQueue<BakedRoom> Bakes => _bakes ??= new BakeQueue<BakedRoom>(_level.Rooms.Count, Bake, Take);

    /// <summary>Works out a room's meshes and light. Only reads the level and its state, so any thread can do it.</summary>
    private BakedRoom Bake(int roomIndex)
    {
        Room room = _level.Rooms[roomIndex];
        RoomMeshes meshes = RoomMeshBuilder.Build(_level, _state, room);
        BakedRoom baked = new([], []);

        // Six triangles meet at most grid points; remember each point's light rather than cast its rays six times.
        Dictionary<(Vector3, Vector3), Color> remembered = [];
        Color LightAt(Vector3 position, Vector3 normal)
        {
            if (!remembered.TryGetValue((position, normal), out Color light))
            {
                light = LightSampler.At(_level, _state, position.ToNumerics(), normal.ToNumerics(), roomIndex).ToColour();
                remembered[(position, normal)] = light;
            }

            return light;
        }

        foreach ((string texture, MeshBuilder builder) in meshes.Lit)
        {
            builder.ApplyLighting(LightAt);
            baked.Room.Add((texture, builder));
        }

        foreach ((string texture, MeshBuilder builder) in meshes.Unlit)
        {
            baked.Room.Add((texture, builder));
        }

        // The room's scenery, kept apart: it is drawn whenever the outdoors is in view.
        foreach ((string texture, MeshBuilder builder) in RoomMeshBuilder.BuildScenery(_level, room))
        {
            // Scenery in a texture named as a glow is a lit window seen from outside: it shows at its
            // own brightness however dark the night round it.
            if (!texture.EndsWith(RoomMeshBuilder.GlowSuffix, StringComparison.OrdinalIgnoreCase))
            {
                builder.ApplyLighting(LightAt);
            }

            baked.Scenery.Add((texture, builder));
        }

        return baked;
    }

    /// <summary>Puts a baked room on the graphics card in place of what was there.</summary>
    private void Take(int roomIndex, BakedRoom baked)
    {
        void Put(List<(Texture2D Texture, Mesh Mesh)> place, List<(string Texture, MeshBuilder Mesh)> meshes)
        {
            foreach ((_, Mesh mesh) in place)
            {
                mesh.Dispose();
            }

            place.Clear();
            foreach ((string texture, MeshBuilder builder) in meshes)
            {
                place.Add((_textures.Get(texture), builder.Upload(_device)));
            }
        }

        Put(_rooms[roomIndex], baked.Room);
        Put(_scenery[roomIndex], baked.Scenery);
    }

    /// <summary>
    /// Builds a room's mesh again and bakes its light, there and then: at load, and whenever a lamp that reaches it breaks.
    /// </summary>
    public void RebuildRoom(int roomIndex) => Take(roomIndex, Bake(roomIndex));

    // Rooms whose baked light is out of date because a lamp that reached them has broken.
    private bool[] _stale = [];
    private bool _anyStale;

    /// <summary>
    /// Notes that a lamp has broken: every room its light reached needs baking again. Nothing is baked
    /// here; <see cref="RebuildBrokenLamps"/> does it once, however many lamps went in the same moment.
    /// </summary>
    public void NoteLampBroken(int lampIndex)
    {
        if (_stale.Length != _level.Rooms.Count)
        {
            _stale = new bool[_level.Rooms.Count];
        }

        _lightChanges.Seen(lampIndex);
        for (int i = 0; i < _level.Rooms.Count; i++)
        {
            if (_level.Rooms[i].LightSources.Contains(lampIndex))
            {
                _stale[i] = true;
                _anyStale = true;
            }
        }
    }

    /// <summary>Notes that a lamp has come on by itself, a fire catching say: the rooms it reaches are baked behind the picture.</summary>
    public void NoteLampLit(int lampIndex)
    {
        _lightChanges.Seen(lampIndex);
        for (int i = 0; i < _level.Rooms.Count; i++)
        {
            if (_level.Rooms[i].LightSources.Contains(lampIndex))
            {
                Bakes.Note(i);
            }
        }
    }

    /// <summary>
    /// Lights have been switched, in one room or a whole building: every room they reach is out of date, and no other. They are baked
    /// behind the picture, those in view first and all together, so that forty rooms at a blow don't hold it up.
    /// </summary>
    public void NotePowerSwitched() => _lightChanges.Find(Bakes.Note);

    /// <summary>
    /// Re-bakes each room noted by <see cref="NoteLampBroken"/> once, takes whatever has been baked behind the picture, and relights the
    /// doors if any room changed. Returns how many rooms did.
    /// </summary>
    public int RebuildBrokenLamps()
    {
        int changed = 0;
        for (int i = 0; _anyStale && i < _stale.Length; i++)
        {
            if (_stale[i])
            {
                _stale[i] = false;
                RebuildRoom(i);
                _bakes?.Forget(i);
                changed++;
            }
        }

        _anyStale = false;
        if (_bakes is { Busy: true })
        {
            changed += _bakes.Step(_portals.IsVisible);
        }

        if (changed > 0)
        {
            // Bodies on the floor keep the light they had; a lamp going out is when that has to be taken again.
            _figures.ForgetLight();
            foreach (DoorView door in _doors)
            {
                door.Relight(_level, _state);
            }
        }

        return changed;
    }

    /// <summary>Re-bakes every room a lamp's light reaches, and the doors in them, at once.</summary>
    public void RebuildForLamp(int lampIndex)
    {
        NoteLampBroken(lampIndex);
        RebuildBrokenLamps();
    }
}
