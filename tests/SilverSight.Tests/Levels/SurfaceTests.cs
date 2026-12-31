using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Levels;

/// <summary>SURFACE (R56): that the ground is whole, that every outpost can be walked to from every other, and that nothing stands where a machine goes or the ice does.</summary>
public sealed class SurfaceTests
{
    private static readonly LevelDef Def = Surface.Build(out IReadOnlyList<string> _);
    private static readonly Level World = Level.Build(Def);

    private static readonly Vector3 Start = Def.Pads.Single(pad => pad.Id == Surface.StartPad).Position;

    private static bool CanWalk(Vector3 from, Vector3 to)
    {
        RoutePlanner planner = new(World, new BodyShape(Figures.BodyRadius, GuardTuning.Default.Height, GuardTuning.Default.StepUp));
        return planner.Plan(from, World.FindRoom(from + Vector3.UnitY * 0.3f), to, World.FindRoom(to + Vector3.UnitY * 0.3f), new RoutePath());
    }

    [Fact]
    public void NothingWentWrongLayingItOut()
    {
        Surface.Build(out IReadOnlyList<string> problems);
        Assert.True(problems.Count == 0, string.Join("\n", problems));
        Assert.True(World.Problems.Count == 0, string.Join("\n", World.Problems));
        Assert.NotNull(World.FindPad(Surface.StartPad));
    }

    /// <summary>Nobody stands, waits or lands inside a thing.</summary>
    [Fact]
    public void NobodyIsPutInsideAThing()
    {
        List<string> wrong = [];
        IEnumerable<(string Id, Vector3 At)> places = [.. Def.Figures.Select(figure => (figure.Id, figure.Position)), .. Def.Pads.Select(pad => (pad.Id, pad.Position))];
        foreach ((string id, Vector3 at) in places)
        {
            wrong.AddRange(Solid.Where(prop => at.Y + 1.7f > prop.Min.Y && at.Y + 0.35f < prop.Max.Y && Off(prop, new Vector2(at.X, at.Z)) < 0.2f).Select(prop => $"{id} at {at} is in {prop.Id}"));
        }

        Assert.True(wrong.Count == 0, string.Join("\n", wrong));
    }

    /// <summary>From where the player lands, to each man, each device and each thing to be picked up, and into the bunker with its doors open.</summary>
    [Fact]
    public void EverythingCanBeWalkedTo()
    {
        List<string> wrong = [];
        IEnumerable<(string Id, Vector3 At)> places =
        [
            .. Def.Figures.Select(figure => (figure.Id, figure.Position)), .. Def.Pads.Select(pad => (pad.Id, pad.Position)), ("one", new Vector3(3.2f, 0f, 55f)), ("two", new Vector3(143.9f, 0f, 67.7f)),
            ("the window", new Vector3(148.6f, 0f, 51f)), ("three", new Vector3(83.5f, Surface.ChamberY, 122.7f)), ("the tunnel", new Vector3(75f, 0f, -62f)),
        ];
        foreach ((string id, Vector3 at) in places)
        {
            if (!CanWalk(Start, at))
            {
                wrong.Add($"no way from the start to {id} at {at}");
            }
        }

        Assert.True(wrong.Count == 0, string.Join("\n", wrong));
    }

    /// <summary>
    /// The player is in the helicopter from the first step until the rope, with its open door towards the bunker as it hangs. It once started
    /// off the edge of the land, where nobody can be carried, and for three seconds they stood on the snow watching it come.
    /// </summary>
    [Fact]
    public void ThePlayerIsInTheHelicopter_AllTheWayIn()
    {
        GameSim sim = new(World, Start, 0f);
        int ours = Def.Helicopters.ToList().FindIndex(helicopter => helicopter.Id == Surface.Ours);
        sim.Step(PlayerCommand.Idle, 1f / 60f);
        Assert.True(Vector3.Distance(sim.Player.Position, Start) > 40f, $"It starts at {sim.Player.Position}.");
        for (int i = 0; i < 60 * 20 && sim.RopeIn == RopeInStage.Aboard; i++)
        {
            sim.Step(PlayerCommand.Idle, 1f / 60f);
            Assert.True(sim.RopeIn != RopeInStage.Aboard || Vector3.Distance(sim.Player.Position, sim.HelicopterAt(ours)) < 2.5f, $"After {i / 60f:0.0} s the player is at {sim.Player.Position} and it is at {sim.HelicopterAt(ours)}.");
        }

        Assert.Equal(RopeInStage.Sliding, sim.RopeIn);
        Vector3 door = sim.HelicopterPoint(ours, -Vector3.UnitX) - sim.HelicopterAt(ours);
        Assert.True(door.Z < -0.9f, $"Its door faces {door}, and the bunker is north.");
    }

