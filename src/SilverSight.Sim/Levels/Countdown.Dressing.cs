using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What stands in the silo: the launch desks and the count on every wall, the terminals, cover on the
// gantries, the fuel on gantry two, the pit's deflectors and junction boxes, the booth's floor and glass,
// the lamps, and Corvane's door.
public static partial class Countdown
{
    /// <summary>The launch terminal on a gantry, by id: 3 is guidance, 2 is fuel, 1 is the clamps.</summary>
    public static string Terminal(int gantry) => $"countdown.terminal.{gantry}";

    /// <summary>Where each launch terminal is, in plan.</summary>
    public static Vector2 TerminalAt(int gantry) => gantry switch
    {
        3 => new Vector2(4f, -Ring + 0.08f),
        2 => new Vector2(6f, Ring - 0.08f),
        _ => new Vector2(-Ring + 0.08f, 2f),
    };

    /// <summary>The terminal in the computer hall that wipes the launch computers, and where it is.</summary>
    public const string WipeTerminal = "countdown.wipe";

    /// <inheritdoc cref="WipeTerminal"/>
    public static Vector2 WipeAt => new(25.92f, -11f);

    /// <summary>The four junction boxes round the pit that work the booth's shutters.</summary>
    public static IReadOnlyList<string> Boxes { get; } = ["countdown.box.1", "countdown.box.2", "countdown.box.3", "countdown.box.4"];

    /// <summary>Where each junction box is, in plan, and the room it is in.</summary>
    public static IReadOnlyList<(Vector2 At, string Room)> BoxesAt { get; } =
    [
        (new Vector2(-Ring + 0.08f, 0f), PitSide("w")), (new Vector2(Ring - 0.08f, 3.5f), PitSide("e")),
        (new Vector2(3f, Ring - 0.08f), PitSide("s")), (new Vector2(-Ring + 0.08f, -15f), Apron),
    ];

    /// <summary>The booth's floor, and what stands on it: all of it goes when the floor does.</summary>
    public const string BoothFloor = "booth.floor", BoothDesk = "booth.desk", BoothPhone = "booth.phone", BoothMic = "booth.mic", BoothGlassId = "booth.glass";

    /// <summary>The story's evidence: the number he dialled, on the exchange slip in the booth's vestibule.</summary>
    public const string Evidence = "countdown.number";

    /// <summary>The hat on the hook, and the door's leaf, at the foot of the west stair.</summary>
    public const string Hat = "corvane.hat", CorvaneLeaf = "corvane.leaf";

    /// <summary>Seconds of holding Use to work a launch terminal, and to wipe the launch computers. First guesses.</summary>
    public const float TerminalSeconds = 5f, WipeSeconds = 20f;

    /// <summary>How high off its floor a terminal or a junction box is.</summary>
    private const float HandY = 1.3f;

    /// <summary>A picture on a wall: a thin box set about, so that its texture is fitted to its face once.</summary>
    private static void Picture(LevelBuilder b, string id, string room, Vector3 min, Vector3 max, string texture) =>
        b.Scenery(id, room, min, max, texture, 8f, 180f);

    private static void Dress(LevelBuilder b, bool corvaneSpared)
    {
        DressTop(b);
        for (int gantry = 3; gantry >= 1; gantry--)
        {
            DressRing(b, gantry);
        }

        DressStairs(b, corvaneSpared);
        DressPit(b);
        DressTrench(b);
    }

