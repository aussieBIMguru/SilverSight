using ImGuiNET;
using SilverSight.Sim.Design;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Design;

// The properties of what stands in rooms: people, devices, things to pick up, buttons, beams and searchlights.
internal sealed partial class DesignerUi
{
    private void FigureProperties(LevelDef level, FigureDef figure)
    {
        N.Vector3 at = figure.Position;
        float yaw = figure.YawDegrees;
        if (Point("at", ref at))
        {
            editor.Apply("Move figure", LevelEdit.Move(level, new ThingRef(ThingKind.Figure, figure.Id), at - figure.Position));
        }

        if (Number("faces (degrees)", ref yaw, 15f))
        {
            editor.Apply("Turn figure", LevelEdit.ChangeFigure(level, figure.Id, f => f with { YawDegrees = yaw }));
        }

        // What they look like: any outfit, on whichever body it is made for (LOOKS.md).
        if (ImGui.BeginCombo("wears", figure.Outfit))
        {
            foreach (SilverSight.Sim.Bodies.Outfit outfit in SilverSight.Sim.Bodies.Outfit.All)
            {
                if (ImGui.Selectable(outfit.Name, outfit.Name == figure.Outfit) && outfit.Name != figure.Outfit)
                {
                    editor.Apply("Change outfit", LevelEdit.ChangeFigure(level, figure.Id, f => f with { Outfit = outfit.Name }));
                }
            }

            ImGui.EndCombo();
        }

        bool isGuard = figure.Guard is not null;
        if (ImGui.Checkbox("a guard", ref isGuard))
        {
            editor.Apply("Change figure", LevelEdit.ChangeFigure(level, figure.Id, f => f with
            {
                Guard = isGuard ? new GuardDef() : null,
                Role = isGuard ? FigureRole.None : f.Role,
                Clip = "idle",
            }));
            return;
        }

        if (figure.Guard is not GuardDef guard)
        {
            PersonProperties(level, figure);
            return;
        }

        // Changing the kind of guard changes the uniform to match; nothing else here touches what he wears.
        void Set(GuardDef changed, string what) => editor.Apply(what, LevelEdit.ChangeFigure(level, figure.Id, f => f with
        {
            Guard = changed,
            Outfit = changed.Kind == guard.Kind ? f.Outfit : changed.Kind == GuardKind.Officer ? "officer" : "guard",
        }));

        GuardKind kind = Choose("kind", guard.Kind);
        if (kind != guard.Kind)
        {
            Set(guard with { Kind = kind }, "Change guard");
        }

        CardLevel carries = Choose("carries a card", guard.Carries);
        if (carries != guard.Carries)
        {
            Set(guard with { Carries = carries }, "Change guard");
        }

        int wave = guard.Wave;
        if (ImGui.InputInt("alarm wave", ref wave))
        {
            Set(guard with { Wave = Math.Clamp(wave, 0, 2) }, "Change guard");
        }

        bool dummy = guard.Dummy;
        if (ImGui.Checkbox("sees and hears nothing", ref dummy))
        {
            Set(guard with { Dummy = dummy }, "Change guard");
        }

        string[] route = guard.Route ?? [];
        ImGui.SeparatorText("Patrol");
        ImGui.TextWrapped(route.Length == 0 ? "He stays where he is put. Use the Patrol tool and click pads." : string.Join("  >  ", route));
        if (route.Length > 0 && ImGui.Button("Clear his patrol"))
        {
            editor.Apply("Clear patrol", LevelEdit.SetPatrol(level, figure.Id, null));
        }
    }

