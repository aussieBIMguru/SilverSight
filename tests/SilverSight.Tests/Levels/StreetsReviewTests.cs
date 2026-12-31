using System.Numerics;
using SilverSight.Game;
using SilverSight.Game.Hud;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Levels;

/// <summary>What the hostile review of STREETS found (R43, P5), each held to its fix.</summary>
public sealed class StreetsReviewTests
{
    private static GameSim At(float x, float z, string clearance = "covert", float y = 0f) =>
        Bays.NewSimAt(StreetsRun.Build(), Streets.Bay, Difficulty.Find(clearance), new Vector3(x, y, z), 0f);

    private static void Run(GameSim sim, float seconds) => TowerTests.Run(sim, seconds, () =>
    {
        sim.Vitals.Heal(100f);
        return false;
    });

    /// <summary>A grenade at the feet of the first passer-by who is standing somewhere.</summary>
    private static int GrenadeAtAPasserBy(GameSim sim, bool byGuard)
    {
        Run(sim, 1f);
        int figure = sim.People.All.First(person => !sim.Figures.States[person.Figure].Absent).Figure;
        sim.AddGrenade(sim.Figures.States[figure].Position + Vector3.UnitY * 0.05f, Vector3.Zero, 0.05f, byGuard);
        Run(sim, 0.5f);
        Assert.True(sim.Figures.States[figure].Health < 100f || sim.Figures.States[figure].IsDown, "It hurt nobody.");
        return figure;
    }

