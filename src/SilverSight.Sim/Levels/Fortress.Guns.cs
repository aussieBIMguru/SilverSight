using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The guns that work themselves: where each lies, and the panel it lies behind. The first is met alone, with two columns to stand behind,
// and heard from the steps before it can see anybody.
public static partial class Fortress
{
    /// <summary>The floor of a room as a place for a gun, where the walls are <see cref="LevelBuilder.North"/> and the rest.</summary>
    private const int Floor = -1;

    /// <summary>One gun's place: the wall it is in and how far along it, or the floor and where.</summary>
    /// <param name="Id">Its name.</param>
    /// <param name="Room">The room it comes out into.</param>
    /// <param name="Wall">The wall, or <see cref="Floor"/>.</param>
    /// <param name="At">Along a north or south wall, its X; along an east or west one, its Z; in a floor, its X.</param>
    /// <param name="Z">In a floor, its Z.</param>
    /// <param name="Yaw">In a floor, the way it faces as it comes up.</param>
    /// <param name="Friend">True for one that is only ever a friend.</param>
    /// <param name="Range">How far it sees. The court's are short, so that they are met one after another and not all at once from the doorway.</param>
    private sealed record Nest(string Id, string Room, int Wall, float At, float Z = 0f, float Yaw = 0f, bool Friend = false, float Range = 24f);

    private static readonly Nest[] Nests =
    [

        // It comes out as the player reaches the top of the steps, as Quill says that it is moving, and not while they are half way up.
        new("gun.gate", GateCourt, LevelBuilder.North, 34f, Range: 12f),
        new("gun.west", GunCourt, LevelBuilder.West, 73f, Range: 14f),
        new("gun.floor", GunCourt, Floor, 15f, 68.6f, -118f, Range: 15f),
        new("gun.south", GunCourt, LevelBuilder.South, 11f, Range: 11f),
        new("gun.villa.w", Upper, LevelBuilder.North, 6f, Range: 14f),
        new("gun.villa.e", Upper, LevelBuilder.North, 34f, Range: 14f),

        // Quill's: nobody meets one of these until it is on their side.
        new("ours.main", MainLab, LevelBuilder.South, -13f, Friend: true),
        new("ours.two", LabTwo, LevelBuilder.South, 0.4f, Friend: true),
        new("ours.reception", Reception, LevelBuilder.North, 43f, Friend: true),
        new("ours.upper", Upper, Floor, 20f, 31f, FaceSouth, Friend: true),
        new("ours.middle.w", Middle, Floor, 11f, 50.4f, FaceSouth, Friend: true),
        new("ours.middle.e", Middle, Floor, 31f, 50.4f, FaceSouth, Friend: true),
        new("ours.court", GunCourt, Floor, 21f, 77.6f, FaceWest, Friend: true),
        new("ours.garden", Garden, Floor, 26f, 93f, FaceSouth, Friend: true),
    ];

    /// <summary>The ids of the guns that are met as enemies.</summary>
    public static IReadOnlyList<string> EnemyGuns { get; } = [.. Nests.Where(nest => !nest.Friend).Select(nest => nest.Id)];

    /// <summary>Half the width of a panel, how high up a wall the middle of one is, and how thick it is, in metres.</summary>
    private const float PanelHalf = 0.6f, NestUp = 1.5f, PanelThick = 0.04f;

    /// <summary>How far out of its wall, or up from its floor, a gun comes; and how far back it lies.</summary>
    private const float ComesOut = 0.42f, ComesUp = 1.05f, LiesBack = 1.1f, LiesUnder = 1.7f;

    /// <summary>What a round from one does. A whole burst taken in the open is about half of somebody. By bots, not yet played.</summary>
    public const float GunDamage = 1.8f;

    /// <summary>Lays the panels, and says what lies behind them.</summary>
    private static DroneGunDef[] BuildGuns(LevelBuilder b)
    {
        List<DroneGunDef> guns = [];
        foreach (Nest nest in Nests)
        {
            RoomDef room = b.RoomOf(nest.Room)!;
            Vector2 low = room.Outline[0], high = room.Outline[2];
            float y = room.FloorY;
            string panel = nest.Id + ".panel";
            DroneGunDef gun = new(nest.Id, nest.Room, default) { Panel = panel, JoinsAfter = "hack", JoinsAfterSeconds = DoorSeconds, OnlyAsFriend = nest.Friend, RangeMetres = nest.Range, Damage = GunDamage };
            if (nest.Wall == Floor)
            {
                // A slab, with the dark of a shaft under it.
                b.Scenery(panel + ".hole", nest.Room, new Vector3(nest.At - PanelHalf, y + 0.004f, nest.Z - PanelHalf), new Vector3(nest.At + PanelHalf, y + 0.012f, nest.Z + PanelHalf), "gun_black", 1.2f);
                b.Staged(panel, nest.Room, new Vector3(nest.At - PanelHalf - 0.05f, y + 0.005f, nest.Z - PanelHalf - 0.05f), new Vector3(nest.At + PanelHalf + 0.05f, y + PanelThick, nest.Z + PanelHalf + 0.05f), room.Look.Floor, 1.3f);
                guns.Add(gun with { Pivot = new Vector3(nest.At, y + ComesUp, nest.Z), HiddenBy = new Vector3(0f, -LiesUnder, 0f), PanelTravel = new Vector3(PanelHalf * 2f + 0.1f, 0f, 0f), RestYawDegrees = nest.Yaw, ArcDegrees = 180f });
                continue;
            }

            (Vector2 face, Vector2 into, float yaw) = nest.Wall switch
            {
                LevelBuilder.North => (new Vector2(nest.At, low.Y), Vector2.UnitY, FaceSouth),
                LevelBuilder.South => (new Vector2(nest.At, high.Y), -Vector2.UnitY, FaceNorth),
                LevelBuilder.West => (new Vector2(low.X, nest.At), Vector2.UnitX, FaceEast),
                _ => (new Vector2(high.X, nest.At), -Vector2.UnitX, FaceWest),
            };
            Vector2 along = new(MathF.Abs(into.Y), MathF.Abs(into.X));
            void Square(string id, float half, float from, float to, string texture, bool staged)
            {
                Vector2 a = face - along * half + into * from, c = face + along * half + into * to;
                Vector3 min = new(MathF.Min(a.X, c.X), y + NestUp - half, MathF.Min(a.Y, c.Y)), max = new(MathF.Max(a.X, c.X), y + NestUp + half, MathF.Max(a.Y, c.Y));
                if (staged)
                {
                    b.Staged(id, nest.Room, min, max, texture, 1.3f);
                }
                else
                {
                    b.Scenery(id, nest.Room, min, max, texture, 1.3f);
                }
            }

            Square(panel + ".hole", PanelHalf, 0.004f, 0.012f, "gun_black", staged: false);
            Square(panel, PanelHalf + 0.04f, 0.005f, PanelThick, room.Look.Wall, staged: true);
            Vector2 pivot = face + into * ComesOut;
            guns.Add(gun with
            {
                Pivot = new Vector3(pivot.X, y + NestUp, pivot.Y), HiddenBy = new Vector3(-into.X * LiesBack, 0f, -into.Y * LiesBack), PanelTravel = new Vector3(along.X, 0f, along.Y) * (PanelHalf * 2f + 0.1f), RestYawDegrees = yaw,
            });
        }

        return [.. guns];
    }
}
