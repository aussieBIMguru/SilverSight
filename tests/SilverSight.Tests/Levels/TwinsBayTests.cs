using System.Numerics;
using SilverSight.Game;
using SilverSight.Game.Audio;
using SilverSight.Game.Rendering;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>Yin and Yang in their ballroom (HOTEL, R70), in their test bay.</summary>
public sealed class TwinsBayTests(ITestOutputHelper output)
{
    private const float Step = 1f / 60f;

    private static readonly Level _level = Bays.BuildRig(TwinsBay.Bay, RigTime.Night, -1, []);

    private static Difficulty Of(string clearance) => clearance switch { "agent" => Difficulty.Agent, "secret" => Difficulty.SecretAgent, _ => Difficulty.CovertAgent };

    /// <summary>A sim with the player stood in the hall and one of the two fights just begun.</summary>
    private static (GameSim Sim, TwinState Twin) Fight(bool yang, Difficulty? difficulty = null, Vector3? at = null)
    {
        GameSim sim = Bays.NewSimAt(_level, TwinsBay.Bay, difficulty ?? Difficulty.Agent, at ?? new Vector3(0f, 0f, 17f), 0f);
        Until(sim, () => sim.Twins == TwinsStage.YinFights, 60f);
        if (!yang)
        {
            return (sim, sim.Guards.Twins[0]);
        }

        Beat(sim, sim.Guards.Twins[0]);
        Until(sim, () => sim.Twins == TwinsStage.YangFights, 60f);
        return (sim, sim.Guards.Twins[1]);
    }

    /// <summary>Takes a twin through what is left of her phases without the player being there for any of it.</summary>
    private static void Beat(GameSim sim, TwinState twin)
    {
        while (!twin.Beaten)
        {
            twin.ChargeDue = true;
            twin.ChargeAt = 0.0;
            Until(sim, () => twin.Act == TwinAct.Open, 60f, unhurt: true);
            Assert.Equal(TwinHit.Struck, sim.Guards.TwinTakes(twin.Guard, 22f, BodyPart.Torso, sim.Events));
            Until(sim, () => twin.Act != TwinAct.Struck, 5f, unhurt: true);
        }
    }

    private static void Until(GameSim sim, Func<bool> done, float seconds, bool unhurt = true, Func<PlayerCommand>? command = null)
    {
        for (float gone = 0f; !done(); gone += Step)
        {
            Assert.True(gone < seconds, $"Waited {seconds} s in {sim.Twins}: {string.Join(", ", sim.Guards.Twins.Select(twin => $"{twin.Act} at {sim.Guards.EyeOf(twin.Guard):0.0}"))}.");
            sim.Events.Clear();
            sim.Step(command?.Invoke() ?? PlayerCommand.Idle, Step);
            if (unhurt)
            {
                sim.Vitals.Heal(1000f);
            }
        }
    }

    [Fact]
    public void TheBay_IsBuiltWithNoTrouble_AndEveryPadSheNeedsIsThere()
    {
        List<string> problems = [];
        Level level = Bays.BuildRig(TwinsBay.Bay, RigTime.Night, -1, problems);
        Assert.Empty(problems);
        TwinsDef def = level.Def.Mission!.Twins!;
        foreach (string pad in (string[])[.. def.Spots, def.YinLands, def.YinPerforms,def.YangLands, def.YinRests, .. def.YinClimbs, .. def.YangClimbs, def.LeavesBy])
        {
            Assert.True(level.FindPad(pad) is not null, pad);
        }
    }

    [Fact]
    public void EveryClipOfTheirs_CanBeFoundByName() => Assert.All(TwinClips.All, clip => Assert.Same(clip, Poses.Find(clip.Name)));

