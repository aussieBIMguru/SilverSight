using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The light of HAVEN after three launches: the day goes out of it, most of its windows with it, and what is left is red lamps on a supply
// of their own and, once everything has begun to burn, the fires. The ring in the well lets go at one side.
public static partial class Haven
{
    /// <summary>What the ids start with of what is there until the launches and gone after, and of what only comes down once the way out is up.</summary>
    private const string Whole = "whole.", Late = "late.";

    /// <summary>What the ids of the side of the ring that falls start with, and when it does, in seconds after Stroud. First guesses.</summary>
    private const string RingSide = "ring.side.";

    private const float RingFallsAfter = EvacuateAfter + 3f, RingFallSeconds = 1.5f;

    /// <summary>What is left of the shelter's own light with its lamps out, and with the red ones lit. First guesses: enough to see a man in black by, from across the well.</summary>
    private const float DarkShare = 0.4f, RedShare = 0.62f;

    // Where a red lamp comes on: under the ceiling, one or two to a room of the way out.
    private static readonly (string Room, float X, float Z)[] RedLamps =
    [
        (CornerFour, 14.5f, -14.5f), (Foot, 14.5f, -9.7f), (TerraceNorthEnd, -0.8f, -14.5f), (TerraceNorth, -7.5f, -14.5f), (CornerThree, -14.5f, -14.5f), (BackTwoB, -20.5f, -14.5f), (BackTwoB, -30f, -14.5f),
        (ResidenceLow, -26f, -8.6f), (ResidenceHigh, -26f, 8.8f), (HallTwo, -21f, 14.5f), (CornerTwo, -14.5f, 14.5f), (TerraceWestEnd, -14.5f, 8.6f), (TerraceWest, -14.5f, 1.8f), (TerraceSouth, 1.8f, 14.5f), (TerraceSouthEnd, 8.5f, 14.5f), (CornerOne, 14.5f, 14.5f),
        (TerraceEast, 14.5f, -4f), (Lobby, 14.5f, -12f), (BackThreeA, 13f, -35.5f), (BackThreeB, 14.5f, -28f), (BackThreeB, 14.5f, -21f),
    ];

    private static string RedLampId(int i) => $"red.{i + 1}";

    private static string FireLampId(int i) => $"{Blaze}lamp.{i + 1}";

    private static void BuildDark(LevelBuilder b)
    {
        for (int i = 0; i < RedLamps.Length; i++)
        {
            (string room, float x, float z) = RedLamps[i];
            b.BareLamp(RedLampId(i), room, new Vector3(x, b.RoomOf(room)!.CeilingY - 0.4f, z), RedLamp, 9f);
        }

        for (int i = 0; i < Blazes.Length; i++)
        {
            (string room, float x0, float z0, float x1, float z1) = Blazes[i];
            b.BareLamp(FireLampId(i), room, new Vector3((x0 + x1) / 2f, HeightOf(room) + 1.3f, (z0 + z1) / 2f), FireGlow, room == Well ? 11f : 7.5f);
        }
    }

    /// <summary>The lamps go as the engines light, and the red ones come on a moment later; and the fires give their own light when they are lit.</summary>
    private static PowerCutDef[] LightsOut(LevelBuilder b)
    {
        // Not the way in, whose lamps were never the shelter's; nor behind the three doors, where he can be seen; nor the shafts.
        string[] apart = [Lock, BoothOne, BoothTwo, BoothThree, RunEast, RunSouth, RunWest, ReadyNorth, ReadySouth, ReadyWest];
        string[] dark = [.. b.RoomIds.Where(id => Array.IndexOf(apart, id) < 0 && !b.RoomOf(id)!.OpenSky)];
        return
        [
            new PowerCutDef("house")
            {
                After = DoseThree, WhenClockOut = LaunchClock, AfterSeconds = FiresAfter + 1.2f, Rooms = dark, AmbientShare = DarkShare,
                Keeps = ["well.mark", "well.lantern.1", "well.lantern.2", "well.ring.-1.-1", "well.ring.-1.1", "well.ring.1.-1", "well.ring.1.1", "flight.n.lamp.2", "flight.s.lamp.1", "flight.e.lamp.2", "home.stair.lamp"],
                Emergency = new EmergencyDef(DoseThree, [.. RedLamps.Select((_, i) => RedLampId(i))]) { Rooms = dark, AmbientShare = RedShare, AfterSeconds = FiresAfter + 2.6f },
            },

            // No room of its own to darken: it is only when the fires are lit that their light is.
            new PowerCutDef("fires")
            {
                After = DoseThree, AfterSeconds = FiresAfter + 1.2f, Rooms = ["none"],
                Emergency = new EmergencyDef(Finished, [.. Blazes.Select((_, i) => FireLampId(i))]) { AfterSeconds = EvacuateAfter },
            },
        ];
    }

