using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Achievements;

// Act Two's, in the order of its missions. Every number is a first guess until played, but for those Gavin gave.
public sealed partial class AchievementWatch
{
    /// <summary>In seconds: between the first man down and the last (SIEGE), from the roof to over its edge (RAID), and on the air before he is shot (CHAMBERS).</summary>
    private const float WipedOutIn = 5f, OffTheRoofIn = 10f, FameSeconds = 15f;

    private const int AllTheMarks = 7, GunsOwnKills = 4;

    private const string TheGrenade = "grenade";

    private bool WatchActTwo(string level)
    {
        switch (level)
        {
            case Siege.Bay:
                WatchSiege();
                break;
            case Streets.Bay:
                WatchStreets();
                break;
            case Raid.Bay:
                WatchRaid();
                break;
            case Chambers.Bay:
                WatchChambers();
                break;
            case Subway.Bay:
                WatchSubway();
                break;
            case Trial.Bay:
                WatchTrial();
                break;
            case Quarry.Bay:
                WatchQuarry();
                break;
            case Mansion.Bay:
                WatchMansion();
                break;
            case Underworks.Bay:
                WatchUnderworks();
                break;
            case Airport.Bay:
                WatchAirport();
                break;
            case Plane.Bay or Plane.GrenadeBay:
                WatchPlane();
                break;
            case Retreat.Bay:
                WatchRetreat();
                break;
            case Escape.Bay:
                WatchEscape();
                break;
            case Fortress.Bay:
                WatchFortress();
                break;
            case Surface.Bay:
                WatchSurface();
                break;
            case Haven.Bay:
                WatchHaven();
                break;
            default:
                return false;
        }

        return true;
    }

    private static bool IsCrimson(string weapon) => weapon is "crimson8" or "crimson8_s";

    private void WatchSiege()
    {
        // Two lots of men could be waiting on the ground floor: which one is there depends on whether they were warned.
        int[] unwarned = Ground("ground.a."), ready = Ground("ground.b.");
        bool fired = false;
        OnDown((figure, harm) =>
        {
            if (IsGuard(figure) && harm.BlownUpBy(Arsenal.TripBomb.Id))
            {
                Award("siege.ankle");
            }

            if (DownTogether(unwarned) || DownTogether(ready))
            {
                Award("siege.wipe");
            }
        });
        On(SimEventKind.ShotFired, _ => fired |= IsCrimson(_sim.LastShot.Weapon));
        AtTheEnd("siege.wren", () => !fired);

        int[] Ground(string prefix) =>
            [.. Enumerable.Range(0, _sim.Level.Def.Figures.Count).Where(f => _sim.Level.Def.Figures[f].Id.StartsWith(prefix, StringComparison.Ordinal) && Serves(f))];

        bool DownTogether(int[] men)
        {
            if (!AllDown(men))
            {
                return false;
            }

            double first = men.Min(f => _sim.Figures.States[f].DownAtSeconds), last = men.Max(f => _sim.Figures.States[f].DownAtSeconds);
            return last - first <= WipedOutIn;
        }
    }

    private void WatchStreets()
    {
        int[] tails = Figures(Streets.Tails);
        int arcade = Room(Streets.Arcade), last = -1, together = 0;
        bool been = false;
        Each(_ => been |= In(arcade));
        OnDown((figure, harm) =>
        {
            if (!been && AllDown(tails) && tails.All(f => _sim.Figures.DownBy(f) is { Kind: HarmKind.Stun }))
            {
                Award("streets.trust");
            }

            if (IsGuard(figure) && harm.BlownUpBy(Harm.Charge))
            {
                together = harm.Blast == last ? together + 1 : 1;
                last = harm.Blast;
                if (together >= 2)
                {
                    Award("streets.trucker");
                }
            }
        });
        Taking("streets.aid", "streets.vest");
    }

