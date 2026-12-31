using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// Who is on the island: the household's guards on the terraces, men in masks and goggles in the dark house, men in blue suits underneath,
// those they keep there, and the team that comes in behind you. Every number is a first guess.
public static partial class Fortress
{
    private const float FaceNorth = 0f, FaceWest = 90f, FaceSouth = 180f, FaceEast = -90f;

    private const string FromSecret = "secret", FromCovert = "covert", Terraces = "tower_guard", Masked = "night_guard", Suited = "hazmat", Held = "prisoner", Team = "commando";

    /// <summary>The men on the villa's own terrace: all of them down is the way clear for the team.</summary>
    public static IReadOnlyList<string> FrontGuards { get; } = ["upper.1", "upper.2", "upper.3", "upper.4", "upper.5"];

    /// <summary>The team, three to each side of the doors.</summary>
    public static IReadOnlyList<string> TheTeam { get; } = ["team.1", "team.2", "team.3", "team.4", "team.5", "team.6"];

    /// <summary>Those held in the cells.</summary>
    public static IReadOnlyList<string> Prisoners { get; } = ["held.1", "held.2", "held.3"];

    /// <summary>The wave behind the front doors. The rest wait in twos, each pair in a place of its own, and come when they are sent for.</summary>
    private const int HallWave = SiegeDef.FirstWave;

    /// <summary>The wave that is the ambush in the second laboratory: above all the rest, so that only its men are pressed on by it.</summary>
    private const int AmbushWave = 40;

    /// <summary>The places men wait in the house, once the drawing has been taken; in the laboratory and in the house once it has been hacked; and on the terraces then.</summary>
    private static readonly int[] HouseWaves = [4, 5, 6, 7, 24, 25, 26], LabReturnWaves = [8, 9, 10, 11, 12], HouseReturnWaves = [13, 14, 15], TerraceReturnWaves = [16, 17, 18, 19, 20, 21, 22, 23];

    /// <summary>How far off a noise can be for a man to leave where he stands, in metres: on the terraces, and between walls, where a whole wing at once was too many.</summary>
    private const float Hears = 22f, HearsIndoors = 11f;

    /// <summary>The same for the two in the main laboratory who stand nearest its door.</summary>
    private const float HearsNextDoor = 6f;

    /// <summary>The wave of the men on the villa's terrace who are let out by the gates: they mind their own steps until the power goes. The two at the edge don't wait.</summary>
    private const int GateWave = 2;

    private static void Man(LevelBuilder b, string id, string room, float x, float z, float yaw, string outfit, GuardDef? guard = null, params (float X, float Z, float Yaw)[] round)
    {
        float y = b.RoomOf(room)?.FloorY ?? 0f;
        GuardDef def = guard ?? new GuardDef();

        // The way is clear when the five are down: one with his hands up is not, and can think again, so none of them puts them up.
        def = def with { NeverYields = def.NeverYields || FrontGuards.Contains(id), AnswersWithin = def.AnswersWithin > 0f ? def.AnswersWithin : def.Wave is 0 or GateWave ? (Array.IndexOf(OutsideRooms, room) >= 0 ? Hears : HearsIndoors) : 0f, NightEyes = outfit == Masked };
        if (round.Length > 0)
        {
            List<string> route = [$"{id}.0"];
            b.Pad($"{id}.0", room, new Vector3(x, y, z), yaw);
            for (int i = 0; i < round.Length; i++)
            {
                b.Pad($"{id}.{i + 1}", room, new Vector3(round[i].X, y, round[i].Z), round[i].Yaw);
                route.Add($"{id}.{i + 1}");
            }

            def = def with { Route = [.. route] };
        }

        b.Guard(id, room, new Vector3(x, y, z), yaw, def, outfit);
    }

