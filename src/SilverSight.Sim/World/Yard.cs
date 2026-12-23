using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>
/// Lays out open ground round buildings: give it a rectangle of land and the blocks that stand on it
/// (buildings, fences, towers), and it fills the rest with open-sky rooms, joined wherever they touch.
/// The rooms and portals stay the level's only structure; this just writes the outdoor ones, which by
/// hand would be hundreds of boxes.
/// </summary>
/// <remarks>
/// The ground's rooms draw the outsides of what they stand against: an edge along a building is a wall in
/// that building's texture, to the yard's wall height. A fence is a line between two pieces of ground,
/// joined by a fenced opening, so bodies stop at it and eyes, bullets and sound don't. Blocks are
/// rectangles and fences are lines on the axes. A building set at an angle would need ground cut to fit
/// it, which this doesn't do.
/// </remarks>
public sealed class Yard
{
    private readonly record struct Block(string Name, float X0, float Z0, float X1, float Z1, string Texture);

    private readonly record struct Cell(int I0, int J0, int I1, int J1, string Id);

    private readonly LevelBuilder _builder;
    private readonly string _id;
    private readonly float _x0, _z0, _x1, _z1, _floorY, _wallTop;
    private readonly RoomLook _look;
    private readonly Func<RoomDef, RoomDef> _change;
    private readonly List<Block> _blocks = [];
    private readonly List<Block> _fences = [];
    private readonly List<Cell> _cells = [];
    private float[] _xs = [], _zs = [];
    private int[,] _cellOf = new int[0, 0];

    /// <summary>Starts a stretch of open ground.</summary>
    /// <param name="builder">The level being written.</param>
    /// <param name="id">Prefix for the ground rooms' ids.</param>
    /// <param name="x0">West edge.</param>
    /// <param name="z0">North edge.</param>
    /// <param name="x1">East edge.</param>
    /// <param name="z1">South edge.</param>
    /// <param name="floorY">Height of the ground.</param>
    /// <param name="wallTop">Height of the top of every outside wall and fence drawn round it.</param>
    /// <param name="look">The ground's textures; its wall is used where a block names none.</param>
    /// <param name="change">Applied to every ground room: sky, light, fog.</param>
    public Yard(LevelBuilder builder, string id, float x0, float z0, float x1, float z1, float floorY, float wallTop, RoomLook look, Func<RoomDef, RoomDef> change)
    {
        _builder = builder;
        _id = id;
        (_x0, _z0, _x1, _z1, _floorY, _wallTop, _look, _change) = (x0, z0, x1, z1, floorY, wallTop, look, change);
    }

    /// <summary>The texture of the land's own edge: a line of trees, a cliff.</summary>
    public string EdgeTexture { get; init; } = "concrete_wall";

    /// <summary>The texture of fences: the see-through blocks.</summary>
    public string FenceTexture { get; init; } = "railing";

    /// <summary>How many ground rooms were made.</summary>
    public int Count => _cells.Count;

    /// <summary>Stands something solid on the ground: nothing walks, sees or shoots through it.</summary>
    /// <param name="name">What it is, for messages.</param>
    /// <param name="x0">West side of its outside.</param>
    /// <param name="z0">North side.</param>
    /// <param name="x1">East side.</param>
    /// <param name="z1">South side.</param>
    /// <param name="texture">What its outside is drawn in.</param>
    public void Solid(string name, float x0, float z0, float x1, float z1, string texture) => _blocks.Add(new Block(name, x0, z0, x1, z1, texture));

    /// <summary>Runs a fence along a line, west to east or north to south: it stops bodies, and is seen and shot through.</summary>
    /// <param name="name">What it is, for messages.</param>
    /// <param name="x0">One end.</param>
    /// <param name="z0">One end.</param>
    /// <param name="x1">The other end: the same X as the first for a fence running north to south.</param>
    /// <param name="z1">The other end: the same Z as the first for a fence running west to east.</param>
    public void Fence(string name, float x0, float z0, float x1, float z1) =>
        _fences.Add(new Block(name, MathF.Min(x0, x1), MathF.Min(z0, z1), MathF.Max(x0, x1), MathF.Max(z0, z1), FenceTexture));

