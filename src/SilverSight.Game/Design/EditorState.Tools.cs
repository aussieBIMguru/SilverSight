using SilverSight.Sim.Design;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Design;

// What each tool makes when the pointer has said where: things put down, things stretched between two points,
// doorways cut, patrols and links changed.
public sealed partial class EditorState
{
    /// <summary>A beam or a ladder: something with two ends, in the room its middle is in.</summary>
    private void StretchAcross(N.Vector2 from, N.Vector2 to)
    {
        LevelDef level = Document.Level;
        if (N.Vector2.Distance(from, to) < SmallestDrag)
        {
            Document.Say(Tool == EditorTool.Beam ? "Drag from one end of the beam to the other." : "Drag the ladder's width along the wall it climbs.");
            return;
        }

        // The room is the one the middle is in; for a ladder on a wall, the one a step back from the wall.
        N.Vector2 middle = (from + to) / 2f, along = N.Vector2.Normalize(to - from), square = new(-along.Y, along.X);
        (string Room, float Floor, float Ceiling)? floor = PlanPick.FloorAt(level, middle, Storey)
            ?? PlanPick.FloorAt(level, middle + square * 0.2f, Storey) ?? PlanPick.FloorAt(level, middle - square * 0.2f, Storey);
        if (floor is not (string room, float floorY, _))
        {
            Document.Say("Put it in a room.", refused: true);
            return;
        }

        if (Tool == EditorTool.Beam)
        {
            Finish("Add beam", LevelEdit.AddLaser(level, new LaserDef
            {
                Id = string.Empty, Room = room,
                From = new N.Vector3(from.X, floorY + BeamHeight, from.Y), To = new N.Vector3(to.X, floorY + BeamHeight, to.Y),
            }), ThingKind.Laser);
        }
        else
        {
            Finish("Add ladder", LevelEdit.AddLadder(level, new LadderDef(string.Empty, room, from, to, floorY, floorY + NewHeight, "ladder")), ThingKind.Ladder);
        }
    }

    /// <summary>How far above the floor a new beam is strung, in metres: low enough to have to duck, and clear of the feet.</summary>
    public const float BeamHeight = 1.4f;

    /// <summary>Puts down one of whatever the tool in hand makes, on the floor of the room under the point.</summary>
    private void PutDown(N.Vector2 point)
    {
        LevelDef level = Document.Level;
        if (PlanPick.FloorAt(level, point, Storey) is not (string room, float floor, float ceiling))
        {
            Document.Say("Put it in a room.", refused: true);
            return;
        }

        N.Vector3 onFloor = new(point.X, floor, point.Y);
        switch (Tool)
        {
            case EditorTool.Prop:
                Finish("Add crate", LevelEdit.AddProp(level, new PropDef(
                    string.Empty, room, onFloor - new N.Vector3(0.5f, 0f, 0.5f), onFloor + new N.Vector3(0.5f, 1f, 0.5f), "crate_wood")), ThingKind.Prop);
                break;

            case EditorTool.Pad:
                // The first pad in a level is where it begins.
                string id = level.Pads.Any(pad => pad.Id == LevelCheck.StartPad) ? string.Empty : LevelCheck.StartPad;
                Finish("Add pad", LevelEdit.AddPad(level, new PadDef(id, room, onFloor, 0f)), ThingKind.Pad);
                break;

            case EditorTool.Lamp:
                Finish("Add lamp", LevelEdit.AddLamp(level, new LampDef(string.Empty, room, onFloor with { Y = ceiling - 0.15f }, new N.Vector3(0.86f, 0.9f, 0.94f), 7f)), ThingKind.Lamp);
                break;

            case EditorTool.Guard:
                Finish("Add guard", LevelEdit.AddGuard(level, onFloor, 0f, new GuardDef(NewGuard)), ThingKind.Figure);
                break;

            case EditorTool.Device:
                float height = NewDevice == DeviceKind.Camera ? ceiling - floor - 0.3f : NewDevice == DeviceKind.Microphone ? ceiling - floor - 0.5f : 1.3f;
                Finish("Add " + NewDevice.ToString().ToLowerInvariant(), LevelEdit.AddDevice(level, new DeviceDef
                {
                    Id = string.Empty, Room = room, Position = onFloor + N.Vector3.UnitY * height, Kind = NewDevice,
                    Card = NewDevice == DeviceKind.CardReader ? NewCard : CardLevel.None,
                    Door = NewDevice is DeviceKind.CardReader or DeviceKind.KeyLock ? NearestDoor(level, point) : null,
                    Combination = NewDevice == DeviceKind.Safe ? [8, 27, 15] : [],
                }), ThingKind.Device);
                break;

            case EditorTool.Item:
                Finish("Add " + NewItem.ToString().ToLowerInvariant(), LevelEdit.AddItem(level, new ItemDef(
                    string.Empty, room, onFloor, NewItem, NewItem == ItemKind.Card ? NewCard : CardLevel.None)), ThingKind.Item);
                break;

            case EditorTool.Spotlight:
                Finish("Add searchlight", LevelEdit.AddMovingLight(level, new MovingLightDef
                {
                    Id = string.Empty, Room = room, Position = onFloor with { Y = ceiling - 0.3f }, Spotlight = true,
                }), ThingKind.MovingLight);
                break;

            case EditorTool.Button:
                Finish("Add alarm button", LevelEdit.AddButton(level, new ButtonDef(string.Empty, room, onFloor + N.Vector3.UnitY * 1.3f, ButtonAction.Alarm, "button_hurt")), ThingKind.Button);
                break;
        }
    }