    /// <summary>Someone who isn't a guard: a posed figure, a civilian, or a hostage and who holds them.</summary>
    private void PersonProperties(LevelDef level, FigureDef figure)
    {
        FigureRole role = Choose("role", figure.Role);
        if (role != figure.Role)
        {
            // A hostage starts held; anyone else starts standing.
            editor.Apply("Change role", LevelEdit.ChangeFigure(level, figure.Id, f => f with { Role = role, Clip = role == FigureRole.Hostage ? "held" : "idle" }));
            return;
        }

        switch (figure.Role)
        {
            case FigureRole.None:
                if (ImGui.BeginCombo("pose", figure.Clip))
                {
                    foreach (string clip in SilverSight.Sim.Bodies.Poses.Clips.Keys)
                    {
                        if (ImGui.Selectable(clip, clip == figure.Clip) && clip != figure.Clip)
                        {
                            editor.Apply("Change pose", LevelEdit.ChangeFigure(level, figure.Id, f => f with { Clip = clip }));
                        }
                    }

                    ImGui.EndCombo();
                }

                ImGui.TextDisabled("A posed figure: stands, and reacts to nothing.");
                break;

            case FigureRole.Civilian:
                ImGui.TextWrapped("Carries on until a gun is pointed their way or a shot goes off near; then cowers. Harming them is counted.");
                break;

            case FigureRole.Hostage:
                bool follows = figure.Follows;
                if (ImGui.Checkbox("follows you once freed", ref follows))
                {
                    editor.Apply("Change hostage", LevelEdit.ChangeFigure(level, figure.Id, f => f with { Follows = follows }));
                }

                ImGui.TextDisabled(figure.Follows ? "Unticked, they make for the way out alone." : "They make for the way out alone.");
                if (ImGui.BeginCombo("held by", figure.Captor ?? "nobody"))
                {
                    if (ImGui.Selectable("nobody", figure.Captor is null) && figure.Captor is not null)
                    {
                        editor.Apply("Change captor", LevelEdit.ChangeFigure(level, figure.Id, f => f with { Captor = null }));
                    }

                    foreach (FigureDef other in level.Figures)
                    {
                        if (other.Guard is not null && ImGui.Selectable(other.Id, other.Id == figure.Captor) && other.Id != figure.Captor)
                        {
                            editor.Apply("Change captor", LevelEdit.ChangeFigure(level, figure.Id, f => f with { Captor = other.Id }));
                        }
                    }

                    ImGui.EndCombo();
                }

                ImGui.TextWrapped("If the guard who holds them sees you, he turns on them and counts. Safe when they reach a room an Escape objective names.");
                break;
        }
    }

