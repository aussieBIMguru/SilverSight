using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.Player;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>What UNDERWORKS' fights are run on: a stretch at a time, whole, with whatever the clearance has to find on the way.</summary>
internal static class UnderworksBots
{
    private const float Step = 1f / 60f;

    internal static readonly Level Built = Bays.BuildRig(Underworks.Bay, RigTime.Day, -1, []);

    internal sealed record Stretch(Vector3 Start, float Yaw, (float X, float Z)[] Way);

    /// <summary>The level in the pieces it falls into: a player comes to each with whatever the last one left them.</summary>
    internal static Stretch Find(string name) => name switch
    {
        "the first cavern" => new(new Vector3(1.6f, 0f, 2.5f), -MathF.PI / 2f, [(5f, 2.5f), (15f, 3f), (23f, 3f), (29f, 3f), (36f, 6f), (44f, 7f), (51f, 11f), (54.6f, 8f), (58.3f, 8f)]),
        "the shelter" => new(new Vector3(58.3f, Underworks.UpperY, 8f), -MathF.PI / 2f, [(62.4f, 7f), (70.6f, 7.4f), (71f, 14f), (69.6f, 18f), (62.4f, 18f), (58.3f, 18f), (58.3f, 26f), (58.3f, 29.5f), (64f, 29f), (75f, 27.6f)]),
        "the ravine and the cells" => new(new Vector3(80f, Underworks.UpperY, 27f), -MathF.PI / 2f, [(86f, 27f), (97.4f, 27.4f), (106f, 27f), (114.6f, 27f), (120.4f, 25.5f), (126.5f, 26.4f), (136f, 25.5f), (141f, 25f), (146f, 29f), (146f, 34f)]),
        "the pumps" => new(new Vector3(146f, Underworks.UpperY, 36f), MathF.PI, [(146f, 55f), (149f, 58f), (158.8f, 65f), (166f, 65f), (173f, 64.5f), (178f, 64.5f)]),
        _ => new(new Vector3(178f, Underworks.LowerY, 64.5f), -MathF.PI / 2f, [(186f, 62.6f), (190.6f, 61.8f), (196f, 61.8f), (202.6f, 62f), (202.6f, 70.6f), (206f, 70.8f), (212f, 70.8f), (217.4f, 70.8f)]),
    };

    internal static readonly string[] Names = ["the first cavern", "the shelter", "the ravine and the cells", "the pumps", "the great cavern"];

    /// <summary>Fights one stretch. Says how it went: "through" first if it was got through.</summary>
    internal static string Fight(string name, string clearance, BotSkill skill, uint seed)
    {
        Stretch stretch = Find(name);
        Difficulty difficulty = Difficulty.Find(clearance);
        GameSim sim = new(Built, stretch.Start, stretch.Yaw, seed: seed * 97u + 3u, loadout: Bays.LoadoutOf(Built, difficulty), difficulty: difficulty);

        // There is a vest in the stores, before the ravine, and one among the generators, before the great cavern.
        sim.Vitals.AddArmour(difficulty.ArmourToFind && (name is "the ravine and the cells" or "the great cavern") ? PlayerVitals.MaxArmour : 0f);

        // It minds its feet: one that keeps moving from side to side goes off the first bridge it fights on.
        LairFighter bot = new(sim, skill with { Strafes = false }, seed, 2) { PullsTheTrigger = true };
        bool through = true;
        foreach ((float x, float z) in stretch.Way)
        {
            through = through && bot.GoTo(x, z, 90f);
        }

        return $"{(through ? "through" : sim.PlayerDead ? "died" : "stuck")} at {sim.Player.Position.X:0},{sim.Player.Position.Z:0} in {(sim.Player.Room >= 0 ? sim.Level.Rooms[sim.Player.Room].Def.Id : "?")} after {sim.Seconds:0} s, health {sim.Vitals.Health:0}+{sim.Vitals.Armour:0}, {sim.Guards.All.Count(guard => sim.Figures.States[guard.Figure].IsDown)} down";
    }

    internal static void Check(ITestOutputHelper output, string name, string clearance, string player, int fights, int atLeast)
    {
        BotSkill skill = BotSkill.All.Single(candidate => candidate.Name == player);
        string[] ends = new string[fights];
        Parallel.For(0, fights, new ParallelOptions { MaxDegreeOfParallelism = 4 }, n => ends[n] = Fight(name, clearance, skill, (uint)n + 1u));
        int won = ends.Count(end => end.StartsWith("through", StringComparison.Ordinal));
        output.WriteLine($"{name}, {clearance}/{player}: {won} of {fights}\n  {string.Join("\n  ", ends)}");
        Assert.True(won >= atLeast, $"{name} on {clearance}, {player}: through {won} times in {fights}; {atLeast} were asked.\n  {string.Join("\n  ", ends)}");
    }
}

