using System.Numerics;
using SilverSight.Game.Design;
using SilverSight.Sim.Design;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Design;

/// <summary>
/// The designer's validator and its files (R11 P2): each mistake is found, said in plain words and pinned to
/// the thing at fault; and saving never loses work.
/// </summary>
public sealed class CheckAndFilesTests : IDisposable
{
    private static readonly DoorDef Locked = new(DoorKind.Slide, "door_metal", Locked: true);
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "silversight-tests-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private static LevelDef Done(Edit edit)
    {
        Assert.True(edit.Ok, edit.Problem);
        return edit.Level;
    }

    /// <summary>
    /// Two rooms with a wall between and a locked door through it; a start pad in the west one and a card
    /// reader for the door beside it. Sound, except that there is no card anywhere yet.
    /// </summary>
    private static LevelDef TwoRoomsAndALockedDoor()
    {
        LevelDef level = Done(LevelEdit.AddBox(LevelEdit.Empty("test"), new Vector2(0f, 0f), new Vector2(4f, 4f), id: "west"));
        level = Done(LevelEdit.AddBox(level, new Vector2(4.3f, 0f), new Vector2(8.3f, 4f), id: "east"));
        level = Done(LevelEdit.AddDoorway(level, "west", "east", new Vector2(4.15f, 2f), 1.2f, 2.1f, Locked));
        level = Done(LevelEdit.AddPad(level, new PadDef("start", string.Empty, new Vector3(1f, 0f, 1f), 0f)));
        return Done(LevelEdit.AddDevice(level, new DeviceDef
        {
            Id = "reader", Room = string.Empty, Position = new Vector3(3.97f, 1.3f, 1f), Kind = DeviceKind.CardReader, Card = CardLevel.Blue,
            Door = new Vector2(4.15f, 2f),
        }));
    }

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
        Assert.Contains("no rooms", Assert.Single(LevelCheck.Problems(LevelEdit.Empty("test"))).Text, StringComparison.Ordinal);

