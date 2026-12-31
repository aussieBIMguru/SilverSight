using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The flats, each somebody's (first hostile review, 24 Dec 2026: "seven flats are one flat"). On the
// ground floor the hall and back passage, and across from them the caretaker's store with the house guns
// behind it. Above: a family and the caretaker; a student and a widow; the office's own study, and a flat
// shut up under dust sheets. Flat B is laid out as flat A in a mirror, but what is in each is its own.
public static partial class Safehouse
{
    /// <summary>The cloth a floor's curtains and chairs are in, and the colour of its stair's dado: you can tell the floor at a glance.</summary>
    private static string ClothOf(int floor) => floor switch { 1 => "cloth_green", 2 => "cloth_orange", 3 => "cloth_red", _ => "cloth_olive" };

    /// <summary>
    /// One flat, and where things go in it. Places are given as if it were flat A (x from 3.9 to 11.85;
    /// the front room z 0 to 5.85, the back room z 6.15 to 12); flat B turns them round.
    /// </summary>
    private sealed class Home(LevelBuilder b, int floor, bool flatB)
    {
        public string Front { get; } = Room(floor, flatB ? "b.front" : "a.front");

        public string Back { get; } = Room(floor, flatB ? "b.back" : "a.back");

        public float Y { get; } = FloorY(floor);

        private float X(float x) => flatB ? Width - x : x;

        /// <summary>A place in the flat, in the world.</summary>
        public Vector3 At(float x, float z, float y = 0f) => new(X(x), Y + y, z);

        /// <summary>A facing in the flat (0 towards the street), in the world.</summary>
        public float Facing(float degrees) => flatB ? -degrees : degrees;

        private string RoomAt(float z) => z < 6f ? Front : Back;

        /// <summary>Stands a box in the flat: something to walk round.</summary>
        public void Thing(string name, float x0, float z0, float x1, float z1, float top, string texture, float metres = 1f, float bottom = 0f)
        {
            string room = RoomAt((z0 + z1) / 2f);
            b.Prop($"{room}.{name}", room, new Vector3(MathF.Min(X(x0), X(x1)), Y + bottom, z0), new Vector3(MathF.Max(X(x0), X(x1)), Y + top, z1), texture, metres);
        }

        /// <summary>The same, only looked at: a picture, a rug, a thing on a table.</summary>
        public void Show(string name, float x0, float z0, float x1, float z1, float bottom, float top, string texture, float metres = 1f)
        {
            string room = RoomAt((z0 + z1) / 2f);
            b.Scenery($"{room}.{name}", room, new Vector3(MathF.Min(X(x0), X(x1)), Y + bottom, z0), new Vector3(MathF.Max(X(x0), X(x1)), Y + top, z1), texture, metres);
        }

        /// <summary>A chair: a seat and a back, the back on the side given (0 north, 1 east, 2 south, 3 west, in flat A's terms).</summary>
        public void Chair(string name, float x, float z, int back, string texture = "joinery")
        {
            Thing(name, x, z, x + 0.45f, z + 0.45f, 0.45f, texture, 0.6f);
            (float x0, float z0, float x1, float z1) = back switch
            {
                0 => (x, z, x + 0.45f, z + 0.08f),
                1 => (x + 0.37f, z, x + 0.45f, z + 0.45f),
                2 => (x, z + 0.37f, x + 0.45f, z + 0.45f),
                _ => (x, z, x + 0.08f, z + 0.45f),
            };
            Show(name + ".back", x0, z0, x1, z1, 0.45f, 0.95f, texture, 0.6f);
        }

        /// <summary>Curtains at the two windows of a room: a drape either side and a pelmet over, in a cloth.</summary>
        public void Curtains(bool back, string cloth)
        {
            float wall = back ? Depth - 0.06f : 0.02f;
            foreach (float window in (float[])[5.9f, 9.9f])
            {
                Show($"curtain.{window:0}.l", window - HalfWindow - 0.42f, wall, window - HalfWindow + 0.06f, wall + 0.05f, 0.55f, 2.3f, cloth, 0.8f);
                Show($"curtain.{window:0}.r", window + HalfWindow - 0.06f, wall, window + HalfWindow + 0.42f, wall + 0.05f, 0.55f, 2.3f, cloth, 0.8f);
                Show($"pelmet.{window:0}", window - HalfWindow - 0.5f, wall, window + HalfWindow + 0.5f, wall + 0.1f, 2.22f, 2.42f, cloth, 0.8f);
            }
        }

