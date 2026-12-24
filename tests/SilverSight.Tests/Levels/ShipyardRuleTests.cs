using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.Player;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Levels;

/// <summary>
/// SHIPYARD's rules (R23), each as Gavin settled it: a storm whose thunder hides a shot and can be
/// counted to; marksmen who show a glint and a line before they fire, and see only what is lit, near or
/// has just fired in the open; spotters whose light sends the patrols and dies with them; a silencer to
/// find; a handler who talks you along the quay; and a man on the far jetty who is not there when you are.
/// </summary>
public sealed class ShipyardRuleTests
{
    private const float Step = ShipyardTests.Step;

    /// <summary>A sim with the nests live, the patrols gone and the cameras off.</summary>
    private static GameSim NestsOnly(Level level, Vector3 at, string difficulty = "agent")
    {
        GameSim sim = Bays.NewSimAt(level, Shipyard.Bay, Difficulty.Find(difficulty), at, -MathF.PI / 2f);
        sim.Devices.Paused = true;
        foreach (GuardState guard in sim.Guards.All)
        {
            if (guard.Def.Nest is null)
            {
                sim.Figures.States[guard.Figure].Absent = true;
            }
        }

        return sim;
    }

    [Fact]
    public void TheStorm_FlashesOnAFixedRhythm_AndThunderFollowsEachFlashAfterTheSameWait()
    {
        StormDef storm = new();
        Assert.Equal(-1.0, storm.LastFlash(5.0));
        Assert.Equal(9.0, storm.LastFlash(9.0));
        Assert.Equal(9.0, storm.LastFlash(24.9));
        Assert.Equal(25.0, storm.LastFlash(25.0));
        Assert.Equal(46.0, storm.LastFlash(50.0));
        Assert.Equal(60.0, storm.LastFlash(61.0));

        // The rhythm comes round again: seventy seconds on, the same.
        Assert.Equal(79.0, storm.LastFlash(80.0));
        Assert.Equal(95.0, storm.LastFlash(96.0));
        Assert.False(storm.ThunderAt(11.9));
        Assert.True(storm.ThunderAt(12.0));
        Assert.True(storm.ThunderAt(13.4));
        Assert.False(storm.ThunderAt(13.6));

        // The sky is lit from the flash, in two strokes, and dark again before the thunder.
        Assert.Equal(0f, storm.FlashStrength(8.9));
        Assert.Equal(1f, storm.FlashStrength(9.0));
        Assert.True(storm.FlashStrength(9.2) < storm.FlashStrength(9.3), "No second stroke.");
        Assert.Equal(0f, storm.FlashStrength(9.0 + storm.FlashSeconds));

        // In play: the same on any seed, a flash and then its thunder three seconds after.
        Level level = ShipyardTests.Build();
        List<double>[] flashes = [[], []], rolls = [[], []];
        for (int run = 0; run < 2; run++)
        {
            GameSim sim = Bays.NewSim(level, Shipyard.Bay, Difficulty.Agent, seed: (uint)(run * 977 + 3));
            sim.Guards.Frozen = true;
            for (int i = 0; i < 30 * 60; i++)
            {
                sim.Events.Clear();
                sim.Step(PlayerCommand.Idle, Step);
                foreach (SimEvent happened in sim.Events)
                {
                    (happened.Kind == SimEventKind.Lightning ? flashes[run] : happened.Kind == SimEventKind.Thunder ? rolls[run] : []).Add(sim.Seconds);
                }
            }
        }

        Assert.Equal(2, flashes[0].Count);
        Assert.Equal(2, rolls[0].Count);
        Assert.Equal(flashes[0], flashes[1]);
        Assert.Equal(rolls[0], rolls[1]);
        for (int i = 0; i < 2; i++)
        {
            Assert.InRange(rolls[0][i] - flashes[0][i], storm.ThunderDelaySeconds - 0.02, storm.ThunderDelaySeconds + 0.02);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ARifleShot_IsHeardAcrossTheYard_UnlessItIsFiredUnderTheThunder(bool underThunder)
    {
        // Everybody live, and you on the warehouse roof in the dark with a patrol on the apron below.
        Level level = ShipyardTests.Build();
        GameSim sim = Bays.NewSim(level, Shipyard.Bay, Difficulty.Agent);
        sim.Devices.Paused = true;
        ShipyardRun run = new(sim);
        Assert.Equal(Arsenal.Longacre.Id, sim.Weapons.Current?.Definition.Id);
        if (underThunder)
        {
            run.WaitForThunder();
        }
        else
        {
            run.Wait(1f);
            Assert.False(sim.Thunder);
        }

        // Into the sky, so that nothing is hit: this is about the noise.
        run.Shoot(sim.ViewEye + new Vector3(0f, 40f, -30f));
        run.Wait(0.5f);
        bool anyoneAlert = sim.Guards.All.Any(guard => guard.Alert);
        if (underThunder)
        {
            Assert.Equal(0, sim.ShotsHeard);
            Assert.False(anyoneAlert, "Somebody heard a shot fired under the thunder.");
        }
        else
        {
            Assert.Equal(1, sim.ShotsHeard);
            Assert.True(anyoneAlert, "Nobody heard a rifle fired in the open.");
        }
    }

    [Fact]
    public void AMarksman_ShowsAGlintAndALine_ThenFires_AtSomeoneStoodUnderALamp()
    {
        // Under the second lamp on the apron, in the west crane's arc.
        Level level = ShipyardTests.BuildNestsOnly();
        GameSim sim = NestsOnly(level, new Vector3(46f, 0f, 52.6f));
        int sniper = ShipyardTests.FigureOf(level, Shipyard.Snipers[0]);
        ShipyardTests.Idle(sim, 0.6f);
        Assert.True(sim.Guards.PlayerDarkness < 0.5f, $"The lamp does not light who stands under it: darkness {sim.Guards.PlayerDarkness:0.00}.");
        Assert.Contains(sim.NestSights, sight => sight.Figure == sniper && sight.Aim is > 0f and < 1f);
        Assert.Equal(PlayerVitals.MaxHealth, sim.Vitals.Health);

        // A second and a half of that, and he fires.
        bool fired = false;
        for (int i = 0; i < 90 && !fired; i++)
        {
            sim.Events.Clear();
            sim.Step(PlayerCommand.Idle, Step);
            fired = sim.Events.Any(happened => happened.Kind == SimEventKind.GuardFired && happened.Subject == sniper);
        }

        Assert.True(fired, "He never fired.");
        Assert.InRange(sim.Seconds, 1.4, 1.8);
        Assert.Equal(PlayerVitals.MaxHealth - new NestDef(NestKind.Sniper).Damage * Difficulty.Agent.DamageToYou, sim.Vitals.Health, 3);
        Assert.Contains("SNIPER", sim.Messages);

        // And he is a while working the bolt: no glint straight after.
        ShipyardTests.Idle(sim, 0.5f);
        Assert.Empty(sim.NestSights);
    }

    [Fact]
    public void TheSameGroundInTheDark_IsNotSeen_UntilAnUnhiddenShotGivesItAway()
    {
        Level level = ShipyardTests.BuildNestsOnly();
        Vector3 under = new(46f, 0f, 52.6f);
        for (int pass = 0; pass < 2; pass++)
        {
            GameSim sim = NestsOnly(level, under);
            Assert.True(sim.BreakLamp(sim.NearestLitLamp(under + Vector3.UnitY * 4.7f)));
            ShipyardRun run = new(sim);

            // A moment for the light on you to be taken: it is looked at every few steps.
            run.Wait(0.3f);
            int seen = 0;
            for (int i = 0; i < 4 * 60; i++)
            {
                sim.Step(PlayerCommand.Idle, Step);
                seen += sim.NestSights.Count;
            }

            Assert.True(sim.Guards.PlayerDarkness > 0.55f, $"With its lamp out the ground is still lit: darkness {sim.Guards.PlayerDarkness:0.00}.");
            Assert.Equal(0, seen);

            // A rifle shot out to sea. In the open it gives you away; under the thunder it does not.
            if (pass == 0)
            {
                run.WaitForQuiet();
            }
            else
            {
                run.WaitForThunder();
            }

            run.Shoot(sim.ViewEye + new Vector3(0f, 30f, 40f));
            seen = 0;
            for (int i = 0; i < 60; i++)
            {
                sim.Step(PlayerCommand.Idle, Step);
                seen += sim.NestSights.Count;
            }

            Assert.Equal(pass == 0, seen > 0);
        }
    }

    [Fact]
    public void ALoudShotInTheOpen_IsHeardTheLengthOfTheQuay_AndTurnsTheNestsThatWereNotLooking()
    {
        // On the apron behind the west crane's man, and too far from the east crane's for him to see.
        Level level = ShipyardTests.Build();
        Vector3 at = new(74f, 0f, 52.6f);
        GameSim sim = Bays.NewSimAt(level, Shipyard.Bay, Difficulty.Agent, at, -MathF.PI / 2f);
        sim.Devices.Paused = true;
        float nearest = float.MaxValue;
        foreach (GuardState guard in sim.Guards.All)
        {
            // The patrols stand where they are, and none is within the rifle's own earshot.
            FigureState body = sim.Figures.States[guard.Figure];
            if (guard.Def.Nest is null && Vector3.Distance(body.Position, at) < Arsenal.Longacre.NoiseMetres + 5f)
            {
                body.Absent = true;
            }
            else if (guard.Def.Nest is null)
            {
                nearest = MathF.Min(nearest, Vector3.Distance(body.Position, at));
            }
        }

        Assert.InRange(nearest, Arsenal.Longacre.NoiseMetres, Shipyard.LoudShotMetres);
        ShipyardRun run = new(sim);
        run.WaitForQuiet();
        int seen = 0;
        for (int i = 0; i < 2 * 60; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
            seen += sim.NestSights.Count;
        }

        Assert.Equal(0, seen);
        run.WaitForQuiet();
        run.Shoot(sim.ViewEye + new Vector3(0f, 30f, 40f));
        for (int i = 0; i < 60; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
            seen += sim.NestSights.Count;
        }

        Assert.Equal(1, sim.ShotsHeard);
        Assert.Contains(GameSim.ShotHeardMessage, sim.Messages);
        Assert.True(seen > 0, "No marksman turned to a rifle fired in the open behind him.");
    }

    [Fact]
    public void ASpottersLight_SendsThePatrolsToWhoeverItHolds_AndGoesDarkWhenHeGoesDown()
    {
        // West of the harbour office, where its searchlight sweeps; the patrols live, the marksmen away.
        Level level = ShipyardTests.Build();
        GameSim sim = Bays.NewSimAt(level, Shipyard.Bay, Difficulty.Agent, new Vector3(96f, 0f, 40f), -MathF.PI / 2f);
        sim.Devices.Paused = true;
        foreach (string id in Shipyard.Snipers)
        {
            sim.Figures.States[ShipyardTests.FigureOf(level, id)].Absent = true;
        }

        const string Called = "A SPOTTER HAS YOU: THEY ARE COMING";
        ShipyardTests.Idle(sim, 14f, () => sim.Messages.Contains(Called));
        Assert.Contains(Called, sim.Messages);
        ShipyardTests.Idle(sim, 0.3f);
        Assert.Contains(sim.Guards.All, guard => guard.Def.Nest is null && Vector3.Distance(guard.Interest, sim.Player.Position) < 4f);

        // He goes down: the light with him, and nobody is called again.
        int spotter = ShipyardTests.FigureOf(level, Shipyard.Spotters[0]);
        int light = Enumerable.Range(0, level.MovingLights.Count).First(i => level.MovingLights[i].Def.Id == Shipyard.Spotlights[0]);
        Assert.False(sim.State.MovingLightOff[light]);
        sim.Figures.Hurt(spotter, 1000f, sim.Seconds, sim.Events);
        ShipyardTests.Idle(sim, 0.2f);
        Assert.True(sim.State.MovingLightOff[light]);
        sim.Messages.Clear();
        ShipyardTests.Idle(sim, 14f);
        Assert.DoesNotContain(Called, sim.Messages);
    }

    [Theory]
    [InlineData(false, ObjectiveState.Failed)]
    [InlineData(true, ObjectiveState.Waiting)]
    public void OnCovert_AShotThatIsHeard_BreaksTheRule_AndOneUnderTheThunderDoesNot(bool underThunder, ObjectiveState after)
    {
        Level level = ShipyardTests.Build();
        GameSim sim = Bays.NewSim(level, Shipyard.Bay, Difficulty.CovertAgent);
        sim.Devices.Paused = true;
        ShipyardRun run = new(sim);
        Assert.NotEqual(ObjectiveState.Failed, sim.Mission.StateOf("unheard"));
        if (underThunder)
        {
            run.WaitForThunder();
        }
        else
        {
            run.Wait(1f);
        }

        run.Shoot(sim.ViewEye + new Vector3(0f, 40f, -30f));
        run.Wait(0.5f);
        Assert.Equal(after == ObjectiveState.Failed, sim.Mission.StateOf("unheard") == ObjectiveState.Failed);

        // On the lower clearances there is no such rule.
        Assert.Equal(ObjectiveState.Waiting, new Mission(level, Difficulty.SecretAgent).StateOf("unheard"));
    }

    [Fact]
    public void TheSilencedRifle_IsInTheOpenContainer_AndIsNotHeardOrSeenFiring()
    {
        // In the container's doorway, with the patrol of the rail yard a few metres off round the corner.
        Level level = ShipyardTests.Build();
        GameSim sim = Bays.NewSimAt(level, Shipyard.Bay, Difficulty.Agent, new Vector3(89.5f, 0f, 30.75f), MathF.PI / 2f);
        sim.Devices.Paused = true;
        sim.Guards.Frozen = true;
        ShipyardRun run = new(sim);
        run.Walk((86.5f, 30.75f), (79.2f, 30.9f));
        run.Wait(0.3f);
        Assert.True(sim.Weapons.SlotOf(Arsenal.LongacreQuiet.Id) >= 0, $"The silenced rifle was not picked up at {sim.Player.Position} in {run.Room}.");
        run.Take(Arsenal.LongacreQuiet.Id);
        Assert.True(Arsenal.LongacreQuiet.NoiseMetres < GameSim.GiveAwayAboveMetres);

        sim.Guards.Frozen = false;
        run.WaitForQuiet();
        run.Shoot(sim.ViewEye + new Vector3(4f, 0.2f, 0f));
        run.Wait(0.5f);
        Assert.Equal(0, sim.ShotsHeard);
        Assert.Equal(0f, sim.ShotGiveAwayLeft);
    }

    [Fact]
    public void ElleryTalksYouAlong_AndTheManOnTheFarJetty_IsGoneByTheGangway()
    {
        Level level = ShipyardTests.Build();
        Assert.Equal("ellery", level.Def.Mission!.Handler);

        // On the roof: her first words, and then, not on top of them, how to use the storm.
        GameSim sim = ShipyardTests.Quiet(level);
        ShipyardTests.Idle(sim, 0.1f);
        Assert.Contains(sim.Messages, message => message.StartsWith(Mission.RadioPrefix + "SPARROW, IT IS ELLERY", StringComparison.Ordinal));
        Assert.DoesNotContain(sim.Messages, message => message.Contains("THUNDER", StringComparison.Ordinal));
        ShipyardTests.Idle(sim, 8f);
        Assert.Contains(sim.Messages, message => message.Contains("FIRE UNDER THE THUNDER", StringComparison.Ordinal));

        // A nest cleared is called.
        sim.Messages.Clear();
        sim.Figures.Hurt(ShipyardTests.FigureOf(level, Shipyard.Snipers[0]), 1000f, sim.Seconds, sim.Events);
        ShipyardTests.Idle(sim, GameSim.CueGapSeconds + 0.5f);
        Assert.Contains(sim.Messages, message => message.Contains("WEST CRANE IS CLEAR", StringComparison.Ordinal));

        // Every line fits the screen it is shown on.
        foreach (string line in level.Def.Mission.Cues.Select(cue => cue.Line).Concat(level.Def.Mission.Objectives.Select(objective => objective.Radio ?? string.Empty)))
        {
            Assert.True(line.Length <= 60, $"Too long to show: \"{line}\" ({line.Length}).");
        }

        // The warning that comes before she could have known (STORY, mission 7): on stepping into the rail yard.
        GameSim yard = ShipyardTests.Quiet(level, at: new Vector3(91f, 0f, 12f), yaw: -MathF.PI / 2f);
        ShipyardRun run = new(yard);
        run.Walk((93f, 12f));
        Assert.Contains(yard.Messages, message => message.Contains("GUARD COMING ROUND THE VANS", StringComparison.Ordinal));

        // The man on the jetty: there from the east apron, and gone at the gangway.
        int hask = ShipyardTests.FigureOf(level, Shipyard.Hask);
        GameSim east = ShipyardTests.Quiet(level, at: new Vector3(174f, 0f, 50f), yaw: -MathF.PI / 2f);
        ShipyardRun walk = new(east);
        walk.Walk((182f, 50f));
        Assert.False(east.Figures.States[hask].Absent);
        Assert.Contains(east.Messages, message => message.Contains("A MAN ON THE FAR JETTY", StringComparison.Ordinal));
        Assert.True(east.Level.HasLineOfSight(east.State, east.ViewEye, east.Figures.StrikePoint(hask), east.Player.Room) is false, "The far jetty can be shot at.");
        east.Devices.Give(ItemKind.Card, CardLevel.Red);
        walk.Walk((194.5f, 45f), (198f, 41f));
        walk.ThroughGate(2);
        walk.Walk((202.6f, 29.5f), (205.5f, 29.5f));
        Assert.True(east.Figures.States[hask].Absent, $"He is still on the jetty with you on the gangway, in {walk.Room}.");
    }
}