    /// <remarks>
    /// It never takes cover, which anybody would on Covert Agent, where there is no vest: winning there at all is what is asked of it. It wins
    /// about one in five there (8 and 9 of 40, D-770), which ten runs are too few to tell from none.
    /// </remarks>
    [Theory]
    [InlineData("agent", "good", 10, 8)]
    [InlineData("secret", "good", 10, 5)]
    [InlineData("covert", "near-perfect", 30, 3)]
    public void AScriptedPlayer_BeatsBoth(string clearance, string skill, int runs, int atLeast)
    {
        int won = 0;
        for (uint seed = 1; seed <= runs; seed++)
        {
            GameSim sim = Bays.NewSim(_level, TwinsBay.Bay, Of(clearance), seed);
            TwinsBot bot = new(sim, BotSkill.All.Single(one => one.Name == skill), seed);
            float yinFor = 0f, yangFor = 0f, healthAfterYin = 0f, byBlade = 0f, byGun = 0f;
            while (!sim.PlayerDead && sim.Twins != TwinsStage.Over && sim.Seconds < 600.0)
            {
                sim.Events.Clear();
                float had = sim.Vitals.Health + sim.Vitals.Armour;
                bool blade = sim.Guards.Twins.Any(twin => twin.Act is TwinAct.Charging or TwinAct.Striking or TwinAct.Open);
                sim.Step(bot.Next(), Step);
                float lost = MathF.Max(0f, had - sim.Vitals.Health - sim.Vitals.Armour);
                (byBlade, byGun) = blade ? (byBlade + lost, byGun) : (byBlade, byGun + lost);
                yinFor += sim.Twins == TwinsStage.YinFights ? Step : 0f;
                yangFor += sim.Twins == TwinsStage.YangFights ? Step : 0f;
                healthAfterYin = sim.Twins == TwinsStage.Between ? sim.Vitals.Health + sim.Vitals.Armour : healthAfterYin;
            }

            won += sim.Twins == TwinsStage.Over ? 1 : 0;
            output.WriteLine($"{clearance} {seed}: {sim.Twins}, {sim.Seconds:0} s; Yin {yinFor:0} s ({sim.Guards.Twins[0].Charges} charges), then {healthAfterYin:0} left; Yang {yangFor:0} s ({sim.Guards.Twins[1].Charges} charges), then {sim.Vitals.Health + sim.Vitals.Armour:0} left; lost {byBlade:0} to the blade, {byGun:0} to the gun; {sim.Weapons.Current!.Magazine + sim.Weapons.Current.Reserve} rounds");
            if (sim.Twins == TwinsStage.Over)
            {
                Assert.All(sim.Guards.Twins, twin => Assert.True(sim.Figures.States[sim.Guards.All[twin.Guard].Figure] is { Absent: true, IsDown: false }));
                sim.Step(PlayerCommand.Idle, Step);
                Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("twins"));
            }
        }

