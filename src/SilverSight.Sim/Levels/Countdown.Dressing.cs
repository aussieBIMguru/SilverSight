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
        (new Vector2(-Ring + 0.08f, 0f), PitSide("w")), (new Vector2(Ring - 0.08f, -3.5f), PitSide("e")),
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

    /// <summary>
    /// A junction box's alcove: how far either side of the box its fins stand, how thick they are, how
    /// far out from the wall they come, and how high. First guesses.
    /// </summary>
    public const float AlcoveHalf = 0.7f, AlcoveFin = 0.25f, AlcoveDeep = 1.3f, AlcoveHigh = 2.2f;

    /// <summary>How high a gantry's blast shield stands: over a standing man's head.</summary>
    public const float ShieldHigh = 1.95f;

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
        }

        // Blast shields (R34): steel plates you can stand behind. One where you come onto the gantry, so
        // that the first step out of the door is not into four men's fire, and one at your back while
        // you work its terminal.
        (string Room, float X0, float Z0, float X1, float Z1)[] shields = gantry switch
        {
            3 => [(w, -7.6f, -3.5f, -7.4f, -1.5f), (n, 2.8f, -5.45f, 5.2f, -5.25f)],
            2 => [(n, 7.9f, -Ring, 8.1f, -8f), (s, 3.6f, 6.9f, 6.4f, 7.1f)],
            _ => [(n, -7f, -7.9f, -4.6f, -7.7f), (w, -7.1f, 0.8f, -6.9f, 3.2f)],
        };
        for (int i = 0; i < shields.Length; i++)
        {
            b.Prop($"g{gantry}.shield.{i + 1}", shields[i].Room, new Vector3(shields[i].X0, y, shields[i].Z0), new Vector3(shields[i].X1, y + ShieldHigh, shields[i].Z1), "blast_shield", ShieldHigh);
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

        // Vests (not on Covert), each where you are bound to go when a fight is over (R34: R31 had two,
        // in the corners of two landings, and none before the second gantry): by gantry three's
        // terminal, at the foot of the east stair, at the head of the pit's, and in a ready room.
        b.Item("countdown.vest.0", Side(3, "n"), new Vector3(4f, GantryThreeY + 0.02f, -7.9f), ItemKind.Armour);
        b.Item("countdown.vest.1", EastStairFoot, new Vector3(11.75f, GantryTwoY + 0.02f, -8.4f), ItemKind.Armour);
        b.Item("countdown.vest.2", PitStairTop, new Vector3(7.5f, GantryOneY + 0.02f, 11.75f), ItemKind.Armour);

        // Rifles left about (R34): a hundred and fifty rounds is not enough for forty men, and a bot
        // that never stooped for a dead man's gun ran dry in the pit. One at the head of the pit's
        // stair, one in each ready room. One already carried is taken as its magazine.
        b.Weapon("countdown.rifle.1", PitStairTop, new Vector3(8.3f, GantryOneY + 0.02f, 12.6f), Weapons.Arsenal.KoltVarga74.Id);
        b.Weapon("countdown.rifle.2", ReadyWest, new Vector3(-15.2f, PitY + 0.02f, -1.8f), Weapons.Arsenal.KoltVarga74.Id);
        b.Weapon("countdown.rifle.3", ReadyEast, new Vector3(15.2f, PitY + 0.02f, -15.6f), Weapons.Arsenal.KoltVarga74.Id);

        // The pump room: two pumps to fight round, and pipes along the passage.
        float y1 = GantryOneY;
        b.Prop("pump.1", Pump, new Vector3(-20.5f, y1, -8.5f), new Vector3(-18.5f, y1 + 1.5f, -6f), "engine", 1.5f);
        b.Prop("pump.2", Pump, new Vector3(-17.5f, y1, -5f), new Vector3(-15.5f, y1 + 1.5f, -3f), "engine", 1.5f);
        b.Prop("pump.crate", Pump, new Vector3(-21.5f, y1, -13.3f), new Vector3(-20.3f, y1 + 1f, -12.1f), "crate_metal", 1f);
        b.Lamp("pump.lamp.1", Pump, new Vector3(-18f, y1 + Ceiling - 0.15f, -10.5f), WarnLamp, 9f);
        b.Lamp("pump.lamp.2", Pump, new Vector3(-18f, y1 + Ceiling - 0.15f, -4.5f), WorkLamp, 9f);
        b.Lamp("bypass.lamp", Bypass, new Vector3(-8.5f, y1 + 2.85f, -12.3f), WarnLamp, 8f);

        // R34: a board of gauges and hand wheels, a header tank, and pipe runs, so that it is a pump
        // room and not a room with two engines in it.
        Picture(b, "pump.gauges", Pump, new Vector3(-21.98f, y1 + 0.5f, -9.4f), new Vector3(-21.9f, y1 + 2.3f, -5.8f), "pump_gauges");
        b.Prop("pump.tank", Pump, new Vector3(-21.9f, y1, -4.4f), new Vector3(-20.6f, y1 + 2.4f, -2.3f), "fuel_tank", 2.4f);
        b.Scenery("pump.pipe.n", Pump, new Vector3(-21.9f, y1 + 1.9f, -13.75f), new Vector3(-14.1f, y1 + 2.2f, -13.45f), "pipes", 1f);
        b.Scenery("pump.pipe.e", Pump, new Vector3(-14.4f, y1 + 2.4f, -8f), new Vector3(-14.1f, y1 + 2.7f, -2.1f), "pipes", 1f);
        b.Scenery("pump.pipe.down", Pump, new Vector3(-19.7f, y1 + 1.5f, -7.4f), new Vector3(-19.4f, y1 + Ceiling, -7.1f), "pipes", 1f);
        b.Scenery("pump.pipe.down2", Pump, new Vector3(-16.7f, y1 + 1.5f, -4.2f), new Vector3(-16.4f, y1 + Ceiling, -3.9f), "pipes", 1f);

        // Each deck's number, stencilled where its stair comes down: which gantry this is, said by the place.
        Picture(b, "sign.deck.3", ControlStairFoot, new Vector3(-WellFar + 0.02f, GantryThreeY + 1f, -3.2f), new Vector3(-WellFar + 0.08f, GantryThreeY + 2.4f, -1.8f), "deck_three");
        Picture(b, "sign.deck.2", EastStairFoot, new Vector3(WellFar - 0.08f, GantryTwoY + 1f, -9.7f), new Vector3(WellFar - 0.02f, GantryTwoY + 2.4f, -8.3f), "deck_two");
        Picture(b, "sign.deck.1", WestStairFoot, new Vector3(-12.5f, GantryOneY + 1f, -10.48f), new Vector3(-11.1f, GantryOneY + 2.4f, -10.42f), "deck_one");
        Picture(b, "sign.deck.down", PitStairTop, new Vector3(8.92f, GantryOneY + 1f, 11f), new Vector3(8.98f, GantryOneY + 2.4f, 12.4f), "deck_down");

        // Corvane's door, on the stair's side and on the gantry's. Standing open, its leaf is back
        // against the wall and there is a hat on the hook beside it. Shut, it is part of the wall.
        float doorZ = CorvaneDoor.Y;
        if (corvaneSpared)
        {
            Picture(b, CorvaneLeaf, Side(1, "n"), new Vector3(-Ring + 0.02f, y1, doorZ + 0.8f), new Vector3(-Ring + 0.1f, y1 + 2.3f, doorZ + 2.2f), "hazard_door");
            Picture(b, Hat, WestStairFoot, new Vector3(-WellNear - 0.07f, y1 + 1.35f, doorZ - 1.55f), new Vector3(-WellNear - 0.02f, y1 + 2f, doorZ - 0.9f), "hat_on_hook");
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

        // The mountain, behind whoever stands on the jetty: three masses of rock round the trench's mouth.
        const float Face = TrenchX1 - 0.05f, Back = TrenchRampX1 + 0.5f, Peak = 90f, Wide = 120f;
        b.Scenery("volcano.north", Jetty, new Vector3(Back, SeaSideY - 1f, -Wide), new Vector3(Face, Peak, -TrenchHalf), "cave_rock", 8f);
        b.Scenery("volcano.south", Jetty, new Vector3(Back, SeaSideY - 1f, TrenchHalf), new Vector3(Face, Peak, Wide), "cave_rock", 8f);
        b.Scenery("volcano.over", Jetty, new Vector3(Back, SeaSideY + 4.2f, -TrenchHalf), new Vector3(Face, Peak, TrenchHalf), "cave_rock", 8f);

        // Deflectors: low walls of concrete round the pit, and steel boxes on the apron.
        (string Room, float X0, float Z0, float X1, float Z1)[] cover =
        [
            (PitSide("w"), -7f, 1.6f, -6f, 4.2f), (PitSide("e"), 6.6f, 2.2f, 7.6f, 4.6f), (PitSide("s"), -2.6f, 6.6f, 0f, 7.6f), (PitSide("n"), 1f, -7.6f, 3.6f, -6.6f),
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

            // Each is in a blast alcove: two fins of concrete out from the wall either side of it, so it
            // is shot or cut from in front and from nowhere else (R34: all four could be shot from the
            // pit's doorway, and the fight walked round).
            bool onSideWall = MathF.Abs(at.X) > MathF.Abs(at.Y) || room == Apron;
            for (int fin = -1; fin <= 1; fin += 2)
            {
                Vector3 min, max;
                if (onSideWall)
                {
                    float wall = MathF.Sign(at.X) * Ring, z = at.Y + fin * AlcoveHalf;
                    min = new Vector3(MathF.Min(wall, wall - MathF.Sign(at.X) * AlcoveDeep), PitY, MathF.Min(z, z + fin * AlcoveFin));
                    max = new Vector3(MathF.Max(wall, wall - MathF.Sign(at.X) * AlcoveDeep), PitY + AlcoveHigh, MathF.Max(z, z + fin * AlcoveFin));
                }
                else
                {
                    float wall = MathF.Sign(at.Y) * Ring, x = at.X + fin * AlcoveHalf;
                    min = new Vector3(MathF.Min(x, x + fin * AlcoveFin), PitY, MathF.Min(wall, wall - MathF.Sign(at.Y) * AlcoveDeep));
                    max = new Vector3(MathF.Max(x, x + fin * AlcoveFin), PitY + AlcoveHigh, MathF.Max(wall, wall - MathF.Sign(at.Y) * AlcoveDeep));
                }

                b.Prop($"pit.alcove.{i + 1}.{(fin < 0 ? "a" : "b")}", room, min, max, "hazard_stripes", 1f);
            }
        }

        // The ready rooms: lockers, a bench, and in the west one a vest somebody did not have time for.
        b.Prop("ready.w.lockers", ReadyWest, new Vector3(-16.5f, PitY, -4f), new Vector3(-15.9f, PitY + 1.9f, 0.5f), "metal_panel", 1.9f);
        b.Prop("ready.w.bench", ReadyWest, new Vector3(-14f, PitY, 2.6f), new Vector3(-11.5f, PitY + 0.5f, 3.2f), "wood_dark", 1f);
        b.Prop("ready.w.crate", ReadyWest, new Vector3(-13.4f, PitY, -4.3f), new Vector3(-12.4f, PitY + 1f, -3.3f), "crate_metal", 1f);
        b.Lamp("ready.w.lamp", ReadyWest, new Vector3(-13.2f, PitY + Ceiling - 0.15f, 0f), WorkLamp, 8f);
        b.Item("countdown.vest.3", ReadyWest, new Vector3(-15f, PitY + 0.02f, 3.4f), ItemKind.Armour);
        b.Prop("ready.e.lockers", ReadyEast, new Vector3(15.9f, PitY, -18f), new Vector3(16.5f, PitY + 1.9f, -13.5f), "metal_panel", 1.9f);
        b.Prop("ready.e.bench", ReadyEast, new Vector3(11.5f, PitY, -18.3f), new Vector3(14f, PitY + 0.5f, -17.7f), "wood_dark", 1f);
        b.Prop("ready.e.crate", ReadyEast, new Vector3(13.6f, PitY, -13.2f), new Vector3(14.6f, PitY + 1f, -12.2f), "crate_metal", 1f);
        b.Lamp("ready.e.lamp", ReadyEast, new Vector3(13.2f, PitY + Ceiling - 0.15f, -15.2f), WarnLamp, 8f);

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
        b.Prop("booth.glass.e", Booth, new Vector3(BoothHalf - 0.1f, PitY - 0.3f, back), new Vector3(BoothHalf - 0.02f, PitY + BoothGlass, front - 0.12f), "glass_wall", BoothGlass);

        // The telephone: red, and big enough to be seen through the glass. Its dial is a circle cut
        // by a single line (STORY: "the symbol is on the telephone").
        b.Prop(BoothPhone, Booth, new Vector3(0.45f, PitY + 0.85f, -20.8f), new Vector3(1f, PitY + 1.17f, -20.42f), "meridian_phone", 8f, 180f);
        b.Prop(BoothMic, Booth, new Vector3(-0.35f, PitY + 0.85f, -20.6f), new Vector3(-0.25f, PitY + 1.3f, -20.5f), "gun_steel", 4f, 180f);
        b.Lamp("booth.lamp", Booth, new Vector3(0f, PitY + 3.05f, -21.5f), DeskLamp, 7f, breakable: false);
        b.BareLamp("booth.fire", Booth, new Vector3(0f, BoothDropY + 1f, -21.5f), FireGlow, 7f);

        // The vestibule: the exchange's slip on a table, with the number on it.
        b.Prop("vestibule.table", Vestibule, new Vector3(BoothHalf + 2.3f, PitY, -23.4f), new Vector3(BoothHalf + 3.3f, PitY + 0.8f, -22.6f), "wood_dark", 1f);
        b.Item(Evidence, Vestibule, new Vector3(BoothHalf + 2.5f, PitY + 0.82f, -23f), ItemKind.Quest);
        b.Lamp("vestibule.lamp", Vestibule, new Vector3(BoothHalf + 2f, PitY + 2.85f, -21.7f), DeskLamp, 6f);
    }

    /// <summary>The floor of the trench at a place along it: level, down the ramp, and level again.</summary>
    public static float TrenchFloorAt(float x) =>
        x <= TrenchRampX0 ? PitY : x >= TrenchRampX1 ? SeaSideY : PitY + (SeaSideY - PitY) * (x - TrenchRampX0) / (TrenchRampX1 - TrenchRampX0);

    /// <summary>What a piece of the roof does to whoever it lands on. A first guess: a third of a life.</summary>
    public const float RoofDamage = 35f;

    // The pieces of roof that come down in the trench as you run it (R34: "as the roof comes in"):
    // where each lands (west, north, east, south, in plan), how high it stands, how it is turned, and
    // how far short of it you are when it lets go. They land on alternate sides, so the run weaves.
    private static readonly (float X0, float Z0, float X1, float Z1, float High, float Yaw, float FromX)[] Roof =
    [
        (11.8f, -2.7f, 13.3f, 0.9f, 1.7f, 8f, 15f),
        (22.4f, -0.3f, 24f, 2.6f, 1.5f, -14f, 16.5f),
        (30f, -2.6f, 31.7f, 0.5f, 1.6f, 11f, 23.5f),
        (37f, -0.7f, 38.5f, 2.6f, 1.4f, -9f, 30.5f),
        (43.5f, -2.6f, 45f, 0.3f, 1.6f, 16f, 37.5f),
        (51.9f, -0.5f, 53.2f, 2.6f, 1.3f, -12f, 45.5f),
    ];

    /// <summary>The id of a piece of the trench's roof that comes down, counted from the pit.</summary>
    public static string RoofPiece(int piece) => $"trench.roof.{piece}";

    /// <summary>The trench's falls: each lets go when you are first within a few metres short of it, once Varrick is gone.</summary>
    public static IReadOnlyList<FallDef> TrenchFalls { get; } =
    [
        .. Roof.Select((piece, i) => new FallDef(RoofPiece(i + 1), [piece.FromX, -TrenchHalf, piece.FromX + 7f, TrenchHalf])
        {
            After = "varrick", Damage = RoofDamage, DropMetres = piece.X0 > TrenchRampX1 ? 4.7f : 4.1f,
            Message = i == 0 ? "THE ROOF IS COMING IN" : string.Empty,
        }),
    ];

    /// <summary>The trench's lamps, its ribs and embers, the roof that comes down, and the boat.</summary>
    private static void DressTrench(LevelBuilder b)
    {
        for (int i = 0; i < Roof.Length; i++)
        {
            (float x0, float z0, float x1, float z1, float high, float yaw, _) = Roof[i];
            float floor = MathF.Min(TrenchFloorAt(x0), TrenchFloorAt(x1));
            string room = x0 >= TrenchRampX1 ? Trench[2] : x1 > TrenchRampX0 ? Trench[1] : Trench[0];
            b.Prop(RoofPiece(i + 1), room, new Vector3(x0, floor - 0.05f, z0), new Vector3(x1, floor + high, z1), "trench_rubble", 1.6f, yaw);
        }

        // Ribs: a concrete frame every six metres, which is what makes it a duct and not a corridor;
        // and embers along the foot of the walls, where the last test firing left them.
        int rib = 0;
        for (float x = 14f; x < TrenchX1 - 1f; x += 6f)
        {
            string room = x >= TrenchRampX1 ? Trench[2] : x >= TrenchRampX0 ? Trench[1] : Trench[0];
            float floor = TrenchFloorAt(x), top = (x >= TrenchRampX1 ? SeaSideY + 4.2f : PitY + 3.6f) - 0.02f;
            rib++;
            b.Scenery($"trench.rib.{rib}.n", room, new Vector3(x, floor - 0.4f, -TrenchHalf), new Vector3(x + 0.5f, top, -TrenchHalf + 0.3f), "concrete_wall", 1.8f);
            b.Scenery($"trench.rib.{rib}.s", room, new Vector3(x, floor - 0.4f, TrenchHalf - 0.3f), new Vector3(x + 0.5f, top, TrenchHalf), "concrete_wall", 1.8f);
            b.Scenery($"trench.rib.{rib}.top", room, new Vector3(x, top - 0.35f, -TrenchHalf + 0.3f), new Vector3(x + 0.5f, top, TrenchHalf - 0.3f), "concrete_wall", 1.8f);
            if (rib % 2 == 0)
            {
                b.BareLamp($"trench.ember.{rib}", room, new Vector3(x + 0.25f, floor + 0.3f, rib % 4 == 0 ? -TrenchHalf + 0.5f : TrenchHalf - 0.5f), FireGlow, 5f);
            }
        }

        b.Lamp("trench.lamp.1", Trench[0], new Vector3(18f, PitY + 3.45f, 0f), WarnLamp, 12f);
        b.Lamp("trench.lamp.2", Trench[1], new Vector3(36f, PitY + 3.45f, 0f), FireGlow, 12f);
        b.Lamp("trench.lamp.3", Trench[2], new Vector3(52f, SeaSideY + 4.05f, 0f), WarnLamp, 12f);
        b.Prop("trench.block.1", Trench[0], new Vector3(16.5f, PitY, -TrenchHalf), new Vector3(17.7f, PitY + 1.2f, -0.8f), "concrete_wall", 1.2f);
        b.Prop("trench.block.2", Trench[2], new Vector3(49f, SeaSideY, 0.8f), new Vector3(50.2f, SeaSideY + 1.2f, TrenchHalf), "concrete_wall", 1.2f);
        b.Prop("jetty.bollard.1", Jetty, new Vector3(68.6f, SeaSideY, -2.7f), new Vector3(69f, SeaSideY + 0.6f, -2.3f), "gun_black", 1f);
        b.Prop("jetty.bollard.2", Jetty, new Vector3(68.6f, SeaSideY, 2.3f), new Vector3(69f, SeaSideY + 0.6f, 2.7f), "gun_black", 1f);

        // The boat: the room is her deck; her wheelhouse is forward and her hull is below the rail.
        b.Prop("boat.house", Boat, new Vector3(74.2f, SeaSideY, -1.3f), new Vector3(76.4f, SeaSideY + 1.9f, 1.3f), "ship_house", 1.9f);
        b.Scenery("boat.hull", Boat, new Vector3(70f, SeaSideY - 0.9f, -TrenchHalf - 0.15f), new Vector3(77.2f, SeaSideY - 0.02f, TrenchHalf + 0.15f), "ship_hull", 2f);
    }
}
