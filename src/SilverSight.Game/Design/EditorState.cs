using SilverSight.Sim.Design;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Design;

/// <summary>What the pointer does in the plan.</summary>
public enum EditorTool
{
    /// <summary>Pick things; drag corners, walls, rooms and things.</summary>
    Select,
    /// <summary>Drag out a rectangular room.</summary>
    Room,
    /// <summary>Click round an outline of any shape; it is cut into convex rooms.</summary>
    Outline,
    /// <summary>Click a wall between two rooms to cut a doorway; click a join to pick it.</summary>
    Doorway,
    /// <summary>Drag out a flight of steps.</summary>
    Steps,
    /// <summary>Put down a crate.</summary>
    Prop,
    /// <summary>Put down a pad: a start, a post, a patrol stop.</summary>
    Pad,
    /// <summary>Hang a lamp.</summary>
    Lamp,
    /// <summary>Stand a guard.</summary>
    Guard,
    /// <summary>Fix a device, of the kind chosen.</summary>
    Device,
    /// <summary>Leave something to pick up, of the kind chosen.</summary>
    Item,
    /// <summary>Fix an alarm button.</summary>
    Button,
    /// <summary>Drag a laser beam from one end to the other.</summary>
    Beam,
    /// <summary>Mount a searchlight.</summary>
    Spotlight,
    /// <summary>Drag a ladder's width along the wall it climbs.</summary>
    Ladder,
    /// <summary>With a guard picked: click pads to add them to his patrol, or take them out.</summary>
    Patrol,
    /// <summary>With a device picked: click what it switches to link it, or unlink it.</summary>
    Link,
}

/// <summary>
/// The level designer's state and everything a pointer does to it (R11): the tool in hand, what is picked,
/// what is being dragged. The window passes the pointer in, as a plan point, and draws what this says. No
/// decision is made in the window, so every one of them can be made by a test.
/// </summary>
/// <remarks>What each tool makes once the pointer has said where is in <c>EditorState.Tools.cs</c>.</remarks>
public sealed partial class EditorState
{
    /// <summary>How small a dragged room or flight of steps may be, in metres, before it is taken for a stray click.</summary>
    public const float SmallestDrag = 0.2f;

    private readonly List<N.Vector2> _pending = [];
    private LevelDef? _dragFrom;
    private PlanHit _dragHit;
    private N.Vector2 _dragStart;
    private bool _down;

    /// <summary>Starts with a document.</summary>
    public EditorState(LevelDocument document) => Document = document;

    /// <summary>The level being edited and its history.</summary>
    public LevelDocument Document { get; private set; }

    /// <summary>The tool in hand.</summary>
    public EditorTool Tool { get; private set; }

    /// <summary>What is picked, if anything.</summary>
    public ThingRef? Selected { get; private set; }

    /// <summary>For a picked room: the corner or the wall last clicked on, or −1.</summary>
    public int SelectedCorner { get; private set; } = -1;

    /// <inheritdoc cref="SelectedCorner"/>
    public int SelectedWall { get; private set; } = -1;

    /// <summary>How points snap.</summary>
    public SnapSettings Snapping { get; set; } = SnapSettings.Standard;

    /// <summary>The storey the plan shows.</summary>
    public Storey Storey { get; set; } = Storey.All;

    /// <summary>The floor height new rooms are given, and how high their ceilings are above it.</summary>
    public float NewFloorY { get; set; }

    /// <inheritdoc cref="NewFloorY"/>
    public float NewHeight { get; set; } = 3f;

    /// <summary>The textures new rooms are given.</summary>
    public RoomLook NewLook { get; set; } = LevelEdit.PlainLook;

    /// <summary>A new doorway's width, height and sill, and the door it gets (null for an open one).</summary>
    public float DoorWidth { get; set; } = 1.2f;

    /// <inheritdoc cref="DoorWidth"/>
    public float DoorHeight { get; set; } = 2.1f;

