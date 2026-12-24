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
/// JUNGLE walked: the one road from the landing up the winding river and the falls, over the hill, round
/// the camp's north wall and down on the gate from outside (R29), and the whole mission through both
/// halves on each clearance by a scripted player. The camp's soldiers are absent for the whole-mission
/// runs: they say the mission can be done, and nothing about whether it is hard. What the commandos and
/// the soldiers do to each other is in <see cref="JungleRuleTests"/>.
/// </summary>
public sealed class JunglePlayTests(ITestOutputHelper output)
{
    private const float Step = JungleTests.Step;

    /// <summary>A scripted player: walks a list of points, turns to face things, holds Use.</summary>
    internal sealed class Player(GameSim sim)
    {
        private readonly WalkerBot _bot = new(sim);

        public string Room => _bot.Room;

        public void Walk(params (float X, float Z)[] points)
        {
            foreach ((float x, float z) in points)
            {
                Assert.True(_bot.WalkTo(x, z, seconds: 40f), $"Stopped short of ({x}, {z}) at {sim.Player.Position} in {Room}.");
            }
        }

        public void Face(float x, float z)
        {
            for (int i = 0; i < 120; i++)
            {
                Vector2 to = new Vector2(x, z) - new Vector2(sim.Player.Position.X, sim.Player.Position.Z);
                float off = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Y) - sim.Player.Yaw, MathF.Tau);
                if (MathF.Abs(off) < 0.02f)
                {
                    break;
                }

