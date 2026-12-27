using System.Numerics;
using SilverSight.Sim.World;
using static SilverSight.Sim.Levels.Archive;

namespace SilverSight.Sim.Levels;

// Who is in the house: eight of the Registry's own, held in four places, and the shadow operatives who
// hold them. Twenty-three are on duty on Secret Agent and up, fifteen on Agent; the rest come when they
// are due: seven through the windows, two parties of two, and six on the ground floor in one of two ways.
public static partial class Siege
{
    /// <summary>The people held, by id.</summary>
    public const string Hask = "held.hask", Marsh = "held.marsh", Quill = "held.quill";

    /// <summary>The five who are nobody's names in the story: some may be lost on the easier clearances.</summary>
    public static readonly string[] Others = ["held.reader.1", "held.reader.2", "held.typist.1", "held.typist.2", "held.clerk"];

    /// <summary>The elite team, who hold the cage.</summary>
    public static readonly string[] Elite = ["elite.1", "elite.2", "elite.3", "elite.4", "elite.5"];

    /// <summary>
    /// The waves: through the card index's windows, through the typing pool's, the ground floor unwarned
    /// and ready, down the back stair behind you, and into the stacks once you have the file.
    /// </summary>
    public const int IndexWave = 3, TypingWave = 4, UnwarnedWave = 5, ReadyWave = 6, BackStairWave = 7, StacksWave = 8;

    /// <summary>How much more an elite operative takes, for his plates and his visor. ACT2's half as much again.</summary>
    public const float EliteHealth = 1.5f;

    private const string ShadowOutfit = "shadow", EliteOutfit = "shadow_elite", FromSecret = "secret";

    private static void BuildPeople(LevelBuilder b)
    {
        BuildHostages(b);
        BuildDuty(b);
        BuildReserves(b);
    }

    /// <summary>
    /// The held, each group with one man over it. They stand out of the line from the door to him, so that
    /// a player who comes in shooting is not shooting at them. The typists are in Hask's old office and not
    /// in the typing pool, where four men come in by the windows.
    /// </summary>
    private static void BuildHostages(LevelBuilder b)
    {
        void Held(string id, string name, string room, float x, float y, float z, float yaw, string outfit, string captor, string says = "") =>
            b.Held(id, room, new Vector3(x, y, z), yaw, outfit, captor, new HeldDef(name) { ClearFromY = y, Says = says });

        Held(Others[0], "A READER", Reading, 6.4f, SecondY, 1.2f, FaceSouth, "traveller", "captor.reading");
        Held(Others[1], "A READER", Reading, 5.2f, SecondY, 1.2f, FaceSouth, "traveller_woman", "captor.reading");
        Man(b, "captor.reading", Reading, 5.9f, SecondY, 2.4f, FaceNorth);

        Held(Hask, "HASK", Chief, 28.6f, SecondY, 4.4f, FaceWest, "hask", "captor.chief", "Eaglet. Good. Give me that man's radio. I'll be on the roof, and in your ear.");
        Man(b, "captor.chief", Chief, 28.2f, SecondY, 7f, FaceNorth);

        Held(Marsh, "MARSH", MarshRoom, 17f, FirstY, 1.6f, FaceSouth, "marsh", "captor.marsh", "You're not the one I was expecting. Never mind. You'll do.");
        Man(b, "captor.marsh", MarshRoom, 16.4f, FirstY, 3.4f, FaceNorth);

        Held(Others[2], "A TYPIST", HaskRoom, 28.4f, FirstY, 6.6f, FaceWest, "traveller_woman", "captor.old");
        Held(Others[3], "A TYPIST", HaskRoom, 28.4f, FirstY, 8.2f, FaceWest, "traveller", "captor.old");
        Man(b, "captor.old", HaskRoom, 26.4f, FirstY, 7.4f, FaceEast);

        Held(Quill, "QUILL", Duty, 28.6f, BelowY, 2.4f, FaceSouth, "quill", "captor.duty", "Do mind the trip bombs, they're quite sincere. Is my workshop still there?");
        Held(Others[4], "A CLERK", Duty, 27.2f, BelowY, 2.4f, FaceSouth, "clerk", "captor.duty");
        Man(b, "captor.duty", Duty, 28f, BelowY, 6f, FaceNorth);
    }

