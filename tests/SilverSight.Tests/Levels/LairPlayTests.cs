using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>
/// LAIR played end to end by a scripted player sending plain commands: the three cards off the three
/// who carry them, the three blast doors, the car across the crater, Corvane fought by a bot of an
/// ordinary player's skill, the choice, and the lift. The garrison is not there (the fights on the way
/// have not been played by anybody); Corvane is.
/// </summary>
public sealed class LairPlayTests(ITestOutputHelper output)
{
    /// <summary>
    /// The longest a bot is given for the duel, in seconds. It was 240 when it was one fight with him
    /// alone; it is three now, each with his house guard first and his comings and goings (R36).
    /// </summary>
    internal const float DuelMostSeconds = 300f;

    /// <summary>Fights Corvane with a bot until he is beaten, the player is down, or time runs out.</summary>
    internal static bool FightCorvane(GameSim sim, BotSkill skill, uint seed, float atMostSeconds)
    {
        // It holds its ground: with nothing of him in view it waits where it is for him to show himself,
        // and does not go looking. It aims at whatever of him shows over his cover (LairDuelBot).
        LairDuelBot bot = new(sim, skill, seed, LairRun.Guard(sim, Lair.Corvane));
        for (int i = 0; i < atMostSeconds * 60f && !sim.DuelBeaten && !sim.PlayerDead; i++)
        {
            sim.Step(bot.Next(), LairTests.Step);
        }

        return sim.DuelBeaten;
    }

