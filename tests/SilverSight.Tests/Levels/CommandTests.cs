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

namespace SilverSight.Tests.Levels;

/// <summary>COMMAND (R69): that the outpost is whole, that there are two ways through each part of it, and that nobody and nothing is where it can't be.</summary>
public sealed class CommandTests
{
    internal static readonly LevelDef Def = Command.Build(out IReadOnlyList<string> _);
    internal static readonly Level World = Level.Build(Def);

    private static bool CanWalk(Vector3 from, Vector3 to, params string[] without)
    {
        Level world = without.Length == 0 ? World : Level.Build(Def with { Portals = [.. Def.Portals.Where(portal => !without.Contains(portal.RoomA) && !without.Contains(portal.RoomB))] });
        RoutePlanner planner = new(world, new BodyShape(Figures.BodyRadius, GuardTuning.Default.Height, GuardTuning.Default.StepUp) { KeepsOff = true });
        return planner.Plan(from, world.FindRoom(from + Vector3.UnitY * 0.3f), to, world.FindRoom(to + Vector3.UnitY * 0.3f), new RoutePath());
    }

    private static Vector3 Pad(string id) => Def.Pads.Single(pad => pad.Id == id).Position;

    private static Vector3 At(float x, float z) => new(x, 0f, z);

    [Fact]
    public void WhatIsSaidInBothMissions_IsTheSameWordForWord_AndInTheSameOrder()
    {
        // FACTORY and COMMAND are one hour from two sides: what Eagle and Sparrow say to each other when it goes loud is said in both.
        MissionDef here = Command.Build().Mission!, there = Factory.Build().Mission!;
        string[] Said(MissionDef mission, string loud) => [.. mission.Cues.Where(cue => cue.WhenDone == loud && cue.Caption is "EAGLE" or "SPARROW" && cue.WhenDone == loud).OrderBy(cue => cue.AfterSeconds).Select(cue => $"{cue.Caption}/{cue.Voice}: {cue.Line}")];
        string[] theirs = Said(there, Factory.Loud), ours = Said(here, Command.Loud);
        Assert.Equal(5, ours.Length);
        Assert.Equal(ours, theirs.Where(ours.Contains));

        // And the two of them are given the same time over it, once Sparrow has spoken. What is heard is not to the second: here the
        // loudspeakers come between, and everybody waits for those.
        float[] When(MissionDef mission, string loud) => [.. ours.Skip(1).Select(line => mission.Cues.First(cue => cue.WhenDone == loud && line.EndsWith(": " + cue.Line, StringComparison.Ordinal)).AfterSeconds)];
        float[] then = When(there, Factory.Loud), now = When(here, Command.Loud);
        Assert.Equal(then.Select(at => at - then[0]), now.Select(at => at - now[0]));
        string[] overheard = [.. there.Listening.SelectMany(talk => talk.Said).Select(line => $"{line.Voice}: {line.Text}")];
        Assert.All(here.Cues.Where(cue => cue.Voice is Factory.ManagerVoice or Factory.VossVoice), cue => Assert.Contains($"{cue.Voice}: {cue.Line}", overheard));
    }

    [Fact]
    public void NothingWentWrongLayingItOut()
    {
        Command.Build(out IReadOnlyList<string> problems);
        Assert.True(problems.Count == 0, string.Join("\n", problems));
        Assert.True(World.Problems.Count == 0, string.Join("\n", World.Problems));
        string[] found = [.. LevelCheck.Problems(Def).Where(problem => problem.Severity == CheckSeverity.Error).Select(problem => problem.Text).Where(text => !text.Contains("'start'", StringComparison.Ordinal))];
        Assert.True(found.Length == 0, string.Join("\n", found));
    }

