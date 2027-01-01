using System.Collections.Concurrent;
using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Achievements;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using Countdown = SilverSight.Sim.Levels.Countdown;
using Plane = SilverSight.Sim.Levels.Plane;

namespace SilverSight.Tests.Achievements;

/// <summary>
/// What earns an achievement and what doesn't (R68): each rule is shown the things that happen, in the mission it is for, without having
/// to play that far. That those things do happen is proven where each system is.
/// </summary>
public sealed class AchievementRuleTests
{
    private static readonly ConcurrentDictionary<string, Lazy<Level>> Built = new();

    private static readonly Harm Shot = new(HarmKind.Gun, "halden"), Blow = new(HarmKind.Blow), Knife = new(HarmKind.Slash, "knife");

    /// <summary>A mission at its start, and things made to happen in it, each in a step of its own.</summary>
    internal sealed class Play(string bay, string clearance = "agent")
    {
        public GameSim Sim { get; } = Bays.NewSim(Built.GetOrAdd(bay, name => new(() => Bays.BuildRig(name, RigTime.Night, -1, []))).Value, bay, Difficulty.Find(clearance));

        public void In(Action moment)
        {
            Sim.Feats.Begin();
            moment();
            Sim.Feats.Step(1f / 60f);
            Sim.Events.Clear();
        }

        public void Raise(SimEventKind kind, int subject = -1, float amount = 0f, int detail = 0) => Sim.Events.Add(new SimEvent(kind, subject, Sim.Player.Position, amount, Detail: detail));

        public void Happens(SimEventKind kind, int subject = -1, float amount = 0f, int detail = 0) => In(() => Raise(kind, subject, amount, detail));

        public void Kill(Harm by, params int[] figures) => In(() => PutDown(by, asleep: false, figures));

        public void Stun(Harm by, params int[] figures) => In(() => PutDown(by, asleep: true, figures));

        private void PutDown(Harm by, bool asleep, int[] figures)
        {
            Sim.Figures.Doing = by;
            foreach (int figure in figures)
            {
                Assert.True(asleep ? Sim.Figures.KnockOut(figure, Sim.Seconds, Sim.Events) : Sim.Figures.Hurt(figure, 1000f, Sim.Seconds, Sim.Events) || Sim.Figures.States[figure].IsDown, Sim.Level.Def.Figures[figure].Id);
            }

            Sim.Figures.Doing = default;
        }

        /// <summary>A shot, and what it did.</summary>
        public void Fire(string weapon = "halden", float noise = 40f, bool struck = true, bool hat = false, int head = -1, params SimEventKind[] broke) => In(() =>
        {
            Sim.LastShot = new PlayerShot(weapon, noise, struck, hat, head);
            Raise(SimEventKind.ShotFired, amount: noise);
            foreach (SimEventKind kind in broke)
            {
                Raise(kind);
            }
        });

        public void Die(string cause) => In(() => Sim.KillPlayer("DEAD", Vector3.UnitY, cause));

        public void Finish() => Happens(SimEventKind.MissionComplete);

        public void Do(string objective) => In(() =>
        {
            Assert.True(Sim.Mission.FinishForPicture(objective), objective);
            Raise(SimEventKind.ObjectiveDone, Index(Sim.Level.Def.Mission!.Objectives, one => one.Id == objective));
        });

        public void PickUp(string item, ItemKind kind = ItemKind.Quest) => Happens(SimEventKind.ItemPickedUp, Index(Sim.Level.Def.Items, one => one.Id == item), detail: (int)kind);

        public int Figure(string id) => Index(Sim.Level.Def.Figures, one => one.Id == id);

        public int Device(string id) => Index(Sim.Level.Def.Devices, one => one.Id == id);

        /// <summary>The first few guards.</summary>
        public int[] Guards(int count, int after = 0) => [.. Sim.Guards.All.Where(guard => !guard.Def.Dummy).Skip(after).Take(count).Select(guard => guard.Figure)];

