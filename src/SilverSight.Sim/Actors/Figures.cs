using System.Numerics;
using SilverSight.Sim.Achievements;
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

    /// <summary>The outfit it is seen in just now in place of the one the level gave it, or null (<see cref="HeldDef.UntilFreedWears"/>).</summary>
    public string? Wears { get; internal set; }

    /// <summary>Health; a normal guard has 100.</summary>
    public float Health { get; internal set; } = Figures.FullHealth;

    /// <summary>True while a guard has his sword in his hand and not his gun (Guards.Sword.cs).</summary>
    public bool SwordOut { get; internal set; }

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

    /// <summary>Where its feet are now. A posed figure never moves; a guard does.</summary>
    public Vector3 Position { get; internal set; }

    /// <summary>Where its feet were one step ago, for smooth drawing.</summary>
    public Vector3 PreviousPosition { get; internal set; }

    /// <summary>Which way it faces, in radians; 0 faces −Z, positive turns left.</summary>
    public float Yaw { get; internal set; }

    /// <summary>Its facing one step ago.</summary>
    public float PreviousYaw { get; internal set; }

    /// <summary>The room its feet are in.</summary>
    public int Room { get; internal set; }

    /// <summary>
    /// True for someone who was in sight aboard something uncoupled and left behind: out of the level
    /// (<see cref="Absent"/>), but still drawn riding away in it until it is out of sight.
    /// </summary>
    public bool CarriedAway { get; internal set; }

    /// <summary>
    /// True once code has taken over its pose from the level's clip: a guard, or anyone told to play a clip.
    /// Until then its pose is a pure function of sim time.
    /// </summary>
    public bool Animated { get; internal set; }

    /// <summary>How an animated figure is held at this step.</summary>
    public Pose Pose { get; } = new();

    /// <summary>
    /// What it sinks into if it goes down where it is, in place of any fall: slumped in the seat it is
    /// sat in, or lying as it lay in a bed. Null for someone on their feet, who falls to the floor.
    /// </summary>
    public PoseClip? DownClip { get; internal set; }

    /// <summary>Id of the gun in its hand, or null. See <see cref="Weapons.Arsenal"/>.</summary>
    public string? Gun { get; internal set; }

    /// <summary>How far its arms have come up into the arms pose laid over its clip, 0..1.</summary>
    public float ArmsWeight { get; internal set; }

    /// <summary>Name of the clip an animated figure is playing.</summary>
    public string ClipName => Clip?.Name ?? string.Empty;

    /// <summary>True when a clip that doesn't loop has run to its end.</summary>
    public bool ClipFinished => Clip is { Loops: false } clip && ClipTime >= clip.Length;

    /// <summary>
    /// True for someone who is not there at all: a guard held back until the alarm, a hostage who has got
    /// away. Not drawn, not hit, not in anyone's way. (Gavin, 23 Dec 2026: "alarmed guards spawn at dead end
    /// rooms if needed but they aren't sitting there"; hostages "fade away and are saved".)
    /// </summary>
    public bool Absent { get; internal set; }

    /// <summary>True once the player has carried it (GameSim.Carry.cs): left in the dark, it is found only from close to.</summary>
    public bool Moved { get; internal set; }

    /// <summary>True once it is shut in a locker, and while the player carries it: not drawn, not hit and never found, but down all the same.</summary>
    public bool Stowed { get; internal set; }

    /// <summary>True while it stands in the way of the player and of other figures.</summary>
    public bool Solid => !IsDown && !Absent;

    /// <summary>
    /// True for someone the player walks through instead of round: a hostage following close behind, who
    /// must never be the reason a doorway can't be used (BRIEF §9). Still solid to everyone else, and to doors.
    /// </summary>
    public bool GivesWay { get; internal set; }

    /// <summary>
    /// True once a figure on the floor has finished falling. From then on it is never posed again, so a body
    /// that lies there all mission costs nothing.
    /// </summary>
    public bool Settled { get; internal set; }

    /// <summary>True for someone a bullet in the head only hurts as much as its damage says: a mission's one hard man, while he fights.</summary>
    public bool HeadProof { get; internal set; }

    /// <summary>True for somebody nothing brings down, in plates under their coat (AIRPORT's runner): a hit marks them and costs them nothing.</summary>
    public bool Unhurt { get; internal set; }

    /// <summary>How many hits somebody nothing brings down has shrugged off.</summary>
    public int Shrugged { get; internal set; }

    internal Vector3 HatVelocity;
    internal int NextMark;
    internal PoseClip? Clip;
    internal double ClipTime;
    internal float ClipRate = 1f;
    internal readonly Pose From = new();
    internal float BlendSeconds;
    internal float BlendTime;
    internal Pose? Arms;
    internal float ArmsTarget;
}

