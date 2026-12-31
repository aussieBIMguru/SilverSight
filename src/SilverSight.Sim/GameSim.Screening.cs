using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

/// <summary>Where the player's case is at customs.</summary>
public enum ScreeningStage
{
    /// <summary>In the player's hands, not yet through.</summary>
    Carried,
    /// <summary>Stopped on the belt, and about to be handed back.</summary>
    Stopped,
    /// <summary>On its way through.</summary>
    OnBelt,
    /// <summary>Out at the far end, to be picked up.</summary>
    Out,
    /// <summary>In the player's hands again, on the far side.</summary>
    Through,
}

// Customs (ScreeningDef; AIRPORT). The case goes on the belt, the player through the arch; the scanner is blind only
// while the count says so. Nothing here can be lost: a tray stopped is a tray handed back.
public sealed partial class GameSim
{
    /// <summary>How near the belt the player must be to put a tray on it or take it off, in metres, and how squarely they must face it.</summary>
    public const float TrayReach = 2f, TrayConeCosine = 0.4f;

    /// <summary>What the count is called while the scanner is blind, and while it is not.</summary>
    public const string BlindLabel = "PUT IT IN NOW", SeesLabel = "WAIT";

    private int[]? _trayProps;
    private double _screeningFrom = -1.0;
    private float _tray;
    private int _stops;

    /// <summary>Where the player's case is.</summary>
    public ScreeningStage Screening { get; private set; }

    /// <summary>What Use would do at the belt.</summary>
    public UsePrompt TrayPrompt { get; private set; } = UsePrompt.None;

    /// <summary>How many times the tray has been stopped.</summary>
    public int TraysStopped => _stops;

    /// <summary>Whether the scanner is blind now, and the seconds until that changes. No count before the player has come to it, or once the case is on its way.</summary>
    public (bool Blind, float Seconds)? ScannerCount
    {
        get
        {
            if (Level.Def.Mission?.Screening is not ScreeningDef def || _screeningFrom < 0.0 || Screening is ScreeningStage.OnBelt or ScreeningStage.Out or ScreeningStage.Through)
            {
                return null;
            }

            float blind = def.BlindSeconds[Math.Min(Mission.Rank, def.BlindSeconds.Length - 1)], since = (float)(Seconds - _screeningFrom) - def.FirstSeconds;
            if (since < 0f)
            {
                return (false, -since);
            }

            float into = since % (blind + def.SeesSeconds);
            return into < blind ? (true, blind - into) : (false, blind + def.SeesSeconds - into);
        }
    }

    private Countdown? ScreeningShown => ScannerCount is (bool blind, float left) ? new Countdown(blind ? BlindLabel : SeesLabel, left) { Chance = blind } : null;