        /// <summary>What every kitchen has: a range on the outside wall with its flue, a sink, a shelf of pots.</summary>
        public void Kitchen(bool lit = true)
        {
            Thing("range", 4f, 7.4f, 4.65f, 8.6f, 0.9f, "hull_rust", 0.8f);
            Show("range.flue", 4.05f, 7.85f, 4.25f, 8.05f, 0.9f, Ceiling, "hull_rust", 0.6f);
            Thing("sink", 4f, 8.8f, 4.6f, 9.7f, 0.85f, "cloth_white", 0.6f);
            Show("pots", 3.95f, 7.3f, 4.2f, 8.7f, 1.5f, 1.72f, "joinery", 0.6f);
            if (lit)
            {
                b.BareLamp($"{Back}.range.glow", Back, At(4.9f, 8f, 0.5f), new Vector3(1f, 0.45f, 0.15f), 2.6f);
            }
        }

        /// <summary>A bed along the yard wall: a frame, bedding, a pillow and a headboard.</summary>
        public void Bed(float x0, float z0, float x1, string bedding, string wood = "joinery")
        {
            Thing("bed", x0, z0, x1, 11.85f, 0.5f, bedding);
            Show("bed.pillow", x0 + 0.08f, z0 + 0.1f, x0 + 0.5f, 11.75f, 0.5f, 0.62f, "cloth_white", 0.6f);
            Show("bed.head", x0 - 0.08f, z0, x0, 11.85f, 0f, 0.95f, wood, 0.9f);
        }

        /// <summary>The lamps: one to a room.</summary>
        public void Lamps(Vector3 colour, float radius)
        {
            b.Lamp($"{Front}.lamp", Front, At(7.9f, 3f, Ceiling - 0.15f), colour, radius);
            b.Lamp($"{Back}.lamp", Back, At(7.9f, 9f, Ceiling - 0.15f), colour, radius);
        }
    }

    private static void FurnishFlats(LevelBuilder b)
    {
        for (int floor = Ground; floor <= Top; floor++)
        {
            foreach (bool flatB in (bool[])[false, true])
            {
                Home f = new(b, floor, flatB);
                switch (floor, flatB)
                {
                    case (Ground, false): HallAndPassage(b, f); break;
                    case (Ground, true): StoreAndGunRoom(b, f); break;
                    case (1, false): FamilyFlat(b, f); break;
                    case (1, true): CaretakersFlat(b, f); break;
                    case (2, false): StudentsFlat(b, f); break;
                    case (2, true): WidowsFlat(b, f); break;
                    case (Top, false): Study(b, f); break;
                    default: ShutUpFlat(f); break;
                }

                // First light at the windows: the street side catches the sun, the yard side only the sky.
                // The fitting is outside and above each opening, where it does not hang in the view.
                string pane = flatB ? "win2" : "win1";
                if (b.RoomOf($"{f.Front}.{pane}") is not null)
                {
                    b.Lamp($"{f.Front}.dawn", $"{f.Front}.{pane}", f.At(5.9f, -0.2f, Head + 0.35f), new Vector3(1f, 0.62f, 0.42f), 5.5f, breakable: false);
                }

                if (floor > Ground)
                {
                    b.Lamp($"{f.Back}.dawn", $"{f.Back}.{pane}", f.At(5.9f, Depth + 0.2f, Head + 0.35f), new Vector3(0.5f, 0.6f, 0.8f), 5.5f, breakable: false);
                }
            }
        }
    }

