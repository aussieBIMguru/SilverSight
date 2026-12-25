using System.Numerics;
using SilverSight.Sim.Actors;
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

    /// <summary>Seconds since it began; or, where the allies come up to the player first, since one of them reached the player.</summary>
    public float FinaleSeconds { get; private set; }

    /// <summary>True once one of the allies has come up to the player, where the end waits for that (<see cref="FinaleDef.AlliesClose"/>).</summary>
    public bool FinaleMet { get; private set; }

    /// <summary>How far off an ally the player is turned to face may be, in metres.</summary>
    public const float FaceWithinMetres = 30f;

    private float _finaleMeetWait;

    /// <summary>The nearest ally on his feet within a distance of the player and in plain sight of them, as an index into the allies; or −1.</summary>
    private int NearestAllyInSight(float metres)
    {
        int nearest = -1;
        float best = metres * metres;
        for (int i = 0; _allies is not null && i < _allies.Length; i++)
        {
            FigureState body = Figures.States[_allies[i].Figure];
            Vector3 chest = body.Position + Vector3.UnitY * AllyChestHeight;
            float distance = Vector3.DistanceSquared(Player.Eye, chest);
            if (body.Solid && distance < best && Level.HasLineOfSight(State, Player.Eye, chest, Player.Room))
            {
                best = distance;
                nearest = i;
            }
        }

        return nearest;
    }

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

        // Where the allies are to come up to the player first, the moment waits for one of them (they
        // are sent in GameSim.Allies.cs): until then the player may still walk about, and be followed.
        if (def.AlliesClose && !FinaleMet)
        {
            _finaleMeetWait += stepSeconds;
            FinaleMet = AlliesStanding == 0 || _finaleMeetWait >= def.MeetWaitSeconds || NearestAllyInSight(def.MeetMetres) >= 0;
            if (!FinaleMet)
            {
                return;
            }
        }

        FinaleSeconds += stepSeconds;
        if (!FinaleHolds && FinaleSeconds >= def.TurnSeconds)
        {
            FinaleHolds = true;
            Events.Add(new SimEvent(SimEventKind.FinaleTurned, -1, Player.Position));
        }

        if (FinaleHolds && def.AlliesClose && NearestAllyInSight(FaceWithinMetres) is >= 0 and int facing)
        {
            // Hands off the controls, the player is turned to look at whoever has a gun on them.
            Vector3 chest = Figures.States[_allies![facing].Figure].Position + Vector3.UnitY * AllyChestHeight, to = chest - Player.Eye;
            float flat = MathF.Sqrt(to.X * to.X + to.Z * to.Z);
            if (flat > 0.05f)
            {
                Player.TurnTowards(MathF.Atan2(-to.X, -to.Z), MathF.Atan2(to.Y, flat), def.FaceDegreesPerSecond * MathF.PI / 180f * stepSeconds);
            }
        }

        if (!_finaleLineSaid && FinaleSeconds >= def.LineSeconds && def.Line.Length > 0)
        {
            _finaleLineSaid = true;
            Messages.Add(Mission.RadioPrefix + def.Line.ToUpperInvariant());
        }

        FinaleOver = FinaleSeconds >= def.EndSeconds;
    }
}
