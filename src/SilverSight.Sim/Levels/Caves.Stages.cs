using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The set pieces along the way: the signal lamp on the beach, the landing stage in the sea cave, the
// rockfall that shuts the gallery, the chasm and its two roped spans, the back door and what is behind
// it, and the tide.
public static partial class Caves
{
    /// <summary>The lamp the shore watch signal the base with: lit by the alarm, and out for good once shot.</summary>
    public const string SignalLamp = "signal.lamp";

    /// <summary>The shore watch's alarm, on the rock under the lamp.</summary>
    public const string BeachAlarm = "alarm.beach";

    /// <summary>What the camera brings away from the landing stage, and the place it is photographed at.</summary>
    public const string ManifestPhoto = "caves.manifest", ManifestSpot = "landing.manifest.spot";

    /// <summary>The rockfall across the gallery's neck, as the thing a blast takes away, and where its charge goes.</summary>
    public const string Rockfall = "rockfall", RockfallCharge = "rockfall.charge";

    /// <summary>The back door's leaf, as the thing a blast takes away, and where its charge goes.</summary>
    public const string DoorLeaf = "backdoor.leaf", DoorCharge = "backdoor.charge";

    /// <summary>The room behind the back door: stepping into it is the end of the mission, and the start of the next.</summary>
    public const string Threshold = "lair.threshold";

    /// <summary>
    /// Seconds from setting the charge on the back door to the bang: the door is too thick for anything
    /// quicker, and the garrison come for it in that time. A first guess.
    /// </summary>
    public const float DoorFuseSeconds = 45f;

    /// <summary>The two spans over the chasm, each from its north edge to its south.</summary>
    public const float SpanWestZ0 = 26f, SpanWestZ1 = 27.8f, SpanEastZ0 = 44f, SpanEastZ1 = 45.8f;

    /// <summary>The height of the roof over the chasm.</summary>
    public const float ChasmRoofY = ChasmY + 10.5f;

    /// <summary>The ids of the rooms that are the two spans.</summary>
    public const string SpanWest = "chasm.west.span", SpanEast = "chasm.east.span";

    /// <summary>The middle of the back door in plan, and how wide and high its opening is.</summary>
    public const float DoorZ = 41f, DoorWidth = 3.6f, DoorHeight = 3f;

    /// <summary>How high the tide comes, and how long it takes: over the gallery's roof, in seven minutes. First guesses.</summary>
    public const float TideHighY = 2.3f, TideRiseSeconds = 420f, TideStartSeconds = 20f;

    /// <summary>The height the water waits at on Agent until the rockfall is passed: over the knee, so it slows and never drowns.</summary>
    public const float TideHoldY = CaveY + 0.75f;

    private static void BuildStages(Site s)
    {
        BuildSignal(s);
        BuildLanding(s);
        BuildRockfall(s);
        BuildChasm(s);
        BuildDoor(s);
        BuildAlarms(s);
    }

    /// <summary>
    /// An alarm at each post inside, so that a man who has seen you has one of his own to run to and does
    /// not set off for the beach: on the sea cave's east pillar, the hall's wall, the crystal, the door's pillar.
    /// </summary>
    private static void BuildAlarms(Site s)
    {
        (string Id, float X, float Z, float RoomX, float RoomZ)[] alarms =
        [
            ("alarm.cave", 68.8f, 41f - 0.03f, 68.8f, 40.4f), ("alarm.hall", 136.4f, 24f + 0.03f, 136.4f, 24.6f),
            ("alarm.crystal", 201f + 0.03f, 47.2f, 201.6f, 47.2f), ("alarm.door", 228f + 0.03f, 38.8f, 228.6f, 38.8f),
        ];
        foreach ((string id, float x, float z, float roomX, float roomZ) in alarms)
        {
            s.Builder.Button(id, s.At(roomX, roomZ, id), new Vector3(x, s.Y(roomX, roomZ) + 1.3f, z), ButtonAction.Alarm, "button_hurt");
        }
    }

