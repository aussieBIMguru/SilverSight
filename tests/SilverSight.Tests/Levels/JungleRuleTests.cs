using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>
/// The rules JUNGLE added, each tried by itself: a gate only a blast opens, fighters on the player's side
/// who come in when it does and fight the camp's soldiers, and an end that is staged.
/// </summary>
public sealed class JungleRuleTests(ITestOutputHelper output)
{
    private const float Step = JungleTests.Step;

    private static int Prop(Level level, string id) => Enumerable.Range(0, level.Props.Count).First(i => level.Props[i].Def.Id == id);

    private static void BlowTheGate(GameSim sim) => sim.Explode(new Vector3(Jungle.CampWest + 0.6f, Jungle.CampY + 1.2f, 31f), 6f, 220f);

    [Fact]
    public void TheGate_StopsABody_AndBullets_UntilABlastTakesItAway()
    {
        Level level = JungleTests.Build();
        GameSim sim = JungleTests.Quiet(level, at: new Vector3(118f, Jungle.CampY, 30f), yaw: MathF.PI / 2f);
        JunglePlayTests.SendSoldiersAway(sim);
        JunglePlayTests.Player player = new(sim);
        int north = Prop(level, Jungle.GateLeaves[0]), south = Prop(level, Jungle.GateLeaves[1]);

        // A magazine into it from inside does nothing, and nobody walks through it.
        player.Face(Jungle.CampWest, 30f);
        JungleTests.Run(sim, 6f, buttons: CommandButtons.Fire);
        Assert.False(sim.State.PropGone[north]);
        Assert.False(new Support.WalkerBot(sim).WalkTo(108.2f, 30f, seconds: 6f));
        Assert.True(sim.Player.Position.X > Jungle.CampWest + Jungle.Stake);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("gate"));

