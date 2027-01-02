using System.Numerics;
using System.Reflection;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Achievements;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using Countdown = SilverSight.Sim.Levels.Countdown;
using Play = SilverSight.Tests.Achievements.AchievementRuleTests.Play;

namespace SilverSight.Tests.Achievements;

/// <summary>
/// The rest of the rules (R68): those that hang on where a scene has got to, and not on one thing happening. The scene is put where it
/// would be, since each takes minutes to play to, and is proven where its own system is.
/// </summary>
public sealed class AchievementStateRuleTests
{
    private static readonly Harm Shot = new(HarmKind.Gun, "halden"), Thrown = new(HarmKind.ThrownBlade, "knife");

    private static readonly Dictionary<string, (string Bay, Action<Play> Earns, Action<Play> Doesnt)> Rules = new()
    {
        ["any.silencer"] = (Freighter.Bay, p => Form(p, Arsenal.KriegQuiet), p => Form(p, Arsenal.KoltVarga74)),
        ["any.dial"] = (Tower.Bay, p => Dial(p, Tower.Safe, 0), p => Dial(p, Tower.Safe, 1)),
        ["any.pilot"] = (Surface.Bay, p => Helicopter(p, 0, HelicopterEnd.Pilot), p => Helicopter(p, 0, HelicopterEnd.Tanks)),
        ["any.tanks"] = (Surface.Bay, p => Helicopter(p, 0, HelicopterEnd.Tanks), p => Helicopter(p, 0, HelicopterEnd.Pilot)),

        ["any.hostage"] = (Lair.Bay, p => p.In(() => Hostage(p, Shot)), p => p.In(() => Hostage(p, default))),

        ["barracks.bed"] = (Barracks.Bay, p => Asleep(p, true), p => Asleep(p, false)),
        ["vienna.father"] = (Vienna.Bay, p => Pew(p, 61), p => Pew(p, 59)),
        ["train.commute"] = (Train.Bay, p => { Dress(p); Put(p, "SeatedAt", 0); }, p => { p.Sim.Guards.WearsUniform = false; Put(p, "SeatedAt", 0); }),
        ["safehouse.bro"] = (Safehouse.Bay, p => p.Finish(), p => { p.Happens(SimEventKind.GadgetPlanted, 0, detail: (int)ItemKind.Charge); p.Finish(); }),
        ["embassy.vine"] = (Embassy.Bay, p => { p.Stand("terrace"); OnALadder(p); }, p => OnALadder(p)),
        ["archive.blinkers"] = (Archive.Bay, p => Blink(p, 0, 1, 2), p => Blink(p, 0, 1, 1)),
        ["archive.cheep"] = (Archive.Bay, p => Lured(p, lured: true), p => Lured(p, lured: false)),
        ["jungle.dream"] = (Jungle.Bay, p => Finale(p, 3), p => Finale(p, 2)),
        ["prison.wait"] = (Prison.Bay, p => { p.Sim.Devices.Give(ItemKind.Card, CardLevel.Red); Told(p); }, p => { Told(p); p.Sim.Devices.Give(ItemKind.Card, CardLevel.Red); p.In(() => { }); }),
        ["tower.switch"] = (Tower.Bay, p => Lasers(p, p.Sim.Level.Def.Lasers.Count), p => Lasers(p, p.Sim.Level.Def.Lasers.Count - 1)),
        ["freighter.thunder"] = (Freighter.Bay, p => { ToTheThunder(p, true); p.Kill(Shot, p.Figure("fore.bosun")); }, p => { ToTheThunder(p, false); p.Kill(Shot, p.Figure("fore.bosun")); }),
        ["lair.business"] = (Lair.Bay, p => Put(p, "RideShotFired", true), p => p.Happens(SimEventKind.ShotFired)),
        ["countdown.shot"] = (Countdown.Bay, p => Glass(p, 30), p => Glass(p, 29)),
        ["platform.showoff"] = (PlatformRig.Bay, p => Dial(p, "vault.safe", 0), p => { p.Happens(SimEventKind.LaserTripped); Dial(p, "vault.safe", 0); }),
        ["platform.declined"] = (PlatformRig.Bay, Reader, p => { p.Sim.Devices.Give(ItemKind.Card, CardLevel.Red); Reader(p); }),

        ["siege.wipe"] = (Siege.Bay, p => p.Kill(Shot, Ground(p)), p =>
        {
            p.Kill(Shot, Ground(p)[0]);
            Put(p, "Seconds", p.Sim.Seconds + 5.5);
            p.Kill(Shot, Ground(p)[1..]);
        }),
        ["streets.aid"] = (Streets.Bay, p => p.PickUp("streets.vest", ItemKind.Armour), _ => { }),
        ["raid.lift"] = (Raid.Bay, p => Lift(p, hurt: false), p => Lift(p, hurt: true)),
        ["chambers.fame"] = (Chambers.Bay, p => OnTheAir(p, 15.5), p => OnTheAir(p, 14.0)),
        ["trial.job"] = (Trial.Bay, p => p.Happens(SimEventKind.MeleeHit, p.Figure(Trial.Pemberton)), p => p.Happens(SimEventKind.MeleeHit, p.Figure(Trial.Pemberton) + 1)),
        ["trial.sharp"] = (Trial.Bay, p => Range(p, missed: false), p => Range(p, missed: true)),
        ["quarry.tapped"] = (Quarry.Bay, p => Put(p, "_hackWrong", 1), p => p.In(() => { })),
        ["quarry.landings"] = (Quarry.Bay, p => ThreeHelicopters(p, HelicopterEnd.Rocket), p => ThreeHelicopters(p, HelicopterEnd.Other)),
        ["mansion.boys"] = (Mansion.Bay, p => { p.Stand(Mansion.GardenNorthWest); OnALadder(p); }, p =>
        {
            p.In(() => p.Sim.Dogs[0].Mood = DogMood.Tracking);
            p.In(() => p.Sim.Dogs[0].Mood = default);
            p.Stand(Mansion.GardenNorthWest);
            OnALadder(p);
        }),
        ["mansion.sneaky"] = (Mansion.Bay, p => { p.Do("in"); p.Do("alarms"); }, p => { p.Do("in"); p.In(() => p.Sim.Guards.All[0].HasSpotted = true); p.Do("alarms"); }),
        ["underworks.catch"] = (Underworks.Bay, p => { p.Kill(Thrown, p.Guards(1)); p.Happens(SimEventKind.FallScream, p.Guards(1)[0]); }, p => { p.Kill(Shot, p.Guards(1)); p.Happens(SimEventKind.FallScream, p.Guards(1)[0]); }),
        ["underworks.aim"] = (Underworks.Bay, p => Duel(p, hurt: false), p => Duel(p, hurt: true)),
        ["airport.declare"] = (Airport.Bay, p => { p.Stand(Airport.CheckIn); Put(p, "PublicBroken", true); }, p => { p.Stand(Airport.CustomsFar); Put(p, "PublicBroken", true); }),
        ["airport.impatient"] = (Airport.Bay, p => Put(p, "_stops", 1), p => p.In(() => { })),
        ["airport.packing"] = (Airport.Bay, p => { p.Sim.TakeWeapon(Arsenal.Grenade); p.Finish(); }, p => p.Finish()),
        ["retreat.vacation"] = (Retreat.Bay, p => Sit(p, 61), p => { Sit(p, 40); Put(p, "SeatedAt", -1); Sit(p, 40); }),
        ["escape.wait"] = (Escape.Bay, p => Marks(p, Escape7), p => Marks(p, Escape7 - 1)),
        ["escape.mobile"] = (Escape.Bay, p => p.In(() => p.Sim.State.PropGone[p.Sim.Level.Def.Props.ToList().FindIndex(prop => prop.Id == Escape.OtherSleds[0])] = true), p => p.In(() => { })),
        ["fortress.choking"] = (Fortress.Bay, p => Put(p, "_tankGone", 0f), p => p.In(() => { })),
        ["surface.hands"] = (Surface.Bay, p => Sled(p, driver: true, passenger: false), p => Sled(p, driver: true, passenger: true)),
        ["surface.missile"] = (Surface.Bay, p => Sled(p, driver: true, passenger: true), p => Sled(p, driver: true, passenger: false)),
        ["surface.little"] = (Surface.Bay, p => Helicopter(p, 0, HelicopterEnd.TanksByCrimson), p => Helicopter(p, 0, HelicopterEnd.Tanks)),
        ["haven.sings"] = (Haven.Bay, p => Put(p, "_partnerEnded", true), p => p.In(() => { })),

        ["carrier.close"] = (Carrier.Bay, p => Away(p, deckSeconds: 0.9f), p => Away(p, deckSeconds: 1.1f)),
        ["factory.item"] = (Factory.Bay, p => p.Happens(SimEventKind.MachineMet, 0), p => p.Happens(SimEventKind.LineStopped)),
        ["factory.unarmed"] = (Factory.Bay, p => { p.Stun(new Harm(HarmKind.Blow), Staff(p, unarmed: false)); p.Kill(default, Staff(p, unarmed: true)); p.Finish(); }, p => { p.Stun(new Harm(HarmKind.Blow), Staff(p, unarmed: true)); p.Finish(); }),
        ["factory.listening"] = (Factory.Bay, p => ListenIn(p, lostFor: AchievementWatch.WobbleSeconds - 0.05f), p => ListenIn(p, lostFor: AchievementWatch.WobbleSeconds + 0.05f)),
        ["command.timing"] = (Command.Bay, p => Put(p, "LectureCutAt", 3), p => Put(p, "LectureCutAt", 2)),
        ["command.bro"] = (Command.Bay, p => { Put(p, "AsksDone", 3); p.Finish(); }, p => { Put(p, "AsksDone", 2); Put(p, "AsksLeftUndone", 1); p.Finish(); }),
        ["command.donk"] = (Command.Bay, p => Ring(p, mine: AchievementWatch.Donks, others: 0), p => { Ring(p, mine: AchievementWatch.Donks - 1, others: 3); RingASquadMan(p); }),
    };

