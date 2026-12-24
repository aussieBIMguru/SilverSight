using ImGuiNET;
using SilverSight.Sim.Design;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Design;

// The properties panel: numbers to type for whatever is picked. A number takes effect on Enter, or on its
// plus and minus; a tick or a choice takes effect at once. Each is one step of undo.
internal sealed partial class DesignerUi
{
    private const ImGuiInputTextFlags OnEnter = ImGuiInputTextFlags.EnterReturnsTrue;
    private string _rename = string.Empty;
    private ThingRef? _renameFor;

    private void DrawProperties()
    {
        LevelDef level = editor.Document.Level;
        if (editor.Selected is not ThingRef thing)
        {
            ImGui.TextDisabled("Nothing picked.");
            ImGui.Spacing();
            ImGui.TextWrapped($"{level.Rooms.Count} rooms, {level.Portals.Count(portal => portal.Door is not null)} doors, {level.Figures.Count(figure => figure.Guard is not null)} guards, {level.Devices.Count} devices.");
            DrawMission(level);
            return;
        }

        ImGui.TextUnformatted($"{Word(thing.Kind)}: {thing.Id}");
        ImGui.PushItemWidth(150f);
        string id = thing.Id;
        switch (thing.Kind)
        {
            case ThingKind.Room when level.Rooms.FirstOrDefault(room => room.Id == id) is RoomDef room:
                RoomProperties(level, room);
                break;
            case ThingKind.Portal when level.Portals.FirstOrDefault(portal => portal.Id == id) is PortalDef portal:
                PortalProperties(level, portal);
                break;
            case ThingKind.Prop when level.Props.FirstOrDefault(prop => prop.Id == id) is PropDef prop:
                PropProperties(level, prop);
                break;
            case ThingKind.Pad when level.Pads.FirstOrDefault(pad => pad.Id == id) is PadDef pad:
                PadProperties(level, pad);
                break;
            case ThingKind.Lamp when level.Lamps.FirstOrDefault(lamp => lamp.Id == id) is LampDef lamp:
                LampProperties(level, lamp);
                break;
            case ThingKind.Figure when level.Figures.FirstOrDefault(figure => figure.Id == id) is FigureDef figure:
                FigureProperties(level, figure);
                break;
            case ThingKind.Device when level.Devices.FirstOrDefault(device => device.Id == id) is DeviceDef device:
                DeviceProperties(level, device);
                break;
            case ThingKind.Item when level.Items.FirstOrDefault(item => item.Id == id) is ItemDef item:
                ItemProperties(level, item);
                break;
            case ThingKind.Button when level.Buttons.FirstOrDefault(button => button.Id == id) is ButtonDef button:
                ButtonProperties(level, button);
                break;
            case ThingKind.Laser when level.Lasers.FirstOrDefault(laser => laser.Id == id) is LaserDef laser:
                LaserProperties(level, laser);
                break;
            case ThingKind.MovingLight when level.MovingLights.FirstOrDefault(light => light.Id == id) is MovingLightDef light:
                MovingLightProperties(level, light);
                break;
            default:
                ImGui.TextDisabled("Move it in the plan.");
                break;
        }

        ImGui.PopItemWidth();
        ImGui.Spacing();
        if (thing.Kind != ThingKind.Portal && ImGui.Button("Delete"))
        {
            editor.DeleteSelected();
        }

        ImGui.SameLine();
        if (LevelEdit.PositionOf(level, thing) is N.Vector3 where && ImGui.Button("Look at it"))
        {
            LookAt = where;
        }
    }

