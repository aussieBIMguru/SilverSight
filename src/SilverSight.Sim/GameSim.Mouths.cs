using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Men who come out of tunnels while the alarm is on (MouthDef; QUARRY).
public sealed partial class GameSim
{
    /// <summary>The most men out of tunnel mouths on their feet at once, near the player. A first guess.</summary>
    public const int MostOutOfMouths = 2;

    /// <summary>Seconds between any man out of a tunnel and the next, wherever he comes from.</summary>
    public const float MouthGapSeconds = 1.6f;

    /// <summary>One further off than this, in metres, or this far above or below, has been left behind and no longer counts.</summary>
    public const float LeftBehindMetres = 35f, LeftBehindHeight = 5f;

    private float[]? _mouthIn;
    private float _mouthGap;

    /// <summary>How many men have come out of tunnel mouths so far.</summary>
    public int MouthMenSent { get; private set; }

    private void StepMouths(float stepSeconds)
    {
        if (Level.Def.Mission is not { Mouths: { Length: > 0 } mouths })
        {
            return;
        }

        if (_mouthIn is null)
        {
            _mouthIn = new float[mouths.Length];
            for (int i = 0; i < mouths.Length; i++)
            {
                _mouthIn[i] = mouths[i].FirstSeconds;
            }
        }

        if (!Guards.AlarmOn || PlayerDead || Guards.Frozen || FinaleBegun)
        {
            return;
        }

        _mouthGap -= stepSeconds;
        for (int i = 0; i < mouths.Length; i++)
        {
            MouthDef mouth = mouths[i];
            Vector3 to = Player.Position - mouth.At;
            if (MathF.Abs(to.Y) > mouth.RangeHeight || new Vector2(to.X, to.Z).Length() > mouth.RangeMetres)
            {
                continue;
            }

            _mouthIn[i] -= stepSeconds;
            if (_mouthIn[i] <= 0f && _mouthGap <= 0f && NextOf(mouth.Wave) is >= 0 and int next && OutOfMouths(mouths) < MostOutOfMouths && !CanBeSeen(next)
                && Guards.SendWave(mouth.Wave, Player.Position, Player.Room, Events, most: 1) > 0)
            {
                _mouthIn[i] = mouth.EverySeconds;
                _mouthGap = MouthGapSeconds;
                MouthMenSent++;
            }
        }
    }

    private int NextOf(int wave)
    {
        for (int g = 0; g < Guards.All.Count; g++)
        {
            if (Guards.All[g].Wave == wave && Guards.All[g].Mind == GuardMind.Reserve && !Figures.States[Guards.All[g].Figure].IsDown)
            {
                return g;
            }
        }

        return -1;
    }

    /// <summary>Whether somebody appearing where a man waits would appear before the player's eyes.</summary>
    private bool CanBeSeen(int guard)
    {
        Vector3 chest = Figures.States[Guards.All[guard].Figure].Position + Vector3.UnitY * 1.2f;
        return Level.HasLineOfSight(State, ViewEye, chest, Player.Room);
    }

    private bool LeftBehind(Vector3 at) =>
        MathF.Abs(at.Y - Player.Position.Y) > LeftBehindHeight || Vector2.Distance(new(at.X, at.Z), new(Player.Position.X, Player.Position.Z)) > LeftBehindMetres;

    private int OutOfMouths(MouthDef[] mouths)
    {
        int up = 0;
        for (int g = 0; g < Guards.All.Count; g++)
        {
            GuardState guard = Guards.All[g];
            if (guard.Mind is GuardMind.Reserve or GuardMind.Down or GuardMind.HandsUp || Figures.States[guard.Figure].IsDown || LeftBehind(Figures.States[guard.Figure].Position))
            {
                continue;
            }

            foreach (MouthDef mouth in mouths)
            {
                if (mouth.Wave == guard.Wave)
                {
                    up++;
                    break;
                }
            }
        }

        return up;
    }
}