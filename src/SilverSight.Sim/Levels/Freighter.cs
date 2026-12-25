using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// FREIGHTER (mission 13, R33): the front company's supply ship, at sea at night in a storm. You come
/// over her bow by the anchor chain and go one way aft: the foredeck, down into and through her two
/// holds, up among the deck cargo, over a gangway to her house, up to the bridge. There you stop her
/// engines, and then lower her boat and go.
/// </summary>
/// <remarks>
/// <para>
/// X runs aft (east), Z across her from port (north) to starboard (south), Y up. She is 140 m long and
/// 16 in the beam, her weather deck at 0 and the sea 4 m below it. She stands still: the sea goes by
/// (<see cref="LevelDef.Passing"/>, TRAIN's rule) until the telegraph is rung to stop.
/// </para>
/// <para>
/// Gavin, 24 Dec 2026, of every level: "too broad/open so you can bypass a lot of them". So each stage
/// ends at something that is done in it. The foredeck ends at the companion's door, whose card is on
/// the bosun. The well deck over the holds is awash and chained off, so the way is below: the holds
/// end at a hatch whose gear is worked from the second hold. The deck cargo ends at a gangway hauled up
/// on its winch. The house ends at the bridge's door, whose key is on the master. The bridge ends at
/// the telegraph; with the way off her the lee door opens, and the boat can be lowered.
/// </para>
/// <para>
/// The decks and holds are here; the house, the bridge and the boat in <c>Freighter.House.cs</c>; her
/// hull, masts and gear in <c>Freighter.Dressing.cs</c>; the sea in <c>Freighter.Sea.cs</c>; the people
/// and the mission in <c>Freighter.People.cs</c>.
/// </para>
/// </remarks>
public static partial class Freighter
{
    /// <summary>The pad the mission starts at: in her bows, by the anchor chain you came up.</summary>
    public const string StartPad = "bay.freighter";

    /// <summary>The bay name, and the level's one-word code name.</summary>
    public const string Bay = "freighter";

    /// <summary>Bays that start part-way along, for trying a stage: the same level.</summary>
    public static IReadOnlyList<string> StageBays { get; } = ["freighter.holds", "freighter.cargo", "freighter.house", "freighter.bridge", "freighter.boat"];

    /// <summary>The ship's name, and whose she is (TOWER's company).</summary>
    public const string Ship = "Oriel Voss", Company = "Calder & Voss";

    /// <summary>Her length and beam, in metres.</summary>
    public const float Length = 140f, Beam = 16f;

    /// <summary>Heights: the weather deck, the holds' floor and deckhead, the top of the deck cargo and her upper deck, the bridge deck, the sea, and the boat's boards once it is down.</summary>
    public const float MainY = 0f, HoldY = -4.8f, HoldTop = -0.4f, UpperY = 2.8f, BridgeY = 5.6f, SeaY = -4f, BoatY = -3.6f;

    /// <summary>
    /// Where each part of her begins along X: the foredeck behind her bows, the well deck over the holds,
    /// the deck cargo, the gap the gangway crosses, the house's fore gallery, the house's front and its back.
    /// </summary>
    public const float BowX = 8f, WellX = 30f, CargoX = 66f, GapX = 96f, HouseX = 100f, FrontX = 103f, AftX = 126f;

    /// <summary>Where the player starts: in the eyes of the ship, facing aft.</summary>
    public static readonly Vector2 Start = new(2.6f, 8f);

    private const float Wall = 0.3f;
    private const int North = LevelBuilder.North, East = LevelBuilder.East, South = LevelBuilder.South, West = LevelBuilder.West;

    /// <summary>The rooms that are not open deck, by id.</summary>
    public const string Bow = "bow", Well = "well", ForeHead = "fore.head", ForeFoot = "fore.foot", ForeStore = "fore.store", HoldOne = "hold.1", HoldTwo = "hold.2",
        AftFoot = "aft.foot", AftHead = "aft.head", CargoTop = "cargo.top", Gangway = "gangway";

    private static readonly RoomLook DeckLook = new("ship_house", "ship_deck", "ship_house");
    private static readonly RoomLook TopLook = new("container_rust", "hatch_tarp", "container_rust");
    private static readonly RoomLook HoldLook = new("hold_ribs", "hold_floor", "hull_plate");
    private static readonly RoomLook ShaftLook = new("hull_plate", "grating", "hull_plate");
    private static readonly RoomLook StoreLook = new("hull_plate", "deck_plate", "hull_plate");
    private static readonly RoomLook GratingLook = new("hull_rust", "grating", "hull_rust");
    private static readonly RoomLook Frame = new("door_frame", "deck_plate", "door_frame");

