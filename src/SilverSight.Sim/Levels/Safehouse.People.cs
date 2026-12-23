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
            "The handover never happened, and now they know the house. Two of Corvane's people are in the street already; more will come by the yard, the cellar and the roofs.",
            "The office's papers are in a trunk in the study: top floor, the flat on the left of the stairs as you come up. Burn them in the stove. Hold the house until they have nothing left to send, then go out through the cellar: the old culvert runs to the canal.",
            "Neither stair goes all the way up. Each climbs one floor and stops, and the next flight is at the other end of the house: to change floor you go through the flats.",
        ],
        Notes =
        [
            new DossierNote("hask", "All of it, in the stove. Do not read it first. And do not let them settle on a floor behind you: if they are left standing in its back rooms while you are elsewhere, that floor is theirs. You will be warned."),
            new DossierNote("marsh", "The caretaker is Herr Adler, first floor. He has kept that house for us for eleven years and he will not leave it. There are tenants: a family below him, a student and a widow above. Please see that they are all still there tomorrow."),
            new DossierNote("quill", "Three door-knockers issued: set one by a landing door and two seconds later it is waiting for whoever comes through. The doors have bars: a bar holds about twenty seconds against a shoulder, from the side without the bar. Rifle and shotgun in the ground floor back room; cartridges there, with Adler, and in the study."),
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