/// <summary>What a shot did to a figure.</summary>
/// <param name="Figure">Which figure.</param>
/// <param name="Zone">The zone struck.</param>
/// <param name="Damage">Damage done.</param>
/// <param name="WentDown">Whether this shot took its last health.</param>
/// <param name="Staggered">Whether it was a bullet in the head that only staggered him (R39).</param>
public readonly record struct FigureHit(int Figure, HitZone Zone, float Damage, bool WentDown, bool Staggered = false);

/// <summary>
/// The level's posed characters as things in the sim: where their parts are at any moment, what a ray
/// strikes, and what a shot does. They take damage by zone, lose a hat that is hit, and drop to a "down"
/// pose at 0 health. Everything else a guard does (reactions, movement, senses) arrives in M4.
/// </summary>
/// <remarks>Playing and blending clips is in <c>Figures.Animate.cs</c>.</remarks>
public sealed partial class Figures
{
    /// <summary>Health of a normal guard.</summary>
    public const float FullHealth = 100f;

    /// <summary>Seconds a figure takes to settle into the down pose.</summary>
    public const float FallSeconds = 0.45f;

    /// <summary>Speed a hat leaves the head at, along the shot and upwards, in metres per second.</summary>
    public const float HatKnockSpeed = 3.2f;

    /// <summary>Height above a figure's feet where a blow lands, in metres.</summary>
    public const float StrikeHeight = 1.55f;

    /// <summary>Radius of a standing figure, for what it blocks, in metres.</summary>
    public const float BodyRadius = 0.3f;

    /// <summary>Seconds one clip takes to blend into the next unless the caller says otherwise.</summary>
    public const float DefaultBlendSeconds = 0.18f;

    /// <summary>How fast the arms come up into, or drop out of, a pose laid over the clip: the whole way in 1/this seconds.</summary>
    public const float ArmsPerSecond = 5f;

    private const float Gravity = 12f;
    private const float HatRestHeight = 0.04f;

    private static readonly BodyPart[] ArmParts =
    [
        BodyPart.UpperArmLeft, BodyPart.LowerArmLeft, BodyPart.HandLeft,
        BodyPart.UpperArmRight, BodyPart.LowerArmRight, BodyPart.HandRight,
    ];

    private readonly Level _level;
    private readonly FigureState[] _states;

    // Each figure's build, from its outfit: a body is hit where that build is drawn.
    private readonly Skeleton[] _skeletons;
    private readonly Pose _clipPose = new();
    private readonly Pose _pose = new();
    private readonly Matrix4x4[] _parts = new Matrix4x4[Skeleton.PartCount];
    private double _seconds;
    private readonly Harm[] _downBy;

    /// <summary>What is being done to people just now: whoever goes down while it says so is put down to it. Nothing, unless the player is at something.</summary>
    internal Harm Doing { get; set; }

    /// <summary>What put a figure down, if it is down.</summary>
    public Harm DownBy(int figure) => _downBy[figure];

    /// <summary>Creates the state for every figure in a level.</summary>
    public Figures(Level level)
    {
        _level = level;
        _states = new FigureState[level.Figures.Count];
        _skeletons = new Skeleton[level.Figures.Count];
        _downBy = new Harm[level.Figures.Count];
        for (int i = 0; i < _states.Length; i++)
        {
            Figure figure = level.Figures[i];
            float yaw = figure.Def.YawDegrees * MathF.PI / 180f;
            _skeletons[i] = Outfit.Find(figure.Def.Outfit).Skeleton;
            _states[i] = new FigureState
            {
                HatOn = Outfit.Find(figure.Def.Outfit).Hat is not null,
                Position = figure.Def.Position,
                PreviousPosition = figure.Def.Position,
                Yaw = yaw,
                PreviousYaw = yaw,
                Room = figure.Room,
            };
        }
    }

    /// <summary>State of each figure, in the level's order.</summary>
    public IReadOnlyList<FigureState> States => _states;

    /// <summary>Where a figure stands: feet on the ground, facing along its own −Z.</summary>
    public Matrix4x4 Root(int figure)
    {
        FigureState state = _states[figure];
        return Matrix4x4.CreateRotationY(state.Yaw) * Matrix4x4.CreateTranslation(state.Position);
    }

