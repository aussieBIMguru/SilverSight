using System.Numerics;
using SilverSight.Game;
using SilverSight.Game.Rendering;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Levels;

/// <summary>Things to pick up and guns that are dropped look like what they are (R61: Gavin, 31 Dec 2026).</summary>
public sealed class PickupLooksTests
{
    /// <summary>Every mission's bay, both acts.</summary>
    public static TheoryData<string> Missions => [.. MissionBays];

    private static readonly string[] MissionBays =
    [
        Barracks.Bay, Train.Bay, Vienna.Bay, Safehouse.Bay, Embassy.Bay, Archive.Bay, Shipyard.Bay, Jungle.Bay, Prison.Bay, Workshop.Bay, Summit.Bay,
        Tower.Bay, Freighter.Bay, Caves.Bay, Lair.Bay, "countdown", Siege.Bay, Streets.Bay, Raid.Bay, Chambers.Bay, Subway.Bay, Trial.Bay, Quarry.Bay,
        Mansion.Bay, Underworks.Bay, Airport.Bay, SilverSight.Sim.Levels.Plane.Bay, Retreat.Bay, Escape.Bay, Fortress.Bay, Surface.Bay, Haven.Bay, Rescue.Bay, Carrier.Bay, Factory.Bay, Command.Bay,
    ];

    /// <summary>The Crimson 8 was carried and dropped in CHAMBERS and SUBWAY without being seen, in the hand or on the floor.</summary>
    [Theory]
    [MemberData(nameof(Missions))]
    public void EveryGunAGuardCarries_IsSeenInHisHand_AndOnTheFloor(string bay)
    {
        GameSim sim = Bays.NewSim(Bays.BuildRig(bay, RigTime.Night, -1, []), bay, Difficulty.Agent);
        for (int i = 0; i < sim.Guards.All.Count; i++)
        {
            string gun = sim.Guards.GunOf(i);
            Assert.True(FigureView.HeldGunIds.Contains(gun), $"{bay}: {gun} is not seen in the hand.");
            Assert.True(PickupView.ModelIds.Contains(gun), $"{bay}: {gun} is not seen on the floor.");
        }
    }

    [Fact]
    public void InTheHand_OnlyTheRifleIsShapedLikeTheRifle()
    {
        static (string, int)[] Shape(string id) => [.. FigureView.BuildHeldGun(id).Select(part => (part.Texture, part.Builder.VertexCount))];
        foreach (WeaponDefinition gun in (WeaponDefinition[])[Arsenal.Wren9, Arsenal.Crimson8, Arsenal.Krieg, Arsenal.KriegQuiet, Arsenal.OpusMagnum, Arsenal.Longacre])
        {
            Assert.NotEqual(Shape(Arsenal.KoltVarga74.Id), Shape(gun.Id));
        }
    }

    [Theory]
    [InlineData("tower.cheque", QuestLook.Cheque)]
    [InlineData("shipyard.matchbook", QuestLook.Matchbook)]
    [InlineData("caves.slate", QuestLook.Slate)]
    [InlineData("airport.tickets", QuestLook.Tickets)]
    [InlineData("lair.letter", QuestLook.Letter)]
    [InlineData("train.telegram", QuestLook.Slip)]
    [InlineData("jungle.plans", QuestLook.Roll)]
    [InlineData("streets.logbook", QuestLook.Book)]
    [InlineData("trial.visitors_book", QuestLook.Book)]
    [InlineData("quarry_deed", QuestLook.Sheet)]
    [InlineData("workshop.nightingale", QuestLook.Nightingale)]
    [InlineData("prison.file", QuestLook.Folder)]
    [InlineData("raid.data_file_#1", QuestLook.Folder)]
    [InlineData(null, QuestLook.Folder)]
    public void AThingAMissionIsAbout_LooksLikeAFile_OnlyIfItIsOne(string? id, QuestLook look) =>
        Assert.Equal(look, PickupView.LookOf(id));

    [Fact]
    public void TheBay_HasNoTrouble_AndHoldsEverySortOfThing_AndEveryWeaponThatLiesInAMission()
    {
        List<string> problems = [];
        Level level = Bays.BuildRig(PickupsBay.Bay, RigTime.Day, -1, problems);
        Assert.Empty(problems);
        Assert.Empty(Bays.NewSim(level, PickupsBay.Bay, Difficulty.Agent).Weapons.Slots);
        Assert.Equal(Enum.GetValues<QuestLook>().Order(), PickupsBay.Things.Select(id => PickupView.LookOf(id)).Order());
        foreach (string bay in MissionBays)
        {
            foreach (string id in Bays.BuildRig(bay, RigTime.Night, -1, []).Def.Items.Select(item => item.Weapon).OfType<string>())
            {
                Assert.True(PickupsBay.Weapons.Contains(id), $"{bay}: {id} is not in the pickups bay.");
            }
        }
    }

    [Fact]
    public void AGunLaidForAPicture_IsOnTheFloor_AndCanBeTaken()
    {
        GameSim sim = Bays.NewSim(Bays.BuildRig(PickupsBay.Bay, RigTime.Day, -1, []), PickupsBay.Bay, Difficulty.Agent);
        Vector3 at = sim.Player.Position;
        sim.Guards.LayGunForPicture(Arsenal.Krieg.Id, at, 0f);
        LooseGun lying = Assert.Single(sim.Guards.LooseGuns.ToArray());
        Assert.True(lying.There);
        Assert.True(sim.Guards.TakeGunNear(at, out string taken));
        Assert.Equal(Arsenal.Krieg.Id, taken);
    }
}
