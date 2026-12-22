using System.Numerics;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

/// <summary>A red mark where a shot landed, fixed to the body part it struck (D-24).</summary>
/// <param name="Part">The part.</param>
/// <param name="LocalPoint">Where on it, in the part's own space.</param>
/// <param name="LocalNormal">The face it is on.</param>
public readonly record struct BodyMark(BodyPart Part, Vector3 LocalPoint, Vector3 LocalNormal);

/// <summary>What changes about one figure while the level runs.</summary>
public sealed class FigureState
{
    /// <summary>Most hit marks kept on one figure; older ones are replaced.</summary>
    public const int MaxMarks = 8;

    /// <summary>Health; a normal guard has 100.</summary>
    public float Health { get; internal set; } = Figures.FullHealth;

    /// <summary>True while the hat is on the head.</summary>
    public bool HatOn { get; internal set; }

    /// <summary>True once the hat has been shot off and is flying or lying about.</summary>
    public bool HatLoose { get; internal set; }

    /// <summary>Where a loose hat is.</summary>
    public Vector3 HatPosition { get; internal set; }

    /// <summary>Where a loose hat was one step ago, for smooth drawing.</summary>
    public Vector3 PreviousHatPosition { get; internal set; }

    /// <summary>How far a loose hat has tumbled, in radians.</summary>
    public float HatTumble { get; internal set; }

    /// <summary>True once knocked out by a strike: down for good, but alive.</summary>
    public bool KnockedOut { get; internal set; }

    /// <summary>True while it has any health left; a knocked-out figure is still alive.</summary>
    public bool IsAlive => Health > 0f;

    /// <summary>True once it is on the floor, whether dead or knocked out.</summary>
    public bool IsDown => Health <= 0f || KnockedOut;

    /// <summary>Sim time at which it went down.</summary>
    public double DownAtSeconds { get; internal set; }

    /// <summary>Marks where shots landed.</summary>
    public List<BodyMark> Marks { get; } = new(MaxMarks);

    internal Vector3 HatVelocity;
    internal int NextMark;
}

/// <summary>What a shot did to a figure.</summary>
/// <param name="Figure">Which figure.</param>
/// <param name="Zone">The zone struck.</param>
/// <param name="Damage">Damage done.</param>
/// <param name="WentDown">Whether this shot took its last health.</param>
public readonly record struct FigureHit(int Figure, HitZone Zone, float Damage, bool WentDown);

/// <summary>
/// The level's posed characters as things in the sim: where their parts are at any moment, what a ray
/// strikes, and what a shot does. They take damage by zone, lose a hat that is hit, and drop to a "down"
/// pose at 0 health. Everything else a guard does (reactions, movement, senses) arrives in M4.
/// </summary>
public sealed class Figures
{
    /// <summary>Health of a normal guard.</summary>
    public const float FullHealth = 100f;

    /// <summary>Seconds a figure takes to settle into the down pose.</summary>
    public const float FallSeconds = 0.45f;

    /// <summary>Speed a hat leaves the head at, along the shot and upwards, in metres per second.</summary>
    public const float HatKnockSpeed = 3.2f;

    /// <summary>Height above a figure's feet where a blow lands, in metres.</summary>
    public const float StrikeHeight = 1.55f;

    private const float Gravity = 12f;
    private const float HatRestHeight = 0.04f;

    private readonly Level _level;
    private readonly FigureState[] _states;
    private readonly Pose _clipPose = new();
    private readonly Pose _pose = new();
    private readonly Matrix4x4[] _parts = new Matrix4x4[Skeleton.PartCount];

    /// <summary>Creates the state for every figure in a level.</summary>
    public Figures(Level level)
    {
        _level = level;
        _states = new FigureState[level.Figures.Count];
        for (int i = 0; i < _states.Length; i++)
        {
            _states[i] = new FigureState { HatOn = Outfit.Find(level.Figures[i].Def.Outfit).Hat is not null };
        }
    }

    /// <summary>State of each figure, in the level's order.</summary>
    public IReadOnlyList<FigureState> States => _states;

