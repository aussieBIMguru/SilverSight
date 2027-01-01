using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Rendering;

/// <summary>A room's triangles, grouped by texture name.</summary>
public sealed class RoomMeshes
{
    /// <summary>Surfaces that take baked light: walls, floor, ceiling, props, ladders.</summary>
    public Dictionary<string, MeshBuilder> Lit { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Surfaces that glow by themselves: lamp fittings.</summary>
    public Dictionary<string, MeshBuilder> Unlit { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>All triangles.</summary>
    public int TriangleCount => Lit.Values.Sum(b => b.TriangleCount) + Unlit.Values.Sum(b => b.TriangleCount);
}

/// <summary>
/// Turns a room from the level into triangles. Every face is split on one world-aligned grid and textured
/// from world position, so faces that meet share their vertices and textures run unbroken from room to room
/// (ENGINE §4, D-54).
/// </summary>
public static class RoomMeshBuilder
{
    /// <summary>Height of a rail above its floor, in metres.</summary>
    public const float RailHeight = 1.1f;

    /// <summary>Texture name used for rails.</summary>
    public const string RailTexture = "railing";

    /// <summary>Texture name used for lamp fittings.</summary>
    public const string LampTexture = "lamp_glow";

    /// <summary>The end of the name of a texture that scenery shows at its own brightness: a lit window from outside.</summary>
    public const string GlowSuffix = "_glow";

    /// <summary>How far a ladder stands off its wall, so the two don't fight for the same pixels.</summary>
    public const float LadderOffset = 0.04f;

    /// <summary>Half the width of a wall button's plate, and how far it stands out, in metres.</summary>
    public const float ButtonHalfSize = 0.16f;
    public const float ButtonDepth = 0.03f;

    private const float LampHalfWidth = 0.3f;
    private const float MergeCuts = 1e-3f;
    private static readonly Color DeadLamp = new(40, 40, 44);

    /// <summary>Builds every surface of a room.</summary>
    /// <param name="level">The level.</param>
    /// <param name="state">Which lamps still work, for their fittings; null means all.</param>
    /// <param name="room">The room.</param>
    public static RoomMeshes Build(Level level, LevelState? state, Room room)
    {
        RoomMeshes meshes = new();
        float cell = MathF.Max(0.25f, room.Def.LightCell);

        AddFloorAndCeiling(meshes, room, cell);
        foreach (RoomEdge edge in room.Edges)
        {
            AddEdge(meshes, level, room, edge, cell);
        }

        foreach (int index in room.Props)
        {
            PropDef prop = level.Props[index].Def;
            if (prop.Glass || prop.Explosive || prop.Scenery || prop.Model is not null || prop.Breaks > 0 || PropShape.Turned(prop) || prop.Ghost || MoverDef.Any(level.Def, prop.Id) || HelicopterDef.Any(level.Def, prop.Id) || SnowmobileDef.Hides(level.Def, prop.Id) || JetDef.Hides(level.Def, prop.Id))
            {
                // A pane is see-through and can be broken, and a fuel drum can go up: both are drawn each
                // frame by the gear view, not baked. Scenery is seen from many rooms, and has a mesh of its
                // own (BuildScenery): baked into one room it vanished whenever that room was out of view.
                continue;
            }

            MeshBuilder builder = For(meshes.Lit, prop.Texture);
            builder.MaxCellMetres = cell;
            WholePictures.AddBox(builder, prop, prop.Min.ToXna(), prop.Max.ToXna());
            builder.MaxCellMetres = 0f;
        }

        foreach (PanelDef panel in level.Def.Panels)
        {
            if (level.RoomIndex(panel.Room) == room.Index)
            {
                AddPanel(meshes, level, state, panel, cell);
            }
        }

        foreach (int index in room.Ladders)
        {
            Ladder ladder = level.Ladders[index];
            N.Vector2 off = -ladder.IntoWall * LadderOffset;
            N.Vector2 a = ladder.Def.A + off, b = ladder.Def.B + off;
            float width = N.Vector2.Distance(a, b);
            For(meshes.Lit, ladder.Def.Texture).AddQuadFacing(
                new Vector3(a.X, ladder.Def.TopY, a.Y), new Vector3(a.X, ladder.Def.BottomY, a.Y),
                new Vector3(b.X, ladder.Def.BottomY, b.Y), new Vector3(b.X, ladder.Def.TopY, b.Y),
                Color.White, new Vector3(-ladder.IntoWall.X, 0f, -ladder.IntoWall.Y), width);
        }

        foreach (ButtonDef button in level.Def.Buttons)
        {
            if (level.RoomIndex(button.Room) != room.Index)
            {
                continue;
            }

            // A square plate, thin along the wall it is nearest to.
            RoomEdge nearest = room.Edges.MinBy(edge => MathF.Abs(N.Vector2.Dot(new N.Vector2(button.Position.X, button.Position.Z) - edge.A, edge.InwardNormal)))!;
            Vector3 half = new(
                MathF.Abs(nearest.InwardNormal.X) > 0.5f ? ButtonDepth : ButtonHalfSize, ButtonHalfSize,
                MathF.Abs(nearest.InwardNormal.Y) > 0.5f ? ButtonDepth : ButtonHalfSize);
            Vector3 middle = button.Position.ToXna();
            For(meshes.Lit, button.Texture).AddBox(middle - half, middle + half, Color.White, ButtonHalfSize * 2f);
        }

        foreach (int index in room.Lamps)
        {
            LampDef lamp = level.Lamps[index].Def;
            if (lamp.Bare)
            {
                continue;
            }

            bool lit = state is null || state.LampLit[index];
            Vector3 p = lamp.Position.ToXna();
            For(meshes.Unlit, LampTexture).AddBox(
                new Vector3(p.X - LampHalfWidth, p.Y + 0.02f, p.Z - LampHalfWidth),
                new Vector3(p.X + LampHalfWidth, p.Y + 0.12f, p.Z + LampHalfWidth),
                lit ? lamp.Colour.ToColour() : DeadLamp, LampHalfWidth * 2f);
        }

        return meshes;
    }

    /// <summary>
    /// The scenery props of one room, by texture: the rig's legs, its underside, a boat on the water.
    /// They are drawn whenever the outdoors is in view, not only when their own room is.
    /// </summary>
    /// <param name="level">The level.</param>
    /// <param name="room">The room whose scenery to build; its light is what the scenery takes.</param>
    public static Dictionary<string, MeshBuilder> BuildScenery(Level level, Room room)
    {
        Dictionary<string, MeshBuilder> lit = new(StringComparer.OrdinalIgnoreCase);
        float cell = MathF.Max(0.25f, room.Def.SceneryCell > 0f ? room.Def.SceneryCell : room.Def.LightCell);
        foreach (int index in room.Props)
        {
            PropDef prop = level.Props[index].Def;
            if (prop.Scenery && prop.Model is null && prop.Breaks == 0 && !prop.Glass && !prop.Explosive && !PropShape.Turned(prop) && !prop.Passing && !MoverDef.Any(level.Def, prop.Id) && !HelicopterDef.Any(level.Def, prop.Id))
            {
                // (Not one that can go, LevelBuilder.Staged: the gear view draws those one by one. Baked in
                // here as well they were drawn twice, and FREIGHTER's boat still hung there once lowered.)
                MeshBuilder builder = For(lit, prop.Texture);
                builder.MaxCellMetres = cell;
                WholePictures.AddBox(builder, prop, prop.Min.ToXna(), prop.Max.ToXna());
                builder.MaxCellMetres = 0f;
            }
        }

        return lit;
    }

    /// <summary>
    /// One free-standing face: measured along two axes of its own plane, one level and one up the slope, and cut
    /// into cells by them, so that a leaning wall's boards stand upright on it and its light has shape.
    /// </summary>
    private static void AddPanel(RoomMeshes meshes, Level level, LevelState? state, PanelDef panel, float cell)
    {
        if (panel.Corners.Length < 3)
        {
            return;
        }

        N.Vector3 origin = panel.Corners[0], middle = N.Vector3.Zero;
        N.Vector3 normal = N.Vector3.Normalize(N.Vector3.Cross(panel.Corners[1] - origin, panel.Corners[2] - origin));
        normal = N.Vector3.Dot(normal, panel.Facing) < 0f ? -normal : normal;
        N.Vector3 level1 = MathF.Abs(normal.Y) > 0.999f ? N.Vector3.UnitX : N.Vector3.Normalize(N.Vector3.Cross(N.Vector3.UnitY, normal));
        N.Vector3 upward = N.Vector3.Cross(normal, level1);
        foreach (N.Vector3 corner in panel.Corners)
        {
            middle += corner / panel.Corners.Length;
        }

        // Texture runs from the world's own origin, so that panels side by side in one plane share their boards.
        N.Vector2 Flat(N.Vector3 p) => new(N.Vector3.Dot(p, level1), N.Vector3.Dot(p, upward));
        N.Vector2 at = Flat(origin), centre = Flat(middle);
        Vector3 World(N.Vector2 p) => (origin + level1 * (p.X - at.X) + upward * (p.Y - at.Y)).ToXna();
        Vector2 Uv(N.Vector2 p) => panel.Centred
            ? new Vector2((p.X - centre.X) / panel.TextureMetres + 0.5f, 0.5f - (p.Y - centre.Y) / panel.TextureMetres)
            : new Vector2(p.X / panel.TextureMetres, -p.Y / panel.TextureMetres);
        List<N.Vector2> shape = [.. panel.Corners.Select(Flat)];
        List<float> across = GridCuts(shape.Min(p => p.X), shape.Max(p => p.X), cell), up = GridCuts(shape.Min(p => p.Y), shape.Max(p => p.Y), cell);
        if (panel.GlowsWith is not string glows)
        {
            AddSplit(For(meshes.Lit, panel.Texture), shape, across, up, World, Uv, normal.ToXna());
            return;
        }

        int lamp = -1;
        for (int i = 0; i < level.Lamps.Count; i++)
        {
            lamp = level.Lamps[i].Def.Id == glows ? i : lamp;
        }

        MeshBuilder unlit = For(meshes.Unlit, panel.Texture);
        Color colour = lamp >= 0 && (state is null || state.LampLit[lamp]) ? level.Lamps[lamp].Def.Colour.ToColour() : DeadLamp;
        for (int i = 1; i + 1 < shape.Count; i++)
        {
            Vector3 a = World(shape[0]), b = World(shape[i]), c = World(shape[i + 1]);
            bool front = Vector3.Dot(Vector3.Cross(b - a, c - a), normal.ToXna()) >= 0f;
            unlit.AddTriangle(a, front ? b : c, front ? c : b, Uv(shape[0]), Uv(shape[front ? i : i + 1]), Uv(shape[front ? i + 1 : i]), colour);
        }
    }

    private static void AddFloorAndCeiling(RoomMeshes meshes, Room room, float cell)
    {
        List<N.Vector2> outline = [.. room.Outline];
        List<float> xCuts = GridCuts(room.BoundsMin.X, room.BoundsMax.X, cell);
        List<float> zCuts = GridCuts(room.BoundsMin.Y, room.BoundsMax.Y, cell);
        float metres = room.Def.TextureMetres;
        Vector2 Uv(N.Vector2 p) => new(p.X / metres, p.Y / metres);

        AddSplit(For(meshes.Lit, room.Def.Look.Floor), outline, xCuts, zCuts,
            p => new Vector3(p.X, room.FloorAt(p), p.Y), Uv, Vector3.UnitY);

        if (!room.Def.OpenSky)
        {
            AddSplit(For(meshes.Lit, room.Def.Look.Ceiling), outline, xCuts, zCuts,
                p => new Vector3(p.X, room.Def.CeilingY, p.Y), Uv, -Vector3.UnitY);
        }
    }

    /// <summary>The wall along one edge: solid stretches, and the wall below and above each opening.</summary>
    private static void AddEdge(RoomMeshes meshes, Level level, Room room, RoomEdge edge, float cell)
    {
        // Cuts along the edge: where the world grid crosses it, and the sides of each opening.
        List<float> along = [0f, edge.Length];
        AddGridCrossings(along, edge.A.X, edge.Direction.X, edge.Length, cell);
        AddGridCrossings(along, edge.A.Y, edge.Direction.Y, edge.Length, cell);

        // Cuts up the wall: the world grid, and every sill and head on this edge, so pieces share vertices.
        float bottom = room.FloorMin;
        float top = room.Def.CeilingY;
        float railHeight = room.Def.RailHeight;
        List<float> up = GridCuts(bottom, MathF.Max(top, bottom + railHeight), cell);
        foreach (EdgeOpening opening in edge.Openings)
        {
            Portal portal = level.Portals[opening.Portal];
            along.Add(opening.T0);
            along.Add(opening.T1);
            up.Add(portal.Sill);
            up.Add(portal.Head);
        }

        SortAndMerge(along);
        SortAndMerge(up);

        Vector3 inward = new(edge.InwardNormal.X, 0f, edge.InwardNormal.Y);
        N.Vector2 right = new(edge.InwardNormal.Y, -edge.InwardNormal.X);
        float metres = room.Def.TextureMetres;
        float floorY = room.Def.FloorY;

        float FloorAlong(float t) => room.FloorAt(edge.A + edge.Direction * t);
        Vector3 World(N.Vector2 p)
        {
            N.Vector2 plan = edge.A + edge.Direction * p.X;
            return new Vector3(plan.X, p.Y, plan.Y);
        }

        // U runs to the right as seen from inside; V is 0 at the floor, so a texture's bottom row sits there.
        Vector2 Uv(N.Vector2 p)
        {
            N.Vector2 plan = edge.A + edge.Direction * p.X;
            return new Vector2(N.Vector2.Dot(plan, right) / metres, (floorY - p.Y) / metres);
        }

        void Piece(MeshBuilder builder, float t0, float t1, float low0, float low1, float high0, float high1)
        {
            if (t1 - t0 < MergeCuts || (high0 - low0 < MergeCuts && high1 - low1 < MergeCuts))
            {
                return;
            }

            List<N.Vector2> shape = [new(t0, low0), new(t1, low1), new(t1, MathF.Max(high1, low1)), new(t0, MathF.Max(high0, low0))];
            AddSplit(builder, shape, along, up, World, Uv, inward);
        }

        if (edge.Kind == EdgeKind.Rail && edge.Openings.Count == 0)
        {
            // A rail follows the floor and is seen from both sides.
            float f0 = FloorAlong(0f), f1 = FloorAlong(edge.Length);
            List<N.Vector2> shape = [new(0f, f0), new(edge.Length, f1), new(edge.Length, f1 + railHeight), new(0f, f0 + railHeight)];
            MeshBuilder rail = For(meshes.Lit, room.Def.RailTexture);
            float railMetres = room.Def.RailMetres ?? railHeight;
            Vector2 RailUv(N.Vector2 p) => new(p.X / railMetres, 1f - (p.Y - FloorAlong(p.X)) / railMetres);
            AddSplit(rail, shape, along, up, World, RailUv, inward);
            AddSplit(rail, shape, along, up, World, RailUv, -inward);
            return;
        }

        MeshBuilder wall = For(meshes.Lit, edge.Texture);
        List<float> stops = [0f, edge.Length];
        List<Portal> over = [];
        foreach (EdgeOpening opening in edge.Openings)
        {
            Portal portal = level.Portals[opening.Portal];
            if (portal.Def is { Fence: true, FenceUnseen: false })
            {
                // A fence across the opening: this room draws the side that faces it, the other room its own.
                float fenceTop = MathF.Min(portal.Head, portal.Sill + railHeight);
                List<N.Vector2> wire = [new(opening.T0, portal.Sill), new(opening.T1, portal.Sill), new(opening.T1, fenceTop), new(opening.T0, fenceTop)];
                Vector2 WireUv(N.Vector2 p) => new(p.X / railHeight, 1f - (p.Y - portal.Sill) / railHeight);
                AddSplit(For(meshes.Lit, room.Def.RailTexture), wire, along, up, World, WireUv, inward);
            }

            stops.Add(opening.T0);
            stops.Add(opening.T1);
        }

        // The wall, a strip at a time between the sides of openings. One opening may stand over another (a tunnel's mouth,
        // and the open air above the rock it is in), so each strip is what is left between them from the floor up.
        SortAndMerge(stops);
        for (int i = 0; i + 1 < stops.Count; i++)
        {
            (float t0, float t1) = (stops[i], stops[i + 1]);
            float middle = (t0 + t1) / 2f, low0 = FloorAlong(t0), low1 = FloorAlong(t1);
            over.Clear();
            foreach (EdgeOpening opening in edge.Openings)
            {
                if (middle > opening.T0 && middle < opening.T1)
                {
                    over.Add(level.Portals[opening.Portal]);
                }
            }

            over.Sort(static (x, y) => x.Sill.CompareTo(y.Sill));
            foreach (Portal portal in over)
            {
                // Up to its sill, or to the ground beyond where that slopes along the opening and stands higher: the bank of a ramp.
                float sill = MathF.Min(portal.Sill, top);
                Room beyond = level.Rooms[portal.Other(room.Index)];
                bool slopes = beyond.Def.FloorGradient != N.Vector2.Zero;
                Piece(wall, t0, t1, low0, low1, slopes ? MathF.Max(sill, beyond.FloorAt(edge.A + edge.Direction * t0)) : sill, slopes ? MathF.Max(sill, beyond.FloorAt(edge.A + edge.Direction * t1)) : sill);
                low0 = low1 = portal.Head;
            }

            if (over.Count == 0 || low0 < top)
            {
                Piece(wall, t0, t1, low0, low1, top, top);
            }
        }
    }

    /// <summary>
    /// Adds a convex shape drawn in a flat (p, q) space, cut into cells by two lists of cut lines, as triangles
    /// facing <paramref name="facing"/>.
    /// </summary>
    private static void AddSplit(
        MeshBuilder builder, List<N.Vector2> shape, List<float> pCuts, List<float> qCuts,
        Func<N.Vector2, Vector3> toWorld, Func<N.Vector2, Vector2> toUv, Vector3 facing)
    {
        N.Vector2 min = shape[0], max = shape[0];
        foreach (N.Vector2 point in shape)
        {
            min = N.Vector2.Min(min, point);
            max = N.Vector2.Max(max, point);
        }

        List<N.Vector2> column = [], cellShape = [], scratch = [];
        for (int i = 0; i + 1 < pCuts.Count; i++)
        {
            if (pCuts[i + 1] <= min.X + MergeCuts || pCuts[i] >= max.X - MergeCuts)
            {
                continue;
            }

            ClipToBand(shape, column, scratch, pCuts[i], pCuts[i + 1], alongP: true);
            for (int j = 0; j + 1 < qCuts.Count; j++)
            {
                if (qCuts[j + 1] <= min.Y + MergeCuts || qCuts[j] >= max.Y - MergeCuts)
                {
                    continue;
                }

                ClipToBand(column, cellShape, scratch, qCuts[j], qCuts[j + 1], alongP: false);
                for (int k = 1; k + 1 < cellShape.Count; k++)
                {
                    AddFacing(builder,
                        toWorld(cellShape[0]), toWorld(cellShape[k]), toWorld(cellShape[k + 1]),
                        toUv(cellShape[0]), toUv(cellShape[k]), toUv(cellShape[k + 1]), facing);
                }
            }
        }
    }

    /// <summary>Adds a triangle wound so that it faces <paramref name="facing"/>.</summary>
    private static void AddFacing(
        MeshBuilder builder, Vector3 a, Vector3 b, Vector3 c, Vector2 uvA, Vector2 uvB, Vector2 uvC, Vector3 facing)
    {
        if (Vector3.Dot(Vector3.Cross(b - a, c - a), facing) >= 0f)
        {
            builder.AddTriangle(a, b, c, uvA, uvB, uvC, Color.White);
        }
        else
        {
            builder.AddTriangle(a, c, b, uvA, uvC, uvB, Color.White);
        }
    }

    /// <summary>Keeps the part of a convex shape with <c>low ≤ p ≤ high</c> (or q), by clipping against both lines.</summary>
    private static void ClipToBand(List<N.Vector2> shape, List<N.Vector2> result, List<N.Vector2> scratch, float low, float high, bool alongP)
    {
        ClipHalf(shape, scratch, low, alongP, keepAbove: true);
        ClipHalf(scratch, result, high, alongP, keepAbove: false);
    }

    private static void ClipHalf(List<N.Vector2> shape, List<N.Vector2> result, float line, bool alongP, bool keepAbove)
    {
        result.Clear();
        for (int i = 0; i < shape.Count; i++)
        {
            N.Vector2 from = shape[i], to = shape[(i + 1) % shape.Count];
            float fromValue = (alongP ? from.X : from.Y) - line, toValue = (alongP ? to.X : to.Y) - line;
            bool fromIn = keepAbove ? fromValue >= 0f : fromValue <= 0f;
            bool toIn = keepAbove ? toValue >= 0f : toValue <= 0f;
            if (fromIn)
            {
                result.Add(from);
            }

            if (fromIn != toIn)
            {
                N.Vector2 crossing = N.Vector2.Lerp(from, to, fromValue / (fromValue - toValue));

                // Put the crossing exactly on the line, so cells either side of it share the vertex bit for bit.
                result.Add(alongP ? new N.Vector2(line, crossing.Y) : new N.Vector2(crossing.X, line));
            }
        }
    }

    /// <summary>The ends of a span plus every multiple of the cell size between them.</summary>
    private static List<float> GridCuts(float low, float high, float cell)
    {
        List<float> cuts = [low];
        for (float line = MathF.Floor(low / cell + 1f) * cell; line < high - MergeCuts; line += cell)
        {
            if (line > low + MergeCuts)
            {
                cuts.Add(line);
            }
        }

        cuts.Add(high);
        return cuts;
    }

    /// <summary>Adds the distances along an edge at which one world axis crosses a grid line.</summary>
    private static void AddGridCrossings(List<float> cuts, float start, float direction, float length, float cell)
    {
        if (MathF.Abs(direction) < 1e-5f)
        {
            return;
        }

        float end = start + direction * length;
        float low = MathF.Min(start, end), high = MathF.Max(start, end);
        for (float line = MathF.Ceiling(low / cell) * cell; line <= high; line += cell)
        {
            cuts.Add((line - start) / direction);
        }
    }

    private static void SortAndMerge(List<float> cuts)
    {
        cuts.Sort();
        for (int i = cuts.Count - 1; i > 0; i--)
        {
            if (cuts[i] - cuts[i - 1] < MergeCuts)
            {
                cuts.RemoveAt(i);
            }
        }
    }

    private static MeshBuilder For(Dictionary<string, MeshBuilder> builders, string texture)
    {
        if (!builders.TryGetValue(texture, out MeshBuilder? builder))
        {
            builder = new MeshBuilder();
            builders[texture] = builder;
        }

        return builder;
    }
}
