using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The pieces a country house is furnished with, so that each room's list reads as what is in it.
public static partial class Mansion
{
    /// <summary>Which wall of a room a thing is on.</summary>
    private enum Side
    {
        North, South, West, East,
    }

    /// <summary>Puts things in one room: places are the world's own X and Z, heights above its floor.</summary>
    private sealed class Fitter(LevelBuilder b, string room)
    {
        private const float Thin = 0.04f;

        private readonly RoomDef _room = b.RoomOf(room) ?? throw new InvalidOperationException($"no room '{room}' to furnish");
        private int _count;

        private float Y => _room.FloorY;

        private string Next(string? name) => name ?? $"{room}.fit.{++_count}";

        /// <summary>Something to walk round, and to get behind.</summary>
        public Fitter Solid(float x0, float z0, float x1, float z1, float high, string texture, float metres = 1f, float from = 0f, string? name = null)
        {
            b.Prop(Next(name), room, new Vector3(x0, Y + from, z0), new Vector3(x1, Y + high, z1), texture, metres);
            return this;
        }

        /// <summary>Something only looked at.</summary>
        public Fitter Show(float x0, float z0, float x1, float z1, float from, float to, string texture, float metres = 1f, string? name = null)
        {
            b.Scenery(Next(name), room, new Vector3(x0, Y + from, z0), new Vector3(x1, Y + to, z1), texture, metres);
            return this;
        }

        /// <summary>Something flat on a wall, <paramref name="at"/> along it to its middle.</summary>
        public Fitter Hang(Side wall, float at, float wide, float from, float to, string texture, float metres = 0f, float thick = Thin)
        {
            Vector2 low = _room.Outline[0], high = _room.Outline[2];
            float size = metres > 0f ? metres : MathF.Max(wide, to - from), a = at - wide / 2f, z = at + wide / 2f;
            return wall switch
            {
                Side.North => Show(a, low.Y, z, low.Y + thick, from, to, texture, size),
                Side.South => Show(a, high.Y - thick, z, high.Y, from, to, texture, size),
                Side.West => Show(low.X, a, low.X + thick, z, from, to, texture, size),
                _ => Show(high.X - thick, a, high.X, z, from, to, texture, size),
            };
        }

        /// <summary>A tall window with the night in it, and a curtain either side.</summary>
        public Fitter Window(Side wall, float at, string curtain = "cloth_red") =>
            Hang(wall, at, 1.2f, 0.8f, 2.7f, "sash_window", 1.9f, 0.05f).Hang(wall, at - 0.78f, 0.36f, 0.1f, 2.9f, curtain, 0.7f, 0.12f).Hang(wall, at + 0.78f, 0.36f, 0.1f, 2.9f, curtain, 0.7f, 0.12f)
                .Hang(wall, at, 1.96f, 2.72f, 2.95f, curtain, 0.7f, 0.15f);

        /// <summary>A rug.</summary>
        public Fitter Rug(float x0, float z0, float x1, float z1, string texture = "rug") => Show(x0, z0, x1, z1, 0f, 0.025f, texture, MathF.Max(x1 - x0, z1 - z0));

        /// <summary>A chair, its back to one side.</summary>
        public Fitter Chair(float x, float z, Side back, string cloth = "cloth_red")
        {
            const float half = 0.25f, seat = 0.46f, high = 1.05f, thick = 0.07f;
            Solid(x - half, z - half, x + half, z + half, seat, cloth, 0.6f);
            return back switch
            {
                Side.North => Show(x - half, z - half, x + half, z - half + thick, seat, high, "joinery", 0.8f),
                Side.South => Show(x - half, z + half - thick, x + half, z + half, seat, high, "joinery", 0.8f),
                Side.West => Show(x - half, z - half, x - half + thick, z + half, seat, high, "joinery", 0.8f),
                _ => Show(x + half - thick, z - half, x + half, z + half, seat, high, "joinery", 0.8f),
            };
        }

