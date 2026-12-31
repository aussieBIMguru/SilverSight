using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>The crowd in STREETS (R42; <see cref="CrowdDef"/>): a shot or a blast empties a street and it stays empty; a gun in the hand moves nobody.</summary>
public sealed class StreetsCrowdTests(ITestOutputHelper output)
{
    private static GameSim At(float x, float z) => Bays.NewSimAt(StreetsRun.Build(), Streets.Bay, Difficulty.SecretAgent, new Vector3(x, 0f, z), 0f);

    private static void Run(GameSim sim, float seconds)
    {
        for (int i = 0; i < seconds * 60f; i++)
        {
            sim.Step(PlayerCommand.Idle, 1f / 60f);
        }
    }

    private static List<Person> Near(GameSim sim, Vector3 at, float metres) =>
        [.. sim.People.All.Where(person => person.Def.Role == FigureRole.Civilian && Vector3.Distance(sim.Figures.States[person.Figure].Position, at) < metres)];

    [Theory]
    [InlineData("the street", 30f, 13f, 6, 12)]
    [InlineData("the market", 50f, 50f, 5, 12)]
    [InlineData("the crossroads", 84f, 77f, 5, 12)]
    [InlineData("the park", 86f, 140f, 3, 18)]
    [InlineData("the lanes", 40f, 159f, 2, 12)]
    public void AShot_EmptiesThePlace_InTime_AndItStaysEmpty(string place, float x, float z, int atLeast, int seconds)
    {
        GameSim sim = At(x, z);
        Vector3 at = sim.Player.Position;
        Run(sim, 1f);
        List<Person> near = Near(sim, at, new CrowdDef().FrightMetres);
        Assert.True(near.Count >= atLeast, $"{near.Count} people within reach in {place}.");
        sim.People.OnGunshot(at);
        int about = near.Count;
        // The park is seventy metres across with three ways out, so it is given longer than a street.
        int third = seconds / 3;
        foreach (int second in (int[])[third, third * 2, seconds])
        {
            Run(sim, third);
            about = near.Count(person => !sim.Figures.States[person.Figure].Absent);
            output.WriteLine($"{place}, {second} s: {about} of {near.Count} still there: {string.Join(", ", near.Where(person => !sim.Figures.States[person.Figure].Absent).Select(person => $"{person.Def.Id} {person.State} {sim.Figures.States[person.Figure].Position:0}"))}");
            Assert.True(second < third * 2 || about <= near.Count / 2, $"{about} of {near.Count} were still in {place} after {second} s.");
        }

        Assert.Equal(0, about);
        Run(sim, 20f);
        Assert.All(near, person => Assert.True(sim.Figures.States[person.Figure].Absent));
        Assert.Equal(0, sim.Mission.Stats.CiviliansHarmed);
    }

    [Fact]
    public void AShotInOnePlace_LeavesTheRestOfTheCityAlone()
    {
        GameSim sim = At(8f, 13f);
        int all = sim.People.BystandersAbout;
        sim.People.OnGunshot(sim.Player.Position);
        Run(sim, 14f);
        Assert.InRange(sim.People.BystandersAbout, all - 12, all - 1);
        Assert.All(Near(sim, new Vector3(84f, 0f, 77f), 25f), person => Assert.Equal(PersonState.Calm, person.State));
    }

    [Fact]
    public void AGunInTheHand_FrightensNobody()
    {
        // In front of the bus queue with the rifle up, looking at them.
        GameSim sim = At(39f, 14f);
        Run(sim, 0.5f);
        sim.Step(PlayerCommand.Idle with { SelectWeapon = 2 }, 1f / 60f);
        Run(sim, 3f);
        Assert.True(sim.Weapons.Phase == SilverSight.Sim.Weapons.WeaponPhase.Ready);
        Assert.All(sim.People.All, person => Assert.Equal(PersonState.Calm, person.State));
    }

    [Fact]
    public void AFew_DropBeforeTheyRun()
    {
        GameSim sim = At(30f, 13f);
        sim.People.OnGunshot(sim.Player.Position);
        Run(sim, 0.5f);
        List<Person> frightened = [.. sim.People.All.Where(person => person.State == PersonState.Cowering)];
        Assert.Contains(frightened, person => !person.Fleeing);
        Assert.Contains(frightened, person => person.Fleeing);
        Run(sim, new CrowdDef().CrouchSeconds + 0.5f);
        Assert.All(sim.People.All, person => Assert.True(person.State != PersonState.Cowering || person.Fleeing));
    }
}
