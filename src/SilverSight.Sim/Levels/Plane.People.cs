using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// Who is aboard: a few in the hold, going round between the freight; men in black with their faces covered in the cabin; and one
// who is only a voice. Nobody is a bystander. Every number is a first guess.
public static partial class Plane
{
    /// <summary>Whoever it is who speaks at the end. Never seen (<see cref="TakenDef"/>).</summary>
    public const string VoiceBehind = "voice.behind";

    /// <summary>Whoever is about at the head of the stair. They look down it as you come up, a step before you are out of the hold: being seen by them is not being seen in it.</summary>
    public static IReadOnlyList<string> AtTheHead { get; } = ["landing.1", "landing.2", "bunks.1"];

    /// <summary>The men dug in at the far end of the third bay.</summary>
    public static IReadOnlyList<string> Holders { get; } = ["hold.out.1", "hold.out.2", "hold.out.3", "hold.out.4", "hold.out.5", "hold.out.6", "hold.out.7", "hold.out.8"];

    /// <summary>The four lots who come for whoever is at the computer, and how long after it is begun, in seconds. The copy takes <see cref="CopySeconds"/>.</summary>
    private const int CabinFirst = SiegeDef.FirstWave, CabinWaves = 4;

    private static readonly float[] CabinWaveSeconds = [3f, 17f, 31f, 45f];

    private const float FaceNorth = 0f, FaceAft = 90f, FaceSouth = 180f, FaceFore = -90f;

    private const string FromSecret = "secret", FromCovert = "covert", InBlack = "shadow", Elite = "shadow_elite";

    /// <summary>How far off a shot may be before it is somebody else's business, in metres: a bay fights its own fight, and the next one waits for it.</summary>
    public const float MindsMetres = 15f;

    /// <summary>How much more of a fight one in plates and a visor is than anybody else.</summary>
    public const float EliteHealth = 1.35f;

    private static void Man(LevelBuilder b, string id, string room, float x, float z, float yaw, string from = "agent", string outfit = InBlack, params (float X, float Z, float Yaw)[] round)
    {
        float y = b.RoomOf(room)?.FloorY ?? 0f;
        string[]? route = null;
        if (round.Length > 0)
        {
            List<string> pads = [$"{id}.0"];
            b.Pad($"{id}.0", room, new Vector3(x, y, z), yaw);
            for (int i = 0; i < round.Length; i++)
            {
                b.Pad($"{id}.{i + 1}", room, new Vector3(round[i].X, y, round[i].Z), round[i].Yaw);
                pads.Add($"{id}.{i + 1}");
            }

            route = [.. pads];
        }

        bool elite = outfit == Elite;
        b.Guard(id, room, new Vector3(x, y, z), yaw, new GuardDef(Route: route) { From = from, AnswersWithin = MindsMetres, Health = elite ? EliteHealth : 1f, NeverYields = elite }, outfit);
    }

