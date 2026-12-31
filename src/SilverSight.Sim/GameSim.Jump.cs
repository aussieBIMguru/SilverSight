using System.Numerics;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// A parachute jump that ends a mission (JumpDef; RAID's roof): the drop, the canopy, the street below.
public sealed partial class GameSim
{
    /// <summary>How fast the view is turned on the way down, in degrees a second. A first guess, like the rest.</summary>
    public const float JumpTurnDegreesPerSecond = 150f;

    /// <summary>Where the view is tilted, in degrees: down the building as you drop, up at the canopy as it opens, and along the street.</summary>
    public const float JumpDropPitch = -58f, JumpCanopyPitch = 48f, JumpStreetPitch = -16f;

    /// <summary>Seconds the view stays on the canopy, and how quickly it slows the fall (a share of the difference a second).</summary>
    public const float JumpCanopySeconds = 1.3f, JumpSlowing = 5f;

    private bool _jumpSought, _jumpBegun;
    private bool[]? _jumpRoom;
    private int[] _canopy = [];
    private Vector3 _jumpVelocity;
    private float _jumpHeading;
    private CommandButtons _jumpButtons;

    /// <summary>Seconds since the player went over the edge; 0 before that.</summary>
    public float JumpSeconds { get; private set; }

    /// <summary>True from the moment the player goes over the edge until the mission has nothing more to show.</summary>
    public bool Jumping => _jumpBegun && (!JumpOver || Mission.Outcome == MissionOutcome.Complete);

    /// <summary>True once the canopy is open over the player's head.</summary>
    public bool CanopyOpen { get; private set; }

    /// <summary>True once the jump has played out, or been cut short.</summary>
    public bool JumpOver { get; private set; }

    /// <summary>Notices the player stepping off the edge. Called after their body has moved.</summary>
    private void WatchTheEdge(CommandButtons held)
    {
        if (Level.Def.Mission?.Jump is not JumpDef jump)
        {
            return;
        }

        if (!_jumpSought)
        {
            FindTheCanopy(jump);
        }

        if (_jumpBegun || PlayerDead || Player.Room < 0 || !_jumpRoom![Player.Room])
        {
            return;
        }

        _jumpBegun = true;
        _jumpButtons = held;
        Vector2 going = new(Player.Velocity.X, Player.Velocity.Z);
        _jumpHeading = going.LengthSquared() > 0.25f ? MathF.Atan2(-going.X, -going.Y) : Player.Yaw;
        _jumpVelocity = Heading(_jumpHeading) * MathF.Max(going.Length(), jump.DriftSpeed * 0.6f) + Vector3.UnitY * Player.Velocity.Y;
        Devices.LeaveScreen();
        Events.Add(new SimEvent(SimEventKind.JumpBegan, -1, Player.Eye));
    }

    /// <summary>One step of the way down.</summary>
    /// <param name="held">What the player is holding, which can only end it.</param>
    /// <param name="stepSeconds">The length of the step.</param>
    private void StepJump(CommandButtons held, float stepSeconds)
    {
        JumpDef jump = Level.Def.Mission!.Jump!;
        const CommandButtons ends = CommandButtons.Fire | CommandButtons.Use | CommandButtons.Jump;
        CommandButtons pressed = held & ~_jumpButtons & ends;
        _jumpButtons = held;
        if (JumpOver)
        {
            // Finished, and the picture is being held: hang where we are.
            Player.Fly(Level, Vector3.Zero);
            return;
        }

        JumpSeconds += stepSeconds;
        if (!CanopyOpen && JumpSeconds >= jump.OpenSeconds)
        {
            CanopyOpen = true;
            foreach (int prop in _canopy)
            {
                State.PropGone[prop] = false;
            }

            Events.Add(new SimEvent(SimEventKind.CanopyOpened, -1, Player.Eye));
        }

        float rise = _jumpVelocity.Y, speed = new Vector2(_jumpVelocity.X, _jumpVelocity.Z).Length();
        if (CanopyOpen)
        {
            float share = 1f - MathF.Exp(-JumpSlowing * stepSeconds);
            rise += (-jump.SinkSpeed - rise) * share;
            speed += (jump.DriftSpeed - speed) * share;
            float turn = jump.TurnDegreesPerSecond * MathF.PI / 180f * stepSeconds;
            _jumpHeading += Math.Clamp(MathF.IEEERemainder(jump.HeadingDegrees * MathF.PI / 180f - _jumpHeading, MathF.Tau), -turn, turn);
        }
        else
        {
            rise -= jump.FallPull * stepSeconds;
        }

        _jumpVelocity = Heading(_jumpHeading) * speed + Vector3.UnitY * rise;
        bool blocked = !Player.Fly(Level, _jumpVelocity * stepSeconds);
        foreach (int prop in _canopy)
        {
            State.PropShift[prop] = Player.Position - jump.CanopyAt;
        }

        float pitch = !CanopyOpen ? JumpDropPitch : JumpSeconds < jump.OpenSeconds + JumpCanopySeconds ? JumpCanopyPitch : JumpStreetPitch;
        Player.TurnTowards(_jumpHeading, pitch * MathF.PI / 180f, JumpTurnDegreesPerSecond * MathF.PI / 180f * stepSeconds);
        JumpOver = blocked || JumpSeconds >= jump.Seconds || (JumpSeconds >= jump.SkipAfterSeconds && pressed != CommandButtons.None);
    }

    private void FindTheCanopy(JumpDef jump)
    {
        _jumpSought = true;
        _jumpRoom = new bool[Level.Rooms.Count];
        foreach (string room in jump.Rooms)
        {
            if (Level.RoomIndex(room) is >= 0 and int index)
            {
                _jumpRoom[index] = true;
            }
        }

        List<int> props = [];
        for (int i = 0; i < Level.Props.Count; i++)
        {
            if (Level.Props[i].Def.Id.StartsWith(jump.Canopy, StringComparison.Ordinal))
            {
                props.Add(i);
                State.PropGone[i] = true;
            }
        }

        _canopy = [.. props];
    }

    private static Vector3 Heading(float yaw) => new(-MathF.Sin(yaw), 0f, -MathF.Cos(yaw));
}
