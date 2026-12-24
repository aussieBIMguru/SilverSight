using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What makes it a road up a mountain: cover to fight from (sandbags, crates, drifts, a snowcat and a
// lorry), the snow shed over the first leg and the tunnel's lamps, a gate frame at every ramp, the
// cable car's pylon, the instrument hut and masts on the summit, and the mountain itself beyond.
public static partial class Summit
{
    private static void BuildDressing(Site s)
    {
        LevelBuilder b = s.Builder;

        // Sandbag walls: across the way you come, with a man behind each (Summit.People.cs).
        (string Id, float X0, float Z0, float X1, float Z1)[] bags =
        [
            ("bags.gate", 52f, 18.6f, 53f, 22.6f),
            ("bags.leg.a.1", 47f, 36.6f, 47.6f, 40f), ("bags.leg.a.2", 17.4f, 36.6f, 18f, 40f),
            ("bags.leg.b.1", 18.2f, 52f, 18.8f, 56f), ("bags.leg.b.2", 49f, 49f, 49.6f, 52.6f),
            ("bags.terrace.1", 53f, 70f, 53.6f, 74f), ("bags.terrace.2", 27f, 96.6f, 27.6f, 99.6f), ("bags.terrace.3", 18.6f, 100f, 19.2f, 103f),
            ("bags.summit.1", 18f, 114f, 18.6f, 117.4f), ("bags.summit.2", 30f, 119f, 30.6f, 122.4f), ("bags.summit.3", 43.6f, 117f, 44.2f, 120.4f),
        ];
        foreach ((string id, float x0, float z0, float x1, float z1) in bags)
        {
            s.Stand(id, x0, z0, x1, z1, 1.05f, "sandbags");
        }

        // Crates, drifts and vehicles.
        (string Id, float X0, float Z0, float X1, float Z1, float High, string Texture)[] things =
        [
            ("forecourt.crates", 34f, 14f, 35.6f, 15.6f, 1.1f, "crate_wood"), ("forecourt.drift", 30f, 20f, 33.4f, 21.4f, 0.9f, "snow"),
            ("leg.a.crates", 52f, 34f, 53.6f, 35.4f, 1.1f, "crate_metal"), ("leg.a.snowcat", 34f, 32f, 37.6f, 34.4f, 2.1f, "van_boards"),
            ("leg.a.drift", 27f, 38.4f, 30.4f, 39.8f, 0.95f, "snow"), ("leg.a.drift.2", 60f, 39f, 63.4f, 40.6f, 0.9f, "snow"),
            ("leg.b.crates", 24.6f, 50f, 26f, 51.4f, 1.1f, "crate_wood"), ("leg.b.drift", 8f, 57.4f, 11.4f, 58.8f, 0.9f, "snow"),
            ("leg.b.tunnel.crate", 37f, 51.7f, 38.4f, 52.9f, 1.05f, "crate_metal"), ("leg.b.crates.2", 54f, 56f, 55.6f, 57.6f, 1.1f, "crate_metal"),
            ("leg.b.lorry", 60f, 49f, 64f, 51.4f, 2.3f, "van_boards"),
            ("terrace.crates", 44f, 75f, 45.6f, 76.6f, 1.1f, "crate_metal"), ("terrace.crates.2", 36f, 80f, 37.4f, 81.4f, 1.1f, "crate_wood"),
            ("terrace.snowcat", 40f, 92.6f, 43.6f, 94.8f, 2.1f, "van_boards"), ("terrace.drift", 60f, 92f, 63.4f, 93.6f, 0.95f, "snow"),
            ("terrace.stores", 58f, 74f, 59.6f, 75.4f, 1.05f, "crate_wood"),
            ("summit.drift", 9f, 119f, 12.4f, 120.4f, 0.95f, "snow"), ("summit.crates", 24f, 123f, 25.6f, 124.6f, 1.1f, "crate_metal"),
            ("summit.hut", 59f, 112.6f, 65f, 117.6f, 2.7f, "shed_iron"), ("summit.drift.2", 64f, 124f, 67.4f, 125.6f, 0.9f, "snow"),
        ];
        foreach ((string id, float x0, float z0, float x1, float z1, float high, string texture) in things)
        {
            s.Stand("cover." + id, x0, z0, x1, z1, high, texture, texture == "snow" ? 2f : 1.2f);
        }

        // The snow shed over the first leg: posts down both sides and an iron roof, drifted over.
        const float ShedWest = 24.4f, ShedEast = 45.6f, ShedHigh = 3.3f;
        for (int i = 0; i < 5; i++)
        {
            float x = ShedWest + 0.3f + i * 5.2f;
            s.Stand($"shed.post.north.{i + 1}", x - 0.14f, Z2 + 0.5f, x + 0.14f, Z2 + 0.78f, ShedHigh, "wood_dark");
            s.Stand($"shed.post.south.{i + 1}", x - 0.14f, Z3 - 0.78f, x + 0.14f, Z3 - 0.5f, ShedHigh, "wood_dark");
        }

        // The roof is cut where the ground is, so each piece is lit by what is under it.
        foreach ((float x0, float x1) in ((float, float)[])[(ShedWest, 30f), (30f, 38f), (38f, ShedEast)])
        {
            s.Show($"shed.roof.{x0:0}", x0, Z2 + 0.3f, x1, 36f, ShedHigh, ShedHigh + 0.22f, "shed_iron", 2f);
            s.Show($"shed.roof.{x0:0}.south", x0, 36f, x1, Z3 - 0.3f, ShedHigh, ShedHigh + 0.22f, "shed_iron", 2f);
            s.Show($"shed.snow.{x0:0}", x0 + 0.2f, Z2 + 0.4f, x1 - 0.2f, 35.4f, ShedHigh + 0.22f, ShedHigh + 0.5f, "snow", 2f);
        }

        // The tunnel: two lamps in cages, and a sign over each mouth.
        b.Lamp("tunnel.lamp.west", s.At(34f, 54f, "tunnel.lamp.west"), new Vector3(34f, LegBY + 3.2f, 54f), WarmLamp * 0.8f, 8f);
        b.Lamp("tunnel.lamp.east", s.At(42f, 54f, "tunnel.lamp.east"), new Vector3(42f, LegBY + 3.2f, 54f), WarmLamp * 0.8f, 8f);
        s.Show("tunnel.sign.west", TunnelWest - 0.12f, TunnelNorth + 1.5f, TunnelWest - 0.05f, TunnelSouth - 1.5f, 3.5f, 4.1f, "sign_danger", 2f);
        s.Show("tunnel.sign.east", TunnelEast + 0.05f, TunnelNorth + 1.5f, TunnelEast + 0.12f, TunnelSouth - 1.5f, 3.5f, 4.1f, "sign_danger", 2f);

        // A gate frame at the foot of every ramp: two posts and a striped bar raised over the way.
        for (int i = 0; i < Gaps.Count; i++)
        {
            (float x0, float z0, float x1, _) = Gaps[i];
            float z = z0 - 0.9f;
            s.Stand($"gate.{i + 1}.post.west", x0 + 0.1f, z - 0.15f, x0 + 0.4f, z + 0.15f, 3.4f, "hull_rust");
            s.Stand($"gate.{i + 1}.post.east", x1 - 0.4f, z - 0.15f, x1 - 0.1f, z + 0.15f, 3.4f, "hull_rust");
            s.Show($"gate.{i + 1}.bar", x0 + 0.4f, z - 0.08f, x1 - 0.4f, z + 0.08f, 3.1f, 3.3f, "hazard_stripes", 1f);
        }

        // Lamps where people stand about: the station's door, the head of the road, the staff block's door.
        b.Lamp("forecourt.lamp", s.At(27f, 11f, "forecourt.lamp"), new Vector3(25.7f, StationY + 3f, 11f), WarmLamp, 10f);
        b.Lamp("staff.door.lamp", s.At(31.4f, 83f, "staff.door.lamp"), new Vector3(30.7f, TerraceY + 2.8f, 83f), WarmLamp, 9f);

        // The cable car's pylon and its ropes, going down into the cloud north of the station.
        s.Show("pylon.leg.west", 13.6f, 1f, 14f, 1.4f, 0f, 9f, "mast_lattice", 3f);
        s.Show("pylon.leg.east", 16f, 1f, 16.4f, 1.4f, 0f, 9f, "mast_lattice", 3f);
        s.Show("pylon.head", 13.4f, 0.8f, 16.6f, 1.6f, 9f, 9.5f, "hull_rust", 2f);

        // The summit's masts and vanes: thin things against the sky.
        foreach ((string id, float x, float z, float high) in ((string, float, float, float)[])[("mast.a", 58f, 121f, 9f), ("mast.b", 66f, 113f, 7f), ("mast.c", 54f, 146f, 11f)])
        {
            s.Show("summit." + id, x - 0.12f, z - 0.12f, x + 0.12f, z + 0.12f, 0f, high, "mast_lattice", 3f);
            s.Show("summit." + id + ".vane", x - 0.7f, z - 0.05f, x + 0.7f, z + 0.05f, high, high + 0.25f, "gun_steel", 1f);
        }

        // The mountain beyond the land: rock up both sides and above the dome, falling away behind you.
        b.Scenery("mountain.west", s.Far, new Vector3(-0.8f, -4f, -8f), new Vector3(-0.5f, SummitY + 20f, LandZ + 8f), "rock_wet", 8f);
        b.Scenery("mountain.east", s.Far, new Vector3(LandX + 0.5f, -4f, -8f), new Vector3(LandX + 0.8f, SummitY + 16f, LandZ + 8f), "rock_wet", 8f);
        b.Scenery("mountain.south", s.Far, new Vector3(-8f, SummitY - 2f, LandZ + 0.5f), new Vector3(LandX + 8f, SummitY + 26f, LandZ + 0.8f), "rock_wet", 8f);
    }
}