    private void RoomProperties(LevelDef level, RoomDef room)
    {
        if (_renameFor != editor.Selected)
        {
            _renameFor = editor.Selected;
            _rename = room.Id;
        }

        if (ImGui.InputText("name", ref _rename, 48, OnEnter))
        {
            if (editor.Apply("Rename room", LevelEdit.RenameRoom(level, room.Id, _rename.Trim())))
            {
                editor.Select(new ThingRef(ThingKind.Room, _rename.Trim()));
            }

            return;
        }

        float floor = room.FloorY, ceiling = room.CeilingY;
        if (Number("floor (m)", ref floor))
        {
            // The ceiling keeps its height above the floor: a room moved up is still the same room.
            Change(level, room, r => r with { FloorY = floor, CeilingY = r.CeilingY + (floor - r.FloorY) }, "Change floor");
        }

        if (Number(room.OpenSky ? "wall top (m)" : "ceiling (m)", ref ceiling))
        {
            Change(level, room, r => r with { CeilingY = ceiling }, "Change ceiling");
        }

        bool sky = room.OpenSky;
        if (ImGui.Checkbox("open to the sky", ref sky))
        {
            Change(level, room, r => LevelEdit.WithSky(r, sky), "Change sky");
        }

        float slopeEast = room.FloorGradient.X, slopeSouth = room.FloorGradient.Y;
        if (Number("slope up east", ref slopeEast, 0.05f))
        {
            Change(level, room, r => r with { FloorGradient = r.FloorGradient with { X = slopeEast } }, "Change slope");
        }

        if (Number("slope up south", ref slopeSouth, 0.05f))
        {
            Change(level, room, r => r with { FloorGradient = r.FloorGradient with { Y = slopeSouth } }, "Change slope");
        }

        ImGui.SeparatorText("Surfaces");
        if (Texture("walls", room.Look.Wall) is string wall)
        {
            Change(level, room, r => r with { Look = r.Look with { Wall = wall } }, "Change wall texture");
        }

        if (Texture("floor", room.Look.Floor) is string floorTexture)
        {
            Change(level, room, r => r with { Look = r.Look with { Floor = floorTexture } }, "Change floor texture");
        }

        if (Texture("ceiling", room.Look.Ceiling) is string ceilingTexture)
        {
            Change(level, room, r => r with { Look = r.Look with { Ceiling = ceilingTexture } }, "Change ceiling texture");
        }

        float metres = room.TextureMetres;
        if (Number("metres a repeat", ref metres, 0.5f))
        {
            Change(level, room, r => r with { TextureMetres = MathF.Max(0.25f, metres) }, "Change texture size");
        }

        if (editor.SelectedWall >= 0 && editor.SelectedWall < room.Outline.Length)
        {
            int wallIndex = editor.SelectedWall;
            bool rail = Array.IndexOf(room.RailEdges, wallIndex) >= 0;
            if (ImGui.Checkbox($"wall {wallIndex + 1} is a rail", ref rail))
            {
                Change(level, room, r => r with { RailEdges = rail ? [.. r.RailEdges, wallIndex] : [.. r.RailEdges.Where(edge => edge != wallIndex)] }, "Change rail");
            }
        }
        else
        {
            ImGui.TextDisabled("Click a wall in the plan to make it a rail.");
        }

        ImGui.SeparatorText("Light and air");
        N.Vector3 ambient = room.Ambient;
        if (Point("ambient (r g b)", ref ambient))
        {
            Change(level, room, r => r with { Ambient = N.Vector3.Clamp(ambient, N.Vector3.Zero, N.Vector3.One) }, "Change ambient light");
        }

        float fogStart = room.Fog.Start, fogEnd = room.Fog.End, cell = room.LightCell, hum = room.Hum;
        if (Number("fog starts (m)", ref fogStart, 1f))
        {
            Change(level, room, r => r with { Fog = r.Fog with { Start = MathF.Max(0f, fogStart) } }, "Change fog");
        }

        if (Number("fog ends (m)", ref fogEnd, 1f))
        {
            Change(level, room, r => r with { Fog = r.Fog with { End = MathF.Max(r.Fog.Start + 1f, fogEnd) } }, "Change fog");
        }

        if (Number("light cell (m)", ref cell, 0.5f))
        {
            Change(level, room, r => r with { LightCell = Math.Clamp(cell, 0.25f, 8f) }, "Change light cell");
        }

        if (Number("machine hum", ref hum))
        {
            Change(level, room, r => r with { Hum = Math.Clamp(hum, 0f, 1f) }, "Change hum");
        }

        ImGui.TextDisabled($"{room.Outline.Length} corners, {MathF.Abs(Polygons.SignedArea(room.Outline)):0.0} sq m");
    }

