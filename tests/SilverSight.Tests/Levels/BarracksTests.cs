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
        // Every way out lies wholly beyond the wire: by its whole extent, not its middle. The first build's
        // road was one piece of ground from inside the gate to the edge of the land, and the mission
        // ended 3.6 m short of the gate.
        Assert.True(mission.ExitRooms.Count >= 5);
        foreach (int exit in mission.ExitRooms)
        {
            foreach (Vector2 corner in level.Rooms[exit].Def.Outline)
            {
                bool inside = corner.X > Barracks.WireWest + 0.01f && corner.X < Barracks.WireEast - 0.01f && corner.Y > Barracks.WireNorth + 0.01f && corner.Y < Barracks.WireSouth - 0.01f;
                Assert.False(inside, $"The way out '{level.Rooms[exit].Def.Id}' reaches inside the wire at {corner}.");
            }
        }

        int insideGate = level.FindRoom(new Vector3(128f, 0.5f, 77f)), outsideGate = level.FindRoom(new Vector3(134f, 0.5f, 77f));
        Assert.NotEqual(insideGate, outsideGate);
        Assert.DoesNotContain(insideGate, mission.ExitRooms);
        Assert.Contains(outsideGate, mission.ExitRooms);

        // Starting there says nothing and ends nothing.
        GameSim sim = Bays.NewSim(level, Barracks.Bay, Difficulty.Agent);
        for (int i = 0; i < 90; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.Equal(MissionOutcome.Playing, sim.Mission.Outcome);
        Assert.Equal(["halden_s", "knife"], sim.Weapons.Slots.Select(slot => slot.Definition.Id));
        Assert.Equal(0f, sim.Vitals.Armour);

        // Nor does going down to the wire and stepping back into the trees, with nothing done yet.
        sim.Guards.Frozen = true;
        SilverSight.Tests.Support.WalkerBot bot = new(sim);
        Assert.True(bot.WalkTo(38f, 100f, seconds: 40f));
        Assert.True(bot.WalkTo(38f, 93.5f, seconds: 20f));
        Assert.DoesNotContain(sim.Player.Room, mission.ExitRooms);
        Assert.True(bot.WalkTo(38f, 100f, seconds: 20f));
        Assert.Contains(sim.Player.Room, mission.ExitRooms);
        Assert.DoesNotContain(sim.Messages, message => message.StartsWith("NOT YET", StringComparison.Ordinal));
    }

    [Fact]
    public void ThePathsAreLitAndTheGroundBetweenThemIsDark_AndNoLampShadowsItsOwnFoot()
    {
        Level level = Build(out _);
        GuardTuning tuning = new();
        float Brightness(float x, float z)
        {
            Vector3 chest = new(x, 1.2f, z);
            int room = level.FindRoom(chest);
            Assert.True(room >= 0, $"({x}, {z}) is not on the ground.");
            Vector3 light = SilverSight.Sim.World.LightSampler.ForCharacter(level, null, chest, room, out _);
            return (light.X + light.Y + light.Z) / 3f;
        }

        // Beside every lamp post, a pace off and three paces off, on two sides: lit. A post as tall as
        // its lamp shadowed 2.7 m of ground all round its foot, where a man read as standing in the dark.
        Assert.Equal(12, Barracks.PathLamps.Count);
        foreach (Vector2 lamp in Barracks.PathLamps)
        {
            int litFurtherOff = 0;
            foreach ((float dx, float dz) in new[] { (0.9f, 0f), (0f, -0.9f), (-0.9f, 0f), (0f, 0.9f), (2.6f, 0f), (0f, -2.6f), (-2.6f, 0f), (0f, 2.6f) })
            {
                if (level.FindRoom(new Vector3(lamp.X + dx, 1.2f, lamp.Y + dz)) < 0)
                {
                    continue;
                }

                float there = Brightness(lamp.X + dx, lamp.Y + dz);
                output.WriteLine($"lamp ({lamp.X}, {lamp.Y}) + ({dx}, {dz}): {there:0.00}");
                bool near = MathF.Abs(dx) + MathF.Abs(dz) < 1f;
                litFurtherOff += !near && there > tuning.LitAbove * 0.8f ? 1 : 0;

                // A pace from the post on every side is the middle of the pool of light.
                Assert.True(!near || there > tuning.LitAbove * 0.8f, $"A pace from the lamp at ({lamp.X}, {lamp.Y}), ({dx}, {dz}) off, the light is only {there:0.00}.");
            }

            // Three paces off, something may stand between (a sentry box, a gate post); not on every side.
            Assert.True(litFurtherOff >= 2, $"The lamp at ({lamp.X}, {lamp.Y}) lights the ground three paces off on only {litFurtherOff} sides.");
        }

        // Behind the buildings and out on the parade ground, away from any lamp: dark enough to hide in.
        foreach ((float x, float z) in new[] { (74f, 60f), (104f, 44f), (60f, 62f), (110f, 84f), (70f, 20f), (40f, 66f), (38f, 96f) })
        {
            float there = Brightness(x, z);
            output.WriteLine($"dark ({x}, {z}): {there:0.00}");
            Assert.True(there < tuning.DarkBelow, $"({x}, {z}) should be dark and reads {there:0.00}.");
        }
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
    public void EveryManWithARoute_ReachesEveryPostOnIt()
    {
        // Moving a metre and a half is not walking a beat: one of the gate's two men did that and then
        // stood wedged in a strip of ground a metre wide for the rest of the night.
        Level level = Build(out _);
        GameSim sim = Bays.NewSim(level, Barracks.Bay, Difficulty.SecretAgent);
        GuardState[] walkers = [.. sim.Guards.All.Where(guard => guard.Def is { Wave: 0, Asleep: false, Route.Length: > 1 })];
        Vector3[][] posts = [.. walkers.Select(guard => guard.Def.Route!.Select(id => level.FindPad(id)!.Position).ToArray())];
        float[][] nearest = [.. posts.Select(route => route.Select(_ => float.MaxValue).ToArray())];
        for (int i = 0; i < 60 * 420; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
            for (int w = 0; w < walkers.Length && i % 10 == 0; w++)
            {
                Vector3 at = sim.Figures.States[walkers[w].Figure].Position;
                for (int p = 0; p < posts[w].Length; p++)
                {
                    nearest[w][p] = MathF.Min(nearest[w][p], Vector3.Distance(at, posts[w][p]));
                }
            }
        }

        for (int w = 0; w < walkers.Length; w++)
        {
            for (int p = 0; p < posts[w].Length; p++)
            {
                Assert.True(nearest[w][p] < 1.2f, $"'{walkers[w].Id}' never got nearer than {nearest[w][p]:0.0} m to '{walkers[w].Def.Route![p]}' in seven minutes.");
            }
        }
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
