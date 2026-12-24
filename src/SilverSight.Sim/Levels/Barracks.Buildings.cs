using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The camp's one-room buildings: the motor pool, the wash house, three sleeping huts, the mess, the radio
// hut, the generator shed and the gatehouse.
public static partial class Barracks
{
    /// <summary>
    /// Where a sleeping hut's two windows a side are, along its length: the middles of the wall between
    /// the first and second bunks (which stand from -5.5 to -3.5 and -2.1 to -0.1) and of the wall past
    /// the third (1.3 to 3.3). At -3.8 and 3.8 they were behind the upper tiers.
    /// </summary>
    private static readonly float[] HutWindowsAlong = [-2.8f, 4.4f];

    /// <summary>
    /// A bunk in two tiers against a hut's wall: a frame, a mattress under an issue blanket at the
    /// height a sleeper lies at (half a metre), the same again above, and a board at its head.
    /// </summary>
    /// <param name="upper">False for a bunk someone is asleep in at the start: he has to be able to get up.</param>
    /// <param name="hump">True for a bunk with a man asleep under the blanket who is only looked at.</param>
    private static void Bunk(Cabin hut, string id, float along, float z0, float z1, bool upper = true, bool hump = false)
    {
        hut.Prop(id, along, z0, along + 2f, z1, 0f, 0.36f, "joinery", 2f);
        hut.Shelf(id + ".blanket", along, z0, along + 2f, z1, 0.36f, 0.5f, "blanket", 1f);
        if (hump)
        {
            hut.Shelf(id + ".sleeper", along + 0.35f, z0 + 0.18f, along + 1.9f, z1 - 0.18f, 0.5f, 0.74f, "blanket", 0.7f);
            hut.Shelf(id + ".sleeper.head", along + 0.08f, z0 + 0.3f, along + 0.33f, z1 - 0.3f, 0.5f, 0.7f, "hair_all_dark", 0.3f);
        }
        if (upper)
        {
            hut.Shelf(id + ".upper", along, z0, along + 2f, z1, 1.3f, 1.42f, "joinery", 2f);
            hut.Shelf(id + ".upper.blanket", along, z0, along + 2f, z1, 1.42f, 1.52f, "blanket", 1f);
        }

        hut.Prop(id + ".head", along - 0.06f, z0, along, z1, 0f, upper ? 1.75f : 0.9f, "joinery", 2f);
    }