    /// <summary>The hall and the back passage: tiles, the tenants' letter boxes, coats, a pram, the way down signed.</summary>
    private static void HallAndPassage(LevelBuilder b, Home f)
    {
        f.Lamps(DimLamp, 8f);
        f.Thing("bench", 4f, 0.5f, 4.45f, 2.2f, 0.5f, "joinery");
        f.Thing("stand", 4.05f, 4.9f, 4.4f, 5.25f, 1.75f, "joinery", 0.6f);
        f.Show("stand.coat.1", 4.4f, 4.95f, 4.55f, 5.2f, 0.9f, 1.65f, "cloth_grey", 0.6f);
        f.Show("stand.coat.2", 4.1f, 5.25f, 4.35f, 5.4f, 0.8f, 1.65f, "cloth_olive", 0.6f);
        f.Thing("umbrellas", 4.05f, 4.4f, 4.35f, 4.7f, 0.7f, "brass", 0.4f);
        f.Thing("pram", 10.6f, 0.5f, 11.6f, 1.2f, 0.9f, "cloth_grey");
        f.Show("pram.hood", 10.6f, 0.5f, 11f, 1.2f, 0.9f, 1.25f, "cloth_black", 0.6f);
        f.Thing("console", 10.2f, 5.35f, 11.6f, 5.8f, 0.85f, "wood_polished", 0.9f);
        f.Show("console.plant", 10.5f, 5.45f, 10.8f, 5.75f, 0.85f, 1.35f, "foliage", 0.5f);
        f.Thing("bicycle", 6f, 5.5f, 7.5f, 5.75f, 1f, "gun_black", 0.6f);
        f.Show("mailboxes", 8.9f, 5.78f, 10.1f, 5.83f, 1f, 2.2f, "mailboxes", 1.2f);
        f.Show("rules", 3.92f, 3.9f, 3.96f, 4.7f, 1.3f, 2.2f, "picture", 0.9f);
        f.Show("mat", 6.9f, 0.45f, 9.1f, 1.6f, 0f, 0.02f, "rug", 2.2f);
        f.Show("runner", 4.6f, 2.5f, 7.6f, 3.5f, 0f, 0.015f, "carpet_red", 1.5f);
        f.Show("portrait", 9f, 0.02f, 9.9f, 0.06f, 1.3f, 2.3f, "painting_portrait", 1f);

        // The way down, and the way out behind it: an arrow board over the stair door.
        f.Show("cellar.sign", 3.92f, 2.6f, 3.97f, 3.4f, 2.2f, 2.5f, "sign_exit", 0.8f);

        // The back passage: the wash copper, the mangle, the bins by the yard door, a chest of the caretaker's.
        f.Thing("copper", 4.1f, 6.5f, 5.3f, 7.5f, 0.8f, "hull_plate", 0.8f);
        f.Thing("mangle", 10.4f, 6.4f, 11.6f, 7.2f, 1.2f, "hull_rust", 0.8f);
        f.Thing("bins", 4.1f, 10.6f, 5.5f, 11.8f, 1.05f, "hull_plate", 0.7f);
        f.Thing("chest", 9.6f, 11.3f, 11.6f, 11.85f, 0.8f, "joinery", 0.9f);
        f.Thing("coal.scuttle", 6f, 11.3f, 6.5f, 11.8f, 0.45f, "hull_rust", 0.4f);
        f.Show("brooms", 4f, 9.2f, 4.12f, 9.5f, 0f, 1.6f, "joinery", 0.5f);
        f.Show("washing.line", AX0, 8.6f, AX1, 8.63f, 2.1f, 2.13f, "gun_black", 0.5f);
        f.Show("washing.1", 4.6f, 8.58f, 5.4f, 8.62f, 1.3f, 2.1f, "cloth_white", 0.8f);
        f.Show("washing.2", 5.7f, 8.58f, 6.8f, 8.62f, 1.1f, 2.1f, "cloth_grey", 0.8f);
        b.Button("hall.medical", f.Front, f.At(5.2f, FrontZ1 - 0.03f, 1.35f), ButtonAction.Heal, "button_heal");
    }

    /// <summary>The caretaker's store, and behind it the room the house guns are kept in.</summary>
    private static void StoreAndGunRoom(LevelBuilder b, Home f)
    {
        f.Lamps(DimLamp, 7.5f);
        f.Thing("workbench", 7f, 0.1f, 8.8f, 0.8f, 0.9f, "timber_wall", 1.2f);
        f.Show("vice", 7.2f, 0.3f, 7.5f, 0.6f, 0.9f, 1.1f, "hull_rust", 0.3f);
        f.Show("tools", 7.9f, 0.02f, 8.7f, 0.06f, 1.2f, 1.9f, "brass", 0.5f);
        f.Thing("shelves", 11.35f, 0.9f, 11.8f, 5.6f, 2f, "joinery", 0.9f);
        foreach ((float z, string tin) in new[] { (1.2f, "cloth_white"), (1.9f, "cloth_green"), (2.6f, "cloth_red"), (3.6f, "cloth_yellow"), (4.6f, "cloth_white") })
        {
            f.Show($"tin.{z * 10f:0}", 11.05f, z, 11.35f, z + 0.3f, 0f, 0.35f, tin, 0.4f);
        }

        f.Thing("sacks", 9.2f, 5.1f, 10.9f, 5.8f, 0.6f, "cloth_grey");
        f.Show("ladder", 4.6f, 5.74f, 5.1f, 5.82f, 0f, 2.5f, "ladder", 0.5f);
        f.Thing("barrow", 9.2f, 1.2f, 10.4f, 2f, 0.6f, "hull_rust", 0.8f);
        f.Show("rug", 6.2f, 2.4f, 8.6f, 4.4f, 0f, 0.015f, "cloth_olive", 2f);

        // The gun room. The rack stands against the yard wall with nothing in front of it but the two
        // guns (it had been built into a bed); cartridges in a box on the wall above.
        f.Thing("rack", 4.1f, 11.4f, 5.9f, 11.9f, 1.3f, "joinery", 0.9f);
        f.Show("rack.rail", 4.1f, 11.35f, 5.9f, 11.4f, 0.9f, 1f, "gun_steel", 0.5f);
        f.Thing("table", 9.2f, 10.2f, 10.8f, 11.2f, 0.75f, "joinery", 1.2f);
        f.Show("table.cloth", 9.3f, 10.3f, 10.2f, 10.9f, 0.75f, 0.78f, "cloth_olive", 0.8f);
        f.Show("table.tin", 10.3f, 10.4f, 10.6f, 10.7f, 0.75f, 0.9f, "brass", 0.3f);
        f.Chair("chair", 9.7f, 9.65f, 0);
        f.Thing("lockers", 4f, 6.4f, 4.6f, 8f, 1.9f, "door_metal", 0.8f);
        f.Thing("crates", 6.6f, 11.2f, 7.6f, 11.85f, 0.6f, "crate_wood", 0.8f);
        f.Show("map", 3.92f, 8.6f, 3.96f, 10f, 1.2f, 2.2f, "painting_landscape", 1.2f);
        b.Button("guns.cartridges", f.Back, f.At(6.6f, Depth - 0.03f, 1.4f), ButtonAction.Ammo, "button_ammo");
    }

