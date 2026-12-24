using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What makes the camp look lived in (second hostile review, 24 Dec 2026: "under-populated where it should
// be fullest", "every roof is flat, with no stove pipe through any", "nowhere: a vehicle out of doors, a
// trodden path other than the one road"). Stove pipes through the roofs, paths trodden between the doors
// people use, a lorry and a staff car out of doors, a table in the hut where men are up, rifle racks,
// and the rooms of the headquarters filled out. Nothing here moves a path, a door, an objective or a
// pick-up, and nothing stands where a man walks or appears.
public static partial class Barracks
{
    private static void BuildLivedIn(Site s, Func<string, float, float, float, float, float, string, float, float, bool, bool> onGround)
    {
        LevelBuilder b = s.Builder;
        string far = s.Yard.At(10f, 110f);
        void Put(string id, string room, float x0, float z0, float x1, float z1, float bottom, float top, string texture, float metres = 1.2f) =>
            b.Prop(id, room, new Vector3(x0, bottom, z0), new Vector3(x1, top, z1), texture, metres);
        void Flat(string id, string room, float x0, float z0, float x1, float z1, float bottom, float top, string texture, float metres = 1.2f) =>
            b.Scenery(id, room, new Vector3(x0, bottom, z0), new Vector3(x1, top, z1), texture, metres);

        // A length of trodden snow, filed under the ground it lies on. Left out where there is none.
        void Path(string id, float x0, float z0, float x1, float z1)
        {
            float x = (x0 + x1) / 2f, z = (z0 + z1) / 2f, foot = s.Yard.HeightAt(x, z);
            if (s.Yard.At(x, z) is { Length: > 0 } room && s.Yard.At(x0 + 0.1f, z0 + 0.1f).Length > 0 && s.Yard.At(x1 - 0.1f, z1 - 0.1f).Length > 0)
            {
                b.Scenery(id, room, new Vector3(x0, foot + 0.01f, z0), new Vector3(x1, foot + 0.04f, z1), "snow_path", 3f);
            }
        }

        // A stove pipe standing out of a roof, lit by the ground on the side named.
        void Pipe(string id, Vector3 at, Vector3 towards)
        {
            string ground = s.Yard.At(towards.X, towards.Z) is { Length: > 0 } found ? found : far;
            b.Scenery(id, ground, new Vector3(at.X - 0.1f, WallTop + 0.2f, at.Z - 0.1f), new Vector3(at.X + 0.1f, 4.75f, at.Z + 0.1f), "hull_rust", 0.5f);
            b.Scenery(id + ".cap", ground, new Vector3(at.X - 0.18f, 4.75f, at.Z - 0.18f), new Vector3(at.X + 0.18f, 4.82f, at.Z + 0.18f), "hull_rust", 0.5f);
        }

        // Every hut's stove has its pipe through the roof; so have the mess's and the gatehouse's.
        for (int hut = 1; hut <= 3; hut++)
        {
            Cabin cabin = s.Cabins[$"hut.{hut}"];
            Pipe($"hut.{hut}.pipe", cabin.Point(-5.45f, 0f), cabin.Point(-(cabin.Width / 2f + Wall + 1.2f), 0f));
        }

        Pipe("mess.pipe", new Vector3(95f, 0f, 31.5f), new Vector3(97.6f, 0f, 31.5f));
        Cabin gate = s.Cabins["gatehouse"];
        Pipe("gatehouse.pipe", gate.Point(-2.5f, -2.5f), gate.Point(-(gate.Width / 2f + Wall + 1.2f), -2.5f));

        // Trodden ways between the doors men use: from the wash house up to the road, from the third hut
        // to the mess, and from the motor pool's doors out towards the huts. None is lit; the road is.
        for (float x = 61f; x < 91f; x += 4f)
        {
            Path($"path.wash.{x:0}", x, 73.9f, MathF.Min(x + 4f, 91f), 75.1f);
        }

        for (float x = 64.5f; x < 77f; x += 4.2f)
        {
            Path($"path.mess.{x:0}", x, 28.5f, MathF.Min(x + 4.2f, 77.2f), 29.7f);
        }

        Path("path.mess.door", 76f, 26.4f, 77.4f, 28.5f);
        for (float z = 63f; z < 71.5f; z += 4.2f)
        {
            Path($"path.motor.{z:0}", 43f, z, 45f, MathF.Min(z + 4.2f, 71.6f));
        }

        // A third lorry stood out in the snow by the motor pool, if it will stand on one piece of ground,
        // and the commandant's car on the verge of the road.
        // The ground is in pieces round the huts set at an angle, and a lorry must stand in one of them:
        // the nearest place to the one wanted that will take it, clear of the trodden way to the doors.
        bool stood = false;
        for (float z = 63.6f; z >= 56f && !stood; z -= 0.4f)
        {
            for (float x = 46f; x <= 56f && !stood; x += 0.4f)
            {
                if (s.Yard.Holding(x - 1.3f, z - 1.3f, x + 3.6f, z + 7.9f) is { Length: > 0 } parked)
                {
                    Lorry(b, "yard.lorry", parked, x, z);
                    stood = true;
                }
            }
        }

        bool parkedCar = false;
        for (float z = 80.8f; z <= 84.5f && !parkedCar; z += 0.5f)
        {
            for (float x = 101f; x <= 109f && !parkedCar; x += 0.5f)
            {
                if (!onGround("yard.car.body", x, z, x + 4f, z + 1.6f, 0.95f, "cloth_olive", 1.2f, 0f, false))
                {
                    continue;
                }

                parkedCar = true;
                string verge = s.Yard.At(x + 2f, z + 0.8f);
                b.Scenery("yard.car.top", verge, new Vector3(x + 1.3f, 0.95f, z + 0.1f), new Vector3(x + 3.2f, 1.5f, z + 1.5f), "cloth_olive", 1.2f);
                b.Scenery("yard.car.glass", verge, new Vector3(x + 1.26f, 1f, z + 0.2f), new Vector3(x + 1.3f, 1.45f, z + 1.4f), "glass", 1f);
                foreach (float along in (float[])[0.3f, 3f])
                {
                    b.Scenery($"yard.car.wheel.{along:0.0}.n", verge, new Vector3(x + along, 0f, z - 0.06f), new Vector3(x + along + 0.7f, 0.7f, z), "tyre", 0.7f);
                    b.Scenery($"yard.car.wheel.{along:0.0}.s", verge, new Vector3(x + along, 0f, z + 1.6f), new Vector3(x + along + 0.7f, 0.7f, z + 1.66f), "tyre", 0.7f);
                }
            }
        }

        // The third hut, where two are asleep and the rest are on duty: a table and benches at its east
        // end. A rack for rifles against the end wall of the two huts whose door is in the side.
        Cabin third = s.Cabins["hut.3"];
        third.Prop("hut.3.table", 2.6f, -0.45f, 4.4f, 0.45f, 0f, 0.75f, "joinery", 1.2f);
        third.Prop("hut.3.bench.n", 2.6f, -1f, 4.4f, -0.68f, 0f, 0.45f, "joinery", 1.2f);
        third.Prop("hut.3.bench.s", 2.6f, 0.68f, 4.4f, 1f, 0f, 0.45f, "joinery", 1.2f);
        third.Shelf("hut.3.mugs", 3.2f, -0.15f, 3.7f, 0.15f, 0.75f, 0.87f, "gun_steel", 0.3f);
        foreach (int hut in (int[])[2, 3])
        {
            s.Cabins[$"hut.{hut}"].Prop($"hut.{hut}.rifles", 5.55f, -1.2f, 5.9f, 1.2f, 0f, 1.5f, "gun_wood", 0.5f);
        }

        // The headquarters. The office: cabinets by the door, a portrait behind the desk, a map, a second lamp.
        Put("hq.office.cabinets", "hq.office", 103.4f, 62.8f, 103.9f, 64.9f, UpperY, UpperY + 1.2f, "crate_metal");
        Flat("hq.office.portrait", "hq.office", 102.3f, 71.94f, 103.4f, 71.97f, UpperY + 1.2f, UpperY + 2.3f, "picture", 1.1f);
        Flat("hq.office.map", "hq.office", 103.94f, 68f, 103.97f, 70f, UpperY + 1.1f, UpperY + 2.2f, "picture", 2f);
        b.Lamp("hq.office.lamp.desk", "hq.office", new Vector3(99.8f, UpperY + Ceiling - 0.15f, 69.6f), WarmLamp, 5f);

        // The duty room: a bench for whoever is waiting to be seen.
        Put("hq.duty.bench", "hq.duty", 101.2f, 59.2f, 103.2f, 59.55f, 0f, 0.45f, "joinery");

        // The back room: shelves of files along its north wall, and a lamp over the second desk.
        Put("hq.back.shelves", "hq.back", 113f, 66.05f, 117f, 66.45f, 0f, 1.8f, "books", 1.1f);
        b.Lamp("hq.back.lamp.2", "hq.back", new Vector3(110.6f, Ceiling - 0.15f, 69f), CoolLamp, 5f);

        // The radio hut: a table with the day's traffic on it, and a stool.
        Cabin radio = s.Cabins["radio"];
        radio.Prop("radio.table", 1.4f, 2.5f, 3f, 3.3f, 0f, 0.8f, "joinery", 1f);
        radio.Prop("radio.stool", 2f, 1.75f, 2.4f, 2.15f, 0f, 0.45f, "joinery", 0.5f);
        radio.Shelf("radio.papers", 1.7f, 2.65f, 2.3f, 3.1f, 0.8f, 0.84f, "cloth_white", 0.5f);
    }
}
