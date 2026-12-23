using System.Numerics;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

// Attackers who come in waves on a clock, not for an alarm (SAFEHOUSE, R18): they know where you are, and
// they keep coming until they are down.
public sealed partial class Guards
{
    /// <summary>
    /// A siege wave sets out: every guard waiting in reserve for it appears where the level put him and
    /// runs for a place, usually where the player is. Returns how many went.
    /// </summary>
    /// <param name="wave">The <see cref="GuardDef.Wave"/> number.</param>
    /// <param name="towards">Where they run to.</param>
    /// <param name="room">The room that is in.</param>
    /// <param name="events">Where to report it.</param>
    public int SendWave(int wave, Vector3 towards, int room, List<SimEvent> events)
    {
        int sent = 0;
        for (int i = 0; i < _guards.Length; i++)
        {
            GuardState guard = _guards[i];
            if (guard.Wave != wave || guard.Mind != GuardMind.Reserve || _figures.States[guard.Figure].IsDown)
            {
                continue;
            }

            sent++;
            _figures.States[guard.Figure].Absent = false;
            guard.Mind = GuardMind.Post;
            Hunt(i, towards, room);
        }

        if (sent > 0)
        {
            events.Add(new SimEvent(SimEventKind.WaveSetOut, -1, towards, sent, Detail: wave));
        }

        return sent;
    }

    /// <summary>
    /// Keeps a siege's attackers coming: any of them who has gone back to standing about, having lost the
    /// player or never found them, is sent to where the player is now.
    /// </summary>
    /// <param name="firstWave">The lowest <see cref="GuardDef.Wave"/> number that is a siege wave.</param>
    /// <param name="towards">Where the player is.</param>
    /// <param name="room">The room that is in.</param>
    public void PressOn(int firstWave, Vector3 towards, int room)
    {
        for (int i = 0; i < _guards.Length; i++)
        {
            GuardState guard = _guards[i];
            if (guard.Wave >= firstWave && guard.Mind is GuardMind.Post or GuardMind.Patrol && !_figures.States[guard.Figure].IsDown)
            {
                Hunt(i, towards, room);
            }
        }
    }

    /// <summary>How many of a siege's attackers are on their feet and in the level, and how many of those stand in a room of a set.</summary>
    /// <param name="firstWave">The lowest <see cref="GuardDef.Wave"/> number that is a siege wave.</param>
    /// <param name="rooms">True for each room that counts, by index; null to count none.</param>
    /// <param name="inRooms">How many of them stand in such a room.</param>
    public int AttackersUp(int firstWave, bool[]? rooms, out int inRooms)
    {
        int up = 0;
        inRooms = 0;
        for (int i = 0; i < _guards.Length; i++)
        {
            GuardState guard = _guards[i];
            FigureState body = _figures.States[guard.Figure];
            if (guard.Wave < firstWave || guard.Mind is GuardMind.Reserve or GuardMind.Down or GuardMind.HandsUp || body.IsDown || body.Absent)
            {
                continue;
            }

            up++;
            if (rooms is not null && body.Room >= 0 && rooms[body.Room])
            {
                inRooms++;
            }
        }

        return up;
    }

    /// <summary>Whether any guard who is up and in the level is within a distance of a point, on the same floor.</summary>
    public bool AnyoneNear(Vector3 point, float metres)
    {
        for (int i = 0; i < _guards.Length; i++)
        {
            GuardState guard = _guards[i];
            FigureState body = _figures.States[guard.Figure];
            if (guard.Mind is GuardMind.Reserve or GuardMind.Down || body.IsDown || body.Absent || guard.Def.Dummy)
            {
                continue;
            }

            Vector3 apart = body.Position - point;
            if (MathF.Abs(apart.Y) < SameFloorMetres && apart.X * apart.X + apart.Z * apart.Z < metres * metres)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>How far apart in height two things may be and still be on the same floor, in metres.</summary>
    public const float SameFloorMetres = 1.6f;

    /// <summary>Sends one man running to a place to look for the player there.</summary>
    private void Hunt(int index, Vector3 towards, int room)
    {
        GuardState guard = _guards[index];
        guard.Alert = true;
        guard.Searches = true;
        guard.Notice = MathF.Max(guard.Notice, Suspicious);
        guard.Interest = towards;
        guard.InterestRoom = room;
        SetMind(index, GuardMind.Investigate);
        if (!GoTo(index, towards, Tuning.RunSpeed))
        {
            StartSearch(index, Tuning.SearchPlaces);
        }
    }
}