    /// <summary>The tide: it turns when you are inside the sea cave, and fills the cave and the gallery behind you.</summary>
    private static TideDef BuildTide() => new()
    {
        Box = [CliffX, 0f, 132f, LandZ],
        StartBox = [48f, 0f, 132f, LandZ],
        // A hair over the sea, so that inside the cave it is this water that is seen and not the sea's own sheet.
        LowY = SeaY + 0.02f,
        HighY = TideHighY,
        StartSeconds = TideStartSeconds,
        RiseSeconds = TideRiseSeconds,
        HoldY = TideHoldY,
        HoldUntilBox = [RockfallX + 2.2f, 0f, LandX, LandZ],
        HoldUpto = "agent",
        TurnMessage = "THE TIDE HAS TURNED: THE SEA IS COMING IN BEHIND YOU",
        Marks =
        [
            new TideMark(CaveY + 0.5f, "THE WATER IS AT YOUR KNEES"),
            new TideMark(CaveY + 1.1f, "THE WATER IS AT YOUR WAIST: GET THROUGH THE GALLERY"),
            new TideMark(CaveY + 1.7f, "THE GALLERY IS GOING UNDER"),
        ],
    };

    /// <summary>The signal lamp on its post under the cliff, and the alarm on the rock beside it.</summary>
    private static void BuildSignal(Site s)
    {
        LevelBuilder b = s.Builder;
        const float x = 30f, z = 14.6f;
        string room = s.At(x, z, SignalLamp);
        float foot = s.Y(x, z);
        b.Prop("signal.post", room, new Vector3(x - 0.14f, foot - 0.3f, z - 0.14f), new Vector3(x + 0.14f, foot + 4.4f, z + 0.14f), "wood_dark", 1f);

        // The lamp's housing is solid, so a bullet strikes it: that is how a lamp is shot out.
        b.Prop("signal.housing", room, new Vector3(x - 0.3f, foot + 4.4f, z - 0.3f), new Vector3(x + 0.3f, foot + 5f, z + 0.3f), "crate_metal", 0.6f);
        b.MovingLight(new MovingLightDef
        {
            Id = SignalLamp, Room = room, Position = new Vector3(x - 0.32f, foot + 4.7f, z), Kind = MovingLightKind.Sweep, Colour = new Vector3(2.2f, 2.1f, 1.7f), Range = 70f,
            ConeDegrees = 26f, YawDegrees = 90f, PitchDegrees = -6f, SweepDegrees = 50f, PeriodSeconds = 5f, OnAlarm = true, Spotlight = true,
        });

        // The alarm: on the south face of the rock the lamp stands by.
        string rock = s.At(33.5f, 20f, BeachAlarm);
        b.Button(BeachAlarm, rock, new Vector3(33.5f, s.Y(33.5f, 20f) + 1.3f, 19.5f + 0.03f), ButtonAction.Alarm, "button_hurt");
    }

    /// <summary>The landing stage in the sea cave's north bay: a jetty, a boat tied up to it, and a crate with the manifest on it.</summary>
    private static void BuildLanding(Site s)
    {
        LevelBuilder b = s.Builder;
        const float deck = CaveY + 0.6f;
        string room = s.Yard.Holding(53f, 18.6f, 64.4f, 21.4f);
        if (room.Length == 0)
        {
            s.Trouble.Add("The landing stage is not on one piece of ground.");
            return;
        }

        b.Prop("landing.jetty", room, new Vector3(53f, CaveY - 0.2f, 18.6f), new Vector3(64.4f, deck, 20.6f), "bridge_planks", 1.6f);
        b.Prop("landing.boat", room, new Vector3(55f, CaveY - 0.2f, 20.9f), new Vector3(59.6f, CaveY + 0.55f, 21.4f + 0.9f), "ship_hull", 2f);
        b.Crate("landing.crate.1", room, new Vector3(61.6f, deck, 19f), new Vector3(62.6f, deck + 0.8f, 20f));
        b.Prop("landing.crate.2", room, new Vector3(62.9f, deck, 19.3f), new Vector3(64.1f, deck + 1.1f, 20.5f), "crate_stencil", 1.2f);
        b.Prop("landing.board", room, new Vector3(63.15f, deck + 0.35f, 20.5f), new Vector3(63.85f, deck + 1.05f, 20.53f), "manifest", 0.7f);
        b.Device(new DeviceDef
        {
            Id = ManifestSpot, Room = room, Position = new Vector3(63.5f, deck + 0.7f, 20.57f), Kind = DeviceKind.PlantSpot, Plant = ItemKind.Camera, Holds = ManifestPhoto,
        });
    }