    /// <summary>Two men who wait side by side until they are sent for.</summary>
    private static void Pair(LevelBuilder b, int wave, string room, float x, float z, float yaw, string outfit)
    {
        GuardDef late = new(Wave: wave, Hidden: true);
        bool alongX = yaw is FaceNorth or FaceSouth;
        Man(b, $"late.{wave}a", room, x, z, yaw, outfit, late);
        Man(b, $"late.{wave}b", room, alongX ? x + 1.6f : x, alongX ? z : z + 1.6f, yaw, outfit, late);
    }

    private static void BuildPeople(LevelBuilder b)
    {
        GuardDef secret = new() { From = FromSecret }, covert = new() { From = FromCovert };

        // The walled garden.
        Man(b, "garden.1", Garden, 22f, 97f, FaceSouth, Terraces, null, (9f, 97f, FaceSouth));
        Man(b, "garden.2", Garden, 31f, 100f, FaceWest, Terraces);
        Man(b, "garden.3", Garden, 33.4f, 89f, FaceSouth, Terraces);
        Man(b, "garden.4", Garden, 12f, 90f, FaceSouth, Terraces, secret);
        Man(b, "garden.5", Garden, 37.4f, 95f, FaceWest, Terraces, covert);

        // The middle terrace, and one man minding the generators.
        Man(b, "middle.1", Middle, 12f, 53.6f, FaceWest, Terraces);
        Man(b, "middle.2", Middle, 27f, 45f, FaceSouth, Terraces, null, (14f, 43f, FaceSouth));
        Man(b, "middle.3", Middle, 36f, 52f, FaceWest, Terraces);
        Man(b, "middle.4", Middle, 30f, 56f, FaceWest, Terraces, secret);
        Man(b, "middle.5", Middle, 10f, 43.6f, FaceSouth, Terraces, covert);
        Man(b, "generators.1", Generators, 46f, 46f, FaceWest, Terraces);

        // The villa's own, two of them at the edge with the middle terrace under them: well along it, so that nobody coming up the west steps
        // has them to deal with as well as the men on the terrace. They have thought of the dark.
        Man(b, FrontGuards[0], UpperEdge, 22f, 38.6f, FaceSouth, Masked);
        Man(b, FrontGuards[1], UpperEdge, 30f, 38.6f, FaceSouth, Masked);
        GuardDef steps = new(Wave: GateWave);
        Man(b, FrontGuards[2], Upper, 9f, 24f, FaceSouth, Masked, steps);
        Man(b, FrontGuards[3], Upper, 31f, 24f, FaceSouth, Masked, steps);
        Man(b, FrontGuards[4], Upper, 20f, 22f, FaceSouth, Masked, new GuardDef(GuardKind.Officer, Wave: GateWave));
        Man(b, "upper.6", Upper, 24f, 29f, FaceWest, Masked, steps with { From = FromCovert });

        BuildHouseGuards(b, secret, covert);
        BuildLabGuards(b, secret, covert);
        BuildTeam(b);

        // On the way back, from the house's corners and from every terrace that was cleared on the way up.
        Pair(b, TerraceReturnWaves[0], Upper, 1.4f, 20f, FaceSouth, Masked);
        Pair(b, TerraceReturnWaves[1], Upper, 37f, 20f, FaceSouth, Masked);
        Pair(b, TerraceReturnWaves[2], Generators, 43f, 50.4f, FaceWest, Masked);
        Pair(b, TerraceReturnWaves[3], Middle, 37f, 57.4f, FaceNorth, Masked);
        Pair(b, TerraceReturnWaves[4], GunCourt, 25.6f, 79.4f, FaceNorth, Masked);
        Pair(b, TerraceReturnWaves[5], GateCourt, 37.6f, 74f, FaceSouth, Masked);
        Pair(b, TerraceReturnWaves[6], Garden, 2f, 88f, FaceEast, Masked);
        Pair(b, TerraceReturnWaves[7], Garden, 36.6f, 104.4f, FaceWest, Masked);
    }