    private void WatchRaid()
    {
        const int liftStops = 2;
        int lobby = Room(Raid.VaultLobby), roof = Room(Raid.RoofMain);
        int stopsDone = 0;
        bool hurt = false, stopped = false, carrying = false, touched = false;
        double onTheRoof = -1.0;
        On(SimEventKind.PlayerHurt, _ => hurt |= stopped || _sim.Lift == LiftStage.Stopped);
        On(SimEventKind.LaserTripped, _ => touched |= carrying);
        On(SimEventKind.JumpBegan, _ =>
        {
            if (onTheRoof >= 0.0 && _sim.Seconds - onTheRoof <= OffTheRoofIn)
            {
                Award("raid.lava");
            }
        });
        Each(_ =>
        {
            bool now = _sim.Lift == LiftStage.Stopped;
            stopsDone += stopped && !now ? 1 : 0;
            stopped = now;
            if (stopsDone >= liftStops && !hurt && !_sim.PlayerDead)
            {
                Award("raid.lift");
            }

            // They come out of the safe, and are never a thing lying about.
            carrying = _sim.Devices.Quest.Contains(Raid.Plans);
            if (carrying && !touched && In(lobby))
            {
                Award("raid.smooth");
            }

            onTheRoof = onTheRoof < 0.0 && In(roof) ? _sim.Seconds : onTheRoof;
        });
    }

    private void WatchChambers()
    {
        int lucan = Figure(Chambers.Leader);
        int[] rows = [.. Figures(Chambers.RowMen).Where(Serves)], snipers = Figures(Chambers.Snipers);
        bool goggles = false;
        double named = double.MaxValue;
        Each(_ => named = _sim.TannoyLines > 0 ? Math.Min(named, _sim.Seconds) : named);
        Objective("shot");
        On(SimEventKind.FigureDown, e =>
        {
            // Still on the air: once the screens are out he is only a man in the dark. It loses the mission, and counts all the same.
            if (e.Subject == lucan && !IsAlive(lucan) && _sim.Figures.DownBy(lucan).ByPlayer && !IsDone("shot") && _sim.Seconds - named >= FameSeconds)
            {
                Award("chambers.fame");
            }
        });
        On(SimEventKind.GogglesSwitched, e => goggles |= e.Amount > 0f);
        AtTheEnd("chambers.dark", () => !goggles);
        OnDown((_, _) =>
        {
            if (AllDown(rows) && snipers.Any(IsUp))
            {
                Award("chambers.prepared");
            }
        });
    }

    private void WatchSubway()
    {
        int[] pair = Figures(["hall.1", "hall.2"]);
        OnDown((_, _) =>
        {
            if (!_wasSeen && !_sim.Mission.Stats.Seen && AllDown(pair))
            {
                Award("subway.see");
            }
        });
        On(SimEventKind.PlayerDied, _ =>
        {
            if (DiedOf(DeathCauses.Train))
            {
                Award("subway.trains");
            }
        });
        On(SimEventKind.LiveRailShock, _ => Award("subway.crispy"));
    }

    private void WatchTrial()
    {
        int pemberton = Figure(Trial.Pemberton), up = 0, down = 0;
        bool failed = false;
        int range = -1;
        StationDef[] stations = _sim.Level.Def.Mission?.Course?.Stations ?? [];
        for (int i = 0; i < stations.Length; i++)
        {
            range = stations[i] is RangeDef ? i : range;
        }

        On(SimEventKind.BoardUp, _ => up++);
        On(SimEventKind.BoardDown, _ => down++);
        On(SimEventKind.StationFailed, e =>
        {
            failed |= e.Subject == range;
            Award("trial.sparrow");
        });
        On(SimEventKind.StationPassed, e =>
        {
            if (e.Subject == range && !failed && up > 0 && up == down)
            {
                Award("trial.sharp");
            }
        });
        On(SimEventKind.BulletHit, e =>
        {
            if (e.Subject == pemberton && Happened(SimEventKind.ShotFired))
            {
                Award("trial.job");
            }
        });
        On(SimEventKind.MeleeHit, e =>
        {
            if (e.Subject == pemberton)
            {
                Award("trial.job");
            }
        });
    }

