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
/// The pursuit in STREETS (R42; <see cref="PursuitDef"/>): quiet until something breaks it loose, men in
/// pairs who never arrive in sight, a set number at each stage but on Covert, and an end to it with the van.
/// </summary>
public sealed class StreetsPursuitTests(ITestOutputHelper output)
{
    private const float Step = 1f / 60f;

    private static GameSim At(float x, float z, Difficulty? difficulty = null, float y = 0f) =>
        Bays.NewSimAt(StreetsRun.Build(), Streets.Bay, difficulty ?? Difficulty.SecretAgent, new Vector3(x, y, z), 0f);

    private static FigureState Body(GameSim sim, string id) => sim.Figures.States[sim.Guards.All.Single(guard => guard.Id == id).Figure];

    /// <summary>Steps with the player whole again each time, so that a run is about who comes and not who wins.</summary>
    private static void Run(GameSim sim, float seconds, Action? each = null)
    {
        for (int i = 0; i < seconds * 60f; i++)
        {
            sim.Vitals.Heal(100f);
            sim.Step(PlayerCommand.Idle, Step);
            each?.Invoke();
        }
    }

    private static void PutDown(GameSim sim, GuardState guard)
    {
        sim.Mission.NoteGuardHit(guard.Figure, sim.Tick + 1);
        sim.Figures.States[guard.Figure].Health = 0f;
    }

    private static List<GuardState> Up(GameSim sim) =>
        [.. sim.Guards.All.Where(guard => guard.Wave == PursuitDef.Wave && guard.Mind is not (GuardMind.Reserve or GuardMind.Down) && !sim.Figures.States[guard.Figure].Absent)];

    [Fact]
    public void TwoMen_FollowAtAWalk_WithNoGunsOut_UntilYouReachTheArcade()
    {
        GameSim sim = StreetsRun.NewSim();
        TowerTests.Player player = new(sim);
        player.Walk((6f, 13.5f), (28.6f, 13.6f));
        Assert.All(Streets.Tails, id => Assert.Null(Body(sim, id).Gun));
        player.Walk((44f, 13.6f));
        Run(sim, 6f);
        Assert.False(sim.PursuitLoose);
        foreach (string id in Streets.Tails)
        {
            float metres = Vector3.Distance(Body(sim, id).Position, sim.Player.Position);
            output.WriteLine($"{id} is {metres:0.0} m behind.");
            Assert.InRange(metres, 6f, 14f);
            Assert.Null(Body(sim, id).Gun);
        }

        player.Walk((51f, 14.4f), (49.6f, 20f));
        Assert.True(sim.PursuitLoose);
        Assert.All(Streets.Tails, id => Assert.NotNull(Body(sim, id).Gun));
    }

    [Fact]
    public void AShot_OrComingClose_BreaksItLoose()
    {
        GameSim shot = StreetsRun.NewSim();
        Run(shot, 1f);
        Assert.False(shot.PursuitLoose);
        shot.People.OnGunshot(shot.Player.Position);
        Run(shot, 0.1f);
        Assert.True(shot.PursuitLoose);

        GameSim near = StreetsRun.NewSim();
        TowerTests.Player player = new(near);
        player.Walk((6f, 13.5f), (30f, 13.6f));
        Run(near, 2f);
        Assert.False(near.PursuitLoose);
        WalkerBot back = new(near);
        for (int i = 0; i < 12 && !near.PursuitLoose; i++)
        {
            Vector3 at = Body(near, Streets.Tails[0]).Position;
            back.WalkTo(at.X, at.Z, seconds: 1f);
        }

        Assert.True(near.PursuitLoose);
    }

