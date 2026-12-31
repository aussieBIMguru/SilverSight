using System.Numerics;
using SilverSight.Game;
using SilverSight.Game.Screens;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using Xunit.Abstractions;
using static SilverSight.Tests.Missions.PlaneSystemsTests;
using Plane = SilverSight.Sim.Levels.Plane;

namespace SilverSight.Tests.Missions;

/// <summary>What PLANE's hostile reviews found (R52), each held to what was done about it.</summary>
public sealed class PlaneReviewTests(ITestOutputHelper output)
{
    /// <summary>Hask asks for the files however long it takes to come up the stair, and not only while Quill is still talking about it.</summary>
    [Fact]
    public void OnCovert_TheFilesAreAskedFor_HoweverLateYouComeUp()
    {
        GameSim sim = NewSim("covert");
        sim.Guards.Frozen = true;
        foreach ((string id, float x, float z, float yaw) in ((string, float, float, float)[])[(Plane.Boxes[0], 26.7f, 3.4f, 180f), (Plane.Boxes[1], 46.7f, -3.4f, 0f), (Plane.Boxes[2], 55f, -2.6f, -90f)])
        {
            Put(sim, x, z, yaw, 0f);
            Work(sim, id);
        }

        Wait(sim, 25f);
        sim.Messages.Clear();
        Put(sim, 57f, 1.5f);
        Wait(sim, 20f);
        Assert.Contains(sim.Messages, line => line.Contains("IN THE CABIN AT THE TAIL", StringComparison.Ordinal));
    }

    /// <summary>What the dossier lists is what is in the pockets, on every mission: LAIR and SUMMIT promised four grenades and gave three.</summary>
    [Fact]
    public void EveryMission_GivesTheNumberItLists()
    {
        List<string> wrong = [];
        int counted = 0;
        foreach (CaseEntry entry in Cases.Campaign.Concat(Cases.ActTwo).Where(entry => entry.Built))
        {
            string bay = Cases.BayOf(entry)!;
            Level level = Bays.BuildRig(bay, RigTime.Day, -1, []);
            GameSim sim = Bays.NewSim(level, bay, Difficulty.Agent);
            foreach (LoadoutItem item in (level.Def.Mission?.Loadout ?? []).Where(item => item.Count > 0 && item.IssuedAt(Difficulty.Agent)))
            {
                WeaponSlot slot = sim.Weapons.Slots[sim.Weapons.SlotOf(item.Weapon)];
                if (slot.Definition.Kind != WeaponKind.Gun)
                {
                    counted++;
                    if (slot.Magazine != item.Count)
                    {
                        wrong.Add($"{bay}: {item.Count} {item.Weapon} listed, {slot.Magazine} given");
                    }
                }
            }
        }

        Assert.True(counted >= 10, $"only {counted} were looked at");
        Assert.Empty(wrong);
    }

    /// <summary>Nobody comes while the player is out of the cabin: what is still to come waits for the minute that began again.</summary>
    [Fact]
    public void LeavingTheComputer_DoesNotUseUpTheAssault()
    {
        GameSim sim = NewSim("covert");
        Put(sim, 37.9f, 0f);
        Work(sim, Plane.Computer);
        Wait(sim, 6f, heals: true);
        int before = sim.PartiesOut;
        Assert.InRange(before, 1, 2);

        Put(sim, 42.4f, -3.7f);
        Wait(sim, 60f, heals: true);
        Assert.Equal(before, sim.PartiesOut);

        Put(sim, 37.9f, 0f);
        Wait(sim, Plane.CopySeconds + 1f, heals: true);
        Assert.Equal(4, sim.PartiesOut);
    }

