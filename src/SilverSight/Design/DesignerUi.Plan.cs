using ImGuiNET;
using SilverSight.Game.Design;
using SilverSight.Sim.Design;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Design;

// The plan: the level drawn from above, north up, floor by floor, with the pointer passed through to the
// editor. Everything here is drawing; what a click does is EditorState's.
internal sealed partial class DesignerUi
{
    private static readonly uint Paper = Rgb(24, 27, 32);
    private static readonly uint GridFine = Rgb(36, 40, 47);
    private static readonly uint GridMetre = Rgb(46, 52, 61);
    private static readonly uint GridFive = Rgb(66, 74, 86);
    private static readonly uint Axis = Rgb(96, 104, 120);
    private static readonly uint RoomFill = Rgb(70, 82, 98, 150);
    private static readonly uint SkyFill = Rgb(60, 98, 120, 130);
    private static readonly uint WallLine = Rgb(206, 212, 222);
    private static readonly uint RailLine = Rgb(214, 190, 80);
    private static readonly uint JoinLine = Rgb(92, 170, 110);
    private static readonly uint DoorLine = Rgb(240, 160, 60);
    private static readonly uint LockedLine = Rgb(236, 84, 70);
    private static readonly uint Picked = Rgb(255, 226, 90);
    private static readonly uint Ink = Rgb(190, 196, 206);
    private static readonly uint Faint = Rgb(120, 128, 140);
    private static readonly uint GuardRed = Rgb(226, 86, 76);
    private static readonly uint PatrolLine = Rgb(226, 86, 76, 170);
    private static readonly uint LinkLine = Rgb(110, 170, 250, 190);
    private static readonly uint RouteLine = Rgb(80, 220, 220);
    private static readonly uint Rubber = Rgb(120, 220, 140);

    private readonly PlanCamera _smallPlan = new();
    private readonly N.Vector2[] _corners = new N.Vector2[64];
    private bool _pointerOverPlan;

    private static uint Rgb(int r, int g, int b, int a = 255) => (uint)((a << 24) | (b << 16) | (g << 8) | r);

    /// <summary>Draws the plan into the panel in hand.</summary>
    /// <param name="interactive">True for the big plan, which takes the pointer; the small one only shows.</param>
    /// <param name="problems">What the checker found, to ring.</param>
    private void DrawPlan(bool interactive, IReadOnlyList<CheckProblem> problems)
    {
        N.Vector2 origin = ImGui.GetCursorScreenPos(), size = ImGui.GetContentRegionAvail();
        if (size.X < 16f || size.Y < 16f)
        {
            return;
        }

        LevelDef level = editor.Document.Level;
        PlanCamera camera = interactive ? Plan : _smallPlan;
        if (!interactive)
        {
            camera.Fit(level, size);
        }
        else if (!_fitted)
        {
            camera.Fit(level, size);
            _fitted = true;
        }

        ImGui.InvisibleButton(interactive ? "plan" : "plan.small", size, ImGuiButtonFlags.MouseButtonLeft | ImGuiButtonFlags.MouseButtonMiddle | ImGuiButtonFlags.MouseButtonRight);
        bool hovered = ImGui.IsItemHovered();
        ImGuiIOPtr io = ImGui.GetIO();
        if (interactive)
        {
            _pointerOverPlan = hovered;
            TakePointer(camera, origin, size, hovered, io);
        }

        ImDrawListPtr draw = ImGui.GetWindowDrawList();
        draw.PushClipRect(origin, origin + size, true);
        draw.AddRectFilled(origin, origin + size, Paper);
        DrawGrid(draw, camera, origin, size);
        N.Vector2 At(N.Vector2 world) => camera.ToScreen(world, origin, size);
        N.Vector2 At3(N.Vector3 world) => camera.ToScreen(new N.Vector2(world.X, world.Z), origin, size);

        DrawRooms(draw, level, camera, At);
        DrawPortals(draw, level, At);
        DrawThings(draw, level, camera, At, At3);
        DrawWiring(draw, level, At3);
        foreach (CheckProblem problem in problems)
        {
            if (problem.At is N.Vector3 where)
            {
                draw.AddCircle(At3(where), 11f, problem.Severity == CheckSeverity.Error ? LockedLine : RailLine, 20, 2f);
            }
        }

        if (interactive)
        {
            DrawInHand(draw, At);
        }

        draw.PopClipRect();
    }