    /// <summary>Helmets shot off, by the player and by somebody else.</summary>
    /// <summary>COMMAND's squads stand in rows behind a window with their helmets on, and take no notice: too easy.</summary>
    private static void RingASquadMan(Play play) =>
        play.Happens(SimEventKind.HelmetRang, play.Sim.Level.Figures.ToList().FindIndex(figure => figure.Def.Id == Command.Squads[0]), detail: 1);

    private static void Ring(Play play, int mine, int others)
    {
        for (int i = 0; i < mine + others; i++)
        {
            play.Happens(SimEventKind.HelmetRang, i, detail: i < mine ? 1 : 0);
        }
    }

    /// <summary>How many marks ESCAPE's ramparts have.</summary>
    private const int Escape7 = 7;

    public static TheoryData<string> Ids => [.. Rules.Keys];

    [Theory]
    [MemberData(nameof(Ids))]
    public void ItIsEarnedByWhatItSays_AndNotByWhatIsNearly(string id)
    {
        (string bay, Action<Play> earns, Action<Play> doesnt) = Rules[id];
        // A step first: dogs, allies and snowmobiles come to life with it.
        Play close = new(bay);
        close.Sim.Step(PlayerCommand.Idle, 1f / 60f);
        doesnt(close);
        Assert.DoesNotContain(id, close.Sim.Feats.Earned);

        Play play = new(bay);
        play.Sim.Step(PlayerCommand.Idle, 1f / 60f);
        earns(play);
        Assert.Contains(id, play.Sim.Feats.Earned);
    }

