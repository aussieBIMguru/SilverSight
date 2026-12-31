using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using Silo = SilverSight.Sim.Levels.Countdown;

namespace SilverSight.Tests.Levels;

/// <summary>
/// COUNTDOWN's own rules, one test each: the count (it starts, is added to, stops, runs out and says
/// why), Ellery's code, Varrick on the loudspeakers, the glass, the shutter and the telephone. What R36
/// brought (the boards, his end, the way out) is in <see cref="CountdownEscapeTests"/>.
/// </summary>
public sealed class CountdownRuleTests
{
    private const float Step = CountdownTests.Step;

    /// <summary>Marks a launch terminal as worked, as holding Use at it would.</summary>
    internal static void Work(GameSim sim, int gantry)
    {
        sim.Devices.Status[CavesRun.Device(sim.Level, Silo.Terminal(gantry))].Opened = true;
        CountdownTests.Run(sim, 0.1f);
    }

    /// <summary>Cuts all four junction boxes, as holding Use at each would.</summary>
    internal static void CutBoxes(GameSim sim)
    {
        foreach (string box in Silo.Boxes)
        {
            sim.Devices.Status[CavesRun.Device(sim.Level, box)].State = DeviceState.Off;
        }

        CountdownTests.Run(sim, 0.1f);
    }

    [Theory]
    [InlineData("agent", 90f, 70f, 100f)]
    [InlineData("secret", 130f, 65f, 95f)]
    [InlineData("covert", 120f, 60f, 85f)]
    public void TheCount_StartsWithTheMission_EachTerminalAddsToIt_UpToACap_AndTheThirdStopsIt(string clearance, float start, float adds, float most)
    {
        // R36: the numbers are Gavin's note ("the timer wasn't even close to being a threat"), and so is
        // the cap: worked quickly, the terminals bank no more than it allows. They were 180 +180 and no cap.
        Level level = CountdownTests.Build();
        GameSim sim = CountdownTests.Quiet(level, clearance);
        Assert.Null(sim.Waiting);
        sim.Step(PlayerCommand.Idle, Step);

        // It is running from the first step, and it is what the top of the screen counts.
        Assert.Equal(GameSim.ClockPhase.Running, sim.ClockPhaseOf(Silo.LaunchClock));
        Assert.Equal("LAUNCH", sim.Waiting?.Label);
        Assert.Equal(start, sim.Waiting!.Value.Seconds, 0.05f);
        SilverSight.Game.Hud.HudState hud = new SilverSight.Game.Hud.HudDirector().Build(sim, Vector2.Zero, scoped: false);
        Assert.Equal("LAUNCH", hud.Waiting);
        Assert.Equal(start, hud.WaitingSeconds, 0.05f);
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.ClockStarted);
        CountdownTests.Run(sim, 10f);
        Assert.Equal(start - 10f, sim.ClockLeft(Silo.LaunchClock), 0.1f);
        Assert.Equal(0, sim.ClockAdds);

        // The first two put it back, once each; working one twice adds nothing more.
        // Worked with twenty seconds left, the first adds all it has; the second, too soon after, only
        // as much as the cap lets it.
        CountdownTests.Run(sim, start - 30f);
        Work(sim, 3);
        Assert.Equal(20f + adds, sim.ClockLeft(Silo.LaunchClock), 0.2f);
        Assert.Equal(1, sim.ClockAdds);
        CountdownTests.Run(sim, 5f);
        Assert.Equal(1, sim.ClockAdds);
        Assert.True(15f + adds * 2f > most, "This is not a test of the cap.");
        Work(sim, 2);
        Assert.Equal(most, sim.ClockLeft(Silo.LaunchClock), 0.15f);
        Assert.Equal(2, sim.ClockAdds);
        Assert.Contains(sim.Messages, message => message.Contains("THE COUNT IS PUT BACK"));

        // The third stops it, for good.
        Work(sim, 1);
        CountdownTests.Run(sim, 0.1f);
        Assert.Equal(GameSim.ClockPhase.Stopped, sim.ClockPhaseOf(Silo.LaunchClock));
        float stoppedAt = sim.ClockLeft(Silo.LaunchClock);
        Assert.InRange(stoppedAt, most - 1f, most);