    /// <summary>Passes the wheel, the drag buttons and the left button on to the camera and the editor.</summary>
    private void TakePointer(PlanCamera camera, N.Vector2 origin, N.Vector2 size, bool hovered, ImGuiIOPtr io)
    {
        if (hovered && io.MouseWheel != 0f)
        {
            camera.ZoomAt(io.MousePos, origin, size, MathF.Pow(1.2f, io.MouseWheel));
        }

        if (hovered && (ImGui.IsMouseDragging(ImGuiMouseButton.Middle) || ImGui.IsMouseDragging(ImGuiMouseButton.Right)))
        {
            camera.Pan(io.MouseDelta);
        }

        N.Vector2 world = camera.ToWorld(io.MousePos, origin, size);
        float reach = PickPixels / camera.Zoom;
        if (hovered && ImGui.IsMouseClicked(ImGuiMouseButton.Left))
        {
            editor.PointerDown(world, reach);
            _pointerDown = true;
        }
        else if (_pointerDown && !ImGui.IsMouseDown(ImGuiMouseButton.Left))
        {
            editor.PointerUp(world, reach);
            _pointerDown = false;
        }
        else if (hovered || _pointerDown)
        {
            editor.PointerMove(world, reach);
        }
    }

    private void DrawGrid(ImDrawListPtr draw, PlanCamera camera, N.Vector2 origin, N.Vector2 size)
    {
        N.Vector2 min = camera.ToWorld(origin, origin, size), max = camera.ToWorld(origin + size, origin, size);
        void Lines(float step, uint colour)
        {
            // Lines closer than six pixels are a grey wash, not a grid.
            if (step <= 0f || step * camera.Zoom < 6f)
            {
                return;
            }

            for (float x = MathF.Floor(min.X / step) * step; x <= max.X; x += step)
            {
                float at = camera.ToScreen(new N.Vector2(x, 0f), origin, size).X;
                draw.AddLine(new N.Vector2(at, origin.Y), new N.Vector2(at, origin.Y + size.Y), colour);
            }

            for (float z = MathF.Floor(min.Y / step) * step; z <= max.Y; z += step)
            {
                float at = camera.ToScreen(new N.Vector2(0f, z), origin, size).Y;
                draw.AddLine(new N.Vector2(origin.X, at), new N.Vector2(origin.X + size.X, at), colour);
            }
        }

        Lines(editor.Snapping.Grid < 1f ? editor.Snapping.Grid : 0f, GridFine);
        Lines(1f, GridMetre);
        Lines(5f, GridFive);
        N.Vector2 zero = camera.ToScreen(N.Vector2.Zero, origin, size);
        draw.AddLine(new N.Vector2(zero.X, origin.Y), new N.Vector2(zero.X, origin.Y + size.Y), Axis);
        draw.AddLine(new N.Vector2(origin.X, zero.Y), new N.Vector2(origin.X + size.X, zero.Y), Axis);
    }

    private void DrawRooms(ImDrawListPtr draw, LevelDef level, PlanCamera camera, Func<N.Vector2, N.Vector2> at)
    {
        foreach (RoomDef room in level.Rooms)
        {
            int count = Math.Min(room.Outline.Length, _corners.Length);
            if (!editor.Storey.Shows(room) || count < 3)
            {
                continue;
            }

            N.Vector2 middle = N.Vector2.Zero;
            for (int i = 0; i < count; i++)
            {
                _corners[i] = at(room.Outline[i]);
                middle += _corners[i] / count;
            }

            bool picked = editor.Selected is { Kind: ThingKind.Room } selected && selected.Id == room.Id;
            draw.AddConvexPolyFilled(ref _corners[0], count, room.OpenSky ? SkyFill : RoomFill);
            for (int i = 0; i < count; i++)
            {
                bool rail = Array.IndexOf(room.RailEdges, i) >= 0;
                bool wallPicked = picked && editor.SelectedWall == i;
                draw.AddLine(_corners[i], _corners[(i + 1) % count], wallPicked || picked ? Picked : rail ? RailLine : WallLine, wallPicked ? 4f : picked ? 2.5f : 1.5f);
            }

            if (picked)
            {
                for (int i = 0; i < count; i++)
                {
                    float half = editor.SelectedCorner == i ? 5f : 3f;
                    draw.AddRectFilled(_corners[i] - new N.Vector2(half), _corners[i] + new N.Vector2(half), Picked);
                }
            }

            // Names only when there is room for them: a doorway's own little room would be all name.
            float area = MathF.Abs(Polygons.SignedArea(room.Outline)) * camera.Zoom * camera.Zoom;
            if (area > 5200f)
            {
                // In the corner nearest the top left, clear of what stands in the middle.
                N.Vector2 corner = _corners[0];
                for (int i = 1; i < count; i++)
                {
                    corner = _corners[i].X + _corners[i].Y < corner.X + corner.Y ? _corners[i] : corner;
                }

                draw.AddText(corner + new N.Vector2(5f, 3f), picked ? Picked : Faint, room.Id);
            }
        }
    }