        Assert.True(won >= atLeast, $"Won {won} of {runs}.");
    }

    [Fact]
    public void NoBurst_SkipsAPhase()
    {
        (GameSim sim, TwinState yin) = Fight(yang: false);
        Until(sim, () => yin.Act == TwinAct.Firing, 20f);
        for (int i = 0; i < 50; i++)
        {
            sim.Guards.TwinTakes(yin.Guard, 500f, BodyPart.Head, sim.Events);
        }

        Assert.Equal(0, yin.PhasesLost);
        Assert.True(yin.ChargeDue);
        Until(sim, () => yin.Act is TwinAct.Warning, 5f);
        Assert.Equal(TwinHit.Turned, sim.Guards.TwinTakes(yin.Guard, 500f, BodyPart.Head, sim.Events));
        Until(sim, () => yin.Act == TwinAct.Open, 12f);
        Assert.Equal(TwinHit.Struck, sim.Guards.TwinTakes(yin.Guard, 22f, BodyPart.Torso, sim.Events));
        Assert.Equal(1, yin.PhasesLost);
        Assert.Equal(TwinHit.Turned, sim.Guards.TwinTakes(yin.Guard, 22f, BodyPart.Torso, sim.Events));
        Assert.Equal(1, yin.PhasesLost);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AsSheMoves_SheGetsOutOfTheWay_ButNotOfTheNextRoundToo(bool yang)
    {
        (GameSim sim, TwinState twin) = Fight(yang);
        Until(sim, () => twin.Act == TwinAct.Moving, 30f);
        TwinHit first = sim.Guards.TwinTakes(twin.Guard, 22f, BodyPart.Torso, sim.Events);
        Assert.Equal(yang ? TwinHit.Turned : TwinHit.Missed, first);
        float health = twin.Health;
        Until(sim, () => twin.Act is not (TwinAct.Evading or TwinAct.Turning or TwinAct.Flying), 5f);
        if (twin.Act is TwinAct.Moving or TwinAct.Aiming)
        {
            Assert.Equal(TwinHit.Struck, sim.Guards.TwinTakes(twin.Guard, 22f, BodyPart.Torso, sim.Events));
            Assert.True(twin.Health < health);
        }
    }

    [Fact]
    public void YinsThreeStrikes_FindWhoeverStandsStill_AndNotWhoeverBacksAway()
    {
        Assert.True(Hurt(backs: false) > 0f);
        Assert.Equal(0f, Hurt(backs: true));

        static float Hurt(bool backs)
        {
            (GameSim sim, TwinState yin) = Fight(yang: false, at: new Vector3(0f, 0f, 9f));
            (yin.ChargeDue, yin.ChargeAt) = (true, 0.0);
            Until(sim, () => yin.Act == TwinAct.Warning, 20f);
            float before = sim.Vitals.Health;
            Until(sim, () => yin.Act == TwinAct.Open, 15f, unhurt: false, () =>
            {
                Vector3 to = sim.Guards.EyeOf(yin.Guard) - sim.ViewEye;
                float yaw = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - sim.Player.Yaw, MathF.Tau);
                Vector2 go = TwinsBot.Clear(sim, sim.Player.Position, Vector2.Normalize(new Vector2(-to.X, -to.Z)));
                return new PlayerCommand(backs && yin.Act is TwinAct.Charging or TwinAct.Striking ? TwinsBot.Stick(sim.Player.Yaw, go) : Vector2.Zero, yaw, 0f, CommandButtons.None);
            });
            return before - sim.Vitals.Health;
        }
    }

    [Fact]
    public void Yang_RunsDownWhoeverStandsStill_AndPastWhoeverStepsAside_WithTheLightsOnForIt()
    {
        Assert.True(Hurt(steps: false) > 0f);
        Assert.Equal(0f, Hurt(steps: true));

        static float Hurt(bool steps)
        {
            (GameSim sim, TwinState yang) = Fight(yang: true, at: new Vector3(0f, 0f, 14f));
            Assert.True(sim.PowerIsOff(Ballroom.Cut));
            (yang.ChargeDue, yang.ChargeAt) = (true, 0.0);
            Until(sim, () => yang.Act == TwinAct.Warning, 30f);
            sim.Step(PlayerCommand.Idle, Step);
            Assert.False(sim.PowerIsOff(Ballroom.Cut));
            float before = sim.Vitals.Health;
            Until(sim, () => yang.Act == TwinAct.Open, 10f, unhurt: false, () =>
            {
                // Square on to her, and a step to the side as she sets off.
                Vector3 to = sim.Guards.EyeOf(yang.Guard) - sim.ViewEye;
                float yaw = yang.Act == TwinAct.Warning ? MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - sim.Player.Yaw, MathF.Tau) : 0f;
                return new PlayerCommand(steps && yang.Act == TwinAct.Charging ? new Vector2(1f, 0f) : Vector2.Zero, yaw, 0f, CommandButtons.None);
            });
            float lost = before - sim.Vitals.Health;
            Until(sim, () => sim.PowerIsOff(Ballroom.Cut), 2f);
            return lost;
        }
    }

    [Fact]
    public void NothingElse_PutsHerDown()
    {
        (GameSim sim, TwinState yin) = Fight(yang: false);
        Until(sim, () => yin.Act == TwinAct.Firing, 20f);
        int figure = sim.Guards.All[yin.Guard].Figure;
        Assert.False(sim.Guards.OnStruck(figure, sim.Player.Position, sim.Seconds, sim.Events, certain: true));
        Assert.False(sim.Guards.OnSlashed(figure, sim.Player.Position, 1000f, sim.Seconds, sim.Events));
        Assert.Equal(TwinHit.Turned, sim.Guards.TwinTakes(yin.Guard, 0f, BodyPart.Torso, sim.Events));
        Assert.False(sim.Figures.States[figure].IsDown);
        Assert.Equal(0, yin.PhasesLost);

        // A blow does count, in the one moment anything does.
        (yin.ChargeDue, yin.ChargeAt) = (true, 0.0);
        Until(sim, () => yin.Act == TwinAct.Open, 30f);
        sim.Guards.OnStruck(figure, sim.Player.Position, sim.Seconds, sim.Events);
        Assert.Equal(1, yin.PhasesLost);
    }

    [Fact]
    public void AnOpeningNobodyTakes_IsGone_AndSheComesAgain()
    {
        (GameSim sim, TwinState yin) = Fight(yang: false);
        (yin.ChargeDue, yin.ChargeAt) = (true, 0.0);
        Until(sim, () => yin.Act == TwinAct.Open, 30f);
        Until(sim, () => yin.Act != TwinAct.Open, 5f);
        Assert.Equal(0, yin.PhasesLost);
        Until(sim, () => yin.Charges == 2, 30f);
    }

    [Fact]
    public void Afterwards_TheLightsAreOn_AndBothAreGoneByTheWayTheyCame()
    {
        (GameSim sim, TwinState yang) = Fight(yang: true);
        Beat(sim, yang);
        Until(sim, () => sim.Twins == TwinsStage.Beaten, 2f);
        Assert.False(sim.PowerIsOff(Ballroom.Cut));
        Until(sim, () => sim.Twins == TwinsStage.Farewell, 40f);
        Assert.All(sim.Guards.Twins, twin => Assert.Equal(Ballroom.Balcony, sim.Level.Rooms[sim.Figures.States[sim.Guards.All[twin.Guard].Figure].Room].Def.Id));
        Until(sim, () => sim.Twins == TwinsStage.Over, 60f);
    }

    /// <summary>With a real gun and the bot behind it: Yin gets out of the way of a round and Yang turns one, and the music changes hands when they do.</summary>
    [Fact]
    public void RoundsFiredForReal_AreDodgedAndTurned_AndEachHasHerOwnMusic()
    {
        GameSim sim = Bays.NewSim(_level, TwinsBay.Bay, Difficulty.Agent, 1);
        TwinsBot bot = new(sim, BotSkill.Good, 1);
        (string Calm, string Tense) own = Music.ThemeOf(_level.Def.Id), yins = (Music.YinCalm, Music.YinTense), yangs = (Music.YangCalm, Music.YangTense);
        bool dodged = false, turned = false, leapt = false, landedHard = false;
        while (sim.Twins != TwinsStage.Over && sim.Seconds < 400.0)
        {
            sim.Events.Clear();
            sim.Step(bot.Next(), Step);
            sim.Vitals.Heal(1000f);
            dodged |= sim.Guards.Twins.Any(twin => !twin.IsYang && twin.Act == TwinAct.Evading);
            foreach (SimEvent simEvent in sim.Events)
            {
                turned |= simEvent.Kind == SimEventKind.RoundTurned && sim.YangsTurn;
                leapt |= simEvent.Kind == SimEventKind.TwinLeapt;
                landedHard |= simEvent is { Kind: SimEventKind.TwinLanded, Amount: > 0f };
            }

            (string, string) wanted = sim.Twins is TwinsStage.None or TwinsStage.Over ? own : sim.YangsTurn ? yangs : yins;
            Assert.Equal(wanted, SoundDirector.ThemeNow(sim));
            Assert.Equal(sim.TwinsFight, SoundDirector.WideOpen(sim));
        }

        Assert.Equal(TwinsStage.Over, sim.Twins);
        Assert.True(dodged && turned && leapt && landedHard, $"dodged {dodged}, turned {turned}, leapt {leapt}, landed hard {landedHard}");
    }

    /// <summary>Gavin, 2 Jan 2027: "when they jump long distances, have them flip a few times instead, long jumps are unrealistic".</summary>
    [Fact]
    public void NobodyJumpsFar_AndYinCrossesTheFloorByHandsprings()
    {
        const float furthest = 5.5f;
        GameSim sim = Bays.NewSim(_level, TwinsBay.Bay, Difficulty.Agent, 2);
        TwinsBot bot = new(sim, BotSkill.Good, 2);
        Vector3?[] leftFloorAt = new Vector3?[2];
        int tumbles = 0, mostFlips = 0, flips = 0;
        bool tumbling = false;
        while (sim.Twins != TwinsStage.Over && sim.Seconds < 400.0)
        {
            sim.Events.Clear();
            sim.Step(bot.Next(), Step);
            sim.Vitals.Heal(1000f);
            for (int i = 0; i < 2; i++)
            {
                TwinState twin = sim.Guards.Twins[i];
                Vector3 at = sim.Figures.States[sim.Guards.All[twin.Guard].Figure].Position;
                if (twin.Act == TwinAct.Flying)
                {
                    leftFloorAt[i] ??= at;
                }
                else if (leftFloorAt[i] is Vector3 from)
                {
                    float metres = Vector2.Distance(new Vector2(from.X, from.Z), new Vector2(at.X, at.Z));
                    Assert.True(metres <= furthest, $"{(twin.IsYang ? "Yang" : "Yin")} jumped {metres:0.0} m in {sim.Twins}.");
                    leftFloorAt[i] = null;
                }
            }

            bool now = sim.Guards.Twins[0].Act == TwinAct.Tumbling;
            flips = now ? flips + sim.Events.Count(simEvent => simEvent.Kind == SimEventKind.TwinLeapt) : 0;
            mostFlips = Math.Max(mostFlips, flips);
            tumbles += now && !tumbling ? 1 : 0;
            tumbling = now;
            Assert.NotEqual(TwinAct.Tumbling, sim.Guards.Twins[1].Act);
        }

        Assert.Equal(TwinsStage.Over, sim.Twins);
        Assert.True(tumbles >= 3 && mostFlips >= 3, $"{tumbles} runs of handsprings, {mostFlips} in the longest.");
    }

    /// <summary>Gavin, 2 Jan 2027: "their voice lines also need to flow on from each other more naturally". Each starts as the clip before it ends.</summary>
    [Fact]
    public void TheirLines_AreTimedByTheirClips()
    {
        string folder = Path.Combine(Path.GetDirectoryName(SilverSight.Game.Art.TextureFiles.FindTexturesFolder()!)!, "voices");
        TwinsDef def = Ballroom.Twins;
        foreach (TwinLine line in (TwinLine[])[.. def.Greeting, .. def.Between, .. def.Beaten, .. def.Farewell])
        {
            string file = Path.Combine(folder, Voices.Name(line.Yang ? "yg" : "yn", line.Text) + ".wav");
            Assert.True(SilverSight.Engine.Audio.WavFile.TryRead(file, out short[] samples, out int rate, out string why), $"{line.Text}: {why}");
            Assert.InRange(line.Seconds - samples.Length / (float)rate, -0.03f, 0.03f);
        }
    }

    /// <summary>The dark is one to see in (Gavin, 2 Jan 2027: "we can still just see it, no goggles needed").</summary>
    [Fact]
    public void ThereAreNoGoggles() => Assert.Null(_level.Def.Mission!.Goggles);

    [Fact]
    public void TheBayForYangAlone_GoesStraightToHer()
    {
        List<string> problems = [];
        Level level = Bays.BuildRig(TwinsBay.YangBay, RigTime.Night, -1, problems);
        Assert.Empty(problems);
        GameSim sim = Bays.NewSimAt(level, TwinsBay.YangBay, Difficulty.Agent, new Vector3(0f, 0f, 17f), 0f);
        Until(sim, () =>
        {
            Assert.NotEqual(TwinsStage.YinFights, sim.Twins);
            return sim.Twins == TwinsStage.YangFights;
        }, 25f);
        Assert.Equal(0, sim.Guards.Twins[0].PhasesLost);
    }

    [Fact]
    public void TheirSwords_AreStraightOnes_AndNobodyElsesAre()
    {
        Assert.Contains(FigureView.SwordOf("yin"), FigureView.HeldGunIds);
        Assert.Equal(FigureView.SwordOf("yin"), FigureView.SwordOf("yang"));
        Assert.NotEqual(FigureView.SwordOf("yin"), FigureView.SwordOf("sword_guard"));
    }

    [Fact]
    public void TheSameRun_IsTheSameTwice()
    {
        Assert.Equal(Play(), Play());

        static string Play()
        {
            GameSim sim = Bays.NewSim(_level, TwinsBay.Bay, Difficulty.Agent, 5);
            TwinsBot bot = new(sim, BotSkill.Good, 5);
            for (int i = 0; i < 60 * 60; i++)
            {
                sim.Events.Clear();
                sim.Step(bot.Next(), Step);
            }

            return $"{sim.Player.Position} {sim.Vitals.Health} {string.Join(",", sim.Guards.Twins.Select(twin => $"{twin.Act} {twin.Health} {sim.Guards.EyeOf(twin.Guard)}"))}";
        }
    }
}