    /// <summary>The control room's desks and clocks, the lift's lamp, and the computer hall's rows of tape drives.</summary>
    private static void DressTop(LevelBuilder b)
    {
        float y = ControlY;
        (float X0, float Z0)[] desks = [(-7f, -9f), (2f, -9f), (-7f, -12.5f), (2f, -12.5f)];
        for (int i = 0; i < desks.Length; i++)
        {
            b.Prop($"control.desk.{i + 1}", Control, new Vector3(desks[i].X0, y, desks[i].Z0), new Vector3(desks[i].X0 + 5f, y + 1f, desks[i].Z0 + 0.8f), "launch_desk", 1f);
        }

        Picture(b, "control.clock.e", Control, new Vector3(3.5f, y + 1.6f, -16.98f), new Vector3(6.5f, y + 3.1f, -16.9f), "launch_clock");
        Picture(b, "control.clock.w", Control, new Vector3(-6.5f, y + 1.6f, -16.98f), new Vector3(-3.5f, y + 3.1f, -16.9f), "launch_clock");
        b.Lamp("control.lamp.w", Control, new Vector3(-5f, y + Ceiling - 0.15f, -11f), DeskLamp, 11f);
        b.Lamp("control.lamp.e", Control, new Vector3(5f, y + Ceiling - 0.15f, -11f), DeskLamp, 11f);
        b.Lamp("lift.lamp", Lift, new Vector3(0f, y + 2.5f, -18.8f), WorkLamp, 5f, breakable: false);

        // The computer hall: three rows of tape drives either side of one aisle, and the terminal at its end.
        for (int row = 0; row < 3; row++)
        {
            float x = 13.5f + row * 4f;
            b.Prop($"hall.drives.n{row + 1}", Hall, new Vector3(x, y, -16.6f), new Vector3(x + 1f, y + 2.2f, -12.4f), "tape_drive", 2.2f);
            b.Prop($"hall.drives.s{row + 1}", Hall, new Vector3(x, y, -9.6f), new Vector3(x + 1f, y + 2.2f, -5.4f), "tape_drive", 2.2f);
        }

        b.Prop("hall.desk", Hall, new Vector3(25.45f, y, -11.8f), new Vector3(26f, y + 0.95f, -10.2f), "launch_desk", 1f);
        b.Device(new DeviceDef
        {
            Id = WipeTerminal, Room = Hall, Position = new Vector3(WipeAt.X, y + HandY, WipeAt.Y), Kind = DeviceKind.Recorder, UseSeconds = WipeSeconds,
            Says = new DeviceWords("WIPE THE LAUNCH COMPUTERS", "COMPUTERS WIPED", "THE LAUNCH COMPUTERS ARE WIPED: THERE WILL BE NO SECOND MISSILE"),
        });
        b.Lamp("hall.lamp.w", Hall, new Vector3(15.5f, y + Ceiling - 0.15f, -11f), DeskLamp, 10f);
        b.Lamp("hall.lamp.e", Hall, new Vector3(22.5f, y + Ceiling - 0.15f, -11f), DeskLamp, 10f);
    }

