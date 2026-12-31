using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Rendering;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;
using SilverSight.TextureGen;
using N = System.Numerics;

namespace SilverSight.Tests.Rendering;

/// <summary>
/// Signs, pictures, rugs and doors are seen whole (Gavin, 31 Dec 2026: "a general texture mapping review on signs"). Hung on a panel that
/// was not one repeat of its texture in size, each lost an edge: exit signs half their arrow, paintings the foot of their frame, doors
/// their handle.
/// </summary>
public sealed class PictureFitTests
{
    /// <summary>Every level there is, and the endings' sets.</summary>
    private static IEnumerable<(string Name, LevelDef Def)> Levels()
    {
        foreach (Type type in typeof(HalcyonRig).Assembly.GetTypes().Where(type => type.Namespace == typeof(HalcyonRig).Namespace).OrderBy(type => type.Name, StringComparer.Ordinal))
        {
            if (type.GetMethod("Build", BindingFlags.Public | BindingFlags.Static, Type.EmptyTypes) is MethodInfo build && build.ReturnType == typeof(LevelDef))
            {
                yield return (type.Name, (LevelDef)build.Invoke(null, null)!);
            }
        }

        foreach (EndingScene scene in Enum.GetValues<EndingScene>())
        {
            yield return ("Ending." + scene, Ending.Build(scene, new EndingFacts(true, true, true)));
        }
    }