    /// <summary>From where the vents come down, there and back: nowhere is a trap.</summary>
    [Fact]
    public void EverythingCanBeWalkedTo_AndBack()
    {
        Vector3 start = At(14f, -23.6f);
        (string Name, Vector3 At)[] places =
        [
            ("the passage", At(-8.3f, -25f)), ("the canteen", At(-3f, -6f)), ("the armoury", At(3f, -9f)), ("the bunks", At(3f, -16f)), ("the briefing room", At(19f, -46f)), ("the school", At(28.3f, -40f)), ("the classroom", At(39f, -30.6f)),
            ("the lockers", At(33f, -43f)), ("the offices", At(41f, -79f)), ("the breakout room", At(38.1f, -86f)), ("the records", At(27f, -88f)), ("the gallery", At(59f, -60f)), ("the racks", At(60f, -38f)), ("the mainframe", At(60f, -11f)), ("the ready room", At(70f, -14f)),
        ];
        string[] wrong = [.. places.Where(place => !CanWalk(start, place.At) || !CanWalk(place.At, start)).Select(place => place.Name)];
        Assert.True(wrong.Length == 0, "no way to or from " + string.Join(", ", wrong));

        Vector3 way = At(49f, -15.7f);
        (string Name, Vector3 At)[] after = [("the security room", At(34f, -20f)), ("the lobby", At(28f, -5f)), ("the front", At(28f, 8f))];
        string[] shut = [.. after.Where(place => !CanWalk(way, place.At)).Select(place => place.Name)];
        Assert.True(shut.Length == 0, "no way out by " + string.Join(", ", shut));
    }

    [Fact]
    public void ThereAreTwoWaysThroughEachPart()
    {
        Vector3 hall = At(20f, -40f), schoolEnd = At(28.3f, -60f), offices = At(27f, -66f), gallery = At(58.3f, -78f), racks = At(60f, -38f), core = At(60f, -18f), way = At(49f, -15.7f), lobby = At(28f, -5f);
        Assert.True(CanWalk(hall, schoolEnd, Command.Briefing), "by the corridor");
        Assert.True(CanWalk(hall, At(24f, -54f), Command.School), "through the briefing room");
        Assert.True(CanWalk(At(33f, -26f), At(33f, -48f), Command.School), "through the classroom and the lockers");
        Assert.True(CanWalk(offices, gallery, Command.Breakout), "across the offices");
        Assert.True(CanWalk(At(29f, -88f), At(42f, -86f), Command.Offices), "behind the offices");
        Assert.True(CanWalk(racks, core, Command.Ready), "straight in to the mainframe");
        Assert.True(CanWalk(racks, At(66f, -12f)), "round by the ready room");
        Assert.True(CanWalk(way, lobby, Command.Security), "straight out");
    }

    /// <summary>The vents, on hands and knees with nothing but the sticks: the whole length of them fits somebody crouched, and the way out of them is the last grille and no other.</summary>
    [Fact]
    public void TheVentsCanBeCrawled_AndOnlyTheLastGrilleLetsAnybodyOut()
    {
        GameSim sim = Playing();
        sim.Guards.Frozen = true;

        // Without touching the crouch key, from before the first step: the mission once began with the player's head through the roof.
        void Head(Vector3 to, int steps)
        {
            for (int i = 0; i < steps; i++)
            {
                Assert.True(!sim.Crawling || sim.Player.Eye.Y < Command.VentTop - 0.1f, $"looking out over the roof from {sim.Player.Eye}");
                Vector3 off = to - sim.Player.Position;
                float yaw = MathF.Atan2(-off.X, -off.Z);
                sim.Step(PlayerCommand.Idle with { Move = new Vector2(0f, new Vector2(off.X, off.Z).Length() > 0.15f ? 1f : 0f), LookYaw = Turn(yaw - sim.Player.Yaw) }, 1f / 60f);
            }
        }

        Head(new Vector3(0f, 3f, -19.4f), 60 * 16);
        Assert.InRange(sim.Player.Position.Z, -19.7f, -18.9f);
        Assert.True(sim.Crawling);
        Head(new Vector3(14f, 3f, -19.4f), 60 * 14);
        Assert.InRange(sim.Player.Position.X, 13.6f, 14.4f);

        // Every other grille, pushed at for four seconds.
        foreach ((float x, float z, float toX, float toZ) in ((float, float, float, float)[])[(0f, -6.6f, -3f, -6.6f), (0f, -9.6f, 3f, -9.6f), (7.2f, -19.4f, 7.2f, -16f), (3.8f, -19.4f, 3.8f, -23f), (9.8f, -19.4f, 9.8f, -23f)])
        {
            sim.Player.Place(World, new Vector3(x, 3f, z), 0f);
            Head(new Vector3(toX, 3f, toZ), 240);
            Assert.True(sim.Crawling, $"out by the grille at {x}, {z}");
        }
    }

