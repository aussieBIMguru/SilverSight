using System.Numerics;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// The test bay for Haoran's twins (HOTEL, R70): the ballroom (<see cref="Ballroom"/>) as the mission will have it, and a room outside its
/// window with a vest in it. Step through, drop down, and there is no way back.
/// </summary>
public static class TwinsBay
{
    /// <summary>The bay name that asks for it, and the pad it starts at.</summary>
    public const string Bay = "twins", StartPad = "bay.twins";

    /// <summary>The same, for trying Yang alone: her sister comes down, and has had enough.</summary>
    public const string YangBay = "yang", YangPad = "bay.yang";

    /// <summary>The room outside the window, and the vest in it.</summary>
    public const string Outside = "outside", Vest = "outside.vest";

    /// <summary>How far above the ballroom's floor the window is: too far to climb back, and not far enough to hurt.</summary>
    public const float WindowUp = 2.2f;

    /// <summary>Spare rounds for the Wren the player starts with. A first guess: a scripted player once used up all of 187.</summary>
    public const int SpareRounds = 240;

    private static readonly RoomLook Bare = new("concrete_wall", "concrete_floor", "concrete_wall");

    /// <summary>Builds the bay. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    /// <param name="problems">What the builder could not do.</param>
    /// <param name="yangAlone">Whether it is for Yang alone (<see cref="YangBay"/>).</param>
    public static LevelDef Build(out IReadOnlyList<string> problems, bool yangAlone = false)
    {
        LevelBuilder b = new("twins-bay");
        Ballroom.Add(b, Vector3.Zero);

        const float south = Ballroom.Depth;
        b.Box(Outside, -3f, south + 0.2f, 3f, south + 5.2f, WindowUp, WindowUp + 3f, Bare, room => room with { Ambient = new Vector3(0.24f, 0.24f, 0.3f) });
        b.Doorway(Outside, Ballroom.Hall, new Vector2(0f, south + 0.1f), 2f, 2.2f, Bare);
        b.Lamp("outside.lamp", Outside, new Vector3(0f, WindowUp + 2.95f, south + 3f), new Vector3(0.7f, 0.75f, 0.95f), 6f);
        b.Pad(yangAlone ? YangPad : StartPad, Outside, new Vector3(0f, WindowUp, south + 4.2f), 0f);
        b.Item(Vest, Outside, new Vector3(1.6f, WindowUp, south + 2.6f), ItemKind.Armour);

        b.Mission = new MissionDef("TWINS")
        {
            Goggles = new GogglesDef(),
            PowerCuts = [Ballroom.Dark],
            Twins = yangAlone ? Ballroom.Twins with { YinYields = true, Greeting = [] } : Ballroom.Twins,
            RadioVoice = Carrier.EagleRadio,
            Loadout = [new LoadoutItem("wren9_s") { Spare = SpareRounds }],
            Objectives = [new ObjectiveDef("twins", ObjectiveKind.Duel, "Get the better of the twins")],
        };

        problems = b.Problems;
        return b.Build();
    }
}
