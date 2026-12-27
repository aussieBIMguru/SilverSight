using System.Numerics;
using SilverSight.Sim.World;
using static SilverSight.Sim.Levels.Archive;

namespace SilverSight.Sim.Levels;

// The podium: the yard and the loading dock at street level, two parking decks under them, and the lift
// controls at the bottom.
public static partial class Raid
{
    /// <summary>The yard the level starts in, the loading dock, and the dispatcher's office off it.</summary>
    public const string Yard = "yard", Dock = "dock", Dispatch = "dispatch";

    /// <summary>The way into lift control from the lower deck, and the room itself.</summary>
    public const string Plant = "plant", Control = "control";

    // The podium in plan, the block of solid concrete in the middle of each deck, and how far out the ramps go.
    private const float PodiumZ0 = 8.3f, PodiumZ1 = 32.3f, CoreX0 = 15f, CoreX1 = 25f, CoreZ0 = 17f, CoreZ1 = 23f, RampOut = 6.3f, LandingDeep = 4f;

    /// <summary>The parts of a parking deck round its solid middle: north, west, east and south.</summary>
    public static string Deck(int deck, string side) => $"p{deck}.{side}";

    /// <summary>The ids of every room below the lift: where a call can get out from.</summary>
    public static readonly string[] BelowRooms =
    [
        Yard, Dock, Dispatch, Plant, Control, "ramp1.top", "ramp1", "ramp1.foot", "ramp2.top", "ramp2", "ramp2.foot",
        .. Enumerable.Range(1, 2).SelectMany(deck => ((string[])["n", "w", "e", "s"]).Select(side => Deck(deck, side))),
        $"door.{Yard}.{Dock}", $"door.{Dock}.{Dispatch}.a", $"door.{Dock}.{Dispatch}.b", $"door.{Deck(2, "e")}.{Plant}.a", $"door.{Deck(2, "e")}.{Plant}.b", $"door.{Plant}.{Control}.a", $"door.{Plant}.{Control}.b",
    ];

    private static void BuildBelow(LevelBuilder b)
    {
        b.Box(Yard, 0f, PodiumZ1 + Wall, Width, 46f, 0f, 5f, Tarmac, Open);
        Vector3 start = new(34f, 0f, 43.5f);
        b.Pad(HalcyonRig.StartPad, Yard, start, 60f);
        b.Pad(StartPad, Yard, start, 60f);
        b.Lamp("yard.lamp1", Yard, new Vector3(8f, 4.2f, 32.95f), Sodium, 10f);
        b.Lamp("yard.lamp2", Yard, new Vector3(28f, 4.2f, 32.95f), Sodium, 10f);

        b.Box(Dock, 0f, PodiumZ0, Width, PodiumZ1, 0f, 5f, Concrete, Lit(0.2f));
        b.Doorway(Yard, Dock, new Vector2(6f, PodiumZ1 + Wall / 2f), 4f, 2.2f, Frame);
        Lamps(b, Dock, [6f, 20f, 34f], [13f, 27f], 4.8f, Sodium, 12f);
        b.Lamp("dock.way", Dock, new Vector3(6f, 4.8f, 30.2f), Sodium, 9f);
        b.Box(Dispatch, 0f, 0f, 7f, 8f, 0f, Ceiling, Office, Lit(0.24f));
        b.Doorway(Dock, Dispatch, new Vector2(3.5f, 8.15f), 1.2f, 2.2f, Frame, OfficeDoor);
        Lamps(b, Dispatch, [3.5f], [4f], 2.9f, Strip, 7f);

        BuildDeck(b, 1, DeckOneY);
        BuildDeck(b, 2, DeckTwoY);
        BuildRamp(b, "ramp1", east: true, 0f, Dock, Deck(1, "e"));
        BuildRamp(b, "ramp2", east: false, DeckOneY, Deck(1, "w"), Deck(2, "w"));

        // Lift control: along the deck's north wall at its far end, through the plant room beside it.
        b.Box(Plant, 26.3f, 0f, 30f, 8f, DeckTwoY, DeckTwoY + Ceiling, Works, Lit(0.18f));
        b.Box(Control, 14f, 0f, 26f, 8f, DeckTwoY, DeckTwoY + Ceiling, Works, Lit(0.22f));
        b.Doorway(Deck(2, "e"), Plant, new Vector2(28.6f, 8.15f), 1.3f, 2.2f, Frame, FireDoor);
        b.Doorway(Plant, Control, new Vector2(26.15f, 4f), 1.3f, 2.2f, Frame, FireDoor);
        Lamps(b, Plant, [28.1f], [4f], DeckTwoY + 2.9f, Sodium, 6f);
        Lamps(b, Control, [17f, 23f], [4.5f], DeckTwoY + 2.9f, Strip, 7f);
    }