    /// <summary>A guard who has come out anywhere on the snow can get to anywhere else on it: every six metres, there and back from the middle of the lake.</summary>
    [Fact]
    public void TheWholeFieldIsOneField()
    {
        List<string> wrong = [];
        Vector3 middle = new(75f, 0f, 48f);
        for (float x = 33f; x < 118f; x += 6f)
        {
            for (float z = 3f; z < 97f; z += 6f)
            {
                // Over the highest of the swells, and under the top of the rooms.
                int room = World.FindRoom(new Vector3(x, 3f, z));
                if (room < 0)
                {
                    wrong.Add($"no ground at {x}, {z}");
                    continue;
                }

                Vector3 at = new(x, World.Rooms[room].FloorAt(new Vector2(x, z)), z);
                if (!CanWalk(middle, at) || !CanWalk(at, middle))
                {
                    wrong.Add($"no way between the lake and {at:0.0} in {World.Rooms[room].Def.Id}: {CanWalk(middle, at)} there, {CanWalk(at, middle)} back");
                }
            }
        }

        Assert.True(wrong.Count == 0, string.Join("\n", wrong));
    }

    /// <summary>A way is found round so many things in one room and no more: with too many, bots and guards alike stood pressed against the ice.</summary>
    [Fact]
    public void NoRoomHasMoreInItThanAWayIsFoundRound() => Assert.All(World.Rooms, room =>
    {
        int solid = room.Props.Count(prop => !World.Props[prop].Def.Scenery);
        Assert.True(solid <= RoutePlanner.MaxBlockers, $"{room.Def.Id} has {solid} things in it");
    });

    /// <summary>And scenery, of which there is any amount, never takes the place of something solid: a way past a hole goes round it.</summary>
    [Fact]
    public void AWayPastAHole_GoesRoundIt()
    {
        RoutePlanner planner = new(World, new BodyShape(Figures.BodyRadius, GuardTuning.Default.Height, GuardTuning.Default.StepUp));
        foreach (Vector3 hole in Surface.HoleMiddles)
        {
            RoutePath path = new();
            Vector3 from = hole + new Vector3(4.6f, 0f, 0.4f), to = hole + new Vector3(-4.6f, 0f, 0.4f);
            Assert.True(planner.Plan(from, World.FindRoom(from + Vector3.UnitY * 0.3f), to, World.FindRoom(to + Vector3.UnitY * 0.3f), path));
            Vector2 at = new(from.X, from.Z);
            for (int i = 0; i < path.Count; i++)
            {
                Vector2 next = new(path.Point(i).X, path.Point(i).Z);
                for (float t = 0f; t <= 1f; t += 0.02f)
                {
                    Vector2 on = Vector2.Lerp(at, next, t) - new Vector2(hole.X, hole.Z);
                    Assert.True(MathF.Max(MathF.Abs(on.X), MathF.Abs(on.Y)) > 3.2f, $"through the hole at {hole}: {on}");
                }

                at = next;
            }
        }
    }

