using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The camp's one-room buildings: the motor pool, the wash house, three sleeping huts, the mess, the radio
// hut, the generator shed and the gatehouse.
public static partial class Barracks
{
    /// <summary>
    /// Everything with one room: the motor pool, the wash house, three sleeping huts, the mess, the radio
    /// hut, the generator shed and the gatehouse. Each has one job, and they stand well apart.
    /// </summary>
    /// <summary>
    /// A bunk in two tiers against a hut's wall: a frame, a mattress under an issue blanket at the
    /// height a sleeper lies at (half a metre), the same again above, and a board at its head.
    /// </summary>
    /// <param name="upper">False for a bunk someone is asleep in at the start: he has to be able to get up.</param>
    private static void Bunk(Cabin hut, string id, float along, float z0, float z1, bool upper = true)
    {
        hut.Prop(id, along, z0, along + 2f, z1, 0f, 0.36f, "joinery", 2f);
        hut.Shelf(id + ".blanket", along, z0, along + 2f, z1, 0.36f, 0.5f, "blanket", 1f);
        if (upper)
        {
            hut.Shelf(id + ".upper", along, z0, along + 2f, z1, 1.3f, 1.42f, "joinery", 2f);
            hut.Shelf(id + ".upper.blanket", along, z0, along + 2f, z1, 1.42f, 1.52f, "blanket", 1f);
        }

        hut.Prop(id + ".head", along - 0.06f, z0, along, z1, 0f, upper ? 1.75f : 0.9f, "joinery", 2f);
    }

    private static void BuildHuts(Site s)
    {
        LevelBuilder b = s.Builder;

        // The motor pool: two lorries, fuel, and the second dead drop on the floor between them. Square to the road.
        string motor = s.Building("motor", 36f, 72f, 52f, 84f, "metal_panel", Shed);
        s.Door(motor, 44f, 72f - Wall / 2f, 2.6f, null);
        s.Door(motor, 52f + Wall / 2f, 80f, 1.2f, Metal);
        b.Lamp("motor.lamp.1", motor, new Vector3(41f, Ceiling - 0.15f, 78.1f), CoolLamp, 9f);
        b.Lamp("motor.lamp.2", motor, new Vector3(48.5f, Ceiling - 0.15f, 78.1f), CoolLamp, 9f);
        foreach ((string id, float z, float yaw) in new[] { ("a", 74.6f, 0f), ("b", 79.4f, 0f) })
        {
            // A lorry: a cab on its chassis, a bed at axle height with a canvas tilt over it, six
            // wheels, and glass in the cab. You can see under it, and nothing is under it.
            b.Prop($"motor.lorry.{id}.chassis", motor, new Vector3(37.2f, 0.45f, z + 0.5f), new Vector3(43.6f, 0.9f, z + 1.8f), "gun_black", 1f, yaw);
            b.Prop($"motor.lorry.{id}.cab", motor, new Vector3(37f, 0.7f, z), new Vector3(39.2f, 2.3f, z + 2.3f), "cloth_olive", 1.1f, yaw);
            b.Prop($"motor.lorry.{id}.bed", motor, new Vector3(39.2f, 0.9f, z), new Vector3(43.6f, 1.4f, z + 2.3f), "crate_wood", 1.2f, yaw);
            b.Prop($"motor.lorry.{id}.tilt", motor, new Vector3(39.4f, 1.4f, z + 0.1f), new Vector3(43.6f, 2.5f, z + 2.2f), "cloth_olive", 1f, yaw);
            b.Scenery($"motor.lorry.{id}.screen", motor, new Vector3(36.95f, 1.5f, z + 0.25f), new Vector3(37f, 2.1f, z + 2.05f), "glass", 1f);
            foreach (float axle in (float[])[37.5f, 41f, 42.6f])
            {
                b.Prop($"motor.lorry.{id}.wheel.{axle:0.0}.n", motor, new Vector3(axle, 0f, z + 0.02f), new Vector3(axle + 0.9f, 0.9f, z + 0.32f), "gun_black", 0.9f);
                b.Prop($"motor.lorry.{id}.wheel.{axle:0.0}.s", motor, new Vector3(axle, 0f, z + 1.98f), new Vector3(axle + 0.9f, 0.9f, z + 2.28f), "gun_black", 0.9f);
            }
        }

        b.Drum("motor.drum.1", motor, new Vector3(50.8f, 0f, 73.2f));
        b.Drum("motor.drum.2", motor, new Vector3(49.8f, 0f, 73.2f));
        b.Drum("motor.drum.3", motor, new Vector3(50.8f, 0f, 74.3f));
        b.Prop("motor.bench", motor, new Vector3(46f, 0f, 83f), new Vector3(51.6f, 0.9f, 83.8f), "crate_metal", 1.2f);
        b.Crate("motor.crate", motor, new Vector3(44.4f, 0f, 82.4f), new Vector3(45.4f, 1f, 83.4f), yawDegrees: 25f);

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
            huts[hut].Lamp($"hut.{hut + 1}.lamp", 0f, 0f, WarmLamp, hut == 2 ? 3.5f : 6f);
            for (int bunk = 0; bunk < 3; bunk++)
            {
                float along = -5.5f + bunk * 3.4f;
                Bunk(huts[hut], $"hut.{hut + 1}.bunk.n{bunk + 1}", along, -3.7f, -2.8f, upper: hut != 2 || bunk == 1);

                // The middle of the south wall is where the second and third huts have their door: no
                // bunk across it. The first hut's door is in its end wall, so it has all six.
                if (bunk != 1 || hut == 0)
                {
                    Bunk(huts[hut], $"hut.{hut + 1}.bunk.s{bunk + 1}", along, 2.8f, 3.7f);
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

        // The radio hut, turned to face the mast that isn't drawn: the set, and the terminal with the codes.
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
        b.Prop("generator.set", generator, new Vector3(122f, 0f, 44.5f), new Vector3(124.6f, 1.4f, 46.6f), "console", 1.2f);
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
}
