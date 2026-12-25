using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The lava tubes' own shape and light (R34). They were laid as boxes and lit by one strip of lava: a
// black square corridor with an orange floor at one side. A tube that lava ran through is round, ribbed
// where it cooled, and hung with what dripped. So rock is grown over the boxes by rule: the upper
// corners are filled in two steps, each piece its own depth, which rounds the roof; ribs stand out of
// the walls; stone hangs from the roofs of the wider places; and here and there a crack in the wall
// still glows. The monorail's line is marked with small teal lamps at the foot of its wall, so that the
// bed and the beam can be seen for what they are.
public static partial class Lair
{
    /// <summary>How far apart the marker lamps along the monorail's bed are, and how far each reaches, in metres.</summary>
    public const float MarkerEvery = 8f, MarkerReach = 4.6f;

    private static readonly Vector3 MarkerLamp = new(0.25f, 0.95f, 0.9f), CrackGlow = new(1.3f, 0.42f, 0.12f);

    private static void BuildRock(LevelBuilder b)
    {
        // The roof's corners, rounded: along the wall the rail runs under, and along the far wall wherever there is one.
        Haunch(b, RailTubes, 6f, BlueX, RailZ0, 1f, TubeHead, 11);
        Haunch(b, LavaRooms[3], 48f, 72f, 12f, -1f, TubeHead, 12);
        Haunch(b, TubeEast, 72f, BlueX, 8f, -1f, TubeHead, 13);
        Haunch(b, SidePassage, 38f, 47f, 17.5f, -1f, 3.6f, 14);
        Haunch(b, SideCave, 10f, 38f, 22f, -1f, 5.6f, 15);
        Haunch(b, SideCave, 10f, 38f, 12f, 1f, 5.6f, 16);

        // Ribs up the rail's wall, where the tube cooled in rings.
        for (int i = 0; i < 9; i++)
        {
            float x = 9f + i * 7.4f + Chance(i, 51) * 2f, wide = 0.5f + Chance(i, 52) * 0.5f;
            b.Prop($"tube.rib.{i + 1}", RailTubes, new Vector3(x, RailY, RailZ0), new Vector3(x + wide, TubeHead, RailZ0 + 0.3f), "lava_rock", 2f);
        }

        // Stone hanging from the roofs of the side cave and the ledges: well over anyone's head.
        (string Room, float X, float Z, float Roof)[] hung =
        [
            (SideCave, 13f, 15f, 5.6f), (SideCave, 19.5f, 18.2f, 5.6f), (SideCave, 22f, 13.6f, 5.6f), (SideCave, 28f, 19.6f, 5.6f), (SideCave, 33f, 15.4f, 5.6f), (SideCave, 35.6f, 19f, 5.6f),
            (TubeWest, 10f, 6.6f, TubeHead), (TubeWest, 18.4f, 4.4f, TubeHead), (TubeWest, 26.6f, 6.8f, TubeHead),
            (TubeEast, 49f, 6.4f, TubeHead), (TubeEast, 57.6f, 4.6f, TubeHead), (TubeEast, 66.4f, 6.9f, TubeHead),
        ];
        for (int i = 0; i < hung.Length; i++)
        {
            (string room, float x, float z, float roof) = hung[i];
            float wide = 0.35f + Chance(i, 61) * 0.4f, drop = 0.5f + Chance(i, 62) * (roof > 5f ? 1.6f : 0.7f);
            b.Prop($"tube.hang.{i + 1}", room, new Vector3(x, roof - drop, z), new Vector3(x + wide, roof, z + wide), "lava_rock", 1.5f, Chance(i, 63) * 60f);
            b.Prop($"tube.hang.{i + 1}.tip", room, new Vector3(x + wide * 0.3f, roof - drop - 0.35f, z + wide * 0.3f), new Vector3(x + wide * 0.7f, roof - drop, z + wide * 0.7f), "lava_rock", 1f, Chance(i, 64) * 60f);
        }

        // Cracks that still glow: a seam of the lava's own texture in the wall, and its light. The bare
        // length of rail through the rock has two, so that it is a tube and not a shaft.
        (string Room, Vector3 Min, Vector3 Max)[] cracks =
        [
            (RailTubes, new Vector3(33f, 0.4f, RailZ1 - 0.05f), new Vector3(35.4f, 0.75f, RailZ1)),
            (RailTubes, new Vector3(39.5f, 1.5f, RailZ0), new Vector3(41.6f, 1.8f, RailZ0 + 0.05f)),
            (SideCave, new Vector3(23.4f, 0.3f, 21.95f), new Vector3(26.6f, 0.7f, 22f)),
            (SideCave, new Vector3(37.95f, 0.5f, 18f), new Vector3(38f, 0.85f, 20.6f)),
            (SidePassage, new Vector3(39.4f, 0.4f, 17.45f), new Vector3(41.8f, 0.7f, 17.5f)),
            (TubeEast, new Vector3(73f, 0.3f, 7.95f), new Vector3(75.4f, 0.6f, 8f)),
        ];
        for (int i = 0; i < cracks.Length; i++)
        {
            (string room, Vector3 min, Vector3 max) = cracks[i];
            b.Prop($"tube.crack.{i + 1}", room, min, max, "lava", 1.2f);
            Vector3 middle = (min + max) / 2f;
            Room within = new(-1, b.RoomOf(room)!);
            Vector2 inward = Vector2.Normalize(within.Centre - new Vector2(middle.X, middle.Z));
            b.BareLamp($"tube.crack.{i + 1}.glow", room, middle + new Vector3(inward.X, 0f, inward.Y) * 0.4f, CrackGlow, 5.5f);
        }

        // The line's markers: a small teal lamp at the foot of the rail's wall every few metres, in all three stretches.
        foreach ((string rail, float x0, float x1) in new[] { (RailTubes, 6f, BlueX), (RailWorks, BlueX + GateWall, AmberX), (RailQuarters, AmberX + GateWall, RedX) })
        {
            int count = (int)((x1 - x0 - 4f) / MarkerEvery);
            for (int i = 0; i <= count; i++)
            {
                float x = x0 + 2f + i * MarkerEvery;
                b.Prop($"{rail}.marker.{i + 1}", rail, new Vector3(x - 0.12f, RailY + 0.25f, RailZ0), new Vector3(x + 0.12f, RailY + 0.45f, RailZ0 + 0.06f), "lamp_green_glow", 0.24f);
                b.BareLamp($"{rail}.marker.{i + 1}.light", rail, new Vector3(x, RailY + 0.4f, RailZ0 + 0.5f), MarkerLamp, MarkerReach);
            }
        }
    }