    /// <summary>One step of customs. Returns true if a press of Use was spent on the belt.</summary>
    private bool StepScreening(bool usePressed, float stepSeconds)
    {
        TrayPrompt = UsePrompt.None;
        if (Level.Def.Mission?.Screening is not ScreeningDef def || Screening == ScreeningStage.Through || PlayerDead)
        {
            return false;
        }

        if (_trayProps is null)
        {
            _trayProps = PropsNamed(def.Case);
            ShowTray(def, false);
        }

        string room = Player.Room >= 0 ? Level.Rooms[Player.Room].Def.Id : string.Empty;
        if (_screeningFrom < 0.0)
        {
            if (Array.IndexOf(def.Rooms, room) < 0)
            {
                return false;
            }

            _screeningFrom = Seconds;
        }

        switch (Screening)
        {
            case ScreeningStage.Carried:
                if (!NearBelt(def.Tray))
                {
                    return false;
                }

                TrayPrompt = new UsePrompt("PUT YOUR CASE IN THE TRAY", 0f, true);
                if (!usePressed)
                {
                    return false;
                }

                bool blind = ScannerCount is (true, _);
                Weapons.HandOver();
                _tray = 0f;
                ShowTray(def, true);
                Events.Add(new SimEvent(SimEventKind.TrayMoved, -1, def.Tray));
                Screening = blind ? ScreeningStage.OnBelt : ScreeningStage.Stopped;
                if (blind)
                {
                    Say(def.Officer, def.ThroughLine);
                    OpenDoorAt(def.Arch, def.ArchY);
                }

                return true;

            case ScreeningStage.Stopped:
                // As far as the scanner, where it stays until it is handed back.
                float before = _tray;
                _tray += stepSeconds;
                float stopsAt = def.BeltSeconds * def.StoppedAt;
                if (before < stopsAt && _tray >= stopsAt)
                {
                    Events.Add(new SimEvent(SimEventKind.TrayMoved, -1, def.Tray, 1f));
                    if (def.StopLines.Length > 0)
                    {
                        Say(def.Officer, def.StopLines[_stops % def.StopLines.Length]);
                    }

                    _stops++;
                }

                MoveTray(def, MathF.Min(def.StoppedAt, _tray / def.BeltSeconds));
                if (_tray >= stopsAt + def.StoppedSeconds)
                {
                    ShowTray(def, false);
                    Weapons.TakeBack();
                    Screening = ScreeningStage.Carried;
                    Messages.Add("THEY HAVE GIVEN YOUR CASE BACK");
                }

                return false;

            case ScreeningStage.OnBelt:
                _tray += stepSeconds;
                MoveTray(def, MathF.Min(1f, _tray / def.BeltSeconds));
                Screening = _tray >= def.BeltSeconds ? ScreeningStage.Out : ScreeningStage.OnBelt;
                return false;

            default:
                if (!NearBelt(def.End))
                {
                    return false;
                }

                TrayPrompt = new UsePrompt("TAKE YOUR CASE", 0f, true);
                if (!usePressed)
                {
                    return false;
                }

                ShowTray(def, false);
                Weapons.TakeBack();
                Screening = ScreeningStage.Through;
                Say(def.Greeter, def.GreetLine);
                TrayPrompt = UsePrompt.None;
                return true;
        }
    }

    private bool NearBelt(Vector3 at)
    {
        Vector2 to = new(at.X - Player.Position.X, at.Z - Player.Position.Z);
        float metres = to.Length();
        Vector2 facing = new(-MathF.Sin(Player.Yaw), -MathF.Cos(Player.Yaw));
        return metres < TrayReach && MathF.Abs(at.Y - Player.Position.Y) < 2f && (metres < 0.3f || Vector2.Dot(to / metres, facing) > TrayConeCosine)
            && Level.HasLineOfSight(State, Player.Eye, at + Vector3.UnitY * 0.35f, Player.Room);
    }

    private void ShowTray(ScreeningDef def, bool shown)
    {
        foreach (int prop in _trayProps!)
        {
            State.PropGone[prop] = !shown;
        }

        MoveTray(def, 0f);
    }

    private void MoveTray(ScreeningDef def, float share)
    {
        foreach (int prop in _trayProps!)
        {
            State.PropShift[prop] = (def.End - def.Tray) * share;
        }
    }

    /// <summary>The indices of every prop whose id starts so.</summary>
    private int[] PropsNamed(string start)
    {
        List<int> found = [];
        for (int i = 0; i < Level.Props.Count; i++)
        {
            if (Level.Props[i].Def.Id.StartsWith(start, StringComparison.Ordinal))
            {
                found.Add(i);
            }
        }

        return [.. found];
    }

    /// <summary>Unlocks the door at a place and has it open, if it is not already.</summary>
    private void OpenDoorAt(Vector2 at, float y)
    {
        int door = Devices.DoorNear(Level, at, y);
        if (door < 0)
        {
            return;
        }

        State.DoorLocked[door] = State.DoorBarred[door] = false;
        if (Doors.Phase(door) is DoorPhase.Closed or DoorPhase.Closing)
        {
            Doors.Use(door, Events);
        }
    }

    /// <summary>One of the level's people, by id, says a line of the story aloud, if they are there to say it.</summary>
    private void Say(string who, string line, bool shout = false)
    {
        if (line.Length > 0 && FigureIndex(who) is >= 0 and int figure && Figures.States[figure] is { IsDown: false, Absent: false } body)
        {
            Guards.Spoken.Add(new SpokenLine(People.SpeakerOf(figure), line, body.Position + Vector3.UnitY * 1.6f, shout, Story: true));
        }
    }
}