/// <summary>Each stretch fought by whoever ought to be able to: an ordinary player on Agent, a good one on Secret Agent. Its own class, to run beside the others.</summary>
public sealed class UnderworksStretchTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData("the first cavern", "agent", "average", 16, 11)]
    [InlineData("the shelter", "agent", "average", 16, 11)]
    [InlineData("the ravine and the cells", "agent", "average", 16, 11)]
    [InlineData("the pumps", "agent", "average", 16, 11)]
    [InlineData("the great cavern", "agent", "average", 16, 11)]
    [InlineData("the first cavern", "secret", "good", 16, 9)]
    [InlineData("the shelter", "secret", "good", 16, 9)]
    [InlineData("the ravine and the cells", "secret", "good", 16, 9)]
    [InlineData("the pumps", "secret", "good", 16, 9)]
    [InlineData("the great cavern", "secret", "good", 16, 9)]
    public void EveryStretch_CanBeFought(string name, string clearance, string player, int fights, int atLeast) => UnderworksBots.Check(output, name, clearance, player, fights, atLeast);
}

/// <summary>The same on the hardest clearance, by somebody as good as a person gets.</summary>
public sealed class UnderworksCovertStretchTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData("the first cavern", 12, 6)]
    [InlineData("the shelter", 12, 6)]
    [InlineData("the ravine and the cells", 12, 6)]
    [InlineData("the pumps", 12, 6)]
    [InlineData("the great cavern", 12, 6)]
    public void EveryStretch_CanBeFoughtOnCovert(string name, int fights, int atLeast) => UnderworksBots.Check(output, name, "covert", "near-perfect", fights, atLeast);
}

/// <summary>Sparrow, fought by bots who stand still in the open with one vest on.</summary>
public sealed class UnderworksDuelTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData("agent", "average", 16, 11)]
    [InlineData("secret", "good", 16, 9)]
    [InlineData("covert", "near-perfect", 16, 9)]
    public void SparrowCanBeBeaten(string clearance, string player, int fights, int atLeast)
    {
        const float mostSeconds = 240f;
        BotSkill skill = BotSkill.All.Single(candidate => candidate.Name == player);
        string[] ends = new string[fights];
        int won = 0, fromSparrow = 0;
        Parallel.For(0, fights, new ParallelOptions { MaxDegreeOfParallelism = 4 }, n =>
        {
            Difficulty difficulty = Difficulty.Find(clearance);
            // By way of the table in the ready room, for the vest and the rifle left there on every clearance.
            GameSim sim = new(UnderworksBots.Built, new Vector3(274.4f, Underworks.LowerY, 62f), -MathF.PI / 2f, seed: (uint)n * 97u + 3u, loadout: Bays.LoadoutOf(UnderworksBots.Built, difficulty), difficulty: difficulty);
            for (int i = 0; i < 30; i++)
            {
                sim.Step(PlayerCommand.Idle, 1f / 60f);
            }

            sim.Vitals.AddArmour(PlayerVitals.MaxArmour);
            sim.Player.Place(sim.Level, new Vector3(292.4f, Underworks.LowerY, 67.4f), -MathF.PI / 2f);
            int figure = LairRun.Figure(sim.Level, Underworks.Sparrow), shots = 0, aimed = 0;
            LairDuelBot bot = new(sim, skill with { Strafes = false }, (uint)n + 1u, LairRun.Guard(sim, Underworks.Sparrow));
            while (sim.Seconds < mostSeconds && sim.Mission.StateOf("sparrow") != ObjectiveState.Done && !sim.PlayerDead)
            {
                sim.Step(bot.Next(), 1f / 60f);
                foreach (SimEvent e in sim.Events.Where(e => e.Kind == SimEventKind.GuardFired && e.Subject == figure))
                {
                    shots++;
                    aimed += e.Amount > 0.5f ? 1 : 0;
                }

                sim.Events.Clear();
            }

            bool beaten = sim.Mission.StateOf("sparrow") == ObjectiveState.Done;
            Interlocked.Add(ref won, beaten ? 1 : 0);
            Interlocked.Add(ref fromSparrow, aimed);
            ends[n] = $"{(beaten ? "won" : sim.PlayerDead ? "died" : "ran out of time")} after {sim.Seconds:0} s, round {sim.DuelRound}, health {sim.Vitals.Health:0}+{sim.Vitals.Armour:0}, {sim.Weapons.Slots.Where(slot => slot.Definition.Kind == WeaponKind.Gun).Sum(slot => slot.Magazine + slot.Reserve)} rounds left; Sparrow fired {shots}, {aimed} of them to hit";
        });

        output.WriteLine($"{clearance}/{player}: {won} of {fights}\n  {string.Join("\n  ", ends)}");
        Assert.True(won >= atLeast, $"On {clearance}, {player}: beat Sparrow {won} times in {fights}; {atLeast} were asked.\n  {string.Join("\n  ", ends)}");
        Assert.True(fromSparrow <= fights * 6, $"Sparrow aimed {fromSparrow} shots true in {fights} fights");
    }
}
