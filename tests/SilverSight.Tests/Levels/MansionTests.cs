using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Levels;

/// <summary>MANSION (R49): that it is one place, and that you can get about in it.</summary>
public sealed class MansionTests
{
    private static readonly LevelDef Def = Mansion.Build(out IReadOnlyList<string> _);
    private static readonly Level World = Level.Build(Def);

    private static Vector3 MiddleOf(string room)
    {
        Room place = World.Rooms[World.RoomIndex(room)];
        return new Vector3(place.Centre.X, place.FloorAt(place.Centre), place.Centre.Y);
    }

    private static bool CanWalk(string from, string to)
    {
        RoutePlanner planner = new(World, new BodyShape(Figures.BodyRadius, GuardTuning.Default.Height, GuardTuning.Default.StepUp));
        return planner.Plan(MiddleOf(from), World.RoomIndex(from), MiddleOf(to), World.RoomIndex(to), new RoutePath());
    }

    [Fact]
    public void NothingWentWrongLayingItOut()
    {
        Mansion.Build(out IReadOnlyList<string> problems);
        Assert.Empty(problems);
        Assert.NotNull(World.FindPad(Mansion.StartPad));
        Assert.All(Mansion.Wired.Concat(Mansion.ScentGround), room => Assert.True(World.RoomIndex(room) >= 0, room));
    }

    /// <summary>The whole way in the order it is played. The two climbs are ladders, which only the player uses.</summary>
    [Theory]
    [InlineData(Mansion.Rise, Mansion.GardenSouth)]
    [InlineData(Mansion.GardenSouth, Mansion.GardenNorthWest)]
    [InlineData(Mansion.Ledge, Mansion.Attic)]
    [InlineData(Mansion.Attic, Mansion.UpperNorth)]
    [InlineData(Mansion.UpperNorth, Mansion.Security)]
    [InlineData(Mansion.UpperNorth, Mansion.Master)]
    [InlineData(Mansion.Security, Mansion.Foyer)]
    [InlineData(Mansion.Foyer, Mansion.Study)]
    [InlineData(Mansion.Study, Mansion.Cellar)]
    [InlineData(Mansion.Cellar, Mansion.TableRoom)]
    [InlineData(Mansion.TableRoom, Mansion.WayBelow)]
    public void ThereIsAWayThrough(string from, string to) => Assert.True(CanWalk(from, to), $"no way from {from} to {to}");

    [Fact]
    public void TheClimbsReachFromTheGardenToTheAttic()
    {
        LadderDef trellis = Def.Ladders.Single(ladder => ladder.Id == "trellis"), ivy = Def.Ladders.Single(ladder => ladder.Id == "ivy");
        Assert.Equal((Mansion.GroundY, Mansion.LeadsY), (trellis.BottomY, trellis.TopY));
        Assert.Equal((Mansion.LeadsY, Mansion.AtticY), (ivy.BottomY, ivy.TopY));
    }

    /// <summary>The first thing you do is pick off marksmen: each of their places has to be in plain sight from the rise.</summary>
    [Theory]
    [InlineData(Mansion.RoofWest)]
    [InlineData(Mansion.RoofEast)]
    [InlineData(Mansion.Balcony)]
    [InlineData(Mansion.Leads)]
    [InlineData(Mansion.Folly)]
    [InlineData(Mansion.Hide)]
    public void EveryMarksmansPlace_IsInSightFromTheRise(string post)
    {
        LevelState state = new(World);
        Vector3 head = MiddleOf(post) + Vector3.UnitY * 1.5f;
        int rise = World.RoomIndex(Mansion.Rise);
        bool seen = Enumerable.Range(0, 33).Any(i => World.HasLineOfSight(state, new Vector3(6f + i, Mansion.RiseY + 1.7f, 93f), head, rise));
        Assert.True(seen, $"{post} can't be seen from anywhere along the front of the rise");
    }

    private const float Step = 1f / 60f;

    private static readonly Level Rigged = Bays.BuildRig(Mansion.Bay, RigTime.Day, -1, []);

    private static GameSim Begin(Difficulty difficulty, bool frozen = true)
    {
        GameSim sim = Bays.NewSim(Rigged, Mansion.Bay, difficulty, seed: 7u);
        sim.Guards.Frozen = frozen;
        sim.Devices.Paused = frozen;
        sim.Step(PlayerCommand.Idle, Step);
        return sim;
    }

