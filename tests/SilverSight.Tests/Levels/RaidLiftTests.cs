using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>
/// RAID's lift (R43, P0): four cars that stand still, and a player moved between them. It is never seen to
/// jump, nobody gets out of it early, and it always arrives.
/// </summary>
public sealed class RaidLiftTests(ITestOutputHelper output)
{
    /// <summary>In the control room in front of the lift, with the QuillWorm in and nobody else in the building.</summary>
    private static GameSim Called(uint seed = 1)
    {
        GameSim sim = Bays.NewSimAt(RaidRun.Build(), Raid.Bay, Difficulty.SecretAgent, new Vector3(15f, Raid.DeckTwoY, 4f), 0f);
        _ = seed;
        TowerTests.SendGuardsAway(sim);
        Worm(sim);
        return sim;
    }

    internal static void Worm(GameSim sim) =>
        new TowerTests.Player(sim).UseAt(14.06f, 4f, Raid.WormSeconds + 2f, () => sim.Devices.Status[TowerTests.Device(sim.Level, Raid.Controller)].Opened);

    private static string RoomOf(GameSim sim) => sim.Level.Rooms[sim.Player.Room].Def.Id;

    private static bool EveryLiftDoorShut(GameSim sim) => Enumerable.Range(0, Raid.Cars.Length).All(i => sim.State.DoorOpen[DoorOf(sim, i)] <= 0f);

    private static int DoorOf(GameSim sim, int stop) => SilverSight.Sim.Gear.Devices.DoorNear(sim.Level, Raid.LiftDoor, Raid.CarHeights[stop] + SilverSight.Sim.Gear.Devices.WallThingHeight);

    [Fact]
    public void ItsDoorsStayShut_UntilTheWormIsIn()
    {
        GameSim sim = Bays.NewSimAt(RaidRun.Build(), Raid.Bay, Difficulty.SecretAgent, new Vector3(20f, Raid.DeckTwoY, 0.6f), 0f);
        TowerTests.SendGuardsAway(sim);
        for (int i = 0; i < 600; i++)
        {
            sim.Step(PlayerCommand.Idle with { Move = new Vector2(0f, 1f), Buttons = i % 40 == 0 ? CommandButtons.Use : CommandButtons.None }, RaidRun.Step);
        }

        Assert.Equal(LiftStage.Waiting, sim.Lift);
        Assert.True(EveryLiftDoorShut(sim));
        Assert.Equal(Raid.Control, RoomOf(sim));
    }

    [Fact]
    public void TheRide_StopsTwice_AndLetsThePlayerOutAtTheTenthFloor()
    {
        GameSim sim = Called();
        TowerTests.Player player = new(sim);
        TowerTests.Run(sim, 8f, () => sim.Lift == LiftStage.Boarding);
        player.Walk(RaidRun.ControlToCar);
        float[] held = new float[Raid.Cars.Length];
        double began = sim.Seconds;
        TowerTests.Run(sim, 180f, () =>
        {
            held[sim.LiftStop] = sim.Lift == LiftStage.Stopped ? sim.LiftSeconds : held[sim.LiftStop];
            return sim.Lift == LiftStage.Arrived && sim.Doors.Phase(DoorOf(sim, 3)) == DoorPhase.Open;
        });
        output.WriteLine($"{sim.Seconds - began:0.0} s from getting in to getting out; held {held[1]:0.0} s and {held[2]:0.0} s.");
        Assert.Equal(LiftStage.Arrived, sim.Lift);
        Assert.InRange(held[1], Raid.StopSeconds - 0.1f, Raid.StopSeconds + 0.1f);
        Assert.InRange(held[2], Raid.StopSeconds - 0.1f, Raid.StopSeconds + 0.1f);
        player.Walk((20f, 4f));
        Assert.Equal(Raid.LiftHall, RoomOf(sim));
        Assert.Equal(Raid.FloorY(Raid.Offices), sim.Player.Position.Y, 0.05f);
    }

