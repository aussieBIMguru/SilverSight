using System.Numerics;
using SilverSight.Game;
using SilverSight.Game.Audio;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using Xunit.Abstractions;

namespace SilverSight.Tests.Missions;

/// <summary>What is new in ESCAPE (R54), a rule at a time: a quiet start, a box under a door, every cell at once, a friend's rifle, and riding out.</summary>
public sealed class EscapeSystemsTests(ITestOutputHelper output)
{
    private const float Step = 1f / 60f;

    private static readonly PlayerCommand Use = PlayerCommand.Idle with { Buttons = CommandButtons.Use };

    private static int Index(GameSim sim, string id) => Enumerable.Range(0, sim.Level.Figures.Count).Single(i => sim.Level.Figures[i].Def.Id == id);

    private static FigureState Who(GameSim sim, string id) => sim.Figures.States[Index(sim, id)];

    private static GameSim Start(Difficulty? difficulty = null) => Bays.NewSim(Level.Build(Escape.Build()), Escape.Bay, difficulty ?? Difficulty.Agent);

    private static void Run(GameSim sim, float seconds, PlayerCommand? command = null, Func<bool>? until = null, Action? each = null)
    {
        for (int i = 0; i < seconds * 60f && until?.Invoke() != true; i++)
        {
            sim.Step(command ?? PlayerCommand.Idle, Step);
            each?.Invoke();
        }
    }

    /// <summary>Stood over the box, looking down at it.</summary>
    private static void StandAtTheBox(GameSim sim)
    {
        sim.Player.Place(sim.Level, new Vector3(3.5f, Escape.CellY, 7.6f), MathF.PI);
        Run(sim, 0.05f);
    }

