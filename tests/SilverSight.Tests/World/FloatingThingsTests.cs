using SilverSight.Game;
using SilverSight.Sim.Core;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;
using Xunit.Abstractions;

namespace SilverSight.Tests.World;

/// <summary>
/// Nothing in a level hangs in the air (Gavin's play-test, 24 Dec 2026: "some floating objects in rooms,
/// like on the roof or in the three-door compound in Vienna"). Every box, lamp fitting and thing to pick
/// up reaches a floor, a wall, a ceiling, or something that does.
/// </summary>
public sealed class FloatingThingsTests(ITestOutputHelper output)
{
    /// <summary>Every level that is built, by its bay.</summary>
    public static TheoryData<string> Bays => [PlatformRig.Bay, Barracks.Bay, Train.Bay, Vienna.Bay, Safehouse.Bay, Embassy.Bay, Archive.Bay, Shipyard.Bay, Jungle.Bay, Caves.Bay, Summit.Bay, Prison.Bay, Tower.Bay, Workshop.Bay, Freighter.Bay, SilverSight.Sim.Levels.Countdown.Bay, Lair.Bay, Siege.Bay, Streets.Bay, Raid.Bay, Chambers.Bay, Subway.Bay, Trial.Bay, Quarry.Bay, Mansion.Bay, Underworks.Bay, Airport.Bay, SilverSight.Sim.Levels.Plane.Bay, Retreat.Bay, Escape.Bay, Fortress.Bay, Surface.Bay, Haven.Bay, Rescue.Bay, Carrier.Bay, Factory.Bay, Command.Bay];

    [Theory]
    [MemberData(nameof(Bays))]
    public void NothingHangsInTheAir(string bay)
    {
        // Fails on VIENNA as it was played: washing with no line and no posts in all three courtyards,
        // a lamp's panel over the middle yard's cellar door half a metre from any wall, and a lamp
        // fitting drawn in the air in front of every shop window.
        Level level = SilverSight.Game.Bays.BuildRig(bay, RigTime.Night, -1, []);
        // A parachute is the one thing that is meant to.
        List<string> floating = [.. Floating.Things(level).Where(thing => !thing.StartsWith($"'{Raid.CanopyPrefix}", StringComparison.Ordinal))];
        foreach (string thing in floating)
        {
            output.WriteLine(thing);
        }

        output.WriteLine($"{bay}: {floating.Count} of {level.Props.Count} boxes, {level.Lamps.Count} lamps and {level.Def.Items.Count} items float.");

        // TODO(R17): only VIENNA has been gone through. The other levels' lists are written to the
        // test's output for whoever has each level in hand; hold each to the rule as it is cleared.
        if (bay == Vienna.Bay || bay == Archive.Bay || bay == Jungle.Bay || bay == Shipyard.Bay || bay == Siege.Bay || bay == Streets.Bay || bay == Raid.Bay || bay == Chambers.Bay)
        {
            Assert.Empty(floating);
        }
    }
}
