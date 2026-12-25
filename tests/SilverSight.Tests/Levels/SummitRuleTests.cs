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
/// SUMMIT's rules (R26), each as Gavin settled it: a blizzard whose whiteouts come on a rhythm and blind
/// everyone out of doors; marksmen on the dome who need light to find you; a breaker a stage that puts
/// its floodlights out; squads that come down the road; and Ellery, who talks if she is let.
/// </summary>
public sealed class SummitRuleTests(ITestOutputHelper output)
{
    private const float Step = SummitTests.Step;

    /// <summary>A sim with only the marksmen (and Ellery) in it, the player stood somewhere.</summary>
    private static GameSim MarksmenOnly(Level level, Vector3 at)
    {
        GameSim sim = Bays.NewSimAt(level, Summit.Bay, Difficulty.Agent, at, MathF.PI);
        sim.Devices.Paused = true;
        foreach (GuardState guard in sim.Guards.All)
        {
            if (guard.Def.Nest is null && guard.Id != Summit.Ellery)
            {
                // Gone for good: a party only hidden would still set out.
                sim.Mission.NoteGuardHit(guard.Figure, sim.Tick + 1);
                sim.Figures.States[guard.Figure].Health = 0f;
                sim.Figures.States[guard.Figure].Absent = true;
            }
        }

        return sim;
    }

    [Fact]
    public void TheBlizzard_ClosesInOnAFixedRhythm_WithTheWindRisingFirst_TheSameOnAnySeed()
    {
        BlizzardDef blizzard = new();
        Assert.Equal(-1.0, blizzard.LastStart(10.0));
        Assert.Equal(22.0, blizzard.NextStart(0.0));
        Assert.Equal(22.0, blizzard.LastStart(22.0));
        Assert.Equal(22.0, blizzard.LastStart(48.9));
        Assert.Equal(49.0, blizzard.LastStart(49.0));
        Assert.Equal(82.0, blizzard.NextStart(50.0));

        // The rhythm comes round again: a hundred and fourteen seconds on, the same.
        Assert.Equal(136.0, blizzard.LastStart(137.0));
        Assert.Equal(163.0, blizzard.NextStart(137.0));

        // Rising for three seconds, full for seven, thinning for two, and clear between.
        Assert.Equal(0f, blizzard.Strength(18.9));
        Assert.True(blizzard.WarningAt(20.0) && !blizzard.WhiteAt(20.0));
        Assert.InRange(blizzard.Strength(20.5), 0.1f, blizzard.WarnStrength);
        Assert.True(blizzard.WhiteAt(22.0) && blizzard.WhiteAt(28.9));
        Assert.Equal(1f, blizzard.Strength(25.0));
        Assert.False(blizzard.WhiteAt(29.1));
        Assert.InRange(blizzard.Strength(30.0), 0.3f, 0.7f);
        Assert.Equal(0f, blizzard.Strength(32.0));

        // In play: the same on any seed, the wind and then the white.
        Level level = SummitTests.Build();
        List<double>[] warned = [[], []], began = [[], []];
        for (int run = 0; run < 2; run++)
        {
            GameSim sim = Bays.NewSim(level, Summit.Bay, Difficulty.Agent, seed: (uint)(run * 977 + 3));
            sim.Guards.Frozen = true;
            for (int i = 0; i < 60 * 60; i++)
            {
                sim.Events.Clear();
                sim.Step(PlayerCommand.Idle, Step);
                foreach (SimEvent happened in sim.Events)
                {
                    (happened.Kind == SimEventKind.WhiteoutWarned ? warned[run] : happened.Kind == SimEventKind.WhiteoutBegan ? began[run] : []).Add(sim.Seconds);
                }
            }

            Assert.Contains(GameSim.WhiteoutComing, sim.Messages);
            Assert.Single(sim.Messages, message => message == GameSim.WhiteoutComing);
        }

        Assert.Equal(2, warned[0].Count);
        Assert.Equal(2, began[0].Count);
        Assert.Equal(warned[0], warned[1]);
        Assert.Equal(began[0], began[1]);
        Assert.InRange(began[0][0] - warned[0][0], blizzard.WarnSeconds - 0.05, blizzard.WarnSeconds + 0.05);
        Assert.InRange(began[0][0], 22.0, 22.05);
    }

