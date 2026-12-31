using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What three launches do to it, seen on the way back up: the ways that were open are full of roof, the ways that were shut stand open, and
// what is left between them burns. Nothing here ever closes the way up: past every heap there is a gap somebody can walk through.
public static partial class Haven
{
    /// <summary>
    /// Seconds from Stroud to the count that sends everybody running, when the doors go and the place begins to. Quill has two things to
    /// say first: that it is done, and that it is not (Gavin, 31 Dec 2026).
    /// </summary>
    public const float EvacuateAfter = 19.2f;

    /// <summary>What the ids of what has come down start with, of what burns, and of the heaps that only come down on the way up.</summary>
    private const string Heap = "wreck.", Blaze = "blaze.", Crumble = "crumble.";

    /// <summary>How many of the heaps shut a way and are there from the launches; the rest have to be gone round, and come down as the player gets to them.</summary>
    private const int HeapsThatShut = 6;

    /// <summary>How near the player is when a fire catches and when a heap comes down, in metres; and how far it is seen to fall. First guesses.</summary>
    private const float CatchesWithin = 9.5f, CrumblesWithin = 8.5f, CrumbleDrop = 2.6f;

    private static string HeapId(int i) => $"{(i < HeapsThatShut ? Heap : Crumble)}heap.{i + 1}";

    /// <summary>How far off the wall of the well its soot is, in metres: clear of the windows, and no further.</summary>
    private const float SootOut = 0.075f;

    // Heaps, as west, north, east, south, how high, and how they are turned. The first six shut a way that is not wanted any more.
    private static readonly (string Room, float X0, float Z0, float X1, float Z1, float High, float Yaw)[] Heaps =
    [
        (HallThree, -16.5f, -21.4f, -12.5f, -19.6f, 3.3f, 0f),
        (BackTwoB, -35.4f, -16.5f, -33.8f, -12.5f, 2.95f, 0f),
        (HallTwo, -26.8f, 12.5f, -25f, 16.5f, 3.3f, 0f),
        (BackOneB, -16.5f, 18.6f, -12.5f, 20.2f, 2.95f, 0f),
        (HallOne, 12.5f, 18.8f, 16.5f, 20.4f, 3.3f, 0f),
        (TerraceWestEnd, -17f, 9.6f, -12f, 11.4f, 3.3f, 0f),

        // And these only have to be gone round (HeapsThatShut).
        (TerraceNorth, -5.9f, -16.9f, -4.5f, -14.2f, 1.6f, 7f),
        (CornerThree, -14.6f, -16.8f, -13.2f, -14.6f, 1.2f, -11f),
        (BackTwoB, -20.6f, -16.2f, -19.4f, -14.6f, 1.4f, 9f),
        (TerraceSouth, -0.9f, 14.6f, 0.2f, 16.8f, 1.5f, -8f),
        (TerraceSouthEnd, 5.4f, 14.7f, 6.8f, 16.8f, 1.3f, 12f),
        (TerraceEast, 14.7f, -0.4f, 16.8f, 0.8f, 1.3f, 6f),
        (Lobby, 12.2f, -11.6f, 14f, -10.2f, 1.2f, -14f),
    ];

    // Pieces of walkway shaken off the walls, lying across the terraces: long, low and rusted.
    private static readonly (string Room, float X0, float Z0, float X1, float Z1, float From, float To, float Yaw)[] Walkways =
    [
        (TerraceNorth, -10.8f, -16.4f, -7f, -15.8f, 0.2f, 0.32f, 24f), (CornerTwo, -16f, 12.8f, -13f, 13.3f, 0.15f, 0.27f, -32f), (TerraceSouth, 1.6f, 15.4f, 4.8f, 15.9f, 0.2f, 0.32f, 18f), (Lobby, 14f, -16f, 16.6f, -15.5f, 0.2f, 0.32f, 40f),
    ];

