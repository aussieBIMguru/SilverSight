using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The hall, after Gavin's photograph of the real one: a gold wall that narrows as it rises with a round emblem on
// it, slatted timber leaning in on either side with two bands of dark glass let into it, a screen each side of
// the gold, a dark marble rostrum, rows of pale desks with green tops, and a dome ringed with small lamps.
public static partial class Chambers
{
    /// <summary>The hall's two rooms: its floor, and the stage at its north end.</summary>
    public const string Hall = "hall", Stage = "hall.stage";

    /// <summary>The two rooms behind the stage that the hostages run to.</summary>
    public const string BackstageWest = "backstage.w", BackstageEast = "backstage.e";

    /// <summary>The two screens, west and east; as the player comes up the hall the west one is on the left.</summary>
    public const string LeftScreen = "screen.w", RightScreen = "screen.e";

    /// <summary>The lamp that is each screen's own light on the stage.</summary>
    public const string LeftGlow = "screen.w.light", RightGlow = "screen.e.light";

    /// <summary>The first row of desks and how far it is to the next, along Z; and how many there are.</summary>
    public const float FirstRow = 12.4f, RowPitch = 2.4f;

    /// <inheritdoc cref="FirstRow"/>
    public const int Rows = 8;

    /// <summary>The four blocks of desks in each row, by X, with an aisle between each and the next.</summary>
    public static readonly (float X0, float X1)[] Blocks = [(-16f, -9.8f), (-8.2f, -1.2f), (1.2f, 8.2f), (9.8f, 16f)];

    /// <summary>Where the stage stops and the floor starts.</summary>
    public const float StageEdge = 5.5f;

    private const float NarrowHalf = 11f, WideHalf = 19f, WideFrom = 16f, HallSouth = 34f, DomeX = 0f, DomeZ = 18.5f, DomeWide = 10f, DomeInner = 5.6f;

    /// <summary>Half the hall's width at a distance down it.</summary>
    private static float HalfAt(float z) => z >= WideFrom ? WideHalf : NarrowHalf + (WideHalf - NarrowHalf) * z / WideFrom;

    private static void BuildHall(LevelBuilder b)
    {
        float edge = HalfAt(StageEdge);
        RoomLook stage = new("maple_pale", "carpet_sea", "ceiling_plaster"), floor = new("cloth_teal", "carpet_sea", "roof_felt");
        b.Room(new RoomDef
        {
            Id = Stage, Outline = [new(-NarrowHalf, 0f), new(NarrowHalf, 0f), new(edge, StageEdge), new(-edge, StageEdge)], FloorY = StageY, CeilingY = StageTop, Look = stage,
        });
        b.Room(new RoomDef
        {
            Id = Hall, Outline = [new(-edge, StageEdge), new(edge, StageEdge), new(WideHalf, WideFrom), new(WideHalf, HallSouth), new(-WideHalf, HallSouth), new(-WideHalf, WideFrom)], FloorY = GroundY, CeilingY = HallTop, Look = floor,
        });
        b.Change(Stage, Lit(0.24f, 2f));
        b.Change(Hall, room => Lit(0.24f, 2f)(room) with { RailTexture = "maple_pale", RailHeight = 0.95f });
        b.Link(Stage, Hall);
        b.Box(BackstageWest, -11f, -5f, -4f, -0.4f, StageY, StageY + 3f, Office, Lit(0.24f));
        b.Box(BackstageEast, 4f, -5f, 11f, -0.4f, StageY, StageY + 3f, Office, Lit(0.24f));

        // The great doors: at the back from the foyer, and one from each side passage by the last row.
        b.Doorway(Foyer, Hall, new Vector2(0f, 34.2f), 2.6f, 3f, GreatFrame, Great);
        b.Doorway(WestPassage, Hall, new Vector2(-19.2f, 32.2f), 2.6f, 3f, GreatFrame, Great);
        b.Doorway(EastPassage, Hall, new Vector2(19.2f, 32.2f), 2.6f, 3f, GreatFrame, Great);

        // Off the stage, locked until the hostages run for them.
        b.Doorway(Stage, BackstageWest, new Vector2(-9f, -0.2f), 1.8f, 2.4f, Office, Plain with { Locked = true });
        b.Doorway(Stage, BackstageEast, new Vector2(9f, -0.2f), 1.8f, 2.4f, Office, Plain with { Locked = true });
        Lamps(b, BackstageWest, [-7.5f], [-2.6f], StageY + 2.95f, Strip, 7f);
        Lamps(b, BackstageEast, [7.5f], [-2.6f], StageY + 2.95f, Strip, 7f);

        // Over the edge of the galleries, and through the broadcasters' window: seen and shot through, not climbed.
        b.Link(WestWing, Hall, fence: true);
        b.Link(EastWing, Hall, fence: true);
        b.Link(Booth, Hall, fence: true, head: UpperY + 2.6f);

        // Four big lamps in the dome, one on the gold, and the screens' own light, which is on the broadcasters' supply.
        int lamp = 0;
        foreach ((float x, float z) in (ReadOnlySpan<(float, float)>)[(-5f, 14f), (5f, 14f), (-5f, 23.5f), (5f, 23.5f)])
        {
            b.BareLamp($"hall.lamp{++lamp}", Hall, new Vector3(x, 10f, z), new Vector3(1.05f, 0.97f, 0.8f), 25f);
        }

        b.BareLamp("stage.gold", Stage, new Vector3(0f, 8.5f, 4.6f), new Vector3(1.1f, 0.9f, 0.55f), 13f);
        b.BareLamp(LeftGlow, Stage, new Vector3(-6.6f, 6.4f, 4.6f), new Vector3(1.35f, 1.75f, 2.5f), 15f);
        b.BareLamp(RightGlow, Stage, new Vector3(6.6f, 6.4f, 4.6f), new Vector3(1.35f, 1.75f, 2.5f), 15f);
        BuildFrontWall(b);
        BuildSideWalls(b);
        BuildDome(b);
    }

