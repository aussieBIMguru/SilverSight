using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The sea she is in, and what of her is only looked at from her own deck: her plating down to the
// water, her stem and her stern, the house under its upper deck, its roof and her funnel.
// She stands still and the sea goes by her (TRAIN's rule): the water itself, breaking crests on both
// sides that come up from ahead, pass, and come round again, the wash along her plating, and seas that
// lift to her rail. Ring the telegraph and it all slows. And she rolls (R34): the sea leans and lifts
// round her (SeaSwayDef), since she herself cannot.
public static partial class Freighter
{
    /// <summary>How fast the sea goes by, in metres a second: about twelve knots into the weather. A first guess.</summary>
    public const float SeaSpeed = 6f;

    /// <summary>The stretch of sea the crests pass along before they come round again: where it begins, and how long it is.</summary>
    public const float SeaFrom = -80f, SeaSpan = 300f;

    /// <summary>The swell across her, in metres a second, which runs whether she is under way or not; and the light on the water.</summary>
    public static readonly Vector2 Swell = new(0.5f, 1.3f);

    /// <inheritdoc cref="Swell"/>
    public static readonly Vector3 SeaLight = new(0.55f, 0.6f, 0.68f);

    /// <summary>How fast the water on the well deck runs across it, in metres a second. A first guess.</summary>
    public static readonly Vector2 Awash = new(0.5f, 2.2f);

    /// <summary>
    /// Her roll, as the sea shows it: how far it leans each way and how long a roll takes, how far it
    /// lifts and how long that takes. Small, so that the boat on the water is never under it. First guesses.
    /// </summary>
    public static readonly SeaSwayDef Roll = new(Beam / 2f) { RollDegrees = 1.4f, RollSeconds = 9f, HeaveMetres = 0.12f, HeaveSeconds = 6.3f };

    /// <summary>How many crests go by on each side of her, each of them two boards crossed; how many lengths of wash along each side; and how many seas lift to her weather rail.</summary>
    public const int CrestsASide = 16, WashASide = 9, SeasAtTheRail = 5;

    private static void BuildSea(Site s)
    {
        LevelBuilder b = s.Builder;
        for (int i = 0; i < CrestsASide * 2; i++)
        {
            bool port = i % 2 == 0;
            float along = SeaFrom + SeaSpan * (i / 2 + Chance(i, 1) * 0.7f) / CrestsASide;
            float off = 5f + Chance(i, 2) * 38f, wide = 7f + Chance(i, 3) * 9f, high = 1.1f + Chance(i, 4) * 1.3f;
            float z = port ? -off : Beam + off, turn = (port ? -1f : 1f) * (18f + Chance(i, 5) * 30f);

            // Each is two boards crossed, so that it has a face whichever way it is looked at; and each
            // goes well down under the water, so that when the sea drops away from it it is not left
            // standing on nothing.
            Vector3 min = new(along, SeaY - 1.7f, z - wide / 2f), max = new(along + 0.25f, SeaY + high, z + wide / 2f);
            b.Passing($"sea.crest.{i + 1}", Well, min, max, "wave_crest", MathF.Max(wide, high + 1.7f), turn);
            b.Passing($"sea.crest.{i + 1}.cross", Well, min, max with { Y = SeaY + high * 0.8f }, "wave_crest", MathF.Max(wide, high + 1.7f), turn + (port ? 62f : -62f));
        }

        // The wash along her plating: flat lengths of foam lying on the water against each side, going aft.
        for (int i = 0; i < WashASide * 2; i++)
        {
            bool port = i % 2 == 0;
            float along = SeaFrom + SeaSpan * (i / 2 + Chance(i, 11) * 0.6f) / WashASide;
            float length = 5f + Chance(i, 12) * 7f, wide = 1.2f + Chance(i, 13) * 1.6f;
            float inner = port ? -0.25f - wide : Beam + 0.25f;
            b.Passing($"sea.wash.{i + 1}", Well, new Vector3(along, SeaY + 0.02f, inner), new Vector3(along + length, SeaY + 0.1f, inner + wide), "river_foam", 2.5f);
        }

        // Seas that lift to her weather rail, the port one, and go aft along it: the top of one shows
        // over the deck's edge as it passes. These are what come aboard over the well deck.
        for (int i = 0; i < SeasAtTheRail; i++)
        {
            float along = SeaFrom + SeaSpan * (i + Chance(i, 21) * 0.5f) / SeasAtTheRail;
            float length = 6f + Chance(i, 22) * 5f, high = 0.5f + Chance(i, 23) * 0.5f;
            b.Passing($"sea.rail.{i + 1}", Well, new Vector3(along, SeaY - 1.5f, -1.5f), new Vector3(along + length, MainY + high, -0.35f), "wave_crest", length);
        }
    }

