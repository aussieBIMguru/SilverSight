using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Rockets (QUARRY, R48): a gun whose round is a slow thing you can watch go. It flies with the other thrown
// things (GameSim.Thrown.cs), straight, and goes off on the first thing it touches, a helicopter included.
public sealed partial class GameSim
{
    /// <summary>How long a rocket flies before it is spent, in seconds.</summary>
    public const float RocketSeconds = 4f;

    /// <summary>How far its blast reaches, in metres. Its damage is the weapon's.</summary>
    public const float RocketRadius = 5f;

    /// <summary>How far short of what it struck it goes off, in metres, so that the blast has a clear line out.</summary>
    private const float RocketShortMetres = 0.15f;

    /// <summary>How many rockets have been fired, for tests.</summary>
    public int RocketsFired { get; private set; }

    /// <summary>The rocket leaves the tube, down the middle of the view.</summary>
    private void LaunchRocket(WeaponDefinition launcher, Vector3 aim)
    {
        RocketsFired++;
        Vector3 from = HandAhead(aim, 0f);
        _thrown.Add(new ThrownThing(WeaponKind.Rocket, from, aim * launcher.ThrowSpeed, Level.FindRoom(from, Player.Room), RocketSeconds, false, false, 0f, true));
    }

    /// <summary>One step of a rocket. Returns true once it has gone off or flown out of the level.</summary>
    private bool StepRocket(ref ThrownThing rocket, float stepSeconds)
    {
        Vector3 move = rocket.Velocity * stepSeconds;
        float length = move.Length();
        if (length < 1e-6f || rocket.Room < 0)
        {
            return true;
        }

        Vector3 direction = move / length;
        bool world = Level.RayCast(State, rocket.Position, direction, length + 0.05f, rocket.Room, out RayHit hit);
        float reach = world ? hit.Distance : length;
        if (Figures.RayCast(rocket.Position, direction, reach, Seconds, out _, out BodyHit body))
        {
            (world, reach) = (true, body.Distance);
        }

        int struck = HelicopterStruck(rocket.Position, direction, reach, out float at);
        reach = struck >= 0 ? at : reach;
        if (struck >= 0 || world)
        {
            Vector3 where = rocket.Position + direction * MathF.Max(0f, reach - RocketShortMetres);
            int room = Level.FindRoom(where, rocket.Room);
            if (room >= 0)
            {
                Explode(new Blast(where, room, RocketRadius, Arsenal.Launcher.Damage));
            }

            if (struck >= 0)
            {
                BringDown(struck);
            }

            return true;
        }

        Vector3 next = rocket.Position + move;
        rocket = rocket with { Position = next, Fuse = rocket.Fuse - stepSeconds, Room = Level.FindRoom(next, rocket.Room) };
        return rocket.Fuse <= 0f;
    }
}