    [Fact]
    public void InAWhiteout_NobodySeesPastAFewMetres_AndWhenItThinsTheyDoAgain()
    {
        // On the first leg, in plain view of the man behind the sandbags seven metres off, and of others.
        // Nobody senses anything until the moment being tried, so nobody has fired yet.
        Level level = SummitTests.Build();
        GameSim sim = Bays.NewSimAt(level, Summit.Bay, Difficulty.Agent, new Vector3(80f, Summit.LegAY, 33f), MathF.PI / 2f);
        sim.Guards.Frozen = true;
        SummitTests.Run(sim, 60f, () => sim.Seconds >= 22.6);
        Assert.True(sim.Whiteout);
        Assert.Equal(1f, sim.WhiteoutStrength);
        sim.Guards.Frozen = false;
        SummitTests.Run(sim, 4f);
        Assert.True(sim.Whiteout);
        Assert.Equal(new BlizzardDef().SightMetres, sim.Guards.SightCapMetres);
        Assert.DoesNotContain(sim.Guards.All, guard => guard.SeesPlayer);
        Assert.False(sim.Mission.Stats.Seen);
        Assert.Equal(100f, sim.Vitals.Health);

        // It thins: the same men, the same place, and now they see.
        sim.Guards.Frozen = true;
        SummitTests.Run(sim, 60f, () => sim.Seconds >= 31.5);
        Assert.False(sim.Whiteout);
        Assert.Equal(0f, sim.WhiteoutStrength);
        sim.Guards.Frozen = false;
        SummitTests.Run(sim, 3f, () => sim.Guards.All.Any(guard => guard.SeesPlayer));
        Assert.Equal(float.MaxValue, sim.Guards.SightCapMetres);
        Assert.Contains(sim.Guards.All, guard => guard.SeesPlayer);
    }

    [Fact]
    public void ThereAreFewerOfThem_InPairs_AndARifleIsLeftBehindTheHutForTheMarksmen()
    {
        // Gavin, 25 Dec 2026, on Agent: "there were a lot of guards to deal with, maybe a few too many
        // overall? There were a lot of packs of 3, maybe pairs would make more sense generally. Being
        // able to find a sniper dead drop might make sense to deal wih the two on the roof near the end."
        Level level = SummitTests.Build();
        List<GuardDef> guards = [.. level.Def.Figures.Where(figure => figure.Guard is not null && figure.Id != Summit.Ellery).Select(figure => figure.Guard!)];
        Assert.Equal(40, guards.Count(guard => guard.Wave == 0));
        Assert.Equal(12, guards.Count(guard => guard.Hidden));
        Assert.All(level.Def.Mission!.Parties, party => Assert.Equal(2, guards.Count(guard => guard.Wave == party.Wave)));

        // The rifle: on the summit, the first thing you come to, with the hut between it and both galleries.
        ItemDef rifle = level.Def.Items.Single(item => item.Id == Summit.RifleDrop);
        Assert.Equal("longacre", rifle.Weapon);
        Assert.Equal(Summit.SummitY + 0.5f, rifle.Position.Y, 0.01f);
        GameSim sim = SummitTests.Quiet(level, at: new Vector3(Summit.DropAt.X, Summit.SummitY, Summit.DropAt.Y + 1.4f));
        foreach (string marksman in Summit.Marksmen)
        {
            int figure = Enumerable.Range(0, level.Figures.Count).First(i => level.Figures[i].Def.Id == marksman);
            Vector3 eye = sim.Figures.States[figure].Position + Vector3.UnitY * 1.6f;
            Assert.True(Vector3.Distance(eye, rifle.Position) < 60f);
            Assert.False(level.HasLineOfSight(sim.State, eye, rifle.Position + Vector3.UnitY * 0.9f, level.FindRoom(eye)), $"{marksman} looks straight at where the rifle is left.");
        }

        // Walked up to, it is yours, and Quill says where it is.
        Assert.True(sim.Weapons.SlotOf("longacre") < 0);
        SummitTests.Run(sim, 0.2f);
        SilverSight.Tests.Support.WalkerBot bot = new(sim);
        Assert.True(bot.WalkTo(Summit.DropAt.X + 0.2f, Summit.DropAt.Y + 0.7f, seconds: 6f));
        SummitTests.Run(sim, 0.3f);
        Assert.True(sim.Weapons.SlotOf("longacre") >= 0, "The rifle was not picked up.");
        Assert.Contains("Longacre", level.Def.Mission.Notes.Single(note => note.From == "quill").Text);
    }