    private static void BuildFrontWall(LevelBuilder b)
    {
        // The gold: broad at the foot, narrower at the head, with the emblem in the middle of it.
        const float top = StageTop - 0.02f;
        Vector3 out1 = Vector3.UnitZ;
        b.Panel(new PanelDef("gold", Stage, [new(-3.6f, top, 0.06f), new(-4.8f, StageY, 0.06f), new(4.8f, StageY, 0.06f), new(3.6f, top, 0.06f)], out1, "gold_leaf", 3f));
        b.Panel(new PanelDef("emblem", Stage, Circle(new Vector3(0f, 7.1f, 0.1f), 1.8f, 24, Vector3.UnitX, Vector3.UnitY), out1, "emblem_council", 3.62f) { Centred = true });
        foreach (int side in (int[])[-1, 1])
        {
            // Slats from the gold's edge to the corner, leaning out over the stage as they rise, on a blue wall's height of nothing.
            const float foot = 3f, lean = 1.1f;
            string name = side < 0 ? "w" : "e";
            Vector3 innerTop = new(side * 3.6f, top, lean), innerFoot = new(side * 4.5f, foot, 0.14f), outerTop = new(side * (HalfAt(lean) - 0.12f), top, lean), outerFoot = new(side * NarrowHalf, foot, 0.14f);
            b.Panel(new PanelDef($"front.{name}", Stage, [innerTop, innerFoot, outerFoot, outerTop], out1, "slat_timber", 3.2f));
            b.Panel(new PanelDef($"front.{name}.edge", Stage, [new(side * 3.6f, top, 0.07f), new(side * 4.5f, foot, 0.07f), innerFoot, innerTop], new Vector3(-side, 0f, 0f), "maple_pale", 2f));
            b.Panel(new PanelDef($"front.{name}.under", Stage, [new(side * 4.5f, foot, 0.05f), new(side * NarrowHalf, foot, 0.05f), outerFoot, innerFoot], -Vector3.UnitY, "maple_pale", 2f));
        }
    }