    /// <summary>
    /// A heap of what the roof was: one box that stops people and bullets and is not seen, and what is seen, a few slabs of different stuff
    /// lying across each other over the same ground.
    /// </summary>
    private static void Pile(LevelBuilder b, string id, string room, float x0, float z0, float x1, float z1, float high, float yaw)
    {
        float y = b.RoomOf(room)!.FloorY, wide = x1 - x0, deep = z1 - z0, x = (x0 + x1) / 2f, z = (z0 + z1) / 2f;
        b.Add(new PropDef(id, room, new Vector3(x0, y, z0), new Vector3(x1, y + high, z1), "trench_rubble", 1.6f, Breaks: LevelBuilder.BarrierShots, YawDegrees: yaw) { Model = PropModels.Unseen });

        // As shares of the heap: from its middle, half its width and depth, from and to in height; and how much further each is turned.
        (float X, float Z, float W, float D, float From, float To, float Turn, string Texture)[] slabs =
        [
            (0f, 0f, 0.5f, 0.5f, 0f, 0.42f, 0f, "trench_rubble"), (-0.14f, 0.05f, 0.34f, 0.42f, 0.2f, 0.74f, 14f, "concrete_wall"), (0.18f, -0.06f, 0.3f, 0.4f, 0.3f, 0.92f, -17f, "trench_rubble"),
            (-0.05f, 0.02f, 0.2f, 0.36f, 0.6f, 1f, 31f, "concrete_wall"), (0.06f, 0.3f, 0.46f, 0.06f, 0.36f, 0.56f, -9f, "lab_panel"), (-0.3f, -0.2f, 0.16f, 0.3f, 0f, 0.62f, -34f, "lab_panel"), (0.32f, 0.2f, 0.13f, 0.26f, 0f, 0.54f, 38f, "trench_rubble"),
        ];
        for (int i = 0; i < slabs.Length; i++)
        {
            (float sx, float sz, float w, float d, float from, float to, float turn, string texture) = slabs[i];
            Vector3 at = new(x + sx * wide, y, z + sz * deep), half = new(w * wide, 0f, d * deep);
            b.Shifts($"{id}.{i + 1}", room, at - half + Vector3.UnitY * (from * high), at + half + Vector3.UnitY * (to * high), texture, 1.6f, yaw + turn, solid: false);
        }
    }

    /// <summary>The way south from the third corner, which is shut like the others on the way down, and full of roof on the way up: Sparrow points at it.</summary>
    private static void BuildLostSide(LevelBuilder b)
    {
        const float wall = -In - 0.01f, west = -16.6f, east = -14.3f;
        b.Staged(Whole + "shutter", CornerThree, new Vector3(west, Third, wall - 0.06f), new Vector3(east, Third + 2.8f, wall), "door_blast", 2.8f);
        b.Shifts(Heap + "side.hole", CornerThree, new Vector3(west, Third, wall - 0.03f), new Vector3(east, Third + 2.9f, wall), "gun_black", 1f, 0f, solid: false);
        (float X, float Up, float Half, float High, float Turn, string Texture)[] slabs =
        [
            (-16.1f, 0f, 0.55f, 1.1f, 12f, "concrete_wall"), (-15.1f, 0f, 0.6f, 0.9f, -16f, "trench_rubble"), (-15.6f, 0.8f, 0.6f, 1.2f, 24f, "trench_rubble"), (-14.8f, 0.7f, 0.4f, 0.9f, 41f, "lab_panel"), (-16f, 1.7f, 0.45f, 0.9f, -28f, "concrete_wall"), (-15.1f, 1.6f, 0.4f, 1f, 9f, "trench_rubble"),
        ];
        for (int i = 0; i < slabs.Length; i++)
        {
            (float x, float up, float half, float high, float turn, string texture) = slabs[i];
            b.Shifts($"{Heap}side.{i + 1}", CornerThree, new Vector3(x - half, Third + up, -In - 0.75f), new Vector3(x + half, Third + up + high, -In - 0.12f), texture, 1.6f, turn, solid: false);
        }
    }

    /// <summary>The ring's south side, which comes away and lies across the garden: as one piece, and only when nobody has to stand under it.</summary>
    private static SceneChangeDef[] RingFalls(Func<string, string[]> named) =>
    [
        new SceneChangeDef(Finished) { AfterSeconds = RingFallsAfter, Moves = named(RingSide), Travel = new Vector3(0f, Bottom + 0.4f - RingY, 0f), TravelSeconds = RingFallSeconds, Quickens = true, Rumble = 0.4f },
        new SceneChangeDef(Finished) { AfterSeconds = RingFallsAfter + RingFallSeconds, Rumble = 0.9f },
    ];
}
