using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// Who comes for the house, who lives in it, and what you are there to do. The attackers are Corvane's
// hired men: no two dressed alike, and each wave waits somewhere you cannot see until it is sent (an
// archway off the street, a passage off the yard, the culvert, the next roof). Two of them stand in the
// street from the start, as the briefing says. The tenants are in the house's other file.
public static partial class Safehouse
{
    /// <summary>How many men each wave brings: the street; the yard and the cellar; the roof. First guesses.</summary>
    public const int StreetMen = 6, YardMen = 4, CellarMen = 3, RoofMen = 5;

    /// <summary>How many of the street's men stand in plain view from the start, watching the door.</summary>
    public const int StreetWatchers = 2;

    /// <summary>How many charges you carry, and how many places there are to set one.</summary>
    public const int ChargesCarried = 3;

    /// <summary>The id of a door bar: <c>street</c>, <c>yard</c>, or a floor's <c>west</c>, <c>east</c> or <c>party</c> door.</summary>
    public static string Bar(string door, int floor = Ground) => door is "street" or "yard" ? $"bar.{door}" : $"bar.f{floor}.{door}";

    /// <summary>The id of a charge's spot: beside a landing door on a floor, or <c>charge.back</c> and <c>charge.cellar</c>.</summary>
    public static string ChargeSpot(int floor, bool west) => $"charge.f{floor}.{(west ? "west" : "east")}";

    /// <summary>
    /// How far along its wall from the middle of a door its bar, or a charge's place, is: far enough that
    /// someone facing the door to open it is not offered the bar instead.
    /// </summary>
    public const float BesideDoorMetres = 1.6f;

    private static float BarBesideDoor(float door, float side) => door + side * BesideDoorMetres;

    /// <summary>Seconds of holding Use at the stove to burn the papers. A first guess: long enough to have to buy.</summary>
    public const float BurnSeconds = 10f;

    /// <summary>What the hired men wear, in turn: an overcoat, a grey suit, a long coat, a suit again. Their leaders wear a cap.</summary>
    private static readonly string[] HiredLooks = ["hired", "security", "plainclothes", "traveller"];

    /// <summary>
    /// The men already in the house: an id, the floor and room each stands in, where, and the door he
    /// watches (in plan). The climb goes east stair, west stair, east stair, so on the first floor you
    /// cross from east to west, on the second from west to east and on the third from east to west:
    /// each is in a room on that crossing with his face to the door you open. How many and where are
    /// first guesses until played.
    /// </summary>
    public static readonly (string Id, int Floor, string Part, float X, float Z, Vector2 Watches)[] Insiders =
    [
        ("inside.1", 1, "a.front", 5.6f, 3.3f, new Vector2(8f, 6f)),
        ("inside.2", 2, "b.back", 15.5f, 8.2f, new Vector2(12f, 9f)),
        ("inside.3", 3, "b.front", 16f, 3.8f, new Vector2(20.25f, 3f)),
        ("inside.4", 3, "a.back", 8.6f, 8.4f, new Vector2(12f, 9f)),
    ];

    /// <summary>
    /// The men left behind for the way out: an id, the room, where, and the door each watches. On the
    /// ground floor the way down crosses from the east stair to the west one, then the cellar from the
    /// west stair to the culvert. First guesses until played.
    /// </summary>
    public static readonly (string Id, string Room, float X, float Y, float Z, Vector2 Watches)[] LateMen =
    [
        ("late.1", Room(Ground, "b.front"), 15.5f, 0f, 3.4f, new Vector2(20.25f, 3f)),
        ("late.2", Room(Ground, "a.back"), 7f, 0f, 10.2f, new Vector2(12f, 9f)),
        ("late.3", "cellar.coal", 8.6f, -Storey, 9.6f, new Vector2(3.75f, 3f)),
        ("late.4", "cellar.boiler", 18.4f, -Storey, 7.6f, new Vector2(12f, 6f)),
    ];

    /// <summary>What the player is told when the first of the men left behind takes his place.</summary>
    public const string LateCall = "SOME OF THEM STAYED BELOW: MIND THE WAY DOWN";

    /// <summary>The facing, in degrees, that looks from a place to a point in plan.</summary>
    private static float Towards(Vector3 from, Vector2 point) => MathF.Atan2(-(point.X - from.X), -(point.Y - from.Z)) * 180f / MathF.PI;

