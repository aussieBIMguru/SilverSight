using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// People who leave by themselves when an objective is done (MissionDef.Leavers; WORKSHOP's Quill), and
// what goes over the level on a rhythm (LevelDef.Overhead; the trains on its viaduct).
public sealed partial class GameSim
{
    private bool[]? _leaverSent;
    private int _overheadHeard;

    /// <summary>How many of the mission's leavers have been sent on their way.</summary>
    public int LeaversSent { get; private set; }

    /// <summary>Sends each leaver when their objective is done; says their line as they go.</summary>
    private void StepLeavers()
    {
        LeaverDef[] leavers = Level.Def.Mission?.Leavers ?? [];
        if (leavers.Length == 0)
        {
            return;
        }

        _leaverSent ??= new bool[leavers.Length];
        for (int i = 0; i < leavers.Length; i++)
        {
            if (_leaverSent[i] || Mission.StateOf(leavers[i].After) != ObjectiveState.Done)
            {
                continue;
            }

            _leaverSent[i] = true;
            for (int f = 0; f < Level.Figures.Count; f++)
            {
                if (Level.Figures[f].Def.Id != leavers[i].Who || !People.SendOut(f))
                {
                    continue;
                }

                LeaversSent++;
                if (leavers[i].Line.Length > 0)
                {
                    Guards.Spoken.Add(new SpokenLine(People.SpeakerOf(f), leavers[i].Line, Figures.States[f].Position + Vector3.UnitY * 1.2f, Shout: false, Story: true));
                }
            }
        }
    }

    /// <summary>
    /// What the screen says at the way out while someone the mission waits for (<see cref="LeaverDef.WaitFor"/>)
    /// is alive and has not got there; null when there is nobody to wait for.
    /// </summary>
    public string? LeaverToWaitFor()
    {
        LeaverDef[] leavers = Level.Def.Mission?.Leavers ?? [];
        for (int i = 0; i < leavers.Length; i++)
        {
            if (leavers[i].WaitFor.Length == 0)
            {
                continue;
            }

            for (int f = 0; f < Level.Figures.Count; f++)
            {
                if (Level.Figures[f].Def.Id == leavers[i].Who && Figures.States[f].IsAlive && !People.IsOut(f))
                {
                    return leavers[i].WaitFor;
                }
            }
        }

        return null;
    }

    /// <summary>Tells the view each time something starts to go over.</summary>
    private void StepOverhead()
    {
        if (Level.Def.Overhead is not OverheadDef overhead)
        {
            return;
        }

        int count = overhead.Count(Seconds);
        if (count > _overheadHeard)
        {
            _overheadHeard = count;
            Events.Add(new SimEvent(SimEventKind.OverheadBegan, -1, Player.Position + Vector3.UnitY * 8f, overhead.Seconds));
        }
    }
}
