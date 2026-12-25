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

        /// <summary>Sits down at a terminal at a plan point, goes down its menu to an entry, chooses it, and gets up again.</summary>
        public void Terminal(float x, float z, int entry)
        {
            void Tap(PlayerCommand command)
            {
                sim.Step(command, Step);
                sim.Step(PlayerCommand.Idle, Step);
            }

            UseAt(x, z, SilverSight.Sim.Gear.Devices.SitSeconds + 2f, () => sim.Devices.Mode == SilverSight.Sim.Gear.ScreenMode.Terminal);
            for (int i = 0; i < entry; i++)
            {
                Tap(new PlayerCommand(new Vector2(0f, -1f), 0f, 0f, CommandButtons.None));
            }

            Assert.Equal(entry, sim.Devices.Selected);
            Tap(PlayerCommand.Idle with { Buttons = CommandButtons.Use });
            Tap(PlayerCommand.Idle with { Buttons = CommandButtons.Jump });
            Assert.Equal(SilverSight.Sim.Gear.ScreenMode.None, sim.Devices.Mode);
        }

        /// <summary>
        /// Down a stair from the landing of a floor to the landing below: along the gallery, across the
        /// top, down the flight. The flight to the lobby is twice as long as the others.
        /// </summary>
        public void Down(bool west, int from)
        {
            float gallery = west ? 2.6f : Tower.Width - 2.6f, flight = west ? 0.85f : Tower.Width - 0.85f;
            float top = Tower.FlightZ1(from - 1) + 1.3f;
            Walk((gallery, 5f), (gallery, top), (flight, top), (flight, 5f));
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
    public void EveryFloorIsGlassToTheCity_TheTradingFloorIsOneHall_AndTheLobbyIsTallBehindAGlassFront()
    {
        // R29's review: "a few small dim boxes", "no windows where it matters", "nothing to hide behind".
        Level level = Build();
        float GlassOf(Func<string, bool> inside, Func<Room, bool> outside)
        {
            float metres = 0f;
            foreach (Portal portal in level.Portals)
            {
                Room a = level.Rooms[portal.RoomA], b = level.Rooms[portal.RoomB];
                if (portal.Def.Fence && ((inside(a.Def.Id) && outside(b)) || (inside(b.Def.Id) && outside(a))))
                {
                    metres += Vector2.Distance(portal.A, portal.B);
                }
            }

            return metres;
        }

        // Every floor above the lobby: most of its street side is glass onto open air, and its back is glazed too.
        for (int floor = Tower.Trading; floor <= Tower.Penthouse; floor++)
        {
            string prefix = $"f{floor}.";
            float front = GlassOf(id => id.StartsWith(prefix, StringComparison.Ordinal), room => room.Def.OpenSky && room.Def.Id.Contains(".win", StringComparison.Ordinal));
            float back = GlassOf(id => id.StartsWith(prefix, StringComparison.Ordinal), room => room.Def.OpenSky && room.Def.Id.Contains(".back", StringComparison.Ordinal));
            output.WriteLine($"floor {floor}: {front:0.0} m of glass on the street, {back:0.0} m behind.");
            Assert.True(front >= (floor == Tower.Records ? 22f : 30f), $"Floor {floor} has only {front:0.0} m of glass on the street.");
            // The records floor keeps its strongroom and its guard room blind.
            Assert.True(back >= (floor == Tower.Records ? 5f : 9f), $"Floor {floor} has only {back:0.0} m of glass at the back.");
        }

        // The trading floor is one hall, with a gallery reached by steps, and things in it to stand behind.
        Room hall = level.Rooms.First(room => room.Def.Id == Tower.Room(Tower.Trading, "b"));
        float width = hall.Def.Outline.Max(point => point.X) - hall.Def.Outline.Min(point => point.X), depth = hall.Def.Outline.Max(point => point.Y) - hall.Def.Outline.Min(point => point.Y);
        Assert.True(width * depth >= 450f, $"The trading hall is {width:0.0} by {depth:0.0} m.");
        Assert.Contains(level.Rooms, room => room.Def.Id == Tower.Room(Tower.Trading, "b.gallery") && room.Def.FloorY > Tower.FloorY(Tower.Trading) + 0.5f);
        int Standing(string room) => level.Def.Props.Count(prop => prop.Room == room && !prop.Glass && prop.Max.Y - prop.Min.Y >= 1.9f);
        Assert.Equal(Tower.HallPillars.Count + Tower.PriceBoards.Count, Standing(hall.Def.Id));
        Assert.True(Tower.StandingCover >= 2f);

        // The lobby is two storeys high, its front is glass onto the street, and it has pillars.
        Room lobby = level.Rooms.First(room => room.Def.Id == Tower.Room(Tower.Lobby, "b"));
        Assert.True(lobby.Def.CeilingY - lobby.Def.FloorY >= 6f);
        Assert.True(GlassOf(id => id.StartsWith("f0.front", StringComparison.Ordinal), room => room.Def.Id == Tower.Street) >= 20f);
        Assert.True(Standing(lobby.Def.Id) >= Tower.LobbyPillars.Count);
    }

    [Fact]
    public void TheLifts_StandOpenUntilTheAlarm_ThenShutForGood_AndNobodyIsShutIn()
    {
        Level level = Build();
        int[] lifts = [.. Enumerable.Range(0, level.Doors.Count).Where(door => level.Portals[level.Doors[door]].Def.Door is { ShutsOnAlarm: true })];
        Assert.Equal(5, lifts.Length);

        GameSim sim = Bays.NewSim(level, Tower.Bay, Difficulty.Agent);
        SendGuardsAway(sim);
        Run(sim, 1f);
        Assert.False(sim.LockedDown);
        Assert.All(lifts, door => Assert.Equal(DoorPhase.Open, sim.Doors.Phase(door)));
        sim.Guards.RaiseAlarmAt(sim.Player.Position, sim.Player.Room, sim.Events);
        Run(sim, 2f);
        Assert.True(sim.LockedDown);
        Assert.All(lifts, door => Assert.Equal(DoorPhase.Closed, sim.Doors.Phase(door)));
        Assert.All(lifts, door => Assert.True(sim.State.DoorBarred[door]));

        // Stood in a car when it rings: that one is left open, the rest shut.
        GameSim inside = Bays.NewSimAt(level, Tower.Bay, Difficulty.Agent, new Vector3((Tower.LiftX0 + Tower.LiftX1) / 2f, Tower.FloorY(Tower.Records), Tower.LiftZ1 - 0.8f), 0f);
        SendGuardsAway(inside);
        Run(inside, 0.5f);
        Assert.Equal(Tower.Room(Tower.Records, "lift"), level.Rooms[inside.Player.Room].Def.Id);
        inside.Guards.RaiseAlarmAt(inside.Player.Position, inside.Player.Room, inside.Events);
        Run(inside, 2f);
        int mine = lifts.Single(door => level.Rooms[level.Portals[level.Doors[door]].RoomA].Def.Id == Tower.Room(Tower.Records, "lift") || level.Rooms[level.Portals[level.Doors[door]].RoomB].Def.Id == Tower.Room(Tower.Records, "lift"));
        Assert.Equal(DoorPhase.Open, inside.Doors.Phase(mine));
        Assert.False(inside.State.DoorBarred[mine]);
        Assert.All(lifts.Where(door => door != mine), door => Assert.Equal(DoorPhase.Closed, inside.Doors.Phase(door)));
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
        IEnumerable<string> said = level.Def.Mission.Objectives.Select(objective => objective.Radio ?? string.Empty).Concat(level.Def.Mission.Cues.Where(cue => !cue.Seen).Select(cue => cue.Line));
        foreach (string line in said.Where(line => line.Length > 0))
        {
            Assert.Contains(clips, clip => clip.Voice == SilverSight.Game.Audio.Voices.Radio && clip.Text == line);
        }

        // The mission's hidden evidence is in the level under the name the story expects.
        Assert.Equal(Tower.Cheque, SilverSight.Sim.Story.StoryBook.EvidenceItem(12));
        Assert.Contains(level.Def.Items, item => item.Id == Tower.Cheque && item.Kind == ItemKind.Quest);
    }
}
