using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>
/// LAIR fought (R34): the whole garrison live, and a bot that walks the route and shoots whoever it sees
/// (<see cref="LairFighter"/>). R30 measured the duel and nothing before it: "the fights on the way to
/// him have not been played by anybody or by a bot".
/// </summary>
public sealed class LairFightTests(ITestOutputHelper output)
{
    /// <summary>
    /// Where the duel's bot stands: just inside the dining room's door, in the middle, with both
    /// galleries and all four arches in view. (R30's stood under the north gallery, and saw half of it.)
    /// </summary>
    internal static readonly (float X, float Z) DuelStand = (258.2f, 8f);

    /// <summary>Fights from the back door to the car, the garrison live. Stops where it dies or sticks.</summary>
    internal static (bool Reached, string Where, string Log, LairFighter Bot) FightToTheCar(GameSim sim, BotSkill skill, uint seed, bool vests)
    {
        Level level = sim.Level;
        LairFighter bot = new(sim, skill, seed);
        List<string> log = [];
        string where = "the first ledge";
        int Down() => sim.Guards.All.Count(guard => guard.Mind == GuardMind.Down);
        void Note(string stage) => log.Add($"{stage} at {sim.Seconds:0} s: {sim.Vitals.Health:0}+{sim.Vitals.Armour:0}, {Down()} down, {sim.PartiesOut} parties, {sim.Weapons.Current?.Magazine}+{sim.Weapons.Current?.Reserve} rounds");
        bool Stage(string name, Func<bool> work)
        {
            where = name;
            bool done = work();
            Note(done ? name : name + " (STOPPED)");
            return done;
        }

        bool Opened(string reader) => sim.Devices.Status[LairRun.Device(level, reader)].Opened;

        bool reached =
            Stage("the first ledge and the slab", () => (!vests || bot.Go((3.9f, 5f))) && bot.Go((4.4f, 6.4f), (8f, 5.4f), (19f, 5.6f), (22.3f, 7f), (22.3f, 13.5f)))
            && Stage("the side cave", () => bot.Go((27.4f, 18.8f), (30.6f, 18.4f)) && bot.GoToBody(Lair.CardHolders[0]) && sim.Devices.Card >= CardLevel.Blue)
            && Stage("the passage and the platform", () => bot.Go((36f, 15f), (45.8f, 15f), (45.8f, 6.5f), (50f, 5.6f), (64f, 5.6f), (70f, 7.5f), (74.4f, 7.3f)))
            && Stage("the blue door", () => bot.Use(Lair.BlueX, 7.3f, 1.3f, 30f, () => Opened(Lair.BlueReader)) && bot.Go((75f, 5.5f), (80f, 6.5f)) && (!vests || bot.Go((82.6f, 4.6f))) && bot.Go((82.6f, 6.6f), (86f, 6.6f)))
            && Stage("the pump hall", () => bot.Go((94f, 6.2f), (104f, 13.4f), (118f, 14f)) && (!vests || bot.Go((118.2f, 21f), (118.4f, 22.4f), (118f, 14f))))
            && Stage("the control room", () => bot.Go((124f, 14f), (134.6f, 11.4f)) && bot.GoToBody(Lair.CardHolders[1]) && sim.Devices.Card >= CardLevel.Amber)
            && Stage("the amber door", () => bot.Go((138f, 11.5f), (146.6f, 13.4f), (149f, 13.4f), (154.4f, 13.3f)) && bot.Use(Lair.AmberX, 13.3f, 1.3f, 30f, () => Opened(Lair.AmberReader)) && bot.Go((154f, 11.5f), (160f, 11.5f)))
            && Stage("the quarters' corridor", () => bot.Go((167f, 11.5f), (178f, 11.5f)) && (!vests || bot.Go((178f, 14.6f), (182.6f, 16.6f), (178f, 14.6f), (178f, 11.5f))) && bot.Go((184f, 11.5f)))
            && Stage("the mess", () => bot.Go((188f, 11.5f), (196f, 11.8f), (204.5f, 12f)))
            && Stage("the cinema", () => bot.Go((207.8f, 11.4f), (207.8f, 14f)) && bot.GoToBody(Lair.CardHolders[2]) && sim.Devices.Card >= CardLevel.Red)
            && Stage("the red door", () => bot.Go((207.8f, 14f), (207.8f, 11f), (221f, 11f), (225f, 11f), (228.4f, 10.8f)) && bot.Use(Lair.RedX, 10.8f, 1.3f, 30f, () => Opened(Lair.RedReader)) && bot.Go((228f, 9f), (234f, 9f)));
        return (reached, where, string.Join(Environment.NewLine, log), bot);
    }