    private void DeviceProperties(LevelDef level, DeviceDef device)
    {
        void Set(Func<DeviceDef, DeviceDef> change, string what = "Change device") => editor.Apply(what, LevelEdit.ChangeDevice(level, device.Id, change));
        ImGui.TextDisabled(device.Kind.ToString());
        N.Vector3 at = device.Position;
        if (Point("at", ref at))
        {
            editor.Apply("Move device", LevelEdit.Move(level, new ThingRef(ThingKind.Device, device.Id), at - device.Position));
        }

        bool needed = device.Needed;
        if (ImGui.Checkbox("a mission needs it whole", ref needed))
        {
            Set(d => d with { Needed = needed });
        }

        switch (device.Kind)
        {
            case DeviceKind.CardReader or DeviceKind.KeyLock:
                if (device.Kind == DeviceKind.CardReader)
                {
                    CardLevel card = Choose("asks for", device.Card);
                    if (card != device.Card)
                    {
                        Set(d => d with { Card = card });
                    }
                }
                else
                {
                    string key = device.Key ?? string.Empty;
                    if (ImGui.InputText("key's name", ref key, 48, OnEnter))
                    {
                        Set(d => d with { Key = key.Trim() });
                    }
                }

                ImGui.TextWrapped(device.Door is N.Vector2 door ? $"Opens the door at {door.X:0.0}, {door.Y:0.0}." : "Opens no door yet.");
                if (ImGui.Button("Point it at the nearest door"))
                {
                    N.Vector2 here = new(device.Position.X, device.Position.Z);
                    PortalDef? nearest = level.Portals.Where(portal => portal.Door is not null)
                        .OrderBy(portal => N.Vector2.Distance((portal.A + portal.B) / 2f, here)).FirstOrDefault();
                    if (nearest is not null)
                    {
                        Set(d => d with { Door = (nearest.A + nearest.B) / 2f }, "Point at door");
                    }
                }

                break;

            case DeviceKind.Camera:
                float yaw = device.YawDegrees, sweep = device.SweepDegrees, period = device.PeriodSeconds, range = device.RangeMetres, cone = device.ConeDegrees;
                if (Number("looks (degrees)", ref yaw, 15f))
                {
                    Set(d => d with { YawDegrees = yaw });
                }

                if (Number("sweeps (degrees)", ref sweep, 10f))
                {
                    Set(d => d with { SweepDegrees = Math.Clamp(sweep, 0f, 340f) });
                }

                if (Number("there and back (s)", ref period, 1f))
                {
                    Set(d => d with { PeriodSeconds = MathF.Max(1f, period) });
                }

                if (Number("sees to (m)", ref range, 1f))
                {
                    Set(d => d with { RangeMetres = MathF.Max(1f, range) });
                }

                if (Number("view width (degrees)", ref cone, 5f))
                {
                    Set(d => d with { ConeDegrees = Math.Clamp(cone, 5f, 170f) });
                }

                break;

            case DeviceKind.Safe:
                int first = device.Combination.ElementAtOrDefault(0), second = device.Combination.ElementAtOrDefault(1), third = device.Combination.ElementAtOrDefault(2);
                bool changed = ImGui.InputInt("first number", ref first);
                changed |= ImGui.InputInt("second number", ref second);
                changed |= ImGui.InputInt("third number", ref third);
                if (changed)
                {
                    Set(d => d with { Combination = [Math.Clamp(first, 0, 39), Math.Clamp(second, 0, 39), Math.Clamp(third, 0, 39)] });
                }

                string holds = device.Holds ?? string.Empty, slip = device.Key ?? string.Empty;
                if (ImGui.InputText("holds", ref holds, 48, OnEnter))
                {
                    Set(d => d with { Holds = holds.Trim().Length == 0 ? null : holds.Trim() });
                }

                if (ImGui.InputText("combination slip's name", ref slip, 48, OnEnter))
                {
                    Set(d => d with { Key = slip.Trim().Length == 0 ? null : slip.Trim() });
                }

                break;

            case DeviceKind.PlantSpot:
                ItemKind plant = Choose("takes a", device.Plant);
                if (plant != device.Plant)
                {
                    Set(d => d with { Plant = plant });
                }

                float fuse = device.FuseSeconds;
                if (device.Plant == ItemKind.Charge && Number("fuse (s; 0 = detonator)", ref fuse, 1f))
                {
                    Set(d => d with { FuseSeconds = MathF.Max(0f, fuse) });
                }

                break;
        }

        if (device.Kind is DeviceKind.BreakerBox or DeviceKind.Generator or DeviceKind.Terminal)
        {
            ImGui.SeparatorText("Switches");
            ImGui.TextWrapped(device.Links.Length == 0 ? "Nothing yet. Use the Link tool and click what it switches." : string.Join(", ", device.Links));
        }
    }

    private void ItemProperties(LevelDef level, ItemDef item)
    {
        N.Vector3 at = item.Position;
        if (Point("at", ref at))
        {
            editor.Apply("Move item", LevelEdit.Move(level, new ThingRef(ThingKind.Item, item.Id), at - item.Position));
        }

        ItemKind kind = Choose("kind", item.Kind);
        if (kind != item.Kind)
        {
            editor.Apply("Change item", LevelEdit.ChangeItem(level, item.Id, i => i with { Kind = kind, Card = kind == ItemKind.Card ? i.Card : CardLevel.None }));
        }

        if (item.Kind == ItemKind.Card)
        {
            CardLevel card = Choose("card", item.Card);
            if (card != item.Card)
            {
                editor.Apply("Change item", LevelEdit.ChangeItem(level, item.Id, i => i with { Card = card }));
            }
        }

        if (item.Kind is ItemKind.Key or ItemKind.Code)
        {
            ImGui.TextWrapped($"A lock or a safe asks for it by its name: '{item.Id}'.");
        }
    }

    private void ButtonProperties(LevelDef level, ButtonDef button)
    {
        N.Vector3 at = button.Position;
        if (Point("at", ref at))
        {
            editor.Apply("Move button", LevelEdit.Move(level, new ThingRef(ThingKind.Button, button.Id), at - button.Position));
        }

        ButtonAction action = Choose("does", button.Action);
        if (action != button.Action)
        {
            editor.Apply("Change button", LevelEdit.ChangeButton(level, button.Id, b => b with { Action = action }));
        }
    }