        LevelDef noStart = Done(LevelEdit.AddBox(LevelEdit.Empty("test"), Vector2.Zero, new Vector2(4f, 4f)));
        Only(noStart, "nowhere to begin");
        Assert.False(LevelCheck.Playable(noStart));
    }

    [Fact]
    public void RoomsThatOverlapOnOneStorey_AreFound_ButNotRoomsThatTouchOrSitAboveOneAnother()
    {
        LevelDef level = Done(LevelEdit.AddBox(LevelEdit.Empty("test"), Vector2.Zero, new Vector2(4f, 4f), id: "a"));
        level = Done(LevelEdit.AddPad(level, new PadDef("start", string.Empty, new Vector3(1f, 0f, 1f), 0f)));
        LevelDef touching = Done(LevelEdit.AddBox(level, new Vector2(4f, 0f), new Vector2(8f, 4f), id: "b"));
        LevelDef above = Done(LevelEdit.AddBox(level, new Vector2(1f, 1f), new Vector2(3f, 3f), 3.3f, 6f, id: "b"));
        LevelDef overlapping = Done(LevelEdit.AddBox(level, new Vector2(3f, 1f), new Vector2(7f, 3f), id: "b"));

        Assert.DoesNotContain(LevelCheck.Problems(touching), problem => problem.Text.Contains("overlap", StringComparison.Ordinal));
        Assert.DoesNotContain(LevelCheck.Problems(above), problem => problem.Text.Contains("overlap", StringComparison.Ordinal));
        CheckProblem found = Only(overlapping, "overlap on the same storey");
        Assert.Equal(new ThingRef(ThingKind.Room, "b"), found.Where);
        Assert.NotNull(found.At);
    }

    [Fact]
    public void AKeyBehindItsOwnDoor_IsAnError_AndARoomNobodyCanReachIsAWarning()
    {
        LevelDef level = TwoRoomsAndALockedDoor();

        // The card for the door is on the far side of it.
        LevelDef locked = Done(LevelEdit.AddItem(level, new ItemDef("card", string.Empty, new Vector3(6f, 0f, 2f), ItemKind.Card, CardLevel.Blue)));
        CheckProblem card = Only(locked, "item 'card' can't be reached");
        Assert.Equal(new ThingRef(ThingKind.Item, "card"), card.Where);
        Only(locked, "room 'east' can't be reached", CheckSeverity.Warning);
        Assert.False(LevelCheck.Playable(locked));

        // On the near side, everything can be reached and the level is sound.
        LevelDef sound = Done(LevelEdit.AddItem(level, new ItemDef("card", string.Empty, new Vector3(2f, 0f, 3f), ItemKind.Card, CardLevel.Blue)));
        Assert.Empty(LevelCheck.Problems(sound));
        Assert.True(LevelCheck.Playable(sound));
    }

    [Fact]
    public void ADeviceThatNamesWhatIsntThere_IsPinnedToTheDevice()
    {
        LevelDef level = Done(LevelEdit.AddItem(TwoRoomsAndALockedDoor(), new ItemDef("card", string.Empty, new Vector3(2f, 0f, 3f), ItemKind.Card, CardLevel.Blue)));

        LevelDef noDoor = Done(LevelEdit.ChangeDevice(level, "reader", device => device with { Door = new Vector2(50f, 50f) }));
        Assert.Equal(new ThingRef(ThingKind.Device, "reader"), Only(noDoor, "has no door to open").Where);

        LevelDef noKey = Done(LevelEdit.AddDevice(level, new DeviceDef
        {
            Id = "lock", Room = string.Empty, Position = new Vector3(3.97f, 1.3f, 3f), Kind = DeviceKind.KeyLock, Key = "cellar", Door = new Vector2(4.15f, 2f),
        }));
        Only(noKey, "asks for a key ('cellar') that is nowhere");

        LevelDef badLink = Done(LevelEdit.AddDevice(level, new DeviceDef
        {
            Id = "breaker", Room = string.Empty, Position = new Vector3(0.03f, 1.3f, 2f), Kind = DeviceKind.BreakerBox, Links = ["camera.gone"],
        }));
        Only(badLink, "linked to 'camera.gone'");

        LevelDef noCard = Done(LevelEdit.ChangeDevice(level, "reader", device => device with { Card = CardLevel.None }));
        Only(noCard, "asks for no card", CheckSeverity.Warning);
    }

    [Fact]
    public void AThingOutsideItsRoom_OrNamingARoomThatIsGone_IsFound()
    {
        LevelDef level = Done(LevelEdit.AddItem(TwoRoomsAndALockedDoor(), new ItemDef("card", string.Empty, new Vector3(2f, 0f, 3f), ItemKind.Card, CardLevel.Blue)));
        level = Done(LevelEdit.AddLamp(level, new LampDef("lamp", string.Empty, new Vector3(2f, 2.8f, 2f), Vector3.One, 6f)));
        Assert.Empty(LevelCheck.Problems(level));

        // Dragged out through the wall into nowhere, it keeps its room's name and is now outside it.
        LevelDef dragged = Done(LevelEdit.Move(level, new ThingRef(ThingKind.Lamp, "lamp"), new Vector3(0f, 0f, -9f)));
        CheckProblem outside = Only(dragged, "'lamp' is outside its room");
        Assert.Equal(new Vector3(2f, 2.8f, -7f), outside.At);

        // Its room's name changed behind its back (a hand-edited file).
        LevelDef orphan = level with { Lamps = [level.Lamps[0] with { Room = "attic" }] };
        Only(orphan, "names a room that isn't there ('attic')");
    }

    [Fact]
    public void AGuardWhosePatrolCantBeWalked_IsFound()
    {
        LevelDef level = Done(LevelEdit.AddItem(TwoRoomsAndALockedDoor(), new ItemDef("card", string.Empty, new Vector3(2f, 0f, 3f), ItemKind.Card, CardLevel.Blue)));
        level = Done(LevelEdit.AddPad(level, new PadDef("post.west", string.Empty, new Vector3(1f, 0f, 3f), 0f)));
        level = Done(LevelEdit.AddPad(level, new PadDef("post.east", string.Empty, new Vector3(7f, 0f, 3f), 0f)));
        level = Done(LevelEdit.AddGuard(level, new Vector3(2f, 0f, 2f), 90f, id: "guard"));

        // Through the door (guards pass locked doors): fine.
        Assert.Empty(LevelCheck.Problems(Done(LevelEdit.SetPatrol(level, "guard", ["post.west", "post.east"]))));

        // A third room with no way in, and a pad in it.
        LevelDef sealedRoom = Done(LevelEdit.AddBox(level, new Vector2(20f, 0f), new Vector2(24f, 4f), id: "cell"));
        sealedRoom = Done(LevelEdit.AddPad(sealedRoom, new PadDef("post.cell", string.Empty, new Vector3(22f, 0f, 2f), 0f)));
        CheckProblem stuck = Only(Done(LevelEdit.SetPatrol(sealedRoom, "guard", ["post.west", "post.cell"])), "can't walk to the pad 'post.cell'");
        Assert.Equal(new ThingRef(ThingKind.Figure, "guard"), stuck.Where);

        // A pad that was in his patrol and is no longer in the level (a hand-edited file).
        LevelDef patrol = Done(LevelEdit.SetPatrol(level, "guard", ["post.west", "post.east"]));
        LevelDef missing = patrol with { Pads = [.. patrol.Pads.Where(pad => pad.Id != "post.east")] };
        Only(missing, "sent to a pad ('post.east') that isn't there");
    }

    [Fact]
    public void TwoThingsWithOneName_AreFound()
    {
        LevelDef level = TwoRoomsAndALockedDoor();
        LevelDef doubled = level with { Pads = [.. level.Pads, level.Pads[0] with { Position = new Vector3(2f, 0f, 2f) }] };

        Only(doubled, "Two pads are called 'start'");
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
    public void ALevel_IsSaved_ListedAndReadBack_UnderItsName()
    {
        LevelFiles files = new(_folder);
        LevelDef level = TwoRoomsAndALockedDoor();
        Assert.Empty(files.Names());
        Assert.False(files.Exists("cellar"));

        Assert.True(files.Save("cellar", level, out string problem), problem);

        Assert.Equal(["cellar"], files.Names());
        Assert.True(files.Exists("cellar"));
        List<string> problems = [];
        LevelDef? read = files.Load("cellar", problems);
        Assert.Empty(problems);
        Assert.NotNull(read);
        Assert.Equal("cellar", read.Id);
        Assert.Equal(LevelJson.Write(level with { Id = "cellar" }), LevelJson.Write(read));
        Assert.Empty(Directory.GetFiles(_folder, "*.tmp"));
    }

    [Fact]
    public void SavingAgain_KeepsTheLastSaveAsABackup_AndClearsTheAutosave()
    {
        LevelFiles files = new(_folder);
        LevelDef first = TwoRoomsAndALockedDoor();
        LevelDef second = Done(LevelEdit.AddBox(first, new Vector2(20f, 0f), new Vector2(24f, 4f), id: "extra"));
        Assert.True(files.Save("cellar", first, out _));
        Assert.False(File.Exists(files.BackupOf("cellar")));
        Assert.True(files.Autosave("cellar", second, out _));
        Assert.True(File.Exists(files.AutosaveOf("cellar")));

        Assert.True(files.Save("cellar", second, out string problem), problem);

        Assert.Equal(4, files.LoadBackup("cellar", [])!.Rooms.Count);
        Assert.Equal(5, files.Load("cellar", [])!.Rooms.Count);
        Assert.False(File.Exists(files.AutosaveOf("cellar")));
        Assert.Equal(["cellar"], files.Names());
    }

    [Fact]
    public void AnAutosave_LeavesTheSavedLevelAlone_AndIsOfferedWhenItIsNewer()
    {
        LevelFiles files = new(_folder);
        LevelDef saved = TwoRoomsAndALockedDoor();
        LevelDef unsaved = Done(LevelEdit.AddBox(saved, new Vector2(20f, 0f), new Vector2(24f, 4f), id: "extra"));
        files.Save("cellar", saved, out _);
        Assert.False(files.HasNewerAutosave("cellar"));

        Assert.True(files.Autosave("cellar", unsaved, out string problem), problem);
        File.SetLastWriteTimeUtc(files.AutosaveOf("cellar"), File.GetLastWriteTimeUtc(files.PathOf("cellar")).AddMinutes(5));

        Assert.Equal(4, files.Load("cellar", [])!.Rooms.Count);
        Assert.Equal(5, files.LoadAutosave("cellar", [])!.Rooms.Count);
        Assert.True(files.HasNewerAutosave("cellar"));

        // An autosave for a level never saved at all is also offered.
        files.Autosave("brand-new", unsaved, out _);
        Assert.True(files.HasNewerAutosave("brand-new"));
        Assert.DoesNotContain("brand-new", files.Names());
    }

    [Fact]
    public void WhatCantBeSavedOrRead_IsSaid_AndNothingIsThrown()
    {
        LevelFiles files = new(_folder);
        LevelDef level = TwoRoomsAndALockedDoor();

        Assert.False(files.Save("../escape", level, out string badName));
        Assert.Contains("can't be a level's name", badName, StringComparison.Ordinal);
        Assert.False(Directory.Exists(_folder) && Directory.GetFiles(_folder).Length > 0);

        List<string> problems = [];
        Assert.Null(files.Load("nothing-here", problems));
        Assert.Contains("There is no file", Assert.Single(problems), StringComparison.Ordinal);

        Directory.CreateDirectory(_folder);
        File.WriteAllText(files.PathOf("broken"), "{ not a level");
        problems.Clear();
        Assert.Null(files.Load("broken", problems));
        Assert.Contains("not a level", Assert.Single(problems), StringComparison.Ordinal);
    }

    [Fact]
    public void TheUsualFolder_IsTheDesignersOwn_NotTheRigs()
    {
        LevelFiles files = LevelFiles.Default();

        Assert.EndsWith(Path.Combine("assets", "levels", "custom"), files.Folder, StringComparison.Ordinal);
        Assert.NotEqual(Path.GetDirectoryName(files.PathOf("halcyon")), Path.Combine(RepoPaths.Root, "assets", "levels"));
    }
}