    /// <summary>The rockfall: one mass of broken rock from wall to wall and floor to roof, and the place its charge goes.</summary>
    private static void BuildRockfall(Site s)
    {
        LevelBuilder b = s.Builder;
        string room = s.Yard.Holding(RockfallX + 0.05f, 29.05f, RockfallX + 1.6f, 32.95f);
        if (room.Length == 0)
        {
            s.Trouble.Add("The rockfall is not on one piece of ground.");
            return;
        }

        float roof = b.RoomOf(room)?.CeilingY ?? CaveY + 2.6f;
        b.Barrier(Rockfall, room, new Vector3(RockfallX + 0.1f, CaveY - 0.2f, 29f), new Vector3(RockfallX + 1.5f, roof, 33f), "rockfall", 2f);
        b.Device(new DeviceDef
        {
            Id = RockfallCharge, Room = room, Position = new Vector3(RockfallX + 0.06f, CaveY + 1.1f, 31f), Kind = DeviceKind.PlantSpot, Plant = ItemKind.Charge, FuseSeconds = 0f, Needed = true,
        });
    }

    /// <summary>The chasm: two drops with a span of planks and rope across each, and the island of rock between them.</summary>
    private static void BuildChasm(Site s)
    {
        Drop(s, "chasm.west", ChasmWestX0, ChasmWestX1, SpanWestZ0, SpanWestZ1);
        Drop(s, "chasm.east", ChasmEastX0, ChasmEastX1, SpanEastZ0, SpanEastZ1);
    }

