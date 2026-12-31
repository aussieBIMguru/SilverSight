using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What stands in the shelter before anything has happened to it. The white part is for the few who were to live there: glass, trees, lamps
// the colour of morning, and tables laid. The raw part is what was there before them. Along the ways that are fought through there is
// something to get behind every eight metres or so.
public static partial class Haven
{
    /// <summary>The service ring that hangs in the well: half its width, how wide the walk of it is, and the height of its underside. The hatches men drop from are in it.</summary>
    public const float RingHalf = 5f, RingWide = 1.3f, RingY = -16f;

    /// <summary>Where a rope from each of the ring's four hatches touches down, in plan.</summary>
    public static IReadOnlyList<Vector2> Landings { get; } = [new(5f, 2f), new(-2f, 5f), new(-5f, -2f), new(2f, -5f)];

    private static void Furnish(LevelBuilder b)
    {
        RoomFitter In(string room) => new(b, room);
        DressWell(b);
        DressChamber(b, In);
        FurnishTurn(In);
        FurnishFirst(In);
        FurnishSecond(In);
        FurnishThird(In);
        FurnishBacks(In);
        FurnishField(b, In);
        HangSigns(b);
    }

    /// <summary>Which way the next missile is: a lit sign at the end of every corridor to one, beside the door to it, and where the corridor begins.</summary>
    private static void HangSigns(LevelBuilder b)
    {
        const float wide = 1.6f, low = 2.42f, high = low + wide * 25f / 64f, thick = 0.05f;
        void Sign(string room, int wall, float at, int silo)
        {
            RoomDef of = b.RoomOf(room)!;
            Vector2 near = of.Outline[0], far = of.Outline[2];
            bool across = wall is LevelBuilder.North or LevelBuilder.South;
            float face = wall switch { LevelBuilder.North => near.Y, LevelBuilder.South => far.Y - thick, LevelBuilder.West => near.X, _ => far.X - thick };
            Vector3 min = across ? new(at - wide / 2f, of.FloorY + low, face) : new(face, of.FloorY + low, at - wide / 2f);
            b.Scenery($"{room}.silo", room, min, min + (across ? new Vector3(wide, high - low, thick) : new Vector3(thick, high - low, wide)), $"sign_silo_{silo}_glow", wide);
        }

        Sign(CornerOne, LevelBuilder.South, 14.5f, 1);
        Sign(HallOne, LevelBuilder.South, 14.5f, 1);
        Sign(StubOne, LevelBuilder.West, 42.5f, 1);
        Sign(CornerTwo, LevelBuilder.West, 14.5f, 2);
        Sign(HallTwo, LevelBuilder.West, 14.5f, 2);
        Sign(StubTwo, LevelBuilder.North, -45f, 2);
        Sign(CornerThree, LevelBuilder.North, -14.5f, 3);
        Sign(HallThree, LevelBuilder.North, -14.5f, 3);
        Sign(StubThree, LevelBuilder.East, -45f, 3);
    }

