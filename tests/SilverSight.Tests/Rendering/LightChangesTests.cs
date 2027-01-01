using SilverSight.Game;
using SilverSight.Game.Rendering;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Rendering;

/// <summary>Which rooms are baked again when lights are switched: those the light reaches, and not the whole level.</summary>
public sealed class LightChangesTests
{
    private static List<int> Found(LightChanges changes)
    {
        List<int> rooms = [];
        changes.Find(rooms.Add);
        return rooms;
    }

    /// <summary>The picture stuttered as one room's lights went off and as they came on, since the whole ship was baked both times (Gavin, 1 Jan 2027).</summary>
    [Theory]
    [InlineData(Carrier.Computers)]
    [InlineData(Carrier.Mess)]
    [InlineData(Carrier.Engines)]
    public void OneRoomsLights_ChangeOnlyTheRoomsTheyReach(string id)
    {
        Level level = Bays.BuildRig(Carrier.Bay, RigTime.Night, -1, []);
        GameSim sim = Bays.NewSim(level, Carrier.Bay, Difficulty.Find("agent"), seed: 1u);
        int room = level.RoomIndex(id);
        LightChanges changes = new(level, sim.State);
        int[] reached = [.. Enumerable.Range(0, level.Rooms.Count).Where(one => one == room || level.Rooms[one].LightSources.Any(lamp => level.Lamps[lamp].Room == room))];

        sim.PutOutLights(room);

        Assert.Equal(reached, Found(changes));
        Assert.True(reached.Length < level.Rooms.Count / 4, $"{reached.Length} of {level.Rooms.Count}");

        // And once they have been found, there is nothing more to do until they come back.
        Assert.Empty(Found(changes));
    }

    [Fact]
    public void ALampDealtWithByItself_IsNotFoundAgain()
    {
        Level level = Bays.BuildRig(Carrier.Bay, RigTime.Night, -1, []);
        LevelState state = new(level);
        LightChanges changes = new(level, state);
        state.LampLit[0] = false;
        changes.Seen(0);
        Assert.Empty(Found(changes));
    }
}