    /// <summary>Where a figure stands part-way between the last step and this one, for smooth drawing.</summary>
    /// <param name="figure">Which figure.</param>
    /// <param name="alpha">0 gives the last step, 1 this one.</param>
    public Matrix4x4 RootBetweenSteps(int figure, float alpha)
    {
        FigureState state = _states[figure];
        float turn = MathF.IEEERemainder(state.Yaw - state.PreviousYaw, MathF.Tau);
        return Matrix4x4.CreateRotationY(state.PreviousYaw + turn * alpha)
            * Matrix4x4.CreateTranslation(Vector3.Lerp(state.PreviousPosition, state.Position, alpha));
    }

    /// <summary>Puts a gun in a figure's hand, or takes it away.</summary>
    public void SetGun(int figure, string? gunId) => _states[figure].Gun = gunId;

    /// <summary>Takes a posed figure out of a scene, or brings it into one (the epilogue, R59). Not for anybody with a part to play.</summary>
    public void SetAbsent(int figure, bool absent) => _states[figure].Absent = absent;

    /// <summary>Moves a figure. For whoever walks it about; a posed figure is never moved.</summary>
    public void Place(int figure, Vector3 position, float yaw, int room)
    {
        FigureState state = _states[figure];
        state.Position = position;
        state.Yaw = yaw;
        state.Room = room;
    }

    /// <summary>Makes a figure whole again, on its feet with its hat on and no mark on it: a man of a pursuit used a second time.</summary>
    internal void Renew(int figure)
    {
        FigureState state = _states[figure];
        state.Health = FullHealth;
        state.KnockedOut = false;
        state.DownAtSeconds = 0.0;
        state.DownClip = null;
        state.Settled = false;
        state.Moved = false;
        state.Stowed = false;
        state.HatOn = Outfit.Find(_level.Figures[figure].Def.Outfit).Hat is not null;
        state.HatLoose = false;
        state.Marks.Clear();
        state.NextMark = 0;
        SetArms(figure, null);
    }

    /// <summary>Marks where a figure is now as where it was a step ago. Call before moving it.</summary>
    public void RememberPlace(int figure)
    {
        FigureState state = _states[figure];
        state.PreviousPosition = state.Position;
        state.PreviousYaw = state.Yaw;
    }

    /// <summary>
    /// Writes a figure's pose: an animated figure's as it stands at this step; otherwise its level clip at
    /// <paramref name="seconds"/>, or the fall into the down pose.
    /// </summary>
    public void PoseAt(int figure, double seconds, Pose into)
    {
        FigureState state = _states[figure];
        if (state.Animated)
        {
            into.CopyFrom(state.Pose);
            return;
        }

        Poses.Find(_level.Figures[figure].Def.Clip).Sample(seconds, _clipPose);
        if (!state.IsDown)
        {
            into.CopyFrom(_clipPose);
            return;
        }

        float fallen = (float)Math.Clamp((seconds - state.DownAtSeconds) / FallSeconds, 0.0, 1.0);
        if (state.DownClip is PoseClip rests)
        {
            rests.Sample(rests.Length, _downPose);
        }

        Pose.Blend(_clipPose, state.DownClip is null ? Poses.Down : _downPose, fallen * fallen, into);
    }

    /// <summary>Where every part of a figure is in the world at a time.</summary>
    public void PlaceParts(int figure, double seconds, Span<Matrix4x4> into)
    {
        PoseAt(figure, seconds, _pose);
        _pose.PlaceParts(_skeletons[figure], Root(figure), into);
    }

    /// <summary>A figure's build: its body and what hangs from its hips.</summary>
    public Skeleton SkeletonOf(int figure) => _skeletons[figure];

    /// <summary>The nearest figure a ray strikes, and where on it. One figure may be passed over as if they were not there.</summary>
    public bool RayCast(Vector3 origin, Vector3 direction, float maxDistance, double seconds, out int figure, out BodyHit hit, int except = -1)
    {
        figure = -1;
        hit = default;
        float nearest = maxDistance;
        for (int i = 0; i < _states.Length; i++)
        {
            // Skip figures the ray passes nowhere near; posing one costs sixteen matrices.
            if (_states[i].Absent || _states[i].Stowed || i == except)
            {
                continue;
            }

            Vector3 middle = _states[i].Position + Vector3.UnitY;
            Vector3 toMiddle = middle - origin;
            float along = Vector3.Dot(toMiddle, direction);
            if (along < -2f || along > nearest + 2f || (toMiddle - direction * along).LengthSquared() > 4f)
            {
                continue;
            }

            PlaceParts(i, seconds, _parts);
            if (HitZones.RayCast(_skeletons[i], _parts, origin, direction, nearest, _states[i].HatOn, out BodyHit bodyHit))
            {
                nearest = bodyHit.Distance;
                figure = i;
                hit = bodyHit;
            }
        }

        return figure >= 0;
    }