    /// <summary>The floor that burns on the way up, by room: west, north, east, south.</summary>
    private static readonly (string Room, float X0, float Z0, float X1, float Z1)[] Blazes =
    [
        (Well, 0.6f, 10f, 3.4f, 11.6f), (Well, -11.4f, 3.6f, -9.6f, 4.6f), (TerraceNorth, -11.8f, -16.8f, -10.2f, -15.6f), (TerraceNorthEnd, -2.8f, -16.8f, -1.2f, -15.2f), (BackTwoB, -29.4f, -16.3f, -27.8f, -15.2f), (ResidenceLow, -24.8f, -8.6f, -23f, -6.8f), (ResidenceLow, -31.8f, -9.2f, -30.4f, -7.4f),
        (ResidenceHigh, -31.2f, 7.2f, -29.2f, 9.8f), (ResidenceHigh, -21.8f, 8f, -20.2f, 10.6f), (HallTwo, -24.9f, 12.7f, -23.9f, 13.9f), (CornerTwo, -16.8f, 15f, -15.6f, 16.8f), (TerraceSouth, 3.4f, 12.3f, 4.8f, 13.4f), (CornerOne, 15.4f, 15.2f, 16.8f, 16.8f), (TerraceEast, 12.2f, -7f, 13.6f, -5.6f), (Lobby, 15.4f, -9.2f, 16.8f, -7.9f), (Lock, 18f, -15.8f, 19.8f, -14.6f),
    ];

    // Roof that comes down in front of somebody: where, how high it lies, and where they are when it lets go. Never over the lobby or the
    // last corner, which are one above the other: these go by the plan alone.
    private static readonly (string Room, float X0, float Z0, float X1, float Z1, float High, float[] Box)[] Drops =
    [
        (TerraceNorth, -9.4f, -16.8f, -8f, -14.8f, 1.3f, [-7.6f, -17f, -4f, -12f]), (HallTwo, -21f, 12.7f, -19.4f, 14f, 1.2f, [-24.5f, 11f, -21.6f, 16.5f]), (TerraceSouthEnd, 9.4f, 12.2f, 10.8f, 14f, 1.3f, [1f, 12f, 6f, 17f]), (TerraceEast, 14.9f, -6.6f, 16.8f, -5.4f, 1.3f, [12f, -3f, 17f, 1.5f]),
    ];

    private static void BuildWreck(LevelBuilder b)
    {
        float Floor(string room) => b.RoomOf(room)!.FloorY;
        for (int i = 0; i < Heaps.Length; i++)
        {
            (string room, float x0, float z0, float x1, float z1, float high, float yaw) = Heaps[i];
            Pile(b, HeapId(i), room, x0, z0, x1, z1, high, yaw);
        }

        // The way the player came in by, which they have still to come in by when the launches go: this only falls once the way out is up.
        Pile(b, Late + "heap", BackThreeB, 12.5f, -20.4f, 16.5f, -18.7f, 2.95f, 0f);
        BuildLostSide(b);

        for (int i = 0; i < Walkways.Length; i++)
        {
            (string room, float x0, float z0, float x1, float z1, float from, float to, float yaw) = Walkways[i];
            b.Shifts($"{Heap}walk.{i + 1}", room, new Vector3(x0, Floor(room) + from, z0), new Vector3(x1, Floor(room) + to, z1), "crane_steel", 1.2f, yaw, solid: false);
        }

        // Soot up the sides of the well, on the wall itself between one storey's green and the next: never over a terrace, where there is no wall.
        (bool North, float At, float Y)[] soot = [(true, -6f, First), (true, 5.6f, First), (true, -6f, Second), (true, 5.6f, Second), (true, 5.6f, Third), (false, 8.8f, First), (false, -6f, First), (false, -6f, Second), (false, 5.6f, Second), (false, -6f, Third), (false, 5.6f, Third)];
        for (int i = 0; i < soot.Length; i++)
        {
            (bool north, float at, float y) = soot[i];
            float z = north ? -In + SootOut : In - SootOut;
            b.Shifts($"{Heap}soot.{i + 1}", Well, new Vector3(at - 2.4f, y + 0.5f, z - 0.005f), new Vector3(at + 2.4f, y + 5.3f, z + 0.005f), "scorch", 4.8f, 0f, solid: false);
        }

        // The lit windows that hang in the terraces go dark with those of the well.
        b.Shifts(Heap + "pane.n", TerraceNorth, new Vector3(-10f, Third + 0.6f, -Out + 0.055f), new Vector3(-5f, Third + 2.6f, -Out + 0.07f), "glass_dark", 2f, 0f, solid: false);
        b.Shifts(Heap + "pane.s", TerraceSouthEnd, new Vector3(7f, First + 0.6f, Out - 0.07f), new Vector3(10f, First + 2.6f, Out - 0.055f), "glass_dark", 2f, 0f, solid: false);
        BuildDark(b);

        for (int i = 0; i < Blazes.Length; i++)
        {
            (string room, float x0, float z0, float x1, float z1) = Blazes[i];
            Flames(b, $"{Blaze}{i + 1}.", room, x0, z0, x1, z1, Floor(room));
        }

        for (int i = 0; i < Drops.Length; i++)
        {
            (string room, float x0, float z0, float x1, float z1, float high, _) = Drops[i];
            b.Prop($"roof.{i + 1}", room, new Vector3(x0, Floor(room) - 0.05f, z0), new Vector3(x1, Floor(room) + high, z1), "trench_rubble", 1.6f, i % 2 == 0 ? 8f : -10f);
        }
    }

