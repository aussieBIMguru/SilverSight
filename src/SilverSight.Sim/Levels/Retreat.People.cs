using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// Who is on the island: nobody at all until the call; then the men on the ropes, the men along the way, the three who kept the
// house, and the two in suits. Every number of men is a first guess until played.
public static partial class Retreat
{
    private const string FromSecret = "secret", FromCovert = "covert", Shore = "meridian_shore";
    private const float North = 0f, East = -90f, South = 180f, West = 90f;

    /// <summary>The people who keep the house, held in its stores.</summary>
    public static IReadOnlyList<string> Staff { get; } = ["staff.keeper", "staff.signals", "staff.cook"];

    /// <summary>The man who does the talking, and the man behind him. The game never says who either is.</summary>
    public const string Talker = "offer.talker", Behind = "offer.behind";

    /// <summary>His men in the long room, and where each stops.</summary>
    private static readonly (string Id, string Room, float X, float Z, float MarkX, float MarkZ, float At)[] Ring =
    [
        ("offer.north.1", BayNorth, 417.8f, 30.6f, 417.8f, 40.2f, 0.2f), ("offer.north.2", BayNorth, 420.2f, 30f, 420.2f, 40.8f, 0.5f),
        ("offer.south.1", BaySouth, 417.8f, 57.4f, 417.8f, 47.8f, 0.3f), ("offer.south.2", BaySouth, 420.2f, 58f, 420.2f, 47.2f, 0.6f),
        ("offer.back.1", BackRoom, 430f, 43.1f, 422.4f, 42f, 0.8f), ("offer.back.2", BackRoom, 430f, 44.9f, 422.4f, 46.2f, 0.9f),
    ];

    private static void BuildPeople(Site s)
    {
        // On the ropes. Two behind you on the beach, with nothing in your hands; they are the ones who chase you home.
        Lot(s, BeachLot, OverBeach, BeachDrop, 2, 2, 2);
        // Two in front of you with a pistol in your hand, and a third on Covert Agent; by the stream you have had a rifle a while.
        Lot(s, TrackLot, OverTrack, TrackDrop, 2, 2, 3);
        Lot(s, StreamLot, OverStream, StreamDrop, 2, 3, 4);

        // The track and the glade.
        Man(s, "track.1", (99f, 30f), South, "agent", (98f, 26f, North));
        Man(s, "glade.1", (107f, 23.4f), East);
        Man(s, "glade.2", (113f, 34f), West, "agent", (124f, 34f, East));
        Man(s, "glade.3", (126f, 22f), South, FromSecret);
        Man(s, "fallpath.1", (139f, 34.6f), West);

        // The cove: who came in on the boats.
        Man(s, "cove.1", (153f, 50f), North, "agent", (166f, 51f, North));
        Man(s, "cove.2", (161.6f, 54f), North);
        Man(s, "cove.3", (157f, 70f), North, "agent", (165f, 71f, North));
        Man(s, "cove.4", (171f, 62f), West);
        Man(s, "cove.5", (150.6f, 60f), East, FromSecret);
        Man(s, "cove.6", (172f, 43f), West, FromCovert);

        // Either side of the bridge.
        Man(s, "rim.1", (189f, 36f), West);
        Man(s, "rim.2", (206f, 46f), West, "agent", (206f, 34f, West));
        Man(s, "rim.3", (209f, 52f), West, FromSecret);

        // The caves.
        Man(s, "cave.1", (221f, 45f), West);
        Man(s, "cave.2", (227f, 33f), South, "agent", (222.6f, 33f, South));
        Man(s, "cave.3", (241f, 44f), North);
        Man(s, "cave.4", (252f, 47f), West, "agent", (252f, 53f, West));
        Man(s, "cave.5", (226f, 25f), South, FromSecret);
        Man(s, "cave.6", (255.6f, 50f), West, FromCovert);

        // The ledge, at the foot of the path to the mast.
        Man(s, "ledge.1", (273f, 48f), South);
        Man(s, "ledge.2", (279f, 55f), West, "agent", (279f, 48f, West));
        Man(s, "ledge.3", (267f, 58f), North, FromSecret);

        // Down into the forest, and the stream.
        Man(s, "down.1", (289f, 54f), West);
        Man(s, "down.2", (295f, 31f), South);
        Man(s, "stream.1", (315f, 27f), West, "agent", (315f, 42f, West));
        Man(s, "lastpath.1", (328f, 49f), West);
        Man(s, "lastpath.2", (325f, 56f), North, FromSecret);

        // The great fall.
        Man(s, "pool.1", (338f, 32f), South, "agent", (338f, 40f, South));
        Man(s, "pool.2", (341f, 56f), West);
        Man(s, "pool.3", (347f, 48.6f), West);
        Man(s, "pool.4", (344f, 28f), South, FromSecret);

        BuildHeld(s.Builder);
        BuildOffer(s.Builder);

        // Listed last, because a man's voice goes by his place in the list, and the staff's are recorded. First, round the mast.
        Man(s, "mast.1", (270.4f, 18.6f), South);
        Man(s, "mast.2", (279.4f, 13f), West, FromSecret);

        // Then the rooms before the long room (Gavin: "a small gauntlet of rooms before the meridian room"): they are sitting about in somebody else's house.
        InHouse(s.Builder, "mess.1", Mess, 386f, 40.4f, West);
        InHouse(s.Builder, "mess.2", Mess, 385.4f, 47f, West);
        InHouse(s.Builder, "mess.3", Mess, 381.6f, 39.8f, South, FromSecret);
        InHouse(s.Builder, "bunks.1", Bunks, 398.2f, 55.6f, West);
        InHouse(s.Builder, "bunks.2", Bunks, 402f, 52.4f, West);
        InHouse(s.Builder, "bunks.3", Bunks, 391.4f, 56f, North, FromCovert);
        InHouse(s.Builder, "plant.1", Plant, 397.6f, 35.4f, East);
        InHouse(s.Builder, "plant.2", Plant, 392f, 39.6f, East);
        InHouse(s.Builder, "plant.3", Plant, 402f, 34.4f, South, FromSecret);
    }

