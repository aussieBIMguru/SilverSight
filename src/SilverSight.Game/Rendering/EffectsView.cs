using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Art;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Rendering;

/// <summary>
/// What shots leave behind: bullet marks on the world, one kind for each surface, kept in fixed-size pools
/// (BRIEF §4), and the brief streak of a tracer from the barrel to where the shot landed. Storage is set
/// aside once; a shot allocates nothing.
/// </summary>
public sealed partial class EffectsView : IDisposable
{
    /// <summary>Marks kept for each kind of surface; the oldest is replaced.</summary>
    public const int MarksPerSurface = 32;

    /// <summary>Half the width of a bullet mark, in metres.</summary>
    public const float MarkHalfSize = 0.07f;

    /// <summary>How far a mark stands off its surface, so the two don't fight for the same pixels.</summary>
    public const float MarkLift = 0.006f;

    /// <summary>Seconds a tracer shows.</summary>
    public const float TracerSeconds = 0.06f;

    private const int MaxTracers = 8;

    private static readonly Color TracerHot = new(255, 244, 200);
    private static readonly Color TracerCool = new(255, 190, 90);

    private readonly DynamicMesh[] _marks;
    private readonly Texture2D[] _textures;
    private readonly (N.Vector3 From, N.Vector3 To, float Left)[] _tracers = new (N.Vector3, N.Vector3, float)[MaxTracers];
    private int _nextTracer;

    /// <summary>Creates the pools.</summary>
    public EffectsView(GraphicsDevice device, TextureSet textures)
    {
        SurfaceKind[] kinds = Enum.GetValues<SurfaceKind>();
        _marks = new DynamicMesh[kinds.Length];
        _textures = new Texture2D[kinds.Length];
        foreach (SurfaceKind kind in kinds)
        {
            _marks[(int)kind] = new DynamicMesh(device, MarksPerSurface);
            _textures[(int)kind] = textures.Get(TextureFor(kind));
        }

        MakePuffs(device);
        _gritMesh = new DynamicMesh(device, MaxGrit);
        _caseMesh = new DynamicMesh(device, MaxCases);
    }

    /// <summary>Bullet marks on show.</summary>
    public int MarkCount => _marks.Sum(pool => pool.Count);

    /// <summary>The texture a bullet mark on a surface uses. Bodies are marked by the figure view instead.</summary>
    public static string TextureFor(SurfaceKind kind) => kind switch
    {
        SurfaceKind.Concrete => "decal_concrete",
        SurfaceKind.Wood => "decal_wood",
        SurfaceKind.Glass => "decal_glass",
        SurfaceKind.Flesh => "hit_mark",
        _ => "decal_metal",
    };

    /// <summary>Leaves a mark where a bullet struck the world, lit like the surface it is on.</summary>
    /// <param name="level">The level.</param>
    /// <param name="state">Its state.</param>
    /// <param name="position">Where it struck.</param>
    /// <param name="normal">The way the surface faces.</param>
    /// <param name="kind">What it is made of.</param>
    /// <param name="halfSize">Half the mark's width, in metres.</param>
    /// <param name="prop">The prop it is on, which it goes with; −1 for a wall or a floor. Nothing is left on what is never still (<see cref="SilverSight.Sim.Core.SimEvent.OnTheMove"/>).</param>
    public void AddMark(Level level, LevelState state, N.Vector3 position, N.Vector3 normal, SurfaceKind kind, float halfSize = MarkHalfSize, int prop = -1)
    {
        if (kind is SurfaceKind.Flesh or SurfaceKind.Water || prop == SilverSight.Sim.Core.SimEvent.OnTheMove)
        {
            return;
        }

        int room = level.FindRoom(position + normal * 0.05f);
        Color light = room >= 0 ? LightSampler.At(level, state, position, normal, room).ToColour() : Color.Gray;
        Leave(level, state, (int)kind, room, prop, WhollyOn(level, state, position, normal, room, halfSize).ToXna(), normal.ToXna(), halfSize, light);
    }

    /// <summary>Moves the marks in a room up with whoever is in it: a lift that is a car to each stop (RAID).</summary>
    public void CarryMarks(Room room, float up)
    {
        const float skin = 0.2f;
        float[] xs = [.. room.Def.Outline.Select(point => point.X)], zs = [.. room.Def.Outline.Select(point => point.Y)];
        BoundingBox box = new(new Vector3(xs.Min() - skin, room.Def.FloorY - skin, zs.Min() - skin), new Vector3(xs.Max() + skin, room.Def.CeilingY + skin, zs.Max() + skin));
        for (int pool = 0; pool < _marks.Length; pool++)
        {
            LetGo(pool, box);
            _marks[pool].Shift(box, Vector3.UnitY * up);
        }
    }