    /// <summary>Makes the ground rooms and joins them. Call once, after every block is placed.</summary>
    public void Build()
    {
        _xs = Cuts(_x0, _x1, _blocks.Concat(_fences).SelectMany(block => (float[])[block.X0, block.X1]));
        _zs = Cuts(_z0, _z1, _blocks.Concat(_fences).SelectMany(block => (float[])[block.Z0, block.Z1]));
        int across = _xs.Length - 1, down = _zs.Length - 1;

        // Which block, if any, each square of the grid lies in.
        int[,] blockOf = new int[across, down];
        for (int i = 0; i < across; i++)
        {
            for (int j = 0; j < down; j++)
            {
                float x = (_xs[i] + _xs[i + 1]) * 0.5f, z = (_zs[j] + _zs[j + 1]) * 0.5f;
                blockOf[i, j] = _blocks.FindIndex(block => x > block.X0 && x < block.X1 && z > block.Z0 && z < block.Z1);
            }
        }

        // Free squares are gathered into the biggest rectangles going: across first, then down. A rectangle
        // never swallows a fence, and each of its sides is fenced all the way along or not at all, so a
        // fenced side can be joined to its neighbours as one kind of opening.
        _cellOf = new int[across, down];
        for (int i = 0; i < across; i++)
        {
            for (int j = 0; j < down; j++)
            {
                _cellOf[i, j] = -1;
            }
        }

        for (int j = 0; j < down; j++)
        {
            for (int i = 0; i < across; i++)
            {
                if (blockOf[i, j] >= 0 || _cellOf[i, j] >= 0)
                {
                    continue;
                }

                int i1 = i;
                while (i1 + 1 < across && blockOf[i1 + 1, j] < 0 && _cellOf[i1 + 1, j] < 0 && !FenceWest(i1 + 1, j)
                    && FenceNorth(i1 + 1, j) == FenceNorth(i, j) && FenceNorth(i1 + 1, j + 1) == FenceNorth(i, j + 1))
                {
                    i1++;
                }

                int j1 = j;
                while (j1 + 1 < down && !FenceNorth(i, j1 + 1) && RowFree(blockOf, i, i1, j1 + 1) && RowFitsFences(i, i1, j, j1 + 1))
                {
                    j1++;
                }

                for (int a = i; a <= i1; a++)
                {
                    for (int c = j; c <= j1; c++)
                    {
                        _cellOf[a, c] = _cells.Count;
                    }
                }

                _cells.Add(new Cell(i, j, i1, j1, $"{_id}.{_cells.Count + 1}"));
            }
        }

        HashSet<(int, int, bool)> joins = [];
        for (int index = 0; index < _cells.Count; index++)
        {
            Cell cell = _cells[index];
            string?[] textures = new string?[4];

            // North, east, south, west: what lies across each side, square by square.
            for (int side = 0; side < 4; side++)
            {
                bool fenced = side switch
                {
                    0 => FenceNorth(cell.I0, cell.J0),
                    1 => FenceWest(cell.I1 + 1, cell.J0),
                    2 => FenceNorth(cell.I0, cell.J1 + 1),
                    _ => FenceWest(cell.I0, cell.J0),
                };
                string? texture = null;
                foreach ((int i, int j) in Across(cell, side))
                {
                    bool outside = i < 0 || j < 0 || i >= across || j >= down;
                    int block = outside ? -1 : blockOf[i, j];
                    if (outside)
                    {
                        texture ??= EdgeTexture;
                    }
                    else if (block >= 0)
                    {
                        texture ??= _blocks[block].Texture;
                    }
                    else if (_cellOf[i, j] != index)
                    {
                        joins.Add((Math.Min(index, _cellOf[i, j]), Math.Max(index, _cellOf[i, j]), fenced));
                    }
                }

                textures[side] = texture;
            }

            RoomDef room = new()
            {
                Id = cell.Id,
                Outline = [new(_xs[cell.I0], _zs[cell.J0]), new(_xs[cell.I1 + 1], _zs[cell.J0]), new(_xs[cell.I1 + 1], _zs[cell.J1 + 1]), new(_xs[cell.I0], _zs[cell.J1 + 1])],
                FloorY = _floorY,
                CeilingY = _wallTop,
                FloorAnchor = new Vector2(_xs[cell.I0], _zs[cell.J0]),
                Look = _look,
                OpenSky = true,
                EdgeTextures = textures,
                RailHeight = _wallTop - _floorY,
                RailTexture = FenceTexture,
            };
            _builder.Room(_change(room) with { Id = cell.Id });
        }

        foreach ((int a, int c, bool fenced) in joins.Order())
        {
            _builder.Link(_cells[a].Id, _cells[c].Id, fence: fenced);
        }
    }

