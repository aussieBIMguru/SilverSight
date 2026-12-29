using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

// A crowd that runs (STREETS, R42; CrowdDef): on a shot or a blast everyone near makes for the nearest way
// off and is gone, some after a moment on the ground. Nobody gets up and carries on as if nothing had happened.
public sealed partial class People
{
    /// <summary>
    /// How much longer than the crow flies a way off may be to walk and still be the nearest: past this it
    /// is on the other side of a row of houses. A share, and metres on top. First guesses.
    /// </summary>
    private const float RoundaboutShare = 1.7f, RoundaboutMetres = 8f;

    /// <summary>What a way off that lies past the shooting is reckoned further by, in metres. A first guess.</summary>
    private const float PastTheShotMetres = 25f;

    /// <summary>How near a way off may be and still be run to: somebody beside a door goes in at it.</summary>
    private const float CrowdAtLeastMetres = 1f;

    private Vector3 _shotAt;
    private bool[]? _refugeTried;

    /// <summary>The level's crowd, or null where people are frightened as they always were.</summary>
    private CrowdDef? Crowd => _level.Def.Mission?.Crowd;

    /// <summary>How many of the level's ordinary people are still in it and on their feet.</summary>
    public int BystandersAbout
    {
        get
        {
            int about = 0;
            for (int i = 0; i < _people.Length; i++)
            {
                FigureState body = _figures.States[_people[i].Figure];
                about += _people[i].Def.Role == FigureRole.Civilian && !body.Absent && !body.IsDown ? 1 : 0;
            }

            return about;
        }
    }

    /// <summary>Whether someone in a crowd drops first: the same ones every time, so a run repeats.</summary>
    private static bool DropsFirst(CrowdDef crowd, Person person) => crowd.CrouchOneIn > 0 && person.Figure % crowd.CrouchOneIn == 0;

    /// <summary>
    /// The way off for someone in a crowd: the nearest that is not past the shooting and not on the other
    /// side of the houses. The path to it is left in theirs. False if there is no way to any.
    /// </summary>
    private bool PlanWayOff(Person person)
    {
        string[] refuges = _level.Def.Mission?.FleeTo ?? [];
        _refugeTried ??= new bool[refuges.Length];
        Array.Clear(_refugeTried);
        FigureState body = _figures.States[person.Figure];
        Vector3 toShot = _shotAt - body.Position;
        for (int tries = 0; tries < refuges.Length; tries++)
        {
            int best = -1;
            float least = float.MaxValue, bestMetres = 0f;
            PadDef? to = null;
            for (int i = 0; i < refuges.Length; i++)
            {
                if (_refugeTried[i] || _level.FindPad(refuges[i]) is not PadDef pad)
                {
                    continue;
                }

                Vector3 way = pad.Position - body.Position;
                if (Crowd is { KeepsToItsFloor: true } && MathF.Abs(way.Y) > PanicStoreyMetres)
                {
                    continue;
                }

                float metres = way.Length();
                bool past = toShot.LengthSquared() < metres * metres && Vector3.Dot(way, toShot) > 0.7f * metres * toShot.Length();
                float cost = metres + (past ? PastTheShotMetres : 0f);
                if (metres >= CrowdAtLeastMetres && cost < least)
                {
                    (best, least, bestMetres, to) = (i, cost, metres, pad);
                }
            }

            if (to is null)
            {
                break;
            }

            _refugeTried[best] = true;
            int room = _level.RoomIndex(to.Room);
            if (room >= 0 && _planner.Plan(body.Position, body.Room, to.Position, room, person.Path) && !Locked(person.Path) && Length(person.Path, body.Position) < bestMetres * RoundaboutShare + RoundaboutMetres)
            {
                return true;
            }
        }

        person.Path.Clear();
        return false;
    }

    /// <summary>Whether a door on a path is locked: nobody runs to a gate they cannot open.</summary>
    private bool Locked(RoutePath path)
    {
        for (int i = 0; i < path.Count; i++)
        {
            int portal = path.Portal(i), door = portal >= 0 ? _level.Portals[portal].Door : -1;
            if (door >= 0 && (_state.DoorLocked[door] || _state.DoorBarred[door]))
            {
                return true;
            }
        }

        return false;
    }

    private static float Length(RoutePath path, Vector3 from)
    {
        float walk = 0f;
        for (int point = 0; point < path.Count; point++)
        {
            walk += Vector3.Distance(from, path.Point(point));
            from = path.Point(point);
        }

        return walk;
    }

    /// <summary>
    /// Someone in a crowd who has got to the way off: gone a moment later if the player cannot see them, and
    /// before long if they can.
    /// </summary>
    private bool GoneFromTheStreet(Person person, FigureState body, CrowdDef crowd, in PlayerSeen player) =>
        person.SafeSeconds >= crowd.GoneInSightSeconds
        || (person.SafeSeconds >= crowd.GoneSeconds && !_level.HasLineOfSight(_state, player.Eye, body.Position + Vector3.UnitY * 1.2f, player.Room));
}
