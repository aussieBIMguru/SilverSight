using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Input;
using SilverSight.Sim.World;
using SilverSight.Tests.Actors;

namespace SilverSight.Tests.World;

/// <summary>
/// The world's edges and limits (R10's review): a look that leaves the level sees nothing, light passes
/// glass, a door left open stays open, a body on a prop's face stays a number, and a big level is still heard in.
/// </summary>
public sealed class EdgeOfTheWorldTests
{
    private const float Step = 1f / 60f;

    /// <summary>
    /// Two open-sky decks, north and south, with a hut between them that joins neither: a rail on each
    /// deck's inner edge, and sea (nothing) in the gap either side of the hut.
    /// </summary>
    private static Level DecksAcrossAGap()
    {
        LevelBuilder b = new("gap");
        b.Box("north", 0f, 0f, 10f, 4f, 0f, 3f, TestLevels.Look, r => r with { OpenSky = true, RailEdges = [LevelBuilder.South] });
        b.Box("south", 0f, 8f, 10f, 12f, 0f, 3f, TestLevels.Look, r => r with { OpenSky = true, RailEdges = [LevelBuilder.North] });
        b.Box("west", -4f, 0f, 0f, 12f, 0f, 3f, TestLevels.Look, r => r with { OpenSky = true });
        b.Link("north", "west");
        b.Link("south", "west");
        return TestLevels.Built(b);
    }

    [Fact]
    public void ALookThatLeavesTheLevel_SeesNothingBeyond_ThoughABulletStillFliesFree()
    {
        Level level = DecksAcrossAGap();
        LevelState state = new(level);
        Vector3 onNorth = new(5f, 1.6f, 2f), onSouth = new(5f, 1.6f, 10f);

        // Straight across the gap, over both rails: the line leaves the rooms, so nothing is seen. The
        // picture is drawn through portals and would not show the far deck this way either.
        Assert.False(level.HasLineOfSight(state, onNorth, onSouth));

        // Round by the west deck every step of the line is inside a room, and it is seen.
        Vector3 westNorth = new(-2f, 1.6f, 2f), westSouth = new(-2f, 1.6f, 10f);
        Assert.True(level.HasLineOfSight(state, onNorth, westNorth));
        Assert.True(level.HasLineOfSight(state, westNorth, westSouth));
        Assert.True(level.HasLineOfSight(state, westSouth, onSouth));

        // A bullet over the rail still hits nothing: it is gone, out to sea.
        Assert.False(level.RayCast(state, onNorth, Vector3.UnitZ, 100f, -1, out _));
    }

    [Fact]
    public void FromAboveAnOutdoorWall_YouCannotSeeIntoTheBuildingBehindIt()
    {
        // An open yard whose walls are 3 m high, and a room beyond its east wall that it doesn't join.
        LevelBuilder b = new("yard");
        b.Box("yard", 0f, 0f, 10f, 10f, 0f, 3f, TestLevels.Look, r => r with { OpenSky = true });
        b.Box("inside", 10.3f, 0f, 16f, 10f, 0f, 3f, TestLevels.Look);
        b.Box("porch", 0f, 10f, 16f, 12f, 0f, 3f, TestLevels.Look, r => r with { OpenSky = true });
        b.Link("yard", "porch");
        b.Link("inside", "porch");
        b.Prop("container", "yard", new Vector3(7f, 0f, 3f), new Vector3(9f, 2.4f, 7f), "hull_rust");
        Level level = TestLevels.Built(b);
        LevelState state = new(level);

        // Standing on the container the eye is at four metres: above the top of the yard's wall.
        Vector3 eye = new(8f, 4f, 5f), guardInside = new(13f, 1.6f, 5f);

        Assert.False(level.HasLineOfSight(state, eye, guardInside));
        Assert.False(level.HasLineOfSight(state, guardInside, eye));
    }

    [Fact]
    public void ALookFromNowhere_SeesNothing()
    {
        Level level = TestLevels.OneRoom();

        Assert.False(level.HasLineOfSight(new LevelState(level), new Vector3(50f, 1f, 50f), new Vector3(5f, 1f, 5f)));
    }