    /// <summary>First floor, west: a family. A table laid for five, a cot, washing across the kitchen, toys underfoot.</summary>
    private static void FamilyFlat(LevelBuilder b, Home f)
    {
        string cloth = ClothOf(1);
        f.Lamps(WarmLamp, 7.5f);
        f.Curtains(back: false, cloth);
        f.Curtains(back: true, cloth);
        f.Thing("table", 9f, 2.2f, 10.8f, 3.4f, 0.75f, "wood_dark", 1.2f);
        f.Show("table.cloth", 9.05f, 2.25f, 10.75f, 3.35f, 0.75f, 0.77f, "cloth_white", 1f);
        f.Chair("chair.1", 9.2f, 1.65f, 0);
        f.Chair("chair.2", 10.2f, 1.65f, 0);
        f.Chair("chair.3", 9.2f, 3.5f, 2);
        f.Chair("chair.4", 10.2f, 3.5f, 2);
        f.Thing("highchair", 11.1f, 2.6f, 11.5f, 3f, 0.8f, "joinery", 0.5f);
        f.Thing("sideboard", 7f, 0.1f, 8.8f, 0.6f, 0.95f, "joinery", 0.9f);
        f.Show("sideboard.clock", 7.7f, 0.2f, 8.1f, 0.4f, 0.95f, 1.35f, "brass", 0.4f);
        f.Thing("toybox", 4.2f, 0.3f, 5f, 0.9f, 0.4f, "cloth_red", 0.6f);
        f.Show("toy.1", 5.3f, 1.2f, 5.55f, 1.45f, 0f, 0.2f, "cloth_yellow", 0.3f);
        f.Show("toy.2", 6.2f, 0.9f, 6.5f, 1.1f, 0f, 0.15f, "cloth_green", 0.3f);
        f.Thing("settee", 9.2f, 5.05f, 11.2f, 5.8f, 0.5f, cloth);
        f.Show("settee.back", 9.2f, 5.6f, 11.2f, 5.8f, 0.5f, 1f, cloth);
        f.Show("rug", 8.6f, 1.6f, 11.4f, 4.2f, 0f, 0.015f, "carpet_red", 2.4f);
        f.Show("picture.1", 11.79f, 1.6f, 11.83f, 2.5f, 1.35f, 2.2f, "painting_still", 0.9f);
        f.Show("picture.2", 5.4f, FrontZ1 - 0.06f, 6.3f, FrontZ1 - 0.02f, 1.3f, 2.2f, "picture", 0.9f);

        f.Kitchen();
        f.Bed(4.2f, 10.3f, 6.2f, "cloth_white");
        f.Thing("cot", 6.5f, 11.1f, 7.5f, 11.85f, 0.75f, "joinery", 0.6f);
        f.Show("cot.bedding", 6.55f, 11.15f, 7.45f, 11.8f, 0.4f, 0.55f, "cloth_white", 0.5f);
        f.Thing("wardrobe", 7.85f, 11.25f, 9f, 11.85f, 2f, "joinery", 0.9f);
        f.Thing("tin.bath", 5.2f, 6.4f, 6.5f, 7.1f, 0.4f, "hull_plate", 0.8f);
        f.Thing("kitchen.table", 5.3f, 8.6f, 6.6f, 9.5f, 0.75f, "joinery", 1.2f);
        f.Chair("kitchen.chair", 6.75f, 8.8f, 1);
        f.Show("line", AX0, 10.05f, AX1, 10.08f, 2.15f, 2.18f, "gun_black", 0.5f);
        foreach ((float x, string what) in new[] { (5f, "cloth_white"), (6.3f, "cloth_green"), (7.5f, "cloth_white"), (9.1f, "cloth_grey"), (10.4f, "cloth_white") })
        {
            f.Show($"washing.{x * 10f:0}", x, 10.04f, x + 0.8f, 10.09f, 1.45f, 2.15f, what, 0.7f);
        }

        b.Person("tenant.mother", f.Back, f.At(6.3f, 10.6f), f.Facing(180f), "traveller_woman", FigureRole.Civilian, follows: false);
    }