    /// <summary>How wide the scorch an explosion leaves is, as a share of its radius.</summary>
    public const float ScorchShare = 0.22f;

    /// <summary>
    /// Leaves a scorch on the floor under an explosion, if there is floor within a couple of metres: the
    /// concrete mark drawn large and dark. A first go; a texture of its own would be better.
    /// </summary>
    public void AddScorch(Level level, LevelState state, N.Vector3 position, float radius)
    {
        int room = level.FindRoom(position + N.Vector3.UnitY * 0.1f);
        if (room < 0 || !level.RayCast(state, position + N.Vector3.UnitY * 0.1f, -N.Vector3.UnitY, 2.5f, room, out RayHit hit))
        {
            return;
        }

        Leave(level, state, (int)SurfaceKind.Concrete, hit.Room, hit.Kind == RayHitKind.Prop ? hit.Index : -1, hit.Point.ToXna(), hit.Normal.ToXna(), radius * ScorchShare, new Color(26, 22, 20));
    }

    /// <summary>
    /// The four corners of a mark: a square flat on the surface, lifted a little off it, and turned by an
    /// amount that depends on where it is, so no two look the same.
    /// </summary>
    public static (Vector3 A, Vector3 B, Vector3 C, Vector3 D) MarkCorners(Vector3 position, Vector3 normal, float halfSize = MarkHalfSize)
    {
        Vector3 reference = MathF.Abs(normal.Y) > 0.9f ? Vector3.UnitX : Vector3.UnitY;
        Vector3 across = Vector3.Normalize(Vector3.Cross(reference, normal));
        Vector3 upward = Vector3.Cross(normal, across);

        float turn = (position.X * 12.9898f + position.Y * 78.233f + position.Z * 37.719f) % MathHelper.TwoPi;
        Vector3 right = (across * MathF.Cos(turn) + upward * MathF.Sin(turn)) * halfSize;
        Vector3 top = (upward * MathF.Cos(turn) - across * MathF.Sin(turn)) * halfSize;
        Vector3 centre = position + normal * MarkLift;
        return (centre - right + top, centre - right - top, centre + right - top, centre + right + top);
    }

    /// <summary>Starts a tracer from the barrel to where the shot landed.</summary>
    public void AddTracer(N.Vector3 from, N.Vector3 to)
    {
        _tracers[_nextTracer] = (from, to, TracerSeconds);
        _nextTracer = (_nextTracer + 1) % MaxTracers;
    }

    /// <summary>Fades the tracers by one frame.</summary>
    public void Update(float frameSeconds)
    {
        for (int i = 0; i < MaxTracers; i++)
        {
            _tracers[i].Left = MathF.Max(0f, _tracers[i].Left - frameSeconds);
        }

        UpdatePuffs(frameSeconds);
        UpdateGrit(frameSeconds);
        UpdateCases(frameSeconds);
    }

    /// <summary>Draws the bullet marks. The effect's camera, look and fog must be set. Returns the triangles drawn.</summary>
    /// <param name="device">The device.</param>
    /// <param name="world">The world effect.</param>
    /// <param name="level">The level.</param>
    /// <param name="state">Its state.</param>
    /// <param name="inView">The rooms in view: a mark goes with its room's walls, which aren't drawn when it isn't.</param>
    /// <param name="withTheEye">How far the eye is drawn from where the last step left it (<see cref="GearView.WithTheEye"/>).</param>
    public int DrawMarks(GraphicsDevice device, WorldEffect world, Level level, LevelState state, PortalView inView, N.Vector3 withTheEye)
    {
        MoveMarks(level, state, inView, withTheEye);
        int triangles = 0;
        world.SetWorld(Matrix.Identity);
        world.SetTint(Vector3.One);
        for (int i = 0; i < _marks.Length; i++)
        {
            if (_marks[i].Count > 0)
            {
                world.SetTexture(_textures[i]);
                triangles += world.Draw(device, _marks[i]);
            }
        }

        return triangles;
    }

    /// <summary>Adds the live tracers to a line batch: a streak that shortens towards its target as it fades.</summary>
    public void AddTracerLines(LineBatch lines)
    {
        foreach ((N.Vector3 from, N.Vector3 to, float left) in _tracers)
        {
            if (left <= 0f)
            {
                continue;
            }

            float gone = 1f - left / TracerSeconds;
            Vector3 start = N.Vector3.Lerp(from, to, gone * 0.7f).ToXna();
            Vector3 end = N.Vector3.Lerp(from, to, MathF.Min(1f, gone * 0.7f + 0.5f)).ToXna();
            lines.Add(start, end, gone < 0.5f ? TracerHot : TracerCool);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (DynamicMesh pool in _marks)
        {
            pool.Dispose();
        }

        _gritMesh.Dispose();
        _caseMesh.Dispose();
        DisposePuffs();
        DisposeMist();
    }
}