    /// <summary>
    /// A gantry: its terminal on a desk, cabinets along the outside wall and crates along the rail to
    /// fight from, a count on the wall, lamps, and what holds the missile at that height.
    /// </summary>
    private static void DressRing(LevelBuilder b, int gantry)
    {
        float y = GantryY(gantry);
        string n = Side(gantry, "n"), s = Side(gantry, "s"), w = Side(gantry, "w"), e = Side(gantry, "e");

        // The terminal: steel-cased, on the wall over a desk.
        Vector2 at = TerminalAt(gantry);
        (string room, Vector3 deskMin, Vector3 deskMax, string prompt, string done, string message) = gantry switch
        {
            3 => (n, new Vector3(3.2f, y, -Ring), new Vector3(4.8f, y + 0.95f, -Ring + 0.45f), "SHUT DOWN GUIDANCE", "GUIDANCE IS DOWN", "GUIDANCE IS SHUT DOWN"),
            2 => (s, new Vector3(5.2f, y, Ring - 0.45f), new Vector3(6.8f, y + 0.95f, Ring), "SHUT OFF THE FUEL", "THE FUEL IS OFF", "THE FUEL IS SHUT OFF"),
            _ => (w, new Vector3(-Ring, y, 1.2f), new Vector3(-Ring + 0.45f, y + 0.95f, 2.8f), "LOCK THE CLAMPS", "THE CLAMPS ARE LOCKED", "THE CLAMPS ARE LOCKED: THE MISSILE STAYS"),
        };
        b.Prop($"g{gantry}.desk", room, deskMin, deskMax, "launch_desk", 1f);
        b.Device(new DeviceDef
        {
            Id = Terminal(gantry), Room = room, Position = new Vector3(at.X, y + HandY, at.Y), Kind = DeviceKind.Recorder, UseSeconds = TerminalSeconds,
            Armoured = true, Says = new DeviceWords(prompt, done, message),
        });

        // Cabinets along the outside walls, clear of every door, gate and desk.
        float westZ = gantry == 3 ? 1.5f : -3.5f;
        b.Prop($"g{gantry}.cabinet.n", n, new Vector3(-3f, y, -Ring), new Vector3(-1f, y + 1.3f, -Ring + 0.8f), "metal_panel", 1.3f);
        b.Prop($"g{gantry}.cabinet.e", e, new Vector3(Ring - 0.8f, y, -3f), new Vector3(Ring, y + 1.3f, -1f), "metal_panel", 1.3f);
        b.Prop($"g{gantry}.cabinet.s1", s, new Vector3(-2f, y, Ring - 0.8f), new Vector3(0f, y + 1.3f, Ring), "metal_panel", 1.3f);
        b.Prop($"g{gantry}.cabinet.s2", s, new Vector3(2.6f, y, Ring - 0.8f), new Vector3(4.6f, y + 1.3f, Ring), "metal_panel", 1.3f);
        b.Prop($"g{gantry}.cabinet.w", w, new Vector3(-Ring, y, westZ), new Vector3(-Ring + 0.8f, y + 1.3f, westZ + 2f), "metal_panel", 1.3f);

        // Along the rail: steel boxes, and on gantry two the fuel.
        (string Room, float X, float Z)[] rail =
        [
            (n, 1f, -Core - 0.55f), (n, -5.6f, -Core - 0.55f), (e, Core + 0.55f, 0.5f), (s, -4.5f, Core + 0.55f), (s, 1.5f, Core + 0.55f), (w, -Core - 0.55f, 0f),
        ];
        for (int i = 0; i < rail.Length; i++)
        {
            Vector3 foot = new(rail[i].X, y, rail[i].Z);
            if (gantry == 2 && i % 2 == 0)
            {
                b.Drum($"g2.drum.{i + 1}", rail[i].Room, foot);
            }
            else
            {
                b.Prop($"g{gantry}.box.{i + 1}", rail[i].Room, foot - new Vector3(0.45f, 0f, 0.45f), foot + new Vector3(0.45f, 1.05f, 0.45f), "crate_metal", 0.9f);
            }
        }

        if (gantry == 2)
        {
            // The tanks: against the north wall, and not to be shot at.
            b.Prop("g2.tank.1", n, new Vector3(1.6f, y, -Ring), new Vector3(4.2f, y + 2.6f, -Ring + 1.1f), "fuel_tank", 2.6f);
            b.Prop("g2.tank.2", n, new Vector3(4.6f, y, -Ring), new Vector3(7.2f, y + 2.6f, -Ring + 1.1f), "fuel_tank", 2.6f);
            b.Drum("g2.drum.tank", n, new Vector3(0.9f, y, -Ring + 0.6f));
            b.Scenery("g2.hose.1", ShaftOf(2), new Vector3(-Core, y + 1f, 1f), new Vector3(-MissileHalf, y + 1.3f, 1.3f), "pipes", 1f);
            b.Scenery("g2.hose.2", ShaftOf(2), new Vector3(1f, y + 1.6f, -Core), new Vector3(1.3f, y + 1.9f, -MissileHalf), "pipes", 1f);
        }
        else if (gantry == 1)
        {
            // The clamps: four arms from the silo's wall to the missile.
            b.Scenery("g1.clamp.e", ShaftOf(1), new Vector3(MissileHalf, y + 0.4f, -0.35f), new Vector3(Core, y + 1f, 0.35f), "crane_steel", 1f);
            b.Scenery("g1.clamp.w", ShaftOf(1), new Vector3(-Core, y + 0.4f, -0.35f), new Vector3(-MissileHalf, y + 1f, 0.35f), "crane_steel", 1f);
            b.Scenery("g1.clamp.n", ShaftOf(1), new Vector3(-0.35f, y + 0.4f, -Core), new Vector3(0.35f, y + 1f, -MissileHalf), "crane_steel", 1f);
            b.Scenery("g1.clamp.s", ShaftOf(1), new Vector3(-0.35f, y + 0.4f, MissileHalf), new Vector3(0.35f, y + 1f, Core), "crane_steel", 1f);
        }
        else
        {
            b.Scenery("g3.umbilical", ShaftOf(3), new Vector3(-0.2f, y + 1.6f, MissileHalf - 0.3f), new Vector3(0.2f, y + 1.9f, Core), "pipes", 1f);
        }

        // The count, on the wall you face as you come onto the gantry.
        if (gantry == 1)
        {
            Picture(b, "g1.clock", e, new Vector3(Ring - 0.08f, y + 1.6f, 1.2f), new Vector3(Ring - 0.02f, y + 3.1f, 4.2f), "launch_clock");
        }
        else
        {
            float z = gantry == 3 ? Ring - 0.08f : -Ring + 0.02f;
            Picture(b, $"g{gantry}.clock", gantry == 3 ? s : n, new Vector3(-8f, y + 1.6f, z), new Vector3(-5f, y + 3.1f, z + 0.06f), "launch_clock");
        }

        float lampY = y + Ceiling - 0.15f;
        b.Lamp($"g{gantry}.lamp.n", n, new Vector3(0f, lampY, -7.25f), WorkLamp, 11f);
        b.Lamp($"g{gantry}.lamp.s", s, new Vector3(0f, lampY, 7.25f), WorkLamp, 11f);
        b.Lamp($"g{gantry}.lamp.w", w, new Vector3(-7.25f, lampY, 0f), WarnLamp, 10f);
        b.Lamp($"g{gantry}.lamp.e", e, new Vector3(7.25f, lampY, 0f), WarnLamp, 10f);

        // A floodlight on the missile at this height: no fitting, it is the gantry's own.
        b.BareLamp($"g{gantry}.flood", ShaftOf(gantry), new Vector3(3.6f, y + 2.4f, 3.6f), WorkLamp, 14f);
    }

