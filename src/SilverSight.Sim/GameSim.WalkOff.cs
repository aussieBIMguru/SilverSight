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
                    Guards.SendAway(who, pad.Position, Guards.Tuning.WalkSpeed);
                }
            }

            if (def.Becomes is null)
            {
                _walkOffStage[i] = 2;
            }
            else if (Seconds >= _walkOffAt[i] + def.BecomesSeconds)
            {
                _walkOffStage[i] = 2;
                if (GuardNamed(def.Becomes) is >= 0 and int next)
                {
                    Guards.Appear(next);
                }
            }
        }
    }
}