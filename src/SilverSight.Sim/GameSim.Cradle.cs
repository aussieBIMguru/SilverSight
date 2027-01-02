using System.Numerics;
using SilverSight.Sim.Core;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

/// <summary>What the cleaners' cradle is doing (<see cref="CradleDef"/>).</summary>
public enum CradleStage
{
    /// <summary>At the top.</summary>
    Waiting,
    /// <summary>On its way down with the player in it.</summary>
    Going,
    /// <summary>Stopped, for good.</summary>
    Stopped,
}

// The cleaners' cradle (HOTEL, R70): down the outside of the building, and no way back up. And the cover that is put down for a while and
// taken up again (CoverGapDef).
public sealed partial class GameSim
{
    private int[]? _cradleProps;
    private float _cradleSpeed;
    private bool _coverTakenUp;

    /// <summary>What the cradle is doing. Always <see cref="CradleStage.Waiting"/> where there is none.</summary>
    public CradleStage Cradle { get; private set; }

    /// <summary>How far down it has come, in metres.</summary>
    public float CradleDown { get; private set; }

    private void StepCradle(float stepSeconds)
    {
        if (Level.Def.Mission?.Cradle is not CradleDef def)
        {
            return;
        }

        if (_cradleProps is null)
        {
            FindCradle(def);
        }

        if (Cradle == CradleStage.Waiting && !PlayerDead && DeviceWorked(def.Device))
        {
            Cradle = CradleStage.Going;
            ShowCradle(going: true);

            // Whoever is nearer to where it starts than to where it stops.
            LeaveEveryoneBehind(aboveY: Player.Position.Y - def.Metres / 2f);
            Events.Add(new SimEvent(SimEventKind.CradleMoved, -1, Player.Position, 1f));
            SayOf(def.StartMessage);
        }

        if (Cradle != CradleStage.Going)
        {
            return;
        }

        // Up to speed, and then the slowest of that and what still lets it stop in what is left.
        float most = def.MetresPerSecond, gains = most / MathF.Max(def.RampSeconds, 0.01f), left = def.Metres - CradleDown;
        _cradleSpeed = MathF.Min(MathF.Min(most, _cradleSpeed + gains * stepSeconds), MathF.Sqrt(2f * gains * left) + 0.02f);
        float down = MathF.Min(left, _cradleSpeed * stepSeconds);
        CradleDown += down;
        ShiftCradle(def);
        bool there = CradleDown >= def.Metres - 0.0005f;

        // The room it comes down through has its floor at the bottom, or lower.
        if (!PlayerDead && !Player.Fly(Level, new Vector3(0f, -down, 0f), belowFloor: 1f))
        {
            there = true;
        }

        if (there)
        {
            Cradle = CradleStage.Stopped;
            CradleDown = def.Metres;
            ShiftCradle(def);
            Player.Land(Player.Position.Y);

            // Carried down, not dropped: without this the whole way counts as a fall, and it is a fatal one.
            _fallFromY = float.NaN;
            Events.Add(new SimEvent(SimEventKind.CradleMoved, -1, Player.Position, 0f));
            SayOf(def.StopMessage);
        }
    }

    private int[] _cradleTop = [];

    /// <summary>Looks both of it up, once. By itself because what it looks for is captured, and that would cost the heap something every step.</summary>
    private void FindCradle(CradleDef def)
    {
        _cradleProps = [.. Enumerable.Range(0, Level.Props.Count).Where(prop => Level.Props[prop].Def.Id.StartsWith(def.Props, StringComparison.Ordinal))];
        _cradleTop = [.. Enumerable.Range(0, Level.Props.Count).Where(prop => Level.Props[prop].Def.Id.StartsWith(def.Top, StringComparison.Ordinal))];
        ShiftCradle(def);
        ShowCradle(going: false);
    }

    private void ShowCradle(bool going)
    {
        foreach (int prop in _cradleProps!)
        {
            State.PropGone[prop] = !going;
        }

        foreach (int prop in _cradleTop)
        {
            State.PropGone[prop] = going;
        }
    }

    private void SayOf(string message)
    {
        if (message.Length > 0)
        {
            Messages.Add(message);
        }
    }

    private void ShiftCradle(CradleDef def)
    {
        foreach (int prop in _cradleProps!)
        {
            State.PropShift[prop] = new Vector3(0f, def.Metres - CradleDown, 0f);
        }
    }

    /// <summary>Whether the player passes for one of the crowd just now, where the mission lets them at all.</summary>
    private bool PassesForOneOfThem()
    {
        if (Level.Def.Mission is not { PassengerCover: true } mission)
        {
            return false;
        }

        if (mission.CoverGap is not CoverGapDef gap)
        {
            return true;
        }

        if (Mission.StateOf(gap.Until) == ObjectiveState.Done)
        {
            if (!_coverTakenUp)
            {
                _coverTakenUp = true;
                Guards.TakeUpCover();
            }

            return true;
        }

        return Mission.StateOf(gap.From) != ObjectiveState.Done;
    }
}