    /// <summary>Where a figure stands: feet on the ground, facing along its own −Z.</summary>
    public Matrix4x4 Root(int figure)
    {
        FigureDef def = _level.Figures[figure].Def;
        return Matrix4x4.CreateRotationY(def.YawDegrees * MathF.PI / 180f) * Matrix4x4.CreateTranslation(def.Position);
    }

    /// <summary>Writes a figure's pose at a time: its clip, or the fall into the down pose.</summary>
    public void PoseAt(int figure, double seconds, Pose into)
    {
        FigureState state = _states[figure];
        Poses.Find(_level.Figures[figure].Def.Clip).Sample(seconds, _clipPose);
        if (!state.IsDown)
        {
            into.CopyFrom(_clipPose);
            return;
        }

        float fallen = (float)Math.Clamp((seconds - state.DownAtSeconds) / FallSeconds, 0.0, 1.0);
        Pose.Blend(_clipPose, Poses.Down, fallen * fallen, into);
    }

    /// <summary>Where every part of a figure is in the world at a time.</summary>
    public void PlaceParts(int figure, double seconds, Span<Matrix4x4> into)
    {
        PoseAt(figure, seconds, _pose);
        _pose.PlaceParts(Skeleton.Human, Root(figure), into);
    }

    /// <summary>The nearest figure a ray strikes, and where on it.</summary>
    public bool RayCast(Vector3 origin, Vector3 direction, float maxDistance, double seconds, out int figure, out BodyHit hit)
    {
        figure = -1;
        hit = default;
        float nearest = maxDistance;
        for (int i = 0; i < _states.Length; i++)
        {
            // Skip figures the ray passes nowhere near; posing one costs sixteen matrices.
            Vector3 middle = _level.Figures[i].Def.Position + Vector3.UnitY;
            Vector3 toMiddle = middle - origin;
            float along = Vector3.Dot(toMiddle, direction);
            if (along < -2f || along > nearest + 2f || (toMiddle - direction * along).LengthSquared() > 4f)
            {
                continue;
            }

            PlaceParts(i, seconds, _parts);
            if (HitZones.RayCast(Skeleton.Human, _parts, origin, direction, nearest, _states[i].HatOn, out BodyHit bodyHit))
            {
                nearest = bodyHit.Distance;
                figure = i;
                hit = bodyHit;
            }
        }

        return figure >= 0;
    }

    /// <summary>Applies a shot that struck a figure: damage by zone, a mark, a lost hat, going down.</summary>
    /// <param name="figure">Which figure.</param>
    /// <param name="hit">Where it was struck.</param>
    /// <param name="damage">The shot's damage to a torso at this range.</param>
    /// <param name="shotDirection">The way the shot was travelling.</param>
    /// <param name="worldPoint">Where it struck, in the world.</param>
    /// <param name="seconds">Sim time.</param>
    /// <param name="events">Where to report a lost hat or a figure going down.</param>
    public FigureHit ApplyHit(
        int figure, in BodyHit hit, float damage, Vector3 shotDirection, Vector3 worldPoint, double seconds, List<SimEvent>? events)
    {
        FigureState state = _states[figure];
        HitZone zone = HitZones.ZoneOf(hit.Part);
        if (zone == HitZone.Hat)
        {
            state.HatOn = false;
            state.HatLoose = true;
            state.HatPosition = state.PreviousHatPosition = worldPoint;
            state.HatVelocity = shotDirection * HatKnockSpeed + Vector3.UnitY * HatKnockSpeed;
            events?.Add(new SimEvent(SimEventKind.HatShotOff, figure, worldPoint));
            return new FigureHit(figure, zone, 0f, false);
        }

        BodyMark mark = new(hit.Part, hit.LocalPoint, hit.LocalNormal);
        if (state.Marks.Count < FigureState.MaxMarks)
        {
            state.Marks.Add(mark);
        }
        else
        {
            state.Marks[state.NextMark++ % FigureState.MaxMarks] = mark;
        }

        // A knocked-out figure can still be shot; it is already down, so it doesn't go down again.
        bool wasUp = !state.IsDown;
        float dealt = damage * HitZones.DamageScale(zone);
        state.Health = MathF.Max(0f, state.Health - dealt);
        bool wentDown = wasUp && state.IsDown;
        if (wentDown)
        {
            state.DownAtSeconds = seconds;
            events?.Add(new SimEvent(SimEventKind.FigureDown, figure, worldPoint));
        }

        return new FigureHit(figure, zone, dealt, wentDown);
    }