    /// <summary>An operative at a place, or between places if he has a round.</summary>
    private static void Man(LevelBuilder b, string id, string room, float x, float y, float z, float yaw, string from = "agent", string[]? round = null, bool elite = false) =>
        b.Guard(id, room, new Vector3(x, y, z), yaw,
            new GuardDef(Route: round) { From = from, NeverYields = elite, Health = elite ? EliteHealth : 1f }, elite ? EliteOutfit : ShadowOutfit);

    /// <summary>Two places on one floor to walk between.</summary>
    private static string[] Round(LevelBuilder b, string id, string roomA, float ax, float az, float aYaw, string roomB, float bx, float bz, float bYaw, float y)
    {
        b.Pad(id + ".a", roomA, new Vector3(ax, y, az), aYaw);
        b.Pad(id + ".b", roomB, new Vector3(bx, y, bz), bYaw);
        return [id + ".a", id + ".b"];
    }

    /// <summary>Everyone on duty who is not over a hostage: eighteen, ten of them on Agent.</summary>
    private static void BuildDuty(LevelBuilder b)
    {
        // The roof: by the motor house at the far end, one with his back to you.
        Man(b, "roof.1", RoofNorth, 25.8f, RoofY, 11f, FaceWest, round: Round(b, "post.roof", RoofNorth, 25.8f, 11f, FaceWest, RoofNorth, 17f, 10.8f, FaceWest, RoofY));
        Man(b, "roof.2", RoofNorth, 26.2f, RoofY, 8f, FaceEast, FromSecret);

        // The second floor's corridor, either side of the fall. The west one's walk is where a trip bomb
        // first pays: along a passage 2.4 m wide, and back.
        Man(b, "second.w", SecondWest, 7.6f, SecondY, 12.5f, FaceEast, round: Round(b, "post.second", SecondWest, 7.6f, 12.5f, FaceEast, SecondWest, 2.8f, 12.5f, FaceWest, SecondY));
        Man(b, "second.e", SecondEast, 20f, SecondY, 12.5f, FaceWest, FromSecret);

        // The first floor.
        Man(b, "first.w", FirstWest, 2f, FirstY, 12.5f, FaceEast, FromSecret);
        Man(b, "first.e", FirstEast, 23f, FirstY, 12.5f, FaceWest, round: Round(b, "post.first", FirstEast, 23f, 12.5f, FaceWest, FirstEast, 14f, 12.5f, FaceWest, FirstY));

        // The back stair: one on the ground-floor landing, one at the bottom.
        Man(b, "back.1", "bs.g", 28.6f, 0f, 15f, FaceWest, FromSecret);
        Man(b, "back.2", "bs.foot", 21f, BelowY, 14.9f, FaceEast);

        // Below stairs.
        Man(b, "below.1", BelowCorridor, 9f, BelowY, 12.5f, FaceEast, round: Round(b, "post.below", BelowCorridor, 9f, 12.5f, FaceEast, BelowCorridor, 18f, 12.5f, FaceEast, BelowY));
        Man(b, "below.2", Watch, 6.8f, BelowY, 16.7f, FaceSouth);
        Man(b, "below.3", Lobby, 17.6f, BelowY, 19.3f, FaceWest, FromSecret);

        // The stacks: one up on the west gallery, one on the floor, and the elite round the cage.
        Man(b, "stacks.1", TopWest, 3.8f, TopTierY, 8.2f, FaceEast);
        Man(b, "stacks.2", FloorSouth, 15f, StacksY, 16.2f, FaceNorth, FromSecret);
        Man(b, Elite[0], Cage, 15f, StacksY, 8.8f, FaceNorth, elite: true);
        Man(b, Elite[1], Cage, 16.8f, StacksY, 8.2f, FaceEast, FromSecret, elite: true);
        Man(b, Elite[2], FloorNorth, 13f, StacksY, 5f, FaceNorth, elite: true);
        Man(b, Elite[3], FloorNorth, 17.4f, StacksY, 5.4f, FaceWest, FromSecret, elite: true);
        Man(b, Elite[4], FloorSouth, 11.8f, StacksY, 13.4f, FaceEast, elite: true);
    }