    /// <summary>Whatever is pressed on the way: walking, turning, jumping, crouching, leaning on the doors, using them.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    public void WhateverThePlayerDoes_NothingJumps_NobodyGetsOutEarly_AndItArrives(int seed)
    {
        GameSim sim = Called();
        TowerTests.Run(sim, 8f, () => sim.Lift == LiftStage.Boarding);
        new TowerTests.Player(sim).Walk(RaidRun.ControlToCar);
        TowerTests.Run(sim, 5f, () => sim.Lift == LiftStage.Shutting);
        TowerTests.Run(sim, 5f, () => sim.Lift == LiftStage.Moving);
        SimRandom random = new((uint)seed * 7919u);
        PlayerCommand command = PlayerCommand.Idle;
        int carried = 0;
        for (int i = 0; i < 60 * 200 && sim.Lift != LiftStage.Arrived; i++)
        {
            if (i % 25 == 0)
            {
                // Half the time straight at the doors, which is where any trouble would be.
                float toDoors = MathF.IEEERemainder(MathF.PI - sim.Player.Yaw, MathF.Tau);
                CommandButtons buttons = (random.NextFloat() < 0.3f ? CommandButtons.Jump : 0) | (random.NextFloat() < 0.3f ? CommandButtons.Crouch : 0) | (random.NextFloat() < 0.4f ? CommandButtons.Use : 0);
                bool atDoors = random.NextFloat() < 0.5f;
                command = new PlayerCommand(atDoors ? new Vector2(random.NextFloat() - 0.5f, 1f) : random.NextInDisc(), atDoors ? toDoors / 25f : (random.NextFloat() - 0.5f) * 0.1f, 0f, buttons);
            }

            float yaw = sim.Player.Yaw, height = sim.Player.Height;
            Vector3 before = sim.Player.Position;
            sim.Step(command, RaidRun.Step);
            Assert.StartsWith("lift.", RoomOf(sim), StringComparison.Ordinal);
            Assert.DoesNotContain("sill", RoomOf(sim), StringComparison.Ordinal);
            Vector3 eye = sim.Player.Eye - sim.Player.PreviousEye;
            Assert.True(eye.Length() < 0.35f, $"The eye moved {eye} in one step, {sim.Lift} at stop {sim.LiftStop}.");
            if (sim.Player.Position.Y - before.Y > 3f)
            {
                carried++;
                Assert.True(EveryLiftDoorShut(sim), "Moved between cars with a door open.");
                Assert.True(MathF.Abs(MathF.IEEERemainder(sim.Player.Yaw - yaw - command.LookYaw, MathF.Tau)) < 1e-3f);
                Assert.True(MathF.Abs(sim.Player.Height - height) < 0.2f);
            }
        }

        Assert.Equal(LiftStage.Arrived, sim.Lift);
        Assert.Equal(3, carried);
    }

    [Fact]
    public void ThePlayerWhoGetsOutAgain_IsWaitedFor()
    {
        GameSim sim = Called();
        TowerTests.Player player = new(sim);
        TowerTests.Run(sim, 8f, () => sim.Lift == LiftStage.Boarding);
        player.Walk(RaidRun.ControlToCar);
        player.Walk((20f, 4f));
        TowerTests.Run(sim, 20f);
        Assert.Equal(LiftStage.Boarding, sim.Lift);
        Assert.Equal(DoorPhase.Open, sim.Doors.Phase(DoorOf(sim, 0)));
        player.Walk((20f, -1.3f));
        TowerTests.Run(sim, 20f, () => sim.Lift == LiftStage.Moving);
        Assert.Equal(LiftStage.Moving, sim.Lift);
    }

    [Fact]
    public void EveryCar_IsTheSame_ToTheLastLampAndPanel()
    {
        Level level = RaidRun.Build();
        List<string> looks = [];
        for (int i = 0; i < Raid.Cars.Length; i++)
        {
            float y = Raid.CarHeights[i];
            Room car = level.Rooms[level.RoomIndex(Raid.Cars[i])];
            string Moved(Vector3 at) => $"{at.X:0.000},{at.Y - y:0.000},{at.Z:0.000}";
            Vector3[] spots = [new(18.9f, y + 1f, -2.4f), new(20f, y + 0.02f, -1.3f), new(21.1f, y + 2f, -0.3f), new(20f, y + 1.2f, -0.1f)];
            looks.Add(string.Join("; ",
                (string[])[
                    string.Join(' ', car.Def.Outline), $"{car.Def.CeilingY - y:0.000}", car.Def.Look.ToString(), car.Def.Ambient.ToString(), car.Def.Fog.ToString(), $"{car.Def.TextureMetres} {car.Def.LightCell} {car.Def.Hum} {car.Def.Echo}",
                    .. level.Lamps.Where(lamp => lamp.Def.Room == Raid.Cars[i]).Select(lamp => $"{Moved(lamp.Def.Position)} {lamp.Def.Colour} {lamp.Def.Radius} {lamp.Def.Breakable}"),
                    .. car.Props.Select(index => level.Props[index].Def).Select(prop => $"{Moved(prop.Min)} {Moved(prop.Max)} {prop.Texture} {prop.TextureMetres}"),
                    .. spots.Select(spot => LightSampler.At(level, null, spot, Vector3.Zero, car.Index).ToString("0.000")),
                ]));
        }

        Assert.All(looks, look => Assert.Equal(looks[0], look));
    }
}