    private static void BuildPeople(LevelBuilder b)
    {
        // The hold. Each goes from one side of it to the other and back by himself. At one side he looks down the length of it, and at the
        // other he sees to the straps with his back to everything: that is when to go by him. The one at the stair watches the stair.
        Man(b, "aft.1", HoldAft, 15f, -3.6f, FaceNorth, round: [(15f, 3.9f, FaceAft)]);
        Man(b, "aft.2", HoldAft, 20.6f, 3.6f, FaceSouth, round: [(20.6f, -3.6f, FaceAft)]);
        Man(b, "fore.1", HoldFore, 35.1f, -3.4f, FaceAft, round: [(35.1f, 2.4f, FaceSouth)]);
        Man(b, "fore.2", HoldFore, 43.3f, 3.4f, FaceSouth, round: [(43.3f, -0.3f, FaceAft)]);
        Man(b, "foot.1", StairFoot, 47.8f, 3.4f, FaceFore, FromSecret);
        Man(b, "avionics.1", Avionics, 53.6f, -2.6f, FaceFore, FromCovert);

        // The head of the stair, and whoever is off duty behind the cabin.
        Man(b, "landing.1", Landing, 59.8f, -2.6f, FaceAft);
        Man(b, "landing.2", Landing, 60.4f, 2.4f, FaceAft, FromCovert);
        Man(b, "bunks.1", Bunks, 31.4f, 0.4f, FaceNorth);

        // The first bay.
        AtRow(b, "one.1", BayOne, RowsOne[2] + PostAhead, -0.75f);
        AtRow(b, "one.2", BayOne, RowsOne[4] + PostAhead, 3.5f);
        AtRow(b, "one.3", BayOne, RowsOne[4] + PostAhead, -3.5f);
        AtRow(b, "one.4", BayOne, RowsOne[6] + PostAhead, 0.75f);
        AtRow(b, "one.5", BayOne, RowsOne[7] + PostAhead, -Aisle);
        AtRow(b, "one.6", BayOne, RowsOne[7] + PostAhead, 3.5f, FromSecret);
        AtRow(b, "one.7", BayOne, 70.7f, Aisle, FromCovert);
        AtRow(b, "galley.1", Galley, 83.6f, -Aisle, FromSecret);

        // The second.
        float ahead = PostAhead + 0.2f;
        AtRow(b, "two.1", BayTwo, RowsTwo[1] + ahead, 0.6f);
        AtRow(b, "two.2", BayTwo, RowsTwo[2] + ahead, -3.6f);
        AtRow(b, "two.3", BayTwo, RowsTwo[3] + ahead, 3.6f);
        AtRow(b, "two.4", BayTwo, RowsTwo[4] + ahead, -0.6f);
        AtRow(b, "two.5", BayTwo, RowsTwo[5] + ahead, Aisle, outfit: Elite);
        AtRow(b, "two.6", BayTwo, RowsTwo[3] + ahead, -Aisle, FromSecret);
        AtRow(b, "two.7", BayTwo, RowsTwo[5] + ahead, -3.6f, FromCovert);

        // The third: dug in behind the freight, and not coming out from behind it.
        float dug = 1.24f;
        AtRow(b, Holders[0], BayThree, FreightRows[0] + dug, -3.5f, outfit: Elite);
        AtRow(b, Holders[1], BayThree, FreightRows[0] + dug, 0.8f);
        AtRow(b, Holders[2], BayThree, FreightRows[0] + dug, 3.5f, outfit: Elite);
        AtRow(b, Holders[3], BayThree, FreightRows[1] + dug, -0.8f, outfit: Elite);
        AtRow(b, Holders[4], BayThree, FreightRows[1] + dug, 3.5f);
        AtRow(b, Holders[5], BayThree, FreightRows[1] + dug, -3.5f);
        AtRow(b, Holders[6], BayThree, FreightRows[2] + dug, 0.8f, FromSecret);
        AtRow(b, Holders[7], BayThree, FreightRows[2] + dug, -0.8f, FromCovert);

        // Those who come for whoever is at the computer: one to each door every time, and more of them at the last.
        for (int wave = 0; wave < CabinWaves; wave++)
        {
            foreach ((string side, float z) in ((string, float)[])[("port", -3.4f), ("starboard", 3.4f)])
            {
                b.Guard($"cabin.{side}.{wave + 1}", Bunks, new Vector3(34.4f - wave * 0.9f, UpperY, z), FaceFore, new GuardDef(Wave: CabinFirst + wave, Hidden: true) { From = FromCovert }, InBlack);
            }
        }

        b.Person(VoiceBehind, FlightDeck, new Vector3(131.2f, UpperY, 1.6f), FaceFore, "guest_dark", FigureRole.Civilian, follows: false);
    }

    private static void AtRow(LevelBuilder b, string id, string room, float x, float z, string from = "agent", string outfit = InBlack) => Man(b, id, room, x, z, FaceAft, from, outfit);
}