    /// <summary>The landings' lamps, two vests, the pump room's machinery, and Corvane's door with or without its hat.</summary>
    private static void DressStairs(LevelBuilder b, bool corvaneSpared)
    {
        (string Room, float X, float Y, float Z)[] landings =
        [
            (ControlStairTop, -11.75f, ControlY, -14.5f), (ControlStairFoot, -11.75f, GantryThreeY, -2.5f), (EastStairTop, 11.75f, GantryThreeY, 3f),
            (EastStairFoot, 11.75f, GantryTwoY, -9f), (WestStairTop, -11.75f, GantryTwoY, 3f), (WestStairFoot, -11.75f, GantryOneY, -9f),
            (PitStairTop, 7.5f, GantryOneY, 11.75f), (PitStairFoot, -7.5f, PitY, 11.75f),
        ];
        foreach ((string room, float x, float y, float z) in landings)
        {
            b.Lamp(room + ".lamp", room, new Vector3(x, y + Ceiling - 0.15f, z), WorkLamp, 7f);
        }

        b.Item("countdown.vest.1", EastStairFoot, new Vector3(12.9f, GantryTwoY + 0.3f, -10f), ItemKind.Armour);
        b.Item("countdown.vest.2", PitStairTop, new Vector3(8.4f, GantryOneY + 0.3f, 12.9f), ItemKind.Armour);

        // The pump room: two pumps to fight round, and pipes along the passage.
        float y1 = GantryOneY;
        b.Prop("pump.1", Pump, new Vector3(-20.5f, y1, -8.5f), new Vector3(-18.5f, y1 + 1.5f, -6f), "engine", 1.5f);
        b.Prop("pump.2", Pump, new Vector3(-17.5f, y1, -5f), new Vector3(-15.5f, y1 + 1.5f, -3f), "engine", 1.5f);
        b.Prop("pump.crate", Pump, new Vector3(-21.5f, y1, -13.3f), new Vector3(-20.3f, y1 + 1f, -12.1f), "crate_metal", 1f);
        b.Lamp("pump.lamp.1", Pump, new Vector3(-18f, y1 + Ceiling - 0.15f, -10.5f), WarnLamp, 9f);
        b.Lamp("pump.lamp.2", Pump, new Vector3(-18f, y1 + Ceiling - 0.15f, -4.5f), WorkLamp, 9f);
        b.Lamp("bypass.lamp", Bypass, new Vector3(-8.5f, y1 + 2.85f, -12.3f), WarnLamp, 8f);

        // Corvane's door, on the stair's side and on the gantry's. Standing open, its leaf is back
        // against the wall and there is a hat on the hook beside it. Shut, it is part of the wall.
        float doorZ = CorvaneDoor.Y;
        if (corvaneSpared)
        {
            Picture(b, CorvaneLeaf, Side(1, "n"), new Vector3(-Ring + 0.02f, y1, doorZ + 0.8f), new Vector3(-Ring + 0.1f, y1 + 2.3f, doorZ + 2.2f), "hazard_door");
            Picture(b, Hat, WestStairFoot, new Vector3(-WellNear - 0.07f, y1 + 1.5f, doorZ - 1.35f), new Vector3(-WellNear - 0.02f, y1 + 1.9f, doorZ - 0.95f), "hat_on_hook");
        }
        else
        {
            Picture(b, CorvaneLeaf, WestStairFoot, new Vector3(-WellNear - 0.1f, y1, doorZ - 0.7f), new Vector3(-WellNear - 0.02f, y1 + 2.3f, doorZ + 0.7f), "hazard_door");
            Picture(b, CorvaneLeaf + ".far", Side(1, "n"), new Vector3(-Ring + 0.02f, y1, doorZ - 0.7f), new Vector3(-Ring + 0.1f, y1 + 2.3f, doorZ + 0.7f), "hazard_door");
        }
    }