    private static void BuildPeople(LevelBuilder b)
    {
        int dressed = 0;
        void Man(string id, string room, float x, float y, float z, float yaw, int wave, bool leader = false, bool hidden = true) =>
            b.Guard(id, room, new Vector3(x, y, z), yaw, new GuardDef(leader ? GuardKind.Officer : GuardKind.Soldier, Wave: SiegeDef.FirstWave + wave, Hidden: hidden),
                leader ? "hired_hat" : HiredLooks[dressed++ % HiredLooks.Length]);

        // The street. Two by the van from the start, watching the door; four more in the carriage arch.
        Man("street.1", Street, 12.6f, 0f, -6.3f, 180f, wave: 0, hidden: false);
        Man("street.2", Street, 19.2f, 0f, -6.5f, 150f, wave: 0, hidden: false);
        for (int i = 0; i < StreetMen - StreetWatchers; i++)
        {
            Man($"street.{i + StreetWatchers + 1}", StreetArch, Width + 7.4f + i * 1.4f, 0f, i % 2 == 0 ? -5.8f : -4.3f, 90f, wave: 0, leader: i == 0);
        }

        // The yard's men in the passage from the next yard; the cellar's well down the culvert.
        for (int i = 0; i < YardMen; i++)
        {
            Man($"yard.{i + 1}", YardPassage, Width + 0.9f + i * 1.1f, 0f, Depth + (i % 2 == 0 ? 1.9f : 3.1f), 90f, wave: 1, leader: i == 1);
        }

        for (int i = 0; i < CellarMen; i++)
        {
            Man($"cellar.{i + 1}", CulvertTunnel, Width + 6.8f + i * 2f, FloorY(Cellar), 5.1f, 90f, wave: 1);
        }

        // The roof's men behind the next house's chimney stack.
        for (int i = 0; i < RoofMen; i++)
        {
            Man($"roof.{i + 1}", NextRoof, Width + 5.2f + i % 2 * 1.6f, FloorY(Roof), 3.6f + i * 1.25f, 90f, wave: 2, leader: i == 0);
        }

        // Already inside (Gavin, 24 Dec 2026: "guards in some rooms ready for you as you head upward").
        // They came over the roofs in the night and sit on the upper floors. Each stands in a room the
        // climb has to cross, facing the door you come through. They are on duty, not a wave: they
        // do not go looking for you, and a floor is not lost for their standing on it.
        foreach ((string id, int floor, string part, float x, float z, Vector2 watches) in Insiders)
        {
            Vector3 at = new(x, FloorY(floor), z);
            b.Guard(id, Room(floor, part), at, Towards(at, watches), new GuardDef(GuardKind.Soldier), HiredLooks[dressed++ % HiredLooks.Length]);
        }

        // Left behind (the same note: "a few guards lower down in fixed positions that spawn once you're
        // heading down"). Nowhere until the siege is over; then each takes his place on the way out,
        // and only while you cannot see it.
        foreach ((string id, string room, float x, float y, float z, Vector2 watches) in LateMen)
        {
            Vector3 at = new(x, y, z);
            b.Guard(id, room, at, Towards(at, watches), new GuardDef(GuardKind.Soldier, Wave: SiegeDef.LateWave, Hidden: true), HiredLooks[dressed++ % HiredLooks.Length]);
        }

        // The caretaker, in his own chair by his own range. He will not leave his house; keep them off him.
        b.Seated(Caretaker, Room(1, "b.back"), new Vector3(Width - 5.65f, FloorY(1), 8.85f), 0f, "clerk");

        // You come in by the street door with the papers still to burn.
        Vector3 start = new(8f, 0f, 2.6f);
        b.Pad(StartPad, Room(Ground, "a.front"), start, 180f);
        b.Pad(HalcyonRig.StartPad, Room(Ground, "a.front"), start, 180f);
    }

    private static void BuildMission(LevelBuilder b) => b.Mission = new MissionDef("Safehouse")
    {
        Place = "Number 14, the old town",
        When = "0540 hours. First light",
        Briefing =
        [
            "The handover never happened. The contact is dead, the police have your description, and by first light Corvane's people have the address of the one house in the old town that was ours.",
            "The office's papers are still in it. Burn them, hold the house until they have nothing left to send, and get out from under it. There are people living there who have nothing to do with us.",
        ],
        Notes =
        [
            new DossierNote("ellery", "Burn everything, Sparrow, every sheet, and do not stop to look at what you are burning. I am so sorry about the quay. I had no idea our friend was in any danger. E."),
            new DossierNote("hask", "Her order to burn it all was on my desk before they were in the street. Think about that later. Do not let them settle on a floor behind you: a floor they are left standing on is theirs. You will be warned. H."),
            new DossierNote("marsh", "The caretaker is Herr Adler, first floor. He has kept that house for us for eleven years and he will not leave it. There are tenants: a family below him, a student and a widow above. Please see that they are all still there tomorrow."),
            new DossierNote("quill", "Three door-knockers: set one by a door and two seconds later it is waiting for whoever comes through. The doors have bars, and a bar holds about twenty seconds against a shoulder. Something heavier is in the house already, downstairs at the back, with cartridges. Pemberton set one on his own door."),
        ],
        Cues =
        [
            new RadioCueDef("The papers are in the study: top floor, left of the stair") { Rooms = [Room(Ground, "a.front")], NotBefore = 3f, Seen = true },
            new RadioCueDef("Neither stair goes all the way up: cross the flats") { Rooms = [Room(Ground, "a.front")], Seen = true },
        ],
        TargetSeconds = 300f,
        Loadout = [new LoadoutItem("halden_s")],
        Kit = [.. Enumerable.Repeat(ItemKind.Charge, ChargesCarried)],
        Objectives =
        [
            new ObjectiveDef("burn", ObjectiveKind.Use, "Burn the papers") { Targets = [Stove], Radio = "That's the lot. Now make them pay for the stairs." },
            new ObjectiveDef("hold", ObjectiveKind.Hold, "Hold the house") { Radio = "That's all they have. Cellar, now, before they find more." },
            new ObjectiveDef("caretaker", ObjectiveKind.Protect, "Save the caretaker") { Targets = [Caretaker], From = "secret" },
            new ObjectiveDef("floors", ObjectiveKind.Avoid, "Lose none of the three floors") { Rule = AvoidRule.LoseGround, From = "covert" },
            new ObjectiveDef("out", ObjectiveKind.Escape, "Leave by the cellar") { Targets = [Culvert] },
        ],
    };
}
