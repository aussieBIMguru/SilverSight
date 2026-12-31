using System.Numerics;
using SilverSight.Sim.World;
using static SilverSight.Sim.Levels.Archive;

namespace SilverSight.Sim.Levels;

// The light (Gavin, 27 Dec 2026: "Cut upstairs, on below"). Above ground the power is off: what there is
// comes from battery lamps, red, over the stairs and at each corridor's ends, and from the storm outside.
// Below stairs ARCHIVE's own lamps are still on.
public static partial class Siege
{
    /// <summary>What reaches everywhere in a room with the power cut: a blue nearly black. A first guess.</summary>
    private static readonly Vector3 PowerCut = new(0.15f, 0.165f, 0.23f);

    /// <summary>The battery lamps.</summary>
    private static readonly Vector3 Emergency = new(1.7f, 0.3f, 0.2f);

    /// <summary>What light the night gives the inside of a room with real windows.</summary>
    private static readonly Vector3 Moon = new(0.55f, 0.68f, 1f);

    /// <summary>The roof in the storm, below stairs with the lamps on, and the street at the end of the night. First guesses.</summary>
    private static readonly Vector3 RoofNight = new(0.21f, 0.24f, 0.34f), LampsOn = new(0.2f, 0.19f, 0.17f), FirstGrey = new(0.36f, 0.39f, 0.46f);

    /// <summary>What the typing pool's fire throws.</summary>
    private static readonly Vector3 Firelight = new(1.5f, 0.7f, 0.22f);

    /// <summary>Only weather: nobody needs telling that a shot was heard. The first flash comes while you are still on the roof.</summary>
    private static readonly StormDef Storm = new() { FirstSeconds = 4f, GapsSeconds = [13f, 19f, 11f, 16f], TellsOfShots = false };

    /// <summary>
    /// On from the start, and the Gadget button's to put out. While it is lit you count as lit; it isn't
    /// seen any further off than that. Out, the dark hides you (<see cref="Senses"/>).
    /// </summary>
    private static readonly TorchDef Torch = new() { StartsOn = true, Colour = new Vector3(1.5f, 1.42f, 1.22f), RangeMetres = 24f, ConeDegrees = 30f, SeenScale = 1f };

    /// <summary>
    /// The house is drawn brighter than a house with its power cut would be, so that it can be seen: to the
    /// men in it, as dark is still dark. It only matters with the torch out. First guesses.
    /// </summary>
    private static readonly SensesDef Senses = new() { DarkBelow = 0.33f, LitAbove = 0.6f };

    /// <summary>A stair with the power off.</summary>
    private static RoomDef Unlit(RoomDef room) => Dark(room) with { Ambient = PowerCut };

    private static void BuildLight(LevelBuilder b, LevelDef house)
    {
        foreach (string id in b.RoomIds.ToArray())
        {
            // The ground floor and up, and the back stair the whole way: below stairs keeps its light.
            if (b.RoomOf(id) is RoomDef { OpenSky: false } room && (room.FloorY > -0.01f || id.StartsWith("back.", StringComparison.Ordinal)))
            {
                b.Change(id, dark => dark with { Ambient = PowerCut });
            }
            else if (Array.IndexOf(RoofRooms, id) >= 0)
            {
                b.Change(id, open => open with { Ambient = RoofNight });
            }
            else if (id == Street)
            {
                // The night is over by the time you are out: grey light, and mist down the street.
                b.Change(id, open => open with { Ambient = FirstGrey, Fog = new FogDef(new Vector3(0.3f, 0.33f, 0.38f), 6f, 60f) });
            }
            else if (b.RoomOf(id) is { OpenSky: false, Ambient: Vector3 under })
            {
                b.Change(id, lit => lit with { Ambient = Vector3.Max(under, LampsOn) });
            }
        }

        foreach (LampDef lamp in house.Lamps.Where(lamp => b.RoomOf(lamp.Room) is not null && Below(lamp)))
        {
            b.Add(lamp);
        }

        void Red(string id, string room, float x, float y, float z, float radius = 6f) => b.Lamp("red." + id, room, new Vector3(x, y, z), Emergency, radius);
        Red("head", StairHead, 8.2f, RoofY + HeadHeight - 0.15f, 14.9f, 5f);
        Red("second.landing", "f2.landing", 1f, SecondY + Storey - 0.15f, 17f);
        Red("second.w", SecondWest, 6.6f, SecondY + Storey - 0.15f, 12.5f);
        Red("second.e", SecondEast, 20f, SecondY + Storey - 0.15f, 12.5f);
        Red("reading", Reading, 8.4f, SecondY + Storey - 0.15f, 7f);
        Red("first.landing", "f1.landing", 8.5f, FirstY + Storey - 0.15f, 16f);
        Red("first.w", FirstWest, 3f, FirstY + Storey - 0.15f, 12.5f);
        Red("first.e", FirstEast, 18f, FirstY + Storey - 0.15f, 12.5f);
        Red("back.1", "bs.1", 20.85f, FirstY + Storey - 0.15f, 16.6f);
        Red("back.g", "bs.g", 28.5f, Storey - 0.15f, 16f);
        Red("post", Post, 25f, Storey - 0.15f, 7.4f, 7f);
        Red("hall", Hall, 15f, Storey - 0.15f, 8f, 8f);
        Red("counter", Counter, 5f, Storey - 0.15f, 8.6f, 7f);
        Red("ground", GroundCorridor, 15f, Storey - 0.15f, 12.5f, 7f);

        // The night through real windows, a little in from the glass: no fitting, and nothing to shoot out.
        for (int i = 0; i < IndexWindows.Length; i++)
        {
            b.BareLamp($"moon.index.{i + 1}", Archive.Index, new Vector3(IndexWindows[i], SecondY + 2f, 0.7f), Moon, 7f);
        }

        for (int i = 0; i < TypingWindows.Length; i++)
        {
            b.BareLamp($"moon.typing.{i + 1}", Typing, new Vector3(TypingWindows[i], FirstY + 2f, 0.7f), Moon, 5f);
        }

        b.BareLamp("fire.light", Typing, new Vector3(1.4f, FirstY + 0.9f, 6.95f), Firelight, 7f);

        b.Lamp("street.lamp.door", Street, new Vector3(5f, 3f, -0.75f), StreetLamp, 9f);
        b.Lamp("street.lamp.e", Street, new Vector3(24f, 4.2f, -6.85f), StreetLamp, 11f);
    }

    /// <summary>Whether one of ARCHIVE's lamps is below stairs, or in the lift, and still on.</summary>
    private static bool Below(LampDef lamp) =>
        lamp.Room.StartsWith("b.", StringComparison.Ordinal) || lamp.Room.StartsWith("s.", StringComparison.Ordinal) || lamp.Room.StartsWith("lift.", StringComparison.Ordinal);
}
