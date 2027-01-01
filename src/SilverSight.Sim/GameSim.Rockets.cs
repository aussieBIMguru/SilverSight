using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Rockets (QUARRY, R48): a gun whose round is a slow thing you can watch go. It flies with the other thrown
// things (GameSim.Thrown.cs), straight unless it was locked on, and goes off on the first thing it touches, a helicopter included.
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

    private bool OutOfRockets
    {
        get
        {
            if (RocketsFired == 0)
            {
                return false;
            }

            for (int i = 0; i < _thrown.Count; i++)
            {
                if (_thrown[i].Kind == WeaponKind.Rocket)
                {
                    return false;
                }
            }

            int slot = Weapons.SlotOf(Arsenal.Launcher.Id);
            return slot < 0 || Weapons.Slots[slot].Magazine + Weapons.Slots[slot].Reserve == 0;
        }
    }

    /// <summary>Whether there is a helicopter to shoot at that nobody has yet, and something to shoot it with, or may be.</summary>
    private bool HelicopterWorthARocket
    {
        get
        {
            bool flying = false;
            for (int h = 0; h < Level.Def.Helicopters.Count; h++)
            {
                flying |= HelicopterDoing(h) is HelicopterStage.Coming or HelicopterStage.Hovering or HelicopterStage.Attacking;
            }

            return flying && HelicoptersDowned == 0 && !OutOfRockets;
        }
    }

    /// <summary>Seconds a helicopter has to be held in the launcher's sight before a rocket will follow it.</summary>
    public const float LockSeconds = 1.4f;

    /// <summary>How near the middle of the sight it has to be held, in degrees, and how far off it can be, in metres.</summary>
    public const float LockDegrees = 5f, LockMetres = 150f;

    /// <summary>Close to, how far from its middle the sight can be and still have hold of it, in metres: its nose or its tail will do.</summary>
    public const float LockBodyMetres = 4f;

    /// <summary>How fast a rocket that follows can turn, in radians a second, and how long it flies.</summary>
    public const float HomingTurn = 2.6f, HomingSeconds = 8f;

    /// <summary>The helicopter in the launcher's sight, by its place in the level's list, or -1.</summary>
    public int LockOn { get; private set; } = -1;

    /// <summary>How far the launcher has got with it, 0 to 1. At 1 the next rocket follows it.</summary>
    public float LockShare { get; private set; }

    /// <summary>Whether it is locked on. It stays so through a moment's drift: not until half the hold is lost does it let go.</summary>
    public bool Locked { get; private set; }

    private double _nextLockTone;

    /// <summary>The launcher's sight: a helicopter held in the middle of it long enough is locked on to.</summary>
    private void StepLock(float stepSeconds)
    {
        int held = -1;
        if (!PlayerDead && Weapons.Current is { Definition.Rocket: true, Magazine: > 0 } && Weapons.Phase == WeaponPhase.Ready && Aim.Aiming)
        {
            float best = 0f;
            Vector3 eye = ViewEye, aim = Aim.Direction(Player.Yaw, Player.Pitch);
            for (int h = 0; h < Level.Def.Helicopters.Count; h++)
            {
                Vector3 to = HelicopterAt(h) - eye;
                float metres = to.Length();
                if (HelicopterFlying(h) && metres is > 1f and < LockMetres && Vector3.Dot(to / metres, aim) is float near && near > best
                    && near > MathF.Cos(MathF.Max(LockDegrees * MathF.PI / 180f, MathF.Atan(LockBodyMetres / metres)))
                    && !Level.RayCast(State, eye, to / metres, MathF.Max(0.1f, metres - LockBodyMetres), Player.Room, out _))
                {
                    (held, best) = (h, near);
                }
            }
        }

        if (held >= 0 && held != LockOn)
        {
            (LockOn, LockShare, Locked) = (held, 0f, false);
        }

        // One that is falling is nothing to follow any more.
        if (LockOn >= 0 && !HelicopterFlying(LockOn))
        {
            (LockOn, LockShare, Locked) = (-1, 0f, false);
        }

        // Lost, it lets go a little faster than it took hold.
        LockShare = Math.Clamp(LockShare + (held >= 0 ? stepSeconds : -1.5f * stepSeconds) / LockSeconds, 0f, 1f);
        LockOn = LockShare > 0f ? LockOn : -1;
        Locked = LockOn >= 0 && (LockShare >= 1f || (Locked && LockShare > 0.5f));
        if (held >= 0 && Seconds >= _nextLockTone)
        {
            _nextLockTone = Seconds + (Locked ? 0.11 : 0.34 - 0.16 * LockShare);
            Events.Add(new SimEvent(SimEventKind.LockTone, held, Player.Eye, LockShare, Detail: Locked ? 1 : 0));
        }
    }

    private bool HelicopterFlying(int index) =>
        HelicopterDoing(index) is HelicopterStage.Coming or HelicopterStage.Hovering or HelicopterStage.Attacking or HelicopterStage.Leaving;

    /// <summary>The rocket leaves the tube, down the middle of the view.</summary>
    private void LaunchRocket(WeaponDefinition launcher, Vector3 aim)
    {
        RocketsFired++;
        int follows = Locked ? LockOn : -1;
        Vector3 from = HandAhead(aim, 0f);
        _thrown.Add(new ThrownThing(WeaponKind.Rocket, from, aim * launcher.ThrowSpeed, Level.FindRoom(from, Player.Room), follows >= 0 ? HomingSeconds : RocketSeconds, false, false, 0f, true) { Homes = follows });
        (LockShare, Locked) = (0f, false);
    }

    /// <summary>One step of a rocket. Returns true once it has gone off or flown out of the level.</summary>
    private bool StepRocket(ref ThrownThing rocket, float stepSeconds)
    {
        if (rocket.Homes >= 0 && HelicopterFlying(rocket.Homes))
        {
            // Round towards it, no faster than its fins can bring it.
            float speed = rocket.Velocity.Length();
            Vector3 now = rocket.Velocity / speed, want = Vector3.Normalize(HelicopterAt(rocket.Homes) - rocket.Position);
            float angle = MathF.Acos(Math.Clamp(Vector3.Dot(now, want), -1f, 1f)), most = HomingTurn * stepSeconds;
            Vector3 turned = angle <= most ? want : Vector3.Normalize(Vector3.Lerp(now, want, most / angle));
            rocket = rocket with { Velocity = turned * speed };
        }

        Vector3 move = rocket.Velocity * stepSeconds;
        float length = move.Length();
        if (length < 1e-6f)
        {
            return true;
        }

        Vector3 direction = move / length;
        // Out past the edge of the land there is nothing to hit but a helicopter.
        RayHit hit = default;
        bool world = rocket.Room >= 0 && Level.RayCast(State, rocket.Position, direction, length + 0.05f, rocket.Room, out hit);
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
                Explode(new Blast(where, room, RocketRadius, Arsenal.Launcher.Damage) { By = Arsenal.Launcher.Id });
            }

            if (struck >= 0)
            {
                NoteHelicopterEnd(struck, Achievements.HelicopterEnd.Rocket);
                BringDown(struck);
            }

            return true;
        }

        Vector3 next = rocket.Position + move;
        rocket = rocket with { Position = next, Fuse = rocket.Fuse - stepSeconds, Room = Level.FindRoom(next, rocket.Room) };
        return rocket.Fuse <= 0f;
    }
}