    /// <summary>The sides of the well: a trough of green under a row of lit windows at every storey, but where a terrace is open there.</summary>
    private static void DressWell(LevelBuilder b)
    {
        int count = 0, dead = 0;
        string? staged = null;
        void Show(float x0, float y0, float z0, float x1, float y1, float z1, string texture, float metres)
        {
            if (staged is string part)
            {
                b.Staged($"{part}{++dead}", Well, new Vector3(x0, y0, z0), new Vector3(x1, y1, z1), texture, metres);
                return;
            }

            b.Scenery($"well.side.{++count}", Well, new Vector3(x0, y0, z0), new Vector3(x1, y1, z1), texture, metres);
        }

        // Along a side: from and to are along it, and out is away from the wall.
        void Along(int side, float from, float to, float out0, float out1, float y0, float y1, string texture, float metres)
        {
            // Never flush with the wall itself: there is a stair on the other side of some of it with no thickness between, and the lit windows showed through.
            out0 = MathF.Max(out0, 0.02f);
            switch (side)
            {
                case LevelBuilder.North: Show(from, y0, -In + out0, to, y1, -In + out1, texture, metres); break;
                case LevelBuilder.South: Show(from, y0, In - out1, to, y1, In - out0, texture, metres); break;
                case LevelBuilder.West: Show(-In + out0, y0, from, -In + out1, y1, to, texture, metres); break;
                default: Show(In - out1, y0, from, In - out0, y1, to, texture, metres); break;
            }
        }

        int window = 0;
        (int Side, float Y, float From, float To)[] open = [(LevelBuilder.East, 0f, -7.5f, 1.5f), (LevelBuilder.South, First, -1.5f, 5f), (LevelBuilder.West, Second, -1.5f, 5f), (LevelBuilder.North, Third, -In, -3f)];
        foreach (float y in (float[])[0f, First, Second, Third])
        {
            foreach (int side in (int[])[LevelBuilder.North, LevelBuilder.East, LevelBuilder.South, LevelBuilder.West])
            {
                Along(side, -In, In, 0f, 0.6f, y - 0.4f, y - 0.06f, "lab_panel", 3f);
                Along(side, -In, In, 0.6f, 0.64f, y - 0.34f, y - 0.28f, "lamp_white_glow", 6f);

                // What goes dark in front of it all when the launches take the power: every strip but one, and most of the windows.
                staged = Heap + "dead.";
                if (side != LevelBuilder.West || y != Second)
                {
                    Along(side, -In, In, 0.64f, 0.65f, y - 0.35f, y - 0.27f, "gun_black", 1f);
                }

                staged = null;
                foreach (float middle in (float[])[-8.6f, -2.9f, 2.9f, 8.6f])
                {
                    if (Array.Exists(open, gap => gap.Side == side && gap.Y == y && middle + 2f > gap.From && middle - 2f < gap.To))
                    {
                        continue;
                    }

                    Along(side, middle - 1.7f, middle + 1.7f, 0f, 0.05f, y + 0.5f, y + 2.8f, "window_glow", 2.3f);
                    if (++window % 6 != 0)
                    {
                        staged = Heap + "dead.";
                        Along(side, middle - 1.72f, middle + 1.72f, 0.05f, 0.06f, y + 0.48f, y + 2.82f, "glass_dark", 2.3f);
                        staged = null;
                    }

                    Along(side, middle - 2.2f, middle + 2.2f, 0.08f, 0.5f, y - 0.06f, y + 0.4f, "hedge", 1.4f);
                    Along(side, middle - 2f, middle + 2f, 0.61f, 0.63f, y - 1.9f, y - 0.1f, "liana", 1.8f);
                }
            }

            // The light of a storey is on its two far corners, so that the well is bright and not flat.
            b.BareLamp($"well.storey.{-y:0}.a", Well, new Vector3(-8f, y + 1.6f, -8f), DayLamp, 15f);
            b.BareLamp($"well.storey.{-y:0}.b", Well, new Vector3(8f, y + 1.6f, 8f), DayLamp, 15f);
        }

        // A roof of lamps, as if it were day.
        for (int i = 0; i < 9; i++)
        {
            float x = (i % 3 - 1) * 7f, z = (i / 3 - 1) * 7f;
            Show(x - 2.4f, Dome - 0.12f, z - 2.4f, x + 2.4f, Dome - 0.02f, z + 2.4f, "lamp_white_glow", 4.8f);
            if (i != 6)
            {
                staged = Heap + "dead.";
                Show(x - 2.42f, Dome - 0.14f, z - 2.42f, x + 2.42f, Dome - 0.12f, z + 2.42f, "glass_dark", 2.4f);
                staged = null;
            }
        }

        // Over the mark on the floor, where Stroud stands to be listened to.
        b.BareLamp("well.mark", Well, new Vector3(2.9f, Bottom + 3.2f, -2.4f), new Vector3(1.15f, 1.05f, 0.95f), 6f);
        b.BareLamp("well.day",Well, new Vector3(0f, Dome - 1.5f, 0f), DayLamp, 22f);

        // The ring the lamps over the garden are looked after from, on four rods from the roof.
        const float r = RingHalf, w = RingWide / 2f;
        foreach (float s in (float[])[-1f, 1f])
        {
            // The south side is a piece of its own, between the corners: it comes down (RingFalls).
            staged = s > 0f ? RingSide : null;
            float end = s > 0f ? r - w : r + w;
            Show(-end, RingY, s * r - w, end, RingY + 0.25f, s * r + w, "crane_steel", 2f);
            Show(-end, RingY + 0.95f, s * (r + w) - 0.03f, end, RingY + 1.02f, s * (r + w) + 0.03f, "gun_steel", 1f);
            staged = null;
            Show(s * r - w, RingY, -r + w, s * r + w, RingY + 0.25f, r + w, "crane_steel", 2f);
            Show(s * (r + w) - 0.03f, RingY + 0.95f, -r - w, s * (r + w) + 0.03f, RingY + 1.02f, r + w, "gun_steel", 1f);
            foreach (float t in (float[])[-1f, 1f])
            {
                Show(s * r - 0.05f, RingY, t * r - 0.05f, s * r + 0.05f, Dome, t * r + 0.05f, "gun_steel", 1f);
                Show(s * r - 0.45f, RingY - 0.14f, t * r - 0.45f, s * r + 0.45f, RingY, t * r + 0.45f, "lamp_glow", 0.9f);
                b.BareLamp($"well.ring.{s}.{t}", Well, new Vector3(s * r, RingY - 0.6f, t * r), WarmLamp, 15f);
            }
        }

        foreach (Vector2 at in Landings)
        {
            staged = at.Y >= RingHalf ? RingSide : null;
            Show(at.X - 0.5f, RingY - 0.03f, at.Y - 0.5f, at.X + 0.5f, RingY + 0.01f, at.Y + 0.5f, "gun_black", 1f);
            staged = null;
        }
    }