    /// <summary>
    /// Night under storm cloud, a long way from any town: darker than SHIPYARD's quay, and under the
    /// line the crew count as dark, so the deck between her lamps hides you. A first guess.
    /// </summary>
    public static readonly Vector3 Night = new(0.25f, 0.28f, 0.36f);

    /// <summary>What counts as dark and as lit aboard, set round <see cref="Night"/> as SHIPYARD's are round its own. First guesses.</summary>
    public const float DarkBelow = 0.33f, LitAbove = 0.58f;

    private static readonly Vector3 Murk = new(0.05f, 0.06f, 0.08f);
    private static readonly Vector3 StormOverhead = new(0.03f, 0.035f, 0.055f), StormHorizon = new(0.07f, 0.085f, 0.11f);
    private static readonly Vector3 HoldDark = new(0.16f, 0.15f, 0.14f);
    private static readonly Vector3 DeckLamp = new(1.7f, 1.5f, 1.05f);
    private static readonly Vector3 WarmLamp = new(1f, 0.74f, 0.45f);
    private static readonly Vector3 CoolLamp = new(0.86f, 0.9f, 0.94f);
    private static readonly Vector3 RedLamp = new(0.95f, 0.25f, 0.18f);
    private static readonly Vector3 GreenLamp = new(0.2f, 0.9f, 0.4f);

    private static readonly DoorDef SteelDoor = new(DoorKind.Swing, "door_metal", OpenSeconds: 0.7f);
    private static readonly DoorDef CabinDoor = new(DoorKind.Swing, "door_panel", OpenSeconds: 0.5f);

    /// <summary>A door that waits for something: a card, a key, or a thing done in its stage (<see cref="MissionDef.Unlocks"/>).</summary>
    private static readonly DoorDef HeldDoor = new(DoorKind.Swing, "door_metal", OpenSeconds: 0.8f, HoldSeconds: 0f, Locked: true);

    private static readonly DoorDef HatchDoor = new(DoorKind.Slide, "hatch_steel", OpenSeconds: 1.4f, HoldSeconds: 0f, Locked: true);
    private static readonly DoorDef GateDoor = new(DoorKind.Slide, "gate_mesh", OpenSeconds: 1.2f, HoldSeconds: 0f, Locked: true, Window: true);

    /// <summary>The doors each stage ends at, in plan, in the order they are met; and the height of the floor each stands on.</summary>
    public static readonly Vector2 CompanionDoor = new(19.15f, 6.3f), HatchAt = new(76.25f, 10.3f), GangwayGate = new(96.15f, 8f),
        BridgeDoor = new(110.15f, 10.3f), LeeDoor = new(107f, 13.85f), BoatGate = new(125.3f, 16f);

    /// <summary>The devices that open them: the companion's reader, the hatch's gear in the second hold, the gangway's winch.</summary>
    public const string CompanionReader = "fore.reader", HatchGear = "hold.gear", GangwayWinch = "gangway.winch";

    /// <summary>The gangway while it is hauled up: a prop across its own end, gone once the winch is worked.</summary>
    public const string GangwayRaised = "gangway.raised";

    private static RoomDef Open(RoomDef room) => room with
    {
        OpenSky = true, SeenFromAbove = true, Ambient = Night, Fog = new FogDef(Murk, 24f, 150f), LightCell = 2f, TextureMetres = 2f, RailHeight = 1.1f, RailTexture = "railing",
    };

    private static RoomDef Below(RoomDef room) => room with
    {
        Ambient = HoldDark, Fog = new FogDef(new Vector3(0.03f, 0.03f, 0.035f), 10f, 60f), TextureMetres = 2.2f, RailHeight = 1f, RailTexture = "railing", Echo = 0.8f, Hum = 0.5f,
    };

