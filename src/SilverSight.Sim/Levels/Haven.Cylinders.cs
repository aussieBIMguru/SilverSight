using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// A corridor off each corner, the launch cylinder at the end of it, and the way back in a storey lower. All three cylinders are the same
// shaft with the same missile in it, and each has a different way down: a stair round the wall, two ladders, and a tunnel in the concrete.
public static partial class Haven
{
    /// <summary>Half the width of a shaft, and from its middle to the outside of the gantry round it.</summary>
    public const float ShaftHalf = 3f, GantryOut = 5.6f;

    /// <summary>The middle of each cylinder in plan: south, west and north.</summary>
    public static IReadOnlyList<Vector2> Cylinders { get; } = [new(0f, 45f), new(-45f, 0f), new(0f, -45f)];

    /// <summary>The height of each hatch's gantry: a storey under the corridor that leads to it.</summary>
    public static IReadOnlyList<float> HatchFloors { get; } = [Second, Third, Bottom];

    /// <summary>The room a hatch is reached from in each.</summary>
    public static IReadOnlyList<string> HatchRooms { get; } = ["silo.1.n", "silo.2.n", "silo.3.s"];

    /// <summary>The shaft of a cylinder, 1 to 3.</summary>
    public static string ShaftOf(int cylinder) => $"silo.{cylinder}.shaft";

    private static string Gantry(int cylinder, string side) => $"silo.{cylinder}.{side}";

    /// <summary>What the ids of a cylinder's missile start with: what is seen, and what stops a bullet.</summary>
    public static string MissileOf(int cylinder) => $"missile.{cylinder}.";

    private static string MissileStops(int cylinder) => $"missile.stop.{cylinder}.";

    /// <summary>How far under its hatch's gantry a missile's foot is, how long it is, and half its width.</summary>
    public const float MissileUnder = 6f, MissileLong = 19f, MissileHalf = 1.5f;

    /// <summary>How far under the gantry the shaft goes, and where it ends: open to the sky.</summary>
    private const float ShaftUnder = 9f, ShaftTop = 5f;

