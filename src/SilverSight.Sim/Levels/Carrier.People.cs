using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// Who is aboard: watchmen with pistols, sailors with nothing, Eagle, and the Meridian. Every number is a first guess.
public static partial class Carrier
{
    /// <summary>Eagle, and what the two who carry the alarm to a button are given: seconds of knowing the player before they go, a watchman's and a sailor's.</summary>
    public const string Eagle = "eagle";

    /// <inheritdoc cref="Eagle"/>
    public const float WatchmanRunsAfter = 3f, SailorRunsAfter = 1f;

    /// <summary>Behind the two deck houses, out of sight from the whole of the deck aft of them: where men come from who come on their feet.</summary>
    private static readonly (float X, float Z)[] BehindTheHouses = [(20.6f, -73.4f), (-20.6f, -73.4f), (19.3f, -73.4f), (-19.3f, -73.4f)];

    /// <summary>Aft of the same two houses, out of sight from forward of them; and behind the two screens by the hangar, out of sight from its doors and not thirty metres from them.</summary>
    private static readonly (float X, float Z)[] BesideTheHouses = [(21.2f, -64.9f), (-21.2f, -64.9f), (22.6f, -64.9f), (-22.6f, -64.9f)], BehindTheScreens = [(21.3f, -21.6f), (-21.3f, -21.6f), (22.8f, -21.6f), (-22.8f, -21.6f)];

    /// <summary>The waves: the watchmen who turn out for an alarm, the patrol that comes through while Quill works, the men on each of the first two helicopters' ropes, those who come round behind, the three lots who come for Eagle (the first by helicopter), and those who come up the sides.</summary>
    public const int TurnoutWave = 1, PatrolWave = 3, FirstLot = 4, SecondLot = 5, ThirdLot = 6, FirstRush = 7, SecondRush = 8, ThirdRush = 9, SideLot = 10;

    private const string SailorClothes = "sailor", WatchClothes = "navy_watch", OfficerClothes = "navy_officer", CookClothes = "waiter", WorksClothes = "lair_worker", DeckClothes = "ground_agent", MeridianClothes = "shadow", HeavyClothes = "shadow_elite";

    private static readonly GuardDef Watchman = new() { Gun = "wren9", RunsForAlarmAfter = WatchmanRunsAfter }, Sailor = new() { Unarmed = true, RunsForAlarmAfter = SailorRunsAfter };
    private static readonly GuardDef Sleeping = Sailor with { Asleep = true }, Sitting = Sailor with { Seated = true };

    /// <summary>The Meridian: each lot's wave, where they come from, and how many there are at each clearance, easiest first.</summary>
    private static readonly (int Wave, string Id, (float X, float Z)[] From, int[] Counts)[] Lots =
    [
        (FirstLot, "first", [(FirstHover.X - 1.5f, FirstHover.Y), (FirstHover.X + 1.5f, FirstHover.Y)], [4, 5, 6]),
        (SideLot, "side", BesideTheHouses, [3, 4, 5]),
        (SecondLot, "second", [(SecondHover.X - 1.5f, SecondHover.Y), (SecondHover.X + 1.5f, SecondHover.Y)], [4, 5, 6]),
        (ThirdLot, "third", BehindTheHouses, [2, 3, 4]),
        (FirstRush, "rush", [(ThirdHover.X - 1.5f, ThirdHover.Y), (ThirdHover.X + 1.5f, ThirdHover.Y)], [3, 4, 5]),
        (SecondRush, "last", BehindTheScreens, [3, 4, 5]),
        (ThirdRush, "end", BehindTheScreens, [3, 4, 5]),
    ];

    /// <summary>The ids of everybody in the Meridian's pay, whose deaths nobody is asked about.</summary>
    public static string[] Meridian { get; } = [.. Lots.SelectMany(lot => Enumerable.Range(1, lot.Counts[^1]).Select(i => $"meridian.{lot.Id}.{i}"))];

