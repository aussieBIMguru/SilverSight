using SilverSight.Game;
using SilverSight.Game.Screens;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Screens;

/// <summary>
/// The two choices the story remembers (STORY.md): Ellery taken alive on the mountain, Corvane let go after
/// the duel. Each is kept in the personnel file as the latest run made it, and the last mission is started
/// with the help it earned and no more.
/// </summary>
public sealed class StoryChoicesTests
{
    private static string IdOf(string level) => Cases.Campaign.Single(entry => entry.Level == level).Id;

    private static CaseEntry Last => Cases.Campaign.Single(entry => entry.Level == SilverSight.Sim.Levels.Countdown.Bay);

    [Fact]
    public void AChoice_IsKeptAsTheLatestRunMadeIt_AndAnOldFileReadsAsNo()
    {
        string lair = IdOf(Lair.Bay);
        PersonnelFile file = new PersonnelFile().WithClosed(lair, 0, 200f);
        Assert.False(file.HasFound(lair, StoryChoices.CorvaneSpared));

        PersonnelFile spared = file.WithChoice(lair, StoryChoices.CorvaneSpared, made: true);
        Assert.True(spared.HasFound(lair, StoryChoices.CorvaneSpared));
        Assert.Same(spared, spared.WithChoice(lair, StoryChoices.CorvaneSpared, made: true));

        // Played again, and this time he was shot: the choice changes, and nothing else kept for the case does.
        PersonnelFile shot = spared.WithFound(lair, ["lair.letter"]).WithChoice(lair, StoryChoices.CorvaneSpared, made: false);
        Assert.False(shot.HasFound(lair, StoryChoices.CorvaneSpared));
        Assert.True(shot.HasFound(lair, "lair.letter"));

        // A case never closed has no record to keep a choice in.
        Assert.Same(file, file.WithChoice("case.none", StoryChoices.CorvaneSpared, made: true));
    }

    [Theory]
    [InlineData(false, false, SilverSight.Sim.Levels.Countdown.Bay)]
    [InlineData(true, false, SilverSight.Sim.Levels.Countdown.ElleryBay)]
    [InlineData(false, true, SilverSight.Sim.Levels.Countdown.CorvaneBay)]
    [InlineData(true, true, SilverSight.Sim.Levels.Countdown.BothBay)]
    public void TheLastMission_IsStartedWithTheHelpTheChoicesEarned(bool ellery, bool corvane, string bay)
    {
        PersonnelFile file = new PersonnelFile().WithClosed(IdOf(Summit.Bay), 0, 300f).WithClosed(IdOf(Lair.Bay), 0, 300f)
            .WithChoice(IdOf(Summit.Bay), StoryChoices.ElleryAlive, ellery).WithChoice(IdOf(Lair.Bay), StoryChoices.CorvaneSpared, corvane);

        Assert.Equal(bay, StoryChoices.BayFor(Last, file));
        Assert.Equal((ellery, corvane), SilverSight.Sim.Levels.Countdown.GiftsOf(StoryChoices.BayFor(Last, file)));

        // Every other case is played in its own bay whatever was chosen.
        Assert.All(Cases.Campaign.Where(entry => entry != Last), entry => Assert.Null(StoryChoices.BayFor(entry, file)));
    }

    /// <summary>Gavin: "have the pistol drop in airport also give you just one grenade. If you finished airport without using it, you still have it in plane, if not you dont".</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AirportsGrenade_IsStillThereInPlane_IfItWasNotThrown(bool kept)
    {
        CaseEntry airport = Cases.WithLevel(Airport.Bay)!, plane = Cases.WithLevel(SilverSight.Sim.Levels.Plane.Bay)!;
        PersonnelFile file = new PersonnelFile().WithClosed(airport.Id, 1, 300f).WithChoice(airport.Id, StoryChoices.GrenadeKept, kept);
        string bay = StoryChoices.BayFor(plane, file) ?? Cases.BayOf(plane)!;
        GameSim sim = Bays.NewSim(Bays.BuildRig(bay, RigTime.Day, -1, []), bay, Difficulty.Find("secret"));
        int slot = sim.Weapons.SlotOf("grenade");
        Assert.Equal(kept ? 1 : 0, slot < 0 ? 0 : sim.Weapons.Slots[slot].Magazine + sim.Weapons.Slots[slot].Reserve);

        // Whoever has never played AIRPORT has none.
        Assert.Null(StoryChoices.BayFor(plane, new PersonnelFile()));

        // And AIRPORT says which it was.
        GameSim before = Bays.NewSim(Bays.BuildRig(Airport.Bay, RigTime.Day, -1, []), Airport.Bay, Difficulty.Find("secret"));
        if (kept)
        {
            // Out of the case it lies in, in lost property. One, and not the three a grenade usually comes as.
            System.Numerics.Vector3 lies = before.Level.Def.Items.Single(item => item.Id == Airport.LostGrenade).Position;
            before.Player.Place(before.Level, lies with { Y = 0f, Z = lies.Z + 0.8f }, 0f);
            for (int i = 0; i < 10; i++)
            {
                before.Step(SilverSight.Sim.Input.PlayerCommand.Idle, 1f / 60f);
            }

            WeaponSlot grenade = before.Weapons.Slots[before.Weapons.SlotOf("grenade")];
            Assert.Equal(1, grenade.Magazine + grenade.Reserve);
        }

        Assert.Equal([(StoryChoices.GrenadeKept, kept)], StoryChoices.Made(before));
    }

    [Fact]
    public void AMissionReportsItsChoice_AndOnlyAMissionThatHasOne()
    {
        // SUMMIT: Ellery standing at the end is Ellery taken alive; shot, she is not.
        Level summit = Bays.BuildRig(Summit.Bay, RigTime.Night, -1, []);
        GameSim alive = Bays.NewSim(summit, Summit.Bay, Difficulty.Agent);
        Assert.Equal([(StoryChoices.ElleryAlive, true)], StoryChoices.Made(alive));
        GameSim dead = Bays.NewSim(summit, Summit.Bay, Difficulty.Agent);
        int ellery = Enumerable.Range(0, summit.Figures.Count).First(i => summit.Figures[i].Def.Id == Summit.Ellery);
        dead.Figures.Hurt(ellery, 1000f, dead.Seconds, dead.Events);
        Assert.Equal([(StoryChoices.ElleryAlive, false)], StoryChoices.Made(dead));

        // LAIR: the duel's stand is read from the sim; before he is beaten that is "not spared".
        GameSim lair = Bays.NewSim(Bays.BuildRig(Lair.Bay, RigTime.Night, -1, []), Lair.Bay, Difficulty.Agent);
        Assert.Equal([(StoryChoices.CorvaneSpared, lair.DuelSpared)], StoryChoices.Made(lair));
        Assert.False(lair.DuelSpared);

        // A mission with neither says nothing.
        GameSim tower = Bays.NewSim(Bays.BuildRig(Tower.Bay, RigTime.Night, -1, []), Tower.Bay, Difficulty.Agent);
        Assert.Empty(StoryChoices.Made(tower));
    }
}