    private void DrawPortals(ImDrawListPtr draw, LevelDef level, Func<N.Vector2, N.Vector2> at)
    {
        foreach (PortalDef portal in level.Portals)
        {
            ThingRef thing = new(ThingKind.Portal, portal.Id);
            if (!editor.Storey.Shows(level, thing))
            {
                continue;
            }

            bool picked = editor.Selected == thing;
            uint colour = picked ? Picked : portal.Door is null ? JoinLine : portal.Door.Locked ? LockedLine : DoorLine;
            draw.AddLine(at(portal.A), at(portal.B), colour, portal.Door is null ? (picked ? 3f : 1.5f) : 4f);
        }
    }

    private void DrawThings(ImDrawListPtr draw, LevelDef level, PlanCamera camera, Func<N.Vector2, N.Vector2> at, Func<N.Vector3, N.Vector2> at3)
    {
        bool Shown(ThingKind kind, string id, out bool picked)
        {
            ThingRef thing = new(kind, id);
            picked = editor.Selected == thing;
            return editor.Storey.Shows(level, thing);
        }

        foreach (PropDef prop in level.Props)
        {
            if (Shown(ThingKind.Prop, prop.Id, out bool picked))
            {
                N.Vector2 min = at(new N.Vector2(prop.Min.X, prop.Min.Z)), max = at(new N.Vector2(prop.Max.X, prop.Max.Z));
                uint fill = prop.Glass ? Rgb(120, 200, 220, 150) : prop.Explosive ? Rgb(200, 70, 50, 210) : Rgb(140, 110, 70, 210);
                draw.AddRectFilled(min, max, fill);
                draw.AddRect(min, max, picked ? Picked : Rgb(30, 30, 30), 0f, ImDrawFlags.None, picked ? 2.5f : 1f);
            }
        }

        foreach (LadderDef ladder in level.Ladders)
        {
            if (Shown(ThingKind.Ladder, ladder.Id, out bool picked))
            {
                draw.AddLine(at(ladder.A), at(ladder.B), picked ? Picked : Rgb(200, 170, 120), 5f);
            }
        }

        foreach (LaserDef laser in level.Lasers)
        {
            if (Shown(ThingKind.Laser, laser.Id, out bool picked))
            {
                draw.AddLine(at3(laser.From), at3(laser.To), picked ? Picked : Rgb(255, 60, 60), picked ? 3f : 1.5f);
            }
        }

        foreach (LampDef lamp in level.Lamps)
        {
            if (Shown(ThingKind.Lamp, lamp.Id, out bool picked))
            {
                N.Vector2 centre = at3(lamp.Position);
                draw.AddCircleFilled(centre, 4f, Rgb(250, 230, 130));
                if (picked)
                {
                    // Picked, a lamp shows how far its light reaches.
                    draw.AddCircle(centre, lamp.Radius * camera.Zoom, Rgb(250, 230, 130, 110), 48, 1f);
                    draw.AddCircle(centre, 7f, Picked, 16, 2f);
                }
            }
        }

        foreach (MovingLightDef light in level.MovingLights)
        {
            if (Shown(ThingKind.MovingLight, light.Id, out bool picked))
            {
                N.Vector2 centre = at3(light.Position);
                draw.AddTriangleFilled(centre + new N.Vector2(0f, -6f), centre + new N.Vector2(6f, 5f), centre + new N.Vector2(-6f, 5f), Rgb(250, 200, 90));
                Ring(draw, centre, picked);
            }
        }

        foreach (PadDef pad in level.Pads)
        {
            if (Shown(ThingKind.Pad, pad.Id, out bool picked))
            {
                N.Vector2 centre = at3(pad.Position);
                N.Vector2 facing = Facing(pad.YawDegrees);
                uint colour = pad.Id == LevelCheck.StartPad ? Rgb(90, 220, 110) : Rgb(150, 160, 235);
                draw.AddCircle(centre, 5f, colour, 12, 2f);
                draw.AddLine(centre, centre + facing * 10f, colour, 2f);
                Ring(draw, centre, picked);
            }
        }

        foreach (ItemDef item in level.Items)
        {
            if (Shown(ThingKind.Item, item.Id, out bool picked))
            {
                N.Vector2 centre = at3(item.Position);
                uint colour = item.Card switch
                {
                    CardLevel.Blue => Rgb(90, 150, 250),
                    CardLevel.Amber => Rgb(250, 180, 60),
                    CardLevel.Red => Rgb(240, 80, 70),
                    _ => Rgb(120, 230, 140),
                };
                draw.AddQuadFilled(centre + new N.Vector2(0f, -5f), centre + new N.Vector2(5f, 0f), centre + new N.Vector2(0f, 5f), centre + new N.Vector2(-5f, 0f), colour);
                Ring(draw, centre, picked);
            }
        }

        foreach (ButtonDef button in level.Buttons)
        {
            if (Shown(ThingKind.Button, button.Id, out bool picked))
            {
                N.Vector2 centre = at3(button.Position);
                draw.AddRectFilled(centre - new N.Vector2(4f), centre + new N.Vector2(4f), Rgb(220, 50, 40));
                Ring(draw, centre, picked);
            }
        }

        foreach (DeviceDef device in level.Devices)
        {
            if (Shown(ThingKind.Device, device.Id, out bool picked))
            {
                N.Vector2 centre = at3(device.Position);
                draw.AddRectFilled(centre - new N.Vector2(5f), centre + new N.Vector2(5f), Rgb(40, 60, 90));
                draw.AddRect(centre - new N.Vector2(5f), centre + new N.Vector2(5f), Rgb(140, 190, 250));
                draw.AddText(centre + new N.Vector2(7f, -7f), Ink, DeviceLetters(device.Kind));
                Ring(draw, centre, picked);
            }
        }

        foreach (FigureDef figure in level.Figures)
        {
            if (Shown(ThingKind.Figure, figure.Id, out bool picked))
            {
                N.Vector2 centre = at3(figure.Position);
                N.Vector2 facing = Facing(figure.YawDegrees);
                uint colour = figure.Guard is null || figure.Guard.Dummy ? Faint : figure.Guard.Kind == GuardKind.Officer ? Rgb(220, 210, 230) : GuardRed;
                draw.AddCircleFilled(centre, MathF.Max(4f, 0.3f * camera.Zoom), colour);
                draw.AddLine(centre, centre + facing * MathF.Max(9f, 0.6f * camera.Zoom), colour, 2f);
                Ring(draw, centre, picked);
                if (ShowSight && figure.Guard is { Dummy: false })
                {
                    // What he sees clearly: forty-five degrees each side, drawn out to twelve metres.
                    float heading = MathF.Atan2(facing.Y, facing.X), spread = MathF.PI / 4f, far = 12f * camera.Zoom;
                    draw.PathLineTo(centre);
                    draw.PathArcTo(centre, far, heading - spread, heading + spread, 24);
                    draw.PathFillConvex(Rgb(226, 86, 76, 38));
                }
            }
        }
    }

