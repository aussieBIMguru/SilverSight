using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// Who is down there: the men who guard the shelter, those in black who come down on ropes, three people who are not there
// by choice, and Sparrow. Men on ropes over a chasm stay on them (DropLine.HangsAtY). Every number is a first guess.
public static partial class Underworks
{
    /// <summary>Sparrow, and the wave Sparrow is held in until the fight.</summary>
    public const string Sparrow = "sparrow.masked";

    /// <summary>The three people held: in the stores, in a cell, and in the white room with a bag over the head.</summary>
    public static IReadOnlyList<string> Prisoners { get; } = ["held.surveyor", "held.plumber", "held.architect"];

    /// <summary>Who has the key to the cell, and who has the card for the rooms the server is in.</summary>
    public const string CellKeeper = "guardroom.1", CardHolder = "great.officer", CellKey = "underworks.cell_key", CellLock = "cell.lock";

    /// <summary>The waves: who follows you in, who comes down where, who comes from behind, and who drops in on Sparrow's side.</summary>
    private const int Welcome = SiegeDef.FirstWave, FirstRopes = Welcome + 1, RavineRopes = Welcome + 2, PumpParty = Welcome + 3, GreatRopes = Welcome + 4, FarRopes = Welcome + 5, CopyFirst = Welcome + 6,
        SparrowWave = Welcome + 7, SecondRound = Welcome + 8, ThirdRound = Welcome + 9, RavineLate = Welcome + 10, CopySecond = Welcome + 11;

    private const float FaceNorth = 0f, FaceWest = 90f, FaceSouth = 180f, FaceEast = -90f;

    private const string FromSecret = "secret", FromCovert = "covert", Staff = "contractor", InBlack = "shadow", Elite = "shadow_elite";

    /// <summary>How much more of a fight the two in plates and visors are than anybody else.</summary>
    public const float EliteHealth = 1.5f;

    private static void Man(LevelBuilder b, string id, string room, float x, float z, float yaw, GuardDef? guard = null, string outfit = Staff, params (float X, float Z, float Yaw)[] round)
    {
        float y = b.RoomOf(room)?.FloorY ?? 0f;
        GuardDef def = guard ?? new GuardDef();
        if (round.Length > 0)
        {
            List<string> route = [$"{id}.0"];
            b.Pad($"{id}.0", room, new Vector3(x, y, z), yaw);
            for (int i = 0; i < round.Length; i++)
            {
                b.Pad($"{id}.{i + 1}", room, new Vector3(round[i].X, y, round[i].Z), round[i].Yaw);
                route.Add($"{id}.{i + 1}");
            }

            def = def with { Route = [.. route] };
        }

        b.Guard(id, room, new Vector3(x, y, z), yaw, def, outfit);
    }

    /// <summary>Men in black for a rope or a party: nowhere until they are sent. One for each clearance named.</summary>
    private static void Squad(LevelBuilder b, string id, string room, float x, float z, int wave, params string[] from)
    {
        for (int i = 0; i < from.Length; i++)
        {
            // Two abreast, so that four of them fit in the smallest room any squad waits in.
            Man(b, $"{id}.{i + 1}", room, x + i % 2 * 1.1f, z + i / 2 * 1.1f, FaceNorth, new GuardDef(Wave: wave, Hidden: true) { From = from[i] }, InBlack);
        }
    }

    private static string Pad(LevelBuilder b, string id, string room, float x, float z, float yaw)
    {
        b.Pad(id, room, new Vector3(x, b.RoomOf(room)?.FloorY ?? 0f, z), yaw);
        return id;
    }

