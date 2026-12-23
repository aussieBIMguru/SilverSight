using SilverSight.Sim.Design;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Design;

/// <summary>
/// The designer's worked example: a small gatehouse, made with nothing but what a hand on the mouse can do
/// in the designer, in the order the guide describes. It is the file <c>assets/levels/custom/example.json</c>
/// (written by <c>dev.ps1 levels</c>), so there is always one level to open, and a test holds the file to
/// this recipe: if the designer's tools change what they make, that test says so.
/// </summary>
public static class ExampleLevel
{
    /// <summary>The example's name, and its file's.</summary>
    public const string Name = "example";

    /// <summary>How near counts as on something: nine pixels at the plan's usual zoom.</summary>
    private const float Reach = 0.3f;

    /// <summary>Makes the example, pointer event by pointer event.</summary>
    public static LevelDef Build()
    {
        EditorState editor = new(new LevelDocument(LevelEdit.Empty(Name), Name));

        // 1. Rooms. A yard, open to the sky; a guardroom and a vault east of it, a wall's thickness off; a
        //    corridor under those two. The second corner of each is dragged loosely and snaps.
        editor.Use(EditorTool.Room);
        editor.NewHeight = 4f;
        Drag(editor, 0f, 0f, 10f, 8f);
        Room(editor, "yard", room => LevelEdit.WithSky(room, true) with { Look = new RoomLook("hull_plate", "deck_plate", "hull_plate") });
        editor.NewHeight = 3f;
        Drag(editor, 10.28f, 0.03f, 15.3f, 4f);
        Room(editor, "guardroom", room => room);
        Drag(editor, 15.63f, -0.02f, 18.3f, 4f);
        Room(editor, "vault", room => room);
        Drag(editor, 10.31f, 4.27f, 18.3f, 6.3f);
        Room(editor, "corridor", room => room);

        // 2. Ways through. A door from the yard to the guardroom, one from the guardroom to the corridor, an
        //    open archway from the yard to the corridor, and a locked door to the vault.
        editor.Use(EditorTool.Doorway);
        Click(editor, 10.15f, 2f);
        Click(editor, 12.5f, 4.15f);
        editor.NewDoor = null;
        editor.DoorWidth = 1.6f;
        Click(editor, 10.15f, 5.3f);
        editor.NewDoor = new DoorDef(DoorKind.Slide, "door_metal", Locked: true);
        editor.DoorWidth = 1.2f;
        Click(editor, 17f, 4.15f);

        // 3. Where it starts, and what is lying about.
        editor.Use(EditorTool.Pad);
        Click(editor, 1.5f, 6.5f);
        editor.Use(EditorTool.Prop);
        Click(editor, 4f, 3f);
        Click(editor, 5.2f, 3.4f);
        editor.Use(EditorTool.Item);
        Click(editor, 14.5f, 1f);

        // 4. The lock. A card reader by the vault door finds that door for itself.
        editor.Use(EditorTool.Device);
        Click(editor, 16.1f, 4.4f);

        // 5. Someone to mind it: a guard in the corridor, walking between two pads.
        editor.Use(EditorTool.Guard);
        Click(editor, 13f, 5.3f);
        editor.Use(EditorTool.Pad);
        Click(editor, 11.2f, 5.3f);
        Click(editor, 17.5f, 5.3f);
        editor.Use(EditorTool.Select);
        Click(editor, 13f, 5.3f);
        editor.Use(EditorTool.Patrol);
        Click(editor, 11.2f, 5.3f);
        Click(editor, 17.5f, 5.3f);

        // 6. Something watching the yard, and the box in the guardroom that turns it off.
        editor.Use(EditorTool.Device);
        editor.NewDevice = DeviceKind.Camera;
        Click(editor, 9.6f, 0.4f);
        string camera = editor.Selected!.Value.Id;
        editor.Apply("Turn camera", LevelEdit.ChangeDevice(editor.Document.Level, camera, device => device with { YawDegrees = 135f, SweepDegrees = 70f }));
        editor.NewDevice = DeviceKind.BreakerBox;
        Click(editor, 10.6f, 0.5f);
        editor.Use(EditorTool.Link);
        Click(editor, 9.6f, 0.4f);

        // 7. Light. One lamp to a room; the yard has the sky.
        editor.Use(EditorTool.Lamp);
        Click(editor, 12.8f, 2f);
        Click(editor, 17f, 2f);
        Click(editor, 14.3f, 5.3f);
        return editor.Document.Level;
    }

    /// <summary>Names the room just made and sets what the properties panel would: one typed name, a tick, a choice.</summary>
    private static void Room(EditorState editor, string name, Func<RoomDef, RoomDef> change)
    {
        string made = editor.Selected!.Value.Id;
        editor.Apply("Rename room", LevelEdit.RenameRoom(editor.Document.Level, made, name));
        editor.Apply("Change room", LevelEdit.ChangeRoom(editor.Document.Level, name, change));
    }

    private static void Click(EditorState editor, float x, float z)
    {
        editor.PointerDown(new N.Vector2(x, z), Reach);
        editor.PointerUp(new N.Vector2(x, z), Reach);
    }

    private static void Drag(EditorState editor, float fromX, float fromZ, float toX, float toZ)
    {
        N.Vector2 from = new(fromX, fromZ), to = new(toX, toZ);
        editor.PointerDown(from, Reach);
        editor.PointerMove(N.Vector2.Lerp(from, to, 0.5f), Reach);
        editor.PointerUp(to, Reach);
    }
}