    [Fact]
    public void TheMarksmenOnTheDome_FindWhoeverIsLitBelowThem_AndNobodyInTheDarkOrTheWhite()
    {
        Level level = SummitTests.Build();
        Vector3 under = Summit.UnderTheSummitLights;
        Assert.Equal(2, level.Def.Figures.Count(figure => figure.Guard?.Nest is { Kind: NestKind.Sniper }));

        // Under the floodlights: a glint and a line, and then a round.
        GameSim lit = MarksmenOnly(level, under);
        int seen = 0;
        SummitTests.Run(lit, 6f, () => (seen += lit.NestSights.Count) > 0);
        Assert.True(seen > 0, $"No marksman found someone stood in the floodlights: darkness {lit.Guards.PlayerDarkness:0.00}, in a spotlight {lit.Devices.InSpotlight}.");
        for (int second = 0; second < 13 && !lit.Messages.Contains("SNIPER"); second++)
        {
            SummitTests.Run(lit, 1f, () => lit.Messages.Contains("SNIPER"));
            output.WriteLine($"{lit.Seconds:0.0} s: darkness {lit.Guards.PlayerDarkness:0.00}, in a spotlight {lit.Devices.InSpotlight}, sights {lit.NestSights.Count}.");
        }

        Assert.Contains("SNIPER", lit.Messages);
        Assert.True(lit.Vitals.Health < 100f);

        // The summit's lights out: the same ground, and nothing finds you.
        GameSim dark = MarksmenOnly(level, under);
        for (int i = 0; i < level.MovingLights.Count; i++)
        {
            dark.State.MovingLightOff[i] |= Summit.SummitFloods.Contains(level.MovingLights[i].Def.Id);
        }

        // A moment for the light on you to be taken: it is looked at every few steps.
        SummitTests.Run(dark, 0.4f);
        seen = 0;
        for (int i = 0; i < 10 * 60; i++)
        {
            dark.Step(PlayerCommand.Idle, Step);
            seen += dark.NestSights.Count;
        }

        Assert.True(dark.Guards.PlayerDarkness > 0.55f, $"With its floodlights out the summit is still lit: darkness {dark.Guards.PlayerDarkness:0.00}.");
        Assert.Equal(0, seen);
        Assert.Equal(100f, dark.Vitals.Health);

        // The lights on, and a whiteout: nothing finds you either.
        GameSim white = MarksmenOnly(level, under);
        white.Guards.Frozen = true;
        SummitTests.Run(white, 60f, () => white.Seconds >= 22.2);
        white.Guards.Frozen = false;
        seen = 0;
        for (int i = 0; i < 6 * 60 && white.Whiteout; i++)
        {
            white.Step(PlayerCommand.Idle, Step);
            seen += white.NestSights.Count;
        }

        Assert.Equal(0, seen);
    }

