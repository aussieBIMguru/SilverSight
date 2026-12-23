using System.Numerics;
using SilverSight.Sim.Design;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Design;

/// <summary>
/// The designer's proof (R11 P6): two parts of the rig are made again from nothing by the designer's own
/// commands, in the order a person would give them (rooms, then doors, then what stands in them), and what
/// comes out is the part the builder made by hand. If the designer couldn't make something the rig has, or
/// made it differently, this is where it would show.
/// </summary>
public sealed class RigRemadeTests
{
    [Theory]
    [InlineData("wing.")]
    [InlineData("light.")]
    public void APartOfTheRig_MadeAgainByTheDesignersCommands_IsThePartTheBuilderMade(string prefix)
    {
        LevelDef rig = HalcyonRig.Build(out _, RigGuards.All);
        HashSet<string> part = PartOf(rig, prefix);
        Assert.True(part.Count >= 6, $"Only {part.Count} rooms were found for '{prefix}'.");

        // 1. Rooms: each drawn by its outline at its heights, named, then given what the properties panel sets.
        LevelDef level = LevelEdit.Empty("remade");
        foreach (RoomDef room in rig.Rooms.Where(room => part.Contains(room.Id)))
        {
            Edit drawn = LevelEdit.AddRoom(level, room.Outline, room.FloorY, room.CeilingY, room.Look);
            Assert.True(drawn.Ok, $"{room.Id}: {drawn.Problem}");
            string made = Assert.Single(drawn.Made!);
            level = Done(LevelEdit.RenameRoom(drawn.Level, made, room.Id));
            level = Done(LevelEdit.ChangeRoom(level, room.Id, r => room with { Outline = r.Outline, FloorAnchor = r.FloorAnchor, FloorY = r.FloorY }));
        }

        // 2. Doors: the joins are already there, because the rooms touch. Each door is hung on its join.
        PortalDef[] wanted = [.. rig.Portals.Where(portal => part.Contains(portal.RoomA) && part.Contains(portal.RoomB))];
        foreach (PortalDef portal in wanted.Where(portal => portal.Door is not null))
        {
            PortalDef join = Assert.Single(level.Portals, p => Key(p with { Door = null }) == Key(portal with { Door = null }));
            level = Done(LevelEdit.SetDoor(level, join.Id, portal.Door));
        }

        // 3. What stands in them, each put down by the command its tool gives.
        foreach (PadDef pad in rig.Pads.Where(pad => part.Contains(pad.Room)))
        {
            level = Done(LevelEdit.AddPad(level, pad));
        }

        foreach (PropDef prop in rig.Props.Where(prop => part.Contains(prop.Room)))
        {
            level = Done(LevelEdit.AddProp(level, prop));
        }

        foreach (LampDef lamp in rig.Lamps.Where(lamp => part.Contains(lamp.Room)))
        {
            level = Done(LevelEdit.AddLamp(level, lamp));
        }

        foreach (LaserDef laser in rig.Lasers.Where(laser => part.Contains(laser.Room)))
        {
            level = Done(LevelEdit.AddLaser(level, laser));
        }

        foreach (MovingLightDef light in rig.MovingLights.Where(light => part.Contains(light.Room)))
        {
            level = Done(LevelEdit.AddMovingLight(level, light));
        }

        foreach (ItemDef item in rig.Items.Where(item => part.Contains(item.Room)))
        {
            level = Done(LevelEdit.AddItem(level, item));
        }

        foreach (ButtonDef button in rig.Buttons.Where(button => part.Contains(button.Room)))
        {
            level = Done(LevelEdit.AddButton(level, button));
        }

        // Devices first without their links, then linked one click at a time, as the link tool does.
        DeviceDef[] devices = [.. rig.Devices.Where(device => part.Contains(device.Room))];
        foreach (DeviceDef device in devices)
        {
            level = Done(LevelEdit.AddDevice(level, device with { Links = [] }));
        }

        foreach (DeviceDef device in devices)
        {
            foreach (string link in device.Links)
            {
                level = Done(LevelEdit.ToggleLink(level, device.Id, link));
            }
        }

        // Guards stood first, then sent on their patrols, as the patrol tool does.
        FigureDef[] figures = [.. rig.Figures.Where(figure => part.Contains(figure.Room))];
        foreach (FigureDef figure in figures)
        {
            level = Done(LevelEdit.AddFigure(level, figure with { Guard = figure.Guard is null ? null : figure.Guard with { Route = null } }));
            if (figure.Guard?.Route is { Length: > 0 } route)
            {
                level = Done(LevelEdit.SetPatrol(level, figure.Id, route));
            }
        }

        // The same rooms, to the last number.
        foreach (RoomDef room in rig.Rooms.Where(room => part.Contains(room.Id)))
        {
            RoomDef remade = level.Rooms.Single(r => r.Id == room.Id);
            Assert.Equal(Corners(room), Corners(remade));
            Assert.Equal(room with { Outline = [], FloorAnchor = default, FloorY = 0f, RailEdges = [] }, remade with { Outline = [], FloorAnchor = default, FloorY = 0f, RailEdges = [] }, RoomsAlike);
        }

        // The same ways between them, with the same doors.
        Assert.Equal(wanted.Select(Key).Order(StringComparer.Ordinal), level.Portals.Select(Key).Order(StringComparer.Ordinal));

        // The same things, each in the room the builder put it in.
        Assert.Equal(rig.Pads.Where(pad => part.Contains(pad.Room)).OrderBy(pad => pad.Id), level.Pads.OrderBy(pad => pad.Id));
        Assert.Equal(rig.Props.Where(prop => part.Contains(prop.Room)).OrderBy(prop => prop.Id), level.Props.OrderBy(prop => prop.Id));
        Assert.Equal(rig.Lamps.Where(lamp => part.Contains(lamp.Room)).OrderBy(lamp => lamp.Id), level.Lamps.OrderBy(lamp => lamp.Id));
        Assert.Equal(rig.Items.Where(item => part.Contains(item.Room)).OrderBy(item => item.Id), level.Items.OrderBy(item => item.Id));
        Assert.Equal(rig.Buttons.Where(button => part.Contains(button.Room)).OrderBy(button => button.Id), level.Buttons.OrderBy(button => button.Id));
        Assert.Equal(rig.Lasers.Where(laser => part.Contains(laser.Room)).OrderBy(laser => laser.Id), level.Lasers.OrderBy(laser => laser.Id));
        Assert.Equal(
            devices.OrderBy(device => device.Id).Select(device => (device.Id, device.Room, device.Kind, device.Position, device.Card, device.Door, string.Join(",", device.Links.Order()))),
            level.Devices.OrderBy(device => device.Id).Select(device => (device.Id, device.Room, device.Kind, device.Position, device.Card, device.Door, string.Join(",", device.Links.Order()))));
        Assert.Equal(
            figures.OrderBy(figure => figure.Id).Select(figure => (figure.Id, figure.Room, figure.Position, figure.YawDegrees, figure.Guard?.Kind, string.Join(",", figure.Guard?.Route ?? []))),
            level.Figures.OrderBy(figure => figure.Id).Select(figure => (figure.Id, figure.Room, figure.Position, figure.YawDegrees, figure.Guard?.Kind, string.Join(",", figure.Guard?.Route ?? []))));

        // And it stands up as a level on its own.
        Assert.Empty(Level.Build(level).Problems);
    }

