using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// Inside the church on the square (Gavin, 24 Dec 2026: "maybe we first meet an agent in the church and
// sit down next to them to get a code word to give to the contact"). One room, the nave, set at the
// church's own angle: a door from the square, pews either side of an aisle, an altar under the tower,
// a few people at evening prayer, and Hask's own man in Vienna in a pew near the back with the seat on
// the aisle beside him left free. Sit there a moment and he gives you the word.
public static partial class Vienna
{
    /// <summary>The room inside the church.</summary>
    public const string Nave = "church.nave";

    /// <summary>The id of the man in the church, and of the seat beside him.</summary>
    public const string Agent = "agent", WordSeat = "church.pew.word";

    /// <summary>What you carry once he has spoken, what you carry once the contact has answered, and the paper the drop holds.</summary>
    public const string TheWord = "vienna.the_word", HisAnswer = "vienna.his_answer", DeadDrop = "vienna.dead_drop";

    /// <summary>How far the nave's walls are inside the church's outside, and how high its ceiling is.</summary>
    private const float NaveWall = 0.3f, NaveCeiling = 9f;

    /// <summary>Where the seat beside the agent is. Filled in as the church is built.</summary>
    public static Vector3 WordSeatAt { get; private set; }

    /// <summary>Where to stand in the aisle to take the seat beside the agent. Filled in as the church is built.</summary>
    public static Vector3 WordAisleAt { get; private set; }

    /// <summary>Where the church door is, on the square side of it.</summary>
    public static Vector2 ChurchDoor { get; private set; }