    /// <summary>First floor, east: Herr Adler's. His chair by the range, his keys on their board, his wireless, eleven years of it.</summary>
    private static void CaretakersFlat(LevelBuilder b, Home f)
    {
        string cloth = ClothOf(1);
        f.Lamps(WarmLamp, 7.5f);
        f.Curtains(back: false, cloth);
        f.Curtains(back: true, cloth);
        f.Thing("bench", 10.95f, 1f, 11.75f, 4f, 0.9f, "timber_wall", 1.2f);
        f.Show("bench.tools", 11.1f, 1.4f, 11.5f, 2.2f, 0.9f, 1.05f, "hull_rust", 0.4f);
        f.Show("bench.lamp", 11.2f, 3.2f, 11.45f, 3.45f, 0.9f, 1.3f, "lamp_glow", 0.3f);
        f.Show("keys", 7.1f, 0.02f, 8.6f, 0.06f, 1.2f, 1.95f, "brass", 0.5f);
        f.Thing("table", 9f, 2.2f, 10.2f, 3.1f, 0.75f, "joinery", 1.2f);
        f.Chair("chair", 9.3f, 3.2f, 2);
        f.Show("table.paper", 9.1f, 2.3f, 9.7f, 2.8f, 0.75f, 0.77f, "cloth_white", 0.5f);
        b.Item(VisitorsBook, f.Front, f.At(9.95f, 2.65f, 0.75f), ItemKind.Quest);
        f.Thing("sideboard", 9.2f, 5.3f, 10.9f, 5.8f, 0.9f, "joinery", 0.9f);
        f.Show("wireless", 9.6f, 5.4f, 10.4f, 5.75f, 0.9f, 1.3f, "console", 0.6f);
        f.Show("boots", 4.1f, 0.4f, 4.5f, 0.9f, 0f, 0.3f, "cloth_black", 0.4f);
        f.Show("broom", 4f, 4.6f, 4.1f, 4.9f, 0f, 1.6f, "joinery", 0.5f);
        f.Show("rug", 8.6f, 1.8f, 10.8f, 4.2f, 0f, 0.015f, "rug", 2.2f);
        f.Show("picture", 5.3f, FrontZ1 - 0.06f, 6.3f, FrontZ1 - 0.02f, 1.3f, 2.2f, "painting_landscape", 1f);

        f.Kitchen();
        f.Bed(4.2f, 10.9f, 6.2f, "cloth_grey");
        f.Thing("armchair", 5.2f, 8.4f, 6.1f, 9.3f, 0.5f, "cloth_olive");
        f.Show("armchair.back", 5.2f, 9.15f, 6.1f, 9.3f, 0.5f, 1.05f, "cloth_olive");
        f.Thing("wardrobe", 7.85f, 11.25f, 9f, 11.85f, 2f, "joinery", 0.9f);
        f.Thing("stool", 6.4f, 8.5f, 6.8f, 8.9f, 0.45f, "joinery", 0.5f);
        f.Show("stool.mug", 6.5f, 8.6f, 6.65f, 8.75f, 0.45f, 0.58f, "cloth_white", 0.2f);
        f.Show("clock", 3.92f, 9.9f, 3.96f, 10.4f, 1.5f, 2.1f, "brass", 0.5f);
        f.Show("rug.back", 5f, 7.6f, 7.2f, 9.6f, 0f, 0.015f, "rug", 2.2f);
        b.Button("caretaker.cartridges", f.Front, f.At(6.4f, 0.03f, 1.4f), ButtonAction.Ammo, "button_ammo");
    }

