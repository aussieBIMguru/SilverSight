using System.Numerics;
using SilverSight.Game.Design;
using SilverSight.Sim.Design;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Design;

/// <summary>
/// The designer and the mission (R12 P4): objectives added, changed, moved and removed as steps of history,
/// and the checker saying in words what is wrong with a mission's data.
/// </summary>
public sealed class MissionEditTests
{
    /// <summary>The designer's example, which has rooms, a guard, a card and a locked vault but no mission.</summary>
    private static LevelDef Example() => ExampleLevel.Build();

    private static LevelDef Done(Edit edit)
    {
        Assert.True(edit.Ok, edit.Problem);
        return edit.Level;
    }

    private static string[] Errors(LevelDef level) =>
        [.. LevelCheck.Problems(level).Where(problem => problem.Severity == CheckSeverity.Error).Select(problem => problem.Text)];

    private static string[] Warnings(LevelDef level) =>
        [.. LevelCheck.Problems(level).Where(problem => problem.Severity == CheckSeverity.Warning).Select(problem => problem.Text)];

    [Fact]
    public void TheFirstObjective_StartsAMission_AndEachIsGivenItsOwnName()
    {
        LevelDef level = Example();
        Assert.Null(level.Mission);

        Edit first = LevelEdit.AddObjective(level, new ObjectiveDef(string.Empty, ObjectiveKind.Reach, "Get into the vault") { Targets = ["vault"] });
        level = Done(first);
        Assert.Equal(["objective.1"], first.Made!);
        Assert.Equal("example", level.Mission!.Title);

        level = Done(LevelEdit.AddObjective(level, new ObjectiveDef(string.Empty, ObjectiveKind.Escape, "Leave by the yard") { Targets = ["yard"] }));
        Assert.Equal(["objective.1", "objective.2"], level.Mission!.Objectives.Select(objective => objective.Id));

        Assert.False(LevelEdit.AddObjective(level, new ObjectiveDef("objective.1", ObjectiveKind.Reach, "Again")).Ok);
        Assert.Empty(Errors(level));
        Assert.Empty(Warnings(level));
    }

    [Fact]
    public void AnObjective_IsChangedMovedAndRemoved_AndWhatReferredToItLetsGo()
    {
        LevelDef level = Example();
        level = Done(LevelEdit.AddObjective(level, new ObjectiveDef("in", ObjectiveKind.Reach, "Get into the vault") { Targets = ["vault"] }));
        level = Done(LevelEdit.AddObjective(level, new ObjectiveDef("quiet", ObjectiveKind.Avoid, "No alarm before the vault") { Rule = AvoidRule.Alarm, Until = "in" }));
        level = Done(LevelEdit.AddObjective(level, new ObjectiveDef("out", ObjectiveKind.Escape, "Leave") { Targets = ["yard"], After = "in" }));

        level = Done(LevelEdit.ChangeObjective(level, "in", objective => objective with { Text = "Open the vault", Id = "renamed" }));
        Assert.Equal("Open the vault", level.Mission!.Objectives[0].Text);
        Assert.Equal("in", level.Mission.Objectives[0].Id);

        level = Done(LevelEdit.MoveObjective(level, "out", -1));
        Assert.Equal(["in", "out", "quiet"], level.Mission!.Objectives.Select(objective => objective.Id));
        Assert.False(LevelEdit.MoveObjective(level, "in", -1).Ok);
        Assert.False(LevelEdit.MoveObjective(level, "nobody", 1).Ok);

        level = Done(LevelEdit.RemoveObjective(level, "in"));
        Assert.Equal(["out", "quiet"], level.Mission!.Objectives.Select(objective => objective.Id));
        Assert.All(level.Mission.Objectives, objective => Assert.True(objective.After is null && objective.Until is null));
        Assert.False(LevelEdit.RemoveObjective(level, "in").Ok);

        Assert.Null(Done(LevelEdit.SetMission(level, null)).Mission);
    }

    [Fact]
    public void AMissionIsAStepOfHistoryLikeAnyOther_AndIsSavedWithTheLevel()
    {
        LevelDocument document = new(Example(), "example");
        LevelDef before = document.Level;

        Assert.True(document.Apply("Add objective", LevelEdit.AddObjective(document.Level, new ObjectiveDef(string.Empty, ObjectiveKind.Escape, "Leave") { Targets = ["yard"] })));
        Assert.True(document.Dirty);
        LevelDef read = LevelJson.Read(LevelJson.Write(document.Level), [])!;
        Assert.Equal("Leave", read.Mission!.Objectives.Single().Text);
        Assert.Equal(["yard"], read.Mission.Objectives.Single().Targets);

        document.Undo();
        Assert.Same(before, document.Level);
    }

    [Fact]
    public void TheChecker_SaysWhatIsWrongWithAMission_InWords()
    {
        LevelDef level = Example();
        level = Done(LevelEdit.AddObjective(level, new ObjectiveDef("attic", ObjectiveKind.Reach, "Reach the attic") { Targets = ["attic"] }));
        level = Done(LevelEdit.AddObjective(level, new ObjectiveDef("nothing", ObjectiveKind.Destroy, "Destroy it")));
        level = Done(LevelEdit.AddObjective(level, new ObjectiveDef("crew", ObjectiveKind.Rescue, "Free them")));
        level = Done(LevelEdit.AddObjective(level, new ObjectiveDef("rule", ObjectiveKind.Avoid, "Quietly") { Until = "never" }));

        string[] errors = Errors(level);
        Assert.Contains(errors, text => text.Contains("'attic'", StringComparison.Ordinal));
        Assert.Contains(errors, text => text.Contains("'nothing' isn't about anything", StringComparison.Ordinal));
        Assert.Contains(errors, text => text.Contains("there are none", StringComparison.Ordinal));
        Assert.Contains(errors, text => text.Contains("lasts until 'never'", StringComparison.Ordinal));
        Assert.Contains(Warnings(level), text => text.Contains("no way out", StringComparison.Ordinal));
        Assert.False(LevelCheck.Playable(level));
    }

    [Fact]
    public void TheChecker_KnowsAboutPeople_AHostagesCaptorMustBeAGuard_AndALookMustExist()
    {
        LevelDef level = Example();
        string guard = level.Figures.Single().Id;
        level = Done(LevelEdit.AddFigure(level, new FigureDef(string.Empty, string.Empty, new Vector3(2f, 0f, 2f), 0f, "held", "crew") { Role = FigureRole.Hostage, Captor = guard }));
        Assert.Empty(Errors(level));
        Assert.Contains(Warnings(level), text => text.Contains("hostages but no way out", StringComparison.Ordinal));

        string hostage = level.Figures[^1].Id;
        LevelDef wrongCaptor = Done(LevelEdit.ChangeFigure(level, hostage, figure => figure with { Captor = "the butler" }));
        Assert.Contains(Errors(wrongCaptor), text => text.Contains("'the butler'", StringComparison.Ordinal));

        LevelDef wrongLook = Done(LevelEdit.ChangeFigure(level, hostage, figure => figure with { Outfit = "tuxedo" }));
        Assert.Contains(Warnings(wrongLook), text => text.Contains("'tuxedo'", StringComparison.Ordinal));
    }

    [Fact]
    public void TheRigsOwnMission_PassesItsOwnChecker()
    {
        LevelDef rig = HalcyonRig.Build(out _, RigGuards.All);

        Assert.Empty(Errors(rig));
        Assert.DoesNotContain(Warnings(rig), text => text.Contains("way out", StringComparison.Ordinal) || text.Contains("outfit", StringComparison.Ordinal));
    }
}