    /// <summary>Patrols, links and the way from the start: lines between things.</summary>
    private void DrawWiring(ImDrawListPtr draw, LevelDef level, Func<N.Vector3, N.Vector2> at3)
    {
        foreach (FigureDef figure in level.Figures)
        {
            string[] route = figure.Guard?.Route ?? [];
            bool picked = editor.Selected is { Kind: ThingKind.Figure } selected && selected.Id == figure.Id;
            if (route.Length == 0 || !(ShowPatrols || picked) || !editor.Storey.Shows(level, new ThingRef(ThingKind.Figure, figure.Id)))
            {
                continue;
            }

            // From where he stands to his first pad, then round and round.
            N.Vector2 last = at3(figure.Position);
            for (int stop = 0; stop <= route.Length; stop++)
            {
                if (level.Pads.FirstOrDefault(pad => pad.Id == route[stop % route.Length]) is PadDef pad)
                {
                    N.Vector2 next = at3(pad.Position);
                    draw.AddLine(last, next, picked ? Picked : PatrolLine, picked ? 2.5f : 1.5f);
                    if (picked && stop < route.Length)
                    {
                        draw.AddText(next + new N.Vector2(8f, 2f), Picked, (stop + 1).ToString());
                    }

                    last = next;
                }
            }
        }

        foreach (DeviceDef device in level.Devices)
        {
            bool picked = editor.Selected is { Kind: ThingKind.Device } selected && selected.Id == device.Id;
            if (!(ShowLinks || picked))
            {
                continue;
            }

            foreach (string link in device.Links)
            {
                N.Vector3? target = LevelEdit.PositionOf(level, new ThingRef(ThingKind.Device, link))
                    ?? LevelEdit.PositionOf(level, new ThingRef(ThingKind.Laser, link))
                    ?? LevelEdit.PositionOf(level, new ThingRef(ThingKind.MovingLight, link));
                if (target is N.Vector3 to)
                {
                    draw.AddLine(at3(device.Position), at3(to), picked ? Picked : LinkLine, picked ? 2f : 1f);
                }
            }

            // A reader or a lock points at the door it opens.
            if (device.Door is N.Vector2 door && (ShowLinks || picked))
            {
                draw.AddLine(at3(device.Position), at3(new N.Vector3(door.X, 0f, door.Y)), picked ? Picked : LinkLine, picked ? 2f : 1f);
            }
        }

        for (int i = 1; ShowRoute && i < Route.Count; i++)
        {
            draw.AddLine(at3(Route[i - 1]), at3(Route[i]), RouteLine, 2f);
        }
    }