    /// <summary>The garden at the bottom, which is all there is to stand behind; and the three booths round it.</summary>
    private static void DressChamber(LevelBuilder b, Func<string, RoomFitter> fit)
    {
        RoomFitter well = fit(Well);

        // Their mark in the middle of the floor, in brass, where anybody looking down from any terrace has it under them.
        well.Show(-3f, -3f, 3f, 3f, 0f, 0.015f, "symbol_meridian", 6f);

        (float X0, float Z0, float X1, float Z1)[] beds = [(5f, 7.5f, 8f, 9.5f), (3.2f, -10.6f, 6.2f, -9f), (-8.5f, -8.5f, -5.5f, -6.5f), (-8f, 5f, -5f, 7f)];
        for (int i = 0; i < beds.Length; i++)
        {
            (float x0, float z0, float x1, float z1) = beds[i];
            float x = (x0 + x1) / 2f, z = (z0 + z1) / 2f;
            well.Solid(x0, z0, x1, z1, 1.05f, "lab_panel", 1.6f).Show(x0 + 0.12f, z0 + 0.12f, x1 - 0.12f, z1 - 0.12f, 1.05f, 1.3f, "hedge", 1.4f);
            well.Solid(x - 0.16f, z - 0.16f, x + 0.16f, z + 0.16f, 4.2f, "bark", 0.8f, 1.05f);
            for (int tier = 0; tier < 3; tier++)
            {
                float half = 1.7f - tier * 0.4f, low = Bottom + 3f + tier * 1f;
                b.Scenery($"well.tree.{i + 1}.{tier + 1}", Well, new Vector3(x - half, low, z - half), new Vector3(x + half, low + 1.5f, z + half), "foliage", 1.6f, 14f + tier * 31f + i * 9f);
            }

            // A bench with its back to the bed, low enough to see over and high enough to crouch behind.
            float bench = z > 0f ? z0 - 1.6f : z1 + 1.1f;
            if (i != 1)
            {
                well.Solid(x - 1.1f, bench, x + 1.1f, bench + 0.5f, 0.5f, "wood_polished", 1.2f);
            }
        }

        // A stone lantern by the way in, against the wall, where it isn't between anybody and Stroud's scene; and one across from it.
        well.Solid(11.1f, -3f, 11.8f, -2.3f, 1.3f, "lab_panel", 1f).Show(11.15f, -2.95f, 11.75f, -2.35f, 1.3f, 1.55f, "lamp_glow", 0.6f);
        well.Solid(-10.4f, 1.4f, -9.7f, 2.1f, 1.3f, "lab_panel", 1f).Show(-10.35f, 1.45f, -9.75f, 2.05f, 1.3f, 1.55f, "lamp_glow", 0.6f);
        b.BareLamp("well.lantern.1", Well, new Vector3(11.1f, Bottom + 1.9f, -2.6f), WarmLamp, 7f);
        b.BareLamp("well.lantern.2", Well, new Vector3(-10f, Bottom + 1.9f, 1.8f), WarmLamp, 7f);
        well.Beacon(11.7f, 3.4f, 6.7f).Beacon(-6.7f, 3.4f, 11.7f).Beacon(-11.7f, 3.4f, -6.7f);

        // The booths: a desk with its back to the glass, and what their guns lie in.
        const float cold = 7f;
        fit(BoothOne).Solid(12.32f, 2.6f, 13.8f, 4.2f, 2.2f, "gun_steel").Solid(12.32f, 9.6f, 13.8f, 11.2f, 2.2f, "gun_steel").Hang(LevelBuilder.South, 14.5f, 1.2f, 0.6f, 2f, "monitors").Lamp(ColdLamp, cold, (13.8f, 6.7f));
        fit(BoothTwo).Solid(-4.2f, 12.32f, -2.6f, 13.8f, 2.2f, "gun_steel").Solid(-11.2f, 12.32f, -9.6f, 13.8f, 2.2f, "gun_steel").Hang(LevelBuilder.East, 14.5f, 1.2f, 0.6f, 2f, "monitors").Lamp(ColdLamp, cold, (-6.7f, 13.8f));
        fit(BoothThree).Solid(-13.8f, -3.6f, -12.32f, -2.1f, 2.2f, "gun_steel").Solid(-13.8f, -11.2f, -12.32f, -9.6f, 2.2f, "gun_steel")
            .Solid(-16.9f, -10.9f, -15.9f, -7.6f, 0.95f, "launch_desk", 1f).Hang(LevelBuilder.West, -9.2f, 3.4f, 1.2f, 2.9f, "monitors", 1.4f).Hang(LevelBuilder.West, -4.2f, 1.6f, 0.9f, 2.5f, "symbol_meridian")
            .Lamp(ColdLamp, cold, (-14.8f, -6.7f));
        fit(RunEast).Hang(LevelBuilder.East, 5f, 2f, 0.4f, 2.4f, "server_rack", 1.2f).Hang(LevelBuilder.East, 9f, 2f, 0.4f, 2.4f, "server_rack", 1.2f).Lamp(ColdLamp, cold, (16.2f, 6.7f));
        fit(RunSouth).Hang(LevelBuilder.South, -6.7f, 6f, 1.1f, 2.6f, "map_routes", 3f).Lamp(ColdLamp, cold, (-6.7f, 16.2f), (8f, 16.2f));
        fit(RunWest).Hang(LevelBuilder.West, 6f, 3f, 0.4f, 2.4f, "server_rack", 1.2f).Lamp(ColdLamp, cold, (-16.2f, 6f));
        fit(ReadyNorth).Hang(LevelBuilder.West, -14.6f, 2f, 0f, 1.9f, "lockers", 1f).Lamp(WorkLamp, 6f, (-0.75f, -14.6f));
        fit(ReadySouth).Hang(LevelBuilder.South, 9.6f, 2f, 0f, 1.9f, "lockers", 1f).Lamp(WorkLamp, 6f, (8.5f, 13.6f));
        fit(ReadyWest).Hang(LevelBuilder.West, 9.6f, 2f, 0f, 1.9f, "lockers", 1f).Lamp(WorkLamp, 6f, (-13.6f, 8.5f));
        foreach (int i in (int[])[0, 1, 2])
        {
            // A panel by each blast door, and a light over it.
            Vector2 at = Panels[i], back = i switch { 0 => Vector2.UnitX, 1 => Vector2.UnitY, _ => -Vector2.UnitX }, side = new(MathF.Abs(back.Y), MathF.Abs(back.X));
            Vector2 a = at - side * 0.45f - back * 0.16f, c = at + side * 0.45f;
            b.Scenery($"booth.panel.{i + 1}", Well, new Vector3(MathF.Min(a.X, c.X), Bottom + 0.9f, MathF.Min(a.Y, c.Y)), new Vector3(MathF.Max(a.X, c.X), Bottom + 1.7f, MathF.Max(a.Y, c.Y)), "console", 0.9f);
            b.Scenery($"booth.panel.{i + 1}.lamp", Well, new Vector3(at.X - 0.12f - MathF.Abs(back.Y) * 0.2f, Bottom + 1.78f, at.Y - 0.12f - MathF.Abs(back.X) * 0.2f), new Vector3(at.X + 0.12f + MathF.Abs(back.Y) * 0.2f, Bottom + 1.86f, at.Y + 0.12f + MathF.Abs(back.X) * 0.2f), "lamp_red_glow", 0.4f);
        }
    }