    /// <inheritdoc cref="DoorWidth"/>
    public float DoorSill { get; set; }

    /// <inheritdoc cref="DoorWidth"/>
    public DoorDef? NewDoor { get; set; } = new(DoorKind.Slide, "door_metal");

    /// <summary>New steps: how deep each is, how high, and how wide the flight.</summary>
    public float StepTread { get; set; } = 0.3f;

    /// <inheritdoc cref="StepTread"/>
    public float StepRise { get; set; } = 0.2f;

    /// <inheritdoc cref="StepTread"/>
    public float StepWidth { get; set; } = 1.2f;

    /// <summary>The kind of device, item and guard the placing tools put down.</summary>
    public DeviceKind NewDevice { get; set; } = DeviceKind.CardReader;

    /// <inheritdoc cref="NewDevice"/>
    public ItemKind NewItem { get; set; } = ItemKind.Card;

    /// <inheritdoc cref="NewDevice"/>
    public CardLevel NewCard { get; set; } = CardLevel.Blue;

    /// <inheritdoc cref="NewDevice"/>
    public GuardKind NewGuard { get; set; } = GuardKind.Soldier;

    /// <summary>Where the pointer is, snapped, and what it snapped to: for the cross the plan draws.</summary>
    public Snapped Pointer { get; private set; }

    /// <summary>Points put down so far by a tool that needs more than one: an outline's corners, a room's first corner.</summary>
    public IReadOnlyList<N.Vector2> Pending => _pending;

    /// <summary>True while something is being dragged.</summary>
    public bool Dragging => Document.Previewing;

    /// <summary>Opens another document, dropping everything in hand.</summary>
    public void Open(LevelDocument document)
    {
        Document = document;
        Select(null);
        _pending.Clear();
        _down = false;
        Tool = EditorTool.Select;
    }

    /// <summary>Takes up a tool, dropping whatever the last one had half done.</summary>
    public void Use(EditorTool tool)
    {
        Cancel();
        Tool = tool;
    }

    /// <summary>Picks a thing, or nothing.</summary>
    public void Select(ThingRef? thing)
    {
        Selected = thing is ThingRef known && LevelEdit.Exists(Document.Level, known) ? thing : null;
        SelectedCorner = SelectedWall = -1;
    }

    /// <summary>The pointer has moved over the plan.</summary>
    /// <param name="world">The plan point under it.</param>
    /// <param name="reach">How near counts as on something, in metres.</param>
    public void PointerMove(N.Vector2 world, float reach)
    {
        Pointer = Snap.Point(_dragFrom ?? Document.Level, world, Snapping, DraggedRoom());
        if (_down && Tool == EditorTool.Select && _dragFrom is not null && (Dragging || N.Vector2.Distance(world, _dragStart) > reach))
        {
            Drag(world);
        }
    }

    /// <summary>The pointer's button has gone down over the plan.</summary>
    public void PointerDown(N.Vector2 world, float reach)
    {
        PointerMove(world, reach);
        _down = true;
        _dragStart = world;
        LevelDef level = Document.Level;
        switch (Tool)
        {
            case EditorTool.Select:
                PlanHit hit = PlanPick.At(level, world, reach, Storey);
                Selected = hit.Kind == PlanHitKind.None ? null : hit.Thing;
                SelectedCorner = hit.Kind == PlanHitKind.Corner ? hit.Index : -1;
                SelectedWall = hit.Kind == PlanHitKind.Wall ? hit.Index : -1;
                _dragHit = hit;
                _dragFrom = hit.Kind == PlanHitKind.None ? null : level;
                break;

            case EditorTool.Room or EditorTool.Steps or EditorTool.Beam or EditorTool.Ladder:
                _pending.Clear();
                _pending.Add(Pointer.Point);
                break;

            case EditorTool.Outline:
                // A click back on the first corner closes the outline.
                if (_pending.Count >= 3 && N.Vector2.Distance(_pending[0], world) <= reach)
                {
                    Confirm();
                }
                else if (_pending.Count == 0 || N.Vector2.Distance(_pending[^1], Pointer.Point) > Polygons.SamePoint)
                {
                    _pending.Add(Pointer.Point);
                }

                break;

            case EditorTool.Doorway:
                CutDoorway(world, reach);
                break;

            case EditorTool.Patrol:
                TogglePatrolStop(world, reach);
                break;

            case EditorTool.Link:
                ToggleLink(world, reach);
                break;

            default:
                // Where it snapped to if that is in a room; if the snap pulled it onto the outside of a wall,
                // where the pointer really is.
                PutDown(PlanPick.FloorAt(level, Pointer.Point, Storey) is null ? world : Pointer.Point);
                break;
        }
    }

