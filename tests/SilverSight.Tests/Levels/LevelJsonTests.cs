using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;

namespace SilverSight.Tests.Levels;

/// <summary>
/// Levels as JSON (R10 P3, D-59): the rig written out and read back is the same level to the last digit, the
/// file in the repository is what the builder makes, and a broken file is reported, not thrown.
/// </summary>
public sealed class LevelJsonTests
{
    private static string RigFile => Path.Combine(RepoPaths.Root, "assets", "levels", HalcyonRig.LevelFileName);

    private static string Normal(string text) => text.Replace("\r\n", "\n", StringComparison.Ordinal);

    [Theory]
    [InlineData(RigTime.Day)]
    [InlineData(RigTime.Night)]
    public void TheRig_WrittenAndReadBack_IsTheSameToTheLastDigit(RigTime time)
    {
        LevelDef built = HalcyonRig.Build(time, out _, guards: RigGuards.All);
        string written = LevelJson.Write(built);

        List<string> problems = [];
        LevelDef? read = LevelJson.Read(written, problems);

        Assert.Empty(problems);
        Assert.NotNull(read);
        Assert.Equal(written, LevelJson.Write(read));

        // The same things in it, by count and by name; and it builds without complaint.
        Assert.Equal(built.Id, read.Id);
        Assert.Equal(built.Rooms.Select(room => room.Id), read.Rooms.Select(room => room.Id));
        Assert.Equal(built.Portals.Count, read.Portals.Count);
        Assert.Equal(built.Portals.Count(portal => portal.Door is not null), read.Portals.Count(portal => portal.Door is not null));
        Assert.Equal(built.Props.Count, read.Props.Count);
        Assert.Equal(built.Figures.Count(figure => figure.Guard is not null), read.Figures.Count(figure => figure.Guard is not null));
        Assert.Equal(built.Devices.Select(device => (device.Id, device.Kind)), read.Devices.Select(device => (device.Id, device.Kind)));
        Assert.Equal(built.Lasers.Count, read.Lasers.Count);
        Assert.Equal(built.Sky, read.Sky);
        Assert.Empty(Level.Build(read).Problems);
    }

    [Fact]
    public void TheRigFromItsFile_PlaysExactlyAsTheRigFromItsBuilder()
    {
        // The strongest way to say two levels are the same: the same player, the same seed, the same run,
        // to the hundredth of a second and the last point of health.
        static RigRun Play(LevelDef def)
        {
            GameSim sim = GameSim.AtPad(Level.Build(def), HalcyonRig.AllPad, difficulty: Difficulty.Find("agent"), seed: 5, loadout: Arsenal.Everything);
            return new RigBot(sim, RigStyle.Loud, BotSkill.Good, 5).Infiltrate();
        }

        LevelDef built = HalcyonRig.Build(out _, RigGuards.All);
        LevelDef? read = LevelJson.Read(LevelJson.Write(built), []);
        Assert.NotNull(read);

        RigRun fromBuilder = Play(built), fromFile = Play(read);

        Assert.Equal(fromBuilder, fromFile);
        Assert.True(fromBuilder.Seconds > 30f, "the run should be a real one");
    }

    [Fact]
    public void TheFileInTheRepository_IsWhatTheBuilderMakes()
    {
        Assert.True(File.Exists(RigFile), $"{RigFile} is missing. Write it with: .\\dev.ps1 levels");

        string onDisk = Normal(File.ReadAllText(RigFile));
        string fromBuilder = Normal(LevelJson.Write(HalcyonRig.Build(out _, RigGuards.All)));

        Assert.True(onDisk == fromBuilder, "assets/levels/halcyon.json is out of step with HalcyonRig. Bring it back with: .\\dev.ps1 levels");
    }

    [Fact]
    public void AFile_IsReadable_ByAPerson()
    {
        string text = LevelJson.Write(HalcyonRig.Build(out _, RigGuards.All));

        // A point is one line, not five; kinds are words, not numbers; the format's number comes first.
        Assert.StartsWith("{\n  \"Format\": 1,", text, StringComparison.Ordinal);
        Assert.Contains("\"Position\": [", text, StringComparison.Ordinal);
        Assert.Contains("\"Kind\": \"CardReader\"", text, StringComparison.Ordinal);
        Assert.Contains("\"Pattern\": \"Sweep\"", text, StringComparison.Ordinal);
        Assert.DoesNotContain("\r", text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("", "not a level")]
    [InlineData("{ this is not json", "not a level")]
    [InlineData("null", "no level")]
    [InlineData("{ \"Format\": 1 }", "no level")]
    [InlineData("{ \"Format\": 99, \"Level\": { \"Id\": \"x\", \"Rooms\": [], \"Portals\": [] } }", "format 99")]
    [InlineData("{ \"Format\": 0, \"Level\": { \"Id\": \"x\", \"Rooms\": [], \"Portals\": [] } }", "no format")]
    [InlineData("{ \"Format\": 1, \"Level\": { \"Id\": \"x\", \"Rooms\": [ { \"Id\": \"r\", \"Outline\": [[0, 0, 0]] } ], \"Portals\": [] } }", "not a level")]
    public void ABrokenFile_IsReported_NotThrown(string json, string says)
    {
        List<string> problems = [];

        LevelDef? read = LevelJson.Read(json, problems);

        Assert.Null(read);
        Assert.Contains(problems, problem => problem.Contains(says, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void ASmallLevelWrittenByHand_Reads_AndBuilds()
    {
        // What somebody would write in a text editor: only what it has to say, the rest left to the format's defaults.
        const string json = """
            {
              "Format": 1,
              "Level": {
                "Id": "by-hand",
                "Rooms": [
                  { "Id": "a", "Outline": [[0, 0], [4, 0], [4, 4], [0, 4]], "Look": { "Wall": "concrete_wall", "Floor": "floor_tiles", "Ceiling": "ceiling_panels" } },
                  { "Id": "b", "Outline": [[4, 0], [8, 0], [8, 4], [4, 4]], "Look": { "Wall": "concrete_wall", "Floor": "floor_tiles", "Ceiling": "ceiling_panels" } }
                ],
                "Portals": [
                  { "Id": "a|b", "RoomA": "a", "RoomB": "b", "A": [4, 1], "B": [4, 3], "SillY": 0, "HeadY": 2.1, "Door": { "Kind": "Slide", "Texture": "door_metal" } }
                ],
                "Pads": [ { "Id": "start", "Room": "a", "Position": [1, 0, 1], "YawDegrees": 90 } ]
              }
            }
            """;
        List<string> problems = [];

        LevelDef? read = LevelJson.Read(json, problems);

        Assert.Empty(problems);
        Assert.NotNull(read);
        Level level = Level.Build(read);
        Assert.Empty(level.Problems);
        Assert.Equal(2, level.Rooms.Count);
        Assert.Single(level.Doors);

        // Left unsaid, a door takes the format's own timings, and a room its own height.
        DoorDef door = read.Portals[0].Door!;
        Assert.Equal(0.7f, door.OpenSeconds);
        Assert.Equal(4f, door.HoldSeconds);
        Assert.False(door.Locked);
        Assert.Equal(3f, read.Rooms[0].CeilingY);
    }
}
