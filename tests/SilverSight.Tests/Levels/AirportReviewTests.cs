using System.Numerics;
using SilverSight.Game;
using SilverSight.Game.Audio;
using SilverSight.Game.Hud;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>What two hostile reviews found wrong with AIRPORT, each held here so that it stays put right.</summary>
public sealed class AirportReviewTests(ITestOutputHelper output)
{
    private const float Step = 1f / 60f;

    private static GameSim NewSim(string clearance = "agent")
    {
        GameSim sim = Bays.NewSim(AirportWholeRun.Built, Airport.Bay, Difficulty.Find(clearance), seed: 9u);
        sim.Guards.Frozen = true;
        return sim;
    }

    private static void Idle(GameSim sim, float seconds)
    {
        for (int i = 0; i < seconds * 60f; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }
    }

    private static void Take(GameSim sim, string id)
    {
        sim.Step(PlayerCommand.Idle with { SelectWeapon = sim.Weapons.SlotOf(id) + 1 }, Step);
        Idle(sim, 2f);
    }

    /// <summary>Holds the scanner on somebody's face for as long as a scan takes.</summary>
    private static void Scan(GameSim sim, string who, Vector3 from) => ScanFigure(sim, LairRun.Figure(sim.Level, who), from);

    private static void ScanFigure(GameSim sim, int figure, Vector3 from)
    {
        sim.Player.Place(sim.Level, from, 0f);
        for (int i = 0; i < 150 && (i < 6 || !sim.ScanPrompt.Text.StartsWith("TAGGED", StringComparison.Ordinal)); i++)
        {
            Vector3 to = Vector3.Normalize(sim.Figures.States[figure].Position + Vector3.UnitY * 1.58f - sim.ViewEye);
            sim.Step(new PlayerCommand(Vector2.Zero, MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - sim.Player.Yaw, MathF.Tau), MathF.Asin(to.Y) - sim.Player.Pitch, i > 5 ? CommandButtons.Fire : CommandButtons.None), Step);
        }
    }

    /// <summary>Scans one of the couriers, whoever it is this time, from in front of them. The last is waited for.</summary>
    private static void ScanCourier(GameSim sim, int which)
    {
        for (int i = 0; i < 60 * 15 && sim.WantedFigure(which) < 0; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        int figure = sim.WantedFigure(which);
        Assert.True(figure >= 0, $"courier {which} never came");
        Vector3? from = AirportFinder.StandBefore(sim, figure, sim.Player.Position, sim.Player.Room);
        Assert.NotNull(from);
        ScanFigure(sim, figure, from.Value);
        Assert.True(sim.IsTagged(Airport.Couriers[which]), sim.Level.Figures[figure].Def.Id);
    }

    /// <summary>The case through customs, as the level's own rules have it.</summary>
    private static GameSim PastCustoms(string clearance = "agent")
    {
        GameSim sim = NewSim(clearance);
        sim.Player.Place(sim.Level, new Vector3(37.2f, 0f, 26.5f), MathF.PI);
        for (int i = 0; i < 60 * 60 && sim.Screening != ScreeningStage.OnBelt; i++)
        {
            sim.Step(sim.ScannerCount is (true, > 1f) ? PlayerCommand.Idle with { Buttons = CommandButtons.Use } : PlayerCommand.Idle, Step);
        }

        sim.Player.Place(sim.Level, new Vector3(44.8f, 0f, 26.5f), MathF.PI);
        for (int i = 0; i < 60 * 15 && sim.Screening != ScreeningStage.Through; i++)
        {
            sim.Step(i % 10 == 0 ? PlayerCommand.Idle with { Buttons = CommandButtons.Use } : PlayerCommand.Idle, Step);
        }

        Assert.Equal(ScreeningStage.Through, sim.Screening);
        Take(sim, "scanner");
        return sim;
    }

    // ---- Scanning --------------------------------------------------------------------------------------------------

    [Fact]
    public void NobodyIsScannedBeforeCustoms_SoTryingItSpoilsNothing()
    {
        GameSim sim = NewSim("covert");
        Take(sim, "scanner");
        Vector3 guard = sim.Figures.States[LairRun.Figure(sim.Level, "security.7")].Position;
        Scan(sim, "security.7", guard + new Vector3(-2f, 0f, 0f));
        Assert.Equal((0, 0f), (sim.WrongFaces, sim.Suspicion));
        Assert.Contains("CUSTOMS", sim.ScanPrompt.Text, StringComparison.Ordinal);
        Assert.NotEqual(ObjectiveState.Failed, sim.Mission.StateOf("clean"));

        // And after it the same guard is a wrong face like any other.
        sim = PastCustoms("covert");
        Scan(sim, "security.7", guard + new Vector3(-2f, 0f, 0f));
        Assert.Equal(1, sim.WrongFaces);
    }

    [Fact]
    public void EveryCourierShowsTheirFaceToTheRoom_AndTheBackOfAHeadIsNoFace()
    {
        GameSim sim = PastCustoms();
        FigureState body = sim.Figures.States[sim.WantedFigure(1)];
        Vector3 behind = body.Position + new Vector3(MathF.Sin(body.Yaw), 0f, MathF.Cos(body.Yaw)) * 1.5f;
        ScanFigure(sim, sim.WantedFigure(1), behind);
        Assert.False(sim.IsTagged(Airport.Couriers[1]));
        Assert.Contains("FACE", sim.ScanPrompt.Text, StringComparison.Ordinal);
        for (int i = 0; i < 3; i++)
        {
            ScanCourier(sim, i);
        }
    }

    [Fact]
    public void ACourierWhoHasSeenAGun_StandsWhereTheyAre_AndCanStillBeFound()
    {
        GameSim sim = NewSim();
        Idle(sim, 0.1f);
        foreach (int courier in (int[])[sim.WantedFigure(0), sim.WantedFigure(1), .. sim.Level.Def.Mission!.Hunt!.Wanted[2].Candidates.Select(id => LairRun.Figure(sim.Level, id))])
        {
            Person person = sim.People.PersonOf(courier)!;
            sim.People.Panic(sim.Figures.States[person.Figure].Position);
            Assert.Equal(PersonState.Calm, person.State);
        }
    }

    [Theory]
    [InlineData("agent", false)]
    [InlineData("secret", true)]
    public void ABagIsOnlyScanned_WhereSomebodyHasAskedForIt(string clearance, bool asked)
    {
        AirportWholeRun run = new(clearance, "near-perfect", 1u, frozen: true);
        Assert.True(run.Arrests());
        GameSim sim = run.Sim;
        Idle(sim, 8f);
        Take(sim, "scanner");
        PropDef bag = sim.Level.Def.Props.Single(prop => prop.Id == Airport.Bags[0]);
        sim.Player.Place(sim.Level, new Vector3(152f, Airport.FieldY, 43.6f), 0f);
        Vector3 to = Vector3.Normalize(((bag.Min + bag.Max) / 2f) with { Y = bag.Max.Y } - sim.ViewEye);
        sim.Player.TurnTowards(MathF.Atan2(-to.X, -to.Z), MathF.Asin(to.Y), 10f);
        Idle(sim, 0.1f);
        Assert.Equal(asked, sim.ScanPrompt.Text.Contains("BAG", StringComparison.Ordinal));
    }

    // ---- He draws ----------------------------------------------------------------------------------------------------

    /// <summary>He has a gun out and has shouted, and has not fired yet: the player opens the case then, or a good while after.</summary>
    [Theory]
    [InlineData(0.1f)]
    [InlineData(0.4f)]
    [InlineData(1.2f)]
    public void OpeningTheCaseAsHeDraws_IsNotTheEndOfIt(float reaction)
    {
        GameSim sim = PastCustoms();
        foreach (int which in (int[])[1, 0, 2])
        {
            ScanCourier(sim, which);
        }

        Take(sim, "suitcase");
        for (int i = 0; i < 60 * 120 && sim.WantedNow(2) != WantedStage.Spoken; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.Equal(WantedStage.Spoken, sim.WantedNow(2));
        Idle(sim, GameSim.DrawSeconds + reaction);
        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Special }, Step);
        Idle(sim, 8f);
        Assert.False(sim.PublicBroken);
        Assert.True(sim.RunnerLoose);
        Assert.True(sim.RunnerStop >= 0);
        Assert.Equal(MissionOutcome.Playing, sim.Mission.Outcome);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("public"));

        // And the key that opens it has been put on the screen, once.
        Assert.Single(sim.Messages, message => message.StartsWith("V OPENS THE CASE", StringComparison.Ordinal));
    }

    // ---- The door he bars, and the plane -------------------------------------------------------------------------------

    private static LairFighter Legs(GameSim sim) => new(sim, BotSkill.All.Single(one => one.Name == "average") with { Strafes = false }, 1u) { FightsWhen = () => false };

    /// <summary>Somebody who runs all the way after him and tags nothing meets the door, is told about the bags, and can't be shown an ending over them.</summary>
    [Theory]
    [InlineData("agent", 0f)]
    [InlineData("secret", 0f)]
    [InlineData("secret", 3f)]
    [InlineData("covert", 0f)]
    [InlineData("covert", 20f)]
    public void RunningPastTheBags_NeverPlaysTheEndingOverThem(string clearance, float waits)
    {
        AirportWholeRun run = new(clearance, "near-perfect", 1u, frozen: true);
        Assert.True(run.Arrests());
        GameSim sim = run.Sim;
        LairFighter legs = Legs(sim);
        legs.GoTo(94f, 42.6f, 10f);
        legs.Hold(waits, () => false);
        foreach ((float x, float z) in ((float, float)[])[(94f, 47f), (97f, 48f), (102f, 48f), (102f, 52.4f), (103.2f, 55f), (107f, 57.6f), (112.6f, 57f), (117.4f, 55f), (117.4f, 53f), (123f, 52.4f), (123f, 48f), (129f, 48f), (137.6f, 48f), (158f, 48.6f), (181.6f, 50f)])
        {
            Assert.True(legs.GoTo(x, z, 20f), $"stopped before {x}, {z}");
        }

        string told = clearance == "agent" ? "GIVE ME A MOMENT" : "THREE BAGS ARE TAGGED";
        for (int i = 0; i < 60 * 25; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        output.WriteLine($"{clearance}, waits {waits}: door held {sim.RunnerHoldsADoor}, runner stop {sim.RunnerStop}; {string.Join(" / ", sim.Messages)}");
        Assert.Contains(sim.Messages, message => message.Contains(told, StringComparison.Ordinal));
        Assert.Equal(clearance != "agent", sim.RunnerHoldsADoor);

        // Through it all the same, as somebody quick enough at the door might be: the plane waits until they have been back.
        if (clearance != "agent")
        {
            sim.Player.Place(sim.Level, new Vector3(215f, Airport.FieldY, 60f), MathF.PI);
            Idle(sim, 20f);
            Assert.False(sim.PlaneRolling);
            Assert.Contains(sim.Messages, message => message.Contains("TAG THEIR THREE BAGS", StringComparison.Ordinal));
            Assert.Equal(MissionOutcome.Playing, sim.Mission.Outcome);
        }
    }

    /// <summary>Stood still at the edge of the field for a while after it starts, and then run for: still caught, and the count was true.</summary>
    [Theory]
    [InlineData("agent", 10f)]
    [InlineData("secret", 8f)]
    [InlineData("covert", 6f)]
    public void ThePlaneIsStillCaught_BySomebodyWhoStoppedFirst(string clearance, float dawdles)
    {
        GameSim sim = OnTheField(clearance);
        Idle(sim, dawdles);
        Assert.True(sim.PlaneRolling);
        for (int i = 0; i < 60 * 90 && !sim.Boarded && !sim.PlaneMissed; i++)
        {
            Vector3 to = sim.RampFootNow - sim.Player.Position;
            float off = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - sim.Player.Yaw, MathF.Tau);
            sim.Step(new PlayerCommand(new Vector2(0f, 1f), Math.Clamp(off, -0.2f, 0.2f), 0f, CommandButtons.None), Step);
        }

        output.WriteLine($"{clearance}: stopped {dawdles} s, aboard {sim.Boarded}, foot at {sim.RampFootNow:0}");
        Assert.True(sim.Boarded);
    }

    /// <summary>The bags are settled by hand: it is the plane that is being looked at.</summary>
    private static GameSim OnTheField(string clearance)
    {
        AirportWholeRun run = new(clearance, "near-perfect", 1u, frozen: true);
        Assert.True(run.Arrests());
        GameSim sim = run.Sim;
        Idle(sim, 8f);
        if (clearance != "agent")
        {
            Take(sim, "scanner");
            foreach (string id in Airport.Bags)
            {
                int prop = sim.WantedBag(id);
                PropDef bag = sim.Level.Props[prop].Def;
                Vector3? beside = AirportFinder.StandByBag(sim, prop, new Vector3(150f, Airport.FieldY, 48f), sim.Level.RoomIndex(Airport.BagsWest));
                Assert.NotNull(beside);
                sim.Player.Place(sim.Level, beside.Value, 0f);
                for (int i = 0; i < 200 && !sim.IsTagged(id); i++)
                {
                    Vector3 to = Vector3.Normalize(((bag.Min + bag.Max) / 2f) with { Y = bag.Max.Y } - sim.ViewEye);
                    sim.Player.TurnTowards(MathF.Atan2(-to.X, -to.Z), MathF.Asin(to.Y), 10f);
                    sim.Step(i > 5 ? PlayerCommand.Idle with { Buttons = CommandButtons.Fire } : PlayerCommand.Idle, Step);
                }

                Assert.True(sim.IsTagged(id), id);
                Idle(sim, 0.2f);
            }
        }

        // Out of the bay, looking the way he went.
        sim.Player.Place(sim.Level, new Vector3(207f, Airport.FieldY, 50f), -160f * MathF.PI / 180f);
        Idle(sim, 0.1f);
        return sim;
    }

    [Fact]
    public void ThePlaneWaitsToBeSeen_ThoughNotForEver_AndIsHeardTickingOver()
    {
        AirportWholeRun run = new("agent", "near-perfect", 1u, frozen: true);
        Assert.Equal(0f, SoundDirector.PlaneNearness(run.Sim));
        Assert.True(run.Arrests());
        GameSim sim = run.Sim;
        Idle(sim, 8f);
        sim.Player.Place(sim.Level, new Vector3(207f, Airport.FieldY, 50f), 0f);
        Idle(sim, 4f);
        Assert.False(sim.PlaneRolling);
        Assert.True(SoundDirector.PlaneNearness(sim) > 0.05f);
        Assert.DoesNotContain(sim.Messages, message => message.Contains("COMMERCIAL AIRLINE", StringComparison.Ordinal));
        Idle(sim, 5f);
        Assert.True(sim.PlaneRolling);
        Idle(sim, 14f);
        Assert.Contains(sim.Messages, message => message.Contains("COMMERCIAL AIRLINE", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("agent", "average", 12)]
    [InlineData("secret", "good", 9)]
    [InlineData("covert", "near-perfect", 7)]
    public void SomebodyWhoStopsToFightOnTheField_StillCatchesIt(string clearance, string skill, int atLeast)
    {
        string[] ends = new string[24];
        Parallel.For(0, ends.Length, new ParallelOptions { MaxDegreeOfParallelism = 4 }, n => ends[n] = new AirportWholeRun(clearance, skill, (uint)n + 101u) { FightsOnTheField = true }.Play());
        int won = ends.Count(end => end.StartsWith("won", StringComparison.Ordinal)), missed = ends.Count(end => end.Contains("WITHOUT YOU", StringComparison.Ordinal));
        string all = $"{clearance}/{skill}: {won} won, {missed} missed it\n  {string.Join("\n  ", ends)}";
        output.WriteLine(all);
        Assert.Equal(0, missed);
        Assert.True(won >= atLeast, all);
    }

    /// <summary>Once he has fired nobody is a passenger any more, but a porter is still a porter (D-424).</summary>
    [Fact]
    public void HurtingAHandlerInTheChase_IsStillTheEndOfIt()
    {
        AirportWholeRun run = new("agent", "near-perfect", 1u, frozen: true);
        Assert.True(run.Arrests());
        GameSim sim = run.Sim;
        Idle(sim, 1f);
        int porter = LairRun.Figure(sim.Level, "handler.6");
        sim.Figures.Hurt(porter, 500f, sim.Seconds, sim.Events);
        Idle(sim, 10f);
        Assert.Equal(MissionOutcome.Failed, sim.Mission.Outcome);
        Assert.NotNull(sim.Mission.EndedBy);
    }

    // ---- What the screen says --------------------------------------------------------------------------------------------

    [Fact]
    public void CustomsCountsToAChance_AndThePlaneCountsDown()
    {
        GameSim sim = NewSim();
        sim.Player.Place(sim.Level, new Vector3(33f, 0f, 25.4f), 0f);
        Idle(sim, 0.5f);
        HudDirector hud = new();
        Assert.Equal(false, hud.Build(sim, Vector2.Zero, false).WaitingChance);
        for (int i = 0; i < 60 * 40 && sim.ScannerCount is not (true, _); i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.Equal(true, hud.Build(sim, Vector2.Zero, false).WaitingChance);
        HudState field = new HudDirector().Build(OnTheField("agent"), Vector2.Zero, false);
        Assert.NotNull(field.Waiting);
        Assert.Null(field.WaitingChance);
    }

    [Fact]
    public void ASubtitleSitsAboveWhateverIsWrittenAtTheLowerLeft()
    {
        HudState plain = new();
        int usual = HudRenderer.SubtitleRise(plain);
        Assert.Equal(HudRenderer.SubtitleRisePixels, usual);
        Assert.True(HudRenderer.SubtitleRise(plain with { Disguised = true }) > usual);
        Assert.True(HudRenderer.SubtitleRise(plain with { MissionFailed = true, Disguised = true }) > HudRenderer.SubtitleRise(plain with { Disguised = true }));
    }
}
