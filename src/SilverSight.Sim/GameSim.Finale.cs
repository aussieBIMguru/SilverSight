using SilverSight.Sim.Core;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// A mission's staged last moment (FinaleDef; JUNGLE). When everything else is done and the fighting has
// died down, the guards left standing give up; a few seconds later nothing the player presses does
// anything, the allies' guns come round, a line is said, and it is over. Nobody fires.
public sealed partial class GameSim
{
    private float _finaleQuiet, _finaleWait;
    private bool _finaleLineSaid;

    /// <summary>True once the staged end has begun: the level has gone quiet.</summary>
    public bool FinaleBegun { get; private set; }

    /// <summary>True once the player can do nothing more.</summary>
    public bool FinaleHolds { get; private set; }

    /// <summary>True once it has played out: the mission's <see cref="ObjectiveKind.Finale"/> is then done.</summary>
    public bool FinaleOver { get; private set; }

    /// <summary>Seconds since it began.</summary>
    public float FinaleSeconds { get; private set; }

    private void StepFinale(float stepSeconds)
    {
        if (Level.Def.Mission?.Finale is not FinaleDef def || FinaleOver || PlayerDead)
        {
            return;
        }

        if (!FinaleBegun)
        {
            if (!Mission.OnlyFinaleLeft)
            {
                return;
            }

            // It waits for the shooting to stop, and not for ever.
            _finaleWait += stepSeconds;
            _finaleQuiet = Guards.Hunting ? 0f : _finaleQuiet + stepSeconds;
            if (_finaleQuiet < def.QuietSeconds && _finaleWait < def.WaitSeconds)
            {
                return;
            }

            FinaleBegun = true;
            Guards.EveryoneGivesUp(Events);
            Events.Add(new SimEvent(SimEventKind.FinaleBegan, -1, Player.Position));
            if (def.Message.Length > 0)
            {
                Messages.Add(def.Message);
            }
        }

        FinaleSeconds += stepSeconds;
        if (!FinaleHolds && FinaleSeconds >= def.TurnSeconds)
        {
            FinaleHolds = true;
            Events.Add(new SimEvent(SimEventKind.FinaleTurned, -1, Player.Position));
        }

        if (!_finaleLineSaid && FinaleSeconds >= def.LineSeconds && def.Line.Length > 0)
        {
            _finaleLineSaid = true;
            Messages.Add(Mission.RadioPrefix + def.Line.ToUpperInvariant());
        }

        FinaleOver = FinaleSeconds >= def.EndSeconds;
    }
}