    /// <summary>How far up the head a helmet's rim is, in metres from the neck: the top half of it is covered.</summary>
    public const float HelmetRim = 0.145f;

    /// <summary>Whether a hit landed on a helmet that stops rounds (<see cref="Outfit.Helmet"/>), still on its owner's head.</summary>
    public bool HelmetCovers(int figure, in BodyHit hit) =>
        _states[figure].HatOn && (hit.Part == BodyPart.Hat || (hit.Part == BodyPart.Head && hit.LocalPoint.Y >= HelmetRim))
        && Outfit.Find(_level.Figures[figure].Def.Outfit).Helmet;

    /// <summary>Applies a shot that struck a figure: damage by zone, a mark, a lost hat, going down.</summary>
    /// <param name="figure">Which figure.</param>
    /// <param name="hit">Where it was struck.</param>
    /// <param name="damage">The shot's damage to a torso at this range.</param>
    /// <param name="shotDirection">The way the shot was travelling.</param>
    /// <param name="worldPoint">Where it struck, in the world.</param>
    /// <param name="seconds">Sim time.</param>
    /// <param name="events">Where to report a lost hat or a figure going down.</param>
    /// <param name="headKills">
    /// Whether this round kills outright if it lands on the head: true for any single bullet, at any range
    /// and from any gun; false for one pellet of a shotgun's nine, which does four times its damage instead.
    /// </param>
    /// <param name="headStaggers">
    /// True to let a man survive this round in the head, reeling: it costs him what it would have done to his
    /// chest. If even that would kill him, it kills. Who is let off is <see cref="Guards.HeadShotStaggers"/>'s to say.
    /// </param>
    /// <param name="pierces">True for a round that goes through a helmet as if it were not there (<see cref="Weapons.WeaponDefinition.PiercesHelmets"/>).</param>
    /// <param name="byPlayer">True for the player's own round, which a helmet that rings says in its detail.</param>
    public FigureHit ApplyHit(
        int figure, in BodyHit hit, float damage, Vector3 shotDirection, Vector3 worldPoint, double seconds, List<SimEvent>? events,
        bool headKills = true, bool headStaggers = false, bool pierces = false, bool byPlayer = false)
    {
        FigureState state = _states[figure];
        bool helmet = HelmetCovers(figure, hit);
        HitZone zone = !helmet ? HitZones.ZoneOf(hit.Part) : pierces ? HitZone.Head : HitZone.Hat;
        if (zone == HitZone.Hat)
        {
            if (helmet)
            {
                events?.Add(new SimEvent(SimEventKind.HelmetRang, figure, worldPoint, Detail: byPlayer ? 1 : 0));
            }

            state.HatOn = false;
            state.HatLoose = true;
            state.HatPosition = state.PreviousHatPosition = worldPoint;
            state.HatVelocity = shotDirection * HatKnockSpeed + Vector3.UnitY * HatKnockSpeed;
            events?.Add(new SimEvent(SimEventKind.HatShotOff, figure, worldPoint));
            return new FigureHit(figure, zone, 0f, false, Staggered: helmet && !state.IsDown);
        }

        if (state.Unhurt)
        {
            state.Shrugged++;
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

        // A bullet in the head kills: any gun, any range, however tough the difficulty has made him
        // (Gavin, play-test of R9; CAMPAIGN: "a head shot still kills"). A single shotgun pellet does so only
        // if four times its damage would kill an ordinary guard. On the harder settings a man who knew it was
        // coming may be let off the first (Gavin, 27 Dec 2026).
        bool staggered = headStaggers && zone == HitZone.Head && wasUp && damage > 0f && damage < state.Health;
        if (staggered)
        {
            dealt = damage;
        }
        else if (zone == HitZone.Head && damage > 0f && !state.HeadProof && (headKills || dealt >= FullHealth))
        {
            dealt = MathF.Max(dealt, state.Health);
        }

        state.Health = MathF.Max(0f, state.Health - dealt);
        bool wentDown = wasUp && state.IsDown;
        if (wentDown)
        {
            state.DownAtSeconds = seconds;
            FallDown(figure);
            events?.Add(new SimEvent(SimEventKind.FigureDown, figure, worldPoint));
        }

        return new FigureHit(figure, zone, dealt, wentDown, staggered);
    }

    /// <summary>
    /// The nearest figure still on its feet that a strike from a point could reach: within reach, and within
    /// a cone about the way the striker faces. −1 if none.
    /// </summary>
    /// <param name="from">Where the striker's eye is.</param>
    /// <param name="yaw">Which way the striker faces.</param>
    /// <param name="reach">How far a strike reaches, in metres, measured across the floor.</param>
    /// <param name="coneCosine">How far off the centre line the figure may be, as a cosine.</param>
    /// <param name="except">A figure to pass over, or −1.</param>
    public int FindInReach(Vector3 from, float yaw, float reach, float coneCosine, int except = -1)
    {
        Vector2 forward = new(-MathF.Sin(yaw), -MathF.Cos(yaw));
        int nearest = -1;
        float best = reach;
        for (int i = 0; i < _states.Length; i++)
        {
            Vector3 position = _states[i].Position;
            Vector2 to = new(position.X - from.X, position.Z - from.Z);
            float distance = to.Length();

            // A step up or down still counts; a figure on the floor above or below doesn't.
            bool sameFloor = MathF.Abs(position.Y + StrikeHeight - from.Y) < 1.2f;
            bool ahead = distance < 0.2f || Vector2.Dot(to / distance, forward) >= coneCosine;
            if (!_states[i].IsDown && i != except && sameFloor && ahead && distance < best)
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
        if (state.IsDown || Shrugs(state))
        {
            return false;
        }

        state.KnockedOut = true;
        state.DownAtSeconds = seconds;
        FallDown(figure);
        events?.Add(new SimEvent(SimEventKind.FigureKnockedOut, figure, StrikePoint(figure)));
        return true;
    }

    /// <summary>Whether somebody takes a blow and thinks nothing of it (<see cref="FigureState.Unhurt"/>).</summary>
    private static bool Shrugs(FigureState state)
    {
        state.Shrugged += state.Unhurt ? 1 : 0;
        return state.Unhurt;
    }

    /// <summary>Where a blow lands on a standing figure: about the side of the head.</summary>
    public Vector3 StrikePoint(int figure) => _states[figure].Position + Vector3.UnitY * StrikeHeight;

    /// <summary>Hurts a figure without a bullet: a blow. Returns true if it took its last health.</summary>
    public bool Hurt(int figure, float damage, double seconds, List<SimEvent>? events)
    {
        FigureState state = _states[figure];
        if (state.IsDown || Shrugs(state))
        {
            return false;
        }

        state.Health = MathF.Max(0f, state.Health - damage);
        if (!state.IsDown)
        {
            return false;
        }

        state.DownAtSeconds = seconds;
        FallDown(figure);
        events?.Add(new SimEvent(SimEventKind.FigureDown, figure, StrikePoint(figure)));
        return true;
    }

    /// <summary>Kills somebody who is lying knocked out: they are down already, so nothing falls and nothing is said. Returns false for anybody else.</summary>
    public bool FinishOff(int figure)
    {
        FigureState state = _states[figure];
        if (!state.KnockedOut || !state.IsAlive)
        {
            return false;
        }

        state.Health = 0f;
        return true;
    }

    /// <summary>Knocks a hat off without a bullet: it drops beside its owner.</summary>
    public void DropHat(int figure, Vector3 push)
    {
        FigureState state = _states[figure];
        if (!state.HatOn)
        {
            return;
        }

        state.HatOn = false;
        state.HatLoose = true;
        state.HatPosition = state.PreviousHatPosition = state.Position + Vector3.UnitY * 1.75f;
        state.HatVelocity = push;
    }

    /// <summary>
    /// Advances one step: loose hats fly, fall and come to rest, and every animated figure that hasn't
    /// settled on the floor is posed.
    /// </summary>
    public void Step(float stepSeconds)
    {
        _seconds += stepSeconds;
        for (int i = 0; i < _states.Length; i++)
        {
            FigureState state = _states[i];
            if (state.Animated && !state.Settled)
            {
                Animate(state, stepSeconds);
            }

            if (!state.HatLoose)
            {
                continue;
            }

            state.PreviousHatPosition = state.HatPosition;
            if (state.HatVelocity == Vector3.Zero)
            {
                continue;
            }

            float floor = _level.Rooms[state.Room].FloorAt(new Vector2(state.HatPosition.X, state.HatPosition.Z)) + HatRestHeight;
            state.HatVelocity -= Vector3.UnitY * (Gravity * stepSeconds);
            Vector3 next = state.HatPosition + state.HatVelocity * stepSeconds;

            // Stay in the figure's room: a wall stops it dead rather than letting it sail through.
            if (!_level.Rooms[state.Room].ContainsPlan(new Vector2(next.X, next.Z)))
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
