using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What makes it a road up a mountain: cover to fight from (sandbags, crates, drifts, snowcats and
// lorries), the banks the plough has left along every leg, the two snow sheds and the tunnel's lamps,
// marker poles, the gatehouse, the cable car's pylon, and the instrument hut and masts on the summit.
public static partial class Summit
{
    /// <summary>The two snow sheds, as west and east along their legs: over the first leg and the third.</summary>
    public static IReadOnlyList<(float West, float East, float North, float South)> Sheds { get; } = [(30f, 52f, Z1, Z2), (38f, 60f, Z3, Z4)];

    private static void BuildDressing(Site s)
    {
        LevelBuilder b = s.Builder;

        // Sandbag walls: across the way you come, with a man behind each (Summit.People.cs).
        (string Id, float X0, float Z0, float X1, float Z1)[] bags =
        [
            ("bags.gate", 55f, 15.6f, 55.6f, 19.6f), ("bags.gate.2", 47f, 20.4f, 47.6f, 24f),
            ("bags.leg.a.1", 74f, 31f, 74.6f, 35f), ("bags.leg.a.2", 55.4f, 28f, 56f, 31.6f), ("bags.leg.a.3", 25f, 31.6f, 25.6f, 35.4f),
            ("bags.leg.b.1", 15f, 44f, 15.6f, 48f), ("bags.leg.b.2", 31f, 47f, 31.6f, 50.6f), ("bags.leg.b.3", 61f, 43f, 61.6f, 47f), ("bags.leg.b.4", 75f, 46f, 75.6f, 50f),
            ("bags.leg.c.1", 72f, 58f, 72.6f, 62f), ("bags.leg.c.2", 62.4f, 61f, 63f, 64.6f), ("bags.leg.c.3", 33f, 58.4f, 33.6f, 62f), ("bags.leg.c.4", 28f, 61.6f, 28.6f, 65f),
            ("bags.terrace.1", 14f, 73f, 14.6f, 77f), ("bags.terrace.2", 38f, 74f, 38.6f, 78f), ("bags.terrace.3", 58f, 96f, 58.6f, 100f), ("bags.terrace.4", 60f, 102f, 60.6f, 106f),
            ("bags.summit.1", 76f, 112f, 76.6f, 116f), ("bags.summit.2", 62f, 119.6f, 62.6f, 123.4f), ("bags.summit.3", 52f, 112f, 52.6f, 116f), ("bags.summit.4", 46.4f, 113f, 47f, 117f),
        ];
        foreach ((string id, float x0, float z0, float x1, float z1) in bags)
        {
            s.Stand(id, x0, z0, x1, z1, 1.05f, "sandbags");
        }

        // Crates, drifts and vehicles.
        (string Id, float X0, float Z0, float X1, float Z1, float High, string Texture)[] things =
        [
            ("forecourt.crates", 34f, 14f, 35.6f, 15.6f, 1.1f, "crate_wood"), ("forecourt.crates.2", 35.8f, 14.4f, 37f, 15.6f, 0.8f, "crate_metal"),
            ("forecourt.drift", 30.6f, 20f, 34f, 21.4f, 0.9f, "snow_fresh"), ("forecourt.snowcat", 36f, 5f, 39.6f, 7.4f, 2.1f, "van_boards"),
            ("forecourt.hut", 50f, 11f, 53.4f, 14.4f, 2.6f, "shed_iron"), ("forecourt.drums", 45f, 12f, 46.2f, 13.2f, 1f, "drum"),
            ("leg.a.crates", 66f, 28.4f, 67.6f, 30f, 1.1f, "crate_metal"), ("leg.a.lorry", 60f, 33f, 64.4f, 35.4f, 2.3f, "van_boards"),
            ("leg.a.shed.crates", 45f, 31f, 46.6f, 32.6f, 1.1f, "crate_wood"), ("leg.a.shed.crates.2", 36f, 33f, 37.6f, 34.4f, 1.1f, "crate_metal"),
            ("leg.a.drift", 20.6f, 29f, 24f, 30.4f, 0.95f, "snow_fresh"), ("leg.a.rock", 13f, 34f, 15.4f, 36.4f, 1.5f, "rock_snow"),
            ("leg.b.crates", 22f, 43f, 23.6f, 44.6f, 1.1f, "crate_wood"), ("leg.b.rock", 26f, 49f, 28.4f, 51.2f, 1.4f, "rock_snow"),
            ("leg.b.tunnel.crate", 45f, 44.7f, 46.4f, 45.9f, 1.05f, "crate_metal"), ("leg.b.tunnel.crate.2", 50f, 48.2f, 51.4f, 49.3f, 1.05f, "crate_wood"),
            ("leg.b.snowcat", 64f, 48f, 67.6f, 50.4f, 2.1f, "van_boards"), ("leg.b.drift", 70f, 42f, 73.4f, 43.4f, 0.9f, "snow_fresh"),
            ("leg.c.crates", 76f, 63f, 77.6f, 64.6f, 1.1f, "crate_metal"), ("leg.c.lorry", 64f, 56f, 68.4f, 58.4f, 2.3f, "van_boards"),
            ("leg.c.shed.crates", 52f, 60f, 53.6f, 61.6f, 1.1f, "crate_wood"), ("leg.c.shed.crates.2", 45f, 57f, 46.6f, 58.4f, 1.1f, "crate_metal"),
            ("leg.c.drift", 30.4f, 63f, 33.8f, 64.4f, 0.9f, "snow_fresh"),
            ("terrace.crates", 24f, 72f, 25.6f, 73.6f, 1.1f, "crate_metal"), ("terrace.crates.2", 42f, 88f, 43.4f, 89.4f, 1.1f, "crate_wood"),
            ("terrace.snowcat", 37f, 101f, 40.6f, 103.4f, 2.1f, "van_boards"), ("terrace.drift", 52f, 92f, 55.4f, 93.4f, 0.95f, "snow_fresh"),
            ("terrace.stores", 59f, 72f, 60.6f, 73.6f, 1.05f, "crate_wood"), ("terrace.rock", 30f, 79f, 32.6f, 81.4f, 1.6f, "rock_snow"),
            ("terrace.fuel", 61f, 86f, 62.2f, 87.2f, 1f, "drum"),
            ("summit.drift", 70f, 119f, 73.4f, 120.4f, 0.95f, "snow_fresh"), ("summit.crates", 56f, 121f, 57.6f, 122.6f, 1.1f, "crate_metal"),
            ("summit.hut", 64f, 110.6f, 69f, 114.4f, 2.7f, "shed_iron"), ("summit.rock", 14f, 113f, 17f, 116f, 1.7f, "rock_snow"),
            ("summit.drift.2", 8f, 124f, 11.4f, 125.6f, 0.9f, "snow_fresh"), ("summit.crates.2", 49f, 120f, 50.4f, 121.4f, 1f, "crate_wood"),
        ];
        foreach ((string id, float x0, float z0, float x1, float z1, float high, string texture) in things)
        {
            s.Stand("cover." + id, x0, z0, x1, z1, high, texture, texture is "snow_fresh" or "rock_snow" ? 2f : 1.2f);
        }

        // What the plough has left: a bank of snow along the rail of every leg, in lengths, and a lower
        // one under the rock. Walked through, not over: they are only looked at.
        foreach (Band band in Bands.Where(band => band.Id is "a" or "b" or "c"))
        {
            bool east = band.RampEast == true;
            string elsewhere = band.Id == "a" ? s.At(40f, 100f, "bank") : s.Far;
            float from = east ? WestRampWest + 2f : WestRampEast + 3f, to = east ? EastRampWest - 2f : EastRampEast - 2f;
            for (float x = from; x + 7f < to; x += 9.5f)
            {
                float length = 7f + (x * 7f % 3f) * 0.6f, high = 0.5f + (x * 3f % 4f) * 0.07f;
                if (!InTunnel(new Vector2(x + length / 2f, (TunnelNorth + TunnelSouth) / 2f)) || band.Id != "b")
                {
                    // Filed under ground a long way off: what is filed under the ground it lies on is in the way.
                    float foot = s.Y(x + length / 2f, band.Z0 + 1f);
                    b.Scenery($"bank.{band.Id}.rail.{x:0}", elsewhere, new Vector3(x, foot - 0.05f, band.Z0 + 0.25f), new Vector3(x + length, foot + high, band.Z0 + 1.5f), "snow_fresh", 2f);
                    b.Scenery($"bank.{band.Id}.rock.{x:0}", elsewhere, new Vector3(x + 1f, foot - 0.05f, band.Z1 - 1.7f), new Vector3(x + length - 0.6f, foot + high + 0.25f, band.Z1 - 0.1f), "snow_fresh", 2f);
                }
            }
        }

        // Marker poles down the rail side of each leg: striped, so the plough can find the edge.
        foreach (Band band in Bands.Where(band => band.Id is "a" or "b" or "c"))
        {
            for (float x = 12f; x < 80f; x += 11f)
            {
                if (band.Id == "b" && x > TunnelWest - 1f && x < TunnelEast + 1f)
                {
                    continue;
                }

                s.Show($"marker.{band.Id}.{x:0}", x - 0.05f, band.Z0 + 0.5f, x + 0.05f, band.Z0 + 0.6f, 0f, 2.2f, "hazard_stripes", 0.5f);
            }
        }

        // The snow sheds: a roof out from the rock on posts along the rail side, to carry what slides
        // off the mountain over the road. Drifted over, and dark inside.
        const float ShedHigh = 3.5f;
        for (int shed = 0; shed < Sheds.Count; shed++)
        {
            (float west, float east, float north, float south) = Sheds[shed];
            int posts = (int)((east - west) / 4.4f) + 1;
            for (int i = 0; i < posts; i++)
            {
                float x = west + 0.3f + i * (east - west - 0.6f) / (posts - 1);
                s.Stand($"shed.{shed + 1}.post.{i + 1}", x - 0.16f, north + 0.5f, x + 0.16f, north + 0.82f, ShedHigh, "concrete_wall", 1f, snow: false);
            }

            // The roof is cut where the ground is, so each piece is lit by what is under it.
            float[] cuts = [.. new[] { west, 30f, 44f, 58f, east }.Where(x => x >= west && x <= east).Distinct().Order()];
            float verge = south - VergeDeep;
            for (int i = 0; i + 1 < cuts.Length; i++)
            {
                (float x0, float x1) = (cuts[i], cuts[i + 1]);
                s.Show($"shed.{shed + 1}.roof.{i + 1}", x0, north + 0.3f, x1, verge, ShedHigh, ShedHigh + 0.3f, "concrete_wall", 2f);
                s.Show($"shed.{shed + 1}.roof.{i + 1}.back", x0, verge, x1, south - 0.05f, ShedHigh, ShedHigh + 0.3f, "concrete_wall", 2f);
                s.Show($"shed.{shed + 1}.beam.{i + 1}", x0, north + 0.3f, x1, north + 0.7f, ShedHigh - 0.4f, ShedHigh, "concrete_wall", 2f);
                s.Show($"shed.{shed + 1}.snow.{i + 1}", x0, north + 0.1f, x1, verge, ShedHigh + 0.3f, ShedHigh + 0.75f, "snow_fresh", 2f);
                s.Show($"shed.{shed + 1}.snow.{i + 1}.back", x0, verge, x1, south - 0.05f, ShedHigh + 0.3f, ShedHigh + 1.2f, "snow_fresh", 2f);
            }

            b.Lamp($"shed.{shed + 1}.lamp", s.At((west + east) / 2f, (north + verge) / 2f, "shed.lamp"), new Vector3((west + east) / 2f, s.Y(west, north + 1f) + ShedHigh - 0.2f, (north + verge) / 2f), WarmLamp * 0.7f, 9f);
        }

        // The tunnel: two lamps in cages, and a sign over each mouth.
        float mid = (TunnelNorth + TunnelSouth) / 2f;
        b.Lamp("tunnel.lamp.west", s.At(41f, mid, "tunnel.lamp.west"), new Vector3(41f, LegBY + 3.2f, mid), WarmLamp * 0.8f, 8f);
        b.Lamp("tunnel.lamp.east", s.At(51f, mid, "tunnel.lamp.east"), new Vector3(51f, LegBY + 3.2f, mid), WarmLamp * 0.8f, 8f);
        // (On the lintel's face: they were inside it until the review of signs, 31 Dec 2026.)
        s.Show("tunnel.sign.west", TunnelWest - 0.36f, mid - 0.4f, TunnelWest - 0.3f, mid + 0.4f, 3.42f, 4.22f, "sign_danger", 0.8f);
        s.Show("tunnel.sign.east", TunnelEast + 0.3f, mid - 0.4f, TunnelEast + 0.36f, mid + 0.4f, 3.42f, 4.22f, "sign_danger", 0.8f);
        s.Show("tunnel.lintel.west", TunnelWest - 0.3f, TunnelNorth - 0.4f, TunnelWest, TunnelSouth + 0.4f, 3.4f, 3.9f, "concrete_wall", 2f);
        s.Show("tunnel.lintel.east", TunnelEast, TunnelNorth - 0.4f, TunnelEast + 0.3f, TunnelSouth + 0.4f, 3.4f, 3.9f, "concrete_wall", 2f);

        // Lamps where people stand about: the station's door, the gatehouse, the staff block's door.
        b.Lamp("forecourt.lamp", s.At(27f, 11f, "forecourt.lamp"), new Vector3(25.7f, StationY + 3f, 11f), WarmLamp, 10f);
        b.Lamp("forecourt.hut.lamp", s.At(51.7f, 15.2f, "forecourt.hut.lamp"), new Vector3(51.7f, StationY + 2.5f, 14.8f), WarmLamp, 8f);
        b.Lamp("staff.door.lamp", s.At(37.4f, 93f, "staff.door.lamp"), new Vector3(36.7f, TerraceY + 2.8f, 93f), WarmLamp, 9f);
        b.Lamp("summit.hut.lamp", s.At(66.5f, 115f, "summit.hut.lamp"), new Vector3(66.5f, SummitY + 2.5f, 114.8f), WarmLamp * 0.8f, 7f);

        // Windows, lit from inside: the station's and the staff block's, along the walls you pass.
        void Window(string id, float x0, float z0, float x1, float z1, float sill = 1.1f, float head = 2.3f) =>
            s.Show(id, x0, z0, x1, z1, sill, head, "window_lit", MathF.Max(x1 - x0, z1 - z0));
        foreach (float x in (float[])[8f, 13f, 18f])
        {
            Window($"station.window.south.{x:0}", x, StationBox.Z1 + Wall, x + 1.8f, StationBox.Z1 + Wall + 0.06f);
        }

        Window("station.window.east", StationBox.X1 + Wall, 14f, StationBox.X1 + Wall + 0.06f, 15.8f);
        s.Show("station.sign", StationBox.X1 + Wall, 9.9f, StationBox.X1 + Wall + 0.06f, 12.1f, 2.32f, 2.87f, "sign_cable", 2.2f);
        foreach (float x in (float[])[14f, 19f, 24f, 29f])
        {
            Window($"staff.window.north.{x:0}", x, StaffBox.Z0 - Wall - 0.06f, x + 1.8f, StaffBox.Z0 - Wall);
        }

        Window("staff.window.east.north", StaffBox.X1 + Wall, 87.6f, StaffBox.X1 + Wall + 0.06f, 89.4f);
        Window("staff.window.east.south", StaffBox.X1 + Wall, 96.6f, StaffBox.X1 + Wall + 0.06f, 98.4f);
        b.Scenery("staff.flue", s.Far, new Vector3(33.9f, TerraceY + WallTop, 98.3f), new Vector3(34.3f, TerraceY + WallTop + 1.6f, 98.7f), "hull_rust", 1f);
        b.Scenery("staff.aerial", s.Far, new Vector3(14f, TerraceY + WallTop, 88f), new Vector3(14.1f, TerraceY + WallTop + 4.5f, 88.1f), "gun_steel", 1f);
        // The cable car's pylon at the edge, where the ropes go out over the drop.
        s.Show("pylon.leg.west", 10.6f, 0.5f, 11f, 0.9f, 0f, 6.2f, "mast_lattice", 3f);
        s.Show("pylon.leg.east", 16f, 0.5f, 16.4f, 0.9f, 0f, 6.2f, "mast_lattice", 3f);
        s.Show("pylon.head", 10.4f, 0.3f, 16.6f, 1.1f, 4.3f, 4.8f, "hull_rust", 2f);

        // The summit's masts and vanes, and a row of instrument screens: thin things against the sky.
        foreach ((string id, float x, float z, float high) in ((string, float, float, float)[])[("mast.a", 54f, 124.4f, 9f), ("mast.b", 12f, 132f, 11f), ("mast.c", 8f, 146f, 8f), ("mast.d", 72f, 124f, 7f)])
        {
            s.Show("summit." + id, x - 0.12f, z - 0.12f, x + 0.12f, z + 0.12f, 0f, high, "mast_lattice", 3f);
            s.Show("summit." + id + ".vane", x - 0.7f, z - 0.05f, x + 0.7f, z + 0.05f, high, high + 0.25f, "gun_steel", 1f);
        }

        for (int i = 0; i < 3; i++)
        {
            float x = 10f + i * 2.6f;
            s.Stand($"summit.screen.{i + 1}", x, 138f, x + 1.1f, 139.1f, 1.5f, "vent_grille", 1f, sunk: 0.02f);
        }

        // A telescope's dome is not alone up here: a small white hut with a turning roof, for the sun.
        s.Stand("summit.small.base", 9f, 110.6f, 12.6f, 114.2f, 2.2f, "concrete_wall", 1.5f, snow: false);
        string small = s.At(10.8f, 115f, "summit.small");
        Ring(b, "summit.small.dome", small, SummitY + 2.2f, SummitY + 3.4f, 1.9f, "dome_white", new Vector2(10.8f, 112.4f), 8);
        Ring(b, "summit.small.cap", small, SummitY + 3.4f, SummitY + 4.2f, 1.2f, "dome_white", new Vector2(10.8f, 112.4f), 8);
    }
}
