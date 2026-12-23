using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The way over the tiles (layout A's fourth route). Each of the two turned blocks on the east side has a
// fire ladder up one face and down another: up from the alley and down into the wedge lane, then up from
// the lane and down into the street number 14 is in. A roof has a parapet on every edge but where a
// ladder comes over it, so the only ways off are the ladders and a fall that all but kills. The first is
// empty; a policeman is sent up onto the second, the one that looks down on number 14, with the second
// lot. Both ladders' feet are on beats.
public static partial class Vienna
{
    /// <summary>The roofs you can get onto: the two turned blocks on the east side, north then south.</summary>
    public static IReadOnlyList<string> Roofs { get; } = ["roof.east", "roof.square.east"];

    /// <summary>The height of a roof you can walk on: the top of the slab drawn over the block.</summary>
    public const float RoofWalkY = RoofTop + 0.3f;

    /// <summary>The pads the man sent up onto the second roof walks between, and where he comes out: its stair head.</summary>
    public static IReadOnlyList<string> RoofBeat { get; } = ["post.roof.1", "post.roof.2"];

    private const float ParapetHeight = 0.9f, ParapetThick = 0.3f, LadderGap = 0.9f;

    /// <summary>Where the foot of each fire ladder is, in the street: filled in as the roofs are built.</summary>
    public static IReadOnlyList<Vector2> LadderFeet => _ladderFeet;

    private static readonly List<Vector2> _ladderFeet = [];
    private static Vector3 _roofStart;

    private static void BuildRoofs(Site s)
    {
        LevelBuilder b = s.Builder;
        _ladderFeet.Clear();

        // (roof, the block it is on, [ladder: along the face, which face (0 north, 1 east, 2 south, 3 west) in the block's own axes]).
        (string Roof, int Block, (float Along, int Face)[] Ladders)[] roofs =
        [
            (Roofs[0], 0, [(4.5f, 3), (14.5f, 2)]),

            // This block is turned nearly a quarter: its own east face looks north and its west face south.
            (Roofs[1], 1, [(8f, 1), (4f, 3)]),
        ];
        foreach ((string roof, int block, (float Along, int Face)[] ladders) in roofs)
        {
            (_, float cx, float cz, float width, float depth, float yaw, _, _) = Turned[block];
            (float sin, float cos) = MathF.SinCos(yaw * MathF.PI / 180f);
            Vector2 Point(float x, float z) => new(cx + x * cos + z * sin, cz - x * sin + z * cos);
            float halfW = width / 2f, halfD = depth / 2f;

            b.Turned(roof, new Vector2(cx, cz), width, depth, yaw, RoofWalkY, RoofWalkY + 0.3f, new RoomLook("wall_stone", "roof_felt", "roof_felt"), room => room with
            {
                OpenSky = true, Ambient = Dusk, Fog = new FogDef(Haze, 20f, 110f), LightCell = 2f,
            });

            // A box on the roof, given in the block's own axes.
            void Box(string id, float x0, float z0, float x1, float z1, float h, string texture, float metres = 1.2f)
            {
                Vector2 middle = Point((x0 + x1) / 2f, (z0 + z1) / 2f);
                float hx = MathF.Abs(x1 - x0) / 2f, hz = MathF.Abs(z1 - z0) / 2f;
                b.Prop($"{roof}.{id}", roof, new Vector3(middle.X - hx, RoofWalkY, middle.Y - hz), new Vector3(middle.X + hx, RoofWalkY + h, middle.Y + hz), texture, metres, yaw);
            }

            for (int i = 0; i < ladders.Length; i++)
            {
                (float along, int face) = ladders[i];
                const float Out = 0.6f;
                (Vector2 a, Vector2 c, Vector2 foot) = face switch
                {
                    0 => (Point(along - 0.4f, -halfD), Point(along + 0.4f, -halfD), Point(along, -halfD - Out)),
                    1 => (Point(halfW, along - 0.4f), Point(halfW, along + 0.4f), Point(halfW + Out, along)),
                    2 => (Point(along - 0.4f, halfD), Point(along + 0.4f, halfD), Point(along, halfD + Out)),
                    _ => (Point(-halfW, along - 0.4f), Point(-halfW, along + 0.4f), Point(-halfW - Out, along)),
                };
                string ground = s.Yard.At(foot.X, foot.Y);
                if (ground.Length == 0)
                {
                    s.Trouble.Add($"The fire ladder {i + 1} of '{roof}' at ({foot.X:0.0}, {foot.Y:0.0}) has no street at its foot.");
                    continue;
                }

                _ladderFeet.Add(foot);
                b.Link(ground, roof);
                b.Ladder($"{roof}.ladder.{i + 1}", ground, a, c, 0f, RoofWalkY, "ladder");
            }

            // The parapet: along the two edges no ladder comes over. The other two are open: the ground
            // beside them is the street the ladder stands in, and the way down that is not the ladder is a fall.
            for (int face = 0; face < 4; face++)
            {
                if (ladders.Any(ladder => ladder.Face == face))
                {
                    continue;
                }

                bool alongX = face is 0 or 2;
                float half = alongX ? halfW : halfD, edge = (face is 0 or 3 ? -1f : 1f) * ((alongX ? halfD : halfW) - ParapetThick / 2f - 0.02f);
                List<float> cuts = [-half + 0.05f];
                foreach ((float along, int at) in ladders)
                {
                    if (at == face)
                    {
                        cuts.Add(along - LadderGap);
                        cuts.Add(along + LadderGap);
                    }
                }

                cuts.Add(half - 0.05f);
                for (int piece = 0; piece + 1 < cuts.Count; piece += 2)
                {
                    float from = cuts[piece], to = cuts[piece + 1];
                    if (alongX)
                    {
                        Box($"parapet.{face}.{piece / 2}", from, edge - ParapetThick / 2f, to, edge + ParapetThick / 2f, ParapetHeight, "wall_stone", 1.5f);
                    }
                    else
                    {
                        Box($"parapet.{face}.{piece / 2}", edge - ParapetThick / 2f, from, edge + ParapetThick / 2f, to, ParapetHeight, "wall_stone", 1.5f);
                    }
                }
            }

            // Chimney stacks to keep behind, a water tank, a skylight with the lamp on under it.
            (float X, float Z)[] stacks = [(-halfW * 0.7f, -halfD * 0.45f), (-halfW * 0.35f, halfD * 0.4f), (0f, -halfD * 0.5f), (halfW * 0.3f, halfD * 0.35f), (halfW * 0.65f, -halfD * 0.4f), (halfW * 0.75f, halfD * 0.5f)];
            for (int i = 0; i < stacks.Length; i++)
            {
                (float x, float z) = stacks[i];
                Box($"chimney.{i + 1}", x - 0.7f, z - 0.5f, x + 0.7f, z + 0.5f, 1.7f + i % 2 * 0.4f, "wall_stone", 1.5f);
                Box($"chimney.{i + 1}.pots", x - 0.5f, z - 0.3f, x + 0.5f, z + 0.3f, 2.3f + i % 2 * 0.4f, "hull_rust", 0.8f);
            }

            Box("tank", halfW * 0.1f, -halfD * 0.1f, halfW * 0.1f + 2f, -halfD * 0.1f + 2f, 1.6f, "hull_rust", 1.5f);
            Box("skylight", -halfW * 0.5f, halfD * 0.05f, -halfW * 0.5f + 2f, halfD * 0.05f + 1.4f, 0.5f, "window_glow", 1.4f);
        }

        // The second roof's stair head: a brick hut with a door, where the man sent up comes out, and the two ends of his walk.
        (_, float x2, float z2, float w2, float d2, float yaw2, _, _) = Turned[1];
        (float sin2, float cos2) = MathF.SinCos(yaw2 * MathF.PI / 180f);
        Vector3 On(float x, float z) => new(x2 + x * cos2 + z * sin2, RoofWalkY, z2 - x * sin2 + z * cos2);
        Vector3 head = On(-w2 * 0.2f, -d2 * 0.3f);
        b.Prop("roof.stairhead", Roofs[1], head - new Vector3(1.1f, 0f, 1.1f), head + new Vector3(1.1f, 2.3f, 1.1f), "tenement", 2.3f, yaw2);
        _roofStart = On(-w2 * 0.2f + 2f, -d2 * 0.3f);
        b.Pad(RoofBeat[0], Roofs[1], _roofStart, yaw2);
        b.Pad(RoofBeat[1], Roofs[1], On(w2 * 0.15f, d2 * 0.32f), yaw2 + 180f);
    }
}