    /// <summary>The middle of each blast door's panel on the well's wall, in plan.</summary>
    private static readonly Vector2[] Panels = [new(In, 9.3f), new(-9.3f, In), new(-In, -4.1f)];

    private static void FurnishTurn(Func<string, RoomFitter> fit)
    {
        // What SURFACE's doors open onto: rock and concrete, and then all at once this.
        fit(Lock).Hang(LevelBuilder.North, 23f, 6f, 0f, 2f, "coat_rail", 2f).Hang(LevelBuilder.South, 21f, 3f, 0.6f, 2.2f, "poster_haven", 1.6f).Solid(19f, -9.4f, 21.4f, -8.4f, 0.9f, "crate_metal").Solid(24f, -15.6f, 26.4f, -14.8f, 1f, "crate_metal")
            .Lamp(WorkLamp, 10f, (20.5f, -12f), (26f, -12f)).Beacon(23f, 3.5f, -8.3f);
        fit(Lobby).Solid(12.5f, -15.9f, 13.4f, -13f, 1.1f, "lab_panel", 1.2f).Show(12.5f, -15.9f, 13.4f, -13f, 1.1f, 1.14f, "wood_polished").Hang(LevelBuilder.West, -14.4f, 1.8f, 1.4f, 3.1f, "symbol_meridian").Plant(16.4f, -16.3f, 2f).Plant(12.6f, -8f, 2f)
            .Lamp(DayLamp, 10f, (14.5f, -14f), (14.5f, -9.4f)).Beacon(16.8f, 3f, -9f);
        fit(TerraceEast).Solid(16.3f, -5.6f, 16.9f, -2.6f, 0.5f, "wood_polished").Solid(12.6f, -3.6f, 13.6f, -2.4f, 1f, "lab_panel").Show(12.7f, -3.5f, 13.5f, -2.5f, 1f, 1.35f, "hedge").Hang(LevelBuilder.East, -0.6f, 1.4f, 0.8f, 2.4f, "poster_haven").Lamp(DayLamp, 10f, (14.5f, -4f));

        // One turn, one storey at a time.
        fit(CornerOne).Solid(15.7f, 12.3f, 16.8f, 13.4f, 1f, "lab_panel").Show(15.8f, 12.4f, 16.7f, 13.3f, 1f, 1.5f, "hedge").Hang(LevelBuilder.East, 15.4f, 1.6f, 0.9f, 2.5f, "painting_landscape").Lamp(DayLamp, 9f, (14.5f, 14.5f)).Beacon(16.8f, 3f, 14.5f);
        fit(TerraceSouthEnd).Solid(8f, 12.3f, 9.2f, 13.4f, 1f, "lab_panel").Show(8.1f, 12.4f, 9.1f, 13.3f, 1f, 1.5f, "hedge").Hang(LevelBuilder.South, 8.5f, 3f, 0.6f, 2.6f, "window_glow", 2f).Lamp(DayLamp, 9f, (8.5f, 14.5f));
        fit(TerraceSouth).Solid(0.4f, 16.2f, 3f, 16.8f, 0.5f, "wood_polished").Lamp(DayLamp, 9f, (1.8f, 14.5f)).Beacon(1.8f, 3f, 16.7f);
        fit(CornerTwo).Solid(-16.8f, 15.7f, -15.8f, 16.8f, 1f, "lab_panel").Show(-16.7f, 15.8f, -15.9f, 16.7f, 1f, 1.5f, "hedge").Hang(LevelBuilder.South, -12.6f, 0.9f, 0.9f, 2.4f, "poster_haven").Lamp(DayLamp, 9f, (-14.5f, 14.5f)).Beacon(-14.5f, 3f, 12.4f);
        fit(TerraceWestEnd).Solid(-16.8f, 7.6f, -16f, 10.4f, 0.5f, "wood_polished").Hang(LevelBuilder.West, 9f, 2.4f, 0.9f, 2.6f, "painting_landscape").Lamp(DayLamp, 9f, (-14.5f, 8.6f));
        fit(TerraceWest).Solid(-13.4f, 0.6f, -12.4f, 2.4f, 1f, "lab_panel").Show(-13.3f, 0.7f, -12.5f, 2.3f, 1f, 1.5f, "hedge").Hang(LevelBuilder.West, 2f, 4f, 0.6f, 2.6f, "window_glow", 2f).Lamp(DayLamp, 9f, (-14.5f, 1.8f));
        fit(CornerThree).Solid(-16.8f, -16.8f, -15.8f, -15.8f, 1f, "lab_panel").Show(-16.7f, -16.7f, -15.9f, -15.9f, 1f, 1.5f, "hedge").Lamp(DayLamp, 9f, (-14.5f, -14.5f)).Beacon(-14.5f, 3f, -12.4f);
        fit(TerraceNorth).Solid(-8.8f, -13.4f, -7.4f, -12.4f, 1f, "lab_panel").Show(-8.7f, -13.3f, -7.5f, -12.5f, 1f, 1.5f, "hedge").Hang(LevelBuilder.North, -7.5f, 5f, 0.6f, 2.6f, "window_glow", 2f).Lamp(DayLamp, 9f, (-7.5f, -14.5f));
        fit(TerraceNorthEnd).Hang(LevelBuilder.North, -0.8f, 1.6f, 0.9f, 2.5f, "painting_portrait").Lamp(DayLamp, 9f, (-0.8f, -14.5f)).Beacon(-0.8f, 3f, -12.3f);
        fit(CornerFour).Solid(15.9f, -16.8f, 16.8f, -15.8f, 1f, "lab_panel").Show(16f, -16.7f, 16.7f, -15.9f, 1f, 1.5f, "hedge").Lamp(DayLamp, 9f, (14.5f, -14.5f)).Beacon(16.8f, 3f, -13f);
        fit(Foot).Hang(LevelBuilder.East, -9.7f, 2f, 0.7f, 2.7f, "symbol_meridian").Lamp(DayLamp, 8f, (14.5f, -9.7f));
    }

