using System.Numerics;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Rendering;
using SilverSight.Sim.Core;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;
using Xunit.Abstractions;

namespace SilverSight.Tests.World;

/// <summary>
/// A house front is drawn at the size of a house (Gavin, 25 Dec 2026, of VIENNA: "some have massive
/// stretched windows"). A texture that is one storey with its windows must repeat every storey or so on
/// whatever wears it: a wall, a block's upper floors, the town beyond the edge of the land.
/// </summary>
public sealed class HouseFrontTests(ITestOutputHelper output)
{
    /// <summary>The least and most metres one repeat of a storey may cover, each way.</summary>
    private const float Least = 2.5f, Most = 4.5f;

    /// <summary>Faces narrower than this are a slab's edge, where nobody reads a window.</summary>
    private const float EdgeMetres = 0.6f;

    /// <summary>Every level that is built, by its bay.</summary>
    public static TheoryData<string> Bays => [PlatformRig.Bay, Barracks.Bay, Train.Bay, Vienna.Bay, Safehouse.Bay, Embassy.Bay, Archive.Bay, Shipyard.Bay, Jungle.Bay, Caves.Bay, Summit.Bay, Prison.Bay, Tower.Bay, Workshop.Bay, Freighter.Bay, SilverSight.Sim.Levels.Countdown.Bay, Lair.Bay, Siege.Bay, Streets.Bay, Raid.Bay, Chambers.Bay, Subway.Bay, Trial.Bay, Quarry.Bay, Mansion.Bay, Underworks.Bay, Airport.Bay, SilverSight.Sim.Levels.Plane.Bay, Retreat.Bay, Escape.Bay, Fortress.Bay, Surface.Bay, Haven.Bay, Rescue.Bay, Carrier.Bay, Factory.Bay, Command.Bay];

    /// <summary>Whether a texture is a storey of a building with its windows in it, by its name.</summary>
    private static bool IsHouseFront(string texture) =>
        texture.Contains("facade", StringComparison.OrdinalIgnoreCase) || texture.Contains("tenement", StringComparison.OrdinalIgnoreCase)
        || texture.Contains("skyline", StringComparison.OrdinalIgnoreCase) || texture.Contains("housefront", StringComparison.OrdinalIgnoreCase);

    /// <summary>Every surface in a level that wears a house front at the wrong size, as lines to read.</summary>
    private static List<string> Stretched(Level level)
    {
        List<string> wrong = [];
        foreach (Room room in level.Rooms)
        {
            float metres = room.Def.TextureMetres;
            if (IsHouseFront(room.Def.Look.Wall) && metres is < Least or > Most)
            {
                wrong.Add($"room '{room.Def.Id}': walls of '{room.Def.Look.Wall}' repeat every {metres:0.0} m.");
            }
        }

        foreach (Prop placed in level.Props)
        {
            PropDef prop = placed.Def;
            if (!IsHouseFront(prop.Texture))
            {
                continue;
            }

            // Its two kinds of upright face: the ones as wide as it is long, and the ones as wide as it is deep.
            Vector3 size = prop.Max - prop.Min;
            foreach (float width in (float[])[size.X, size.Z])
            {
                if (width < EdgeMetres || size.Y < EdgeMetres)
                {
                    continue;
                }

                Microsoft.Xna.Framework.Vector2 repeat = TurnedBoxes.RepeatMetres(prop, width, size.Y);
                if (repeat.X is < Least or > Most || repeat.Y is < Least or > Most)
                {
                    wrong.Add($"'{prop.Id}': a face {width:0.0} by {size.Y:0.0} m of '{prop.Texture}' repeats every {repeat.X:0.0} by {repeat.Y:0.0} m.");
                }
            }
        }

        return wrong;
    }

    [Theory]
    [MemberData(nameof(Bays))]
    public void AHouseFront_RepeatsEveryStorey_OnWhateverWearsIt(string bay)
    {
        // Fails on VIENNA as it was played: the upper floors of the three blocks that stand at an angle
        // were each one box drawn with its texture fitted once to a face, so a storey's two windows were
        // spread across 44 metres of front and 7 of height.
        Level level = SilverSight.Game.Bays.BuildRig(bay, RigTime.Night, -1, []);
        List<string> wrong = Stretched(level);
        foreach (string line in wrong)
        {
            output.WriteLine(line);
        }

        output.WriteLine($"{bay}: {wrong.Count} house fronts at the wrong size.");

        // What the rule for big turned boxes changed in this level, for whoever looks at it next.
        int turned = level.Props.Count(placed => PropShape.Turned(placed.Def)), tiled = level.Props.Count(placed => TurnedBoxes.Tiled(placed.Def));
        output.WriteLine($"{bay}: {tiled} of {turned} boxes set at an angle are big enough to be tiled: {string.Join(", ", level.Props.Where(placed => TurnedBoxes.Tiled(placed.Def)).Select(placed => placed.Def.Texture).Distinct().Order())}.");

        // VIENNA is held to it. The other levels' lists are for whoever has each in hand.
        if (bay == Vienna.Bay)
        {
            Assert.Empty(wrong);
            Assert.Contains(level.Props, placed => IsHouseFront(placed.Def.Texture) && PropShape.Turned(placed.Def));
        }
    }