    /// <summary>
    /// Everything with one room: the motor pool, the wash house, three sleeping huts, the mess, the radio
    /// hut, the generator shed and the gatehouse. Each has one job, and they stand well apart.
    /// </summary>
    private static void BuildHuts(Site s)
    {
        LevelBuilder b = s.Builder;

        // The motor pool: two lorries nose to the doors, fuel, and the second dead drop on the floor
        // beside them. Square to the road. Its way in is a vehicle's: wider and taller than a lorry.
        string motor = s.Building("motor", 36f, 72f, 52f, 84f, "metal_panel", Shed);
        s.Door(motor, 44f, 72f - Wall / 2f, MotorDoorWidth, null, MotorDoorHeight);
        s.Door(motor, 52f + Wall / 2f, 80f, 1.2f, Metal);
        b.Lamp("motor.lamp.1", motor, new Vector3(41f, Ceiling - 0.15f, 78.1f), CoolLamp, 9f);
        b.Lamp("motor.lamp.2", motor, new Vector3(48.5f, Ceiling - 0.15f, 78.1f), CoolLamp, 9f);
        foreach ((string id, float x) in new[] { ("a", 36.5f), ("b", 39.4f) })
        {
            Lorry(b, $"motor.lorry.{id}", motor, x, 73.2f);
        }

        b.Drum("motor.drum.1", motor, new Vector3(50.8f, 0f, 73.2f));
        b.Drum("motor.drum.2", motor, new Vector3(49.8f, 0f, 73.2f));
        b.Drum("motor.drum.3", motor, new Vector3(50.8f, 0f, 74.3f));
        b.Prop("motor.bench", motor, new Vector3(46f, 0f, 83f), new Vector3(51.6f, 0.9f, 83.8f), "crate_metal", 1.2f);
        b.Crate("motor.crate", motor, new Vector3(44.4f, 0f, 82.4f), new Vector3(45.4f, 1f, 83.4f), yawDegrees: 25f);

        // A workshop as well as a garage: spare tyres, a jack, and the board the tools hang on.
        b.Prop("motor.tyres", motor, new Vector3(50.6f, 0f, 76f), new Vector3(51.5f, 0.9f, 76.9f), "tyre", 0.45f);
        b.Prop("motor.jack", motor, new Vector3(43.1f, 0f, 80.7f), new Vector3(43.5f, 0.32f, 81.1f), "hull_rust", 0.4f);
        b.Scenery("motor.toolboard", motor, new Vector3(51.94f, 1.1f, 76.4f), new Vector3(51.98f, 2f, 78.6f), "toolboard", 2.2f);

        // The wash house, set at an angle to everything: the man in it has the uniform on him, and the
        // key to the headquarters' side door hangs by the lockers. Inside, x runs along its length and z across.
        Cabin wash = s.Cabin("wash", new Vector2(64.3f, 80.6f), 8f, 7f, 20f, "timber_wall", Hut);
        wash.Door(0f, -1, 1.1f, Wooden);
        wash.Lamp("wash.lamp", 0f, 0f, WarmLamp, 6f);
        wash.Prop("wash.trough", -3.7f, 2.7f, 1f, 3.3f, 0f, 0.85f, "metal_panel", 1.2f);
        for (int locker = 0; locker < 5; locker++)
        {
            // Five steel lockers side by side, a finger's gap between each.
            float from = -2.5f + locker * 0.8f;
            wash.Prop($"wash.locker.{locker + 1}", 3.3f, from, 3.8f, from + 0.76f, 0f, 1.9f, "crate_metal", 0.76f);
        }
        wash.Prop("wash.bench", -3.6f, -3.1f, -1.6f, -2.5f, 0f, 0.45f, "joinery", 1.4f);

        // Three sleeping huts, none square to another: bunks down both long walls. Two are where an
        // alarm's men come from; in the third, two sleep.
        Cabin[] huts =
        [
            s.Cabin("hut.1", new Vector2(42f, 54f), 12f, 8f, 14f, "timber_wall", Hut),
            s.Cabin("hut.2", new Vector2(42f, 38f), 12f, 8f, 76f, "timber_wall", Hut),
            s.Cabin("hut.3", new Vector2(62f, 26f), 12f, 8f, 18f, "timber_wall", Hut),
        ];
        huts[0].Door(0f, 1, 1.1f, Wooden, alongX: false);
        huts[1].Door(0f, 1, 1.1f, Wooden);
        huts[2].Door(0f, 1, 1.1f, Wooden);
        for (int hut = 0; hut < huts.Length; hut++)
        {
            // Turned down in all three, since men are asleep in them, but not so far that the hut cannot
            // be read: at a reach of 3.5 m a twelve-metre room was a lamp in the dark.
            huts[hut].Lamp($"hut.{hut + 1}.lamp", 0f, 0f, WarmLamp * 0.8f, 6.5f);
            for (int bunk = 0; bunk < 3; bunk++)
            {
                float along = -5.5f + bunk * 3.4f;
                Bunk(huts[hut], $"hut.{hut + 1}.bunk.n{bunk + 1}", along, -3.7f, -2.8f, upper: hut != 2 || bunk == 1, hump: hut != 2 || bunk == 1);

                // The middle of the south wall is where the second and third huts have their door: no
                // bunk across it. The first hut's door is in its end wall, so it has all six.
                if (bunk != 1 || hut == 0)
                {
                    Bunk(huts[hut], $"hut.{hut + 1}.bunk.s{bunk + 1}", along, 2.8f, 3.7f, hump: bunk != 2);
                }
            }
        }

        // The mess: long tables, a stove, the cook. Square, facing the parade ground.
        string mess = s.Building("mess", 78f, 21f, 96f, 33f, "timber_wall", Hut);
        s.Door(mess, 87f, 33f + Wall / 2f, 1.3f, Wooden);
        s.Door(mess, 78f - Wall / 2f, 27f, 1.1f, Wooden);
        b.Lamp("mess.lamp.1", mess, new Vector3(83f, Ceiling - 0.15f, 27f), WarmLamp, 7.5f);
        b.Lamp("mess.lamp.2", mess, new Vector3(91f, Ceiling - 0.15f, 27f), WarmLamp, 7.5f);
        b.Prop("mess.table.1", mess, new Vector3(80.5f, 0f, 23f), new Vector3(85.5f, 0.75f, 24.2f), "joinery", 1.6f, 6f);
        b.Prop("mess.table.2", mess, new Vector3(80.5f, 0f, 29.6f), new Vector3(85.5f, 0.75f, 30.8f), "joinery", 1.6f, -4f);
        b.Prop("mess.table.3", mess, new Vector3(88.6f, 0f, 23f), new Vector3(93.6f, 0.75f, 24.2f), "joinery", 1.6f);
        b.Prop("mess.stove", mess, new Vector3(94.4f, 0f, 30.4f), new Vector3(95.7f, 1.1f, 32.6f), "hull_rust", 1f);
        b.Button("alarm.mess", mess, new Vector3(95.97f, 1.3f, 22f), ButtonAction.Alarm, "button_hurt");

        // The radio hut, turned to face its mast: the set, and the terminal with the codes.
        Cabin radio = s.Cabin("radio", new Vector2(111.2f, 26f), 8f, 8f, 70f, "timber_wall", Hut);
        radio.Door(0f, -1, 1.1f, Wooden, alongX: false);
        radio.Lamp("radio.lamp", 0f, 0f, CoolLamp, 6f);
        radio.Prop("radio.desk", -3f, -3.8f, 3f, -3f, 0f, 0.9f, "console", 1.2f);
        b.Device(new DeviceDef
        {
            Id = "radio.terminal", Room = radio.Room, Position = radio.Point(0f, -2.94f, 1.1f), Kind = DeviceKind.Terminal,
            Menu = [new TerminalEntry("COPY CODE BOOK", TerminalAction.CopyFiles, Target: "barracks.codes", Seconds: 6f), new TerminalEntry("ALARM", TerminalAction.StopAlarm)],
        });
        b.Button("alarm.radio", radio.Room, radio.Point(-3.97f, 2.6f, 1.3f), ButtonAction.Alarm, "button_hurt");

        // The generator shed: the breaker that feeds the three spotlights.
        string generator = s.Building("generator", 118f, 40f, 125f, 47f, "metal_panel", Shed);
        s.Door(generator, 118f - Wall / 2f, 43.5f, 1.1f, Metal);
        b.Lamp("generator.lamp", generator, new Vector3(121.5f, Ceiling - 0.15f, 43.5f), new Vector3(0.95f, 0.25f, 0.18f), 5.5f);
        // The set: an engine block and its dynamo on a bed, a small panel on its near end, an exhaust
        // up through the roof, a drum of fuel, and the cable run round the wall to the breaker.
        b.Prop("generator.set", generator, new Vector3(122f, 0.25f, 44.5f), new Vector3(124.6f, 1.4f, 46.6f), "engine", 1.3f);
        b.Prop("generator.set.bed", generator, new Vector3(121.9f, 0f, 44.4f), new Vector3(124.7f, 0.25f, 46.7f), "hull_rust", 1f);
        b.Prop("generator.set.panel", generator, new Vector3(121.7f, 0.25f, 45f), new Vector3(122f, 1.3f, 46f), "console", 1f);
        b.Prop("generator.exhaust", generator, new Vector3(123.3f, 1.4f, 45.3f), new Vector3(123.6f, Ceiling, 45.6f), "pipes", 0.6f);
        b.Drum("generator.drum.inside", generator, new Vector3(118.7f, 0f, 46.2f));
        b.Scenery("generator.cable", generator, new Vector3(121.6f, 1.9f, 40.03f), new Vector3(124.9f, 2.02f, 40.1f), "pipes", 1f);
        b.Scenery("generator.cable.east", generator, new Vector3(124.9f, 1.9f, 40.03f), new Vector3(124.97f, 2.02f, 44.6f), "pipes", 1f);
        b.Device(new DeviceDef
        {
            Id = "generator.breaker", Room = generator, Position = new Vector3(121.5f, 1.3f, 40.03f), Kind = DeviceKind.BreakerBox, Links = [.. Spotlights],
        });
        b.Change(generator, room => room with { Hum = 1f });

        // The gatehouse, inside the wire by the gate, turned to watch the road.
        Cabin gate = s.Cabin("gatehouse", new Vector2(124f, 85f), 6f, 6f, 15f, "timber_wall", Hut);
        gate.Door(0f, -1, 1.1f, Wooden);
        gate.Lamp("gatehouse.lamp", 0f, 0f, WarmLamp, 5.5f);
        gate.Prop("gatehouse.desk", -2.7f, 1.8f, -0.6f, 2.7f, 0f, 0.9f, "joinery", 1.4f);
        b.Button("alarm.gate", gate.Room, gate.Point(2.97f, -2f, 1.3f), ButtonAction.Alarm, "button_hurt");
    }

