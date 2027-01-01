using System.Numerics;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// The test bay for things to pick up (R61): every weapon, then the things missions are about that have a look of their own,
/// in one row along a wall, to see that each is what it says it is. You start with nothing, or a gun would be drawn as its rounds.
/// </summary>
/// <remarks>X runs east along the row, Z south; the row is by the north wall and you stand south of it.</remarks>
public static class PickupsBay
{
    /// <summary>The bay name that asks for it, and the pad it starts at.</summary>
    public const string Bay = "pickups", StartPad = "bay.pickups";

    /// <summary>How far apart they lie, where along Z, and how high, in metres.</summary>
    public const float Apart = 1.2f, RowZ = 1.2f, RowY = 0.9f;

    private const float Deep = 6f, Top = 3.2f;
    private static readonly RoomLook Plain = new("wall_office", "floor_tiles", "ceiling_panels");
    private static readonly Vector3 LampColour = new(0.95f, 0.9f, 0.8f), Grey = new(0.4f, 0.4f, 0.42f);

    /// <summary>Every weapon, in the order it lies, from the west.</summary>
    public static IReadOnlyList<string> Weapons { get; } =
    [
        .. new[]
        {
            Arsenal.Wren9, Arsenal.HaldenS, Arsenal.Crimson8, Arsenal.Crimson8Quiet, Arsenal.OpusMagnum, Arsenal.Krieg, Arsenal.KriegQuiet,
            Arsenal.KoltVarga74, Arsenal.Longacre, Arsenal.LongacreQuiet, Arsenal.Harrow12, Arsenal.Launcher, Arsenal.Knife, Arsenal.Grenade,
            Arsenal.StunGrenade, Arsenal.Coconut, Arsenal.Nightcap, Arsenal.Blinker, Arsenal.Cricket, Arsenal.DartPistol,
        }.Select(weapon => weapon.Id),
    ];

    /// <summary>One of each sort of thing a mission is about, in the order they lie, after the weapons.</summary>
    public static IReadOnlyList<string> Things { get; } =
    [
        Prison.Evidence, Lair.Letter, Archive.CarbonSheet, Train.Telegram, Siege.Plan, Safehouse.VisitorsBook, Haven.PillowCard, Shipyard.Matchbook,
        Caves.Evidence, Tower.Cheque, Airport.Tickets, Workshop.Knocker, Workshop.Nightingale,
    ];

    /// <summary>Where along X the thing at a place in the row lies, weapons first.</summary>
    public static float XOf(int place) => 1f + place * Apart;

    /// <summary>Builds the bay. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    public static LevelDef Build(out IReadOnlyList<string> problems)
    {
        LevelBuilder b = new("pickups-bay");
        int count = Weapons.Count + Things.Count;
        float wide = XOf(count);
        string room = b.Box("row", 0f, 0f, wide, Deep, 0f, Top, Plain, room => room with { Ambient = Grey });
        b.Pad(StartPad, room, new Vector3(XOf(3), 0f, Deep - 1f), 0f);
        for (int i = 0; i * 5f + 2.5f < wide; i++)
        {
            b.Lamp($"row.lamp.{i + 1}", room, new Vector3(i * 5f + 2.5f, Top - 0.05f, 2.6f), LampColour, 7f);
        }

        for (int i = 0; i < count; i++)
        {
            Vector3 at = new(XOf(i), RowY, RowZ);
            if (i < Weapons.Count)
            {
                b.Weapon($"row.{Weapons[i]}", room, at, Weapons[i]);
            }
            else
            {
                b.Item(Things[i - Weapons.Count], room, at, ItemKind.Quest);
            }
        }

        b.Mission = new MissionDef("PICKUPS") { StartsUnarmed = true };
        problems = b.Problems;
        return b.Build();
    }
}