    private static void BuildPeople(LevelBuilder b)
    {
        GuardDef officer = new(GuardKind.Officer), pistol = new() { Gun = "wren9" };
        const string agent = "agent";

        // Agent has nearly all the men Secret Agent has (Gavin, 29 Dec 2026: "quite light on enemies, secret about right"): fewer by one at the ravine, one over the plans and two of Sparrow's.
        // The post at the foot of the stair is empty: they were all sent for as you came down. Two come back in.
        Squad(b, "welcome", "first.nook", 33f, 17f, Welcome, agent, agent);

        // The first cavern.
        Man(b, "first.1", FirstWest, 36.5f, 9f, FaceWest);
        Man(b, "first.2", FirstEast, 47f, 13f, FaceWest);
        Man(b, "first.3", FirstEast, 52.4f, 0.5f, FaceWest, new GuardDef() { From = FromCovert });
        Man(b, "shelf.1", FirstShelf, 46f, -7f, FaceWest);
        Squad(b, "rope.first", "first.nook", 32f, 15.6f, FirstRopes, agent, agent, FromCovert);
        Pad(b, "land.first.1", FirstEast, 45.5f, 3.5f, FaceWest);
        Pad(b, "land.first.2", FirstEast, 50.5f, 9.5f, FaceWest);

        // The finished rooms.
        Man(b, "hall.1", HallSouth, 58.4f, 23f, FaceNorth, round: [(58.4f, 16f, FaceNorth)]);
        Man(b, "bunks.1", Bunks, 72f, 9.4f, FaceWest);
        Man(b, "bunks.2", Bunks, 66.6f, 4.4f, FaceWest, new GuardDef() { From = FromCovert });
        Man(b, "stores.1", Stores, 64f, 18f, FaceNorth);
        Man(b, "relay.1", RelayRoom, 53f, 27.4f, FaceEast, pistol);
        Man(b, "growing.1", Growing, 69f, 30.6f, FaceWest);
        Man(b, "growing.2", Growing, 75.4f, 24f, FaceSouth);

        // The ravine: two on the far side, and ropes with nothing under them, which come down once there is the pier's rock to get behind.
        Man(b, "pier.1", BridgePier, 99.4f, 29.6f, FaceWest, new GuardDef() { From = FromCovert });
        Man(b, "ravine.1", RavineFar, 113.2f, 21.6f, FaceWest);
        Man(b, "ravine.2", RavineFar, 113.2f, 32.6f, FaceWest);
        Man(b, "ravine.3", RavineFar, 116.4f, 29.2f, FaceWest, new GuardDef() { From = FromCovert });
        Squad(b, "rope.ravine", "first.nook", 31f, 18.2f, RavineRopes, agent, agent);
        Squad(b, "rope.ravine.late", "first.nook", 35f, 15.4f, RavineLate, FromSecret, FromCovert);
        foreach ((string id, string room, float x, float z) in ((string, string, float, float)[])[("ravine.rope.1", "ravine.n", 95f, 14.6f), ("ravine.rope.2", "ravine.s", 91f, 38f), ("ravine.rope.3", "ravine.n", 106f, 16f), ("ravine.rope.4", "ravine.s", 104f, 39f)])
        {
            Pad(b, id, room, x, z, FaceSouth);
        }

        // Where people are kept.
        Man(b, "block.1", CellBlock, 134f, 25.6f, FaceWest, round: [(124f, 26f, FaceWest)]);
        Man(b, CellKeeper, GuardRoom, 129f, 32.6f, FaceNorth);
        Man(b, "guardroom.2", GuardRoom, 123f, 31.4f, FaceNorth, new GuardDef() { From = FromCovert });
        Man(b, "lab.1", Lab, 145f, 27.8f, FaceWest, officer, Staff);
        b.Carried(CellKey, CellKeeper, ItemKind.Key);

        // The pumps, and two who come up behind you once you are past them.
        Man(b, "pumps.1", Pumps, 134.4f, 69.6f, FaceNorth);
        Man(b, "pumps.2", Pumps, 152.6f, 69f, FaceNorth);
        Man(b, "generators.1", Generators, 170f, 60.6f, FaceWest);
        Man(b, "generators.2", Generators, 160.4f, 75f, FaceNorth);
        Squad(b, "party.pumps", PumpHole, 124f, 62.4f, PumpParty, agent, agent, FromCovert);

        // The great cavern.
        Man(b, "great.1", GreatNear, 189.4f, 57f, FaceWest);
        Man(b, "great.2", GreatIsland, 206f, 72.6f, FaceWest);
        Man(b, "great.3", GreatFar, 218.4f, 61f, FaceWest);
        Man(b, "great.ledge.1", GreatLedge, 203f, 42.8f, FaceSouth, new GuardDef() { From = FromCovert });
        Man(b, "great.ledge.2", GreatLedge, 211f, 42.8f, FaceSouth, new GuardDef() { From = FromCovert });
        Man(b, CardHolder, GreatFar, 221.6f, 76f, FaceWest, officer with { Carries = CardLevel.Amber, Health = EliteHealth }, Elite);
        Squad(b, "rope.great", "great.landing", 216.7f, 41.4f, GreatRopes, agent, agent, FromCovert, FromCovert);
        Squad(b, "rope.far", GreatLedge, 206f, 41f, FarRopes, agent, FromCovert);
        foreach ((string id, string room, float x, float z) in ((string, string, float, float)[])[("great.rope.1", "great.pit.n", 199f, 51f), ("great.rope.2", "great.pit.s", 197f, 82f), ("great.rope.3", "great.pit.n", 211f, 53f), ("great.rope.4", "great.pit.s", 211f, 82f)])
        {
            Pad(b, id, room, x, z, FaceSouth);
        }

        Pad(b, "land.far.1", GreatFar, 219.4f, 66f, FaceWest);
        Pad(b, "land.far.2", GreatFar, 219.4f, 80f, FaceWest);

        // The rooms with the plans in them.
        Man(b, "lobby.1", Lobby, 233f, 62f, FaceWest);
        Man(b, "relay.2", RelayTwoRoom, 229f, 51f, FaceSouth, pistol);
        Man(b, "planning.1", Planning, 249f, 58.4f, FaceWest);
        Man(b, "planning.2", Planning, 249.4f, 71.6f, FaceWest, new GuardDef() { From = FromSecret });
        Man(b, "servers.1", Servers, 264.4f, 73.4f, FaceNorth, new GuardDef() { Health = EliteHealth }, Elite);

        // Two from the room at the side while the plans are copied (Gavin, 29 Dec 2026); two come from the room before, below.
        Squad(b, "copy.back", ServersBack, 257.4f, 80f, CopySecond, agent, agent, FromCovert);

        BuildArenaPeople(b);

        HeldDef shaken = new(string.Empty) { AwaySeconds = 6f };
        b.Held(Prisoners[0], Stores, new Vector3(72.6f, UpperY, 19.9f), FaceWest, "coat_man", null, shaken with { Name = "THE SURVEYOR", Says = "I only measured it. I only ever measured it." });
        b.Held(Prisoners[1], Cell, new Vector3(124.4f, UpperY, 18.9f), FaceSouth, "crew", null, shaken with { Name = "THE PLUMBER", Says = "Is it over? Which way's up?" });
        b.Held(Prisoners[2], Lab, LabSeat, FaceWest, "prisoner", null, shaken with { Name = "THE ARCHITECT", Says = "Who is that? Oh. Oh, it's light.", UntilFreedWears = "prisoner_hooded" });

        // After the prisoners: somebody's voice goes by their number, and theirs are recorded.
        Squad(b, "copy.planning", Planning, 249.9f, 62.2f, CopyFirst, agent, agent);
    }

