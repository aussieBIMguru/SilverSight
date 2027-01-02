using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// The test bay for HOTEL's own rules (R70): a room with the Overloader on a table, a corridor with a switchboard and a man who walks past
/// it, and a cleaners' cradle at the far end that goes down the outside. The mission builds the same cradle (<see cref="AddCradle"/>).
/// </summary>
/// <remarks>X runs east, Z south. The corridor runs east from the room; the cradle hangs off its east end.</remarks>
public static class WiringBay
{
    /// <summary>The bay name that asks for it, and the pad it starts at.</summary>
    public const string Bay = "wiring", StartPad = "bay.wiring";

    /// <summary>The corridor, the man in it and the board he passes, and the quest item the Overloader is.</summary>
    public const string Corridor = "corridor", Walker = "walker", Board = "corridor.board", Overloader = "hotel.overloader";

    /// <summary>The outside that the cradle goes down, and the device that sends it.</summary>
    public const string Outside = "drop", CradleLever = "cradle.lever";

    /// <summary>How high the rooms are above where the cradle stops, in metres.</summary>
    public const float Up = 12f;

    /// <summary>The ids of the cradle's props start so, at the top and where it stops.</summary>
    public const string CradleTop = "cradletop.", CradleProps = "cradle.";

    /// <summary>How big it is: half its length, how deep, how thick its floor is, and how high its rails.</summary>
    public const float CradleHalf = 1.5f, CradleDeep = 1.5f, CradleFloor = 0.16f, CradleRail = 1f;

    private static readonly RoomLook Plain = new("lacquer_red", "carpet_red", "ceiling_plaster"), Front = new("facade_town", "paving_wet", "facade_town");
    private static readonly Vector3 Lamp = new(0.95f, 0.85f, 0.7f);

    /// <summary>Builds the bay. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    public static LevelDef Build(out IReadOnlyList<string> problems)
    {
        LevelBuilder b = new("wiring-bay");
        string room = b.Box("room", 0f, 0f, 6f, 6f, Up, Up + 3f, Plain, Lit);
        string corridor = b.Box(Corridor, 6.2f, 1f, 24.2f, 5f, Up, Up + 3f, Plain, Lit);
        string side = b.Box("side", 12f, 5.2f, 18f, 10f, Up, Up + 3f, Plain, Lit);
        string outside = b.Box(Outside, 24.4f, -4f, 32f, 10f, 0f, Up + 4f, Front, room => room with
        {
            OpenSky = true, Ambient = new Vector3(0.3f, 0.3f, 0.36f), RailEdges = [0, 1, 2], RailHeight = 1.1f, LightCell = 3f, Fog = new FogDef(new Vector3(0.1f, 0.1f, 0.14f), 40f, 160f),
        });
        b.Doorway(room, corridor, new Vector2(6.1f, 3f), 1.4f, 2.2f, Plain);
        b.Doorway(corridor, side, new Vector2(15f, 5.1f), 1.4f, 2.2f, Plain);
        b.Doorway(corridor, outside, new Vector2(24.3f, 3f), 2f, 2.3f, Plain);
        b.Pad(StartPad, room, new Vector3(2f, Up, 3f), -90f);
        b.Item(Overloader, room, new Vector3(3.6f, Up, 1.6f), ItemKind.Quest);
        foreach ((string where, float x, float z) in new[] { (room, 3f, 3f), (corridor, 9f, 3f), (corridor, 15f, 3f), (corridor, 21f, 3f), (side, 15f, 7.6f) })
        {
            b.Lamp($"lamp.{where}.{x:0}", where, new Vector3(x, Up + 2.95f, z), Lamp, 9f);
        }

        AddBoard(b, Board, corridor, new Vector3(16f, Up + 1.35f, 1f), alongX: true, outwards: 1);
        b.Pad("walk.w", corridor, new Vector3(11f, Up, 2f), 90f);
        b.Pad("walk.e", corridor, new Vector3(21f, Up, 2f), -90f);
        b.Guard(Walker, corridor, new Vector3(20f, Up, 2f), -90f, new GuardDef(GuardKind.Officer, ["walk.w", "walk.e"]) { Gun = "wren9" }, "security");
        AddCradle(b, outside, new Vector3(24.4f, 0f, 3f), Up);

        b.Mission = new MissionDef("WIRING")
        {
            Overloader = new OverloaderDef(Overloader),
            Call = new CallDef([corridor, side]) { Seconds = 4f, LostSeconds = 1.5f },
            Favours = new FavoursDef(Favour.Lights, Favour.Distraction, Favour.Switchboard) { Counts = [5, 4, 3], From = "eagle", LandsSeconds = 0.8f, Switchboards = [new SwitchboardDef(Board, corridor, new Vector3(16f, Up + 1.35f, 1.12f))] },
            Cradle = new CradleDef(CradleProps, CradleLever, Up) { Top = CradleTop },
            Loadout = [new LoadoutItem("lullaby"), new LoadoutItem("mockingbird")],
            Objectives =
            [
                new ObjectiveDef("down", ObjectiveKind.Use, "Take the cradle down") { Targets = [CradleLever] },
                new ObjectiveDef("sightings", ObjectiveKind.Avoid, "Don't be seen more than once") { Rule = AvoidRule.Sightings, Allowed = [1, 1, 0], Until = "down" },
                new ObjectiveDef("call", ObjectiveKind.Avoid, "Let no call get out") { Rule = AvoidRule.CalledIn, Until = "down" },
            ],
        };

        problems = b.Problems;
        LevelDef built = b.Build();
        return built with { Sky = new SkyDef(new Vector3(0.02f, 0.025f, 0.06f), new Vector3(0.24f, 0.16f, 0.2f), -0.3f, "asphalt", built.Sky.SkyTexture) };
    }

