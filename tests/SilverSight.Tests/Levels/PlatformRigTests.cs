using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Design;
using SilverSight.Sim.Input;
using System.Numerics;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>
/// Halcyon Platform as rebuilt to Gavin's map: the level is sound, it is what his notes ask for, and its
/// new rules hold: a loadout and a kit of its own, armour to find except on the hardest setting,
/// reinforcements who are not there until the alarm, and hostages who are saved at the helipad and gone.
/// </summary>
public sealed class PlatformRigTests(ITestOutputHelper output)
{
    private const float Step = 1f / 60f;

    private static Level Build(out List<string> problems)
    {
        problems = [];
        return Bays.BuildRig(PlatformRig.Bay, RigTime.Night, -1, problems);
    }

    [Fact]
    public void TheLevel_BuildsWithNoTrouble_AndTheCheckerFindsItPlayable()
    {
        LevelDef def = PlatformRig.Build(out IReadOnlyList<string> builderProblems);
        Level level = Level.Build(def);
        List<CheckProblem> found = LevelCheck.Problems(def);
        foreach (string problem in builderProblems.Concat(level.Problems).Concat(found.Select(p => p.ToString())))
        {
            output.WriteLine(problem);
        }

        Assert.Empty(builderProblems);
        Assert.Empty(level.Problems);
        Assert.True(LevelCheck.Playable(def));
    }

    [Fact]
    public void NothingSolidStandsInADoorway_AndTheCheckerSaysSoWhenSomethingDoes()
    {
        // Gavin, 23 Dec 2026: a bunk lay across the blue door and a floodlight's post stood in front of the hub's.
        List<CheckProblem> found = LevelCheck.Problems(PlatformRig.Build());
        Assert.DoesNotContain(found, problem => problem.Text.Contains("stands in the way", StringComparison.Ordinal));

        RoomLook look = new("concrete_wall", "floor_tiles", "ceiling_panels");
        LevelBuilder b = new("blocked");
        b.Box("west", 0f, 0f, 6f, 6f, 0f, 3f, look);
        b.Box("east", 6.3f, 0f, 12f, 6f, 0f, 3f, look);
        b.Doorway("west", "east", new Vector2(6.15f, 3f), 1.2f, 2.1f, look);
        b.Prop("bunk", "east", new Vector3(6.5f, 0f, 2.6f), new Vector3(7.4f, 0.5f, 4.6f), "crate_wood");
        b.Prop("clear", "east", new Vector3(6.5f, 0f, 0.2f), new Vector3(7.4f, 0.5f, 1.8f), "crate_wood");
        b.Prop("mat", "west", new Vector3(5f, 0f, 2.6f), new Vector3(5.9f, 0.05f, 3.4f), "crate_wood");
        b.Pad(LevelCheck.StartPad, "west", new Vector3(2f, 0f, 3f), 0f);

        List<CheckProblem> blocked = LevelCheck.Problems(b.Build());
        CheckProblem one = Assert.Single(blocked, problem => problem.Text.Contains("stands in the way", StringComparison.Ordinal));
        Assert.Contains("'bunk'", one.Text);
        Assert.Equal(CheckSeverity.Warning, one.Severity);
    }

