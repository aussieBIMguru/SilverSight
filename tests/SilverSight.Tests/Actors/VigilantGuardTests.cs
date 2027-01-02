using System.Numerics;
using System.Reflection;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;
using SilverSight.Tests.World;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Actors;

/// <summary>What Act Three's guards notice and no others do (R63, D-652): open doors, empty posts and dead lamps.</summary>
public class VigilantGuardTests
{
    private static readonly DoorDef StaysOpen = new(DoorKind.Swing, "door_wood", HoldSeconds: 60f);

    private static void Mind(LevelBuilder b, bool vigilant) =>
        b.Mission = new MissionDef("TEST") { Senses = new SensesDef { Vigilant = vigilant } };

    /// <summary>The player opens the door from the far side and steps out of the line of it; a guard down the west room is looking its way.</summary>
    private static GameSim ADoorOpened(bool vigilant)
    {
        Level level = TwoHalls(StaysOpen, b =>
        {
            b.Guard("watch", "west", new Vector3(3f, 0f, 5f), -90f, Soldier());
            Mind(b, vigilant);
        });
        GameSim sim = Start(level, new Vector3(13.3f, 0f, 5f), yawDegrees: 90f);
        sim.Guards.Frozen = true;
        Run(sim, 0.1f, PlayerCommand.Idle with { Buttons = CommandButtons.Use });
        Run(sim, 1.5f);
        Assert.Equal(DoorPhase.Open, sim.Doors.Phase(0));
        sim.Guards.Frozen = false;
        return sim;
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ADoorLeftOpen_IsLookedInto_OnlyWhereTheLevelAsks(bool vigilant)
    {
        GameSim sim = ADoorOpened(vigilant);
        float went = StepGuardsUntil(sim, Gone, () => sim.Guards.All[0].Mind == GuardMind.Investigate, 6f);
        Assert.Equal(vigilant, went > 0f);
    }

    [Fact]
    public void NothingFoundThere_HeGoesBack_WithNoAlarm_AndDoesNotGoTwice()
    {
        GameSim sim = ADoorOpened(vigilant: true);
        Assert.True(StepGuardsUntil(sim, Gone, () => sim.Guards.All[0].Mind == GuardMind.Investigate, 6f) > 0f);
        Assert.True(StepGuardsUntil(sim, Gone, () => sim.Guards.All[0].Mind == GuardMind.Post, 60f) > 0f);
        Assert.False(sim.Guards.AlarmOn);
        Assert.False(StepGuardsUntil(sim, Gone, () => sim.Guards.All[0].Mind == GuardMind.Investigate, 15f) > 0f);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AFriendMissingFromHisPost_IsLookedFor_OnlyWhereTheLevelAsks(bool vigilant)
    {
        GameSim sim = AnEmptyPost(vigilant, stowed: true);
        float went = StepGuardsUntil(sim, Gone, () => sim.Guards.All[1].Mind == GuardMind.Investigate, 6f);
        Assert.Equal(vigilant, went > 0f);
        Assert.Equal(vigilant, sim.Guards.All[1].Searches);
        Assert.False(sim.Guards.AlarmOn);
    }

    /// <summary>On the floor where he stood he is a body, found as one, and not a man missing.</summary>
    [Fact]
    public void AManDownAtHisPost_IsFoundAsABody()
    {
        GameSim sim = AnEmptyPost(vigilant: true, stowed: false);
        Assert.True(StepGuardsUntil(sim, Gone, () => sim.Guards.All[1].Mind == GuardMind.CheckBody, 6f) > 0f);
    }

    private static GameSim AnEmptyPost(bool vigilant, bool stowed)
    {
        Level level = Hall(b =>
        {
            b.Guard("man", "hall", new Vector3(20f, 0f, 5f), -90f, Soldier());
            b.Guard("friend", "hall", new Vector3(11f, 0f, 5f), -90f, Soldier());
            Mind(b, vigilant);
        });
        GameSim sim = Start(level, new Vector3(1.5f, 0f, 9f));
        sim.Figures.KnockOut(0, sim.Seconds, null);
        sim.Figures.States[0].Stowed = stowed;
        return sim;
    }

    /// <summary>A lamp broken with nobody by is found dark by a guard who comes round later.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ALampFoundDark_IsLookedInto_OnlyWhereTheLevelAsks(bool vigilant)
    {
        Level level = Hall(b =>
        {
            b.Lamp("lamp", "hall", new Vector3(12f, 3.9f, 5f), Vector3.One, 6f);

            // Facing away from it when it goes, too far off to have noticed.
            b.Guard("watch", "hall", new Vector3(36f, 0f, 5f), -90f, Soldier());
            Mind(b, vigilant);
        });
        GameSim sim = Start(level, new Vector3(1.5f, 0f, 9f));
        Assert.True(sim.BreakLamp(0));
        StepGuards(sim, Gone, 1f);
        Assert.Equal(GuardMind.Post, sim.Guards.All[0].Mind);

        // His round brings him within sight of it.
        sim.Figures.Place(0, new Vector3(4f, 0f, 5f), -MathF.PI / 2f, 0);
        float went = StepGuardsUntil(sim, Gone, () => sim.Guards.All[0].Mind == GuardMind.Investigate, 3f);
        Assert.Equal(vigilant, went > 0f);
    }

    /// <summary>The missions of Act Three, which the rule was made for.</summary>
    private static readonly Type[] ActThree = [typeof(Carrier), typeof(Factory), typeof(Command)];

    /// <summary>Acts One and Two were passed without any of this, and none of their levels may ask for it.</summary>
    [Fact]
    public void NoLevelOfTheFirstTwoActsAsksForIt()
    {
        int missions = 0;
        foreach (Type type in typeof(HalcyonRig).Assembly.GetTypes().Where(type => type.Namespace == typeof(HalcyonRig).Namespace && type != typeof(ProvingBay)))
        {
            if (type.GetMethod("Build", BindingFlags.Public | BindingFlags.Static, Type.EmptyTypes) is MethodInfo build && build.ReturnType == typeof(LevelDef))
            {
                LevelDef def = (LevelDef)build.Invoke(null, null)!;
                if (Array.IndexOf(ActThree, type) >= 0)
                {
                    Assert.True(def.Mission?.Senses?.Vigilant, type.Name);
                    continue;
                }

                missions += def.Mission is null ? 0 : 1;
                Assert.False(def.Mission?.Senses?.Vigilant == true, type.Name);
            }
        }

        // Thirty-two and the two bonus ones: a search that found none would pass for nothing.
        Assert.True(missions >= 34, $"only {missions} missions were looked at");
    }
}