    [Fact]
    public void Sparing_IsKnownAtTheEnd()
    {
        Play play = new(Lair.Bay);
        int corvane = play.Sim.Guards.GuardOf(play.Figure(Lair.Corvane));
        Put(play, "_duelGuard", corvane);
        Put(play, "DuelBeaten", true);
        play.Finish();
        Assert.Contains("lair.live", play.Sim.Feats.Earned);
    }

    /// <summary>Really played: over the edge in CAVES, and down. That it is the chasm is told by the room the fall ends in.</summary>
    [Fact]
    public void AFallIntoTheChasm_IsBothOfThem()
    {
        Play play = new(Caves.Bay);
        GameSim sim = play.Sim;
        sim.Guards.Frozen = true;
        play.Stand("chasm.west.span");

        // Facing its open side, and off it.
        sim.Player.Place(sim.Level, sim.Player.Position, MathF.PI);
        for (int i = 0; i < 60 * 10 && !sim.PlayerDead; i++)
        {
            sim.Step(PlayerCommand.Idle with { Move = new Vector2(0f, 1f) }, 1f / 60f);
        }

        Assert.Equal(DeathCauses.Fall, sim.CauseOfDeath);
        Assert.Contains("any.fall", sim.Feats.Earned);
        Assert.Contains("caves.diving", sim.Feats.Earned);
    }