    [Theory]
    [InlineData("the street", 52f, 13f)]
    [InlineData("the arcade", 49.4f, 30f)]
    [InlineData("the market", 52.4f, 51f)]
    [InlineData("the yard", 86f, 58f)]
    [InlineData("the crossroads", 97f, 97f)]
    [InlineData("the park", 91f, 140f)]
    [InlineData("the lanes", 36f, 150f)]
    [InlineData("the last lane", 13.4f, 119f)]
    public void NobodyArrives_WhereThePlayerCouldSeeIt(string place, float x, float z)
    {
        GameSim sim = At(x, z, Difficulty.CovertAgent);
        sim.People.OnGunshot(sim.Player.Position);
        HashSet<int> here = [];
        int came = 0;
        for (int i = 0; i < 90 * 60; i++)
        {
            sim.Vitals.Heal(100f);
            sim.Step(PlayerCommand.Idle with { LookYaw = 0.03f }, Step);
            foreach (GuardState guard in sim.Guards.All.Where(guard => guard.Wave == PursuitDef.Wave))
            {
                FigureState body = sim.Figures.States[guard.Figure];
                if (body.Absent || body.IsDown)
                {
                    here.Remove(guard.Figure);
                }
                else if (here.Add(guard.Figure))
                {
                    came++;
                    Vector3 chest = body.Position + Vector3.UnitY * 1.2f;
                    Assert.False(sim.Level.HasLineOfSight(sim.State, sim.Player.Eye, chest, sim.Player.Room), $"{guard.Id} arrived in plain sight at {body.Position:0.0}.");
                    Assert.True(Vector3.Distance(body.Position, sim.Player.Position) > 10f);
                }
            }

            // Put down as they come up, so that the fallen are used again as well.
            if (i % 600 == 599)
            {
                Up(sim).ForEach(guard => PutDown(sim, guard));
            }

            Assert.True(Up(sim).Count <= 4, $"{Up(sim).Count} were up at once.");
        }

        output.WriteLine($"{place}: {came} came in 90 s.");
        Assert.True(came >= 4, $"Only {came} came to {place} in 90 s: the ways in are too easily seen.");
    }

    [Theory]
    [InlineData("agent", 6)]
    [InlineData("secret", 8)]
    [InlineData("covert", -1)]
    public void AStage_HasASetNumber_ButOnCovertTheyNeverStop(string clearance, int men)
    {
        // At the crossroads, everyone put down as they come.
        GameSim sim = At(97f, 97f, Difficulty.Find(clearance));
        sim.People.OnGunshot(sim.Player.Position);
        for (int i = 0; i < 40; i++)
        {
            Run(sim, 6f);
            Up(sim).ForEach(guard => PutDown(sim, guard));
        }

        output.WriteLine($"{clearance}: {sim.PursuersSent} sent in four minutes.");
        if (men >= 0)
        {
            Assert.Equal(men, sim.PursuersSent);
        }
        else
        {
            Assert.True(sim.PursuersSent > 18, $"{sim.PursuersSent} sent: more than the pool were wanted, so that the fallen are used again.");
        }
    }

    [Fact]
    public void AtTheCrossroads_TheFirstPair_CutsYouOff()
    {
        // Running is no answer by itself: the first two are between the player and the way out.
        GameSim sim = At(86f, 72f);
        sim.People.OnGunshot(sim.Player.Position);
        for (int i = 0; i < 40 && Up(sim).Count < 1; i++)
        {
            Run(sim, 0.25f);
        }

        Vector2 end = new(100.6f, 124f);
        Vector3 at = sim.Figures.States[Up(sim)[0].Figure].Position;
        Assert.True(Vector2.Distance(new Vector2(at.X, at.Z), end) < Vector2.Distance(new Vector2(sim.Player.Position.X, sim.Player.Position.Z), end), $"He came from behind, at {at:0.0}.");
    }

    [Fact]
    public void HarmingSomebody_BringsOneSharpWord()
    {
        GameSim sim = At(20f, 14f);
        Run(sim, 1f);
        int Said() => sim.Messages.Count(message => message.Contains(Streets.HarmLine, StringComparison.OrdinalIgnoreCase));
        Assert.Equal(0, Said());
        foreach (Person person in sim.People.All.Take(2))
        {
            sim.Figures.States[person.Figure].Health -= 10f;
            Run(sim, 12f);
        }

        Assert.Equal(2, sim.Mission.Stats.CiviliansHarmed);
        Assert.Equal(1, Said());
    }

    [Fact]
    public void WithItsVanGone_AStageSendsNobodyElse()
    {
        GameSim sim = At(97f, 97f, Difficulty.CovertAgent);
        sim.People.OnGunshot(sim.Player.Position);
        Run(sim, 8f);
        int before = sim.PursuersSent;
        Assert.True(before > 0);
        sim.Explode(new Vector3(102.6f, 1.1f, 109.4f), 6f, 220f);
        Run(sim, 0.5f);
        before = sim.PursuersSent;
        Run(sim, 60f);
        Assert.Equal(before, sim.PursuersSent);
    }