    [Theory]
    [InlineData("agent")]
    [InlineData("secret")]
    [InlineData("covert")]
    public void TheWholeMission_IsDone_FromTheBackDoorToTheLift_ByAScriptedPlayer(string clearance)
    {
        Level level = LairTests.Build();
        GameSim sim = Bays.NewSim(level, Lair.Bay, Difficulty.Find(clearance));
        LairRun run = new(sim);
        run.SendSoldiersAway();
        bool secret = clearance != "agent", covert = clearance == "covert";
        Assert.Equal(Lair.ChargesIssued, sim.Devices.Charges);
        Assert.Equal(secret ? ObjectiveState.Open : ObjectiveState.Waiting, sim.Mission.StateOf("technicians"));
        Assert.Equal(covert ? ObjectiveState.Open : ObjectiveState.Waiting, sim.Mission.StateOf("pumps"));
        int free = 0;
        void Free(float x, float z)
        {
            // Hold Use on them until they get up; they make their own way out from there.
            int figure = LairRun.Figure(level, Lair.Technicians[free]);
            run.UseAt(x, z, 8f, () => sim.People.PersonOf(figure)!.State is PersonState.Leaving or PersonState.Safe, height: 0.9f);
            free++;
        }

        // The tubes: the ledge, the first slab, the side cave (the foreman's card where he fell), the
        // passage, the second slab, the platform, the blue door.
        run.Walk((8f, 5.4f), (19f, 5.6f), (22.3f, 7f), (22.3f, 13.5f));
        if (secret)
        {
            // The tubes' technician: no key in hand yet, so the padlock is shot off.
            run.Walk((15.75f, 20f));
            int padlock = LairRun.Device(level, Lair.CellLocks[0]);
            run.Take(SilverSight.Sim.Weapons.Arsenal.Krieg.Id);
            run.FireAt(() => level.Def.Devices[padlock].Position, 8, () => sim.Devices.Status[padlock].Opened);
            Assert.True(sim.Devices.Status[padlock].Opened);
            run.Walk((15.75f, 20.6f), (15.75f, 23.5f));
            Free(15.75f, 24.8f);
            run.Walk((15.75f, 20.6f));
        }

        run.Walk((27.4f, 18.8f), (30.6f, 18.4f), (30.5f, 16.7f));
        Assert.Equal(CardLevel.Blue, sim.Devices.Card);
        run.Walk((30.6f, 18.4f), (36f, 15f), (45.8f, 15f), (45.8f, 6.5f), (50f, 3.9f), (64f, 5.6f), (70f, 7.5f), (74.4f, 7.3f));
        Assert.False(run.Try(79f, 5.5f, 2f), "Walked through the blue door.");
        run.Walk((74.4f, 7.3f));
        run.UseAt(Lair.BlueX, 7.3f, 4f, () => sim.Devices.Status[LairRun.Device(level, Lair.BlueReader)].Opened, height: 1.3f);
        run.Walk((75f, 5.5f), (80f, 6.5f), (86f, 6.6f));
        Assert.Equal(Lair.PumpHall, run.Room);

        // The works. By the pipe gallery when there is anything to do off it; straight across the hall when not.
        if (secret)
        {
            run.Walk((93.8f, 8.4f), (93.8f, 20f), (92f, 22.6f), (92f, 25.8f));
            if (covert)
            {
                // Down to the pit, and a charge on each pump.
                run.Walk((97.1f, 26.4f), (97.1f, 36.4f));
                Assert.Equal(Lair.Pit, run.Room);
                Assert.Equal(Lair.PitY, sim.Player.Position.Y, 0.05f);
                (float StandX, float SpotX, float Z)[] pumps = [(96.5f, 95.44f, 39f), (96.5f, 95.44f, 46f), (109.5f, 110.56f, 46f), (109.5f, 110.56f, 39f)];
                for (int i = 0; i < pumps.Length; i++)
                {
                    int left = sim.Devices.Charges;
                    run.Walk((pumps[i].StandX, pumps[i].Z));
                    run.UseAt(pumps[i].SpotX, pumps[i].Z, 5f, () => sim.Devices.Charges == left - 1);

                    // Nobody is waiting for these, so nothing counts them down (it read CHARGE 166666:40).
                    Assert.NotEqual(GameSim.FuseLabel, sim.Waiting?.Label);
                }

                run.Wait(0.2f);
                Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("pumps"));
                Assert.Equal(0, sim.Devices.Charges);

                // They are on a long clock: nothing goes off while anybody is here.
                run.Walk((97.1f, 37f), (97.1f, 26.4f));
                Assert.Equal(0, sim.Explosions);
            }

            // The works' key is on a man in the control room: there first, by the gallery's door; then
            // the room off the control room, and back to the one off the gallery.
            run.Walk((105f, 26.4f), (118f, 25.2f), (126f, 25.6f), (132f, 25.6f), (132f, 22.4f), (134.8f, 20.4f), (134.8f, 12f), (128f, 11.8f), (126.4f, 11.7f));
            Assert.Contains(Lair.CellKeys[1], sim.Devices.Keys);
            run.Walk((130f, 9f), (130f, 4.9f));
            free = 2;
            Free(131.6f, 4.4f);
            run.Walk((130f, 8.4f), (134.8f, 12f), (134.8f, 20.4f), (132f, 22.4f), (132f, 25.6f), (127f, 26.4f), (127f, 28.8f));
            free = 1;
            Free(127f, 30.2f);
            free = 3;
            run.Walk((127f, 26.2f), (132f, 25.6f), (132f, 22.4f), (134.8f, 20.4f), (134.8f, 12f), (134.6f, 11.4f));
        }
        else
        {
            run.Walk((94f, 6.2f), (118f, 14f), (124f, 14f), (134.6f, 11.4f));
        }