    [Fact]
    public void NoRuleIsLeftUntried()
    {
        // Those with a test to themselves, here or in HotStartTests; and the desk's, which are in FeatScreenTests.
        HashSet<string> tried = [.. Rules.Keys, .. AchievementRuleTests.Tried, "lair.live", "caves.diving", "any.fall", "freighter.hot"];
        string[] untried = [.. AchievementBook.All.Select(one => one.Id).Where(id => !tried.Contains(id) && id != AchievementBook.Everything && !id.StartsWith("act", StringComparison.Ordinal))];
        Assert.Equal([], untried);
    }

    // ---- Putting a scene where it would be. ----

    /// <summary>Sets something only the sim sets, in a step of its own.</summary>
    private static void Put(Play play, string name, object value) => play.In(() => Set(play.Sim, name, value));

    private static void Set(object on, string name, object value)
    {
        const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        if (on.GetType().GetField(name, any) is FieldInfo field)
        {
            field.SetValue(on, value);
            return;
        }

        PropertyInfo? property = on.GetType().GetProperty(name, any);
        Assert.NotNull(property);
        property.SetValue(on, value);
    }

    private static void Form(Play play, WeaponDefinition gun)
    {
        play.Sim.TakeWeapon(gun);
        play.Happens(SimEventKind.FormChanged, detail: play.Sim.Weapons.SlotOf(gun.Id));
    }

    private static void Dial(Play play, string safe, int shortBy)
    {
        int device = play.Device(safe);
        play.Happens(SimEventKind.SafeNumberSet, device, detail: play.Sim.Level.Def.Devices[device].Combination!.Length - shortBy);
    }

