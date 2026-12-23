using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Design;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>
/// BARRACKS (R13): the level is sound and is what was agreed with Gavin: a wide camp in the snow with the
/// start in the trees, a uniform to steal, a wired safe upstairs, a commandant asleep, and reinforcements
/// who are nowhere until the alarm.
/// </summary>
public sealed class BarracksTests(ITestOutputHelper output)
{
    private const float Step = 1f / 60f;

    private static Level Build(out List<string> problems)
    {
        problems = [];
        return Bays.BuildRig(Barracks.Bay, RigTime.Night, -1, problems);
    }

    [Fact]
    public void TheLevel_BuildsWithNoTrouble_AndTheCheckerFindsItPlayable_WithNothingInADoorway()
    {
        LevelDef def = Barracks.Build(out IReadOnlyList<string> builderProblems);
        Level level = Level.Build(def);
        List<CheckProblem> found = LevelCheck.Problems(def);
        foreach (string problem in builderProblems.Concat(level.Problems).Concat(found.Select(p => $"{p.Severity}: {p.Text}")))
        {
            output.WriteLine(problem);
        }

        output.WriteLine($"{def.Rooms.Count} rooms, {def.Portals.Count} portals, {def.Figures.Count} figures.");
        Assert.Empty(builderProblems);
        Assert.Empty(level.Problems);
        Assert.DoesNotContain(found, problem => problem.Severity == CheckSeverity.Error);
        Assert.DoesNotContain(found, problem => problem.Text.Contains("stands in the way", StringComparison.Ordinal));
    }

    [Fact]
    public void NothingCanLockYouOut_AndTheMissionKnowsEverythingItNames()
    {
        Level level = Build(out List<string> problems);

        Assert.Empty(problems);
        Assert.Empty(SilverSight.Sim.Gear.LockCheck.Problems(level, Barracks.StartPad));
        Assert.Empty(new Mission(level, Difficulty.CovertAgent).Problems);
    }