    private static void InHouse(LevelBuilder b, string id, string room, float x, float z, float yaw, string from = "agent") =>
        b.Guard(id, room, new Vector3(x, HouseY, z), yaw, new GuardDef { From = from }, Shore);

    /// <summary>The house's three, and the two men left with them (Gavin: "save agency staff at the main base who are hostage to meridian by the time you get there").</summary>
    private static void BuildHeld(LevelBuilder b)
    {
        b.Guard("house.1", Lobby, new Vector3(373f, HouseY, 46.6f), West, new GuardDef(), Shore);
        // He is to the left of the door and they are to the right: nobody should have to shoot past the cook.
        b.Guard("house.2", Stores, new Vector3(374.2f, HouseY, 32.6f), West, new GuardDef(), Shore);
        b.Held(Staff[0], Stores, new Vector3(368.9f, HouseY, 34.6f), East,"registry", "house.2", new HeldDef("THE KEEPER") { Stays = true, Says = "Thank you. They were here before the tide. They were waiting for you." });
        b.Held(Staff[1], Stores, new Vector3(368.8f, HouseY, 32.8f), East,"registry_woman", null, new HeldDef("THE SIGNALLER") { Stays = true, Says = "They broke every set but one. I think they wanted Hask to hear it." });
        b.Held(Staff[2], Stores, new Vector3(368.9f, HouseY, 31f), East,"clerk", null, new HeldDef("THE COOK") { Stays = true, Says = "We'll bolt this after you. There's a man in there with very clean shoes." });
    }

    /// <summary>Who is waiting in the long room. None of them is there to be seen until you are.</summary>
    private static void BuildOffer(LevelBuilder b)
    {
        foreach ((string id, string room, float x, float z, float _, float _, float _) in Ring)
        {
            b.Figure(id, room, new Vector3(x, HouseY, z), West, "idle", Shore);
        }

        b.Figure(Talker, BackRoom, new Vector3(431.4f, HouseY, 43.9f), West, "idle", "suit_masked");
        b.Figure(Behind, BackRoom, new Vector3(433f, HouseY, 44.6f), West, "idle", "suit_masked_grey");
    }

    /// <summary>Who steps out, and where to. The man who talks stops an arm's length and a half away.</summary>
    private static TakenCast[] Cast =>
    [
        .. Ring.Select(one => new TakenCast(one.Id, new Vector2(one.MarkX, one.MarkZ)) { At = one.At, Gun = "kolt_varga_74" }),
        // To the right of where you look, so that his right hand is in front of you, and the other to the left of him, in full view.
        new TakenCast(Talker, new Vector2(Stand.X + 1.45f, Stand.Y + 0.36f)) { At = 1.2f },
        new TakenCast(Behind, new Vector2(Stand.X + 3.6f, Stand.Y - 0.8f)) { At = 1.9f },
    ];

    /// <summary>The men of one helicopter: nowhere at all until they are on the ropes.</summary>
    /// <param name="s">The ground.</param>
    /// <param name="wave">Their wave.</param>
    /// <param name="helicopter">Its id.</param>
    /// <param name="at">Under its ropes.</param>
    /// <param name="agent">How many on Agent.</param>
    /// <param name="secret">How many on Secret Agent.</param>
    /// <param name="covert">How many on Covert Agent; as many as on Secret if left out.</param>
    private static void Lot(Site s, int wave, string helicopter, Vector2 at, int agent, int secret, int covert = 0)
    {
        for (int i = 0; i < Math.Max(secret, covert); i++)
        {
            string id = $"{helicopter}.man.{i + 1}";
            b(id, at.X - 1.6f + i * 1.1f, at.Y, i < agent ? "agent" : i < secret ? FromSecret : FromCovert);
        }

        void b(string id, float x, float z, string from) =>
            s.Builder.Guard(id, s.At(x, z, id), s.On(x, z), East, new GuardDef(Wave: wave, Hidden: true) { From = from }, Shore);
    }

    /// <summary>A man at a place, walking on to others and back if he has any.</summary>
    private static void Man(Site s, string id, (float X, float Z) at, float yaw, string from = "agent", params (float X, float Z, float Yaw)[] round)
    {
        List<string> route = [];
        s.Keep(at.X, at.Z, 1.9f);
        if (round.Length > 0)
        {
            s.Builder.Pad($"{id}.0", s.At(at.X, at.Z, id), s.On(at.X, at.Z), yaw);
            route.Add($"{id}.0");
            for (int i = 0; i < round.Length; i++)
            {
                s.Keep(round[i].X, round[i].Z, 1.9f);
                s.Builder.Pad($"{id}.{i + 1}", s.At(round[i].X, round[i].Z, id), s.On(round[i].X, round[i].Z), round[i].Yaw);
                route.Add($"{id}.{i + 1}");
            }
        }

        s.Builder.Guard(id, s.At(at.X, at.Z, id), s.On(at.X, at.Z), yaw, new GuardDef(Route: route.Count > 0 ? [.. route] : null) { From = from }, Shore);
    }
}
