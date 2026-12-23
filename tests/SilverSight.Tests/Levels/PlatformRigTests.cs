using SilverSight.Game;
using SilverSight.Sim;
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

        // Silenced pistol, pistol, knife, one grenade; and the gadgets already in your pockets.
        Assert.Equal(["halden_s", "wren9", "knife", "grenade"], sim.Weapons.Slots.Select(slot => slot.Definition.Id));
        Assert.Equal(1, sim.Weapons.Slots[3].Definition.MagazineSize);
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
}