    /// <summary>A number from 0 to 1 that is always the same for the same two numbers: for placing things unevenly.</summary>
    private static float Chance(int a, int b)
    {
        uint hash = unchecked((uint)(a * 374761393 + b * 668265263));
        hash = (hash ^ (hash >> 13)) * 1274126177u;
        return ((hash ^ (hash >> 16)) & 0xFFFF) / 65535f;
    }

    /// <summary>Her hull and her house from outside. Everything here is only looked at.</summary>
    private static void BuildHull(Site s)
    {
        LevelBuilder b = s.Builder;
        const float keel = SeaY - 1.6f, skin = 0.06f, stern = Length - 2f;

        // Her sides, as slabs and not as one block: the holds and the two stairs are inside her, and
        // a block's top would be a floor across the head of each stair.
        b.Scenery("hull.port", Well, new Vector3(BowX, keel, -skin), new Vector3(stern, MainY - 0.02f, 0f), "ship_hull", 3f);
        b.Scenery("hull.starboard.fore", Well, new Vector3(BowX, keel, Beam), new Vector3(113.6f, MainY - 0.02f, Beam + skin), "ship_hull", 3f);
        b.Scenery("hull.starboard.aft", Well, new Vector3(AftX, keel, Beam), new Vector3(stern, MainY - 0.02f, Beam + skin), "ship_hull", 3f);

        // Her bows: the two flared sides, turned to follow the deck's edge, and the stem between them.
        float slant = MathF.Sqrt(BowX * BowX + 5.5f * 5.5f), turn = MathF.Atan2(5.5f, BowX) * 180f / MathF.PI;
        b.Scenery("hull.bow.port", Bow, new Vector3(BowX / 2f - slant / 2f, keel, 2.75f - skin), new Vector3(BowX / 2f + slant / 2f, MainY - 0.02f, 2.75f), "ship_hull", 3f, turn);
        b.Scenery("hull.bow.starboard", Bow, new Vector3(BowX / 2f - slant / 2f, keel, Beam - 2.75f), new Vector3(BowX / 2f + slant / 2f, MainY - 0.02f, Beam - 2.75f + skin), "ship_hull", 3f, -turn);
        b.Scenery("hull.stem", Bow, new Vector3(-skin, keel, 5.5f), new Vector3(0f, MainY + 0.5f, 10.5f), "ship_hull", 3f);

        // Her poop, aft of the house: a deck nobody gets to, its rails, the round of her stern and a staff.
        b.Scenery("poop.deck", BoatDeck, new Vector3(AftX, MainY - 0.14f, 0f), new Vector3(stern, MainY, Beam), "ship_deck", 2f);
        b.Scenery("poop.round", BoatDeck, new Vector3(stern, keel, 3f), new Vector3(Length, MainY, Beam - 3f), "ship_hull", 3f);
        b.Scenery("poop.transom", BoatDeck, new Vector3(stern - skin, keel, 0f), new Vector3(stern, MainY, Beam), "ship_hull", 3f);
        b.Scenery("poop.rail.port", BoatDeck, new Vector3(AftX, MainY, 0f), new Vector3(stern, MainY + 1.1f, 0.04f), "railing", 1.1f);
        b.Scenery("poop.rail.starboard", BoatDeck, new Vector3(AftX, MainY, Beam - 0.04f), new Vector3(stern, MainY + 1.1f, Beam), "railing", 1.1f);
        b.Scenery("poop.staff", BoatDeck, new Vector3(Length - 0.6f, MainY, 7.95f), new Vector3(Length - 0.5f, MainY + 3.4f, 8.05f), "gun_steel", 1f);
        b.Scenery("poop.sternlight", BoatDeck, new Vector3(Length - 0.7f, MainY + 1.6f, 7.85f), new Vector3(Length - 0.45f, MainY + 1.85f, 8.15f), "lamp_white_glow", 0.3f);
        b.Scenery("poop.capstan", BoatDeck, new Vector3(131f, MainY, 7.2f), new Vector3(132.6f, MainY + 1.1f, 8.8f), "hull_rust", 1f);

        // Aft of the deck cargo: the stack's after face, in its containers' doors, and what lies on the
        // strip of deck under the gangway.
        b.Scenery("gap.stack.n", GapPort, new Vector3(GapX, MainY, 0f), new Vector3(GapX + 0.05f, UpperY - 0.04f, 5.6f), "container_green_doors", 2.6f);
        b.Scenery("gap.stack.m", GapPort, new Vector3(GapX, MainY, 5.6f), new Vector3(GapX + 0.05f, UpperY - 0.04f, 11.6f), "container_rust_doors", 2.6f);
        b.Scenery("gap.stack.s", GapStarboard, new Vector3(GapX, MainY, 11.6f), new Vector3(GapX + 0.05f, UpperY - 0.04f, Beam), "container_blue_doors", 2.6f);
        b.Scenery("gap.under", GapPort, new Vector3(GapX + 0.05f, MainY - 0.14f, 7f), new Vector3(HouseX, MainY, 9f), "ship_deck", 2f);
        b.Scenery("gap.drums", GapPort, new Vector3(97.2f, MainY, 2f), new Vector3(99f, MainY + 1.1f, 4.4f), "drum", 1.1f);
        b.Scenery("gap.coil", GapStarboard, new Vector3(97f, MainY, 11.5f), new Vector3(98.6f, MainY + 0.5f, 13.1f), "rope_rail", 0.6f);

        // The house below its upper deck, as four faces and not one mass: the engine room is inside it
        // (R34). And the side decks at the level of the upper deck, which nothing else draws.
        b.Scenery("house.lower.front", Gallery, new Vector3(HouseX, MainY, 0f), new Vector3(HouseX + skin, UpperY - 0.05f, Beam), "ship_house", 2.8f);
        b.Scenery("house.lower.aft", BoatDeck, new Vector3(AftX - skin, MainY, 0f), new Vector3(AftX, UpperY - 0.05f, Beam), "ship_house", 2.8f);
        b.Scenery("house.lower.port", Gallery, new Vector3(HouseX, MainY, 0f), new Vector3(AftX, UpperY - 0.05f, skin), "ship_house", 2.8f);
        b.Scenery("house.lower.starboard", BoatDeck, new Vector3(HouseX, MainY, Beam - skin), new Vector3(AftX, UpperY - 0.05f, Beam), "ship_house", 2.8f);
        b.Scenery("house.sidedeck.port.deck", Gallery, new Vector3(FrontX, UpperY - 0.2f, 0f), new Vector3(AftX, UpperY - 0.05f, 2f), "ship_deck", 2f);
        b.Scenery("house.sidedeck.starboard.deck", BoatDeck, new Vector3(FrontX, UpperY - 0.2f, 14f), new Vector3(114.2f, UpperY - 0.05f, Beam), "ship_deck", 2f);

        // The wheelhouse's front, over the gallery: plating below the windows and above them, and a pier
        // at each end and between each pair. The glass itself is the wheelhouse's (BuildBridge).
        const float sillY = BridgeY + 0.9f, headY = BridgeY + 2.1f;
        b.Scenery("bridge.front.low", Gallery, new Vector3(FrontX - skin, BridgeY - 0.2f, 2f), new Vector3(FrontX, sillY, 14f), "ship_house", 2.8f);
        b.Scenery("bridge.front.high", Gallery, new Vector3(FrontX - skin, headY, 2f), new Vector3(FrontX, HouseTop, 14f), "hull_plate", 2f);
        foreach ((string name, float z0, float z1) in ((string, float, float)[])[("a", 2f, 2.9f), ("b", 6f, 6.5f), ("c", 9.5f, 10f), ("d", 13.1f, 14f)])
        {
            b.Scenery("bridge.front.pier." + name, Gallery, new Vector3(FrontX - skin, sillY, z0), new Vector3(FrontX, headY, z1), "hull_plate", 2f);
        }

        b.Scenery("bridge.dodger", Gallery, new Vector3(FrontX - 0.3f, BridgeY - 0.2f, 0f), new Vector3(FrontX + 0.2f, BridgeY - 0.05f, Beam), "hull_plate", 2f);

        // The house above it, where no deck stands against it to draw it: its port side, its back and its roof.
        b.Scenery("house.port", Gallery, new Vector3(FrontX, UpperY, 2f - skin), new Vector3(AftX, HouseTop, 2f), "ship_house", 2.8f);
        b.Scenery("house.aft", BoatDeck, new Vector3(AftX, UpperY, 2f), new Vector3(AftX + skin, HouseTop, 14f), "ship_house", 2.8f);
        b.Scenery("house.roof", Gallery, new Vector3(FrontX, HouseTop, 2f), new Vector3(AftX, HouseTop + 0.12f, 14f), "roof_felt", 3f);
        b.Scenery("house.sidedeck.port", Gallery, new Vector3(FrontX, UpperY, 0f), new Vector3(AftX, UpperY + 1.1f, 0.04f), "railing", 1.1f);

        // Her funnel, in the company's colours, and what stands round it.
        const float funnelHigh = 6.4f;
        b.Scenery("funnel", Gallery, new Vector3(113.5f, HouseTop + 0.12f, 5.8f), new Vector3(118.5f, HouseTop + funnelHigh, 10.2f), "funnel_band", funnelHigh);
        b.Scenery("funnel.cowl", Gallery, new Vector3(113.3f, HouseTop + funnelHigh, 5.6f), new Vector3(118.7f, HouseTop + funnelHigh + 0.3f, 10.4f), "gun_black", 1f);
        b.Scenery("funnel.vent.1", Gallery, new Vector3(120.4f, HouseTop, 4f), new Vector3(121.4f, HouseTop + 1.9f, 5f), "hull_plate", 1f);
        b.Scenery("funnel.vent.2", Gallery, new Vector3(120.4f, HouseTop, 11f), new Vector3(121.4f, HouseTop + 1.9f, 12f), "hull_plate", 1f);
        b.Scenery("monkey.rail", Gallery, new Vector3(FrontX, HouseTop + 0.12f, 2f), new Vector3(FrontX + 0.04f, HouseTop + 1.1f, 14f), "railing", 1f);
        b.Scenery("monkey.compass", Gallery, new Vector3(105.6f, HouseTop + 0.12f, 7.6f), new Vector3(106.4f, HouseTop + 1.4f, 8.4f), "brass", 0.8f);
        b.Scenery("masthead.light", Gallery, new Vector3(106.7f, HouseTop + 4.6f, 7.85f), new Vector3(107f, HouseTop + 4.9f, 8.15f), "lamp_white_glow", 0.3f);
        b.Scenery("masthead.post", Gallery, new Vector3(106.9f, HouseTop + 0.12f, 7.92f), new Vector3(107.06f, HouseTop + 5.2f, 8.08f), "gun_steel", 1f);
        b.Scenery("sidelight.port", Gallery, new Vector3(104.4f, BridgeY + 1.3f, 1.7f), new Vector3(104.9f, BridgeY + 1.6f, 1.95f), "lamp_red_glow", 0.3f);
    }
}