        // What the top of the screen counts now is the pit's gate on its way up (R34), and then nothing.
        Assert.Equal(GameSim.ShutterLabel, sim.Waiting?.Label);
        Assert.InRange(sim.Waiting!.Value.Seconds, 1f, Silo.GateSeconds + 0.1f);
        Assert.Contains("THE COUNT HAS STOPPED", sim.Messages);
        CountdownTests.Run(sim, 20f);
        Assert.Null(sim.Waiting);
        Assert.Equal(stoppedAt, sim.ClockLeft(Silo.LaunchClock));
        Assert.Null(sim.Mission.FailedBecause);
        Assert.True(sim.Mission.CanBeCompleted);
    }

    [Theory]
    [InlineData("agent")]
    [InlineData("covert")]
    public void IfTheCountRunsOut_TheMissileGoes_TheMissionFails_AndTheScreenSaysWhy(string clearance)
    {
        Level level = CountdownTests.Build();
        GameSim sim = CountdownTests.Quiet(level, clearance);
        float start = Silo.StartSeconds[Mission.RankOf(clearance)];
        CountdownTests.Run(sim, start - 5f);
        Assert.Equal(GameSim.ClockPhase.Running, sim.ClockPhaseOf(Silo.LaunchClock));
        Assert.Null(sim.Mission.FailedBecause);
        // Said aloud by the base itself (R36), where a line on the screen read "LAUNCH: 60 SECONDS".
        Assert.Contains(Mission.SpeakerPrefix + "LAUNCH IN ONE MINUTE.", sim.Messages);
        Assert.Contains(Mission.SpeakerPrefix + "LAUNCH IN TEN SECONDS.", sim.Messages);
        int[] missile = [.. Enumerable.Range(0, level.Props.Count).Where(i => level.Props[i].Def.Id.StartsWith("missile.", StringComparison.Ordinal))];
        Assert.All(missile, prop => Assert.False(sim.State.PropGone[prop]));

        CountdownTests.Run(sim, 6f);
        Assert.Equal(GameSim.ClockPhase.RanOut, sim.ClockPhaseOf(Silo.LaunchClock));
        Assert.Equal(0f, sim.ClockLeft(Silo.LaunchClock));
        Assert.Null(sim.Waiting);
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.ClockRanOut);

        // It is seen to go (R34): a second after the count ran out every piece of it is on its way up,
        // all by the same amount, and still there; it climbs faster and faster; and when its tail is
        // out of the top of the silo it is gone. R31 took it away between two frames.
        Assert.All(missile, prop => Assert.False(sim.State.PropGone[prop]));
        float early = sim.State.PropLift[missile[0]];
        Assert.InRange(early, 0.3f, 3f);
        Assert.All(missile, prop => Assert.Equal(early, sim.State.PropLift[prop]));
        CountdownTests.Run(sim, 2f);
        float later = sim.State.PropLift[missile[0]];
        Assert.True(later > early * 4f, $"It is not gathering speed: {early:0.0} m, then {later:0.0} m two seconds on.");
        Assert.True(sim.State.PropAway(missile[0]), "Its body is still in the way of a bullet where it stood.");
        CountdownTests.Run(sim, Silo.MissileRiseSeconds);
        Assert.All(missile, prop => Assert.True(sim.State.PropGone[prop]));
        Assert.Equal(0, sim.PropsMoving);
        Assert.True(0.5f * Silo.MissileRisePull * Silo.MissileRiseSeconds * Silo.MissileRiseSeconds > Silo.SiloTop - Silo.MissileFoot, "It is taken away before its tail is out of the silo.");

        // The mission has failed and says why while the missile climbs; nobody is dead of it.
        Assert.Equal(ObjectiveState.Failed, sim.Mission.StateOf("stop"));
        Assert.False(sim.Mission.CanBeCompleted);
        Assert.Equal("STOP THE LAUNCH AT GANTRY ONE'S CLAMPS: " + Silo.MissileGone, sim.Mission.FailedBecause);
        Assert.Equal(sim.Mission.FailedBecause, new SilverSight.Game.Hud.HudDirector().Build(sim, Vector2.Zero, scoped: false).MissionFailedWhy);
        Assert.False(sim.PlayerDead);
        Assert.Equal(MissionOutcome.Playing, sim.Mission.Outcome);

        // And then it is over (Gavin, 28 Dec 2026), with nobody dead.
        CountdownTests.Run(sim, 1f);
        Assert.Equal(MissionOutcome.Failed, sim.Mission.Outcome);
        Assert.Equal(Silo.MissileGone, sim.Mission.EndedBy);
        Assert.False(sim.PlayerDead);

        // Working the terminals afterwards changes nothing.
        Work(sim, 3);
        Work(sim, 2);
        Work(sim, 1);
        Assert.Equal(GameSim.ClockPhase.RanOut, sim.ClockPhaseOf(Silo.LaunchClock));
        Assert.Equal(ObjectiveState.Failed, sim.Mission.StateOf("stop"));
    }

    /// <summary>"If the countdown lands you get a taunt as it launches and fail the mission after": he is heard, once, over nothing else of his.</summary>
    [Fact]
    public void AsTheMissileGoes_VarrickHasTheLastWord_AndHasFinishedItBeforeTheMissionIsOver()
    {
        GameSim sim = CountdownTests.Quiet(CountdownTests.Build(), "agent");
        CountdownTests.Run(sim, Silo.StartSeconds[0] - GameSim.TauntHushSeconds + 0.5f);
        int before = sim.TannoyLines;
        CountdownTests.Run(sim, GameSim.TauntHushSeconds - 1f);
        Assert.Equal(before, sim.TannoyLines);
        Assert.NotEqual(Silo.LaunchTaunt, sim.TannoyLast);
        CountdownTests.Run(sim, 1f);
        Assert.Equal(Silo.LaunchTaunt, sim.TannoyLast);
        Assert.Contains(sim.Guards.Spoken, line => line.Text == Silo.LaunchTaunt);
        CountdownTests.Run(sim, Silo.LaunchFailSeconds + 1f);
        Assert.Equal(Silo.LaunchTaunt, sim.TannoyLast);
        Assert.Equal(before, sim.TannoyLines);
        Assert.True(GameSim.AirSeconds(Silo.LaunchTaunt.Length) < Silo.LaunchFailSeconds + 1f, "The form comes up over his last word.");
    }

    [Fact]
    public void ElleryAlive_HerCodeAddsTwoMinutes_Once_AndHerLastWordsAreComeHome()
    {
        // The switch is off in the plain bay and on in hers.
        GameSim without = CountdownTests.Quiet(CountdownTests.Build(), "secret");
        GameSim with = CountdownTests.Quiet(CountdownTests.Build(Silo.ElleryBay), "secret", Silo.ElleryBay);
        CountdownTests.Run(without, Silo.ElleryAtSeconds + 2f);
        CountdownTests.Run(with, Silo.ElleryAtSeconds - 1f);
        Assert.Equal(0, with.ClockAdds);
        CountdownTests.Run(with, 3f);

        Assert.Equal(0, without.ClockAdds);
        Assert.Equal(1, with.ClockAdds);
        Assert.Equal(without.ClockLeft(Silo.LaunchClock) + Silo.ElleryAdds, with.ClockLeft(Silo.LaunchClock), 0.05f);
        string said = Mission.RadioPrefix + Silo.ElleryLine.ToUpperInvariant();
        Assert.Contains(said, with.Messages);
        Assert.EndsWith("COME HOME.", said);
        Assert.DoesNotContain(said, without.Messages);

        // Once: a minute later nothing more has come of it.
        CountdownTests.Run(with, 60f);
        Assert.Equal(1, with.ClockAdds);
        Assert.Single(with.Messages, message => message == said);
    }

    [Fact]
    public void VarrickIsNeverQuiet_HisLinesFollowHowFarDownYouAre_AndHeStopsWhenHisShuttersGo()
    {
        // With Ellery's two minutes: R36's count is not long enough to hear a whole set out without them.
        Level level = CountdownTests.Build(Silo.ElleryBay);
        GameSim sim = CountdownTests.Quiet(level, "agent", Silo.ElleryBay);
        TannoyDef tannoy = level.Def.Mission!.Tannoy!;
        int varrick = CavesRun.Figure(level, Silo.Varrick);

        // His first line within a few seconds, and then one every so often, in order; each is a line of
        // the story in his own voice, at the player's ear, so it is read wherever the player is.
        // (It waits for the radio's opening line to be over.)
        CountdownTests.Run(sim, tannoy.FirstSeconds + 6f, () => sim.TannoyLines > 0);
        CountdownTests.Run(sim, 0.2f);
        Assert.Equal(1, sim.TannoyLines);
        Assert.Equal(Silo.VarrickAtTheTop[0], sim.TannoyLast);
        SpokenLine first = Assert.Single(sim.Guards.Spoken, line => line.Story);
        Assert.Equal(People.SpeakerOf(varrick), first.Guard);
        Assert.Equal(sim.Player.Eye, first.Position);
        CountdownTests.Run(sim, tannoy.EverySeconds * 2f);
        Assert.Equal(3, sim.TannoyLines);
        Assert.Equal(Silo.VarrickAtTheTop[2], sim.TannoyLast);

        // A terminal worked, and within a few seconds he has something to say about it.
        Work(sim, 3);
        CountdownTests.Run(sim, 8f);
        Assert.Equal(Silo.VarrickAfterGuidance[0], sim.TannoyLast);

        // A set that is used up is not gone round again; the pit's is.
        CountdownTests.Run(sim, tannoy.EverySeconds * (Silo.VarrickAfterGuidance.Length + 2));
        Assert.Equal(Silo.VarrickAfterGuidance[^1], sim.TannoyLast);
        Work(sim, 2);
        Work(sim, 1);
        CountdownTests.Run(sim, 8f + tannoy.EverySeconds * (Silo.VarrickInThePit.Length + 1));
        Assert.Contains(sim.TannoyLast, Silo.VarrickInThePit);
        int said = sim.TannoyLines;
        Assert.True(said > 4 + Silo.VarrickAfterGuidance.Length + Silo.VarrickInThePit.Length);

        // His shutters go: the loudspeakers have nothing more, and the telephone has him.
        CutBoxes(sim);
        CountdownTests.Run(sim, Silo.GunsTurnSeconds - 1f);
        Assert.Equal(said, sim.TannoyLines);
        Assert.Equal(said + Silo.VarrickOnTheTelephone.Length, sim.Guards.Spoken.Count(line => line.Story));
        Assert.Equal(Silo.VarrickOnTheTelephone[^1].Text, sim.Guards.Spoken.Last(line => line.Story).Text);
    }

    [Fact]
    public void VarrickNeverStartsALine_WhileTheRadioOrTheBaseIsSpeaking()
    {
        // Gavin, 26 Dec 2026: "the audio of radio vs varrick overlapping in countdown".
        Level level = CountdownTests.Build(Silo.ElleryBay);
        GameSim sim = CountdownTests.Quiet(level, "agent", Silo.ElleryBay);
        int varrick = People.SpeakerOf(CavesRun.Figure(level, Silo.Varrick)), messages = 0, spoken = 0, radio = 0, his = 0;
        double clear = 0.0, hisEnd = 0.0;

        // How long a clip lasts as the game plays it, from the file and its own rate, static and all.
        double Clip(string text, params string[] voices)
        {
            string? file = voices.Select(voice => Path.Combine(RepoPaths.Root, "assets", "voices", SilverSight.Game.Audio.Voices.Name(voice, text) + ".wav")).FirstOrDefault(File.Exists);
            Assert.True(file is not null, $"No clip of '{text}'.");
            Assert.True(SilverSight.Engine.Audio.WavFile.TryRead(file, out short[] samples, out int rate, out string why), why);
            return SilverSight.Game.Audio.VoiceEffects.For(Path.GetFileNameWithoutExtension(file), samples, rate).Length / (double)rate;
        }

        // Someone else begins: they must be done inside the time the sim allows them, and he is cut off.
        void Begins(string text, params string[] voices)
        {
            double seconds = Clip(text, voices);
            Assert.True(seconds <= GameSim.AirSeconds(text.Length), $"'{text}' lasts {seconds:0.00} s, longer than is allowed for it.");
            clear = Math.Max(clear, sim.Seconds + seconds);
            hisEnd = sim.Seconds;
        }

        void Listen(float seconds)
        {
            for (double until = sim.Seconds + seconds; sim.Seconds < until;)
            {
                CountdownTests.Run(sim, 1f / 60f);
                for (; spoken < sim.Guards.Spoken.Count; spoken++)
                {
                    SpokenLine line = sim.Guards.Spoken[spoken];
                    if (line.Story && line.Guard == varrick)
                    {
                        his++;
                        Assert.True(sim.Seconds >= clear, $"At {sim.Seconds:0.0} s he says '{line.Text}' over a voice that is not done until {clear:0.0} s.");
                        Assert.True(sim.Seconds >= hisEnd, $"At {sim.Seconds:0.0} s he says '{line.Text}' over his own last line, which ends at {hisEnd:0.0} s.");
                        hisEnd = sim.Seconds + Clip(line.Text, "v") - SilverSight.Game.Audio.VoiceEffects.SpeakerTailSeconds;
                    }
                }

                for (; messages < sim.Messages.Count; messages++)
                {
                    string message = sim.Messages[messages];
                    if (message.StartsWith(Mission.RadioPrefix, StringComparison.Ordinal))
                    {
                        radio++;
                        Begins(message[Mission.RadioPrefix.Length..], "radio", "er");
                    }
                    else if (message.StartsWith(Mission.SpeakerPrefix, StringComparison.Ordinal))
                    {
                        Begins(message[Mission.SpeakerPrefix.Length..], "x");
                    }
                }
            }
        }

        // The whole of it, from stepping out of the lift (which has the radio's first line) to the
        // telephone being put down.
        Assert.True(new CavesRun(sim).Try(0f, -14f, 3f), "Could not step out of the lift.");
        Listen(45f);
        for (int terminal = 3; terminal >= 1; terminal--)
        {
            Work(sim, terminal);
            Listen(30f);
        }

        CutBoxes(sim);
        Listen(Silo.GunsTurnSeconds);
        Assert.True(radio >= 6 && his >= 12, $"{radio} on the radio, {his} from him.");
    }

    [Fact]
    public void BreakingAllFourBoxes_OpensTheBooth_HeTelephones_AndTheBasesOwnGunsTurnOnHim()
    {
        Level level = CountdownTests.Build();
        GameSim sim = CountdownTests.Quiet(level, "agent");
        int varrick = CavesRun.Figure(level, Silo.Varrick);
        int shutter = Devices.DoorNear(level, Silo.ShutterDoor, 1f), trench = Devices.DoorNear(level, Silo.TrenchDoor, 1f);
        Work(sim, 3);
        Work(sim, 2);
        Work(sim, 1);

        // Three boxes are not four: shot or cut, each counts, and nothing happens until the last.
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("shutters"));
        sim.Devices.OnBulletHit(level.Def.Devices[CavesRun.Device(level, Silo.Boxes[0])].Position, sim.Events, sim.Messages);
        Assert.Equal(DeviceState.Broken, sim.Devices.Status[CavesRun.Device(level, Silo.Boxes[0])].State);
        sim.Devices.Status[CavesRun.Device(level, Silo.Boxes[1])].State = DeviceState.Off;
        sim.Devices.Status[CavesRun.Device(level, Silo.Boxes[2])].State = DeviceState.Off;
        CountdownTests.Run(sim, 2f);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("shutters"));
        Assert.False(sim.ReckoningBegun);
        Assert.True(sim.State.DoorLocked[shutter]);
        Assert.Equal(0f, sim.State.DoorOpen[shutter]);

        // The fourth: the shutter is let go and goes up by itself, and he is on the telephone.
        sim.Devices.OnBulletHit(level.Def.Devices[CavesRun.Device(level, Silo.Boxes[3])].Position, sim.Events, sim.Messages);
        CountdownTests.Run(sim, 5.5f);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("shutters"));
        Assert.True(sim.ReckoningBegun);
        Assert.False(sim.State.DoorLocked[shutter]);
        Assert.True(sim.State.DoorOpen[shutter] > 0.9f, "The shutter did not go up by itself.");
        Assert.Contains("THE SHUTTER IS UP: HE IS ON THE TELEPHONE", sim.Messages);
        Assert.True(sim.Figures.States[varrick].IsAlive);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("varrick"));
        Assert.True(sim.State.DoorLocked[trench]);

        // He is seen to do it (R34): at the microphone until now, then on the telephone, then with the
        // receiver down when nobody is there.
        Assert.Equal("telephone", sim.Figures.States[varrick].ClipName);
        CountdownTests.Run(sim, Silo.VarrickOnTheTelephone[^1].AtSeconds - 5.5f + 0.5f);
        Assert.Equal("telephone_dead", sim.Figures.States[varrick].ClipName);

        // Then the base's own guns (R36; it was a floor that dropped): two that have looked out at the
        // pit all this time swing round and bear on him, hold for a moment, and fire.
        FigureState he = sim.Figures.States[varrick];
        Vector3 stood = he.Position;
        float Off(int gun) => MathF.Acos(Math.Clamp(Vector3.Dot(TurretDef.Direction(sim.Turrets[gun].Yaw, sim.Turrets[gun].Pitch),
            Vector3.Normalize(he.Position + Vector3.UnitY * 1.25f - level.Def.Mission!.Turrets[gun].Pivot)), -1f, 1f));
        Assert.Equal(2, sim.Turrets.Count);
        Assert.All(sim.Turrets, gun => Assert.Equal(-1, gun.Target));
        Assert.All((int[])[0, 1], gun => Assert.True(Off(gun) > 1.2f, $"Gun {gun + 1} is pointed at him before it has been turned on him."));
        CountdownTests.Run(sim, Silo.GunsFireSeconds - Silo.VarrickOnTheTelephone[^1].AtSeconds - 0.5f - 0.2f);
        Assert.True(sim.ReckoningTurned);
        Assert.Contains(Silo.VarrickEnds(ReckoningMeans.Guns).Turn, sim.Messages);
        Assert.All((int[])[0, 1], gun => Assert.True(Off(gun) < 0.06f, $"Gun {gun + 1} has not come round to him by the time it is to fire."));
        Assert.All(sim.Turrets, gun => Assert.Equal(0, gun.Shots));
        Assert.True(he.IsAlive);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("varrick"));

        CountdownTests.Run(sim, Silo.VarrickDeadBySeconds - Silo.GunsFireSeconds + 0.3f);
        Assert.True(sim.ReckoningDone);
        Assert.All(sim.Turrets, gun => Assert.True(gun.Shots > 0, "One of the guns never fired."));

        // He lies where he stood, behind glass that has starred and holds, and it is nobody's kill.
        Assert.False(he.IsAlive);
        Assert.False(he.Absent);
        Assert.True(Vector3.Distance(stood, he.Position) < 1.5f);
        Assert.False(sim.State.PropGone[CavesRun.Prop(level, Silo.BoothGlassId)]);
        Assert.True(sim.ReckoningStars > 0);
        Assert.Contains(Silo.VarrickEnds(ReckoningMeans.Guns).End, sim.Messages);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("varrick"));
        Assert.Equal(0, sim.Mission.Stats.Kills);
        Assert.False(sim.PlayerDead);

        // And the trench is open.
        CountdownTests.Run(sim, 3f);
        Assert.False(sim.State.DoorLocked[trench]);
        Assert.True(sim.State.DoorOpen[trench] > 0.9f);
        Assert.Contains("THE FLAME TRENCH IS OPEN", sim.Messages);
    }

    [Fact]
    public void TheGlassStopsEverything_FromTheApronAndFromTheVestibule_SoHeIsNeverShot_AndTheTelephoneHasHim()
    {
        Level level = CountdownTests.Build();
        GameSim sim = Bays.NewSimAt(level, Silo.Bay, Difficulty.Agent, new Vector3(0f, Silo.PitY, -16.9f), MathF.PI);
        sim.Guards.Frozen = true;
        CavesRun run = new(sim);
        run.SendSoldiersAway();
        int varrick = CavesRun.Figure(level, Silo.Varrick);
        Vector3 chest = sim.Figures.States[varrick].Position + Vector3.UnitY * 1.3f;

        // Nothing gets through the glass, though he is in plain view behind it: a magazine at his chest
        // from the apron leaves him as he was, and the glass with him.
        Assert.False(level.HasLineOfSight(sim.State, sim.Player.Eye, chest, sim.Player.Room));
        run.Walk((2.6f, -17.4f));
        run.FireAt(chest, 12, () => !sim.Figures.States[varrick].IsAlive);
        Assert.Equal(Figures.FullHealth, sim.Figures.States[varrick].Health);
        Assert.False(sim.State.PropGone[CavesRun.Prop(level, Silo.BoothGlassId)]);
        Assert.False(run.Try(2.6f, -21f, 2f), "Walked through the booth's glass.");

        // The shutter is shut until the boxes are cut. Then the vestibule is open, and it is as far as
        // anyone gets (R34): there is the same glass between it and him. R31 had a doorway there, and
        // he could be shot the moment the shutter was up, before he had said a word into the telephone.
        run.Walk((6f, -17.4f));
        Assert.False(run.Try(6f, -21.5f, 3f), "Walked through the shutter.");
        sim.Devices.Status[CavesRun.Device(level, Silo.Terminal(3))].Opened = true;
        run.Wait(0.1f);
        sim.Devices.Status[CavesRun.Device(level, Silo.Terminal(2))].Opened = true;
        run.Wait(0.1f);
        sim.Devices.Status[CavesRun.Device(level, Silo.Terminal(1))].Opened = true;
        run.Wait(0.1f);
        foreach (string box in Silo.Boxes)
        {
            sim.Devices.Status[CavesRun.Device(level, box)].State = DeviceState.Off;
        }

        run.Wait(2.5f);
        run.Walk((6f, -18.4f), (6f, -21.9f));
        Assert.Equal(Silo.Vestibule, run.Room);
        Assert.False(run.Try(2.2f, -22.4f, 3f), "Walked out of the vestibule onto the booth's floor.");
        Assert.Equal(Silo.Vestibule, run.Room);
        chest = sim.Figures.States[varrick].Position + Vector3.UnitY * 1.3f;
        Assert.False(level.HasLineOfSight(sim.State, sim.Player.Eye, chest, sim.Player.Room), "There is a line for a bullet from the vestibule to Varrick.");
        run.FireAt(chest, 12, () => !sim.Figures.States[varrick].IsAlive);
        Assert.Equal(Figures.FullHealth, sim.Figures.States[varrick].Health);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("varrick"));

        // So every line of the telephone is said, the guns take him and nobody else (the player is a pane
        // of glass away), and it is nobody's kill.
        run.Wait(Silo.VarrickDeadBySeconds + 1f,() => sim.Mission.StateOf("varrick") == ObjectiveState.Done);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("varrick"));
        Assert.Equal(Silo.VarrickOnTheTelephone.Length, sim.Guards.Spoken.Count(line => line.Story && Silo.VarrickOnTheTelephone.Any(said => said.Text == line.Text)));
        Assert.False(sim.PlayerDead);
        Assert.Equal(0, sim.Mission.Stats.Kills);
    }

    [Fact]
    public void EachStageBelow_IsNowhereUntilItsGateIsUp_AndThenAPairComesUpTheStair()
    {
        // Live. Nobody below a gate is there while it rises (R36; Gavin: "the guards that are behind the
        // slow blast doors just hang out there and can get shot"): gantry two's men, and the pair on the
        // east stair, appear when gantry three's gate is up far enough to get under. R34 had them there
        // as it let go. The pair by the lift, behind you, still comes in the wait.
        Level level = CountdownTests.Build();
        GameSim sim = Bays.NewSim(level, Silo.Bay, Difficulty.Agent);
        bool Here(string id) => !sim.Figures.States[CavesRun.Figure(level, id)].Absent;
        CountdownTests.Run(sim, 2f);
        Assert.True(Here("g3.1") && Here("control.1"));
        Assert.False(Here("g2.1") || Here("g1.1") || Here("pump.1") || Here("pit.1") || Here("trench.1") || Here($"party.{Silo.PartyEast}.1"));
        Assert.Equal(0, sim.DoorsLetGo);

        sim.Devices.Status[CavesRun.Device(level, Silo.Terminal(3))].Opened = true;
        CountdownTests.Run(sim, 0.5f);
        Assert.Equal(1, sim.DoorsLetGo);
        Assert.Contains("THE GATE TO THE EAST STAIR IS GOING UP", sim.Messages);
        Assert.False(Here("g2.1") || Here("g2.4") || Here("g1.1") || Here("pit.1") || Here($"party.{Silo.PartyEast}.1"));

        // The gate is a blast door on a motor (R34): it takes a quarter of a minute to come up far
        // enough to get under, and in that time two come by the lift behind.
        int gate = Devices.DoorNear(level, Silo.GateThree, Silo.GantryThreeY + 1f);
        Assert.False(sim.State.DoorLocked[gate]);
        Assert.True(sim.State.DoorOpen[gate] is > 0f and < DoorRules.BlocksBodiesBelow, "The gate is not on its way up.");
        CountdownTests.Run(sim, Silo.LiftPartySeconds + GameSim.PartyHoldSeconds + 1f, () => sim.PartiesOut > 0);
        Assert.Equal(1, sim.PartiesOut);
        Assert.True(Here($"party.{Silo.PartyLift}.1") && Here($"party.{Silo.PartyLift}.2"));
        Assert.Contains("THE LIFT HAS BROUGHT TWO MORE: BEHIND YOU", sim.Messages);
        Assert.False(Here($"party.{Silo.PartyEast}.1") || Here("g2.1"));
        Assert.True(sim.State.DoorOpen[gate] < DoorRules.BlocksBodiesBelow, "The gate was up before anyone had time to come.");

        // (The lift's pair are on the player, who is kept alive: nobody comes for the dead.)
        CountdownTests.Run(sim, Silo.GateSeconds, () =>
        {
            sim.Vitals.AddArmour(100f);
            return sim.PartiesOut > 1;
        });
        Assert.True(sim.State.DoorOpen[gate] >= DoorRules.BlocksBodiesBelow, "The gate never came up.");
        CountdownTests.Run(sim, 0.1f);
        Assert.True(Here($"party.{Silo.PartyEast}.1") && Here($"party.{Silo.PartyEast}.2") && Here("g2.1") && Here("g2.4"));
        Assert.Contains("TWO MORE, COMING UP THE EAST STAIR", sim.Messages);
        Assert.False(Here($"party.{Silo.PartyWest}.1"));
    }

    [Fact]
    public void TheNumberHeDialled_IsInTheVestibule_ForWhoeverGoesIn()
    {
        Level level = CountdownTests.Build();
        ItemDef slip = level.Def.Items.Single(item => item.Id == Silo.Evidence);
        Assert.Equal(Silo.Vestibule, slip.Room);
        Assert.Equal(ItemKind.Quest, slip.Kind);
        GameSim sim = Bays.NewSimAt(level, Silo.Bay, Difficulty.Agent, new Vector3(6f, Silo.PitY, -21.5f), MathF.PI);
        sim.Guards.Frozen = true;
        CavesRun run = new(sim);
        run.Try(6.1f, -22.8f, 4f);
        run.Wait(0.5f);
        Assert.Contains(Silo.Evidence, sim.Devices.Quest);
    }
}
