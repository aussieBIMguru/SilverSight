using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Art;
using SilverSight.Sim.Actors;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Rendering;

/// <summary>Where the camera is and which way it looks.</summary>
/// <param name="Eye">Position.</param>
/// <param name="Yaw">Turn in radians; positive is left, 0 faces −Z.</param>
/// <param name="Pitch">Tilt in radians; positive is up.</param>
/// <param name="Room">The room the eye is in, or −1 outside the level.</param>
/// <param name="Roll">How far over on its side it is, in radians: half a turn is upside down (RESCUE).</param>
public readonly record struct CameraPose(N.Vector3 Eye, float Yaw, float Pitch, int Room, float Roll = 0f)
{
    /// <summary>Which way is up in the picture.</summary>
    public N.Vector3 Up
    {
        get
        {
            if (Roll == 0f)
            {
                return N.Vector3.UnitY;
            }

            N.Vector3 right = new(MathF.Cos(Yaw), 0f, -MathF.Sin(Yaw));
            N.Vector3 up = N.Vector3.Cross(right, Sim.Player.Spectator.Forward(Yaw, Pitch));
            return up * MathF.Cos(Roll) + right * MathF.Sin(Roll);
        }
    }
}

/// <summary>
/// Draws a level: builds each room's mesh from the level data with its light baked in, then each redraw
/// floods out from the camera's room through the portals in view and draws only those rooms, each with its
/// own fog. Doors are drawn where the sim says they are.
/// </summary>
public sealed class LevelView : IDisposable
{
    /// <summary>Vertical field of view in degrees. A first guess.</summary>
    public const float FieldOfViewDegrees = 60f;

    /// <summary>Nearest thing drawn, in metres: well inside the player's 0.3 m radius.</summary>
    public const float NearPlane = 0.05f;

    /// <summary>Farthest thing drawn. Fog hides the world long before this.</summary>
    public const float FarPlane = 400f;

    private readonly GraphicsDevice _device;
    private readonly WorldEffect _world;
    private readonly TextureSet _textures;
    private readonly Level _level;
    private readonly LevelState _state;
    private readonly SkyView _sky;
    private readonly FigureView _figures;
    private readonly BoundingFrustum _seen = new(Matrix.Identity);
    private readonly GearView _gear;
    private readonly ModelView _models;
    private readonly List<(Texture2D Texture, Mesh Mesh)>[] _rooms;
    private readonly List<(Texture2D Texture, Mesh Mesh)>[] _scenery;
    private readonly bool[] _sceneryDrawn;
    private readonly DoorView[] _doors;
    private readonly PortalView _portals = new();
    private readonly WaterView _water;

    /// <summary>Boards that show a clock and guns on mounts (R36), drawn with the gear; null for none. The presenter's.</summary>
    public SetPieceView? SetPieces { get; set; }

    /// <summary>Trip bombs and ropes (R40), if the presenter has given it one.</summary>
    public ArmouryView? Armoury { get; set; }

    /// <summary>Trains on their lines (R46); null for none.</summary>
    public TrainView? Trains { get; set; }

    /// <summary>Dogs (R49); null for none.</summary>
    public DogView? Dogs { get; set; }

    /// <summary>Helicopters that fight (R48); null for none.</summary>
    public HelicopterView? Helicopters { get; set; }

    /// <summary>Speedboats (R53); null for none.</summary>
    public SpeedboatView? Speedboats { get; set; }

    /// <summary>Snowmobiles (R54); null for none.</summary>
    public SnowmobileView? Snowmobiles { get; set; }

    /// <summary>How far down the player's goggles are, 0 to 1. Set before each draw.</summary>
    public float NightVision { get; set; }

    /// <summary>The height of a tide's water now; far below everything where there is none. Set before each draw.</summary>
    public float WaterY { get; set; } = float.MinValue;

