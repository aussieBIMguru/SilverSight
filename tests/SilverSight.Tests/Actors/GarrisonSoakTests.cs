using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Actors;

/// <summary>
/// The rig's own guards walking their own routes for a long time (R5 P3): through doors they open
/// themselves, up and down stairs, round cargo, past each other. Nobody may get stuck.
/// </summary>
public sealed class GarrisonSoakTests
{
    private const float Step = 1f / 60f;

    private static GameSim RigWithThePlayerOutOfSight(RigTime time = RigTime.Day)
    {
        Level level = Level.Build(HalcyonRig.Build(time, out IReadOnlyList<string> problems));
        Assert.Empty(problems);
        Assert.Empty(level.Problems);

        // In the drill room with the dummies, behind a shut door: nobody on the rig can see or hear the player.
        return GameSim.AtPad(level, "bay.dummy");
    }

    [Fact]
    public void WaitingInTheStoreroom_NobodyKnowsYouAreThere_AndLifeGoesOn()
    {
        Level level = Level.Build(HalcyonRig.Build());
        GameSim sim = GameSim.AtPad(level, "bay.guards");
        int lines = 0;
        for (int step = 0; step < 60 * 180; step++)
        {
            sim.Step(PlayerCommand.Idle, Step);
            lines += sim.Guards.Spoken.Count;
            Assert.DoesNotContain(sim.Guards.Spoken, line => line.Shout);
            sim.Events.Clear();
            sim.Messages.Clear();
            sim.Guards.Spoken.Clear();
        }

        Assert.All(sim.Guards.All, guard => Assert.False(guard.Alert, $"{guard.Id} is alert"));
        Assert.All(sim.Guards.All, guard => Assert.Equal(0f, guard.Notice));
        Assert.False(sim.Guards.AlarmOn);

        // The two in the control room have had at least one of their talks in three minutes.
        Assert.True(lines >= 4, $"only {lines} lines were spoken");
    }

    [Fact]
    public void ARifleShotInTheStoreroom_BringsThreeAtMost_AndTheyFindYou()
    {
        Level level = Level.Build(HalcyonRig.Build());
        GameSim sim = GameSim.AtPad(level, "bay.guards", guardTuning: GuardWorld.Quiet);
        sim.Step(PlayerCommand.Idle with { SelectWeapon = 3 }, Step);
        for (int i = 0; i < 90; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Fire }, Step);
        Assert.InRange(sim.Guards.All.Count(guard => guard.Mind == GuardMind.Investigate), 1, sim.Guards.Tuning.MaxResponders);
        Assert.Contains(sim.Guards.All, guard => guard.Alert);

        // The dummies next door heard nothing, being deaf.
        Assert.All(sim.Guards.All.Where(guard => guard.Def.Dummy), guard => Assert.False(guard.Alert));

        bool spotted = false, doorOpened = false;
        for (int step = 0; step < 60 * 40 && !spotted; step++)
        {
            sim.Step(PlayerCommand.Idle, Step);
            doorOpened |= sim.Events.Any(e => e.Kind == SimEventKind.DoorOpening);
            spotted = sim.Guards.All.Any(guard => guard.HasSpotted);
            sim.Events.Clear();
        }