        /// <summary>A sofa: a seat, a back along one side and an arm at each end.</summary>
        public Fitter Sofa(float x0, float z0, float x1, float z1, Side back, string cloth)
        {
            Solid(x0, z0, x1, z1, 0.45f, cloth, 1f);
            const float thick = 0.22f;
            bool alongX = back is Side.North or Side.South;
            _ = back switch
            {
                Side.North => Solid(x0, z0, x1, z0 + thick, 0.92f, cloth, 1f, 0.45f),
                Side.South => Solid(x0, z1 - thick, x1, z1, 0.92f, cloth, 1f, 0.45f),
                Side.West => Solid(x0, z0, x0 + thick, z1, 0.92f, cloth, 1f, 0.45f),
                _ => Solid(x1 - thick, z0, x1, z1, 0.92f, cloth, 1f, 0.45f),
            };
            return alongX
                ? Show(x0, z0, x0 + 0.18f, z1, 0.45f, 0.66f, cloth).Show(x1 - 0.18f, z0, x1, z1, 0.45f, 0.66f, cloth)
                : Show(x0, z0, x1, z0 + 0.18f, 0.45f, 0.66f, cloth).Show(x0, z1 - 0.18f, x1, z1, 0.45f, 0.66f, cloth);
        }

        /// <summary>A bed with its head to the west or the east, a pillow, a turned-down sheet and a table either side.</summary>
        public Fitter Bed(float x0, float z0, float x1, float z1, bool headWest, string cover)
        {
            float head = headWest ? x0 : x1, way = headWest ? 1f : -1f;
            void Along(float from, float to, float zs, float ze, float low, float high, string texture) =>
                Show(MathF.Min(head + way * from, head + way * to), zs, MathF.Max(head + way * from, head + way * to), ze, low, high, texture, 0.9f);
            Solid(x0, z0, x1, z1, 0.55f, cover, 1.2f);
            Along(-0.1f, 0f, z0 - 0.08f, z1 + 0.08f, 0f, 1.25f, "joinery");
            Along(x1 - x0, x1 - x0 + 0.07f, z0 - 0.04f, z1 + 0.04f, 0f, 0.75f, "joinery");
            Along(0.06f, 0.5f, z0 + 0.2f, z1 - 0.2f, 0.55f, 0.7f, "cloth_white");
            Along(0.5f, 0.85f, z0 - 0.015f, z1 + 0.015f, 0.4f, 0.565f, "cloth_white");
            return this;
        }

        /// <summary>A cupboard with doors, against a wall.</summary>
        public Fitter Wardrobe(float x0, float z0, float x1, float z1, float high = 2.1f, string doors = "door_panel")
        {
            Solid(x0, z0, x1, z1, high, "joinery", 1.4f);
            Vector2 low = _room.Outline[0], far = _room.Outline[2];
            bool alongX = x1 - x0 > z1 - z0;
            if (alongX)
            {
                float front = z0 - low.Y < far.Y - z1 ? z1 : z0 - 0.02f;
                return Show(x0 + 0.06f, front, x1 - 0.06f, front + 0.02f, 0.08f, high - 0.08f, doors, (x1 - x0 - 0.12f) / 2f);
            }

            float side = x0 - low.X < far.X - x1 ? x1 : x0 - 0.02f;
            return Show(side, z0 + 0.06f, side + 0.02f, z1 - 0.06f, 0.08f, high - 0.08f, doors, (z1 - z0 - 0.12f) / 2f);
        }

        /// <summary>A low chest with a looking glass over it, on the north or south wall.</summary>
        public Fitter Dresser(Side wall, float at)
        {
            Vector2 low = _room.Outline[0], far = _room.Outline[2];
            float z0 = wall == Side.North ? low.Y + 0.03f : far.Y - 0.53f;
            return Solid(at - 0.6f, z0, at + 0.6f, z0 + 0.5f, 0.82f, "card_index", 1.2f).Show(at - 0.64f, z0 - 0.01f, at + 0.64f, z0 + 0.53f, 0.82f, 0.87f, "wood_polished").Hang(wall, at, 0.9f, 1.05f, 1.95f, "window_pane", 0.95f);
        }

        /// <summary>A small table with a lamp on it that is only a shade: the light, if there is one, is the level's.</summary>
        public Fitter LampTable(float x, float z, bool lit = false)
        {
            const float half = 0.25f;
            return Solid(x - half, z - half, x + half, z + half, 0.62f, "wood_polished", 0.8f).Show(x - 0.04f, z - 0.04f, x + 0.04f, z + 0.04f, 0.62f, 0.85f, "brass", 0.4f)
                .Show(x - 0.14f, z - 0.14f, x + 0.14f, z + 0.14f, 0.85f, 1.1f, lit ? "lamp_glow" : "cloth_white", 0.4f);
        }