    private static GameSim WithTheEarpieceIn(Difficulty? difficulty = null)
    {
        GameSim sim = Start(difficulty);
        StandAtTheBox(sim);
        Run(sim, Escape.QuietSeconds + 3f, until: () => sim.MoversArrived > 0);
        Run(sim, 3f, Use, () => sim.Mission.StateOf("earpiece") == ObjectiveState.Done);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("earpiece"));
        return sim;
    }

    private static GameSim WithTheDoorsOpen(Difficulty? difficulty = null)
    {
        GameSim sim = WithTheEarpieceIn(difficulty);
        Run(sim, Escape.DoorsSeconds + 1f, until: () => sim.CellsOpen);
        Assert.True(sim.CellsOpen);
        return sim;
    }

    /// <summary>Gavin: "For about the first 15-20 seconds of the mission nothing happens, a guard or two go past ... No radio or agency available to us".</summary>
    [Fact]
    public void ForAWhile_NothingHappens_AndThenABoxComesUnderTheDoor()
    {
        GameSim sim = Start();
        StandAtTheBox(sim);
        int passed = 0;
        bool[] near = new bool[2];
        Run(sim, 15f, Use, each: () =>
        {
            for (int i = 0; i < 2; i++)
            {
                bool now = MathF.Abs(Who(sim, Escape.Jailers[i]).Position.X - Escape.CellDoor.X) < 1f;
                passed += now && !near[i] ? 1 : 0;
                near[i] = now;
            }

            Assert.Empty(sim.Devices.Prompt.Text);
        });
        Assert.True(passed >= 1, "nobody went past the door");
        Assert.DoesNotContain(sim.Messages, line => line.StartsWith(Mission.RadioPrefix, StringComparison.Ordinal));
        Assert.Equal(0, sim.MoversArrived);
        Assert.False(sim.Guards.AlarmOn);

        Run(sim, 10f, until: () => sim.MoversArrived > 0);
        Assert.InRange(sim.Seconds, 15.0, 21.0);
        Run(sim, 0.1f);
        Assert.Equal("PUT IN THE EARPIECE", sim.Devices.Prompt.Text);
    }

    /// <summary>The first word is Sparrow's, and it is not said until there is an ear for it.</summary>
    [Fact]
    public void TheEarpiece_StartsTheRadio()
    {
        GameSim sim = Start();
        StandAtTheBox(sim);
        Run(sim, 40f);
        Assert.DoesNotContain(sim.Messages, line => line.StartsWith(Mission.RadioPrefix, StringComparison.Ordinal));

        sim = WithTheEarpieceIn();
        List<string> said = [];
        double began = sim.Seconds, counted = 0.0;
        Run(sim, Escape.DoorsSeconds, each: () =>
        {
            string[] now = [.. sim.Messages.Where(line => line.StartsWith(Mission.RadioPrefix, StringComparison.Ordinal))];
            counted = now.Any(line => line.Contains("FIVE,", StringComparison.Ordinal)) ? sim.Seconds - began : counted;
            said.AddRange(now);
            sim.Messages.Clear();
        });
        Assert.InRange(counted, Escape.CountSeconds - 0.1, Escape.CountSeconds + 0.3);
        said.ForEach(output.WriteLine);
        Assert.Equal(4, said.Count);
        Assert.Contains("IT'S SPARROW", said[0], StringComparison.Ordinal);
        Assert.Contains("FIVE, FOUR,", said[3], StringComparison.Ordinal);
    }

    /// <summary>Gavin: "opening our cell and all cells for that matter via an override ... Alarms go off the entire time".</summary>
    [Fact]
    public void EveryDoor_OpensAtOnce_AndTheAlarmNeverStops()
    {
        GameSim sim = WithTheEarpieceIn();
        int[] doors = [.. Escape.CellDoors.Select(at => Devices.DoorNear(sim.Level, at, Escape.CellY))];
        Assert.Equal(9, doors.Distinct().Count(door => door >= 0));
        Run(sim, Escape.DoorsSeconds - 0.5f);
        Assert.All(doors, door => Assert.True(sim.State.DoorOpen[door] < 0.01f));
        Assert.False(sim.Guards.AlarmOn);
        Run(sim, 2.5f);
        Assert.All(doors, door => Assert.True(sim.State.DoorOpen[door] > 0.9f, $"door {door} did not open"));
        Assert.True(sim.Guards.AlarmOn);
        Run(sim, 180f, until: () => sim.PlayerDead);
        Assert.False(sim.PlayerDead);
        Assert.True(sim.Guards.AlarmOn);
    }

    /// <summary>How long a line's clip is, in seconds.</summary>
    private static float ClipSeconds(string line)
    {
        string file = Path.Combine(RepoPaths.Root, "assets", "voices", Voices.Name(Voices.SparrowRadio, line) + ".wav");
        Assert.True(SilverSight.Engine.Audio.WavFile.TryRead(file, out short[] samples, out int rate, out string why), $"{line}: {why}");
        return samples.Length / (float)rate;
    }

    /// <summary>
    /// The speech program babbles over a sentence of a word or two: "Mark." came out as four seconds of noises (30 Dec 2026). No clip here is
    /// longer than its words could take; and what is said before the doors go is never cut off by the next thing said, and ends as they open.
    /// </summary>
    [Fact]
    public void EveryClip_IsAsLongAsItsWords_AndTheCountEndsAsTheDoorsOpen()
    {
        RadioCueDef[] spoken = [.. Escape.Build().Mission!.Cues.Where(cue => !cue.Seen)];
        foreach (RadioCueDef cue in spoken)
        {
            float seconds = ClipSeconds(cue.Line);
            output.WriteLine($"{seconds:0.00} s  {cue.Line}");
            Assert.InRange(seconds, 0.03f * cue.Line.Length, 1.4f + 0.11f * cue.Line.Length);
        }

        const float Static = VoiceEffects.StaticInSeconds + VoiceEffects.StaticOutSeconds;
        RadioCueDef[] before = [.. spoken.Where(cue => cue.WhenDone == "earpiece")];
        for (int i = 0; i + 1 < before.Length; i++)
        {
            float over = before[i].AfterSeconds + ClipSeconds(before[i].Line) + Static;
            Assert.True(over <= before[i + 1].AfterSeconds, $"'{before[i].Line}' ends at {over:0.0} s and the next begins at {before[i + 1].AfterSeconds:0.0}");
        }

        Assert.InRange(Escape.DoorsSeconds - (Escape.CountSeconds + ClipSeconds(before[^1].Line)), -0.2f, 0.4f);
    }

    /// <summary>Gavin: "nothing happens", and then "the action music kicks in": not a note before the doors go, and all of it from then to the end.</summary>
    [Fact]
    public void TheBand_WaitsForTheDoors_AndSoDoesTheCrowd()
    {
        GameSim sim = WithTheEarpieceIn();
        Assert.True(SoundDirector.BeforeTheBreakout(sim));
        Assert.False(SoundDirector.WideOpen(sim));
        Assert.Equal(0f, SoundDirector.CrowdNear(sim));
        Run(sim, Escape.DoorsSeconds + 1f, until: () => sim.CellsOpen);
        Assert.False(SoundDirector.BeforeTheBreakout(sim));
        Assert.True(SoundDirector.WideOpen(sim));
        Run(sim, 2f);
        Assert.True(SoundDirector.CrowdNear(sim) > 0.4f);

        // Any other mission has its music from the start.
        Assert.False(SoundDirector.BeforeTheBreakout(Bays.NewSim(Level.Build(Prison.Build()), Prison.Bay, Difficulty.Agent)));
    }

    /// <summary>The jailers are pulled down by those they kept, which is where your first gun comes from and is not on your record; and the rest get out, whoever is in the way.</summary>
    [Fact]
    public void TheCrowd_PullsTheJailersDown_AndIsGone()
    {
        GameSim sim = WithTheDoorsOpen();
        Run(sim, 5f);
        Assert.All(Escape.Jailers, id => Assert.True(Who(sim, id).IsDown, id));
        Assert.Equal(0, sim.Mission.Stats.Kills);
        Assert.Equal(0, sim.Mission.Stats.KnockOuts);
        Assert.False(sim.PlayerDead);
        Assert.Equal(SilverSight.Sim.Player.PlayerVitals.MaxHealth, sim.Vitals.Health);

        Run(sim, 35f);
        string[] left = [.. Escape.Prisoners.Where(id => !Who(sim, id).Absent)];
        foreach (string id in left)
        {
            output.WriteLine($"{id} {sim.People.PersonOf(Index(sim, id))?.State} at {Who(sim, id).Position}");
        }

        Assert.All(Escape.Prisoners, id => Assert.False(Who(sim, id).IsDown, id));
        Assert.True(left.Length <= 1, $"{left.Length} are still about");
    }

    /// <summary>Out on the first of the walls, with the crowd gone, running east.</summary>
    internal static GameSim OnTheWall(Difficulty? difficulty = null)
    {
        GameSim sim = WithTheDoorsOpen(difficulty);
        Run(sim, 6f);
        sim.Player.Place(sim.Level, new Vector3(54.5f, Escape.WallY, 7.2f), -MathF.PI / 2f);
        return sim;
    }

    /// <summary>Gavin: "a laser sight fixes on each in succession when we're close enough to each and Sparrow announces point marks on them as he takes them out".</summary>
    [Fact]
    public void Sparrow_MarksOneAtATime_AsYouComeOn_AndTheyAreNotYours()
    {
        GameSim sim = OnTheWall();

        // Stood still, nobody is marked, and nobody comes.
        Run(sim, 8f);
        Assert.Equal(0, sim.MarksShot);
        Assert.Equal(-1, sim.MarkedFigure);

        List<int> marked = [];
        int most = 0;
        Run(sim, 30f, PlayerCommand.Idle with { Move = new Vector2(0f, 1f) }, () => sim.MarksShot == 2 || sim.PlayerDead, () =>
        {
            foreach (SimEvent one in sim.Events.Where(one => one.Kind == SimEventKind.Marked))
            {
                marked.Add(one.Subject);
                output.WriteLine($"{sim.Seconds:0.0} marked {sim.Level.Figures[one.Subject].Def.Id}, {Vector3.Distance(one.Position, sim.Player.Eye):0.0} m off");
            }

            sim.Events.Clear();
            most = Math.Max(most, sim.OverwatchSight is null ? 0 : 1);
        });
        Assert.False(sim.PlayerDead);
        Assert.Equal(2, sim.MarksShot);
        Assert.Equal(1, most);
        Assert.Equal([Index(sim, Escape.Marks[0]), Index(sim, Escape.Marks[1])], marked.Order());
        Assert.True(Who(sim, Escape.Marks[0]).IsDown && Who(sim, Escape.Marks[1]).IsDown);
        Run(sim, 0.5f);
        Assert.Equal(0, sim.Mission.Stats.Kills);
        Assert.Contains(sim.Messages, line => line == Mission.RadioPrefix + "THERE'S A MARK ON THE FIRST ONE.");
    }

    /// <summary>Whoever the player gets to first is not shot again.</summary>
    [Fact]
    public void AMarkWhoIsDownAlready_IsLetBe()
    {
        GameSim sim = OnTheWall();
        Run(sim, 30f, PlayerCommand.Idle with { Move = new Vector2(0f, 1f) }, () => sim.MarkedFigure >= 0);
        int figure = sim.MarkedFigure;
        Assert.True(figure >= 0);
        sim.Figures.Hurt(figure, 1000f, sim.Seconds, sim.Events);
        Run(sim, 0.1f);
        Assert.NotEqual(figure, sim.MarkedFigure);
        Assert.Equal(0, sim.MarksShot);
    }

    /// <summary>At the machine with everything done but the ride, or with one thing left.</summary>
    internal static GameSim AtTheMachine(bool withTheKey = true, string spare = "")
    {
        GameSim sim = WithTheDoorsOpen();
        Run(sim, 6f);
        foreach (GuardState guard in sim.Guards.All)
        {
            if (sim.Level.Figures[guard.Figure].Def.Id == spare)
            {
                continue;
            }

            sim.Figures.Hurt(guard.Figure, 1000f, sim.Seconds, sim.Events);
        }

        void Go(string room, Vector3 at, float yaw)
        {
            sim.Player.Place(sim.Level, at, yaw);
            Run(sim, 0.4f);
            Assert.Equal(room, sim.Level.Rooms[sim.Player.Room].Def.Id);
        }

        Go(Escape.GuardRoom, new Vector3(48f, Escape.WallY, 55f), 0f);
        Go(Escape.MapRoom, new Vector3(14f, Escape.CellY, 53f), 0f);
        if (withTheKey)
        {
            Go(Escape.Drying, new Vector3(12.4f, Escape.ChapelY, 61f), 0f);
        }

        Go(Escape.Chapel, new Vector3(-18.6f, Escape.ChapelY, 50f), MathF.PI / 2f);
        Run(sim, 5f, Use, () => sim.Mission.StateOf("override") == ObjectiveState.Done);
        Go(Escape.Shed, new Vector3(-8f, Escape.ShedY, 84.6f), MathF.PI);
        return sim;
    }

    [Fact]
    public void NobodyRidesOut_WithSomethingLeftToDo()
    {
        GameSim sim = AtTheMachine(withTheKey: false);
        Assert.Equal("NOT YET", sim.RidePrompt.Text);
        Run(sim, 0.1f, Use);
        Assert.False(sim.Riding);
        Assert.Contains("NOT YET: FIND THE KEY TO A SNOWMOBILE", sim.Messages);
    }

    /// <summary>Gavin: "finishing the mission from the perspective of us driving out into the blizzard/night as Sparrow tells us to keep his double agency a secret".</summary>
    [Fact]
    public void RidingOut_IsSeenFromTheSeat_AndEndsTheMission()
    {
        GameSim sim = AtTheMachine();
        Assert.Equal("RIDE OUT", sim.RidePrompt.Text);
        Run(sim, 6f);
        Run(sim, 0.1f, Use);
        Assert.True(sim.Riding);
        Vector3 last = sim.Player.Position;
        List<string> said = [];
        Run(sim, 30f, PlayerCommand.Idle with { Move = new Vector2(1f, -1f), LookYaw = 0.2f }, () => sim.Mission.Outcome != MissionOutcome.Playing, () =>
        {
            Assert.True(Vector3.Distance(sim.Player.Position, last) < 0.5f, $"jumped from {last} to {sim.Player.Position}");
            last = sim.Player.Position;
            said.AddRange(sim.Messages);
            sim.Messages.Clear();
        });
        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);
        Assert.True(sim.Player.Position.X < -100f, $"only got to {sim.Player.Position}");
        Assert.Contains(said, line => line.Contains("A SECRET BETWEEN SPIES, UNTIL THE TIME IS RIGHT.", StringComparison.Ordinal));
        Assert.True(sim.Player.Forward.X < -0.7f, $"looking {sim.Player.Forward}");
    }

    /// <summary>It is won once you are on: nobody left in the shed can take that back (seen in the first pictures of it, 30 Dec 2026).</summary>
    [Fact]
    public void NothingHurts_OnTheWayOut()
    {
        GameSim sim = AtTheMachine();
        Run(sim, 6f);
        Run(sim, 0.1f, Use);
        Assert.True(sim.Riding);
        float health = sim.Vitals.Health;
        sim.Explode(sim.Player.Position + Vector3.UnitX, 4f, 500f);
        Run(sim, 1f);
        Assert.Equal(health, sim.Vitals.Health);
    }

    /// <summary>Nobody in a cell needs telling that the snow is about to close in; whoever is out on the wall does, once.</summary>
    [Fact]
    public void TheWhiteout_IsSpokenOf_OnlyOutOfDoors()
    {
        GameSim sim = Start();
        Run(sim, 60f);
        Assert.DoesNotContain(GameSim.WhiteoutComing, sim.Messages);
        sim.Player.Place(sim.Level, new Vector3(54.5f, Escape.WallY, 7.2f), -MathF.PI / 2f);
        Run(sim, 70f);
        Assert.Single(sim.Messages, line => line == GameSim.WhiteoutComing);
    }

    /// <summary>A lit doorway was seen clear through the whiteout from the far end of the wall (30 Dec 2026). What is seen from out in it is seen through it.</summary>
    [Fact]
    public void AWhiteout_LiesBetweenTheWall_AndTheRoomAtTheEndOfIt()
    {
        Level level = Level.Build(Escape.Build());
        float White(Vector3 eye, Vector3 towards, string from, string to)
        {
            PortalView view = new();
            view.Flood(level, null, eye, level.RoomIndex(from), Matrix4x4.CreateLookAt(eye, towards, Vector3.UnitY) * Matrix4x4.CreatePerspectiveFieldOfView(1.2f, 1.7f, 0.05f, 400f));
            Assert.True(view.IsVisible(level.RoomIndex(to)), $"{to} is not in view from {from}");
            return SilverSight.Game.Rendering.LevelView.WhiteTo(level, view, level.RoomIndex(to), 1f);
        }

        Vector3 wall = new(70f, Escape.WallY + 1.6f, 7.2f), north = new(97.6f, Escape.WallY + 1.6f, 9f), south = new(97.6f, Escape.WallY + 1.6f, 54f);
        Assert.Equal(1f, White(wall, wall + Vector3.UnitX, Escape.WallNorth, Escape.TurretNorth));
        Assert.Equal(1f, White(north, south, Escape.TurretNorth, Escape.WallEast));

        // Both under a roof, with the whole of the open wall between (the review of 30 Dec 2026).
        Assert.Equal(1f, White(north, south, Escape.TurretNorth, Escape.TurretSouth));
        Assert.Equal(0f, White(north, south, Escape.TurretNorth, Escape.TurretNorth));
        Vector3 cell = new(3.5f, Escape.CellY + 1.6f, 7f);
        Assert.Equal(0f, White(cell, cell + Vector3.UnitZ, Escape.Cell, Escape.Block));
    }

    /// <summary>The others burn one at a time, and never take yours with them.</summary>
    [Fact]
    public void WreckingOneMachine_LeavesTheRest()
    {
        GameSim sim = WithTheDoorsOpen(Difficulty.Find("secret"));
        string[] all = [Escape.OwnSled, .. Escape.OtherSleds];
        int[] hulls = [.. all.Select(id => Enumerable.Range(0, sim.Level.Props.Count).Single(i => sim.Level.Props[i].Def.Id == id))];
        for (int i = 1; i < all.Length; i++)
        {
            PropDef box = sim.Level.Props[hulls[i]].Def;
            sim.Explode((box.Min + box.Max) / 2f + Vector3.UnitY * 0.8f, 1.5f, 500f);
            Run(sim, 3f);
            Assert.Equal([.. Enumerable.Range(0, all.Length).Select(k => k > 0 && k <= i)], hulls.Select(hull => sim.State.PropGone[hull]));
            sim.SnowmobileAt(i, out _, out _, out bool wrecked);
            Assert.True(wrecked);
        }
    }
}