        /// <summary>Stands the player in a room, for as long as it takes to be noticed there.</summary>
        public void Stand(string room) => In(() =>
        {
            RoomDef def = Sim.Level.Def.Rooms.Single(one => one.Id == room);
            Vector2 middle = new(def.Outline.Average(corner => corner.X), def.Outline.Average(corner => corner.Y));
            Sim.Player.Place(Sim.Level, new Vector3(middle.X, def.FloorY, middle.Y), 0f);
            Assert.Equal(Sim.Level.RoomIndex(room), Sim.Player.Room);
        });

        private static int Index<T>(IReadOnlyList<T> things, Func<T, bool> which) => Enumerable.Range(0, things.Count).First(i => which(things[i]));
    }

    private static readonly Dictionary<string, (string Bay, Action<Play> Earns, Action<Play> Doesnt)> Rules = new()
    {
        ["any.hats"] = (Barracks.Bay, p => Times(3, () => p.Fire(hat: true)), p =>
        {
            Times(2, () => p.Fire(hat: true));
            p.Fire();
            Times(2, () => p.Fire(hat: true));
        }),
        ["any.alarm"] = (Barracks.Bay, p => p.In(() => { p.Raise(SimEventKind.ButtonPressed); p.Raise(SimEventKind.AlarmStopped); }), p => p.Happens(SimEventKind.AlarmStopped)),
        ["any.cameras"] = (Archive.Bay, p => Cameras(p, 3, shot: true), p => { Cameras(p, 2, shot: true); Cameras(p, 1, shot: false); }),
        ["any.accuracy"] = (Barracks.Bay, p =>
        {
            Times(9, () => p.Fire());
            p.Fire(struck: false, broke: SimEventKind.LampBroken);
            p.Finish();
        }, p =>
        {
            Times(12, () => p.Fire());
            p.Fire(struck: false);
            p.Finish();
        }),
        ["any.quiet"] = (Barracks.Bay, p => { p.Fire(noise: 6f); p.Finish(); }, p => p.Finish()),
        ["any.fast"] = (Barracks.Bay, p => { p.Sim.Mission.Stats.Seconds = p.Sim.Level.Def.Mission!.TargetSeconds * 0.49f; p.Finish(); }, p => { p.Sim.Mission.Stats.Seconds = p.Sim.Level.Def.Mission!.TargetSeconds * 0.51f; p.Finish(); }),
        ["any.grenade"] = (Barracks.Bay, p => p.Kill(new Harm(HarmKind.Blast, "grenade", 1), p.Guards(3)), p =>
        {
            p.Kill(new Harm(HarmKind.Blast, "grenade", 1), p.Guards(2));
            p.Kill(new Harm(HarmKind.Blast, "grenade", 2), p.Guards(2, 2));
        }),
        ["any.code"] = (Barracks.Bay, p => p.Happens(SimEventKind.ItemPickedUp, 0, detail: (int)ItemKind.Code), p => p.Happens(SimEventKind.ItemPickedUp, 0, detail: (int)ItemKind.Key)),
        ["any.fall"] = (Barracks.Bay, p => p.Die(DeathCauses.Fall), p => p.Die(DeathCauses.Gunfire)),
        ["any.fingers"] = (Barracks.Bay, p => p.In(() => { p.Raise(SimEventKind.ShotFired); p.Raise(SimEventKind.GunDropped, p.Guards(1)[0]); }), p => p.Happens(SimEventKind.GunDropped, p.Guards(1)[0])),

        ["barracks.tourist"] = (Barracks.Bay, p => { p.In(() => p.Sim.Devices.Status[p.Device("hq.safe")].Opened = true); p.PickUp("barracks.uniform"); }, p => p.PickUp("barracks.uniform")),
        ["barracks.silent"] = (Barracks.Bay, p => p.Finish(), p => { p.Sim.Mission.Stats.Seen = true; p.Finish(); }),
        ["train.pot"] = (Train.Bay, p => p.Finish(), _ => { }),
        ["train.goose"] = (Train.Bay, p => p.In(() => { p.Sim.LastHurtBy = DeathCauses.Gantry; p.Raise(SimEventKind.PlayerHurt); }), p => p.In(() => { p.Sim.LastHurtBy = DeathCauses.Gunfire; p.Raise(SimEventKind.PlayerHurt); })),
        ["vienna.corners"] = (Vienna.Bay, p => p.Stun(Blow, p.Figure(Vienna.Contact)), p => p.Kill(default, p.Figure(Vienna.Contact))),
        ["vienna.roofs"] = (Vienna.Bay, p => p.Stand(Vienna.Roofs[0]), _ => { }),
        ["safehouse.delivery"] = (Safehouse.Bay, p => Charges(p, 3), p => Charges(p, 2)),
        ["safehouse.dead"] = (Safehouse.Bay, p => p.Stun(Blow, Tenants(p)), p => { int[] all = Tenants(p); p.Kill(Blow, all[0]); p.Stun(Blow, all[1..]); }),
        ["embassy.pistol"] = (Embassy.Bay, p => p.PickUp(Embassy.Pistol), _ => { }),
        ["embassy.waiter"] = (Embassy.Bay, p => p.PickUp(Embassy.Jacket), _ => { }),
        ["archive.power"] = (Archive.Bay, p => p.Finish(), p => { p.Happens(SimEventKind.DeviceUsed, Enumerable.Range(0, p.Sim.Level.Def.Devices.Count).First(d => p.Sim.Level.Def.Devices[d].Kind == DeviceKind.BreakerBox)); p.Finish(); }),
        ["shipyard.scoped"] = (Shipyard.Bay, p => p.Kill(Shot, p.Figure(Shipyard.Snipers[0])), p => p.Kill(new Harm(HarmKind.Gun, "longacre_s"), p.Figure(Shipyard.Snipers[0]))),
        ["shipyard.thunder"] = (Shipyard.Bay, p => p.PickUp(Shipyard.Silencer), _ => { }),
        ["shipyard.sniping"] = (Shipyard.Bay, p => { SnipersDown(p); Times(Shipyard.Spotlights.Count, () => p.Happens(SimEventKind.SpotlightBroken)); }, p => { SnipersDown(p); p.Happens(SimEventKind.SpotlightBroken); }),
        ["jungle.pistols"] = (Jungle.Bay, p => { p.Fire("wren9"); p.Do("gate"); }, p => { p.Fire("krieg"); p.Do("gate"); }),
        ["jungle.charges"] = (Jungle.Bay, p => p.Do("gate"), p => { p.Happens(SimEventKind.GadgetPlanted, p.Device(Jungle.GateCharge)); p.Do("gate"); }),
        ["prison.stabby"] = (Prison.Bay, p => { p.Kill(Knife, p.Guards(1)); p.Kill(new Harm(HarmKind.ThrownBlade, "knife"), p.Guards(1, 1)); }, p => { p.Stun(Blow, p.Guards(1)); p.Kill(Knife, p.Guards(2, 1)); }),
        ["prison.slap"] = (Prison.Bay, p => { p.Stun(Blow, p.Guards(2)); p.Do("gear"); }, p => { p.Fire(); p.Do("gear"); }),
        ["workshop.gale"] = (Workshop.Bay, p => Trap(p, "trap.nightingale"), p => Trap(p, "trap.hook")),
        ["workshop.knock"] = (Workshop.Bay, p => Trap(p, "trap.knocker"), p => Trap(p, "trap.hook")),
        ["workshop.bonk"] = (Workshop.Bay, p => Trap(p, "trap.hook"), p => Trap(p, "trap.knocker")),
        ["summit.intended"] = (Summit.Bay, p => p.PickUp(Summit.RifleDrop), p => { p.Kill(Shot, p.Figure(Summit.Marksmen[0])); p.PickUp(Summit.RifleDrop); }),
        ["summit.merciful"] = (Summit.Bay, p => p.Finish(), p => { p.Kill(Shot, p.Figure(Summit.Ellery)); p.Finish(); }),
        ["summit.merciless"] = (Summit.Bay, p => p.Kill(Shot, p.Figure(Summit.Ellery)), p => p.Stun(Blow, p.Figure(Summit.Ellery))),
        ["tower.stepper"] = (Tower.Bay, p => p.In(() => p.Sim.Devices.Status[p.Device(Tower.Safe)].Opened = true), p => { p.Happens(SimEventKind.LaserTripped); p.In(() => p.Sim.Devices.Status[p.Device(Tower.Safe)].Opened = true); }),
        ["tower.panda"] = (Tower.Bay, p => p.In(() => p.Sim.Devices.Status[p.Device(Tower.Safe)].Opened = true), p => { p.In(() => p.Sim.Mission.Stats.Seen = true); p.In(() => p.Sim.Devices.Status[p.Device(Tower.Safe)].Opened = true); }),
        ["freighter.captain"] = (Freighter.Bay, p => p.Do("bridge"), p => { p.In(() => p.Sim.Vitals.Hurt(60f, Vector3.UnitX, p.Sim.Player.Position, p.Sim.Events)); p.Do("bridge"); }),
        ["caves.dark"] = (Caves.Bay, p => p.Finish(), _ => { }),
        ["caves.shotgun"] = (Caves.Bay, p => p.PickUp(Caves.StoreGun), _ => { }),
        ["lair.bald"] = (Lair.Bay, p => p.Happens(SimEventKind.HatShotOff, p.Figure(Lair.Corvane)), p => p.Happens(SimEventKind.HatShotOff, p.Guards(1)[0])),
        ["countdown.time"] = (Countdown.Bay, p => Clock(p, 120f), p => Clock(p, 119f)),
        ["countdown.warned"] = (Countdown.BothBay, p => p.Die(DeathCauses.FuelExplosion), p => p.Die(DeathCauses.Gunfire)),
        ["platform.computerless"] = (PlatformRig.Bay, p => p.Happens(SimEventKind.DeviceBroken, p.Device("under.generator")), p => { p.Stand("hub"); p.Happens(SimEventKind.DeviceBroken, p.Device("under.generator")); }),

        ["siege.ankle"] = (Siege.Bay, p => p.Kill(new Harm(HarmKind.Blast, "trip_bomb", 1), p.Guards(1)), p => p.Kill(new Harm(HarmKind.Blast, "grenade", 1), p.Guards(1))),
        ["siege.wren"] = (Siege.Bay, p => { p.Fire("wren9"); p.Finish(); }, p => { p.Fire("crimson8_s"); p.Finish(); }),
        ["streets.trust"] = (Streets.Bay, p => p.Stun(new Harm(HarmKind.Stun, "stun"), [.. Streets.Tails.Select(p.Figure)]), p => p.Stun(Blow, [.. Streets.Tails.Select(p.Figure)])),
        ["streets.trucker"] = (Streets.Bay, p => p.Kill(new Harm(HarmKind.Blast, Harm.Charge, 1), p.Guards(2)), p => { p.Kill(new Harm(HarmKind.Blast, Harm.Charge, 1), p.Guards(1)); p.Kill(new Harm(HarmKind.Blast, Harm.Charge, 2), p.Guards(1, 1)); }),
        ["raid.smooth"] = (Raid.Bay, p => { ThePlans(p); p.Stand(Raid.VaultLobby); }, p => { ThePlans(p); p.Happens(SimEventKind.LaserTripped); p.Stand(Raid.VaultLobby); }),
        ["raid.lava"] = (Raid.Bay, p => { p.Stand(Raid.RoofMain); p.Happens(SimEventKind.JumpBegan); }, p => p.Happens(SimEventKind.JumpBegan)),
        ["chambers.dark"] = (Chambers.Bay, p => p.Finish(), p => { p.Happens(SimEventKind.GogglesSwitched, amount: 1f); p.Finish(); }),
        ["chambers.prepared"] = (Chambers.Bay, p => p.Kill(Shot, Rows(p)), p => { p.Kill(Shot, [.. Chambers.Snipers.Select(p.Figure)]); p.Kill(Shot, Rows(p)); }),
        ["subway.see"] = (Subway.Bay, p => p.Kill(Shot, p.Figure("hall.1"), p.Figure("hall.2")), p => { p.Sim.Mission.Stats.Seen = true; p.Kill(Shot, p.Figure("hall.1"), p.Figure("hall.2")); }),
        ["subway.trains"] = (Subway.Bay, p => p.Die(DeathCauses.Train), p => p.Die(DeathCauses.Gunfire)),
        ["subway.crispy"] = (Subway.Bay, p => p.Happens(SimEventKind.LiveRailShock), _ => { }),
        ["trial.sparrow"] = (Trial.Bay, p => p.Happens(SimEventKind.StationFailed, 0), p => p.Happens(SimEventKind.StationPassed, 0)),
        ["quarry.anvil"] = (Quarry.Bay, p => p.PickUp("store.anvil"), _ => { }),
        ["mansion.doggy"] = (Mansion.Bay, p => p.Happens(SimEventKind.DogFed), _ => { }),
        ["underworks.plot"] = (Underworks.Bay, p => p.Fire(head: p.Figure(Underworks.Sparrow)), p => p.Fire(head: p.Guards(1)[0])),
        ["plane.spark"] = (Plane.Bay, p => p.Die(DeathCauses.PlaneExplosion), p => p.Die(DeathCauses.Gunfire)),
        ["plane.depress"] = (Plane.GrenadeBay, p => p.Die(DeathCauses.Fall), p => p.Die(DeathCauses.Gunfire)),
        ["plane.stowaway"] = (Plane.Bay, p => p.Do("up"), p => { p.Sim.Mission.Stats.Seen = true; p.Do("up"); }),
        ["retreat.side"] = (Retreat.Bay, p => p.Happens(SimEventKind.HandShaken), _ => { }),
        ["retreat.coconuts"] = (Retreat.Bay, p => p.Stun(new Harm(HarmKind.Blow, "coconut"), BeachMen(p)), p => p.Stun(Blow, BeachMen(p))),
        ["escape.yoink"] = (Escape.Bay, p => p.Happens(SimEventKind.GunPickedUp), _ => { }),
        ["fortress.proof"] = (Fortress.Bay, p => p.Stand(Fortress.Library), p => { p.In(() => { p.Sim.LastHurtBy = DeathCauses.DroneGun; p.Raise(SimEventKind.PlayerHurt); }); p.Stand(Fortress.Library); }),
        ["fortress.friendly"] = (Fortress.Bay, p => p.Kill(new Harm(HarmKind.DroneGun), p.Guards(4)), p => p.Kill(Shot, p.Guards(4))),
        ["haven.grammar"] = (Haven.Bay, p => p.Kill(Shot, p.Figure(Haven.Stroud)), p => p.Kill(default, p.Figure(Haven.Stroud))),
        ["haven.ramp"] = (Haven.Bay, p => p.Finish(), _ => { }),

        ["carrier.sleep"] = (Carrier.Bay, p => p.Stun(Blow, p.Figure("crew.lookout")), p => p.Stun(Blow, p.Guards(3).First(one => one != p.Figure("crew.lookout")))),
        ["carrier.ocean"] = (Carrier.Bay, p => p.Die(DeathCauses.MissedTakeoff), p => p.Die(DeathCauses.Gunfire)),
    };