    private static void BuildSideWalls(LevelBuilder b)
    {
        foreach (int side in (int[])[-1, 1])
        {
            string name = side < 0 ? "w" : "e";
            Leaning(b, $"side.{name}.1", Stage, side, 0f, StageEdge);
            Leaning(b, $"side.{name}.2", Hall, side, StageEdge, WideFrom);

            // Where the slats stop, a great pale fin standing across the hall and leaning with them.
            const float top = 12.3f;
            Vector3 facing = Vector3.UnitZ;
            b.Panel(new PanelDef($"fin.{name}", Hall, [new(side * 16.1f, top, WideFrom), new(side * 18.3f, 0f, WideFrom), new(side * 18.98f, 0f, WideFrom), new(side * 18.98f, top, WideFrom)], facing, "maple_pale", 2f));

            // Beyond it, slats over the gallery's opening.
            b.Panel(new PanelDef($"over.{name}", Hall, [new(side * 18.96f, top, WideFrom), new(side * 18.96f, 10f, WideFrom), new(side * 18.96f, 10f, HallSouth), new(side * 18.96f, top, HallSouth)], new Vector3(-side, 0f, 0f), "slat_timber", 3.2f));
        }

        // Slats over the side doors too, up to where those over the wings begin.
        foreach (int side in (int[])[-1, 1])
        {
            float x = side * 18.96f;
            b.Panel(new PanelDef($"end.{(side < 0 ? "w" : "e")}", Hall, [new(x, 10f, WingSouth), new(x, UpperY, WingSouth), new(x, UpperY, HallSouth), new(x, 10f, HallSouth)], new Vector3(-side, 0f, 0f), "slat_timber", 3.2f));
        }

        // The back wall over and either side of the broadcasters' window.
        b.Panel(new PanelDef("back.over", Hall, [new(-18.96f, 12.3f, 33.96f), new(-18.96f, UpperY + 2.6f, 33.96f), new(18.96f, UpperY + 2.6f, 33.96f), new(18.96f, 12.3f, 33.96f)], -Vector3.UnitZ, "slat_timber", 3.2f));
        foreach (int side in (int[])[-1, 1])
        {
            float near = side < 0 ? BoothX0 : BoothX1;
            b.Panel(new PanelDef($"back.{(side < 0 ? "w" : "e")}", Hall, [new(near, UpperY + 2.6f, 33.96f), new(near, UpperY, 33.96f), new(side * 18.96f, UpperY, 33.96f), new(side * 18.96f, UpperY + 2.6f, 33.96f)], -Vector3.UnitZ, "slat_timber", 3.2f));
        }
    }

    /// <summary>One stretch of slatted wall on the slant between the stage and the hall's full width, leaning in as it rises, with two bands of the interpreters' glass.</summary>
    private static void Leaning(LevelBuilder b, string id, string room, int side, float z0, float z1)
    {
        const float foot = 3f, top = 12.3f, lean = 2.1f;
        Vector2 inward = Vector2.Normalize(new Vector2(-side * WideFrom, WideHalf - NarrowHalf));

        // A point on the leaning face: so far down the hall, so high, and so far proud of the slats.
        Vector3 At(float z, float y, float proud)
        {
            // Measured back along the wall, so that leaning out moves it across the hall and never on into the next room.
            float away = 0.08f + lean * (y - foot) / (top - foot) + proud, along = z - inward.Y * away;
            return new Vector3(side * (NarrowHalf + (WideHalf - NarrowHalf) * along / WideFrom) + inward.X * away, y, z);
        }

        Vector3 facing = new(inward.X, 0f, inward.Y);
        PanelDef Face(string name, float low, float high, float proud, string texture, float metres) =>
            new($"{id}.{name}", room, [At(z0, high, proud), At(z0, low, proud), At(z1, low, proud), At(z1, high, proud)], facing, texture, metres);
        b.Panel(Face("slats", foot, top, 0f, "slat_timber", 3.2f));
        b.Panel(Face("glass.1", 3.6f, 4.8f, 0.05f, "booth_glass", 1.2f));
        b.Panel(Face("glass.2", 5.9f, 7.1f, 0.05f, "booth_glass", 1.2f));
        Vector3 Low(float z) => new(side * HalfAt(z) + inward.X * 0.02f, foot, z);
        b.Panel(new PanelDef($"{id}.under", room, [Low(z0), Low(z1), At(z1, foot, 0f), At(z0, foot, 0f)], -Vector3.UnitY, "maple_pale", 2f));
    }

