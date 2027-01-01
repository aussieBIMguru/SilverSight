using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Art;
using SilverSight.Sim;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Rendering;

/// <summary>
/// Draws what R36 added to a mission (all of it a few boxes): boards on the walls that show a clock as
/// lit digits (<see cref="ClockBoardDef"/>), guns on mounts (<see cref="TurretDef"/>), and the flames of
/// a floor that burns (<see cref="FireDef"/>). What each shows is read from the sim before every redraw
/// (<see cref="Read"/>) into storage set aside once, so a board cannot show anything but the clock.
/// </summary>
public sealed class SetPieceView : IDisposable
{
    /// <summary>Which of a digit's seven bars are lit, for 0 to 9: top, top right, bottom right, bottom, bottom left, top left, middle.</summary>
    public static readonly byte[] Bars = [0b0111111, 0b0000110, 0b1011011, 0b1001111, 0b1100110, 0b1101101, 0b1111101, 0b0000111, 0b1111111, 0b1101111];

    /// <summary>The colour of a board's digits while its clock runs, once it has stopped, and of a bar that is not lit.</summary>
    public static readonly Vector3 Running = new(2.3f, 0.22f, 0.12f), Settled = new(0.3f, 1.9f, 0.5f), Unlit = new(0.13f, 0.035f, 0.03f);

    /// <summary>Flames a second from each square metre of burning floor, and the most from one patch. First guesses.</summary>
    public const float FlamesASecondAMetre = 2.2f, MostFlamesASecond = 22f;

    private readonly Mesh _box;
    private readonly Texture2D _plain, _dark;
    private readonly Mesh _screen;
    private readonly LiveScreenDef[] _screens;
    private readonly int[] _screenRooms, _panes;
    private readonly bool[] _unpowered;
    private readonly ClockBoardDef[] _boards;
    private readonly TurretDef[] _turrets;
    private readonly FireDef[] _burning, _fires;
    private readonly int[] _boardRooms, _turretRooms;
    private readonly BoardReading[] _readings;
    private readonly (float Yaw, float Pitch)[] _aims;
    private readonly float[] _flameDue;
    private uint _seed = 0x51ED270B;

    /// <summary>Builds it for a level. A level with none of these draws nothing.</summary>
    public SetPieceView(GraphicsDevice device, Level level, TextureSet textures)
    {
        _box = new MeshBuilder().AddBox(new Vector3(-0.5f), new Vector3(0.5f), Color.White, 1f).Upload(device);
        _screen = ScreenFace(device);
        _screens = level.Def.Feed?.Screens ?? [];
        _screenGlow = level.Def.Feed?.Glow ?? 1f;
        _screenRooms = [.. _screens.Select(screen => level.RoomIndex(screen.Room))];
        _panes = [.. _screens.Select(screen => Enumerable.Range(0, level.Props.Count).Where(i => level.Props[i].Def.Id == screen.Pane).DefaultIfEmpty(-1).First())];
        _unpowered = new bool[_screens.Length];
        _plain = textures.Get("gun_steel");
        _dark = textures.Get("gun_black");
        _boards = level.Def.Mission?.Boards ?? [];
        _turrets = level.Def.Mission?.Turrets ?? [];
        _burning = level.Def.Mission?.Fires ?? [];
        _fires = [.. _burning, .. level.Def.Mission?.Destruct?.Fires ?? []];
        _boardRooms = [.. _boards.Select(board => level.RoomIndex(board.Room))];
        _turretRooms = [.. _turrets.Select(turret => level.RoomIndex(turret.Room))];
        _readings = new BoardReading[_boards.Length];
        _aims = new (float, float)[_turrets.Length];
        _flameDue = new float[_fires.Length];
        _droneGuns = new DroneGunView(device, level, textures);
        _grapples = new GrappleView(device, level, textures);
    }

    private readonly DroneGunView _droneGuns;
    private readonly GrappleView _grapples;

    /// <summary>What the live screens show (<see cref="LiveFeedDef"/>); null and they are dark, as they are in their own picture.</summary>
    public Texture2D? Feed { get; set; }

    private readonly float _screenGlow;

    /// <summary>Whether any live screen hangs in a room in view.</summary>
    public bool ScreenInView(PortalView inView)
    {
        for (int i = 0; i < _screenRooms.Length; i++)
        {
            if (_screenRooms[i] >= 0 && inView.IsVisible(_screenRooms[i]))
            {
                return true;
            }
        }

        return false;
    }