    [Fact]
    public void ARayGivenTheWrongRoom_IsWalkedFromTheRightOne()
    {
        Level level = TestLevels.TwoRooms();
        LevelState state = new(level);
        int west = level.RoomIndex("west"), east = level.RoomIndex("east");
        Vector3 inEast = new(3f, 1f, 1f);

        // Told it starts in the west room, a ray that really starts in the east one still finds the east
        // room's own far wall, at the right distance.
        Assert.True(level.RayCast(state, inEast, Vector3.UnitX, 20f, west, out RayHit hit));
        Assert.Equal(RayHitKind.Wall, hit.Kind);
        Assert.Equal(east, hit.Room);
        Assert.Equal(3.3f, hit.Distance, 2);
    }

    [Fact]
    public void GlassCastsNoShadow_WholeOrBroken()
    {
        static Level WithAPane(bool glass) => TestLevels.OneRoom(
            b =>
            {
                b.Lamp("lamp", "room", new Vector3(2f, 2f, 5f), Vector3.One, 12f);
                if (glass)
                {
                    b.Glass("pane", "room", new Vector3(4.98f, 0f, 0f), new Vector3(5.02f, 3f, 10f));
                }
                else
                {
                    b.Prop("wall", "room", new Vector3(4.98f, 0f, 0f), new Vector3(5.02f, 3f, 10f), "crate_wood");
                }
            },
            r => r with { Ambient = Vector3.Zero });

        Vector3 beyond = new(8f, 1f, 5f);
        Level clear = WithAPane(glass: true), solid = WithAPane(glass: false);
        int room = 0;

        Vector3 throughGlass = LightSampler.At(clear, new LevelState(clear), beyond, Vector3.Zero, room);
        Vector3 behindWood = LightSampler.At(solid, new LevelState(solid), beyond, Vector3.Zero, room);

        Assert.True(throughGlass.X > 0.1f, "the lamp should light what is behind the pane");
        Assert.Equal(0f, behindWood.X);
        Assert.True(LightSampler.ForCharacter(clear, new LevelState(clear), beyond, room, out _).X > 0.1f);
    }

    [Fact]
    public void ADoorThatStartsOpen_StaysOpenUntilSomeoneUsesIt()
    {
        Level level = TestLevels.TwoRooms(new DoorDef(DoorKind.Slide, "door_metal", HoldSeconds: 1f, StartsOpen: true));
        LevelState state = new(level);
        Doors doors = new(level, state);
        Assert.Equal(DoorPhase.Open, doors.Phase(0));

        for (int i = 0; i < 60 * 20; i++)
        {
            doors.Step(Step, []);
        }

        Assert.Equal(DoorPhase.Open, doors.Phase(0));
        Assert.Equal(1f, state.DoorOpen[0]);

        // Shut it and open it again, and from then on it is an ordinary door: it shuts itself after its hold.
        doors.Use(0);
        for (int i = 0; i < 60 * 2; i++)
        {
            doors.Step(Step, []);
        }

        Assert.Equal(DoorPhase.Closed, doors.Phase(0));
        doors.Use(0);
        for (int i = 0; i < 60 * 4; i++)
        {
            doors.Step(Step, []);
        }

        Assert.Equal(DoorPhase.Closed, doors.Phase(0));
    }

    [Fact]
    public void ABodyWithItsCentreExactlyOnACratesFace_IsPushedOut_NotLost()
    {
        Level level = TestLevels.OneRoom(b => b.Prop("crate", "room", new Vector3(4f, 0f, 4f), new Vector3(6f, 1.5f, 6f), "crate_wood"));
        BodyCollider collider = new();
        BodyShape shape = new(0.3f, 1.8f, 0.4f);

        foreach (Vector2 onFace in new[] { new Vector2(4f, 5f), new Vector2(6f, 5f), new Vector2(5f, 4f), new Vector2(5f, 6f), new Vector2(4f, 4f) })
        {
            Vector2 velocity = Vector2.Zero;
            collider.Gather(level, new LevelState(level), onFace, 0f, shape, 0, 0.6f);
            Vector2 plan = collider.PushOut(level, onFace, 0f, shape, ref velocity);

            Assert.False(float.IsNaN(plan.X) || float.IsNaN(plan.Y), $"from {onFace} the body ended nowhere");
            bool clear = plan.X <= 4f - 0.29f || plan.X >= 6f + 0.29f || plan.Y <= 4f - 0.29f || plan.Y >= 6f + 0.29f;
            Assert.True(clear, $"from {onFace} the body ended at {plan}, still in the crate");
        }
    }