    private static void BuildCorridors(LevelBuilder b)
    {
        // First: the offices and the mess.
        const float y1 = First, y2 = Second, y3 = Third;
        b.Box(HallOne, 12.5f, 17.3f, 16.5f, 44.5f, y1, y1 + High, White, Clean);
        b.Doorway(CornerOne, HallOne, new Vector2(14.5f, 17.15f), 2f, 2.4f, Frame, Slides);
        b.Box(Offices, 3f, 20f, 12.2f, 29f, y1, y1 + High, White, Clean);
        b.Box(Mess, 16.8f, 24f, 25f, 34f, y1, y1 + High, Warm, Clean);
        b.Doorway(HallOne, Offices, new Vector2(12.35f, 26.4f), 1.5f, 2.3f, Frame, Slides);
        b.Doorway(HallOne, Mess, new Vector2(16.65f, 29f), 1.5f, 2.3f, Frame, Slides);
        b.Box(StubOne, 5.9f, 40.5f, 12.2f, 44.5f, y1, y1 + High, Raw, Rough);
        b.Doorway(HallOne, StubOne, new Vector2(12.35f, 42.5f), 2f, 2.4f, Frame, Slides);
        b.Box(BackOneA, -16.5f, 39.4f, -5.9f, 42.4f, y2, y2 + 3f, Raw, Rough);
        b.Box(BackOneB, -16.5f, 17.3f, -12.5f, 39.4f, y2, y2 + 3f, Raw, Rough);
        b.Link(BackOneA, BackOneB);
        b.Doorway(BackOneB, CornerTwo, new Vector2(-14.5f, 17.15f), 2f, 2.4f, Frame, Slides);

        // Second: gardens under lamps, and the residences across from them.
        b.Box(HallTwo, -47f, 12.5f, -17.3f, 16.5f, y2, y2 + High, White, Clean);
        b.Doorway(CornerTwo, HallTwo, new Vector2(-17.15f, 14.5f), 2f, 2.4f, Frame, Slides);
        b.Box(Garden, -38f, 16.8f, -24f, 25f, y2, y2 + High, White, room => Clean(room) with { RailHeight = 2.6f });
        b.Doorway(HallTwo, Garden, new Vector2(-34f, 16.65f), 1.5f, 2.3f, Frame, Slides);
        b.Doorway(HallTwo, ResidenceHigh, new Vector2(-22.5f, 12.35f), 1.5f, 2.3f, Frame, Slides);
        b.Box(StubTwo, -47f, 5.9f, -43f, 12.2f, y2, y2 + High, Raw, Rough);
        b.Doorway(HallTwo, StubTwo, new Vector2(-45f, 12.35f), 2f, 2.4f, Frame, Slides);
        b.Box(BackTwoA, -39.1f, -16.5f, -35.5f, -3f, y3, y3 + 3f, Raw, Rough);
        b.Box(BackTwoB, -35.5f, -16.5f, -17.3f, -12.5f, y3, y3 + 3f, Raw, Rough);
        b.Link(BackTwoA, BackTwoB);
        b.Doorway(BackTwoB, CornerThree, new Vector2(-17.15f, -14.5f), 2f, 2.4f, Frame, Slides);
        b.Doorway(BackTwoB, ResidenceLow, HomeLowDoor, 1.6f, 2.3f, Frame, Hazard);

        // Third: what keeps the other two alive.
        b.Box(HallThree, -16.5f, -47f, -12.5f, -17.3f, y3, y3 + High, Raw, room => Rough(room) with { Ambient = new Vector3(0.27f, 0.27f, 0.29f) });
        b.Doorway(CornerThree, HallThree, new Vector2(-14.5f, -17.15f), 2f, 2.4f, Frame, Slides);
        b.Box(Plant, -27f, -33f, -16.8f, -22f, y3, y3 + 4.4f, Raw, room => Rough(room) with { Hum = 0.9f });
        b.Box(Laboratory, -12.2f, -31f, -4f, -21f, y3, y3 + High, White, Clean);
        b.Doorway(HallThree, Plant, new Vector2(-16.65f, -30f), 1.5f, 2.3f, Frame, Slides);
        b.Doorway(HallThree, Laboratory, new Vector2(-12.35f, -25f), 1.5f, 2.3f, Frame, Slides);
        b.Box(StubThree, -12.2f, -47f, -5.9f, -43f, y3, y3 + High, Raw, Rough);
        b.Doorway(HallThree, StubThree, new Vector2(-12.35f, -45f), 2f, 2.4f, Frame, Slides);
        b.Box(BackThreeA, 9.2f, -37.1f, 16.5f, -34f, Bottom, Bottom + 3f, Raw, Rough);
        b.Box(BackThreeB, 12.5f, -34f, 16.5f, -17.3f, Bottom, Bottom + 3f, Raw, Rough);
        b.Link(BackThreeA, BackThreeB);
        b.Doorway(BackThreeB, CornerFour, new Vector2(14.5f, -17.15f), 2f, 2.4f, Frame, Slides);
    }

    private static void BuildCylinders(LevelBuilder b)
    {
        for (int i = 1; i <= Cylinders.Count; i++)
        {
            BuildShaft(b, i);
        }

        BuildStairRound(b);
        BuildLadders(b);
        BuildTunnel(b);
    }

