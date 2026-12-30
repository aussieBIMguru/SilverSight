using System.Numerics;
using SilverSight.Game.Design;
using SilverSight.Sim.Design;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Design;

/// <summary>
/// The level checker (R11 P2): each mistake is found, said in plain words and pinned to the thing at fault. And
/// levels read from files, which are all that is left of the level designer (R60).
/// </summary>
public sealed class CheckAndFilesTests : IDisposable
{
    private static readonly DoorDef Locked = new(DoorKind.Slide, "door_metal", Locked: true);
    private static readonly RoomLook Plain = new("concrete_wall", "floor_tiles", "ceiling_panels");
    private static readonly Vector2 DoorAt = new(4.15f, 2f);
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "silversight-tests-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private static void Room(LevelBuilder b, string id, float x0, float z0, float x1, float z1, float floor = 0f, float ceiling = 3f) =>
        b.Box(id, x0, z0, x1, z1, floor, ceiling, Plain);

    /// <summary>
    /// Two rooms with a wall between and a locked door through it; a start pad in the west one and a card
    /// reader for the door beside it. Sound, except that there is no card anywhere yet.
    /// </summary>
    private static LevelBuilder TwoRoomsAndALockedDoor()
    {
        LevelBuilder b = new("test");
        Room(b, "west", 0f, 0f, 4f, 4f);
        Room(b, "east", 4.3f, 0f, 8.3f, 4f);
        Assert.NotEmpty(b.Doorway("west", "east", DoorAt, 1.2f, 2.1f, Plain, Locked));
        b.Pad("start", "west", new Vector3(1f, 0f, 1f), 0f);
        b.Device(new DeviceDef
        {
            Id = "reader", Room = "west", Position = new Vector3(3.97f, 1.3f, 1f), Kind = DeviceKind.CardReader, Card = CardLevel.Blue, Door = DoorAt,
        });
        return b;
    }

    /// <summary>The same with the door's card on the near side: nothing wrong with it.</summary>
    private static LevelBuilder Sound()
    {
        LevelBuilder b = TwoRoomsAndALockedDoor();
        b.Item("card", "west", new Vector3(2f, 0f, 3f), ItemKind.Card, CardLevel.Blue);
        return b;
    }

    /// <summary>A level with its one card reader changed.</summary>
    private static LevelDef WithReader(LevelDef level, Func<DeviceDef, DeviceDef> change) =>
        level with { Devices = [.. level.Devices.Select(device => device.Id == "reader" ? change(device) : device)] };

    private static CheckProblem Only(LevelDef level, string says, CheckSeverity severity = CheckSeverity.Error)
    {
        List<CheckProblem> problems = LevelCheck.Problems(level);
        CheckProblem found = Assert.Single(problems, problem => problem.Text.Contains(says, StringComparison.OrdinalIgnoreCase));
        Assert.Equal(severity, found.Severity);
        return found;
    }

    [Fact]
    public void TheRig_HasNothingWrongWithIt()
    {
        List<CheckProblem> problems = LevelCheck.Problems(HalcyonRig.Build(out _, RigGuards.All));

        Assert.DoesNotContain(problems, problem => problem.Severity == CheckSeverity.Error);
        Assert.True(LevelCheck.Playable(HalcyonRig.Build(out _, RigGuards.All)));
    }

    [Fact]
    public void ALevelWithNothingInIt_SaysSo_AndOneWithNowhereToBegin_SaysThat()
    {
        Assert.Contains("no rooms", Assert.Single(LevelCheck.Problems(new LevelBuilder("test").Build())).Text, StringComparison.Ordinal);

        LevelBuilder b = new("test");
        Room(b, "a", 0f, 0f, 4f, 4f);
        LevelDef noStart = b.Build();
        Only(noStart, "nowhere to begin");
        Assert.False(LevelCheck.Playable(noStart));
    }

