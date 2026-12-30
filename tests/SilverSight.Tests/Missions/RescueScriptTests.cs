using System.Numerics;
using SilverSight.Engine.Audio;
using SilverSight.Game;
using SilverSight.Game.Audio;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using Xunit.Abstractions;

namespace SilverSight.Tests.Missions;

/// <summary>What is new in RESCUE (R58), one rule at a time: scenes from the player's eyes, the box, the walls, and who may be left to tell of it.</summary>
public sealed class RescueScriptTests(ITestOutputHelper output)
{
    private const float Step = 1f / 60f;

    private static readonly Level Built = Bays.BuildRig(Rescue.Bay, RigTime.Day, -1, []);

    private static readonly MissionDef Mission = Built.Def.Mission!;

    private static readonly PlayerCommand Press = PlayerCommand.Idle with { Buttons = CommandButtons.Use };

    private static GameSim Start(string clearance = "agent") => Bays.NewSim(Built, Rescue.Bay, Difficulty.Find(clearance), seed: 5u);

    private static GameSim At(Vector3 place, float yaw = 0f, string clearance = "agent") => Bays.NewSimAt(Built, Rescue.Bay, Difficulty.Find(clearance), place, yaw);

    private static List<string> Run(GameSim sim, float seconds, PlayerCommand? command = null, Func<bool>? until = null, Action? each = null)
    {
        List<string> said = [];
        for (int i = 0; i < seconds * 60f && until?.Invoke() != true; i++)
        {
            sim.Step(command ?? PlayerCommand.Idle, Step);
            said.AddRange(sim.Messages);
            sim.Messages.Clear();
            sim.Events.Clear();
            each?.Invoke();
        }

        return said;
    }

    private static FigureState Of(GameSim sim, string id) => sim.Figures.States[Enumerable.Range(0, sim.Level.Figures.Count).Single(i => sim.Level.Figures[i].Def.Id == id)];

    private static bool DoorLocked(GameSim sim, Vector2 door, float y) => sim.State.DoorLocked[SilverSight.Sim.Gear.Devices.DoorNear(sim.Level, door, y)];

    [Fact]
    public void TheTable_TakesTheControls_AndGivesThemBackInTheCorridor_WithTheDoorShutBehind()
    {
        GameSim sim = Start();
        List<string> said = Run(sim, 60f, PlayerCommand.Idle with { Move = Vector2.UnitY }, () => sim.Seconds > 1.0 && !sim.InScene);
        Assert.InRange(sim.Seconds, 45.0, 55.0);
        Assert.True(Vector3.Distance(sim.Player.Position, Mission.Scenes[0].LeavesAt!.Value) < 0.5f, $"left at {sim.Player.Position}");
        Assert.True(DoorLocked(sim, Rescue.ChamberDoor, sim.Player.Position.Y));

        // Everything said at the table is heard, in the order it is written.
        string[] lines = [.. Rescue.TheCues.Where(cue => cue.InScene == Rescue.TableScene).Select(cue => cue.Line)];
        Assert.Equal(8, lines.Length);
        Assert.Equal(lines, said.Select(one => lines.FirstOrDefault(line => one.Contains(line, StringComparison.OrdinalIgnoreCase))).OfType<string>());
    }

    /// <summary>The words are as long as whoever says them makes them: nobody at the table talks over the last.</summary>
    [Fact]
    public void NobodyIsTalkedOver_InAnyScene()
    {
        string folder = Path.Combine(RepoPaths.Root, "assets", "voices");
        foreach (IGrouping<string, RadioCueDef> scene in Rescue.TheCues.Where(cue => cue.InScene is not null).GroupBy(cue => cue.InScene!))
        {
            float free = 0f;
            foreach (RadioCueDef cue in scene.OrderBy(cue => cue.AfterSeconds))
            {
                string file = Path.Combine(folder, Voices.Name(cue.Voice!, cue.Line) + ".wav");
                Assert.True(WavFile.TryRead(file, out short[] samples, out int rate, out string why), $"{file}: {why}");
                output.WriteLine($"{scene.Key}: {cue.AfterSeconds:0.0} to {cue.AfterSeconds + samples.Length / (float)rate:0.0}: {cue.Line}");
                Assert.True(cue.AfterSeconds >= free, $"'{cue.Line}' begins at {cue.AfterSeconds}, and the one before ends at {free}");
                free = cue.AfterSeconds + samples.Length / (float)rate;
            }

            // And the scene waits for the last of it.
            Assert.True(Mission.Scenes.Single(one => one.Id == scene.Key).Seconds > free, scene.Key);
        }
    }