    /// <summary>Builds the level. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    public static LevelDef Build(out IReadOnlyList<string> problems)
    {
        LevelBuilder b = new(Bay);
        List<string> trouble = [];
        Site s = new(b, trouble);
        BuildForedeck(s);
        BuildWell(s);
        BuildHolds(s);
        BuildCargo(s);
        BuildHouse(s);
        BuildBridge(s);
        BuildBoat(s);
        BuildHull(s);
        BuildDressing(s);
        BuildSea(s);
        BuildPeople(s);
        BuildMission(s);

        problems = [.. b.Problems, .. trouble, .. s.Fore.Problems, .. s.Cargo.Problems];
        LevelDef built = b.Build();
        return built with
        {
            Sky = new SkyDef(StormOverhead, StormHorizon, SeaY, "sea_storm", built.Sky.SkyTexture) { SeaFlow = Swell, SeaTint = SeaLight },
            Storm = new StormDef(),
            Passing = new PassingDef(SeaSpeed, SeaFrom, SeaSpan),
        };
    }

    /// <summary>Builds the level.</summary>
    public static LevelDef Build() => Build(out _);

    /// <summary>
    /// The foredeck: her bows, the open deck behind them, and the companion house with the stair down
    /// to the first hold. The house's door wants a card.
    /// </summary>
    private static void BuildForedeck(Site s)
    {
        LevelBuilder b = s.Builder;

        // Her bows come to a blunt stem: one room, railed on its three outer sides.
        b.Room(Open(new RoomDef
        {
            Id = Bow, Outline = [new(0f, 5.5f), new(BowX, 0f), new(BowX, Beam), new(0f, 10.5f)], FloorY = MainY, CeilingY = MainY + 1.1f, FloorAnchor = new Vector2(0f, 5.5f), Look = DeckLook,
        }) with { RailEdges = [North, South, West] });

        // The house stands against the breakwater: a strip of deck between the two would be a way nobody could use.
        s.Fore.Solid("fore.house", 19f, 5f, WellX, 11f, "ship_house");
        s.Fore.Build();
        s.RailTheSides(s.Fore);
        foreach (string deck in s.Along(s.Fore, x: BowX))
        {
            b.Link(Bow, deck);
        }

        // Inside the house: a landing, the stair down along its north side, and the bosun's store beside
        // the stairwell with a rail between them.
        RoomDef Shaft(RoomDef room) => Below(room) with { Ambient = new Vector3(0.2f, 0.19f, 0.17f) };
        string head = b.Box(ForeHead, 19f + Wall, 5f + Wall, 20.3f, 7.3f, MainY, MainY + 2.3f, ShaftLook, Shaft);
        IReadOnlyList<string> steps = b.Steps("fore.stair", new Vector2(20.3f, 5f + Wall), Vector2.UnitX, Vector2.UnitY, 2f, 24, 0.3f, MainY, -0.2f, MainY + 2.3f, ShaftLook, Shaft);
        string foot = b.Box(ForeFoot, 27.5f, 5f + Wall, 29f - Wall, 7.3f, HoldY, MainY + 2.3f, ShaftLook, Shaft);
        string store = b.Box(ForeStore, 19f + Wall, 7.3f, 29f - Wall, 11f - Wall, MainY, MainY + 2.3f, StoreLook, Shaft);
        b.Link(head, steps[0]);
        b.Link(steps[^1], foot);
        b.Link(head, store);
        foreach (string step in steps)
        {
            b.Link(step, store, fence: true);
        }

        b.Link(foot, store, fence: true);

        string outside = s.At(18.6f, CompanionDoor.Y);
        if (b.Doorway(outside, head, CompanionDoor, 1.1f, 2.1f, Frame, HeldDoor).Count == 0)
        {
            s.Trouble.Add("The companion's door could not be cut.");
        }

        b.Device(new DeviceDef
        {
            Id = CompanionReader, Room = outside, Position = new Vector3(18.97f, MainY + 1.3f, 7.4f), Kind = DeviceKind.CardReader, Card = CardLevel.Blue, Door = CompanionDoor, Needed = true, Armoured = true,
        });
        b.Lamp("fore.door.lamp", outside, new Vector3(18.8f, MainY + 2.35f, CompanionDoor.Y), RedLamp, 6f);
        b.Lamp("fore.stair.lamp", steps[11], new Vector3(23.75f, MainY + 2.15f, 6.3f), WarmLamp, 9f);
        b.Lamp("fore.store.lamp", store, new Vector3(24f, MainY + 2.15f, 9f), WarmLamp * 0.8f, 7f);
    }

    /// <summary>
    /// The well deck over the two holds. It is awash and chained off at both ends: looked along, shot
    /// along, and walked by nobody. The way aft is below it.
    /// </summary>
    private static void BuildWell(Site s)
    {
        LevelBuilder b = s.Builder;
        b.Box(Well, WellX, 0f, CargoX, Beam, MainY, MainY + 1.1f, DeckLook, room => Open(room) with { RailEdges = [North, South] });
        foreach (string deck in s.Along(s.Fore, x: WellX))
        {
            b.Link(deck, Well, fence: true);
        }
    }

