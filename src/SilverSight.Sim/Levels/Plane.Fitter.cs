using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// How things are put into the plane's rooms.
public static partial class Plane
{
    private enum Wall
    {
        North, South, West, East,
    }

    /// <summary>Puts things in one room: places are the world's own X and Z, heights above its floor.</summary>
    /// <param name="b">The builder.</param>
    /// <param name="room">Which room.</param>
    /// <param name="tag">What sets these ids apart from another lot in the same room.</param>
    private sealed class Fitter(LevelBuilder b, string room, string tag = "fit")
    {
        private readonly RoomDef _room = b.RoomOf(room) ?? throw new InvalidOperationException($"no room '{room}' to furnish");
        private int _count;

        /// <summary>Something to walk round, and to get behind.</summary>
        public Fitter Solid(float x0, float z0, float x1, float z1, float high, string texture, float metres = 1f, float from = 0f)
        {
            b.Prop($"{room}.{tag}.{++_count}", room, new Vector3(x0, _room.FloorY + from, z0), new Vector3(x1, _room.FloorY + high, z1), texture, metres);
            return this;
        }

        /// <summary>Something only looked at.</summary>
        public Fitter Show(float x0, float z0, float x1, float z1, float from, float to, string texture, float metres = 1f)
        {
            b.Scenery($"{room}.{tag}.{++_count}", room, new Vector3(x0, _room.FloorY + from, z0), new Vector3(x1, _room.FloorY + to, z1), texture, metres);
            return this;
        }

        /// <summary>Something flat on a wall, <paramref name="at"/> along it to its middle.</summary>
        public Fitter Hang(Wall wall, float at, float wide, float from, float to, string texture, float metres = 0f, float thick = 0.04f)
        {
            Vector2 low = _room.Outline[0], high = _room.Outline[2];
            float size = metres > 0f ? metres : MathF.Max(wide, to - from), a = at - wide / 2f, z = at + wide / 2f;
            return wall switch
            {
                Wall.North => Show(a, low.Y, z, low.Y + thick, from, to, texture, size),
                Wall.South => Show(a, high.Y - thick, z, high.Y, from, to, texture, size),
                Wall.West => Show(low.X, a, low.X + thick, z, from, to, texture, size),
                _ => Show(high.X - thick, a, high.X, z, from, to, texture, size),
            };
        }

        /// <summary>Tubes of light on the ceiling: the glass is drawn, the light is under it.</summary>
        public Fitter Strips(Vector3 colour, float reach, float drop, string glass, params (float X, float Z)[] at)
        {
            float roof = _room.CeilingY - _room.FloorY;
            foreach ((float x, float z) in at)
            {
                Show(x - 0.5f, z - 0.11f, x + 0.5f, z + 0.11f, roof - 0.06f, roof, glass, 1f);
                b.BareLamp($"{room}.{tag}.lamp.{++_count}", room, new Vector3(x, _room.CeilingY - drop, z), colour, reach);
            }

            return this;
        }

        /// <summary>Freight on a pallet, under a net if there is one.</summary>
        public Fitter Pallet(float x0, float z0, float x1, float z1, float high, string texture, bool netted = false)
        {
            Show(x0 - 0.06f, z0 - 0.06f, x1 + 0.06f, z1 + 0.06f, 0f, 0.13f, "crate_wood", 0.9f).Solid(x0, z0, x1, z1, high, texture, 1.4f);
            if (netted)
            {
                // Straps over it, both ways.
                float x = (x0 + x1) / 2f, z = (z0 + z1) / 2f;
                foreach (float off in (float[])[-0.28f, 0.28f])
                {
                    float w = (x1 - x0) * off, d = (z1 - z0) * off;
                    Show(x + w - 0.04f, z0 - 0.02f, x + w + 0.04f, z1 + 0.02f, 0.1f, high + 0.02f, "cloth_yellow", 0.4f).Show(x0 - 0.02f, z + d - 0.04f, x1 + 0.02f, z + d + 0.04f, 0.1f, high + 0.025f, "cloth_yellow", 0.4f);
                }
            }

            return this;
        }
    }
}
