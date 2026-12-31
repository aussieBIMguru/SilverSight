using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// Who is there: the shelter's own men on the way down, those who come while Sparrow is at the doors, those who are still trying to stop you
// on the way up, and the last of them out on the ground. Every number of men is a first guess, not yet played.
public static partial class Haven
{
    /// <summary>The figures of the scene at the bottom.</summary>
    public const string Stroud = "stroud.himself", Sparrow = "sparrow";

    /// <inheritdoc cref="Stroud"/>
    public const string HoldsOne = "holds.1", HoldsTwo = "holds.2";

    private const string FromAgent = "agent", FromSecret = "secret", FromCovert = "covert", Black = "shadow", Plated = "shadow_elite", Parka = "arctic_guard";

    /// <summary>How far off a noise can be for one of them to leave his post, in metres: far enough that a storey answers, and not the whole shelter.</summary>
    private const float Hears = 20f;

    /// <summary>The first wave of each door's men: three to a door. And of those on the climb, and on the ground outside.</summary>
    private const int DoorWaves = 20, ClimbWaves = 40, FieldWaves = 60;

    /// <summary>Where those on the climb wait, from the bottom up.</summary>
    private static readonly (string Room, float X, float Z)[] ClimbFrom =
    [
        (TerraceNorthEnd, -1f, -13.6f), (CornerThree, -13.6f, -12.9f), (BackTwoB, -24f, -15.4f), (ResidenceLow, -28f, -9f), (ResidenceHigh, -27f, 10.4f), (HallTwo, -22.4f, 14.8f), (CornerTwo, -13.4f, 14f), (TerraceSouth, 1.6f, 13.4f), (CornerOne, 13.4f, 13.4f), (TerraceEast, 14.4f, -3.6f), (Lobby, 15f, -12.6f), (Lock, 21f, -12f),
    ];

    private static int[] ClimbWaveList => [.. Enumerable.Range(ClimbWaves, ClimbFrom.Length)];