    /// <summary>The view turns to whoever is speaking, and goes out when Sparrow does: words that wait their turn come up to five seconds after the picture they belong to.</summary>
    [Fact]
    public void EveryLineAtTheTable_IsSaidAtItsOwnSecond()
    {
        GameSim sim = Start();
        Dictionary<string, float> said = [];
        for (int i = 0; i < 60 * 60 && (sim.InScene || i < 60); i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
            foreach (string message in sim.Messages)
            {
                said.TryAdd(message, sim.SceneSeconds);
            }

            sim.Messages.Clear();
        }

        foreach (RadioCueDef cue in Rescue.TheCues.Where(cue => cue.InScene == Rescue.TableScene))
        {
            float at = said.Single(one => one.Key.EndsWith(cue.Line, StringComparison.OrdinalIgnoreCase)).Value;
            Assert.InRange(at - cue.AfterSeconds, -0.05f, 0.25f);
        }

        // And as the controls come back, where to go is on the screen.
        Assert.Contains(Mission.Scenes[0].LeavesSaying!, said.Keys);
    }

    [Fact]
    public void ASceneHeardBefore_CanBeSkipped_ByAskingTwice_AndNothingInItIsMissed()
    {
        GameSim sim = Start();
        Run(sim, 2f);
        Run(sim, Step, Press);
        Assert.True(sim.InScene);
        Assert.Equal("SKIP THIS", sim.ScenePrompt.Text);
        Assert.InRange(sim.SceneSeconds, 1.9f, 2.2f);
        Run(sim, 0.3f);
        Run(sim, Step, Press);
        Assert.InRange(sim.SceneSeconds, Mission.Scenes[0].SkipsTo - 0.1f, Mission.Scenes[0].SkipsTo + 0.1f);
        List<string> said = Run(sim, 10f, null, () => !sim.InScene);
        Assert.False(sim.InScene);
        Assert.Contains(said, line => line.Contains("Time to rescue the kid", StringComparison.OrdinalIgnoreCase));
        Assert.True(DoorLocked(sim, Rescue.ChamberDoor, sim.Player.Position.Y));

        // One press, and then nothing for a while, is nobody asking.
        sim = Start();
        Run(sim, 1f);
        Run(sim, Step, Press);
        Run(sim, 4f);
        Run(sim, Step, Press);
        Assert.InRange(sim.SceneSeconds, 5f, 5.2f);
    }

    [Fact]
    public void ASimBegunSomewhereElse_IsNotTakenBackToTheTable()
    {
        GameSim sim = At(new Vector3(-28.5f, Escape.CellY, 10.4f));
        Run(sim, 1f);
        Assert.False(sim.InScene);
        Assert.InRange(sim.Player.Position.Z, 9f, 12f);
    }

    [Fact]
    public void DownTheRope_TheViewIsUpsideDown_AtTheWindowAndAtTheSlot_AndRightWayUpAfter()
    {
        GameSim sim = OnTheRope();
        PushDef push = Rescue.Scenes.Single(scene => scene.Id == Rescue.DropScene).Push!;
        Assert.Equal(push.Prompt, sim.ScenePrompt.Text);
        Assert.InRange(MathF.Abs(MathF.IEEERemainder(sim.ViewRoll, MathF.Tau)), MathF.PI - 0.05f, MathF.PI + 0.05f);
        Assert.InRange(sim.ViewEye.Y, Escape.CellY + 0.05f, Escape.CellY + 0.3f);
        Push(sim, push);
        Run(sim, 40f, null, () => sim.CellsOpen && !sim.InScene);
        Assert.True(sim.CellsOpen);
        Assert.Equal(0f, sim.ViewRoll);
        Assert.InRange(sim.Player.Position.Y, Escape.GantryY - 0.1f, Escape.GantryY + 0.3f);
    }

