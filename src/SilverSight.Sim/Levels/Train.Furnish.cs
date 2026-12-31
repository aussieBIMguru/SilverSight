using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What is in the carriages that anyone walks round, sits on, or uses: seats, tables, bunks, the bar,
// the galley, the cage, the taps, the release, the brake. What is only looked at is in Train.Dressing.cs.
public static partial class Train
{
    /// <summary>How far out from the middle of the carriage the inner and the window place of a double seat are.</summary>
    private const float AisleSeat = 0.95f, WindowSeat = 1.5f;

    /// <summary>How far from the middle of its bay a seat's front edge is: one panel, so the seats stand either side of the window.</summary>
    private const float SeatFromMiddle = Panel;

    /// <summary>A place in a carriage: so far along it from its west end, and so far across.</summary>
    private static Vector3 At(int car, float along, float z, float y = 0f) => new(Span(car).X0 + along, y, z);

    /// <summary>
    /// A double seat against one side of a carriage, with its back: two places, the aisle is left clear.
    /// Returns how far along the carriage its middle is, to sit someone on it.
    /// </summary>
    /// <param name="facingEast">True for a seat whose back is to the engine.</param>
    private static float Seat(LevelBuilder b, int car, string id, float along, bool south, bool facingEast)
    {
        float near = south ? 0.6f : -In + 0.05f, far = south ? In - 0.05f : -0.6f;
        float back = facingEast ? along - 0.12f : along + 0.5f;
        b.Prop($"car.{car}.seat.{id}", Inside(car), At(car, along, near), At(car, along + 0.5f, far, 0.45f), "cloth_green", 1f);
        b.Prop($"car.{car}.seat.{id}.back", Inside(car), At(car, back, near), At(car, back + 0.12f, far, 1.15f), "cloth_green", 1f);

        // Its two places, by the window and by the aisle: free ones are yours to take.
        float side = south ? 1f : -1f, yaw = facingEast ? East : West;
        b.Seat($"car.{car}.seat.{id}.window", Inside(car), At(car, along + 0.25f, WindowSeat * side), yaw);
        b.Seat($"car.{car}.seat.{id}.aisle", Inside(car), At(car, along + 0.25f, AisleSeat * side), yaw);
        return along + 0.25f;
    }

    /// <summary>
    /// A bay: two double seats facing each other across knee room, against one side. Returns where the
    /// west one (facing east) and the east one (facing west) are along the carriage.
    /// </summary>
    private static (float FacingEast, float FacingWest) SeatBay(LevelBuilder b, int car, string id, float middle, bool south) =>
        (Seat(b, car, id + ".w", middle - SeatFromMiddle - 0.5f, south, facingEast: true), Seat(b, car, id + ".e", middle + SeatFromMiddle, south, facingEast: false));