    private static float Turn(float by) => MathF.IEEERemainder(by, MathF.Tau);

    /// <summary>Each room under the vents is seen into from them: what the player is there to look at.</summary>
    [Fact]
    public void EachGrilleShowsSomebody()
    {
        LevelState state = new(World);
        foreach ((string who, float x, float z) in ((string, float, float)[])[("canteen.1", 0.2f, -7f), ("canteen.2", 0.2f, -6.2f), ("armoury.1", -0.2f, -9.4f), ("bunks.1", 7.4f, -19.6f), (Command.Trainer, 4.2f, -19.3f), (Command.Trainer, 10.4f, -19.4f)])
        {
            FigureDef one = Def.Figures.Single(figure => figure.Id == who);
            Vector3 eye = new(x, Command.VentY + 0.85f, z), head = one.Position + Vector3.UnitY * (one.Guard!.Asleep ? 0.3f : one.Guard.Seated ? 0.7f : 1.55f);
            Assert.True(World.HasLineOfSight(state, eye, head, World.FindRoom(eye)), $"{who} from {eye}");
        }
    }

    /// <summary>"They generally come at a time where we're not far" (Gavin): as the crow flies, from the farthest corner of the ground it is asked on, in metres. Seven seconds at a run.</summary>
    private const float NotFarMetres = 27f;

    /// <summary>
    /// Gavin: "For example, a spy could be in one of those air vents right now... Eagle's line changes if so". One quip or the other, and never
    /// both; and breaking in on that line, or on the one before it, is COMEDIC TIMING.
    /// </summary>
    [Fact]
    public void LandingOnTheLineAboutTheVents_HasAQuipOfItsOwn()
    {
        LectureLine[] said = Def.Mission!.Lecture!.Said;
        Assert.InRange(Def.Mission.Lecture.LoopSeconds, 28f, 35f);
        for (int line = 0; line < said.Length; line++)
        {
            GameSim sim = Playing();
            List<string> heard = [];
            bool dropped = false;
            for (int after = 0; after < 120 && sim.Seconds < 60.0; after += dropped ? 1 : 0)
            {
                sim.Messages.Clear();
                sim.Step(PlayerCommand.Idle, 1f / 60f);
                heard.AddRange(sim.Messages);
                if (!dropped && sim.LectureAt == line && sim.Seconds > 1.0)
                {
                    dropped = sim.Mission.FinishForPicture(Command.AlarmsDone);
                    sim.Player.Place(World, new Vector3(20f, 0f, -24f), 0f);
                }
            }

            bool vents = said[line].Text == Command.InTheVents;
            Assert.Equal(vents ? 0 : 1, heard.Count(one => one.EndsWith(Command.Quip, StringComparison.OrdinalIgnoreCase)));
            Assert.Equal(vents ? 1 : 0, heard.Count(one => one.EndsWith(Command.OrderedQuip, StringComparison.OrdinalIgnoreCase)));
            Assert.Equal(vents || said[line].Text.Contains("surprise you", StringComparison.Ordinal), sim.LectureCutIronically);
        }
    }

    /// <summary>Act Three's orders are the two partners' letters to each other. COMMAND's went out over a chief who is not there any more.</summary>
    [Fact]
    public void WhoeverWritesTheOrders_SignsThem()
    {
        Assert.All((MissionDef[])[Carrier.Build().Mission!, Factory.Build().Mission!, Def.Mission!], mission =>
        {
            Assert.Equal(mission.OrdersFrom, mission.SignedBy.ToLowerInvariant());
            Assert.Empty(mission.SignedAs);
        });
    }

    /// <summary>The player comes to the nearer of two ways into the breakout room, and whoever is in there comes out to meet them and not behind them.</summary>
    [Fact]
    public void NobodyComesOutOfARoomThePlayerHasJustBeenThrough()
    {
        const float nearerWayIn = 34f - 0.8f;
        Assert.True(Def.Mission!.Parties.Single(party => party.Wave == Command.FromBreakout).Box[0] < nearerWayIn);
        Assert.DoesNotContain(Def.Figures, figure => figure.Guard?.Wave == Command.FromSchool && figure.Room == Command.School);
    }