    /// <summary>The width and height of the motor pool's way in: a lorry is 2.3 m wide and 2.5 m high.</summary>
    public const float MotorDoorWidth = 3.2f, MotorDoorHeight = 2.8f;

    /// <summary>
    /// A lorry facing north, its nose at <paramref name="z"/>: a cab on its chassis with glass in it, a
    /// bed at axle height under a canvas tilt, and six wheels. You can see under it, and nothing is under it.
    /// </summary>
    private static void Lorry(LevelBuilder b, string id, string room, float x, float z)
    {
        b.Prop($"{id}.chassis", room, new Vector3(x + 0.5f, 0.45f, z + 0.2f), new Vector3(x + 1.8f, 0.9f, z + 6.6f), "gun_black", 1f);
        b.Prop($"{id}.cab", room, new Vector3(x, 0.7f, z), new Vector3(x + 2.3f, 2.3f, z + 2.2f), "cloth_olive", 1.1f);
        b.Prop($"{id}.bed", room, new Vector3(x, 0.9f, z + 2.2f), new Vector3(x + 2.3f, 1.4f, z + 6.6f), "crate_wood", 1.2f);
        b.Prop($"{id}.tilt", room, new Vector3(x + 0.1f, 1.4f, z + 2.4f), new Vector3(x + 2.2f, 2.5f, z + 6.6f), "cloth_olive", 1f);
        b.Scenery($"{id}.screen", room, new Vector3(x + 0.25f, 1.5f, z - 0.05f), new Vector3(x + 2.05f, 2.1f, z), "glass", 1f);
        b.Scenery($"{id}.lamp.w", room, new Vector3(x + 0.2f, 0.95f, z - 0.04f), new Vector3(x + 0.5f, 1.2f, z), "lamp_glow", 0.3f);
        b.Scenery($"{id}.lamp.e", room, new Vector3(x + 1.8f, 0.95f, z - 0.04f), new Vector3(x + 2.1f, 1.2f, z), "lamp_glow", 0.3f);
        foreach (float axle in (float[])[0.5f, 4f, 5.5f])
        {
            b.Prop($"{id}.wheel.{axle:0.0}.w", room, new Vector3(x + 0.02f, 0f, z + axle), new Vector3(x + 0.32f, 0.9f, z + axle + 0.9f), "tyre", 0.9f);
            b.Prop($"{id}.wheel.{axle:0.0}.e", room, new Vector3(x + 1.98f, 0f, z + axle), new Vector3(x + 2.28f, 0.9f, z + axle + 0.9f), "tyre", 0.9f);
        }
    }
}
