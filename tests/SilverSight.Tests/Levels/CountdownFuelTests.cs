using System.Numerics;
using System.Reflection;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.World;
using Xunit.Abstractions;
using Silo = SilverSight.Sim.Levels.Countdown;

namespace SilverSight.Tests.Levels;

/// <summary>
/// The fuel on COUNTDOWN's second gantry (Gavin, 31 Dec 2026): "invulnerable to enemy fire but if we blow them up the facility blows up
/// like the grenade in plane, cause of death Fuel explosion".
/// </summary>
public sealed class CountdownFuelTests(ITestOutputHelper output)
{
    private const float Step = 1f / 60f;

    private static int Prop(GameSim sim, string id) => sim.Level.Props.ToList().FindIndex(prop => prop.Def.Id == id);

    private static Vector3 Middle(GameSim sim, string id) => (sim.Level.Props[Prop(sim, id)].Def.Min + sim.Level.Props[Prop(sim, id)].Def.Max) / 2f;

    /// <summary>A sim with the player on gantry two, a few steps out from a piece of the fuel and with a clear line to it.</summary>
    private static GameSim Before(string id)
    {
        GameSim sim = CountdownTests.Quiet(CountdownTests.Build());
        PropDef fuel = sim.Level.Props[Prop(sim, id)].Def;
        Vector3 middle = Middle(sim, id);
        for (int i = 0; i < 48; i++)
        {
            Vector3 out3 = Vector3.Transform(new Vector3(2.4f + i / 24 * 1.2f, 0f, 0f), Matrix4x4.CreateRotationY(i % 24 * MathF.Tau / 24f));
            Vector3 feet = new(middle.X + out3.X, fuel.Min.Y, middle.Z + out3.Z);
            int room = sim.Level.FindRoom(feet + Vector3.UnitY * 0.5f, -1);
            if (room < 0 || MathF.Abs(sim.Level.Rooms[room].Def.FloorY - feet.Y) > 0.1f)
            {
                continue;
            }

            sim.Player.Place(sim.Level, feet, 0f);
            Vector3 to = Vector3.Normalize(middle - sim.Player.Eye);
            if (sim.Level.RayCast(sim.State, sim.Player.Eye, to, 10f, sim.Player.Room, out RayHit hit) && hit.Kind == RayHitKind.Prop && hit.Index == Prop(sim, id))
            {
                return sim;
            }
        }

        Assert.Fail($"Nowhere to shoot '{id}' from.");
        return sim;
    }

    private static void FireAt(GameSim sim, Vector3 at)
    {
        Vector3 to = Vector3.Normalize(at - sim.Player.Eye);
        float yaw = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - sim.Player.Yaw, MathF.Tau);
        sim.Step(new PlayerCommand(Vector2.Zero, yaw, MathF.Asin(to.Y) - sim.Player.Pitch, CommandButtons.None), Step);
        sim.Step(new PlayerCommand(Vector2.Zero, 0f, 0f, CommandButtons.Fire), Step);
        sim.Step(PlayerCommand.Idle, Step);
    }

    [Fact]
    public void TheFuel_IsEveryDrumAndTankOnTheGantry()
    {
        LevelDef def = CountdownTests.Build().Def;
        string[] there = [.. def.Props.Where(prop => prop.Id.StartsWith("g2.", StringComparison.Ordinal) && (prop.Explosive || prop.Texture == "fuel_tank")).Select(prop => prop.Id).Order()];
        Assert.Equal(there, def.Mission!.Fuel!.Props.Order());
        Assert.Equal(6, there.Length);
    }

    [Theory]
    [InlineData("g2.drum.1")]
    [InlineData("g2.drum.3")]
    [InlineData("g2.drum.5")]
    [InlineData("g2.drum.tank")]
    [InlineData("g2.tank.1")]
    [InlineData("g2.tank.2")]
    public void OneRoundOfThePlayers_IsTheEndOfTheBase_AFewBlastsLater(string id)
    {
        GameSim sim = Before(id);
        int before = sim.Explosions;
        for (int shot = 0; shot < 5 && !sim.LosingThePlace; shot++)
        {
            FireAt(sim, Middle(sim, id));
            CountdownTests.Run(sim, 0.4f, () => sim.LosingThePlace);
        }

        Assert.True(sim.LosingThePlace, "Nothing happened.");
        float health = sim.Vitals.Health, lasted = 0f;
        while (!sim.PlayerDead && lasted < 10f)
        {
            Assert.Equal(health, sim.Vitals.Health);
            sim.Step(PlayerCommand.Idle, Step);
            lasted += Step;
        }

        output.WriteLine($"{sim.Explosions - before} blasts, dead after {lasted:0.00} s of {sim.CauseOfDeath}");
        Assert.True(sim.Explosions - before >= 8);
        Assert.InRange(lasted, GameSim.PlaneLostSeconds - 0.3f, GameSim.PlaneLostSeconds + 0.1f);
        Assert.Equal("FUEL EXPLOSION", sim.CauseOfDeath);
        Assert.Single(sim.Messages, line => line == Silo.FuelWentUp);
    }

    [Fact]
    public void NobodyElsesRound_NorBlast_NorTheBaseGoingUpByItself_DoesAnythingToIt()
    {
        GameSim sim = Before("g2.drum.3");
        Vector3 middle = Middle(sim, "g2.drum.3"), to = Vector3.Normalize(middle - sim.Player.Eye);
        Assert.True(sim.Level.RayCast(sim.State, sim.Player.Eye, to, 10f, sim.Player.Room, out RayHit hit));

        // The two ways in that a guard's doings have, which are the sim's own.
        MethodInfo strike = typeof(GameSim).GetMethod("StrikeWorld", BindingFlags.Instance | BindingFlags.NonPublic)!;
        MethodInfo explode = typeof(GameSim).GetMethods(BindingFlags.Instance | BindingFlags.NonPublic).Single(method => method.Name == "Explode" && method.GetParameters()[0].ParameterType == typeof(Blast).MakeByRefType());
        for (int i = 0; i < 20; i++)
        {
            strike.Invoke(sim, [hit, true, null]);
        }

        Blast blast = new(middle + Vector3.UnitY * 0.8f, sim.Player.Room, 4f, 1f);
        explode.Invoke(sim, [blast with { ByGuard = true }, 1f]);
        explode.Invoke(sim, [blast with { ByPlace = true }, 1f]);
        CountdownTests.Run(sim, 3f);
        Assert.False(sim.LosingThePlace);
        Assert.False(sim.PlayerDead);
        Assert.All(sim.Level.Def.Mission!.Fuel!.Props, id => Assert.False(sim.State.PropGone[Prop(sim, id)], id));

        // The very same blast of the player's own.
        explode.Invoke(sim, [blast, 1f]);
        Assert.True(sim.LosingThePlace);
    }
}