    /// <summary>Where the third of them is kept.</summary>
    public static readonly Vector3 LabSeat = new(149.4f, UpperY, 21.6f);

    /// <summary>The blocks on Sparrow's side of the chasm, north to south: the near corner of each in plan.</summary>
    private static readonly (float X, float Z)[] SparrowCover = [(306.6f, 56f), (308.2f, 63f), (306.4f, 70f), (308f, 77f)];

    private static readonly string[] SparrowCovers = ["sparrow.cover.0", "sparrow.cover.1", "sparrow.cover.2", "sparrow.cover.3"], SparrowBacks = ["sparrow.back.0", "sparrow.back.1", "sparrow.back.2", "sparrow.back.3"],
        SparrowWays = ["sparrow.way.n", "sparrow.way.s"];

    private const float SparrowBlockWide = 2.2f, SparrowBlockDeep = 1.3f, SparrowBlockHigh = 2.3f;

    private static void BuildArenaPeople(LevelBuilder b)
    {
        for (int i = 0; i < SparrowCover.Length; i++)
        {
            (float x, float z) = SparrowCover[i];

            // Out past one end of the block to fire, and behind it to wait: the ends turn about, so it is not always the same side.
            float side = i % 2 == 0 ? z + SparrowBlockWide + 0.6f : z - 0.6f;
            Pad(b, SparrowCovers[i], ArenaFar, x + 0.6f, side, FaceWest);
            Pad(b, SparrowBacks[i], ArenaFar, x + SparrowBlockDeep + 0.7f, z + SparrowBlockWide / 2f, FaceWest);
        }

        // Behind the wall of each alcove, so that nobody on our side of the drop can watch Sparrow stand there.
        Pad(b, SparrowWays[0], AlcoveNorth, 318.6f, 48.4f, FaceWest);
        Pad(b, SparrowWays[1], AlcoveSouth, 318.6f, 89.6f, FaceWest);
        Pad(b, "sparrow.enters", ArenaFar, 305.6f, 67.4f, FaceWest);
        b.Guard(Sparrow, ArenaFar, new Vector3(322.8f, LowerY, 67.4f), FaceWest, new GuardDef(GuardKind.Officer, Wave: SparrowWave, Hidden: true) { Gun = "halden_s" }, "sparrow_masked");

        // Whoever drops in on that side: one in the second round and two in the third, and more as the clearance rises.
        // They come down at the edge, in front of the blocks: from behind them they never saw anybody who stood back from the drop.
        Pad(b, "arena.land.1", ArenaFar, 305.3f, 60.6f, FaceWest);
        Pad(b, "arena.land.2", ArenaFar, 305.3f, 75f, FaceWest);
        Pad(b, "arena.land.3", ArenaFar, 305.4f, 68f, FaceWest);
        Squad(b, "round.two", AlcoveNorth, 315f, 47.6f, SecondRound, "agent", FromSecret, FromCovert);
        Squad(b, "round.three", AlcoveSouth, 315f, 88.4f, ThirdRound, "agent", "agent", FromSecret, FromCovert);
    }
}
