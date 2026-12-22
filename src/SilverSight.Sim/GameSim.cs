using System.Numerics;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Player;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

/// <summary>
/// The whole simulation: a level, what changes in it, and the player. It steps at a fixed rate from plain
/// commands and reports what happened as events; it never draws or plays anything.
/// </summary>
public sealed class GameSim
{
    private readonly BodyFootprint[] _footprints = new BodyFootprint[1];
    private CommandButtons _previousButtons;

    /// <summary>Starts a level with the player at a pad, or at a given spot.</summary>
    /// <param name="level">The level.</param>
    /// <param name="start">Where the player's feet start.</param>
    /// <param name="yaw">Which way the player faces, in radians.</param>
    /// <param name="tuning">Player feel numbers; the defaults if null.</param>
    public GameSim(Level level, Vector3 start, float yaw, PlayerTuning? tuning = null)
    {
        Level = level;
        State = new LevelState(level);
        Doors = new Doors(level, State);
        Player = new PlayerBody(level, start, yaw, tuning);
    }

    /// <summary>The level.</summary>
    public Level Level { get; }

    /// <summary>Door positions and lamps.</summary>
    public LevelState State { get; }

    /// <summary>The door mover.</summary>
    public Doors Doors { get; }

    /// <summary>The player's body.</summary>
    public PlayerBody Player { get; }

    /// <summary>Steps taken so far. The sim's only clock.</summary>
    public long Tick { get; private set; }

    /// <summary>What has happened since the view last emptied this list.</summary>
    public List<SimEvent> Events { get; } = [];

    /// <summary>Starts at a named pad. Falls back to the middle of the first room if the pad is missing.</summary>
    public static GameSim AtPad(Level level, string padId, PlayerTuning? tuning = null)
    {
        if (level.FindPad(padId) is PadDef pad)
        {
            return new GameSim(level, pad.Position, pad.YawDegrees * MathF.PI / 180f, tuning);
        }

        Room first = level.Rooms[0];
        return new GameSim(level, new Vector3(first.Centre.X, first.FloorAt(first.Centre), first.Centre.Y), 0f, tuning);
    }

    /// <summary>Advances one fixed step.</summary>
    public void Step(in PlayerCommand command, float stepSeconds)
    {
        Tick++;
        bool usePressed = command.IsHeld(CommandButtons.Use) && (_previousButtons & CommandButtons.Use) == 0;
        _previousButtons = command.Buttons;

        Player.Step(Level, State, command, stepSeconds, Events);

        if (usePressed)
        {
            PlayerTuning tuning = Player.Tuning;
            int door = Doors.FindUsable(Player.Eye, Player.Yaw, Player.Room, tuning.UseReach, tuning.UseConeCosine);
            if (door >= 0)
            {
                Doors.Use(door, Events);
            }
        }

        _footprints[0] = new BodyFootprint(new Vector2(Player.Position.X, Player.Position.Z), Player.Tuning.Radius);
        Doors.Step(stepSeconds, _footprints, Events);
    }
}