    /// <summary>Flames over a patch of floor, a pair of faces crossed at every metre or so.</summary>
    private static void Flames(LevelBuilder b, string id, string room, float x0, float z0, float x1, float z1, float y)
    {
        int wide = Math.Max(1, (int)MathF.Round((x1 - x0) / 0.9f)), deep = Math.Max(1, (int)MathF.Round((z1 - z0) / 0.9f)), count = 0;
        for (int i = 0; i < wide * deep; i++)
        {
            float x = x0 + (i % wide + 0.5f) * (x1 - x0) / wide, z = z0 + (i / wide + 0.5f) * (z1 - z0) / deep, high = 1.1f + 0.35f * (i * 7 % 4);
            foreach (float yaw in (float[])[20f, 110f])
            {
                b.Shifts($"{id}{++count}", room, new Vector3(x - 0.5f, y, z - 0.01f), new Vector3(x + 0.5f, y + high, z + 0.01f), "flame_glow", high, yaw + i * 17f, solid: false);
            }
        }
    }

    private static string[] EveryProp(LevelBuilder b, string start) => [.. b.RoomIds.SelectMany(b.PropsOf).Select(prop => prop.Id).Where(id => id.StartsWith(start, StringComparison.Ordinal))];

    /// <summary>What the launches shake down, while the player is behind the shield; and what shuts behind them once the count begins.</summary>
    private static SceneChangeDef[] Wrecked(LevelBuilder b)
    {
        string[] Named(string start) => EveryProp(b, start);
        return
        [
            new SceneChangeDef(DoseThree) { WhenClockOut = LaunchClock, AfterSeconds = FiresAfter + 1.5f, Shows = Named(Heap), Hides = Named(Whole) },
            new SceneChangeDef(Finished) { AfterSeconds = EvacuateAfter, Shows = Named(Late), Rumble = 0.8f },
            .. RingFalls(Named),
        ];
    }

    private static FallDef[] RoofFalls() => [.. Drops.Select((piece, i) => new FallDef($"roof.{i + 1}", piece.Box) { After = Finished, Damage = 30f, DropMetres = 3f })];

