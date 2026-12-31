using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// The test bay for the dark (R44): a switch room with a breaker, a passage with nine offices either side,
/// and a hall with rows of desks and a stage whose lamps are on a supply of their own. Cut the power and
/// pull the goggles down.
/// </summary>
/// <remarks>X runs east, Z south. The switch room is in the south, the passage runs north from it to the hall.</remarks>
public static class BlackoutBay
{
    /// <summary>The bay name that asks for it, and the pad it starts at.</summary>
    public const string Bay = "blackout", StartPad = "bay.blackout";

    /// <summary>The breaker box, the power cut it makes, and the hall.</summary>
    public const string Breaker = "breaker", Cut = "building", Hall = "hall";

    /// <summary>Offices along each side of the passage.</summary>
    public const int OfficesASide = 9;

    private const float HallNorth = -(OfficesASide * (OfficeSize + Wall)) - 24f;
    private const float Top = 3f, HallTop = 9f, OfficeSize = 4f, Wall = 0.2f;
    private static readonly RoomLook Office = new("wall_office", "carpet_grey", "ceiling_panels");
    private static readonly RoomLook Plant = new("concrete_wall", "concrete_floor", "concrete_wall");
    private static readonly RoomLook Panelled = new("wall_panelled", "carpet_grey", "ceiling_plaster");
    private static readonly Vector3 Warm = new(0.95f, 0.9f, 0.78f), StageBlue = new(1.7f, 2.1f, 2.8f), Grey = new(0.42f, 0.42f, 0.44f);
    private static readonly DoorDef Swing = new(DoorKind.Swing, "door_wood", OpenSeconds: 0.6f);

    /// <summary>Builds the bay. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    public static LevelDef Build(out IReadOnlyList<string> problems)
    {
        LevelBuilder b = new("blackout-bay");
        const float length = OfficesASide * (OfficeSize + Wall) - Wall;
        string plant = b.Box("plant", -3f, 0.2f, 6f, 7f, 0f, Top, Plant, Lit);
        string passage = b.Box("passage", 0f, -length, 3f, 0f, 0f, Top, Office, Lit);
        b.Doorway(passage, plant, new Vector2(1.5f, 0.1f), 1.4f, 2.2f, Plant, Swing);
        b.Pad(StartPad, plant, new Vector3(1.5f, 0f, 5.6f), 0f);
        b.Lamp("lamp.plant", plant, new Vector3(1.5f, Top - 0.05f, 3.6f), Warm, 8f);
        b.Device(new DeviceDef { Id = Breaker, Room = plant, Position = new Vector3(5.9f, 1.4f, 3.6f), Kind = DeviceKind.BreakerBox });
        for (int i = 0; i < OfficesASide; i++)
        {
            float z1 = -length + i * (OfficeSize + Wall), z2 = z1 + OfficeSize, z = (z1 + z2) / 2f;
            Side("w", -OfficeSize - Wall, -Wall, -Wall / 2f);
            Side("e", 3f + Wall, 3f + Wall + OfficeSize, 3f + Wall / 2f);
            b.Lamp($"lamp.passage.{i}", passage, new Vector3(1.5f, Top - 0.05f, z), Warm, 6f);

            void Side(string side, float x1, float x2, float door)
            {
                string office = b.Box($"office.{side}.{i}", x1, z1, x2, z2, 0f, Top, Office, Lit);
                b.Doorway(passage, office, new Vector2(door, z), 1.1f, 2.1f, Office, i % 2 == 0 ? Swing : null);
                b.Lamp($"lamp.{side}.{i}", office, new Vector3((x1 + x2) / 2f, Top - 0.05f, z), Warm, 6f);
                b.Prop($"desk.{side}.{i}", office, new Vector3((x1 + x2) / 2f - 0.8f, 0f, z - 1.4f), new Vector3((x1 + x2) / 2f + 0.8f, 0.76f, z - 0.7f), "wood_polished");
            }
        }

        BuildHall(b, passage, -length);
        b.Mission = new MissionDef("BLACKOUT")
        {
            Goggles = new GogglesDef(),
            Feed = new LiveFeedDef(new Vector3(1.5f, 1.6f, HallNorth + 10f), "guard.stage")
            {
                Screens = [new LiveScreenDef("screen.w", Hall, new Vector3(-6.5f, 4.4f, HallNorth + 0.1f), Vector2.UnitY, 5f), new LiveScreenDef("screen.e", Hall, new Vector3(9.5f, 4.4f, HallNorth + 0.1f), Vector2.UnitY, 5f)],
            },
            PowerCuts = [new PowerCutDef(Cut) { Breaker = Breaker, Keeps = ["lamp.stage.w", "lamp.stage.e"], Message = "THE LIGHTS ARE OUT" }],
            Loadout = [new LoadoutItem("longacre_s"), new LoadoutItem("crimson8"), new LoadoutItem("flashbang", 4)],
        };

        problems = b.Problems;
        return b.Build();
    }

    // Thirty metres by twenty-four, with a stage at the far end, six rows of desks, and men on beats between them.
    private static void BuildHall(LevelBuilder b, string passage, float southZ)
    {
        const float west = -13.5f, east = 16.5f, deep = 24f;
        float z2 = southZ - Wall, z1 = z2 - deep;
        string hall = b.Box(Hall, west, z1, east, z2, 0f, HallTop, Panelled, Lit);
        b.Doorway(hall, passage, new Vector2(1.5f, southZ - Wall / 2f), 1.8f, 2.3f, Panelled, Swing);
        b.Prop("stage", hall, new Vector3(-5f, 0f, z1), new Vector3(8f, 0.9f, z1 + 4f), "wood_dark");
        b.Lamp("lamp.stage.w", hall, new Vector3(-3f, 4.2f, z1 + 4.6f), StageBlue, 9f);
        b.Lamp("lamp.stage.e", hall, new Vector3(6f, 4.2f, z1 + 4.6f), StageBlue, 9f);
        for (int lamp = 0; lamp < 6; lamp++)
        {
            b.Lamp($"lamp.hall.{lamp}", hall, new Vector3(-8.5f + lamp % 3 * 10f, HallTop - 0.05f, z1 + 8f + lamp / 3 * 9f), Warm, 13f);
        }

        for (int row = 0; row < 6; row++)
        {
            float z = z1 + 7f + row * 2.6f;
            b.Prop($"row.{row}.w", hall, new Vector3(-11f, 0f, z), new Vector3(0f, 0.95f, z + 0.6f), "wood_polished");
            b.Prop($"row.{row}.e", hall, new Vector3(3f, 0f, z), new Vector3(14f, 0.95f, z + 0.6f), "wood_polished");
        }

        b.Pad("beat.1", hall, new Vector3(-12.4f, 0f, z1 + 11f), 180f);
        b.Pad("beat.2", hall, new Vector3(15.2f, 0f, z1 + 11f), 180f);
        b.Guard("guard.beat", hall, new Vector3(-12.4f, 0f, z1 + 11f), 180f, new GuardDef(GuardKind.Soldier, Route: ["beat.1", "beat.2"]));
        b.Guard("guard.aisle", hall, new Vector3(1.5f, 0f, z1 + 8f), 180f, new GuardDef(GuardKind.Soldier));
        b.Guard("guard.stage", hall, new Vector3(1.5f, 0f, z1 + 5.5f), 180f, new GuardDef(GuardKind.Officer));
    }

    private static RoomDef Lit(RoomDef room) => room with { Ambient = Grey };
}