    private void PortalProperties(LevelDef level, PortalDef portal)
    {
        ImGui.TextWrapped($"Between '{portal.RoomA}' and '{portal.RoomB}', {N.Vector2.Distance(portal.A, portal.B):0.00} m wide, from {portal.SillY:0.00} to {portal.HeadY:0.00} m.");
        ImGui.TextDisabled("It is there because the rooms touch.");
        bool hasDoor = portal.Door is not null;
        if (ImGui.Checkbox("a door", ref hasDoor))
        {
            editor.Apply(hasDoor ? "Add door" : "Remove door", LevelEdit.SetDoor(level, portal.Id, hasDoor ? new DoorDef(DoorKind.Slide, "door_metal") : null));
            return;
        }

        if (portal.Door is not DoorDef door)
        {
            return;
        }

        void Set(DoorDef changed, string what) => editor.Apply(what, LevelEdit.SetDoor(level, portal.Id, changed));
        DoorKind kind = Choose("moves", door.Kind);
        if (kind != door.Kind)
        {
            Set(door with { Kind = kind }, "Change door");
        }

        if (Texture("leaf", door.Texture) is string leaf)
        {
            Set(door with { Texture = leaf }, "Change door texture");
        }

        float opens = door.OpenSeconds, holds = door.HoldSeconds;
        if (Number("seconds to open", ref opens))
        {
            Set(door with { OpenSeconds = MathF.Max(0.1f, opens) }, "Change door");
        }

        if (Number("seconds held open", ref holds, 0.5f))
        {
            Set(door with { HoldSeconds = MathF.Max(0f, holds) }, "Change door");
        }

        bool locked = door.Locked, oneWay = door.OneWay, window = door.Window, startsOpen = door.StartsOpen;
        if (ImGui.Checkbox("locked", ref locked))
        {
            Set(door with { Locked = locked }, "Change lock");
        }

        if (ImGui.Checkbox($"opens only from '{portal.RoomA}'", ref oneWay))
        {
            Set(door with { OneWay = oneWay }, "Change door");
        }

        if (ImGui.Checkbox("has a vision panel", ref window))
        {
            Set(door with { Window = window }, "Change door");
        }

        if (ImGui.Checkbox("starts open", ref startsOpen))
        {
            Set(door with { StartsOpen = startsOpen }, "Change door");
        }
    }

    private void PropProperties(LevelDef level, PropDef prop)
    {
        N.Vector3 corner = prop.Min, size = prop.Max - prop.Min;
        if (Point("corner", ref corner))
        {
            editor.Apply("Move crate", LevelEdit.ChangeProp(level, prop.Id, p => p with { Min = corner, Max = corner + (p.Max - p.Min) }));
        }

        if (Point("size", ref size))
        {
            N.Vector3 kept = N.Vector3.Max(size, new N.Vector3(0.02f));
            editor.Apply("Resize crate", LevelEdit.ChangeProp(level, prop.Id, p => p with { Max = p.Min + kept }));
        }

        if (Texture("texture", prop.Texture) is string texture)
        {
            editor.Apply("Change texture", LevelEdit.ChangeProp(level, prop.Id, p => p with { Texture = texture }));
        }

        bool glass = prop.Glass, explosive = prop.Explosive;
        if (ImGui.Checkbox("glass", ref glass))
        {
            editor.Apply("Change crate", LevelEdit.ChangeProp(level, prop.Id, p => p with { Glass = glass, Texture = glass ? "glass" : p.Texture }));
        }

        if (ImGui.Checkbox("a fuel drum", ref explosive))
        {
            editor.Apply("Change crate", LevelEdit.ChangeProp(level, prop.Id, p => p with { Explosive = explosive, Texture = explosive ? "drum" : p.Texture }));
        }
    }