    /// <summary>
    /// The pit: the launch table under the missile, deflectors to fight from, the four junction boxes,
    /// the booth's floor over its drop with his desk and telephone on it, and the glass in front.
    /// </summary>
    private static void DressPit(LevelBuilder b)
    {
        // The launch table: four legs and a ring, with the missile standing on it.
        int leg = 0;
        foreach ((float x, float z) in new[] { (-2.5f, -2.5f), (1.9f, -2.5f), (-2.5f, 1.9f), (1.9f, 1.9f) })
        {
            b.Prop($"table.leg.{++leg}", PitShaft, new Vector3(x, PitY, z), new Vector3(x + 0.6f, 2.4f, z + 0.6f), "metal_panel", 1.2f);
        }

        b.Prop("table.ring", PitShaft, new Vector3(-2.7f, 2.4f, -2.7f), new Vector3(2.7f, MissileFoot, 2.7f), "hazard_stripes", 1f);

        // Deflectors: low walls of concrete round the pit, and steel boxes on the apron.
        (string Room, float X0, float Z0, float X1, float Z1)[] cover =
        [
            (PitSide("w"), -7.6f, 1.6f, -6.6f, 4.2f), (PitSide("e"), 6.6f, -4.6f, 7.6f, -2.2f), (PitSide("s"), -2.6f, 6.6f, 0f, 7.6f), (PitSide("n"), 1f, -7.6f, 3.6f, -6.6f),
            (Apron, -6.6f, -13.5f, -4f, -12.5f), (Apron, 4f, -13.5f, 6.6f, -12.5f),
        ];
        for (int i = 0; i < cover.Length; i++)
        {
            b.Prop($"pit.deflector.{i + 1}", cover[i].Room, new Vector3(cover[i].X0, PitY, cover[i].Z0), new Vector3(cover[i].X1, PitY + 1.25f, cover[i].Z1), "concrete_wall", 1.25f);
        }

        b.Prop("pit.crates", Apron, new Vector3(-1.2f, PitY, -16.6f), new Vector3(1.2f, PitY + 1.1f, -15.6f), "crate_metal", 1.1f);

        for (int i = 0; i < Boxes.Count; i++)
        {
            (Vector2 at, string room) = BoxesAt[i];
            b.Device(new DeviceDef { Id = Boxes[i], Room = room, Position = new Vector3(at.X, PitY + HandY, at.Y), Kind = DeviceKind.BreakerBox });
        }

        float lampY = PitY + PitCeiling - 0.15f;
        b.Lamp("pit.lamp.n", PitSide("n"), new Vector3(-4f, lampY, -7.25f), WarnLamp, 13f);
        b.Lamp("pit.lamp.s", PitSide("s"), new Vector3(4f, lampY, 7.25f), WarnLamp, 13f);
        b.Lamp("pit.lamp.w", PitSide("w"), new Vector3(-7.25f, lampY, -2f), WorkLamp, 13f);
        b.Lamp("pit.lamp.e", PitSide("e"), new Vector3(7.25f, lampY, 2f), WorkLamp, 13f);
        b.Lamp("apron.lamp.w", Apron, new Vector3(-5f, lampY, -14.5f), WorkLamp, 13f);
        b.Lamp("apron.lamp.e", Apron, new Vector3(5f, lampY, -14.5f), WorkLamp, 13f);
        b.BareLamp("pit.flood", PitShaft, new Vector3(3.8f, 5f, -3.8f), WorkLamp, 16f);
        Picture(b, "pit.clock", Apron, new Vector3(-8.6f, PitY + 3.6f, -19.48f), new Vector3(-5.6f, PitY + 5.1f, -19.42f), "launch_clock");

        // The booth. Its floor is a slab over a drop with the mountain's fire at the bottom; the glass
        // is a thing in itself, so that nothing goes through it.
        float back = BoothZ0, front = -19.5f;
        b.Prop(BoothFloor, Booth, new Vector3(-BoothHalf, PitY - 0.3f, back), new Vector3(BoothHalf, PitY, front - 0.12f), "floor_tiles", 2f, 180f);
        b.Prop(BoothGlassId, Booth, new Vector3(-BoothHalf, PitY - 0.3f, front - 0.1f), new Vector3(BoothHalf, PitY + BoothGlass, front - 0.02f), "glass_wall", BoothGlass);
        b.Prop(BoothDesk, Booth, new Vector3(-1.4f, PitY, -21f), new Vector3(1.4f, PitY + 0.85f, -20.3f), "wood_polished", 4f, 180f);
        b.Prop(BoothPhone, Booth, new Vector3(0.5f, PitY + 0.85f, -20.85f), new Vector3(0.9f, PitY + 1f, -20.55f), "gun_black", 4f, 180f);
        b.Prop(BoothMic, Booth, new Vector3(-0.35f, PitY + 0.85f, -20.6f), new Vector3(-0.25f, PitY + 1.3f, -20.5f), "gun_steel", 4f, 180f);
        b.Lamp("booth.lamp", Booth, new Vector3(0f, PitY + 3.05f, -21.5f), DeskLamp, 7f, breakable: false);
        b.BareLamp("booth.fire", Booth, new Vector3(0f, BoothDropY + 1f, -21.5f), FireGlow, 7f);

        // The vestibule: the exchange's slip on a table, with the number on it.
        b.Prop("vestibule.table", Vestibule, new Vector3(BoothHalf + 2.3f, PitY, -23.4f), new Vector3(BoothHalf + 3.3f, PitY + 0.8f, -22.6f), "wood_dark", 1f);
        b.Item(Evidence, Vestibule, new Vector3(BoothHalf + 2.5f, PitY + 0.95f, -23f), ItemKind.Quest);
        b.Lamp("vestibule.lamp", Vestibule, new Vector3(BoothHalf + 2f, PitY + 2.85f, -21.7f), DeskLamp, 6f);
    }