    /// <summary>A shaft from under the engines to the sky, and what stands in it. Two of its edges are in two lengths, for the gantries that open onto only part of a side.</summary>
    private static void BuildShaft(LevelBuilder b, int cylinder)
    {
        Vector2 at = Cylinders[cylinder - 1];
        float hatch = HatchFloors[cylinder - 1], foot = hatch - MissileUnder;
        b.Room(Rough(new RoomDef
        {
            Id = ShaftOf(cylinder),
            Outline = [.. new Vector2[] { new(-ShaftHalf, -ShaftHalf), new(ShaftHalf, -ShaftHalf), new(ShaftHalf, -0.6f), new(ShaftHalf, ShaftHalf), new(0.6f, ShaftHalf), new(-ShaftHalf, ShaftHalf), new(-ShaftHalf, 0.6f) }.Select(point => at + point)],
            FloorY = hatch - ShaftUnder, CeilingY = ShaftTop, OpenSky = true, Look = new RoomLook("silo_wall", "trench_floor", "silo_wall"), FloorAnchor = at,
        }) with { LightCell = 2f, SceneryInside = false, Echo = 0.9f, Ambient = new Vector3(0.36f, 0.36f, 0.39f), Fog = new FogDef(new Vector3(0.1f, 0.1f, 0.13f), 30f, 140f) });

        // Floodlit from the corners, every storey or so, and each shaft in a colour of its own: amber, cold and red.
        Vector3 flood = cylinder switch { 1 => WorkLamp, 2 => ColdLamp, _ => new Vector3(1.25f, 0.5f, 0.4f) } * 1.25f;
        for (int i = 0; i < 4; i++)
        {
            float up = hatch - 4f + i * 5.5f, side = i % 2 == 0 ? 1f : -1f, corner = ShaftHalf - 0.35f;
            foreach (float s in (float[])[1f, -1f])
            {
                Vector3 lamp = new(at.X + corner * s, up, at.Y + corner * s * side);
                b.Scenery($"silo.{cylinder}.flood.{i + 1}.{(s > 0f ? "a" : "b")}", ShaftOf(cylinder), lamp - new Vector3(0.22f, 0.16f, 0.22f), lamp + new Vector3(0.22f, 0.16f, 0.22f), "lamp_white_glow", 0.5f);
                b.BareLamp($"silo.{cylinder}.flood.{i + 1}.{(s > 0f ? "a" : "b")}.light", ShaftOf(cylinder), new Vector3(at.X + 2.3f * s, up, at.Y + 2.3f * s * side), flood, 9f);
            }
        }

        // What stops a bullet is one box; what is seen is eight-sided.
        b.Add(new PropDef(MissileStops(cylinder) + "body", ShaftOf(cylinder), new Vector3(at.X - 1.3f, foot, at.Y - 1.3f), new Vector3(at.X + 1.3f, foot + 16f, at.Y + 1.3f), "missile_skin", 3.2f) { Model = PropModels.Unseen });
        (float From, float To, float Half, string Skin)[] parts =
        [
            (-1.1f, 0f, 1.05f, "gun_steel"), (0f, 1.2f, MissileHalf + 0.12f, "hazard_stripes"), (1.2f, 15f, MissileHalf, "missile_skin"), (15f, 16.4f, 1.25f, "missile_nose"), (16.4f, 17.8f, 0.85f, "missile_nose"), (17.8f, MissileLong, 0.4f, "missile_nose"),
        ];
        for (int i = 0; i < parts.Length; i++)
        {
            (float from, float to, float half, string skin) = parts[i];
            Round($"{i + 1}", foot + from, foot + to, half, skin, skin == "hazard_stripes" ? 1f : 2.4f);
        }

        // Eight-sided: four boxes through each other, each as wide as one face. (Two square ones made a star, with an edge towards the player.)
        void Round(string id, float from, float to, float half, string skin, float metres)
        {
            float face = half * MathF.Tan(MathF.PI / 8f);
            foreach (float yaw in (float[])[0f, 45f, 90f, 135f])
            {
                b.Shifts($"{MissileOf(cylinder)}{id}.{yaw:0}", ShaftOf(cylinder), new Vector3(at.X - face, from, at.Y - half), new Vector3(at.X + face, to, at.Y + half), skin, metres, yaw, solid: false);
            }
        }

        // Its number, over the hatch and on the other side, and a red band above it.
        foreach (float s in (float[])[-1f, 1f])
        {
            float face = at.Y + s * (MissileHalf + 0.01f);
            b.Staged($"{MissileOf(cylinder)}number.{(s < 0f ? "n" : "s")}", ShaftOf(cylinder), new Vector3(at.X - 0.6f, hatch + 2.5f, face - 0.01f), new Vector3(at.X + 0.6f, hatch + 3.7f, face + 0.01f), $"sign_outpost_{cylinder}", 1.2f);
        }

        Round("band", hatch + 4.2f, hatch + 4.8f, MissileHalf + 0.02f, "cloth_red", 1f);

        // The table it stands on, and the light under it.
        b.Scenery($"silo.{cylinder}.table", ShaftOf(cylinder), new Vector3(at.X - 2.2f, foot - 1.5f, at.Y - 2.2f), new Vector3(at.X + 2.2f, foot - 1.1f, at.Y + 2.2f), "crane_steel", 2f);
        b.BareLamp($"silo.{cylinder}.under", ShaftOf(cylinder), new Vector3(at.X + 2.2f, foot - 2f, at.Y + 2.2f), WorkLamp, 9f);
    }