    /// <summary>Broken ice is a closed ring: from outside a hole, whichever way somebody walks at it, they never get in among the slabs (where a bot once stood for good).</summary>
    [Fact]
    public void NobodyWalksIntoAHole()
    {
        PropDef[] rings = [.. Solid.Where(prop => prop.Id.StartsWith("ice.", StringComparison.Ordinal))];
        Assert.All(rings, prop => Assert.Equal(0f, prop.YawDegrees));
        foreach (Vector3 hole in Surface.HoleMiddles)
        {
            PropDef[] own = [.. rings.Where(prop => Vector3.Distance((prop.Min + prop.Max) / 2f, hole) < 6f)];
            for (int degrees = 0; degrees < 360; degrees += 3)
            {
                Vector2 way = new(MathF.Cos(degrees * MathF.PI / 180f), MathF.Sin(degrees * MathF.PI / 180f)), middle = new(hole.X, hole.Z);
                Assert.True(Enumerable.Range(0, 60).Any(step => own.Any(prop => Off(prop, middle + way * (step * 0.1f)) == 0f)), $"a gap in the ice at {hole}, {degrees} degrees round");
            }

            // Too high to step on to.
            Assert.All(own, prop => Assert.True(prop.Max.Y > 0.9f));
        }
    }

    /// <summary>The ice breaks wherever a helicopter comes down on it: nothing may be standing there already, nor the hut be under it.</summary>
    [Fact]
    public void NothingStandsWhereTheIceGoes()
    {
        string[] wrong = [.. Solid.Where(prop => !prop.Id.StartsWith("ice.", StringComparison.Ordinal)).SelectMany(prop => Surface.HoleMiddles.Where(hole => Off(prop, new Vector2(hole.X, hole.Z)) < 4.7f).Select(hole => $"{prop.Id} is on the ice at {hole}"))];
        Assert.True(wrong.Length == 0, string.Join("\n", wrong));
    }

    /// <summary>A snowmobile goes round without going through anything, off the land, or over a hole that may have opened.</summary>
    [Fact]
    public void TheSnowmobilesHaveAClearWay()
    {
        List<string> wrong = [];
        foreach (SledDef sled in Def.Sleds)
        {
            foreach (Vector2 at in Along(sled))
            {
                Vector3 place = new(at.X, 3f, at.Y);
                if (World.FindRoom(place) < 0)
                {
                    wrong.Add($"{sled.Id} is off the land at {at}");
                    continue;
                }

                wrong.AddRange(Solid.Where(prop => !prop.Id.StartsWith("ice.", StringComparison.Ordinal) && Off(prop, at) < 1.1f).Select(prop => $"{sled.Id} goes through {prop.Id} at {at}"));
                wrong.AddRange(Surface.HoleMiddles.Where(hole => Vector2.Distance(at, new Vector2(hole.X, hole.Z)) < 4.7f).Select(hole => $"{sled.Id} goes over the hole at {hole}, at {at}"));
            }
        }

        Assert.True(wrong.Count == 0, string.Join("\n", wrong.Distinct()));
    }

    /// <summary>A mission on the hardest clearance with the player down and every relay out at once.</summary>
    private static GameSim AllRelaysOut()
    {
        GameSim sim = new(World, Start, 0f, difficulty: Difficulty.Find("covert"));
        Until(sim, () => sim.Seconds > 1.0 && !sim.RopingIn, 20f);
        for (int i = 0; i < Def.Devices.Count; i++)
        {
            sim.Devices.Status[i].Opened |= Surface.RelayDevices.Contains(Def.Devices[i].Id);
        }

        return sim;
    }

    private static void Until(GameSim sim, Func<bool> done, float seconds)
    {
        for (float t = 0f; t < seconds && !done(); t += 1f / 60f)
        {
            sim.Vitals.Heal(100f);
            sim.Step(PlayerCommand.Idle, 1f / 60f);
            sim.Events.Clear();
            sim.Messages.Clear();
        }
    }

    /// <summary>What each machine really drives, its way in and a whole round of it, kept clear of everything solid.</summary>
    [Fact]
    public void TheSnowmobilesDriveClearOfEverything()
    {
        GameSim sim = AllRelaysOut();
        HashSet<string> wrong = [];
        float[] driven = new float[Def.Sleds.Count];
        PropDef[] solid = [.. Solid.Where(prop => !prop.Id.StartsWith("ice.", StringComparison.Ordinal))];
        Until(sim, () =>
        {
            for (int i = 0; i < driven.Length; i++)
            {
                SledSeen sled = sim.SledAt(i);
                if (sled.Stage != SledStage.Running)
                {
                    continue;
                }

                driven[i] += sled.Speed / 60f;
                foreach (PropDef prop in solid)
                {
                    if (Off(prop, new Vector2(sled.At.X, sled.At.Z)) < 1f)
                    {
                        wrong.Add($"{Def.Sleds[i].Id} against {prop.Id} at {sled.At:0.0}");
                    }
                }
            }

            return false;
        }, 60f);
        Assert.True(wrong.Count == 0, string.Join("\n", wrong));
        Assert.All(driven, metres => Assert.True(metres > 200f, $"One went only {metres:0} m."));
    }