    // One face a metre square looking along +Z, with the whole of its picture on it once.
    private static Mesh ScreenFace(GraphicsDevice device)
    {
        static VertexPositionColorTexture At(float x, float y) => new(new Vector3(x, y, 0f), Color.White, new Vector2(x + 0.5f, 0.5f - y));
        VertexPositionColorTexture a = At(-0.5f, 0.5f), b = At(-0.5f, -0.5f), c = At(0.5f, -0.5f), d = At(0.5f, 0.5f);
        return new Mesh(device, [a, b, c, a, c, d]);
    }

    private int DrawScreen(GraphicsDevice device, WorldEffect world, LiveScreenDef screen, bool dead)
    {
        Texture2D? feed = dead ? null : Feed;
        float height = screen.Width * 9f / 16f;
        Matrix placed = Matrix.CreateRotationY(MathF.Atan2(screen.Faces.X, screen.Faces.Y)) * Matrix.CreateTranslation(screen.Centre.ToXna());
        int triangles = Draw(device, world, _dark, Matrix.CreateScale(screen.Width + 0.16f, height + 0.16f, 0.06f) * placed, new Vector3(0.3f));
        world.SetWorld(Matrix.CreateScale(screen.Width, height, 1f) * Matrix.CreateTranslation(0f, 0f, 0.04f) * placed);
        world.SetTexture(feed ?? _dark);
        world.SetTint(new Vector3(feed is null ? 0.2f : _screenGlow));
        world.Draw(device, _screen);
        return triangles + _screen.TriangleCount;
    }

    /// <summary>Takes from the sim what each board reads and where each gun points. Called before every redraw.</summary>
    public void Read(GameSim sim)
    {
        _droneGuns.Read(sim);
        _grapples.Read(sim);
        for (int i = 0; i < _screens.Length; i++)
        {
            _unpowered[i] = _screens[i].DiesWith is string cut && sim.PowerIsOff(cut);
        }

        for (int i = 0; i < _boards.Length; i++)
        {
            _readings[i] = sim.BoardShows(i);
        }

        for (int i = 0; i < _turrets.Length && i < sim.Turrets.Count; i++)
        {
            _aims[i] = (sim.Turrets[i].Yaw, sim.Turrets[i].Pitch);
        }
    }

    /// <summary>One frame of what animates: flames off whatever floor is burning.</summary>
    public void Update(GameSim sim, EffectsView effects, float frameSeconds)
    {
        _droneGuns.Update(frameSeconds);

        // What burns from the start is first in the list; the rest waits for the place to come apart.
        int alight = sim.DestructRunning ? _fires.Length : _burning.Length;
        for (int i = 0; i < alight; i++)
        {
            float[] box = _fires[i].Box;
            if (box.Length != 4 || (i >= _burning.Length && !sim.FireIsLit(i - _burning.Length)))
            {
                continue;
            }

            float rate = MathF.Min(MostFlamesASecond, (box[2] - box[0]) * (box[3] - box[1]) * FlamesASecondAMetre);
            _flameDue[i] -= frameSeconds;
            while (_flameDue[i] <= 0f && rate > 0f)
            {
                _flameDue[i] += 1f / rate;
                effects.AddFlame(new N.Vector3(box[0] + (box[2] - box[0]) * Chance(), _fires[i].Y + 0.15f, box[1] + (box[3] - box[1]) * Chance()), 0.7f + 0.6f * Chance());
            }
        }
    }

    /// <summary>Draws the boards and guns in the rooms in view. Returns the triangles drawn.</summary>
    public int Draw(GraphicsDevice device, WorldEffect world, Level level, LevelState state, PortalView inView, Func<int, Fog> fogOf)
    {
        int triangles = _droneGuns.Draw(device, world, level, state, inView, fogOf) + _grapples.Draw(device, world, inView, fogOf);
        if (_boards.Length + _turrets.Length + _screens.Length == 0)
        {
            return triangles;
        }

        world.SetFacingLight(Vector3.Up, 0f);
        for (int i = 0; i < _boards.Length; i++)
        {
            int room = _boardRooms[i];
            if (room >= 0 && inView.IsVisible(room))
            {
                world.SetFog(fogOf(room));
                triangles += DrawBoard(device, world, _boards[i], _readings[i]);
            }
        }

        for (int i = 0; i < _screens.Length; i++)
        {
            if (_screenRooms[i] >= 0 && inView.IsVisible(_screenRooms[i]))
            {
                world.SetFog(fogOf(_screenRooms[i]));
                triangles += DrawScreen(device, world, _screens[i], _unpowered[i] || (_panes[i] >= 0 && state.PropGone[_panes[i]]));
            }
        }

        for (int i = 0; i < _turrets.Length; i++)
        {
            int room = _turretRooms[i];
            if (room < 0 || !inView.IsVisible(room))
            {
                continue;
            }

            // A mount, and a barrel out of it along where it points.
            TurretDef gun = _turrets[i];
            world.SetFog(fogOf(room));
            Vector3 light = LightSampler.At(level, state, gun.Pivot, N.Vector3.Zero, room).ToXna() + new Vector3(0.14f);
            Matrix turned = Matrix.CreateRotationX(_aims[i].Pitch) * Matrix.CreateRotationY(_aims[i].Yaw) * Matrix.CreateTranslation(gun.Pivot.ToXna());
            triangles += Draw(device, world, _dark, Matrix.CreateScale(0.34f, 0.3f, 0.4f) * turned, light * 0.9f);
            triangles += Draw(device, world, _plain, Matrix.CreateScale(0.1f, 0.1f, gun.BarrelMetres) * Matrix.CreateTranslation(0f, 0f, -gun.BarrelMetres / 2f) * turned, light);
        }

        return triangles;
    }

