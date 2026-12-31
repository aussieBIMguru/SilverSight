using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Levels;

/// <summary>Where to stand in AIRPORT to scan somebody or something, now that nobody knows beforehand who it will be.</summary>
internal static class AirportFinder
{
    /// <summary>A place to stand that can be walked to from another, with a clear line to a thing; and in front of it, if it has a face. Null if there is none.</summary>
    public static Vector3? StandBy(GameSim sim, Vector3 thing, int room, float floor, float height, Vector3 from, int fromRoom, float? faces = null)
    {
        foreach (float metres in (float[])[1.9f, 1.5f, 2.2f, 1.1f])
        {
            foreach (float turn in (float[])[0f, 30f, -30f, 60f, -60f, 90f, -90f, 135f, -135f, 180f])
            {
                if (faces is not null && MathF.Abs(turn) > 60f)
                {
                    continue;
                }

                float yaw = (faces ?? 0f) + turn * MathF.PI / 180f;
                Vector3 at = new(thing.X - MathF.Sin(yaw) * metres, floor, thing.Z - MathF.Cos(yaw) * metres);
                int stands = sim.Level.FindRoom(at + Vector3.UnitY * 0.5f, room);
                if (stands == room && sim.Guards.Planner.Plan(from, fromRoom, at, stands, new RoutePath())
                    && sim.Level.HasLineOfSight(sim.State, at + Vector3.UnitY * 1.6f, thing with { Y = floor + height }, stands))
                {
                    return at;
                }
            }
        }

        return null;
    }

    /// <summary>Somewhere in front of a figure, from where another place can be walked from.</summary>
    public static Vector3? StandBefore(GameSim sim, int figure, Vector3 from, int fromRoom)
    {
        FigureState body = sim.Figures.States[figure];
        return StandBy(sim, body.Position, body.Room, body.Position.Y, 1.58f, from, fromRoom, body.Yaw);
    }

    /// <summary>Somewhere beside a bag.</summary>
    public static Vector3? StandByBag(GameSim sim, int prop, Vector3 from, int fromRoom)
    {
        PropDef bag = sim.Level.Props[prop].Def;
        return StandBy(sim, (bag.Min + bag.Max) / 2f, sim.Level.Props[prop].Room, SilverSight.Sim.Levels.Airport.FieldY, bag.Max.Y + 0.05f - SilverSight.Sim.Levels.Airport.FieldY, from, fromRoom);
    }
}
