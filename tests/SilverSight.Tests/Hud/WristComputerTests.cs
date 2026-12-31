using System.Numerics;
using SilverSight.Game.Hud;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Hud;

/// <summary>The wrist computer and the results page (R12 P3): what each page says, from a sim.</summary>
public sealed class WristComputerTests
{
    private static GameSim World(bool mission = true)
    {
        Level level = TwoHalls(new DoorDef(DoorKind.Slide, "door_metal"), b =>
        {
            b.Item("card", "west", new Vector3(8f, 0f, 8f), ItemKind.Card, CardLevel.Blue);
            b.Person("hostage", "west", new Vector3(3f, 0f, 3f), 0f, "crew", FigureRole.Hostage);
            b.Mission = !mission ? null : new MissionDef("The Gatehouse")
            {
                Briefing = ["Get the card from the west room and take it out through the east door before the guard changes at midnight.", "Hurt nobody."],
                TargetSeconds = 90f,
                Objectives =
                [
                    new ObjectiveDef("card", ObjectiveKind.Collect, "Find the blue card") { Targets = ["card"] },
                    new ObjectiveDef("quiet", ObjectiveKind.Avoid, "Raise no alarm") { Rule = AvoidRule.Alarm },
                    new ObjectiveDef("back", ObjectiveKind.Reach, "Come back for the hostage, who is in the far corner of the west room") { Targets = ["west"], After = "card" },
                    new ObjectiveDef("leave", ObjectiveKind.Escape, "Leave by the east door") { Targets = ["east"] },
                ],
            };
        });
        GameSim sim = new(level, new Vector3(4f, 0f, 5f), 0f, difficulty: Difficulty.Agent);
        sim.Guards.Frozen = true;
        return sim;
    }

    private static WristComputer Opened(GameSim sim)
    {
        WristComputer wrist = new(new PauseMenu("agent", night: false));
        wrist.Open(sim);
        return wrist;
    }

    [Fact]
    public void ItOpensOnTheObjectives_ListsWhatIsGiven_AndHidesWhatWaits()
    {
        GameSim sim = World();
        Run(sim, 0.5f);
        WristComputer wrist = Opened(sim);

        Assert.Equal(WristPage.Objectives, wrist.Page);
        Assert.Equal("THE GATEHOUSE", wrist.Title);
        Assert.Equal(-1, wrist.Selected);
        Assert.Equal("( ) FIND THE BLUE CARD", wrist.Lines[0]);
        Assert.Equal("( ) RAISE NO ALARM", wrist.Lines[1]);
        Assert.Equal("( ) LEAVE BY THE EAST DOOR", wrist.Lines[2]);
        Assert.DoesNotContain(wrist.Lines, line => line.Contains("HOSTAGE", StringComparison.Ordinal));
        Assert.Equal("2 TO DO.   AGENT", wrist.Lines[^1]);
    }

    [Fact]
    public void DoneAndFailedAreMarked_ALongOneIsWrapped_AndAFailureIsSaidPlainly()
    {
        GameSim sim = World();
        sim.Devices.Give(ItemKind.Card, CardLevel.Blue);
        Run(sim, Step);
        new SilverSight.Tests.Support.WalkerBot(sim).WalkTo(8f, 8f);
        sim.Guards.RaiseAlarmAt(new Vector3(20f, 0f, 5f), sim.Level.RoomIndex("east"), sim.Events);
        Run(sim, 3 * Step);
        WristComputer wrist = Opened(sim);

        Assert.Contains("(+) FIND THE BLUE CARD", wrist.Lines);
        Assert.Contains("(X) RAISE NO ALARM", wrist.Lines);

        // The one that waited is given, done at once (the player is in the west), and too long for one line.
        int at = wrist.Lines.ToList().FindIndex(line => line.StartsWith("(+) COME BACK", StringComparison.Ordinal));
        Assert.True(at >= 0);
        Assert.StartsWith("    ", wrist.Lines[at + 1], StringComparison.Ordinal);

        // Its later rows are coloured as its first is (Gavin, 1 Jan 2027), and nothing else is.
        Assert.Equal('+', WristComputer.StandingOf(wrist.Lines, at));
        Assert.Equal('+', WristComputer.StandingOf(wrist.Lines, at + 1));
        Assert.Equal('X', WristComputer.StandingOf(wrist.Lines, wrist.Lines.ToList().IndexOf("(X) RAISE NO ALARM")));
        Assert.Equal(' ', WristComputer.StandingOf(wrist.Lines, wrist.Lines.ToList().IndexOf("( ) LEAVE BY THE EAST DOOR")));
        Assert.Equal(' ', WristComputer.StandingOf(wrist.Lines, wrist.Lines.Count - 1));
        Assert.All(wrist.Lines, line => Assert.True(line.Length <= WristComputer.LineWidth, line));
        Assert.Equal("THE MISSION HAS FAILED. START AGAIN.", wrist.Lines[^1]);
    }