                sim.Step(new PlayerCommand(Vector2.Zero, Math.Clamp(off, -0.2f, 0.2f), 0f, CommandButtons.None), Step);
            }
        }

        /// <summary>Turns to face a plan point, then holds Use until a condition holds or time runs out.</summary>
        public void UseAt(float x, float z, float seconds, Func<bool> until)
        {
            Face(x, z);
            for (int i = 0; i < seconds * 60f && !until(); i++)
            {
                sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Use }, Step);
            }

            sim.Step(PlayerCommand.Idle, Step);
            Assert.True(until(), $"Use at ({x}, {z}) did nothing in {seconds} s, from {sim.Player.Position} in {Room}. Prompt: '{sim.Devices.Prompt.Text}' / '{sim.People.Prompt.Text}'.");
        }

        public void Press(CommandButtons button)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = button }, Step);
            sim.Step(PlayerCommand.Idle, Step);
        }

        /// <summary>Takes out the detonator, as a person would, and pulls its trigger.</summary>
        public void Detonate()
        {
            int slot = sim.Weapons.SlotOf(SilverSight.Sim.Weapons.Arsenal.Detonator.Id);
            Assert.True(slot >= 0, "No detonator is carried.");
            sim.Step(PlayerCommand.Idle with { SelectWeapon = slot + 1 }, Step);
            Wait(2f, () => sim.Weapons.CurrentIndex == slot && sim.Weapons.Phase == SilverSight.Sim.Weapons.WeaponPhase.Ready);
            Assert.Equal(slot, sim.Weapons.CurrentIndex);
            Press(CommandButtons.Fire);
        }

        public void Wait(float seconds, Func<bool>? until = null) => JungleTests.Run(sim, seconds, until);
    }

    internal static int Device(Level level, string id) => Enumerable.Range(0, level.Def.Devices.Count).First(i => level.Def.Devices[i].Id == id);

    internal static int Figure(Level level, string id) => Enumerable.Range(0, level.Figures.Count).First(i => level.Figures[i].Def.Id == id);

    /// <summary>
    /// Takes every soldier out of the level before it starts, the men an alarm would bring as well: gone,
    /// and counted as nobody's doing. (Only hidden, they still stood in the way, and the reserves came
    /// out when the gate went.)
    /// </summary>
    internal static void SendSoldiersAway(GameSim sim)
    {
        foreach (GuardState guard in sim.Guards.All)
        {
            sim.Mission.NoteGuardHit(guard.Figure, sim.Tick + 1);
            sim.Figures.States[guard.Figure].Health = 0f;
            sim.Figures.States[guard.Figure].Absent = true;
        }
    }

    // The lower river: south of the first spur, north of the second, into the pool.
    internal static readonly (float X, float Z)[] LowerRiver = [(20f, 72f), (30f, 70f), (52f, 74.5f), (59.5f, 74.5f), (65f, 74f), (67f, 66.5f), (75f, 66f), (82f, 67f), (84f, 69f), (88.5f, 76.6f), (93f, 76.8f)];

    // The falls, south of the rock: round the end of each ledge in turn.
    internal static readonly (float X, float Z)[] UpTheFalls = [(97.6f, 76.9f), (97.7f, 73.2f), (99.6f, 73.2f), (99.7f, 76.8f), (102.5f, 76.8f), (106f, 74f)];

    // The upper river: south of the third spur, north of the fourth, to the foot of the hill.
    internal static readonly (float X, float Z)[] UpperRiver = [(112f, 74.5f), (124f, 73.5f), (129.5f, 74.8f), (138f, 74.5f), (141.5f, 69.2f), (145.2f, 68.8f), (146.6f, 67f), (158.5f, 67f), (162f, 70f), (167f, 66f)];

    // Up the hill's path and round the camp by its north wall to the outside of the gate.
    internal static readonly (float X, float Z)[] RoundTheCamp = [(167f, 34f), (169.5f, 22f), (169.5f, 6f), (160f, 4.3f), (110f, 4.3f), (108f, 8f), (107.6f, 26.5f), (110.6f, 31f)];

    private static void ToTheHill(Player player)
    {
        player.Walk(LowerRiver);
        player.Walk(UpTheFalls);
        player.Walk(UpperRiver);
    }

    [Fact]
    public void TheOneRoad_IsWalked_FromTheLandingToTheOutsideOfTheGate()
    {
        Level level = JungleTests.Build();
        GameSim sim = JungleTests.Quiet(level);
        SendSoldiersAway(sim);
        Player player = new(sim);
        player.Walk(LowerRiver);
        Assert.Equal(0f, sim.Player.Position.Y, 0.2f);
        player.Walk(UpTheFalls);
        Assert.Equal(Jungle.CampY, sim.Player.Position.Y, 0.2f);
        player.Walk(UpperRiver);
        player.Walk(RoundTheCamp);
        Assert.True(sim.Player.Position.X < Jungle.CampWest, "The road ended inside the palisade.");
        output.WriteLine($"Landing to the outside of the gate: {sim.Seconds:0} s at a run, with nobody there.");
    }

    [Fact]
    public void TheCaveBehindTheFalls_AndTheMastOnTheHill_AreWalked_AndTheGateStopsAWalker()
    {
        Level level = JungleTests.Build();
        GameSim sim = JungleTests.Quiet(level);
        SendSoldiersAway(sim);
        Player player = new(sim);

        // The cave, north of the rock; then the upper bed to the hill's foot and up to the mast.
        player.Walk((20f, 72f), (30f, 70f), (52f, 74.5f), (59.5f, 74.5f), (65f, 74f), (67f, 66.5f), (75f, 66f), (82f, 67f), (88.5f, 65f), (102.5f, 65f), (106f, 70f));
        Assert.Equal(Jungle.CampY, sim.Player.Position.Y, 0.2f);
        player.Walk(UpperRiver);
        player.Walk((167f, 34f), (184f, 33f), (190f, 28.4f));
        Assert.Equal(Jungle.HillY, sim.Player.Position.Y, 0.2f);

        // Round to the gate, and straight at it: it does not let a walker by.
        player.Walk((184f, 33f));
        player.Walk(RoundTheCamp);
        WalkerBot bot = new(sim);
        Assert.False(bot.WalkTo(118f, 31f, seconds: 6f), "A walker went through the gate before it was blown.");
        Assert.True(sim.Player.Position.X < Jungle.CampWest, $"The player is inside the palisade at {sim.Player.Position}.");
    }

    [Theory]
    [InlineData("agent")]
    [InlineData("secret")]
    [InlineData("covert")]
    public void TheWholeMission_IsDone_ThroughBothHalves_ByAScriptedPlayer(string clearance)
    {
        Level level = JungleTests.Build();
        GameSim sim = Bays.NewSim(level, Jungle.Bay, Difficulty.Find(clearance));
        SendSoldiersAway(sim);
        Player player = new(sim);
        bool secret = clearance != "agent", covert = clearance == "covert";
        Assert.Equal(Jungle.ChargesIssued, sim.Devices.Charges);

        ToTheHill(player);
        if (secret)
        {
            // On the way: a charge on the mast.
            player.Walk((167f, 34f), (184f, 33f), (190f, 28.4f));
            player.UseAt(Jungle.Mast.X, Jungle.Mast.Y, 5f, () => sim.Devices.Status[Device(level, Jungle.MastCharge)].Planted);
            Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("mast"));
            player.Walk((184f, 33f));
        }

        player.Walk(RoundTheCamp);

        // The gate: a charge on its outside, back behind the lorry, and the detonator.
        player.UseAt(Jungle.CampWest, 31f, 5f, () => sim.Devices.Status[Device(level, Jungle.GateCharge)].Planted);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("gate"));
        Assert.False(sim.People.AlliesIn);
        player.Walk((107.6f, 33.6f), (103.4f, 33.6f));

        // The old key does nothing now that the detonator is a thing carried.
        player.Press(CommandButtons.Gadget);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("gate"));
        player.Detonate();
        player.Wait(1f);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("gate"));
        Assert.True(sim.People.AlliesIn);
        Assert.True(sim.Vitals.Health > 99f, "The gate's charge hurt the man who set it off from behind the lorry.");

        // The second half, the west of the camp: the plans, with the commandos coming on behind.
        player.Walk((107.6f, 33.6f), (110.6f, 31f), (116f, 31f), (123f, 27f), (123f, 18.6f), (126f, 14.75f));
        player.Wait(2f, () => sim.Mission.StateOf("plans") == ObjectiveState.Done);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("plans"));
        if (secret)
        {
            // Through the gap in the inner wall to the east half.
            player.Walk((123f, 18.6f), (123f, 24f), (131f, 31f), (134f, 31f), (138.2f, 29f));
            if (covert)
            {
                player.Walk((138.2f, 21.5f), (Jungle.GunWest.X, 21.5f), (Jungle.GunWest.X, 18.2f));
                player.UseAt(Jungle.GunWest.X, Jungle.GunWest.Y, 5f, () => sim.Devices.Status[Device(level, Jungle.GunChargeWest)].Planted);
                player.Walk((Jungle.GunWest.X, 21.5f), (Jungle.GunEast.X, 21.5f), (Jungle.GunEast.X, 18.2f));
                player.UseAt(Jungle.GunEast.X, Jungle.GunEast.Y, 5f, () => sim.Devices.Status[Device(level, Jungle.GunChargeEast)].Planted);
                player.Walk((Jungle.GunEast.X, 23f), (145.2f, 27f));
                player.Detonate();
                player.Wait(1f);
                Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("guns"));
                Assert.True(sim.Vitals.Health > 99f);
            }

            player.Walk((145.2f, 31f), (145.2f, 44.9f), (151f, 45f), (151f, 48.4f));
            foreach ((string id, float x, float z) in ((string, float, float)[])[(Jungle.Scientists[0], 150f, 50f), (Jungle.Scientists[1], 154f, 51f), (Jungle.Scientists[2], 157.4f, 49f)])
            {
                Person scientist = sim.People.PersonOf(Figure(level, id))!;
                player.Walk((MathF.Max(150.6f, x - 1.4f), z - 0.6f));
                player.UseAt(x, z, 5f, () => scientist.State != PersonState.Held);
                player.Press(CommandButtons.None);
            }

            // Freed after the gate went, so they go at once. (Freed before, they wait: JungleTests.)
            player.Wait(90f, () => sim.Mission.StateOf("scientists") == ObjectiveState.Done);
            Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("scientists"));
        }

        // Nothing left but the end: it comes by itself, and it ends the mission as done.
        Assert.True(sim.Mission.OnlyFinaleLeft);
        player.Wait(40f, () => sim.Mission.Outcome != MissionOutcome.Playing);
        Assert.True(sim.FinaleOver);
        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);
        Assert.True(sim.Vitals.Health > 99f);
        Assert.True(sim.AllyLine >= 1, $"The commandos never left the gate: line {sim.AllyLine}.");
        output.WriteLine($"{clearance}: done in {sim.Mission.Stats.Seconds:0} s at a run, the soldiers absent; commandos on line {sim.AllyLine + 1}, {sim.AlliesStanding} standing.");
    }
}