    private static RoomDef Railed(RoomDef room) => Rough(room) with { Hum = 0.5f, Echo = 0.8f };

    /// <summary>A length of gantry at a cylinder, from the shaft's middle.</summary>
    private static string Deck(LevelBuilder b, int cylinder, string side, float x0, float z0, float x1, float z1, float y, float top)
    {
        Vector2 at = Cylinders[cylinder - 1];
        return b.Box(Gantry(cylinder, side), at.X + x0, at.Y + z0, at.X + x1, at.Y + z1, y, top, Steel, Railed);
    }

    /// <summary>The gantry a hatch is reached from, open all the way up as the shaft is: the whole of the missile is seen from it, and seen to go.</summary>
    private static string Hatchway(LevelBuilder b, int cylinder, string side, float z0, float z1, float y)
    {
        Vector2 at = Cylinders[cylinder - 1];
        return b.Box(Gantry(cylinder, side), at.X - ShaftHalf, at.Y + z0, at.X + ShaftHalf, at.Y + z1, y, ShaftTop, Steel, room => Railed(room) with { OpenSky = true, Ambient = new Vector3(0.3f, 0.3f, 0.33f) });
    }

    /// <summary>Steps along one side of a cylinder, from its middle.</summary>
    private static IReadOnlyList<string> Down(LevelBuilder b, int cylinder, string id, Vector2 corner, Vector2 along, Vector2 across, int count, float fromY) =>
        b.Steps(Gantry(cylinder, id), Cylinders[cylinder - 1] + corner, along, across, GantryOut - ShaftHalf, count, Tread, fromY, -Rise, fromY + High, Steel, Railed);

    /// <summary>South: a stair round the wall, three sides of the shaft, and the hatch on the fourth. In from the east, out to the west.</summary>
    private static void BuildStairRound(LevelBuilder b)
    {
        const float a = ShaftHalf, c = GantryOut, flat = 0.6f;
        float y = First;
        string shaft = ShaftOf(1), east = Deck(b, 1, "e", a, -c, c, -flat, y, y + High);
        b.Doorway(StubOne, east, new Vector2(5.75f, 42.5f), 2f, 2.4f, Frame, Slides);
        b.Link(east, shaft, fence: true);

        IReadOnlyList<string> first = Down(b, 1, "e.step", new Vector2(a, -flat), Vector2.UnitY, Vector2.UnitX, 12, y);
        y -= 12 * Rise;
        string southEast = Deck(b, 1, "se", a, a, c, c, y, y + High), south = Deck(b, 1, "s", flat, a, a, c, y, y + High);
        IReadOnlyList<string> second = Down(b, 1, "s.step", new Vector2(flat, a), -Vector2.UnitX, Vector2.UnitY, 12, y);
        y -= 12 * Rise;
        string southWest = Deck(b, 1, "sw", -c, a, -a, c, y, y + High), west = Deck(b, 1, "w", -c, flat, -a, a, y, y + High);
        IReadOnlyList<string> third = Down(b, 1, "w.step", new Vector2(-c, flat), -Vector2.UnitY, Vector2.UnitX, 11, y);
        string north = Hatchway(b, 1, "n", -c, -a, Second),northWest = Deck(b, 1, "nw", -c, -c, -a, -a + 0.3f, Second, Second + High);

        foreach ((string one, string other) in ((string, string)[])
            [(east, first[0]), (first[^1], southEast), (southEast, south), (south, second[0]), (second[^1], southWest), (southWest, west), (west, third[0]), (third[^1], northWest), (northWest, north)])
        {
            b.Link(one, other);
        }

        foreach (string side in (string[])[south, west, north])
        {
            b.Link(side, shaft, fence: true);
        }

        b.Doorway(northWest, BackOneA, OutOfOne, 1.8f, 2.4f, Frame, Hazard);
    }