    private void WatchQuarry()
    {
        When("quarry.tapped", () => _sim.HackMistakes > 0);
        Taking("quarry.anvil", "store.anvil");
        On(SimEventKind.Helicopter, _ =>
        {
            int rockets = 0;
            for (int i = 0; i < _sim.Level.Def.Helicopters.Count; i++)
            {
                rockets += _sim.EndOfHelicopter(i) == HelicopterEnd.Rocket ? 1 : 0;
            }

            if (rockets >= Three)
            {
                Award("quarry.landings");
            }
        });
    }

    private void WatchMansion()
    {
        int garden = Room(Mansion.GardenNorthWest);
        bool tracked = false, spotted = false;
        Objective("in");
        On(SimEventKind.DogFed, _ => Award("mansion.doggy"));
        Each(_ =>
        {
            foreach (DogState dog in _sim.Dogs)
            {
                tracked |= dog.Mood == DogMood.Tracking;
            }

            if (!tracked && _sim.Player.OnLadder && In(garden))
            {
                Award("mansion.boys");
            }

            // Somebody who was on to them in the garden is not somebody who saw them upstairs.
            bool inside = IsDone("in");
            for (int g = 0; inside && g < _sim.Guards.All.Count; g++)
            {
                spotted |= _sim.Guards.All[g].HasSpotted && !_wasOnToThem[g];
            }
        });
        bool unseen = false;
        OnDone("alarms", () => unseen = true);
        Each(_ =>
        {
            if (unseen && !spotted && IsDone("in"))
            {
                Award("mansion.sneaky");
            }

            unseen = false;
        });
    }

    private void WatchUnderworks()
    {
        int sparrow = Figure(Underworks.Sparrow);
        bool begun = false, hurt = false;
        On(SimEventKind.FallScream, e =>
        {
            if (_sim.Figures.DownBy(e.Subject).ByBlade)
            {
                Award("underworks.catch");
            }
        });
        On(SimEventKind.PlayerHurt, _ => hurt |= begun);
        Each(_ =>
        {
            begun |= _sim.DuelBegun;
            if (begun && !hurt && _sim.DuelBeaten && !_sim.PlayerDead)
            {
                Award("underworks.aim");
            }
        });
        On(SimEventKind.ShotFired, _ =>
        {
            if (_sim.LastShot.Head == sparrow)
            {
                Award("underworks.plot");
            }
        });
    }

    private void WatchAirport()
    {
        int[] before = Rooms(Airport.Forecourt, Airport.CheckIn, Airport.CustomsNear);
        bool broken = false;
        Each(_ =>
        {
            if (_sim.PublicBroken && !broken && In(before))
            {
                Award("airport.declare");
            }

            broken = _sim.PublicBroken;
        });
        When("airport.impatient", () => _sim.TraysStopped > 0);
        AtTheEnd("airport.packing", () => _sim.Weapons.SlotOf(TheGrenade) is >= 0 and int slot && _sim.Weapons.Slots[slot].Magazine > 0);
    }

    private void WatchPlane()
    {
        On(SimEventKind.PlayerDied, _ =>
        {
            if (DiedOf(DeathCauses.PlaneExplosion))
            {
                Award("plane.spark");
            }
            else if (DiedOf(DeathCauses.Fall))
            {
                Award("plane.depress");
            }
        });
        OnDone("up", () =>
        {
            if (!_sim.Mission.Stats.Seen)
            {
                Award("plane.stowaway");
            }
        });
    }

