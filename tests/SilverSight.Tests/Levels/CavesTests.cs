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
/// CAVES (R28): the level is sound and is what was settled with Gavin: a beach, a sea cave, a flooded
/// gallery, a chasm with two spans, a crystal chamber and the base's back door, in one line with
/// nothing that skips a stage.
/// </summary>
public sealed class CavesTests(ITestOutputHelper output)
{
    internal const float Step = 1f / 60f;

    internal static Level Build() => Bays.BuildRig(Caves.Bay, RigTime.Night, -1, []);

    /// <summary>A sim in which nobody senses or walks: for trying the place itself.</summary>
    internal static GameSim Quiet(Level level, string difficulty = "agent", Vector3? at = null, float yaw = -MathF.PI / 2f)
    {
        GameSim sim = at is Vector3 where
            ? Bays.NewSimAt(level, Caves.Bay, Difficulty.Find(difficulty), where, yaw)
            : Bays.NewSim(level, Caves.Bay, Difficulty.Find(difficulty));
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

    /// <summary>A point standing on the level's ground. Fails the test if it is in the rock.</summary>
    internal static Vector3 On(Level level, float x, float z)
    {
        Assert.True(TryOn(level, x, z, out Vector3 at), $"({x}, {z}) is in the rock.");
        return at;
    }

    /// <summary>The point on the level's ground at a place in plan, if there is ground there.</summary>
    internal static bool TryOn(Level level, float x, float z, out Vector3 at)
    {
        // The ground is at one of a few heights: look a little above each until a room is found there.
        for (float y = Caves.PitY; y <= Caves.DoorY + 2f; y += 0.4f)
        {
            int room = level.FindRoom(new Vector3(x, y, z));
            if (room >= 0 && y - level.Rooms[room].FloorAt(new Vector2(x, z)) is >= 0f and < 1.2f)
            {
                at = new Vector3(x, level.Rooms[room].FloorAt(new Vector2(x, z)), z);
                return true;
            }
        }

        at = default;
        return false;
    }
    [Fact]
    public void TheLevel_Builds_WithNoTrouble_AndPassesTheChecker()
    {
        LevelDef def = Caves.Build(out IReadOnlyList<string> problems);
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
        Assert.Empty(SilverSight.Sim.Gear.LockCheck.Problems(level, Caves.StartPad));
        GameSim sim = Bays.NewSim(level, Caves.Bay, Difficulty.CovertAgent);
        Assert.Empty(sim.Mission.Problems);
        output.WriteLine($"{def.Rooms.Count} rooms, {def.Portals.Count} portals, {def.Props.Count} props, {def.Figures.Count} figures, {def.Lamps.Count} lamps.");
    }

    /// <summary>Whether one room can be walked to from another by the level's openings, with some rooms shut off.</summary>
    private static bool Reaches(Level level, int from, int to, Func<Room, bool> shut)
    {
        HashSet<int> seen = [from];
        Queue<int> next = new([from]);
        while (next.Count > 0)
        {
            int room = next.Dequeue();
            if (room == to)
            {
                return true;
            }

            foreach (int index in level.Rooms[room].Portals)
            {
                Portal portal = level.Portals[index];
                int other = portal.Other(room);
                if (!portal.Def.Fence && other >= 0 && !shut(level.Rooms[other]) && seen.Add(other))
                {
                    next.Enqueue(other);
                }
            }
        }

        return false;
    }

    [Fact]
    public void TheWayIsOneLine_NoStageCanBeGotRound_AndTheSideCavesAreDeadEnds()
    {
        // Gavin, 24 Dec 2026: "the levels tend to feel a bit too broad/open so you can bypass a lot of
        // them". Here every stage is a cut in the way: shut any one of them and the door cannot be reached.
        Level level = Build();
        int start = level.FindRoom(On(level, Caves.Start.X, Caves.Start.Y) + Vector3.UnitY * 0.5f), end = level.RoomIndex(Caves.Threshold);
        Assert.True(start >= 0 && end >= 0);
        Assert.True(Reaches(level, start, end, _ => false), "There is no way from the boat to the back door at all.");

        // A room is part of a stage if any of it lies in the stage's part of the plan.
        static bool In(Room room, float x0, float z0, float x1, float z1) =>
            MathF.Min(room.BoundsMax.X, x1) - MathF.Max(room.BoundsMin.X, x0) > 0.05f && MathF.Min(room.BoundsMax.Y, z1) - MathF.Max(room.BoundsMin.Y, z0) > 0.05f;
        (string Name, Func<Room, bool> Is)[] cuts =
        [
            ("the cave mouth", room => In(room, Caves.CliffX, 0f, 48f, Caves.LandZ)),
            ("the sea cave", room => In(room, 48f, 0f, 76f, Caves.LandZ)),
            ("the gallery's second reach", room => In(room, 91f, 43f, 99f, 48f)),
            ("the neck the rockfall is in", room => In(room, Caves.RockfallX, 29f, 120f, 33f)),
            ("the climb out of the water", room => In(room, 122f, 0f, 132f, Caves.LandZ)),
            ("the west span", room => room.Def.Id == Caves.SpanWest),
            ("the island", room => In(room, Caves.ChasmWestX1, 0f, Caves.ChasmEastX0, Caves.LandZ)),
            ("the east span", room => room.Def.Id == Caves.SpanEast),
            ("the way up to the crystal", room => In(room, 174f, 0f, 182f, Caves.LandZ)),
            ("the crystal chamber", room => In(room, 182f, 26f, 208f, 58f)),
            ("the way to the door", room => In(room, 208f, 0f, 218f, Caves.LandZ)),
            ("the doorway", room => room.Def.Id.StartsWith("door.", StringComparison.Ordinal)),
        ];
        foreach ((string name, Func<Room, bool> isCut) in cuts)
        {
            Assert.Contains(level.Rooms, room => isCut(room));
            Assert.False(Reaches(level, start, end, isCut), $"There is a way round {name}.");
        }

        // The dead ends are dead ends: each side cave joins one other open place and no more.
        static bool Touch(Caves.Open a, Caves.Open b) =>
            MathF.Min(a.X1, b.X1) - MathF.Max(a.X0, b.X0) > -0.01f && MathF.Min(a.Z1, b.Z1) - MathF.Max(a.Z0, b.Z0) > -0.01f
            && (MathF.Min(a.X1, b.X1) - MathF.Max(a.X0, b.X0) > 0.1f || MathF.Min(a.Z1, b.Z1) - MathF.Max(a.Z0, b.Z0) > 0.1f);
        foreach (string side in (string[])["seacave.store", "gallery.alcove", "crystal.side", "sally.2"])
        {
            Caves.Open cave = Caves.Opens.Single(open => open.Name == side);
            Assert.Single(Caves.Opens, other => other.Name != side && Touch(cave, other));
        }
        // The stages climb: the beach, down to the water, up three times.
        Assert.Equal(Caves.BeachY, On(level, 20f, 36f).Y, 0.01f);
        Assert.Equal(Caves.CaveY, On(level, 60f, 40f).Y, 0.01f);
        Assert.Equal(Caves.CaveY, On(level, 110f, 30f).Y, 0.01f);
        Assert.Equal(Caves.ChasmY, On(level, 157f, 30f).Y, 0.01f);
        Assert.Equal(Caves.CrystalY, On(level, 195f, 44f).Y, 0.01f);
        Assert.Equal(Caves.DoorY, On(level, 228f, 44f).Y, 0.01f);

        // The chasm's drops are roped off on every side but one: the open side of each span, which is a
        // way in and not a way out. Nothing leads on from the bottom.
        foreach (string drop in (string[])["chasm.west.north", "chasm.west.south", "chasm.east.north", "chasm.east.south"])
        {
            Room pit = level.Rooms[level.RoomIndex(drop)];
            Assert.Equal(Caves.PitY, pit.FloorMin, 0.01f);
            Assert.NotEmpty(pit.Portals);
            int pitIndex = level.RoomIndex(drop);
            Assert.All(pit.Portals, index => Assert.True(level.Portals[index].Def.Fence || level.Rooms[level.Portals[index].Other(pitIndex)].Def.Id is Caves.SpanWest or Caves.SpanEast, $"'{drop}' can be walked into from somewhere that is not a span."));
            Assert.Equal(drop.EndsWith("south", StringComparison.Ordinal) ? 1 : 0, pit.Portals.Count(index => !level.Portals[index].Def.Fence));
        }
    }

    [Fact]
    public void EverySoldier_WalksHisWholeRound_AndNobodySeesThePlayerByTheBoat()
    {
        // Live, for three minutes, with the player stood where the mission starts.
        Level level = Build();
        GameSim sim = Bays.NewSim(level, Caves.Bay, Difficulty.SecretAgent);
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

        Assert.False(sim.Mission.Stats.Seen, "Somebody saw the player stood by the boat: " + string.Join(", ", guards.Where(guard => guard.HasSpotted || guard.Notice > 0.3f).Select(guard => guard.Id)));
        Assert.False(sim.Guards.AlarmOn);
        Assert.False(sim.TideTurned);
        Assert.Equal(0, sim.PartiesOut);
        Assert.Equal(100f, sim.Vitals.Health);
    }

    [Fact]
    public void TheDark_ShortensSight_TheRadioIsTheUsualOne_AndTheLevelHasItsOwnTheme()
    {
        Level level = Build();
        GameSim sim = Bays.NewSim(level, Caves.Bay, Difficulty.SecretAgent);
        MissionDef mission = level.Def.Mission!;
        Assert.Equal(Caves.DarkSightMetres, sim.Guards.Tuning.SightMetres);

        // Eased after Gavin's first play (25 Dec 2026: "Guards seemed to be abld to spot me quite easily"):
        // they see less far, a lit torch is seen across a chamber and no further, and they are half as
        // long again in noticing, more at the edge of their view. Against the usual guard of this clearance:
        SilverSight.Sim.Actors.GuardTuning usual = SilverSight.Sim.Actors.GuardTuning.Default.For(Difficulty.SecretAgent), here = sim.Guards.Tuning;
        Assert.True(here.SightMetres <= 22f && here.SightMetres * here.DarkScale < 6f);
        Assert.True(here.SightMetres * mission.Torch!.SeenScale < 25f, $"A lit torch is seen at {here.SightMetres * mission.Torch.SeenScale:0} m.");
        Assert.Equal(usual.DifficultyTimeScale * 1.5f, here.DifficultyTimeScale, 3);
        Assert.Equal(usual.EdgeTimeScale * 1.5f, here.EdgeTimeScale, 3);

        // The rule about the signal lamp is as it was (he chose "leave the rule, ease the guards").
        Assert.Contains(mission.Objectives, objective => objective is { Id: "unlit", Kind: ObjectiveKind.Avoid, Rule: AvoidRule.Alarm, Until: "lamp", From: "covert" });
        Assert.Null(mission.RadioVoice);
        Assert.Equal((SilverSight.Game.Audio.Music.CavesCalm, SilverSight.Game.Audio.Music.CavesTense), SilverSight.Game.Audio.Music.ThemeOf(Caves.Bay));

        // Every line the radio says here has a clip in the usual voice, and none is too long for the screen.
        IReadOnlyList<SilverSight.Game.Audio.VoiceLine> clips = SilverSight.Game.Audio.Voices.AllLines();
        string[] said = [.. mission.Objectives.Select(objective => objective.Radio).OfType<string>(), .. mission.Cues.Select(cue => cue.Line)];
        Assert.True(said.Length >= 12);
        foreach (string line in said)
        {
            Assert.Contains(clips, clip => clip.Voice == SilverSight.Game.Audio.Voices.Radio && clip.Text == line);
            Assert.True(line.Length <= 52, $"Too long for the screen: '{line}'.");
        }

        // What is issued: two charges, the detonator, a camera, a torch that is out under the sky.
        Assert.Equal(Caves.ChargesIssued, sim.Devices.Charges);
        Assert.True(sim.Weapons.SlotOf(SilverSight.Sim.Weapons.Arsenal.Detonator.Id) >= 0);
        Assert.True(sim.Devices.HasCamera);
        Assert.True(sim.HasTorch);
        Assert.False(sim.TorchOn);
        Assert.DoesNotContain(BadgeKind.NeverSeen, Badges.OnOffer(level.Def));

        // Who is here: the garrison in their own outfit, a good many with torches, and six parties held back.
        FigureDef[] guards = [.. level.Def.Figures.Where(figure => figure.Guard is not null)];
        Assert.All(guards, guard => Assert.StartsWith("garrison", guard.Outfit));
        Assert.Equal("garrison", SilverSight.Sim.Bodies.Outfit.Find("garrison").Name);
        Assert.True(guards.Count(guard => guard.Guard!.Torch) >= 10);
        Assert.Equal(30, guards.Count(guard => guard.Guard!.Wave == 0));
        Assert.Equal(21, guards.Count(guard => guard.Guard!.Wave >= SiegeDef.FirstWave));
        Assert.Equal(6, mission.Parties.Length);
        Assert.All(mission.Parties, party => Assert.Contains(guards, guard => guard.Guard!.Wave == party.Wave));

        // The bays that start part-way along are the same level.
        Assert.All(Caves.StageBays, bay => Assert.NotNull(Bays.BuildRig(bay, RigTime.Night, -1, []).FindPad("bay." + bay)));
    }
}
