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
using SilverSight.Tests.Support;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>
/// TOWER (R27): the level is sound and is what was settled with Gavin: a city tower entered by the roof
/// and left by the street, one way down each floor, quiet at the top and loud at the bottom.
/// </summary>
public sealed class TowerTests(ITestOutputHelper output)
{
    internal const float Step = 1f / 60f;

    internal static Level Build() => Bays.BuildRig(Tower.Bay, RigTime.Night, -1, []);

    internal static void Run(GameSim sim, float seconds, Func<bool>? until = null)
    {
        for (int i = 0; i < seconds * 60f && until?.Invoke() != true; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }
    }

    internal static int Device(Level level, string id) => Enumerable.Range(0, level.Def.Devices.Count).First(i => level.Def.Devices[i].Id == id);

    /// <summary>Takes every guard out of the level before it starts, the parties as well: gone, and nobody's doing.</summary>
    internal static void SendGuardsAway(GameSim sim)
    {
        foreach (GuardState guard in sim.Guards.All)
        {
            sim.Mission.NoteGuardHit(guard.Figure, sim.Tick + 1);
            sim.Figures.States[guard.Figure].Health = 0f;
            sim.Figures.States[guard.Figure].Absent = true;
        }
    }

    /// <summary>A scripted player: walks a list of points and holds Use at things.</summary>
    internal sealed class Player(GameSim sim)
    {
        private readonly WalkerBot _bot = new(sim);

        public string Room => _bot.Room;

        public void Walk(params (float X, float Z)[] points)
        {
            foreach ((float x, float z) in points)
            {
                Assert.True(_bot.WalkTo(x, z, seconds: 30f), $"Stopped short of ({x}, {z}) at {sim.Player.Position} in {Room}.");
            }
        }

        /// <summary>Turns to face a plan point, then holds Use until a condition holds or time runs out.</summary>
        public void UseAt(float x, float z, float seconds, Func<bool> until)
        {
            for (int i = 0; i < 120; i++)
            {
                Vector2 to = new Vector2(x, z) - new Vector2(sim.Player.Position.X, sim.Player.Position.Z);
                float off = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Y) - sim.Player.Yaw, MathF.Tau);
                if (MathF.Abs(off) < 0.02f)
                {
                    break;
                }

                sim.Step(new PlayerCommand(Vector2.Zero, Math.Clamp(off, -0.2f, 0.2f), 0f, CommandButtons.None), Step);
            }