    /// <summary>Builds every room's mesh.</summary>
    /// <param name="device">The graphics device.</param>
    /// <param name="worldEffect">The world shader, loaded from content.</param>
    /// <param name="level">The level to draw.</param>
    /// <param name="state">Its doors and lamps, read each redraw.</param>
    /// <param name="textures">Textures by name. The caller owns them.</param>
    public LevelView(GraphicsDevice device, Effect worldEffect, Level level, LevelState state, TextureSet textures)
    {
        _device = device;
        _world = new WorldEffect(worldEffect);
        _textures = textures;
        _level = level;
        _state = state;
        _sky = new SkyView(device, level.Def.Sky, textures)
        {
            WhiteoutColour = new Color((level.Def.Blizzard?.White ?? N.Vector3.One).ToXna()),
            Blast = level.Def.Mission?.Ramp is SilverSight.Sim.World.RampDef ramp ? new BlastView(device) { Lands = ramp.Lands.ToXna(), WaveSpeed = ramp.WaveSpeed } : null,
        };
        _figures = new FigureView(device, level, textures);
        _gear = new GearView(device, level, textures);
        _models = new ModelView(device, level, textures);
        _water = new WaterView(device, level, state, textures);

        // People and things out of doors are in the same weather as the ground they stand on.
        _figures.RoomFog = RoomFog;
        _gear.RoomFog = RoomFog;

        _rooms = new List<(Texture2D, Mesh)>[level.Rooms.Count];
        _scenery = new List<(Texture2D, Mesh)>[level.Rooms.Count];
        _sceneryDrawn = new bool[level.Rooms.Count];
        for (int i = 0; i < _rooms.Length; i++)
        {
            _rooms[i] = [];
            _scenery[i] = [];
            RebuildRoom(i);
        }

        _doors = new DoorView[level.Doors.Count];
        for (int i = 0; i < _doors.Length; i++)
        {
            _doors[i] = new DoorView(device, level, i, textures);
            _doors[i].Relight(level, state);
        }
    }

    /// <summary>Which rooms were in view at the last redraw.</summary>
    public PortalView Portals => _portals;

    /// <summary>The world shader, for things drawn after the level with the same settings (the gun in hand).</summary>
    public WorldEffect World => _world;

    /// <summary>Triangles drawn at the last redraw.</summary>
    public int TriangleCount { get; private set; }

    /// <summary>
    /// Of the triangles drawn at the last redraw, those of the sky and the rooms' own meshes (walls, floors,
    /// ceilings, and the box props baked in with them). The rest are figures, doors, devices and effects.
    /// </summary>
    public int FlatTriangleCount { get; private set; }

    /// <summary>Triangles in every room of the level.</summary>
    public int TotalTriangles => _rooms.Sum(room => room.Sum(draw => draw.Mesh.TriangleCount));

    /// <summary>The view matrix used at the last redraw.</summary>
    public Matrix View { get; private set; }

    /// <summary>The projection matrix used at the last redraw.</summary>
    public Matrix Projection { get; private set; }

    /// <summary>
    /// Builds a room's mesh again and bakes its light: at load, and whenever a lamp that reaches it breaks.
    /// </summary>
    public void RebuildRoom(int roomIndex)
    {
        foreach ((_, Mesh mesh) in _rooms[roomIndex])
        {
            mesh.Dispose();
        }

        _rooms[roomIndex].Clear();
        Room room = _level.Rooms[roomIndex];
        RoomMeshes meshes = RoomMeshBuilder.Build(_level, _state, room);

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
            _rooms[roomIndex].Add((_textures.Get(texture), builder.Upload(_device)));
        }

        foreach ((string texture, MeshBuilder builder) in meshes.Unlit)
        {
            _rooms[roomIndex].Add((_textures.Get(texture), builder.Upload(_device)));
        }

        // The room's scenery, kept apart: it is drawn whenever the outdoors is in view.
        foreach ((_, Mesh mesh) in _scenery[roomIndex])
        {
            mesh.Dispose();
        }