        // The chief's card, where he fell; the corridor; the amber door.
        run.Walk((136.4f, 10.2f));
        Assert.Equal(CardLevel.Amber, sim.Devices.Card);
        run.Walk((138f, 11.5f), (146.6f, 13.4f), (149f, 13.4f), (154.4f, 13.3f));
        run.UseAt(Lair.AmberX, 13.3f, 4f, () => sim.Devices.Status[LairRun.Device(level, Lair.AmberReader)].Opened, height: 1.3f);
        run.Walk((154f, 11.5f), (160f, 11.5f), (167f, 11.5f));
        if (secret)
        {
            Assert.Contains(Lair.CellKeys[3], sim.Devices.Keys);
            run.Walk((167f, 14.6f));
            Free(167f, 16.2f);
            run.Wait(30f, () => sim.People.HostagesSafe == 4);
            Assert.Equal(4, sim.People.HostagesSafe);
            run.Wait(0.2f);
            Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("technicians"));
            run.Walk((167f, 11.5f));
        }

        // The quarters: the corridor, the mess, the cinema (the captain's card between the rows), the landing, the red door.
        run.Walk((184f, 11.5f), (188f, 11.5f), (196f, 11.8f), (204.5f, 12f), (207.8f, 11.4f), (207.8f, 14f), (215f, 14.1f));
        Assert.Equal(CardLevel.Red, sim.Devices.Card);
        run.Walk((207.8f, 14f), (207.8f, 11f), (221f, 11f), (225f, 11f), (228.4f, 10.8f));
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("red"));
        run.UseAt(Lair.RedX, 10.8f, 4f, () => sim.Devices.Status[LairRun.Device(level, Lair.RedReader)].Opened, height: 1.3f);
        run.Wait(0.2f);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("red"));
        Assert.Equal(1, sim.BypassLeft);
        run.Walk((228f, 9f), (234f, 9f));

        // Across the crater. He makes his offer, and it is heard out.
        LairRuleTests.RideAcross(sim, run);
        Assert.True(sim.RideOfferHeard);
        run.Wait(0.2f);

        // The rifle left on the landing is taken on the way in: it is there for what comes next (R34),
        // and since R35 what is issued is the Krieg.
        run.Walk((252.6f, 9f), (252.4f, 6.4f));
        Assert.True(sim.Weapons.SlotOf(SilverSight.Sim.Weapons.Arsenal.KoltVarga74.Id) >= 0, "The rifle on the landing was not taken.");
        run.Walk((252.6f, 9f), LairFightTests.DuelStand);
        Assert.True(sim.DuelBegun);

        // The duel, fought by a bot of the skill the clearance is meant for (CAMPAIGN: average, good,
        // near-perfect), behind the vest from the armoury where there is one to find. Covert Agent has none.
        if (!covert)
        {
            sim.Vitals.AddArmour(SilverSight.Sim.Player.PlayerVitals.MaxArmour);
        }

        float health = sim.Vitals.Health + sim.Vitals.Armour;
        double began = sim.Seconds;
        // (A good shot at every clearance below Covert: this test is of the mission's order, and who
        // should win the duel is the next test's and LairFightTests'. The duel is minutes long now, and
        // an average bot on an off day ran this one out of time.)
        bool beaten = FightCorvane(sim, covert ? BotSkill.NearPerfect : BotSkill.Good, 7, 300f);
        output.WriteLine($"{clearance}: the duel took {sim.Seconds - began:0} s and cost {health - sim.Vitals.Health - sim.Vitals.Armour:0} of {health:0}; shots {sim.Mission.Stats.Shots}, hits {sim.Mission.Stats.Hits}.");
        Assert.True(beaten, $"The bot did not beat him: dead {sim.PlayerDead}, he has {sim.Guards.DuellistLeft:0} left.");
        run.Wait(0.3f);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("corvane"));

        // The choice: spared on Agent and Covert Agent, not on Secret Agent. It counts either way.
        FigureState corvane = sim.Guards.BodyOf(LairRun.Guard(sim, Lair.Corvane));
        if (clearance == "secret")
        {
            for (int i = 0; i < 60 * 60 && corvane.IsAlive; i++)
            {
                sim.Step(new Trigger(sim).At(corvane.Position + Vector3.UnitY * 1.62f), LairTests.Step);
            }

            Assert.False(corvane.IsAlive);
            run.Wait(0.2f);
            Assert.False(sim.DuelSpared);
        }
        else
        {
            run.Holster();
            Assert.True(sim.DuelSpared);
        }

        // The lift.
        run.Walk(LairRuleTests.ToTheLift);
        run.Wait(0.5f);
        output.WriteLine($"{clearance}: done in {sim.Mission.Stats.Seconds:0} s at a run, the garrison absent; spared {sim.DuelSpared}; "
            + string.Join("; ", sim.Mission.Objectives.Select((o, i) => $"{o.Id}={sim.Mission.StateOf(i)}")));
        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);
        Assert.Equal(clearance != "secret", sim.DuelSpared);
        Assert.All(Enumerable.Range(0, sim.Mission.Objectives.Count), i => Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf(i)));
    }

    /// <summary>A hand on the trigger and nothing else: turns to a place and fires when it is on it.</summary>
    private readonly struct Trigger(GameSim sim)
    {
        public PlayerCommand At(Vector3 point)
        {
            Vector3 to = point - sim.ViewEye;
            float yaw = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - sim.Player.Yaw, MathF.Tau);
            float pitch = MathF.Atan2(to.Y, MathF.Sqrt(to.X * to.X + to.Z * to.Z)) - sim.Player.Pitch;
            bool on = MathF.Abs(yaw) < 0.01f && MathF.Abs(pitch) < 0.01f && sim.Level.HasLineOfSight(sim.State, sim.ViewEye, point, sim.Player.Room);
            return new PlayerCommand(Vector2.Zero, Math.Clamp(yaw, -0.15f, 0.15f), Math.Clamp(pitch, -0.15f, 0.15f), on && sim.Tick % 12 == 0 ? CommandButtons.Fire : CommandButtons.None);
        }
    }

    /// <summary>Duels fought at the same time: enough to help, few enough to leave the machine room for the other tests.</summary>
    private const int FightsAtOnce = 4;

    [Theory]
    // (R36: forty-eight fights a row, not twelve, and the same shares asked: 8 and 7 in 12. In three
    // rounds the luck of a dozen fights swings from 6 to 11, whoever is fighting.)
    [InlineData("agent", "average", 48, 32)]
    [InlineData("secret", "average", 12, 0)]
    [InlineData("secret", "good", 48, 28)]
    [InlineData("covert", "good", 12, 0)]
    [InlineData("covert", "near-perfect", 48, 28)]
    public void TheDuel_IsWonByWhoItShouldBe_AtEachClearance(string clearance, string player, int fights, int atLeast)
    {
        // CAMPAIGN's balance rule: an average player wins on Agent, a good one on Secret Agent, and only
        // a near-perfect one on Covert Agent. The duel alone, fresh off the car, behind one vest where
        // the clearance has one to find, many times over with a different seed each; the bot stands in
        // the open, which nobody should. Rows with nothing asked of them are measurements.
        BotSkill skill = BotSkill.All.Single(candidate => candidate.Name == player);
        int won = 0;
        string[] lines = new string[fights];

        // Each fight has its own level, sim and seed, so they can be fought side by side: the same fights
        // with the same ends, in a quarter of the time (R40).
        Parallel.For(1, fights + 1, new ParallelOptions { MaxDegreeOfParallelism = FightsAtOnce }, number =>
        {
            uint seed = (uint)number;
            Level level = LairTests.Build();
            // A sim of its own seed each time, so that his dice differ from fight to fight as well as the bot's.
            Difficulty difficulty = Difficulty.Find(clearance);
            GameSim sim = new(level, new Vector3(236f, Lair.FloorY, 9f), -MathF.PI / 2f, seed: seed * 97u + 3u, loadout: Bays.LoadoutOf(level, difficulty), difficulty: difficulty);
            LairRun run = new(sim);
            LairRuleTests.RideAcross(sim, run);
            sim.Vitals.AddArmour(difficulty.ArmourToFind ? SilverSight.Sim.Player.PlayerVitals.MaxArmour : 0f);
            run.Walk((252.6f, 9f), LairFightTests.DuelStand);
            double began = sim.Seconds;
            bool beaten = FightCorvane(sim, skill, seed, DuelMostSeconds);
            Interlocked.Add(ref won, beaten ? 1 : 0);
            lines[number - 1] = ($"{(beaten ? "won" : sim.PlayerDead ? "died" : "timed out")} in {sim.Seconds - began:0} s, health {sim.Vitals.Health:0}+{sim.Vitals.Armour:0}, he had {sim.Guards.DuellistLeft:0} left; round {sim.DuelRound}, out {sim.DuelSpells} times; {sim.Mission.Stats.Hits} hits of {sim.Mission.Stats.Shots}; he fired {Fired(true, false)}, {Fired(true, true)} aimed true; his house guard {Fired(false, false)}, {Fired(false, true)}");

            int Fired(bool his, bool trueOnly) => sim.Events.Count(e => e.Kind == SimEventKind.GuardFired
                && (e.Subject == LairRun.Figure(level, Lair.Corvane)) == his && (!trueOnly || e.Amount > 0.5f));
        });

        output.WriteLine($"{clearance}: {player} beat Corvane {won} times in {fights}.");
        Array.ForEach(lines, output.WriteLine);
        Assert.True(won >= atLeast, $"On {clearance} a player who is {player} beat him {won} times in {fights}; {atLeast} were asked.");
    }
}
