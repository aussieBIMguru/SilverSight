using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Achievements;

// Act One's, in the order of its missions. Every number is a first guess until played, but for those Gavin gave.
public sealed partial class AchievementWatch
{
    /// <summary>An awkward length of time to sit beside somebody, or to sit on a beach, in seconds.</summary>
    public const float AwkwardSeconds = 60f;

    /// <summary>HOT START: how many guards, and in how many seconds from the start of the mission.</summary>
    public const int HotStartGuards = 4;

    /// <inheritdoc cref="HotStartGuards"/>
    public const float HotStartSeconds = 8f;

    /// <summary>Where SHIPYARD's first gate is, along the quay, and the health the captain's run may not go under.</summary>
    private const float FirstGateX = 90f, HalfHealth = 50f;

    /// <summary>What has to be left on COUNTDOWN's clock, in seconds, and how many shots the booth's glass is owed.</summary>
    private const float TimeToSpare = 120f;

    private const int ShotsAtTheGlass = 30, CharterAllies = 3;

    private bool WatchActOne(string level)
    {
        switch (level)
        {
            case Barracks.Bay:
                WatchBarracks();
                break;
            case Train.Bay:
                WatchTrain();
                break;
            case Vienna.Bay:
                WatchVienna();
                break;
            case Safehouse.Bay:
                WatchSafehouse();
                break;
            case Embassy.Bay:
                WatchEmbassy();
                break;
            case Archive.Bay:
                WatchArchive();
                break;
            case Shipyard.Bay:
                WatchShipyard();
                break;
            case Jungle.Bay:
                WatchJungle();
                break;
            case Prison.Bay:
                WatchPrison();
                break;
            case Workshop.Bay:
                WatchWorkshop();
                break;
            case Summit.Bay:
                WatchSummit();
                break;
            case Tower.Bay:
                WatchTower();
                break;
            case Freighter.Bay:
                WatchFreighter();
                break;
            case Caves.Bay:
                WatchCaves();
                break;
            case Lair.Bay:
                WatchLair();
                break;
            case Levels.Countdown.Bay or Levels.Countdown.ElleryBay or Levels.Countdown.CorvaneBay or Levels.Countdown.BothBay:
                WatchCountdown();
                break;
            case "platform":
                WatchPlatform();
                break;
            default:
                return false;
        }

        return true;
    }

    private void WatchBarracks()
    {
        int safe = Device("hq.safe"), uniform = Item("barracks.uniform"), commandant = Figure("commandant");
        bool opened = false;
        On(SimEventKind.ItemPickedUp, e =>
        {
            if (e.Subject == uniform && opened)
            {
                Award("barracks.tourist");
            }
        });
        Each(_ => opened |= IsOpen(safe));
        AtTheEnd("barracks.silent", () => !_sim.Mission.Stats.Seen && _sim.Mission.Stats.NoKills);
        On(SimEventKind.FigureKnockedOut, e =>
        {
            if (e.Subject == commandant && _sim.Figures.DownBy(commandant).ByPlayer && _wasAsleep[_sim.Guards.GuardOf(commandant)])
            {
                Award("barracks.bed");
            }
        });
    }

    private void WatchTrain()
    {
        AtTheEnd("train.pot", () => !_sim.KettleUsed);
        When("train.commute", () => _sim.PlayerSeated && _sim.Guards.Disguised);
        On(SimEventKind.PlayerHurt, _ =>
        {
            if (_sim.LastHurtBy == DeathCauses.Gantry)
            {
                Award("train.goose");
            }
        });
    }

    private void WatchVienna()
    {
        int contact = Figure(Vienna.Contact), agent = Figure(Vienna.Agent), pew = Seat(Vienna.WordSeat);
        int[] roofs = Rooms([.. Vienna.Roofs]);
        OnDown((figure, harm) =>
        {
            if (figure == contact && harm.ByPlayer && !_sim.AmbushFired)
            {
                Award("vienna.corners");
            }
        });
        Lasting("vienna.father", AwkwardSeconds, () => pew >= 0 && _sim.SeatedAt == pew && IsUp(agent));
        When("vienna.roofs", () => In(roofs));
    }

    private void WatchSafehouse()
    {
        bool charged = false;
        HashSet<int> blasts = [];
        int[] tenants = [.. Enumerable.Range(0, _sim.Level.Def.Figures.Count).Where(f => _sim.Level.Def.Figures[f].Role == FigureRole.Civilian)];
        On(SimEventKind.GadgetPlanted, e => charged |= e.Detail == (int)ItemKind.Charge);
        AtTheEnd("safehouse.bro", () => !charged && _sim.Devices.BarsDropped == 0);
        OnDown((figure, harm) =>
        {
            if (IsGuard(figure) && harm.BlownUpBy(Harm.Charge) && blasts.Add(harm.Blast) && blasts.Count >= 3)
            {
                Award("safehouse.delivery");
            }
        });

        int burn = Objective("burn");
        On(SimEventKind.FigureKnockedOut, _ =>
        {
            if (burn >= 0 && !IsDone("burn") && AllDown(tenants) && tenants.All(IsAlive))
            {
                Award("safehouse.dead");
            }
        });
    }

