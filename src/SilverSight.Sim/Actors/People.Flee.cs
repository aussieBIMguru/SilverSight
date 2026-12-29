using System.Numerics;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

/// <content>Running from a fright to somewhere safer, where the mission names refuges.</content>
public sealed partial class People
{
    /// <summary>How fast someone runs from a fright, in metres a second, and how far off a refuge must be to be worth running to. First guesses.</summary>
    public const float FleeSpeed = 3.6f;

    /// <inheritdoc cref="FleeSpeed"/>
    public const float FleeAtLeastMetres = 5f;

    /// <summary>How far a panic spreads from where it began, in metres, and how far above or below: not through a floor. First guesses.</summary>
    public const float PanicMetres = 130f, PanicStoreyMetres = 2.5f;

    /// <summary>Everybody on the same floor takes fright at something at a place, whether or not it was a shot.</summary>
    public void Panic(Vector3 at)
    {
        _talkOver = true;
        _shotAt = at;
        for (int i = 0; i < _people.Length; i++)
        {
            Vector3 stands = _figures.States[_people[i].Figure].Position;
            if (MathF.Abs(stands.Y - at.Y) < PanicStoreyMetres && Vector3.DistanceSquared(stands, at) < PanicMetres * PanicMetres)
            {
                Frighten(_people[i]);
            }
        }
    }

    /// <summary>
    /// Finds someone who has taken fright somewhere to run to: the nearest of the mission's refuges
    /// (<see cref="MissionDef.FleeTo"/>) that is not where they already are and that they can walk to.
    /// False if there is none, and they go down where they stand.
    /// </summary>
    private bool PlanFlight(Person person)
    {
        string[] refuges = _level.Def.Mission?.FleeTo ?? [];
        FigureState body = _figures.States[person.Figure];
        PadDef? best = null;
        float nearest = float.MaxValue;
        foreach (string id in refuges)
        {
            PadDef? pad = _level.FindPad(id);
            float distance = pad is null ? 0f : Vector3.Distance(pad.Position, body.Position);

            // A little apart for each, so a crowd does not all make for one spot on the floor.
            if (pad is not null && distance >= FleeAtLeastMetres && distance < nearest)
            {
                nearest = distance;
                best = pad;
            }
        }

        if (best is null)
        {
            return false;
        }

        int room = _level.RoomIndex(best.Room);
        float turn = person.Figure * 2.4f, out1 = 0.5f + person.Figure % 4 * 0.45f;
        Vector3 spot = best.Position + new Vector3(MathF.Cos(turn) * out1, 0f, MathF.Sin(turn) * out1);
        return room >= 0 && (_planner.Plan(body.Position, body.Room, spot, room, person.Path) || _planner.Plan(body.Position, body.Room, best.Position, room, person.Path));
    }
}
