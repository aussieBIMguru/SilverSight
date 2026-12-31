using SilverSight.Engine.Rendering;
using SilverSight.Game;
using SilverSight.Game.Rendering;
using SilverSight.Game.Screens;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Rendering;

/// <summary>
/// Two faults seen at the end of FREIGHTER (Gavin, 25 Dec 2026: "the door at the end of freighter glitches
/// out and goes sky high"): a gate between two outdoor rooms drawn sixty metres tall, and scenery that a
/// mission takes away also baked into its room, so that it never went.
/// </summary>
public sealed class StagedAndGateTests
{
    [Fact]
    public void NoDoorInTheGame_IsDrawnTallerThanADoorCouldBe()
    {
        int openAir = 0;
        foreach (CaseEntry entry in Cases.Campaign.Concat(Cases.ActTwo.Where(entry => entry.Built)).Append(Cases.Rig))
        {
            Level level = Bays.BuildRig(Cases.BayOf(entry), RigTime.Night, -1, []);
            foreach (int index in level.Doors)
            {
                Portal portal = level.Portals[index];
                float leaf = DoorView.LeafHeight(portal);
                Assert.True(leaf is > 0.5f and < 10f, $"{entry.Title}: the door in '{portal.Def.Id}' is drawn {leaf:0.0} m tall.");
                if (portal.Head >= Level.OpenSkyHead)
                {
                    openAir++;
                    Assert.Equal(DoorView.OpenAirLeafMetres, leaf);
                }
                else
                {
                    Assert.Equal(portal.Head - portal.Sill, leaf);
                }
            }
        }

        Assert.True(openAir > 0, "No gate between two outdoor rooms was found: FREIGHTER's was one.");
    }

    [Fact]
    public void SceneryAMissionTakesAway_IsNotAlsoBakedIntoItsRoom()
    {
        Level level = Bays.BuildRig(Freighter.Bay, RigTime.Night, -1, []);
        int staged = 0;
        foreach (Room room in level.Rooms)
        {
            Dictionary<string, MeshBuilder> baked = RoomMeshBuilder.BuildScenery(level, room);
            PropDef[] mine = [.. room.Props.Select(index => level.Props[index].Def).Where(prop => prop.Scenery)];
            staged += mine.Count(prop => prop.Breaks > 0);

            // A texture that only staged things in this room wear must not be among what was baked.
            HashSet<string> stays = [.. mine.Where(prop => prop.Breaks == 0).Select(prop => prop.Texture)];
            Assert.All(baked.Keys, texture => Assert.Contains(texture, stays));
        }

        Assert.True(staged > 0, "FREIGHTER has no staged scenery: this test looks at nothing.");
    }
}