    private static void BuildDome(LevelBuilder b)
    {
        // The false ceiling: pale plaster from the walls to a great round opening, a shallow cone up from its lip,
        // and a dark disc at the top of that where the lamps hang.
        const float lip = 12.3f, crown = 14.6f;
        float edge = HalfAt(StageEdge);
        Vector2 middle = new(DomeX, DomeZ);
        Vector2[] outline = [new(-edge, StageEdge), new(edge, StageEdge), new(WideHalf, WideFrom), new(WideHalf, HallSouth), new(-WideHalf, HallSouth), new(-WideHalf, WideFrom)];
        List<float> turns = [.. Enumerable.Range(0, 24).Select(i => i * MathF.Tau / 24f)];
        turns.AddRange(outline.Select(corner => (MathF.Atan2(corner.Y - middle.Y, corner.X - middle.X) + MathF.Tau) % MathF.Tau));
        turns.Sort();
        turns.RemoveAll(turn => turns.Exists(other => other < turn && turn - other < 1e-3f));
        for (int i = 0; i < turns.Count; i++)
        {
            float from = turns[i], to = i + 1 < turns.Count ? turns[i + 1] : turns[0] + MathF.Tau;
            Vector2 a = new(MathF.Cos(from), MathF.Sin(from)), c = new(MathF.Cos(to), MathF.Sin(to));
            Vector3 P(Vector2 direction, float away, float y) => new(middle.X + direction.X * away, y, middle.Y + direction.Y * away);
            float farA = Reach(outline, middle, a) - 0.03f, farC = Reach(outline, middle, c) - 0.03f;
            b.Panel(new PanelDef($"dome.ring.{i}", Hall, [P(a, farA, lip), P(a, DomeWide, lip), P(c, DomeWide, lip), P(c, farC, lip)], -Vector3.UnitY, "ceiling_plaster", 4f));
            b.Panel(new PanelDef($"dome.cone.{i}", Hall, [P(a, DomeWide, lip), P(a, DomeInner, crown), P(c, DomeInner, crown), P(c, DomeWide, lip)], -Vector3.UnitY, "ceiling_plaster", 4f));
        }

        b.Panel(new PanelDef("dome.crown", Hall, Circle(new Vector3(DomeX, crown, DomeZ), DomeInner, 24, Vector3.UnitX, Vector3.UnitZ), -Vector3.UnitY, "gun_black", 2f));
        Ring("lip", DomeWide + 0.9f, lip - 0.03f, 36, 0.13f);
        Ring("lip.2", DomeWide + 2.2f, lip - 0.03f, 36, 0.13f);
        Ring("crown", DomeInner - 0.6f, crown - 0.03f, 20, 0.2f);
        Ring("crown.2", DomeInner - 2.4f, crown - 0.03f, 10, 0.24f);

        // Small round lamps in a ring. They are lit by the first of the dome's lamps, and go out with it.
        void Ring(string name, float away, float y, int count, float size)
        {
            for (int i = 0; i < count; i++)
            {
                float turn = (i + 0.5f) * MathF.Tau / count;
                Vector2 direction = new(MathF.Cos(turn), MathF.Sin(turn));
                if (away + 0.4f < Reach(outline, middle, direction))
                {
                    b.Panel(new PanelDef($"dome.{name}.{i}", Hall, Circle(new Vector3(middle.X + direction.X * away, y, middle.Y + direction.Y * away), size, 6, Vector3.UnitX, Vector3.UnitZ), -Vector3.UnitY, "lamp_white_glow", 1f) { GlowsWith = "hall.lamp1" });
                }
            }
        }
    }

    private static Vector3[] Circle(Vector3 centre, float radius, int points, Vector3 across, Vector3 up) =>
        [.. Enumerable.Range(0, points).Select(i => centre + across * (radius * MathF.Cos(i * MathF.Tau / points)) + up * (radius * MathF.Sin(i * MathF.Tau / points)))];

    /// <summary>How far it is from a point inside an outline to its edge, one way.</summary>
    private static float Reach(Vector2[] outline, Vector2 from, Vector2 direction)
    {
        float nearest = float.MaxValue;
        for (int i = 0; i < outline.Length; i++)
        {
            Vector2 a = outline[i], along = outline[(i + 1) % outline.Length] - a, to = a - from;
            float cross = direction.X * along.Y - direction.Y * along.X;
            if (MathF.Abs(cross) < 1e-6f)
            {
                continue;
            }

            float t = (to.X * along.Y - to.Y * along.X) / cross, u = (to.X * direction.Y - to.Y * direction.X) / cross;
            nearest = t > 0f && u is >= -1e-4f and <= 1.0001f ? MathF.Min(nearest, t) : nearest;
        }

        return nearest;
    }

