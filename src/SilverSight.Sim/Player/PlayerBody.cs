using System.Numerics;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Player;

/// <summary>
/// The player's body: an upright cylinder that runs, crouches, makes a small jump, slides along walls, takes
/// steps and ramps in its stride, climbs ladders and stands on props. Axes: +Y up; yaw 0 faces −Z.
/// </summary>
public sealed partial class PlayerBody
{
    /// <summary>Longest plan move made in one go, as a part of the radius; faster moves are split up.</summary>
    private const float SubstepFraction = 0.5f;

    private const float GroundSnap = 0.02f;

    private readonly PlayerTuning _tuning;
    private readonly BodyCollider _collider = new();
    private CommandButtons _previousButtons;
    private float _stepOffset;
    private float _previousStepOffset;
    private float _ladderLockout;

    /// <summary>Puts a body on the floor at a plan position.</summary>
    /// <param name="level">The level.</param>
    /// <param name="position">Where its feet are. Dropped to the floor if it starts in a room.</param>
    /// <param name="yaw">Facing in radians.</param>
    /// <param name="tuning">Feel numbers; the defaults if null.</param>
    public PlayerBody(Level level, Vector3 position, float yaw, PlayerTuning? tuning = null)
    {
        _tuning = tuning ?? PlayerTuning.Default;
        Yaw = yaw;
        Room = level.FindRoom(position + Vector3.UnitY * 0.1f);
        if (Room >= 0)
        {
            position.Y = level.Rooms[Room].FloorAt(new Vector2(position.X, position.Z));
            Grounded = true;
        }

        Height = PreviousHeight = HeightAt(level, position.Y);
        Position = PreviousPosition = position;
    }

    /// <summary>How tall the body is when it is put down somewhere: on its feet, or down where the ceiling is too low for that (COMMAND's vents, R69).</summary>
    private float HeightAt(Level level, float feet) => Room >= 0 && level.Rooms[Room].Top - feet < _tuning.StandHeight ? _tuning.CrouchHeight : _tuning.StandHeight;

    /// <summary>How often the body has been stood somewhere else (<see cref="Place"/>): the way between is no fall.</summary>
    public int TimesPlaced { get; private set; }

    /// <summary>
    /// Stands the body somewhere else, still and on its feet: being walked back to a desk. Not a way of
    /// moving about; nothing in between is crossed.
    /// </summary>
    public void Place(Level level, Vector3 position, float yaw)
    {
        TimesPlaced++;
        Yaw = yaw;
        Pitch = 0f;
        Velocity = Vector3.Zero;
        OnLadder = false;
        Swimming = false;
        Room = level.FindRoom(position + Vector3.UnitY * 0.1f);
        if (Room >= 0)
        {
            position.Y = level.Rooms[Room].FloorAt(new Vector2(position.X, position.Z));
            Grounded = true;
        }

        Height = PreviousHeight = HeightAt(level, position.Y);
        Position = PreviousPosition = position;
    }

    /// <summary>
    /// Moves the body by an offset without its noticing: view, speed, stance and the smoothing between one
    /// step and the next all go on as they were. For a lift whose cars are all alike (<see cref="LiftDef"/>).
    /// Does nothing, and says so, if there is no room there.
    /// </summary>
    public bool Carry(Level level, Vector3 offset)
    {
        int room = level.FindRoom(Position + offset + Vector3.UnitY * 0.1f);
        if (room < 0)
        {
            return false;
        }

        Position += offset;
        PreviousPosition += offset;
        Room = room;
        return true;
    }