    private static void BuildCrew(LevelBuilder b)
    {
        static GuardDef From(GuardDef guard, string clearance) => guard with { From = clearance };

        // Nobody starts out looking at a door the player comes in by: a room can always be looked into once, from its doorway.

        // The lookout has no gun: whoever is halfway up a chain can't do anything about one.
        // He looks along the bow all the time, and sees what his light is on and nothing else: so the light is the one thing to wait for.
        Crew(b, "lookout", Lookout, 6.5f, -251.4f, FaceWest, Sailor with { RunsForAlarmAfter = 4f, Dazzled = true }, WatchClothes);
        Crew(b, "chain.hand", ChainRoom, 6.2f, -238.4f, FaceEast, Sailor, WorksClothes);
        Crew(b, "chain.watch", ChainRoom, -6.8f, -238.4f, FaceSouth, From(Watchman, FromCovert), WatchClothes, (1.6f, -238.2f, FaceEast));

        // His round stays between the turbines and just aft of them: when it came to the fore end or to the stores, whoever stepped off the ladder or opened that door was seen nearly every time.
        Crew(b, "engines.watch", Engines, 0.4f, -221f, FaceSouth, Watchman, WatchClothes, (0.4f, -211f, FaceSouth), (4.6f, -210.6f, FaceSouth));
        Crew(b, "engines.hand", Engines, 11.9f, -213.6f, FaceEast, Sailor, WorksClothes);
        Crew(b, "engines.fitter", Engines, -8.3f, -212.8f, FaceWest, From(Sailor, FromSecret), WorksClothes);
        Crew(b, "catwalk.watch", Catwalk, -11.5f, -211f, FaceSouth, Watchman with { Torch = true }, WatchClothes, (-11.5f, -221f, FaceWest));
        Crew(b, "landing.watch", EnginesAft, -1f, -206.6f, FaceWest, From(Watchman, FromCovert), WatchClothes, (-9.6f, -206.6f, FaceEast));
        Crew(b, "storeman", Stores, 16.4f, -222.3f, FaceNorth, Sailor, SailorClothes);

        Crew(b, "alley.watch", Alley, 0.3f, -198f, FaceSouth, Watchman, WatchClothes, (0.3f, -163f, FaceNorth));
        Crew(b, "alley.second", Alley, -0.3f, -172f, FaceNorth, From(Watchman, FromCovert), WatchClothes, (-0.3f, -184f, FaceSouth));
        Crew(b, "mess.1", Mess, 9f, -188.97f, FaceSouth, Sitting, SailorClothes);
        Crew(b, "mess.2", Mess, 10.8f, -187.03f, FaceNorth, Sitting, SailorClothes);
        Crew(b, "mess.3", Mess, 12f, -183.87f, FaceSouth, From(Sitting, FromSecret), "sailor_woman");
        Crew(b, "cook", Galley, 8.8f, -172.9f, FaceSouth, Sailor, CookClothes);
        Crew(b, "cabin.officer", Cabin, 7.9f, -170.1f, FaceEast, Sleeping, OfficerClothes, high: 0.55f);

        // In the berths some are asleep and some aren't: one at cards with his back to the way through, another across the table who looks
        // over it, and one who can't sleep and goes to and fro between his bunk and his locker.
        Crew(b, "cards.1", Berths, CardsX - 0.95f, CardsZ, FaceEast, Sitting, SailorClothes);
        Crew(b, "cards.2", Berths, CardsX + 0.95f, CardsZ, FaceWest, From(Sitting, FromCovert), "sailor_woman");
        Crew(b, "restless", Berths, -14.9f, -185.5f, FaceSouth, Sailor, SailorClothes, (-14.3f, -193.4f, FaceWest));
        int sleeper = 0;
        foreach (int bunk in (int[])[0, 1, 2, 4, 6, 7, 9])
        {
            (float x, float z) = Bunks[bunk];
            GuardDef one = ++sleeper > 5 ? From(Sleeping, FromSecret) : Sleeping;
            Crew(b, $"sleeper.{sleeper}", Berths, x, z, FaceNorth, one, sleeper % 3 == 0 ? "sailor_woman" : SailorClothes, high: BunkLow);
        }

        Crew(b, "washing", Washroom, -15f, -180f, FaceWest, Sailor, SailorClothes);
        Crew(b, "laundry.hand", Laundry, -14.6f, -169f, FaceWest, From(Sailor, FromSecret), SailorClothes, (-6.3f, -162.2f, FaceEast));
        Crew(b, "cross.watch", Cross, 6.8f, -158.3f, FaceEast, From(Watchman, FromSecret), WatchClothes, (-9.4f, -158f, FaceSouth));

        Crew(b, "passage.watch", Passage, 0.3f, -152f, FaceSouth, Watchman, WatchClothes, (0.3f, -122f, FaceNorth));
        Crew(b, "scope.1", Operations, 15.4f, -150.4f, FaceEast, Sailor, SailorClothes);
        Crew(b, "scope.2", Operations, 15.4f, -143.6f, FaceEast, Sailor, "sailor_woman");
        Crew(b, "scope.3", Operations, 15.4f, -140.2f, FaceEast, From(Sailor, FromCovert), SailorClothes);
        Crew(b, "operations.officer", Operations, 8.7f, -148.4f, FaceSouth, Watchman with { Kind = GuardKind.Officer }, OfficerClothes, (11.6f, -145.4f, FaceEast), (8.7f, -142.6f, FaceEast));
        Crew(b, "flag.officer", FlagOffice, 8.5f, -133.5f, -160f, From(Watchman, FromSecret) with { Kind = GuardKind.Officer, Seated = true }, OfficerClothes);
        Crew(b, "computer.hand", Computers, -9.6f, -149f, FaceSouth, Sailor, SailorClothes, (-9.6f, -133f, FaceNorth));

        // Nobody knows anything is wrong: they come through the computers because they always do.
        Crew(b, "patrol.1", ReadyRoom, -9.8f, -129.8f, FaceEast, Watchman with { Wave = PatrolWave, Hidden = true, OnRounds = true, Torch = true }, WatchClothes, (-2.9f, -139f, FaceNorth), (-13.2f, -149f, FaceSouth), (-13.2f, -133f, FaceEast));
        Crew(b, "patrol.2", ReadyRoom, -9.8f, -126.4f, FaceEast, From(Watchman, FromSecret) with { Wave = PatrolWave, Hidden = true, OnRounds = true, Torch = true }, WatchClothes, (-6.1f, -133f, FaceNorth), (-6.1f, -149f, FaceWest));

        // And three who turn out for an alarm. Where one doesn't fail the mission, it has to cost something.
        foreach ((int number, float x, float z) in ((int, float, float)[])[(1, -4f, -130.2f), (2, -3.4f, -125.2f), (3, -5f, -125.2f)])
        {
            Crew(b, $"turnout.{number}", ReadyRoom, x, z, FaceEast, Watchman with { Wave = TurnoutWave, Hidden = true }, WatchClothes);
        }

        BuildDeckCrew(b);
        b.Ally(Eagle, Signals, new Vector3(20.2f, 0f, -109.9f), 90f, "eaglet");
    }