            for (int i = 0; i < seconds * 60f && !until(); i++)
            {
                sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Use }, Step);
            }

            sim.Step(PlayerCommand.Idle, Step);
            Assert.True(until(), $"Use at ({x}, {z}) did nothing in {seconds} s, from {sim.Player.Position} in {Room}. Prompt: '{sim.Devices.Prompt.Text}'.");
        }

        /// <summary>Down a stair from the landing above to the landing below: along the gallery, across the top, down the flight.</summary>
        public void Down(bool west)
        {
            float gallery = west ? 2.6f : Tower.Width - 2.6f, flight = west ? 0.85f : Tower.Width - 0.85f;
            Walk((gallery, 5f), (gallery, 12.6f), (flight, 12.6f), (flight, 5f));
        }
    }

    [Fact]
    public void TheLevel_Builds_WithNoTrouble_AndPassesTheChecker()
    {
        LevelDef def = Tower.Build(out IReadOnlyList<string> problems);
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
        Assert.Empty(SilverSight.Sim.Gear.LockCheck.Problems(level, Tower.StartPad));
        GameSim sim = Bays.NewSim(level, Tower.Bay, Difficulty.CovertAgent);
        Assert.Empty(sim.Mission.Problems);
        Assert.Equal(Tower.FloorY(Tower.Roof), sim.Player.Position.Y, 0.1f);
        output.WriteLine($"{def.Rooms.Count} rooms, {def.Portals.Count} portals, {def.Props.Count} props, {def.Figures.Count} figures.");
    }

    /// <summary>Every room that can be walked to from a room, with some rooms taken away.</summary>
    private static HashSet<string> WalkedFrom(Level level, string start, Func<string, bool> gone)
    {
        int first = Enumerable.Range(0, level.Rooms.Count).First(i => level.Rooms[i].Def.Id == start);
        HashSet<int> seen = [first];
        Queue<int> queue = new([first]);
        while (queue.Count > 0)
        {
            int room = queue.Dequeue();
            foreach (int index in level.Rooms[room].Portals)
            {
                Portal portal = level.Portals[index];
                int other = portal.RoomA == room ? portal.RoomB : portal.RoomA;
                if (portal.Def.Fence || other < 0 || gone(level.Rooms[other].Def.Id) || !seen.Add(other))
                {
                    continue;
                }

                queue.Enqueue(other);
            }
        }

        return [.. seen.Select(i => level.Rooms[i].Def.Id)];
    }

    [Fact]
    public void ThereIsOneWayDown_EachFloorIsReachedOnlyByTheStairFromTheFloorAbove_AndTheStairsTakeTurns()
    {
        Level level = Build();

        // With nothing taken away the street is reached from the roof.
        Assert.Contains(Tower.Street, WalkedFrom(level, Tower.RoofMain, _ => false));

        for (int floor = Tower.Penthouse; floor >= Tower.Lobby; floor--)
        {
            // Take away the one flight between this floor and the one above: nothing at or below this
            // floor can be walked to, by a lift, a window or anything else.
            string flight = $"stair.{(Tower.WestGoesUpFrom(floor) ? "w" : "e")}{floor}";
            HashSet<string> reached = WalkedFrom(level, Tower.RoofMain, id => id.StartsWith(flight, StringComparison.Ordinal));
            for (int below = floor; below >= Tower.Lobby; below--)
            {
                Assert.DoesNotContain(reached, id => id.StartsWith($"f{below}.", StringComparison.Ordinal));
            }

            Assert.DoesNotContain(Tower.Street, reached);

            // And the way down from a floor is at the other end of it from the way in.
            if (floor < Tower.Penthouse)
            {
                Assert.NotEqual(Tower.WestGoesUpFrom(floor), Tower.WestGoesUpFrom(floor + 1));
            }
        }

        // Crossing a floor means going through all three of its rooms: take the middle one away and the far landing is cut off.
        for (int floor = Tower.Lobby + 1; floor <= Tower.Penthouse; floor++)
        {
            bool arriveWest = Tower.WestGoesUpFrom(floor);
            HashSet<string> reached = WalkedFrom(level, Tower.Landing(floor, arriveWest), id => id == Tower.Room(floor, "b") || id.StartsWith($"stair.{(arriveWest ? "w" : "e")}{floor}", StringComparison.Ordinal));
            Assert.DoesNotContain(Tower.Landing(floor, !arriveWest), reached);
        }
    }

    [Fact]
    public void TheTopIsQuiet_NobodySeesThePlayerOnTheRoof_AndEveryGuardWalksHisRound()
    {
        // Live, for three minutes, with the player stood where the mission starts.
        Level level = Build();
        GameSim sim = Bays.NewSim(level, Tower.Bay, Difficulty.SecretAgent);
        IReadOnlyList<GuardState> guards = sim.Guards.All;
        Dictionary<(int Guard, int Post), float> nearest = [];
        for (int step = 0; step < 180 * 60; step++)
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
        Assert.Equal(0, sim.PartiesOut);
        Assert.Equal(100f, sim.Vitals.Health);
    }

    [Fact]
    public void TheLevel_HasItsOwnTheme_TheOrdinaryRadio_AndAClipForEveryLineSaid()
    {
        Level level = Build();
        Assert.Null(level.Def.Mission!.RadioVoice);
        Assert.Equal(SilverSight.Game.Audio.Voices.Radio, SilverSight.Game.Audio.Voices.RadioOf(level.Def.Mission));
        Assert.Equal((SilverSight.Game.Audio.Music.TowerCalm, SilverSight.Game.Audio.Music.TowerTense), SilverSight.Game.Audio.Music.ThemeOf(Tower.Bay));

        // In five: eighty beats, sixteen bars, at its own pace.
        Assert.Equal(80, SilverSight.Game.Audio.Music.TowerBeats);
        IReadOnlyList<SilverSight.Game.Audio.VoiceLine> clips = SilverSight.Game.Audio.Voices.AllLines();
        IEnumerable<string> said = level.Def.Mission.Objectives.Select(objective => objective.Radio ?? string.Empty).Concat(level.Def.Mission.Cues.Select(cue => cue.Line));
        foreach (string line in said.Where(line => line.Length > 0))
        {
            Assert.Contains(clips, clip => clip.Voice == SilverSight.Game.Audio.Voices.Radio && clip.Text == line);
        }

        // The mission's hidden evidence is in the level under the name the story expects.
        Assert.Equal(Tower.Cheque, SilverSight.Sim.Story.StoryBook.EvidenceItem(11));
        Assert.Contains(level.Def.Items, item => item.Id == Tower.Cheque && item.Kind == ItemKind.Quest);
    }
}