    /// <summary>
    /// Moves the body through the air by itself for one step, in place of <see cref="Step"/>: hanging from a
    /// parachute (<see cref="JumpDef"/>). Nothing pushes back; it stops, and says so, only where there is
    /// no room to go to.
    /// </summary>
    /// <param name="level">The level.</param>
    /// <param name="offset">How far to go this step.</param>
    /// <param name="belowFloor">How far under a floor the feet may be and still count as in its room: for somebody sat on a machine, whose eyes are lower than a standing body's (ESCAPE).</param>
    /// <param name="straighten">How much nearer to standing height somebody who was crouched comes this step, in metres.</param>
    public bool Fly(Level level, Vector3 offset, float belowFloor = Level.BelowFloorTolerance, float straighten = 0f)
    {
        PreviousPosition = Position;
        PreviousHeight = Height;
        Height = MathF.Min(_tuning.StandHeight, Height + straighten);
        _previousStepOffset = _stepOffset;
        Grounded = false;
        OnLadder = false;
        Swimming = false;
        Velocity = Vector3.Zero;
        int room = level.FindRoom(Position + offset + Vector3.UnitY * 0.1f, Room, belowFloor);
        if (room < 0)
        {
            return false;
        }

        Position += offset;
        Room = room;
        return true;
    }

    /// <summary>
    /// As <see cref="Fly"/>, but nothing stops it: for somebody in a machine that leaves the level behind (<see cref="JetDef"/>). Past
    /// the last room they still count as in the one they left.
    /// </summary>
    public void Ride(Level level, Vector3 offset, float straighten)
    {
        if (!Fly(level, offset, straighten: straighten))
        {
            Position += offset;
        }
    }

    /// <summary>Puts the feet on the floor after a <see cref="Fly"/>, stood still.</summary>
    public void Land(float floorY)
    {
        Position = Position with { Y = floorY };
        Velocity = Vector3.Zero;
        Grounded = true;
    }

    /// <summary>Looks about without moving: for somebody carried along by something (<see cref="RopeInDef"/>).</summary>
    public void Look(float yaw, float pitch)
    {
        Yaw = MathF.IEEERemainder(Yaw + yaw, MathF.Tau);
        Pitch = Math.Clamp(Pitch + pitch, -_tuning.MaxPitch, _tuning.MaxPitch);
    }

    /// <summary>
    /// Turns the view towards a facing and a tilt, by no more than <paramref name="mostRadians"/>: for a
    /// staged moment in which the player's hands are off the controls and they are turned to look at
    /// something (JUNGLE's last moment).
    /// </summary>
    public void TurnTowards(float yaw, float pitch, float mostRadians)
    {
        Yaw += Math.Clamp(MathF.IEEERemainder(yaw - Yaw, MathF.Tau), -mostRadians, mostRadians);
        Pitch += Math.Clamp(pitch - Pitch, -mostRadians, mostRadians);
    }

    /// <summary>Feel numbers in use.</summary>
    public PlayerTuning Tuning => _tuning;

    /// <summary>Where the feet are.</summary>
    public Vector3 Position { get; private set; }

    /// <summary>Where the feet were one step ago.</summary>
    public Vector3 PreviousPosition { get; private set; }

    /// <summary>Speed in metres per second.</summary>
    public Vector3 Velocity { get; private set; }

    /// <summary>Turn in radians; positive is left.</summary>
    public float Yaw { get; private set; }

    /// <summary>Tilt in radians; positive is up.</summary>
    public float Pitch { get; private set; }

    /// <summary>Height now, feet to top of head: between crouched and standing.</summary>
    public float Height { get; private set; }

    /// <summary>Height one step ago.</summary>
    public float PreviousHeight { get; private set; }

    /// <summary>True while the feet are on something.</summary>
    public bool Grounded { get; private set; }

    /// <summary>True while holding a ladder.</summary>
    public bool OnLadder { get; private set; }

    /// <summary>Index of the room the body's centre is in, or −1.</summary>
    public int Room { get; private set; }

    /// <summary>Multiplies walking and running speed: below 1 while precision aiming.</summary>
    public float SpeedScale { get; set; } = 1f;

    /// <summary>True when lower than standing height.</summary>
    public bool Crouched => Height < _tuning.StandHeight - 0.05f;

