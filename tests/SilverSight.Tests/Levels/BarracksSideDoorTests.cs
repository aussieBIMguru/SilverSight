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

/// <summary>
/// BARRACKS: the side door is the soldier's way into the headquarters (Gavin, 24 Dec 2026: "Restrict the
/// side door like we had before?"). The front hall is off limits in the coat and a man stands in it facing
/// the front door, so coming in by the front is walking into his face; by the side door and the corridor
/// you come up behind him. Before this the hall was free and the side-door key was worth nothing.
/// </summary>
public sealed class BarracksSideDoorTests(ITestOutputHelper output)
{
    private const float Step = 1f / 60f;

    private static GameSim InUniform(Level level, Vector3 at, float yaw)
    {
        GameSim sim = Bays.NewSimAt(level, Barracks.Bay, Difficulty.Agent, at, yaw);
        sim.Devices.Give(ItemKind.Uniform, key: "barracks.uniform");
        for (int i = 0; i < 60 && sim.Weapons.Phase != SilverSight.Sim.Weapons.WeaponPhase.Holstered; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = i == 0 ? CommandButtons.Holster : CommandButtons.None }, Step);
        }

        return sim;
    }

    private static Level Build() => Bays.BuildRig(Barracks.Bay, RigTime.Night, -1, []);

    [Fact]
    public void TheFrontHallIsOffLimits_TheBackRoomAndTheCorridorAreNot_AndTheHallManFacesTheFrontDoor()
    {
        Level level = Build();
        GameSim sim = Bays.NewSim(level, Barracks.Bay, Difficulty.Agent);

        Assert.True(sim.Guards.IsRestricted(level.RoomIndex("hq.hall")));
        foreach (string room in (string[])["hq.back", "hq.corridor", "hq.duty", "hq.stair.foot"])
        {
            Assert.False(sim.Guards.IsRestricted(level.RoomIndex(room)), $"A soldier should be let alone in '{room}'.");
        }

        FigureDef man = level.Def.Figures.Single(figure => figure.Id == "soldier.hall");
        Assert.Equal("hq.hall", man.Room);
        Assert.Equal(90f, man.YawDegrees);
        Assert.Single(man.Guard!.Route!);
        // The briefing no longer says how (R35): the side door is noticed as you come up to the house.
        Assert.Contains(level.Def.Mission!.Cues, cue => cue.Seen && cue.Line.Contains("side door", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void InByTheFrontDoor_TheHallManSeesThroughTheCoat()
    {
        Level level = Build();

        // Just inside the front door, facing east down the hall, and walking on in.
        GameSim sim = InUniform(level, new Vector3(96.5f, 0f, 63f), -90f);
        Assert.True(sim.Guards.Disguised);
        GuardState man = sim.Guards.All.Single(guard => guard.Def == level.Def.Figures.Single(figure => figure.Id == "soldier.hall").Guard);

        float most = 0f;
        for (int i = 0; i < 60 * 4 && !man.HasSpotted; i++)
        {
            sim.Step(PlayerCommand.Idle with { Move = new Vector2(0f, i < 20 ? 1f : 0f) }, Step);
            most = MathF.Max(most, man.Notice);
        }

        output.WriteLine($"Notice reached {most:0.00}; spotted {man.HasSpotted}; fault {sim.Guards.Fault}.");
        Assert.True(man.HasSpotted, $"He let a soldier walk in at the front: notice only reached {most:0.00}.");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheDutyOfficer_SitsWithHisBackToTheDoor_AndCanBeWalkedUpBehind_InTheCoatOrOutOfIt(bool coat)
    {
        // Fails with him on his feet: he faced the door, and walked to it and back (Gavin, 31 Dec 2026: "hard to stealth").
        Level level = Build();
        Vector3 door = new(100f, 0f, 59f);
        GameSim sim = coat ? InUniform(level, door, 0f) : Bays.NewSimAt(level, Barracks.Bay, Difficulty.CovertAgent, door, 0f);
        GuardState man = sim.Guards.All.Single(guard => guard.Id == "officer.duty");
        FigureState body = sim.Figures.States[man.Figure];
        Assert.True(man.Seated);

        // Ten seconds in the doorway first: he is not on a round that turns him to it.
        float most = 0f;
        for (int i = 0; i < 60 * 25; i++)
        {
            Vector3 to = body.Position - sim.Player.Position;
            float turn = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - sim.Player.Yaw, MathF.Tau);
            bool go = i > 600 && new Vector2(to.X, to.Z).Length() > 1f;
            sim.Step(PlayerCommand.Idle with { LookYaw = turn, Move = new Vector2(0f, go ? 1f : 0f), Buttons = coat ? CommandButtons.Walk : CommandButtons.Crouch }, Step);
            most = MathF.Max(most, man.Notice);
        }

        output.WriteLine($"Notice reached {most:0.00}; player at {sim.Player.Position}.");
        Assert.True(Vector2.Distance(new Vector2(body.Position.X, body.Position.Z), new Vector2(sim.Player.Position.X, sim.Player.Position.Z)) < 1.3f, $"Stopped at {sim.Player.Position}.");
        Assert.True(man.Seated && !man.HasSpotted, $"Notice reached {most:0.00}.");

        // Struck there he slumps in the chair, and the card is within reach of whoever did it.
        sim.Figures.KnockOut(man.Figure, sim.Seconds, sim.Events);
        for (int i = 0; i < 120; i++)
        {
            Vector3 to = body.Position - sim.Player.Position;
            sim.Step(PlayerCommand.Idle with { LookYaw = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - sim.Player.Yaw, MathF.Tau), Move = new Vector2(0f, 1f) }, Step);
        }

        Assert.Equal(CardLevel.Blue, sim.Devices.Card);
    }

    [Fact]
    public void PuttingTheRadioClerkToSleep_IsNoHarm_ButShootingThemIs_AndTheCookIsStillNobodysToTouch()
    {
        Level level = Build();
        int Figure(string id) => Enumerable.Range(0, level.Figures.Count).First(i => level.Figures[i].Def.Id == id);
        int Harmed(Action<GameSim> act)
        {
            GameSim sim = Bays.NewSim(level, Barracks.Bay, Difficulty.Agent);
            sim.Step(PlayerCommand.Idle, Step);
            act(sim);
            sim.Step(PlayerCommand.Idle, Step);
            return sim.Mission.Stats.CiviliansHarmed;
        }

        Assert.Equal(0, Harmed(sim => sim.Figures.KnockOut(Figure("clerk"), sim.Seconds, sim.Events)));
        Assert.Equal(1, Harmed(sim => sim.Figures.Hurt(Figure("clerk"), 1000f, sim.Seconds, sim.Events)));
        Assert.Equal(1, Harmed(sim => sim.Figures.KnockOut(Figure("cook"), sim.Seconds, sim.Events)));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void InByTheSideDoorAndTheCorridor_YouReachTheDutyRoomsDoorBehindHisBack_IfYouWalk(bool walking)
    {
        Level level = Build();

        // In the corridor at the hall's doorway, facing west: what someone who came in by the side door sees.
        GameSim sim = InUniform(level, new Vector3(105.4f, 0f, 63f), 90f);
        GuardState man = sim.Guards.All.Single(guard => guard.Def == level.Def.Figures.Single(figure => figure.Id == "soldier.hall").Guard);

        // Across the east end of the hall to the duty room's door at (100, 59.85), and through it.
        Vector3 door = new(100f, 0f, 60.6f), inside = new(100f, 0f, 58.6f);
        float most = 0f;
        bool through = false;
        for (int i = 0; i < 60 * 12 && !through; i++)
        {
            Vector3 to = (sim.Player.Position.Z > 60.7f && MathF.Abs(sim.Player.Position.X - 100f) > 0.25f ? door : inside) - sim.Player.Position;
            float turn = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - sim.Player.Yaw, MathF.Tau);
            bool atDoor = sim.Player.Position.Z < 61.2f;
            sim.Step(PlayerCommand.Idle with { LookYaw = turn, Move = new Vector2(0f, 1f), Buttons = (atDoor && i % 30 == 0 ? CommandButtons.Use : CommandButtons.None) | (walking ? CommandButtons.Walk : CommandButtons.None) }, Step);
            most = MathF.Max(most, man.Notice);
            if (i % 10 == 0)
            {
                output.WriteLine($"{i}: player {sim.Player.Position.X:0.0},{sim.Player.Position.Z:0.0} notice {man.Notice:0.00} sees {man.SeesPlayer} mind {man.Mind} man at {sim.Figures.States[man.Figure].Position.X:0.0},{sim.Figures.States[man.Figure].Position.Z:0.0} yaw {sim.Figures.States[man.Figure].Yaw:0.00} fault {sim.Guards.Fault}");
            }

            through =sim.Player.Room == level.RoomIndex("hq.duty");
        }

        output.WriteLine($"Hall man's notice reached {most:0.00}; through the door {through}; player at {sim.Player.Position}.");
        if (walking)
        {
            Assert.True(through, $"Never got into the duty room: stopped at {sim.Player.Position}.");
            Assert.False(man.HasSpotted);
            Assert.True(most < 0.2f, $"The hall man's notice reached {most:0.00} with the player walking behind him.");
        }
        else
        {
            // At a run his feet are heard in a hall where nobody should be, and the man turns round.
            Assert.True(most >= sim.Guards.Tuning.SuspiciousAt, $"He never heard a man run across behind him: notice {most:0.00}.");
        }
    }
}