    private static void BuildChurch(Site s)
    {
        LevelBuilder b = s.Builder;
        (_, float cx, float cz, float width, float depth, float yaw, _, _) = Turned[3];
        (float sin, float cos) = MathF.SinCos(yaw * MathF.PI / 180f);
        Vector3 At(float x, float z, float y = 0f) => new(cx + x * cos + z * sin, y, cz - x * sin + z * cos);
        float halfW = width / 2f - NaveWall, halfD = depth / 2f - NaveWall;

        b.Turned(Nave, new Vector2(cx, cz), halfW * 2f, halfD * 2f, yaw, 0f, NaveCeiling, new RoomLook("wall_stone", "floor_tiles", "wood_dark"), room => room with
        {
            Ambient = new Vector3(0.17f, 0.14f, 0.115f), TextureMetres = 3f,
        });

        // The door, in the end wall that faces the square: a real one now, where a painted one was.
        Vector3 outside = At(0f, depth / 2f + 0.7f), door = At(0f, depth / 2f - NaveWall / 2f);
        string porch = s.Yard.At(outside.X, outside.Z);
        if (porch.Length == 0 || b.Doorway(porch, Nave, new Vector2(door.X, door.Z), 1.8f, 2.8f, Frame, Wooden).Count == 0)
        {
            s.Trouble.Add("The church has no door onto the square.");
        }

        ChurchDoor = new Vector2(outside.X, outside.Z);

        // A box in the nave, given in the church's own axes (x across, z along from its middle, towards the door).
        void Box(string id, float x0, float z0, float x1, float z1, float bottom, float top, string texture, float metres = 1.2f)
        {
            Vector3 middle = At((x0 + x1) / 2f, (z0 + z1) / 2f);
            float hx = MathF.Abs(x1 - x0) / 2f, hz = MathF.Abs(z1 - z0) / 2f;
            Vector3 min = new(middle.X - hx, bottom, middle.Z - hz), max = new(middle.X + hx, top, middle.Z + hz);

            // Everything in here is a prop, the things only looked at too: turned scenery is drawn with
            // the outdoors, and from inside a roofed room none of it showed (seen in the first stills).
            b.Prop($"church.in.{id}", Nave, min, max, texture, metres, yaw);
        }

        // Pews: eight rows either side of the aisle, each a bench with a back, facing the altar. The seat
        // on the aisle end of each is one you can take.
        float[] rows = [-5.2f, -3.6f, -2f, -0.4f, 1.2f, 2.8f, 4.4f, 6f];
        const float AisleHalf = 1f, PewEnd = 5.2f, SeatDepth = 0.5f;
        const int AgentRow = 5;
        for (int row = 0; row < rows.Length; row++)
        {
            foreach (float side in (float[])[-1f, 1f])
            {
                string id = $"pew.{row + 1}.{(side < 0f ? "w" : "e")}";
                float near = side * AisleHalf, far = side * PewEnd, z = rows[row];
                Box(id, MathF.Min(near, far), z, MathF.Max(near, far), z + SeatDepth, 0f, 0.45f, "joinery", 1.4f);
                Box(id + ".back", MathF.Min(near, far), z + SeatDepth, MathF.Max(near, far), z + SeatDepth + 0.1f, 0f, 0.95f, "joinery", 1.4f);
                Vector3 seat = At(side * (AisleHalf + 0.45f), z + SeatDepth / 2f);
                bool beside = row == AgentRow && side > 0f;
                if (beside)
                {
                    WordSeatAt = seat;
                    WordAisleAt = At(side * (AisleHalf - 0.5f), z + SeatDepth / 2f);
                    b.Seat(new SeatDef(WordSeat, Nave, seat, yaw)
                    {
                        Gives = TheWord,
                        GivesMessage = "HE DOES NOT LOOK ROUND. \"TELL HIM THE FERRY NO LONGER RUNS ON SUNDAYS.\"",
                    });
                }
                else
                {
                    b.Seat($"church.{id}", Nave, seat, yaw);
                }
            }
        }

        // Hask's man: second from the aisle, hat on his knee, looking at the altar.
        Vector3 agent = At(AisleHalf + 1.2f, rows[AgentRow] + SeatDepth / 2f);
        b.Seated(Agent, Nave, agent, yaw, "clerk");

        // A few at evening prayer, well away from him, and a woman lighting a candle.
        (string Id, float X, int Row, string Outfit)[] sitting =
        [
            ("church.s1", -3.2f, 1, "coat_woman"), ("church.s2", -2.5f, 1, "traveller"), ("church.s3", 3.6f, 2, "traveller_woman"), ("church.s4", -4.2f, 6, "traveller"),
        ];
        foreach ((string id, float x, int row, string outfit) in sitting)
        {
            b.Seated(id, Nave, At(x, rows[row] + SeatDepth / 2f), yaw, outfit);
        }

        Vector3 candles = At(-5.4f, 7.6f);
        b.Person("church.candles", Nave, candles, yaw + 90f, "coat_woman", FigureRole.Civilian, follows: false);

        // The east end: a step, the altar with its cloth and two candles, and a tall window behind it.
        Box("dais", -4f, -halfD, 4f, -7.3f, 0f, 0.12f, "wall_stone", 2f);
        Box("altar", -1.3f, -9.1f, 1.3f, -8.2f, 0.12f, 1.1f, "wall_stone", 1.2f);
        Box("altar.cloth", -1.4f, -9.15f, 1.4f, -8.15f, 1.1f, 1.14f, "cloth_white", 1f);
        foreach (float x in (float[])[-1f, 1f])
        {
            Box($"altar.candle.{(x < 0f ? "w" : "e")}", x - 0.05f, -8.7f, x + 0.05f, -8.6f, 1.14f, 1.6f, "wood_polished", 0.5f);
            Vector3 flame = At(x, -8.65f, 1.7f);
            b.BareLamp($"church.altar.flame.{(x < 0f ? "w" : "e")}", Nave, flame, new Vector3(1f, 0.7f, 0.35f), 6f);
        }

        Box("east.window", -1.4f, -halfD, 1.4f, -halfD + 0.05f, 2.4f, 8f, "church_window", 5.6f);
        Box("rail.w", -4f, -7.3f, -1.2f, -7.2f, 0f, 0.8f, "wood_dark", 1f);
        Box("rail.e", 1.2f, -7.3f, 4f, -7.2f, 0f, 0.8f, "wood_dark", 1f);

        // The side windows from inside, where they are outside; the pulpit; a confessional to stand behind;
        // the font by the door; a rack of candles; a runner up the aisle; a board of hymn numbers.
        foreach (float z in (float[])[-6.5f, -2.2f, 2.2f, 6.5f])
        {
            Box($"window.w.{z:0.0}", -halfW, z - 1f, -halfW + 0.04f, z + 1f, 2.6f, 8.6f, "church_window", 6f);
            Box($"window.e.{z:0.0}", halfW - 0.04f, z - 1f, halfW, z + 1f, 2.6f, 8.6f, "church_window", 6f);
        }

        Box("pulpit", 4.4f, -7f, 5.6f, -5.9f, 0f, 1.5f, "wood_dark", 1.4f);
        Box("confessional", halfW - 1.3f, 7.3f, halfW, halfD - 0.1f, 0f, 2.5f, "wood_dark", 2.5f);
        Box("font", -4.9f, 8f, -4f, 8.9f, 0f, 0.95f, "wall_stone", 1f);
        Box("candle.rack", -halfW, 7.2f, -halfW + 0.5f, 8.2f, 0f, 1f, "hull_rust", 1f);
        b.BareLamp("church.candle.rack.glow", Nave, At(-halfW + 0.3f, 7.7f, 1.15f), new Vector3(1f, 0.65f, 0.3f), 4f);
        Box("runner", -0.8f, -7.2f, 0.8f, halfD - 0.4f, 0.004f, 0.02f, "cloth_red", 1.6f);
        Box("hymn.board", halfW - 0.05f, -4.6f, halfW, -3.8f, 1.6f, 2.5f, "joinery", 0.9f);

        // Four lanterns hung on chains over the aisle, low enough to light the pews: enough to find a
        // seat by, and no more. (The first try had two lamps up at the ceiling and the nave was black.)
        foreach (float z in (float[])[-5.6f, -1.2f, 3.2f, 7.4f])
        {
            string id = $"lantern.{z:0.0}";
            Box(id + ".chain", -0.02f, z - 0.02f, 0.02f, z + 0.02f, 4.6f, NaveCeiling, "gun_black", 0.5f);
            Box(id, -0.18f, z - 0.18f, 0.18f, z + 0.18f, 4.2f, 4.6f, "window_glow", 0.4f);
            b.BareLamp($"church.{id}.light", Nave, At(0f, z, 4.1f), WarmLamp, 9.5f);
        }
    }
}