    private static void Helicopter(Play play, int index, HelicopterEnd end) => play.In(() =>
    {
        MethodInfo? note = typeof(GameSim).GetMethod("NoteHelicopterEnd", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(note);
        note.Invoke(play.Sim, [index, end]);
        play.Raise(SimEventKind.Helicopter, index);
    });

    private static void ThreeHelicopters(Play play, HelicopterEnd last)
    {
        Helicopter(play, 0, HelicopterEnd.Rocket);
        Helicopter(play, 1, HelicopterEnd.Rocket);
        Helicopter(play, 2, last);
    }

    private static void Dress(Play play)
    {
        play.Sim.Guards.WearsUniform = true;
        Assert.True(play.Sim.Guards.Disguised);
    }

    private static void OnALadder(Play play) => play.In(() => Set(play.Sim.Player, "OnLadder", true));

    private static void Blink(Play play, params int[] cameras)
    {
        foreach (int camera in cameras)
        {
            play.In(() => { Set(play.Sim, "BlinkerTick", play.Sim.Tick); play.Raise(SimEventKind.CameraJammed, camera); });
        }
    }

    private static void Lured(Play play, bool lured)
    {
        int figure = play.Guards(1)[0], guard = play.Sim.Guards.GuardOf(figure);
        play.In(() =>
        {
            Set(play.Sim, "LuredGuard", lured ? guard : guard + 1);
            Set(play.Sim.Guards.All[guard], "Mind", GuardMind.Investigate);
        });
        play.Stun(new Harm(HarmKind.Blow), figure);
    }

    /// <summary>The last stand, with this many of the commandos left for it.</summary>
    private static void Finale(Play play, int left)
    {
        int[] allies = [.. Enumerable.Range(0, play.Sim.Level.Def.Figures.Count).Where(f => play.Sim.Level.Def.Figures[f].Role == FigureRole.Ally)];
        foreach (int ally in allies)
        {
            play.Sim.Figures.States[ally].Absent = false;
        }

        play.Kill(default, allies[left..]);
        Assert.Equal(left, play.Sim.AlliesStanding);
        play.Happens(SimEventKind.FinaleBegan);
    }

    private static void Hostage(Play play, Harm by)
    {
        int held = play.Sim.Level.Def.Figures.ToList().FindIndex(figure => figure.Role == FigureRole.Hostage);
        play.Sim.Figures.States[held].Absent = false;
        play.Sim.Figures.Doing = by;
        Assert.True(play.Sim.Figures.Hurt(held, 1000f, play.Sim.Seconds, play.Sim.Events));
        play.Sim.Figures.Doing = default;
    }

    private static void Asleep(Play play, bool asleep)
    {
        int man = play.Figure("commandant");
        play.In(() => play.Sim.Guards.All[play.Sim.Guards.GuardOf(man)].Asleep = asleep);
        play.Stun(new Harm(HarmKind.Blow), man);
    }

    private static void Pew(Play play, int seconds)
    {
        play.Sim.Figures.States[play.Figure(Vienna.Agent)].Absent = false;
        Sit(play, seconds, play.Sim.Level.Def.Seats.ToList().FindIndex(seat => seat.Id == Vienna.WordSeat));
    }

    private static void Told(Play play) => play.In(() =>
    {
        bool[] handed = new bool[8];
        handed[1] = true;
        Set(play.Sim, "_handedOver", handed);
    });

    private static void Lasers(Play play, int count) => play.In(() =>
    {
        bool[] off = (bool[])typeof(Devices).GetField("_laserOff", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(play.Sim.Devices)!;
        Array.Fill(off, true, 0, count);
    });

    private static void ToTheThunder(Play play, bool on)
    {
        double at = 0.0;
        while (play.Sim.Level.Def.Storm!.ThunderAt(at) != on)
        {
            at += 0.25;
            Assert.True(at < 600.0);
        }

        Set(play.Sim, "Seconds", at);
    }

    private static void Glass(Play play, int shots)
    {
        int pane = play.Sim.Level.Def.Props.ToList().FindIndex(prop => prop.Id == "booth.glass");
        List<int> struck = (List<int>)play.Sim.ShotProps;
        struck.Clear();
        struck.Add(pane);
        for (int i = 0; i < shots; i++)
        {
            play.Fire();
        }
    }

    private static void Reader(Play play) => play.Happens(SimEventKind.DeviceUsed, play.Sim.Level.Def.Devices.ToList().FindIndex(device => device.Kind == DeviceKind.CardReader));

    private static int[] Ground(Play play) => [.. Enumerable.Range(0, play.Sim.Level.Def.Figures.Count).Where(f =>
        play.Sim.Level.Def.Figures[f].Id.StartsWith("ground.a.", StringComparison.Ordinal) && SilverSight.Sim.Missions.Mission.RankOf(play.Sim.Level.Def.Figures[f].Guard!.From) <= play.Sim.Mission.Rank)];

    private static void Lift(Play play, bool hurt)
    {
        for (int stop = 0; stop < 2; stop++)
        {
            Put(play, "Lift", LiftStage.Stopped);
            if (hurt && stop == 1)
            {
                play.Happens(SimEventKind.PlayerHurt);
            }

            Put(play, "Lift", LiftStage.Boarding);
        }
    }

    private static void OnTheAir(Play play, double seconds)
    {
        Put(play, "TannoyLines", 1);
        Put(play, "Seconds", play.Sim.Seconds + seconds);
        play.Kill(Shot, play.Figure(Chambers.Leader));
    }

    private static void Range(Play play, bool missed)
    {
        int range = Array.FindIndex(play.Sim.Level.Def.Mission!.Course!.Stations, station => station is RangeDef);
        play.Happens(SimEventKind.BoardUp, 0);
        play.Happens(SimEventKind.BoardDown, 0);
        play.Happens(SimEventKind.BoardUp, 1);
        if (!missed)
        {
            play.Happens(SimEventKind.BoardDown, 1);
        }

        play.Happens(SimEventKind.StationPassed, range);
    }

    private static void Duel(Play play, bool hurt)
    {
        Put(play, "DuelBegun", true);
        if (hurt)
        {
            play.Happens(SimEventKind.PlayerHurt);
        }

        Put(play, "DuelBeaten", true);
    }

    private static void Sit(Play play, int seconds, int seat = 0)
    {
        Put(play, "SeatedAt", seat);
        for (int i = 0; i < seconds; i++)
        {
            play.Sim.Feats.Begin();
            play.Sim.Feats.Step(1f);
        }
    }

    private static void Marks(Play play, int count) => play.In(() => { Set(play.Sim, "MarksShot", count); play.Raise(SimEventKind.MarkShot); });

    private static void Sled(Play play, bool driver, bool passenger)
    {
        (int front, int back, bool _) = play.Sim.SledCrew(0);
        foreach (int man in (int[])[front, back])
        {
            play.Sim.Figures.States[man].Absent = false;
        }

        if (driver)
        {
            play.Kill(Shot, front);
        }

        if (passenger)
        {
            play.Kill(Shot, back);
        }

        play.Happens(SimEventKind.Sled, 0, detail: (int)SledStage.Riderless);
        play.Happens(SimEventKind.Sled, 0, detail: (int)SledStage.Wrecked);
    }

    private static int Staff(Play play, bool unarmed) => play.Sim.Guards.All.First(guard => guard.Def.Unarmed == unarmed && !play.Sim.Figures.States[guard.Figure].Absent).Figure;

    /// <summary>The first talk straight through, and the second with the microphone off it for so long in the middle.</summary>
    private static void ListenIn(Play play, float lostFor)
    {
        Hear(1000f, 0f);
        play.Happens(SimEventKind.HeardOut);
        Hear(1000f, 5f);
        Set(play.Sim, "Listening", false);
        play.Sim.Feats.Begin();
        play.Sim.Feats.Step(lostFor);
        Hear(1000f, 1000f);
        play.Happens(SimEventKind.HeardOut);

        void Hear(float first, float second) => play.In(() =>
        {
            Set(play.Sim, "_heardFor", new float[] { first, second });
            Set(play.Sim, "Listening", true);
        });
    }

    private static void Away(Play play, float deckSeconds)
    {
        const float speed = 50f;
        float run = play.Sim.Level.Def.Mission!.Jet!.RunMetres;
        Set(play.Sim, "JetSpeed", speed);
        Set(play.Sim, "JetAlong", run - speed * deckSeconds);
        play.Happens(SimEventKind.Jet, detail: (int)JetStage.Airborne);
    }
}