    /// <summary>Where the eye is now. Steps are smoothed out so stairs don't jolt the view.</summary>
    public Vector3 Eye => Position + Vector3.UnitY * (Height - _tuning.EyeBelowTop + _stepOffset);

    /// <summary>Where the eye was one step ago.</summary>
    public Vector3 PreviousEye => PreviousPosition + Vector3.UnitY * (PreviousHeight - _tuning.EyeBelowTop + _previousStepOffset);

    /// <summary>The body's shape for collision right now.</summary>
    public BodyShape Shape => new(_tuning.Radius, Height, Grounded ? _tuning.StepHeight : _tuning.AirStepHeight);

    /// <summary>
    /// Pushes the body along the floor: a hit's knock. It is only speed, so walls stop it as they stop
    /// walking, and the ground takes it away again within a few steps. Nothing happens on a ladder.
    /// </summary>
    /// <param name="planVelocity">Metres per second to add, X and Z.</param>
    public void Shove(Vector2 planVelocity)
    {
        if (!OnLadder)
        {
            Velocity += new Vector3(planVelocity.X, 0f, planVelocity.Y);
        }
    }

    /// <summary>Advances one fixed step.</summary>
    /// <param name="level">The level.</param>
    /// <param name="state">Door positions.</param>
    /// <param name="command">What the player asks for.</param>
    /// <param name="stepSeconds">Length of the step.</param>
    /// <param name="events">Where to report jumps and landings; may be null.</param>
    public void Step(Level level, LevelState state, in PlayerCommand command, float stepSeconds, List<SimEvent>? events = null)
    {
        PreviousPosition = Position;
        PreviousHeight = Height;
        _previousStepOffset = _stepOffset;
        bool jumpPressed = command.IsHeld(CommandButtons.Jump) && (_previousButtons & CommandButtons.Jump) == 0;
        _previousButtons = command.Buttons;

        Yaw = MathF.IEEERemainder(Yaw + command.LookYaw, MathF.Tau);
        Pitch = Math.Clamp(Pitch + command.LookPitch, -_tuning.MaxPitch, _tuning.MaxPitch);

        if (Room < 0)
        {
            // Outside every room (a bad start point): stay put rather than fall for ever.
            return;
        }

        Vector2 plan = new(Position.X, Position.Z);
        float feet = Position.Y;
        Vector2 planVelocity = new(Velocity.X, Velocity.Z);
        float rise = Velocity.Y;

        _collider.Gather(level, state, plan, feet, Shape, Room, _tuning.Radius + 0.1f);
        UpdateStance(level, command, plan, feet, stepSeconds);

        Vector2 forward = new(-MathF.Sin(Yaw), -MathF.Cos(Yaw));
        Vector2 right = new(MathF.Cos(Yaw), -MathF.Sin(Yaw));
        Vector2 wish = forward * command.Move.Y + right * command.Move.X;
        if (wish.LengthSquared() > 1f)
        {
            wish = Vector2.Normalize(wish);
        }

        // Ladder: pushing into it climbs, pulling back climbs down, and it holds you while you are off the ground.
        _ladderLockout = MathF.Max(0f, _ladderLockout - stepSeconds);
        Ladder? ladder = _ladderLockout > 0f ? null : FindLadder(level, plan, feet);
        float climb = ladder is null ? 0f : Vector2.Dot(wish, ladder.IntoWall);
        OnLadder = ladder is not null && (!Grounded || climb > 0.1f);
        if (OnLadder && ladder!.Def.Holds)
        {
            jumpPressed = false;
        }

        if (OnLadder && jumpPressed)
        {
            planVelocity = -ladder!.IntoWall * _tuning.LadderJumpOffSpeed;
            _ladderLockout = _tuning.LadderRegrabSeconds;
            OnLadder = false;
            Grounded = false;
            jumpPressed = false;
        }

        if (OnLadder)
        {
            Grounded = false;
            rise = climb * _tuning.LadderSpeed * ladder!.Def.Speed;
            if (feet >= ladder.Def.TopY && rise > 0f)
            {
                rise = 0f;
            }

            if (ladder.Def.Holds)
            {
                // Neither side of it: only up, down, or in at the top.
                wish = ladder.IntoWall * climb;
            }

            // Never drift backwards off the rungs; only sideways or through the opening at the top.
            if (climb < 0f)
            {
                wish -= ladder.IntoWall * climb;
            }

            planVelocity = wish * _tuning.WalkSpeed;
        }

        Swimming = !OnLadder && InDeepWater(level, plan, feet, rise);
        if (Swimming)
        {
            Grounded = false;
            Stroke(command, wish, level.Rooms[Room].Def.WaterY!.Value, feet, jumpPressed, stepSeconds, ref planVelocity, ref rise);
        }
        else if (!OnLadder)
        {
            float speed = Crouched ? _tuning.CrouchSpeed : command.IsHeld(CommandButtons.Walk) ? _tuning.WalkSpeed : _tuning.RunSpeed;
            speed *= SpeedScale;
            float acceleration = Grounded ? _tuning.GroundAcceleration : _tuning.AirAcceleration;
            planVelocity = Approach(planVelocity, wish * speed, acceleration * stepSeconds);

            if (jumpPressed && Grounded && _collider.Headroom(level, plan, feet, Shape, Room) - feet > Height + 0.05f)
            {
                rise = _tuning.JumpSpeed;
                Grounded = false;
                events?.Add(new SimEvent(SimEventKind.Jumped, -1, Position));
            }
        }

        // Across the floor, in pieces small enough that the circle can't skip past a wall.
        float distance = planVelocity.Length() * stepSeconds;
        int pieces = Math.Max(1, (int)MathF.Ceiling(distance / (_tuning.Radius * SubstepFraction)));
        for (int i = 0; i < pieces; i++)
        {
            Vector2 before = plan;
            plan += planVelocity * (stepSeconds / pieces);
            _collider.Gather(level, state, plan, feet, Shape, Room, _tuning.Radius + 0.1f);
            Vector2 carried = planVelocity;
            plan = _collider.PushOut(level, plan, feet, Shape, ref planVelocity);
            if (!Grounded && !OnLadder)
            {
                // In the air, touching something doesn't rob the jump of its speed: a jump at a crate from
                // close up still carries over the edge once the feet are high enough.
                planVelocity = carried;
            }

            int room = level.FindRoom(new Vector3(plan.X, feet, plan.Y), Room, _tuning.StepHeight + Level.BelowFloorTolerance);
            if (room < 0)
            {
                // Squeezed out of the level: refuse the move.
                plan = before;
                planVelocity = Vector2.Zero;
                break;
            }

            Room = room;
        }

        // Up and down.
        _collider.Gather(level, state, plan, feet, Shape, Room, _tuning.Radius + 0.1f);
        float floor = level.Rooms[Room].FloorAt(plan);
        float support = _collider.SupportHeight(level, plan, feet, Shape, floor);
        if (Grounded)
        {
            float change = support - feet;
            if (change >= 0f || -change <= _tuning.StepHeight + GroundSnap)
            {
                // A step, a ramp or level ground: stay on it and let the eye catch up smoothly.
                _stepOffset -= change;
                feet = support;
                rise = 0f;
            }
            else
            {
                Grounded = false;
            }
        }

        if (!Grounded)
        {
            if (!OnLadder && !Swimming)
            {
                rise = MathF.Max(rise - _tuning.Gravity * stepSeconds, -_tuning.TerminalSpeed);
            }

            feet += rise * stepSeconds;
            if (Swimming && level.Rooms[Room].Def.WaterY is float surface && feet > surface - _tuning.FloatDepth)
            {
                // No higher than afloat: it takes a leap, a ladder or the shallows to get out.
                feet = surface - _tuning.FloatDepth;
                rise = MathF.Min(rise, 0f);
            }

            if (Swimming && feet <= support)
            {
                // Along the bottom, still swimming.
                feet = support;
                rise = MathF.Max(rise, 0f);
            }
            else if (feet <= support)
            {
                if (rise < -1f)
                {
                    events?.Add(new SimEvent(SimEventKind.Landed, -1, new Vector3(plan.X, support, plan.Y), -rise));
                }

                feet = support;
                rise = 0f;
                Grounded = true;
            }
            else
            {
                float headroom = _collider.Headroom(level, plan, feet, Shape, Room);
                if (feet + Height > headroom)
                {
                    feet = headroom - Height;
                    rise = MathF.Min(rise, 0f);
                }
            }
        }

        _stepOffset = Math.Clamp(_stepOffset * MathF.Exp(-_tuning.StepSmoothing * stepSeconds), -_tuning.StepHeight, _tuning.StepHeight);
        Position = new Vector3(plan.X, feet, plan.Y);
        Velocity = new Vector3(planVelocity.X, rise, planVelocity.Y);
    }

