using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What is in the house, who comes for it, and what you are there to do. The attackers are Corvane's hired
// men, in overcoats: three waves, each from somewhere new. Nobody in the house but you and the caretaker.
public static partial class Safehouse
{
    /// <summary>How many men each wave brings: the street; the yard and the cellar; the roof. First guesses.</summary>
    public const int StreetMen = 6, YardMen = 4, CellarMen = 3, RoofMen = 5;

    /// <summary>How many charges you carry, and how many places there are to set one.</summary>
    public const int ChargesCarried = 3;

    /// <summary>The id of a door bar: <c>street</c>, <c>yard</c>, or a floor's <c>west</c>, <c>east</c> or <c>party</c> door.</summary>
    public static string Bar(string door, int floor = Ground) => door is "street" or "yard" ? $"bar.{door}" : $"bar.f{floor}.{door}";

    /// <summary>The id of a charge's spot: beside a landing door on a floor, or <c>charge.back</c> and <c>charge.cellar</c>.</summary>
    public static string ChargeSpot(int floor, bool west) => $"charge.f{floor}.{(west ? "west" : "east")}";

    /// <summary>
    /// How far along its wall from the middle of a door its bar, or a charge's place, is: far enough that
    /// someone facing the door to open it is not offered the bar instead.
    /// </summary>
    public const float BesideDoorMetres = 1.6f;

    private static float BarBesideDoor(float door, float side) => door + side * BesideDoorMetres;