    private void WatchRetreat()
    {
        int[] first = Figures([Retreat.OverBeach + ".man.1", Retreat.OverBeach + ".man.2"]);
        Objective("wireless");
        Lasting("retreat.vacation", AwkwardSeconds, () => _sim.PlayerSeated && !IsDone("wireless"));
        On(SimEventKind.FigureKnockedOut, _ =>
        {
            if (AllDown(first) && first.All(f => _sim.Figures.DownBy(f).With == Arsenal.Coconut.Id))
            {
                Award("retreat.coconuts");
            }
        });
        On(SimEventKind.HandShaken, _ => Award("retreat.side"));
    }

    private void WatchEscape()
    {
        int[] sleds = [.. Escape.OtherSleds.Select(Prop)];
        On(SimEventKind.GunPickedUp, _ => Award("escape.yoink"));
        On(SimEventKind.MarkShot, _ =>
        {
            if (_sim.MarksShot >= AllTheMarks)
            {
                Award("escape.wait");
            }
        });
        Each(_ =>
        {
            foreach (int sled in sleds)
            {
                if (sled >= 0 && _sim.State.PropGone[sled])
                {
                    Award("escape.mobile");
                }
            }
        });
    }

    private void WatchFortress()
    {
        int[] house = Rooms(
            Fortress.Hall, Fortress.Gallery, Fortress.Dining, Fortress.Pantry, Fortress.Music, Fortress.Library, Fortress.WinterGarden, Fortress.Study);
        bool inside = false, hit = false;
        int byGuns = 0;
        On(SimEventKind.PlayerHurt, _ => hit |= _sim.LastHurtBy == DeathCauses.DroneGun);
        Each(_ =>
        {
            if (!inside && In(house))
            {
                inside = true;
                if (!hit)
                {
                    Award("fortress.proof");
                }
            }
        });
        When("fortress.choking", () => _sim.TankBroken);
        On(SimEventKind.FigureDown, e =>
        {
            if (IsGuard(e.Subject) && _sim.Figures.DownBy(e.Subject).Kind == HarmKind.DroneGun && ++byGuns >= GunsOwnKills)
            {
                Award("fortress.friendly");
            }
        });
    }

    private void WatchSurface()
    {
        // For each machine: whether it lost its driver with the other man still on it, and whether both had been shot off it before it went up.
        int sleds = _sim.Level.Def.Sleds.Count;
        bool[] noHands = new bool[sleds], bothOff = new bool[sleds];
        On(SimEventKind.Sled, e =>
        {
            (int _, int passenger, bool byPlayer) = _sim.SledCrew(e.Subject);
            switch ((SledStage)e.Detail)
            {
                case SledStage.Riderless:
                    noHands[e.Subject] = IsUp(passenger);
                    break;
                case SledStage.Wrecked:
                    if (noHands[e.Subject] && !byPlayer && !ShotOff(passenger))
                    {
                        Award("surface.hands");
                    }

                    if (bothOff[e.Subject])
                    {
                        Award("surface.missile");
                    }

                    break;
            }
        });
        Each(_ =>
        {
            for (int i = 0; i < sleds; i++)
            {
                (int driver, int passenger, bool _) = _sim.SledCrew(i);
                bothOff[i] |= _sim.SledAt(i).Stage != SledStage.Wrecked && ShotOff(driver) && ShotOff(passenger);
            }
        });
        On(SimEventKind.Helicopter, e =>
        {
            if (_sim.EndOfHelicopter(e.Subject) == HelicopterEnd.TanksByCrimson)
            {
                Award("surface.little");
            }
        });

        bool ShotOff(int figure) => IsDown(figure) && _sim.Figures.DownBy(figure).Kind == HarmKind.Gun;
    }

    private void WatchHaven()
    {
        int stroud = Figure(Haven.Stroud);
        When("haven.sings", () => _sim.PartnerFinished);
        On(SimEventKind.FigureDown, e =>
        {
            if (e.Subject == stroud && !IsAlive(stroud) && _sim.Figures.DownBy(stroud).ByPlayer)
            {
                Award("haven.grammar");
            }
        });
        AtTheEnd("haven.ramp", () => true);
    }
}