    [Fact]
    public void AnAgentsGrenade_ThatHurtsABystander_IsNotYourDoing()
    {
        GameSim sim = At(20f, 14f);
        GrenadeAtAPasserBy(sim, byGuard: true);
        Assert.Equal(0, sim.Mission.Stats.CiviliansHarmed);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("nobody"));
    }

    [Fact]
    public void YourOwnGrenade_StillIs()
    {
        GameSim sim = At(20f, 14f);
        GrenadeAtAPasserBy(sim, byGuard: false);
        Assert.True(sim.Mission.Stats.CiviliansHarmed > 0);
        Assert.Equal(ObjectiveState.Failed, sim.Mission.StateOf("nobody"));
    }

    /// <summary>A guard killed by another guard's grenade is not the player's kill, on the report or for a medal.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AGuardKilledByAGrenade_IsTheKillOfWhoeverThrewIt(bool byGuard)
    {
        GameSim sim = At(20f, 14f);
        Run(sim, 0.2f);
        int figure = sim.Guards.All.First(guard => !sim.Figures.States[guard.Figure].Absent && !sim.Figures.States[guard.Figure].IsDown).Figure;
        for (int i = 0; i < 4 && !sim.Figures.States[figure].IsDown; i++)
        {
            sim.AddGrenade(sim.Figures.States[figure].Position + Vector3.UnitY * 0.05f, Vector3.Zero, 0.05f, byGuard);
            Run(sim, 0.4f);
        }

        Assert.True(sim.Figures.States[figure].IsDown, "It killed nobody.");
        Assert.Equal(byGuard, sim.Mission.Stats.Kills == 0);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void OnlyYourBlasts_TakeAVan(bool byGuard)
    {
        GameSim sim = At(97f, 97f);
        TowerTests.SendGuardsAway(sim);
        sim.PursuitOff = true;
        int van = Enumerable.Range(0, sim.Level.Props.Count).First(i => sim.Level.Props[i].Def.Id == Streets.Vans[1]);
        Vector3 at = sim.Level.Def.Devices[TowerTests.Device(sim.Level, Streets.VanCharges[1])].Position;
        sim.AddGrenade(at with { Y = 0.1f }, Vector3.Zero, 0.05f, byGuard);
        Run(sim, 0.5f);
        Assert.Equal(!byGuard, sim.State.PropGone[van]);

        // And with it goes the place for a charge, and the book, with a word about it.
        DeviceStatus spot = sim.Devices.Status[TowerTests.Device(sim.Level, Streets.VanCharges[1])];
        Assert.Equal(!byGuard, spot.State == DeviceState.Broken);
        Assert.Equal(!byGuard, sim.Messages.Contains("WHATEVER WAS ON THE SEAT WENT WITH IT"));
    }

    [Fact]
    public void ReachingThePad_WithTheVansStanding_SaysWhatIsLeft()
    {
        GameSim sim = At(16f, 106f, "secret", Streets.RoofY);
        TowerTests.SendGuardsAway(sim);
        sim.PursuitOff = true;
        Run(sim, 0.5f);
        sim.Messages.Clear();
        new SilverSight.Tests.Support.WalkerBot(sim).WalkTo(8f, 106f);
        Run(sim, 0.5f);
        Assert.Equal(MissionOutcome.Playing, sim.Mission.Outcome);
        Assert.Contains(sim.Messages, message => message.Contains("VANS", StringComparison.OrdinalIgnoreCase) || message.Contains("NOT YET", StringComparison.OrdinalIgnoreCase) || message.Contains("STILL", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void ThreePeopleHurt_IsOneTooMany_ButOneManHurtThreeTimesIsOne()
    {
        GameSim sim = At(20f, 14f, "agent");
        Run(sim, 1f);
        int[] people = [.. sim.People.All.Take(3).Select(person => person.Figure)];
        for (int i = 0; i < 3; i++)
        {
            sim.Figures.States[people[0]].Health -= 5f;
            Run(sim, 0.1f);
        }

        Assert.Equal(1, sim.Mission.Stats.CiviliansHarmed);
        sim.Figures.States[people[1]].Health -= 5f;
        Run(sim, 0.1f);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("bystanders"));
        sim.Figures.States[people[2]].Health -= 5f;
        Run(sim, 0.1f);
        Assert.Equal(ObjectiveState.Failed, sim.Mission.StateOf("bystanders"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ThePadlocksHint_IsNotGiven_ToSomebodyWithTheKey(bool withKey)
    {
        GameSim sim = At(66f, 159f);
        TowerTests.SendGuardsAway(sim);
        sim.PursuitOff = true;
        if (withKey)
        {
            sim.Devices.WithholdItem(Streets.GateKey);
        }

        new SilverSight.Tests.Support.WalkerBot(sim).WalkTo(60f, 159f);
        Run(sim, 15f);
        Assert.Equal(!withKey, sim.Messages.Any(message => message.StartsWith("Padlocked", StringComparison.OrdinalIgnoreCase)));
    }

    [Fact]
    public void WithBothTailsShotAtOnce_NobodySaysTheyAreComing_NorHowToWalk()
    {
        GameSim sim = StreetsRun.NewSim();
        foreach (string id in Streets.Tails)
        {
            sim.Figures.States[sim.Guards.All.Single(guard => guard.Id == id).Figure].Health = 0f;
        }

        sim.People.OnGunshot(sim.Player.Position);
        Run(sim, 12f);
        Assert.True(sim.PursuitLoose);
        Assert.DoesNotContain(sim.Level.Def.Mission!.Pursuit!.LooseCall, sim.Messages);
        Assert.DoesNotContain(sim.Messages, message => message.Contains("like anyone who is late", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData("the roof", 20.2f, 106f, 4, true)]
    [InlineData("the office", 12f, 106f, 2, false)]
    public void ThePadMen_AnswerAShotOnTheirRoof_AndNotOneBelow(string place, float x, float z, int floor, bool answered)
    {
        GameSim sim = At(x, z, "secret", Streets.FloorMetres * floor);
        sim.PursuitOff = true;
        sim.Guards.OnNoise(sim.Player.Position + Vector3.UnitY, sim.Player.Room, 45f, gunshot: true);
        TowerTests.Run(sim, 0.2f);
        int roused = sim.Guards.All.Count(guard => Streets.PadMen.Contains(guard.Id) && guard.Alert);
        Assert.True(roused > 0 == answered, $"{roused} of them roused by a shot from {place}.");
    }

    [Fact]
    public void ALineOfTheStory_IsLeftUpLongEnoughToRead_BeforeTheNext()
    {
        string line = Streets.HarmLine + " " + Streets.HarmLine;
        Assert.Equal(GameSim.ReadingSeconds(line.Length), HudDirector.StorySeconds(line.Length));
        Assert.True(GameSim.ReadingSeconds(line.Length) > GameSim.CueGapSeconds);
    }

    [Fact]
    public void TheFireDoor_HasASurround_WiderThanTheWindowItCuts()
    {
        PropDef[] frame = [.. StreetsRun.Build().Def.Props.Where(prop => prop.Id.StartsWith("firedoor.frame", StringComparison.Ordinal))];
        Assert.Equal(3, frame.Length);
        Assert.True(frame.Max(prop => prop.Max.X) - frame.Min(prop => prop.Min.X) >= 2.4f);
    }
}