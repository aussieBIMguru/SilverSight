using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>
/// TRAIN's seated and sleeping people against what is round them (Gavin, 24 Dec 2026: "Passengers on
/// train still clip things, sleeping ones heads stick out into corridor walls"). Every drawn part of
/// each of them, by the boxes the hit zones use, must stay inside their own room and out of the seats,
/// tables, bunks and racks, in every way they can be held there: sat, cowering, asleep, and knocked out.
/// </summary>
public sealed class TrainBodyTests(ITestOutputHelper output)
{
    private const float Step = 1f / 60f;

    /// <summary>How far a part may sink into a cushion, or stand through a wall's face, before it counts: metres.</summary>
    private const float Give = 0.08f;

    private static Level Build() => Bays.BuildRig(Train.Bay, RigTime.Night, -1, []);

    private static GameSim Quiet(Level level)
    {
        GameSim sim = Bays.NewSim(level, Train.Bay, Difficulty.Agent);
        sim.Guards.Frozen = true;
        sim.Devices.Paused = true;
        return sim;
    }

    /// <summary>Those the level sat down or laid down: passengers, crew and the men off watch.</summary>
    private static int[] SatOrLying(Level level) =>
        [.. Enumerable.Range(0, level.Figures.Count).Where(i => level.Figures[i].Def is { Clip: "sit" or "asleep" } or { Guard.Seated: true })];

    /// <summary>What a figure's drawn parts stand through, as it is held now: one line for each part and thing.</summary>
    private static List<string> Clipping(GameSim sim, Level level, int figure, string held)
    {
        List<string> found = [];
        Matrix4x4[] parts = new Matrix4x4[Skeleton.PartCount];
        sim.Figures.PlaceParts(figure, sim.Seconds, parts);
        Skeleton skeleton = sim.Figures.SkeletonOf(figure);
        FigureState state = sim.Figures.States[figure];
        string id = level.Figures[figure].Def.Id;
        Room room = level.Rooms[state.Room];
        for (int i = 0; i < Skeleton.PartCount; i++)
        {
            Bone bone = skeleton.Bones[i];
            if ((bone.Part == BodyPart.Hat && !state.HatOn) || (bone.Part == BodyPart.Skirt && !skeleton.HasSkirt))
            {
                continue;
            }

// The eight corners of the part's box and its middle: none may be outside the room, and the
            // box they span may not overlap anything standing in it by more than a cushion gives.
            bool wall = false;
            Vector3 low = new(float.MaxValue), high = new(float.MinValue);
            for (int corner = 0; corner < 9; corner++)
            {
                Vector3 local = corner == 8 ? (bone.BoxMin + bone.BoxMax) / 2f : new Vector3(
                    (corner & 1) == 0 ? bone.BoxMin.X : bone.BoxMax.X, (corner & 2) == 0 ? bone.BoxMin.Y : bone.BoxMax.Y, (corner & 4) == 0 ? bone.BoxMin.Z : bone.BoxMax.Z);
                Vector3 at = Vector3.Transform(local, parts[i]);
                low = Vector3.Min(low, at);
                high = Vector3.Max(high, at);
                Vector2 plan = new(at.X, at.Z);
                wall |= !room.ContainsPlan(plan) && !room.ContainsPlan(plan + new Vector2(Give, 0f)) && !room.ContainsPlan(plan - new Vector2(Give, 0f))
                    && !room.ContainsPlan(plan + new Vector2(0f, Give)) && !room.ContainsPlan(plan - new Vector2(0f, Give));
            }

            string? thing = null;
            float deepest = 0f;
            foreach (PropDef prop in level.Def.Props)
            {
                // A head lies in its pillow, and a skirt or a coat's skirts hang over the cushion its
                // wearer sits on, where the cushion hides them: neither is a body through furniture.
                bool soft = prop.Id.Contains(".pillow.", StringComparison.Ordinal)
                    || (bone.Part == BodyPart.Skirt && prop.Max.Y <= 0.5f && state.Position.X > prop.Min.X && state.Position.X < prop.Max.X && state.Position.Z > prop.Min.Z && state.Position.Z < prop.Max.Z);
                if (prop.Passing || prop.YawDegrees != 0f || soft)
                {
                    continue;
                }

                Vector3 overlap = Vector3.Min(high, prop.Max) - Vector3.Max(low, prop.Min);
                float depth = MathF.Min(overlap.X, MathF.Min(overlap.Y, overlap.Z));
                if (depth > Give && depth > deepest)
                {
                    deepest = depth;
                    thing = prop.Id;
                }
            }

            if (wall)
            {
                found.Add($"{id} ({held}): {bone.Part} is through a wall of '{room.Def.Id}'");
            }

            if (thing is not null)
            {
                found.Add($"{id} ({held}): {bone.Part} is {deepest:0.00} m inside '{thing}'");
            }
        }

        return found;
    }

    [Fact]
    public void NobodySatOrAsleep_StandsThroughAWallASeatOrATable_HoweverTheyAreHeld()
    {
        Level level = Build();
        int[] people = SatOrLying(level);
        Assert.True(people.Length >= 50, $"Only {people.Length} sat or lying.");
        List<string> found = [];

        // As the level put them.
        GameSim sim = Quiet(level);
        sim.Step(PlayerCommand.Idle, Step);
        foreach (int figure in people)
        {
            found.AddRange(Clipping(sim, level, figure, "at rest"));
        }

        // Frightened where they sit.
        sim.People.FrightenAllForPicture();
        for (int i = 0; i < 40; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        foreach (int figure in people)
        {
            found.AddRange(Clipping(sim, level, figure, "frightened"));
        }

        // Knocked out, each from rest, with the fall played out.
        GameSim struck = Quiet(level);
        struck.Step(PlayerCommand.Idle, Step);
        foreach (int figure in people)
        {
            struck.Figures.KnockOut(figure, struck.Seconds, struck.Events);
        }

        for (int i = 0; i < 120; i++)
        {
            struck.Step(PlayerCommand.Idle, Step);
        }

        foreach (int figure in people)
        {
            Assert.True(struck.Figures.States[figure].IsDown);
            found.AddRange(Clipping(struck, level, figure, "knocked out"));
        }

        foreach (string line in found)
        {
            output.WriteLine(line);
        }

        Assert.Empty(found);
    }
}