    private static void Furnish(LevelBuilder b)
    {
        for (int floor = Ground; floor <= Top; floor++)
        {
            float y = FloorY(floor), lampY = y + Ceiling - 0.15f;
            foreach (bool west in (bool[])[true, false])
            {
                string landing = Landing(floor, west);
                float middle = west ? 1.8f : 22.2f;
                b.Lamp($"{landing}.lamp", landing, new Vector3(middle, lampY, 3.4f), DimLamp, 7.5f);

                // A radiator under the landing's window, a fire bucket in the corner, a picture nobody looks at.
                b.Prop($"{landing}.radiator", landing, new Vector3(middle - 0.6f, y + 0.1f, 0.03f), new Vector3(middle + 0.6f, y + 0.75f, 0.2f), "hull_plate", 0.4f);
                b.Prop($"{landing}.bucket", landing, new Vector3(west ? 0.15f : Width - 0.55f, y, 5.9f), new Vector3(west ? 0.55f : Width - 0.15f, y + 0.4f, 6.3f), "drum", 0.5f);
                if (floor == Ground)
                {
                    b.Prop($"{landing}.picture", landing, new Vector3(middle - 0.45f, y + 1.3f, 0.02f), new Vector3(middle + 0.45f, y + 2.2f, 0.06f), "picture", 0.9f);
                }
            }

            foreach (bool flatB in (bool[])[false, true])
            {
                // Flat B is flat A in a mirror: the same rooms the other way round.
                float X(float x) => flatB ? Width - x : x;
                Vector3 Low(float x0, float z0, float x1, float h0 = 0f) => new(MathF.Min(X(x0), X(x1)), y + h0, z0);
                Vector3 High(float x0, float z1, float x1, float h1) => new(MathF.Max(X(x0), X(x1)), y + h1, z1);
                string front = Room(floor, flatB ? "b.front" : "a.front"), back = Room(floor, flatB ? "b.back" : "a.back");
                void Thing(string name, string room, float x0, float z0, float x1, float z1, float height, string texture, float metres = 1f) =>
                    b.Prop($"{room}.{name}", room, Low(x0, z0, x1), High(x0, z1, x1, height), texture, metres);

                b.Lamp($"{front}.lamp", front, new Vector3(X(7.9f), lampY, 3f), WarmLamp, 7.5f);
                b.Lamp($"{back}.lamp", back, new Vector3(X(7.9f), lampY, 9f), WarmLamp, 7.5f);

                // First light through the windows: the street side catches the sun, the yard side only the sky.
                // (They hang in the window openings themselves, so what shows through the glass is a glint.)
                string pane = flatB ? "win2" : "win1";
                if (b.RoomOf($"{front}.{pane}") is not null)
                {
                    b.Lamp($"{front}.dawn", $"{front}.{pane}", new Vector3(X(5.9f), y + 1.5f, -0.12f), new Vector3(1f, 0.62f, 0.42f), 5f, breakable: false);
                }

                if (floor > Ground)
                {
                    b.Lamp($"{back}.dawn", $"{back}.{pane}", new Vector3(X(5.9f), y + 1.5f, Depth + 0.12f), new Vector3(0.5f, 0.6f, 0.8f), 5f, breakable: false);
                }
                if (floor == Ground && !flatB)
                {
                    // The hall and the back passage: letter boxes, a pram, the bins by the yard door.
                    Thing("boxes", front, 10.9f, 0.6f, 11.8f, 2.2f, 1.5f, "crate_metal", 0.8f);
                    Thing("pram", front, 4.3f, 4.2f, 5.3f, 5.4f, 0.9f, "cloth_grey");
                    Thing("bins", back, 4.1f, 10.4f, 5.6f, 11.8f, 1.1f, "drum", 0.8f);
                    Thing("mangle", back, 10.4f, 6.4f, 11.6f, 7.4f, 1.2f, "hull_rust", 0.8f);
                    Thing("bench", front, 4f, 0.5f, 4.5f, 2.3f, 0.5f, "joinery");
                    Thing("stand", front, 4.1f, 4.9f, 4.45f, 5.25f, 1.7f, "joinery", 0.6f);
                    Thing("cupboard", front, 5.6f, 5.3f, 7f, 5.8f, 1.2f, "joinery", 0.9f);
                    Thing("tub", back, 4.1f, 6.5f, 5.3f, 7.5f, 0.7f, "hull_plate", 0.8f);
                    Thing("chest", back, 9.5f, 11.3f, 11.6f, 11.85f, 0.8f, "joinery", 0.9f);

                    // The tenants' letter boxes by the stair door, a mat inside the street door, the house rules in a frame.
                    b.Prop("hall.mailboxes", front, new Vector3(9.3f, 1f, FrontZ1 - 0.07f), new Vector3(10.5f, 2.2f, FrontZ1 - 0.02f), "mailboxes", 1.2f);
                    b.Prop("hall.rules", front, new Vector3(AX0 + 0.02f, 1.3f, 3.9f), new Vector3(AX0 + 0.06f, 2.2f, 4.8f), "picture", 0.9f);
                    b.Prop("hall.mat", front, new Vector3(6.8f, 0f, 0.5f), new Vector3(9.2f, 0.02f, 2.9f), "rug", 2.4f);
                    continue;
                }

                // A front room: a table, a settee against the far wall, a cupboard by the landing door.
                Thing("table", front, 5.4f, 1.3f, 6.9f, 2.3f, 0.75f, "joinery", 1.2f);
                // Each floor has its own cloth, so you can tell at a glance which one you are on.
                string cloth = floor switch { 1 => "cloth_green", 2 => "cloth_orange", 3 => "cloth_grey", _ => "cloth_olive" };
                Thing("settee", front, 10.9f, 0.9f, 11.75f, 2.9f, 0.5f, cloth);
                Thing("settee.back", front, 11.55f, 0.9f, 11.75f, 2.9f, 0.95f, cloth);
                Thing("cupboard", front, 4f, 4.5f, 4.5f, 5.7f, 1.9f, "joinery", 0.9f);
                Thing("chair.1", front, 5.9f, 2.5f, 6.4f, 3f, 0.45f, "joinery", 0.6f);
                Thing("chair.2", front, 7.1f, 1.55f, 7.6f, 2.05f, 0.45f, "joinery", 0.6f);
                Thing("chair.2.back", front, 7.5f, 1.55f, 7.6f, 2.05f, 0.95f, "joinery", 0.6f);
                Thing("bookcase", front, 9.4f, 5.4f, 11.2f, 5.8f, 1.9f, "joinery", 0.9f);
                Thing("armchair", front, 9.3f, 3.6f, 10.2f, 4.5f, 0.5f, cloth);
                Thing("armchair.back", front, 9.3f, 4.35f, 10.2f, 4.5f, 1f, cloth);

                Thing("wardrobe", back, 11.1f, 6.3f, 11.8f, 7.7f, 2f, "joinery", 0.9f);
                Thing("washstand", back, 6.4f, 11.35f, 7f, 11.85f, 0.85f, "cloth_white", 0.6f);
                Thing("bedside", back, 6.2f, 10.2f, 6.7f, 10.7f, 0.6f, "joinery", 0.6f);
                Thing("stool", back, 5f, 8.7f, 5.45f, 9.15f, 0.45f, "joinery", 0.6f);
                Thing("sink", back, 4f, 8.8f, 4.6f, 9.7f, 0.85f, "cloth_white", 0.6f);
                Thing("kitchen.table", back, 9.3f, 9.9f, 10.6f, 10.9f, 0.75f, "joinery", 1.2f);
                Thing("kitchen.chair", back, 9.7f, 9.3f, 10.2f, 9.8f, 0.45f, "joinery", 0.6f);

                // Rugs, pictures, a shelf of pots over the range, and curtains at every window.
                b.Prop($"{front}.rug", front, Low(6.5f, 2.6f, 8.9f), High(6.5f, 5f, 8.9f, 0.02f), "rug", 2.4f);
                b.Prop($"{back}.rug", back, Low(7.1f, 7.5f, 9.5f), High(7.1f, 9.9f, 9.5f, 0.02f), "rug", 2.4f);
                b.Prop($"{front}.picture.1", front, Low(5.6f, FrontZ1 - 0.06f, 6.5f, 1.3f), High(5.6f, FrontZ1 - 0.02f, 6.5f, 2.2f), "picture", 0.9f);
                b.Prop($"{front}.picture.2", front, Low(11.79f, 1.4f, 11.83f, 1.35f), High(11.79f, 2.3f, 11.83f, 2.25f), "picture", 0.9f);
                b.Prop($"{back}.picture", back, Low(3.92f, 9.9f, 3.96f, 1.3f), High(3.92f, 10.7f, 3.96f, 2.1f), "picture", 0.8f);
                b.Prop($"{back}.pots", back, Low(3.95f, 7.3f, 4.25f, 1.45f), High(3.95f, 8.7f, 4.25f, 1.7f), "joinery", 0.6f);
                foreach (float window in (float[])[5.9f, 9.9f])
                {
                    foreach (float side in (float[])[-1f, 1f])
                    {
                        float x0 = window + side * (HalfWindow + 0.04f), x1 = window + side * (HalfWindow + 0.3f);
                        b.Prop($"{front}.curtain.{window:0}.{(side < 0f ? "l" : "r")}", front, Low(x0, 0.02f, x1, 0.85f), High(x0, 0.07f, x1, 2.25f), cloth, 0.8f);
                        b.Prop($"{back}.curtain.{window:0}.{(side < 0f ? "l" : "r")}", back, Low(x0, Depth - 0.07f, x1, 0.85f), High(x0, Depth - 0.02f, x1, 2.25f), cloth, 0.8f);
                    }
                }

                // A back room: a bed under the yard window, a range on the outside wall, a dresser.
                Thing("bed", back, 4.1f, 10.8f, 6.1f, 11.85f, 0.5f, floor == 2 ? "cloth_grey" : "cloth_white");
                Thing("bed.head", back, 4.02f, 10.8f, 4.12f, 11.85f, 0.95f, "joinery", 0.9f);
                Thing("range", back, 4f, 7.4f, 4.65f, 8.6f, 0.9f, "hull_rust", 0.8f);
                Thing("dresser", back, 7.2f, 11.3f, 8.6f, 11.85f, 1.7f, "joinery", 0.9f);
            }

            if (floor >= 1)
            {
                // Each flat's landing door has a bar, and so has the door in the party wall; beside each
                // landing door, on the stair side, there is a place for a charge.
                foreach (bool west in (bool[])[true, false])
                {
                    string inside = Room(floor, west ? "a.front" : "b.front");
                    float wallX = west ? AX0 + 0.04f : BX1 - 0.04f, stairX = west ? WestX1 - 0.04f : EastX0 + 0.04f;
                    b.Device(new DeviceDef
                    {
                        Id = Bar(west ? "west" : "east", floor), Room = inside, Position = new Vector3(wallX, y + 1.2f, BarBesideDoor(3f, -1f)), Kind = DeviceKind.DoorBar, Door = LandingDoor(west),
                    });
                    b.Device(new DeviceDef
                    {
                        Id = ChargeSpot(floor, west), Room = Landing(floor, west), Position = new Vector3(stairX, y + 0.45f, BarBesideDoor(3f, 1f)), Kind = DeviceKind.PlantSpot,
                        Plant = ItemKind.Charge, FuseSeconds = 0f, Trip = true,
                    });
                }

                b.Device(new DeviceDef
                {
                    Id = Bar("party", floor), Room = Room(floor, "a.back"), Position = new Vector3(AX1 - 0.04f, y + 1.2f, BarBesideDoor(9f, 1f)), Kind = DeviceKind.DoorBar, Door = PartyDoor,
                });
            }
        }

        // The ground floor's two outside doors can be barred from inside; a charge can go in the back room.
        b.Device(new DeviceDef { Id = Bar("street"), Room = Room(Ground, "a.front"), Position = new Vector3(BarBesideDoor(8f, 1f), 1.2f, 0.04f), Kind = DeviceKind.DoorBar, Door = StreetDoor });
        b.Device(new DeviceDef { Id = Bar("yard"), Room = Room(Ground, "a.back"), Position = new Vector3(BarBesideDoor(8f, 1f), 1.2f, Depth - 0.04f), Kind = DeviceKind.DoorBar, Door = YardDoor });
        b.Device(new DeviceDef
        {
            Id = "charge.back", Room = Room(Ground, "b.back"), Position = new Vector3(BX0 + 0.04f, 0.45f, BarBesideDoor(9f, 1f)), Kind = DeviceKind.PlantSpot, Plant = ItemKind.Charge, FuseSeconds = 0f, Trip = true,
        });
        b.Device(new DeviceDef
        {
            Id = "charge.cellar", Room = "cellar.coal", Position = new Vector3(AX0 + 0.04f, FloorY(Cellar) + 0.45f, BarBesideDoor(3f, 1f)), Kind = DeviceKind.PlantSpot, Plant = ItemKind.Charge, FuseSeconds = 0f, Trip = true,
        });

        // The house guns, kept behind the ground floor's back room: a rifle and a shotgun, on the way to the east stair.
        b.Prop("guns.rack", Room(Ground, "b.back"), new Vector3(18.2f, 0f, 11.4f), new Vector3(19.9f, 1.3f, 11.9f), "crate_metal", 0.9f);
        b.Weapon("safehouse.rifle", Room(Ground, "b.back"), new Vector3(18.6f, 0f, 10.7f), "kolt_varga_74");
        b.Weapon("safehouse.shotgun", Room(Ground, "b.back"), new Vector3(19.4f, 0f, 10.7f), "harrow12");
        b.Item("safehouse.vest", Room(2, "b.back"), new Vector3(18f, FloorY(2), 10.3f), ItemKind.Armour);

        // The papers: a tin trunk of them on the top floor, in the front room farthest from the stair you
        // come up by, and the stove they go into.
        float top = FloorY(Top);
        string study = Room(Top, "a.front");
        b.Prop("papers.stove", study, new Vector3(7.2f, top, 0.05f), new Vector3(8.4f, top + 1.15f, 0.75f), "hull_rust", 0.8f);
        b.Prop("papers.flue", study, new Vector3(7.68f, top + 1.15f, 0.1f), new Vector3(7.92f, top + Ceiling, 0.34f), "pipes", 0.6f);
        b.Prop("papers.trunk", study, new Vector3(8.7f, top, 0.25f), new Vector3(9.8f, top + 0.5f, 0.9f), "crate_metal", 0.8f);
        b.Lamp("papers.glow", study, new Vector3(7.8f, top + 0.6f, 1.3f), new Vector3(1f, 0.45f, 0.15f), 3.5f, breakable: false);
        b.Device(new DeviceDef { Id = Stove, Room = study, Position = new Vector3(7.8f, top + 0.8f, 0.8f), Kind = DeviceKind.Stove, UseSeconds = BurnSeconds });

        // The cellar: coal against the street wall under its chute, the boiler and its pipes.
        float cellar = FloorY(Cellar);
        b.Prop("coal.heap", "cellar.coal", new Vector3(5.4f, cellar, 0.2f), new Vector3(9.6f, cellar + 1.1f, 2.4f), "roof_felt", 1.2f);
        b.Prop("coal.heap.2", "cellar.coal", new Vector3(9.9f, cellar, 0.2f), new Vector3(11.7f, cellar + 0.6f, 1.8f), "roof_felt", 1.2f);
        b.Prop("boiler", "cellar.boiler", new Vector3(13.2f, cellar, 0.4f), new Vector3(15.8f, cellar + 2f, 2.6f), "hull_rust", 1.2f);
        b.Prop("boiler.pipes", "cellar.boiler", new Vector3(15.8f, cellar + 1.6f, 1.2f), new Vector3(20f, cellar + 1.9f, 1.5f), "pipes", 0.8f);
        b.Prop("cellar.racks", "cellar.coal", new Vector3(4f, cellar, 6.2f), new Vector3(4.5f, cellar + 1.9f, 11.6f), "joinery", 0.9f);
        b.Prop("cellar.bench", "cellar.coal", new Vector3(8.6f, cellar, 11.1f), new Vector3(11.6f, cellar + 0.9f, 11.85f), "joinery", 1.2f);
        b.Crate("cellar.crate.3", "cellar.coal", new Vector3(10.2f, cellar, 7.4f), new Vector3(11.3f, cellar + 1f, 8.5f), 20f);
        b.Prop("cellar.tank", "cellar.boiler", new Vector3(16.4f, cellar, 0.4f), new Vector3(19.6f, cellar + 1.5f, 1.9f), "hull_plate", 1.2f);
        b.Prop("cellar.shelves", "cellar.boiler", new Vector3(12.25f, cellar, 7.6f), new Vector3(12.7f, cellar + 1.9f, 11.6f), "joinery", 0.9f);
        b.Prop("culvert.sign", "cellar.boiler", new Vector3(BX1 - 0.06f, cellar + 2.15f, 5.6f), new Vector3(BX1 - 0.02f, cellar + 2.45f, 6.4f), "sign_exit", 0.8f);
        b.Crate("cellar.crate.1", "cellar.boiler", new Vector3(17.6f, cellar, 9.6f), new Vector3(18.7f, cellar + 1f, 10.7f), 12f);
        b.Crate("cellar.crate.2", "cellar.boiler", new Vector3(13f, cellar, 10.2f), new Vector3(14.1f, cellar + 0.9f, 11.3f), -8f);

        // The street: a van drawn up across it, and a cart. The yard: a wash house and a line of bins.
        b.Prop("street.van", Street, new Vector3(13.5f, 0f, -7.4f), new Vector3(18.2f, 2.1f, -5.3f), "metal_panel", 1.5f);
        b.Prop("street.cart", Street, new Vector3(0.6f, 0f, -6.6f), new Vector3(2.8f, 1.1f, -5.2f), "crate_wood", 1.1f);
        b.Prop("yard.wash", Yard, new Vector3(18.5f, 0f, Depth + 4.6f), new Vector3(23.6f, 2.3f, Depth + 7.8f), "concrete_wall", 1.6f);
        b.Prop("yard.bins", Yard, new Vector3(1f, 0f, Depth + 6.6f), new Vector3(3.6f, 1.1f, Depth + 7.7f), "drum", 0.8f);

        // More in the street: a saloon car at the kerb, a newspaper kiosk shut for the night, a trestle
        // across the far end, crates off the cart. In the yard: the washing left out, a handcart, the coal hatch.
        b.Prop("street.car", Street, new Vector3(21.6f, 0f, -3.3f), new Vector3(25.8f, 1.35f, -1.6f), "hull_plate", 1.4f);
        b.Prop("street.car.roof", Street, new Vector3(22.6f, 1.35f, -3.2f), new Vector3(24.9f, 1.75f, -1.7f), "gun_black", 0.6f);
        b.Prop("street.kiosk", Street, new Vector3(-5.6f, 0f, -8.8f), new Vector3(-3.6f, 2.5f, -7.2f), "joinery", 1.2f);
        b.Prop("street.kiosk.awning", Street, new Vector3(-5.8f, 2.5f, -9f), new Vector3(-3.4f, 2.65f, -6.6f), "cloth_green", 0.8f);
        b.Prop("street.trestle", Street, new Vector3(27.6f, 0f, -8f), new Vector3(28f, 1.05f, -3f), "hazard_stripes", 0.7f);
        b.Crate("street.crate.1", Street, new Vector3(3.1f, 0f, -5.6f), new Vector3(4f, 0.9f, -4.7f), 14f);
        b.Crate("street.crate.2", Street, new Vector3(9.8f, 0f, -8.3f), new Vector3(10.9f, 1f, -7.2f), -10f);
        b.Prop("street.bollard.1", Street, new Vector3(6.4f, 0f, -1.3f), new Vector3(6.7f, 0.8f, -1f), "hull_rust", 0.4f);
        b.Prop("street.bollard.2", Street, new Vector3(9.3f, 0f, -1.3f), new Vector3(9.6f, 0.8f, -1f), "hull_rust", 0.4f);
        b.Prop("yard.cart", Yard, new Vector3(13.6f, 0f, Depth + 5.4f), new Vector3(15.6f, 0.8f, Depth + 6.6f), "crate_wood", 1f);
        b.Prop("yard.hatch", Yard, new Vector3(4.6f, 0f, Depth + 0.35f), new Vector3(6.2f, 0.25f, Depth + 1.5f), "hull_plate", 0.8f);
        b.Prop("yard.bins.2", Yard, new Vector3(10.2f, 0f, Depth + 0.4f), new Vector3(11.6f, 1.1f, Depth + 1.1f), "drum", 0.7f);
        // The washing hangs along the back wall, clear of the way from the yard to the door.
        float lineZ = Depth + 7.2f;
        foreach (float x in (float[])[4.4f, 17.6f])
        {
            b.Prop($"yard.post.{x:0}", Yard, new Vector3(x - 0.06f, 0f, lineZ - 0.06f), new Vector3(x + 0.06f, 2.3f, lineZ + 0.06f), "joinery", 0.5f);
        }

        b.Prop("yard.line", Yard, new Vector3(4.4f, 2.22f, lineZ - 0.015f), new Vector3(17.6f, 2.25f, lineZ + 0.015f), "gun_black", 0.5f);
        for (int i = 0; i < 5; i++)
        {
            float x = 5.2f + i * 2.4f;
            b.Prop($"yard.washing.{i}", Yard, new Vector3(x, 0.95f + i % 2 * 0.3f, lineZ - 0.02f), new Vector3(x + 1.5f + i % 3 * 0.2f, 2.22f, lineZ + 0.02f), i % 2 == 0 ? "cloth_white" : "cloth_grey", 1f);
        }

        // Wheels and glass for the van and the car, so they are not boxes.
        foreach ((string id, float x0, float x1, float z0, float z1) in new[] { ("van", 13.5f, 18.2f, -7.4f, -5.3f), ("car", 21.6f, 25.8f, -3.3f, -1.6f) })
        {
            foreach (float x in (float[])[x0 + 0.5f, x1 - 1.1f])
            {
                b.Prop($"street.{id}.wheel.{x * 10f:0}.a", Street, new Vector3(x, 0f, z0 - 0.06f), new Vector3(x + 0.6f, 0.6f, z0 + 0.02f), "gun_black", 0.5f);
                b.Prop($"street.{id}.wheel.{x * 10f:0}.b", Street, new Vector3(x, 0f, z1 - 0.02f), new Vector3(x + 0.6f, 0.6f, z1 + 0.06f), "gun_black", 0.5f);
            }
        }

        b.Prop("street.van.screen", Street, new Vector3(13.44f, 1.2f, -7.2f), new Vector3(13.5f, 1.9f, -5.5f), "window_lit", 1.7f);
        b.Prop("street.van.stripe", Street, new Vector3(14.2f, 0.9f, -5.3f), new Vector3(18.2f, 1.1f, -5.26f), "cloth_green", 0.8f);
        b.Prop("street.car.glass", Street, new Vector3(22.7f, 1.38f, -1.72f), new Vector3(24.8f, 1.72f, -1.68f), "window_pane", 2.1f);
        b.Prop("street.car.glass.2", Street, new Vector3(22.7f, 1.38f, -3.22f), new Vector3(24.8f, 1.72f, -3.18f), "window_pane", 2.1f);

        // In the cellar: the pipes along the ceilings.
        b.Prop("cellar.pipes.coal", "cellar.coal", new Vector3(AX0, cellar + 2.4f, 5.9f), new Vector3(AX1, cellar + 2.6f, 6.1f), "pipes", 0.8f);
        b.Prop("cellar.pipes.boiler", "cellar.boiler", new Vector3(BX0, cellar + 2.4f, 3.4f), new Vector3(BX1, cellar + 2.6f, 3.6f), "pipes", 0.8f);
        b.Prop("cellar.pipes.down", "cellar.boiler", new Vector3(14.3f, cellar + 2f, 3.4f), new Vector3(14.5f, cellar + 2.5f, 3.6f), "pipes", 0.8f);
        b.Prop("coal.shovel", "cellar.coal", new Vector3(5f, cellar, 2.5f), new Vector3(5.5f, cellar + 0.35f, 3.4f), "hull_rust", 0.5f);

        // On the roof: pots on the stacks, a skylight, a pigeon loft, an aerial and a line of washing.
        float pots = FloorY(Roof) + 2.2f;
        foreach (float x in (float[])[7.4f, 8.2f, 15.4f, 16.2f])
        {
            b.Prop($"roof.pot.{x * 10f:0}", RoofMain, new Vector3(x, pots, 5.7f), new Vector3(x + 0.38f, pots + 0.55f, 6.08f), "hull_rust", 0.4f);
        }

        b.Prop("roof.skylight", RoofMain, new Vector3(18.4f, FloorY(Roof), 1.6f), new Vector3(20.6f, FloorY(Roof) + 0.55f, 3.4f), "window_lit", 1.8f);
        b.Prop("roof.loft", RoofMain, new Vector3(21.6f, FloorY(Roof), 9.6f), new Vector3(23.6f, FloorY(Roof) + 1.5f, 11.6f), "joinery", 1f);
        b.Prop("roof.aerial", RoofMain, new Vector3(4.4f, FloorY(Roof), 10.9f), new Vector3(4.48f, FloorY(Roof) + 3.6f, 10.98f), "gun_steel", 0.3f);
        b.Prop("roof.aerial.arm", RoofMain, new Vector3(3.9f, FloorY(Roof) + 3.2f, 10.92f), new Vector3(5f, FloorY(Roof) + 3.26f, 10.96f), "gun_steel", 0.3f);
        b.Prop("roof.vent", RoofMain, new Vector3(10.6f, FloorY(Roof), 9.8f), new Vector3(11.3f, FloorY(Roof) + 0.9f, 10.5f), "hull_plate", 0.6f);

        // On the roof: chimney stacks to fight round, and the skylights of the houses either side.
        float roof = FloorY(Roof);
        b.Prop("roof.stack.1", RoofMain, new Vector3(7.2f, roof, 5.2f), new Vector3(8.8f, roof + 2.2f, 6.8f), "concrete_wall", 1.2f);
        b.Prop("roof.stack.2", RoofMain, new Vector3(15.2f, roof, 5.2f), new Vector3(16.8f, roof + 2.2f, 6.8f), "concrete_wall", 1.2f);
        b.Prop("roof.tank", RoofMain, new Vector3(11f, roof, 0.5f), new Vector3(13f, roof + 1.3f, 2.1f), "hull_rust", 1f);

        // The houses either side and across the way: only looked at, from a window or the roof.
        float high = roof + 0.8f;
        b.Scenery("next.west", RoofMain, new Vector3(-24f, -0.3f, 0f), new Vector3(-0.05f, high - 0.6f, Depth), "concrete_wall", 3f);
        b.Scenery("next.east", RoofMain, new Vector3(Width + 0.05f, -0.3f, 0f), new Vector3(Width + 24f, high + 0.5f, Depth), "concrete_wall", 3f);
        b.Scenery("across.street", RoofMain, new Vector3(-24f, -0.3f, -21f), new Vector3(Width + 24f, high + 1f, -9.2f), "tenement", Storey);
        b.Scenery("across.yard", RoofMain, new Vector3(-24f, -0.3f, Depth + 8.2f), new Vector3(Width + 24f, high - 1f, Depth + 20f), "tenement", Storey);

        // The street lamps stand on posts.
        foreach (float x in (float[])[4f, 20f])
        {
            b.Prop($"street.post.{x:0}", Street, new Vector3(x - 0.08f, 0f, -4.58f), new Vector3(x + 0.08f, 4.5f, -4.42f), "hull_rust", 0.5f);
        }
    }