    /// <summary>The first storey: where they were to work and to eat.</summary>
    private static void FurnishFirst(Func<string, RoomFitter> fit)
    {
        fit(HallOne).Solid(15.3f, 21.6f, 16.4f, 23.4f, 1f, "lab_panel").Show(15.4f, 21.7f, 16.3f, 23.3f, 1f, 1.5f, "hedge").Solid(12.6f, 32.6f, 13.7f, 34.4f, 1f, "lab_panel").Show(12.7f, 32.7f, 13.6f, 34.3f, 1f, 1.5f, "hedge").Solid(15.2f, 38f, 16.4f, 39f, 1.1f, "crate_metal")
            .Hang(LevelBuilder.West, 22f, 2.4f, 0.8f, 2.4f, "painting_landscape").Hang(LevelBuilder.East, 36.6f, 1.2f, 0.9f, 2.4f, "poster_haven").Lamp(DayLamp, 9f, (14.5f, 21f), (14.5f, 28f), (14.5f, 35f), (14.5f, 42f)).Beacon(14.5f, 3.1f, 31.5f);
        RoomFitter offices = fit(Offices);
        foreach ((float x, float z) in ((float, float)[])[(4.4f, 21.6f), (8f, 21.6f), (4.4f, 25.6f), (8f, 25.6f)])
        {
            offices.Solid(x, z, x + 1.9f, z + 0.9f, 0.78f, "lab_panel").Show(x + 0.3f, z + 0.2f, x + 0.8f, z + 0.6f, 0.78f, 1.2f, "monitors", 0.5f).Show(x + 1.1f, z + 0.2f, x + 1.6f, z + 0.6f, 0.78f, 0.8f, "papers_loose", 0.5f).Chair(x + 0.9f, z + 1.4f, LevelBuilder.South, "cloth_slate");
        }

        offices.Hang(LevelBuilder.West, 24.5f, 5f, 0.9f, 2.7f, "map_routes", 2.5f).Hang(LevelBuilder.North, 7.5f, 4f, 0f, 2f, "filing_cabinet", 1f).Lamp(DayLamp, 9f, (5.5f, 24.5f), (9.8f, 24.5f));
        RoomFitter mess = fit(Mess);
        foreach (float z in (float[])[25.6f, 31.2f])
        {
            mess.Table(18.6f, z, 23.2f, z + 1.1f, "place_setting");
            foreach (float x in (float[])[19.4f, 20.9f, 22.4f])
            {
                mess.Chair(x, z - 0.5f, LevelBuilder.North).Chair(x, z + 1.6f, LevelBuilder.South);
            }
        }

        mess.Solid(23.6f, 27.6f, 24.9f, 30.4f, 1f, "wood_polished").Hang(LevelBuilder.East, 29f, 5f, 0.5f, 2.6f, "window_day_glow", 2f).Hang(LevelBuilder.North, 21f, 2f, 0.8f, 2.4f, "painting_still").Lamp(WarmLamp, 9f, (19.5f, 29f), (23f, 29f));
        fit(StubOne).Solid(6.2f, 40.7f, 7.6f, 41.5f, 1.2f, "crate_metal").Hang(LevelBuilder.South, 9f, 5f, 2.2f, 2.9f, "pipes", 0.7f).Hang(LevelBuilder.North, 10f, 1.2f, 1.2f, 2.2f, "sign_danger").Lamp(WorkLamp, 8f, (9f, 42.5f)).Beacon(9f, 3f, 44.2f);
    }

