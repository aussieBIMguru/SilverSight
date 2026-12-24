using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// What ARCHIVE brought (R21). Being caught by guards who are colleagues: walked back to a desk, the clock
// charged, everyone stood down; or, once, spoken for by someone who was near. (The gadgets it issued
// are in GameSim.Gadgets.cs.)
public sealed partial class GameSim
{
    /// <summary>How many times the player has been caught and walked back.</summary>
    public int TimesCaught { get; private set; }

    /// <summary>True once the mission's voucher has spoken for the player: they do it once.</summary>
    public bool Vouched { get; private set; }

    /// <summary>
    /// Where the guards catch and never shoot: the step someone reaches the player. Near the mission's
    /// voucher, the first time, they are spoken for and nothing is counted. Otherwise it is counted,
    /// the clock is charged, the player is stood at the pad and everyone goes back to his round.
    /// Whether that is one time too many is the mission's rule to judge.
    /// </summary>
    private void StepEscort()
    {
        int by = Guards.CaughtBy;
        Guards.CaughtBy = -1;
        if (by < 0 || PlayerDead || Level.Def.Mission?.Escort is not EscortDef escort)
        {
            return;
        }

        if (!Vouched && escort.Voucher is string who && VoucherIsNear(who, escort.VouchMetres))
        {
            Vouched = true;
            Guards.StandDown(Events);
            Messages.Add(escort.VouchLine);
            SayVouch(who, escort.VouchWords);
            return;
        }

        TimesCaught++;
        Mission.Stats.Seconds += escort.PenaltySeconds;
        Guards.StandDown(Events);
        if (Level.FindPad(escort.Pad) is PadDef pad)
        {
            Player.Place(Level, pad.Position, pad.YawDegrees * MathF.PI / 180f);
        }

        Weapons.StartHolstered();
        Messages.Add(escort.Message);
    }

    /// <summary>The voucher's words, aloud, from where they are.</summary>
    private void SayVouch(string id, string words)
    {
        for (int i = 0; i < Level.Figures.Count && words.Length > 0; i++)
        {
            if (Level.Figures[i].Def.Id == id)
            {
                Guards.Spoken.Add(new SpokenLine(People.SpeakerOf(i), words, Figures.States[i].Position + Vector3.UnitY * 1.2f, Shout: false));
                return;
            }
        }
    }

    /// <summary>Whether the voucher is on their feet or in their chair, alive, within reach of the player.</summary>
    private bool VoucherIsNear(string id, float metres)
    {
        for (int i = 0; i < Level.Figures.Count; i++)
        {
            if (Level.Figures[i].Def.Id == id)
            {
                FigureState body = Figures.States[i];
                return !body.IsDown && MathF.Abs(body.Position.Y - Player.Position.Y) < 1.5f && Vector3.Distance(body.Position, Player.Position) <= metres;
            }
        }

        return false;
    }
}