    /// <summary>The trench's lamps, and the boat.</summary>
    private static void DressTrench(LevelBuilder b)
    {
        b.Lamp("trench.lamp.1", Trench[0], new Vector3(18f, PitY + 3.45f, 0f), WarnLamp, 12f);
        b.Lamp("trench.lamp.2", Trench[1], new Vector3(36f, PitY + 3.45f, 0f), FireGlow, 12f);
        b.Lamp("trench.lamp.3", Trench[2], new Vector3(52f, SeaSideY + 4.05f, 0f), WarnLamp, 12f);
        b.Prop("trench.block.1", Trench[0], new Vector3(19f, PitY, -TrenchHalf), new Vector3(20.2f, PitY + 1.2f, -0.8f), "concrete_wall", 1.2f);
        b.Prop("trench.block.2", Trench[2], new Vector3(49f, SeaSideY, 0.8f), new Vector3(50.2f, SeaSideY + 1.2f, TrenchHalf), "concrete_wall", 1.2f);
        b.Prop("jetty.bollard.1", Jetty, new Vector3(68.6f, SeaSideY, -2.7f), new Vector3(69f, SeaSideY + 0.6f, -2.3f), "gun_black", 1f);
        b.Prop("jetty.bollard.2", Jetty, new Vector3(68.6f, SeaSideY, 2.3f), new Vector3(69f, SeaSideY + 0.6f, 2.7f), "gun_black", 1f);

        // The boat: the room is her deck; her wheelhouse is forward and her hull is below the rail.
        b.Prop("boat.house", Boat, new Vector3(74.2f, SeaSideY, -1.3f), new Vector3(76.4f, SeaSideY + 1.9f, 1.3f), "ship_house", 1.9f);
        b.Scenery("boat.hull", Boat, new Vector3(70f, SeaSideY - 0.9f, -TrenchHalf - 0.15f), new Vector3(77.2f, SeaSideY - 0.02f, TrenchHalf + 0.15f), "ship_hull", 2f);
    }
}