    private static void BuildHouseGuards(LevelBuilder b, GuardDef secret, GuardDef covert)
    {
        // Behind the front doors, and ready. They are the team's.
        GuardDef hall = new(Wave: HallWave, Hidden: true);
        foreach ((string id, float x, float z) in ((string, float, float)[])[("hall.1", 14f, 4f), ("hall.2", 18f, 4.6f), ("hall.3", 22f, 4.6f), ("hall.4", 26f, 4f), ("hall.5", 20f, 3.2f)])
        {
            Man(b, id, Hall, x, z, FaceSouth, Masked, hall);
        }

        Man(b, "gallery.1", Gallery, 30.3f, -0.6f, FaceSouth, Masked);
        Man(b, "dining.1", Dining, 44f, -1.4f, FaceWest, Masked);
        Man(b, "dining.2", Dining, 38f, 6f, FaceNorth, Masked, secret);
        Man(b, "pantry.1", Pantry, 35f, 15.4f, FaceNorth, Masked);
        Man(b, "music.1", Music, 35f, -15f, FaceSouth, Masked);
        Man(b, "music.2", Music, 43.8f, -6f, FaceWest, Masked, covert);
        Man(b, "library.1", Library, 28f, -5f, FaceEast, Masked);
        Man(b, "library.2", Library, 17f, -14.6f, FaceEast, Masked);
        Man(b, "winter.1", WinterGarden, 5f, -8.4f, FaceEast, Masked, secret);
        Man(b, "study.1", Study, -8.6f, -7f, FaceEast, Masked);

        Pair(b, HouseWaves[0], Gallery, 29.4f, 16f, FaceNorth, Masked);
        Pair(b, HouseWaves[1], Pantry, 36.4f, 10f, FaceNorth, Masked);
        Pair(b, HouseWaves[2], WinterGarden, 3.4f, -15.6f, FaceEast, Masked);
        Pair(b, HouseWaves[3], Dining, 34f, 6.2f, FaceNorth, Masked);

        // Between the study and the music room, which is where the player has to go once the drawing is in their hand: with four pairs, all
        // but one of them the other side of the house, nobody came.
        Pair(b, HouseWaves[4], Library, 30.4f, -15.6f, FaceWest, Masked);
        Pair(b, HouseWaves[5], Library, 15.2f, -15.4f, FaceEast, Masked);
        Pair(b, HouseWaves[6], Gallery, 29.4f, 9.4f, FaceNorth, Masked);
        Pair(b, HouseReturnWaves[0], Library, 15.4f, -6f, FaceEast, Masked);
        Pair(b, HouseReturnWaves[1], Pantry, 42f, 16f, FaceNorth, Masked);
        Pair(b, HouseReturnWaves[2], Gallery, 29.4f, -2f, FaceSouth, Masked);
    }