    /// <summary>
    /// The two holds, one behind the other under the well deck, with one door in the bulkhead between
    /// them; and the stair up out of the second, under a hood on the cargo deck, to a hatch that is
    /// shut until its gear is worked from below.
    /// </summary>
    private static void BuildHolds(Site s)
    {
        LevelBuilder b = s.Builder;
        string one = b.Box(HoldOne, 29.2f, 2f, 47.5f, 14f, HoldY, HoldTop, HoldLook, Below);
        string two = b.Box(HoldTwo, 48f, 2f, CargoX, 14f, HoldY, HoldTop, HoldLook, Below);
        b.Doorway(ForeFoot, one, new Vector2(28.95f, 6.3f), 1.2f, 2.1f, Frame, SteelDoor);
        b.Doorway(one, two, new Vector2(47.75f, 11.5f), 1.3f, 2.1f, Frame, SteelDoor);

        // The gear that works the hatch at the head of the stair: on the far side of the hold from the stair's foot.
        b.Device(new DeviceDef
        {
            Id = HatchGear, Room = two, Position = new Vector3(CargoX - 0.34f, HoldY + 1.2f, 4f), Kind = DeviceKind.Recorder, UseSeconds = HatchSeconds, Needed = true, Armoured = true,
            Says = new DeviceWords("WORK THE HATCH GEAR", "THE HATCH IS OPEN", HatchOpens),
        });
        b.Prop("hold.gear.wheel", two, new Vector3(CargoX - 0.3f, HoldY + 0.7f, 3.4f), new Vector3(CargoX - 0.02f, HoldY + 1.7f, 4.6f), "hull_rust", 0.6f);
        b.Lamp("hold.gear.lamp", two, new Vector3(CargoX - 0.1f, HoldY + 2.4f, 4f), RedLamp, 6f);
    }

    /// <summary>Seconds of holding Use to work the hatch's gear, the gangway's winch, the telegraph and the boat's falls. First guesses.</summary>
    public const float HatchSeconds = 3f, WinchSeconds = 4f, TelegraphSeconds = 1.5f, FallsSeconds = 5f;

    /// <summary>What the screen says as each stage's way opens.</summary>
    public const string HatchOpens = "THE HATCH AT THE HEAD OF THE STAIR IS OPEN", GangwayDown = "THE GANGWAY IS DOWN";