    /// <summary>Seconds of holding Use at the stove to burn the papers. A first guess: long enough to have to buy.</summary>
    public const float BurnSeconds = 10f;

    private static void BuildPeople(LevelBuilder b)
    {
        // Corvane's men. Each waits out of sight for his wave (SiegeDef), then comes for you.
        void Man(string id, string room, float x, float y, float z, float yaw, int wave, bool leader = false) =>
            b.Guard(id, room, new Vector3(x, y, z), yaw, new GuardDef(leader ? GuardKind.Officer : GuardKind.Soldier, Wave: SiegeDef.FirstWave + wave, Hidden: true), leader ? "hired_hat" : "hired");

        for (int i = 0; i < StreetMen; i++)
        {
            Man($"street.{i + 1}", Street, 4.5f + i * 1.4f, 0f, -3.2f - i % 2 * 1.6f, 180f, wave: 0, leader: i == 2);
        }

        for (int i = 0; i < YardMen; i++)
        {
            Man($"yard.{i + 1}", Yard, 5.5f + i * 1.5f, 0f, Depth + 3f + i % 2 * 1.6f, 0f, wave: 1, leader: i == 1);
        }

        for (int i = 0; i < CellarMen; i++)
        {
            Man($"cellar.{i + 1}", "cellar.coal", 5.4f + i * 1.5f, FloorY(Cellar), 9.6f, 0f, wave: 1);
        }

        for (int i = 0; i < RoofMen; i++)
        {
            Man($"roof.{i + 1}", RoofMain, 18f + i % 3 * 1.6f, FloorY(Roof), 8.6f + i / 3 * 1.6f, 90f, wave: 2, leader: i == 0);
        }

        // The caretaker, in the back room of flat 2. He will not leave his house; keep them off him.
        b.Person(Caretaker, Room(1, "b.back"), new Vector3(18.4f, FloorY(1), 10.2f), 90f, "traveller", FigureRole.Civilian);

        // You come in by the street door with the papers still to burn.
        Vector3 start = new(8f, 0f, 2.6f);
        b.Pad(StartPad, Room(Ground, "a.front"), start, 180f);
        b.Pad(HalcyonRig.StartPad, Room(Ground, "a.front"), start, 180f);
    }

