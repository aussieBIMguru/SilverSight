using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What makes each carriage the carriage it is, and is only looked at (first review, 24 Dec 2026: "no
// carriage has curtains, luggage racks or table lamps"; Gavin: "does this look sparse/underdetailed").
// Cloths and lamps on the dining tables, bottles behind the bar, upper bunks and pillows, luggage racks
// with cases on them, pigeonholes over the mail table, trunks stacked two high, kit on the troop
// coach's seats, a glow in the firebox, coal heaped in the tender. The roof vents are the exception:
// they are solid, and something to get behind.
public static partial class Train
{
    /// <summary>How tall a roof ventilator is: over a crouching man's head, under a gantry's beam.</summary>
    public const float VentHeight = 1.15f;

    private static void Dress(LevelBuilder b)
    {
        // The cab: the firebox door glowing, gauges over it, pipes up the front wall.
        b.Scenery("cab.fire", Cab, At(Engine, 14.5f, -0.3f, 0.35f), At(Engine, 14.53f, 0.3f, 0.85f), "lamp_glow", 0.5f);
        b.Scenery("cab.gauges", Cab, At(Engine, 14.02f, -0.6f, 1.45f), At(Engine, 14.06f, 0.6f, 1.95f), "console", 1.2f);
        b.Scenery("cab.pipes", Cab, At(Engine, 14.02f, 0.9f, 0f), At(Engine, 14.1f, 1.7f, Ceiling), "pipes", 0.8f);
        b.Scenery("cab.shovel", Cab, At(Engine, 19.2f, 1.2f, 0f), At(Engine, 19.3f, 1.3f, 1.3f), "gun_wood", 0.5f);

        // The tender: the coal is a heap, not two blocks.
        (float Along, float Z, float W, float H)[] heap = [(3f, -1.6f, 3f, 0.35f), (8f, -1.7f, 4f, 0.5f), (13f, -1.5f, 3f, 0.3f), (4f, 0.8f, 4f, 0.45f), (10f, 0.9f, 3f, 0.3f), (14f, 0.7f, 3f, 0.5f)];
        for (int i = 0; i < heap.Length; i++)
        {
            (float along, float z, float w, float h) = heap[i];
            b.Scenery($"tender.heap.{i + 1}", Inside(Tender), At(Tender, along, z, 1.2f), At(Tender, along + w, z + 0.8f, 1.2f + h), "coal", 1.5f, i * 7f - 10f);
        }

        // The water filler sits on top of the coal space's end, out of the way through. (It stood in
        // the way: a box on the floor a body could not get past, plugging the only inside way to the cab.)
        b.Scenery("tender.filler", Inside(Tender), At(Tender, 18.2f, 0.9f, 1.2f), At(Tender, 19.2f, 1.7f, 1.55f), "hull_rust", 1f);

        // The flat wagon: a tarpaulin over two of the crates.
        b.Scenery("flat.tarpaulin", Inside(Flat), At(Flat, 8.9f, -1.85f, 1.2f), At(Flat, 11.4f, -0.2f, 1.28f), "cloth_olive", 1.2f, 20f);

        // The mail van: pigeonholes over the sorting table, letters on it, parcels in the cage.
        b.Scenery("mail.pigeonholes", Inside(Mail), At(Mail, 8f, -In + 0.02f, 1f), At(Mail, 12.4f, -In + 0.3f, 1.95f), "mailboxes", 0.95f);
        b.Scenery("mail.letters", Inside(Mail), At(Mail, 9f, -1.7f, 0.9f), At(Mail, 10.2f, -1.2f, 0.96f), "cloth_white", 0.6f, 8f);
        b.Scenery("mail.parcel.1", Inside(Mail), At(Mail, 1.6f, 0.9f, 0f), At(Mail, 2.6f, 1.6f, 0.6f), "crate_wood", 0.7f);
        b.Scenery("mail.parcel.2", Inside(Mail), At(Mail, 2.9f, 0.8f, 0f), At(Mail, 3.9f, 1.7f, 0.9f), "luggage", 0.9f);

        // The baggage car: a second tier on the trunks, a shelf of cases down the north wall.
        (float Along, float Z, float Size)[] second = [(2.15f, 0.75f, 0.7f), (8.2f, 0.8f, 0.7f), (11.7f, -1.5f, 0.6f), (14.6f, 0.9f, 0.6f)];
        float[] under = [1f, 1.1f, 1f, 1f];
        for (int i = 0; i < second.Length; i++)
        {
            (float along, float z, float size) = second[i];
            b.Scenery($"baggage.case.{i + 1}", Inside(Baggage), At(Baggage, along, z, under[i]), At(Baggage, along + size, z + size, under[i] + size * 0.6f), "luggage", size, i * 13f);
        }

        b.Scenery("baggage.shelf", Inside(Baggage), At(Baggage, 6f, -In + 0.02f, 1.5f), At(Baggage, 10.6f, -In + 0.5f, 1.55f), "joinery", 1f);
        for (int i = 0; i < 4; i++)
        {
            b.Scenery($"baggage.shelf.case.{i + 1}", Inside(Baggage), At(Baggage, 6.2f + i * 1.1f, -In + 0.05f, 1.55f), At(Baggage, 6.9f + i * 1.1f, -In + 0.45f, 1.9f), i % 2 == 0 ? "luggage" : "crate_wood", 0.7f);
        }

        // The dining car: a cloth and a lamp on every table, a hatch through to the galley, a rail of glasses.
        for (int i = 0; i < 4; i++)
        {
            foreach (bool south in (bool[])[false, true])
            {
                string id = $"{(south ? "s" : "n")}{i + 1}";
                float middle = BayMiddle(Dining, i), near = south ? 0.72f : -In + 0.1f, far = south ? In - 0.1f : -0.72f, lamp = south ? In - 0.4f : -In + 0.25f;
                b.Scenery($"dining.cloth.{id}", Inside(Dining), At(Dining, middle - 0.48f, near, 0.75f), At(Dining, middle + 0.48f, far, 0.77f), "cloth_white", 0.8f);
                b.Scenery($"dining.lamp.{id}.stem", Inside(Dining), At(Dining, middle - 0.03f, lamp + 0.04f, 0.77f), At(Dining, middle + 0.03f, lamp + 0.1f, 0.98f), "gun_steel", 0.2f);
                b.Scenery($"dining.lamp.{id}.shade", Inside(Dining), At(Dining, middle - 0.1f, lamp, 0.98f), At(Dining, middle + 0.1f, lamp + 0.15f, 1.12f), "lamp_glow", 0.25f);
            }
        }

        b.Scenery("dining.hatch", Inside(Dining), At(Dining, 1.6f, In - 0.04f, 1.1f), At(Dining, 2.5f, In - 0.01f, 1.7f), "window_lit", 0.9f);
        b.Scenery("dining.urn", Inside(Dining), At(Dining, 3.5f, 1.3f, 0.9f), At(Dining, 3.8f, 1.6f, 1.35f), "gun_steel", 0.4f);
        b.Scenery("dining.plates", Inside(Dining), At(Dining, 1.6f, 0.9f, 0.9f), At(Dining, 2.1f, 1.3f, 1.05f), "cloth_white", 0.4f);

        // The saloon: bottles on a shelf behind the bar, glasses on it, a low table in each bay.
        b.Scenery("saloon.shelf", Inside(Saloon), At(Saloon, 15.5f, -In + 0.02f, 1.3f), At(Saloon, 18.3f, -In + 0.22f, 1.34f), "joinery", 1f);
        for (int i = 0; i < 9; i++)
        {
            b.Scenery($"saloon.bottle.{i + 1}", Inside(Saloon), At(Saloon, 15.6f + i * 0.3f, -In + 0.06f, 1.34f), At(Saloon, 15.7f + i * 0.3f, -In + 0.16f, 1.6f + i % 3 * 0.05f), i % 2 == 0 ? "glass" : "cloth_green", 0.3f);
        }

        b.Scenery("saloon.glasses", Inside(Saloon), At(Saloon, 16f, -1.6f, 1.05f), At(Saloon, 16.5f, -1.35f, 1.15f), "glass", 0.3f);
        for (int i = 0; i < 3; i++)
        {
            // A flap table under each window, hinged to the wall: nothing underfoot in the bay.
            foreach (float z in (float[])[-In + 0.02f, In - 0.38f])
            {
                b.Scenery($"saloon.table.{i + 1}.{(z < 0f ? "n" : "s")}", Inside(Saloon), At(Saloon, BayMiddle(Saloon, i) - 0.35f, z, 0.62f), At(Saloon, BayMiddle(Saloon, i) + 0.35f, z + 0.36f, 0.66f), "joinery", 0.6f);
            }
        }

        // The sleepers: an upper bunk over each lower one, pillows, and a case at the foot of the window.
        foreach (int car in (int[])[SleeperOne, SleeperTwo, SleeperThree])
        {
            float x0 = Span(car).X0;
            for (int i = 0; i < 4; i++)
            {
                string berth = Compartment(car, i);
                float from = x0 + BerthStart(i), to = from + BerthLength;
                foreach ((string side, float bx) in new[] { ("w", from + 0.1f), ("e", to - 0.9f) })
                {
                    b.Scenery($"{berth}.upper.{side}", berth, new Vector3(bx, 1.45f, BerthZ + 0.15f), new Vector3(bx + 0.8f, 1.55f, 1.8f), "cloth_grey", 1f);
                    b.Scenery($"{berth}.pillow.{side}", berth, new Vector3(bx + 0.1f, 0.45f, 1.3f), new Vector3(bx + 0.7f, 0.55f, 1.75f), "cloth_white", 0.6f);
                    b.Scenery($"{berth}.blanket.{side}", berth, new Vector3(bx, 0.45f, BerthZ + 0.15f), new Vector3(bx + 0.8f, 0.48f, 1.2f), "cloth_olive", 1f);
                }

                b.Scenery($"{berth}.ladder", berth, new Vector3(from + 0.92f, 0f, BerthZ + 0.2f), new Vector3(from + 0.97f, 1.5f, BerthZ + 0.6f), "ladder", 0.5f);
                b.Scenery($"{berth}.case", berth, new Vector3(x0 + BerthMiddle(i) - 0.35f, 0f, In - 0.45f), new Vector3(x0 + BerthMiddle(i) + 0.35f, 0.4f, In - 0.08f), "luggage", 0.6f);
                b.Scenery($"{berth}.hook", berth, new Vector3(to - 1f, 1.5f, In - 0.06f), new Vector3(to - 0.94f, 1.9f, In - 0.02f), "gun_steel", 0.2f);
            }
        }

        // The day coaches and the troop coach: a luggage rack over the windows down each side.
        foreach (int car in (int[])[DayOne, DayTwo, Troop])
        {
            foreach (bool south in (bool[])[false, true])
            {
                string side = south ? "s" : "n";
                float wall = south ? In - 0.38f : -In + 0.02f;
                b.Scenery($"car.{car}.rack.{side}", Inside(car), At(car, 1.4f, wall, 2.02f), At(car, 18.6f, wall + 0.36f, 2.06f), "grating", 0.5f);
                for (int i = 0; i < 6; i++)
                {
                    // Kit bags over the soldiers' heads, cases over the passengers'.
                    float along = 2.2f + i * 2.9f + (south ? 0.7f : 0f);
                    string what = car == Troop ? "cloth_olive" : i % 3 == 1 ? "crate_wood" : "luggage";
                    b.Scenery($"car.{car}.rack.{side}.{i + 1}", Inside(car), At(car, along, wall + 0.03f, 2.06f), At(car, along + 0.7f + i % 2 * 0.2f, wall + 0.33f, 2.36f), what, 0.7f);
                }
            }
        }

        // The troop coach: kit dumped on the empty seats nearest the van.
        foreach ((int bay, float z) in new[] { (4, -WindowSeat), (4, WindowSeat), (0, WindowSeat) })
        {
            float along = BayMiddle(Troop, bay) + SeatFromMiddle + 0.05f;
            b.Scenery($"troop.kit.{bay}.{(z < 0f ? "n" : "s")}", Inside(Troop), At(Troop, along, z - 0.25f, 0.45f), At(Troop, along + 0.4f, z + 0.25f, 0.85f), "cloth_olive", 0.5f);
        }

        // Roof ventilators: three cowls to a roof, off the line the roof guards walk. Each is a box a
        // crouching man is hidden behind from along the roof (the first ones were 0.45 m high and hid
        // nobody), and still under the gantries.
        for (int car = Mail; car < Carriages; car++)
        {
            (float Along, float Z)[] vents = [(4.5f, 1.3f), (10.5f, -2f), (16f, 1.3f)];
            for (int i = 0; i < vents.Length; i++)
            {
                b.Prop($"roof.{car}.vent.{i + 1}", Roof(car), At(car, vents[i].Along, vents[i].Z, RoofY), At(car, vents[i].Along + 1.3f, vents[i].Z + 0.7f, RoofY + VentHeight), "hull_plate", 0.7f);
            }

            // The clerestory: a low raised strip down the middle of the south half, only looked at.
            b.Scenery($"roof.{car}.clerestory", Roof(car), At(car, 2f, 1.05f, RoofY), At(car, 18f, 1.2f, RoofY + 0.12f), "hull_rust", 1f);
        }
    }
}