    /// <summary>
    /// The deck cargo: the hood the stair comes up under, containers lashed about the deck, and across
    /// the whole of her aft of them a stack one container high with a stair of crates up onto it. From
    /// its top a gangway crosses to the house, hauled up until its winch is worked.
    /// </summary>
    private static void BuildCargo(Site s)
    {
        LevelBuilder b = s.Builder;
        Yard yard = s.Cargo;
        yard.Solid("aft.hood", CargoX, 9f, 76.4f, 11.6f, "ship_house");
        yard.Solid("box.n", 78f, 0f, 84f, 3.2f, "container_blue");
        yard.Solid("box.m", 79f, 5.5f, 81.8f, 11.6f, "container_red");
        yard.Solid("ramp", 81.8f, 12.5f, 86f, 14.5f, "container_rust");
        yard.Solid("stack.n", 86f, 0f, GapX, 5.5f, "container_green");
        yard.Solid("stack.m", 86f, 5.5f, GapX, 11.6f, "container_rust");
        yard.Solid("stack.s", 86f, 11.6f, GapX, Beam, "container_blue");
        yard.Build();
        s.RailTheSides(yard);
        foreach (string deck in s.Along(yard, x: CargoX))
        {
            b.Link(Well, deck, fence: true);
        }

        // Under the hood: the stair up from the second hold, and the hatch at its head.
        RoomDef Shaft(RoomDef room) => Below(room) with { Ambient = new Vector3(0.2f, 0.19f, 0.17f) };
        string foot = b.Box(AftFoot, CargoX + Wall, 9f + Wall, 67.5f, 11.6f - Wall, HoldY, MainY + 2.3f, ShaftLook, Shaft);
        IReadOnlyList<string> steps = b.Steps("aft.stair", new Vector2(67.5f, 9f + Wall), Vector2.UnitX, Vector2.UnitY, 2f, 24, 0.3f, HoldY, 0.2f, MainY + 2.3f, ShaftLook, Shaft);
        string head = b.Box(AftHead, 74.7f, 9f + Wall, 76.4f - Wall, 11.6f - Wall, MainY, MainY + 2.3f, ShaftLook, Shaft);
        b.Link(foot, steps[0]);
        b.Link(steps[^1], head);
        b.Doorway(HoldTwo, foot, new Vector2(CargoX + Wall / 2f, 10.3f), 1.2f, 2.1f, Frame);
        string outside = s.At(76.8f, HatchAt.Y);
        if (b.Doorway(head, outside, HatchAt, 1.2f, 2.1f, Frame, HatchDoor).Count == 0)
        {
            s.Trouble.Add("The hatch at the head of the stair could not be cut.");
        }

        b.Lamp("aft.stair.lamp", steps[12], new Vector3(71.25f, MainY + 2.15f, 10.3f), WarmLamp, 9f);
        b.Lamp("aft.hatch.lamp", outside, new Vector3(76.6f, MainY + 2.5f, HatchAt.Y), RedLamp, 6f);

        // The stair of crates, between two containers' sides, up onto the stack.
        IReadOnlyList<string> ramp = b.Steps("ramp", new Vector2(81.8f, 12.5f), Vector2.UnitX, Vector2.UnitY, 2f, 14, 0.3f, MainY, 0.2f, UpperY + 1.1f, new RoomLook("container_rust", "crate_wood", "container_rust"),
            room => Open(room) with { RailEdges = [0, 2], TextureMetres = 1.4f });
        b.Link(s.At(81.5f, 13.5f), ramp[0]);

        // The top of the stack: railed, with a kerb of lashing bars along its fore edge, and joined to
        // the deck forward of it so that eyes and bullets pass between the two.
        string top = b.Box(CargoTop, 86f, 0f, GapX, Beam, UpperY, UpperY + 1.1f, TopLook, room => Open(room) with { RailEdges = [North, East, South, West], TextureMetres = 2.6f });
        b.Link(ramp[^1], top);
        foreach (string deck in s.Along(yard, x: 86f, east: true))
        {
            b.Link(deck, top);
        }

        b.Prop("cargo.kerb.n", top, new Vector3(86.02f, UpperY, 0.1f), new Vector3(86.3f, UpperY + 0.6f, 12.3f), "hull_rust", 1f);
        b.Prop("cargo.kerb.s", top, new Vector3(86.02f, UpperY, 14.7f), new Vector3(86.3f, UpperY + 0.6f, 15.9f), "hull_rust", 1f);

        // The gangway: a grating from the stack's aft edge to the house's gallery, with a gate at its
        // head; hauled up on its falls until the winch beside it is worked.
        string gangway = b.Box(Gangway, GapX + Wall, 7f, HouseX, 9f, UpperY, UpperY + 1.1f, GratingLook, room => Open(room) with { RailEdges = [North, South], RailHeight = 1f });
        if (b.Doorway(top, gangway, GangwayGate, 1.6f, 2.2f, GratingLook, GateDoor).Count == 0)
        {
            s.Trouble.Add("The gangway's gate could not be cut.");
        }

        b.Barrier(GangwayRaised, gangway, new Vector3(GapX + Wall + 0.04f, UpperY, 7.05f), new Vector3(GapX + Wall + 0.2f, UpperY + 2.7f, 8.95f), "grating", 1f);
        b.Prop("gangway.winch.drum", top, new Vector3(94.6f, UpperY, 4.4f), new Vector3(95.6f, UpperY + 1.1f, 5.6f), "hull_rust", 0.8f);
        b.Device(new DeviceDef
        {
            Id = GangwayWinch, Room = top, Position = new Vector3(94.56f, UpperY + 0.9f, 5f), Kind = DeviceKind.Recorder, UseSeconds = WinchSeconds, Needed = true, Armoured = true,
            Says = new DeviceWords("LOWER THE GANGWAY", "THE GANGWAY IS DOWN", GangwayDown),
        });
        b.Lamp("gangway.lamp", top, new Vector3(95.4f, UpperY + 2.6f, 6.6f), RedLamp, 7f);
        b.Prop("gangway.lamp.post", top, new Vector3(95.3f, UpperY, 6.5f), new Vector3(95.5f, UpperY + 2.55f, 6.7f), "hull_rust", 1f);
    }

