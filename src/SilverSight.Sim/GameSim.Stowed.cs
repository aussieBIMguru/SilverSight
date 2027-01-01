using System.Numerics;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

/// <summary>How far the player has got with being carried in.</summary>
public enum StowStage
{
    /// <summary>Out of it, or never in one.</summary>
    None,
    /// <summary>In it, and on the way.</summary>
    Carried,
    /// <summary>It has come to a stop: Use climbs out.</summary>
    Arrived,
    /// <summary>Climbing out.</summary>
    Climbing,
}

// Carried in inside a crate (StowDef; FACTORY, R67). The player sits in it and looks out.
public sealed partial class GameSim
{
    private StowStage _stow;
    private bool _stowAsked;
    private float _stowClock;
    private Vector3 _stowSeat, _stowFrom;
    private CommandButtons _stowButtons;
    private int[] _stowProps = [], _stowLeaves = [];

    /// <summary>How far the player has got with being carried in.</summary>
    public StowStage Stow => _stow;

    /// <summary>True while the player is in the crate they came in. Nobody sees them, and nothing hurts them.</summary>
    public bool Stowed => _stow != StowStage.None;

    /// <summary>What Use does in the crate; empty for nothing.</summary>
    public UsePrompt StowPrompt { get; private set; } = UsePrompt.None;

    /// <summary>Puts the player in it at the first step, unless a test bay or a picture asked for the level with nobody moving, or for a place further on.</summary>
    private void BeginStowed()
    {
        if (_stowAsked)
        {
            return;
        }

        _stowAsked = true;
        if (Level.Def.Mission?.Stowed is not StowDef def)
        {
            return;
        }

        (_stowProps, _stowLeaves) = (PropsNamed(def.Props), [.. def.Leaves.Select(PropNamed).Where(prop => prop >= 0)]);
        Vector3 middle = StowMiddle() + def.From;
        bool inIt = !Guards.Frozen && Vector2.Distance(new Vector2(middle.X, middle.Z), new Vector2(Player.Position.X, Player.Position.Z)) < 1.5f;
        Show(_stowLeaves, !inIt);
        Show(_stowProps, inIt);
        if (!inIt)
        {
            return;
        }

        (_stow, _stowSeat) = (StowStage.Carried, StowMiddle() - Vector3.UnitY * def.Sits);
        RideStowed(def, 0f);

        // Twice, so that the first picture is not drawn on the way from where they stood.
        Player.Fly(Level, Vector3.Zero, belowFloor: 2f);
    }

    /// <summary>The middle of the floor of it, where the level put it.</summary>
    private Vector3 StowMiddle()
    {
        Vector3 min = new(float.MaxValue), max = new(float.MinValue);
        foreach (int prop in _stowProps)
        {
            min = Vector3.Min(min, Level.Props[prop].Def.Min);
            max = Vector3.Max(max, Level.Props[prop].Def.Max);
        }

        return new Vector3((min.X + max.X) / 2f, min.Y, (min.Z + max.Z) / 2f);
    }

    private void RideStowed(StowDef def, float share)
    {
        Vector3 shift = def.From * (1f - share);
        foreach (int prop in _stowProps)
        {
            State.PropShift[prop] = shift;
        }

        Player.Fly(Level, _stowSeat + shift - Player.Position, belowFloor: 2f);
    }

    /// <summary>One step of it, in place of the player's own moving.</summary>
    private void StepStowed(in PlayerCommand command, float stepSeconds)
    {
        StowDef def = Level.Def.Mission!.Stowed!;
        bool pressed = (command.Buttons & ~_stowButtons & CommandButtons.Use) != 0;
        _stowButtons = command.Buttons;
        _stowClock += stepSeconds;
        Player.Look(command.LookYaw, command.LookPitch);
        StowPrompt = UsePrompt.None;
        switch (_stow)
        {
            case StowStage.Carried:
                // Hurried, it is there in a moment.
                _stowClock = pressed ? MathF.Max(_stowClock, def.Seconds - 0.5f) : _stowClock;
                RideStowed(def, MathF.Min(1f, _stowClock / def.Seconds));
                if (_stowClock >= def.Seconds)
                {
                    (_stow, _stowClock) = (StowStage.Arrived, 0f);
                }

                break;

            case StowStage.Arrived:
                StowPrompt = new UsePrompt("CLIMB OUT", 0f, true);
                if (pressed)
                {
                    StowPrompt = UsePrompt.None;
                    (_stow, _stowClock, _stowFrom) = (StowStage.Climbing, 0f, Player.Position);
                    Events.Add(new SimEvent(SimEventKind.MeleeSwing, -1, Player.Eye));
                }

                break;

            case StowStage.Climbing:
                PadDef? pad = Level.FindPad(def.Out);
                Vector3 to = pad?.Position ?? Player.Position;
                float share = MathF.Min(1f, _stowClock / def.ClimbSeconds), up = Smooth(MathF.Min(1f, share * 1.8f)), over = Smooth(MathF.Max(0f, (share - 0.35f) / 0.65f));

                // Over the side: higher than either end of the way, in the middle of it.
                Vector3 at = Vector3.Lerp(_stowFrom, to, over) with { Y = _stowFrom.Y + (to.Y - _stowFrom.Y) * over + 1f * up * (1f - over) };
                Player.Fly(Level, at - Player.Position, belowFloor: 2f);
                if (share >= 1f)
                {
                    _stow = StowStage.None;
                    Player.Land(to.Y);
                    Show(_stowProps, false);
                    Show(_stowLeaves, true);
                }

                break;
        }
    }
}