    [Fact]
    public void EachStagesBreaker_PutsOutThatStagesFloodlights_AndTheSummitsIsInTheStaffBlock()
    {
        Level level = SummitTests.Build();
        (string Breaker, IReadOnlyList<string> Floods)[] wired =
            [(Summit.RoadBreaker, Summit.RoadFloods), (Summit.TerraceBreaker, Summit.TerraceFloods), (Summit.SummitBreaker, Summit.SummitFloods)];
        foreach ((string breaker, IReadOnlyList<string> floods) in wired)
        {
            DeviceDef def = level.Def.Devices[SummitTests.Device(level, breaker)];
            Assert.Equal(DeviceKind.BreakerBox, def.Kind);
            Assert.Equal(floods.Order(), def.Links.Order());
            Assert.All(floods, id => Assert.Contains(level.MovingLights, light => light.Def.Id == id && light.Def.Spotlight));
        }

        Assert.Equal(Summit.Staff, level.Def.Devices[SummitTests.Device(level, Summit.SummitBreaker)].Room);

        // Worked by hand, in the staff block: the three lights over the last terrace go out.
        GameSim sim = SummitTests.Quiet(level, at: new Vector3(13.4f, Summit.TerraceY, 90.5f), yaw: MathF.PI / 2f);
        sim.Devices.Paused = false;
        JunglePlayTests.Player player = new(sim);
        int[] lights = [.. Summit.SummitFloods.Select(id => Enumerable.Range(0, level.MovingLights.Count).First(i => level.MovingLights[i].Def.Id == id))];
        Assert.All(lights, light => Assert.False(sim.State.MovingLightOff[light]));
        player.UseAt(12f, 90.5f, 5f, () => lights.All(light => sim.State.MovingLightOff[light]));
        Assert.All(lights, light => Assert.True(sim.State.MovingLightOff[light]));
    }

    [Fact]
    public void ASquadComesDownTheRoad_AtEachStage_AndWhenTheDishGoes()
    {
        Level level = SummitTests.Build();
        Assert.Equal(6, level.Def.Mission!.Parties.Length);
        (Vector3 At, int Wave, string Call)[] stages =
        [
            (new Vector3(62f, Summit.LegAY, 37f), Summit.PartyLegA, "THEY ARE COMING DOWN THE ROAD"),
            (new Vector3(12f, Summit.LegBY, 47f), Summit.PartyLegB, "MORE OF THEM, FROM THE NEXT LEG"),
            (new Vector3(70f, Summit.LegCY, 55.4f), Summit.PartyLegC, "MORE OF THEM, THROUGH THE GATE"),
            (new Vector3(20f, Summit.TerraceY, 70.5f), Summit.PartyTerrace, "MORE OF THEM, FROM THE SUMMIT"),
            (new Vector3(80f, Summit.SummitY, 117.6f), Summit.PartySummit, "MORE OF THEM, ROUND THE DOME"),
        ];
        foreach ((Vector3 at, int wave, string call) in stages)
        {
            int[] party = [.. Enumerable.Range(0, level.Figures.Count).Where(i => level.Figures[i].Def.Guard?.Wave == wave)];
            // In pairs (Gavin, 25 Dec 2026: "a lot of packs of 3, maybe pairs would make more sense").
            Assert.Equal(2, party.Length);
            GameSim sim = Bays.NewSimAt(level, Summit.Bay, Difficulty.Agent, at, 0f);
            SummitTests.Run(sim, 0.1f);
            Assert.Contains(call, sim.Messages);
            Assert.All(party, figure => Assert.False(sim.Figures.States[figure].Absent));

            // They set out from where you cannot see them, and they come.
            Vector3 eye = sim.ViewEye;
            Assert.All(party, figure => Assert.False(level.HasLineOfSight(sim.State, eye, sim.Figures.States[figure].Position + Vector3.UnitY * 1.4f, sim.Player.Room),
                $"The party of wave {wave} appears in plain sight of {at}."));
            // The road doubles back on itself, so "nearer" is no measure: they have left where they appeared.
            Vector3[] from = [.. party.Select(figure => sim.Figures.States[figure].Position)];
            SummitTests.Run(sim, 10f, () => sim.PlayerDead);
            float gone = Enumerable.Range(0, party.Length).Max(i => Vector3.Distance(sim.Figures.States[party[i]].Position, from[i]));
            output.WriteLine($"Wave {wave}: {gone:0} m from where they appeared after ten seconds.");
            Assert.True(gone > 8f, $"The party of wave {wave} has not set out: {gone:0} m in ten seconds.");
        }

        // Nobody is anywhere at the start, and the last party waits for the dish.
        GameSim start = Bays.NewSim(level, Summit.Bay, Difficulty.Agent);
        SummitTests.Run(start, 2f);
        Assert.Equal(0, start.PartiesOut);
        GameSim blown = SummitTests.Quiet(level, at: new Vector3(60f, Summit.TerraceY, 90f));
        blown.Guards.Frozen = false;
        blown.Explode(new Vector3(Summit.DishAt.X - 1.14f, Summit.TerraceY + 0.9f, Summit.DishAt.Y), 6f, 220f);
        SummitTests.Run(blown, 6f, () => blown.Messages.Contains("THEY HEARD THAT: MORE COMING DOWN"));
        Assert.Equal(ObjectiveState.Done, blown.Mission.StateOf("uplink"));
        Assert.Contains("THEY HEARD THAT: MORE COMING DOWN", blown.Messages);
    }