    /// <summary>Whether a fence runs along the north side of a grid square.</summary>
    private bool FenceNorth(int i, int j) => i >= 0 && j >= 0 && i < _xs.Length - 1 && j < _zs.Length && _fences.Exists(fence =>
        fence.Z1 - fence.Z0 < Near && MathF.Abs(fence.Z0 - _zs[j]) < Near && fence.X0 <= _xs[i] + Near && fence.X1 >= _xs[i + 1] - Near);

    /// <summary>Whether a fence runs along the west side of a grid square.</summary>
    private bool FenceWest(int i, int j) => i >= 0 && j >= 0 && i < _xs.Length && j < _zs.Length - 1 && _fences.Exists(fence =>
        fence.X1 - fence.X0 < Near && MathF.Abs(fence.X0 - _xs[i]) < Near && fence.Z0 <= _zs[j] + Near && fence.Z1 >= _zs[j + 1] - Near);

    /// <summary>
    /// Whether a row can be added under a rectangle without a fence ending up inside it or part-way along
    /// one of its sides: no fence between the row's squares, its ends fenced as the first row's are, and its
    /// south side fenced along all of it or none.
    /// </summary>
    private bool RowFitsFences(int i0, int i1, int firstRow, int row)
    {
        if (FenceWest(i0, row) != FenceWest(i0, firstRow) || FenceWest(i1 + 1, row) != FenceWest(i1 + 1, firstRow))
        {
            return false;
        }

        for (int i = i0 + 1; i <= i1; i++)
        {
            if (FenceWest(i, row) || FenceNorth(i, row + 1) != FenceNorth(i0, row + 1))
            {
                return false;
            }
        }

        return true;
    }

    private const float Near = 0.03f;

    /// <summary>The id of the ground room a point is in; empty if it is in a block or off the land.</summary>
    public string At(float x, float z)
    {
        int i = Array.FindLastIndex(_xs, cut => cut <= x), j = Array.FindLastIndex(_zs, cut => cut <= z);
        bool onLand = i >= 0 && j >= 0 && i < _xs.Length - 1 && j < _zs.Length - 1;
        return onLand && _cellOf[i, j] >= 0 ? _cells[_cellOf[i, j]].Id : string.Empty;
    }

    /// <summary>The id of the one ground room a rectangle lies wholly in; empty if it straddles two or touches a block.</summary>
    public string Holding(float x0, float z0, float x1, float z1)
    {
        string room = At(x0, z0);
        return room.Length > 0 && room == At(x1, z0) && room == At(x1, z1) && room == At(x0, z1) ? room : string.Empty;
    }

    private bool RowFree(int[,] blockOf, int i0, int i1, int j)
    {
        for (int i = i0; i <= i1; i++)
        {
            if (blockOf[i, j] >= 0 || _cellOf[i, j] >= 0)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>The grid squares just across one side of a cell: 0 north, 1 east, 2 south, 3 west.</summary>
    private static IEnumerable<(int I, int J)> Across(Cell cell, int side)
    {
        if (side is 0 or 2)
        {
            for (int i = cell.I0; i <= cell.I1; i++)
            {
                yield return (i, side == 0 ? cell.J0 - 1 : cell.J1 + 1);
            }
        }
        else
        {
            for (int j = cell.J0; j <= cell.J1; j++)
            {
                yield return (side == 1 ? cell.I1 + 1 : cell.I0 - 1, j);
            }
        }
    }

    /// <summary>The land's two ends and every block's side between them, in order, with near-doubles dropped.</summary>
    private static float[] Cuts(float low, float high, IEnumerable<float> between)
    {
        List<float> cuts = [low, high, .. between.Where(cut => cut > low && cut < high)];
        cuts.Sort();
        for (int i = cuts.Count - 1; i > 0; i--)
        {
            if (cuts[i] - cuts[i - 1] < 0.05f)
            {
                cuts.RemoveAt(i);
            }
        }

        return [.. cuts];
    }
}
