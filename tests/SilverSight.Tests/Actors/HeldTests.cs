using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Actors;

/// <summary>
/// Hostages with a name who go to safety by themselves (R41; <see cref="HeldDef"/>): when they set off, when
/// they count as safe, how many may be lost, and one captor over several of them.
/// </summary>
public sealed class HeldTests
{
    private static readonly PlayerCommand HoldUse = PlayerCommand.Idle with { Buttons = CommandButtons.Use };

    /// <summary>
    /// Two rooms with a door between. West: two people held side by side with one man over them, and the
    /// player beside the first. East: where they are safe, and another man if there is to be one.
    /// </summary>
    private static GameSim World(string difficulty = "secret", int[]? allowed = null, bool another = false, float awayMetres = 2.5f)
    {
        Level level = TwoHalls(new DoorDef(DoorKind.Slide, "door_metal"), b =>
        {
            HeldDef Named(string name) => new(name) { ClearFromY = 0f, AwayMetres = awayMetres, Says = name == "ALMA" ? "At last." : string.Empty, UntilFreedWears = name == "ALMA" ? "prisoner_hooded" : null };
            b.Prop("step", "west", new Vector3(3.8f, 0f, 3.2f), new Vector3(4.5f, 0.4f, 3.9f), "wood_dark");
            b.Guard("captor", "west", new Vector3(5f, 0f, 3f), 90f, new GuardDef());
            b.Held("alma", "west", new Vector3(3f, 0f, 3f), -90f, "crew_woman", "captor", Named("ALMA"));
            b.Held("bert", "west", new Vector3(3f, 0f, 6f), -90f, "crew", "captor", Named("BERT"));
            if (another)
            {
                b.Guard("other", "east", new Vector3(18f, 0f, 8f), 0f, new GuardDef(Dummy: true));
            }

            b.Mission = new MissionDef("Test")
            {
                SafeRooms = ["east"],
                Objectives =
                [
                    new ObjectiveDef("rescue", ObjectiveKind.Rescue, "Get them out") { Allowed = allowed ?? [] },
                    new ObjectiveDef("leave", ObjectiveKind.Escape, "Leave") { Targets = ["east"] },
                ],
            };
        });
        GameSim sim = new(level, new Vector3(4.1f, 0.4f, 3.5f), 90f * MathF.PI / 180f, difficulty: Difficulty.Find(difficulty), guardTuning: Quiet);
        sim.Guards.Frozen = true;
        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Holster }, Step);
        Run(sim, 0.5f);
        Clear(sim);
        return sim;
    }

    private static Person Who(GameSim sim, string id) => sim.People.All.Single(person => person.Def.Id == id);

    private static void Kill(GameSim sim, string id) => sim.Figures.Hurt(FigureNamed(sim, id), 1000f, sim.Seconds, sim.Events);

    private static int FigureNamed(GameSim sim, string id) => Enumerable.Range(0, sim.Level.Figures.Count).Single(i => sim.Level.Figures[i].Def.Id == id);

    private static void FreeAlma(GameSim sim)
    {
        Run(sim, People.FreeSeconds + 0.1f, HoldUse);
        sim.Step(PlayerCommand.Idle, Step);
        Assert.Equal(PersonState.Leaving, Who(sim, "alma").State);
    }

    [Fact]
    public void ABagOverTheHead_ComesOffWithTheRopes_AndNotBefore()
    {
        GameSim sim = World(another: true);
        FigureState alma = sim.Figures.States[FigureNamed(sim, "alma")];
        Assert.Equal("prisoner_hooded", alma.Wears);
        Assert.Null(sim.Figures.States[FigureNamed(sim, "bert")].Wears);
        Kill(sim, "captor");
        Run(sim, People.FreeSeconds * 0.6f, HoldUse);
        Assert.Equal("prisoner_hooded", alma.Wears);
        FreeAlma(sim);
        Assert.Null(alma.Wears);

        // It covers all of the head, and is worn on the same bones as what is under it.
        Outfit hood = Outfit.Find("prisoner_hooded");
        Assert.All((string?[])[hood.Face, hood.Head, hood.Nose], cloth => Assert.Equal("sack_hood", cloth));
        Assert.Same(Outfit.Prisoner.Skeleton, hood.Skeleton);
    }

    [Fact]
    public void Freed_TheyWaitForTheFloorToBeClear_ThenGoByThemselves_AndAreSafeByName()
    {
        GameSim sim = World(another: true);
        Kill(sim, "captor");
        FreeAlma(sim);
        Assert.Contains("ALMA FREED: CLEAR THE FLOOR AND THEY WILL GO UP", sim.Messages);
        Assert.Contains(sim.Guards.Spoken, line => line.Text == "At last.");
        Vector3 from = sim.Figures.States[FigureNamed(sim, "alma")].Position;
        Run(sim, 4f);
        Assert.Equal(from, sim.Figures.States[FigureNamed(sim, "alma")].Position);

        Kill(sim, "other");
        for (int i = 0; i < 1200 && Who(sim, "alma").State != PersonState.Safe; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.Equal(PersonState.Safe, Who(sim, "alma").State);
        Assert.Contains("ALMA IS SAFE: 1 OF 2", sim.Messages);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("rescue"));
    }

    [Fact]
    public void LeftBehind_AFreedOneIsCountedSafe_AfterAWhile_ButNobodyStillHeldIs()
    {
        // The player is a step up from them, and here a step counts as a floor away.
        GameSim sim = World(another: true, awayMetres: 0.3f);
        Kill(sim, "captor");
        FreeAlma(sim);
        float waited = RunUntil(sim, () => Who(sim, "alma").State == PersonState.Safe, 12f);
        Assert.InRange(waited, 4.5f, 5.5f);
        Assert.True(sim.Figures.States[FigureNamed(sim, "alma")].Absent);
        Assert.Equal(PersonState.Held, Who(sim, "bert").State);
        Assert.Equal(1, sim.People.HostagesSafe);
    }

    [Theory]
    [InlineData("agent", 1, true)]
    [InlineData("secret", 1, false)]
    public void SomeMayBeLost_ByClearance_AndTheScreenSaysWho(string difficulty, int lost, bool fine)
    {
        GameSim sim = World(difficulty, allowed: [lost, 0]);
        Kill(sim, "bert");
        Run(sim, 0.1f);
        Assert.Contains("BERT IS DEAD", sim.Messages);
        Assert.Equal(fine ? ObjectiveState.Open : ObjectiveState.Failed, sim.Mission.StateOf("rescue"));
        if (!fine)
        {
            Assert.EndsWith("BERT IS DEAD", sim.Mission.FailedBecause);
            return;
        }

        // Nobody alive is left behind: it is done when the other one is safe, and not before.
        Kill(sim, "captor");
        FreeAlma(sim);
        for (int i = 0; i < 1200 && Who(sim, "alma").State != PersonState.Safe; i++)
        {
            Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("rescue"));
            sim.Step(PlayerCommand.Idle, Step);
        }

        Run(sim, 0.1f);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("rescue"));
    }

    [Fact]
    public void OneCaptorOverTwo_TurnsOnOneOfThem_Once_AndFreeingTheOtherDoesNotCallHimOff()
    {
        GameSim sim = World();
        GuardState captor = sim.Guards.All[Who(sim, "alma").Captor];
        captor.HasSpotted = true;
        Run(sim, 0.1f);
        Assert.Contains("ALMA IS IN DANGER", sim.Messages);
        Assert.DoesNotContain("BERT IS IN DANGER", sim.Messages);
        Assert.True(captor.TurnedOnHostage);

        // Bert's going, by whatever hand, is nothing to do with who he is counting at.
        Kill(sim, "bert");
        Run(sim, 0.1f);
        Assert.True(captor.TurnedOnHostage);

        Run(sim, People.WarningSeconds);
        Assert.Equal(PersonState.Dead, Who(sim, "alma").State);
        Assert.False(captor.TurnedOnHostage);
    }
}