    [Theory]
    [InlineData("agent", "average", 8, 1)]
    [InlineData("agent", "good", 4, 3)]
    [InlineData("secret", "good", 4, 2)]
    [InlineData("covert", "near-perfect", 4, 1)]
    public void TheWalkToCorvane_FoughtByABot_WithEveryoneOnDuty(string clearance, string player, int runs, int atLeast)
    {
        Level level = LairTests.Build();
        BotSkill skill = BotSkill.All.Single(candidate => candidate.Name == player);
        Difficulty difficulty = Difficulty.Find(clearance);
        int reachedCar = 0, beatHim = 0;
        for (uint seed = 1; seed <= runs; seed++)
        {
            GameSim sim = Bays.NewSim(level, Lair.Bay, difficulty, seed: seed * 31u + 5u);
            (bool reached, string where, string log, LairFighter bot) = FightToTheCar(sim, skill, seed, difficulty.ArmourToFind);
            reachedCar += reached ? 1 : 0;
            string duel = string.Empty;
            if (reached)
            {
                LairRun run = new(sim);
                LairRuleTests.RideAcross(sim, run);
                // The landing: the rifle left there, and the vest beside it where there is one.
                run.Walk((252.2f, 9f), (252.2f, 5.2f), (253.4f, 5.2f));

                float before = sim.Vitals.Health + sim.Vitals.Armour;
                run.Walk((252.6f, 9f), DuelStand);
                double began = sim.Seconds;
                bool beaten = LairPlayTests.FightCorvane(sim, skill, seed, LairPlayTests.DuelMostSeconds);
                beatHim += beaten ? 1 : 0;
                duel = $" THE DUEL: {(beaten ? "WON" : sim.PlayerDead ? "died" : "timed out")} in {sim.Seconds - began:0} s, cost {before - sim.Vitals.Health - sim.Vitals.Armour:0} of {before:0}, he had {sim.Guards.DuellistLeft:0} left.";
            }

            output.WriteLine($"#{seed} {clearance}/{player}: {(reached ? "REACHED THE CAR" : sim.PlayerDead ? "died in " + where : "stuck in " + where)} at {sim.Seconds:0} s ({bot.FightSeconds:0} s of it with somebody in view); "
                + $"{sim.Vitals.Health:0}+{sim.Vitals.Armour:0}; shots {sim.Mission.Stats.Shots}, hits {sim.Mission.Stats.Hits}; struck by the car {sim.RailCarStruck}, lava {sim.DeadlyFloorDeaths}; at {sim.Player.Position}");
            output.WriteLine(log);
            if (duel.Length > 0)
            {
                output.WriteLine("#" + seed + duel);
            }
        }

        output.WriteLine($"{clearance}: {player} reached the car {reachedCar} times in {runs}, and beat Corvane {beatHim} times.");

        // What is asked is the whole of it: the walk, and then Corvane with what the walk left. The bot
        // stands in the open to shoot, so a row it wins a person wins. The numbers swing with small
        // changes to the level (the average bot on Agent has been anything from none in eight to four),
        // so what is asked is low: that it can be done at all by the player the campaign names.
        Assert.True(beatHim >= atLeast, $"On {clearance} a player who is {player} fought through and beat Corvane {beatHim} times in {runs}; {atLeast} were asked.");
    }
}