    /// <summary>West: two ladders, from the corridor's gantry to one halfway and from that to the hatch's. In from the south, out to the east.</summary>
    private static void BuildLadders(LevelBuilder b)
    {
        const float a = ShaftHalf, c = GantryOut, half = (Second + Third) / 2f;
        string shaft = ShaftOf(2);
        string south = Deck(b, 2, "s", -a, a, a, c, Second, Second + High), southWest = Deck(b, 2, "sw", -c, a, -a, c, Second, Second + High);
        string west = Deck(b, 2, "w", -c, -a, -a, a, half, Second + High), northWest = Deck(b, 2, "nw", -c, -c, -a, -a, half, half + High);
        string north = Hatchway(b, 2, "n", -c, -a, Third),northEast = Deck(b, 2, "ne", a, -c, c, -a, Third, Third + High);
        b.Doorway(StubTwo, south, new Vector2(-45f, 5.75f), 2f, 2.4f, Frame, Slides);
        foreach ((string one, string other) in ((string, string)[])[(south, southWest), (southWest, west), (west, northWest), (northWest, north), (north, northEast)])
        {
            b.Link(one, other);
        }

        foreach (string side in (string[])[south, west, north])
        {
            b.Link(side, shaft, fence: true);
        }

        Vector2 at = Cylinders[1];
        b.Ladder("silo.2.ladder.1", west, at + new Vector2(-4.8f, a), at + new Vector2(-3.8f, a), half, Second, "ladder");
        b.Ladder("silo.2.ladder.2", north, at + new Vector2(-a, -4.8f), at + new Vector2(-a, -3.8f), Third, half, "ladder");
        b.Doorway(northEast, BackTwoA, OutOfTwo, 1.8f, 2.4f, Frame, Hazard);
    }

    /// <summary>North: half round the top, then a stair in a tunnel through the concrete, and out beside the engines. In from the west, out to the east.</summary>
    private static void BuildTunnel(LevelBuilder b)
    {
        const float a = ShaftHalf, c = GantryOut;
        Vector2 at = Cylinders[2];
        string shaft = ShaftOf(3);
        string west = Deck(b, 3, "w", -c, -a, -a, a, Third, Third + High), northWest = Deck(b, 3, "nw", -c, -c, -a, -a, Third, Third + High);
        string north = Deck(b, 3, "n", -a, -c, a, -a, Third, Third + High), northEast = Deck(b, 3, "ne", a, -c, c, -a, Third, Third + High);
        b.Doorway(StubThree, west, new Vector2(-5.75f, -45f), 2f, 2.4f, Frame, Slides);
        b.Box(TunnelTop, 5.9f, -50.6f, 8.9f, -47.6f, Third, Third + 3f, Raw, Rough);
        b.Doorway(northEast, TunnelTop, new Vector2(5.75f, -49.3f), 1.6f, 2.3f, Frame);
        IReadOnlyList<string> down = b.Steps("three.tunnel", new Vector2(5.9f, -47.6f), Vector2.UnitY, Vector2.UnitX, 3f, Risers, Tread, Third, -Rise, Third + 3f, Raw, Rough);
        b.Box(TunnelFoot, 3f, -37.1f, 8.9f, -34f, Bottom, Bottom + 3f, Raw, Rough);
        string southEast = Deck(b, 3, "se", a, a, c, at.Y * 0f + 7.9f, Bottom, Bottom + 3f), south = Hatchway(b, 3, "s", a, c, Bottom);
        b.Lamp("three.tunnel.lamp.1", down[7], new Vector3(7.4f, Third + 2.85f, -45.4f), RedLamp, 8f);
        b.Lamp("three.tunnel.lamp.2", down[25], new Vector3(7.4f, Third + 2.85f, -40f), RedLamp, 10f);
        foreach ((string one, string other) in ((string, string)[])[(west, northWest), (northWest, north), (north, northEast), (TunnelTop, down[0]), (down[^1], TunnelFoot), (TunnelFoot, southEast), (southEast, south)])
        {
            b.Link(one, other);
        }

        foreach (string side in (string[])[west, north, south])
        {
            b.Link(side, shaft, fence: true);
        }

        b.Doorway(TunnelFoot, BackThreeA, OutOfThree, 1.8f, 2.4f, Frame, Hazard);
    }
}
