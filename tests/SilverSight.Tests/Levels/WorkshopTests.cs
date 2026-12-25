using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Design;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using Xunit.Abstractions;
using Music = SilverSight.Game.Audio.Music;
using Sounds = SilverSight.Game.Audio.Sounds;

namespace SilverSight.Tests.Levels;

/// <summary>
/// WORKSHOP (R32): the level is sound and is what was settled: an arch with a shop, a range and a loft,
/// a walled yard with a gate, a coal stage and a signal cabin, five waves close together by the gate and
/// over the wall, and a back gate that is shut until Quill has packed.
/// </summary>
public sealed class WorkshopTests(ITestOutputHelper output)
{
    private const float Step = 1f / 60f;

    internal static Level Build() => Bays.BuildRig(Workshop.Bay, RigTime.Night, -1, []);

    /// <summary>A sim with the player stood somewhere, the attackers held still so nothing but the test moves them.</summary>
    internal static GameSim At(Level level, Vector3 where, float yaw, string difficulty = "agent")
    {
        GameSim sim = Bays.NewSimAt(level, Workshop.Bay, Difficulty.Find(difficulty), where, yaw);
        sim.Guards.Frozen = true;
        return sim;
    }

    internal static void Run(GameSim sim, float seconds, CommandButtons hold = CommandButtons.None)
    {
        for (int i = 0; i < seconds * 60f; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = hold }, Step);
        }
    }

    /// <summary>Turns the player to face a point.</summary>
    internal static void Face(GameSim sim, Vector3 point)
    {
        Vector3 to = point - sim.Player.Position;
        float yaw = MathF.Atan2(-to.X, -to.Z);
        sim.Step(PlayerCommand.Idle with { LookYaw = MathF.IEEERemainder(yaw - sim.Player.Yaw, MathF.Tau) }, Step);
    }

    internal static DeviceDef Device(Level level, string id) => level.Def.Devices.First(device => device.Id == id);

    internal static int IndexOf(Level level, string id) => Enumerable.Range(0, level.Def.Devices.Count).First(i => level.Def.Devices[i].Id == id);

    /// <summary>Brings the attackers of a wave into the level and stands the first of them somewhere.</summary>
    internal static GuardState Put(GameSim sim, int wave, Vector3 where, string room)
    {
        sim.Guards.SendWave(SiegeDef.FirstWave + wave, where, sim.Level.RoomIndex(room), sim.Events);
        GuardState man = sim.Guards.All.First(guard => guard.Wave == SiegeDef.FirstWave + wave);
        sim.Figures.Place(man.Figure, where, 0f, sim.Level.RoomIndex(room));
        return man;
    }

    [Fact]
    public void TheLevel_BuildsWithNoTrouble_AndTheCheckerFindsItPlayable()
    {
        LevelDef def = Workshop.Build(out IReadOnlyList<string> builderProblems);
        Level level = Level.Build(def);
        List<CheckProblem> found = LevelCheck.Problems(def);
        foreach (string problem in builderProblems.Concat(level.Problems).Concat(found.Select(p => $"{p.Severity}: {p.Text}")))
        {
            output.WriteLine(problem);
        }

        output.WriteLine($"{def.Rooms.Count} rooms, {def.Portals.Count} portals, {def.Figures.Count} figures, {def.Devices.Count} devices, {def.Props.Count} props.");
        Assert.Empty(builderProblems);
        Assert.Empty(level.Problems);
        Assert.DoesNotContain(found, problem => problem.Severity == CheckSeverity.Error);
        Assert.DoesNotContain(found, problem => problem.Text.Contains("stands in the way", StringComparison.Ordinal));
        Assert.Empty(LockCheck.Problems(level, Workshop.StartPad));
        Assert.Empty(new Mission(level, Difficulty.CovertAgent).Problems);
        Assert.Equal("Workshop", def.Mission!.Title);
    }

    [Fact]
    public void NothingFloats_NoWayIsPlugged_AndTheHouseFrontsRepeatByTheStorey()
    {
        // The three checks every level is held to, called here so that their shared lists of levels
        // need not be touched while four levels are built at once. The merge adds the bay to those lists.
        new World.FloatingThingsTests(output).NothingHangsInTheAir(Workshop.Bay);
        new World.SolidThingsTests(output).NothingSolid_PlugsAWayThroughARoom_ForABodyWithItsWidth(Workshop.Bay);
        new World.SolidThingsTests(output).NoWallButton_SitsOnADoor(Workshop.Bay);
        new World.HouseFrontTests(output).AHouseFront_RepeatsEveryStorey_OnWhateverWearsIt(Workshop.Bay);
    }

    [Fact]
    public void EveryoneCanWalk_FromTheGateAndFromTheLot_ToEveryRoomOfTheArch_AndYouToTheCabinAndTheLoft()
    {
        Level level = Build();
        RoutePlanner planner = new(level, new BodyShape(0.3f, 1.8f, 0.4f));
        RoutePath path = new();
        (Vector3 At, string Room)[] from = [(new Vector3(22f, 0f, 42f), Workshop.StreetCorner), (new Vector3(-17f, Workshop.StageTop, 24f), Workshop.Lot)];
        (Vector3 At, string Room)[] to =
        [
            (new Vector3(5.5f, 0f, 6f), Workshop.Shop), (new Vector3(12.6f, 0f, 6f), Workshop.Range), (new Vector3(5f, Workshop.LoftY, 14f), Workshop.Loft),
            (new Vector3(-4.6f, Workshop.CabinFloorY, 34.5f), Workshop.Cabin), (new Vector3(-4.6f, 0f, 34.5f), Workshop.CabinBase), (new Vector3(8f, 0f, 24f), Workshop.YardMain),
        ];
        foreach ((Vector3 start, string startRoom) in from)
        {
            foreach ((Vector3 end, string endRoom) in to)
            {
                Assert.True(planner.Plan(start, level.RoomIndex(startRoom), end, level.RoomIndex(endRoom), path), $"No way from {startRoom} to {endRoom}.");
            }
        }

        // The loft's hatch is a rail, not a way down: the only way to the loft is the stair.
        // (The three rails are the hatch's and the signal cabin's two windows.)
        Assert.Equal(3, level.Portals.Count(portal => portal.Def.Fence));
        Portal hatch = level.Portals.Single(portal => portal.Def.Fence && level.RoomIndex(Workshop.Hatch) is int room && (portal.RoomA == room || portal.RoomB == room));
        Assert.Equal(Workshop.LoftY, hatch.Def.SillY);
        float middle = (Workshop.HatchX0 + Workshop.HatchX1) / 2f;
        LevelState state = new(level);
        Assert.True(level.HasLineOfSight(state, new Vector3(middle, Workshop.LoftY + 1.3f, 15.6f), new Vector3(middle, 1.2f, 30f), level.RoomIndex(Workshop.Loft)),
            "The yard cannot be seen from the loft's hatch.");
        Assert.True(level.HasLineOfSight(state, new Vector3(middle, Workshop.LoftY + 1.3f, 15.9f), new Vector3(Workshop.StreetGate.X, 1.2f, Workshop.YardZ1 - 1f), level.RoomIndex(Workshop.Loft)),
            "The gate cannot be seen from the loft's hatch.");

        // Nothing that is only there to be looked at stands across a door, a gate or the hatch.
        foreach (PropDef prop in level.Def.Props.Where(prop => prop.Scenery && !prop.Passing))
        {
            foreach ((Vector2 at, float half, float low, float high) in new[]
            {
                (Workshop.MainDoor, Workshop.MainDoorWidth / 2f, 0f, 2.5f), (Workshop.RangeDoor, 0.55f, 0f, 2.1f), (Workshop.StreetGate, Workshop.StreetGateWidth / 2f, 0f, 3.2f),
                (Workshop.BackGate, 1.5f, 0f, 3.2f), (new Vector2(middle, Workshop.YardZ0), (Workshop.HatchX1 - Workshop.HatchX0) / 2f, Workshop.LoftY, Workshop.HatchHead),
            })
            {
                bool alongX = at != Workshop.BackGate;
                float across = alongX ? at.X : at.Y, through = alongX ? at.Y : at.X;
                (float min, float max, float near, float far) = alongX ? (prop.Min.X, prop.Max.X, prop.Min.Z, prop.Max.Z) : (prop.Min.Z, prop.Max.Z, prop.Min.X, prop.Max.X);
                bool crosses = min < across + half - 0.02f && max > across - half + 0.02f && near < through + 0.6f && far > through - 0.6f && prop.Min.Y < high - 0.02f && prop.Max.Y > low + 0.05f;
                Assert.False(crosses, $"'{prop.Id}' stands across the opening at {at}.");
            }
        }
    }

    [Fact]
    public void TheLevel_HasItsOwnTheme_InSeven_ItsOwnSounds_AndAnOutfitForQuill()
    {
        Assert.Equal((Music.WorkshopCalm, Music.WorkshopTense), Music.ThemeOf(Workshop.Bay));
        Assert.Equal(0, Music.WorkshopBeats % 7);
        short[] calm = Music.RenderWorkshopCalm(), tense = Music.RenderWorkshopTense();
        foreach (short[] theme in (short[][])[calm, tense])
        {
            float seconds = theme.Length / (float)SilverSight.Engine.Audio.Synth.DefaultSampleRate;
            Assert.InRange(seconds, 26f, 27.5f);
            Assert.True(theme.Max(sample => Math.Abs((int)sample)) > 6000, "The theme is all but silent.");
        }

        Assert.NotEqual(calm, tense);

        // Unlike the others: no other level's theme is this long, so none is these bars at this pace.
        (string Calm, string Tense)[] others = [.. ((string[])["barracks", "train", "vienna", "safehouse", "embassy", "archive", "jungle", "tower", "prison", "caves", "shipyard", "summit", "platform"]).Select(Music.ThemeOf)];
        Assert.DoesNotContain((Music.WorkshopCalm, Music.WorkshopTense), others);

        // A sound for the train and for each trap that has not the explosion's, each one heard.
        Assert.Equal(4, Sounds.Workshop.Count);
        foreach (SilverSight.Engine.Audio.SfxPreset preset in Sounds.Workshop)
        {
            short[] sound = SilverSight.Engine.Audio.Synth.Render(preset);
            Assert.True(sound.Max(sample => Math.Abs((int)sample)) > 3000, $"'{preset.Name}' is all but silent.");
            Assert.DoesNotContain(preset.Voices, voice => voice.Sweep < 0f);
        }

        float train = SilverSight.Engine.Audio.Synth.Render(Sounds.Workshop[0]).Length / (float)SilverSight.Engine.Audio.Synth.DefaultSampleRate;
        Assert.InRange(train, Workshop.TrainSeconds - 0.5f, Workshop.TrainSeconds + 3f);

        Level level = Build();
        Assert.Equal("quill", level.Def.Figures.Single(figure => figure.Id == Workshop.Quill).Outfit);
        Assert.Equal("quill", SilverSight.Sim.Bodies.Outfit.Find("quill").Name);
        Assert.Equal("marsh", level.Def.Figures.Single(figure => figure.Id == Workshop.Marsh).Outfit);
        Assert.All(level.Def.Figures.Where(figure => figure.Guard is not null), figure => Assert.StartsWith("contractor", figure.Outfit));
    }

    [Fact]
    public void EveryRadioLine_FitsARadioLine_AndTheMissionIsFourMinutesAtMost()
    {
        MissionDef mission = Workshop.Build().Mission!;
        IEnumerable<string> radio = mission.Objectives.Select(objective => objective.Radio ?? string.Empty).Concat(mission.Cues.Where(cue => !cue.Seen).Select(cue => cue.Line));
        Assert.All(radio, line => Assert.True(line.Length <= 90, $"'{line}' is {line.Length} characters."));
        Assert.Equal(3, radio.Count(line => line.Length > 0));
        // Four minutes is what it is played against. Left quite alone the siege would run a little
        // under five: the gaps are for a slow hand, and close up for a quick one.
        Assert.Equal(240f, mission.TargetSeconds);
        Assert.True(Workshop.SquadSeconds()[^1] + Workshop.OverSeconds <= Workshop.LongestSiegeSeconds);
        Assert.True(mission.StartsUnarmed);
        Assert.Equal(["hold", "quill", "out"], new Mission(Level.Build(Workshop.Build()), Difficulty.Agent).Objectives.Select(objective => objective.Id));
    }
}