    private void WatchEmbassy()
    {
        int[] terrace = Rooms("terrace", "terrace.west");
        Taking("embassy.pistol", Embassy.Pistol);
        Taking("embassy.waiter", Embassy.Jacket);
        When("embassy.vine", () => _sim.Player.OnLadder && In(terrace));
    }

    private void WatchArchive()
    {
        HashSet<int> blinded = [];
        bool cut = false;
        On(SimEventKind.CameraJammed, e =>
        {
            if (_sim.BlinkerTick == _sim.Tick && blinded.Add(e.Subject) && blinded.Count >= Three)
            {
                Award("archive.blinkers");
            }
        });
        On(SimEventKind.DeviceUsed, e => cut |= KindOf(e.Subject) == DeviceKind.BreakerBox);
        On(SimEventKind.DeviceBroken, e => cut |= KindOf(e.Subject) == DeviceKind.BreakerBox);
        AtTheEnd("archive.power", () => !cut);
        On(SimEventKind.FigureKnockedOut, e =>
        {
            int guard = _sim.Guards.GuardOf(e.Subject);
            if (guard >= 0 && guard == _sim.LuredGuard && _wasMinded[guard] is GuardMind.Curious or GuardMind.Investigate && _sim.Figures.DownBy(e.Subject).ByPlayer)
            {
                Award("archive.cheep");
            }
        });
    }

    private void WatchShipyard()
    {
        int[] snipers = Figures(Shipyard.Snipers), spotters = Figures(Shipyard.Spotters);
        int dark = 0;
        bool through = false;
        OnDown((figure, harm) =>
        {
            if (Array.IndexOf(snipers, figure) >= 0 && harm.ByPlayer && !harm.With.StartsWith(Arsenal.Longacre.Id, StringComparison.Ordinal))
            {
                Award("shipyard.scoped");
            }
        });
        Taking("shipyard.thunder", Shipyard.Silencer);
        On(SimEventKind.SpotlightBroken, _ => dark++);
        Each(_ =>
        {
            through |= _sim.Player.Position.X >= FirstGateX;
            if (!through && AllDown(snipers) && (dark >= Shipyard.Spotlights.Count || AllDown(spotters)))
            {
                Award("shipyard.sniping");
            }
        });
    }

    private void WatchJungle()
    {
        int charge = Device(Jungle.GateCharge);
        bool other = false, planted = false;
        On(SimEventKind.ShotFired, _ => other |= _sim.LastShot.Weapon is not ("halden" or "halden_s" or "wren9" or "wren9_s"));
        On(SimEventKind.Thrown, _ => other = true);
        OnDown((_, harm) => other |= harm.ByBlade);
        On(SimEventKind.GadgetPlanted, e => planted |= e.Subject == charge);
        OnDone("gate", () =>
        {
            if (!other)
            {
                Award("jungle.pistols");
            }

            if (!planted)
            {
                Award("jungle.charges");
            }
        });
        On(SimEventKind.FinaleBegan, _ =>
        {
            if (_sim.AlliesStanding >= CharterAllies)
            {
                Award("jungle.dream");
            }
        });
    }

    private void WatchPrison()
    {
        int down = 0, stabbed = 0;
        bool armed = false, told = false;
        OnDown((figure, harm) =>
        {
            armed |= harm.ByBlade;
            if (IsGuard(figure) && ++down <= 2 && harm.ByBlade && ++stabbed == 2)
            {
                Award("prison.stabby");
            }
        });
        On(SimEventKind.ShotFired, _ => armed = true);
        On(SimEventKind.Thrown, _ => armed = true);
        OnDone("gear", () =>
        {
            if (!armed)
            {
                Award("prison.slap");
            }
        });
        Each(_ =>
        {
            // He says his piece, and hands over what he has, to whoever comes near enough: the second of the level's handings over.
            bool now = _sim.HandedOver(1);
            if (now && !told && _sim.Devices.Card >= CardLevel.Red)
            {
                Award("prison.wait");
            }

            told = now;
        });
    }

    private void WatchWorkshop() => On(SimEventKind.TrapSprung, e =>
    {
        switch (_sim.Level.Def.Traps[e.Subject].Id)
        {
            case "trap.nightingale":
                Award("workshop.gale");
                break;
            case "trap.knocker":
                Award("workshop.knock");
                break;
            case "trap.hook":
                Award("workshop.bonk");
                break;
        }
    });

    private void WatchSummit()
    {
        int[] marksmen = Figures(Summit.Marksmen);
        int rifle = Item(Summit.RifleDrop), ellery = Figure(Summit.Ellery);
        On(SimEventKind.ItemPickedUp, e =>
        {
            if (e.Subject == rifle && !marksmen.Any(IsDown))
            {
                Award("summit.intended");
            }
        });
        AtTheEnd("summit.merciful", () => IsAlive(ellery));
        On(SimEventKind.FigureDown, e =>
        {
            if (e.Subject == ellery && !IsAlive(ellery) && _sim.Figures.DownBy(ellery).ByPlayer)
            {
                Award("summit.merciless");
            }
        });
    }