    [Fact]
    public void ItIsAWideCamp_YouStartInTheTrees_AndTheWayOutIsBeyondTheWire()
    {
        Level level = Build(out _);
        PadDef start = level.FindPad(Barracks.StartPad)!;

        // Outside the wire, and a long walk from the cut in it.
        Assert.True(start.Position.X < Barracks.WireWest || start.Position.Z > Barracks.WireSouth);
        Assert.True(Vector3.Distance(start.Position, new Vector3(38f, 0f, Barracks.WireSouth)) > 25f);
        Assert.True(Barracks.WireEast - Barracks.WireWest >= 100f && Barracks.WireSouth - Barracks.WireNorth >= 70f);

        Mission mission = new(level, Difficulty.Agent);
        int startRoom = level.FindRoom(start.Position + Vector3.UnitY * 0.5f);
        Assert.Contains(startRoom, mission.ExitRooms);
        foreach (int exit in mission.ExitRooms)
        {
            Vector2 middle = level.Rooms[exit].Centre;
            bool inside = middle.X > Barracks.WireWest && middle.X < Barracks.WireEast && middle.Y > Barracks.WireNorth && middle.Y < Barracks.WireSouth;
            Assert.False(inside, $"The way out '{level.Rooms[exit].Def.Id}' is inside the wire.");
        }

        // Starting there says nothing and ends nothing.
        GameSim sim = Bays.NewSim(level, Barracks.Bay, Difficulty.Agent);
        for (int i = 0; i < 90; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.Equal(MissionOutcome.Playing, sim.Mission.Outcome);
        Assert.Equal(["halden_s", "knife"], sim.Weapons.Slots.Select(slot => slot.Definition.Id));
        Assert.Equal(0f, sim.Vitals.Armour);
    }

    [Fact]
    public void WhatWasAgreedIsThere_UniformInTheWashHouse_WiredSafeUpstairs_SleepersAndHiddenReserves()
    {
        Level level = Build(out _);
        LevelDef def = level.Def;

        Assert.Equal("soldier.wash", def.Items.Single(item => item.Kind == ItemKind.Uniform).CarriedBy);
        DeviceDef safe = def.Devices.Single(device => device.Kind == DeviceKind.Safe);
        Assert.Equal("hq.office", safe.Room);
        Assert.True(safe.Position.Y > Barracks.UpperY);
        Assert.Equal("hq.strong", def.Devices.Single(device => device.Id == safe.AlarmWire).Room);

        Assert.Contains(def.Figures, figure => figure.Id == "commandant" && figure.Guard is { Asleep: true });
        Assert.Equal(3, def.Figures.Count(figure => figure.Guard is { Asleep: true }));
        Assert.Equal(6, def.Figures.Count(figure => figure.Guard is { Wave: > 0, Hidden: true }));
        Assert.All(def.Figures.Where(figure => figure.Guard is { Wave: 0, Asleep: false }), figure => Assert.NotEmpty(figure.Guard!.Route ?? []));

        // The office door answers to a card, and one man carries it. Three spotlights hang off one breaker.
        Assert.Equal("hq.duty", def.Figures.Single(figure => figure.Guard?.Carries == CardLevel.Blue).Room);
        Assert.Equal(Barracks.Spotlights, def.MovingLights.Where(light => light.Spotlight).Select(light => light.Id));
        Assert.Equal(Barracks.Spotlights, def.Devices.Single(device => device.Id == "generator.breaker").Links);

        // Dead drops: magazines by the wire, a rifle and grenades in the motor pool.
        Assert.Equal(["halden_s", "kolt_varga_74", "grenade"], def.Items.Where(item => item.Kind == ItemKind.Weapon).Select(item => item.Weapon));
    }

    [Fact]
    public void WalkingIn_ThroughTheCut_ToTheUniform_AcrossTheCamp_AndUpTheStair_AllJoinsUp()
    {
        Level level = Build(out _);
        GameSim sim = Bays.NewSim(level, Barracks.Bay, Difficulty.Agent);
        sim.Guards.Frozen = true;
        sim.Devices.Paused = true;
        SilverSight.Tests.Support.WalkerBot bot = new(sim);

        void Walk(params (float X, float Z)[] points)
        {
            foreach ((float x, float z) in points)
            {
                Assert.True(bot.WalkTo(x, z, seconds: 40f), $"Stopped short of ({x}, {z}) at {sim.Player.Position} in {bot.Room}.");
            }
        }

        // Down from the trees, past the dead drop, through the cut, round the motor pool to the wash house.
        Walk((38f, 100f), (38f, 97f), (38f, 90f), (56f, 88.6f), (56.5f, 76.3f), (62.29f, 76.3f), (63.32f, 79.12f));

        // The man at the trough has the uniform on him: it is nowhere until he is down, and then beside him.
        int washing = Enumerable.Range(0, sim.Guards.All.Count).Single(i => sim.Guards.All[i].Id == "soldier.wash");
        int uniform = level.Def.Items.ToList().FindIndex(item => item.Kind == ItemKind.Uniform);
        Assert.True(sim.Devices.ItemHeld(uniform));
        Assert.True(sim.Guards.OnStruck(sim.Guards.All[washing].Figure, sim.Player.Position, sim.Seconds, sim.Events));
        for (int i = 0; i < 90; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.False(sim.Devices.ItemHeld(uniform));
        Vector3 lies = sim.Devices.ItemPosition(uniform);
        Assert.True(Vector3.Distance(lies, sim.Figures.States[sim.Guards.All[washing].Figure].Position) < 1f);
        Walk((lies.X, lies.Z));
        Assert.True(sim.Devices.HasUniform);
        Assert.Contains(sim.Weapons.Slots, slot => slot.Definition.Id == "halden_s");
        for (int i = 0; i < 3; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.True(sim.Guards.Disguised);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("uniform"));

        // Out again, along the lit road to the headquarters' front door, through the hall, and up the stair.
        Walk((63.32f, 79.12f), (62.29f, 76.3f), (62.3f, 74f), (92f, 74f), (93.6f, 63f), (100f, 63f), (106.1f, 63f), (106.1f, 55.5f), (109.8f, 55.5f), (109.8f, 63.2f), (106.1f, 63.2f));
        Assert.Equal("hq.upper", bot.Room);
        Assert.Equal(Barracks.UpperY, sim.Player.Position.Y, 1);
        Assert.True(sim.Guards.IsRestricted(sim.Player.Room));
    }

    [Fact]
    public void TheWireIsSeenThrough_AndEveryManOnARouteWalksIt()
    {
        Level level = Build(out _);

        // A sentry inside the wire can see a man outside it, and a bullet goes the same way.
        Vector3 inside = new(40f, 1.6f, 89.6f), outside = new(44f, 1.6f, 100f);
        Assert.True(level.HasLineOfSight(null, inside, outside));
        Assert.False(level.HasLineOfSight(null, new Vector3(50f, 1.6f, 66f), new Vector3(50f, 1.6f, 88f)), "the motor pool should be in the way");

        GameSim sim = Bays.NewSim(level, Barracks.Bay, Difficulty.SecretAgent);
        GuardState[] walkers = [.. sim.Guards.All.Where(guard => guard.Def is { Wave: 0, Asleep: false, Route.Length: > 1 })];
        Vector3[] began = [.. walkers.Select(guard => sim.Figures.States[guard.Figure].Position)];
        float[] furthest = new float[walkers.Length];
        for (int i = 0; i < 60 * 75; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
            for (int w = 0; w < walkers.Length && i % 30 == 0; w++)
            {
                furthest[w] = MathF.Max(furthest[w], Vector3.Distance(began[w], sim.Figures.States[walkers[w].Figure].Position));
            }
        }

        Assert.True(walkers.Length >= 10);
        for (int w = 0; w < walkers.Length; w++)
        {
            Assert.True(furthest[w] > 1.5f, $"'{walkers[w].Id}' never left his post: {furthest[w]:0.0} m.");
        }

        // Nobody has noticed a man standing in the trees eighty metres off.
        Assert.False(sim.Guards.AlarmOn);
        Assert.DoesNotContain(sim.Guards.All, guard => guard.HasSpotted);
    }

    [Fact]
    public void TheAlarmsMenComeOutOfTheHuts_AndTheSleepersWake()
    {
        Level level = Build(out _);
        GameSim sim = Bays.NewSim(level, Barracks.Bay, Difficulty.SecretAgent);
        int[] reserves = [.. Enumerable.Range(0, level.Figures.Count).Where(i => level.Figures[i].Def.Guard is { Wave: > 0 })];
        GuardState[] sleepers = [.. sim.Guards.All.Where(guard => guard.Def.Asleep)];
        Assert.All(reserves, figure => Assert.True(sim.Figures.States[figure].Absent));
        Assert.All(sleepers, guard => Assert.True(guard.Asleep));

        sim.Guards.RaiseAlarmAt(new Vector3(100f, 0f, 63f), level.RoomIndex("hq.hall"), sim.Events);
        for (int i = 0; i < 60 * 30; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.All(sleepers, guard => Assert.False(guard.Asleep));
        Assert.Contains(reserves, figure => !sim.Figures.States[figure].Absent && Vector3.Distance(sim.Figures.States[figure].Position, level.Figures[figure].Def.Position) > 2f);
    }
}