    [Fact]
    public void TheRigsUndersideAndLegs_AreDrawnAsScenery_NotAsPartOfOneGantry()
    {
        // Gavin, 23 Dec 2026: the underside "clips out a lot" on the gantries. It was baked into one
        // gantry's mesh, and went whenever that gantry was out of view.
        Level level = Build(out _);
        Room gantry = level.Rooms[level.RoomIndex("gantry.a")];

        Assert.DoesNotContain("hull_plate", SilverSight.Game.Rendering.RoomMeshBuilder.Build(level, null, gantry).Lit.Keys);
        Dictionary<string, SilverSight.Engine.Rendering.MeshBuilder> scenery = SilverSight.Game.Rendering.RoomMeshBuilder.BuildScenery(level, gantry);
        Assert.True(scenery["hull_plate"].TriangleCount > 0);
        Assert.True(scenery["hull_rust"].TriangleCount > 0);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-90f)]
    [InlineData(180f)]
    [InlineData(90f)]
    public void FromTheLadderHead_EveryGantryIsInView_WhicheverWayYouLook(float yawDegrees)
    {
        // Gavin, 23 Dec 2026: "most of the rig pop in/out at the start on gantry". A walkway across the
        // water was only drawn while the join that leads to it was on screen.
        Level level = Build(out _);
        Vector3 eye = new(-2f, PlatformRig.LowerY + 1.6f, 19f);
        float yaw = yawDegrees * MathF.PI / 180f;
        Vector3 forward = new(-MathF.Sin(yaw), 0f, -MathF.Cos(yaw));
        Matrix4x4 view = Matrix4x4.CreateLookAt(eye, eye + forward, Vector3.UnitY);
        Matrix4x4 projection = Matrix4x4.CreatePerspectiveFieldOfView(MathF.PI / 3f, 16f / 9f, 0.05f, 400f);
        PortalView portals = new();
        portals.Flood(level, null, eye, level.RoomIndex("gantry.head"), view * projection);

        foreach (string room in (string[])["gantry.a", "gantry.c", "gantry.west", "gantry.plat.w", "gantry.east", "gantry.plat.e", PlatformRig.BoatRoom])
        {
            Assert.True(portals.IsVisible(level.RoomIndex(room)), $"'{room}' is not drawn looking {yawDegrees}.");
        }

        // Indoors nothing changes: from the hub with its doors shut, no gantry is drawn.
        LevelState shut = new(level);
        portals.Flood(level, shut, new Vector3(11f, 1.6f, 0f), level.RoomIndex("hub"), view * projection);
        Assert.False(portals.IsVisible(level.RoomIndex("gantry.a")));
    }

    [Fact]
    public void NothingCanLockYouOut_StartingAtTheBoat_WithTheCardsGuardsCarry()
    {
        Level level = Build(out List<string> problems);

        Assert.Empty(problems);
        Assert.Empty(SilverSight.Sim.Gear.LockCheck.Problems(level, PlatformRig.StartPad));
        Assert.Empty(new Mission(level, Difficulty.CovertAgent).Problems);
    }

    [Fact]
    public void ItIsTheMapGavinDrew_BoatLadderGantriesLowerRoomsStairHub_AndTheRoomsOffIt()
    {
        Level level = Build(out _);
        foreach (string room in (string[])[
            PlatformRig.BoatRoom, "gantry.a", "gantry.plat.w", "gantry.plat.e", "under.lobby", "under.store", "under.plant", "stair.top", "hub", "hub.held",
            "hub.guards", "barracks", "west.ante", "west.lab", "west.held", "west.terminal.room", "west.post", "vault", "deck.main", PlatformRig.PadRoom])
        {
            Assert.True(level.RoomIndex(room) >= 0, $"No room '{room}'.");
        }

        // Two stories of ladder, the sea just under the pontoon, and the main level well above the gantries.
        Assert.InRange(PlatformRig.LowerY - PlatformRig.PontoonY, 6f, 8f);
        Assert.InRange(PlatformRig.PontoonY - level.Def.Sky.SeaLevel, 0.3f, 1.2f);
        Assert.Contains(level.Def.Ladders, ladder => ladder.Room == PlatformRig.BoatRoom);

        // Four legs, a boat, and the rig's underside: scenery nobody can reach.
        Assert.Equal(4, level.Def.Props.Count(prop => prop.Id.StartsWith("rig.leg.", StringComparison.Ordinal) && prop.Scenery));
        Assert.Contains(level.Def.Props, prop => prop.Id == "boat.hull" && prop.Scenery);

        // The rooms under the rig have an outside: walls on all four sides of them and a bottom, none of it
        // across the lower door, and the underside leaves the stairwell open.
        PropDef[] shell = [.. level.Def.Props.Where(prop => prop.Id.StartsWith("rig.shell.", StringComparison.Ordinal) && prop.Scenery)];
        Assert.Equal(7, shell.Length);
        Assert.DoesNotContain(shell, prop => prop.Min.X < 10.5f && prop.Max.X > 10.5f && prop.Min.Z < 15.75f && prop.Max.Z > 15.75f && prop.Min.Y < PlatformRig.LowerY + 1f && prop.Max.Y > PlatformRig.LowerY + 1f);
        Assert.DoesNotContain(
            level.Def.Props, prop => prop.Id.StartsWith("rig.underside", StringComparison.Ordinal) && prop.Min.X < 10.5f && prop.Max.X > 10.5f && prop.Min.Z < 6f && prop.Max.Z > 6f);

        // Alarm buttons where the map has an A, and none on the gantries or below.
        string[] alarms = [.. level.Def.Buttons.Where(button => button.Action == ButtonAction.Alarm).Select(button => button.Room)];
        Assert.Equal(5, alarms.Length);
        Assert.DoesNotContain(alarms, room => room.StartsWith("gantry", StringComparison.Ordinal) || room.StartsWith("under", StringComparison.Ordinal));

        // The two cards are on guards, in the rooms the map names; nobody is a dummy and nobody stands idle.
        FigureDef blue = level.Def.Figures.Single(figure => figure.Guard?.Carries == CardLevel.Blue);
        FigureDef amber = level.Def.Figures.Single(figure => figure.Guard?.Carries == CardLevel.Amber);
        Assert.Equal("hub.guards", blue.Room);
        Assert.Equal("west.lab", amber.Room);
        Assert.DoesNotContain(level.Def.Figures, figure => figure.Guard is { Dummy: true });
        Assert.All(level.Def.Figures.Where(figure => figure.Guard is { Wave: 0 }), figure => Assert.NotEmpty(figure.Guard!.Route ?? []));
        Assert.Contains(level.Def.Figures, figure => figure.Guard is { Kind: GuardKind.Officer });
        Assert.Contains(level.Def.Figures, figure => figure.Guard is { Kind: GuardKind.Soldier });
    }

    [Theory]
    [InlineData("agent", true)]
    [InlineData("secret", true)]
    [InlineData("covert", false)]
    public void YouStartWithWhatTheMissionIssues_NoArmour_AndOneVestIsThereToFind_ExceptOnCovert(string difficulty, bool armourThere)
    {
        Level level = Build(out _);
        GameSim sim = Bays.NewSim(level, PlatformRig.Bay, Difficulty.Find(difficulty));

        // Silenced pistol, pistol, knife, three grenades (as it has always been played, whatever the loadout used to say: D-446); and the gadgets
        // already in your pockets.
        Assert.Equal(["halden_s", "wren9", "knife", "grenade"], sim.Weapons.Slots.Select(slot => slot.Definition.Id));
        Assert.Equal(3, sim.Weapons.Slots[3].Definition.MagazineSize);
        Assert.Equal(3, sim.Weapons.Slots[3].Magazine);
        Assert.Equal(sim.Weapons.Slots[0].Definition.MagazineSize, sim.Weapons.Slots[0].Magazine);
        Assert.True(sim.Devices.HasDecoder && sim.Devices.HasCopier && sim.Devices.HasJammer);
        Assert.Equal(1, sim.Devices.Charges);
        Assert.Equal(0f, sim.Vitals.Armour);

        int armour = level.Def.Items.ToList().FindIndex(item => item.Kind == ItemKind.Armour);
        Assert.True(armour >= 0);
        Assert.Equal(!armourThere, sim.Devices.ItemTaken[armour]);

        // Picked up, it is worn at once.
        sim.Devices.Give(ItemKind.Armour);
        sim.Step(PlayerCommand.Idle, Step);
        Assert.Equal(SilverSight.Sim.Player.PlayerVitals.MaxArmour, sim.Vitals.Armour);
    }

    [Fact]
    public void TheMenAnAlarmBrings_AreNowhereUntilItRings_ThenComeOutOfTheirDeadEnd()
    {
        Level level = Build(out _);
        GameSim sim = Bays.NewSim(level, PlatformRig.Bay, Difficulty.SecretAgent);
        int[] reserves = [.. Enumerable.Range(0, level.Figures.Count).Where(i => level.Figures[i].Def.Guard is { Wave: > 0 })];
        Assert.Equal(6, reserves.Length);
        Assert.All(reserves, figure => Assert.True(sim.Figures.States[figure].Absent));
        Assert.All(reserves, figure => Assert.False(sim.Figures.States[figure].Solid));

        // Absent, a bullet goes through where he would be.
        Vector3 at = sim.Figures.States[reserves[0]].Position + Vector3.UnitY;
        Assert.False(sim.Figures.RayCast(at + Vector3.UnitX * 3f, -Vector3.UnitX, 6f, sim.Seconds, out int struck, out _) && struck == reserves[0]);

        sim.Guards.RaiseAlarmAt(new Vector3(21f, 0f, 0f), level.RoomIndex("hub"), sim.Events);
        for (int i = 0; i < 60 * 40; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.Contains(reserves, figure => !sim.Figures.States[figure].Absent);
        Assert.Contains(reserves, figure => !sim.Figures.States[figure].Absent && Vector3.Distance(sim.Figures.States[figure].Position, level.Figures[figure].Def.Position) > 2f);
    }

    [Fact]
    public void DestroyingTheGenerator_IsTheObjective_AndNothingSaysItWasNeeded()
    {
        // Fails without the fix: the generator was marked as needed whole, so doing the Secret Agent
        // objective was answered with "DESTROYED: THAT WAS NEEDED" (first hostile review, 24 Dec 2026).
        Level level = Build(out _);
        GameSim sim = Bays.NewSim(level, PlatformRig.Bay, Difficulty.SecretAgent);
        sim.Guards.Frozen = true;
        int generator = level.Def.Devices.ToList().FindIndex(device => device.Id == "under.generator");
        Assert.False(level.Def.Devices[generator].Needed);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("generator"));

        Assert.True(sim.Devices.OnBlast(generator, sim.Events, sim.Messages));
        sim.Step(PlayerCommand.Idle, Step);

        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("generator"));
        Assert.Contains("POWER OUT", sim.Messages);
        Assert.DoesNotContain(sim.Messages, message => message.Contains("NEEDED", StringComparison.Ordinal));
        Assert.DoesNotContain(sim.Events, simEvent => simEvent.Kind == SimEventKind.NeededThingDestroyed);

        // The generator and its charge spot stand outside the body that is drawn for it.
        PropDef body = level.Def.Props.Single(prop => prop.Id == "under.generator.body");
        foreach (string id in (string[])["under.generator", "under.spot.charge"])
        {
            Vector3 at = level.Def.Devices.Single(device => device.Id == id).Position;
            bool inside = at.X > body.Min.X && at.X < body.Max.X && at.Y > body.Min.Y && at.Y < body.Max.Y && at.Z > body.Min.Z && at.Z < body.Max.Z;
            Assert.False(inside, $"'{id}' is inside the generator's body.");
        }
    }

    [Theory]
    [InlineData("reader.blue")]
    [InlineData("reader.amber")]
    [InlineData("reader.vault")]
    public void AReaderShotOffTheWall_SealsItsDoor_AndSaysSo(string reader)
    {
        // Fails without the fix: the door was sealed for good and nothing was said. PLATFORM's own are steel since R61; these are not.
        Level level = Level.Build(PlatformSealedTests.WithoutSteel(Build(out _).Def));
        GameSim sim = Bays.NewSim(level, PlatformRig.Bay, Difficulty.Agent);
        sim.Guards.Frozen = true;
        int index = level.Def.Devices.ToList().FindIndex(device => device.Id == reader);
        int door = SilverSight.Sim.Gear.Devices.DoorNear(level, level.Def.Devices[index].Door!.Value);
        Assert.True(sim.State.DoorLocked[door]);

        Assert.True(sim.Devices.OnBlast(index, sim.Events, sim.Messages));

        // It unlocks nothing: breaking a reader is never a key.
        Assert.True(sim.State.DoorLocked[door]);
        Assert.Contains("READER DESTROYED: THE DOOR IS SEALED", sim.Messages);
    }

    [Fact]
    public void TheRoomsJoinAsTheMapHasThem_AndEveryManWithABeatReachesEveryPostOnIt()
    {
        Level level = Build(out _);
        RoutePlanner planner = new(level, new BodyShape(0.3f, 1.8f, 0.4f));
        RoutePath path = new();

        // From the head of the ladder: along the gantries to both platforms, in by the lower door, up the
        // stair to the hub, and from the hub to every room off it, the deck and the helipad.
        Vector3 head = new(-2f, PlatformRig.LowerY, 19f);
        (string Room, Vector3 At)[] reached =
        [
            ("gantry.plat.w", new Vector3(-8f, PlatformRig.LowerY, 6f)), ("gantry.plat.e", new Vector3(24f, PlatformRig.LowerY, 6f)),
            ("under.lobby", new Vector3(10.5f, PlatformRig.LowerY, 13.6f)), ("under.store", new Vector3(6.3f, PlatformRig.LowerY, 9f)),
            ("under.plant", new Vector3(14f, PlatformRig.LowerY, 9.6f)), ("hub", new Vector3(11f, 0f, 0f)), ("hub.held", new Vector3(3.5f, 0f, -5f)),
            ("hub.guards", new Vector3(17f, 0f, -5f)), ("barracks", new Vector3(-5f, 0f, 0f)), ("west.lab", new Vector3(-13.8f, 0f, -1.5f)),
            ("west.held", new Vector3(-13f, 0f, 3.6f)), ("west.ante", new Vector3(-14f, 0f, -6.5f)), ("west.terminal.room", new Vector3(-21f, 0f, -6f)),
            ("west.post", new Vector3(-28f, 0f, -6.5f)), ("vault", new Vector3(-28.4f, 0f, 5.2f)), ("deck.main", new Vector3(27f, 0f, 0f)),
            (PlatformRig.PadRoom, new Vector3(36f, 0f, 0f)),
        ];
        foreach ((string room, Vector3 at) in reached)
        {
            Assert.True(planner.Plan(head, level.RoomIndex("gantry.head"), at, level.RoomIndex(room), path), $"No way from the ladder's head to '{room}'.");
        }

        // The new furniture leaves every beat walkable: with the player shut in the dark at the far end of
        // the vault, each man on duty gets to each of his posts.
        GameSim sim = Bays.NewSimAt(level, PlatformRig.Bay, Difficulty.Agent, new Vector3(-28.4f, 0f, 5.4f), 0f);
        GuardState[] walkers = [.. sim.Guards.All.Where(guard => guard.Def is { Wave: 0, Route.Length: > 0 })];
        Assert.Equal(18, walkers.Length);
        Vector3[][] posts = [.. walkers.Select(guard => guard.Def.Route!.Select(id => level.FindPad(id)!.Position).ToArray())];
        float[][] nearest = [.. posts.Select(list => list.Select(_ => float.MaxValue).ToArray())];
        for (int i = 0; i < 60 * 240; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Crouch }, Step);
            for (int w = 0; w < walkers.Length && i % 10 == 0; w++)
            {
                Vector3 at = sim.Figures.States[walkers[w].Figure].Position;
                for (int p = 0; p < posts[w].Length; p++)
                {
                    nearest[w][p] = MathF.Min(nearest[w][p], Vector3.Distance(at, posts[w][p]));
                }
            }
        }

        Assert.False(sim.Guards.AlarmOn);
        for (int w = 0; w < walkers.Length; w++)
        {
            for (int p = 0; p < posts[w].Length; p++)
            {
                Assert.True(nearest[w][p] < 1f, $"'{walkers[w].Id}' never got nearer than {nearest[w][p]:0.0} m to '{walkers[w].Def.Route![p]}'.");
            }
        }
    }

    [Fact]
    public void AnAlarmBringsBothWaves_OneOverTheHelipad_OneOutOfTheStore()
    {
        Level level = Build(out _);
        GameSim sim = Bays.NewSimAt(level, PlatformRig.Bay, Difficulty.SecretAgent, new Vector3(-28.4f, 0f, 5.4f), 0f);
        sim.Guards.RaiseAlarmAt(new Vector3(21f, 0f, 0f), level.RoomIndex("hub"), sim.Events);
        for (int i = 0; i < 60 * 90; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Crouch }, Step);
        }

        foreach (int wave in (int[])[1, 2])
        {
            int[] men = [.. Enumerable.Range(0, level.Figures.Count).Where(i => level.Figures[i].Def.Guard is { } guard && guard.Wave == wave)];
            Assert.Equal(3, men.Length);
            Assert.Contains(men, figure => !sim.Figures.States[figure].Absent && Vector3.Distance(sim.Figures.States[figure].Position, level.Figures[figure].Def.Position) > 2f);
        }
    }

    [Fact]
    public void TheCrewAreSafeAtTheHelipad_NotAtTheBoat_AndTheWayOutIsTheBoat()
    {
        Level level = Build(out _);
        Mission mission = new(level, Difficulty.Agent);

        Assert.Equal([level.RoomIndex(PlatformRig.PadRoom)], mission.SafeRooms(level));
        Assert.Equal([level.RoomIndex(PlatformRig.BoatRoom)], mission.ExitRooms);
        Assert.Equal(2, level.Def.Figures.Count(figure => figure.Role == FigureRole.Hostage));
        Assert.Contains(level.Def.Figures, figure => figure.Role == FigureRole.Civilian);

        // At the start, standing at the way out, nothing is said and nothing ends.
        GameSim sim = Bays.NewSim(level, PlatformRig.Bay, Difficulty.Agent);
        for (int i = 0; i < 90; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.Equal(MissionOutcome.Playing, sim.Mission.Outcome);
        Assert.DoesNotContain(sim.Messages, message => message.StartsWith("NOT YET", StringComparison.Ordinal));
    }

    [Fact]
    public void ABodyWalksUpTheStair_FromItsFootToTheHub_WithNothingOnTheTreadsToStopIt()
    {
        // Fails with the painted strip that was laid on the top tread: the player stopped two steps short
        // of the hub and could only jump it (second hostile review, 24 Dec 2026).
        Level level = Build(out _);
        float lower = level.Rooms[level.RoomIndex("stair.foot")].Def.FloorY;
        GameSim sim = Bays.NewSimAt(level, PlatformRig.Bay, Difficulty.Agent, new Vector3(10.5f, lower, 10.3f), 0f);
        foreach (SilverSight.Sim.Actors.GuardState guard in sim.Guards.All)
        {
            sim.Figures.States[guard.Figure].Absent = true;
        }

        sim.Guards.Frozen = true;
        SilverSight.Tests.Support.WalkerBot bot = new(sim);
        foreach (float x in (float[])[9.6f, 10.5f, 11.4f])
        {
            Assert.True(bot.WalkTo(x, 9.8f, seconds: 6f));
            Assert.True(bot.WalkTo(x, 2.3f, seconds: 14f), $"Stopped on the stair at {sim.Player.Position} in {bot.Room}.");
            Assert.Equal("stair.top", bot.Room);
            // The way into the hub is a doorway in the middle of the landing's wall.
            Assert.True(bot.WalkTo(10.5f, 2.3f, seconds: 6f));
            Assert.True(bot.WalkTo(10.5f, 0f, seconds: 8f), $"Stopped short of the hub at {sim.Player.Position} in {bot.Room}.");
            Assert.Equal("hub", bot.Room);
        }
    }
}