    /// <summary>
    /// One drop. Its floor is far below; the span across it is a room of its own at the rims' height, and
    /// the drop either side of the span is seen into and shot across and never walked into: a rope runs
    /// along every edge of it.
    /// </summary>
    private static void Drop(Site s, string id, float x0, float x1, float spanZ0, float spanZ1)
    {
        LevelBuilder b = s.Builder;
        RoomDef Deep(RoomDef room) => room with
        {
            Ambient = Dark, Fog = new FogDef(CaveBlack, 5f, 44f), LightCell = 3f, TextureMetres = 3f, RailHeight = 0.04f, RailTexture = "rope_rail", Echo = 0.95f,
        };

        string north = b.Box(id + ".north", x0, ChasmNorth, x1, spanZ0, PitY, ChasmRoofY, Rock, Deep);
        string span = b.Box(id + ".span", x0, spanZ0, x1, spanZ1, ChasmY, ChasmRoofY, new RoomLook("cave_rock", "bridge_planks", "cave_rock"),
            room => Deep(room) with { RailHeight = 1f, TextureMetres = 1.6f });
        string south = b.Box(id + ".south", x0, spanZ1, x1, ChasmSouth, PitY, ChasmRoofY, Rock, Deep);
        // A rope along the span's north side and nothing along its south (R29: it could not be fallen
        // from, and was a corridor with ropes). Step off the open side and it is the whole drop.
        b.Link(north, span, fence: true);
        b.Link(span, south);
        foreach (float x in (float[])[x0 + 0.12f, x1 - 0.12f])
        {
            b.Scenery($"{id}.post.north.{x:0}", span, new Vector3(x - 0.07f, ChasmY, spanZ0 + 0.02f), new Vector3(x + 0.07f, ChasmY + 1.25f, spanZ0 + 0.16f), "wood_dark", 1f);
            b.Scenery($"{id}.post.south.{x:0}", span, new Vector3(x - 0.07f, ChasmY, spanZ1 - 0.16f), new Vector3(x + 0.07f, ChasmY + 0.55f, spanZ1 - 0.02f), "wood_dark", 1f);
        }

        // The rope that was on the south side: broken, its two ends hanging from the posts.
        b.Scenery(id + ".rope.west", south, new Vector3(x0 + 0.1f, ChasmY - 1.5f, spanZ1 + 0.01f), new Vector3(x0 + 0.16f, ChasmY + 0.5f, spanZ1 + 0.07f), "rope_rail", 1f);
        b.Scenery(id + ".rope.east", south, new Vector3(x1 - 0.16f, ChasmY - 2.2f, spanZ1 + 0.01f), new Vector3(x1 - 0.1f, ChasmY + 0.5f, spanZ1 + 0.07f), "rope_rail", 1f);

        // What holds the span up: two beams under it, seen from either rim.
        b.Scenery(id + ".beam.north", north, new Vector3(x0, ChasmY - 0.45f, spanZ0 - 0.2f), new Vector3(x1, ChasmY - 0.12f, spanZ0 - 0.02f), "wood_dark", 1.5f);
        b.Scenery(id + ".beam.south", south, new Vector3(x0, ChasmY - 0.45f, spanZ1 + 0.1f), new Vector3(x1, ChasmY - 0.12f, spanZ1 + 0.3f), "wood_dark", 1.5f);

        // The glow from below: what the volcano is.
        // It is deeper than it was, so the glow is stronger and there is more of it up the walls.
        for (int i = 0; i < 3; i++)
        {
            b.BareLamp($"{id}.glow.north.{i + 1}", north, new Vector3((x0 + x1) / 2f, PitY + 1.5f + i * 5f, ChasmNorth + (spanZ0 - ChasmNorth) * (0.25f + 0.25f * i)), DeepGlow * (2.4f - 0.4f * i), 23f);
            b.BareLamp($"{id}.glow.south.{i + 1}", south, new Vector3((x0 + x1) / 2f, PitY + 1.5f + i * 5f, spanZ1 + (ChasmSouth - spanZ1) * (0.25f + 0.25f * i)), DeepGlow * (2.4f - 0.4f * i), 23f);
        }

        // The floor of it: molten, far down. Ledges of rock stand out of the walls on the way.
        b.Change(north, room => room with { Look = room.Look with { Floor = "flame_glow" }, Ambient = new Vector3(0.14f, 0.05f, 0.03f) });
        b.Change(south, room => room with { Look = room.Look with { Floor = "flame_glow" }, Ambient = new Vector3(0.14f, 0.05f, 0.03f) });
        for (int i = 0; i < 6; i++)
        {
            bool inNorth = i % 2 == 0;
            float z0 = inNorth ? ChasmNorth : spanZ1 + 1f, z1 = inNorth ? spanZ0 - 1f : ChasmSouth;
            float z = z0 + (z1 - z0) * (0.15f + 0.7f * Chance(i, (int)x0, 61)), y = PitY + 2f + Chance(i, (int)x0, 62) * 11f;
            bool west = Chance(i, (int)x0, 63) < 0.5f;
            float reach = 0.8f + Chance(i, (int)x0, 64) * 1.4f;
            b.Scenery($"{id}.ledge.{i + 1}", inNorth ? north : south, new Vector3(west ? x0 : x1 - reach, y, z - 1.2f), new Vector3(west ? x0 + reach : x1, y + 0.7f + Chance(i, (int)x0, 65), z + 1.2f), "cave_rock", 2f, Chance(i, (int)x0, 66) * 14f - 7f);
        }

        // Every piece of ground along either side: roped off from the drop, open to the span.
        foreach (string ground in b.RoomIds.Where(room => room.StartsWith("ground", StringComparison.Ordinal)).ToArray())
        {
            if (b.RoomOf(ground) is not RoomDef def)
            {
                continue;
            }

            float west = def.Outline.Min(point => point.X), east = def.Outline.Max(point => point.X);
            float top = def.Outline.Min(point => point.Y), bottom = def.Outline.Max(point => point.Y);
            if (MathF.Abs(east - x0) > 0.02f && MathF.Abs(west - x1) > 0.02f)
            {
                continue;
            }

            bool Beside(float from, float to) => MathF.Min(bottom, to) - MathF.Max(top, from) > 0.1f;
            if (Beside(ChasmNorth, spanZ0))
            {
                b.Link(ground, north, fence: true);
            }

            if (Beside(spanZ0, spanZ1))
            {
                b.Link(ground, span);
            }

            if (Beside(spanZ1, ChasmSouth))
            {
                b.Link(ground, south, fence: true);
            }
        }
    }