    /// <summary>The pointer's button has come up.</summary>
    public void PointerUp(N.Vector2 world, float reach)
    {
        PointerMove(world, reach);
        _down = false;
        if (Tool == EditorTool.Select)
        {
            if (Dragging)
            {
                Document.CommitPreview(_dragHit.Kind switch
                {
                    PlanHitKind.Corner => "Move corner",
                    PlanHitKind.Wall => "Move wall",
                    PlanHitKind.Room => "Move room",
                    _ => "Move " + Word(_dragHit.Thing.Kind),
                });
            }

            _dragFrom = null;
            return;
        }

        if (_pending.Count != 1 || Tool is not (EditorTool.Room or EditorTool.Steps or EditorTool.Beam or EditorTool.Ladder))
        {
            return;
        }

        N.Vector2 from = _pending[0], to = Pointer.Point;
        _pending.Clear();
        if (Tool is EditorTool.Beam or EditorTool.Ladder)
        {
            StretchAcross(from, to);
        }
        else if (Tool == EditorTool.Room)
        {
            if (MathF.Abs(to.X - from.X) < SmallestDrag || MathF.Abs(to.Y - from.Y) < SmallestDrag)
            {
                Document.Say("Drag from one corner of the room to the opposite one.");
                return;
            }

            Finish("Add room", LevelEdit.AddBox(Document.Level, from, to, NewFloorY, NewFloorY + NewHeight, NewLook), ThingKind.Room);
        }
        else
        {
            float length = N.Vector2.Distance(from, to);
            if (length < SmallestDrag || StepTread <= 0f)
            {
                Document.Say("Drag from the foot of the steps to the top.");
                return;
            }

            int count = Math.Max(1, (int)MathF.Round(length / StepTread));
            float top = NewFloorY + StepRise * count;
            Finish(
                "Add steps",
                LevelEdit.AddSteps(Document.Level, from, to - from, StepWidth, count, StepTread, NewFloorY, StepRise, MathF.Max(NewFloorY, top) + NewHeight, NewLook),
                ThingKind.Room);
        }
    }

    /// <summary>Enter: finishes what a tool has half done. An outline is closed and becomes rooms.</summary>
    public void Confirm()
    {
        if (Tool != EditorTool.Outline || _pending.Count < 3)
        {
            return;
        }

        Edit edit = LevelEdit.AddRoom(Document.Level, [.. _pending], NewFloorY, NewFloorY + NewHeight, NewLook);
        _pending.Clear();
        Finish("Add room", edit, ThingKind.Room);
    }

    /// <summary>Escape: drops what is half done. A drag goes back to where it started; a half-drawn outline is forgotten.</summary>
    public void Cancel()
    {
        Document.CancelPreview();
        _pending.Clear();
        _dragFrom = null;
        _down = false;
    }

    /// <summary>Deletes what is picked.</summary>
    public void DeleteSelected()
    {
        if (Selected is ThingRef thing && Document.Apply("Delete " + Word(thing.Kind), LevelEdit.Delete(Document.Level, thing)))
        {
            Select(null);
        }
    }

