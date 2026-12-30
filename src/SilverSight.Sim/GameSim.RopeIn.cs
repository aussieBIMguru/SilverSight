using System.Numerics;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

/// <summary>How far the player has got with arriving by helicopter.</summary>
public enum RopeInStage
{
    /// <summary>On the ground: they have come down, or never came that way.</summary>
    None,
    /// <summary>At its door.</summary>
    Aboard,
    /// <summary>On the rope.</summary>
    Sliding,
}

// A mission that starts in a helicopter, and down a rope (RopeInDef; SURFACE, R56). The helicopter is one of the level's own
// (GameSim.Helicopters.cs): here is the player at its door and on its rope. They look about as they like and do nothing else.
public sealed partial class GameSim
{
    /// <summary>How fast the player is still going as their boots touch, and how hard they brake, as the men do (Guards.Drop.cs).</summary>
    private const float RopeTouchSpeed = 2f, RopeBraking = 12f;

    /// <summary>How far under the helicopter's belly the hands are as they leave the door, and how long that takes in seconds.</summary>
    private const float RopeOutSeconds = 0.5f;

    private RopeInStage _ropeIn;
    private bool _ropeInAsked;
    private int _ropeInBy = -1;
    private Vector3 _ropeFoot, _ropeFrom;
    private float _ropeClock;
    private CommandButtons _ropeButtons;

    /// <summary>How far the player has got with coming down.</summary>
    public RopeInStage RopeIn => _ropeIn;

    /// <summary>True from the start until the player's boots are on the ground. Nothing can hurt them, and nobody makes them out.</summary>
    public bool RopingIn => _ropeIn != RopeInStage.None;

    private bool BringsThePlayer(int helicopter) => Level.Def.Mission?.RopeIn is RopeInDef def && Level.Def.Helicopters[helicopter].Id == def.Helicopter;

    /// <summary>Whether a helicopter has the player in it now: it is then drawn to keep time with their eye.</summary>
    public bool CarriesThePlayer(int helicopter) => RopingIn && helicopter == _ropeInBy;

    /// <summary>Puts the player aboard at the first step, unless a picture or a test bay asked for the level with nobody moving in it.</summary>
    private void BeginRopeIn()
    {
        if (_ropeInAsked)
        {
            return;
        }

        _ropeInAsked = true;
        if (Level.Def.Mission?.RopeIn is not RopeInDef def || Guards.Frozen || HelicopterIndex(def.Helicopter) is not (>= 0 and int by))
        {
            return;
        }

        (_ropeIn, _ropeInBy, _ropeFoot) = (RopeInStage.Aboard, by, Player.Position);
        if (def.Message.Length > 0)
        {
            Messages.Add(def.Message);
        }
    }

    /// <summary>One step of it, once the helicopter has moved. <paramref name="held"/> can only hurry it.</summary>
    private void StepRopeIn(CommandButtons held, float stepSeconds)
    {
        if (!RopingIn)
        {
            return;
        }

        RopeInDef def = Level.Def.Mission!.RopeIn!;
        const CommandButtons go = CommandButtons.Use | CommandButtons.Jump | CommandButtons.Fire;
        bool pressed = (held & ~_ropeButtons & go) != 0;
        _ropeButtons = held;
        bool first = _ropeClock <= 0f && _ropeIn == RopeInStage.Aboard;
        _ropeClock += stepSeconds;
        HelicopterStage stage = HelicopterDoing(_ropeInBy);
        if (_ropeIn == RopeInStage.Aboard)
        {
            if (pressed && stage == HelicopterStage.Coming)
            {
                // Anybody who has seen it before need not ride the whole way in again.
                _heliClock![_ropeInBy] = MathF.Max(_heliClock[_ropeInBy], Level.Def.Helicopters[_ropeInBy].FlySeconds - 0.5f);
            }

            Vector3 at = HelicopterPoint(_ropeInBy, def.Stand);
            Player.Fly(Level, at - Player.Position, belowFloor: 1f);
            if (first)
            {
                // Twice, so that the first picture is not drawn half-way up from the ground.
                Player.Fly(Level, Vector3.Zero, belowFloor: 1f);
            }

            if (stage == HelicopterStage.Hovering && (pressed || _heliClock![_ropeInBy] >= def.WaitSeconds))
            {
                (_ropeIn, _ropeFrom, _ropeClock) = (RopeInStage.Sliding, Player.Position, 0f);
                Events.Add(new SimEvent(SimEventKind.RopeSlide, -1, Player.Position));
            }

            return;
        }

        // Out over the edge first, then down: fast, and braking at the bottom.
        float out01 = Smooth(MathF.Min(1f, _ropeClock / RopeOutSeconds)), floor = FloorUnder(_ropeFoot);
        float left = Player.Position.Y - floor;
        float speed = MathF.Min(def.SlideSpeed * MathF.Min(1f, _ropeClock / RopeOutSeconds), MathF.Sqrt(RopeTouchSpeed * RopeTouchSpeed + 2f * RopeBraking * MathF.Max(0f, left)));
        float y = MathF.Max(floor, Player.Position.Y - speed * stepSeconds);
        Vector3 to = Vector3.Lerp(_ropeFrom, _ropeFoot, out01) with { Y = y };
        Player.Fly(Level, to - Player.Position, belowFloor: 1f);
        DropRopes.Add(new DropRope(RopeTop(), floor + 0.1f));
        if (y > floor + 1e-3f)
        {
            return;
        }

        _ropeIn = RopeInStage.None;
        Player.Land(floor);
        Events.Add(new SimEvent(SimEventKind.BreachLanded, -1, Player.Position));
    }

    private Vector3 RopeTop() => HelicopterPoint(_ropeInBy, Level.Def.Mission!.RopeIn!.Stand + new Vector3(-0.35f, 1.6f, 0f)) with { X = _ropeFoot.X, Z = _ropeFoot.Z };

    private float FloorUnder(Vector3 at) =>
        Level.FindRoom(at + Vector3.UnitY * 0.3f) is >= 0 and int room ? Level.Rooms[room].FloorAt(new Vector2(at.X, at.Z)) : at.Y;
}