    /// <summary>The back door: a steel leaf in the rock, the charge's place on it, and the lit passage of the base behind.</summary>
    private static void BuildDoor(Site s)
    {
        LevelBuilder b = s.Builder;
        string inside = b.Box(Threshold, DoorX + 0.6f, DoorZ - 2.6f, DoorX + 6f, DoorZ + 2.6f, DoorY, DoorY + 3.2f, Steel,
            room => room with { Ambient = new Vector3(0.2f, 0.22f, 0.24f), Fog = new FogDef(CaveBlack, 8f, 50f), TextureMetres = 2f, Hum = 0.6f });
        b.Lamp("threshold.lamp", inside, new Vector3(DoorX + 3.2f, DoorY + 3.05f, DoorZ), new Vector3(0.9f, 0.95f, 1f), 9f);
        string ground = s.At(DoorX - 0.4f, DoorZ, DoorLeaf);
        IReadOnlyList<string> way = b.Doorway(ground, inside, new Vector2(DoorX + 0.3f, DoorZ), DoorWidth, DoorHeight, Frame);
        if (way.Count == 0)
        {
            s.Trouble.Add("The back door has no way cut for it.");
            return;
        }

        b.Barrier(DoorLeaf, way[0], new Vector3(DoorX + 0.1f, DoorY, DoorZ - DoorWidth / 2f), new Vector3(DoorX + 0.5f, DoorY + DoorHeight, DoorZ + DoorWidth / 2f), "door_blast", DoorWidth);
        b.Device(new DeviceDef
        {
            Id = DoorCharge, Room = ground, Position = new Vector3(DoorX - 0.04f, DoorY + 1.2f, DoorZ), Kind = DeviceKind.PlantSpot, Plant = ItemKind.Charge, FuseSeconds = DoorFuseSeconds, Needed = true,
        });

        // What says this is theirs and not the mountain's (R29): a concrete face let into the rock round
        // the door, warning stripes up both sides and across the top, a notice, pipes, a grating to stand on.
        float face = DoorX - 0.06f, roofY = b.RoomOf(ground)?.CeilingY ?? DoorY + 6f;
        b.Scenery("backdoor.face.north", ground, new Vector3(face - 0.3f, DoorY, DoorZ - DoorWidth / 2f - 3.4f), new Vector3(face + 0.06f, roofY, DoorZ - DoorWidth / 2f - 0.3f), "concrete_wall", 2.5f);
        b.Scenery("backdoor.face.south", ground, new Vector3(face - 0.3f, DoorY, DoorZ + DoorWidth / 2f + 0.3f), new Vector3(face + 0.06f, roofY, DoorZ + DoorWidth / 2f + 3.4f), "concrete_wall", 2.5f);
        b.Scenery("backdoor.face.top", ground, new Vector3(face - 0.3f, DoorY + DoorHeight + 0.3f, DoorZ - DoorWidth / 2f - 0.3f), new Vector3(face + 0.06f, roofY, DoorZ + DoorWidth / 2f + 0.3f), "concrete_wall", 2.5f);
        b.Scenery("backdoor.stripe.north", ground, new Vector3(face - 0.36f, DoorY, DoorZ - DoorWidth / 2f - 0.3f), new Vector3(face + 0.06f, DoorY + DoorHeight + 0.3f, DoorZ - DoorWidth / 2f), "hazard_stripes", 0.6f);
        b.Scenery("backdoor.stripe.south", ground, new Vector3(face - 0.36f, DoorY, DoorZ + DoorWidth / 2f), new Vector3(face + 0.06f, DoorY + DoorHeight + 0.3f, DoorZ + DoorWidth / 2f + 0.3f), "hazard_stripes", 0.6f);
        b.Scenery("backdoor.stripe.top", ground, new Vector3(face - 0.36f, DoorY + DoorHeight, DoorZ - DoorWidth / 2f), new Vector3(face + 0.06f, DoorY + DoorHeight + 0.3f, DoorZ + DoorWidth / 2f), "hazard_stripes", 0.6f);
        b.Scenery("backdoor.notice", ground, new Vector3(face - 0.34f, DoorY + 1.3f, DoorZ - DoorWidth / 2f - 1.6f), new Vector3(face - 0.3f, DoorY + 2.1f, DoorZ - DoorWidth / 2f - 0.7f), "sign_danger", 0.9f);
        b.Scenery("backdoor.pipes", ground, new Vector3(face - 0.5f, DoorY + 3.7f, DoorZ - DoorWidth / 2f - 3.4f), new Vector3(face - 0.3f, DoorY + 4.2f, DoorZ + DoorWidth / 2f + 3.4f), "pipes", 1f);
        b.Scenery("backdoor.grating", ground, new Vector3(face - 3f, DoorY, DoorZ - DoorWidth / 2f - 0.4f), new Vector3(face - 0.3f, DoorY + 0.03f, DoorZ + DoorWidth / 2f + 0.4f), "grating", 1f);
        s.Kept.Add(new Vector2(DoorX, DoorZ));
        s.Kept.Add(new Vector2(DoorX, DoorZ - 3f));
        s.Kept.Add(new Vector2(DoorX, DoorZ + 3f));

        // The garrison's own way out to the door: a hatch at the end of the bent tunnel.
        string tunnel = s.At(233f, 16f, "sally.hatch");
        b.Prop("sally.hatch", tunnel, new Vector3(233.9f, DoorY, 14.6f), new Vector3(234f, DoorY + 2.2f, 17.4f), "hatch_steel", 2.8f);
    }
}