    /// <summary>Which are tried here.</summary>
    internal static IEnumerable<string> Tried => Rules.Keys;

    public static TheoryData<string> Ids => [.. Rules.Keys];

    [Theory]
    [MemberData(nameof(Ids))]
    public void ItIsEarnedByWhatItSays_AndNotByWhatIsNearly(string id)
    {
        (string bay, Action<Play> earns, Action<Play> doesnt) = Rules[id];
        Play close = new(bay);
        doesnt(close);
        Assert.DoesNotContain(id, close.Sim.Feats.Earned);

        Play play = new(bay);
        earns(play);
        Assert.Contains(id, play.Sim.Feats.Earned);
        Assert.Equal(play.Sim.Feats.Earned.Count, play.Sim.Feats.Earned.Distinct().Count());
    }

    [Fact]
    public void AMissionPlaysTheSame_WhetherOrNotAnythingIsEarned()
    {
        // The watch only looks: two runs of a minute, one of them with things earned in it, end in the same place.
        Play one = new(Barracks.Bay), two = new(Barracks.Bay);
        Times(3, () => two.Fire(hat: true));
        two.Sim.LastShot = one.Sim.LastShot;
        for (int i = 0; i < 1200; i++)
        {
            one.Sim.Step(default, 1f / 60f);
            two.Sim.Step(default, 1f / 60f);
        }

        Assert.Contains("any.hats", two.Sim.Feats.Earned);
        Assert.Equal(one.Sim.Guards.All.Select(guard => one.Sim.Figures.States[guard.Figure].Position), two.Sim.Guards.All.Select(guard => two.Sim.Figures.States[guard.Figure].Position));
    }