    /// <summary>Second floor, west: a student. Books up every wall and on the floor, a desk at the window, a mattress.</summary>
    private static void StudentsFlat(LevelBuilder b, Home f)
    {
        string cloth = ClothOf(2);
        f.Lamps(WarmLamp, 7f);
        f.Curtains(back: false, cloth);
        f.Thing("desk", 9f, 0.1f, 10.8f, 0.9f, 0.76f, "joinery", 1.2f);
        f.Show("desk.papers", 9.2f, 0.2f, 9.8f, 0.7f, 0.76f, 0.8f, "cloth_white", 0.5f);
        f.Show("desk.lamp", 10.4f, 0.2f, 10.65f, 0.45f, 0.76f, 1.2f, "lamp_glow", 0.3f);
        b.BareLamp($"{f.Front}.desk.light", f.Front, f.At(10.52f, 0.6f, 1.15f), new Vector3(1f, 0.85f, 0.55f), 3f);
        f.Chair("desk.chair", 9.7f, 1f, 2);
        f.Thing("books.east", 11.4f, 1.2f, 11.8f, 5.6f, 2.1f, "bookshelf", 1.2f);
        f.Thing("books.south", 9f, 5.45f, 11.2f, 5.8f, 2.1f, "bookshelf", 1.2f);
        f.Thing("books.low", 7f, 0.1f, 8.6f, 0.45f, 1.1f, "bookshelf", 1.1f);
        foreach ((float x, float z, float h) in new[] { (9.2f, 2.2f, 0.35f), (9.7f, 2.5f, 0.2f), (10.6f, 3.6f, 0.45f), (9f, 4.4f, 0.25f) })
        {
            f.Show($"pile.{x * 10f:0}", x, z, x + 0.35f, z + 0.28f, 0f, h, "bookshelf", 0.5f);
        }

        f.Thing("bicycle", 5f, 5.5f, 6.6f, 5.75f, 1f, "gun_black", 0.6f);
        f.Thing("cushions", 10.2f, 4.2f, 11.2f, 5.1f, 0.3f, cloth);
        f.Show("poster.1", 4.25f, 0.02f, 4.95f, 0.06f, 1.2f, 2.2f, "painting_still", 0.9f);
        f.Show("poster.2", 11.79f, 0.2f, 11.83f, 1f, 1.3f, 2.2f, "painting_still", 0.9f);
        f.Show("music.stand", 8.9f, 3.6f, 9.3f, 3.65f, 0.9f, 1.4f, "gun_black", 0.4f);
        f.Show("music.stand.leg", 9.07f, 3.6f, 9.13f, 3.65f, 0f, 0.9f, "gun_black", 0.4f);

        f.Kitchen();
        f.Thing("mattress", 4.2f, 10.6f, 6.2f, 11.85f, 0.25f, "cloth_grey");
        f.Show("blanket", 5f, 10.6f, 6.2f, 11.85f, 0.25f, 0.32f, cloth, 0.8f);
        f.Thing("crate.bedside", 6.4f, 11.3f, 6.9f, 11.8f, 0.5f, "crate_wood", 0.5f);
        f.Show("crate.candle", 6.55f, 11.45f, 6.7f, 11.6f, 0.5f, 0.75f, "cloth_white", 0.2f);
        f.Thing("rail", 7.4f, 11.5f, 9f, 11.6f, 1.7f, "joinery", 0.5f);
        f.Show("rail.coat", 7.6f, 11.4f, 8.1f, 11.7f, 0.7f, 1.65f, "cloth_grey", 0.6f);
        f.Show("rail.shirt", 8.3f, 11.4f, 8.7f, 11.7f, 0.9f, 1.65f, "cloth_white", 0.6f);
        f.Thing("kitchen.table", 5.3f, 8.5f, 6.4f, 9.3f, 0.75f, "joinery", 1.2f);
        f.Show("dishes", 5.5f, 8.7f, 6f, 9.1f, 0.75f, 0.85f, "cloth_white", 0.4f);
        f.Chair("kitchen.chair", 6.55f, 8.7f, 1);
        b.Person("tenant.student", f.Front, f.At(9.9f, 1.75f), f.Facing(0f), "traveller", FigureRole.Civilian, follows: false);
    }