    private void WatchTower()
    {
        int safe = Device(Tower.Safe);
        int beams = _sim.Level.Def.Lasers.Count;
        bool opened = false, touched = false;
        On(SimEventKind.LaserTripped, _ => touched = true);
        Each(_ =>
        {
            int off = 0;
            for (int i = 0; i < beams; i++)
            {
                off += _sim.Devices.LaserIsOff(i) ? 1 : 0;
            }

            if (beams > 0 && off == beams)
            {
                Award("tower.switch");
            }

            if (opened || !IsOpen(safe))
            {
                return;
            }

            opened = true;
            if (off == 0 && !touched)
            {
                Award("tower.stepper");
            }

            // As it was before the door swung: what is in it rings the alarm by itself.
            if (!_wasSeen && !_wasRung)
            {
                Award("tower.panda");
            }
        });
    }

    private void WatchFreighter()
    {
        int early = 0;
        bool low = false;
        On(SimEventKind.FigureDown, e =>
        {
            if (!IsGuard(e.Subject) || IsAlive(e.Subject) || !_sim.Figures.DownBy(e.Subject).ByPlayer)
            {
                return;
            }

            if (_sim.Mission.Stats.Seconds <= HotStartSeconds && ++early >= HotStartGuards)
            {
                Award("freighter.hot");
            }

            int room = _sim.Figures.States[e.Subject].Room;
            if (_sim.Thunder && room >= 0 && _sim.Level.Rooms[room].Def.OpenSky)
            {
                Award("freighter.thunder");
            }
        });
        Each(_ => low |= _sim.Vitals.Health < HalfHealth);
        OnDone("bridge", () =>
        {
            if (!low && _sim.Vitals.Health >= HalfHealth)
            {
                Award("freighter.captain");
            }
        });
    }

    private void WatchCaves()
    {
        bool crouched = false;
        Each(_ => crouched |= _sim.Player.Crouched);
        AtTheEnd("caves.dark", () => !crouched);
        On(SimEventKind.PlayerDied, _ =>
        {
            if (DiedOf(DeathCauses.Fall) && _sim.Player.Room >= 0 && _sim.Level.Rooms[_sim.Player.Room].Def.Id.StartsWith("chasm", StringComparison.Ordinal))
            {
                Award("caves.diving");
            }
        });
        Taking("caves.shotgun", Caves.StoreGun);
    }

    private void WatchLair()
    {
        int corvane = Figure(Lair.Corvane);
        When("lair.business", () => _sim.RideShotFired);
        On(SimEventKind.HatShotOff, e =>
        {
            if (e.Subject == corvane)
            {
                Award("lair.bald");
            }
        });
        AtTheEnd("lair.live", () => _sim.DuelSpared);
    }

    private void WatchCountdown()
    {
        int front = Prop("booth.glass"), end = Prop("booth.glass.e"), shots = 0;
        On(SimEventKind.ClockStopped, e =>
        {
            if (_sim.Level.Def.Mission!.Clocks[e.Subject].Id == Levels.Countdown.LaunchClock && e.Amount >= TimeToSpare)
            {
                Award("countdown.time");
            }
        });
        On(SimEventKind.PlayerDied, _ =>
        {
            if (DiedOf(DeathCauses.FuelExplosion))
            {
                Award("countdown.warned");
            }
        });
        On(SimEventKind.ShotFired, _ =>
        {
            bool struck = false;
            foreach (int prop in _sim.ShotProps)
            {
                struck |= prop == front || prop == end;
            }

            if (struck && ++shots >= ShotsAtTheGlass)
            {
                Award("countdown.shot");
            }
        });
    }

    private void WatchPlatform()
    {
        int generator = Device("under.generator"), safe = Device("vault.safe");
        int[] upstairs = Rooms("stair.top", "hub"), beams = [Laser("vault.laser.1"), Laser("vault.laser.2"), Laser("vault.laser.3"), Laser("vault.laser.4")];
        bool beenUp = false, touched = false;
        On(SimEventKind.DeviceBroken, e =>
        {
            if (e.Subject == generator && !beenUp)
            {
                Award("platform.computerless");
            }
        });
        Each(_ => beenUp |= In(upstairs));
        On(SimEventKind.LaserTripped, _ => touched = true);
        On(SimEventKind.SafeNumberSet, e =>
        {
            if (e.Subject == safe && e.Detail == _sim.Level.Def.Devices[safe].Combination.Length && !touched && !beams.Any(_sim.Devices.LaserIsOff))
            {
                Award("platform.showoff");
            }
        });
        On(SimEventKind.DeviceUsed, e =>
        {
            // Without the card for it, only the decoder opens one.
            if (KindOf(e.Subject) == DeviceKind.CardReader && _sim.Devices.Card < _sim.Level.Def.Devices[e.Subject].Card)
            {
                Award("platform.declined");
            }
        });
    }
}