    private static void Times(int count, Action what)
    {
        for (int i = 0; i < count; i++)
        {
            what();
        }
    }

    private static void Cameras(Play play, int count, bool shot)
    {
        foreach (int camera in Enumerable.Range(0, play.Sim.Level.Def.Devices.Count).Where(d => play.Sim.Level.Def.Devices[d].Kind == DeviceKind.Camera).Take(count))
        {
            play.In(() =>
            {
                if (shot)
                {
                    play.Raise(SimEventKind.ShotFired);
                }

                play.Raise(SimEventKind.DeviceBroken, camera);
            });
        }
    }

    private static void Charges(Play play, int count)
    {
        for (int i = 0; i < count; i++)
        {
            play.Kill(new Harm(HarmKind.Blast, Harm.Charge, i + 1), play.Guards(1, i));
        }
    }

    private static int[] Tenants(Play play) => [.. Enumerable.Range(0, play.Sim.Level.Def.Figures.Count).Where(f => play.Sim.Level.Def.Figures[f].Role == FigureRole.Civilian)];

    private static int[] Rows(Play play) => [.. Chambers.RowMen.Select(play.Figure).Where(f => Mission.RankOf(play.Sim.Level.Def.Figures[f].Guard!.From) == 0)];

    private static int[] BeachMen(Play play) => [play.Figure(Retreat.OverBeach + ".man.1"), play.Figure(Retreat.OverBeach + ".man.2")];

    private static void SnipersDown(Play play) => play.Kill(Shot, [.. Shipyard.Snipers.Select(play.Figure)]);

    private static void ThePlans(Play play) => play.In(() => play.Sim.Devices.HandOver(Raid.Plans, play.Sim.Player.Position, play.Sim.Events, play.Sim.Messages));

    private static void Trap(Play play, string id) => play.Happens(SimEventKind.TrapSprung, play.Sim.Level.Def.Traps.ToList().FindIndex(trap => trap.Id == id));

    private static void Clock(Play play, float left) => play.Happens(SimEventKind.ClockStopped, play.Sim.Level.Def.Mission!.Clocks.ToList().FindIndex(clock => clock.Id == Countdown.LaunchClock), left);
}