    [Fact]
    public void RoomsThatOverlapOnOneStorey_AreFound_ButNotRoomsThatTouchOrSitAboveOneAnother()
    {
        LevelDef With(float x0, float z0, float x1, float z1, float floor = 0f, float ceiling = 3f)
        {
            LevelBuilder b = new("test");
            Room(b, "a", 0f, 0f, 4f, 4f);
            b.Pad("start", "a", new Vector3(1f, 0f, 1f), 0f);
            Room(b, "b", x0, z0, x1, z1, floor, ceiling);
            return b.Build();
        }

        LevelDef touching = With(4f, 0f, 8f, 4f), above = With(1f, 1f, 3f, 3f, 3.3f, 6f), overlapping = With(3f, 1f, 7f, 3f);

        Assert.DoesNotContain(LevelCheck.Problems(touching), problem => problem.Text.Contains("overlap", StringComparison.Ordinal));
        Assert.DoesNotContain(LevelCheck.Problems(above), problem => problem.Text.Contains("overlap", StringComparison.Ordinal));
        CheckProblem found = Only(overlapping, "overlap on the same storey");
        Assert.Equal(new ThingRef(ThingKind.Room, "b"), found.Where);
        Assert.Equal(new Vector3(5f, 0f, 2f), found.At);
    }

    [Fact]
    public void AKeyBehindItsOwnDoor_IsAnError_AndARoomNobodyCanReachIsAWarning()
    {
        // The card for the door is on the far side of it.
        LevelBuilder far = TwoRoomsAndALockedDoor();
        far.Item("card", "east", new Vector3(6f, 0f, 2f), ItemKind.Card, CardLevel.Blue);
        LevelDef locked = far.Build();
        CheckProblem card = Only(locked, "item 'card' can't be reached");
        Assert.Equal(new ThingRef(ThingKind.Item, "card"), card.Where);
        Only(locked, "room 'east' can't be reached", CheckSeverity.Warning);
        Assert.False(LevelCheck.Playable(locked));

        // On the near side, everything can be reached and the level is sound.
        LevelDef sound = Sound().Build();
        Assert.Empty(LevelCheck.Problems(sound));
        Assert.True(LevelCheck.Playable(sound));
    }

    [Fact]
    public void ADeviceThatNamesWhatIsntThere_IsPinnedToTheDevice()
    {
        LevelDef level = Sound().Build();

        LevelDef noDoor = WithReader(level, device => device with { Door = new Vector2(50f, 50f) });
        Assert.Equal(new ThingRef(ThingKind.Device, "reader"), Only(noDoor, "has no door to open").Where);

        LevelBuilder noKey = Sound();
        noKey.Device(new DeviceDef { Id = "lock", Room = "west", Position = new Vector3(3.97f, 1.3f, 3f), Kind = DeviceKind.KeyLock, Key = "cellar", Door = DoorAt });
        Only(noKey.Build(), "asks for a key ('cellar') that is nowhere");

        LevelBuilder badLink = Sound();
        badLink.Device(new DeviceDef { Id = "breaker", Room = "west", Position = new Vector3(0.03f, 1.3f, 2f), Kind = DeviceKind.BreakerBox, Links = ["camera.gone"] });
        Only(badLink.Build(), "linked to 'camera.gone'");

        Only(WithReader(level, device => device with { Card = CardLevel.None }), "asks for no card", CheckSeverity.Warning);
    }

    [Fact]
    public void AThingOutsideItsRoom_OrNamingARoomThatIsntThere_IsFound()
    {
        LevelBuilder b = Sound();
        b.Lamp("lamp", "west", new Vector3(2f, 2.8f, 2f), Vector3.One, 6f);
        LevelDef level = b.Build();
        Assert.Empty(LevelCheck.Problems(level));

        LevelDef outside = level with { Lamps = [level.Lamps[0] with { Position = new Vector3(2f, 2.8f, -7f) }] };
        Assert.Equal(new Vector3(2f, 2.8f, -7f), Only(outside, "'lamp' is outside its room").At);

        LevelDef orphan = level with { Lamps = [level.Lamps[0] with { Room = "attic" }] };
        Only(orphan, "names a room that isn't there ('attic')");
    }