    private static void BuildMission(LevelBuilder b) => b.Mission = new MissionDef("Safehouse")
    {
        Place = "Number 14, the old town",
        When = "0540 hours. First light",
        Briefing =
        [
            "The handover never happened, and now they know the house. Corvane's people are in the street; there will be more behind and above before long.",
            "The office's papers are in a trunk on the top floor. Burn them. Hold the house until they have thrown everything they have at it, then go out through the cellar: the old culvert runs to the canal.",
            "The stairs take turns: neither goes all the way. To change floor you cross the flats.",
        ],
        Notes =
        [
            new DossierNote("hask", "Top floor, front room on the west side. All of it, in the stove. Do not read it first."),
            new DossierNote("marsh", "The caretaker is Herr Adler. He has kept that house for us for eleven years and he will not leave it. Please see that he is still in it tomorrow."),
            new DossierNote("quill", "Three door-knockers issued: set one by a landing door and it goes when they come through. The doors have bars. A bar holds about twenty seconds against a shoulder. Rifle and shotgun in the ground floor back room."),
        ],
        TargetSeconds = 330f,
        Loadout = [new LoadoutItem("halden_s")],
        Kit = [.. Enumerable.Repeat(ItemKind.Charge, ChargesCarried)],
        Objectives =
        [
            new ObjectiveDef("burn", ObjectiveKind.Use, "Burn the papers") { Targets = [Stove], Radio = "That's the lot. Now make them pay for the stairs." },
            new ObjectiveDef("hold", ObjectiveKind.Hold, "Hold the house") { Radio = "They're pulling back. Cellar, now, before they think again." },
            new ObjectiveDef("caretaker", ObjectiveKind.Protect, "Save the caretaker") { Targets = [Caretaker], From = "secret" },
            new ObjectiveDef("floors", ObjectiveKind.Avoid, "Lose none of the three floors") { Rule = AvoidRule.LoseGround, From = "covert" },
            new ObjectiveDef("out", ObjectiveKind.Escape, "Leave by the cellar") { Targets = [Culvert] },
        ],
    };
}