    /// <summary>Two after the first outpost and two more after the second, on every clearance.</summary>
    [Fact]
    public void SnowmobilesComeInPairs()
    {
        Assert.Equal(Surface.Machines, Def.Sleds.Count);
        Assert.Equal([1, 1, 2, 2], Def.Sleds.Select(sled => sled.AfterCount));
        Assert.All(Def.Sleds, sled => Assert.Equal("agent", sled.From));
    }

    /// <summary>
    /// Gavin: "Snowmobiules should try to close in on your as they sort of hang out in zones currently". Wherever the player stands on the
    /// snow, each comes by them again and again, and goes back to its round when they are indoors.
    /// </summary>
    [Theory]
    [InlineData(42f, 25f)]
    [InlineData(108f, 80f)]
    [InlineData(75f, 90f)]
    [InlineData(75f, 24f)]
    [InlineData(32f, 40f)]
    public void TheSnowmobilesComeAfterThePlayer(float x, float z)
    {
        GameSim sim = AllRelaysOut();
        Vector3 stand = new(x, World.Rooms[World.FindRoom(new Vector3(x, 3f, z))].FloorAt(new Vector2(x, z)) + 0.05f, z);
        int[] passes = new int[Def.Sleds.Count];
        bool[] near = new bool[passes.Length];
        float[] still = new float[passes.Length], stillest = new float[passes.Length];
        for (float t = 0f; t < 100f; t += 1f / 60f)
        {
            sim.Vitals.Heal(100f);
            sim.Player.Place(World, stand, 0f);
            sim.Step(PlayerCommand.Idle, 1f / 60f);
            sim.Events.Clear();
            sim.Messages.Clear();
            for (int i = 0; i < passes.Length; i++)
            {
                SledSeen sled = sim.SledAt(i);
                float metres = Vector2.Distance(new Vector2(sled.At.X, sled.At.Z), new Vector2(x, z));
                bool by = sled.Stage == SledStage.Running && metres < 9f;
                passes[i] += by && !near[i] ? 1 : 0;
                near[i] = by || (near[i] && metres < 11f);
                still[i] = sled.Stage == SledStage.Running && sled.Speed < 1f ? still[i] + 1f / 60f : 0f;
                stillest[i] = MathF.Max(stillest[i], still[i]);

                // Nor does it go along with its nose in the face of an outpost or a cliff.
                Vector3 nose = sled.At + new Vector3(-MathF.Sin(sled.Yaw), 0f, -MathF.Cos(sled.Yaw)) * 0.9f;
                Assert.True(sled.Stage != SledStage.Running || (World.FindRoom(nose with { Y = 3f }) is >= 0 and int room && World.Rooms[room].Def.OpenSky), $"{Def.Sleds[i].Id} has its nose in something at {sled.At:0.0}.");
            }
        }

        string all = $"Passes: {string.Join(", ", passes)}; still for {string.Join(", ", stillest.Select(seconds => $"{seconds:0.0}"))} s";
        Assert.All(passes, count => Assert.True(count >= 4, all));
        Assert.All(stillest, seconds => Assert.True(seconds < 0.5f, all));
    }

    /// <summary>Gavin's line about Haven begins for anybody who crosses the gallery, by the straightest way from its door to the relay's, and not only at the window.</summary>
    [Fact]
    public void NobodyCrossesTheGallery_WithoutHearingOfHaven()
    {
        Vector2 from = new(138.4f, 50f), to = new(143.9f, 57.8f);
        float[] box = Surface.RunwayInView;
        Assert.Contains(Enumerable.Range(0, 100).Select(i => Vector2.Lerp(from, to, i / 100f)), at => at.X > box[0] + 0.5f && at.X < box[2] && at.Y > box[1] && at.Y < box[3]);
    }

