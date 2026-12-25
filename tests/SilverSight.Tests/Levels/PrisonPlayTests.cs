using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>
/// PRISON played (R25). A scripted player goes the whole way at each clearance with the contractors
/// taken out of it but the three who carry the cards: it proves the mission can be finished, the route
/// walked and every gate opened with what the floor before it gives. And a fighting bot takes on the
/// cells' floor as it stands, to say by numbers whether the first fight is one a player can win.
/// </summary>
public sealed class PrisonPlayTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData("agent")]
    [InlineData("secret")]
    [InlineData("covert")]
    public void TheWholeMission_IsDone_FromTheCellToTheRoad_ByAScriptedPlayer(string clearance)
    {
        Level level = PrisonTests.Build();
        GameSim sim = Bays.NewSim(level, Prison.Bay, Difficulty.Find(clearance));
        bool secret = clearance != "agent", covert = clearance == "covert";
        PrisonRun.SendAway(sim, Prison.MealGuard, Prison.MiddleChief, Prison.Foreman);
        PrisonRun.PutDown(sim, Prison.MiddleChief);
        PrisonRun.PutDown(sim, Prison.Foreman);
        PrisonRun run = new(sim);
        Assert.Empty(sim.Weapons.Slots);

        // The cell: the blow, the gun, the card.
        run.TakeTheMealGuard();
        Assert.Single(sim.Weapons.Slots);
        Assert.Equal(CardLevel.Blue, sim.Devices.Card);
        run.Walk((2.35f, 4.6f), (2.35f, 7.5f));

        if (covert)
        {
            // Three cells along: the other prisoner, who will wait.
            Person prisoner = sim.People.PersonOf(PrisonTests.Figure(level, Prison.Prisoner))!;
            run.Walk((12.35f, 7.5f), (12.35f, 4.6f), (12.5f, 3.6f));
            run.UseAt(12.6f, 2.6f, 5f, () => prisoner.State != PersonState.Held);
            run.Press(CommandButtons.None);
            run.Walk((12.35f, 4.6f), (12.35f, 7.5f));
        }

        // The cells' gate, and up.
        run.Walk((28.9f, 8.3f));
        run.UseAt(29.97f, 8.6f, 4f, () => sim.Devices.Status[PrisonTests.Device(level, Prison.CellReader)].Opened);
        run.Walk((29f, 7.5f), (33f, 7.5f), (36.4f, 7.5f), (41.8f, 7.5f), (43f, 10.8f));
        Assert.Equal(Prison.MiddleY, sim.Player.Position.Y, 0.2f);

        // The middle floor: your gear, and on Secret your file.
        run.Walk((39f, 10.8f), (21f, 10.8f), (21f, 8f), (20.6f, 5.75f), (19.6f, 5.75f), (21.6f, 5.75f), (22.5f, 5.75f));
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("gear"));
        run.Walk((21f, 8f), (21f, 10.8f));
        if (secret)
        {
            run.Walk((11f, 10.8f), (11f, 8f), (13.5f, 4.7f));
            run.UseAt(13.5f, 3.6f, Prison.WipeFileSeconds + 2f, () => sim.Devices.Status[PrisonTests.Device(level, Prison.FileTerminal)].Opened);
            Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("file"));
            run.Walk((11f, 8f), (11f, 10.8f));
        }

        // The floor chief's card, from where they fell in the office; the amber gate; up.
        run.Walk((15f, 10.8f), (15f, 13.4f), (13.6f, 14.4f));
        Assert.Equal(CardLevel.Amber, sim.Devices.Card);
        run.Walk((15f, 13.4f), (15f, 10.8f), (7.1f, 11.4f));
        run.UseAt(6.03f, 11.9f, 4f, () => sim.Devices.Status[PrisonTests.Device(level, Prison.MiddleReader)].Opened);
        run.Walk((7f, 10.8f), (3f, 10.8f), (3f, 6.4f), (3f, 0.2f), (3f, -1.5f));
        Assert.Equal(Prison.TopY, sim.Player.Position.Y, 0.2f);

        // The top floor: the foreman's card in the duty office, the bay, the shutter.
        run.Walk((8f, -1.5f), (29f, -1.5f), (33f, -1.5f), (34.4f, -3.1f));
        Assert.Equal(CardLevel.Red, sim.Devices.Card);
        run.Walk((36f, -1.5f), (40f, -1.5f), (46f, 1f), (56.6f, 1.6f));
        Assert.NotEqual(MissionOutcome.Complete, sim.Mission.Outcome);
        run.UseAt(57.97f, 2.2f, 4f, () => sim.Devices.Status[PrisonTests.Device(level, Prison.ShutterReader)].Opened);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("shutter"));
        double started = sim.Seconds;

        // The minute, and out. The road is not reached a second early.
        run.Walk((56.8f, -1f));
        run.Wait(Prison.ShutterSeconds + 4f, () => sim.Seconds - started >= Prison.ShutterSeconds + 1.5);
        run.Walk((59.4f, -1f), (62f, -1f));
        Assert.True(sim.HandedOver(0), "Hask said nothing.");
        if (covert)
        {
            // The prisoner set off when the shutter started, and comes out by the same way.
            run.Wait(90f, () => sim.People.HostagesSafe == 1);
            Assert.True(sim.People.HostagesSafe == 1, $"The prisoner is not out: at {sim.Figures.States[PrisonTests.Figure(level, Prison.Prisoner)].Position}.");
            Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("prisoner"));
        }

        run.Walk((68f, -1f));
        run.Wait(0.5f);
        output.WriteLine($"{clearance}: {sim.Mission.Stats.Seconds:0} s at a run with nobody in the way, outcome {sim.Mission.Outcome}. "
            + string.Join("; ", sim.Mission.Objectives.Select((objective, i) => $"{objective.Id}={sim.Mission.StateOf(i)}")));
        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);
    }

    [Theory]
    [InlineData("agent")]
    [InlineData("covert")]
    public void AQuietPrisoner_CreepsFromTheCellToTheirGear_WithEveryoneAtTheirPost_AndNobodyTheWiser(string clearance)
    {
        // Gavin, 25 Dec 2026: "I think it's impossible to get out without killing/knocking out or not
        // being seen ... It also didnt seem possible to get to my gear without being seen". He chose
        // "sneak to gear, then loud". Everyone is in the building; one blow is struck, in the cell.
        Level level = PrisonTests.Build();
        GameSim sim = Bays.NewSim(level, Prison.Bay, Difficulty.Find(clearance));
        PrisonRun run = new(sim);
        FigureState walker = sim.Figures.States[PrisonTests.Figure(level, "c.walk")], lobby = sim.Figures.States[PrisonTests.Figure(level, Prison.LobbyMan)];

        // "Nobody the wiser": nobody has stopped what they were doing over you. A man far down the block
        // who has you at the edge of his eye for a second and thinks nothing of it has not noticed you.
        bool Calm() => sim.Guards.All.All(guard => guard.Mind is GuardMind.Post or GuardMind.Patrol or GuardMind.Chat or GuardMind.Reserve or GuardMind.Down);
        void Quiet(string where) => Assert.True(Calm() && !sim.Guards.AlarmOn && sim.PartiesOut == 0 && sim.Vitals.Health > 99f && !sim.Mission.Stats.Seen,
            $"Noticed {where}: hunting {sim.Guards.Hunting}, alarm {sim.Guards.AlarmOn}, parties {sim.PartiesOut}, health {sim.Vitals.Health:0}, seen {sim.Mission.Stats.Seen}, at {sim.Player.Position} after {sim.Seconds:0} s. "
            + string.Join("; ", sim.Guards.All.Where(guard => guard.Mind is not (GuardMind.Post or GuardMind.Patrol or GuardMind.Chat or GuardMind.Reserve or GuardMind.Down)).Select(guard => $"{guard.Id} {guard.Mind}"))
            + " In view of: " + string.Join("; ", sim.Guards.All.Where(guard => guard.SeesPlayer).Select(guard => $"{guard.Id} at {sim.Figures.States[guard.Figure].Position} yaw {sim.Figures.States[guard.Figure].Yaw * 180f / MathF.PI:0} notice {guard.Notice:0.00}")));
        void Creep(params (float X, float Z)[] points)
        {
            foreach ((float x, float z) in points)
            {
                Assert.True(run.CreepTo(x, z), $"Stopped short of ({x}, {z}) at {sim.Player.Position} in {run.Room}.");
                Quiet($"on the way to ({x}, {z})");
            }
        }

        // The blow, the card; then out of the door's line while the block's walker comes west and turns.
        run.TakeTheMealGuard();
        Assert.Equal(CardLevel.Blue, sim.Devices.Card);
        Creep((3.9f, 4.4f));
        Quiet("in the cell");
        run.Wait(60f, () => walker.Position.X < 6f);
        run.Wait(30f, () => walker.Position.X > 11f);
        Assert.True(walker.Position.X > 11f, $"The walker never went east again: at {walker.Position}.");
        Quiet("waiting for the walker to go by");

        // Behind them down the block, and into the showers as they stand at the far end.
        Creep((2.35f, 4.8f), (2.35f, 7f), (24.9f, 7f), (25f, 5.2f), (28f, 4.4f));
        Quiet("following the walker to the showers");
        run.Wait(30f, () => walker.Position.X < 19f);
        Quiet("in the showers");

        // The gate, in the dark end of the block; the man beyond it is at his desk with his back to it.
        Creep((25f, 5.2f), (25.2f, 6.9f), (29.25f, 8.65f));
        Assert.True(lobby.Position.Z < 6f);
        Quiet("at the gate");
        run.UseAt(29.97f, 8.6f, 3f, () => sim.Devices.Status[PrisonTests.Device(level, Prison.CellReader)].Opened);
        Creep((29.3f, 7.5f), (31f, 7.5f), (33.6f, 8.1f), (36.4f, 7.8f), (41.9f, 7.5f));
        Quiet("past the lobby and up the stair");
        Assert.Equal(Prison.MiddleY, sim.Player.Position.Y, 0.2f);

        // The service door, the pipes, the back of the property store, and what is on its table.
        Creep((43.7f, 5.6f), (43.7f, 2.4f), (40f, 1.8f), (25.4f, 1.8f), (24.8f, 2.3f), (24.8f, 3.4f), (24.2f, 4.45f), (22.5f, 4.45f), (21.6f, 4.45f), (20.6f, 4.45f));
        Quiet("in the property store, behind the clerk");
        Assert.Equal(1, sim.Mission.Stats.KnockOuts + sim.Mission.Stats.Kills);
        Creep((19.6f, 4.45f));
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("gear"));
        output.WriteLine($"{clearance}: the gear in hand after {sim.Seconds:0} s, one blow struck, nobody the wiser.");

        // And then it is the fight it was: they come down for whoever has their things back.
        run.Wait(8f, () => sim.PartiesOut > 0);
        Assert.Equal(1, sim.PartiesOut);
    }

    [Fact]
    public void TheCellsFloor_AsItStands_IsAFightAGoodPlayerCanWinWithTheMealGuardsRifle()
    {
        // Agent. You have just taken the rifle and stepped out into the block; the floor's six others
        // are live, and so are the two beyond the gate, who come when they hear it.
        Level level = PrisonTests.Build();
        string[] floor = ["c.walk", Prison.DayRoomMan, "c.guard.a", "c.guard.b", "c.store.man", "c.lobby.a"];
        int wins = 0, runs = 0;
        foreach (BotSkill skill in (BotSkill[])[BotSkill.Average, BotSkill.Good])
        {
            for (uint seed = 1; seed <= 3; seed++)
            {
                GameSim sim = Bays.NewSimAt(level, Prison.Bay, Difficulty.Agent, new Vector3(2.35f, Prison.CellsY, 7f), -MathF.PI / 2f);
                PrisonRun.SendAway(sim, floor);
                sim.TakeWeapon(Arsenal.KoltVarga74);
                FighterBot bot = new(sim, skill, seed, weapon: 1);
                int[] figures = [.. floor.Select(id => PrisonTests.Figure(level, id))];
                bool won = false;
                for (int i = 0; i < 150 * 60 && !sim.PlayerDead && !won; i++)
                {
                    sim.Step(bot.Next(), FighterBot.Step);
                    sim.Events.Clear();
                    sim.Messages.Clear();
                    sim.Guards.Spoken.Clear();
                    won = figures.All(figure => sim.Figures.States[figure].IsDown);
                }

                runs++;
                wins += won ? 1 : 0;
                int down = figures.Count(figure => sim.Figures.States[figure].IsDown);
                output.WriteLine($"{skill.Name} #{seed}: {(won ? "won" : sim.PlayerDead ? "died" : "ran out of time")} at {sim.Seconds:0} s, {down} of {figures.Length} down, health {sim.Vitals.Health:0}.");
            }
        }

        // A bot that stands in a corridor and shoots is a poor player; if it never wins, no person would.
        // R29: it was 1 of 3 for the average bot. With one man asleep and one gone upstairs it is 2 of 3,
        // and the good bot wins every time.
        Assert.True(wins >= 4, $"The first fight was won only {wins} times in {runs}: see the output.");
    }
}
