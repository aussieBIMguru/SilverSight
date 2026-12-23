using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The headquarters: two floors, the only building in the camp with an upstairs.
public static partial class Barracks
{
    /// <summary>
    /// The headquarters, on two floors. Below: a hall behind the front door, the duty room, a strong room
    /// (which holds the safe's alarm box and nothing else worth having), a corridor, a back room with the
    /// side door, and the stair. Above: a corridor, the commandant's office with the safe, and the room he
    /// sleeps in.
    /// </summary>
    private static void BuildHeadquarters(Site s)
    {
        LevelBuilder b = s.Builder;
        s.Yard.Solid("headquarters", 96f - Wall, 54f - Wall, 120f + Wall, 72f + Wall, "concrete_wall");
        s.Roof("headquarters.upper", 96f - Wall, 54f - Wall, 120f + Wall, 72f + Wall, WallTop, UpperY + Ceiling + 0.3f, "concrete_wall");
        s.Roof("headquarters.roof", 96f - 0.8f, 54f - 0.8f, 120f + 0.8f, 72f + 0.8f, UpperY + Ceiling + 0.3f, UpperY + Ceiling + 0.5f, "snow");

        RoomDef Dim(RoomDef room) => room with { Ambient = new Vector3(0.07f, 0.07f, 0.08f) };
        string hall = b.Box("hq.hall", 96f, 60f, 104f, 66f, 0f, Ceiling, Office, Dim);
        string duty = b.Box("hq.duty", 96f, 54f, 104f, 59.7f, 0f, Ceiling, Office, Dim);
        string strong = b.Box("hq.strong", 96f, 66.3f, 104f, 72f, 0f, Ceiling, Shed, Dim);
        string corridor = b.Box("hq.corridor", 104.3f, 54f, 108f, 72f, 0f, Ceiling, Office, Dim);
        string back = b.Box("hq.back", 108.3f, 66f, 120f, 72f, 0f, Ceiling, Office, Dim);
        string foot = b.Box("hq.stair.foot", 108.3f, 54f, 111.3f, 57f, 0f, Ceiling, Office, Dim);

        s.Door(hall, 96f - Wall / 2f, 63f, 1.4f, Wooden);
        s.Door(back, 114f, 72f + Wall / 2f, 1.1f, Locked);

        b.Doorway(hall, duty, new Vector2(100f, 59.85f), 1.1f, 2.1f, Frame, Wooden);
        b.Doorway(hall, strong, new Vector2(100f, 66.15f), 1.1f, 2.1f, Frame, Metal);
        b.Doorway(hall, corridor, new Vector2(104.15f, 63f), 1.3f, 2.1f, Frame);
        b.Doorway(corridor, back, new Vector2(108.15f, 69f), 1.1f, 2.1f, Frame, Wooden);
        b.Doorway(corridor, foot, new Vector2(108.15f, 55.5f), 1.2f, 2.1f, Frame);

        // The stair: sixteen risers south from its foot, up to a landing on the upper floor.
        IReadOnlyList<string> steps = b.Steps(
            "hq.stair", new Vector2(108.3f, 57f), Vector2.UnitY, Vector2.UnitX, width: 3f, count: 16, tread: 0.3f, baseY: 0f, rise: 0.2f, ceilingY: UpperY + Ceiling, Office, Dim);
        string landing = b.Box("hq.landing", 108.3f, 61.8f, 111.3f, 64.5f, UpperY, UpperY + Ceiling, Office, Dim);
        b.Link(foot, steps[0]);
        b.Link(steps[^1], landing);

        string upper = b.Box("hq.upper", 104.3f, 54f, 108f, 72f, UpperY, UpperY + Ceiling, Office, Dim);
        string office = b.Box("hq.office", 96f, 60f, 104f, 72f, UpperY, UpperY + Ceiling, Office, Dim);
        string bedroom = b.Box("hq.bedroom", 96f, 54f, 104f, 59.7f, UpperY, UpperY + Ceiling, Office, room => room with { Ambient = new Vector3(0.035f, 0.035f, 0.045f) });
        b.Doorway(landing, upper, new Vector2(108.15f, 63.2f), 1.2f, 2.1f, Frame);

        // The office door answers to the duty officer's card. Nobody else has one.
        b.Doorway(upper, office, new Vector2(104.15f, 66f), 1.2f, 2.1f, Frame, new DoorDef(DoorKind.Slide, "door_metal") { Locked = true, HoldSeconds = 6f });
        b.Device(new DeviceDef { Id = "hq.office.reader", Room = upper, Position = new Vector3(104.33f, UpperY + 1.3f, 67.2f), Kind = DeviceKind.CardReader, Card = CardLevel.Blue, Door = new Vector2(104.15f, 66f) });
        b.Doorway(office, bedroom, new Vector2(100f, 59.85f), 1.1f, 2.1f, Frame, Wooden);

        b.Lamp("hq.hall.lamp", hall, new Vector3(100f, Ceiling - 0.15f, 63f), WarmLamp, 7f);
        b.Lamp("hq.duty.lamp", duty, new Vector3(100f, Ceiling - 0.15f, 57f), WarmLamp, 6f);
        b.Lamp("hq.strong.lamp", strong, new Vector3(100f, Ceiling - 0.15f, 69f), CoolLamp, 5f);
        b.Lamp("hq.corridor.lamp.1", corridor, new Vector3(106.1f, Ceiling - 0.15f, 58f), CoolLamp, 6f);
        b.Lamp("hq.corridor.lamp.2", corridor, new Vector3(106.1f, Ceiling - 0.15f, 68f), CoolLamp, 6f);
        b.Lamp("hq.back.lamp", back, new Vector3(114f, Ceiling - 0.15f, 69f), CoolLamp, 6f);
        b.Lamp("hq.landing.lamp", landing, new Vector3(109.8f, UpperY + Ceiling - 0.15f, 63f), WarmLamp, 6f);
        b.Lamp("hq.upper.lamp", upper, new Vector3(106.1f, UpperY + Ceiling - 0.15f, 63f), CoolLamp, 7f);
        b.Lamp("hq.office.lamp", office, new Vector3(100f, UpperY + Ceiling - 0.15f, 67f), WarmLamp, 6.5f);

        // A night light by his cot: enough to see him by, not enough to be seen by.
        b.Lamp("hq.bedroom.lamp", bedroom, new Vector3(99.1f, UpperY + 1.5f, 54.3f), new Vector3(0.5f, 0.32f, 0.18f), 4f);

        // The duty room: a desk, the camp's main alarm box, and the one vest in the place.
        b.Prop("hq.duty.desk", duty, new Vector3(96.4f, 0f, 54.4f), new Vector3(99f, 0.9f, 55.3f), "joinery", 1.4f);
        b.Prop("hq.duty.cabinet", duty, new Vector3(103.2f, 0f, 54.4f), new Vector3(103.8f, 1.8f, 56.4f), "crate_metal", 1.2f);
        b.Button("alarm.duty", duty, new Vector3(96.03f, 1.3f, 58.6f), ButtonAction.Alarm, "button_hurt");
        b.Item("hq.armour", duty, new Vector3(102.6f, 0f, 58.6f), ItemKind.Armour);

        // The strong room: shelves of stamped, numbered boxes, and on the wall the box the safe upstairs is wired to.
        b.Prop("hq.strong.shelf.1", strong, new Vector3(96.3f, 0f, 70.9f), new Vector3(101f, 1.8f, 71.7f), "crate_metal", 1.2f);
        b.Prop("hq.strong.shelf.2", strong, new Vector3(96.3f, 0f, 66.7f), new Vector3(96.9f, 1.8f, 70.5f), "crate_metal", 1.2f);
        b.Device(new DeviceDef { Id = "hq.wire", Room = strong, Position = new Vector3(103.97f, 1.4f, 70f), Kind = DeviceKind.BreakerBox });
        b.Crate("hq.back.crates", back, new Vector3(117.8f, 0f, 66.6f), new Vector3(119.2f, 1.2f, 68f), yawDegrees: 15f);

        // The office: his desk, a wall of books, and the safe behind them, not down in the strong room.
        b.Prop("hq.office.desk", office, new Vector3(98f, UpperY, 68.4f), new Vector3(101.6f, UpperY + 0.85f, 69.6f), "joinery", 1.6f);
        b.Prop("hq.office.books.1", office, new Vector3(96.2f, UpperY, 60.4f), new Vector3(96.7f, UpperY + 2.2f, 64.4f), "books", 1.1f);
        b.Prop("hq.office.books.2", office, new Vector3(96.2f, UpperY, 66f), new Vector3(96.7f, UpperY + 2.2f, 71.6f), "books", 1.1f);
        b.Device(new DeviceDef
        {
            Id = "hq.safe", Room = office, Position = new Vector3(96.03f, UpperY + 1.2f, 65.2f), Kind = DeviceKind.Safe,
            Combination = [12, 31, 7], Holds = "barracks.dossier", AlarmWire = "hq.wire",
        });

        // His bedroom: a cot, and on the table beside it the letter he never finished.
        b.Prop("hq.bedroom.cot", bedroom, new Vector3(96.3f, UpperY, 54.4f), new Vector3(98.4f, UpperY + 0.5f, 55.4f), "blanket", 1f);
        b.Prop("hq.bedroom.table", bedroom, new Vector3(98.7f, UpperY, 54.4f), new Vector3(99.5f, UpperY + 0.6f, 55.1f), "joinery", 0.8f);
        b.Item("barracks.letter", bedroom, new Vector3(99.1f, UpperY + 0.62f, 54.85f), ItemKind.Quest);
    }
}
