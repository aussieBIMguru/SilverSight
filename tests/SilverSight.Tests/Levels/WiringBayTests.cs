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

/// <summary>HOTEL's own rules (R70), in their test bay: the Overloader, the switchboards, sightings counted, a call given up, and the cradle.</summary>
public sealed class WiringBayTests
{
    private const float Step = 1f / 60f, Up = WiringBay.Up;

    private static readonly Level _level = Bays.BuildRig(WiringBay.Bay, RigTime.Night, -1, []);

    private static GameSim At(float x, float z, float yawDegrees, Difficulty? difficulty = null, float y = Up, bool guards = false)
    {
        GameSim sim = Bays.NewSimAt(_level, WiringBay.Bay, difficulty ?? Difficulty.Agent, new Vector3(x, y, z), yawDegrees * MathF.PI / 180f);
        sim.Guards.Frozen = !guards;
        return sim;
    }

    private static void Run(GameSim sim, float seconds, CommandButtons held = CommandButtons.None, Func<bool>? until = null)
    {
        for (float gone = 0f; gone < seconds && until?.Invoke() != true; gone += Step)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = held }, Step);
        }
    }

    private static void Press(GameSim sim, CommandButtons button)
    {
        Run(sim, Step, button);
        Run(sim, Step * 2f);
    }

    /// <summary>A player who has picked the Overloader up and been stood somewhere else.</summary>
    private static GameSim WithOverloader(float x, float z, float yawDegrees, bool guards = false)
    {
        GameSim sim = At(3.6f, 1.6f, 0f, guards: guards);
        Run(sim, 0.2f);
        Assert.True(sim.HasOverloader);
        sim.Player.Place(_level, new Vector3(x, Up, z), yawDegrees * MathF.PI / 180f);
        Run(sim, Step * 2f);
        return sim;
    }

    private static FigureState Walker(GameSim sim) => sim.Figures.States[sim.Guards.All[0].Figure];

    [Fact]
    public void TheBay_IsBuiltWithNoTrouble()
    {
        List<string> problems = [];
        Bays.BuildRig(WiringBay.Bay, RigTime.Night, -1, problems);
        Assert.Empty(problems);
    }

    [Fact]
    public void TheOverloader_GoesOnAWall_IsSetOffFromAnywhere_AndHasToBeFetched()
    {
        GameSim sim = WithOverloader(10f, 2f, 0f);
        Assert.Equal(3, sim.ShocksLeft);
        Press(sim, CommandButtons.Gadget);
        OverloaderState set = Assert.NotNull(sim.Overloader);
        Assert.InRange(set.Position.Z, 1f, 1.1f);
        Assert.Equal(3, sim.ShocksLeft);

        // From the far end of the corridor, with the man stood by it.
        sim.Player.Place(_level, new Vector3(22f, Up, 3f), 0f);
        Walker(sim).Position = new Vector3(10.5f, Up, 2f);
        Press(sim, CommandButtons.Gadget);
        Assert.True(Walker(sim).KnockedOut);
        Assert.True(Walker(sim).IsAlive);
        Assert.Equal(0, sim.Mission.Stats.Kills);
        Assert.Equal(2, sim.ShocksLeft);

        // It won't go again until it has been taken back, and then it goes anywhere.
        Press(sim, CommandButtons.Gadget);
        Assert.Equal(2, sim.ShocksLeft);
        sim.Player.Place(_level, new Vector3(10f, Up, 2.2f), 0f);
        Run(sim, Step * 2f);
        Assert.Equal("COLLECT DEVICE", sim.OverloaderPrompt.Text);
        Press(sim, CommandButtons.Use);
        Assert.Null(sim.Overloader);
        Press(sim, CommandButtons.Gadget);
        Assert.NotNull(sim.Overloader);
    }

    [Fact]
    public void TheOverloader_TakenBackUnused_CostsNothing_AndHasThreeShocksInAll()
    {
        GameSim sim = WithOverloader(10f, 2f, 0f);
        Press(sim, CommandButtons.Gadget);
        Press(sim, CommandButtons.Use);
        Assert.Null(sim.Overloader);
        Assert.Equal(3, sim.ShocksLeft);
        for (int i = 0; i < 3; i++)
        {
            Press(sim, CommandButtons.Gadget);
            Press(sim, CommandButtons.Gadget);
            Press(sim, CommandButtons.Use);
        }

        Assert.Equal(0, sim.ShocksLeft);
        Press(sim, CommandButtons.Gadget);
        Assert.Null(sim.Overloader);
    }

    [Fact]
    public void TheOverloader_OutOfReachOfAnybody_PutsNobodyDown_AndNotThroughAWall()
    {
        GameSim sim = WithOverloader(12.5f, 7f, 90f);
        Press(sim, CommandButtons.Gadget);
        Assert.NotNull(sim.Overloader);
        Walker(sim).Position = new Vector3(20f, Up, 2f);
        Press(sim, CommandButtons.Gadget);
        Assert.False(Walker(sim).IsDown);
    }

    [Fact]
    public void WithoutIt_TheButtonDoesNothing()
    {
        GameSim sim = At(10f, 2f, 0f);
        Press(sim, CommandButtons.Gadget);
        Assert.Null(sim.Overloader);
        Assert.False(sim.HasOverloader);
    }

    /// <summary>Asks for one of the favours on the wheel: held, pointed at, let go.</summary>
    private static void Ask(GameSim sim, Favour favour)
    {
        FavoursDef def = _level.Def.Mission!.Favours!;
        float angle = Array.IndexOf(def.Kinds, favour) * MathF.Tau / def.Kinds.Length;
        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Favour }, Step);
        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Favour, LookYaw = -MathF.Sin(angle) * 0.08f, LookPitch = MathF.Cos(angle) * 0.08f }, Step);
        Run(sim, GameSim.FavourTapSeconds + 0.05f, CommandButtons.Favour);
        Run(sim, Step);
    }

    [Fact]
    public void TheSwitchboard_TakesDownWhoeverStandsByIt_Once()
    {
        GameSim sim = At(8f, 3.4f, -90f);
        int before = sim.FavoursLeft;
        Walker(sim).Position = new Vector3(16.4f, Up, 2f);
        Ask(sim, Favour.Switchboard);
        Run(sim, 1.5f);
        Assert.True(Walker(sim).KnockedOut);
        Assert.True(sim.IsBoardBlown(0));
        Assert.Equal(before - 1, sim.FavoursLeft);
        Assert.True(Gone(sim, WiringBay.Board));
        Assert.False(Gone(sim, WiringBay.Board + SwitchboardDef.BlownSuffix));

        // Nothing is charged for asking again.
        Run(sim, 15f);
        Ask(sim, Favour.Switchboard);
        Run(sim, 1.5f);
        Assert.Equal(before - 1, sim.FavoursLeft);
    }

    [Fact]
    public void TheSwitchboard_WithNobodyNear_IsWasted()
    {
        GameSim sim = At(8f, 3.4f, -90f);
        Walker(sim).Position = new Vector3(21f, Up, 2f);
        Ask(sim, Favour.Switchboard);
        Run(sim, 1.5f);
        Assert.True(sim.IsBoardBlown(0));
        Assert.False(Walker(sim).IsDown);
    }

    private static bool Gone(GameSim sim, string prop) => sim.State.PropGone[Enumerable.Range(0, _level.Props.Count).First(i => _level.Props[i].Def.Id == prop)];

    /// <summary>Stood in front of the man until he is sure.</summary>
    private static GameSim Seen(Difficulty difficulty)
    {
        GameSim sim = At(13f, 2f, -90f, difficulty, guards: true);
        Run(sim, 20f, until: () =>
        {
            sim.Vitals.Heal(1000f);
            return sim.Mission.Sightings > 0;
        });
        Assert.Equal(1, sim.Mission.Sightings);
        return sim;
    }

    [Fact]
    public void OneSighting_IsForgivenOnSecret_AndNotOnCovert()
    {
        GameSim secret = Seen(Difficulty.SecretAgent);
        Run(secret, Step * 2f);
        Assert.Equal(ObjectiveState.Open, secret.Mission.StateOf("sightings"));
        GameSim covert = Seen(Difficulty.CovertAgent);
        Run(covert, Step * 2f);
        Assert.Equal(ObjectiveState.Failed, covert.Mission.StateOf("sightings"));
    }

    [Fact]
    public void LostForAWhileAndSeenAgain_IsASecondTime_AndBeingLookedAtThroughout_IsNot()
    {
        GameSim sim = Seen(Difficulty.SecretAgent);
        // Down in the street against the wall, where nobody up there can look or come.
        sim.Player.Place(_level, new Vector3(25f, 0f, 9.4f), 0f);
        Run(sim, Mission.SightingGapSeconds + 1f);
        Assert.Equal(1, sim.Mission.Sightings);
        FigureState body = Walker(sim);
        Run(sim, 20f, until: () =>
        {
            sim.Vitals.Heal(1000f);
            Vector3 before = body.Position + new Vector3(-MathF.Sin(body.Yaw), 0f, -MathF.Cos(body.Yaw)) * 2f;
            sim.Player.Place(_level, new Vector3(Math.Clamp(before.X, 7f, 23f), Up, Math.Clamp(before.Z, 1.6f, 4.4f)), 0f);
            return sim.Mission.Sightings > 1;
        });
        Assert.True(sim.Mission.Sightings == 2, $"player dead {sim.PlayerDead}, {sim.Guards.All[0].Mind} spotted {sim.Guards.All[0].HasSpotted} sees {sim.Guards.All[0].SeesPlayer} at {body.Position}, player at {sim.Player.Position}");
        Run(sim, Step * 2f);
        Assert.Equal(ObjectiveState.Failed, sim.Mission.StateOf("sightings"));
    }

    [Fact]
    public void TheCall_GoesOut_IfNobodyStopsIt_AndNot_IfThePlayerIsGone()
    {
        GameSim stays = Seen(Difficulty.Agent);
        Run(stays, 12f, until: () =>
        {
            stays.Vitals.Heal(1000f);
            return stays.CallIsOut;
        });
        Assert.True(stays.CallIsOut, $"caller {stays.Caller} for {stays.CallSeconds:0.0} s, player dead {stays.PlayerDead}, {stays.Guards.All[0].Mind} unseen {stays.Guards.All[0].UnseenSeconds:0.0} at {Walker(stays).Position} in {Walker(stays).Room}, player at {stays.Player.Position}");

        GameSim goes = Seen(Difficulty.Agent);
        Run(goes, 0.1f);
        Assert.True(goes.Caller >= 0);
        goes.Player.Place(_level, new Vector3(2f, Up, 0.8f), 0f);
        Run(goes, 2.2f);
        Assert.False(goes.CallIsOut);
        Assert.Equal(-1, goes.Caller);
    }

    [Fact]
    public void TheCradle_TakesThePlayerDown_LeavesEverybodyAbove_AndCanBeStoodInAndSteppedOutOf()
    {
        // Walked into, as there is no other way into it.
        GameSim sim = At(23f, 3.2f, -90f);
        for (int i = 0; i < 90; i++)
        {
            sim.Step(PlayerCommand.Idle with { Move = new Vector2(0f, 1f) }, Step);
        }

        Assert.InRange(sim.Player.Position.X, 25f, 25.9f);
        Assert.InRange(sim.Player.Position.Y, Up - 0.02f, Up + 0.02f);

        // The lever is at its south end, in the corner.
        Aim(sim, new Vector3(25.63f, Up + 0.95f, 4.14f));
        Run(sim, 3f, CommandButtons.Use, () => sim.Cradle == CradleStage.Going);
        Assert.Equal(CradleStage.Going, sim.Cradle);
        float before = sim.Player.Position.Y, fastest = 0f;
        Run(sim, 20f, until: () =>
        {
            fastest = MathF.Max(fastest, before - sim.Player.Position.Y);
            before = sim.Player.Position.Y;
            return sim.Cradle == CradleStage.Stopped;
        });
        Assert.Equal(CradleStage.Stopped, sim.Cradle);
        Assert.InRange(fastest / Step, 1f, 2.1f);
        Assert.False(sim.PlayerDead);
        Run(sim, 0.5f);
        Assert.InRange(sim.Player.Position.Y, WiringBay.CradleFloor - 0.02f, WiringBay.CradleFloor + 0.02f);
        Assert.True(Walker(sim).Absent);
        Assert.Equal(100f, sim.Vitals.Health);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("sightings"));

        // Out by the open end, north.
        for (int i = 0; i < 90; i++)
        {
            sim.Step(PlayerCommand.Idle with { Move = new Vector2(0f, 1f), LookYaw = i == 0 ? MathF.IEEERemainder(-sim.Player.Yaw, MathF.Tau) : 0f }, Step);
        }

        Assert.True(sim.Player.Position.Z < 1f, $"still at {sim.Player.Position}");
        Assert.InRange(sim.Player.Position.Y, -0.02f, 0.02f);
    }

    private static void Aim(GameSim sim, Vector3 at)
    {
        Vector3 to = at - sim.Player.Eye;
        float yaw = MathF.Atan2(-to.X, -to.Z), pitch = MathF.Atan2(to.Y, MathF.Sqrt(to.X * to.X + to.Z * to.Z));
        sim.Step(PlayerCommand.Idle with { LookYaw = MathF.IEEERemainder(yaw - sim.Player.Yaw, MathF.Tau), LookPitch = pitch - sim.Player.Pitch }, Step);
    }
}