    [Theory]
    [InlineData("agent", 6)]
    [InlineData("secret", 9)]
    [InlineData("covert", 9)]
    public void TheBuilding_IsHeldFromTheStart_AndTheLastVanDoesNotEmptyIt(string clearance, int men)
    {
        // In the last lane, a few metres from the door, as the van there goes up.
        GameSim sim = At(13.4f, 119f, Difficulty.Find(clearance));
        sim.PursuitOff = true;
        FigureState[] posted = [.. sim.Guards.All.Where(guard => Streets.Posted.Contains(guard.Id)).Select(guard => sim.Figures.States[guard.Figure]).Where(body => !body.Absent)];
        Assert.Equal(men, posted.Length);
        Vector3[] before = [.. posted.Select(body => body.Position)];
        Run(sim, 1f);
        sim.Explode(new Vector3(12.4f, 1.1f, 125.6f), 6f, 220f);
        Run(sim, 20f);
        Assert.All(posted.Zip(before), pair => Assert.True(Vector3.Distance(pair.First.Position, pair.Second) < 1f, $"Drawn off to {pair.First.Position:0.0}."));
    }

    [Theory]
    [InlineData("agent")]
    [InlineData("secret")]
    [InlineData("covert")]
    public void ThreeMen_AreStillOnTheHelipad_AfterAFightInTheOffice(string clearance)
    {
        GameSim sim = At(12f, 106f, Difficulty.Find(clearance), y: Streets.OfficeY);
        for (int i = 0; i < 15; i++)
        {
            sim.Guards.OnNoise(sim.Player.Position + Vector3.UnitY, sim.Player.Room, 45f, gunshot: true);
            Run(sim, 1f);
        }

        int pad = sim.Level.RoomIndex(Streets.Helipad);
        Assert.Equal(3, Streets.PadMen.Count(id => Body(sim, id) is { Absent: false, IsDown: false } body && body.Room == pad));
    }

    [Fact]
    public void ClearingThem_BuysABreather()
    {
        GameSim sim = At(97f, 97f);
        sim.People.OnGunshot(sim.Player.Position);
        for (int i = 0; i < 40 && Up(sim).Count < 2; i++)
        {
            Run(sim, 0.5f);
        }

        Assert.Equal(2, Up(sim).Count);
        Up(sim).ForEach(guard => PutDown(sim, guard));
        int sent = sim.PursuersSent;
        Run(sim, 4.5f);
        Assert.Equal(sent, sim.PursuersSent);
    }

    [Fact]
    public void TheLogbook_IsLostWithTheVan_UnlessTakenFirst()
    {
        GameSim sim = At(97f, 97f);
        int item = sim.Level.Def.Items.ToList().FindIndex(one => one.Id == Streets.Logbook);
        Assert.False(sim.Devices.ItemTaken[item]);
        sim.Explode(new Vector3(102.6f, 1.1f, 109.4f), 6f, 220f);
        Run(sim, 0.2f);
        Assert.True(sim.Devices.ItemTaken[item]);
        Assert.True(sim.State.PropGone[sim.Level.Def.Props.ToList().FindIndex(prop => prop.Id == Streets.Vans[1] + ".cab")]);
    }

    [Fact]
    public void TheLogbook_IsTaken_ByGoingToTheOpenDoor()
    {
        GameSim sim = At(98.8f, 106f);
        sim.PursuitOff = true;
        new TowerTests.Player(sim).Walk((98.7f, 110.5f));
        Assert.True(sim.Devices.ItemTaken[sim.Level.Def.Items.ToList().FindIndex(one => one.Id == Streets.Logbook)]);
    }

    [Fact]
    public void AVan_TakesACharge_AndTheMissionWantsAllThree()
    {
        GameSim sim = At(83f, 58f);
        TowerTests.Player player = new(sim);
        player.Walk((80.8f, 55.6f));
        player.UseAt(80.8f, 54.5f, 5f, () => sim.Devices.ChargesWaiting == 1);
        Assert.Contains(sim.Mission.Objectives, objective => objective.Id == "vans");
        Assert.DoesNotContain(At(83f, 58f, Difficulty.Agent).Mission.Objectives, objective => objective.Id is "vans" or "nobody");
        Assert.Contains(At(83f, 58f, Difficulty.CovertAgent).Mission.Objectives, objective => objective.Id == "nobody");
    }
}
