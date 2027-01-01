using System.Numerics;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// What stands on a strip in a jet's way (JetDef.InTheWay; FACTORY, R67): lorries the Meridian have left across it, and burning
// wreckage. Each is knocked aside once, and costs speed.
public sealed partial class GameSim
{
    /// <summary>What the screen says as the jet catches something, and how big the burst is, in metres.</summary>
    public const string JetKnockMessage = "CLIPPED IT";

    private const float JetKnockFire = 4f, JetHalfLong = 6.5f;

    private (string Group, int[] Props, Vector3 Min, Vector3 Max)[]? _inTheWay;

    /// <summary>How many things the jet has caught on the strip.</summary>
    public int JetKnocks { get; private set; }

    private void MeetWhatIsInTheWay(JetDef def, Vector3 forward, Vector3 right)
    {
        _inTheWay ??= WhatIsInTheWay(def);
        foreach ((string group, int[] props, Vector3 min, Vector3 max) in _inTheWay)
        {
            if (State.PropGone[props[0]])
            {
                continue;
            }

            Vector3 half = (max - min) / 2f, to = (min + max) / 2f - _jetFoot;
            float across = MathF.Abs(half.X * right.X) + MathF.Abs(half.Z * right.Z), along = MathF.Abs(half.X * forward.X) + MathF.Abs(half.Z * forward.Z);
            if (MathF.Abs(Vector3.Dot(to, right)) > across + def.HalfWide || MathF.Abs(Vector3.Dot(to, forward)) > along + JetHalfLong)
            {
                continue;
            }

            JetKnocks++;
            Show(props, false);
            Vector3 at = (min + max) / 2f;
            Events.Add(new SimEvent(SimEventKind.Explosion, -1, at, JetKnockFire));
            Flash(at, JetKnockFire * 2f);
            Messages.Add(JetKnockMessage);
            JetSpeed *= def.KnockKeeps;
            _jetLock = def.KnockSeconds;
            int most = def.Knocks.Length == 0 ? 0 : def.Knocks[Math.Min(Mission.Rank, def.Knocks.Length - 1)];
            if (most > 0 && JetKnocks >= most)
            {
                JetSpeed = JetThrottle = 0f;
                SetJet(JetStage.Ditched);
                KillPlayer(string.Empty, forward, DeathCauses.JetWrecked);
                return;
            }
        }
    }

    /// <summary>Each thing by what its id says after the prefix, up to the next full stop: "strip.3.cab" and "strip.3.load" are one lorry.</summary>
    private (string Group, int[] Props, Vector3 Min, Vector3 Max)[] WhatIsInTheWay(JetDef def)
    {
        if (def.InTheWay.Length == 0)
        {
            return [];
        }

        return [.. PropsNamed(def.InTheWay).GroupBy(prop => Level.Props[prop].Def.Id[def.InTheWay.Length..].Split('.')[0]).Select(group => (group.Key, group.ToArray(),
            group.Select(prop => Level.Props[prop].Def.Min).Aggregate(Vector3.Min), group.Select(prop => Level.Props[prop].Def.Max).Aggregate(Vector3.Max)))];
    }
}