    private static void BuildPeople(LevelBuilder b)
    {
        // The top, and the first storey.
        Man(b, "top.1", Lobby, 14.6f, -14.8f, FaceEast);
        Man(b, "top.2", Lobby, 15.8f, -8.6f, FaceNorth);
        Man(b, "top.3", TerraceEast, 14.2f, -0.6f, FaceNorth, FromSecret);
        Man(b, "one.1", CornerOne, 14f, 15.6f, FaceNorth);
        Man(b, "one.2", HallOne, 13.6f, 24f, FaceNorth);
        Man(b, "one.3", HallOne, 15.6f, 36.4f, FaceNorth);
        Man(b, "one.4", HallOne, 13.4f, 41f, FaceNorth, FromSecret);
        Man(b, "one.5", Offices, 7f, 24.4f, FaceEast);
        Man(b, "one.6", Mess, 18f, 28.4f, FaceWest);
        Man(b, "one.7", Mess, 22f, 29.4f, FaceWest, FromCovert);
        Man(b, "one.8", StubOne, 7.6f, 43f, FaceEast);
        Man(b, "one.9", Gantry(1, "s"), 2f, 49.2f, FaceEast);
        Man(b, "one.10", Gantry(1, "n"), 1.8f, 40.4f, FaceWest, FromSecret);

        // Back in, and the second.
        Man(b, "two.1", BackOneB, -14f, 30.4f, FaceSouth);
        Man(b, "two.2", CornerTwo, -14f, 13.6f, FaceSouth);
        Man(b, "two.3", HallTwo, -24.6f, 15.6f, FaceEast);
        Man(b, "two.4", HallTwo, -36f, 13.6f, FaceEast);
        Man(b, "two.5", HallTwo, -43f, 15.2f, FaceEast, FromSecret);
        Man(b, "two.6", Garden, -30f, 21f, FaceNorth);
        Man(b, "two.7", ResidenceHigh, -27f, 9.8f, FaceEast);
        Man(b, "two.8", StubTwo, -44.4f, 7.4f, FaceSouth);
        Man(b, "two.9", Gantry(2, "w"), -49.4f, 0.4f, FaceSouth);
        Man(b, "two.10", Gantry(2, "n"), -43f, -4.6f, FaceWest, FromSecret);
        Man(b, "two.11", TerraceWest, -14f, 3.6f, FaceSouth, FromCovert);

        // And the third.
        Man(b, "three.1", BackTwoB, -24.6f, -14.6f, FaceWest);
        Man(b, "three.2", CornerThree, -13.4f, -13.8f, FaceWest);
        Man(b, "three.3", HallThree, -13.6f, -22f, FaceSouth);
        Man(b, "three.4", HallThree, -14.6f, -33f, FaceSouth);
        Man(b, "three.5", HallThree, -13.6f, -41f, FaceSouth, FromSecret);
        Man(b, "three.6", Plant, -19.4f, -28f, FaceEast);
        Man(b, "three.7", Laboratory, -8.6f, -25.4f, FaceWest);
        Man(b, "three.8", StubThree, -7.4f, -44f, FaceWest);
        Man(b, "three.9", Gantry(3, "n"), -1f, -49.4f, FaceWest);
        Man(b, "three.10", TunnelFoot, 4.6f, -36.2f, FaceEast, FromSecret);
        Man(b, "three.11", CornerFour, 13.6f, -13.6f, FaceNorth, FromCovert);

        // For each door: down the ropes, in at the sides, and down the ropes again. Until they are wanted they are behind the last booth.
        for (int door = 0; door < 3; door++)
        {
            int wave = DoorWaves + door * 3;
            (string room, float x, float z) = door switch { 0 => (ReadySouth, 7f, 13.6f), 1 => (ReadyWest, -13.6f, 6.6f), _ => (ReadyNorth, -1.8f, -15.6f) };
            Lot(b, $"door.{door + 1}.a", RunSouth, -14f + door * 5f, 16f, wave, 3 + (door == 2 ? 1 : 0), Plated);
            Lot(b, $"door.{door + 1}.b", room, x, z, wave + 1, 3, Black);
            Lot(b, $"door.{door + 1}.c", RunSouth, -11.8f + door * 5f, 16f, wave + 2, 3, Plated);
        }

        for (int i = 0; i < ClimbFrom.Length; i++)
        {
            (string room, float x, float z) = ClimbFrom[i];
            Lot(b, $"climb.{i + 1}", room, x, z, ClimbWaves + i, 3, i % 3 == 2 ? Plated : Black);
        }

        // Behind the two containers, and out of the front doors after you.
        (float X, float Z)[] ground = [(37f, 2f), (37f, -27.4f), (23f, -11.6f), (39.4f, 2f)];
        for (int i = 0; i < ground.Length; i++)
        {
            Lot(b, $"field.{i + 1}", i == 2 ? Lock : Apron, ground[i].X, ground[i].Z, FieldWaves + i, 4, Parka);
        }

        // The scene: two who hold you, the man himself, and Sparrow.
        b.Figure(HoldsOne, Foot, new Vector3(13f, Bottom, -9.7f), FaceWest, "idle", Plated);
        b.Figure(HoldsTwo, Foot, new Vector3(13f, Bottom, -11f), FaceWest, "idle", Plated);
        b.Figure(Stroud, BoothOne, new Vector3(14f, Bottom, 6.7f), FaceWest, "idle", "stroud");
        b.Ally(Sparrow, ReadyNorth, new Vector3(-0.75f, Bottom, -13.7f), FaceSouth, "sparrow_hooded");
        b.Pad("sparrow.panel.1", Well, new Vector3(11.3f, Bottom, 9.3f), FaceEast);
        b.Pad("sparrow.panel.2", Well, new Vector3(-9.3f, Bottom, 11.3f), FaceSouth);
        b.Pad("sparrow.panel.3", Well, new Vector3(-11.3f, Bottom, -4.1f), FaceWest);

        // Beside the last door and not in it, with a line past its edge to him.
        b.Pad("sparrow.end", Well, new Vector3(-10.2f, Bottom, -4.3f), FaceWest);
        for (int i = 0; i < Landings.Count; i++)
        {
            b.Pad($"rope.{i + 1}", Well, new Vector3(Landings[i].X, Bottom, Landings[i].Y), FaceNorth);
        }
    }

    private static void Man(LevelBuilder b, string id, string room, float x, float z, float yaw, string from = FromAgent) =>
        b.Guard(id, room, new Vector3(x, b.RoomOf(room)!.FloorY, z), yaw, new GuardDef() { AnswersWithin = Hears, From = from, NeverYields = true }, Black);

    /// <summary>A few men who are nowhere until they are sent: the last of them only on Secret Agent and above, and any past three only on Covert Agent.</summary>
    private static void Lot(LevelBuilder b, string id, string room, float x, float z, int wave, int men, string outfit)
    {
        for (int i = 0; i < men; i++)
        {
            Vector3 at = new(x + i % 2 * 0.9f, b.RoomOf(room)!.FloorY, z + i / 2 * 0.9f - 0.3f);
            b.Guard($"{id}.{i + 1}", room, at, FaceSouth, new GuardDef(Wave: wave, Hidden: true) { From = i == 2 ? FromSecret : i > 2 ? FromCovert : FromAgent, NeverYields = true }, outfit);
        }
    }

    /// <summary>The ropes of a door's first or last lot: half the ring's hatches, and then the other half.</summary>
    private static DropLine[] Ropes(int first) => [.. Enumerable.Range(0, 4).Select(i => new DropLine($"rope.{(first + i) % 4 + 1}", RingY))];
}