    private void LaserProperties(LevelDef level, LaserDef laser)
    {
        void Set(Func<LaserDef, LaserDef> change) => editor.Apply("Change beam", LevelEdit.ChangeLaser(level, laser.Id, change));
        N.Vector3 from = laser.From, to = laser.To, travel = laser.Travel;
        if (Point("from", ref from))
        {
            Set(l => l with { From = from });
        }

        if (Point("to", ref to))
        {
            Set(l => l with { To = to });
        }

        LaserPattern pattern = Choose("pattern", laser.Pattern);
        if (pattern != laser.Pattern)
        {
            Set(l => l with { Pattern = pattern });
        }

        if (laser.Pattern == LaserPattern.Sweep && Point("travels by", ref travel))
        {
            Set(l => l with { Travel = travel });
        }

        float period = laser.PeriodSeconds, share = laser.OnShare, phase = laser.Phase;
        if (laser.Pattern != LaserPattern.Hold && Number("cycle (s)", ref period, 0.5f))
        {
            Set(l => l with { PeriodSeconds = MathF.Max(0.5f, period) });
        }

        if (laser.Pattern == LaserPattern.Switch && Number("share on (0 to 1)", ref share))
        {
            Set(l => l with { OnShare = Math.Clamp(share, 0.05f, 0.95f) });
        }

        if (laser.Pattern != LaserPattern.Hold && Number("starts at (0 to 1)", ref phase))
        {
            Set(l => l with { Phase = Math.Clamp(phase, 0f, 1f) });
        }
    }

    private void MovingLightProperties(LevelDef level, MovingLightDef light)
    {
        void Set(Func<MovingLightDef, MovingLightDef> change) => editor.Apply("Change light", LevelEdit.ChangeMovingLight(level, light.Id, change));
        N.Vector3 at = light.Position, colour = light.Colour;
        if (Point("at", ref at))
        {
            editor.Apply("Move light", LevelEdit.Move(level, new ThingRef(ThingKind.MovingLight, light.Id), at - light.Position));
        }

        MovingLightKind kind = Choose("moves", light.Kind);
        if (kind != light.Kind)
        {
            Set(l => l with { Kind = kind });
        }

        if (Point("colour", ref colour))
        {
            Set(l => l with { Colour = colour });
        }

        float range = light.Range, cone = light.ConeDegrees, yaw = light.YawDegrees, pitch = light.PitchDegrees, sweep = light.SweepDegrees, period = light.PeriodSeconds;
        if (Number("reaches (m)", ref range, 1f))
        {
            Set(l => l with { Range = MathF.Max(1f, range) });
        }

        if (Number("beam width (degrees)", ref cone, 5f))
        {
            Set(l => l with { ConeDegrees = Math.Clamp(cone, 2f, 170f) });
        }

        if (Number("heading (degrees)", ref yaw, 15f))
        {
            Set(l => l with { YawDegrees = yaw });
        }

        if (Number("tilt (down is minus)", ref pitch, 5f))
        {
            Set(l => l with { PitchDegrees = Math.Clamp(pitch, -89f, 89f) });
        }

        if (light.Kind == MovingLightKind.Sweep && Number("sweeps (degrees)", ref sweep, 10f))
        {
            Set(l => l with { SweepDegrees = Math.Clamp(sweep, 0f, 340f) });
        }

        if (Number("period (s)", ref period, 0.5f))
        {
            Set(l => l with { PeriodSeconds = MathF.Max(0.5f, period) });
        }

        bool onAlarm = light.OnAlarm, spot = light.Spotlight;
        if (ImGui.Checkbox("only while the alarm rings", ref onAlarm))
        {
            Set(l => l with { OnAlarm = onAlarm });
        }

        if (ImGui.Checkbox("a spotlight (gives you away)", ref spot))
        {
            Set(l => l with { Spotlight = spot });
        }
    }
}