    /// <summary>Only Covert Agent has a use for the computer: for anybody else it offers nothing, and nobody is told to stay by it.</summary>
    [Theory]
    [InlineData("agent", false)]
    [InlineData("secret", false)]
    [InlineData("covert", true)]
    public void TheComputer_IsOnlyThereToBeCopied_WhereThatIsAsked(string clearance, bool copied)
    {
        GameSim sim = NewSim(clearance);
        sim.Guards.Frozen = true;
        Put(sim, 37.9f, 0f);
        Vector3 to = Vector3.Normalize(Plane.ComputerAt - sim.Player.Eye);
        sim.Player.TurnTowards(MathF.Atan2(-to.X, -to.Z), MathF.Asin(to.Y), 10f);
        bool offered = false;
        for (int i = 0; i < 60 * 5; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Use }, Step);
            offered |= sim.Devices.Prompt.Text.Length > 0;
        }

        Assert.Equal(copied, offered);
        Assert.Equal(copied, sim.Devices.IsPlanted(Plane.Computer));
    }

    /// <summary>A man who loses his gun is no longer behind anything: with another in his hand he does not get down where he stands.</summary>
    [Fact]
    public void AManWhoLosesHisGun_IsNoLongerInCover()
    {
        int lost = 0;
        for (uint seed = 1; seed <= 12; seed++)
        {
            GameSim sim = NewSim(seed: seed);
            Put(sim, 63.2f, -2.1f);
            int who = -1;
            for (int i = 0; i < 60 * 30 && who < 0; i++)
            {
                sim.Step(PlayerCommand.Idle, Step);
                sim.Vitals.Heal(100f);
                who = Enumerable.Range(0, sim.Guards.All.Count).FirstOrDefault(one => sim.Guards.CoverOf(one) == CoverStage.Down, -1);
            }

            GuardState? guard = who >= 0 ? sim.Guards.All[who] : null;
            for (int i = 0; guard is { Armed: true } && i < 40; i++)
            {
                sim.Guards.OnShot(guard.Figure, new FigureHit(), BodyPart.HandRight, Vector3.Zero, Vector3.UnitX, sim.Player.Eye, 10f, sim.Events);
                Wait(sim, 0.5f, heals: true);
            }

            // However long he takes to start after it, from then on he is behind nothing.
            for (int i = 0; guard is not null && i < 60 * 6; i++)
            {
                sim.Step(PlayerCommand.Idle, Step);
                sim.Vitals.Heal(100f);
                if (guard.Mind == GuardMind.FetchGun)
                {
                    lost++;
                    Assert.Equal(CoverStage.None, sim.Guards.CoverOf(who));
                    break;
                }
            }
        }

        output.WriteLine($"{lost} lost it");
        Assert.True(lost >= 2, $"only {lost} ever lost his gun and went for another");
    }

    /// <summary>A gun asked for a moment before the voice stays where it is: the player's hands are up.</summary>
    [Theory]
    [InlineData(0.03f)]
    [InlineData(0.1f)]
    [InlineData(0.4f)]
    public void AGunAskedForJustBefore_DoesNotComeUpAgain(float before)
    {
        GameSim sim = NewSim();
        HackTheDoor(sim);
        Wait(sim, 11f);
        Put(sim, 132.4f, 0f);
        while (!sim.TakenBegun || sim.TakenSeconds < Plane.LastWords[0].At - before)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        sim.Step(PlayerCommand.Idle with { SelectWeapon = 2 }, Step);
        Wait(sim, 3f);
        Assert.True(sim.Taken);
        Assert.Equal(WeaponPhase.Holstered, sim.Weapons.Phase);
    }

    /// <summary>The last that is heard of Hask waits until there is nothing left to do but walk in, and is still said then.</summary>
    [Fact]
    public void TheRadioIsNotLost_WithWorkStillToDo()
    {
        GameSim sim = NewSim("covert");
        HackTheDoor(sim);
        Wait(sim, 11f);
        Put(sim, 128f, 0f);
        Wait(sim, 12f);
        Assert.True(sim.Mission.RadioUp);
        Assert.DoesNotContain(sim.Messages, line => line.Contains("THE FLIGHT DECK, EAGLET", StringComparison.Ordinal));

        GameSim done = NewSim();
        HackTheDoor(done);
        Wait(done, 11f);
        Put(done, 128f, 0f);
        Wait(done, 12f);
        Assert.False(done.Mission.RadioUp);
        Assert.Contains(done.Messages, line => line.Contains("THE FLIGHT DECK, EAGLET", StringComparison.Ordinal));
    }

    /// <summary>Whoever shouts about the pin has seen who pulled it, and does not go on to wonder whether there is somebody there.</summary>
    [Fact]
    public void WhoeverShoutsAboutThePin_KnowsWhoPulledIt()
    {
        GameSim sim = NewSim(grenade: true);
        Put(sim, 64f, -2.1f);
        int slot = sim.Weapons.SlotOf("grenade");
        sim.Guards.Frozen = true;
        sim.Step(PlayerCommand.Idle with { SelectWeapon = slot + 1 }, Step);
        Wait(sim, 1.5f);
        sim.Guards.Spoken.Clear();
        for (int i = 0; i < 60 && sim.Guards.Spoken.Count == 0; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Fire }, Step);
        }

        Assert.Contains(sim.Guards.Spoken, line => GuardLines.PinPulled.Contains(line.Text));
        Assert.Single(sim.Guards.Spoken);
        Assert.Contains(sim.Guards.All, guard => guard.HasSpotted && guard.Mind == GuardMind.Spotted);
    }

    /// <summary>Gavin: heavy fire, "so we hack an electronics object". It has begun before the panel is worked, and the panel itself is out of it.</summary>
    [Theory]
    [InlineData("agent")]
    [InlineData("secret")]
    [InlineData("covert")]
    public void TheFireIsMet_BeforeThePanelIsWorked(string clearance)
    {
        int inLine = ShotsAt(103f, 2.1f, out _), atThePanel = ShotsAt(104.4f, 0.95f, out float hurt);
        output.WriteLine($"{inLine} shots in line with the doorway, {atThePanel} at the panel, which cost {hurt:0}");
        Assert.True(inLine > 15, $"{inLine} shots");
        Assert.True(atThePanel > 15, $"{atThePanel} shots");
        Assert.True(hurt < 60f, $"working the panel costs {hurt}");

        int ShotsAt(float x, float z, out float cost)
        {
            GameSim sim = NewSim(clearance);
            Put(sim, x, z, 0f);
            int shots = 0;
            float taken = 0f;
            Wait(sim, 8f, () =>
            {
                shots += sim.Events.Count(e => e.Kind == SimEventKind.GuardFired);
                taken += sim.Events.Where(e => e.Kind == SimEventKind.PlayerHurt).Sum(e => e.Amount);
                sim.Events.Clear();
            }, heals: true);
            cost = taken;
            return shots;
        }
    }
}