    /// <summary>The direction the view faces.</summary>
    public Vector3 Forward => Spectator.Forward(Yaw, Pitch);

    /// <summary>
    /// Moves the body a little across the floor: out of someone it has walked into. Walls and props still
    /// hold: pushed against one, it goes only as far as there is room, and never out of the level.
    /// </summary>
    public void Nudge(Level level, LevelState state, Vector2 push)
    {
        Vector2 plan = new Vector2(Position.X, Position.Z) + push;
        _collider.Gather(level, state, plan, Position.Y, Shape, Room, _tuning.Radius + 0.1f);
        Vector2 unused = Vector2.Zero;
        plan = _collider.PushOut(level, plan, Position.Y, Shape, ref unused);
        int room = level.FindRoom(new Vector3(plan.X, Position.Y, plan.Y), Room, _tuning.StepHeight + Level.BelowFloorTolerance);
        if (room < 0)
        {
            return;
        }

        Position = new Vector3(plan.X, Position.Y, plan.Y);
        Room = room;
    }

    /// <summary>Crouches while the button is held; stands again only where there is room.</summary>
    private void UpdateStance(Level level, in PlayerCommand command, Vector2 plan, float feet, float stepSeconds)
    {
        // Swimming, the legs trail behind: no taller than somebody crouched.
        float target = Swimming || command.IsHeld(CommandButtons.Crouch) ?_tuning.CrouchHeight : _tuning.StandHeight;
        if (target > Height)
        {
            float headroom = _collider.Headroom(level, plan, feet, Shape, Room) - feet;
            target = MathF.Min(target, MathF.Max(Height, headroom));
        }

        float change = Math.Clamp(target - Height, -_tuning.CrouchRate * stepSeconds, _tuning.CrouchRate * stepSeconds);
        Height += change;
    }

    /// <summary>The ladder within reach at this height, if any.</summary>
    private Ladder? FindLadder(Level level, Vector2 plan, float feet)
    {
        foreach (int index in level.Rooms[Room].Ladders)
        {
            Ladder ladder = level.Ladders[index];
            bool inHeight = feet >= ladder.Def.BottomY - 0.1f && feet <= ladder.Def.TopY + 0.05f;
            if (inHeight && BodyCollider.DistanceToSegment(plan, ladder.Def.A, ladder.Def.B) <= _tuning.Radius + _tuning.LadderReach)
            {
                return ladder;
            }
        }

        return null;
    }

    /// <summary>Moves a vector toward a target by at most <paramref name="maxChange"/>.</summary>
    private static Vector2 Approach(Vector2 current, Vector2 target, float maxChange)
    {
        Vector2 difference = target - current;
        float length = difference.Length();
        return length <= maxChange || length < 1e-6f ? target : current + difference / length * maxChange;
    }
}