    private static void BuildLabGuards(LevelBuilder b, GuardDef secret, GuardDef covert)
    {
        Man(b, "reception.1", Reception, 40f, -13f, FaceEast, Suited);
        Man(b, "reception.2", Reception, 40.4f, -6f, FaceEast, Suited);
        Man(b, "guardroom.1", GuardRoom, 41f, 3.6f, FaceNorth, Suited);
        Man(b, "guardroom.2", GuardRoom, 46.6f, 1f, FaceNorth, Suited, new GuardDef(GuardKind.Officer));
        Man(b, "guardroom.3", GuardRoom, 39.4f, 0f, FaceNorth, Suited, covert);
        Man(b, "passage.1", Passage, 35.8f, 4.4f, FaceNorth, Suited);
        Man(b, "passage.2", Passage, 35.8f, -2f, FaceNorth, Suited, secret);
        Man(b, "one.1", LabOne, 17f, -9f, FaceEast, Suited);
        Man(b, "one.2", LabOne, 18f, -3f, FaceEast, Suited);
        Man(b, "one.3", LabOne, 23.6f, -11.6f, FaceEast, Suited, covert);
        Man(b, "cold.1", ColdStore, 18f, -17f, FaceSouth, Suited, secret);
        Man(b, "stores.1", LabStores, 24f, 5f, FaceNorth, Suited);
        Man(b, "two.1", LabTwo, -4.4f, -5f, FaceEast, Suited);
        Man(b, "cells.1", CellBlock, -4.6f, 4f, FaceEast, Suited, covert);

        // These hold the main laboratory, whatever goes on next door: the ambush there is enough by itself.
        Man(b, "main.1", MainLab, -16f, -12f, FaceEast, Suited, new GuardDef { AnswersWithin = HearsNextDoor });
        Man(b, "main.2", MainLab, -24f, -9f, FaceEast, Suited);
        Man(b, "main.3", MainLab, -15.4f, 0.6f, FaceEast, Suited, new GuardDef { AnswersWithin = HearsNextDoor });
        Man(b, "main.4", MainLab, -25.6f, -1f, FaceEast, Suited, new GuardDef(GuardKind.Officer) { From = FromSecret });

        // The ambush: through the doors ahead, out of the cells, and up behind you.
        GuardDef waits = new(Wave: AmbushWave, Hidden: true);
        Man(b, "ambush.1", MainLab, -10f, -8.6f, FaceEast, Suited, waits);
        Man(b, "ambush.2", MainLab, -10f, -3.6f, FaceEast, Suited, waits);
        Man(b, "ambush.3", CellBlock, 1.6f, 4.6f, FaceEast, Suited, waits);
        Man(b, "ambush.4", CellBlock, -1f, 3.4f, FaceEast, Suited, waits);
        Man(b, "ambush.5", PassageTwo, 11.8f, -12.8f, FaceSouth, Suited, waits with { From = FromSecret });

        Pair(b, LabReturnWaves[0], LabTwo, 2f, -10.6f, FaceWest, Suited);
        Pair(b, LabReturnWaves[1], PassageTwo, 11f, -12.8f, FaceSouth, Suited);
        Pair(b, LabReturnWaves[2], LabStores, 22f, 5.4f, FaceNorth, Suited);
        Pair(b, LabReturnWaves[3], GuardRoom, 42f, 1.4f, FaceNorth, Suited);
        Pair(b, LabReturnWaves[4], Reception, 46.6f, -7f, FaceWest, Suited);

        string[] says = ["Is it finished? Is it really?", "They took the others on Tuesday.", "Don't breathe in there. Whatever you do."];
        string[] outfits = [Held, "traveller_woman", "traveller"];
        for (int i = 0; i < Prisoners.Count; i++)
        {
            b.Held(Prisoners[i], Cells[i], new Vector3(CellDoors[i].X, LabY, 8f), FaceNorth, outfits[i], null, new HeldDef("A PRISONER") { Stays = true, Says = says[i] });
        }
    }

    /// <summary>The team: up from the guns' court as the way is cleared, to the doors, and in.</summary>
    private static void BuildTeam(LevelBuilder b)
    {
        (float X, float Z)[] doors = [(17.2f, 19.1f), (15.9f, 19.3f), (14.6f, 19.1f), (22.8f, 19.1f), (24.1f, 19.3f), (25.4f, 19.1f)];
        (float X, float Z)[] inside = [(17f, 14.6f), (13.4f, 13.4f), (17.8f, 11.6f), (23f, 14.6f), (25.8f, 10f), (22.2f, 11.6f)];
        for (int i = 0; i < TheTeam.Count; i++)
        {
            b.Ally(TheTeam[i], GunCourt, new Vector3(4.8f + i % 3 * 1.3f, CourtY, 66f + i / 3 * 1.6f), FaceNorth, Team);
            b.Pad($"doors.{i + 1}", Upper, new Vector3(doors[i].X, VillaY, doors[i].Z), i < 3 ? FaceEast : FaceWest);
            b.Pad($"inside.{i + 1}", Hall, new Vector3(inside[i].X, VillaY, inside[i].Z), FaceNorth);
        }
    }

    private static string[] TeamPads(string prefix) => [.. Enumerable.Range(1, TheTeam.Count).Select(i => $"{prefix}.{i}")];
}