    /// <summary>Second floor, east: a widow. A piano, two armchairs, a wall of portraits, everything polished.</summary>
    private static void WidowsFlat(LevelBuilder b, Home f)
    {
        string cloth = ClothOf(2);
        f.Lamps(WarmLamp, 7.5f);
        f.Curtains(back: false, "cloth_red");
        f.Curtains(back: true, cloth);
        f.Thing("piano", 11.1f, 1.4f, 11.78f, 3.2f, 1.25f, "wood_polished", 1.2f);
        f.Show("piano.keys", 10.95f, 1.5f, 11.1f, 3.1f, 0.72f, 0.78f, "cloth_white", 0.4f);
        f.Thing("piano.stool", 10.3f, 2.1f, 10.75f, 2.5f, 0.5f, "cloth_red", 0.5f);
        f.Thing("armchair.1", 9f, 3.9f, 9.9f, 4.8f, 0.5f, "cloth_red");
        f.Show("armchair.1.back", 9f, 4.65f, 9.9f, 4.8f, 0.5f, 1.05f, "cloth_red");
        f.Thing("armchair.2", 10.4f, 3.9f, 11.3f, 4.8f, 0.5f, "cloth_red");
        f.Show("armchair.2.back", 10.4f, 4.65f, 11.3f, 4.8f, 0.5f, 1.05f, "cloth_red");
        f.Thing("tea.table", 9.85f, 3.2f, 10.45f, 3.8f, 0.6f, "wood_polished", 0.6f);
        f.Show("tea.things", 9.95f, 3.3f, 10.3f, 3.65f, 0.6f, 0.72f, "cloth_white", 0.3f);
        f.Thing("cabinet", 9.2f, 5.4f, 11f, 5.8f, 1.9f, "wood_polished", 1f);
        f.Show("cabinet.glass", 9.3f, 5.37f, 10.9f, 5.4f, 0.9f, 1.8f, "glass", 0.8f);
        f.Thing("plant.1", 7.3f, 0.15f, 7.7f, 0.55f, 0.6f, "wood_polished", 0.4f);
        f.Show("plant.1.leaves", 7.2f, 0.1f, 7.8f, 0.6f, 0.6f, 1.3f, "foliage", 0.6f);
        f.Thing("plant.2", 8.2f, 0.15f, 8.6f, 0.55f, 0.6f, "wood_polished", 0.4f);
        f.Show("plant.2.leaves", 8.1f, 0.1f, 8.7f, 0.6f, 0.6f, 1.1f, "foliage", 0.6f);
        f.Show("rug", 8.6f, 1.2f, 11.4f, 5f, 0f, 0.015f, "carpet_red", 2.4f);
        foreach ((float x, string portrait) in new[] { (4.6f, "painting_portrait"), (5.7f, "painting_portrait"), (6.8f, "painting_landscape") })
        {
            f.Show($"portrait.{x * 10f:0}", x, FrontZ1 - 0.06f, x + 0.8f, FrontZ1 - 0.02f, 1.25f, 2.25f, portrait, 1f);
        }

        f.Show("portrait.east", 11.79f, 3.7f, 11.83f, 4.5f, 1.4f, 2.3f, "painting_portrait", 1f);
        f.Kitchen();
        f.Bed(4.2f, 10.8f, 6.2f, "cloth_white", "wood_polished");
        f.Thing("dressing.table", 6.5f, 11.3f, 7.7f, 11.85f, 0.8f, "wood_polished", 0.9f);
        f.Show("dressing.mirror", 6.7f, 11.9f, 7.5f, 11.94f, 0.8f, 1.7f, "glass", 0.8f);
        f.Thing("wardrobe", 7.85f, 11.25f, 9f, 11.85f, 2f, "wood_polished", 0.9f);
        f.Thing("kitchen.table", 5.3f, 8.6f, 6.3f, 9.4f, 0.75f, "wood_polished", 1.2f);
        f.Show("kitchen.cloth", 5.3f, 8.6f, 6.3f, 9.4f, 0.75f, 0.77f, "cloth_white", 0.8f);
        f.Chair("kitchen.chair", 6.45f, 8.8f, 1, "wood_polished");
        f.Show("rug.back", 6.6f, 9.9f, 8.6f, 11.1f, 0f, 0.015f, "rug", 2f);
        b.Button("widow.medical", f.Back, f.At(8.9f, Depth - 0.03f, 1.35f), ButtonAction.Heal, "button_heal");
        // On her feet between the piano and her chair, in a day coat: she stood inside the armchair, in an evening dress at dawn.
        b.Person("tenant.widow", f.Front, f.At(9.4f, 2.7f), f.Facing(180f), "coat_woman", FigureRole.Civilian, follows: false);
    }