        _scenery[roomIndex].Clear();
        foreach ((string texture, MeshBuilder builder) in RoomMeshBuilder.BuildScenery(_level, room))
        {
            // Scenery in a texture named as a glow is a lit window seen from outside: it shows at its
            // own brightness however dark the night round it.
            if (!texture.EndsWith(RoomMeshBuilder.GlowSuffix, StringComparison.OrdinalIgnoreCase))
            {
                builder.ApplyLighting(LightAt);
            }

            _scenery[roomIndex].Add((_textures.Get(texture), builder.Upload(_device)));
        }
    }

    /// <summary>
    /// Leaves a bullet mark on a door's leaf, where the door is now. The mark is the door's from then on and
    /// moves with it.
    /// </summary>
    public void AddDoorMark(int door, N.Vector3 position, N.Vector3 normal, SurfaceKind kind)
    {
        if (door >= 0 && door < _doors.Length)
        {
            _doors[door].AddMark(position.ToXna(), normal.ToXna(), _state.DoorOpen[door], kind);
        }
    }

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

        for (int i = 0; i < _level.Rooms.Count; i++)
        {
            if (_level.Rooms[i].LightSources.Contains(lampIndex))
            {
                _stale[i] = true;
                _anyStale = true;
            }
        }
    }

    /// <summary>
    /// A whole building's power has gone or come back: every room's light is out of date. Those in view are
    /// baked at once and the rest a few a frame (<see cref="RoomsAFrame"/>), so that forty rooms at a blow
    /// don't hold the picture up.
    /// </summary>
    public void NotePowerSwitched()
    {
        _stale = new bool[_level.Rooms.Count];
        Array.Fill(_stale, true);
        _anyStale = _spread = true;
    }

    // True while a power cut's rooms are being baked a few a frame.
    private bool _spread;

    /// <summary>Rooms out of view baked again in one frame after a power cut.</summary>
    public const int RoomsAFrame = 2;

    /// <summary>
    /// Re-bakes each room noted by <see cref="NoteLampBroken"/> once, and the doors. Returns how many rooms
    /// it baked.
    /// </summary>
    public int RebuildBrokenLamps()
    {
        if (!_anyStale)
        {
            return 0;
        }

        // Bodies on the floor keep the light they had; a lamp going out is when that has to be taken again.
        _figures.ForgetLight();
        int baked = 0;
        int unseen = 0;
        bool left = false;
        for (int i = 0; i < _stale.Length; i++)
        {
            if (_stale[i] && _spread && !_portals.IsVisible(i) && ++unseen > RoomsAFrame)
            {
                left = true;
            }
            else if (_stale[i])
            {
                _stale[i] = false;
                RebuildRoom(i);
                baked++;
            }
        }

        foreach (DoorView door in _doors)
        {
            door.Relight(_level, _state);
        }

        _anyStale = _spread = left;
        return baked;
    }

    /// <summary>Re-bakes every room a lamp's light reaches, and the doors in them, at once.</summary>
    public void RebuildForLamp(int lampIndex)
    {
        NoteLampBroken(lampIndex);
        RebuildBrokenLamps();
    }

    /// <summary>Draws the level into the low-res target. Leaves the target open; call <see cref="RetroTarget.End"/> after any overlays.</summary>
    /// <param name="target">The low-res target.</param>
    /// <param name="camera">Where the camera is.</param>
    /// <param name="look">Picture switches.</param>
    /// <param name="lights">The moving lights and flashes.</param>
    /// <param name="simSeconds">Sim time, which sets where the moving lights point.</param>
    /// <param name="figures">The figures' state in the sim.</param>
    /// <param name="effects">Bullet marks to draw with the world.</param>
    /// <param name="fieldOfViewDegrees">Vertical field of view: narrower while aiming.</param>
    /// <param name="guards">The guards, for the guns they have dropped; null draws none.</param>
    /// <param name="gear">Devices and items, with the glass; null draws none.</param>
    /// <param name="thrown">Knives and grenades in the air or lying about; null draws none.</param>
    /// <param name="carried">The player's guns: a gun left in the level that they already carry is drawn as its ammunition.</param>
    public void Draw(
        RetroTarget target, CameraPose camera, WorldLook look, DynamicLights lights, double simSeconds,
        Figures figures, EffectsView effects, float fieldOfViewDegrees = FieldOfViewDegrees, Guards? guards = null,
        SilverSight.Sim.Gear.Devices? gear = null, IReadOnlyList<SilverSight.Sim.ThrownThing>? thrown = null,
        SilverSight.Sim.Weapons.PlayerWeapons? carried = null)
    {
        Span<ShaderLight> reaching = stackalloc ShaderLight[WorldEffect.MaxLights];
        N.Vector3 forward = Sim.Player.Spectator.Forward(camera.Yaw, camera.Pitch);
        N.Matrix4x4 view = N.Matrix4x4.CreateLookAt(camera.Eye, camera.Eye + forward, camera.Up);
        N.Matrix4x4 projection = N.Matrix4x4.CreatePerspectiveFieldOfView(
            MathHelper.ToRadians(Math.Clamp(fieldOfViewDegrees, 2f, 120f)), target.Aspect, NearPlane, FarPlane);
        View = view.ToXna();
        Projection = projection.ToXna();

        _portals.Flood(_level, _state, camera.Eye, camera.Room, view * projection);

        Fog eyeFog = camera.Room >= 0
            ? Murky(_level.Rooms[camera.Room].Def.Fog.ToFog(), camera.Room)
            : new Fog(_level.Def.Sky.Horizon.ToColour(), 20f, 120f);
        target.Begin(eyeFog.Colour);
        _world.SetCamera(View, Projection);
        _world.SetLook(look);
        _world.SetNightVision(NightVision, (float)(simSeconds * 7.3 % 1.0));
        _world.SetWorld(Matrix.Identity);
        _world.SetTint(Vector3.One);

        int triangles = 0;
        _world.SetLights([]);
        _world.SetFacingLight(Vector3.Up, 0f);
        if (_portals.SeesSky)
        {
            float drift = _level.Def.Passing is not null ? (float)(_state.LandTravelled % 1024.0) : 0f;
            _sky.Draw(_world, camera.Eye.ToXna(), look, OutdoorFog(eyeFog), drift, SkyFlash, Whiteout, simSeconds);
            triangles += _sky.TriangleCount;
        }

        // By index: the list is seen through an interface, and a foreach over it would allocate every redraw.
        IReadOnlyList<int> visible = _portals.Visible;
        Array.Clear(_sceneryDrawn);
        for (int v = 0; v < visible.Count; v++)
        {
            int roomIndex = visible[v];
            _world.SetFog(FogOf(roomIndex));
            _world.SetLights(reaching[..lights.Gather(_level, simSeconds, roomIndex, reaching)]);
            // A floor that is water runs: its texture, and nothing else's, is slid along.
            RoomDef def = _level.Rooms[roomIndex].Def;
            Texture2D? running = def.FloorFlow != N.Vector2.Zero ? _textures.Get(def.Look.Floor) : null;
            foreach ((Texture2D texture, Mesh mesh) in _rooms[roomIndex])
            {
                bool runs = ReferenceEquals(texture, running);
                if (runs)
                {
                    _world.SetScroll(WaterFlow.Scroll(def.FloorFlow, simSeconds, def.TextureMetres));
                }

                _world.SetTexture(texture);
                _world.Draw(_device, mesh);
                triangles += mesh.TriangleCount;
                if (runs)
                {
                    _world.SetScroll(Vector2.Zero);
                }
            }

            triangles += _water.Draw(_world, _device, roomIndex, WaterY, simSeconds);

            // Scenery listed under a room with a roof over it is part of that room: a rug, a picture,
            // a curtain. It is drawn with the room, in the room's own light and fog. (It used to be
            // drawn only when the sky was in view, so indoors it was not there at all until a window
            // came into view, and then unlit: SAFEHOUSE's first review found the flats bare.)
            _sceneryDrawn[roomIndex] = !_level.Rooms[roomIndex].Def.OpenSky;
            if (_sceneryDrawn[roomIndex])
            {
                foreach ((Texture2D texture, Mesh mesh) in _scenery[roomIndex])
                {
                    _world.SetTexture(texture);
                    _world.Draw(_device, mesh);
                    triangles += mesh.TriangleCount;
                }
            }
        }

        // Scenery stands outside the rooms and is seen from any of them that is open to the sky: drawn
        // whenever the outdoors is in view, whichever room it was listed under.
        if (_portals.SeesSky)
        {
            _world.SetFog(OutdoorFog(eyeFog));
            _world.SetLights([]);
            for (int room = 0; room < _scenery.Length; room++)
            {
                // Scenery that belonged to a carriage left behind went with it; what has been drawn
                // with its own room this time is not drawn twice.
                if (_state.RoomGone[room] || _sceneryDrawn[room] || _level.Rooms[room].Def.SceneryInside)
                {
                    continue;
                }

                foreach ((Texture2D texture, Mesh mesh) in _scenery[room])
                {
                    _world.SetTexture(texture);
                    _world.Draw(_device, mesh);
                    triangles += mesh.TriangleCount;
                }
            }
        }

        // What was uncoupled and left behind: still there for a while, falling back along the line until
        // the dark has it (Gavin, 24 Dec 2026: "it should slowly move away until out of sight").
        if (_portals.SeesSky && _state.LeftBehindMetres > 0f && _state.LeftBehindMetres < LeftBehindSeenMetres)
        {
            _world.SetWorld(Matrix.CreateTranslation(_state.LeftBehindMetres, 0f, 0f));
            _world.SetFog(OutdoorFog(eyeFog));
            _world.SetLights([]);
            for (int room = 0; room < _rooms.Length; room++)
            {
                if (!_state.RoomGone[room])
                {
                    continue;
                }

                foreach ((Texture2D texture, Mesh mesh) in _rooms[room])
                {
                    _world.SetTexture(texture);
                    _world.Draw(_device, mesh);
                    triangles += mesh.TriangleCount;
                }

                foreach ((Texture2D texture, Mesh mesh) in _scenery[room])
                {
                    _world.SetTexture(texture);
                    _world.Draw(_device, mesh);
                    triangles += mesh.TriangleCount;
                }
            }

            _world.SetWorld(Matrix.Identity);
        }

        // So far the sky and the rooms: flat surfaces split only to carry light, counted apart (ENGINE §4).
        FlatTriangleCount = triangles;

        // Bullet marks, with the fog of the room the eye is in: they are only seen up close.
        _world.SetLights([]);
        _world.SetFog(eyeFog);
        triangles += effects.DrawMarks(_device, _world);

        _seen.Matrix = View * Projection;
        triangles += _figures.Draw(_device, _world, _level, _state, _portals, lights, simSeconds, figures, camera.Eye, _seen,
            magnified: MathF.Tan(MathHelper.ToRadians(FieldOfViewDegrees) / 2f) / MathF.Tan(MathHelper.ToRadians(Math.Clamp(fieldOfViewDegrees, 2f, 120f)) / 2f));

        // Guns lying on the floor, each lit by the floor it lies on.
        if (guards is not null)
        {
            foreach (LooseGun gun in guards.LooseGuns)
            {
                int room = gun.There ? _level.FindRoom(gun.Position + N.Vector3.UnitY * 0.2f) : -1;
                if (room >= 0 && _portals.IsVisible(room))
                {
                    _world.SetFog(RoomFog(room));
                    N.Vector3 light = LightSampler.At(_level, _state, gun.Position + N.Vector3.UnitY * 0.1f, N.Vector3.UnitY, room);
                    triangles += _figures.DrawLooseGun(_device, _world, gun.GunId, gun.Position, gun.Yaw, light);
                }
            }
        }

        if (thrown is not null)
        {
            triangles += _gear.DrawThrown(_device, _world, _level, _state, _portals, thrown, simSeconds);
        }

        if (gear is not null)
        {
            triangles += _gear.Draw(_device, _world, _level, _state, _portals, gear, simSeconds, carried);
        }

        triangles += _models.Draw(_device, _world, _level, _state, _portals, _seen, RoomFog);
        triangles += SetPieces?.Draw(_device, _world, _level, _state, _portals, RoomFog) ?? 0;
        triangles += Armoury?.Draw(_device, _world, _level, _state, _portals, RoomFog, simSeconds) ?? 0;
        triangles += Helicopters?.Draw(_device, _world, _level, _portals, eyeFog, camera.Eye, simSeconds) ?? 0;
        triangles += Speedboats?.Draw(_device, _world, _portals, eyeFog, camera.Eye, simSeconds) ?? 0;
        triangles += Snowmobiles?.Draw(_device, _world, _level, _state, _portals, RoomFog, camera.Eye, simSeconds) ?? 0;
        triangles += Dogs?.Draw(_device, _world, _level, _state, _portals, RoomFog, simSeconds) ?? 0;
        triangles += Trains?.Draw(_device, _world, _level, _state, _portals, RoomFog, camera.Eye) ?? 0;

        if (guards is not null)
        {
            triangles += _gear.DrawAlarmButtons(_device, _world, _level, _state, _portals, guards);
        }

        foreach (DoorView door in _doors)
        {
            Portal portal = _level.Portals[_level.Doors[door.Index]];
            if (!_portals.IsVisible(portal.RoomA) && !_portals.IsVisible(portal.RoomB))
            {
                continue;
            }

            _world.SetFog(RoomFog(portal.RoomA));
            _world.SetLights(reaching[..lights.Gather(_level, simSeconds, portal.RoomA, reaching)]);
            triangles += door.Draw(_device, _world, _state.DoorOpen[door.Index], camera.Eye.ToXna());
        }

        // Fire and smoke last: they cover what is behind them and write no depth.
        _world.SetLights([]);
        _world.SetFog(eyeFog);
        N.Vector3 eyeRight = Sim.Player.Spectator.Right(camera.Yaw);
        triangles += effects.DrawPuffs(_device, _world, eyeRight.ToXna(), N.Vector3.Cross(eyeRight, forward).ToXna());
        triangles += effects.DrawMist(_device, _world, _level.Def.Mists, simSeconds, camera.Eye, eyeRight.ToXna(), N.Vector3.Cross(eyeRight, forward).ToXna());

        _world.SetWorld(Matrix.Identity);
        _world.SetTint(Vector3.One);
        TriangleCount = triangles;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (List<(Texture2D Texture, Mesh Mesh)> room in _rooms)
        {
            foreach ((_, Mesh mesh) in room)
            {
                mesh.Dispose();
            }
        }

        foreach (List<(Texture2D Texture, Mesh Mesh)> room in _scenery)
        {
            foreach ((_, Mesh mesh) in room)
            {
                mesh.Dispose();
            }
        }

        foreach (DoorView door in _doors)
        {
            door.Dispose();
        }

        _sky.Dispose();
        _water.Dispose();
        _figures.Dispose();
        _gear.Dispose();
        _models.Dispose();
    }

    /// <summary>Colour of a room full of steam, and how close it closes in, in metres.</summary>
    private static readonly Color SteamColour = new(150, 156, 160);

    private const float SteamEnd = 3.2f, SteamClearSeconds = 4f;

    /// <summary>How far behind what was uncoupled is still drawn, in metres: beyond the outdoor fog.</summary>
    public const float LeftBehindSeenMetres = 170f;

    /// <summary>A room's fog: its own, or steam if the kettle has been let off in it, thinning over its last seconds.</summary>
    private Fog FogOf(int room)
    {
        Fog own = _level.Rooms[room].Def.Fog.ToFog();
        return Murky(_level.Rooms[room].Def.OpenSky ? Lit(own) : Whitened(own, WhiteTo(_level, _portals, room, Whiteout)), room);
    }

    /// <summary>
    /// How much of a whiteout lies between the eye and a room: all of it to any room out of doors, and all of it to an indoor one seen from or
    /// across there. A lit doorway stood out clear through ESCAPE's until this was so. From indoors, the rooms round you have none. Pure.
    /// </summary>
    public static float WhiteTo(Level level, PortalView inView, int room, float whiteout) =>
        level.Rooms[room].Def.OpenSky || inView.SeenAcrossOpenSky(room) ? whiteout : 0f;

    /// <summary>A room's fog with any steam in it, and any smoke in it or on the way to it.</summary>
    private Fog Murky(Fog own, int room) =>
        Smoked(Filled(Filled(own, SteamColour, SteamEnd, _state.Steam[room]), GasColour, GasEnd, _state.Gas[room] * SteamClearSeconds), MathF.Max(_state.Smoke[room], _portals.VeilOver(room)));

    /// <summary>What comes out of a broken tank (FORTRESS): green, and close. First guesses.</summary>
    private static readonly Color GasColour = new(70, 168, 62);

    private const float GasEnd = 3f;

    /// <summary>
    /// A room's fog with a smoke bomb's smoke in it. It thins by how thick it is and not by how far one can
    /// see, so that it lifts little by little: halfway through its going, one sees twice as far, not halfway to the horizon.
    /// </summary>
    private static Fog Smoked(Fog own, float secondsLeft)
    {
        float thick = Math.Clamp(secondsLeft / SilverSight.Sim.GameSim.SmokeFadeSeconds, 0f, 1f);
        return thick <= 0f
            ? own
            : new Fog(Color.Lerp(own.Colour, SmokeColour, thick), MathHelper.Lerp(own.Start, 0.2f, thick), 1f / MathHelper.Lerp(1f / own.End, 1f / SmokeEnd, thick));
    }

    /// <summary>A smoke bomb's smoke: darker than steam and closer still. First guesses.</summary>
    private static readonly Color SmokeColour = new(92, 94, 98);

    // It was 2.4 m: "pretty intense" (Gavin, R40). A little more than arm's length on, so that you can feel your way.
    private const float SmokeEnd = 3.4f;

    /// <summary>A room's fog with something let off in it, thinning over the last seconds of it.</summary>
    private static Fog Filled(Fog own, Color colour, float end, float secondsLeft)
    {
        float thick = Math.Clamp(secondsLeft / SteamClearSeconds, 0f, 1f);
        return thick <= 0f ? own : new Fog(Color.Lerp(own.Colour, colour, thick), MathHelper.Lerp(own.Start, 0.2f, thick), MathHelper.Lerp(own.End, end, thick));
    }

    /// <summary>The fog of the first open-sky room in view, for the sea.</summary>
    private Fog OutdoorFog(Fog fallback)
    {
        IReadOnlyList<int> visible = _portals.Visible;
        for (int v = 0; v < visible.Count; v++)
        {
            if (_level.Rooms[visible[v]].Def.OpenSky)
            {
                return Lit(_level.Rooms[visible[v]].Def.Fog.ToFog());
            }
        }

        return fallback;
    }

    /// <summary>
    /// How brightly lightning lights the sky just now, 0 to 1: set before each draw. The sky takes its
    /// colour, and so does the murk out of doors, so that far things stand out black against it.
    /// </summary>
    public float SkyFlash { get; set; }

    /// <summary>Seconds since what the last count was to came down (HAVEN), below 0 until it does, or null: set before each draw.</summary>
    public float? SinceBlast
    {
        get => _sky.Blast?.Since;
        set
        {
            if (_sky.Blast is BlastView blast)
            {
                blast.Since = value;
            }
        }
    }

    /// <inheritdoc cref="GearView.WithTheEye"/>
    public N.Vector3 WithTheEye
    {
        get => _gear.WithTheEye;
        set => _gear.WithTheEye = value;
    }

    /// <summary>How much of the outdoor fog's colour a full flash replaces with the lightning's, 0 to 1. A first guess.</summary>
    public const float LightningFogAmount = 0.55f;

    /// <summary>
    /// How far a blizzard has closed in just now, 0 to 1: set before each draw. Out of doors the fog
    /// turns to the snow's colour and comes in to a few metres; the sky goes with it.
    /// </summary>
    public float Whiteout { get; set; }

    /// <summary>Where the outdoor fog starts and ends at the full of a whiteout, in metres. First guesses.</summary>
    public const float WhiteoutFogStart = 0.5f, WhiteoutFogEnd = 9f;

    /// <summary>
    /// A room's fog as it is just now, for the people and things in it: the same as its walls have. (Until
    /// R40 it left out steam, and men stood plain to see in a room full of it.)
    /// </summary>
    private Fog RoomFog(int room) => FogOf(room);

    /// <summary>A fog with this much of a whiteout in it.</summary>
    private Fog Whitened(Fog fog, float white) => white <= 0f
        ? fog
        : new Fog(Color.Lerp(fog.Colour, _sky.WhiteoutColour, white), MathHelper.Lerp(fog.Start, WhiteoutFogStart, white), MathHelper.Lerp(fog.End, WhiteoutFogEnd, white));

    private Fog Lit(Fog fog)
    {
        fog = Whitened(fog, Whiteout);
        return SkyFlash <= 0f
            ? fog
            : new Fog(Color.Lerp(fog.Colour, SkyView.LightningColour, SkyFlash * LightningFogAmount), fog.Start, fog.End);
    }
}