    [Fact]
    public void ThePagesTurnRoundBothWays_AndEachSaysItsPiece()
    {
        GameSim sim = World();
        Run(sim, 61f);
        WristComputer wrist = Opened(sim);

        wrist.Turn(1, sim);
        Assert.Equal(WristPage.Briefing, wrist.Page);
        Assert.StartsWith("GET THE CARD FROM THE WEST ROOM", wrist.Lines[0], StringComparison.Ordinal);
        Assert.Contains("HURT NOBODY.", wrist.Lines);
        Assert.All(wrist.Lines, line => Assert.True(line.Length <= WristComputer.LineWidth, line));

        wrist.Turn(1, sim);
        Assert.Equal(WristPage.Kit, wrist.Page);
        Assert.Equal(["NOTHING BUT YOUR GUNS."], wrist.Lines);
        sim.Devices.Give(ItemKind.Decoder);
        wrist.Write(sim);
        Assert.Contains(wrist.Lines, line => line.Contains("DECODER", StringComparison.Ordinal));

        wrist.Turn(1, sim);
        Assert.Equal(WristPage.Status, wrist.Page);
        Assert.Contains("HEALTH          100", wrist.Lines);
        Assert.Contains("TIME            1:01", wrist.Lines);
        Assert.Contains("HOSTAGES SAFE   0 OF 1", wrist.Lines);
        Assert.Contains("DIFFICULTY      AGENT", wrist.Lines);

        wrist.Turn(1, sim);
        Assert.Equal(WristPage.Menu, wrist.Page);
        Assert.Equal("RESUME", wrist.Lines[0]);
        Assert.Equal(0, wrist.Selected);
        wrist.Move(1, sim);
        Assert.Equal(new PauseChoice(PauseAction.Restart), wrist.Choose());

        wrist.Turn(1, sim);
        Assert.Equal(WristPage.Objectives, wrist.Page);
        wrist.Turn(-1, sim);
        Assert.Equal(WristPage.Menu, wrist.Page);

        // Off the menu, Enter only goes back to the game, and Move picks nothing.
        wrist.Turn(-1, sim);
        wrist.Move(1, sim);
        Assert.Equal(new PauseChoice(PauseAction.Resume), wrist.Choose());
        Assert.All(Enum.GetValues<WristPage>(), page => Assert.True((int)page < WristComputer.Tabs.Count));
    }

    [Fact]
    public void WithNothingToDo_ItOpensOnTheMenu_AndThePagesSaySo()
    {
        GameSim sim = World(mission: false);
        WristComputer wrist = Opened(sim);

        Assert.Equal(WristPage.Menu, wrist.Page);
        wrist.Turn(1, sim);
        Assert.Equal(["NOTHING TO DO HERE BUT LOOK ROUND."], wrist.Lines);
        wrist.Turn(1, sim);
        Assert.Equal(["NO BRIEFING FOR THIS PLACE."], wrist.Lines);
    }

    [Fact]
    public void EveryPage_FitsTheScreen_AndUsesOnlyLettersTheFontHas()
    {
        GameSim sim = World();
        WristComputer wrist = Opened(sim);
        const string known = " 0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ:.,-+/%()=>?!'";
        foreach (WristPage _ in Enum.GetValues<WristPage>())
        {
            Assert.True(wrist.Lines.Count <= WristComputer.ScreenRows);
            Assert.All(wrist.Lines, line => Assert.All(line, letter => Assert.Contains(letter, known)));
            wrist.Turn(1, sim);
        }

        Assert.All(MissionReport.Lines(sim), line => Assert.All(line, letter => Assert.Contains(letter, known)));
    }

    [Fact]
    public void TheResults_GiveTheCount_AndRemarkOnWhatWasDoneWell()
    {
        GameSim sim = World();
        Run(sim, 42f);
        List<string> clean = MissionReport.Lines(sim);

        Assert.Contains("DIFFICULTY      AGENT", clean);
        Assert.Contains("TIME            0:42   TO BEAT 1:30", clean);
        Assert.Contains("ACCURACY        NO SHOT FIRED", clean);
        Assert.Contains("HOSTAGES SAFE   0 OF 1", clean);
        Assert.Contains("NOBODY KILLED.", clean);
        Assert.Contains("NEVER SEEN.", clean);
        Assert.Contains("TARGET TIME BEATEN.", clean);

        // Late, loud and bloody: none of the remarks.
        sim.Guards.RaiseAlarmAt(new Vector3(20f, 0f, 5f), sim.Level.RoomIndex("east"), sim.Events);
        sim.Figures.Hurt(0, 1000f, sim.Seconds, sim.Events);
        Run(sim, 60f);
        List<string> rough = MissionReport.Lines(sim);
        Assert.Contains("KILLS           1", rough);
        Assert.Contains("ALARMS          1", rough);
        Assert.DoesNotContain(rough, line => line.EndsWith('.'));
    }

    [Fact]
    public void TheReport_FitsItsForm_WithTheHitsAsFigures()
    {
        // Gavin, 28 Dec 2026: the hits, in words, ran off the paper. The form has 224 pixels between its margins.
        const int form = 224;
        GameSim sim = World();
        Run(sim, 900f);
        List<string> lines = MissionReport.Lines(sim);
        Assert.Single(lines, line => line.StartsWith(MissionReport.HitsLabel, StringComparison.Ordinal));
        Assert.All(lines.Where(line => !line.StartsWith(MissionReport.HitsLabel, StringComparison.Ordinal)), line => Assert.True(SilverSight.Engine.Rendering.HudCanvas.TextWidth(line.Length) <= form, line));
        Assert.True(SilverSight.Game.Screens.PaperScreens.ReportValueAt + SilverSight.Game.Screens.HitFigures.Width(new(999, 999, 999)) <= form);
        int figures = lines.TakeWhile(line => line.Length > 0).Count() - 1 + SilverSight.Game.Screens.HitFigures.Rows;
        Assert.True(figures <= SilverSight.Game.Screens.PaperScreens.ReportFigureRows, $"{figures} rows.");
    }

    [Theory]
    [InlineData(HudScreen.Wrist)]
    [InlineData(HudScreen.Results)]
    public void EachNewPanel_HasAMadeUpStateForItsPicture(HudScreen screen)
    {
        HudState state = HudState.DemoOf(screen);

        Assert.Equal(screen, state.Screen);
        Assert.NotNull(state.ScreenLines);
        Assert.NotNull(state.ScreenTitle);
    }
}