    /// <summary>A sim hanging at the slot with the box to push.</summary>
    private static GameSim OnTheRope(string clearance = "agent")
    {
        GameSim sim = At(new Vector3(5f, Escape.GantryY, 17f), MathF.PI / 2f, clearance);
        Assert.True(sim.WorkForPicture(Rescue.Lock));
        sim.Player.Place(sim.Level, new Vector3(2.5f, Escape.GantryY, 17f), 0f);
        Run(sim, 20f, null, () => sim.ScenePrompt.Text.Length > 0);
        return sim;
    }

    /// <summary>Waits for a pair of boots to have gone by, as anybody would, and pushes.</summary>
    private static void Push(GameSim sim, PushDef push)
    {
        Run(sim, 60f, null, () => sim.WouldBeSeen(push));
        Run(sim, 60f, null, () => !sim.WouldBeSeen(push));
        Run(sim, 0.25f);
        Run(sim, Step, Press);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf(Rescue.Slid));
    }

    [Fact]
    public void ABoxPushedUnderSomebodysNose_IsSeen_AndThatIsTheEndOfIt()
    {
        GameSim sim = OnTheRope();
        PushDef push = Rescue.Scenes.Single(scene => scene.Id == Rescue.DropScene).Push!;
        Run(sim, 60f, null, () => sim.WouldBeSeen(push));
        List<string> said = Run(sim, 5f, Press, () => sim.Mission.Outcome != MissionOutcome.Playing);
        Assert.Contains(push.SeenMessage, said);

        // It is the last thing on the screen: not that the box is done and the cells are next.
        Assert.True(said.IndexOf(push.SeenMessage) > said.FindIndex(line => line.StartsWith("NEW OBJECTIVE", StringComparison.Ordinal)), string.Join(" | ", said));
        Assert.Equal((MissionOutcome.Failed, push.Why), (sim.Mission.Outcome, sim.Mission.EndedBy));
        Assert.True(sim.Guards.AlarmOn);
        Assert.False(sim.CellsOpen);
    }

    /// <summary>What can be seen through the slot is all there is to judge by: nobody whose boots are nowhere near it may be the one who sees.</summary>
    [Fact]
    public void NobodySeesTheBox_WhoseBootsCannotBeSeen()
    {
        GameSim sim = OnTheRope();
        PushDef push = Rescue.Scenes.Single(scene => scene.Id == Rescue.DropScene).Push!;
        int seen = 0;
        Run(sim, 60f, null, null, () =>
        {
            if (sim.WouldBeSeen(push))
            {
                seen++;
                Assert.Contains(push.Guards, id => MathF.Abs(Of(sim, id).Position.X - push.From.X) <= 3f);
            }
        });
        Assert.True(seen > 0);
    }

    /// <summary>Both missions are one night: the box ESCAPE sees come under its door comes at a moment when this one would let it.</summary>
    [Fact]
    public void WhereTheJailersAreInEscape_AsTheBoxCrosses_ItWouldNotHaveBeenSeenHere()
    {
        PushDef push = Rescue.Scenes.Single(scene => scene.Id == Rescue.DropScene).Push!;
        GameSim cell = Bays.NewSim(Level.Build(Escape.Build()), Escape.Bay, Difficulty.Agent);
        Run(cell, 25f, null, () => cell.MoverStarted(0));
        Assert.True(cell.MoverStarted(0));
        bool seen = false;
        Run(cell, push.Seconds, null, null, () => seen |= cell.WouldBeSeen(push));
        Assert.False(seen);
    }

    [Fact]
    public void EveryWordSaidToEaglet_IsSaidInEscape_InTheSameVoice()
    {
        HashSet<(string?, string)> there = [.. Escape.Build().Mission!.Cues.Select(cue => (cue.Voice, cue.Line))];
        RadioCueDef[] toEaglet = [.. Rescue.TheCues.Where(cue => cue.Voice == Underworks.SparrowRadio)];
        Assert.True(toEaglet.Length >= 12);
        Assert.All(toEaglet, cue => Assert.Contains((cue.Voice, cue.Line), there));
    }

    [Fact]
    public void TheVoicesTheLevelNames_AreTheGames()
    {
        Assert.Equal((Voices.SparrowHushed, Voices.StroudVoice, Voices.CouncillorVoice), (Rescue.HushedVoice, Rescue.StroudInRoom, Rescue.CouncillorInRoom));
        Assert.False(Voices.IsRadio(Voices.SparrowHushed));
        Assert.All(Rescue.TheCues.Where(cue => !cue.Seen), cue => Assert.True(File.Exists(Path.Combine(RepoPaths.Root, "assets", "voices", Voices.Name(cue.Voice!, cue.Line) + ".wav")), cue.Line));
    }

    /// <summary>ESCAPE is silent until the cells open, since there is nothing to do; here there is, and it has music.</summary>
    [Fact]
    public void ThereIsMusicBeforeTheCellsOpen_HereAndNotInTheCell()
    {
        Assert.False(SoundDirector.BeforeTheBreakout(Start()));
        Assert.True(SoundDirector.BeforeTheBreakout(Bays.NewSim(Level.Build(Escape.Build()), Escape.Bay, Difficulty.Agent)));
        Assert.Equal((Music.RescueCalm, Music.RescueTense), Music.ThemeOf(Built.Def.Id));
    }

    /// <summary>Gavin's briefs of what is carried: both guns to begin with, then the pistol, then nothing.</summary>
    [Theory]
    [InlineData("agent", new[] { "halden_s", "longacre_s" })]
    [InlineData("secret", new[] { "halden_s" })]
    [InlineData("covert", new string[0])]
    public void WhatTheyStartWith_IsWhatTheClearanceAllows_AndTheRestIsInTheShed(string clearance, string[] guns)
    {
        GameSim sim = At(new Vector3(-28.5f, Escape.CellY, 10.4f), 0f, clearance);
        Assert.Equal(guns, sim.Weapons.Slots.Select(slot => slot.Definition.Id).Where(id => id is not "hands"));
        string[] wanted = [.. Mission.Objectives.Where(one => one.Id is "rifle" or "pistol" && SilverSight.Sim.Missions.Mission.RankOf(one.From) <= SilverSight.Sim.Missions.Mission.RankOf(clearance)).Select(one => one.Id)];
        Assert.Equal(2 - guns.Length, wanted.Length);

        // And the file says so.
        List<(string Count, string Thing)> file = SilverSight.Game.Screens.DossierLayout.Issued(Mission, SilverSight.Sim.Missions.Mission.RankOf(clearance));
        string[] listed = [.. guns.Select(gun => SilverSight.Sim.Weapons.Arsenal.Find(gun)!.Name)];
        Assert.Equal(listed.Length > 0 ? listed : [SilverSight.Game.Screens.DossierLayout.NothingIssued], file.Select(row => row.Thing));
    }

    [Fact]
    public void TheDoorOverTheCells_IsNotTried_WithoutWhatTheyCameFor()
    {
        DeviceDef gate = Built.Def.Devices.Single(one => one.Id == Rescue.Lock);
        GameSim sim = At(gate.Position with { Y = Escape.GantryY, X = gate.Position.X - 0.8f }, -MathF.PI / 2f, "covert");
        Run(sim, 0.5f);
        Assert.True(sim.Mission.StillToDo("bundle") && sim.Mission.StillToDo("rifle") && sim.Mission.StillToDo("pistol"));
        Run(sim, 5f, Press);
        Assert.NotEqual(ObjectiveState.Done, sim.Mission.StateOf("breakin"));

        // From the same spot, with the same press, once there is nothing left to go back for.
        foreach (string id in (string[])["bundle", "rifle", "pistol"])
        {
            sim.Mission.FinishForPicture(id);
        }

        Run(sim, 0.1f);
        Run(sim, 5f, Press, () => sim.Mission.StateOf("breakin") == ObjectiveState.Done);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("breakin"));
    }

    /// <summary>Gavin's answer: "he can be silenced before he raises the alarm; if it rings, the mission is lost". So one of them does go for it, and stopping him, and whoever goes next, is what there is to do.</summary>
    [Theory]
    [InlineData("agent")]
    [InlineData("secret")]
    public void AManWhoSpotsThem_RunsForTheBell_AndItNeverRings_IfHeIsStopped(string clearance)
    {
        Vector3 byTheFire = new(-13f, Escape.CellY, 0.2f);
        GameSim sim = At(byTheFire, MathF.PI / 2f, clearance);
        List<string> said = Run(sim, 40f, null, () => sim.Mission.Outcome != MissionOutcome.Playing);
        output.WriteLine($"{clearance}: the bell at {sim.Seconds:0.0} s");
        Assert.False(sim.PlayerDead);
        Assert.Contains(Mission.Witness!.RunningMessage, said);
        Assert.Equal((MissionOutcome.Failed, Mission.Witness.AlarmWhy), (sim.Mission.Outcome, sim.Mission.EndedBy));
        Assert.InRange(sim.Seconds, 6.0, 20.0);

        sim = At(byTheFire, MathF.PI / 2f, clearance);
        int stopped = 0;
        said = Run(sim, 40f, null, () => sim.PlayerDead, () =>
        {
            foreach (GuardState guard in sim.Guards.All.Where(guard => guard.Mind == GuardMind.RunForAlarm && !Of(sim, guard.Id).IsDown))
            {
                Of(sim, guard.Id).Health = 0f;
                stopped++;
            }
        });
        Assert.True(stopped > 0);
        Assert.False(sim.Guards.AlarmOn);
        Assert.NotEqual(Mission.Witness.AlarmWhy, sim.Mission.EndedBy);
    }

    [Fact]
    public void AManWithHisHandsUp_KnowsTheirFace_AsWellAsAnyone()
    {
        GameSim sim = AtTheNest();
        sim.Guards.All.First(guard => guard.Id == "gallery.1").Mind = GuardMind.HandsUp;
        Run(sim, Step);
        Assert.Equal(1, sim.Witnesses);

        sim = At(new Vector3(-28.5f, Escape.CellY, 10.4f), 0f, "covert");
        Run(sim, 0.2f);
        sim.Guards.All.First(guard => guard.Id == "court.1").Mind = GuardMind.HandsUp;
        Run(sim, Step);
        Assert.Equal((MissionOutcome.Failed, Mission.Witness!.SeenWhy), (sim.Mission.Outcome, sim.Mission.EndedBy));
    }

    /// <summary>The door may have been opened by one of them, or before he came: it isn't the door that says it is over.</summary>
    [Fact]
    public void ThroughAnOpenDoor_WithSomebodyStillAbout_ItIsNotOver()
    {
        GameSim sim = AtTheNest();
        sim.Guards.All.First(guard => guard.Id == "gallery.1").HasSpotted = true;
        Run(sim, 0.1f);
        sim.Mission.FinishForPicture("walls");
        sim.Player.Place(sim.Level, new Vector3(-17f, Rescue.UpperY, 63.5f), 0f);
        Run(sim, 1f);
        Assert.False(sim.InScene);
        Assert.NotEqual(ObjectiveState.Done, sim.Mission.StateOf("witnesses"));
        Of(sim, "gallery.1").Health = 0f;
        Run(sim, 0.2f);
        Assert.Equal(Rescue.QuartersScene, sim.Scene?.Id);
    }

    [Fact]
    public void WhoeverKnewThemBeforeTheCellsOpened_CountsOnceHeSeesThemAgain()
    {
        GameSim sim = At(new Vector3(57.5f, Rescue.UpperY, 32f), -MathF.PI / 2f);
        GuardState he = sim.Guards.All.First(guard => guard.Id == "gallery.1");
        he.HasSpotted = true;
        Assert.True(sim.WorkForPicture("cells"));
        Run(sim, 0.2f);
        Assert.True(he.HasSpotted);
        Assert.Equal(0, sim.Witnesses);
        Vector3 before = Of(sim, he.Id).Position;
        float yaw = Of(sim, he.Id).Yaw;
        sim.Player.Place(sim.Level, before + new Vector3(-MathF.Sin(yaw), 0f, -MathF.Cos(yaw)) * 3f, yaw + MathF.PI);
        Run(sim, 0.5f);
        Assert.Equal(1, sim.Witnesses);
    }

    /// <summary>The men wait inside the towers: a scope resting on the stone in front of one has not found him.</summary>
    [Fact]
    public void AMarkIsOnlyCalled_OnceHeCanBeSeen()
    {
        GameSim sim = AtTheNest();
        int slot = sim.Weapons.SlotOf("longacre_s");
        sim.Step(PlayerCommand.Idle with { SelectWeapon = slot + 1 }, Step);
        Run(sim, 0.1f);
        FigureState him = Of(sim, Escape.Marks[1]);
        Of(sim, Escape.Marks[0]).Health = 0f;
        bool Clear() => sim.Level.HasLineOfSight(sim.State, sim.ViewEye, him.Position + Vector3.UnitY * 1.25f, sim.Player.Room);
        int hidden = 0;
        for (int i = 0; i < 60 * 25; i++)
        {
            Vector3 to = him.Position + Vector3.UnitY * 1.25f - sim.ViewEye;
            float yaw = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - sim.Player.Yaw, MathF.Tau), pitch = MathF.Atan2(to.Y, new Vector2(to.X, to.Z).Length()) - sim.Player.Pitch;
            hidden += sim.Aim.Zoom > 0.9f && !Clear() ? 1 : 0;
            sim.Step(new PlayerCommand(Vector2.Zero, yaw, pitch, CommandButtons.Aim), Step);
            if (sim.Messages.Any(line => Escape.MarkLines.Any(mark => line.Contains(mark, StringComparison.OrdinalIgnoreCase))))
            {
                output.WriteLine($"called at {i / 60f:0.0} s, after {hidden / 60f:0.0} s on the stone in front of him");
                Assert.True(Clear());
                Assert.True(hidden > 0);
                return;
            }

            sim.Messages.Clear();
        }

        Assert.Fail("nobody was called");
    }

    [Theory]
    [InlineData("agent")]
    [InlineData("covert")]
    public void WithNobodyShooting_TheyReachEaglet_SoonerOnTheHardestClearance(string clearance)
    {
        GameSim sim = AtTheNest(clearance);
        Assert.True(sim.CellsOpen);
        List<string> said = Run(sim, 90f, null, () => sim.Mission.Outcome != MissionOutcome.Playing);
        Assert.Contains(Mission.WallRun!.ReachedMessage, said);
        Assert.Equal((MissionOutcome.Failed, Mission.WallRun.Why), (sim.Mission.Outcome, sim.Mission.EndedBy));
        output.WriteLine($"{clearance}: {sim.Seconds:0} s");
        Assert.InRange(sim.Seconds, clearance == "agent" ? 25.0 : 12.0, clearance == "agent" ? 80.0 : 40.0);
    }

    private static GameSim AtTheNest(string clearance = "agent")
    {
        GameSim sim = At(new Vector3(57.5f, Rescue.UpperY, 32f), -MathF.PI / 2f, clearance);
        Assert.True(sim.WorkForPicture("cells"));
        Run(sim, 0.5f);
        return sim;
    }

    [Fact]
    public void ShootingEaglet_InTheCellOrOnTheWalls_IsTheEndOfIt()
    {
        foreach (string who in (string[])[Rescue.InCell, Rescue.OnWalls])
        {
            GameSim sim = AtTheNest();
            Run(sim, 2f);
            Of(sim, who).Health = 0f;
            Run(sim, 0.2f);
            Assert.Equal((MissionOutcome.Failed, Mission.WallRun!.ShotWhy), (sim.Mission.Outcome, sim.Mission.EndedBy));
        }
    }

    /// <summary>
    /// Gavin, 31 Dec 2026, of ESCAPE's nest: "hes behind the first set of targets i think so that wont work in reality". Every man who comes along the
    /// walls has a clear line to him from the middle of the parapet for long enough to be shot down it, and before he gets to Eaglet.
    /// </summary>
    [Fact]
    public void EveryManOnTheWalls_CanBeShot_FromTheNest_AsHeComes()
    {
        GameSim sim = AtTheNest("covert");
        Dictionary<string, int> clear = Escape.Marks.ToDictionary(id => id, _ => 0);
        Run(sim, 200f, null, () => sim.WallStretchNow >= Mission.WallRun!.Stretches.Length || sim.Mission.Outcome != MissionOutcome.Playing, () =>
        {
            foreach (string id in Escape.Marks)
            {
                FigureState body = Of(sim, id);
                if (body.IsDown || body.Absent)
                {
                    continue;
                }

                clear[id] += sim.Level.HasLineOfSight(sim.State, sim.Player.Eye, body.Position + Vector3.UnitY * 1.25f, sim.Player.Room) ? 1 : 0;

                // One at a time, a second and a half of looking to each.
                if (clear[id] >= 90)
                {
                    body.Health = 0f;
                }
            }
        });
        output.WriteLine(string.Join(", ", clear.Select(one => $"{one.Key} {one.Value / 60f:0.0} s")));
        Assert.All(clear, one => Assert.True(one.Value >= 90, one.Key));
        Assert.Equal(MissionOutcome.Playing, sim.Mission.Outcome);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("walls"));
    }

    /// <summary>
    /// Wherever Eaglet stops for them to be shot, he is seen from the middle of the nest, over its own stone: the first place he stood was hidden by it, so
    /// that whoever was to be protected could not be seen.
    /// </summary>
    [Fact]
    public void WhereEagletWaits_HeIsSeenOverTheParapet()
    {
        GameSim sim = AtTheNest();
        Vector3 eye = sim.Player.Eye with { X = 57.8f }, last = default;
        List<string> hidden = [];
        int stood = 0, stops = 0;
        Run(sim, 200f, null, () => sim.WallStretchNow >= Mission.WallRun!.Stretches.Length || sim.Mission.Outcome != MissionOutcome.Playing, () =>
        {
            Vector3 at = Of(sim, Rescue.OnWalls).Position;
            stood = Vector3.Distance(at, last) < 0.001f ? stood + 1 : 0;
            last = at;
            if (stood != 60)
            {
                return;
            }

            stops++;
            Vector3 chest = at + Vector3.UnitY * 1.25f, way = chest - eye;
            float over = (Escape.NestX + Escape.ParapetThick - eye.X) / way.X, clears = eye.Y + way.Y * over - (Escape.NestY + Escape.NestHigh);
            output.WriteLine($"at {at.X:0.0}, {at.Z:0.0}: clears the stone by {clears:0.00} m");
            if (clears < 0.05f || !sim.Level.HasLineOfSight(sim.State, eye, chest, sim.Player.Room))
            {
                hidden.Add($"{at.X:0.0}, {at.Z:0.0}");
            }

            // On to the next.
            foreach (string id in Mission.WallRun!.Stretches[sim.WallStretchNow].Men)
            {
                Of(sim, id).Health = 0f;
            }
        });
        Assert.True(stops > 0);
        Assert.Empty(hidden);
    }

    /// <summary>The rifle holds fewer rounds than a poor shot needs for seven men, and a mission nobody can finish is not a hard one: there are more by the nest.</summary>
    [Fact]
    public void ThereAreRoundsEnoughUpThere_ForSomebodyWhoMissesHalfOfThem()
    {
        GameSim sim = At(new Vector3(57.4f, Rescue.UpperY, 31.4f));
        int Rounds() => sim.Weapons.Slots.Where(slot => slot.Definition.Id == "longacre_s").Sum(slot => slot.Magazine + slot.Reserve);
        int before = Rounds();
        sim.Player.Place(sim.Level, new Vector3(57.4f, Rescue.UpperY, 30.4f), 0f);
        Run(sim, 1f, PlayerCommand.Idle with { Move = Vector2.UnitY });
        output.WriteLine($"{before} and then {Rounds()}");
        Assert.True(Rounds() > before);
        Assert.True(Rounds() >= Escape.Marks.Count * 2, $"{Rounds()} for {Escape.Marks.Count} men");
    }

    [Fact]
    public void WhoeverHasSeenThem_SinceTheCellsOpened_KeepsTheLastDoorShut_UntilHeIsDown()
    {
        GameSim sim = AtTheNest();
        GuardState before = sim.Guards.All.First(guard => guard.Id.StartsWith("court", StringComparison.Ordinal)), after = sim.Guards.All.First(guard => guard.Id == "gallery.1");
        Assert.Equal(0, sim.Witnesses);
        after.HasSpotted = true;
        Run(sim, 0.1f);
        Assert.Equal(1, sim.Witnesses);
        Assert.True(DoorLocked(sim, Rescue.QuartersDoor, Rescue.UpperY));
        Of(sim, after.Id).Health = 0f;
        Run(sim, 0.1f);
        Assert.Equal(0, sim.Witnesses);
        Assert.False(DoorLocked(sim, Rescue.QuartersDoor, Rescue.UpperY));
        Assert.False(before.HasSpotted);
    }

    /// <summary>Gavin, on being spotted: "Depends on level". On Covert Agent one look ends it; on the others there is a moment to stop him, and the bell ends it.</summary>
    [Theory]
    [InlineData("agent", false)]
    [InlineData("secret", false)]
    [InlineData("covert", true)]
    public void BeingRecognisedBeforeTheCellsOpen_IsTheEnd_OnlyOnTheHardest_AndTheAlarmIsOnAll(string clearance, bool ends)
    {
        GameSim sim = At(new Vector3(-28.5f, Escape.CellY, 10.4f), 0f, clearance);
        Run(sim, 0.2f);
        sim.Guards.All.First(guard => guard.Id == "court.1").HasSpotted = true;
        Run(sim, 0.05f);
        Assert.Equal(ends ? MissionOutcome.Failed : MissionOutcome.Playing, sim.Mission.Outcome);
        Assert.Equal(ends ? Mission.Witness!.SeenWhy : string.Empty, sim.Mission.EndedBy ?? string.Empty);

        sim = At(new Vector3(-28.5f, Escape.CellY, 10.4f), 0f, clearance);
        Run(sim, 0.2f);
        sim.Guards.RaiseAlarmAt(sim.Player.Position, sim.Player.Room, sim.Events);
        Run(sim, 0.05f);
        Assert.Equal((MissionOutcome.Failed, Mission.Witness!.AlarmWhy), (sim.Mission.Outcome, sim.Mission.EndedBy));
    }

    /// <summary>Nobody is to know Sparrow was there, the player's file included: nothing to find, and nobody says a name for whoever did it.</summary>
    [Fact]
    public void ThereIsNoEvidenceToFind_AndTheLastThingSaidOverTheirChannel_IsThatNobodyKnows()
    {
        Assert.DoesNotContain(Built.Def.Items, item => item.Id.Contains("evidence", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(["What is happening down there?"], Rescue.TheCues.Where(cue => cue.Voice == Voices.StroudRadio).Select(cue => cue.Line));
        Assert.True(Mission.NoOrder);
        string all = string.Join(" ", [.. Mission.Briefing, .. Rescue.TheCues.Select(cue => cue.Line), .. Mission.Objectives.Select(one => one.Text)]);
        Assert.DoesNotMatch("(?i)sparrow[^.]*\\b(he|she|his|her|him)\\b", all);
    }
}