    /// <summary>The middle of the door nearest a point, within a few metres: what a reader put down there most likely opens.</summary>
    private static N.Vector2? NearestDoor(LevelDef level, N.Vector2 point)
    {
        N.Vector2? best = null;
        float nearest = 4f;
        foreach (PortalDef portal in level.Portals)
        {
            N.Vector2 middle = (portal.A + portal.B) / 2f;
            if (portal.Door is not null && N.Vector2.Distance(middle, point) < nearest)
            {
                nearest = N.Vector2.Distance(middle, point);
                best = middle;
            }
        }

        return best;
    }

    /// <summary>
    /// The doorway tool: a click on a join picks it (to give it a door in the panel); a click on a wall with
    /// another room a wall's thickness behind it cuts a doorway through.
    /// </summary>
    private void CutDoorway(N.Vector2 world, float reach)
    {
        LevelDef level = Document.Level;
        PlanHit join = PlanPick.PortalAt(level, world, reach, Storey);
        if (join.Kind == PlanHitKind.Portal)
        {
            Selected = join.Thing;
            SelectedCorner = SelectedWall = -1;
            return;
        }

        // Every pair of rooms near the click is tried; the edit itself knows whether they face across a wall there.
        string? why = null;
        foreach (RoomDef a in level.Rooms)
        {
            if (!Storey.Shows(a) || !Near(a, world))
            {
                continue;
            }

            foreach (RoomDef b in level.Rooms)
            {
                if (ReferenceEquals(a, b) || !Storey.Shows(b) || !Near(b, world))
                {
                    continue;
                }

                Edit edit = LevelEdit.AddDoorway(level, a.Id, b.Id, world, DoorWidth, DoorHeight, NewDoor, DoorSill);
                if (edit.Ok)
                {
                    Finish(NewDoor is null ? "Add opening" : "Add door", edit, ThingKind.Room);
                    return;
                }

                why ??= edit.Problem;
            }
        }

        Document.Say(why ?? "Click on a wall that has another room a wall's thickness behind it.", refused: true);
    }

    private static bool Near(RoomDef room, N.Vector2 point)
    {
        for (int i = 0; i < room.Outline.Length; i++)
        {
            if (Polygons.DistanceToSegment(point, room.Outline[i], room.Outline[(i + 1) % room.Outline.Length]) <= LevelEdit.ThickestWall)
            {
                return true;
            }
        }

        return false;
    }

    private void TogglePatrolStop(N.Vector2 world, float reach)
    {
        LevelDef level = Document.Level;
        if (Selected is not { Kind: ThingKind.Figure } guard || level.Figures.FirstOrDefault(figure => figure.Id == guard.Id)?.Guard is not GuardDef def)
        {
            Document.Say("Pick a guard first, then click the pads he should walk between.", refused: true);
            return;
        }

        PlanHit hit = PlanPick.At(level, world, reach, Storey);
        if (hit.Kind != PlanHitKind.Thing || hit.Thing.Kind != ThingKind.Pad)
        {
            Document.Say("Click a pad to add it to his patrol, or to take it out.");
            return;
        }

        List<string> route = [.. def.Route ?? []];
        if (!route.Remove(hit.Thing.Id))
        {
            route.Add(hit.Thing.Id);
        }

        Document.Apply("Change patrol", LevelEdit.SetPatrol(level, guard.Id, route.Count == 0 ? null : route));
    }

    private void ToggleLink(N.Vector2 world, float reach)
    {
        if (Selected is not { Kind: ThingKind.Device } device)
        {
            Document.Say("Pick a breaker box, a generator or a terminal first, then click what it switches.", refused: true);
            return;
        }

        PlanHit hit = PlanPick.At(Document.Level, world, reach, Storey);
        if (hit.Kind == PlanHitKind.Thing && hit.Thing.Kind is ThingKind.Device or ThingKind.Laser or ThingKind.MovingLight)
        {
            Document.Apply("Change link", LevelEdit.ToggleLink(Document.Level, device.Id, hit.Thing.Id));
        }
        else
        {
            Document.Say("Click a camera, a beam, a spotlight or another device to link it, or to unlink it.");
        }
    }
}