    /// <summary>
    /// The rooms of a part: those named for it, and the doorways between them (a doorway is a small room of
    /// its own, all of whose neighbours are in the part).
    /// </summary>
    private static HashSet<string> PartOf(LevelDef rig, string prefix)
    {
        HashSet<string> part = [.. rig.Rooms.Where(room => room.Id.StartsWith(prefix, StringComparison.Ordinal)).Select(room => room.Id)];
        foreach (RoomDef room in rig.Rooms)
        {
            string[] neighbours = [.. rig.Portals.Where(portal => portal.RoomA == room.Id || portal.RoomB == room.Id).Select(portal => portal.RoomA == room.Id ? portal.RoomB : portal.RoomA)];
            if (!part.Contains(room.Id) && neighbours.Length >= 2 && neighbours.All(part.Contains))
            {
                part.Add(room.Id);
            }
        }

        return part;
    }

    private static LevelDef Done(Edit edit)
    {
        Assert.True(edit.Ok, edit.Problem);
        return edit.Level;
    }

    /// <summary>A room's corners with the floor's height at each, in an order that doesn't depend on which came first.</summary>
    private static string[] Corners(RoomDef room) =>
        [.. room.Outline.Select(corner => $"{corner.X:0.000},{corner.Y:0.000} at {room.FloorY + Vector2.Dot(room.FloorGradient, corner - room.FloorAnchor):0.000}").Order(StringComparer.Ordinal)];

    private static bool RoomsAlike(RoomDef a, RoomDef b) =>
        a.Id == b.Id && a.CeilingY == b.CeilingY && a.OpenSky == b.OpenSky && a.Look == b.Look && a.Ambient == b.Ambient
        && a.FloorGradient == b.FloorGradient && a.Fog == b.Fog && a.TextureMetres == b.TextureMetres && a.LightCell == b.LightCell && a.Hum == b.Hum;

    private static string Key(PortalDef portal)
    {
        string[] pair = [portal.RoomA, portal.RoomB];
        Array.Sort(pair, StringComparer.Ordinal);
        Vector2 low = portal.A.X < portal.B.X || (portal.A.X == portal.B.X && portal.A.Y <= portal.B.Y) ? portal.A : portal.B;
        Vector2 high = low == portal.A ? portal.B : portal.A;
        return $"{pair[0]}|{pair[1]} ({low.X:0.00},{low.Y:0.00})-({high.X:0.00},{high.Y:0.00}) {portal.SillY:0.00}..{portal.HeadY:0.00} {portal.Door}";
    }
}