    [Theory]
    [InlineData("agent")]
    [InlineData("covert")]
    public void Ellery_DoesNotFight_AndIfSheIsShot_WhatSheKnewIsOnHer_ButOnCovertTheMissionIsLost(string clearance)
    {
        Level level = SummitTests.Build();
        GameSim sim = Bays.NewSimAt(level, Summit.Bay, Difficulty.Find(clearance), new Vector3(31.2f, Summit.SummitY, 138.6f), MathF.PI);
        SummitPlayTests.SendContractorsAway(sim);
        int ellery = SummitTests.Figure(level, Summit.Ellery);
        sim.Explode(new Vector3(Summit.DishAt.X - 1.14f, Summit.TerraceY + 0.9f, Summit.DishAt.Y), 6f, 220f);

        // She stands there for as long as you like, and fires at nobody.
        sim.Events.Clear();
        SummitTests.Run(sim, 5f);
        Assert.DoesNotContain(sim.Events, happened => happened.Kind == SimEventKind.GuardFired);
        Assert.Equal(100f, sim.Vitals.Health);
        Assert.False(sim.HandedOver(0));
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("uplink"));

        // Shot where she stands: the name is on a paper beside her, behind the desk.
        sim.Figures.Hurt(ellery, 1000f, sim.Seconds, sim.Events);
        SummitTests.Run(sim, 0.5f);
        Assert.False(sim.Figures.States[ellery].IsAlive);
        Assert.DoesNotContain(Summit.Name, sim.Devices.Quest);
        if (clearance == "covert")
        {
            Assert.Equal(ObjectiveState.Failed, sim.Mission.StateOf("alive"));
            Assert.False(sim.Mission.CanBeCompleted);
            return;
        }