    /// <summary>However fast the relays go out, the helicopters come and fight one at a time, and each goes through ice of its own.</summary>
    [Fact]
    public void WithEveryRelayOutAtOnce_TheHelicoptersTakeTurns()
    {
        GameSim sim = AllRelaysOut();
        List<Vector3> holes = [];
        foreach (string id in (string[])[Surface.FirstHeli, Surface.SecondHeli, Surface.ThirdHeli])
        {
            int index = Def.Helicopters.ToList().FindIndex(helicopter => helicopter.Id == id);
            Until(sim, () => sim.HelicopterDoing(index) == HelicopterStage.Attacking, 60f);
            Assert.Equal(1, Enumerable.Range(0, Def.Helicopters.Count).Count(i => sim.HelicopterDoing(i) == HelicopterStage.Attacking));
            Assert.Equal(HelicopterStage.Attacking, sim.HelicopterDoing(index));
            Vector3 tank = sim.HelicopterPoint(index, GameSim.TankPlace), from = sim.HelicopterPoint(index, GameSim.TankPlace + new Vector3(6f, 0f, 0f));
            float reach = 20f;
            Assert.True(sim.StrikeHelicopter(from, Vector3.Normalize(tank - from), 2f * Surface.TankHealth, ref reach));
            Until(sim, () => sim.HelicopterDoing(index) == HelicopterStage.Down, 20f);
            Assert.Equal(HelicopterStage.Down, sim.HelicopterDoing(index));
            holes.Add(sim.HelicopterCrash(index));
        }

        Assert.Equal(3, holes.Distinct().Count());
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("stand"));
    }

    private static void PutOut(GameSim sim, int relay) => sim.Devices.Status[Def.Devices.ToList().FindIndex(device => device.Id == Surface.RelayDevices[relay])].Opened = true;

    private static int Prop(string id) => Def.Props.ToList().FindIndex(prop => prop.Id == id);

    /// <summary>
    /// Gavin's silos: shut after one relay, whichever it is; at the second all three part, over the gantry and under it, and only then does a
    /// missile come up in each, to a notice on the loudspeakers and what Hask says to that.
    /// </summary>
    [Theory]
    [InlineData(0, 1)]
    [InlineData(2, 0)]
    [InlineData(1, 2)]
    public void TheSecondRelay_OpensEverySilo_AndUpComeTheMissiles(int first, int second)
    {
        GameSim sim = new(World, Start, 0f, difficulty: Difficulty.Find("covert"));
        Until(sim, () => sim.Seconds > 1.0 && !sim.RopingIn, 20f);
        string[] shafts = [.. ((string[])[Surface.OneRelay, Surface.TwoRelay, Surface.ThreeRelay]).Select(Surface.ShaftOf)];
        int[] leaves = [.. shafts.SelectMany(shaft => (int[])[Prop($"silo.leaf.w.{shaft}.down"), Prop($"silo.leaf.w.{shaft}.up"), Prop($"silo.leaf.e.{shaft}.down"), Prop($"silo.leaf.e.{shaft}.up")])];
        int[] rising = [.. shafts.Select(shaft => Prop($"silo.rising.{shaft}.1.90"))], risen = [.. shafts.Select(shaft => Prop($"silo.risen.{shaft}.1.90"))];
        Assert.DoesNotContain(-1, leaves.Concat(rising).Concat(risen));

        PutOut(sim, first);
        Until(sim, () => false, 12f);
        Assert.All(leaves.Concat(rising), prop => Assert.Equal(Vector3.Zero, sim.State.PropShift[prop]));
        Assert.All(risen, prop => Assert.True(sim.State.PropGone[prop]));

        PutOut(sim, second);
        List<string> said = [];
        float stepped = 0f;
        for (; stepped < 45f; stepped += 1f / 60f)
        {
            sim.Vitals.Heal(100f);
            sim.Step(PlayerCommand.Idle, 1f / 60f);
            said.AddRange(sim.Messages.Where(line => line.StartsWith(Mission.RadioPrefix, StringComparison.Ordinal) || line.StartsWith(Mission.SpeakerPrefix, StringComparison.Ordinal)));
            sim.Events.Clear();
            sim.Messages.Clear();
            if (rising.Any(prop => sim.State.PropShift[prop].Y > 0f))
            {
                // Nothing comes up through a door that is still shut.
                Assert.All(leaves, prop => Assert.Equal(Surface.SiloIn, MathF.Abs(sim.State.PropShift[prop].X), 0.01f));
            }
        }

        Assert.All(risen, prop => Assert.False(sim.State.PropGone[prop]));
        Assert.All(rising, prop => Assert.True(sim.State.PropGone[prop]));
        for (int i = 0; i < shafts.Length; i++)
        {
            Assert.Equal(Surface.Silos[i].Y + Surface.MissileShows, Def.Props[risen[i]].Max.Y, 0.01f);
        }

        int notice = said.FindIndex(line => line.StartsWith(Mission.SpeakerPrefix + "LAUNCH SILOS OPEN", StringComparison.Ordinal)), hask = said.FindIndex(line => line.Contains("DISARM THESE MISSILES", StringComparison.Ordinal));
        Assert.True(notice >= 0 && hask == notice + 1, string.Join("\n", said));
    }

    /// <summary>The missile is under shut doors until then: its tip starts below them, and its shaft is as wide as it needs.</summary>
    [Fact]
    public void AMissileWaitsUnderShutDoors()
    {
        foreach ((string relay, int i) in ((string, int)[])[(Surface.OneRelay, 0), (Surface.TwoRelay, 1), (Surface.ThreeRelay, 2)])
        {
            string shaft = Surface.ShaftOf(relay);
            float under = Def.Props[Prop($"silo.leaf.w.{shaft}.down")].Min.Y;
            Assert.All(Def.Props.Where(prop => prop.Id.StartsWith("silo.rising." + shaft, StringComparison.Ordinal)), prop => Assert.True(prop.Max.Y < under));

            // The gantry goes all the way round it, and nobody can step off it.
            Vector3 at = Surface.Silos[i];
            const float round = (Surface.SiloIn + Surface.SiloOut) / 2f - 0.3f;
            Vector3[] sides = [at + new Vector3(0f, 0f, -round), at + new Vector3(round, 0f, 0f), at + new Vector3(0f, 0f, round), at + new Vector3(-round, 0f, 0f)];
            for (int side = 0; side < sides.Length; side++)
            {
                Assert.True(CanWalk(sides[side], sides[(side + 1) % 4]), $"{relay}: no way round from side {side}");
                Assert.False(CanWalk(sides[side], at), $"{relay}: a way into the shaft from side {side}");
            }
        }
    }

    private static IEnumerable<PropDef> Solid => Def.Props.Where(prop => !prop.Scenery);

    /// <summary>How far a point in plan is from a thing, turned as it is: 0 inside it.</summary>
    private static float Off(PropDef prop, Vector2 at)
    {
        Vector2 middle = new((prop.Min.X + prop.Max.X) / 2f, (prop.Min.Z + prop.Max.Z) / 2f), half = new((prop.Max.X - prop.Min.X) / 2f, (prop.Max.Z - prop.Min.Z) / 2f), from = at - middle;
        float turn = prop.YawDegrees * MathF.PI / 180f, sin = MathF.Sin(turn), cos = MathF.Cos(turn);
        Vector2 local = new(MathF.Abs(from.X * cos - from.Y * sin), MathF.Abs(from.X * sin + from.Y * cos));
        return Vector2.Max(local - half, Vector2.Zero).Length();
    }

    /// <summary>The curve the sim drives, near enough: a smooth line through the points.</summary>
    private static IEnumerable<Vector2> Along(SledDef sled)
    {
        Vector2[] way = sled.Way, enters = sled.Enters;
        for (int i = 0; i < enters.Length - 1; i++)
        {
            for (int step = 0; step < 20; step++)
            {
                yield return Vector2.Lerp(enters[i], enters[i + 1], step / 20f);
            }
        }

        for (int i = 0; i < way.Length; i++)
        {
            Vector2 a = way[(i + way.Length - 1) % way.Length], b = way[i], c = way[(i + 1) % way.Length], d = way[(i + 2) % way.Length];
            for (int step = 0; step < 24; step++)
            {
                float t = step / 24f;
                yield return 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t);
            }
        }
    }
}
