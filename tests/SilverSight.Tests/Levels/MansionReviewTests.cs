using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Levels;

/// <summary>What MANSION's hostile review found (R49), each with the player at the controls.</summary>
public sealed class MansionReviewTests
{
    private const float Step = 1f / 60f;

    private static readonly Level Built = Bays.BuildRig(Mansion.Bay, RigTime.Day, -1, []);

    private static GameSim Begin(Difficulty difficulty, bool frozen = true)
    {
        GameSim sim = Bays.NewSim(Built, Mansion.Bay, difficulty, seed: 7u);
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

    private static int GuardNamed(GameSim sim, string id) => Enumerable.Range(0, sim.Guards.All.Count).Single(i => sim.Guards.All[i].Id == id);

    private static PlayerCommand Towards(GameSim sim, Vector3 at, Vector2 move, CommandButtons buttons)
    {
        Vector3 to = Vector3.Normalize(at - sim.ViewEye);
        return new PlayerCommand(move, MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - sim.Player.Yaw, MathF.Tau), MathF.Asin(to.Y) - sim.Player.Pitch, buttons);
    }

    /// <summary>The arbour's roof was over the trellis: whoever climbed met it, and was pushed through the glass on to the wired floor.</summary>
    [Theory]
    [InlineData(5.6f, false)]
    [InlineData(5.9f, false)]
    [InlineData(6.2f, false)]
    [InlineData(5.6f, true)]
    [InlineData(5.9f, true)]
    [InlineData(6.2f, true)]
    public void TheTrellisAndTheIvy_AreClimbedFromTheGardenToTheAttic(float x, bool crouched)
    {
        GameSim sim = Begin(Difficulty.Agent);
        CommandButtons held = crouched ? CommandButtons.Crouch : CommandButtons.None;
        sim.Player.Place(sim.Level, new Vector3(x, 0f, 37.2f), 0f);
        for (int i = 0; i < 60 * 15 && sim.Player.Position.Y < Mansion.LeadsY - 0.05f; i++)
        {
            sim.Step(PlayerCommand.Idle with { Move = new Vector2(0f, 1f), Buttons = held }, Step);
        }

        Assert.True(sim.Player.Position.Y >= Mansion.LeadsY - 0.05f, $"never got up the trellis: {sim.Player.Position}");
        for (int i = 0; i < 60 * 20 && sim.Mission.StateOf("in") != ObjectiveState.Done; i++)
        {
            sim.Step(Towards(sim, new Vector3(6.5f, sim.ViewEye.Y, 27f), new Vector2(0f, 1f), held), Step);
        }

        Assert.True(sim.Mission.StateOf("in") == ObjectiveState.Done, $"never got in at the attic: {sim.Player.Position}");
        Assert.False(sim.Guards.AlarmOn);
    }