    private static void FurnishHall(LevelBuilder b)
    {
        // The rostrum: a step up, the president's bench behind and the speaker's desk before it, all in dark marble.
        void Block(string id, string room, float x0, float z0, float x1, float z1, float bottom, float top, string texture, float metres) =>
            b.Prop(id, room, new Vector3(x0, bottom, z0), new Vector3(x1, top, z1), texture, metres);
        Block("rostrum.base", Stage, -3.6f, 0.3f, 3.6f, 2.3f, StageY, StageY + 0.9f, "marble_dark", 1.6f);
        Block("rostrum.bench", Stage, -2.6f, 1.5f, 2.6f, 2.1f, StageY + 0.9f, StageY + 1.75f, "marble_dark", 1.6f);
        foreach (float x in (float[])[-1.4f, 0f, 1.4f])
        {
            b.Scenery($"rostrum.chair.{x:0.0}", Stage, new Vector3(x - 0.35f, StageY + 0.9f, 0.6f), new Vector3(x + 0.35f, StageY + 2.3f, 0.78f), "uniform_black", 1f);
        }

        // Under each screen a black column of loudspeakers.
        foreach (int side in (int[])[-1, 1])
        {
            for (int i = 0; i < 4; i++)
            {
                float x = side * 5.5f, y = 2.2f + i * 1.0f;
                b.Scenery($"speaker.{(side < 0 ? "w" : "e")}.{i}", Stage, new Vector3(x - 0.7f, y, 0f), new Vector3(x + 0.7f, y + 0.92f, 0.55f + i * 0.08f), "gun_black", 1f);
            }
        }

        // What each screen hangs from.
        foreach (float x in (float[])[-ScreenX, ScreenX])
        {
            b.Scenery($"screen.arm.{(x < 0f ? "w" : "e")}", Stage, new Vector3(x - 0.3f, ScreenY - 0.3f, 0f), new Vector3(x + 0.3f, ScreenY + 0.3f, ScreenZ + 0.1f), "gun_black", 1f);
        }

        // The desks: a pale front as high as someone crouching, a green top with a place to each metre, a bench and its backs.
        for (int row = 0; row < Rows; row++)
        {
            float z = FirstRow + row * RowPitch;
            for (int block = 0; block < Blocks.Length; block++)
            {
                (float x0, float x1) = Blocks[block];
                string id = $"desk.{row}.{block}";
                Block(id, Hall, x0, z, x1, z + 0.55f, 0f, 0.95f, "maple_pale", 2f);
                b.Scenery(id + ".top", Hall, new Vector3(x0 + 0.03f, 0.95f, z + 0.06f), new Vector3(x1 - 0.03f, 0.965f, z + 0.52f), "desk_green", 1.1f);
                Block(id + ".bench", Hall, x0 + 0.2f, z + 0.88f, x1 - 0.2f, z + 1.3f, 0f, 0.42f, "cloth_sky", 1f);
                int seats = (int)((x1 - x0 - 0.4f) / 0.95f);
                float each = (x1 - x0 - 0.4f) / seats;
                for (int seat = 0; seat < seats; seat++)
                {
                    float at = x0 + 0.2f + each * (seat + 0.5f);
                    b.Scenery($"{id}.back.{seat}", Hall, new Vector3(at - 0.29f, 0.42f, z + 1.24f), new Vector3(at + 0.29f, 1.02f, z + 1.34f), (row + seat) % 5 == 0 ? "cloth_sky" : "cloth_grey", 1f);
                }
            }
        }

        // Pale desks along the front of the galleries' floor below them, as delegates' advisers have.
        foreach (int side in (int[])[-1, 1])
        {
            for (int i = 0; i < 6; i++)
            {
                float z = 18f + i * 2.1f;
                b.Scenery($"aside.{(side < 0 ? "w" : "e")}.{i}", Hall, new Vector3(side < 0 ? -19f : 18.45f, 0f, z), new Vector3(side < 0 ? -18.45f : 19f, 1.05f, z + 1.6f), "cloth_sky", 1f);
            }
        }
    }
}