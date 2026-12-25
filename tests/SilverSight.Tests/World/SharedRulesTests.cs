using System.Numerics;
using SilverSight.Game;
using SilverSight.Game.Rendering;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;
using SilverSight.Tests.Actors;

namespace SilverSight.Tests.World;

/// <summary>
/// What R29's general review added for every level to use: water that runs, a count on screen for
/// whatever the player is holding out for, and parties who do not appear where the player is looking.
/// </summary>
public sealed class SharedRulesTests
{
    private const float Step = 1f / 60f;

    [Fact]
    public void RunningWater_SlidesItsTexture_TheWayItFlows_AndWrapsHoweverLateItIs()
    {
        // Still water does not move, whatever the time.
        Assert.Equal(Microsoft.Xna.Framework.Vector2.Zero, WaterFlow.Scroll(Vector2.Zero, 500.0, 4f));

        // One metre a second west on a four-metre texture: a quarter of a repeat a second, and the
        // pattern's coordinates go the other way from the water.
        Microsoft.Xna.Framework.Vector2 one = WaterFlow.Scroll(new Vector2(-1f, 0f), 1.0, 4f);
        Assert.Equal(0.25f, one.X, 4);
        Assert.Equal(0f, one.Y, 4);
        Assert.Equal(0.75f, WaterFlow.Scroll(new Vector2(1f, 0f), 1.0, 4f).X, 4);

        // It comes round: four seconds on it is where it began, and an hour in it still moves in small steps.
        Assert.Equal(0f, WaterFlow.Scroll(new Vector2(-1f, 0f), 4.0, 4f).X, 4);
        float late = WaterFlow.Scroll(new Vector2(-1f, 0.5f), 3600.0 + Step, 4f).X - WaterFlow.Scroll(new Vector2(-1f, 0.5f), 3600.0, 4f).X;
        Assert.InRange(late, 0.004f, 0.0045f);
        for (int i = 0; i < 200; i++)
        {
            Microsoft.Xna.Framework.Vector2 at = WaterFlow.Scroll(new Vector2(-0.7f, 2.3f), i * 37.3, 3f);
            Assert.InRange(at.X, 0f, 1f);
            Assert.InRange(at.Y, 0f, 1f);
        }
    }

    [Fact]
    public void TheJunglesRiver_Runs_DownToTheLanding_AndFasterOverTheFalls()
    {
        // The rule in use: every piece of river bed has a flow to the west, the falls a quicker one, and
        // nothing that is not river has any.
        LevelDef def = Jungle.Build();
        RoomDef[] river = [.. def.Rooms.Where(room => room.Look.Floor == "river_shallows")];
        Assert.NotEmpty(river);
        Assert.All(river, room => Assert.True(room.FloorFlow.X < 0f, $"'{room.Id}' is river and does not run west."));
        Assert.All(def.Rooms.Where(room => room.Look.Floor != "river_shallows"), room => Assert.Equal(Vector2.Zero, room.FloorFlow));
        float bed = river.Where(room => room.FloorGradient == Vector2.Zero).Max(room => -room.FloorFlow.X);
        Assert.Contains(river, room => room.FloorGradient != Vector2.Zero && -room.FloorFlow.X > bed * 2f);
    }

    [Fact]
    public void AChargeOnAFuse_IsCountedDown_AndNothingIsWaitedForWithoutOne()
    {
        Level level = Level.Build(HalcyonRig.Build(out _, RigGuards.None));
        GameSim sim = GameSim.AtPad(level, "bay.devices", guardTuning: GuardWorld.Quiet);
        Assert.Null(sim.Waiting);

        int spot = Enumerable.Range(0, level.Def.Devices.Count).First(i => level.Def.Devices[i].Id == "wing.spot.charge");
        sim.Devices.Status[spot].Planted = true;
        sim.Devices.Status[spot].Timer = level.Def.Devices[spot].FuseSeconds;
        Assert.Equal(new SilverSight.Sim.Countdown(GameSim.FuseLabel, 6f), sim.Waiting);
        for (int i = 0; i < 120; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.Equal(GameSim.FuseLabel, sim.Waiting?.Label);
        Assert.InRange(sim.Waiting!.Value.Seconds, 3.9f, 4.1f);

        // It goes off, and there is nothing left to wait for.
        for (int i = 0; i < 300; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.True(sim.Explosions > 0);
        Assert.Null(sim.Waiting);
    }

    [Fact]
    public void AShutterOnItsMotor_IsCountedDown_WhileItRises()
    {
        // PRISON's loading bay: the one door in the level that takes a minute.
        Level level = Bays.BuildRig(Prison.Bay, RigTime.Night, -1, []);
        int shutter = Enumerable.Range(0, level.Doors.Count).Single(door => level.Portals[level.Doors[door]].Def.Door is { OpenSeconds: > GameSim.SlowDoorSeconds });
        // The count is to the moment there is room to get under it, which is the minute the level promises.
        float whole = level.Portals[level.Doors[shutter]].Def.Door!.OpenSeconds * DoorRules.BlocksBodiesBelow;
        Assert.Equal(Prison.ShutterSeconds, whole, 2);
        GameSim sim = Bays.NewSim(level, Prison.Bay, Difficulty.Agent);
        sim.Guards.Frozen = true;
        Assert.Null(sim.Waiting);

        sim.Doors.Use(shutter);
        sim.Step(PlayerCommand.Idle, Step);
        Assert.Equal(GameSim.ShutterLabel, sim.Waiting?.Label);
        Assert.InRange(sim.Waiting!.Value.Seconds, whole - 1f, whole);
        for (int i = 0; i < 600; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.InRange(sim.Waiting!.Value.Seconds, whole - 11.2f, whole - 9.8f);
    }

    [Fact]
    public void AParty_DoesNotAppearWhereThePlayerIsLooking_ButDoesNotWaitForEver()
    {
        // JUNGLE's river party appears at the foot of the falls. Stood 20 m short of it, in its box (between
        // the first two spurs, in the north channel) and looking straight at the place, nobody comes; turn
        // round, and they do.
        Level level = Bays.BuildRig(Jungle.Bay, RigTime.Night, -1, []);
        Vector3 at = new(66f, 0f, 66f);
        GameSim sim = Bays.NewSimAt(level, Jungle.Bay, Difficulty.Agent, at, -MathF.PI / 2f);
        Quieten(sim);
        Run(sim, 2f);
        Assert.Equal(0, sim.PartiesOut);

        GameSim turned = Bays.NewSimAt(level, Jungle.Bay, Difficulty.Agent, at, MathF.PI / 2f);
        Quieten(turned);
        Run(turned, 0.2f);
        Assert.Equal(1, turned.PartiesOut);

        // Stared at, it comes anyway after a few seconds.
        Run(sim, GameSim.PartyHoldSeconds);
        Assert.Equal(1, sim.PartiesOut);
    }

    /// <summary>Takes away everyone on duty, so that only a party's own coming is being looked at.</summary>
    private static void Quieten(GameSim sim)
    {
        foreach (GuardState guard in sim.Guards.All)
        {
            if (guard.Wave == 0)
            {
                sim.Figures.States[guard.Figure].Absent = true;
            }
        }
    }

    private static void Run(GameSim sim, float seconds)
    {
        for (int i = 0; i < seconds * 60f; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }
    }
}