    private static RoomDef Lit(RoomDef room) => room with { Ambient = new Vector3(0.26f, 0.22f, 0.2f) };

    /// <summary>A switchboard on a wall, as it is and as it is once it has blown (<see cref="SwitchboardDef"/>).</summary>
    /// <param name="b">The level.</param>
    /// <param name="id">Its id.</param>
    /// <param name="room">The room it is in.</param>
    /// <param name="at">Its middle, on the face of the wall.</param>
    /// <param name="alongX">Whether the wall runs east and west.</param>
    /// <param name="outwards">1 where the room is south or east of the wall, −1 where it is north or west.</param>
    public static void AddBoard(LevelBuilder b, string id, string room, Vector3 at, bool alongX, int outwards)
    {
        const float half = 0.3f, tall = 0.4f, thick = 0.1f;
        Vector3 one = at + (alongX ? new Vector3(-half, -tall, 0f) : new Vector3(0f, -tall, -half)), other = at + (alongX ? new Vector3(half, tall, outwards * thick) : new Vector3(outwards * thick, tall, half));
        Vector3 min = Vector3.Min(one, other), max = Vector3.Max(one, other);
        b.Shifts(id, room, min, max, "switchboard", half * 2f, 0f, solid: false);
        b.Shifts(id + SwitchboardDef.BlownSuffix, room, min, max, "switchboard_blown", half * 2f, 0f, solid: false);
    }

    /// <summary>
    /// The cradle, hung against a wall that runs north and south and faces east, at the top and where it stops; and the lever that sends it
    /// down, at its south end. It is stepped into from the west, and out of at its north end.
    /// </summary>
    /// <param name="b">The level.</param>
    /// <param name="room">The room it goes down through, whose floor is where it stops.</param>
    /// <param name="at">The middle of its west side, where it stops: on the floor, at the foot of the wall.</param>
    /// <param name="metres">How far it comes down.</param>
    public static void AddCradle(LevelBuilder b, string room, Vector3 at, float metres)
    {
        foreach ((string prefix, float up) in ((string, float)[])[(CradleTop, metres - CradleFloor), (CradleProps, 0f)])
        {
            Vector3 foot = at + new Vector3(0f, up, 0f);
            bool top = prefix == CradleTop;
            Part("floor", new(0f, 0f, -CradleHalf), new(CradleDeep, CradleFloor, CradleHalf), "gantry_grate");
            Part("rail.out", new(CradleDeep - 0.05f, CradleFloor, -CradleHalf), new(CradleDeep, CradleFloor + CradleRail, CradleHalf), "railing");
            Part("rail.s", new(0f, CradleFloor, CradleHalf - 0.05f), new(CradleDeep, CradleFloor + CradleRail, CradleHalf), "railing");
            if (top)
            {
                // Shut where there is nothing to step out to.
                Part("rail.n", new(0f, CradleFloor, -CradleHalf), new(CradleDeep, CradleFloor + CradleRail, -CradleHalf + 0.05f), "railing");
            }

            Part("box", new(CradleDeep - 0.45f, CradleFloor, CradleHalf - 0.35f), new(CradleDeep - 0.1f, CradleFloor + 0.95f, CradleHalf - 0.08f), "gun_steel");
            foreach (int end in (int[])[-1, 1])
            {
                // Its ropes: long enough that nobody sees the end of them.
                float z = end * (CradleHalf - 0.1f);
                b.Shifts($"{prefix}rope.{end}", room, foot + new Vector3(CradleDeep - 0.14f, CradleFloor, z - 0.03f), foot + new Vector3(CradleDeep - 0.08f, CradleFloor + (top ? 6f : metres + 6f), z + 0.03f), "gun_black", 1f, 0f, solid: false);
            }

            void Part(string id, Vector3 min, Vector3 max, string texture) => b.Shifts(prefix + id, room, foot + min, foot + max, texture, 1f, 0f, solid: true);
        }

        b.Device(new DeviceDef
        {
            Id = CradleLever, Room = room, Kind = DeviceKind.Recorder, Position = at + new Vector3(CradleDeep - 0.27f, metres + 0.95f, CradleHalf - 0.36f), UseSeconds = 0.8f, Bare = true, Armoured = true,
            Says = new DeviceWords("LOWER THE CRADLE", "IT WON'T GO ANY FURTHER", string.Empty),
        });
    }
}