    /// <summary>The second: what they were to eat, and where they were to sleep.</summary>
    private static void FurnishSecond(Func<string, RoomFitter> fit)
    {
        fit(HallTwo).Solid(-29f, 12.7f, -27.2f, 13.8f, 1f, "lab_panel").Show(-28.9f, 12.8f, -27.3f, 13.7f, 1f, 1.5f, "hedge").Solid(-38.8f, 15.2f, -37f, 16.3f, 1f, "lab_panel").Show(-38.7f, 15.3f, -37.1f, 16.2f, 1f, 1.5f, "hedge").Solid(-42.4f, 12.7f, -41.2f, 13.8f, 1.1f, "crate_metal").Solid(-21f, 15.4f, -19.4f, 16.3f, 0.5f, "wood_polished")
            .Hang(LevelBuilder.North, -36f, 2.4f, 0.8f, 2.4f, "painting_landscape").Hang(LevelBuilder.South, -29f, 6f, 0.6f, 2.6f, "glass", 2f).Lamp(DayLamp, 9f, (-20f, 14.5f), (-27f, 14.5f), (-34f, 14.5f), (-41f, 14.5f)).Beacon(-31f, 3.1f, 14.5f);
        RoomFitter garden = fit(Garden);
        foreach (float x in (float[])[-37.2f, -31.8f, -28.2f])
        {
            // Trays under lamps, two high, with a way between.
            garden.Solid(x, 18.8f, x + 1.4f, 24f, 0.9f, "metal_panel").Show(x, 18.8f, x + 1.4f, 24f, 0.9f, 1.35f, "seedlings", 0.9f).Show(x + 0.1f, 18.8f, x + 1.3f, 24f, 2.1f, 2.18f, "lamp_white_glow", 1.2f);
        }

        garden.Show(-37.9f, 24.6f, -24.1f, 24.9f, 0f, 2.6f, "hedge", 2f).Lamp(new Vector3(0.95f, 0.75f, 1.15f), 9f, (-34.6f, 21.4f), (-29.4f, 21.4f), (-25.6f, 21.4f));
        fit(ResidenceHigh).Rug(-30.5f, 7.6f, -23.5f, 11f).Sofa(-30.4f, 6f, -28.2f, 6.9f, true, "cloth_slate").Table(-30f, 8.4f, -28.4f, 9.4f, "papers_loose", "wood_polished", 0.45f).Solid(-31.9f, 9.4f, -31.3f, 11.8f, 2f, "bookshelf", 1f).Solid(-23.4f, 5.7f, -20.2f, 6.3f, 1.1f, "wood_polished").Solid(-21.6f, 8.2f, -20.4f, 10.4f, 0.6f, "blanket", 1.2f)
            .Plant(-31.4f, 6.1f, 2f).Hang(LevelBuilder.East, 9.3f, 1.6f, 1f, 2.4f, "painting_portrait").Hang(LevelBuilder.West, 7.8f, 2f, 0.8f, 2.6f, "window_sea_glow").Lamp(WarmLamp, 9f, (-28.6f, 8.8f), (-23f, 8.8f)).Beacon(-25.5f, 3f, 11.9f);
        fit(ResidenceLow).Rug(-30.6f, -11f, -23.4f, -7f).Solid(-31.8f, -11.6f, -29.8f, -9.4f, 0.6f, "blanket", 1.2f).Solid(-23f, -11.9f, -20.4f, -11.2f, 2f, "wine_rack", 1f).Table(-22.8f, -8.4f, -21f, -6.8f, "place_setting").Solid(-30.4f, -6f, -28.6f, -5.3f, 1.1f, "wood_polished")
            .Hang(LevelBuilder.West, -7f, 2f, 0.8f, 2.6f, "window_sea_glow").Hang(LevelBuilder.East, -9.4f, 1.6f, 1f, 2.4f, "painting_landscape").Lamp(WarmLamp, 9f, (-28.6f, -8.6f), (-23f, -8.6f)).Beacon(-31.7f, 3f, -8.6f);
        fit(StubTwo).Solid(-46.8f, 6.2f, -46f, 7.8f, 1.2f, "crate_metal").Hang(LevelBuilder.West, 9f, 5f, 2.2f, 2.9f, "pipes", 0.7f).Hang(LevelBuilder.East, 10f, 1.2f, 1.2f, 2.2f, "sign_danger").Lamp(WorkLamp, 8f, (-45f, 9f)).Beacon(-43.3f, 3f, 9f);
    }

