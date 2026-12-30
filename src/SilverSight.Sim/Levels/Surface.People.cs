using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// Who is on the ice: those already running at you as your boots touch, the garrisons of the three outposts, and all those who come as one
// after another goes quiet. Every number of men is a first guess, not yet played.
public static partial class Surface
{
    private const float FaceNorth = 0f, FaceWest = 90f, FaceSouth = 180f, FaceEast = -90f;

    private const string FromAgent = "agent", FromSecret = "secret", FromCovert = "covert", Parka = "arctic_guard", Hooded = "arctic_rider", Indoor = "garrison", IndoorOfficer = "garrison_officer";

    /// <summary>Those who are after you from the first moment.</summary>
    private const int Welcome = 10;

    /// <summary>The waves that come over the snow after one outpost, after two, after all three, and while the worm works: four hiding places each.</summary>
    private static readonly int[] AfterFirst = [40, 41, 42, 43], AfterSecond = [44, 45, 46, 47], AfterThird = [48, 49, 50, 51], LastStand = [52, 53, 54, 55];

    /// <summary>The four lanes behind the ice, where nobody on the field can see into: the middle of a pair of men in each.</summary>
    private static readonly Vector2[] Lanes = [new(4f, -5f), new(146f, -5f), new(5f, 102.6f), new(145f, 102.6f)];

    /// <summary>How far off a noise can be for a man in an outpost to leave it, in metres: three garrisons, and one of them is being called on.</summary>
    private const float Hears = 26f;

    private static void BuildPeople(Field field)
    {
        LevelBuilder b = field.Builder;

        // Coming at you from the start.
        (float X, float Z, string From)[] welcome = [(70f, 48f, FromAgent), (82f, 47f, FromAgent), (52f, 60f, FromAgent), (99f, 61f, FromAgent), (75f, 34f, FromCovert), (90f, 67f, FromCovert)];
        for (int i = 0; i < welcome.Length; i++)
        {
            Out(field, $"field.{i + 1}", welcome[i].X, welcome[i].Z, FaceSouth, new GuardDef(Wave: Welcome) { From = welcome[i].From });
        }

        Lots(field, "first", AfterFirst, 1);
        Lots(field, "second", AfterSecond, 2);
        Lots(field, "third", AfterThird, 2);
        Lots(field, "stand", LastStand, 3, FromSecret);

        // The men on the ropes, who are nowhere until their helicopter hangs over the field, and those on the snowmobiles.
        foreach ((string id, int wave, int men) in ((string, int, int)[])[("ropes.1", FirstRopes, 3), ("ropes.2", SecondRopes, 4), ("ropes.3", ThirdRopes, 4)])
        {
            for (int i = 0; i < men; i++)
            {
                Out(field, $"{id}.{i + 1}", 2f + i * 1.3f, -38f + (wave - FirstRopes) * 2f, FaceSouth, new GuardDef(Wave: wave, Hidden: true) { From = i == 3 ? FromCovert : FromAgent }, Hooded);
            }
        }

        for (int i = 0; i < Machines; i++)
        {
            Out(field, $"sled.{i + 1}.driver", 2.2f + i * 1.3f, -30f, FaceSouth, new GuardDef(Wave: FirstSledWave + i, Hidden: true) { NeverYields = true }, Hooded);
            Out(field, $"sled.{i + 1}.gun", 2.2f + i * 1.3f, -28f, FaceSouth, new GuardDef(Wave: FirstSledWave + i, Hidden: true) { NeverYields = true }, Hooded);
        }

        BuildGarrisons(b);
    }

    private static void Lots(Field field, string name, int[] waves, int each, string from = FromAgent)
    {
        for (int lane = 0; lane < waves.Length; lane++)
        {
            for (int i = 0; i < each; i++)
            {
                Vector2 at = Lanes[lane] + new Vector2(i * 1.3f - 0.65f, (waves[0] - AfterFirst[0]) * 0.35f * (Lanes[lane].Y < 0f ? -1f : 1f));
                Out(field, $"{name}.{lane + 1}.{i + 1}", at.X, at.Y, Lanes[lane].Y < 0f ? FaceSouth : FaceNorth, new GuardDef(Wave: waves[lane], Hidden: true) { From = i == 2 ? FromCovert : from });
            }
        }
    }

    private static void BuildGarrisons(LevelBuilder b)
    {
        GuardDef officer = new(GuardKind.Officer) { AnswersWithin = Hears };

        // West: off their bunks and up from their dinners.
        In(b, "one.1", OneCorridor, 14.6f, 55f, FaceEast);
        In(b, "one.2", OneBunks, 24f, 46.4f, FaceSouth);
        In(b, "one.3", OneMess, 17.2f, 51f, FaceSouth);
        In(b, "one.4", OnePlant, 17.6f, 59f, FaceNorth);
        In(b, "one.5", OneStores, 26.6f, 61.4f, FaceNorth, FromSecret);
        In(b, "one.6", GantryOf(OneRelay, "n"), 6.4f, 51.2f, FaceEast);
        In(b, "one.7", GantryOf(OneRelay, "s"), 6.4f, 58.8f, FaceEast, FromCovert);

        // East: the control room and the men who look after it.
        In(b, "two.1", TwoCorridor, 129.6f, 54.4f, FaceWest);
        In(b, "two.2", TwoQuarters, 125f, 46.4f, FaceSouth);
        In(b, "two.3", TwoLockers, 123.6f, 63f, FaceNorth, FromSecret);
        In(b, "two.4", TwoControl, 134f, 58f, FaceWest);
        In(b, "two.5", TwoControl, 136f, 51f, FaceWest, FromCovert);
        In(b, "two.6", TwoGallery, 147f, 55f, FaceEast);
        In(b, "two.officer", GantryOf(TwoRelay, "w"), 140.2f, 64.1f, FaceNorth, guard: officer);

        // South: the workshop, and those under the ice.
        In(b, "three.1", ThreeWorkshop, 70f, 104f, FaceEast);
        In(b, "three.2", ThreeRadio, 83f, 102.4f, FaceWest);
        In(b, "three.3", ThreeCross, 84.4f, 107.7f, FaceWest);
        In(b, "three.4", ThreeGenerator, 67f, 116f, FaceNorth, FromSecret);
        In(b, "three.5", GantryOf(ThreeRelay, "w"), 79.8f, 119.1f, FaceNorth);
        In(b, "three.6", GantryOf(ThreeRelay, "e"), 87.2f, 119.1f, FaceNorth, FromCovert);
        In(b, "three.officer", ThreeRelay, 81.4f, 122.6f, FaceNorth, guard: officer);
    }

    private static void Out(Field field, string id, float x, float z, float yaw, GuardDef guard, string outfit = Parka) =>
        field.Builder.Guard(id, field.At(x, z, id), field.On(x, z), yaw, guard, outfit);

    private static void In(LevelBuilder b, string id, string room, float x, float z, float yaw, string from = FromAgent, GuardDef? guard = null)
    {
        GuardDef def = guard ?? new GuardDef() { AnswersWithin = Hears };
        b.Guard(id, room, new Vector3(x, b.RoomOf(room)?.FloorY ?? 0f, z), yaw, def with { From = from }, def.Kind == GuardKind.Officer ? IndoorOfficer : Indoor);
    }
}