    /// <summary>
    /// The nearest figure still on its feet that a strike from a point could reach: within reach, and within
    /// a cone about the way the striker faces. −1 if none.
    /// </summary>
    /// <param name="from">Where the striker's eye is.</param>
    /// <param name="yaw">Which way the striker faces.</param>
    /// <param name="reach">How far a strike reaches, in metres, measured across the floor.</param>
    /// <param name="coneCosine">How far off the centre line the figure may be, as a cosine.</param>
    public int FindInReach(Vector3 from, float yaw, float reach, float coneCosine)
    {
        Vector2 forward = new(-MathF.Sin(yaw), -MathF.Cos(yaw));
        int nearest = -1;
        float best = reach;
        for (int i = 0; i < _states.Length; i++)
        {
            Vector3 position = _level.Figures[i].Def.Position;
            Vector2 to = new(position.X - from.X, position.Z - from.Z);
            float distance = to.Length();

            // A step up or down still counts; a figure on the floor above or below doesn't.
            bool sameFloor = MathF.Abs(position.Y + StrikeHeight - from.Y) < 1.2f;
            bool ahead = distance < 0.2f || Vector2.Dot(to / distance, forward) >= coneCosine;
            if (!_states[i].IsDown && sameFloor && ahead && distance < best)
            {
                best = distance;
                nearest = i;
            }
        }

        return nearest;
    }

    /// <summary>
    /// Knocks a figure out with a blow: it goes down and stays down, alive. Returns false if it was already
    /// down.
    /// </summary>
    public bool KnockOut(int figure, double seconds, List<SimEvent>? events)
    {
        FigureState state = _states[figure];
        if (state.IsDown)
        {
            return false;
        }

        state.KnockedOut = true;
        state.DownAtSeconds = seconds;
        events?.Add(new SimEvent(SimEventKind.FigureKnockedOut, figure, StrikePoint(figure)));
        return true;
    }

    /// <summary>Where a blow lands on a standing figure: about the side of the head.</summary>
    public Vector3 StrikePoint(int figure) => _level.Figures[figure].Def.Position + Vector3.UnitY * StrikeHeight;

    /// <summary>Advances loose hats one step: they fly, fall and come to rest on the floor.</summary>
    public void Step(float stepSeconds)
    {
        for (int i = 0; i < _states.Length; i++)
        {
            FigureState state = _states[i];
            if (!state.HatLoose)
            {
                continue;
            }

            state.PreviousHatPosition = state.HatPosition;
            if (state.HatVelocity == Vector3.Zero)
            {
                continue;
            }

            Figure figure = _level.Figures[i];
            float floor = _level.Rooms[figure.Room].FloorAt(new Vector2(state.HatPosition.X, state.HatPosition.Z)) + HatRestHeight;
            state.HatVelocity -= Vector3.UnitY * (Gravity * stepSeconds);
            Vector3 next = state.HatPosition + state.HatVelocity * stepSeconds;

            // Stay in the figure's room: a wall stops it dead rather than letting it sail through.
            if (!_level.Rooms[figure.Room].ContainsPlan(new Vector2(next.X, next.Z)))
            {
                next = new Vector3(state.HatPosition.X, next.Y, state.HatPosition.Z);
                state.HatVelocity = new Vector3(0f, state.HatVelocity.Y, 0f);
            }

            state.HatTumble += 9f * stepSeconds;
            if (next.Y <= floor)
            {
                next.Y = floor;
                state.HatVelocity = Vector3.Zero;
                state.HatTumble = 0f;
            }

            state.HatPosition = next;
        }
    }
}
