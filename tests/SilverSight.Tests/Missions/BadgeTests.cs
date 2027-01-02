using System.Numerics;
using SilverSight.Game.Screens;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Missions;

/// <summary>
/// Badges (R20; Gavin, 24 Dec 2026): which a mission offers, which a run earns, that they are kept from
/// run to run in the file, and that the SilverSight badge takes all of the others at once.
/// </summary>
public sealed class BadgeTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "silversight-badges-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    /// <summary>Two halls with a bystander and an alarm button; the mission is over as soon as it starts, since its one objective is to stand where you start.</summary>
    private static GameSim World(float targetSeconds = 90f, BadgeKind[]? notOffered = null, bool button = true, bool bystander = true, ObjectiveKind extra = ObjectiveKind.Reach)
    {
        Level level = TwoHalls(new DoorDef(DoorKind.Slide, "door_metal"), b =>
        {
            if (bystander)
            {
                b.Person("clerk", "west", new Vector3(3f, 0f, 3f), 0f, "crew", FigureRole.Civilian);
            }

            if (button)
            {
                b.Button("bell", "east", new Vector3(20f, 1.2f, 0.2f), ButtonAction.Alarm, "door_metal");
            }

            b.Mission = new MissionDef("The Gatehouse")
            {
                TargetSeconds = targetSeconds,
                BadgesNotOffered = notOffered ?? [],
                Objectives =
                [
                    new ObjectiveDef("here", ObjectiveKind.Reach, "Stand in the west hall") { Targets = ["west"] },
                    new ObjectiveDef("more", extra, "Something else") { Targets = extra == ObjectiveKind.Reach ? ["west"] : ["clerk"] },
                ],
            };
        });
        GameSim sim = new(level, new Vector3(4f, 0f, 5f), 0f, difficulty: Difficulty.Agent);
        sim.Guards.Frozen = true;
        return sim;
    }

    [Fact]
    public void AMissionOffersOnlyWhatCanBeEarnedThere()
    {
        // Everything: a bystander, an alarm to ring, a time to beat, nobody who must die.
        Assert.Equal(
            [BadgeKind.NeverSeen, BadgeKind.NoKills, BadgeKind.NoAlarm, BadgeKind.NoneHarmed, BadgeKind.OnTime, BadgeKind.SilverSight],
            Badges.OnOffer(World().Level.Def));

        // No time to beat, no alarm to ring, nobody to spare: those three are not shown at all.
        Assert.Equal([BadgeKind.NeverSeen, BadgeKind.NoKills, BadgeKind.SilverSight], Badges.OnOffer(World(targetSeconds: 0f, button: false, bystander: false).Level.Def));

        // Someone must be killed: no badge for killing nobody.
        Assert.DoesNotContain(BadgeKind.NoKills, Badges.OnOffer(World(extra: ObjectiveKind.Eliminate).Level.Def));

        // A place to be held against men sent to take it: nothing for going unseen, unheard or bloodless.
        IReadOnlyList<BadgeKind> siege = Badges.OnOffer(World(extra: ObjectiveKind.Hold).Level.Def);
        Assert.Equal([BadgeKind.NoneHarmed, BadgeKind.OnTime, BadgeKind.SilverSight], siege);

        // Someone who must be killed only at a harder clearance rules nothing out: the badge can be had at the easiest.
        LevelDef harder = World(extra: ObjectiveKind.Eliminate).Level.Def;
        harder = harder with { Mission = harder.Mission! with { Objectives = [.. harder.Mission.Objectives.Select(objective => objective.Kind == ObjectiveKind.Eliminate ? objective with { From = "covert" } : objective)] } };
        Assert.Contains(BadgeKind.NoKills, Badges.OnOffer(harder));

        // Nor does someone the mission's own staged shot kills.
        LevelDef staged = World(extra: ObjectiveKind.Eliminate).Level.Def;
        staged = staged with { Mission = staged.Mission! with { Ambush = new AmbushDef("clerk", "nobody") } };
        Assert.Contains(BadgeKind.NoKills, Badges.OnOffer(staged));

        // The mission's own word is final.
        Assert.DoesNotContain(BadgeKind.NeverSeen, Badges.OnOffer(World(notOffered: [BadgeKind.NeverSeen]).Level.Def));
        Assert.DoesNotContain(BadgeKind.SilverSight, Badges.OnOffer(World(notOffered: [BadgeKind.SilverSight]).Level.Def));

        // One badge alone is no set, and a level with no mission offers nothing.
        Assert.Equal([BadgeKind.OnTime], Badges.OnOffer(World(button: false, bystander: false, extra: ObjectiveKind.Hold).Level.Def));
        Assert.Empty(Badges.OnOffer(TwoHalls(new DoorDef(DoorKind.Slide, "door_metal"), _ => { }).Def));
    }

    [Fact]
    public void EachBadge_IsMetOrNot_ByWhatTheMissionCounted()
    {
        MissionStats clean = new() { Seconds = 60f };
        Assert.All(Badges.Plain, badge => Assert.True(Badges.Met(badge, clean, 90f), badge.ToString()));

        Assert.False(Badges.Met(BadgeKind.NeverSeen, new MissionStats { Seen = true }, 90f));
        Assert.False(Badges.Met(BadgeKind.NeverSeen, new MissionStats { Alarms = 1 }, 90f));
        Assert.False(Badges.Met(BadgeKind.NoKills, new MissionStats { Kills = 1 }, 90f));
        Assert.True(Badges.Met(BadgeKind.NoKills, new MissionStats { KnockOuts = 3 }, 90f));
        Assert.False(Badges.Met(BadgeKind.NoAlarm, new MissionStats { Alarms = 2 }, 90f));
        Assert.False(Badges.Met(BadgeKind.NoneHarmed, new MissionStats { CiviliansHarmed = 1 }, 90f));
        Assert.False(Badges.Met(BadgeKind.OnTime, new MissionStats { Seconds = 91f }, 90f));
        Assert.False(Badges.Met(BadgeKind.OnTime, new MissionStats { Seconds = 10f }, 0f));
        Assert.False(Badges.Met(BadgeKind.SilverSight, clean, 90f));
    }

    [Fact]
    public void ARunEarnsNothingUntilItIsFinished_AndSilverSightOnlyWithAllTheOthersAtOnce()
    {
        GameSim clean = World();
        Assert.Empty(Badges.Earned(clean.Level.Def, clean.Mission));
        Run(clean, 3 * Step);
        Assert.Equal(MissionOutcome.Complete, clean.Mission.Outcome);
        Assert.Equal(Badges.OnOffer(clean.Level.Def), Badges.Earned(clean.Level.Def, clean.Mission));

        // The clerk is killed on the way: three badges still, and no SilverSight.
        GameSim rough = World();
        rough.Figures.Hurt(0, 1000f, rough.Seconds, rough.Events);
        Run(rough, 3 * Step);
        Assert.Equal(MissionOutcome.Complete, rough.Mission.Outcome);
        Assert.Equal([BadgeKind.NeverSeen, BadgeKind.NoAlarm, BadgeKind.OnTime], Badges.Earned(rough.Level.Def, rough.Mission));

        // The alarm rings: never seen and no alarm both go.
        GameSim loud = World();
        loud.Guards.RaiseAlarmAt(new Vector3(20f, 0f, 5f), loud.Level.RoomIndex("east"), loud.Events);
        Run(loud, 3 * Step);
        Assert.Equal([BadgeKind.NoKills, BadgeKind.NoneHarmed, BadgeKind.OnTime], Badges.Earned(loud.Level.Def, loud.Mission));

        // A badge the mission does not offer is never earned, and is not needed for the set.
        GameSim fewer = World(notOffered: [BadgeKind.OnTime, BadgeKind.NoAlarm]);
        Run(fewer, 3 * Step);
        Assert.Equal([BadgeKind.NeverSeen, BadgeKind.NoKills, BadgeKind.NoneHarmed, BadgeKind.SilverSight], Badges.Earned(fewer.Level.Def, fewer.Mission));
    }

    [Fact]
    public void BadgesAreKeptFromRunToRun_AndALaterWorseRunTakesNoneAway()
    {
        PersonnelFile file = new PersonnelFile().WithClosed("case.01", 1, 100f).WithBadges("case.01", [BadgeKind.NoKills]);
        Assert.True(file.HasBadge("case.01", BadgeKind.NoKills));
        Assert.False(file.HasBadge("case.01", BadgeKind.NeverSeen));
        Assert.False(file.HasBadge("case.02", BadgeKind.NoKills));

        // Another run, another badge, at another clearance: both are held, once each.
        file = file.WithClosed("case.01", 2, 80f).WithBadges("case.01", [BadgeKind.NeverSeen, BadgeKind.NoKills]);
        Assert.Equal(["NoKills", "NeverSeen"], file.Cases["case.01"].Badges);

        // A run that earns nothing changes nothing; and the two apart are not the SilverSight badge.
        file = file.WithClosed("case.01", 0, 300f).WithBadges("case.01", []);
        Assert.True(file.HasBadge("case.01", BadgeKind.NoKills) && file.HasBadge("case.01", BadgeKind.NeverSeen));
        Assert.False(file.HasBadge("case.01", BadgeKind.SilverSight));
        Assert.Equal(80f, file.BestSeconds("case.01", 2));
    }

    [Fact]
    public void TheFileOnDisk_KeepsBadges_AndOneWrittenBeforeThereWereAnyStillLoads()
    {
        FileCabinet cabinet = new(_folder);
        PersonnelFile file = new PersonnelFile().WithClosed("case.02", 1, 100f).WithBadges("case.02", [BadgeKind.NoAlarm, BadgeKind.SilverSight]);
        Assert.True(cabinet.Save(0, file, out string problem), problem);
        PersonnelFile read = cabinet.Load(0, out _)!;
        Assert.True(read.HasBadge("case.02", BadgeKind.NoAlarm) && read.HasBadge("case.02", BadgeKind.SilverSight));
        Assert.False(read.HasBadge("case.02", BadgeKind.NoKills));

        // A card as it was written before this round: no "Badges" at all.
        Directory.CreateDirectory(_folder);
        File.WriteAllText(cabinet.PathOf(1), """
            { "SchemaVersion": 1, "LastClearance": 2, "FieldSeconds": 412.5,
              "Cases": { "case.01": { "BestClearance": 1, "BestSeconds": [0, 201.5, 0] } } }
            """);
        PersonnelFile old = cabinet.Load(1, out string note)!;
        Assert.Equal(string.Empty, note);
        Assert.Equal(1, old.BestOf("case.01"));
        Assert.False(old.HasBadge("case.01", BadgeKind.NoKills));
        Assert.True(old.WithBadges("case.01", [BadgeKind.NoKills]).HasBadge("case.01", BadgeKind.NoKills));

        // And one where the list was written as nothing.
        File.WriteAllText(cabinet.PathOf(2), """
            { "SchemaVersion": 1, "Cases": { "case.01": { "BestClearance": 0, "BestSeconds": [50, 0, 0], "Badges": null } } }
            """);
        PersonnelFile odd = cabinet.Load(2, out _)!;
        Assert.False(odd.HasBadge("case.01", BadgeKind.NoKills));
        Assert.True(odd.WithClosed("case.01", 0, 40f).WithBadges("case.01", [BadgeKind.OnTime]).HasBadge("case.01", BadgeKind.OnTime));
    }

    [Fact]
    public void FinishingACase_PutsItsBadgesInTheFile_AndTheReportSaysWhichAreNew()
    {
        ScreenFlow flow = new(new FileCabinet(_folder), null);
        Assert.True(flow.JumpTo("cases", Barracks.Bay));
        CaseEntry barracks = flow.Case!;
        Assert.NotEmpty(flow.BadgesOnOffer);
        Assert.Equal(flow.BadgesOnOffer, flow.BadgesFor(barracks));

        flow.Press(FlowKey.Start);
        flow.Completed(200f, ["TIME            3:20"], [BadgeKind.NoKills]);
        Assert.Equal(FlowScreen.Report, flow.Screen);
        Assert.Equal([BadgeKind.NoKills], flow.BadgesThisRun);
        Assert.Equal([BadgeKind.NoKills], flow.BadgesNew);
        Assert.True(flow.File.HasBadge(barracks.Id, BadgeKind.NoKills));

        // Again, with another: the first is earned again but is not new, and both are held.
        flow.Press(FlowKey.Confirm);
        flow.Press(FlowKey.Start);
        flow.Completed(190f, ["TIME            3:10"], [BadgeKind.NoKills, BadgeKind.NeverSeen]);
        Assert.Equal([BadgeKind.NeverSeen], flow.BadgesNew);
        Assert.True(flow.File.HasBadge(barracks.Id, BadgeKind.NoKills) && flow.File.HasBadge(barracks.Id, BadgeKind.NeverSeen));

        // A run with none: nothing new, nothing lost. And it is on the card on disk.
        flow.Press(FlowKey.Confirm);
        flow.Press(FlowKey.Start);
        flow.Completed(400f, ["TIME            6:40"]);
        Assert.Empty(flow.BadgesThisRun);
        Assert.True(new FileCabinet(_folder).Load(0, out _)!.HasBadge(barracks.Id, BadgeKind.NeverSeen));
    }

    public static TheoryData<string> BuiltLevels => [Barracks.Bay, Train.Bay, Vienna.Bay, Safehouse.Bay, Embassy.Bay, Archive.Bay, Shipyard.Bay, Jungle.Bay, Summit.Bay, Prison.Bay, Tower.Bay, Caves.Bay, Workshop.Bay, Freighter.Bay, SilverSight.Sim.Levels.Countdown.Bay, Lair.Bay, PlatformRig.Bay, Siege.Bay, Streets.Bay, Raid.Bay, Chambers.Bay, Subway.Bay, Trial.Bay, Quarry.Bay, Mansion.Bay, Underworks.Bay, Airport.Bay, SilverSight.Sim.Levels.Plane.Bay, Retreat.Bay, Escape.Bay, Fortress.Bay, Surface.Bay, Haven.Bay, Rescue.Bay, Carrier.Bay, Factory.Bay, Command.Bay];

    /// <summary>
    /// The set each mission was given when all of them were gone through (Gavin, 28 Dec 2026: "remove any
    /// badges that arent suited"): s never seen, k no kills, a no alarm, h none harmed, t on time.
    /// </summary>
    [Theory]
    [InlineData(Barracks.Bay, "skaht")]
    [InlineData(Train.Bay, "skaht")]
    [InlineData(Vienna.Bay, "skht")]
    [InlineData(Embassy.Bay, "skaht")]
    [InlineData(Archive.Bay, "sht")]
    [InlineData(Tower.Bay, "ht")]
    [InlineData(Siege.Bay, "ht")]
    [InlineData(Streets.Bay, "ht")]
    [InlineData(Raid.Bay, "ht")]
    [InlineData(Chambers.Bay, "aht")]

    // Gavin, 31 Dec 2026: "i question if these are fair or logically possible".
    [InlineData(PlatformRig.Bay, "aht")]
    [InlineData(Mansion.Bay, "aht")]

    // Everybody who has seen Sparrow has to go, and it is Sparrow who rings the bell.
    [InlineData(Rescue.Bay, "ht")]
    public void AMission_OffersTheBadgesThatSuitIt(string bay, string letters)
    {
        CaseEntry entry = Cases.WithLevel(bay) ?? Cases.Rig;
        IEnumerable<BadgeKind> wanted = letters.Select(letter => Badges.Plain["skaht".IndexOf(letter)]);
        Assert.Equal([.. wanted, BadgeKind.SilverSight], Badges.OnOffer(Cases.LevelOf(entry, null)!));
    }

    /// <summary>The same words, of two whose other badges are not at issue.</summary>
    [Fact]
    public void ShipyardAndQuarry_AskForNothingThatTheyDoNotAllow()
    {
        Assert.DoesNotContain(BadgeKind.NoKills, Badges.OnOffer(Cases.LevelOf(Cases.WithLevel(Shipyard.Bay)!, null)!));
        Assert.Contains(BadgeKind.NeverSeen, Badges.OnOffer(Cases.LevelOf(Cases.WithLevel(Shipyard.Bay)!, null)!));
        Assert.Empty(Badges.OnOffer(Cases.LevelOf(Cases.WithLevel(Quarry.Bay)!, null)!).Intersect([BadgeKind.NoKills, BadgeKind.NeverSeen]));
    }

    /// <summary>
    /// Gavin's own times for Act Two on Secret Agent, 31 Dec 2026, some of them "blitzed": "they should indicate lower level of posible time to hit, some are very
    /// large vs these". Each target is one that they beat, and not by much.
    /// </summary>
    [Fact]
    public void ActTwosTimesToBeat_AreALittleOverGavinsOwn()
    {
        int[] his = [260, 165, 456, 236, 260, 202, 293, 273, 400, 188, 132, 324, 175, 467, 287, 426];
        CaseEntry[] cases = [.. Cases.ActTwo.Take(his.Length)];
        Assert.All(cases.Zip(his), pair =>
        {
            float target = Cases.LevelOf(pair.First, null)!.Mission!.TargetSeconds;
            Assert.True(target >= pair.Second * 1.2f && target <= pair.Second * 1.36f, $"{pair.First.Title}:{target} s against {pair.Second}.");
        });
    }

    /// <summary>An alarm loses "Never seen", so a mission that rings one itself cannot offer it (QUARRY did).</summary>
    [Theory]
    [MemberData(nameof(BuiltLevels))]
    public void AMissionThatRingsItsOwnAlarm_DoesNotOfferNeverSeen(string bay)
    {
        CaseEntry entry = Cases.Campaign.Concat(Cases.ActTwo).Concat(Cases.ActThree).Append(Cases.Rescue).FirstOrDefault(found => found.Level == bay) ?? Cases.Rig;
        LevelDef level = Cases.LevelOf(entry, null)!;
        Assert.True(level.Mission!.Hack?.AlarmAfter is null || !Badges.OnOffer(level).Contains(BadgeKind.NeverSeen));
    }

    [Theory]
    [MemberData(nameof(BuiltLevels))]
    public void EveryBuiltCase_ShowsOnlyBadgesItsOwnDataAllows(string bay)
    {
        CaseEntry entry = Cases.Campaign.Concat(Cases.ActTwo).Concat(Cases.ActThree).Append(Cases.Rescue).FirstOrDefault(found => found.Level == bay) ?? Cases.Rig;
        LevelDef level = Cases.LevelOf(entry, null)!;
        IReadOnlyList<BadgeKind> offered = Badges.OnOffer(level);
        MissionDef mission = level.Mission!;

        Assert.NotEmpty(offered);
        Assert.Equal(offered.Distinct(), offered);
        Assert.Equal(mission.TargetSeconds > 0f, offered.Contains(BadgeKind.OnTime));
        Assert.Equal(level.Figures.Any(figure => figure.Role != FigureRole.None), offered.Contains(BadgeKind.NoneHarmed));
        bool siege = mission.Objectives.Any(objective => objective.Kind == ObjectiveKind.Hold && Mission.RankOf(objective.From) == 0);
        // A mission may also say a badge cannot be earned in it, for a reason its data does not show (JUNGLE: nobody storms a camp unseen).
        Assert.Equal(!siege && !mission.BadgesNotOffered.Contains(BadgeKind.NeverSeen), offered.Contains(BadgeKind.NeverSeen));
        Assert.True(!offered.Contains(BadgeKind.NoKills) || !mission.Objectives.Any(objective =>
            objective.Kind == ObjectiveKind.Eliminate && Mission.RankOf(objective.From) == 0 && objective.Targets.Any(target => target != mission.Ambush?.Victim)));
        Assert.True(!offered.Contains(BadgeKind.NoAlarm) || level.Buttons.Any(button => button.Action == ButtonAction.Alarm));
        Assert.Equal(offered.Count > 1, offered.Contains(BadgeKind.SilverSight));
        Assert.All(offered, badge => Assert.True(Badges.NameOf(badge).Length <= 11, Badges.NameOf(badge)));
    }
}
