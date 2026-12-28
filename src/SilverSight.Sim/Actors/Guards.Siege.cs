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
    /// <param name="most">How many may go at once: all of them unless told.</param>
    public int SendWave(int wave, Vector3 towards, int room, List<SimEvent> events, int most = int.MaxValue)
    {
        int sent = 0;
        for (int i = 0; i < _guards.Length && sent < most; i++)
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

    /// <summary>Whether any guard on his feet has the player in sight at this moment.</summary>
    public bool AnyoneSeesThePlayer
    {
        get
        {
            for (int i = 0; i < _guards.Length; i++)
            {
                if (_guards[i].SeesPlayer && _guards[i].Mind != GuardMind.Reserve && !_figures.States[_guards[i].Figure].IsDown)
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>
    /// The nearest few men of some waves come right up to a place, whatever they were about: to look over
    /// or behind the thing somebody is hiding behind.
    /// </summary>
    /// <param name="firstWave">The lowest <see cref="GuardDef.Wave"/> number that may come.</param>
    /// <param name="place">Where to.</param>
    /// <param name="room">The room that is in.</param>
    /// <param name="most">How many.</param>
    public void ComeUpTo(int firstWave, Vector3 place, int room, int most)
    {
        float beyond = -1f;
        for (int sent = 0; sent < most; sent++)
        {
            int best = -1;
            float nearest = float.MaxValue;
            for (int i = 0; i < _guards.Length; i++)
            {
                FigureState body = _figures.States[_guards[i].Figure];
                float away = Vector3.DistanceSquared(body.Position, place);
                if (_guards[i].Wave >= firstWave && !body.IsDown && !body.Absent && _guards[i].Mind is not (GuardMind.Reserve or GuardMind.Down or GuardMind.HandsUp) && !_guards[i].Asleep
                    && away > beyond && away < nearest)
                {
                    (best, nearest) = (i, away);
                }
            }

            if (best < 0)
            {
                return;
            }

            beyond = nearest;
            Hunt(best, place, room);
        }
    }

    /// <summary>
    /// The men left behind take their places: every guard waiting in reserve for a wave appears where the
    /// level put him and stands there, ready, but only one whose place the player cannot see and is not
    /// near. Call it each step until they are all out. Returns how many appeared this time.
    /// </summary>
    /// <param name="wave">The <see cref="GuardDef.Wave"/> number.</param>
    /// <param name="player">Where the player is and looks from.</param>
    /// <param name="clearMetres">How far the player must be from a man's place.</param>
    public int PostLate(int wave, in PlayerSeen player, float clearMetres)
    {
        int posted = 0;
        for (int i = 0; i < _guards.Length; i++)
        {
            GuardState guard = _guards[i];
            FigureState body = _figures.States[guard.Figure];
            if (guard.Wave != wave || guard.Mind != GuardMind.Reserve || body.IsDown)
            {
                continue;
            }

            Vector3 feet = body.Position, head = feet + Vector3.UnitY * Tuning.EyeHeight;
            if (Vector3.DistanceSquared(feet, player.Feet) < clearMetres * clearMetres
                || _level.HasLineOfSight(_state, head, player.Eye, body.Room)
                || _level.HasLineOfSight(_state, feet + Vector3.UnitY * LateShinMetres, player.Eye, body.Room))
            {
                continue;
            }

            body.Absent = false;
            guard.Mind = GuardMind.Post;
            guard.Alert = true;
            posted++;
        }

        return posted;
    }

    /// <summary>How far up a man left behind the lower of the two sight checks is made, in metres.</summary>
    public const float LateShinMetres = 0.3f;

    private float[]? _healthAtFirst;

    /// <summary>
    /// Whether any man of a wave who waits in plain view (held in reserve, but not hidden) has reason to
    /// start it: he is down or hurt, or he has a clear sight of the player within a distance.
    /// </summary>
    public bool SentryRoused(int wave, in PlayerSeen player, float metres)
    {
        // What each man's health was when first asked: a clearance scales it, so "full" is not one number.
        if (_healthAtFirst is null)
        {
            _healthAtFirst = new float[_guards.Length];
            for (int i = 0; i < _guards.Length; i++)
            {
                _healthAtFirst[i] = _figures.States[_guards[i].Figure].Health;
            }
        }

        for (int i = 0; i < _guards.Length; i++)
        {
            GuardState guard = _guards[i];
            FigureState body = _figures.States[guard.Figure];
            if (guard.Wave != wave || guard.Mind != GuardMind.Reserve || guard.Def.Hidden)
            {
                continue;
            }

            if (body.IsDown || body.Health < _healthAtFirst[i])
            {
                return true;
            }

            Vector3 eye = body.Position + Vector3.UnitY * Tuning.EyeHeight;
            if (player.Alive && Vector3.DistanceSquared(eye, player.Eye) < metres * metres && _level.HasLineOfSight(_state, eye, player.Eye, body.Room))
            {
                return true;
            }
        }

        return false;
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
    /// <param name="point">The point.</param>
    /// <param name="metres">How near.</param>
    /// <param name="inSight">True to count only a man with nothing solid between him and the point: one in the next room, the other side of a wall, is not near it.</param>
    public bool AnyoneNear(Vector3 point, float metres, bool inSight = false)
    {
        for (int i = 0; i < _guards.Length; i++)
        {
            GuardState guard = _guards[i];
            FigureState body = _figures.States[guard.Figure];
            if (guard.Mind is GuardMind.Reserve or GuardMind.Down || body.IsDown || body.Absent || guard.Senseless)
            {
                continue;
            }

            Vector3 apart = body.Position - point;
            if (MathF.Abs(apart.Y) < SameFloorMetres && apart.X * apart.X + apart.Z * apart.Z < metres * metres
                && (!inSight || _level.HasLineOfSight(_state, body.Position + Vector3.UnitY * 1.2f, point, body.Room)))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Whether anyone is at a barred door on the side it can be forced from: within reach of it, on the
    /// same floor, on the far side from the bar, and with nothing between him and the door.
    /// </summary>
    /// <param name="door">The middle of the door, at its sill.</param>
    /// <param name="farSide">In plan, the way from the door towards the side without the bar; zero if either side will do.</param>
    /// <param name="metres">How near he must be.</param>
    public bool AnyoneForcing(Vector3 door, Vector2 farSide, float metres)
    {
        Vector3 chest = door + Vector3.UnitY * 1.2f + new Vector3(farSide.X, 0f, farSide.Y) * 0.4f;
        for (int i = 0; i < _guards.Length; i++)
        {
            GuardState guard = _guards[i];
            FigureState body = _figures.States[guard.Figure];
            if (guard.Mind is GuardMind.Reserve or GuardMind.Down || body.IsDown || body.Absent || guard.Senseless)
            {
                continue;
            }

            Vector3 apart = body.Position - door;
            Vector2 plan = new(apart.X, apart.Z);
            if (MathF.Abs(apart.Y) >= SameFloorMetres || plan.LengthSquared() >= metres * metres || (farSide != Vector2.Zero && Vector2.Dot(plan, farSide) < 0.05f))
            {
                continue;
            }

            if (_level.HasLineOfSight(_state, body.Position + Vector3.UnitY * 1.2f, chest, body.Room))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The fewest metres between any two of a siege's attackers who are on their feet; a large number if there are fewer than two.</summary>
    public float ClosestPair(int firstWave)
    {
        float closest = float.MaxValue;
        for (int i = 0; i < _guards.Length; i++)
        {
            FigureState a = _figures.States[_guards[i].Figure];
            if (_guards[i].Wave < firstWave || _guards[i].Mind is GuardMind.Reserve or GuardMind.Down || a.IsDown || a.Absent)
            {
                continue;
            }

            for (int j = i + 1; j < _guards.Length; j++)
            {
                FigureState b = _figures.States[_guards[j].Figure];
                if (_guards[j].Wave < firstWave || _guards[j].Mind is GuardMind.Reserve or GuardMind.Down || b.IsDown || b.Absent)
                {
                    continue;
                }

                closest = MathF.Min(closest, Vector3.Distance(a.Position, b.Position));
            }
        }

        return closest;
    }

    /// <summary>A man on show stops performing: his night vision is down, he knows where the player is, and he comes for them.</summary>
    public void EndPerformance(int index, Vector3 towards, int room)
    {
        if (index < 0 || !_guards[index].Performing)
        {
            return;
        }

        GuardState guard = _guards[index];
        (guard.Performing, guard.NightEyes) = (false, true);
        if (!_figures.States[guard.Figure].IsDown)
        {
            Hunt(index, towards, room);
        }
    }

    /// <summary>How far apart in height two things may be and still be on the same floor, in metres.</summary>
    public const float SameFloorMetres = 1.6f;

    /// <summary>Sends so many of the men still up and not already busy, nearest first, to look for the player at a place.</summary>
    public void SendNearest(int men, Vector3 towards, int room)
    {
        for (int sent = 0; sent < men; sent++)
        {
            int nearest = -1;
            float best = float.MaxValue;
            for (int i = 0; i < _guards.Length; i++)
            {
                GuardState guard = _guards[i];
                float away = Vector3.DistanceSquared(_figures.States[guard.Figure].Position, towards);
                if (guard.Mind is GuardMind.Post or GuardMind.Patrol && !guard.Senseless && !guard.HasSpotted && !_figures.States[guard.Figure].IsDown && away < best)
                {
                    (nearest, best) = (i, away);
                }
            }

            if (nearest < 0)
            {
                return;
            }

            Hunt(nearest, towards, room);
        }
    }

    /// <summary>Sends one man running to a place to look for the player there.</summary>
    public void Hunt(int index, Vector3 towards, int room)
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
