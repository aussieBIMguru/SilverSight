using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// Who is there: people at work, guards with pistols, the manager, Eagle, and the Meridian. Every number is a first guess.
public static partial class Factory
{
    /// <summary>Eagle; the manager on the floor and again at the office window; and the engineer the manager talks to.</summary>
    public const string Eagle = "eagle", ManagerOnTheFloor = "manager.floor", ManagerAtTheWindow = "manager.window", Engineer = "crew.engineer";

    /// <summary>Seconds of knowing the player before each goes for an alarm: a guard, and somebody at work.</summary>
    public const float GuardRunsAfter = 3f, WorkerRunsAfter = 2f;

    /// <summary>The waves: those who turn out for an alarm, and then the Meridian, in the order they are met.</summary>
    public const int TurnoutWave = 1, RopesAssembly = 4, SidesAssembly = 5, RopesMachining = 6, SidesMachining = 7, InGoods = 8, RoundTheJet = 9, FromTheHelicopter = 10, LastOnes = 11;

    private const string WorkerClothes = "lair_worker", CoatClothes = "technician", CoatWomanClothes = "technician_woman", GuardClothes = "works_guard", ManagerClothes = "guest_dark", MeridianClothes = "shadow", HeavyClothes = "shadow_elite", HelmetClothes = "helmet_guard";

    private static readonly GuardDef Guard = new() { Gun = "wren9", RunsForAlarmAfter = GuardRunsAfter }, Worker = new() { Unarmed = true, RunsForAlarmAfter = WorkerRunsAfter };

    /// <summary>Where people get out by, in rooms to the side: whoever gets there is away. None of them is a way the player has to go.</summary>
    private static readonly (string Id, string Room, float X, float Z, int Wall)[] WaysOut =
    [
        ("away.intake", Intake, -26.5f, -6.9f, South), ("away.lockers", Lockers, -31f, -26.6f, West), ("away.plant", Plant, 30.6f, -58.9f, North), ("away.stores", Stores, -30.8f, -61.4f, West), ("away.drawing", Drawing, -35f, -81f, West), ("away.laboratory", Laboratory, 35.2f, -89f, East),
    ];

    /// <summary>The Meridian: each lot's wave, where they come from, and how many there are at each clearance, easiest first.</summary>
    private static readonly (int Wave, string Id, string Room, (float X, float Z)[] From, int[] Counts)[] Lots =
    [
        (RopesAssembly, "roof", Assembly, [(-12f, -92f), (12f, -92f)], [2, 3, 4]),
        (SidesAssembly, "side", Drawing, [(-34.6f, -82.6f), (-33.2f, -81.4f), (-31.8f, -82.4f)], [2, 2, 3]),
        (RopesMachining, "crane", Machining, [(-1.5f, -39.5f), (10.5f, -33.5f)], [3, 3, 4]),
        (SidesMachining, "door", Plant, [(29.9f, -57.6f), (28.9f, -59f), (30.8f, -56.2f)], [2, 2, 3]),
        (InGoods, "goods", Goods, [(-18f, -10.6f), (-11.8f, -14.6f)], [1, 2, 2]),
        (RoundTheJet, "jet", Apron, [(-16f, 30f), (22.8f, 27f), (-22f, 36f), (10.6f, 41f), (-9f, 40f)], [3, 4, 5]),
        (FromTheHelicopter, "heli", Apron, [(Hover.X - 1.5f, Hover.Y), (Hover.X + 1.5f, Hover.Y)], [2, 3, 4]),
        (LastOnes, "last", Apron, [(-34.4f, 30f), (34f, 16f), (-34.4f, 33f)], [2, 2, 3]),
    ];

    private static string[] IdsOf(params int[] waves) => [.. Lots.Where(lot => waves.Length == 0 || waves.Contains(lot.Wave)).SelectMany(lot => Enumerable.Range(1, lot.Counts[^1]).Select(i => $"meridian.{lot.Id}.{i}"))];

    /// <summary>The ids of everybody in the Meridian's pay, whose deaths nobody is asked about.</summary>
    public static string[] Meridian { get; } = IdsOf();

    /// <summary>Those on the apron, who keep the jet on the ground.</summary>
    private static string[] AtTheJet => IdsOf(RoundTheJet, FromTheHelicopter, LastOnes);