    /// <summary>
    /// Gavin: "the loud speakers blare out about the cleanup operation, and we see guards leaving the facility ahead of us in the next room".
    /// Running, the player was past the glass before either (R69's review).
    /// </summary>
    [Fact]
    public void WhoeverRunsDownTheGallery_StillSeesTheSquadsGo()
    {
        GameSim sim = Playing();
        sim.Guards.Frozen = true;
        sim.Mission.FinishForPicture(Command.AlarmsDone);
        sim.Mission.FinishForPicture(Command.Dropped);
        List<string> heard = [];
        void Step()
        {
            sim.Messages.Clear();
            sim.Step(PlayerCommand.Idle, 1f / 60f);
            heard.AddRange(sim.Messages);
        }

        // Until all there is to say about the hall has been said.
        for (int i = 0; i < 75 * 60; i++)
        {
            Step();
        }

        sim.Guards.Frozen = false;
        sim.Player.Place(World, new Vector3(58.3f, 0f, -44f), MathF.PI);
        int[] squads = [.. Command.Squads.Select(id => World.Figures.ToList().FindIndex(figure => figure.Def.Id == id))];
        Vector3[] stood = [.. squads.Select(figure => sim.Figures.States[figure].Position)];
        int door = SilverSight.Sim.Gear.Devices.DoorNear(World, Command.RacksDoor, 0f), moved = 0;
        bool told = false, frontFirst = false;
        while (sim.State.DoorLocked[door] && sim.Seconds < 130.0)
        {
            Step();
            told |= heard.Any(line => line.Contains("NOT A REHEARSAL", StringComparison.Ordinal));
            bool[] off = [.. squads.Select((figure, i) => sim.Figures.States[figure].Absent || Vector3.Distance(sim.Figures.States[figure].Position, stood[i]) > 0.5f)];
            moved = off.Count(one => one);
            Assert.True(told || moved == 0, "They left before they were told to.");
            frontFirst |= off[^1] && !off[0];
        }

        Assert.False(sim.State.DoorLocked[door]);
        Assert.True(moved >= Command.AbreastInSquads && frontFirst, $"{moved} had gone, {(frontFirst ? "the nearest first" : "the farthest first")}, told {told}, at {sim.Seconds:0.0} s:\n{string.Join("\n", heard)}");
    }

    /// <summary>Each panel stands where it is asked for, and not far from anywhere its call may be heard.</summary>
    [Fact]
    public void EveryFavoursPanelIsNearWhereItIsAskedFor()
    {
        foreach (AskDef ask in Def.Mission!.Asked!.Asks)
        {
            DeviceDef panel = Def.Devices.Single(device => device.Id == ask.Panel);
            Assert.True(panel.Position.X >= ask.Box[0] - 0.01f && panel.Position.X <= ask.Box[2] + 0.01f && panel.Position.Z >= ask.Box[1] - 0.01f && panel.Position.Z <= ask.Box[3] + 0.01f, $"{ask.Panel} is outside its own ground");
            float farthest = new[] { (0, 1), (0, 3), (2, 1), (2, 3) }.Max(corner => Vector2.Distance(new Vector2(ask.Box[corner.Item1], ask.Box[corner.Item2]), new Vector2(panel.Position.X, panel.Position.Z)));
            Assert.True(farthest <= NotFarMetres, $"{ask.Panel} may be {farthest:0} m off when it is asked for");
        }

        Assert.Equal([3, 4, 5], ((string[])["agent", "secret", "covert"]).Select(clearance => Def.Mission.Asked.Asks.Count(ask => Mission.RankOf(ask.From) <= Mission.RankOf(clearance))));
    }

    /// <summary>Each way into a room that the player may come by: the doorway, and a step inside it.</summary>
    private static readonly (string Into, float X, float Z, float InX, float InZ)[] WaysIn =
    [
        (Command.Canteen, -8.3f, -11.15f, 0f, 1f), (Command.Armoury, 4f, -11.85f, 0f, 1f), (Command.Bunks, 2.6f, -18.9f, 0f, 1f), (Command.Briefing, 16f, -44.15f, 0f, -1f), (Command.Briefing, 26.15f, -54f, -1f, 0f),
        (Command.Classroom, 30.45f, -27f, 1f, 0f), (Command.Classroom, 38f, -36.15f, 0f, 1f), (Command.Lockers, 30.45f, -47f, 1f, 0f), (Command.Offices, 28.3f, -62.15f, 0f, -1f), (Command.Offices, 34f, -84.15f, 0f, 1f), (Command.Offices, 42f, -84.15f, 0f, 1f),
        (Command.Racks, 58.3f, -41.85f, 0f, 1f), (Command.Core, 60f, -19.85f, 0f, 1f), (Command.Core, 68.15f, -12f, -1f, 0f),
    ];

