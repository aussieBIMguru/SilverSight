using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// Who is on the platform, and what you are there to do. Everyone on duty has somewhere to walk or someone to
// watch: nobody stands in a room waiting to be found (Gavin, 23 Dec 2026). The men an alarm brings are
// nowhere until it rings, and then come out of two dead ends.
public static partial class PlatformRig
{
    /// <summary>The crew held on the platform: the mission's hostages.</summary>
    public static IReadOnlyList<string> Crew { get; } = ["crew.hand", "crew.engineer"];

    private static void BuildPeople(LevelBuilder b)
    {
        GuardDef Soldier(params string[] route) => new(GuardKind.Soldier, route);
        GuardDef Officer(params string[] route) => new(GuardKind.Officer, route);
        void Post(string id, string room, float x, float y, float z, float yaw) => b.Pad(id, room, new Vector3(x, y, z), yaw);

        // The gantries: three men on the walks. No alarm button is anywhere near them: they can be taken
        // quietly, one at a time, or simply shot.
        Post("post.gantry.ladder", "gantry.a", 1.5f, LowerY, 19f, 90f);
        Post("post.gantry.mid", "gantry.c", 13f, LowerY, 19f, -90f);
        Post("post.gantry.east", "gantry.corner.e", 20.8f, LowerY, 19f, 0f);
        Post("post.gantry.plat.e", "gantry.plat.e", 24f, LowerY, 6f, 180f);
        Post("post.gantry.plat.w", "gantry.plat.w", -8f, LowerY, 6f, 180f);
        Post("post.gantry.west", "gantry.west", -5f, LowerY, 14f, 0f);
        b.Guard("guard.gantry.walk", "gantry.c", new Vector3(13f, LowerY, 19f), -90f, Soldier("post.gantry.mid", "post.gantry.ladder"));
        b.Guard("guard.gantry.east", "gantry.plat.e", new Vector3(24f, LowerY, 6f), 180f, Soldier("post.gantry.plat.e", "post.gantry.east"));
        b.Guard("guard.gantry.west", "gantry.plat.w", new Vector3(-8f, LowerY, 6f), 180f, Officer("post.gantry.plat.w", "post.gantry.west"));

        // Under the rig: one man between the lobby and the generator.
        Post("post.under.lobby", "under.lobby", 7f, LowerY, 13.6f, 90f);
        Post("post.under.plant", "under.plant", 14.6f, LowerY, 9.4f, 0f);
        b.Guard("guard.under", "under.lobby", new Vector3(7f, LowerY, 13.6f), 90f, Soldier("post.under.lobby", "post.under.plant"));

        // The hub: one man walks its length.
        Post("post.hub.west", "hub", 1.6f, 0f, 0f, 90f);
        Post("post.hub.east", "hub", 20.4f, 0f, 0f, -90f);
        b.Guard("guard.hub", "hub", new Vector3(20.4f, 0f, 0f), -90f, Soldier("post.hub.east", "post.hub.west"));

        // The first hostage, and the man holding him.
        Post("post.held.hub", "hub.held", 5.4f, 0f, -3.4f, -60f);
        b.Guard("guard.held.hub", "hub.held", new Vector3(5.4f, 0f, -3.4f), -60f, Officer("post.held.hub"));
        b.Person(Crew[0], "hub.held", new Vector3(1.2f, 0f, -6.4f), -90f, "crew", FigureRole.Hostage, captor: "guard.held.hub");

        // The guards' room: two talk at the table, and the one with the blue card on him walks the room.
        // At the table's two ends, facing each other across it.
        Post("post.guards.table.a", "hub.guards", 11.9f, 0f, -4.65f, -90f);
        Post("post.guards.table.b", "hub.guards", 15.2f, 0f, -4.65f, 90f);
        Post("post.guards.bunks", "hub.guards", 10f, 0f, -6.8f, 0f);
        Post("post.guards.door", "hub.guards", 19.6f, 0f, -6.6f, 180f);
        b.Guard("guard.room.a", "hub.guards", new Vector3(11.9f, 0f, -4.65f), -90f, Soldier("post.guards.table.a") with { ChatsWith = "guard.room.b" });
        b.Guard("guard.room.b", "hub.guards", new Vector3(15.2f, 0f, -4.65f), 90f, Officer("post.guards.table.b", "post.guards.door") with { ChatsWith = "guard.room.a" });
        b.Guard("guard.room.card", "hub.guards", new Vector3(10f, 0f, -6.8f), 0f, Soldier("post.guards.bunks", "post.guards.door") with { Carries = CardLevel.Blue });

        // The barracks: a pair who meet at the table, and one who walks the length of the room.
        Post("post.barracks.table", "barracks", -6.8f, 0f, 0f, -90f);
        Post("post.barracks.north", "barracks", -5f, 0f, -7.4f, 180f);
        Post("post.barracks.south", "barracks", -5f, 0f, 4.8f, 0f);
        Post("post.barracks.lockers", "barracks", -8.4f, 0f, 2.6f, 90f);
        b.Guard("guard.barracks.a", "barracks", new Vector3(-6.8f, 0f, 0f), -90f, Soldier("post.barracks.table", "post.barracks.lockers") with { ChatsWith = "guard.barracks.b" });
        b.Guard("guard.barracks.b", "barracks", new Vector3(-5f, 0f, -7.4f), 180f, Soldier("post.barracks.north", "post.barracks.table") with { ChatsWith = "guard.barracks.a" });
        b.Guard("guard.barracks.walk", "barracks", new Vector3(-5f, 0f, 4.8f), 0f, Officer("post.barracks.south", "post.barracks.north"));

        // The laboratory: the scientist, and the guard on her, who has the second card.
        Post("post.lab.door", "west.lab", -11.4f, 0f, -1.5f, -90f);
        Post("post.lab.bench", "west.lab", -15.4f, 0f, -1.6f, 0f);
        b.Guard("guard.lab", "west.lab", new Vector3(-11.4f, 0f, -1.5f), -90f, Soldier("post.lab.door", "post.lab.bench") with { Carries = CardLevel.Amber });
        b.Person("crew.scientist", "west.lab", new Vector3(-14.4f, 0f, -2.5f), 0f, "coat_woman", FigureRole.Civilian);

        // The second hostage, and her guard.
        Post("post.held.west", "west.held", -11.6f, 0f, 2.4f, -120f);
        b.Guard("guard.held.west", "west.held", new Vector3(-11.6f, 0f, 2.4f), -120f, Soldier("post.held.west"));
        b.Person(Crew[1], "west.held", new Vector3(-16.2f, 0f, 3.2f), -90f, "crew_woman", FigureRole.Hostage, captor: "guard.held.west");

        // Past the second door: one man under the camera, and the officer at the vault's post.
        Post("post.ante.a", "west.ante", -15.6f, 0f, -5.4f, -90f);
        Post("post.ante.b", "west.ante", -12f, 0f, -7.6f, 90f);
        b.Guard("guard.ante", "west.ante", new Vector3(-15.6f, 0f, -5.4f), -90f, Soldier("post.ante.a", "post.ante.b"));
        Post("post.vault.desk", "west.post", -29.8f, 0f, -6.8f, -90f);
        Post("post.vault.door", "west.post", -26.4f, 0f, -5.4f, 180f);
        b.Guard("guard.vault", "west.post", new Vector3(-29.8f, 0f, -6.8f), -90f, Officer("post.vault.desk", "post.vault.door"));

        // The deck: two walk it in opposite directions.
        Post("post.deck.door", "deck.main", 24f, 0f, 2f, -90f);
        Post("post.deck.north", "deck.main", 29f, 0f, -7.4f, 0f);
        Post("post.deck.south", "deck.main", 27.6f, 0f, 7.4f, 180f);
        Post("post.deck.pad", PadRoom, 36f, 0f, 0f, 90f);
        b.Guard("guard.deck.one", "deck.main", new Vector3(29f, 0f, -7.4f), 0f, Soldier("post.deck.north", "post.deck.pad", "post.deck.south", "post.deck.door"));
        b.Guard("guard.deck.two", "deck.main", new Vector3(27.6f, 0f, 7.4f), 180f, Soldier("post.deck.south", "post.deck.pad", "post.deck.north", "post.deck.door") with { ChatsWith = "guard.deck.one" });

        // What an alarm brings: nobody is there until it rings. The first three come up over the far end of
        // the helipad (the deck is the ambush), the second three out of the store under the rig.
        for (int i = 0; i < 3; i++)
        {
            b.Guard($"reserve.deck.{i + 1}", PadRoom, new Vector3(38.6f, 0f, -6f + i * 6f), 90f, new GuardDef(i == 1 ? GuardKind.Officer : GuardKind.Soldier, Wave: 1, Hidden: true));
            b.Guard($"reserve.under.{i + 1}", "under.store", new Vector3(5f + i * 1.3f, LowerY, 7.6f), 180f, new GuardDef(Wave: 2, Hidden: true));
        }

        b.Mission = new MissionDef("Platform")
        {
            Place = "North Sea, off the shipping lanes",
            // A bonus file, opened by finishing the campaign (Gavin, 25 Dec 2026: "Maybe set its scene as
            // Sparrow's first proper mission"): an old order, from before any of it. The words that say
            // so are Claude's, for him to check.
            // (In the date line and not a paragraph of its own: one more paragraph made the order two spreads.)
            When = "Your first order, years ago. 0410 hours",
            Briefing =
            [
                "Halcyon Platform went quiet two days ago. The men who took it hold two of the crew, and have a company scientist working under guard.",
                "Go in by boat. The Section wants the shipping files, and the crew alive: their guards will turn on them if they see you coming. They leave by helicopter. You go back to the boat.",
            ],

            // Kept short enough that the rig's order is one spread: the Chief and Hask under the photograph.
            Notes =
            [
                new DossierNote("ellery", "The scientist is not to be harmed. Bring the crew home, Sparrow. E."),
                new DossierNote("hask", "Nobody on the gantries can reach an alarm. Deal with them there, quietly, and the rig sleeps on. H."),
                new DossierNote("marsh", "Two doors want cards, and cards live in pockets. As for the scientist, I do hope she is being difficult."),
                new DossierNote("quill", "Decoder, copier, jammer and one charge, all signed for. The charge is for the generator, if the Section asks for it done. Do not test it on the boat. Pemberton tested one on a boat."),
            ],
            Loadout = [new LoadoutItem("halden_s"), new LoadoutItem("wren9"), new LoadoutItem("knife"), new LoadoutItem("grenade", 3)],
            Kit = [ItemKind.Decoder, ItemKind.Copier, ItemKind.Jammer, ItemKind.Charge],
            SafeRooms = [PadRoom],
            Cues =
            [
                new RadioCueDef("A blue card in the guards' room off this corridor") { Rooms = ["hub"], Seen = true },
                new RadioCueDef("Whoever minds the scientist has the other card") { Rooms = ["west.ante"], Seen = true },
            ],

            // A first guess: nobody has played it.
            TargetSeconds = 600f,

            // Small rooms with two and three men in them, one with a card on him, and the crew's guards facing the crew.
            BadgesNotOffered = [SilverSight.Sim.Missions.BadgeKind.NeverSeen, SilverSight.Sim.Missions.BadgeKind.NoKills],
            Objectives =
            [
                new ObjectiveDef("files", ObjectiveKind.Collect, "Copy the shipping files") { Targets = ["platform.files"] },
                new ObjectiveDef("crew", ObjectiveKind.Rescue, "Get the crew to the helipad"),
                new ObjectiveDef("unharmed", ObjectiveKind.Avoid, "Harm none of the crew") { Rule = AvoidRule.HarmCivilian },
                new ObjectiveDef("ledger", ObjectiveKind.Collect, "Take the ledger from the vault safe") { Targets = ["platform.ledger"], From = "secret" },
                new ObjectiveDef("generator", ObjectiveKind.Destroy, "Destroy the generator under the rig") { Targets = ["under.generator"], From = "secret" },
                new ObjectiveDef("quiet", ObjectiveKind.Avoid, "Raise no alarm before the files are copied")
                {
                    Rule = AvoidRule.Alarm, Until = "files", From = "covert", Radio = "Files received. Make all the noise you like.",
                },
                new ObjectiveDef("out", ObjectiveKind.Escape, "Return to the boat") { Targets = [BoatRoom] },
            ],
        };
    }
}
