using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Achievements;

// The ones that can be earned in any mission.
public sealed partial class AchievementWatch
{
    /// <summary>Hats, cameras and people in one blast: three of each.</summary>
    private const int Three = 3;

    /// <summary>The fewest shots a mission without a miss may be fired with.</summary>
    public const int FewestShots = 10;

    /// <summary>The furthest off a shot may be heard, in metres, and still count as a silenced one.</summary>
    public const float QuietMetres = 12f;

    private void WatchAnyMission()
    {
        WatchShooting();
        WatchHelicopters();

        On(SimEventKind.AlarmStopped, _ =>
        {
            // It also stops by itself, when it has rung long enough.
            if (Happened(SimEventKind.ButtonPressed) || _sim.Devices.Mode == ScreenMode.Terminal)
            {
                Award("any.alarm");
            }
        });

        On(SimEventKind.FormChanged, e =>
        {
            if (e.Detail >= 0 && e.Detail < _sim.Weapons.Slots.Count && _sim.Weapons.Slots[e.Detail].Definition is { Kind: WeaponKind.Gun } gun && gun.Id.EndsWith("_s", StringComparison.Ordinal))
            {
                Award("any.silencer");
            }
        });

        AtTheEnd("any.fast", () => _sim.Level.Def.Mission!.TargetSeconds is > 0f and float target && _sim.Mission.Stats.Seconds < target / 2f);

        Dictionary<int, int> byGrenade = [];
        OnDown((figure, harm) =>
        {
            if (IsGuard(figure) && harm.BlownUpBy(Arsenal.Grenade.Id))
            {
                byGrenade[harm.Blast] = byGrenade.GetValueOrDefault(harm.Blast) + 1;
                if (byGrenade[harm.Blast] >= Three)
                {
                    Award("any.grenade");
                }
            }
        });

        On(SimEventKind.FigureDown, e =>
        {
            if (_sim.Level.Def.Figures[e.Subject].Role == FigureRole.Hostage && _sim.Figures.DownBy(e.Subject).ByPlayer && !IsAlive(e.Subject))
            {
                Award("any.hostage");
            }
        });

        On(SimEventKind.ItemPickedUp, e =>
        {
            if (e.Detail == (int)ItemKind.Code)
            {
                Award("any.code");
            }
        });

        On(SimEventKind.SafeNumberSet, e =>
        {
            if (_sim.Level.Def.Devices[e.Subject].Combination is { Length: > 0 } numbers && e.Detail == numbers.Length)
            {
                Award("any.dial");
            }
        });

        On(SimEventKind.PlayerDied, _ =>
        {
            if (DiedOf(DeathCauses.Fall))
            {
                Award("any.fall");
            }
        });
    }

    private void WatchShooting()
    {
        int hats = 0, cameras = 0, misses = 0, aimed = 0, shots = 0;
        bool loud = false;
        On(SimEventKind.ShotFired, e =>
        {
            PlayerShot shot = _sim.LastShot;
            shots++;
            loud |= e.Amount > QuietMetres;
            hats = shot.TookHat ? hats + 1 : 0;
            if (hats >= Three)
            {
                Award("any.hats");
            }

            if (shot.Weapon != Arsenal.Launcher.Id)
            {
                aimed++;
                misses += shot.Struck || StruckSomethingUseful() ? 0 : 1;
            }
        });

        On(SimEventKind.DeviceBroken, e =>
        {
            if (KindOf(e.Subject) == DeviceKind.Camera && Happened(SimEventKind.ShotFired) && ++cameras >= Three)
            {
                Award("any.cameras");
            }
        });

        On(SimEventKind.GunDropped, e =>
        {
            if (IsUp(e.Subject) && Happened(SimEventKind.ShotFired))
            {
                Award("any.fingers");
            }
        });

        AtTheEnd("any.accuracy", () => aimed >= FewestShots && misses == 0);
        AtTheEnd("any.quiet", () => shots > 0 && !loud);
    }

    /// <summary>A shot that found nobody was still no miss if it broke something worth breaking.</summary>
    private bool StruckSomethingUseful() =>
        Happened(SimEventKind.LampBroken) || Happened(SimEventKind.DeviceBroken) || Happened(SimEventKind.SpotlightBroken) || Happened(SimEventKind.AlarmButtonHit)
        || Happened(SimEventKind.AlarmButtonBroken) || Happened(SimEventKind.Explosion) || Happened(SimEventKind.GlassBroken) || Happened(SimEventKind.DroneGunBroken);

    private void WatchHelicopters() => On(SimEventKind.Helicopter, e =>
    {
        switch (_sim.EndOfHelicopter(e.Subject))
        {
            case HelicopterEnd.Pilot:
                Award("any.pilot");
                break;
            case HelicopterEnd.Tanks or HelicopterEnd.TanksByCrimson:
                Award("any.tanks");
                break;
        }
    });
}