        JunglePlayTests.Player player = new(sim);
        player.Walk((31.2f, 141f), (31.2f, 143.7f), (33.5f, 143.7f));
        player.Wait(1f, () => sim.Mission.StateOf("ellery") == ObjectiveState.Done);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("ellery"));
        Assert.False(sim.HandedOver(0));
        player.Wait(40f, () => sim.Mission.Outcome != MissionOutcome.Playing);
        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);
    }

    [Fact]
    public void WalkedUpTo_ElleryGivesTheName_InTheChiefsVoice_AndEveryLineSaidHereHasAClip()
    {
        Level level = SummitTests.Build();
        GameSim sim = Bays.NewSimAt(level, Summit.Bay, Difficulty.Agent, new Vector3(31.2f, Summit.SummitY, 138.6f), MathF.PI);
        SummitPlayTests.SendContractorsAway(sim);
        JunglePlayTests.Player player = new(sim);
        sim.Guards.Spoken.Clear();
        player.Walk((34f, 140.4f));
        player.Wait(1f, () => sim.HandedOver(0));
        Assert.True(sim.HandedOver(0));
        Assert.Contains(sim.Guards.Spoken, line => line.Text == Summit.ElleryLine);
        Assert.Contains("TAKEN: CALDER AND VOSS", sim.Messages);

        // What she says is STORY.md's, and then the name the next mission starts from.
        Assert.Equal("One favour. I only ever meant to do the one. You were bleeding, and they had a helicopter.", Summit.ElleryLine);
        Assert.Contains("Calder and Voss Mineral Survey", Summit.ElleryName);
        Assert.DoesNotContain(sim.Guards.Spoken, line => line.Text == Summit.ElleryName);
        sim.Guards.Spoken.Clear();
        player.Wait(9f, () => sim.Guards.Spoken.Any(line => line.Text == Summit.ElleryName));
        Assert.Contains(sim.Guards.Spoken, line => line.Text == Summit.ElleryName);
        Assert.InRange(sim.FinaleSeconds, 0f, 9f);

        // Her voice is the Chief's; the radio is the ordinary one, not hers.
        MissionDef mission = level.Def.Mission!;
        FigureDef her = level.Def.Figures[SummitTests.Figure(level, Summit.Ellery)];
        Assert.Equal(SilverSight.Game.Audio.Voices.ChiefVoice, SilverSight.Game.Audio.Voices.OfFigure(her.Id, her.Outfit, -1));
        Assert.Equal(SilverSight.Game.Audio.Voices.Radio, SilverSight.Game.Audio.Voices.RadioOf(mission));
        IReadOnlyList<SilverSight.Game.Audio.VoiceLine> clips = SilverSight.Game.Audio.Voices.AllLines();
        Assert.Contains(clips, clip => clip.Voice == SilverSight.Game.Audio.Voices.ChiefVoice && clip.Text == Summit.ElleryLine);
        Assert.Contains(clips, clip => clip.Voice == SilverSight.Game.Audio.Voices.ChiefVoice && clip.Text == Summit.ElleryName);
        IEnumerable<string> radio = mission.Objectives.Select(objective => objective.Radio).Append(mission.Finale!.Line).Concat(mission.Cues.Where(cue => !cue.Seen).Select(cue => cue.Line)).OfType<string>();
        foreach (string line in radio.Where(line => line.Length > 0))
        {
            Assert.Contains(clips, clip => clip.Voice == SilverSight.Game.Audio.Voices.Radio && clip.Text == line);
        }
    }

    [Fact]
    public void TheLevel_HasItsOwnTheme_InFive_ItsEvidence_AndNoBadgeForGoingUnseen()
    {
        Level level = SummitTests.Build();
        Assert.Equal((SilverSight.Game.Audio.Music.SummitCalm, SilverSight.Game.Audio.Music.SummitTense), SilverSight.Game.Audio.Music.ThemeOf(Summit.Bay));
        Assert.Equal(0, SilverSight.Game.Audio.Music.SummitBeats % 5);
        foreach (short[] theme in (short[][])[SilverSight.Game.Audio.Music.RenderSummitCalm(), SilverSight.Game.Audio.Music.RenderSummitTense()])
        {
            float seconds = theme.Length / (float)SilverSight.Engine.Audio.Synth.DefaultSampleRate;
            Assert.InRange(seconds, 42f, 44f);
            Assert.True(theme.Max(sample => Math.Abs((int)sample)) > 6000, "The theme is all but silent.");
        }

        Assert.NotEqual(SilverSight.Game.Audio.Music.RenderSummitCalm(), SilverSight.Game.Audio.Music.RenderSummitTense());
        Assert.Contains(level.Def.Items, item => item.Id == SilverSight.Sim.Story.StoryBook.EvidenceItem(11) && item.Kind == ItemKind.Quest);
        Assert.DoesNotContain(BadgeKind.NeverSeen, Badges.OnOffer(level.Def));
        GameSim sim = Bays.NewSim(level, Summit.Bay, Difficulty.Agent);
        Assert.Equal(Summit.SnowSightMetres, sim.Guards.Tuning.SightMetres);
        Assert.True(sim.Weapons.SlotOf(SilverSight.Sim.Weapons.Arsenal.Detonator.Id) >= 0);
        Assert.Equal(Summit.ChargesIssued, sim.Devices.Charges);
    }
}
