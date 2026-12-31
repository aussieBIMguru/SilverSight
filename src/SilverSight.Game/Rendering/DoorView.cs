using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Art;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Rendering;

/// <summary>
/// One door's leaf: a thin slab built once, then placed each redraw from how far the sim says it is open.
/// It is lit by one colour sampled at its middle, since baked vertex light can't follow something that moves.
/// </summary>
public sealed class DoorView : IDisposable
{
    /// <summary>Thickness of a door leaf in metres.</summary>
    public const float Thickness = 0.08f;

    /// <summary>How much of its width or height a sliding or lifting door travels: a sliver stays in view.</summary>
    public const float Travel = 0.94f;

    /// <summary>How far a swing door opens, in degrees.</summary>
    public const float SwingDegrees = 100f;

    /// <summary>Doors with a number or an arrow on them, and their handle in the middle or none: they are never drawn the other way round.</summary>
    private static readonly string[] ReadsOneWay = ["hatch_steel", "ticket_gate"];

    private readonly Mesh _mesh;
    private readonly Texture2D _texture;
    private readonly DoorKind _kind;
    /// <summary>Most bullet marks kept on one door; the oldest is replaced.</summary>
    public const int MaxMarks = 16;

    private readonly (Vector3 Local, bool Front, SurfaceKind Kind)[] _marks = new (Vector3, bool, SurfaceKind)[MaxMarks];
    private readonly Mesh _mark;
    private readonly Texture2D[] _markTextures;
    private int _markCount;
    private int _nextMark;
    private readonly Matrix _placement;
    private readonly float _width;
    private readonly float _height;
    private readonly Vector3 _middle;
    private readonly Vector3 _towardsRoomA;
    private Vector3 _lightA = Vector3.One;
    private Vector3 _lightB = Vector3.One;

    /// <summary>Builds the leaf for a door.</summary>
    public DoorView(GraphicsDevice device, Level level, int doorIndex, TextureSet textures)
    {
        Index = doorIndex;
        Portal portal = level.Portals[level.Doors[doorIndex]];
        DoorDef def = portal.Def.Door!;
        _kind = def.Kind;
        _texture = textures.Get(def.Texture);
        _width = N.Vector2.Distance(portal.A, portal.B);
        _height = LeafHeight(portal);

        // Built in its own space: X along the opening from the hinge side, Y up from the sill.
        _mesh = BuildLeaf(def, _width, _height).Upload(device);

        // One small square, facing +Z, drawn once for each bullet mark on the leaf.
        const float half = EffectsView.MarkHalfSize;
        MeshBuilder mark = new();
        mark.AddTriangle(new Vector3(-half, half, 0f), new Vector3(-half, -half, 0f), new Vector3(half, -half, 0f), new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), Color.White);
        mark.AddTriangle(new Vector3(-half, half, 0f), new Vector3(half, -half, 0f), new Vector3(half, half, 0f), new Vector2(0, 0), new Vector2(1, 1), new Vector2(1, 0), Color.White);
        _mark = mark.Upload(device);
        SurfaceKind[] kinds = Enum.GetValues<SurfaceKind>();
        _markTextures = new Texture2D[kinds.Length];
        foreach (SurfaceKind kind in kinds)
        {
            _markTextures[(int)kind] = textures.Get(EffectsView.TextureFor(kind));
        }

        N.Vector2 middle = (portal.A + portal.B) / 2f;
        N.Vector2 intoA = level.Rooms[portal.RoomA].Edges[portal.EdgeA].InwardNormal;
        _middle = new Vector3(middle.X, portal.Sill, middle.Y);
        _towardsRoomA = new Vector3(intoA.X, 0f, intoA.Y);