    private static void BuildPeople(LevelBuilder b)
    {
        static GuardDef From(GuardDef guard, string clearance) => guard with { From = clearance };

        // Goods in, on the other side of the belt and of what is stacked along it: whoever climbs out of a crate is given the time to.
        Crew(b, "goods.guard", Goods, -16.9f, -5.4f, FaceSouth, Guard, GuardClothes, (-11.4f, -5.4f, FaceSouth));
        Crew(b, "goods.hand", Goods, -15f, -2.6f, FaceSouth, Worker, WorkerClothes);
        Crew(b, "dispatch.hand", Dispatch, 14.6f, -3.4f, FaceSouth, Worker, WorkerClothes);
        Crew(b, "dispatch.guard", Dispatch, 1.4f, -3.4f, FaceSouth, Guard, GuardClothes);

        // The machining hall: people at their machines, with their backs to the aisles, and two guards who walk them.
        Crew(b, "machining.1", Machining, -7f, -20.6f, FaceNorth, Worker, WorkerClothes);
        Crew(b, "machining.2", Machining, 2.4f, -33.9f, FaceSouth, Worker, WorkerClothes);
        Crew(b, "machining.3", Machining, 15f, -20.6f, FaceNorth, From(Worker, FromSecret), WorkerClothes);
        // At the shelf, with his back to the belt: where it is climbed on to is no place for somebody to be looking.
        Crew(b, "machining.loader", Machining, -18f, -56f, FaceWest, Worker, WorkerClothes);
        Crew(b, "machining.guard", Machining, -2.6f, -27.2f, FaceEast, Guard, GuardClothes, (17.6f, -27.2f, FaceNorth), (17.6f, -53f, FaceWest), (17.6f, -27.2f, FaceWest));
        Crew(b, "machining.second", Machining, -3f, -53f, FaceEast, From(Guard, FromCovert), GuardClothes, (-10f, -38.6f, FaceSouth));

        Crew(b, "lockers.1", Lockers, -30.4f, -21f, FaceWest, Worker, WorkerClothes);
        Crew(b, "canteen.1", Canteen, -25.4f, -42.47f, FaceSouth, Worker with { Seated = true }, WorkerClothes);
        Crew(b, "canteen.2", Canteen, -24.2f, -38.87f, FaceSouth, Worker with { Seated = true }, CoatWomanClothes);
        Crew(b, "canteen.3", Canteen, -26f, -35.27f, FaceSouth, From(Worker, FromSecret) with { Seated = true }, WorkerClothes);
        Crew(b, "tools.1", Tools, -30.5f, -54.5f, FaceWest, Worker, WorkerClothes);
        Crew(b, "inspection.1", Inspection, 24.3f, -29.4f, FaceEast, Worker, CoatClothes, (24.3f, -34.5f, FaceEast));
        Crew(b, "inspection.2", Inspection, 24.3f, -24.3f, FaceEast, From(Worker, FromCovert), CoatWomanClothes);
        Crew(b, "plant.1", Plant, 30.6f, -48f, FaceEast, Worker, WorkerClothes, (29.8f, -55f, FaceEast));

        Crew(b, "spine.guard", Spine, -3.4f, -62.2f, FaceNorth, Guard, GuardClothes, (-3.4f, -74.4f, FaceNorth));
        Crew(b, "clean.1", Clean, 5.9f, -66.1f, FaceSouth, Worker, CoatClothes);
        Crew(b, "clean.2", Clean, 14f, -66.2f, FaceSouth, From(Worker, FromSecret), CoatWomanClothes);
        // Out of sight of the door from the tool room: one left open is something to go and look at.
        Crew(b, "stores.1", Stores, -17.6f, -68.6f, FaceEast, Worker, WorkerClothes);

        // The assembly hall: one under the ring, two at the racks, a guard round the whole of it, and another from Covert Agent.
        Crew(b, "assembly.1", Assembly, 0f, -95.4f, FaceNorth, Worker, CoatClothes);
        Crew(b, "assembly.2", Assembly, -14f, -99.6f, FaceSouth, Worker, WorkerClothes);
        Crew(b, "assembly.3", Assembly, 14f, -99.6f, FaceSouth, From(Worker, FromSecret), CoatWomanClothes);
        Crew(b, "assembly.guard", Assembly, 17f, -95f, FaceWest, Guard, GuardClothes, (17f, -106f, FaceWest), (-18f, -106f, FaceSouth), (-18f, -95f, FaceWest), (-18f, -106f, FaceEast), (17f, -106f, FaceNorth));
        Crew(b, "assembly.second", Assembly, 9f, -116f, FaceWest, From(Guard, FromCovert), GuardClothes, (-9f, -116f, FaceEast));
        Crew(b, "drawing.1", Drawing, -33.4f, -90f, FaceWest, Worker, CoatClothes);
        Crew(b, "laboratory.1", Laboratory, 30.5f, -95.6f, FaceSouth, Worker, CoatWomanClothes);

        // Three who turn out for an alarm. Where one doesn't fail the mission, it has to cost something.
        foreach ((int number, float x, float z) in ((int, float, float)[])[(1, 11f, -14.6f), (2, 13f, -14.6f), (3, 16f, -14.6f)])
        {
            Crew(b, $"turnout.{number}", Dispatch, x, z, FaceNorth, Guard with { Wave = TurnoutWave, Hidden = true }, GuardClothes);
        }

        // The manager, twice over: among the mirrors, and then at the glass.
        // On the floor he has his back to the way the player comes: a pair who face you can't be listened to.
        b.Guard(ManagerOnTheFloor, Machining, new Vector3(8.4f, 0f, -41.7f), FaceNorth, Worker, ManagerClothes);
        b.Guard(Engineer, Machining, new Vector3(9.8f, 0f, -41.7f), 20f, Worker, CoatClothes);
        b.Guard(ManagerAtTheWindow, Office, new Vector3(0f, OfficeY, -120.9f), FaceSouth, Worker with { RunsForAlarmAfter = null, Hidden = true, Wave = 30 }, ManagerClothes);
        b.Pad("manager.leaves", Office, new Vector3(-8.2f, OfficeY, -128f), FaceWest);
        foreach ((string id, string room, float x, float z, int wall) in WaysOut)
        {
            // A fire door, with a sign over it: people run to somewhere, and the Meridian come from somewhere.
            b.Pad(id, room, new Vector3(x, 0f, z), FaceNorth);
            new RoomFitter(b, room, "way.").Hang(wall, wall is West or East ? z : x, 1f, 0f, 2.1f, "door_side").Hang(wall, wall is West or East ? z : x, 0.5f, 2.25f, 2.75f, "sign_exit");
        }

        BuildMeridian(b);
        b.Ally(Eagle, Apron, new Vector3(EagleX, 0f, 1.1f), FaceWest, "eaglet");
    }