    /// <summary>The switch says the bells go with the floor: a ringing alarm stops, and neither the landing's cameras nor the house's buttons ring again.</summary>
    [Fact]
    public void ShuttingTheAlarmsOff_StopsTheOneThatIsRinging_AndTheHouseCannotRingAgain()
    {
        GameSim sim = Begin(Difficulty.CovertAgent);
        sim.Player.Place(sim.Level, new Vector3(14f, 0f, 15f), 0f);
        Run(sim, 0.3f);
        Assert.True(sim.Guards.AlarmOn);
        sim.Player.Place(sim.Level, new Vector3(41.9f, Mansion.UpperY, 4f), -MathF.PI / 2f);
        Run(sim, 0.2f);
        Run(sim, Mansion.AlarmsSeconds + 0.5f, CommandButtons.Use);
        Run(sim, 0.1f);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("alarms"));
        Assert.False(sim.Guards.AlarmOn);
        Assert.All(new[] { "alarm.upper", "alarm.ground" }, id => Assert.True(sim.Guards.IsAlarmButtonDead(Enumerable.Range(0, sim.Level.Def.Buttons.Count).Single(i => sim.Level.Def.Buttons[i].Id == id)), id));
        Assert.All(Mansion.Cameras, id => Assert.Equal(DeviceState.Off, sim.Devices.Status[Enumerable.Range(0, sim.Level.Def.Devices.Count).Single(i => sim.Level.Def.Devices[i].Id == id)].State));
    }

    /// <summary>What counts is where the player is seen, and not where the man stands who sees them.</summary>
    [Fact]
    public void SeenFromTheLandingWhileDownstairs_IsNotSeenUpstairs()
    {
        GameSim sim = Begin(Difficulty.CovertAgent);
        int walker = GuardNamed(sim, "upper.walk");
        sim.Player.Place(sim.Level, new Vector3(22f, 0f, 10f), 0f);
        Run(sim, 0.1f);
        sim.Guards.All[walker].HasSpotted = true;
        Run(sim, 0.1f);
        Assert.NotEqual(ObjectiveState.Failed, sim.Mission.StateOf("unseen"));

        sim = Begin(Difficulty.CovertAgent);
        sim.Player.Place(sim.Level, new Vector3(30f, Mansion.UpperY, 15f), 0f);
        Run(sim, 0.1f);
        sim.Guards.All[GuardNamed(sim, "ground.walk")].HasSpotted = true;
        Run(sim, 0.1f);
        Assert.Equal(ObjectiveState.Failed, sim.Mission.StateOf("unseen"));
    }

    /// <summary>Aims the silenced rifle from the rise at a place, and fires once.</summary>
    private static void Snipe(GameSim sim, Vector3 at)
    {
        int slot = sim.Weapons.SlotOf(Arsenal.LongacreQuiet.Id);
        sim.Step(PlayerCommand.Idle with { SelectWeapon = slot + 1 }, Step);
        Run(sim, 1.5f, CommandButtons.Aim);
        for (int i = 0; i < 30; i++)
        {
            sim.Step(Towards(sim, at, Vector2.Zero, CommandButtons.Aim), Step);
        }

        sim.Step(Towards(sim, at, Vector2.Zero, CommandButtons.Aim | CommandButtons.Fire), Step);
    }

    private static readonly Vector3 OnTheRise = new(22f, Mansion.RiseY, 93f);

    private static Vector3 HeadOf(GameSim sim, string id) => sim.Figures.States[sim.Guards.All[GuardNamed(sim, id)].Figure].Position + Vector3.UnitY * 1.62f;

    [Fact]
    public void AShotPastHisEar_MakesAMarksmanLookForYou_AndNothingBefore()
    {
        GameSim sim = Begin(Difficulty.Agent, frozen: false);
        sim.Player.Place(sim.Level, OnTheRise, 0f);
        Run(sim, 2f);
        Assert.Empty(sim.NestSights);
        Snipe(sim, HeadOf(sim, "sniper.balcony") + Vector3.UnitX * 0.9f);
        Assert.False(sim.Figures.States[sim.Guards.All[GuardNamed(sim, "sniper.balcony")].Figure].IsDown);
        bool aimed = false;
        for (int i = 0; i < 120 && !aimed; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
            aimed = sim.NestSights.Count > 0;
        }

        Assert.True(aimed, "he took no notice");
    }

    /// <summary>A man brought down by a silenced rifle from a wood 60 m off tells his friends that he is down, and not where from.</summary>
    [Theory]
    [InlineData("agent")]
    [InlineData("secret")]
    [InlineData("covert")]
    public void ASilencedShotFromTheRise_DoesNotSendAnybodyThere(string clearance)
    {
        GameSim sim = Begin(Difficulty.Find(clearance), frozen: false);
        foreach (string id in (string[])["sniper.leads", "sniper.balcony", "sniper.roof.w", "sniper.roof.e"])
        {
            // From whichever gap in the trees shows this one.
            FigureState marksman = sim.Figures.States[sim.Guards.All[GuardNamed(sim, id)].Figure];
            float x = Enumerable.Range(0, 33).Select(i => 6f + i).First(at => sim.Level.HasLineOfSight(sim.State, new Vector3(at, Mansion.RiseY + 1.7f, 93f), HeadOf(sim, id), sim.Level.RoomIndex(Mansion.Rise)));
            sim.Player.Place(sim.Level, OnTheRise with { X = x }, 0f);
            Snipe(sim, HeadOf(sim, id));
            Assert.True(marksman.IsDown, id);
            Run(sim, 3f);
        }

        Assert.DoesNotContain(sim.Guards.All, guard => guard.ThreatAt.Z > 90f || guard.Interest.Z > 90f);
        for (int i = 0; i < 60 * 45; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Crouch }, Step);
            Assert.DoesNotContain(sim.Guards.All, guard => sim.Figures.States[guard.Figure].Position is { Z: > 81f });
        }
    }

    /// <summary>"that way you cant jjust easily snipe cheese the ggardens": a handler shot from the rise is not the end of it. His dog has men running to him, and the gardens on edge; but nobody comes up the rise.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void AHandlerShotFromTheRise_HasHisDogCallTheOthers(int dog)
    {
        GameSim sim = Begin(Difficulty.Agent, frozen: false);
        FigureState man = sim.Figures.States[sim.Guards.All[sim.Dogs[dog].Handler].Figure];
        sim.Guards.OnSlashed(sim.Guards.All[sim.Dogs[dog].Handler].Figure, OnTheRise, 500f, sim.Seconds, sim.Events, 500f);
        int most = 0;
        for (int i = 0; i < 60 * 30; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Crouch }, Step);
            most = Math.Max(most, sim.Guards.All.Count(guard => sim.Figures.States[guard.Figure] is { IsDown: false } body && Vector3.Distance(body.Position, man.Position) < 6f));
            Assert.DoesNotContain(sim.Guards.All, guard => sim.Figures.States[guard.Figure].Position.Z > 81f);
        }

        Assert.True(most >= 1, "nobody came");
        Assert.True(sim.Guards.All.Count(guard => guard.Alert) >= 2, "nobody was the wiser");
    }

    /// <summary>Two men used to appear 2.5 m from whoever stood in the vestibule.</summary>
    [Fact]
    public void NoWaveStepsOutOfNothing_BesideThePlayer()
    {
        GameSim sim = Begin(Difficulty.Agent);
        sim.Player.Place(sim.Level, new Vector3(22f, 0f, 2f), 0f);
        Run(sim, 8f);
        Assert.True(sim.Guards.AlarmOn);
        Assert.True(sim.Figures.States[sim.Guards.All[GuardNamed(sim, "alarm.first.1")].Figure].Absent);
        sim.Player.Place(sim.Level, new Vector3(14f, 0f, 15f), 0f);
        Run(sim, 0.5f);
        Assert.False(sim.Figures.States[sim.Guards.All[GuardNamed(sim, "alarm.first.1")].Figure].Absent);
    }

    /// <summary>They come through the study's windows if the house has been woken, and a quiet player never knows they were there.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void MenComeThroughTheStudysWindows_OnlyIfTheAlarmHasRung(bool rung)
    {
        GameSim sim = Begin(Difficulty.Agent);
        if (rung)
        {
            sim.Player.Place(sim.Level, new Vector3(14f, 0f, 15f), 0f);
            Run(sim, 0.2f);
            Assert.True(sim.Guards.AlarmOn);
        }

        sim.Player.Place(sim.Level, new Vector3(41.9f, Mansion.UpperY, 4f), -MathF.PI / 2f);
        Run(sim, 0.2f);
        Run(sim, Mansion.AlarmsSeconds + 0.5f, CommandButtons.Use);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("alarms"));
        sim.Player.Place(sim.Level, new Vector3(6f, 0f, 9f), 0f);
        sim.Guards.Frozen = false;
        Run(sim, 3f);
        Assert.Equal(rung ? 1 : 0, sim.BreachesSprung);
    }

    /// <summary>They walked through the hedges on their rounds.</summary>
    [Fact]
    public void TheDogs_GoRoundTheHedges()
    {
        GameSim sim = Begin(Difficulty.SecretAgent, frozen: false);
        PropDef[] hedges = [.. sim.Level.Def.Props.Where(prop => prop.Id.StartsWith("hedge.", StringComparison.Ordinal))];
        for (int i = 0; i < 60 * 150; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Crouch }, Step);
            foreach (DogState dog in sim.Dogs)
            {
                Vector3 at = dog.Position;
                Assert.DoesNotContain(hedges, hedge => at.X > hedge.Min.X && at.X < hedge.Max.X && at.Z > hedge.Min.Z && at.Z < hedge.Max.Z);
                Assert.True(Vector3.Distance(at, sim.Figures.States[sim.Guards.All[dog.Handler].Figure].Position) < GameSim.ScoutMetres + 6f, $"left behind at {at}");
            }
        }
    }

    [Fact]
    public void OneManInTheSights_MayBeShot_WithHisDogBesideHim()
    {
        GameSim sim = Begin(Difficulty.Agent, frozen: false);
        FigureState man = sim.Figures.States[sim.Guards.All[GuardNamed(sim, "handler.1")].Figure];
        sim.Guards.Frozen = true;
        Vector3 dog = sim.Dogs[0].Position, across = Vector3.Normalize((dog - man.Position) with { Y = 0f });

        // From his side: the dog is past him, in the same line.
        sim.Player.Place(sim.Level, man.Position - across * 5f, 0f);
        sim.Step(Towards(sim, man.Position + Vector3.UnitY * 1.1f, Vector2.Zero, CommandButtons.None), Step);
        Assert.False(sim.AimsAtDog());

        // From the dog's side it is in front of his legs.
        sim.Player.Place(sim.Level, dog + across * 1.6f, 0f);
        sim.Step(Towards(sim, dog + Vector3.UnitY * 0.45f, Vector2.Zero, CommandButtons.None), Step);
        Assert.True(sim.AimsAtDog());
    }
}