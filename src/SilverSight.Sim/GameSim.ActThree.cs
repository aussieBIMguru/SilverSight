using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Player;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// What Act Three's guns do that no other gun does (R62): a dart that puts somebody to sleep a moment after it
// strikes, and a harpoon that stays where it stopped until it is picked up.
public sealed partial class GameSim
{
    /// <summary>How far off a surface a spent round lies, in metres, so that it can be seen and is in the room.</summary>
    private const float SpentRoundLift = 0.04f;

    /// <summary>How far a pulse disc reaches, in metres, through walls and all; and how long what it reaches stays stopped, in seconds.</summary>
    public const float PulseMetres = 8f;

    /// <inheritdoc cref="PulseMetres"/>
    public const float PulseSeconds = 10f;

    /// <summary>How far guards hear a pulse disc go off, in metres.</summary>
    public const float PulseNoiseMetres = 10f;

    private readonly List<(int Figure, double At)> _drowsy = new(8);

    /// <summary>A pulse: cameras, microphones and drone guns near it stop, whichever side they are on.</summary>
    private void Pulse(Vector3 at, int room)
    {
        Devices.PulseNear(at, PulseMetres, PulseSeconds, Events);
        for (int i = 0; i < DroneGuns.Count; i++)
        {
            DroneGunState gun = DroneGuns[i];
            if (gun.Stage is not (DroneGunStage.Hidden or DroneGunStage.Broken) && Vector3.Distance(DroneGunAt(i), at) <= PulseMetres)
            {
                gun.PulsedLeft = PulseSeconds;
            }
        }

        Guards.OnNoise(at, room, PulseNoiseMetres, gunshot: false, LandNoiseSeconds);
    }

    /// <summary>Whether somebody has a dart in them and is not asleep yet.</summary>
    public bool IsDrowsy(int figure)
    {
        for (int i = 0; i < _drowsy.Count; i++)
        {
            if (_drowsy[i].Figure == figure)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// A dart strikes somebody. It hurts nobody. One in a hat or a helmet is wasted, and a second does not
    /// bring sleep any sooner.
    /// </summary>
    private void DartStrikes(int figure, in BodyHit hit, WeaponDefinition gun)
    {
        if (HitZones.ZoneOf(hit.Part) != HitZone.Hat && !Figures.HelmetCovers(figure, hit) && !Figures.States[figure].IsDown && !IsDrowsy(figure))
        {
            _drowsy.Add((figure, Seconds + gun.SleepSeconds));
            Guards.OnDarted(figure, Events);
        }
    }

    /// <summary>Whoever's dart has had its time goes down asleep, whether or not they ever knew who was there.</summary>
    private void StepDarts()
    {
        for (int i = _drowsy.Count - 1; i >= 0; i--)
        {
            (int figure, double at) = _drowsy[i];
            if (Seconds < at)
            {
                continue;
            }

            _drowsy.RemoveAt(i);
            if (Figures.States[figure].IsDown)
            {
                continue;
            }

            // Sleep is no harm to somebody who was only doing their job (ACT3 §2).
            Mission.NoteStunned(figure, Tick);
            Strike(figure, certain: true);
        }
    }

    /// <summary>How far off the player's view a sword may come from and still be blocked, as a cosine (about 60°).</summary>
    public const float BlockArcCosine = 0.5f;

    /// <summary>
    /// Settles every sword that came down this step: on the player's own blade if it was up and facing him, on
    /// the player if they were still there, and otherwise on nothing.
    /// </summary>
    private void ResolveGuardSwings()
    {
        for (int i = 0; i < Guards.Swings.Count; i++)
        {
            GuardSwing swing = Guards.Swings[i];
            FigureState body = Guards.BodyOf(swing.Guard);
            if (PlayerDead || body.IsDown || !Guards.SwingMeets(swing.Guard, Player.Position))
            {
                continue;
            }

            Vector3 from = new(body.Position.X - Player.Position.X, 0f, body.Position.Z - Player.Position.Z);
            Vector3 towards = from.LengthSquared() > 1e-6f ? Vector3.Normalize(from) : Spectator.Forward(Player.Yaw, 0f);
            Vector3 between = Player.Eye + towards * 0.5f;
            if (Weapons.Blocking && Vector3.Dot(towards, Spectator.Forward(Player.Yaw, 0f)) >= BlockArcCosine)
            {
                Guards.OnSwordBlocked(swing.Guard, Player.Position, Events);
                Events.Add(new SimEvent(SimEventKind.SwordsClashed, Guards.All[swing.Guard].Figure, between));
                continue;
            }

            HurtPlayer(swing.Damage, towards, between, cause: DeathCauses.Sword);
        }

        Guards.Swings.Clear();
    }

    /// <summary>Leaves a round that can be used again where it stopped.</summary>
    private void LeaveRound(WeaponDefinition gun, Vector3 at, int room)
    {
        if (gun.Retrievable && room >= 0)
        {
            _thrown.Add(new ThrownThing(WeaponKind.Knife, at, Vector3.Zero, room, 0f, true, false, 0f, true) { WeaponId = gun.Id });
        }
    }

    /// <summary>Takes back something of the player's that was lying about: a knife or a star to the hand, a harpoon to the store.</summary>
    private void TakeBackThrown(in ThrownThing thing)
    {
        WeaponDefinition weapon = Arsenal.Find(thing.WeaponId) ?? Arsenal.Knife;
        if (weapon.Kind != WeaponKind.Gun)
        {
            TakeWeapon(weapon);
            return;
        }

        Weapons.AddRounds(weapon.Ammo, 1);
        Events.Add(new SimEvent(SimEventKind.GunPickedUp, -1, Player.Position, 1f, Detail: Weapons.SlotOf(weapon.Id)));
        Messages.Add("HARPOON PICKED UP");
    }
}