    /// <summary>The third: what kept the other two alive, and what was to be kept out.</summary>
    private static void FurnishThird(Func<string, RoomFitter> fit)
    {
        fit(HallThree).Solid(-16.4f, -24f, -15.2f, -22.4f, 1.2f, "crate_metal").Solid(-13.7f, -35.6f, -12.6f, -33.8f, 1.2f, "crate_metal").Solid(-16.4f, -40.4f, -15.3f, -38.8f, 1.2f, "crate_metal")
            .Hang(LevelBuilder.West, -36f, 9f, 2.3f, 2.9f, "pipes", 0.6f).Hang(LevelBuilder.East, -30f, 5f, 2.3f, 2.9f, "pipes", 0.6f).Lamp(WorkLamp, 9f, (-14.5f, -21f), (-14.5f, -28f), (-14.5f, -35f), (-14.5f, -42f)).Beacon(-14.5f, 3f, -32f);
        fit(Plant).Solid(-26f, -31f, -22.6f, -28.6f, 2.4f, "reactor_pump", 2.4f).Solid(-26f, -26.4f, -22.6f, -24f, 2.4f, "reactor_pump", 2.4f).Solid(-20.4f, -24.4f, -18f, -23f, 1.1f, "crate_metal").Solid(-20.6f, -32.8f, -19f, -31.8f, 1.6f, "boiler_grey")
            .Hang(LevelBuilder.West, -27.5f, 9f, 2.8f, 4f, "pipes", 1.2f).Hang(LevelBuilder.North, -21f, 3f, 0.8f, 2.2f, "pump_gauges", 1.4f).Lamp(WorkLamp, 9f, (-24.3f, -27.5f), (-19.4f, -27.5f));
        fit(Laboratory).Bench(-10.8f, -30.2f, -7.6f, -29.1f).Bench(-10.8f, -27.6f, -7.6f, -26.5f).Bench(-6.4f, -24.4f, -4.4f, -23.2f).Solid(-10f, -21.8f, -7f, -21.1f, 2f, "cold_case", 1f).Solid(-4.7f, -30f, -4.1f, -26.4f, 2.1f, "server_rack", 1f).Hang(LevelBuilder.North, -8f, 5f, 0.9f, 2.7f, "armoured_glass", 1.8f).Lamp(ColdLamp, 9f, (-9.6f, -27.8f), (-6f, -24f));
        fit(StubThree).Solid(-7.6f, -46.8f, -6.2f, -46f, 1.2f, "crate_metal").Hang(LevelBuilder.North, -10f, 3f, 2.2f, 2.9f, "pipes", 0.7f).Hang(LevelBuilder.South, -9f, 1.2f, 1.2f, 2.2f, "sign_danger").Lamp(WorkLamp, 8f, (-9f, -45f)).Beacon(-9f, 3f, -46.8f);
    }