    /// <summary>What the tool in hand has half done, and where the pointer has snapped to.</summary>
    private void DrawInHand(ImDrawListPtr draw, Func<N.Vector2, N.Vector2> at)
    {
        N.Vector2 pointer = at(editor.Pointer.Point);
        IReadOnlyList<N.Vector2> pending = editor.Pending;
        if (editor.Tool == EditorTool.Room && pending.Count == 1)
        {
            draw.AddRect(at(pending[0]), pointer, Rubber, 0f, ImDrawFlags.None, 2f);
            N.Vector2 extent = N.Vector2.Abs(editor.Pointer.Point - pending[0]);
            draw.AddText(pointer + new N.Vector2(10f, 10f), Rubber, $"{extent.X:0.00} x {extent.Y:0.00} m");
        }
        else if (pending.Count > 0)
        {
            for (int i = 1; i < pending.Count; i++)
            {
                draw.AddLine(at(pending[i - 1]), at(pending[i]), Rubber, 2f);
            }

            draw.AddLine(at(pending[^1]), pointer, Rubber, 2f);
            draw.AddText(pointer + new N.Vector2(10f, 10f), Rubber, $"{N.Vector2.Distance(pending[^1], editor.Pointer.Point):0.00} m");
            if (editor.Tool == EditorTool.Outline)
            {
                draw.AddCircle(at(pending[0]), 6f, Rubber, 12, 2f);
            }
        }

        if (_pointerOverPlan && editor.Tool != EditorTool.Select)
        {
            uint colour = editor.Pointer.Kind is SnapKind.Corner or SnapKind.WallGap or SnapKind.Wall ? Picked : Rubber;
            draw.AddLine(pointer - new N.Vector2(8f, 0f), pointer + new N.Vector2(8f, 0f), colour, 1.5f);
            draw.AddLine(pointer - new N.Vector2(0f, 8f), pointer + new N.Vector2(0f, 8f), colour, 1.5f);
        }
    }

    private static void Ring(ImDrawListPtr draw, N.Vector2 centre, bool picked)
    {
        if (picked)
        {
            draw.AddCircle(centre, 10f, Picked, 20, 2f);
        }
    }

    /// <summary>The way a yaw points on the plan: 0 is north, which is up; positive turns to the left.</summary>
    private static N.Vector2 Facing(float yawDegrees)
    {
        float yaw = yawDegrees * MathF.PI / 180f;
        return new N.Vector2(-MathF.Sin(yaw), -MathF.Cos(yaw));
    }

    private static string DeviceLetters(DeviceKind kind) => kind switch
    {
        DeviceKind.CardReader => "card",
        DeviceKind.KeyLock => "lock",
        DeviceKind.Camera => "cam",
        DeviceKind.Microphone => "mic",
        DeviceKind.BreakerBox => "brk",
        DeviceKind.Terminal => "term",
        DeviceKind.Safe => "safe",
        DeviceKind.PlantSpot => "spot",
        DeviceKind.Generator => "gen",
        _ => "?",
    };
}