    private static void BuildDeckCrew(LevelBuilder b)
    {
        Crew(b, "deck.watch.1", Decks[4], -11.6f, -96f, FaceSouth, Watchman, WatchClothes);
        Crew(b, "deck.watch.2", Decks[5], 11.8f, -45f, FaceNorth, Watchman, WatchClothes);
        Crew(b, "deck.hand.1", Decks[5], -11.6f, -57f, FaceEast, Sailor, DeckClothes);
        Crew(b, "deck.watch.3", Decks[4], 11.9f, -90f, FaceSouth, Watchman, WatchClothes);
        Crew(b, "deck.watch.4", Decks[6], -11.8f, -34f, FaceNorth, Watchman, WatchClothes);
        Crew(b, "deck.hand.2", Decks[6], 11.6f, -24f, FaceWest, Sailor, DeckClothes);
        Crew(b, "deck.hand.3", Decks[4], 9.6f, -99.4f, FaceSouth, Sailor, DeckClothes);
        Crew(b, "deck.hand.4", Decks[5], -12.2f, -72f, FaceEast, Sailor, DeckClothes);

        string[] clearances = ["agent", FromSecret, FromCovert];
        foreach ((int wave, string id, (float X, float Z)[] from, int[] counts) in Lots)
        {
            for (int i = 0; i < counts[^1]; i++)
            {
                (float x, float z) = from[i % from.Length];
                bool heavy = i >= counts[1];
                GuardDef one = new(Wave: wave, Hidden: true) { Gun = "krieg", NeverYields = true, From = clearances[Array.FindIndex(counts, count => i < count)], Health = heavy ? 1.3f : 1f };
                b.Guard($"meridian.{id}.{i + 1}", DeckAt(z), new Vector3(x, 0f, z), FaceSouth, one, heavy ? HeavyClothes : MeridianClothes);
            }
        }
    }

    /// <summary>One of the ship's own, and the round he walks if he has one.</summary>
    private static void Crew(LevelBuilder b, string id, string room, float x, float z, float yaw, GuardDef guard, string outfit, params (float X, float Z, float Yaw)[] round) => Crew(b, id, room, x, z, yaw, guard, outfit, 0f, round);

    /// <summary>The same, for somebody who starts that far over the floor, in a bunk. Not for a seat: sitting is measured from the floor already.</summary>
    private static void Crew(LevelBuilder b, string id, string room, float x, float z, float yaw, GuardDef guard, string outfit, float high, params (float X, float Z, float Yaw)[] round)
    {
        string name = "crew." + id;
        if (round.Length > 0)
        {
            // A round may go from room to room: each place on it is in whichever room it is in.
            float y = b.RoomOf(room)!.FloorY;
            List<string> route = [];
            if (!guard.Hidden)
            {
                b.Pad($"{name}.0", room, new Vector3(x, y, z), yaw);
                route.Add($"{name}.0");
            }

            for (int i = 0; i < round.Length; i++)
            {
                // Those who are sent for walk the computer room, and not the room they were waiting in.
                b.Pad($"{name}.{i + 1}", guard.Hidden ? Computers : room, new Vector3(round[i].X, y, round[i].Z), round[i].Yaw);
                route.Add($"{name}.{i + 1}");
            }

            guard = guard with { Route = [.. route] };
        }

        b.Guard(name, room, new Vector3(x, b.RoomOf(room)!.FloorY + high, z), yaw, guard, outfit);
    }
}