    private int DrawBoard(GraphicsDevice device, WorldEffect world, ClockBoardDef board, BoardReading reading)
    {
        // Local X runs along the board as its reader sees it, left to right; local Z comes out of the wall.
        Matrix placed = Matrix.CreateRotationY(MathF.Atan2(board.Faces.X, board.Faces.Y)) * Matrix.CreateTranslation(board.Centre.ToXna());
        int triangles = Draw(device, world, _dark, Matrix.CreateScale(board.Width, board.Height, 0.05f) * placed, new Vector3(0.32f));
        Vector3 lit = reading.Running ? Running : reading.Clock >= 0 ? Settled : Running * 0.5f;
        float high = board.Height * 0.62f, wide = high * 0.5f, gap = wide * 0.3f, colon = wide * 0.3f, bar = high * 0.145f;
        (int m10, int m1, int s10, int s1) = reading.Digits;
        float inner = colon / 2f + gap + wide / 2f, step = wide + gap;
        triangles += DrawDigit(device, world, placed, m10, -inner - step, wide, high, bar, lit);
        triangles += DrawDigit(device, world, placed, m1, -inner, wide, high, bar, lit);
        triangles += DrawDigit(device, world, placed, s10, inner, wide, high, bar, lit);
        triangles += DrawDigit(device, world, placed, s1, inner + step, wide, high, bar, lit);
        triangles += Bar(device, world, placed, 0f, high * 0.2f, bar, bar, lit);
        triangles += Bar(device, world, placed, 0f, -high * 0.2f, bar, bar, lit);
        return triangles;
    }

    private int DrawDigit(GraphicsDevice device, WorldEffect world, Matrix placed, int digit, float x, float wide, float high, float bar, Vector3 lit)
    {
        byte bars = Bars[Math.Clamp(digit, 0, 9)];
        float across = wide - bar * 1.4f, up = high / 2f - bar * 1.2f, side = wide / 2f - bar / 2f, quarter = high / 4f, top = high / 2f - bar / 2f;
        int triangles = Bar(device, world, placed, x, top, across, bar, (bars & 1) != 0 ? lit : Unlit);
        triangles += Bar(device, world, placed, x + side, quarter, bar, up, (bars & 2) != 0 ? lit : Unlit);
        triangles += Bar(device, world, placed, x + side, -quarter, bar, up, (bars & 4) != 0 ? lit : Unlit);
        triangles += Bar(device, world, placed, x, -top, across, bar, (bars & 8) != 0 ? lit : Unlit);
        triangles += Bar(device, world, placed, x - side, -quarter, bar, up, (bars & 16) != 0 ? lit : Unlit);
        triangles += Bar(device, world, placed, x - side, quarter, bar, up, (bars & 32) != 0 ? lit : Unlit);
        triangles += Bar(device, world, placed, x, 0f, across, bar, (bars & 64) != 0 ? lit : Unlit);
        return triangles;
    }

    private int Bar(GraphicsDevice device, WorldEffect world, Matrix placed, float x, float y, float wide, float high, Vector3 tint) =>
        Draw(device, world, _plain, Matrix.CreateScale(wide, high, 0.02f) * Matrix.CreateTranslation(x, y, 0.04f) * placed, tint);

    private int Draw(GraphicsDevice device, WorldEffect world, Texture2D texture, Matrix placed, Vector3 tint)
    {
        world.SetWorld(placed);
        world.SetTexture(texture);
        world.SetTint(tint);
        world.Draw(device, _box);
        return _box.TriangleCount;
    }

    /// <summary>A number from 0 to 1. Only for where a flame rises: nothing in the game depends on it.</summary>
    private float Chance()
    {
        _seed ^= _seed << 13;
        _seed ^= _seed >> 17;
        _seed ^= _seed << 5;
        return (_seed >> 8) / 16777216f;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _box.Dispose();
        _screen.Dispose();
        _droneGuns.Dispose();
        _grapples.Dispose();
    }
}
