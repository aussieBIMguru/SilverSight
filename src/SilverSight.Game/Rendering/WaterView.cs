using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Art;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Rendering;

/// <summary>
/// The water of a tide (<see cref="TideDef"/>): one flat sheet for each room the tide is in, the shape of
/// that room's floor, drawn at the water's height whenever it is over the room's lowest ground. It is
/// drawn with its room, in the room's fog and under the room's lights, so a torch shows on it, and it
/// carries the light the room's lamps threw on it as the level started. A sheet and not a volume:
/// nothing is drawn of a tide from below. Water to swim in (<see cref="RoomDef.WaterY"/>, R64) is the same sheet,
/// standing still at its own height and seen from both sides; what it is like to be under it is <see cref="LevelView"/>'s fog.
/// </summary>
public sealed class WaterView : IDisposable
{
    /// <summary>The texture the water is drawn in, and how many metres one repeat of it covers.</summary>
    public const string Texture = Surfaces.TideTexture;

    /// <inheritdoc cref="Texture"/>
    public const float TextureMetres = 4f;

    /// <summary>The largest square of water lit as one piece, in metres: smaller, and a lantern's pool shows on it.</summary>
    public const float CellMetres = 3f;

    /// <summary>The water's own colour, before the room's light is put on it.</summary>
    private static readonly Vector3 Tint = new(0.6f, 0.74f, 0.76f);

    private readonly Mesh?[] _sheets;
    private readonly float[] _lowest;
    private readonly Texture2D _texture;
    private readonly bool[] _standing;
    private float _madeAtY;

    /// <summary>Builds a sheet for every room of the level the tide is in, or that has water of its own below its ceiling.</summary>
    /// <param name="device">The graphics device.</param>
    /// <param name="level">The level.</param>
    /// <param name="state">Its lamps, for the light that falls on the water as the level starts.</param>
    /// <param name="textures">Textures by name.</param>
    public WaterView(GraphicsDevice device, Level level, LevelState state, TextureSet textures)
    {
        _sheets = new Mesh?[level.Rooms.Count];
        _lowest = new float[level.Rooms.Count];
        _standing = new bool[level.Rooms.Count];
        _texture = textures.Get(Texture);

        // A tide's sheets are made, and lit, at the height the water starts at, and moved up when drawn.
        float tideY = _madeAtY = level.Def.Tide?.LowY ?? 0f;
        for (int i = 0; i < level.Rooms.Count; i++)
        {
            Room room = level.Rooms[i];
            _standing[i] = room.Def.WaterY is float own && (room.Def.OpenSky || own < room.Def.CeilingY);
            if (!_standing[i] && level.Def.Tide?.Covers(room.Centre.X, room.Centre.Y) != true)
            {
                continue;
            }

            _madeAtY = _standing[i] ? room.Def.WaterY!.Value : tideY;

            int index = i;
            Color Lit(Vector3 at)
            {
                N.Vector3 light = LightSampler.At(level, state, new N.Vector3(at.X, MathF.Max(at.Y, room.FloorMin) + 0.05f, at.Z), N.Vector3.UnitY, index);
                return new Color(Tint * new Vector3(light.X, light.Y, light.Z));
            }

            MeshBuilder sheet = new();
            void Piece(Vector3 a, Vector3 b, Vector3 c)
            {
                sheet.AddTriangle(a, b, c, Uv(a), Uv(b), Uv(c), Lit(a), Lit(b), Lit(c));
                if (_standing[index])
                {
                    sheet.AddTriangle(a, c, b, Uv(a), Uv(c), Uv(b), Lit(a), Lit(c), Lit(b));
                }
            }

            N.Vector2[] outline = room.Def.Outline;
            N.Vector2 low = room.BoundsMin, high = room.BoundsMax;
            bool square = outline.Length == 4 && outline.All(point =>
                (MathF.Abs(point.X - low.X) < 0.01f || MathF.Abs(point.X - high.X) < 0.01f) && (MathF.Abs(point.Y - low.Y) < 0.01f || MathF.Abs(point.Y - high.Y) < 0.01f));
            if (square)
            {
                // A grid of squares, each corner with its own light.
                int across = Math.Max(1, (int)MathF.Ceiling((high.X - low.X) / CellMetres)), down = Math.Max(1, (int)MathF.Ceiling((high.Y - low.Y) / CellMetres));
                for (int a = 0; a < across; a++)
                {
                    for (int d = 0; d < down; d++)
                    {
                        Vector3 nw = Corner(low, high, a, d, across, down), ne = Corner(low, high, a + 1, d, across, down);
                        Vector3 sw = Corner(low, high, a, d + 1, across, down), se = Corner(low, high, a + 1, d + 1, across, down);
                        Piece(nw, sw, se);
                        Piece(nw, se, ne);
                    }
                }
            }
            else
            {
                // A fan from the first corner: rooms are convex.
                for (int corner = 1; corner + 1 < outline.Length; corner++)
                {
                    Vector3 a = At(outline[0]), b = At(outline[corner]), c = At(outline[corner + 1]);
                    if (Vector3.Cross(b - a, c - a).Y < 0f)
                    {
                        (b, c) = (c, b);
                    }

                    Piece(a, b, c);
                }
            }

            _sheets[i] = sheet.Upload(device);
            _lowest[i] = room.FloorMin;
        }

        _madeAtY = tideY;
    }

    /// <summary>
    /// Draws a room's water, if it has any at this height. The world shader's fog, lights and tint are
    /// left as the room set them; its world matrix is put back to identity. Returns the triangles drawn.
    /// </summary>
    /// <param name="world">The world shader.</param>
    /// <param name="device">The graphics device.</param>
    /// <param name="room">The room being drawn.</param>
    /// <param name="waterY">The height of the water now.</param>
    /// <param name="seconds">The level's clock: the water drifts by it.</param>
    public int Draw(WorldEffect world, GraphicsDevice device, int room, float waterY, double seconds = 0.0)
    {
        if (_sheets[room] is not Mesh sheet || (!_standing[room] && waterY <= _lowest[room] + 0.01f))
        {
            return 0;
        }

        world.SetWorld(Matrix.CreateTranslation(0f, _standing[room] ? 0f : waterY - _madeAtY, 0f));
        world.SetTexture(_texture);
        world.SetScroll(WaterFlow.Scroll(WaterFlow.TideDrift, seconds, TextureMetres));
        world.Draw(device, sheet);
        world.SetScroll(Vector2.Zero);
        world.SetWorld(Matrix.Identity);
        return sheet.TriangleCount;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (Mesh? sheet in _sheets)
        {
            sheet?.Dispose();
        }
    }

    private Vector3 At(N.Vector2 plan) => new(plan.X, _madeAtY, plan.Y);

    private Vector3 Corner(N.Vector2 low, N.Vector2 high, int a, int d, int across, int down) =>
        new(low.X + (high.X - low.X) * a / across, _madeAtY, low.Y + (high.Y - low.Y) * d / down);

    private static Vector2 Uv(Vector3 at) => new(at.X / TextureMetres, at.Z / TextureMetres);
}