        /// <summary>A bath along Z or along X, with water in it.</summary>
        public Fitter Bath(float x, float z, bool alongX)
        {
            (float w, float d) = alongX ? (1.75f, 0.78f) : (0.78f, 1.75f);
            return Solid(x, z, x + w, z + d, 0.58f, "cloth_white", 1f).Show(x + 0.08f, z + 0.08f, x + w - 0.08f, z + d - 0.08f, 0.58f, 0.6f, "cloth_sky", 0.8f)
                .Show(x + 0.1f, z + 0.1f, x + 0.18f, z + 0.18f, 0.6f, 0.82f, "brass", 0.3f);
        }

        /// <summary>A washbasin against a wall, with a glass over it.</summary>
        public Fitter Basin(Side wall, float at)
        {
            (Vector2 min, Vector2 max) = Against(wall, at, 0.6f, 0.45f);
            return Show(min.X + 0.18f, min.Y + 0.12f, max.X - 0.18f, max.Y - 0.12f, 0f, 0.7f, "cloth_white").Solid(min.X, min.Y, max.X, max.Y, 0.88f, "cloth_white", 1f, 0.7f)
                .Show((min.X + max.X) / 2f - 0.05f, (min.Y + max.Y) / 2f - 0.05f, (min.X + max.X) / 2f + 0.05f, (min.Y + max.Y) / 2f + 0.05f, 0.88f, 1f, "brass", 0.3f)
                .Hang(wall, at, 0.55f, 1.25f, 1.95f, "window_pane", 0.7f);
        }

        /// <summary>A lavatory against a wall: pan, lid and cistern.</summary>
        public Fitter Lavatory(Side wall, float at)
        {
            (Vector2 min, Vector2 max) = Against(wall, at, 0.42f, 0.66f);
            return Solid(min.X, min.Y, max.X, max.Y, 0.42f, "cloth_white", 1f).Show(min.X - 0.02f, min.Y - 0.02f, max.X + 0.02f, max.Y + 0.02f, 0.42f, 0.46f, "joinery", 0.6f)
                .Hang(wall, at, 0.5f, 1.5f, 1.85f, "cloth_white", 1f, 0.2f).Hang(wall, at, 0.05f, 0.5f, 1.5f, "brass", 0.4f, 0.06f);
        }

        /// <summary>A stone fireplace with a mantel, the embers of a fire, and a picture over it.</summary>
        public Fitter Fire(Side wall, float at, string picture)
        {
            (Vector2 min, Vector2 max) = Against(wall, at, 1.9f, 0.42f);
            Solid(min.X, min.Y, max.X, max.Y, 1.2f, "marble_dark", 1.2f).Show(min.X - 0.08f, min.Y - 0.05f, max.X + 0.08f, max.Y + 0.05f, 1.2f, 1.29f, "marble_wall", 1.2f);
            Vector2 low = _room.Outline[0], far = _room.Outline[2];
            const float half = 0.5f, proud = 0.02f;
            _ = wall switch
            {
                Side.North => Show(at - half, max.Y, at + half, max.Y + proud, 0.05f, 0.85f, "range_front", 1f),
                Side.South => Show(at - half, min.Y - proud, at + half, min.Y, 0.05f, 0.85f, "range_front", 1f),
                Side.West => Show(max.X, at - half, max.X + proud, at + half, 0.05f, 0.85f, "range_front", 1f),
                _ => Show(min.X - proud, at - half, min.X, at + half, 0.05f, 0.85f, "range_front", 1f),
            };
            return Hang(wall, at, 1.4f, 1.55f, 2.95f, picture, 1.4f);
        }

        /// <summary>A plant in a pot.</summary>
        public Fitter Plant(float x, float z) => Solid(x - 0.22f, z - 0.22f, x + 0.22f, z + 0.22f, 0.45f, "marble_dark", 0.6f).Show(x - 0.4f, z - 0.4f, x + 0.4f, z + 0.4f, 0.45f, 1.7f, "fern", 0.9f);

        private (Vector2 Min, Vector2 Max) Against(Side wall, float at, float wide, float deep)
        {
            Vector2 low = _room.Outline[0], far = _room.Outline[2];
            float half = wide / 2f;
            const float clear = 0.01f;
            return wall switch
            {
                Side.North => (new Vector2(at - half, low.Y + clear), new Vector2(at + half, low.Y + deep)),
                Side.South => (new Vector2(at - half, far.Y - deep), new Vector2(at + half, far.Y - clear)),
                Side.West => (new Vector2(low.X + clear, at - half), new Vector2(low.X + deep, at + half)),
                _ => (new Vector2(far.X - deep, at - half), new Vector2(far.X - clear, at + half)),
            };
        }
    }
}
