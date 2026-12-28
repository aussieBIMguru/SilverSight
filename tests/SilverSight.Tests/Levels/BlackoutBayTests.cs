using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Levels;

/// <summary>A building's power cut in one moment, and the goggles for what is left (R44, P0), in their test bay.</summary>
public sealed class BlackoutBayTests
{
    private const float Step = 1f / 60f;

    private static Level Build(List<string>? problems = null) => Bays.BuildRig(BlackoutBay.Bay, RigTime.Night, -1, problems ?? []);

    private static void Run(GameSim sim, float seconds, CommandButtons held = CommandButtons.None)
    {
        for (int i = 0; i < (int)MathF.Round(seconds / Step); i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = held }, Step);
        }
    }

    private static float LightAt(GameSim sim, Vector3 at)
    {
        Vector3 light = LightSampler.ForCharacter(sim.Level, sim.State, at, sim.Level.FindRoom(at), out _);
        return (light.X + light.Y + light.Z) / 3f;
    }

    [Fact]
    public void TheBay_IsBuiltWithNoTrouble()
    {
        List<string> problems = [];
        Build(problems);
        Assert.Empty(problems);
    }

    [Fact]
    public void TheBreaker_PutsOutEveryRoomAtOnce_ButTheStage_AndPutsThemBack_ButNotABrokenLamp()
    {
        Level level = Build();
        GameSim sim = Bays.NewSim(level, BlackoutBay.Bay, Difficulty.Agent);
        Run(sim, 0.1f);
        int broken = Enumerable.Range(0, level.Lamps.Count).Single(i => level.Lamps[i].Def.Id == "lamp.w.3");
        Assert.True(sim.BreakLamp(broken));
        Vector3 passage = new(1.5f, 1.2f, -10f);
        Room hall = level.Rooms[level.RoomIndex(BlackoutBay.Hall)];
        Vector3 back = new(1.5f, 1.2f, hall.BoundsMax.Y - 1.5f), stage = new(1.5f, 1.8f, hall.BoundsMin.Y + 2.4f);
        float passageWas = LightAt(sim, passage), stageWas = LightAt(sim, stage);
        sim.Events.Clear();

        Assert.True(sim.WorkForPicture(BlackoutBay.Breaker));
        Run(sim, Step);
        Assert.True(sim.PowerIsOff(BlackoutBay.Cut));
        Assert.Single(sim.Events, e => e.Kind == SimEventKind.PowerSwitched && e.Amount == 0f);
        Assert.Equal(2, sim.State.LampLit.Count(lit => lit));
        Assert.True(LightAt(sim, passage) < 0.05f, $"The passage is still lit: {LightAt(sim, passage):0.00}.");
        Assert.True(LightAt(sim, back) < 0.05f, $"The back of the hall is still lit: {LightAt(sim, back):0.00}.");
        Assert.True(LightAt(sim, stage) > 0.15f && stageWas > LightAt(sim, stage));

        Assert.True(sim.SetPower(BlackoutBay.Cut, on: true));
        Assert.Equal(passageWas, LightAt(sim, passage), 4);
        Assert.False(sim.State.LampLit[broken]);
        Assert.Equal(level.Lamps.Count - 1, sim.State.LampLit.Count(lit => lit));
    }

    [Fact]
    public void InTheDark_AGuardMakesYouOutOnlyCloseTo_AndInTheLightAcrossTheHall()
    {
        Assert.True(Noticed(dark: false, metres: 10f));
        Assert.False(Noticed(dark: true, metres: 10f));
        Assert.True(Noticed(dark: true, metres: 3f));

        static bool Noticed(bool dark, float metres)
        {
            Level level = Build();
            int man = Enumerable.Range(0, level.Figures.Count).Single(i => level.Figures[i].Def.Id == "guard.aisle");
            Vector3 from = level.Figures[man].Def.Position;
            GameSim sim = Bays.NewSimAt(level, BlackoutBay.Bay, Difficulty.SecretAgent, from + new Vector3(0f, 0f, metres), 0f);
            if (dark)
            {
                sim.WorkForPicture(BlackoutBay.Breaker);
            }

            GuardState guard = sim.Guards.All.Single(one => one.Figure == man);
            for (int i = 0; i < 360; i++)
            {
                sim.Step(PlayerCommand.Idle, Step);
                if (guard.SeesPlayer)
                {
                    return true;
                }
            }

            return false;
        }
    }

    [Fact]
    public void TheTelevisionCamera_IsKeptOnItsSubject_WhereverHeIs()
    {
        Level level = Build();
        GameSim sim = Bays.NewSim(level, BlackoutBay.Bay, Difficulty.Agent);
        LiveFeedDef feed = level.Def.Mission!.Feed!;
        int man = Enumerable.Range(0, level.Figures.Count).Single(i => level.Figures[i].Def.Id == feed.Subject);
        foreach (float aside in new[] { 0f, 3f, -3f })
        {
            sim.Figures.States[man].Position = level.Figures[man].Def.Position + new Vector3(aside, 0f, 0f);
            Assert.True(SilverSight.Game.Rendering.GamePresenter.FeedPose(sim, feed, out SilverSight.Game.Rendering.CameraPose pose));
            Vector3 aimed = SilverSight.Sim.Player.Spectator.Forward(pose.Yaw, pose.Pitch);
            Vector3 chest = sim.Figures.States[man].Position + Vector3.UnitY * feed.AimHeight;
            Assert.True(Vector3.Dot(aimed, Vector3.Normalize(chest - feed.Lens)) > 0.9999f, $"Off him with him {aside} m aside.");
        }

        Assert.False(SilverSight.Game.Rendering.GamePresenter.FeedPose(sim, feed with { Subject = "nobody" }, out _));
    }

    [Fact]
    public void TheGogglesComeDownAndGoUpOnTheGadgetButton_OncePerPress_AndAreSaidOnce()
    {
        GameSim sim = Bays.NewSim(Build(), BlackoutBay.Bay, Difficulty.Agent);
        Run(sim, 0.1f);
        Assert.Contains(new GogglesDef().Hint, sim.Messages);
        Assert.False(sim.GogglesOn);
        Run(sim, GameSim.GogglesSeconds / 2f, CommandButtons.Gadget);
        Assert.True(sim.GogglesOn);
        Assert.InRange(sim.GogglesDown, 0.4f, 0.6f);
        Run(sim, 1f, CommandButtons.Gadget);
        Assert.Equal(1f, sim.GogglesDown);
        Run(sim, 0.1f);
        Run(sim, 0.1f, CommandButtons.Gadget);
        Run(sim, GameSim.GogglesSeconds);
        Assert.False(sim.GogglesOn);
        Assert.Equal(0f, sim.GogglesDown);
        Assert.Single(sim.Messages, new GogglesDef().Hint);
    }
}