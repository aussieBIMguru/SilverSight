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
/// rectangles and fences are lines on the axes.
/// <para>
/// A building may stand at an angle (<see cref="Angled"/>): it takes the plot its corners reach, and the
/// four corners of the plot it leaves are filled with triangles of ground whose long side is its wall.
/// </para>
/// <para>
/// The ground may rise (<see cref="RiseAlongX"/>, <see cref="RiseAlongZ"/>): each rise is a ramp across
/// the whole land in one direction, and they add. Every piece of ground is then a flat plane, tilted or
/// not, and the planes meet edge to edge with no step. Buildings want level ground under them.
/// </para>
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
    private readonly List<(string Name, Vector2 Centre, float Width, float Depth, float Yaw, string Texture)> _angled = [];
    private readonly List<(float From, float To, float Height)> _riseX = [], _riseZ = [];
    private readonly List<float> _splitsX = [], _splitsZ = [];
    private readonly List<(string Id, Vector2 A, Vector2 B, Vector2 C)> _triangles = [];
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

    /// <summary>How tall the fences are drawn, in metres; the walls' height if not given.</summary>
    public float? FenceHeight { get; init; }

    /// <summary>How many ground rooms were made.</summary>
    public int Count => _cells.Count;

    /// <summary>
    /// Trouble with the layout, found as it was built: two blocks whose sides nearly line up, which leaves
    /// a strip of ground too thin to be a room. Move one of them a little.
    /// </summary>
    public List<string> Problems { get; } = [];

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

    /// <summary>
    /// Stands a building at an angle. Its outside is a rectangle <paramref name="width"/> by
    /// <paramref name="depth"/> about a middle, turned left by <paramref name="yawDegrees"/> (between 10
    /// and 80: nearer square than that, stand it square).
    /// </summary>
    /// <param name="name">What it is; the triangles of ground round it are named from this.</param>
    /// <param name="centre">Its middle in plan.</param>
    /// <param name="width">Its outside width, along its own X.</param>
    /// <param name="depth">Its outside depth, along its own Z.</param>
    /// <param name="yawDegrees">How far it is turned; positive turns left, as a figure's facing does.</param>
    /// <param name="texture">What its outside is drawn in.</param>
    public void Angled(string name, Vector2 centre, float width, float depth, float yawDegrees, string texture)
    {
        if (yawDegrees is < 10f or > 80f)
        {
            // Said out loud: a building quietly stood at another angle than the one asked for is at
            // odds with everything else placed by that angle (VIENNA's upper floors, 24 Dec 2026).
            Problems.Add($"Ground '{_id}': '{name}' is turned {yawDegrees:0.#} degrees; only 10 to 80 can be cut. It was stood at {Math.Clamp(yawDegrees, 10f, 80f):0}.");
        }

        yawDegrees = Math.Clamp(yawDegrees, 10f, 80f);
        _angled.Add((name, centre, width, depth, yawDegrees, texture));
        Span<Vector2> corners = stackalloc Vector2[4];
        CornersOf(centre, width, depth, yawDegrees, corners);
        Vector2 low = corners[0], high = corners[0];
        foreach (Vector2 corner in corners)
        {
            low = Vector2.Min(low, corner);
            high = Vector2.Max(high, corner);
        }

        // Its plot: the ground generator sees a square block, and the corners are filled in afterwards.
        _blocks.Add(new Block(name, low.X, low.Y, high.X, high.Y, texture));
    }

    /// <summary>The four corners of a rectangle turned about its middle, in order round it.</summary>
    public static void CornersOf(Vector2 centre, float width, float depth, float yawDegrees, Span<Vector2> corners)
    {
        (float sin, float cos) = MathF.SinCos(yawDegrees * MathF.PI / 180f);
        Vector2 Place(float x, float z) => centre + new Vector2(x * cos + z * sin, -x * sin + z * cos);
        corners[0] = Place(-width / 2f, -depth / 2f);
        corners[1] = Place(width / 2f, -depth / 2f);
        corners[2] = Place(width / 2f, depth / 2f);
        corners[3] = Place(-width / 2f, depth / 2f);
    }

    /// <summary>
    /// Makes the ground rise by <paramref name="height"/> between two lines of X, level either side of
    /// them: a bank, a slope up to a tree line. Give <paramref name="from"/> greater than
    /// <paramref name="to"/> for ground that rises towards the west.
    /// </summary>
    public void RiseAlongX(float from, float to, float height) => _riseX.Add((from, to, height));

    /// <summary>The same along Z: <paramref name="from"/> less than <paramref name="to"/> rises towards the south.</summary>
    public void RiseAlongZ(float from, float to, float height) => _riseZ.Add((from, to, height));

    /// <summary>
    /// Makes no piece of ground cross a line of X: for an open gateway in a fence, so that the ground
    /// inside the gate and the ground outside it are two rooms and a mission can tell them apart.
    /// </summary>
    public void SplitAlongX(float x) => _splitsX.Add(x);

    /// <inheritdoc cref="SplitAlongX"/>
    public void SplitAlongZ(float z) => _splitsZ.Add(z);

    /// <summary>The height of the ground at a point in plan.</summary>
    public float HeightAt(float x, float z)
    {
        float height = _floorY;
        foreach ((float from, float to, float rise) in _riseX)
        {
            height += rise * Math.Clamp((x - from) / (to - from), 0f, 1f);
        }

        foreach ((float from, float to, float rise) in _riseZ)
        {
            height += rise * Math.Clamp((z - from) / (to - from), 0f, 1f);
        }

        return height;
    }

    /// <summary>Makes the ground rooms and joins them. Call once, after every block is placed.</summary>
    public void Build()
    {
        IEnumerable<Block> all = _blocks.Concat(_fences);
        _xs = Cuts(_x0, _x1, all.SelectMany(block => (float[])[block.X0, block.X1]).Concat(_riseX.SelectMany(rise => (float[])[rise.From, rise.To])).Concat(_splitsX));
        _zs = Cuts(_z0, _z1, all.SelectMany(block => (float[])[block.Z0, block.Z1]).Concat(_riseZ.SelectMany(rise => (float[])[rise.From, rise.To])).Concat(_splitsZ));
        int across = _xs.Length - 1, down = _zs.Length - 1;
        foreach ((float[] cuts, string axis) in ((float[], string)[])[(_xs, "X"), (_zs, "Z")])
        {
            for (int i = 1; i < cuts.Length; i++)
            {
                if (cuts[i] - cuts[i - 1] < ThinnestStrip)
                {
                    Problems.Add($"Ground '{_id}': two sides nearly line up at {axis} = {cuts[i - 1]:0.00} and {cuts[i]:0.00}. Move one: the strip between is too thin.");
                }
            }
        }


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
                while (i1 + 1 < across && blockOf[i1 + 1, j] < 0 && _cellOf[i1 + 1, j] < 0 && !FenceWest(i1 + 1, j) && !BreakX(i1 + 1)
                    && FenceNorth(i1 + 1, j) == FenceNorth(i, j) && FenceNorth(i1 + 1, j + 1) == FenceNorth(i, j + 1))
                {
                    i1++;
                }

                int j1 = j;
                while (j1 + 1 < down && !FenceNorth(i, j1 + 1) && !BreakZ(j1 + 1) && RowFree(blockOf, i, i1, j1 + 1) && RowFitsFences(i, i1, j, j1 + 1))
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

            // A piece of ground never crosses the line where a slope starts or stops, so it is one plane:
            // its height at one corner, and how fast it climbs each way.
            float west = _xs[cell.I0], east = _xs[cell.I1 + 1], north = _zs[cell.J0], south = _zs[cell.J1 + 1];
            float corner = HeightAt(west, north);
            Vector2 gradient = new((HeightAt(east, north) - corner) / (east - west), (HeightAt(west, south) - corner) / (south - north));
            float highest = MathF.Max(MathF.Max(corner, HeightAt(east, north)), MathF.Max(HeightAt(west, south), HeightAt(east, south)));
            RoomDef room = new()
            {
                Id = cell.Id,
                Outline = [new(west, north), new(east, north), new(east, south), new(west, south)],
                FloorY = corner,
                FloorGradient = gradient,
                CeilingY = highest + _wallTop - _floorY,
                FloorAnchor = new Vector2(west, north),
                Look = _look,
                OpenSky = true,
                EdgeTextures = textures,
                RailHeight = FenceHeight ?? _wallTop - _floorY,
                RailTexture = FenceTexture,
            };
            _builder.Room(_change(room) with { Id = cell.Id });
        }

        foreach ((int a, int c, bool fenced) in joins.Order())
        {
            _builder.Link(_cells[a].Id, _cells[c].Id, fence: fenced, sloping: true);
        }

        foreach ((string name, Vector2 centre, float width, float depth, float yaw, string texture) in _angled)
        {
            FillCorners(name, centre, width, depth, yaw, texture, blockOf);
        }
    }

    /// <summary>
    /// Round a building set at an angle: the four corners of its plot that it doesn't cover, each a
    /// triangle of ground with its long side along one of the building's walls, joined to whatever ground
    /// lies across its two short sides.
    /// </summary>
    private void FillCorners(string name, Vector2 centre, float width, float depth, float yaw, string texture, int[,] blockOf)
    {
        Span<Vector2> corners = stackalloc Vector2[4];
        CornersOf(centre, width, depth, yaw, corners);
        Vector2 north = corners[0], south = corners[0], west = corners[0], east = corners[0];
        foreach (Vector2 corner in corners)
        {
            north = corner.Y < north.Y ? corner : north;
            south = corner.Y > south.Y ? corner : south;
            west = corner.X < west.X ? corner : west;
            east = corner.X > east.X ? corner : east;
        }

        float x0 = west.X, x1 = east.X, z0 = north.Y, z1 = south.Y;
        (string Tag, Vector2 Corner, Vector2 OnRow, Vector2 OnColumn)[] pieces =
        [
            ("nw", new Vector2(x0, z0), north, west), ("ne", new Vector2(x1, z0), north, east),
            ("se", new Vector2(x1, z1), south, east), ("sw", new Vector2(x0, z1), south, west),
        ];
        foreach ((string tag, Vector2 corner, Vector2 onRow, Vector2 onColumn) in pieces)
        {
            string id = $"{_id}.{name}.{tag}";
            float floor = HeightAt(corner.X, corner.Y);
            RoomDef room = new()
            {
                Id = id,
                Outline = [corner, onRow, onColumn],
                FloorY = floor,
                CeilingY = floor + _wallTop - _floorY,
                FloorAnchor = corner,
                Look = _look,
                OpenSky = true,
                EdgeTextures = [texture, texture, texture],
                RailHeight = FenceHeight ?? _wallTop - _floorY,
                RailTexture = FenceTexture,
            };
            _builder.Room(_change(room) with { Id = id });
            _triangles.Add((id, corner, onRow, onColumn));

            // The short side along a row of the grid (north or south of the plot), then the one along a column.
            HashSet<string> beside = [];
            int row = Array.FindIndex(_zs, cut => MathF.Abs(cut - corner.Y) < Near), column = Array.FindIndex(_xs, cut => MathF.Abs(cut - corner.X) < Near);
            int outsideRow = corner.Y == z0 ? row - 1 : row, outsideColumn = corner.X == x0 ? column - 1 : column;
            for (int i = 0; i < _xs.Length - 1 && outsideRow >= 0 && outsideRow < _zs.Length - 1; i++)
            {
                float shared = MathF.Min(_xs[i + 1], MathF.Max(corner.X, onRow.X)) - MathF.Max(_xs[i], MathF.Min(corner.X, onRow.X));
                if (shared > 0.06f && blockOf[i, outsideRow] < 0 && _cellOf[i, outsideRow] >= 0)
                {
                    beside.Add(_cells[_cellOf[i, outsideRow]].Id);
                }
            }

            for (int j = 0; j < _zs.Length - 1 && outsideColumn >= 0 && outsideColumn < _xs.Length - 1; j++)
            {
                float shared = MathF.Min(_zs[j + 1], MathF.Max(corner.Y, onColumn.Y)) - MathF.Max(_zs[j], MathF.Min(corner.Y, onColumn.Y));
                if (shared > 0.06f && blockOf[outsideColumn, j] < 0 && _cellOf[outsideColumn, j] >= 0)
                {
                    beside.Add(_cells[_cellOf[outsideColumn, j]].Id);
                }
            }

            foreach (string neighbour in beside.Order(StringComparer.Ordinal))
            {
                _builder.Link(id, neighbour, sloping: true);
            }
        }
    }

    /// <summary>Whether a slope starts or stops on a line of the grid: ground either side of it is not one plane.</summary>
    private bool BreakX(int i) => _riseX.Exists(rise => MathF.Abs(rise.From - _xs[i]) < Near || MathF.Abs(rise.To - _xs[i]) < Near)
        || _splitsX.Exists(split => MathF.Abs(split - _xs[i]) < Near);

    /// <inheritdoc cref="BreakX"/>
    private bool BreakZ(int j) => _riseZ.Exists(rise => MathF.Abs(rise.From - _zs[j]) < Near || MathF.Abs(rise.To - _zs[j]) < Near)
        || _splitsZ.Exists(split => MathF.Abs(split - _zs[j]) < Near);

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

    /// <summary>The thinnest strip of ground worth having, in metres.</summary>
    public const float ThinnestStrip = 0.15f;

    private static float Cross(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;

    /// <summary>The id of the ground room a point is in; empty if it is in a block or off the land.</summary>
    public string At(float x, float z)
    {
        int i = Array.FindLastIndex(_xs, cut => cut <= x), j = Array.FindLastIndex(_zs, cut => cut <= z);
        bool onLand = i >= 0 && j >= 0 && i < _xs.Length - 1 && j < _zs.Length - 1;
        if (onLand && _cellOf[i, j] >= 0)
        {
            return _cells[_cellOf[i, j]].Id;
        }

        // In the corner of an angled building's plot, perhaps.
        Vector2 point = new(x, z);
        foreach ((string id, Vector2 a, Vector2 b, Vector2 c) in _triangles)
        {
            float ab = Cross(b - a, point - a), bc = Cross(c - b, point - b), ca = Cross(a - c, point - c);
            if ((ab >= 0f && bc >= 0f && ca >= 0f) || (ab <= 0f && bc <= 0f && ca <= 0f))
            {
                return id;
            }
        }

        return string.Empty;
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
            // The same line given twice is one line. Two lines a hair apart are a mistake in the layout.
            if (cuts[i] - cuts[i - 1] < 0.002f)
            {
                cuts.RemoveAt(i);
            }
        }

        return [.. cuts];
    }
}