        N.Vector2 along = N.Vector2.Normalize(portal.B - portal.A);
        float turn = MathF.Atan2(-along.Y, along.X);
        _placement = Matrix.CreateRotationY(turn) * Matrix.CreateTranslation(portal.A.X, portal.Sill, portal.A.Y);
    }

    /// <summary>
    /// A shut leaf in its own space: X along the opening from the hinge side, Y up from the sill. A door that is a picture of a door is
    /// fitted to the leaf whole. It used to be laid on at the leaf's height both ways, so a leaf 1.2 m wide showed the left half of its
    /// picture and no handle, and each piece round a window began the picture again. A door that is only a surface (a hidden one, the
    /// same as its wall) keeps its own proportions.
    /// </summary>
    /// <param name="def">The door.</param>
    /// <param name="width">Width of the leaf.</param>
    /// <param name="height">Height of the leaf.</param>
    public static MeshBuilder BuildLeaf(DoorDef def, float width, float height)
    {
        MeshBuilder builder = new();
        float back = -Thickness / 2f, front = Thickness / 2f, most = MathF.Max(width, height);
        bool picture = WholePictures.Is(def.Texture), fromHinge = picture && !ReadsOneWay.Contains(def.Texture);
        Vector2 metres = picture ? new Vector2(width, height) : new Vector2(most);

        void Piece(float x0, float y0, float x1, float y1)
        {
            // Both have the top of the leaf at the top of the texture. Across, a door's picture starts at the hinge on either side,
            // so its handle, painted on the right, is at the edge that opens; anything else reads from its own left.
            Vector3 min = new(x0, y0, back), max = new(x1, y1, front);
            (float farLeft, float farRight) = fromHinge ? (x1, x0) : (width - x1, width - x0);
            float top = (height - y1) / metres.Y, bottom = (height - y0) / metres.Y, edge = Thickness / most;
            builder.AddBoxFace(min, max, BoxSide.Back, new Vector2(x0 / metres.X, top), new Vector2(x1 / metres.X, bottom))
                .AddBoxFace(min, max, BoxSide.Front, new Vector2(farLeft / metres.X, top), new Vector2(farRight / metres.X, bottom))
                .AddBoxFace(min, max, BoxSide.Left, new Vector2(0f, top), new Vector2(edge, bottom))
                .AddBoxFace(min, max, BoxSide.Right, new Vector2(0f, top), new Vector2(edge, bottom))
                .AddBoxFace(min, max, BoxSide.Top, new Vector2(x0 / metres.X, 0f), new Vector2(x1 / metres.X, edge))
                .AddBoxFace(min, max, BoxSide.Bottom, new Vector2(x0 / metres.X, 0f), new Vector2(x1 / metres.X, edge));
        }

        if (!def.Window)
        {
            Piece(0f, 0f, width, height);
            return builder;
        }

        // A vision panel: the leaf is built as four pieces round a hole at head height.
        float left = width / 2f - DoorRules.WindowHalfWidth, right = width / 2f + DoorRules.WindowHalfWidth;
        float foot = def.Slot ? DoorRules.SlotTop : 0f;
        Piece(0f, foot, width, DoorRules.WindowBottom);
        if (def.Slot)
        {
            // The two feet either side of the slot under it.
            Piece(0f, 0f, width / 2f - DoorRules.SlotHalfWidth, foot);
            Piece(width / 2f + DoorRules.SlotHalfWidth, 0f, width, foot);
        }

        Piece(0f, DoorRules.WindowTop, width, height);
        Piece(0f, DoorRules.WindowBottom, left, DoorRules.WindowTop);
        Piece(right, DoorRules.WindowBottom, width, DoorRules.WindowTop);
        return builder;
    }

    /// <summary>How tall a gate between two pieces of open ground is drawn, in metres.</summary>
    public const float OpenAirLeafMetres = 2.2f;

    /// <summary>
    /// How tall a door's leaf is drawn. It fills its opening, except between two rooms under the open sky:
    /// that opening has no top (<see cref="Level.OpenSkyHead"/>, sixty metres up), and a gate built to it
    /// was a pillar into the clouds with one mesh stretched up it (Gavin, 25 Dec 2026, FREIGHTER's last door).
    /// </summary>
    public static float LeafHeight(Portal portal)
    {
        float opening = portal.Head - portal.Sill;
        return portal.Head >= Level.OpenSkyHead ? MathF.Min(opening, OpenAirLeafMetres) : opening;
    }

    /// <summary>Which door this is.</summary>
    public int Index { get; }

    /// <summary>Samples the light at the door's middle again: at load and when a lamp breaks.</summary>
    public void Relight(Level level, LevelState state)
    {
        Portal portal = level.Portals[level.Doors[Index]];
        N.Vector2 middle = (portal.A + portal.B) / 2f;
        N.Vector3 point = new(middle.X, portal.Sill + _height / 2f, middle.Y);

        // A door has a room on each side, often lit quite differently. Keep both, and draw with the light of
        // whichever side the camera is on.
        _lightA = LightSampler.At(level, state, point, N.Vector3.Zero, portal.RoomA).ToXna();
        _lightB = LightSampler.At(level, state, point, N.Vector3.Zero, portal.RoomB).ToXna();
    }

    /// <summary>Draws the leaf where it is now and returns its triangle count.</summary>
    /// <param name="device">The graphics device.</param>
    /// <param name="world">The world shader, with camera, look and fog set.</param>
    /// <param name="open">How far it is open, 0..1.</param>
    /// <param name="eye">Where the camera is, to pick which room's light falls on the side in view.</param>
    public int Draw(GraphicsDevice device, WorldEffect world, float open, Vector3 eye)
    {
        bool onSideA = Vector3.Dot(eye - _middle, _towardsRoomA) >= 0f;
        Matrix leaf = LeafMatrix(_kind, open, _width, _height, _placement);

        world.SetWorld(leaf);
        world.SetTint(onSideA ? _lightA : _lightB);
        world.SetTexture(_texture);
        world.Draw(device, _mesh);
        int triangles = _mesh.TriangleCount;

        // Bullet marks, each fixed to the leaf, so they slide, lift or swing with it.
        for (int i = 0; i < _markCount; i++)
        {
            (Vector3 local, bool front, SurfaceKind kind) = _marks[i];

            // The mark's mesh faces +Z; turn it round for the other face, and by a different amount each.
            float roll = (local.X * 12.9898f + local.Y * 78.233f) % MathHelper.TwoPi;
            Matrix onLeaf = Matrix.CreateRotationZ(roll) * Matrix.CreateRotationY(front ? 0f : MathHelper.Pi) * Matrix.CreateTranslation(local);
            world.SetWorld(onLeaf * leaf);
            world.SetTexture(_markTextures[(int)kind]);
            world.Draw(device, _mark);
            triangles += _mark.TriangleCount;
        }

        return triangles;
    }

    /// <summary>
    /// Leaves a bullet mark on the leaf, where it is now. Does nothing if the shot passed the leaf's edge
    /// (a door part-way open). When the leaf is full of marks the oldest is replaced.
    /// </summary>
    /// <param name="worldPoint">Where the bullet struck, in the world.</param>
    /// <param name="worldNormal">The face it struck, pointing back towards the gun.</param>
    /// <param name="open">How far the door was open at that moment, 0..1.</param>
    /// <param name="kind">What the door is made of, for the look of the mark.</param>
    public void AddMark(Vector3 worldPoint, Vector3 worldNormal, float open, SurfaceKind kind)
    {
        Matrix leaf = LeafMatrix(_kind, open, _width, _height, _placement);
        if (!MarkOnLeaf(worldPoint, worldNormal, leaf, _width, _height, out Vector3 local, out bool front))
        {
            return;
        }

        _marks[_nextMark] = (local, front, kind);
        _nextMark = (_nextMark + 1) % MaxMarks;
        _markCount = Math.Min(_markCount + 1, MaxMarks);
    }

    /// <summary>
    /// Where a door's leaf is in the world for how far it is open: slid along the doorway, lifted, or swung
    /// on its hinge.
    /// </summary>
    /// <param name="kind">How the door moves.</param>
    /// <param name="open">How far it is open, 0..1.</param>
    /// <param name="width">Width of the leaf.</param>
    /// <param name="height">Height of the leaf.</param>
    /// <param name="placement">Where the shut leaf's hinge-side bottom corner is, and which way the doorway runs.</param>
    public static Matrix LeafMatrix(DoorKind kind, float open, float width, float height, Matrix placement)
    {
        Matrix moved = kind switch
        {
            DoorKind.Slide => Matrix.CreateTranslation(-open * width * Travel, 0f, 0f),
            DoorKind.Lift => Matrix.CreateTranslation(0f, open * height * Travel, 0f),
            _ => Matrix.CreateRotationY(MathHelper.ToRadians(open * SwingDegrees)),
        };
        return moved * placement;
    }

    /// <summary>
    /// Turns a bullet strike in the world into a place on the leaf: in the leaf's own space, on the face that
    /// was shot and just proud of it. False if the point is off the leaf.
    /// </summary>
    /// <param name="worldPoint">Where the bullet struck.</param>
    /// <param name="worldNormal">The face it struck, pointing back towards the gun.</param>
    /// <param name="leaf">Where the leaf is now, from <see cref="LeafMatrix"/>.</param>
    /// <param name="width">Width of the leaf.</param>
    /// <param name="height">Height of the leaf.</param>
    /// <param name="local">The mark's place in the leaf's own space.</param>
    /// <param name="front">True if it is on the leaf's +Z face.</param>
    public static bool MarkOnLeaf(
        Vector3 worldPoint, Vector3 worldNormal, Matrix leaf, float width, float height, out Vector3 local, out bool front)
    {
        Matrix toLeaf = Matrix.Invert(leaf);
        Vector3 point = Vector3.Transform(worldPoint, toLeaf);
        front = Vector3.TransformNormal(worldNormal, toLeaf).Z >= 0f;

        // The sim strikes the doorway's middle plane; the face is half the leaf's thickness out from it.
        // And all of the mark is on it: half of one at the edge would hang in the air once the door is open.
        const float half = EffectsView.MarkHalfSize;
        local = new Vector3(Math.Clamp(point.X, half, MathF.Max(half, width - half)), Math.Clamp(point.Y, half, MathF.Max(half, height - half)), (front ? 1f : -1f) * (Thickness / 2f + EffectsView.MarkLift));
        return point.X >= 0f && point.X <= width && point.Y >= 0f && point.Y <= height;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _mesh.Dispose();
        _mark.Dispose();
    }
}