    private void PadProperties(LevelDef level, PadDef pad)
    {
        N.Vector3 at = pad.Position;
        float yaw = pad.YawDegrees;
        if (Point("at", ref at))
        {
            editor.Apply("Move pad", LevelEdit.Move(level, new ThingRef(ThingKind.Pad, pad.Id), at - pad.Position));
        }

        if (Number("faces (degrees)", ref yaw, 15f))
        {
            editor.Apply("Turn pad", LevelEdit.ChangePad(level, pad.Id, p => p with { YawDegrees = yaw }));
        }

        ImGui.TextDisabled(pad.Id == LevelCheck.StartPad ? "The level begins here." : "0 faces north; more turns left.");
    }

    private void LampProperties(LevelDef level, LampDef lamp)
    {
        N.Vector3 at = lamp.Position, colour = lamp.Colour;
        float radius = lamp.Radius;
        bool breakable = lamp.Breakable;
        if (Point("at", ref at))
        {
            editor.Apply("Move lamp", LevelEdit.Move(level, new ThingRef(ThingKind.Lamp, lamp.Id), at - lamp.Position));
        }

        if (Point("colour", ref colour))
        {
            editor.Apply("Change lamp", LevelEdit.ChangeLamp(level, lamp.Id, l => l with { Colour = colour }));
        }

        if (Number("reaches (m)", ref radius, 0.5f))
        {
            editor.Apply("Change lamp", LevelEdit.ChangeLamp(level, lamp.Id, l => l with { Radius = MathF.Max(0.5f, radius) }));
        }

        if (ImGui.Checkbox("can be shot out", ref breakable))
        {
            editor.Apply("Change lamp", LevelEdit.ChangeLamp(level, lamp.Id, l => l with { Breakable = breakable }));
        }
    }

    private void Change(LevelDef level, RoomDef room, Func<RoomDef, RoomDef> change, string what) =>
        editor.Apply(what, LevelEdit.ChangeRoom(level, room.Id, change));

    /// <summary>
    /// A number box that takes effect when its plus or minus is pressed, or when typing in it is finished
    /// (Enter, Tab, or a click elsewhere): not at every key, which would try 1 on the way to 12.
    /// </summary>
    /// <remarks>
    /// Dear ImGui won't take "return true on Enter" for a number box (it stops the program with an
    /// assertion), so what is typed is kept here until the box is left.
    /// </remarks>
    private bool Number(string label, ref float value, float step = 0.1f)
    {
        uint id = ImGui.GetID(label);
        if (_typedInto == id)
        {
            value = _typed.X;
        }

        bool changed = ImGui.InputFloat(label, ref value, step, step * 10f, "%.2f");
        if (changed && !ImGui.GetIO().WantTextInput)
        {
            _typedInto = 0;
            return true;
        }

        if (changed)
        {
            _typedInto = id;
            _typed.X = value;
        }

        if (_typedInto == id && ImGui.IsItemDeactivated())
        {
            _typedInto = 0;
            return true;
        }

        return false;
    }

    private uint _typedInto;
    private N.Vector3 _typed;

    /// <summary>Three numbers on a line that take effect when typing in them is finished.</summary>
    private bool Point(string label, ref N.Vector3 value)
    {
        uint id = ImGui.GetID(label);
        if (_typedInto == id)
        {
            // What has been typed so far in one box stays while the next is typed in.
            value = _typed;
        }

        // Three numbers need more room than one.
        ImGui.SetNextItemWidth(204f);
        if (ImGui.InputFloat3(label, ref value, "%.2f"))
        {
            _typedInto = id;
            _typed = value;
        }

        if (_typedInto == id && ImGui.IsItemDeactivated())
        {
            _typedInto = 0;
            return true;
        }

        return false;
    }

    /// <summary>A drop-down of every texture. Returns the one chosen, or null if nothing was.</summary>
    private string? Texture(string label, string current)
    {
        string? chosen = null;
        if (ImGui.BeginCombo(label, current))
        {
            foreach (string name in _textures)
            {
                if (ImGui.Selectable(name, name == current) && name != current)
                {
                    chosen = name;
                }
            }

            ImGui.EndCombo();
        }

        return chosen;
    }

    private static string Word(ThingKind kind) => kind switch
    {
        ThingKind.MovingLight => "Moving light",
        ThingKind.Portal => "Join",
        ThingKind.Prop => "Crate",
        _ => kind.ToString(),
    };
}
