using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The freighter, moored along the quay's east end with her bow to the north. A gangway climbs to her
// deck; her deck cargo and hatches are forward, her house and bridge aft. The strip of water between
// the quay and her side is two low rooms nobody can get into: they are there so that eyes and bullets
// pass between ship and shore, as they would.
public static partial class Shipyard
{
    /// <summary>The freighter's rooms: the cargo deck, the gangway's head, and the top of her bridge.</summary>
    public const string ShipDeck = "ship.deck", GangwayHead = "ship.gangway.head", ShipBridge = "ship.bridge";

    /// <summary>The steps of the gangway, quay end first: filled in as the ship is built.</summary>
    public static IReadOnlyList<string> Gangway => _gangway;

    private static string[] _gangway = [];

    private const float ShipWest = 208f, ShipEast = 232f, HouseNorth = 40f, HouseSouth = 52f, GangwayNorth = 28f, GangwaySouth = 31f;

    private static void BuildShip(Site s)
    {
        LevelBuilder b = s.Builder;
        RoomLook deckLook = new("ship_house", "deck_plate", "ship_house");
        RoomLook waterLook = new("hull_rust", "sea", "sea");
        float top = DeckY + 3f;
        RoomDef Deck(RoomDef room, params int[] rails) => Open(room) with { RailEdges = rails, RailHeight = 1f, TextureMetres = 3f };
        RoomDef Water(RoomDef room) => Open(room) with { RailHeight = 0.05f, FloorFlow = HarbourFlow };

        string waterNorth = b.Box("water.north", LandX, 0f, ShipWest, GangwayNorth, SeaY - 0.2f, SeaY - 0.1f, waterLook, Water);
        string waterSouth = b.Box("water.south", LandX, GangwaySouth, ShipWest, LandZ, SeaY - 0.2f, SeaY - 0.1f, waterLook, Water);

        string bow = b.Box("ship.bow", ShipWest, 0f, ShipEast, 4f, DeckY, top, deckLook, room => Deck(room, North, East));
        string foreWest = b.Box("ship.side.w.fore", ShipWest, 4f, 212f, GangwayNorth, DeckY, top, deckLook, room => Deck(room));
        string head = b.Box(GangwayHead, ShipWest, GangwayNorth, 212f, GangwaySouth, DeckY, top, deckLook, room => Deck(room));
        string aftWest = b.Box("ship.side.w.aft", ShipWest, GangwaySouth, 212f, HouseNorth, DeckY, top, deckLook, room => Deck(room));
        string deck = b.Box(ShipDeck, 212f, 4f, 228f, HouseNorth, DeckY, top, deckLook, room => Deck(room));
        string east = b.Box("ship.side.e", 228f, 4f, ShipEast, HouseNorth, DeckY, top, deckLook, room => Deck(room, East));
        string passWest = b.Box("ship.pass.w", ShipWest, HouseNorth, 212f, HouseSouth, DeckY, top, deckLook, room => Deck(room));
        string passEast = b.Box("ship.pass.e", 228f, HouseNorth, ShipEast, HouseSouth, DeckY, top, deckLook, room => Deck(room, East));
        string stern = b.Box("ship.stern", ShipWest, HouseSouth, ShipEast, LandZ, DeckY, top, deckLook, room => Deck(room, East, South));
        string bridge = b.Box(ShipBridge, 212f, HouseNorth, 228f, HouseSouth, BridgeY, BridgeY + 0.3f, new RoomLook("ship_house", "deck_plate", "ship_house"), room => Open(room) with { TextureMetres = 3f });

        foreach ((string a, string c) in ((string, string)[])
        [
            (bow, foreWest), (bow, deck), (bow, east), (foreWest, head), (head, aftWest), (foreWest, deck), (head, deck), (aftWest, deck), (deck, east),
            (aftWest, passWest), (east, passEast), (passWest, stern), (passEast, stern),

            // Her bridge is over the house: joined to the decks round it for the eye, and reached by a ladder.
            (deck, bridge), (passWest, bridge), (passEast, bridge), (stern, bridge),
        ])
        {
            b.Link(a, c);
        }

        // The water: railed off from the quay and from her side, and seen across.
        foreach (string ground in s.Around(LandX, 0f, LandX + 0.1f, LandZ))
        {
            RoomDef room = b.RoomOf(ground)!;
            float north = room.Outline.Min(point => point.Y), south = room.Outline.Max(point => point.Y);
            if (north < GangwayNorth - 0.05f)
            {
                b.Link(ground, waterNorth, fence: true);
            }

            if (south > GangwaySouth + 0.05f)
            {
                b.Link(ground, waterSouth, fence: true);
            }
        }

        b.Link(waterNorth, bow, fence: true);
        b.Link(waterNorth, foreWest, fence: true);
        b.Link(waterSouth, aftWest, fence: true);
        b.Link(waterSouth, passWest, fence: true);
        b.Link(waterSouth, stern, fence: true);

        // The gangway: twelve steps of 0.2 up from the quay to her deck.
        IReadOnlyList<string> steps = b.Steps(
            "gangway", new Vector2(LandX, GangwayNorth), Vector2.UnitX, Vector2.UnitY, width: GangwaySouth - GangwayNorth, count: 12, tread: (ShipWest - LandX) / 12f,
            baseY: 0f, rise: DeckY / 12f, ceilingY: top, new RoomLook("hull_rust", "grating", "hull_rust"), room => Open(room) with { RailHeight = 1f });
        _gangway = [.. steps];
        b.Link(s.Ground(LandX - 0.3f, (GangwayNorth + GangwaySouth) / 2f), steps[0]);
        b.Link(steps[^1], head);
        foreach (string step in steps)
        {
            b.Link(step, waterNorth, fence: true);
            b.Link(step, waterSouth, fence: true);
        }

        // The way up to her bridge: a ladder on the front of the house, and a kerb round the top but there.
        b.Ladder("ship.bridge.ladder", deck, new Vector2(214f - LadderWide / 2f, HouseNorth), new Vector2(214f + LadderWide / 2f, HouseNorth), DeckY, BridgeY, "ladder");
        b.Prop("ship.bridge.kerb.n.1", bridge, new Vector3(212.02f, BridgeY, HouseNorth + 0.02f), new Vector3(214f - LadderGap, BridgeY + KerbHigh, HouseNorth + 0.02f + KerbThick), "ship_house", 1.5f);
        b.Prop("ship.bridge.kerb.n.2", bridge, new Vector3(214f + LadderGap, BridgeY, HouseNorth + 0.02f), new Vector3(227.98f, BridgeY + KerbHigh, HouseNorth + 0.02f + KerbThick), "ship_house", 1.5f);
        b.Prop("ship.bridge.kerb.s", bridge, new Vector3(212.02f, BridgeY, HouseSouth - 0.02f - KerbThick), new Vector3(227.98f, BridgeY + KerbHigh, HouseSouth - 0.02f), "ship_house", 1.5f);
        b.Prop("ship.bridge.kerb.w", bridge, new Vector3(212.02f, BridgeY, HouseNorth + 0.3f), new Vector3(212.02f + KerbThick, BridgeY + KerbHigh, HouseSouth - 0.3f), "ship_house", 1.5f);
        b.Prop("ship.bridge.kerb.e", bridge, new Vector3(227.98f - KerbThick, BridgeY, HouseNorth + 0.3f), new Vector3(227.98f, BridgeY + KerbHigh, HouseSouth - 0.3f), "ship_house", 1.5f);

        // On her bridge: the funnel, a ventilator and the wheelhouse's skylight.
        b.Prop("ship.funnel", bridge, new Vector3(218.5f, BridgeY, 46.5f), new Vector3(221.5f, BridgeY + 4.2f, 49.5f), "hull_rust", 2f);
        b.Prop("ship.funnel.band", bridge, new Vector3(218.4f, BridgeY + 3f, 46.4f), new Vector3(221.6f, BridgeY + 3.6f, 49.6f), "hazard_stripes", 1.2f);
        b.Prop("ship.vent", bridge, new Vector3(215.5f, BridgeY, 49.6f), new Vector3(216.3f, BridgeY + 1.3f, 50.4f), "hull_plate", 0.8f);
        b.Prop("ship.skylight", bridge, new Vector3(215f, BridgeY, 43.5f), new Vector3(217.2f, BridgeY + 0.45f, 45f), "window_glow", 1.4f);
        b.Lamp("ship.bridge.lamp", deck, new Vector3(220f, DeckY + 2.6f, HouseNorth - 0.08f), WarmLamp, 9f);

        // Her hull, down to the water and under it; her stem and counter beyond the decks; two masts.
        b.Scenery("ship.hull", deck, new Vector3(ShipWest - 0.02f, SeaY - 1.5f, -0.02f), new Vector3(ShipEast + 0.02f, DeckY - 0.03f, LandZ + 0.02f), "ship_hull", 3f);
        b.Scenery("ship.stem", bow, new Vector3(214f, SeaY - 1.5f, -6f), new Vector3(226f, DeckY + 0.5f, -0.02f), "ship_hull", 3f);
        b.Scenery("ship.counter", stern, new Vector3(212f, SeaY - 1.5f, LandZ + 0.02f), new Vector3(228f, DeckY + 0.3f, LandZ + 4f), "ship_hull", 3f);
        b.Prop("ship.mast.fore", deck, new Vector3(219.8f, DeckY, 7f), new Vector3(220.2f, DeckY + 11f, 7.4f), "hull_rust", 1f);
        b.Prop("ship.mast.fore.arm", deck, new Vector3(217f, DeckY + 8f, 7.1f), new Vector3(223f, DeckY + 8.2f, 7.3f), "hull_rust", 1f);
        b.Lamp("ship.mast.lamp", deck, new Vector3(220f, DeckY + 8.3f, 7.2f), CoolLamp, 14f);

        // Two hatches with their covers on, and the deck cargo lashed between them: what the tracker goes on.
        b.Prop("ship.hatch.1", deck, new Vector3(214.5f, DeckY, 10f), new Vector3(225.5f, DeckY + 0.7f, 18f), "hull_plate", 2f);
        b.Prop("ship.hatch.2", deck, new Vector3(214.5f, DeckY, 28f), new Vector3(225.5f, DeckY + 0.7f, 36f), "hull_plate", 2f);
        b.Prop("ship.cargo.1", deck, new Vector3(215f, DeckY, 20.5f), new Vector3(218.2f, DeckY + 1.6f, 23f), "crate_wood", 1.6f);
        b.Prop("ship.cargo.2", deck, new Vector3(218.6f, DeckY, 20.5f), new Vector3(221.2f, DeckY + 1.2f, 22.6f), "crate_metal", 1.2f);
        b.Prop("ship.cargo.3", deck, new Vector3(221.8f, DeckY, 22.6f), new Vector3(225f, DeckY + 1.6f, 25.4f), "crate_wood", 1.6f);
        b.Prop("ship.cargo.4", deck, new Vector3(215.2f, DeckY, 24f), new Vector3(217f, DeckY + 1f, 25.8f), "crate_metal", 1f);
        b.Device(new DeviceDef
        {
            Id = TrackerSpot, Room = deck, Position = new Vector3(221.77f, DeckY + 0.9f, 24f), Kind = DeviceKind.PlantSpot, Plant = ItemKind.Tracker, Needed = true,
        });

        // Bitts and a winch forward, lifebelts and a locker aft: a working deck.
        b.Prop("ship.winch", bow, new Vector3(218.5f, DeckY, 1.2f), new Vector3(221.5f, DeckY + 1f, 3f), "hull_rust", 1f);
        b.Prop("ship.bitts.w", foreWest, new Vector3(209.6f, DeckY, 6f), new Vector3(210.2f, DeckY + 0.5f, 6.9f), "hull_rust", 0.5f);
        b.Prop("ship.bitts.e", east, new Vector3(229.8f, DeckY, 6f), new Vector3(230.4f, DeckY + 0.5f, 6.9f), "hull_rust", 0.5f);
        b.Prop("ship.locker", stern, new Vector3(216f, DeckY, 52.3f), new Vector3(219f, DeckY + 1f, 53.3f), "door_metal", 1f);
        b.Prop("ship.drums", stern, new Vector3(222f, DeckY, 52.3f), new Vector3(223.8f, DeckY + 1.1f, 53.2f), "drum", 1.1f);
        b.Lamp("ship.stern.lamp", stern, new Vector3(220f, DeckY + 2.4f, HouseSouth + 0.08f), RedLamp, 7f);
        b.Lamp("ship.gangway.lamp", head, new Vector3(208.3f, DeckY + 2.5f, 28.2f), SodiumLamp * 0.6f, 9f);
        b.Prop("ship.gangway.post", head, new Vector3(208.2f, DeckY, 28.1f), new Vector3(208.4f, DeckY + 2.45f, 28.3f), "hull_rust", 1f);
    }
}
