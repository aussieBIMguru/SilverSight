using System.Numerics;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>
/// Nothing stands or hangs across a window (Gavin, 24 Dec 2026: "Barracks: some objects overlap windows
/// internally on walls"). A window here is a flat pane drawn on a wall; a locker, a bunk, a board or a
/// switch in the same room that covers any of it, within reach of the wall, is a fault.
/// </summary>
public sealed class WindowsClearTests(ITestOutputHelper output)
{
    /// <summary>How far out from the wall a thing still counts as standing against it, in metres.</summary>
    private const float Reach = 0.5f;

    /// <summary>How much of a pane, along the wall or up it, a thing may cover before it counts.</summary>
    private const float Slack = 0.04f;

    /// <summary>Deeper than this, a box that holds the whole pane is the building it is a window of.</summary>
    private const float WallDepth = 1.5f;

    private static bool IsPane(PropDef prop) => prop.Texture.StartsWith("window", StringComparison.Ordinal);

    /// <summary>Everything that covers part of a window pane in its own room, as lines to read.</summary>
    public static List<string> Covered(LevelDef def)
    {
        List<string> found = [];
        Span<Vector2> corners = stackalloc Vector2[4];
        foreach (PropDef pane in def.Props.Where(IsPane))
        {
            bool thinAlongZ = pane.Max.Z - pane.Min.Z < pane.Max.X - pane.Min.X;
            Vector2 min = new(pane.Min.X, pane.Min.Z), max = new(pane.Max.X, pane.Max.Z);
            if (thinAlongZ)
            {
                min.Y -= Reach;
                max.Y += Reach;
            }
            else
            {
                min.X -= Reach;
                max.X += Reach;
            }

            // Out from the wall anything within reach counts, however thin: a board is three centimetres.
            bool Over(Vector2 lowest, Vector2 highest, float bottom, float top) =>
                MathF.Min(highest.X, max.X) - MathF.Max(lowest.X, min.X) > (thinAlongZ ? Slack : 0f)
                && MathF.Min(highest.Y, max.Y) - MathF.Max(lowest.Y, min.Y) > (thinAlongZ ? 0f : Slack)
                && MathF.Min(top, pane.Max.Y) - MathF.Max(bottom, pane.Min.Y) > Slack;

            foreach (PropDef other in def.Props)
            {
                if (other.Room != pane.Room || IsPane(other) || other.Passing)
                {
                    continue;
                }

                PropShape.Corners(other, corners);
                Vector2 lowest = new(float.MaxValue), highest = new(float.MinValue);
                foreach (Vector2 corner in corners)
                {
                    Vector2 local = PropShape.ToLocal(pane, corner);
                    lowest = Vector2.Min(lowest, local);
                    highest = Vector2.Max(highest, local);
                }

                // The wall the pane is drawn on: a building's own block, wider, taller and far deeper than a pane.
                float depth = thinAlongZ ? highest.Y - lowest.Y : highest.X - lowest.X;
                bool wall = depth > WallDepth && other.Min.Y <= pane.Min.Y && other.Max.Y >= pane.Max.Y
                    && (thinAlongZ ? lowest.X <= pane.Min.X && highest.X >= pane.Max.X : lowest.Y <= pane.Min.Z && highest.Y >= pane.Max.Z);
                if (!wall && Over(lowest, highest, other.Min.Y, other.Max.Y))
                {
                    found.Add($"'{other.Id}' covers the window '{pane.Id}' in '{pane.Room}'.");
                }
            }

            void Point(string id, string room, Vector3 at)
            {
                Vector2 local = PropShape.ToLocal(pane, new Vector2(at.X, at.Z));
                const float Half = 0.12f;
                if (room == pane.Room && Over(local - new Vector2(Half), local + new Vector2(Half), at.Y - Half, at.Y + Half))
                {
                    found.Add($"'{id}' is on the window '{pane.Id}' in '{pane.Room}'.");
                }
            }

            foreach (DeviceDef device in def.Devices)
            {
                Point(device.Id, device.Room, device.Position);
            }

            foreach (ButtonDef button in def.Buttons)
            {
                Point(button.Id, button.Room, button.Position);
            }

            foreach (ItemDef item in def.Items)
            {
                Point(item.Id, item.Room, item.Position);
            }
        }

        return found;
    }

    [Fact]
    public void Barracks_NothingCoversAWindow()
    {
        LevelDef def = Barracks.Build(out _);
        List<string> found = Covered(def);
        found.ForEach(output.WriteLine);
        Assert.True(def.Props.Count(IsPane) > 40, "The camp's windows were not found.");
        Assert.Empty(found);
    }

    [Fact]
    public void Archive_NothingCoversAWindow()
    {
        LevelDef def = Archive.Build(out _);
        List<string> found = Covered(def);
        found.ForEach(output.WriteLine);
        Assert.True(def.Props.Count(IsPane) >= 16, "The house's windows were not found.");
        Assert.Empty(found);
    }

    [Fact]
    public void Shipyard_NothingCoversAWindow()
    {
        LevelDef def = Shipyard.Build(out _);
        List<string> found = Covered(def);
        found.ForEach(output.WriteLine);
        Assert.True(def.Props.Count(IsPane) >= 5, "The quay's lit windows and skylights were not found.");
        Assert.Empty(found);
    }

    [Fact]
    public void Platform_NothingCoversAWindow()
    {
        LevelDef def = PlatformRig.Build(out _);
        List<string> found = Covered(def);
        found.ForEach(output.WriteLine);
        Assert.Empty(found);
    }
}