    private static void BuildMeridian(LevelBuilder b)
    {
        string[] clearances = ["agent", FromSecret, FromCovert];
        foreach ((int wave, string id, string room, (float X, float Z)[] from, int[] counts) in Lots)
        {
            for (int i = 0; i < counts[^1]; i++)
            {
                (float x, float z) = from[i % from.Length];
                bool heavy = i >= counts[1];

                // A helmet on the last of each lot there is on Agent, so that they are met from the first, and on no more than one in three.
                bool helmet = !heavy && i == counts[0] - 1;
                GuardDef one = new(Wave: wave, Hidden: true) { Gun = "krieg", NeverYields = true, From = clearances[Array.FindIndex(counts, count => i < count)], Health = heavy ? 1.3f : 1f };
                b.Guard($"meridian.{id}.{i + 1}", room, new Vector3(x + (i >= from.Length ? 0.9f : 0f), 0f, z), FaceSouth, one, heavy ? HeavyClothes : helmet ? HelmetClothes : MeridianClothes);
            }
        }

        // The ropes from the two halls' roofs, and the pads under them.
        b.Pad("rope.assembly.w", Assembly, new Vector3(-12f, 0f, -92f), FaceSouth);
        b.Pad("rope.assembly.e", Assembly, new Vector3(12f, 0f, -92f), FaceSouth);
        b.Pad("rope.machining.w", Machining, new Vector3(-1.5f, 0f, -39.5f), FaceSouth);
        b.Pad("rope.machining.e", Machining, new Vector3(10.5f, 0f, -33.5f), FaceSouth);
    }

    private static DropDef[] Drops =>
    [
        new DropDef(RopesAssembly, [new DropLine("rope.assembly.w", AssemblyHigh), new DropLine("rope.assembly.e", AssemblyHigh)]) { After = Loud, AfterSeconds = 15f, WarnSeconds = 1.6f, Message = "ROPES, FROM THE SKYLIGHTS" },
        new DropDef(RopesMachining, [new DropLine("rope.machining.w", MachiningHigh), new DropLine("rope.machining.e", MachiningHigh)]) { Box = [-20f, MachiningNorth, 20f, -48f], BoxAfter = Loud, WarnSeconds = 1.6f, Message = "MORE ROPES" },
        new DropDef(FromTheHelicopter, RopesOf(Heli)) { Helicopter = Heli, WarnSeconds = 1.2f },
    ];

    private static PartyDef[] Parties =>
    [
        new PartyDef(SidesAssembly) { After = Loud, AfterSeconds = 42f, Call = "MORE, FROM THE WEST SIDE" },
        // As wide as the inspection room, or going round by it would miss them.
        new PartyDef(SidesMachining) { Box = [-20f, -40f, 33f, MachiningSouth], BoxAfter = Loud, Call = "MORE, FROM THE EAST SIDE" },
        new PartyDef(InGoods) { Box = [-20f, -26f, 33f, MachiningSouth], BoxAfter = Loud },
        new PartyDef(RoundTheJet) { After = Back },
        new PartyDef(LastOnes) { After = Back, AfterSeconds = 42f, Call = "MORE, BEHIND THE STORES" },
    ];

    /// <summary>One of the works' own, and the round they walk if they have one.</summary>
    private static void Crew(LevelBuilder b, string id, string room, float x, float z, float yaw, GuardDef guard, string outfit, params (float X, float Z, float Yaw)[] round)
    {
        string name = "crew." + id;
        if (round.Length > 0)
        {
            List<string> route = [$"{name}.0"];
            b.Pad($"{name}.0", room, new Vector3(x, 0f, z), yaw);
            for (int i = 0; i < round.Length; i++)
            {
                b.Pad($"{name}.{i + 1}", room, new Vector3(round[i].X, 0f, round[i].Z), round[i].Yaw);
                route.Add($"{name}.{i + 1}");
            }

            guard = guard with { Route = [.. route] };
        }

        b.Guard(name, room, new Vector3(x, 0f, z), yaw, guard, outfit);
    }
}