    /// <summary>A parking deck: a ring round a solid middle, so that there is always a way to go round somebody.</summary>
    private static void BuildDeck(LevelBuilder b, int deck, float y)
    {
        float top = y + Ceiling;
        string north = b.Box(Deck(deck, "n"), CoreX0, PodiumZ0, CoreX1, CoreZ0, y, top, Concrete, Lit(0.12f));
        string south = b.Box(Deck(deck, "s"), CoreX0, CoreZ1, CoreX1, PodiumZ1, y, top, Concrete, Lit(0.12f));
        string west = b.Box(Deck(deck, "w"), 0f, PodiumZ0, CoreX0, PodiumZ1, y, top, Concrete, Lit(0.12f));
        string east = b.Box(Deck(deck, "e"), CoreX1, PodiumZ0, Width, PodiumZ1, y, top, Concrete, Lit(0.12f));
        foreach (string end in (string[])[north, south])
        {
            b.Link(west, end);
            b.Link(end, east);
        }

        // Few lamps and far apart: the torches are seen coming, and there is dark to stand in between.
        Lamps(b, west, [7f], [13f, 28f], top - 0.1f, Sodium * 1.15f, 8f);
        Lamps(b, east, [33f], [13f, 28f], top - 0.1f, Sodium * 1.15f, 8f);
        Lamps(b, south, [20f], [27.5f], top - 0.1f, Sodium * 1.15f, 7f);
    }

    /// <summary>
    /// A car ramp down one side of the podium: off the upper level at its north end, on to the lower at its
    /// south end. A turning place at each end joins it to the decks; the slope itself has a wall either side.
    /// </summary>
    private static void BuildRamp(LevelBuilder b, string id, bool east, float topY, string from, string onto)
    {
        float x0 = east ? Width : -RampOut, x1 = east ? Width + RampOut : 0f, slopeX0 = east ? Width + Wall : x0, slopeX1 = east ? x1 : -Wall;
        float slopeZ0 = PodiumZ0 + LandingDeep, slopeZ1 = PodiumZ1 - LandingDeep, footY = topY - Storey;
        string top = b.Box(id + ".top", x0, PodiumZ0, x1, slopeZ0, topY, topY + Ceiling, Concrete, Lit(0.16f));
        string foot = b.Box(id + ".foot", x0, slopeZ1, x1, PodiumZ1, footY, footY + Ceiling, Concrete, Lit(0.16f));
        string slope = b.Box(id, slopeX0, slopeZ0, slopeX1, slopeZ1, topY, topY + Ceiling, Concrete, room => Lit(0.16f)(room) with
        {
            FloorAnchor = new Vector2(slopeX0, slopeZ0), FloorGradient = new Vector2(0f, -Storey / (slopeZ1 - slopeZ0)),
        });
        b.Link(from, top);
        b.Link(top, slope);
        b.Link(slope, foot);
        b.Link(foot, onto);
        float middle = (slopeX0 + slopeX1) / 2f;
        b.Lamp(id + ".lamp", slope, new Vector3(middle, topY + 2.9f, (slopeZ0 + slopeZ1) / 2f), Sodium, 9f);
        b.Lamp(id + ".foot.lamp", foot, new Vector3(middle, footY + 2.9f, PodiumZ1 - 2f), Sodium, 7f);
    }
}
