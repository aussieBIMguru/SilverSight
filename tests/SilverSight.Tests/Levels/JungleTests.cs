using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Design;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>
/// JUNGLE (R24): the level is sound and is what was settled with Gavin: three gullies up a river, a
/// camp behind a palisade with a drain and a wicket at its back, a gate only a charge opens, six
/// commandos who come through it, and an end that is staged.
/// </summary>
public sealed class JungleTests(ITestOutputHelper output)
{
    internal const float Step = 1f / 60f;

    internal static Level Build() => Bays.BuildRig(Jungle.Bay, RigTime.Night, -1, []);

    /// <summary>A sim in which nobody senses or walks: for trying the place itself.</summary>
    internal static GameSim Quiet(Level level, string difficulty = "agent", Vector3? at = null, float yaw = 0f)
    {
        GameSim sim = at is Vector3 where
            ? Bays.NewSimAt(level, Jungle.Bay, Difficulty.Find(difficulty), where, yaw)
            : Bays.NewSim(level, Jungle.Bay, Difficulty.Find(difficulty));
        sim.Guards.Frozen = true;
        sim.Devices.Paused = true;
        return sim;
    }

    internal static void Run(GameSim sim, float seconds, Func<bool>? until = null, CommandButtons buttons = CommandButtons.None)
    {
        for (int i = 0; i < seconds * 60f && until?.Invoke() != true; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = buttons }, Step);
        }
    }

    [Fact]
    public void TheLevel_Builds_WithNoTrouble_AndPassesTheChecker()
    {
        LevelDef def = Jungle.Build(out IReadOnlyList<string> problems);
        foreach (string problem in problems)
        {
            output.WriteLine(problem);
        }

        Assert.Empty(problems);
        Level level = Level.Build(def);
        foreach (string problem in level.Problems)
        {
            output.WriteLine(problem);
        }

        Assert.Empty(level.Problems);
        List<CheckProblem> found = LevelCheck.Problems(def);
        foreach (CheckProblem problem in found)
        {
            output.WriteLine($"{problem.Severity}: {problem.Text}");
        }

        Assert.DoesNotContain(found, problem => problem.Severity == CheckSeverity.Error);
        Assert.Empty(SilverSight.Sim.Gear.LockCheck.Problems(level, Jungle.StartPad));
        GameSim sim = Bays.NewSim(level, Jungle.Bay, Difficulty.CovertAgent);
        Assert.Empty(sim.Mission.Problems);
        output.WriteLine($"{def.Rooms.Count} rooms, {def.Portals.Count} portals, {def.Props.Count} props, {def.Figures.Count} figures.");
    }

    [Fact]
    public void EverySoldier_WalksHisWholeRound_AndNobodySeesThePlayerOnTheLanding()
    {
        // Live, for four minutes, with the player stood where the mission starts.
        Level level = Build();
        GameSim sim = Bays.NewSim(level, Jungle.Bay, Difficulty.SecretAgent);
        IReadOnlyList<GuardState> guards = sim.Guards.All;
        Dictionary<(int Guard, int Post), float> nearest = [];
        for (int step = 0; step < 240 * 60; step++)
        {
            sim.Step(PlayerCommand.Idle, Step);
            for (int g = 0; g < guards.Count && step % 6 == 0; g++)
            {
                string[] route = guards[g].Def.Route ?? [];
                for (int post = 0; post < route.Length; post++)
                {
                    Vector3 at = level.FindPad(route[post])!.Position;
                    float distance = Vector3.Distance(at, sim.Figures.States[guards[g].Figure].Position);
                    nearest[(g, post)] = MathF.Min(distance, nearest.GetValueOrDefault((g, post), float.MaxValue));
                }
            }
        }

        foreach (((int guard, int post), float distance) in nearest)
        {
            Assert.True(distance < 1.6f, $"'{guards[guard].Id}' never came within {distance:0.0} m of his post '{guards[guard].Def.Route![post]}'.");
        }

        Assert.False(sim.Mission.Stats.Seen);
        Assert.False(sim.Guards.AlarmOn);
        Assert.Equal(100f, sim.Vitals.Health);
    }

    [Fact]
    public void TheMist_ShortensSight_TheChiefHasTheRadio_AndTheLevelHasItsOwnTheme()
    {
        Level level = Build();
        GameSim sim = Bays.NewSim(level, Jungle.Bay, Difficulty.SecretAgent);
        Assert.Equal(Jungle.MistSightMetres, sim.Guards.Tuning.SightMetres);
        Assert.Equal(SilverSight.Game.Audio.Voices.ChiefRadio, level.Def.Mission!.RadioVoice);
        Assert.Equal((SilverSight.Game.Audio.Music.JungleCalm, SilverSight.Game.Audio.Music.JungleTense), SilverSight.Game.Audio.Music.ThemeOf(Jungle.Bay));

        // Every line the radio says here, and the last one, has a clip in her voice.
        IReadOnlyList<SilverSight.Game.Audio.VoiceLine> clips = SilverSight.Game.Audio.Voices.AllLines();
        foreach (string line in level.Def.Mission.Objectives.Select(objective => objective.Radio).Append(level.Def.Mission.Finale!.Line).OfType<string>())
        {
            Assert.Contains(clips, clip => clip.Voice == SilverSight.Game.Audio.Voices.ChiefRadio && clip.Text == line);
        }

        // Six commandos, three scientists, four charges, and what the story's page is found by.
        Assert.Equal(6, level.Def.Figures.Count(figure => figure.Role == FigureRole.Ally));
        Assert.Equal(3, level.Def.Figures.Count(figure => figure.Role == FigureRole.Hostage));
        Assert.Equal(Jungle.ChargesIssued, sim.Devices.Charges);
        Assert.Contains(level.Def.Items, item => item.Id == SilverSight.Sim.Story.StoryBook.EvidenceItem(8) && item.Kind == ItemKind.Quest);
        Assert.DoesNotContain(BadgeKind.NeverSeen, Badges.OnOffer(level.Def));
    }

    [Fact]
    public void TheGenerator_PowersTheTowerLights_AndABlastOrTheBreakerPutsThemOut()
    {
        Level level = Build();
        int[] lights = [.. Jungle.TowerLights.Select(id => Enumerable.Range(0, level.MovingLights.Count).First(i => level.MovingLights[i].Def.Id == id))];
        GameSim sim = Quiet(level, at: new Vector3(131f, Jungle.CampY, 50f));
        Run(sim, 0.5f);
        Assert.All(lights, light => Assert.False(sim.State.MovingLightOff[light]));
        sim.Explode(new Vector3(119f, Jungle.CampY + 0.9f, 46.6f), 4f, 200f);
        Run(sim, 0.5f);
        Assert.All(lights, light => Assert.True(sim.State.MovingLightOff[light]));
    }

    [Fact]
    public void APartyComesDownTheRiver_WhenThePlayerIsWellUpTheLowerGully_AndClosesOnThem()
    {
        // Live. Nobody of the party is anywhere until the player is in the lower gully.
        Level level = Build();
        int[] party = [.. Enumerable.Range(0, level.Figures.Count).Where(i => level.Figures[i].Def.Guard?.Wave == Jungle.PartyRiver)];
        Assert.Equal(3, party.Length);
        GameSim sim = Bays.NewSim(level, Jungle.Bay, Difficulty.Agent);
        Run(sim, 2f);
        Assert.Equal(0, sim.PartiesOut);
        Assert.All(party, figure => Assert.True(sim.Figures.States[figure].Absent));

        GameSim there = Bays.NewSimAt(level, Jungle.Bay, Difficulty.Agent, new Vector3(40f, 0f, 70f), -MathF.PI / 2f);
        Run(there, 0.1f);
        Assert.Equal(1, there.PartiesOut);
        Assert.Contains("A PATROL IS COMING DOWN THE RIVER", there.Messages);
        Assert.All(party, figure => Assert.False(there.Figures.States[figure].Absent));
        float before = party.Min(figure => Vector3.Distance(there.Figures.States[figure].Position, there.Player.Position));
        Assert.True(before > 40f, $"They appear {before:0} m off: too near not to be seen arriving.");
        Run(there, 12f, () => there.PlayerDead);
        float after = party.Min(figure => Vector3.Distance(there.Figures.States[figure].Position, there.Player.Position));
        Assert.True(after < before - 15f, $"They have not come on: {before:0} m, then {after:0} m.");
    }

    [Fact]
    public void AScientistFreedBeforeTheGateIsDown_WaitsInTheCage_AndGoesWhenItIs()
    {
        Level level = Build();
        GameSim sim = Bays.NewSimAt(level, Jungle.Bay, Difficulty.SecretAgent, new Vector3(150.6f, Jungle.CampY, 49.4f), 0f);
        JunglePlayTests.SendSoldiersAway(sim);
        JunglePlayTests.Player player = new(sim);
        int figure = JunglePlayTests.Figure(level, Jungle.Scientists[0]);
        Person scientist = sim.People.PersonOf(figure)!;
        Vector3 held = sim.Figures.States[figure].Position;
        player.UseAt(150f, 50f, 5f, () => scientist.State != PersonState.Held);
        Assert.Contains("HOSTAGE FREED: THEY WILL WAIT UNTIL THE WAY OUT IS OPEN", sim.Messages);
        player.Wait(8f);
        Assert.True(Vector3.Distance(held, sim.Figures.States[figure].Position) < 1.5f, "A freed scientist set off for a gate that is still shut.");
        Assert.Equal(0, sim.People.HostagesSafe);

        // The gate goes, a long way from them, and they are off.
        sim.Explode(new Vector3(Jungle.CampWest + Jungle.Stake + 0.1f, Jungle.CampY + 1.2f, 31f), 6f, 220f);
        player.Wait(1f);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("gate"));
        Assert.True(sim.Figures.States[figure].IsAlive);
        player.Wait(120f, () => sim.People.HostagesSafe == 1);
        Assert.True(sim.People.HostagesSafe == 1, $"Not safe two minutes on: {scientist.State} at {sim.Figures.States[figure].Position}, alive {sim.Figures.States[figure].IsAlive}.");
    }

    [Fact]
    public void TheDetonator_IsCarried_SaysSoWithNothingSet_AndNeverRunsOut()
    {
        Level level = Build();
        GameSim sim = Quiet(level);
        JunglePlayTests.Player player = new(sim);
        player.Detonate();
        Assert.Contains("NO CHARGE IS SET", sim.Messages);
        Assert.Equal(0, sim.Explosions);
        Assert.Equal(0, sim.Devices.ChargesWaiting);
        sim.Messages.Clear();
        player.Wait(1.2f);
        player.Press(CommandButtons.Fire);
        Assert.Contains("NO CHARGE IS SET", sim.Messages);
    }
}