    /// <summary>As in CARRIER, where "some guards are facing doors from the get go". The squads have their orders and mind nobody.</summary>
    [Fact]
    public void NobodyStartsOutFacingAWayIn()
    {
        const float within = 18f, leastDegrees = 60f;
        LevelState state = new(World);
        List<string> wrong = [];
        foreach ((string into, float x, float z, float inX, float inZ) in WaysIn)
        {
            Vector3 eye = new(x + inX * 0.6f, 1.2f, z + inZ * 0.6f);
            int room = World.FindRoom(eye);
            Assert.Equal(into, World.Rooms[room].Def.Id);
            foreach (FigureDef one in Def.Figures.Where(figure => figure.Guard is { Hidden: false, Asleep: false, Dummy: false }))
            {
                Vector3 head = one.Position + Vector3.UnitY * 1.55f, to = eye - head;
                float yaw = one.YawDegrees * MathF.PI / 180f;
                float off = MathF.Acos(Math.Clamp(Vector2.Dot(Vector2.Normalize(new Vector2(to.X, to.Z)), new Vector2(-MathF.Sin(yaw), -MathF.Cos(yaw))), -1f, 1f)) * 180f / MathF.PI;
                if (to.Length() < within && off < leastDegrees && World.HasLineOfSight(state, eye, head, room))
                {
                    wrong.Add($"{one.Id} faces the way into {into} at {x:0.0},{z:0.0}: {to.Length():0.0} m off, {off:0} degrees");
                }
            }
        }

        Assert.True(wrong.Count == 0, string.Join("\n", wrong));
    }

    /// <summary>DONK wants five helmets shot off: there are some to spare on Agent without the squads', which do not count.</summary>
    [Fact]
    public void MoreOfThemAreThereAtEachClearance_AndHelmetsToSpareOnTheEasiest()
    {
        FigureDef[] people = [.. Def.Figures.Where(figure => figure.Guard is not null && !Command.Squads.Contains(figure.Id))];
        int On(params string[] from) => people.Count(one => from.Contains(one.Guard!.From));
        int agent = On("agent"), secret = On("agent", "secret"), covert = On("agent", "secret", "covert");
        Assert.True(agent < secret && secret < covert, $"{agent}, {secret}, {covert}");
        Assert.InRange(people.Count(one => one.Outfit == "helmet_guard" && one.Guard!.From == "agent"), 8, 20);
    }

    /// <summary>Whoever comes out of a room off the way can get to it.</summary>
    [Fact]
    public void EveryoneWhoComes_CanGetToWhereTheyAreWanted()
    {
        (int Wave, Vector3 To)[] wanted =
        [
            (Command.FromPassage, At(8f, -32f)), (Command.FromSchool, At(20f, -24f)), (Command.FromLockers, At(28.3f, -40f)), (Command.FromOffices, At(28.3f, -58f)), (Command.FromBreakout, At(48.6f, -79f)), (Command.FromReady, At(64f, -12f)),
            (Command.FromRacks, At(60f, -18f)), (Command.FromReadyAgain, At(64f, -12f)), (Command.FromSecurity, At(44f, -15.4f)), (Command.InLobby, At(32.6f, -11f)),
        ];
        Assert.Equal(Def.Mission!.Parties.Select(party => party.Wave).Order(), wanted.Select(one => one.Wave).Order());
        foreach ((int wave, Vector3 to) in wanted)
        {
            FigureDef[] lot = [.. Def.Figures.Where(figure => figure.Guard?.Wave == wave)];
            Assert.NotEmpty(lot);
            Assert.All(lot, one => Assert.True(CanWalk(one.Position, to), $"{one.Id} at {one.Position}"));
        }
    }

    internal static GameSim Playing(string clearance = "agent", uint seed = 1u) => Bays.NewSim(World, Command.Bay, Difficulty.Find(clearance), seed);
}