    private static void Run(GameSim sim, float seconds, CommandButtons hold = CommandButtons.None)
    {
        for (int i = 0; i < seconds * 60f; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = hold }, Step);
        }
    }

    /// <summary>Stands the player somewhere, looking at something, and has them hold Use on it.</summary>
    private static void UseAt(GameSim sim, Vector3 feet, Vector3 thing, float seconds)
    {
        Vector3 to = thing - (feet + Vector3.UnitY * 1.7f);
        sim.Player.Place(sim.Level, feet, MathF.Atan2(-to.X, -to.Z));
        Run(sim, 0.2f);
        Run(sim, seconds, CommandButtons.Use);
        Run(sim, 0.2f);
    }

    private static void StandAt(GameSim sim, float x, float y, float z)
    {
        sim.Player.Place(sim.Level, new Vector3(x, y, z), 0f);
        Run(sim, 0.4f);
    }

    [Fact]
    public void TheMissionNamesNothingThatIsNotThere() => Assert.Empty(Begin(Difficulty.CovertAgent).Mission.Problems);

    /// <summary>All of it, from the rise to the way below, with nobody moving: that no objective is out of reach, on any clearance.</summary>
    [Theory]
    [InlineData("agent")]
    [InlineData("secret")]
    [InlineData("covert")]
    public void EverythingCanBeDone(string clearance)
    {
        GameSim sim = Begin(Difficulty.All.Single(difficulty => difficulty.Name == clearance));
        foreach (string sniper in Mansion.Snipers)
        {
            int figure = Enumerable.Range(0, sim.Level.Figures.Count).Single(i => sim.Level.Figures[i].Def.Id == sniper);
            sim.Guards.OnSlashed(figure, sim.Player.Position, 500f, sim.Seconds, sim.Events, 500f);
        }

        bool Red() => Enumerable.Range(0, sim.Level.Lamps.Count).Any(i => sim.Level.Lamps[i].Def.Id.StartsWith("warn.", StringComparison.Ordinal) && sim.State.LampLit[i]);
        Assert.True(Red());
        Run(sim, 0.2f);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("snipers"));
        StandAt(sim, 6.5f, Mansion.AtticY, 29f);
        UseAt(sim, new Vector3(41.9f, Mansion.UpperY, 4f), new Vector3(43.08f, Mansion.UpperY + 1.3f, 4f), Mansion.AlarmsSeconds + 0.5f);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("alarms"));
        Assert.False(Red());
        StandAt(sim, 14.2f, Mansion.UpperY, 26.9f);
        StandAt(sim, 39.6f, 0f, 23f);
        StandAt(sim, 6.6f, 0f, 7.2f);
        Assert.False(sim.Guards.AlarmOn);
        UseAt(sim, new Vector3(1.6f, 0f, 7.1f), new Vector3(0.5f, 1.47f, 7.1f), 0.2f);
        Run(sim, 4f);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("way"));
        StandAt(sim, 25.9f, Mansion.BaseY, 9.2f);
        UseAt(sim, new Vector3(29.8f, Mansion.BaseY, 29.8f), new Vector3(29.8f, Mansion.BaseY + 0.86f, 28.2f), Mansion.PhotographSeconds + 0.5f);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("table"));
        StandAt(sim, 41f, Mansion.BaseY, 27.5f);
        Assert.True(sim.Mission.Outcome == MissionOutcome.Complete, string.Join("; ", sim.Mission.Objectives.Select(objective => $"{objective.Id} {sim.Mission.StateOf(objective.Id)}")));
    }

    [Fact]
    public void TheGroundFloorRingsUntilTheAlarmsAreOff_AndTheUpperDoesNot()
    {
        GameSim sim = Begin(Difficulty.Agent);
        StandAt(sim, 14f, Mansion.UpperY, 15f);
        Assert.False(sim.Guards.AlarmOn);
        StandAt(sim, 14f, 0f, 15f);
        Assert.True(sim.Guards.AlarmOn);
    }

    [Fact]
    public void TheMarksmenDoNotFindYouOnTheRise_BeforeYouHaveFired()
    {
        GameSim sim = Begin(Difficulty.CovertAgent, frozen: false);
        Run(sim, 25f);
        Assert.False(sim.PlayerDead);
        Assert.False(sim.Guards.AlarmOn);
        Assert.DoesNotContain(sim.Guards.All, guard => guard.HasSpotted);
        Assert.Equal(sim.Vitals.Health, Begin(Difficulty.CovertAgent).Vitals.Health);
    }

    [Theory]
    [InlineData("agent", 4, 1)]
    [InlineData("secret", 5, 2)]
    [InlineData("covert", 6, 2)]
    public void MoreOfThemOnHarderClearances(string clearance, int marksmen, int dogs)
    {
        GameSim sim = Begin(Difficulty.All.Single(difficulty => difficulty.Name == clearance), frozen: false);
        Assert.Equal(marksmen, sim.Guards.All.Count(guard => guard.Def.Nest is not null && !sim.Figures.States[guard.Figure].Absent));
        Assert.Equal(dogs, sim.Dogs.Count(dog => dog.Handler >= 0 && !sim.Figures.States[sim.Guards.All[dog.Handler].Figure].Absent));
    }
}
