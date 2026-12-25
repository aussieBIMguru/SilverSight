using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

// Men who have come for somebody other than the player (SnatchDef; WORKSHOP, R34). They are sent as any
// wave is, but to where that person is; this keeps them going there, by a place on the way if their wave
// has one, and says whether any of them has got there.
public sealed partial class Guards
{
    /// <summary>How near a place on the way a man must come for it to count as passed, in metres.</summary>
    public const float ViaReachedMetres = 1.6f;

    /// <summary>How far the person they have come for may move before a man on his way is sent after them afresh, in metres.</summary>
    public const float SnatchResendMetres = 1.5f;

    /// <summary>
    /// Keeps the men who have come for somebody going to them: any of them who is not in a fight and is
    /// not there yet is sent, by his wave's place on the way if he has not passed it.
    /// </summary>
    /// <param name="snatch">Who they have come for, and which waves.</param>
    /// <param name="passed">For each guard, whether he has passed his wave's place on the way: kept by the caller.</param>
    /// <param name="who">Where the person is.</param>
    /// <param name="room">The room that is in.</param>
    public void PressFor(SnatchDef snatch, bool[] passed, Vector3 who, int room)
    {
        for (int i = 0; i < _guards.Length; i++)
        {
            GuardState guard = _guards[i];
            FigureState body = _figures.States[guard.Figure];
            if (Array.IndexOf(snatch.Waves, guard.Wave) < 0 || guard.Mind is GuardMind.Reserve or GuardMind.Down || body.IsDown || body.Absent)
            {
                continue;
            }

            Vector3 to = who;
            int toRoom = room;
            if (!passed[i])
            {
                SnatchVia? via = null;
                foreach (SnatchVia one in snatch.Via)
                {
                    via = one.Wave == guard.Wave ? one : via;
                }

                if (via is null || Vector3.Distance(body.Position, via.At) < ViaReachedMetres)
                {
                    passed[i] = true;
                }
                else
                {
                    (to, toRoom) = (via.At, _level.RoomIndex(via.Room));
                }
            }

            // In a fight, or doing something that has its own end: left to it.
            if (guard.Mind is not (GuardMind.Post or GuardMind.Patrol or GuardMind.Investigate or GuardMind.Search))
            {
                continue;
            }

            bool there = passed[i] && Vector3.Distance(body.Position, who) < snatch.Metres * 0.6f;
            bool onHisWay = guard.Mind == GuardMind.Investigate && Vector3.Distance(guard.Interest, to) < SnatchResendMetres;
            if (!there && !onHisWay && toRoom >= 0)
            {
                Hunt(i, to, toRoom);
            }
        }
    }

    /// <summary>Whether any man of some waves who is on his feet stands within a distance of a point, on its floor, with nothing between.</summary>
    /// <param name="waves">The <see cref="GuardDef.Wave"/> numbers that count.</param>
    /// <param name="point">The point, at chest height.</param>
    /// <param name="metres">How near.</param>
    public bool AnyOfWavesAt(int[] waves, Vector3 point, float metres)
    {
        for (int i = 0; i < _guards.Length; i++)
        {
            GuardState guard = _guards[i];
            FigureState body = _figures.States[guard.Figure];
            if (Array.IndexOf(waves, guard.Wave) < 0 || guard.Mind is GuardMind.Reserve or GuardMind.Down or GuardMind.HandsUp || body.IsDown || body.Absent)
            {
                continue;
            }

            Vector3 apart = body.Position - point;
            if (MathF.Abs(apart.Y) < SameFloorMetres + 1.2f && apart.X * apart.X + apart.Z * apart.Z < metres * metres
                && _level.HasLineOfSight(_state, body.Position + Vector3.UnitY * 1.2f, point, body.Room))
            {
                return true;
            }
        }

        return false;
    }
}