    /// <summary>The ways back in, a storey lower each: bare, and lit red.</summary>
    private static void FurnishBacks(Func<string, RoomFitter> fit)
    {
        fit(BackOneA).Solid(-10.6f, 39.6f, -9f, 40.6f, 1.2f, "crate_metal").Hang(LevelBuilder.South, -11f, 9f, 2f, 2.7f, "pipes", 0.7f).Lamp(RedLamp, 8f, (-8f, 40.9f), (-14f, 40.9f));
        fit(BackOneB).Solid(-16.3f, 32f, -15.2f, 33.4f, 1.2f, "crate_metal").Solid(-13.7f, 24f, -12.7f, 25.6f, 1.2f, "crate_metal").Hang(LevelBuilder.West, 26f, 9f, 2f, 2.7f, "pipes", 0.7f).Lamp(WorkLamp, 9f, (-14.5f, 35f), (-14.5f, 28f), (-14.5f, 21f));
        fit(BackTwoA).Solid(-38.9f, -9.4f, -37.8f, -8f, 1.2f, "crate_metal").Hang(LevelBuilder.West, -10f, 9f, 2f, 2.7f, "pipes", 0.7f).Lamp(RedLamp, 8f, (-37.3f, -6f), (-37.3f, -13f));
        fit(BackTwoB).Solid(-31f, -16.3f, -29.6f, -15.2f, 1.2f, "crate_metal").Solid(-23f, -13.8f, -21.6f, -12.7f, 1.2f, "crate_metal").Hang(LevelBuilder.North, -25f, 9f, 2f, 2.7f, "pipes", 0.7f).Lamp(WorkLamp, 9f, (-33f, -14.5f), (-26f, -14.5f), (-20f, -14.5f)).Beacon(-28f, 2.7f, -14.5f);
        fit(TunnelTop).Lamp(RedLamp, 7f, (7.4f, -49.2f));
        fit(TunnelFoot).Hang(LevelBuilder.South, 6f, 5f, 2f, 2.7f, "pipes", 0.7f).Lamp(RedLamp, 8f, (6f, -35.5f));
        fit(BackThreeA).Solid(11f, -36.9f, 12.4f, -36f, 1.2f, "crate_metal").Lamp(RedLamp, 8f, (13f, -35.5f));
        fit(BackThreeB).Solid(15.3f, -28f, 16.3f, -26.6f, 1.2f, "crate_metal").Hang(LevelBuilder.West, -26f, 9f, 2f, 2.7f, "pipes", 0.7f).Lamp(WorkLamp, 9f, (14.5f, -30f), (14.5f, -22f));
    }

    /// <summary>The ground outside: drifts, crates and a tanker to come at a plane from behind, and lamps down the runway.</summary>
    private static void FurnishField(LevelBuilder b, Func<string, RoomFitter> fit)
    {
        RoomFitter apron = fit(Apron);
        apron.Solid(36f, -2f, 42f, 0.4f, 2.6f, "container_blue", 2.6f).Solid(35f, -26f, 41f, -23.6f, 2.6f, "container_rust", 2.6f).Solid(46f, -21f, 48f, -19.2f, 1.3f, "crate_metal").Solid(45f, -5f, 47f, -3.2f, 1.3f, "crate_metal")
            .Solid(52f, -26f, 55f, -24.6f, 1.4f, "crate_metal").Solid(51f, 1f, 54f, 2.4f, 1.4f, "crate_metal").Solid(38f, -14f, 39.4f, -12.6f, 1.2f, "crate_metal").Solid(56f, 8f, 63f, 10.6f, 2.4f, "fuel_tank", 2.4f).Solid(57f, -36f, 64f, -33.4f, 2.4f, "fuel_tank", 2.4f)
            .Show(29.3f, -52f, 29.7f, 28f, 6f, 9.4f, "snow_fresh", 4f).Glow(31f, 4.4f, -12f, WorkLamp, 20f).Glow(48f, 4f, -30f, ColdLamp, 24f).Glow(48f, 4f, 6f, ColdLamp, 24f).Glow(72f, 3.6f, PlaneZ, RedLamp, 9f).Glow(66f, 3.4f, PlaneZ, WorkLamp, 14f);
        foreach (float z in (float[])[-30f, 6f])
        {
            // A mast of floodlights each side of the way to the plane.
            apron.Solid(47.8f, z - 0.2f, 48.2f, z + 0.2f, 8f, "gun_steel").Show(47.3f, z - 0.7f, 48.7f, z + 0.7f, 7.4f, 8.1f, "lamp_white_glow", 0.7f);
        }

        int count = 0;
        for (float x = 96f; x < ApronEast + RunwayLengths * RunwayLong - 10f; x += 24f)
        {
            string room = $"runway.{(int)((x - ApronEast) / RunwayLong) + 1}";
            count++;
            b.Scenery($"runway.line.{count}", room, new Vector3(x, 0.01f, PlaneZ - 0.3f), new Vector3(x + 9f, 0.02f, PlaneZ + 0.3f), "runway_paint", 2f);
            foreach (float z in (float[])[PlaneZ - 14f, PlaneZ + 14f])
            {
                b.Scenery($"runway.lamp.{count}.{(z < PlaneZ ? "n" : "s")}", room, new Vector3(x - 0.12f, 0f, z - 0.12f), new Vector3(x + 0.12f, 0.4f, z + 0.12f), "lamp_glow", 0.4f);
            }
        }
    }
}