    /// <summary>
    /// The fires and the last heaps, a piece at a time: each as the player comes near it on the way up, or by the clock, storey by storey
    /// from the bottom, for whoever has not got there. All of it at once, as the count began, was a place that had gone and not one that
    /// was going (Gavin, 31 Dec 2026).
    /// </summary>
    private static SpreadDef[] Goes(LevelBuilder b)
    {
        // How long the climb gives each storey. The well's two catch by themselves, one after the other. First guesses.
        static float StoreyAt(float floor) => floor <= Bottom + 0.1f ? 4f : floor <= Third + 0.1f ? 30f : floor <= Second + 0.1f ? 60f : floor <= First + 0.1f ? 85f : 110f;
        List<SpreadDef> goes = [];
        for (int i = 0; i < Blazes.Length; i++)
        {
            (string room, float x0, float z0, float x1, float z1) = Blazes[i];
            Vector3 at = new((x0 + x1) / 2f, HeightOf(room), (z0 + z1) / 2f);
            goes.Add(new SpreadDef(at) { WithinMetres = room == Well ? 0f : CatchesWithin, AtSeconds = StoreyAt(at.Y) + i % 3 * 5f, Shows = EveryProp(b, $"{Blaze}{i + 1}."), Lamp = FireLampId(i), Fire = i });
        }

        for (int i = HeapsThatShut; i < Heaps.Length; i++)
        {
            (string room, float x0, float z0, float x1, float z1, _, _) = Heaps[i];
            Vector3 at = new((x0 + x1) / 2f, b.RoomOf(room)!.FloorY, (z0 + z1) / 2f);

            // Clear of its corners, however it is turned, by more than a man's own width.
            float clear = new Vector2(x1 - x0, z1 - z0).Length() / 2f + 1f;
            goes.Add(new SpreadDef(at) { WithinMetres = CrumblesWithin, ClearMetres = clear, AtSeconds = StoreyAt(at.Y) + 8f, Shows = EveryProp(b, HeapId(i)), DropMetres = CrumbleDrop });
        }

        return [.. goes];
    }

    private static DestructDef ComingApart(LevelBuilder b) => new(Finished)
    {
        AfterSeconds = EvacuateAfter, Spreads = Goes(b),
        Fires = [.. Blazes.Select(fire => new FireDef([fire.X0, fire.Z0, fire.X1, fire.Z1], HeightOf(fire.Room)) { DamagePerSecond = 26f })],
        Bursts =
        [
            // High in the well as it begins, where they are seen and reach nobody.
            new BurstDef(new Vector3(-9f, Bottom + 9f, 9f)) { AtSeconds = 1.2f, Radius = 3.4f, Damage = 25f },
            new BurstDef(new Vector3(9f, Third + 3f, 8f)) { AtSeconds = 4f, Radius = 3.4f, Damage = 25f },
            new BurstDef(new Vector3(-8f, First - 2f, -8f)) { AtSeconds = 9f, Radius = 3.4f, Damage = 25f },

            // And behind whoever is climbing, a few steps after they have passed.
            new BurstDef(new Vector3(8f, Third - 1.5f, -14.5f)) { Box = [-3f, -17f, 0f, -12f], Radius = 4f, Damage = 30f },
            new BurstDef(new Vector3(-20f, Third + 1f, -14.5f)) { Box = [-32f, -12.2f, -20f, -9f], Radius = 4f, Damage = 30f },
            new BurstDef(new Vector3(-22f, Second + 1f, 7.4f)) { Box = [-17f, 12f, -12f, 17f], Radius = 4f, Damage = 30f },
            new BurstDef(new Vector3(-9f, Second + 5f, 14.5f)) { Box = [-0.4f, 12f, 3f, 17f], Radius = 4f, Damage = 30f },
            new BurstDef(new Vector3(8f, First + 1f, 9f)) { Box = [12f, 12f, 17f, 17f], Radius = 4f, Damage = 30f },
            new BurstDef(new Vector3(14.5f, -4f, 7.5f)) { Box = [12f, -4f, 17f, -1f], Radius = 4f, Damage = 30f },
        ],
    };

    /// <summary>The floor of each of the rooms the turn and the residences are made of.</summary>
    private static float HeightOf(string room) => room switch
    {
        Well or CornerFour or Foot => Bottom,
        TerraceNorth or TerraceNorthEnd or CornerThree or BackTwoB or ResidenceLow => Third,
        ResidenceHigh or HallTwo or CornerTwo => Second,
        TerraceSouth or TerraceSouthEnd or CornerOne => First,
        _ => 0f,
    };
}