    /// <summary>
    /// Fills the corner between a wall and the roof along a room, in two steps and in lengths of their
    /// own depth: seen from below it is a curve of rock, not a right angle.
    /// </summary>
    /// <param name="b">The level.</param>
    /// <param name="room">The room.</param>
    /// <param name="x0">Where it starts along the room.</param>
    /// <param name="x1">Where it ends.</param>
    /// <param name="wallZ">The Z of the wall.</param>
    /// <param name="inward">+1 if the room lies south of that wall, −1 if north.</param>
    /// <param name="roof">The height of the roof.</param>
    /// <param name="salt">What makes this run of rock unlike the others.</param>
    private static void Haunch(LevelBuilder b, string room, float x0, float x1, float wallZ, float inward, float roof, int salt)
    {
        int piece = 0;
        for (float x = x0; x < x1 - 0.5f;)
        {
            float length = MathF.Min(2.4f + Chance(piece, salt) * 3.2f, x1 - x), deep = 0.55f + Chance(piece, salt + 100) * 0.45f, tall = 0.5f + Chance(piece, salt + 200) * 0.3f;
            float z0 = inward > 0f ? wallZ : wallZ - deep, lowZ0 = inward > 0f ? wallZ : wallZ - deep * 0.5f;
            b.Prop($"{room}.haunch.{salt}.{piece}.a", room, new Vector3(x, roof - tall, z0), new Vector3(x + length, roof, z0 + deep), "lava_rock", 2f);
            b.Prop($"{room}.haunch.{salt}.{piece}.b", room, new Vector3(x, roof - tall - 0.6f, lowZ0), new Vector3(x + length, roof - tall, lowZ0 + deep * 0.5f), "lava_rock", 2f);
            x += length;
            piece++;
        }
    }
}