        // A blast on it takes both leaves, for good, and then the way is open.
        player.Walk((125f, 32.6f));
        BlowTheGate(sim);
        JungleTests.Run(sim, 0.5f);
        Assert.True(sim.State.PropGone[north] && sim.State.PropGone[south]);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("gate"));
        player.Walk((108.2f, 31f));
    }

    [Fact]
    public void TheCommandos_AreNowhere_UntilTheGateGoes_ThenComeIn_AndGoForwardOnlyWhenThePlayerDoes()
    {
        Level level = JungleTests.Build();
        GameSim sim = JungleTests.Quiet(level, at: new Vector3(121.6f, Jungle.CampY, 34.6f));
        JunglePlayTests.SendSoldiersAway(sim);
        JunglePlayTests.Player player = new(sim);
        int[] commandos = [.. Jungle.Commandos.Select(id => JunglePlayTests.Figure(level, id))];
        JungleTests.Run(sim, 2f);
        Assert.All(commandos, figure => Assert.True(sim.Figures.States[figure].Absent));
        Assert.Equal(-1, sim.AllyLine);

        BlowTheGate(sim);
        JungleTests.Run(sim, 12f);
        Assert.Contains("THE GATE IS DOWN: THE COMMANDOS ARE COMING IN", sim.Messages);
        Assert.All(commandos, figure => Assert.False(sim.Figures.States[figure].Absent));
        Assert.Equal(6, sim.AlliesStanding);

        // The player has not gone on from just inside the gate: they hold the first line there.
        Assert.Equal(0, sim.AllyLine);
        Assert.All(commandos, figure => Assert.InRange(sim.Figures.States[figure].Position.X, Jungle.CampWest + 3f, 123f));

        // The player goes on across the parade ground, and they come up a line behind.
        player.Walk((124f, 32.6f), (131f, 32.4f));
        JungleTests.Run(sim, 10f);
        Assert.Equal(1, sim.AllyLine);
        Assert.All(commandos, figure => Assert.InRange(sim.Figures.States[figure].Position.X, 128f, 135f));
        Assert.Equal(0, sim.AllyShots);
        Assert.Equal(100f, sim.Vitals.Health);
    }

    [Fact]
    public void TheCommandos_AndTheSoldiers_FightEachOther_AndNobodyOnTheCommandosSideIsShotByThem()
    {
        // The player stays at the landing: whatever happens in the camp is between the two sides.
        Level level = JungleTests.Build();
        GameSim sim = Bays.NewSim(level, Jungle.Bay, Difficulty.SecretAgent);
        int[] scientists = [.. Jungle.Scientists.Select(id => JunglePlayTests.Figure(level, id))];
        int[] commandos = [.. Jungle.Commandos.Select(id => JunglePlayTests.Figure(level, id))];
        JungleTests.Run(sim, 1f);
        BlowTheGate(sim);
        JungleTests.Run(sim, 0.5f);

        // Whoever the blast itself took is the doing of whoever set it; nothing after that is.
        int byTheBlast = sim.Mission.Stats.Kills;
        JungleTests.Run(sim, 60f);

        int soldiersDown = sim.Guards.All.Count(guard => sim.Figures.States[guard.Figure].IsDown);
        int commandosHurt = commandos.Count(figure => sim.Figures.States[figure].Health < 100f);
        output.WriteLine($"After a minute: {sim.AllyShots} shots by the commandos, {soldiersDown} soldiers down, {commandosHurt} commandos hurt, {sim.AlliesStanding} standing.");
        Assert.True(sim.AllyShots > 10, $"The commandos fired {sim.AllyShots} times.");
        Assert.True(soldiersDown >= 3, $"Only {soldiersDown} soldiers went down.");
        Assert.True(commandosHurt >= 1, "No soldier hit a commando in a minute.");

        // What the commandos' rifles did is not the player's doing (a fuel drum their fire sets off is
        // counted as anyone's blast is), and none of it touched the player or the people in the cages.
        Assert.InRange(sim.Mission.Stats.Kills, byTheBlast, byTheBlast + 2);
        Assert.Equal(0, sim.Mission.Stats.CiviliansHarmed);
        Assert.Equal(100f, sim.Vitals.Health);
        Assert.All(scientists, figure => Assert.Equal(100f, sim.Figures.States[figure].Health));
    }

    [Fact]
    public void ACommando_HoldsHisFire_WithThePlayerInHisLine()
    {
        Level level = JungleTests.Build();
        GameSim sim = JungleTests.Quiet(level, at: new Vector3(124f, Jungle.CampY, 29.4f));
        int[] commandos = [.. Jungle.Commandos.Select(id => JunglePlayTests.Figure(level, id))];

        // One soldier, stood still east of the gate on the line of the second commando's place; one commando.
        int target = Enumerable.Range(0, sim.Guards.All.Count).First(i => sim.Guards.All[i].Id == "parade");
        foreach (GuardState guard in sim.Guards.All)
        {
            sim.Figures.States[guard.Figure].Absent = guard.Id != "parade";
        }

        sim.Figures.Place(sim.Guards.All[target].Figure, new Vector3(130f, Jungle.CampY, 29.4f), 0f, level.FindRoom(new Vector3(130f, Jungle.CampY + 0.5f, 29.4f)));
        BlowTheGate(sim);
        JungleTests.Run(sim, 0.2f);
        Assert.False(sim.Figures.States[sim.Guards.All[target].Figure].IsDown, "The blast reached the man the test needs standing.");
        for (int i = 0; i < commandos.Length; i++)
        {
            sim.Figures.States[commandos[i]].Absent = i != 1;
        }

        // The commando is stood on his place inside the gate; the player stands between him and the
        // soldier: he keeps his gun on the soldier and does not fire.
        sim.Figures.Place(commandos[1], new Vector3(118f, Jungle.CampY, 29.4f), -MathF.PI / 2f, level.FindRoom(new Vector3(118f, Jungle.CampY + 0.5f, 29.4f)));
        JungleTests.Run(sim, 8f);
        Assert.Equal(118f, sim.Figures.States[commandos[1]].Position.X, 1.2f);

        // Every round he aimed true was held: the soldier has not a mark on him, nor the player. (The
        // rounds he let go were ones thrown wide of both: at eight seconds, about nine shots, four of
        // them aimed, the soldier would otherwise be down.)
        Assert.Equal(sim.Guards.Tuning.HealthScale * 100f, sim.Figures.States[sim.Guards.All[target].Figure].Health);
        Assert.Equal(100f, sim.Vitals.Health);

        // The player steps out of the lane, and he does: and what it does to the soldier is not the player's doing.
        int before = sim.Mission.Stats.Kills, fired = sim.AllyShots;
        float whole = sim.Figures.States[sim.Guards.All[target].Figure].Health;
        new JunglePlayTests.Player(sim).Walk((124f, 35f));
        JungleTests.Run(sim, 30f, () => sim.Figures.States[sim.Guards.All[target].Figure].Health < whole);
        Assert.True(sim.AllyShots > fired);
        Assert.True(sim.Figures.States[sim.Guards.All[target].Figure].Health < whole, $"He fired {sim.AllyShots - fired} times more and never hit the soldier.");
        Assert.Equal(before, sim.Mission.Stats.Kills);
        Assert.Equal(100f, sim.Vitals.Health);
    }

    [Fact]
    public void TheEnd_IsStaged_TheSoldiersGiveUp_TheGunsComeRound_NothingThePlayerPressesDoesAnything_AndNobodyFires()
    {
        Level level = JungleTests.Build();
        GameSim sim = Bays.NewSim(level, Jungle.Bay, Difficulty.Agent);
        sim.Guards.Frozen = true;
        sim.Devices.Paused = true;

        // Stood in the command hut with the plans in reach; the gate goes.
        sim.Player.Place(level, new Vector3(125.8f, Jungle.CampY, 16.6f), 0f);
        JungleTests.Run(sim, 0.2f);
        BlowTheGate(sim);
        JungleTests.Run(sim, 0.5f);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("camp"));
        Assert.False(sim.FinaleBegun);
        new JunglePlayTests.Player(sim).Walk((126f, 14.75f));
        JungleTests.Run(sim, 2f, () => sim.Mission.StateOf("plans") == ObjectiveState.Done);
        Assert.True(sim.Mission.OnlyFinaleLeft);

        // Quiet for a few seconds, and it begins: everyone left standing has his hands up.
        JungleTests.Run(sim, 8f, () => sim.FinaleBegun);
        Assert.True(sim.FinaleBegun);
        Assert.Contains("THE CAMP HAS FALLEN", sim.Messages);
        Assert.DoesNotContain(sim.Guards.All, guard => sim.Figures.States[guard.Figure].Solid && guard.Mind is not (GuardMind.HandsUp or GuardMind.Reserve));
        Assert.False(sim.FinaleHolds);

        // The commandos come up to the player, wherever they were, and the moment waits for the first of
        // them (Gavin, 25 Dec 2026: "ideally at least one commando comes up to you before you get
        // captured and you face them, as otherwise you just cant see why the mission ends that way").
        int Figure(string id) => Enumerable.Range(0, level.Figures.Count).First(i => level.Figures[i].Def.Id == id);
        float NearestCommando() => Jungle.Commandos.Select(Figure).Where(figure => sim.Figures.States[figure].Solid)
            .Min(figure => Vector3.Distance(sim.Figures.States[figure].Position, sim.Player.Position));
        float far = NearestCommando();
        Assert.True(far > 6f, $"A commando was already beside the player: {far:0.0} m.");
        Assert.False(sim.FinaleMet);
        JungleTests.Run(sim, 40f, () => sim.FinaleMet);
        Assert.True(sim.FinaleMet);
        Assert.False(sim.FinaleHolds);
        FinaleDef finale = level.Def.Mission!.Finale!;
        Assert.True(NearestCommando() < finale.MeetMetres, $"The end went on with the nearest commando {NearestCommando():0.0} m off.");
        output.WriteLine($"The nearest commando was {far:0.0} m off as the camp fell, and reached the player {sim.Seconds:0.0} s into the test.");

        // Then the player can do nothing, the line is said, and it ends as a mission done.
        JungleTests.Run(sim, 6f, () => sim.FinaleHolds);
        Assert.True(sim.FinaleHolds);
        Vector3 stood = sim.Player.Position;
        int shots = sim.AllyShots;
        for (int i = 0; i < 600 && sim.Mission.Outcome == MissionOutcome.Playing; i++)
        {
            sim.Step(new PlayerCommand(new Vector2(0f, 1f), 0.1f, 0f, CommandButtons.Fire), Step);
        }

        // Turned to face him, whatever was pressed: he is in the middle of the view, with his gun on you.
        int near = Jungle.Commandos.Select(Figure).Where(figure => sim.Figures.States[figure].Solid)
            .MinBy(figure => Vector3.Distance(sim.Figures.States[figure].Position, sim.Player.Position));
        Vector3 toHim = sim.Figures.States[near].Position - sim.Player.Position;
        float off = MathF.Abs(MathF.IEEERemainder(MathF.Atan2(-toHim.X, -toHim.Z) - sim.Player.Yaw, MathF.Tau)) * 180f / MathF.PI;
        Assert.True(off < 12f, $"The player ends looking {off:0}° away from the nearest commando.");
        Vector3 toPlayer = -toHim;
        float his = MathF.Abs(MathF.IEEERemainder(MathF.Atan2(-toPlayer.X, -toPlayer.Z) - sim.Figures.States[near].Yaw, MathF.Tau)) * 180f / MathF.PI;
        Assert.True(his < 20f, $"The nearest commando ends facing {his:0}° away from the player.");

        Assert.Equal(stood, sim.Player.Position);
        Assert.Contains(Mission.RadioPrefix + "I'M SORRY, SPARROW. IT HAS TO BE SOMEBODY.", sim.Messages);
        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("camp"));
        Assert.Equal(shots, sim.AllyShots);
        Assert.Equal(100f, sim.Vitals.Health);
        output.WriteLine($"From the plans to the end: {sim.FinaleSeconds:0.0} s of the staged moment.");
    }

    [Fact]
    public void WithSomethingFailed_TheEndNeverBegins()
    {
        // A scientist dead on a clearance that asks for them: the mission cannot be completed, and is not ended for you.
        Level level = JungleTests.Build();
        GameSim sim = JungleTests.Quiet(level, "secret", new Vector3(126f, Jungle.CampY, 14.75f));
        JunglePlayTests.SendSoldiersAway(sim);
        sim.Figures.Hurt(JunglePlayTests.Figure(level, Jungle.Scientists[0]), 1000f, 0d, null);
        BlowTheGate(sim);
        JungleTests.Run(sim, 20f);
        Assert.Equal(ObjectiveState.Failed, sim.Mission.StateOf("scientists"));
        Assert.False(sim.Mission.OnlyFinaleLeft);
        Assert.False(sim.FinaleBegun);
        Assert.Equal(MissionOutcome.Playing, sim.Mission.Outcome);
    }
}
