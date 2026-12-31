using System.Numerics;

namespace SilverSight.Sim;

// What is left of a snowmobile (GameSim.Sleds.cs), and who may go where it lies. Every number is a first guess until played.
public sealed partial class GameSim
{
    /// <summary>How far short of clear a push may leave somebody before they count as pinned, in metres, and for how many seconds before the wreck lets them by.</summary>
    private const float WreckPinnedMetres = 0.02f, WreckPinnedSeconds = 0.3f;

    /// <summary>The widest opening a wreck could fill, and how near the middle of one another machine may go. In metres.</summary>
    private const float WreckFillsMetres = 4f, SledWreckRoom = 1.9f;

    /// <summary>
    /// Nobody walks through what is left of one, unless it would shut them in: one lying in a doorway stops nobody, and one that has
    /// somebody pinned against something solid lets them by until they are clear of it.
    /// </summary>
    private void KeepOffTheWreck(Sled sled, float stepSeconds)
    {
        Vector3 off = Player.Position - sled.At;
        Vector2 to = new(off.X, off.Z);
        float clear = SledWreckMetres + Player.Tuning.Radius, metres = to.Length();
        if (metres >= clear || MathF.Abs(off.Y) >= 1f)
        {
            (sled.Pins, sled.GivesWay) = (0f, false);
            return;
        }

        if (sled.InADoorway || sled.GivesWay)
        {
            return;
        }

        Player.Nudge(Level, State, (metres > 0.05f ? to / metres : Vector2.UnitY) * (clear - metres));
        Vector2 now = new(Player.Position.X - sled.At.X, Player.Position.Z - sled.At.Z);
        sled.Pins = now.Length() < clear - WreckPinnedMetres ? sled.Pins + stepSeconds : 0f;
        sled.GivesWay = sled.Pins >= WreckPinnedSeconds;
    }

    /// <summary>Whether a wreck lies in or against an opening too narrow to go round it in.</summary>
    private bool LiesInADoorway(Vector3 at)
    {
        Vector2 plan = new(at.X, at.Z);
        for (int i = 0; i < Level.Portals.Count; i++)
        {
            Vector2 a = Level.Portals[i].A, along = Level.Portals[i].B - a;
            float share = Math.Clamp(Vector2.Dot(plan - a, along) / MathF.Max(1e-4f, along.LengthSquared()), 0f, 1f);
            if (along.Length() < WreckFillsMetres && Vector2.Distance(plan, a + along * share) < SledWreckMetres + Player.Tuning.Radius * 2f)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>What is left of any machine within so many metres of a place goes down with the ice there.</summary>
    private void TakeWrecks(Vector3 at, float metres)
    {
        for (int i = 0; _sledRuns is not null && i < _sledRuns.Length; i++)
        {
            if (_sledRuns[i].Stage == SledStage.Wrecked && Flat(_sledRuns[i].At - at).Length() < metres)
            {
                TurnSled(i, _sledRuns[i], SledStage.Gone);
            }
        }
    }

    /// <summary>Whether going from one place to another takes a machine into a wreck: it may always go further from one.</summary>
    private bool IntoAWreck(Vector2 from, Vector2 to)
    {
        foreach (Sled other in _sledRuns!)
        {
            Vector2 wreck = new(other.At.X, other.At.Z);
            if (other.Stage == SledStage.Wrecked && Vector2.Distance(to, wreck) is float near && near < SledWreckRoom && near < Vector2.Distance(from, wreck))
            {
                return true;
            }
        }

        return false;
    }
}
