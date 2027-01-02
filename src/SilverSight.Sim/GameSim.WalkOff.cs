using SilverSight.Sim.Actors;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// People with somewhere else to be (WalkOffDef; FACTORY, R67).
public sealed partial class GameSim
{
    private double[] _walkOffAt = [];

    /// <summary>The stage each has reached: 0 not yet, 1 on the way, 2 over and done with.</summary>
    private byte[] _walkOffStage = [];

    private void StepWalkOffs()
    {
        WalkOffDef[] all = Level.Def.Mission?.WalkOffs ?? [];
        if (_walkOffAt.Length != all.Length)
        {
            (_walkOffAt, _walkOffStage) = (new double[all.Length], new byte[all.Length]);
        }

        for (int i = 0; i < all.Length; i++)
        {
            WalkOffDef def = all[i];
            if (_walkOffStage[i] == 2 || Mission.StateOf(def.After) != ObjectiveState.Done)
            {
                continue;
            }

            _walkOffAt[i] = _walkOffAt[i] == 0.0 ? Seconds + def.AfterSeconds : _walkOffAt[i];
            if (Seconds < _walkOffAt[i])
            {
                continue;
            }

            if (_walkOffStage[i] == 0)
            {
                _walkOffStage[i] = 1;
                if (GuardNamed(def.Who) is >= 0 and int who && Level.FindPad(def.Pad) is PadDef pad)
                {
                    Guards.SendAway(who, pad.Position, def.Runs ? Guards.Tuning.RunSpeed : Guards.Tuning.WalkSpeed);
                }
            }

            if (def.Becomes is null)
            {
                _walkOffStage[i] = 2;
            }
            else if (Seconds >= _walkOffAt[i] + def.BecomesSeconds && GuardNamed(def.Who) is >= 0 and int first && GuardNamed(def.Becomes) is >= 0 and int next && IsGone(first, next, def.Found))
            {
                _walkOffStage[i] = 2;
            }
        }
    }

    /// <summary>
    /// Has the same person be in the second place, once they are not in the first: nobody is in two places at once, and nobody disappears while the
    /// player looks at them. Put to sleep, they are found and woken, so that the mission can go on; killed, they are not met again.
    /// </summary>
    private bool IsGone(int first, int next, string found)
    {
        FigureState body = Guards.BodyOf(first);
        if (!body.IsAlive)
        {
            Figures.Hurt(Guards.All[next].Figure, CrashDamage * 10f, Seconds, null);
            return true;
        }

        if (!body.Absent && (InSight(body.Position) || Carrying == Guards.All[first].Figure))
        {
            return false;
        }

        if (body.IsDown && !body.Absent)
        {
            Messages.Add(found);
        }

        body.Absent = true;
        Guards.Appear(next);
        return true;
    }
}