        Assert.True(doorOpened, "someone should have opened the storeroom door");
        Assert.True(spotted, "someone should have come in and found the player");
        Assert.Equal(100f, sim.Vitals.Health);
    }

    [Fact]
    public void EveryPost_IsSomewhereAGuardCanStand_AndEveryRouteCanBeWalked()
    {
        GameSim sim = RigWithThePlayerOutOfSight();
        RoutePath path = new();
        for (int i = 0; i < sim.Guards.All.Count; i++)
        {
            GuardState guard = sim.Guards.All[i];
            string[] route = guard.Def.Route ?? [];
            for (int stop = 0; stop < route.Length; stop++)
            {
                PadDef from = sim.Level.FindPad(route[stop])!;
                PadDef to = sim.Level.FindPad(route[(stop + 1) % route.Length])!;
                Assert.NotNull(from);
                int fromRoom = sim.Level.FindRoom(from.Position + Vector3.UnitY * 0.5f);
                int toRoom = sim.Level.FindRoom(to.Position + Vector3.UnitY * 0.5f);
                Assert.True(fromRoom >= 0, $"{from.Id} is in no room");
                Assert.True(sim.Guards.Planner.Plan(from.Position, fromRoom, to.Position, toRoom, path), $"{guard.Id}: no way from {from.Id} to {to.Id}");
            }
        }
    }

    [Fact]
    public void TheGarrison_WalksItsRoutesForTenMinutes_AndNobodyGetsStuck()
    {
        GameSim sim = RigWithThePlayerOutOfSight();
        int count = sim.Guards.All.Count;
        Assert.True(count >= 12, $"only {count} guards on the rig");

        float[] goingNowhere = new float[count];
        float[] worst = new float[count];
        float[] walked = new float[count];
        Vector3[] last = new Vector3[count];
        HashSet<int>[] roomsSeen = new HashSet<int>[count];
        for (int i = 0; i < count; i++)
        {
            last[i] = sim.Figures.States[sim.Guards.All[i].Figure].Position;
            roomsSeen[i] = [];
        }

        for (int step = 0; step < 60 * 600; step++)
        {
            sim.Step(PlayerCommand.Idle, Step);
            sim.Events.Clear();
            sim.Messages.Clear();
            sim.Guards.Spoken.Clear();
            for (int i = 0; i < count; i++)
            {
                GuardState guard = sim.Guards.All[i];
                FigureState body = sim.Figures.States[guard.Figure];
                walked[i] += Vector3.Distance(body.Position, last[i]);
                last[i] = body.Position;
                roomsSeen[i].Add(body.Room);

                // Wanting to go somewhere and not moving. Waiting for a door is a second or so of that.
                bool held = guard.WishSpeed > 0f && !guard.Path.Done && guard.Speed < 0.05f;
                goingNowhere[i] = held ? goingNowhere[i] + Step : 0f;
                worst[i] = MathF.Max(worst[i], goingNowhere[i]);
            }
        }

        for (int i = 0; i < count; i++)
        {
            GuardState guard = sim.Guards.All[i];
            Assert.True(worst[i] < 4f, $"{guard.Id} stood wanting to move for {worst[i]:0.0} s");
            Assert.False(sim.Figures.States[guard.Figure].IsDown);
            if ((guard.Def.Route?.Length ?? 0) >= 2)
            {
                // A patrol of two pads or more keeps going round: hundreds of metres in ten minutes.
                FigureState body = sim.Figures.States[guard.Figure];
                Assert.True(
                    walked[i] > 150f,
                    $"{guard.Id} walked only {walked[i]:0} m in ten minutes; he is at {body.Position} in {sim.Level.Rooms[body.Room].Def.Id}, {guard.Mind}, point {guard.Path.Next} of {guard.Path.Count}, replans {guard.Replans}");
            }

            Assert.True(guard.Replans <= 6, $"{guard.Id} had to plan again {guard.Replans} times");
        }

        // Between them they have been through doors and up and down the stairs, not just along one room.
        int stairs = sim.Guards.All.ToList().FindIndex(g => g.Id == "guard.stairs");
        int wanderer = sim.Guards.All.ToList().FindIndex(g => g.Id == "guard.wanderer");
        int hall = sim.Guards.All.ToList().FindIndex(g => g.Id == "guard.hall");
        Assert.Contains(sim.Level.RoomIndex("pump"), roomsSeen[stairs]);
        Assert.Contains(sim.Level.RoomIndex("mess"), roomsSeen[wanderer]);
        Assert.Contains(sim.Level.RoomIndex("move.gantry"), roomsSeen[hall]);
    }
}