    /// <summary>What the level's builders share: the level, its two stretches of open deck, and what went wrong.</summary>
    private sealed class Site
    {
        public Site(LevelBuilder builder, List<string> trouble)
        {
            Builder = builder;
            Trouble = trouble;
            Fore = new Yard(builder, "fore", BowX, 0f, WellX, Beam, MainY, MainY + 2.5f, DeckLook, Open) { EdgeTexture = "ship_house", FenceTexture = "railing", FenceHeight = 1.1f };
            Cargo = new Yard(builder, "cargo", CargoX, 0f, GapX, Beam, MainY, UpperY, DeckLook, Open) { EdgeTexture = "ship_house", FenceTexture = "railing", FenceHeight = 1.1f };
        }

        public LevelBuilder Builder { get; }

        public List<string> Trouble { get; }

        /// <summary>The foredeck, and the deck the cargo stands on.</summary>
        public Yard Fore { get; }

        /// <inheritdoc cref="Fore"/>
        public Yard Cargo { get; }

        /// <summary>The piece of open deck at a point; said if there is none, and the bows given back.</summary>
        public string At(float x, float z)
        {
            if ((x < WellX ? Fore : Cargo).At(x, z) is { Length: > 0 } room)
            {
                return room;
            }

            Trouble.Add($"There is no open deck at ({x}, {z}).");
            return Bow;
        }

        /// <summary>The ids of a stretch of deck's pieces, in the order they were made.</summary>
        private IEnumerable<string> Pieces(Yard yard) => Enumerable.Range(1, yard.Count).Select(i => $"{(yard == Fore ? "fore" : "cargo")}.{i}");

        /// <summary>Every piece of a stretch of deck with a side on a line of X: its west side, or with <paramref name="east"/> its east.</summary>
        public List<string> Along(Yard yard, float x, bool east = false)
        {
            List<string> found = [];
            foreach (string id in Pieces(yard))
            {
                if (Builder.RoomOf(id) is RoomDef room && MathF.Abs((east ? room.Outline.Max(point => point.X) : room.Outline.Min(point => point.X)) - x) < 0.02f)
                {
                    found.Add(id);
                }
            }

            // The line may be a stretch's east side, too: its pieces there have it as their own east side.
            if (found.Count == 0 && !east)
            {
                return Along(yard, x, east: true);
            }

            return found;
        }

        /// <summary>Her sides are rails, not walls: every piece of deck along them has one there, and the sea is seen over it.</summary>
        public void RailTheSides(Yard yard)
        {
            foreach (string id in Pieces(yard))
            {
                if (Builder.RoomOf(id) is not RoomDef room)
                {
                    continue;
                }

                List<int> rails = [];
                if (room.Outline.Min(point => point.Y) < 0.02f)
                {
                    rails.Add(North);
                }

                if (room.Outline.Max(point => point.Y) > Beam - 0.02f)
                {
                    rails.Add(South);
                }

                if (rails.Count > 0)
                {
                    Builder.Change(id, def => def with { RailEdges = [.. rails] });
                }
            }
        }

        /// <summary>
        /// Stands a box on the open deck, as cover or as gear. It must stand on one piece of deck: said
        /// if it does not, and left out.
        /// </summary>
        public void Stand(string id, float x0, float z0, float x1, float z1, float high, string texture, float metres = 1f)
        {
            string room = (x0 < WellX ? Fore : Cargo).Holding(x0, z0, x1, z1);
            if (room.Length == 0)
            {
                Trouble.Add($"'{id}' at ({x0}, {z0}) to ({x1}, {z1}) does not stand on one piece of deck.");
                return;
            }

            Builder.Prop(id, room, new Vector3(x0, MainY, z0), new Vector3(x1, MainY + high, z1), texture, metres);
        }

        /// <summary>Stands a box on the floor of a room that is one rectangle.</summary>
        public void Put(string id, string room, float x0, float z0, float x1, float z1, float high, string texture, float metres = 1f, float up = 0f)
        {
            float floor = Builder.RoomOf(room)?.FloorY ?? 0f;
            Builder.Prop(id, room, new Vector3(x0, floor + up, z0), new Vector3(x1, floor + up + high, z1), texture, metres);
        }

        /// <summary>A post in a room at a place, facing a way: somewhere a man stands, or walks to.</summary>
        public string Post(string id, string room, float x, float z, float yaw)
        {
            Builder.Pad(id, room, new Vector3(x, Builder.RoomOf(room)?.FloorY ?? 0f, z), yaw);
            return id;
        }
    }
}