    [Fact]
    public void AGuardWhosePatrolCantBeWalked_IsFound()
    {
        // Two posts either side of the door, a third in a room with no way in, and a guard sent round some of them.
        LevelDef Sent(params string[] route)
        {
            LevelBuilder b = Sound();
            Room(b, "cell", 20f, 0f, 24f, 4f);
            b.Pad("post.west", "west", new Vector3(1f, 0f, 3f), 0f);
            b.Pad("post.east", "east", new Vector3(7f, 0f, 3f), 0f);
            b.Pad("post.cell", "cell", new Vector3(22f, 0f, 2f), 0f);
            b.Guard("guard", "west", new Vector3(2f, 0f, 2f), 90f, new GuardDef(Route: route));
            return b.Build();
        }

        // Through the door (guards pass locked doors): fine.
        Assert.DoesNotContain(LevelCheck.Problems(Sent("post.west", "post.east")), problem => problem.Severity == CheckSeverity.Error);

        CheckProblem stuck = Only(Sent("post.west", "post.cell"), "can't walk to the pad 'post.cell'");
        Assert.Equal(new ThingRef(ThingKind.Figure, "guard"), stuck.Where);
        Only(Sent("post.west", "post.gone"), "sent to a pad ('post.gone') that isn't there");
    }

    [Fact]
    public void TwoThingsWithOneName_AreFound()
    {
        LevelBuilder b = TwoRoomsAndALockedDoor();
        b.Pad("start", "west", new Vector3(2f, 0f, 2f), 0f);

        Assert.Equal(new Vector3(1f, 0f, 1f), Only(b.Build(), "Two pads are called 'start'").At);
    }

    [Theory]
    [InlineData("cellar", true)]
    [InlineData("embassy-2_night", true)]
    [InlineData("", false)]
    [InlineData("two words", false)]
    [InlineData("../escape", false)]
    [InlineData("cellar.json", false)]
    [InlineData("C:\\somewhere", false)]
    [InlineData("a-name-that-goes-on-for-longer-than-forty-characters", false)]
    public void ALevelsName_IsLettersDigitsHyphensAndUnderscores(string name, bool allowed) =>
        Assert.Equal(allowed, LevelFiles.IsName(name));

    [Fact]
    public void ALevelInTheFolder_IsListedAndRead_AndWhatTheDesignerLeftBesideItIsNot()
    {
        LevelFiles files = new(_folder);
        LevelDef level = Sound().Build();
        Assert.Empty(files.Names());

        Directory.CreateDirectory(_folder);
        File.WriteAllText(files.PathOf("cellar"), LevelJson.Write(level));
        File.WriteAllText(Path.Combine(_folder, "cellar.autosave.json"), LevelJson.Write(level));
        File.WriteAllText(Path.Combine(_folder, "cellar.json.bak"), LevelJson.Write(level));

        Assert.Equal(["cellar"], files.Names());
        List<string> problems = [];
        LevelDef? read = files.Load("cellar", problems);
        Assert.Empty(problems);
        Assert.NotNull(read);
        Assert.Equal(LevelJson.Write(level), LevelJson.Write(read));
    }

    [Fact]
    public void WhatCantBeRead_IsSaid_AndNothingIsThrown()
    {
        LevelFiles files = new(_folder);
        List<string> problems = [];
        Assert.Null(files.Load("../escape", problems));
        Assert.Contains("can't be a level's name", Assert.Single(problems), StringComparison.Ordinal);

        problems.Clear();
        Assert.Null(files.Load("nothing-here", problems));
        Assert.Contains("There is no file", Assert.Single(problems), StringComparison.Ordinal);

        Directory.CreateDirectory(_folder);
        File.WriteAllText(files.PathOf("broken"), "{ not a level");
        problems.Clear();
        Assert.Null(files.Load("broken", problems));
        Assert.Contains("not a level", Assert.Single(problems), StringComparison.Ordinal);
    }

    [Fact]
    public void TheUsualFolder_IsThePlayersOwn_NotTheRigs()
    {
        LevelFiles files = LevelFiles.Default();

        Assert.EndsWith(Path.Combine("assets", "levels", "custom"), files.Folder, StringComparison.Ordinal);
        Assert.NotEqual(Path.GetDirectoryName(files.PathOf("halcyon")), Path.Combine(RepoPaths.Root, "assets", "levels"));
    }
}