    /// <summary>
    /// Third floor, west: the office's own. A study with the stove the papers go into, a desk, cabinets, a
    /// map; behind it a camp bed and the wireless.
    /// </summary>
    private static void Study(LevelBuilder b, Home f)
    {
        f.Lamps(WarmLamp, 7.5f);
        f.Curtains(back: false, ClothOf(Top));
        float top = f.Y;
        b.Prop("papers.stove", f.Front, new Vector3(7.2f, top, 0.05f), new Vector3(8.4f, top + 1.15f, 0.75f), "hull_rust", 0.8f);
        b.Scenery("papers.flue", f.Front, new Vector3(7.68f, top + 1.15f, 0.1f), new Vector3(7.92f, top + Ceiling, 0.34f), "hull_rust", 0.6f);
        b.Prop("papers.trunk", f.Front, new Vector3(8.7f, top, 0.25f), new Vector3(9.8f, top + 0.5f, 0.9f), "hull_plate", 0.8f);
        b.Scenery("papers.sheaf", f.Front, new Vector3(8.8f, top + 0.5f, 0.3f), new Vector3(9.6f, top + 0.62f, 0.8f), "cloth_white", 0.5f);
        b.BareLamp("papers.glow", f.Front, new Vector3(7.8f, top + 0.6f, 1.3f), new Vector3(1f, 0.45f, 0.15f), 3.5f);
        b.Device(new DeviceDef { Id = Stove, Room = f.Front, Position = new Vector3(7.8f, top + 0.8f, 0.8f), Kind = DeviceKind.Stove, UseSeconds = BurnSeconds });

        f.Thing("desk", 9.4f, 2.6f, 11.2f, 3.6f, 0.78f, "wood_dark", 1.2f);
        f.Show("desk.blotter", 9.7f, 2.8f, 10.5f, 3.4f, 0.78f, 0.8f, "cloth_green", 0.6f);
        f.Show("desk.papers", 10.6f, 2.7f, 11.1f, 3.2f, 0.78f, 0.9f, "cloth_white", 0.4f);
        f.Show("desk.lamp", 9.5f, 2.7f, 9.72f, 2.92f, 0.78f, 1.25f, "lamp_glow", 0.3f);
        b.BareLamp($"{f.Front}.desk.light", f.Front, f.At(9.61f, 2.55f, 1.2f), new Vector3(0.75f, 1f, 0.7f), 3f);
        f.Chair("desk.chair", 10.1f, 3.7f, 2, "wood_dark");
        f.Thing("cabinets", 11.2f, 4.1f, 11.8f, 5.7f, 1.4f, "hull_plate", 0.5f);
        f.Thing("bookcase", 4.2f, 5.45f, 6.6f, 5.8f, 2f, "bookshelf", 1.2f);
        f.Show("map", 9f, FrontZ1 - 0.06f, 11f, FrontZ1 - 0.02f, 1.1f, 2.3f, "painting_landscape", 1.4f);
        foreach ((float x, float z, float h) in new[] { (6.4f, 1.1f, 0.3f), (6.7f, 1.6f, 0.18f), (9.9f, 1.3f, 0.25f) })
        {
            f.Show($"papers.pile.{x * 10f:0}", x, z, x + 0.4f, z + 0.3f, 0f, h, "cloth_white", 0.4f);
        }

        f.Show("rug", 8.8f, 1.9f, 11.4f, 4.4f, 0f, 0.015f, "carpet_red", 2.4f);
        f.Kitchen();
        f.Thing("camp.bed", 4.2f, 11.1f, 6.1f, 11.85f, 0.4f, "cloth_olive");
        f.Thing("wireless.table", 9.4f, 11.2f, 11.2f, 11.85f, 0.8f, "joinery", 1f);
        f.Show("wireless", 9.7f, 11.35f, 10.9f, 11.8f, 0.8f, 1.3f, "console", 0.6f);
        f.Thing("map.table", 5.2f, 8.4f, 6.8f, 9.6f, 0.75f, "wood_dark", 1.2f);
        f.Show("map.sheet", 5.3f, 8.5f, 6.7f, 9.5f, 0.75f, 0.77f, "cloth_white", 1f);
        f.Thing("stand", 6.8f, 11.4f, 7.15f, 11.75f, 1.75f, "joinery", 0.5f);
        f.Show("stand.coat", 6.7f, 11.3f, 7.25f, 11.45f, 0.8f, 1.65f, "cloth_black", 0.6f);
        b.Button("study.cartridges", f.Front, f.At(4.6f, 0.03f, 1.4f), ButtonAction.Ammo, "button_ammo");
    }

    /// <summary>Third floor, east: nobody's. Everything under dust sheets, no curtains, pale squares where pictures hung.</summary>
    private static void ShutUpFlat(Home f)
    {
        f.Lamps(new Vector3(0.6f, 0.62f, 0.7f), 6f);
        f.Thing("sheeted.settee", 10.9f, 0.9f, 11.75f, 2.9f, 0.95f, "cloth_white", 1.2f);
        f.Thing("sheeted.table", 9f, 2.3f, 10.4f, 3.3f, 0.8f, "cloth_white", 1.2f);
        f.Thing("sheeted.chair", 9.3f, 4.5f, 10.2f, 5.4f, 1f, "cloth_white", 1.2f);
        f.Thing("sheeted.cupboard", 7f, 0.1f, 8.8f, 0.6f, 1.9f, "cloth_white", 1.2f);
        f.Thing("rolled.carpet", 4.3f, 5.3f, 7f, 5.7f, 0.35f, "carpet_red", 0.8f);
        f.Thing("tea.chest", 10.6f, 4.6f, 11.4f, 5.4f, 0.7f, "crate_wood", 0.8f);
        foreach ((float x, float w) in new[] { (5.2f, 0.9f), (9.2f, 1.2f) })
        {
            f.Show($"gone.{x * 10f:0}", x, FrontZ1 - 0.05f, x + w, FrontZ1 - 0.02f, 1.3f, 2.2f, "ceiling_plaster", 1f);
        }

        f.Kitchen(lit: false);
        f.Thing("bedstead", 4.2f, 10.8f, 6.2f, 11.85f, 0.35f, "joinery", 0.9f);
        f.Show("rolled.mattress", 4.3f, 11.1f, 4.9f, 11.8f, 0.35f, 0.85f, "cloth_grey", 0.6f);
        f.Thing("sheeted.wardrobe", 7.85f, 11.25f, 9f, 11.85f, 2f, "cloth_white", 1.2f);
        f.Thing("tea.chest.2", 6.8f, 11.2f, 7.6f, 11.85f, 0.7f, "crate_wood", 0.8f);
        f.Show("newspapers", 5.4f, 8.6f, 6.4f, 9.6f, 0f, 0.03f, "cloth_white", 1f);
    }
}