    /// <summary>Everyone who is nowhere until he is due.</summary>
    private static void BuildReserves(LevelBuilder b)
    {
        void Wait(string id, int wave, string room, float x, float y, float z, float yaw, string from = "agent") =>
            b.Guard(id, room, new Vector3(x, y, z), yaw, new GuardDef(Wave: wave, Hidden: true) { From = from }, ShadowOutfit);

        // On ropes. Where they wait does not matter: they appear outside the glass.
        for (int i = 0; i < IndexWindows.Length; i++)
        {
            Wait($"rope.index.{i + 1}", IndexWave, Archive.Index, IndexWindows[i], SecondY, LandMetres, FaceSouth, i == 2 ? FromSecret : "agent");
        }

        for (int i = 0; i < TypingWindows.Length; i++)
        {
            Wait($"rope.typing.{i + 1}", TypingWave, Typing, TypingWindows[i], FirstY, LandMetres, FaceSouth, i == 3 ? FromSecret : "agent");
        }

        // Down the back stair behind you, from its dead end at the top; and into the stacks by the way you came.
        Wait("party.back.1", BackStairWave, "bs.2", 28f, SecondY, 16.6f, FaceNorth);
        Wait("party.back.2", BackStairWave, "bs.2", 29f, SecondY, 17.2f, FaceNorth);
        Wait("party.stacks.1", StacksWave, "s.foot", 26.4f, TopTierY, 19.6f, FaceNorth);
        Wait("party.stacks.2", StacksWave, "s.foot", 27.4f, TopTierY, 19.6f, FaceNorth);

        // The ground floor, unwarned: all six watch the front door, with their backs to where you come out.
        Wait("ground.a.1", UnwarnedWave, Hall, 14f, 0f, 6.8f, FaceWest);
        Wait("ground.a.2", UnwarnedWave, Hall, 11.6f, 0f, 4.6f, FaceWest);
        Wait("ground.a.3", UnwarnedWave, Counter, 6.4f, 0f, 5.6f, FaceNorth);
        Wait("ground.a.4", UnwarnedWave, Counter, 2.4f, 0f, 5.6f, FaceNorth);
        Wait("ground.a.5", UnwarnedWave, Counter, 8.5f, 0f, 2.4f, FaceWest, FromSecret);
        Wait("ground.a.6", UnwarnedWave, Hall, 16.4f, 0f, 9.4f, FaceWest, FromSecret);

        // Ready: round the post room's two doors, behind what cover the hall has. None of them is in the
        // post room itself: whoever crawls out of the lift gets to stand up first.
        Wait("ground.b.1", ReadyWave, Hall, 13.4f, 0f, 2.6f, FaceEast);
        Wait("ground.b.2", ReadyWave, Hall, 14.6f, 0f, 9.2f, FaceEast);
        Wait("ground.b.3", ReadyWave, GroundCorridor, 20f, 0f, 12.5f, FaceEast);
        Wait("ground.b.4", ReadyWave, Hall, 11.4f, 0f, 6.4f, FaceEast);
        Wait("ground.b.5", ReadyWave, GroundCorridor, 16.6f, 0f, 12.5f, FaceEast, FromSecret);
        Wait("ground.b.6", ReadyWave, Counter, 8.6f, 0f, 7.8f, FaceEast, FromSecret);
    }
}