    /// <summary>Takes back the last change. What was picked stays picked if it is still there.</summary>
    public void Undo()
    {
        Cancel();
        Document.Undo();
        Select(Selected);
    }

    /// <summary>Does again the last change taken back.</summary>
    public void Redo()
    {
        Cancel();
        Document.Redo();
        Select(Selected);
    }

    /// <summary>Applies an edit from a panel (a number typed, a box ticked) as one step of history.</summary>
    public bool Apply(string what, in Edit edit)
    {
        bool done = Document.Apply(what, edit);
        Select(Selected);
        return done;
    }

    private string? DraggedRoom() => _dragFrom is not null && _dragHit.Thing.Kind == ThingKind.Room ? _dragHit.Thing.Id : null;

    /// <summary>Moves what was picked up to where the pointer now is, as a preview of the edit it will be.</summary>
    private void Drag(N.Vector2 world)
    {
        LevelDef from = _dragFrom!;
        ThingRef thing = _dragHit.Thing;
        Edit edit;
        switch (_dragHit.Kind)
        {
            case PlanHitKind.Corner:
                edit = LevelEdit.MoveCorner(from, thing.Id, _dragHit.Index, Snap.Point(from, world, Snapping, thing.Id).Point);
                break;

            case PlanHitKind.Wall:
            {
                // A wall moves square to itself, by a whole number of grid steps.
                RoomDef room = from.Rooms[LevelEdit.RoomIndex(from, thing.Id)];
                N.Vector2 a = room.Outline[_dragHit.Index], b = room.Outline[(_dragHit.Index + 1) % room.Outline.Length];
                N.Vector2 along = N.Vector2.Normalize(b - a);
                N.Vector2 normal = new(-along.Y, along.X);
                N.Vector2 middle = new(room.Outline.Average(point => point.X), room.Outline.Average(point => point.Y));
                N.Vector2 outward = N.Vector2.Dot(normal, a - middle) >= 0f ? normal : -normal;
                edit = LevelEdit.MoveWall(from, thing.Id, _dragHit.Index, Snap.ToGrid(N.Vector2.Dot(world - _dragStart, outward), Snapping.Grid));
                break;
            }

            case PlanHitKind.Room:
            {
                // The room's first corner is what snaps; the rest of it follows.
                N.Vector2 corner = from.Rooms[LevelEdit.RoomIndex(from, thing.Id)].Outline[0];
                N.Vector2 by = Snap.Point(from, corner + world - _dragStart, Snapping, thing.Id).Point - corner;
                edit = LevelEdit.MoveRoom(from, thing.Id, new N.Vector3(by.X, 0f, by.Y));
                break;
            }

            case PlanHitKind.Thing when LevelEdit.PositionOf(from, thing) is N.Vector3 at:
            {
                N.Vector2 was = new(at.X, at.Z);
                N.Vector2 by = Snap.Point(from, was + world - _dragStart, Snapping).Point - was;
                edit = LevelEdit.Move(from, thing, new N.Vector3(by.X, 0f, by.Y));
                break;
            }

            default:
                return;
        }

        // A drag that passes through somewhere impossible stays at the last place that was possible.
        if (edit.Ok)
        {
            Document.Preview(edit.Level);
        }
        else
        {
            Document.Say(edit.Problem ?? string.Empty, refused: true);
        }
    }

    /// <summary>Applies an edit that makes something and picks what it made.</summary>
    private void Finish(string what, in Edit edit, ThingKind kind)
    {
        if (Document.Apply(what, edit) && edit.Made is { Count: > 0 })
        {
            Selected = new ThingRef(kind, edit.Made[0]);
            SelectedCorner = SelectedWall = -1;
        }
    }

    private static string Word(ThingKind kind) => kind == ThingKind.MovingLight ? "moving light" : kind.ToString().ToLowerInvariant();
}