    [Fact]
    public void EveryTextureThatDoesNotRepeat_IsAPictureOrANamedSurface()
    {
        IEnumerable<string> single = TextureCatalog.All.Where(spec => spec.Tiling == Tiling.None).Select(spec => spec.Name);
        Assert.Equal(single.Order(StringComparer.Ordinal), WholePictures.All.Concat(WholePictures.Surfaces).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void InEveryLevel_EachFaceOfAPicture_HasAWholeNumberOfThem()
    {
        int faces = 0;
        List<string> cut = [];
        foreach ((string level, LevelDef def) in Levels())
        {
            foreach (PropDef prop in def.Props.Where(prop => WholePictures.Is(prop.Texture)))
            {
                Vector2 share = WholePictures.ShareOf(prop.Texture);
                VertexPositionColorTexture[] box = [.. WholePictures.AddBox(new MeshBuilder(), prop, prop.Min.ToXna(), prop.Max.ToXna()).Vertices];

                // Six vertices to a side.
                foreach (VertexPositionColorTexture[] side in box.Chunk(6))
                {
                    Vector3 outward = Vector3.Normalize(Vector3.Cross(side[1].Position - side[0].Position, side[2].Position - side[0].Position));
                    if (!WholePictures.Shows(prop, outward))
                    {
                        continue;
                    }

                    faces++;
                    float across = side.Max(v => v.TextureCoordinate.X) / share.X, down = side.Max(v => v.TextureCoordinate.Y) / share.Y;
                    if (across < 0.99f || down < 0.99f || MathF.Abs(across - MathF.Round(across)) > 0.01f || MathF.Abs(down - MathF.Round(down)) > 0.01f)
                    {
                        cut.Add($"{level} {prop.Id} {prop.Texture} {across:0.00}x{down:0.00}");
                    }
                }
            }
        }

        Assert.True(faces > 1000, $"{faces} faces");
        Assert.True(cut.Count == 0, string.Join('\n', cut));
    }

    [Fact]
    public void TowersExitSigns_AreDrawnToTheFootOfTheArrow()
    {
        // Through what the game really builds: they stopped half-way down.
        Level level = Level.Build(Tower.Build());
        float lowest = level.Rooms.SelectMany(room => new[] { RoomMeshBuilder.BuildScenery(level, room), RoomMeshBuilder.Build(level, null, room).Lit })
            .Where(meshes => meshes.ContainsKey("sign_exit")).SelectMany(meshes => meshes["sign_exit"].Vertices).Max(vertex => vertex.TextureCoordinate.Y);
        Assert.Equal(1f, lowest, 3);
    }

    [Fact]
    public void APanelsEdges_KeepTheTexturesOwnMetres_AndAStripShowsOneNameOnly()
    {
        PropDef painting = new("p", "r", new(0f, 1f, 0f), new(2f, 2.3f, 0.05f), "painting_landscape", 2f);
        Assert.Equal(new Vector2(2f, 1.3f), WholePictures.RepeatMetres(painting, Vector3.UnitZ, 2f, 1.3f));
        Assert.Equal(new Vector2(2f), WholePictures.RepeatMetres(painting, Vector3.UnitX, 0.05f, 1.3f));

        Assert.Equal(new Vector2(1f, 0.25f), WholePictures.Repeats("sign_harrow", 4f, 0.9f, 4f));
        Assert.Equal(new Vector2(4f, 0.25f), WholePictures.Repeats("sign_tickets", 9.2f, 0.6f, 2.4f));
        Assert.Equal(new Vector2(28f / 64f, 1f), WholePictures.Repeats("board_body_1", 0.6f, 1.38f, 1.4f));
        Assert.False(WholePictures.Is("carpet_red"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ADoor_WearsItsWholePictureOnBothSides_AndOnePictureRoundItsWindow(bool window)
    {
        const float wide = 1.2f, high = 2.2f;
        VertexPositionColorTexture[] leaf = [.. DoorView.BuildLeaf(new DoorDef(DoorKind.Swing, "door_panel", Window: window), wide, high).Vertices];
        foreach (float side in (float[])[1f, -1f])
        {
            VertexPositionColorTexture[] face = [.. leaf.Chunk(3).Where(corners => corners.All(v => v.Position.Z * side > 0f)).SelectMany(corners => corners)];
            Assert.Equal(0f, face.Min(v => v.TextureCoordinate.X), 3);
            Assert.Equal(1f, face.Max(v => v.TextureCoordinate.X), 3);
            Assert.Equal(1f, face.Max(v => v.TextureCoordinate.Y), 3);
            Assert.All(face, v =>
            {
                Assert.Equal((side > 0f ? v.Position.X : wide - v.Position.X) / wide, v.TextureCoordinate.X, 3);
                Assert.Equal((high - v.Position.Y) / high, v.TextureCoordinate.Y, 3);
            });
        }

        // A hidden door, the same as its wall, keeps its bricks square.
        VertexPositionColorTexture[] secret = [.. DoorView.BuildLeaf(new DoorDef(DoorKind.Slide, "limestone"), wide, high).Vertices];
        Assert.Equal(wide / high, secret.Max(v => v.TextureCoordinate.X), 3);
    }

    /// <summary>The three found pointing away from the way out, and one that was right: the doorway each speaks of is on the side its arrow points to.</summary>
    [Fact]
    public void ExitSigns_PointAtTheWayOut()
    {
        Check(Prison.Build(), "t.bay.", "yard");
        Check(Safehouse.Build(), "f0.west.down", "stair.w-1.gallery");
        Check(Tower.Build(), "f4.east.sign", "stair.e3.gallery");
        Check(Tower.Build(), "f4.west.sign", "stair.w4.1");

        static void Check(LevelDef def, string sign, string wayOut)
        {
            Level level = Level.Build(def);
            PropDef prop = Assert.Single(def.Props, prop => prop.Id.StartsWith(sign, StringComparison.Ordinal) && prop.Texture.StartsWith("sign_exit", StringComparison.Ordinal));
            Room room = level.Rooms[level.RoomIndex(prop.Room)];
            N.Vector3 size = prop.Max - prop.Min, middle = (prop.Min + prop.Max) / 2f;
            N.Vector2 at = new(middle.X, middle.Z), into = size.X < size.Z ? N.Vector2.UnitX : N.Vector2.UnitY;
            into = room.ContainsPlan(at + into * 0.4f) ? into : -into;
            Portal way = level.Portals.Where(portal => portal.RoomA == room.Index || portal.RoomB == room.Index)
                .Single(portal => level.Rooms[portal.Other(room.Index)].Def.Id is string id && (id == wayOut || id == wayOut + ".a" || id == $"door.{room.Def.Id}.{wayOut}.a"));

            // Read from inside the room, right is this way.
            float right = N.Vector2.Dot((way.A + way.B) / 2f - at, new N.Vector2(into.Y, -into.X));
            Assert.Equal(right > 0f ? "sign_exit" : "sign_exit_left", prop.Texture);
        }
    }

    [Fact]
    public void SummitsTunnelSigns_StandOnTheirLintels_NotInThem()
    {
        LevelDef def = Summit.Build();
        foreach (string mouth in (string[])["west", "east"])
        {
            PropDef sign = def.Props.Single(prop => prop.Id == $"tunnel.sign.{mouth}"), lintel = def.Props.Single(prop => prop.Id == $"tunnel.lintel.{mouth}");
            Assert.True(mouth == "west" ? sign.Min.X < lintel.Min.X : sign.Max.X > lintel.Max.X, mouth);
        }
    }
}