    [Fact]
    public void ABigBoxSetAtAnAngle_IsTiledAtItsMetres_AndASmallOneKeepsOneRepeatToAFace()
    {
        // The east block's upper floors: 44 by 22 m, 7.4 high, a storey every 3.6 m, turned twelve degrees.
        PropDef block = new("block", "street", new Vector3(102f, 3.6f, 24f), new Vector3(146f, 11f, 46f), "facade_town", 3.6f, Scenery: true, YawDegrees: 12f);
        Assert.True(TurnedBoxes.Tiled(block));
        Assert.Equal(new Microsoft.Xna.Framework.Vector2(3.6f), TurnedBoxes.RepeatMetres(block, 44f, 7.4f));
        MeshBuilder mesh = TurnedBoxes.Build(block);
        Assert.Equal(12, mesh.TriangleCount);
        float across = mesh.Vertices.Max(vertex => vertex.TextureCoordinate.X) - mesh.Vertices.Min(vertex => vertex.TextureCoordinate.X);
        float up = mesh.Vertices.Max(vertex => vertex.TextureCoordinate.Y) - mesh.Vertices.Min(vertex => vertex.TextureCoordinate.Y);
        Assert.InRange(across, 44f / 3.6f - 0.01f, 44f / 3.6f + 0.01f);
        Assert.True(up >= 7.4f / 3.6f - 0.01f, $"The texture repeats {up:0.00} times up the block, not twice.");

        // And about its own middle, so that turning it turns it where it stands.
        Assert.Equal(-22f, mesh.Vertices.Min(vertex => vertex.Position.X), 3);
        Assert.Equal(3.7f, mesh.Vertices.Max(vertex => vertex.Position.Y), 3);

        // A church window, a crate, a door leaf: one repeat to a face, as they were placed by eye.
        PropDef window = new("window", "nave", new Vector3(0f, 2.6f, 0f), new Vector3(0.1f, 8.6f, 2f), "church_window", 6f, Scenery: true, YawDegrees: 18f);
        Assert.False(TurnedBoxes.Tiled(window));
        Assert.Equal(new Microsoft.Xna.Framework.Vector2(2f, 6f), TurnedBoxes.RepeatMetres(window, 2f, 6f));

        // Standing square it was never stretched, and is not drawn loose at all.
        Assert.False(TurnedBoxes.Tiled(block with { YawDegrees = 0f }));
        Assert.Equal(new Microsoft.Xna.Framework.Vector2(3.6f), TurnedBoxes.RepeatMetres(block with { YawDegrees = 0f }, 44f, 7.4f));

        // A crate that bursts keeps the unit box whatever its size.
        Assert.False(TurnedBoxes.Tiled(block with { Breaks = 2 }));
    }

    /// <summary>
    /// Gavin, 29 Dec 2026, of RETREAT's palms: "a weird seam line at the edge of the frond face, a small tall artifact strand". The whole crown was
    /// squeezed on to the 4 cm at each end of the plane it is painted on. Every frond and fern in both forests is two faces and no edges.
    /// </summary>
    [Fact]
    public void AFrond_HasTwoFaces_AndNoEdges()
    {
        PropDef[] fronds = [.. new[] { Retreat.Build(), Jungle.Build() }.SelectMany(level => level.Props).Where(prop => prop.Texture is "palm_frond" or "fern" && PropShape.Turned(prop))];
        Assert.True(fronds.Length > 100, $"{fronds.Length}");
        Assert.All(fronds, frond =>
        {
            Assert.True(TurnedBoxes.Sheet(frond), frond.Id);
            MeshBuilder mesh = TurnedBoxes.Build(frond);
            Assert.Equal(4, mesh.TriangleCount);
        });

        // Something with a thickness to see keeps all six.
        PropDef crate = new("crate", "yard", Vector3.Zero, Vector3.One, "crate_wood", 1f, YawDegrees: 20f);
        Assert.False(TurnedBoxes.Sheet(crate));
        Assert.False(TurnedBoxes.Sheet(crate with { Max = new Vector3(0.05f, 2f, 0.05f) }), "a pole is not a sheet");
    }
}