    private static void Furnish(LevelBuilder b)
    {
        for (int car = Mail; car < Carriages; car++)
        {
            (float x0, _) = Span(car);
            if (IsSleeper(car))
            {
                float corridor = (-In + CorridorZ) / 2f;
                // Three down the corridor: with two its middle was black.
                b.Lamp($"car.{car}.lamp.1", Inside(car), At(car, 4f, corridor, Ceiling - 0.12f), DimLamp, 6f);
                b.Lamp($"car.{car}.lamp.2", Inside(car), At(car, 10f, corridor, Ceiling - 0.12f), DimLamp, 6f);
                b.Lamp($"car.{car}.lamp.3", Inside(car), At(car, 16f, corridor, Ceiling - 0.12f), DimLamp, 6f);
                for (int i = 0; i < 4; i++)
                {
                    // A lamp that shows the berth: the first build's reached the window and nothing else.
                    float from = BerthStart(i);
                    string berth = Compartment(car, i);
                    b.Lamp($"{berth}.lamp", berth, At(car, BerthMiddle(i), 0.8f, Ceiling - 0.12f), WarmLamp * 0.75f, 5f);
                    b.Prop($"{berth}.bunk.w", berth, new Vector3(x0 + from + 0.1f, 0f, BerthZ + 0.15f), new Vector3(x0 + from + 0.9f, 0.45f, 1.8f), "cloth_grey", 1f);
                    b.Prop($"{berth}.bunk.e", berth, new Vector3(x0 + from + BerthLength - 0.9f, 0f, BerthZ + 0.15f), new Vector3(x0 + from + BerthLength - 0.1f, 0.45f, 1.8f), "cloth_grey", 1f);
                }

                // A wash basin at the east end of each sleeper's corridor: somewhere to fill a kettle.
                b.Device(new DeviceDef { Id = $"car.{car}.tap", Room = Inside(car), Position = At(car, 18.6f, -In + 0.03f, 1f), Kind = DeviceKind.Tap });
            }
            else
            {
                // Three down the middle: the vans and the troop coach were black between two.
                b.Lamp($"car.{car}.lamp.1", Inside(car), At(car, 4f, 0f, Ceiling - 0.12f), WarmLamp, 7f);
                b.Lamp($"car.{car}.lamp.2", Inside(car), At(car, 10f, 0f, Ceiling - 0.12f), WarmLamp, 7f);
                b.Lamp($"car.{car}.lamp.3", Inside(car), At(car, 16f, 0f, Ceiling - 0.12f), WarmLamp, 7f);
            }
        }

        // The cab: the firebox in the front wall, the regulator beside it, and the brake by the side door.
        b.Lamp("cab.lamp", Cab, At(Engine, 16.6f, 0f, Ceiling - 0.12f), new Vector3(1.2f, 0.5f, 0.2f), 5.5f);
        b.Prop("cab.firebox", Cab, At(Engine, 14.05f, -0.7f), At(Engine, 14.5f, 0.7f, 1.3f), "gun_black", 0.8f);
        b.Prop("cab.controls", Cab, At(Engine, 14.05f, -In + 0.1f), At(Engine, 14.6f, -1f, 1.2f), "hull_plate", 0.8f);
        b.Device(new DeviceDef
        {
            Id = Brake, Room = Cab, Position = At(Engine, 18.6f, In - 0.03f, 1.2f), Kind = DeviceKind.Brake,
            Door = new Vector2(Span(Engine).X0 + 17f, In + EndWall / 2f),
        });

        // The tender: coal either side of a way through. The flat wagon: crates lashed down, which burst.
        b.Prop("tender.coal.n", Inside(Tender), At(Tender, 2f, -In + 0.1f), At(Tender, 18f, -0.6f, 1.2f), "coal", 1.5f);
        b.Prop("tender.coal.s", Inside(Tender), At(Tender, 2f, 0.6f), At(Tender, 18f, In - 0.1f, 1.2f), "coal", 1.5f);
        (float Along, float Z, float Yaw)[] lashed = [(3f, -1.5f, 8f), (6.4f, 0.3f, -14f), (9.6f, -1.6f, 20f), (13f, 0.3f, 5f), (16f, -1.5f, -9f)];
        for (int i = 0; i < lashed.Length; i++)
        {
            (float along, float z, float yaw) = lashed[i];
            b.Crate($"flat.crate.{i + 1}", Inside(Flat), At(Flat, along, z), At(Flat, along + 1.2f, z + 1.2f, 1.2f), yaw);
        }

        // The mail van: a cage across its west end with the registered mail, a sorting table down the
        // north side, and sacks.
        b.Prop("mail.cage", Inside(Mail), At(Mail, 1f, 0.4f), At(Mail, 4.5f, In - 0.1f, 1.9f), "grating", 1f);
        b.Prop("mail.table", Inside(Mail), At(Mail, 8f, -In + 0.05f), At(Mail, 12.4f, -1.05f, 0.9f), "joinery", 1.2f);
        b.Prop("mail.sacks.1", Inside(Mail), At(Mail, 8f, 0.7f), At(Mail, 10.4f, In - 0.1f, 0.8f), "cloth_olive", 1f);
        b.Prop("mail.sacks.2", Inside(Mail), At(Mail, 14f, -In + 0.1f), At(Mail, 16.2f, -0.9f, 0.7f), "cloth_olive", 1f);
        b.Prop("mail.sacks.3", Inside(Mail), At(Mail, 12f, 1f), At(Mail, 13.1f, In - 0.1f, 0.55f), "cloth_grey", 1f, 12f);
        b.Prop("mail.sacks.4", Inside(Mail), At(Mail, 5.6f, 1.1f), At(Mail, 6.6f, In - 0.1f, 0.5f), "cloth_grey", 1f, -8f);

        // The baggage car: trunks and crates, and what Hask's man left at the last station.
        (float Along, float Z, float Size, float Yaw)[] trunks = [(2f, 0.6f, 1f, 6f), (4.6f, -1.7f, 0.9f, -8f), (8f, 0.6f, 1.1f, 12f), (11.5f, -1.7f, 1f, 0f), (14.4f, 0.7f, 1f, -5f), (16.8f, -1.6f, 0.9f, 15f)];
        for (int i = 0; i < trunks.Length; i++)
        {
            (float along, float z, float size, float yaw) = trunks[i];
            b.Crate($"baggage.trunk.{i + 1}", Inside(Baggage), At(Baggage, along, z), At(Baggage, along + size, z + size, size), yaw);
        }

        b.Weapon("drop.baggage.gun", Inside(Baggage), At(Baggage, 9.6f, -0.2f), "harrow12");
        b.Weapon("drop.baggage.grenades", Inside(Baggage), At(Baggage, 10.4f, -0.2f), "grenade");
        b.Item("baggage.armour", Inside(Baggage), At(Baggage, 6.6f, -0.2f), ItemKind.Armour);

        // The dining car: four bays down each side with a laid table between the seats, the galley at the west end.
        for (int i = 0; i < 4; i++)
        {
            foreach (bool south in (bool[])[false, true])
            {
                string id = $"{(south ? "s" : "n")}{i + 1}";
                float middle = BayMiddle(Dining, i);
                SeatBay(b, Dining, id, middle, south);
                float near = south ? 0.75f : -In + 0.1f, far = south ? In - 0.1f : -0.75f;
                b.Prop($"dining.table.{id}", Inside(Dining), At(Dining, middle - 0.45f, near), At(Dining, middle + 0.45f, far, 0.75f), "joinery", 1.4f);
            }
        }

        // The steward's key hangs at the end of his counter, and the list the officers are working
        // from is on their table: neither is lying in the aisle. (The key is not on him: to take it off
        // him you would have to strike a man who has done nothing.)
        b.Prop("dining.galley", Inside(Dining), At(Dining, 1.4f, 0.7f), At(Dining, 4.4f, In - 0.1f, 0.9f), "joinery", 1.2f);
        b.Device(new DeviceDef { Id = "dining.tap", Room = Inside(Dining), Position = At(Dining, 2.9f, In - 0.03f, 1.15f), Kind = DeviceKind.Tap });
        b.Item("train.steward_key", Inside(Dining), At(Dining, 4.25f, 0.85f, 0.9f), ItemKind.Key);
        b.Item(PassengerList, Inside(Dining), At(Dining, BayMiddle(Dining, 1), -0.9f, 0.76f), ItemKind.Quest);
        b.Button("alarm.dining", Inside(Dining), At(Dining, 19.67f, 1.2f, 1.3f), ButtonAction.Alarm, "button_hurt");
        b.Device(new DeviceDef { Id = "mail.lock", Room = GangwayNorth(Mail), Position = new Vector3(Span(Mail).X1 + 0.03f, 1.2f, -0.5f), Kind = DeviceKind.KeyLock, Key = "train.steward_key", Door = new Vector2(Span(Mail).X1 - EndWall / 2f, DoorZ), Armoured = true });

        // The saloon: bays of armchairs, a bar at the east end with a tap behind it and stools in front.
        for (int i = 0; i < 3; i++)
        {
            SeatBay(b, Saloon, $"n{i + 1}", BayMiddle(Saloon, i), south: false);
            SeatBay(b, Saloon, $"s{i + 1}", BayMiddle(Saloon, i), south: true);
        }

        b.Prop("saloon.bar", Inside(Saloon), At(Saloon, 15.4f, -In + 0.1f), At(Saloon, 18.4f, -1.05f, 1.05f), "joinery", 1.4f);
        foreach (float along in (float[])[15.8f, 16.75f, 17.7f])
        {
            b.Prop($"saloon.stool.{along:0.0}", Inside(Saloon), At(Saloon, along, -0.98f), At(Saloon, along + 0.32f, -0.66f, 0.65f), "gun_wood", 0.4f);
        }

        b.Device(new DeviceDef { Id = "saloon.tap", Room = Inside(Saloon), Position = At(Saloon, 17f, -In + 0.03f, 1.25f), Kind = DeviceKind.Tap });
// On the side wall, clear of the end door: it was on the door's own leaf, and took every press meant for the door.
        b.Button("alarm.sleeper", Inside(SleeperOne), At(SleeperOne, 2.1f, -In + 0.03f, 1.3f), ButtonAction.Alarm, "button_hurt");

        // The day coaches and the troop coach: five bays each side, an aisle down the middle.
        foreach (int car in (int[])[DayOne, DayTwo, Troop])
        {
            for (int i = 0; i < 5; i++)
            {
                SeatBay(b, car, $"n{i + 1}", BayMiddle(car, i), south: false);
                SeatBay(b, car, $"s{i + 1}", BayMiddle(car, i), south: true);
            }
        }

        b.Button("alarm.day", Inside(DayOne), At(DayOne, 0.33f, 1.2f, 1.3f), ButtonAction.Alarm, "button_hurt");
        b.Prop("troop.rifles", Inside(Troop), At(Troop, 0.5f, In - 0.3f), At(Troop, 1.7f, In - 0.05f, 1.35f), "gun_wood", 0.6f);

        // The guard's van, fitted out as a guard's office (Gavin, 24 Dec 2026): a desk built in under
        // his south lookout with a lamp on it, a padded seat with a back, a rack of pigeonholes beside
        // it with the telegram, the handbrake on its column, a stove with its flue, and parcels and
        // sacks up the other end.
        float office = VanOffice;
        b.Prop("van.desk", Inside(Van), At(Van, office - Panel * 1.5f, 1.2f), At(Van, office + Panel * 1.5f, In - 0.05f, 0.8f), "joinery", 1.2f);
        b.Prop("van.desk.lamp", Inside(Van), At(Van, office + 0.8f, In - 0.4f, 0.8f), At(Van, office + 0.95f, In - 0.25f, 1.05f), "lamp_glow", 0.3f);
        b.Lamp("van.desk.light", Inside(Van), At(Van, office + 0.4f, In - 0.7f, Ceiling - 0.12f), WarmLamp, 5f);
        b.Prop("van.seat", Inside(Van), At(Van, office - 0.3f, 0.35f), At(Van, office + 0.3f, 0.85f, 0.45f), "cloth_green", 1f);
        b.Prop("van.seat.back", Inside(Van), At(Van, office - 0.3f, 0.23f), At(Van, office + 0.3f, 0.35f, 1.05f), "cloth_green", 1f);
        b.Prop("van.rack", Inside(Van), At(Van, office - Panel * 3f, In - 0.4f), At(Van, office - Panel * 2f, In - 0.05f, WindowHead), "mailboxes", 0.85f);
        b.Prop("van.brake.column", Inside(Van), At(Van, 17.6f, In - 0.45f), At(Van, 17.72f, In - 0.33f, 1.1f), "hull_rust", 0.5f);
        b.Prop("van.brake.wheel", Inside(Van), At(Van, 17.4f, In - 0.65f, 1.1f), At(Van, 17.92f, In - 0.13f, 1.16f), "hull_rust", 0.5f);
        b.Prop("van.stove", Inside(Van), At(Van, 18.4f, -In + 0.1f), At(Van, 19.2f, -1f, 1.1f), "gun_black", 1f);
        b.Prop("van.stove.flue", Inside(Van), At(Van, 18.7f, -In + 0.3f, 1.1f), At(Van, 18.9f, -In + 0.5f, Ceiling), "pipes", 0.6f);
        b.Prop("van.parcels.1", Inside(Van), At(Van, 2.2f, -In + 0.1f), At(Van, 4.4f, -0.9f, 0.9f), "crate_wood", 1.1f);
        b.Prop("van.parcels.2", Inside(Van), At(Van, 4.6f, -In + 0.1f), At(Van, 5.7f, -1f, 0.55f), "luggage", 0.55f);
        b.Prop("van.parcels.3", Inside(Van), At(Van, 9.4f, -In + 0.1f), At(Van, 11f, -1f, 1.1f), "crate_wood", 1.1f, 6f);
        b.Prop("van.parcels.4", Inside(Van), At(Van, 11.3f, -In + 0.1f), At(Van, 12.3f, -1.1f, 0.6f), "luggage", 0.6f);
        b.Prop("van.sacks", Inside(Van), At(Van, 6.5f, 1f), At(Van, 8.3f, In - 0.1f, 0.6f), "cloth_grey", 1f);
        b.Prop("van.cage", Inside(Van), At(Van, 9.2f, 0.9f), At(Van, 11.8f, In - 0.1f, 1.9f), "grating", 1f);
// The telegram is on his desk, a sheet of paper under it; so is the officers' list on their table.
        b.Item(Telegram, Inside(Van), At(Van, office - 0.85f, 1.38f, 0.82f), ItemKind.Quest);
        b.Scenery("van.telegram.paper", Inside(Van), At(Van, office - 1.05f, 1.26f, 0.8f), At(Van, office - 0.65f, 1.52f, 0.815f), "paper", 0.4f);
        b.Scenery("dining.list.paper", Inside(Dining), At(Dining, BayMiddle(Dining, 1) - 0.2f, -1.05f, 0.75f), At(Dining, BayMiddle(Dining, 1) + 0.2f, -0.78f, 0.765f), "paper", 0.4f);

        // The release that drops the rear: inside the second day coach, by its rear door. Everything
        // behind that door goes, the gangway included, so the door opens onto the night and the coaches
        // falling away into it.
        string[] behind = [$"car.{Troop}", $"car.{Van}", $"roof.{Troop}", $"roof.{Van}", $"gap.{DayTwo}.", $"gap.{Troop}.", $"plank.{DayTwo}", $"plank.{Troop}", $"door.car.{Troop}.", $"door.car.{Van}."];
        string[] rear = [.. b.RoomIds.Where(id => behind.Any(prefix => id.StartsWith(prefix, StringComparison.Ordinal)))];
        b.Device(new DeviceDef
        {
            Id = Coupling, Room = Inside(DayTwo), Position = At(DayTwo, 19.1f, -In + 0.03f, 1.1f), Kind = DeviceKind.Coupling, Links = rear,
        });

        // Your berth, and under the pillow what all of this is about.
        Vector3 berthMiddle = At(SleeperTwo, BerthMiddle(2), 0.8f);
        b.Pad(StartPad, Compartment(SleeperTwo, 2), berthMiddle, North);
        b.Pad(HalcyonRig.StartPad, Compartment(SleeperTwo, 2), berthMiddle, North);
        b.Item("train.dossier", Compartment(SleeperTwo, 2), berthMiddle, ItemKind.Quest);
    }
}
