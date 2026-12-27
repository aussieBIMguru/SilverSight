using SilverSight.Sim.Actors;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// The radio call that must not get out (CallDef), and the beams a friend can hold off for a while
// (BeamsDef): RAID's two rules about somebody on the other end of a radio.
public sealed partial class GameSim
{
    private bool[]? _callRooms, _beamRooms;
    private int[]? _beams;
    private int _callsBegun, _beamPast = -1;
    private float _beamSeconds;
    private bool _beamsBegun, _beamsWarned, _beamsEverOff, _beenPast;

    /// <summary>True once a call has got out from below. It stays out.</summary>
    public bool CallIsOut { get; private set; }

    /// <summary>The guard who is making the call, by index, or −1.</summary>
    public int Caller { get; private set; } = -1;

    /// <summary>Seconds he has been making it.</summary>
    public float CallSeconds { get; private set; }

    /// <summary>True while the beams of <see cref="BeamsDef"/> are being held off.</summary>
    public bool BeamsHeldOff { get; private set; }

    /// <summary>True once they are on for good.</summary>
    public bool BeamsLost { get; private set; }

    private void StepCall(float stepSeconds)
    {
        if (CallIsOut || PlayerDead || Level.Def.Mission?.Call is not CallDef call)
        {
            return;
        }

        _callRooms ??= RoomSet(call.Rooms);
        if (Caller >= 0 && !CanCall(Caller))
        {
            // Down, asleep or giving up: whatever he had said, nobody has heard enough of it.
            Caller = -1;
            Messages.Add(call.StoppedMessage);
        }

        if (Caller < 0)
        {
            for (int g = 0; g < Guards.All.Count && Caller < 0; g++)
            {
                Caller = CanCall(g) ? g : -1;
            }

            if (Caller < 0)
            {
                return;
            }

            CallSeconds = 0f;
            Messages.Add(call.BegunMessage);
            if (call.Lines.Length > 0)
            {
                Guards.SayAloud(Caller, call.Lines[_callsBegun++ % call.Lines.Length]);
            }
        }

        CallSeconds += stepSeconds;
        if (CallSeconds >= call.Seconds)
        {
            CallIsOut = true;
            Caller = -1;
            Messages.Add(call.OutMessage);
        }
    }

    /// <summary>Whether a guard knows of the player, is where the call is made from, and is in a state to make it.</summary>
    private bool CanCall(int index)
    {
        GuardState guard = Guards.All[index];
        FigureState body = Figures.States[guard.Figure];
        return guard.HasSpotted && !guard.Asleep && !guard.Def.Dummy && !body.IsDown && !body.Absent
            && guard.Mind is not (GuardMind.Down or GuardMind.HandsUp or GuardMind.Reserve) && body.Room >= 0 && _callRooms![body.Room];
    }

    private void StepBeams(float stepSeconds)
    {
        if (BeamsLost || PlayerDead || Level.Def.Mission?.Beams is not BeamsDef beams)
        {
            return;
        }

        if (_beams is null)
        {
            FindBeams(beams);
        }

        _beenPast |= Player.Room == _beamPast;
        if (!_beamsBegun)
        {
            _beamsBegun = Player.Room >= 0 && _beamRooms![Player.Room];
            if (!_beamsBegun)
            {
                return;
            }
        }

        _beamSeconds += stepSeconds;
        if (!BeamsHeldOff)
        {
            if (_beenPast)
            {
                BeamsLost = true;
                SayOverRadio(beams.LostRadio);
            }
            else if (_beamSeconds >= (_beamsEverOff ? beams.OnSeconds : beams.FirstSeconds))
            {
                HoldBeams(off: true);
                SayOverRadio(_beamsEverOff ? beams.AgainRadio : beams.OffRadio);
                _beamsEverOff = true;
                _beamsWarned = false;
            }

            return;
        }

        // Nobody who has already got through needs hurrying: they come back quietly behind them.
        if (!_beamsWarned && !_beenPast && _beamSeconds >= beams.OffSeconds - beams.WarnSeconds)
        {
            _beamsWarned = true;
            SayOverRadio(beams.WarnRadio);
        }

        if (_beamSeconds >= beams.OffSeconds)
        {
            HoldBeams(off: false);
        }
    }

    /// <summary>Looks the beams up, once. By itself because what it looks for is captured, and that would cost the heap something every step.</summary>
    private void FindBeams(BeamsDef beams)
    {
        _beamRooms = RoomSet(beams.Rooms);
        _beamPast = Level.RoomIndex(beams.Past);
        _beams = [.. Enumerable.Range(0, Level.Def.Lasers.Count).Where(i => Array.IndexOf(beams.Lasers, Level.Def.Lasers[i].Id) >= 0)];
    }

    private void HoldBeams(bool off)
    {
        BeamsHeldOff = off;
        _beamSeconds = 0f;
        for (int i = 0; i < _beams!.Length; i++)
        {
            Devices.HoldLaser(_beams[i], off);
        }
    }
}