    [Fact]
    public void PushedOffAGuardAgainstAWall_ThePlayerStaysInTheLevel_AndCanWalkAway()
    {
        // The player starts wedged between a guard and the north wall, overlapping him.
        Level level = GuardWorld.Hall(b => b.Guard("g", "hall", new Vector3(20f, 0f, 0.62f), 0f, new GuardDef(Dummy: true)));
        GameSim sim = GuardWorld.Start(level, new Vector3(20f, 0f, 0.36f));

        GuardWorld.Run(sim, 1f);

        Assert.True(sim.Player.Room >= 0);
        Assert.True(sim.Player.Position.Z >= sim.Player.Tuning.Radius - 0.02f, $"the player is at {sim.Player.Position}, in the wall");
        Assert.False(float.IsNaN(sim.Player.Position.X));

        // Facing east along the wall, they can still walk.
        float before = sim.Player.Position.X;
        GuardWorld.Run(sim, 1f, new PlayerCommand(new Vector2(0f, 1f), 0f, 0f, CommandButtons.None));
        Assert.True(MathF.Abs(sim.Player.Position.X - before) > 1f, "the player couldn't move");
    }

    [Fact]
    public void APortalThatReachesOutsideItsRooms_IsReported()
    {
        static LevelDef WithPortal(float sill, float head) => new()
        {
            Id = "portal-check",
            Rooms =
            [
                new RoomDef { Id = "low", Outline = [new(0f, 0f), new(4f, 0f), new(4f, 4f), new(0f, 4f)], FloorY = 0f, CeilingY = 3f, Look = TestLevels.Look },
                new RoomDef { Id = "high", Outline = [new(4f, 0f), new(8f, 0f), new(8f, 4f), new(4f, 4f)], FloorY = 1f, CeilingY = 5f, Look = TestLevels.Look },
            ],
            Portals = [new PortalDef { Id = "p", RoomA = "low", RoomB = "high", A = new(4f, 1f), B = new(4f, 3f), SillY = sill, HeadY = head }],
        };

        Assert.Empty(Level.Build(WithPortal(1f, 3f)).Problems);
        Assert.Contains(Level.Build(WithPortal(0f, 3f)).Problems, p => p.Contains("outside its rooms", StringComparison.Ordinal));
        Assert.Contains(Level.Build(WithPortal(1f, 4f)).Problems, p => p.Contains("outside its rooms", StringComparison.Ordinal));
    }

    [Fact]
    public void InALevelOfHundredsOfRooms_SoundIsStillHeard_AndNothingThrows()
    {
        // Four hundred thin rooms in a row: more than the old limit of 256.
        LevelBuilder b = new("long");
        IReadOnlyList<string> rooms = b.Steps("r", Vector2.Zero, Vector2.UnitX, Vector2.UnitY, 3f, 400, 0.5f, 0f, 0f, 3f, TestLevels.Look);
        Level level = TestLevels.Built(b);
        LevelState state = new(level);
        int first = level.RoomIndex(rooms[0]), last = level.RoomIndex(rooms[^1]), near = level.RoomIndex(rooms[^3]);
        Vector3 source = new(199.75f, 1f, 1.5f);

        // Heard from two rooms away; and asked about from the far end, an answer and not an exception.
        Assert.True(SoundPaths.Heard(level, state, source, last, 30f, new Vector3(198.75f, 1f, 1.5f), near).Strength > 0f);
        Assert.Equal(0f, SoundPaths.Heard(level, state, source, last, 30f, new Vector3(0.25f, 1f, 1.5f), first).Strength);
    }
}
