using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>
/// LAIR's own rules, one test each: the lava, the works car, the ride and what is said on it, the duel
/// and the choice at the end of it, the Tie Clip, the technicians.
/// </summary>
public sealed class LairRuleTests(ITestOutputHelper output)
{
    private const float East = -MathF.PI / 2f;

    /// <summary>From inside the dining room's door, down the north side of the table, to the lift.</summary>
    internal static readonly (float X, float Z)[] ToTheLift = [(260f, 5.6f), (270f, 5.4f), (279.6f, 5.4f), (281.6f, 8f), (286.4f, 8f)];

    private static GameSim At(Level level, float x, float z, string clearance = "agent", float yaw = East, float y = Lair.FloorY)
    {
        GameSim sim = LairTests.Quiet(level, clearance, new Vector3(x, y, z), yaw);
        new LairRun(sim).SendSoldiersAway();
        return sim;
    }

    /// <summary>Steps into the car from the platform and rides it across. Returns once it has arrived.</summary>
    internal static void RideAcross(GameSim sim, LairRun run)
    {
        run.Walk((239f, 9f), (244.8f, 9f));
        run.Wait(8f, () => sim.Ride == RideStage.Riding);
        Assert.Equal(RideStage.Riding, sim.Ride);
        run.Wait(Lair.RideSeconds + 2f, () => sim.Ride == RideStage.Arrived);
        Assert.Equal(RideStage.Arrived, sim.Ride);
    }

    [Fact]
    public void Lava_KillsWhoeverStepsOffASlab_AndIsRailedOffEverywhereElse()
    {
        Level level = LairTests.Build();

        // From the ledge the channel is behind a rail: there is no walking into it.
        GameSim ledge = At(level, 14f, 7.4f);
        Assert.False(new LairRun(ledge).Try(14f, 10f, 3f));
        Assert.False(ledge.PlayerDead);
        Assert.Equal(Lair.TubeWest, new LairRun(ledge).Room);

        // On a slab there is none. One step off the side and that is that.
        GameSim sim = At(level, 22.3f, 10f);
        LairRun run = new(sim);
        Assert.Equal(Lair.SlabWest, run.Room);
        run.Try(19.5f, 10f, 3f);
        run.Wait(2f, () => sim.PlayerDead);
        Assert.True(sim.PlayerDead, $"Stepped off the slab and lived, at {sim.Player.Position} in {run.Room}.");
        Assert.Equal(1, sim.DeadlyFloorDeaths);
        Assert.Contains(Lair.LavaDeath, sim.Messages);
        Assert.Equal(DeathCauses.Lava, sim.CauseOfDeath);
        Assert.Equal(MissionOutcome.Dead, sim.Mission.Outcome);

        // It is no respecter of persons: one of theirs dropped in it dies too, and it is nobody's kill.
        GameSim other = LairTests.Quiet(level);
        int figure = LairRun.Figure(level, "tube.a.1"), lava = level.RoomIndex(Lair.LavaRooms[0]);
        other.Figures.Place(figure, new Vector3(12f, Lair.LavaY, 10f), 0f, lava);
        LairTests.Run(other, 0.2f);
        Assert.False(other.Figures.States[figure].IsAlive);
        Assert.Equal(1, other.DeadlyFloorDeaths);
        Assert.Equal(0, other.Mission.Stats.Kills);
    }

    [Fact]
    public void TheWorksCar_RunsOnItsClock_StandsAtEachPlatform_AndComesEveryFortySeconds()
    {
        LevelDef def = Lair.Build();
        RailCarDef car = def.RailCar!;
        Assert.Equal(40f, car.PeriodSeconds);
        Assert.True(car.PassSeconds < car.PeriodSeconds, $"A pass takes {car.PassSeconds:0.0} s, longer than the {car.PeriodSeconds:0} s between passes.");

        // Before the first pass, and between passes, it is nowhere.
        Assert.False(car.At(Lair.CarFirstSeconds - 0.1).Present);
        Assert.False(car.At(Lair.CarFirstSeconds + car.PassSeconds + 0.5).Present);

        // The first pass runs east and stands at each platform in turn; the second runs back west.
        float toFirst = (Lair.CarStops[0] - car.FromX) / car.Speed;
        Assert.Equal((true, -1, 1), (car.At(Lair.CarFirstSeconds + 1.0).Present, car.At(Lair.CarFirstSeconds + 1.0).Stop, car.At(Lair.CarFirstSeconds + 1.0).Way));
        (bool present, float x, int stop, int _, int pass) = car.At(Lair.CarFirstSeconds + toFirst + 1.0);
        Assert.Equal((true, Lair.CarStops[0], 0, 0), (present, x, stop, pass));
        Assert.Equal(-1, car.At(Lair.CarFirstSeconds + toFirst + car.StopSeconds + 0.2).Stop);
        (bool again, float _, int _, int way, int second) = car.At(Lair.CarFirstSeconds + car.PeriodSeconds + 1.0);
        Assert.Equal((true, -1, 1), (again, way, second));

        // Every stop is stood at once a pass, and the car never jumps: sampled every sixtieth of a second for two passes.
        HashSet<int> stood = [];
        float lastX = float.NaN;
        for (double t = Lair.CarFirstSeconds; t < Lair.CarFirstSeconds + car.PeriodSeconds * 2f; t += 1.0 / 60.0)
        {
            (bool on, float at, int standing, int _, int which) = car.At(t);
            if (!on)
            {
                lastX = float.NaN;
                continue;
            }

            Assert.True(float.IsNaN(lastX) || MathF.Abs(at - lastX) <= car.Speed / 60f + 0.01f, $"The car jumped from {lastX} to {at} at {t:0.00} s.");
            lastX = at;
            if (standing >= 0)
            {
                stood.Add(which * 10 + standing);
            }
        }

        Assert.Equal(6, stood.Count);
    }

    [Fact]
    public void TheWorksCar_KillsOnTheRail_SparesTheLedge_AndIsCoverWhileItStands()
    {
        Level level = LairTests.Build();
        RailCarDef car = level.Def.RailCar!;

        // On the bed in the tubes' bare length, where there is no ledge to step to: warned, then struck.
        GameSim sim = At(level, 37f, 1.5f, y: Lair.RailY);
        LairTests.Run(sim, 30f, () => sim.PlayerDead);
        Assert.True(sim.PlayerDead);
        Assert.Equal(1, sim.RailCarStruck);
        Assert.Contains(Lair.CarComing, sim.Messages);
        Assert.Contains(Lair.CarStruck, sim.Messages);
        Assert.Equal(DeathCauses.WorksCar, sim.CauseOfDeath);
        Assert.True(sim.Messages.IndexOf(Lair.CarComing) < sim.Messages.IndexOf(Lair.CarStruck));
        double reaches = Lair.CarFirstSeconds + (37f - car.FromX - car.Length / 2f) / car.Speed;
        Assert.InRange(sim.Seconds, reaches - 0.3, reaches + 0.3);

        // It was heard and counted in first (R34): a horn as it came onto the line, and at the top of
        // the screen "WORKS CAR" and the seconds until it reached them.
        Assert.Contains(sim.Events, simEvent => simEvent.Kind == SimEventKind.RailCarHorn);
        GameSim counted = At(level, 37f, 1.5f, y: Lair.RailY);
        LairTests.Run(counted, Lair.CarFirstSeconds - 2f);
        Assert.Equal(Lair.CarDue, counted.Waiting?.Label);
        Assert.InRange(counted.Waiting!.Value.Seconds, (float)(reaches - Lair.CarFirstSeconds) + 1.4f, (float)(reaches - Lair.CarFirstSeconds) + 2.4f);

        // On the ledge beside it, a whole pass goes by and nothing happens; the line of text is not for
        // them, but the count is, while it is coming: they are beside the rail.
        GameSim safe = At(level, 25f, 3.6f);
        bool countedIn = false;
        for (int i = 0; i < (Lair.CarFirstSeconds + car.PassSeconds + 2f) * 60f; i++)
        {
            safe.Step(PlayerCommand.Idle, LairTests.Step);
            countedIn |= safe.Waiting?.Label == Lair.CarDue;
        }

        Assert.False(safe.PlayerDead);
        Assert.Equal(0, safe.RailCarStruck);
        Assert.DoesNotContain(Lair.CarComing, safe.Messages);
        Assert.True(countedIn, "Stood beside the rail, nothing counted the car in.");
        Assert.Null(At(level, 30.4f, 16.4f).Waiting);

        // Stood at the tubes' platform it is as solid as a wall: someone on the bed beyond its end
        // cannot be seen from down the ledge. When it has gone, they can.
        int stopped = LairRun.Prop(level, "car.stood.1"), ghost = LairRun.Prop(level, "car.moving.tubes");
        Vector3 downTheLedge = new(50f, 1.2f, 5f), behindTheCar = new(Lair.CarStops[0] + Lair.CarLength / 2f + 1.4f, 1.2f, 1.5f);
        float arrives = Lair.CarFirstSeconds + (Lair.CarStops[0] - car.FromX) / car.Speed;
        LairTests.Run(safe, 0f);
        GameSim watch = At(level, 25f, 3.6f);
        LairTests.Run(watch, arrives - 1f);
        Assert.True(watch.State.PropGone[stopped]);
        Assert.False(watch.State.PropGone[ghost]);
        Assert.True(watch.RailCarPresent && watch.RailCarStop < 0);
        LairTests.Run(watch, 2f);
        Assert.Equal(0, watch.RailCarStop);
        Assert.False(watch.State.PropGone[stopped]);
        Assert.True(watch.State.PropGone[ghost]);
        Assert.False(level.HasLineOfSight(watch.State, downTheLedge, behindTheCar));

        // "Cover while it stands at a platform" (R34): there is a far platform across the rail at each
        // stop, with one of theirs on it, and the standing car is between it and the platform: neither
        // can see the other past it, for eight seconds. Its brakes were heard as it pulled up.
        Vector3 onThePlatform = new(Lair.CarStops[0], 1.4f, 5.5f), onTheFarOne = new(Lair.CarStops[0] + 2.6f, 1.4f, Lair.RailZ0 - 2.1f);
        Assert.False(level.HasLineOfSight(watch.State, onThePlatform, onTheFarOne));
        Assert.False(level.HasLineOfSight(watch.State, onThePlatform + Vector3.UnitX * 2f, onTheFarOne - Vector3.UnitX * 4f));
        Assert.Contains(watch.Events, simEvent => simEvent.Kind == SimEventKind.RailCarStopped && simEvent.Subject == 0);
        Assert.Equal(8f, car.StopSeconds);
        Assert.Equal(3, Lair.FarPlatforms.Count(far => level.Def.Figures.Count(figure => figure.Room == far && figure.Guard is not null) == 1));
        LairTests.Run(watch, car.StopSeconds + 1f);
        Assert.True(watch.State.PropGone[stopped]);
        Assert.True(level.HasLineOfSight(watch.State, downTheLedge, behindTheCar));
        Assert.True(level.HasLineOfSight(watch.State, onThePlatform, onTheFarOne));

        // The shutter at the end of the stretch is up while the car goes through it, and down otherwise.
        int shutter = LairRun.Prop(level, Lair.RailTubes + ".shutter.e");
        GameSim gate = At(level, 25f, 3.6f);
        LairTests.Run(gate, arrives + car.StopSeconds + (Lair.BlueX - Lair.CarStops[0]) / car.Speed);
        Assert.True(gate.State.PropGone[shutter], "The car is going out by a shut shutter.");
        LairTests.Run(gate, 3f);
        Assert.False(gate.State.PropGone[shutter]);

        // The moving car is drawn where the sim has it.
        LairTests.Run(watch, 0.5f, () => !watch.State.PropGone[LairRun.Prop(level, "car.moving.works")]);
        int works = LairRun.Prop(level, "car.moving.works");
        PropDef drawn = level.Props[works].Def;
        Assert.Equal(watch.RailCarX, (drawn.Min.X + drawn.Max.X) / 2f + watch.State.PropShift[works].X, 2);
    }

    [Fact]
    public void TheRide_CrossesTheCrater_CorvaneMakesHisOffer_AndNobodyFollows()
    {
        Level level = LairTests.Build();
        GameSim sim = LairTests.Quiet(level, "agent", new Vector3(236f, Lair.FloorY, 9f));
        LairRun run = new(sim);
        int speaker = LairRun.Figure(level, Lair.CorvaneRiding), duellist = LairRun.Figure(level, Lair.Corvane);
        LairTests.Run(sim, 0.2f);
        Assert.Equal(RideStage.Waiting, sim.Ride);
        Assert.True(sim.Figures.States[speaker].Absent && sim.Figures.States[duellist].Absent);
        Assert.Equal(0f, sim.State.Speed);
        Assert.Equal(0.0, sim.State.LandTravelled);

        // The door ahead is shut until the car has crossed.
        run.Walk((239f, 9f), (244.8f, 9f));
        Assert.False(run.Try(251f, 9f, 2f));
        run.Walk((244.8f, 9f));
        run.Wait(8f, () => sim.Ride == RideStage.Riding);
        Assert.Equal(RideStage.Riding, sim.Ride);
        Assert.Contains(Lair.RideStarts, sim.Messages);

        // Nobody follows: everyone on duty behind is out of it.
        Assert.All(sim.Guards.All.Where(guard => guard.Id != Lair.Corvane), guard => Assert.True(guard.Mind is GuardMind.Down or GuardMind.Reserve, guard.Id));

        // He is alongside a few seconds out, and the land is going by.
        run.Wait(8f);
        Assert.False(sim.Figures.States[speaker].Absent);
        Assert.Equal(1f, sim.State.Speed);
        Assert.False(run.Try(238f, 9f, 1.5f));
        Assert.Equal(Lair.RideCar, run.Room);

        run.Wait(Lair.RideSeconds, () => sim.Ride == RideStage.Arrived);
        Assert.Equal(RideStage.Arrived, sim.Ride);
        Assert.InRange(sim.RideSeconds, Lair.RideSeconds - 0.1f, Lair.RideSeconds + 0.1f);
        Assert.Equal(-Lair.CraterMetres, sim.State.LandTravelled, 0);
        Assert.Equal(0f, sim.State.Speed);
        Assert.True(sim.RideOfferHeard && !sim.RideShotFired);
        Assert.Equal([.. Lair.Offer.Select(line => line.Text)], sim.Guards.Spoken.Where(line => line.Story).Select(line => line.Text).ToArray());
        Assert.Contains(Lair.RideEnds, sim.Messages);

        // (R36, Gavin: "he just vanishes at the end". He used to be gone from his car here, and another
        // figure there on a gallery. He is one man now, and still in the world. How he walks in is
        // LairRoundsTests', since nobody walks in this one.)
        Assert.Equal(speaker, duellist);
        Assert.False(sim.Figures.States[speaker].Absent);

        // The rock at the far side stands ahead of it, in the gap before the landing. (R36: a face of its
        // own; the one the car left used to come round to be it.)
        PassingDef passing = level.Def.Passing!;
        PropDef rock = level.Props[LairRun.Prop(level, "crater.rock.north.ahead")].Def;
        Assert.InRange(passing.Where(rock.Min.X, sim.State.LandTravelled), 249.02f, 249.3f);

        // The way to him is open.
        run.Wait(0.2f);
        Assert.False(sim.Figures.States[duellist].Absent);
        Assert.False(sim.DuelBegun);
        run.Walk((252.6f, 9f));
        Assert.Equal(Lair.RideArrive, run.Room);
        Assert.Equal(100f, sim.Vitals.Health);
    }

    [Fact]
    public void AShotOnTheRide_IsAnAnswer_TheOfferIsNeverFinished_AndHisGlassStopsTheRound()
    {
        Level level = LairTests.Build();
        GameSim sim = LairTests.Quiet(level, "agent", new Vector3(236f, Lair.FloorY, 9f));
        LairRun run = new(sim);
        int speaker = LairRun.Figure(level, Lair.CorvaneRiding);
        run.Walk((239f, 9f), (244.8f, 9.6f));
        run.Wait(8f, () => sim.Ride == RideStage.Riding);
        run.Wait(8f);
        run.Take(Arsenal.Krieg.Id);
        Vector3 chest = sim.Figures.States[speaker].Position + Vector3.UnitY * 1.35f;
        run.FireAt(() => chest, 4, () => false);
        run.Wait(Lair.RideSeconds, () => sim.Ride == RideStage.Arrived);

        Assert.True(sim.RideShotFired);
        Assert.False(sim.RideOfferHeard);
        Assert.Equal([Lair.Offer[0].Text, Lair.OfferShot], sim.Guards.Spoken.Where(line => line.Story).Select(line => line.Text).ToArray());

        // (R36: he is the duellist from the moment his car comes in, so what he can take is the fight's.)
        Assert.False(sim.Guards.DuellistHurt);
        Assert.Equal(Figures.FullHealth * sim.Guards.Tuning.HealthScale * Lair.CorvaneHealthScale, sim.Guards.DuellistLeft, 1);
        Assert.True(sim.Figures.States[speaker].IsAlive);
        Assert.True(sim.Mission.Stats.Shots >= 4);
        Assert.Equal(0, sim.Mission.Stats.Hits);
    }

    [Fact]
    public void TheDuel_HeTakesThreeGuardsWorth_AHeadShotIsNotTheEnd_AndBeatenHeYields()
    {
        Level level = LairTests.Build();
        GameSim sim = LairTests.Quiet(level, "agent", new Vector3(236f, Lair.FloorY, 9f));
        LairRun run = new(sim);

        // (R36: his house guard are not in this one: the rounds are LairRoundsTests'. He comes out the
        // sooner for there being nobody to deal with. He walks in from his car, and is let get there.)
        run.SendSoldiersAway();
        sim.Guards.Frozen = false;
        RideAcross(sim, run);
        run.Wait(8f);
        int guard = LairRun.Guard(sim, Lair.Corvane), figure = sim.Guards.All[guard].Figure;
        FigureState body = sim.Figures.States[figure];
        float full = Figures.FullHealth * sim.Guards.Tuning.HealthScale * Lair.CorvaneHealthScale;
        Assert.Equal(full, sim.Guards.DuellistLeft, 1);
        Assert.Equal(3f, Lair.CorvaneHealthScale);
        Assert.True(body.HeadProof);

        // (R36: on his feet, not held in reserve: he walked in.)
        Assert.Equal(GuardMind.Post, sim.Guards.All[guard].Mind);

        // It begins when you step into the room.
        run.Walk((252.6f, 9f), (257.4f, 9f));
        run.Wait(0.2f);
        Assert.True(sim.DuelBegun);
        Assert.Equal(GuardMind.Spotted, sim.Guards.All[guard].Mind);
        Assert.Contains(sim.Guards.Spoken, line => line.Story && line.Text == Lair.DuelBegins);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("corvane"));

        // A round in the head hurts him four times over, and no more: it is not the end of him.
        // (R36: he can be hurt only once he has come out, and a round of the fight costs him a third and
        // no more; so the head shot is a light one, to be seen whole.)
        run.Wait(30f, () => sim.DuelStage == DuelStage.Out);
        Assert.Equal(DuelStage.Out, sim.DuelStage);
        FigureHit head = sim.Figures.ApplyHit(figure, new BodyHit(BodyPart.Head, 5f, Vector3.Zero, Vector3.UnitZ), 15f, Vector3.UnitX, body.Position + Vector3.UnitY * 1.6f, sim.Seconds, sim.Events);
        Assert.Equal((60f, false), (head.Damage, head.WentDown));
        Assert.Equal(full - 60f, sim.Guards.DuellistLeft, 1);
        run.Wait(0.1f);
        Assert.False(sim.DuelBeaten);

        // "Always moving, never in the open" (R34). Over a minute of him out (R36: he now goes back
        // between spells, and that time is not counted), with someone stood on the floor inside
        // the door: he shows himself a dozen times or so at several places on both sides, never long at
        // one, and fires from them. Between places he is in no open room, and the player on the floor
        // cannot see his chest: he goes along the backs of the galleries and the aisles, and round
        // behind the lift by the servants' passage.
        sim.Vitals.AddArmour(1000f);
        HashSet<int> places = [];
        HashSet<string> through = [];
        DuelDef duel = level.Def.Mission!.Duel!;
        float stoodLongest = 0f, stood = 0f, hiddenSeconds = 0f, seenHidden = 0f;
        int shows = 0;
        bool wasStood = false, atIt = false;
        for (int i = 0, out60 = 0; out60 < 60 * 60 && i < 60 * 240; i++)
        {
            sim.Step(PlayerCommand.Idle, LairTests.Step);
            sim.Vitals.Heal(100f);
            // (Each time out is counted from when he reaches his first place: until then he is still
            // coming up from the passage, which he never had to do before R36.)
            atIt = sim.DuelStage == DuelStage.Out && (atIt || !sim.Guards.DuellistMoving);
            if (!atIt)
            {
                (wasStood, stood) = (false, 0f);
                continue;
            }

            out60++;
            bool stands = !sim.Guards.DuellistMoving;
            stood = stands ? stood + LairTests.Step : 0f;
            stoodLongest = MathF.Max(stoodLongest, stood);
            shows += stands && !wasStood ? 1 : 0;
            wasStood = stands;
            if (stands && sim.Guards.DuellistPlace >= 0)
            {
                places.Add(sim.Guards.DuellistPlace);
            }

            if (sim.Guards.DuellistHidden)
            {
                string room = level.Rooms[body.Room].Def.Id;
                through.Add(room.StartsWith("backstair", StringComparison.Ordinal) ? "backstair" : room.StartsWith("gallery", StringComparison.Ordinal) ? "gallery" : room);
                Assert.False(duel.Open.Contains(room), $"Between places he was in {room}, at {body.Position}, bound for {sim.Guards.DuellistPlace}, spell {sim.DuelSpells}.");
                hiddenSeconds += LairTests.Step;
                seenHidden += level.HasLineOfSight(sim.State, sim.Player.Eye, body.Position + Vector3.UnitY * 1.2f, sim.Player.Room) ? LairTests.Step : 0f;
            }
        }

        int fired = sim.Events.Count(simEvent => simEvent.Kind == SimEventKind.GuardFired);
        output.WriteLine($"Showed himself {shows} times at {places.Count} places in a minute ({string.Join(" ", places.Select(place => Lair.CorvaneCovers[place]))}), never longer than {stoodLongest:0.0} s, and fired {fired} rounds. "
            + $"Out of sight {hiddenSeconds:0} s of it, going by {string.Join(", ", through)}; in the player's view for {seenHidden:0.0} s of that.");
        Assert.True(shows >= 6, $"He showed himself {shows} times in a minute.");
        Assert.True(places.Count >= 3, $"He stood at {places.Count} places in a minute.");
        Assert.True(stoodLongest <= duel.StandMaxSeconds + sim.Guards.Tuning.ReactionSeconds * duel.StandPerReaction + 0.6f, $"He stood {stoodLongest:0.0} s at one place.");
        Assert.True(fired >= 10, $"He fired {fired} rounds in a minute.");
        // (He is glimpsed through an arch as he goes along the aisle behind it: a second or two in a minute.)
        Assert.True(seenHidden <= 3f, $"Between places he was in plain view for {seenHidden:0.0} s.");
        Assert.Contains(Lair.ServiceBack, through);
        Assert.All(Lair.CorvaneCovers, cover => Assert.DoesNotContain(level.FindPad(cover)!.Room, duel.Open));

        // The last of what he can take: he is beaten, not dead. The gun falls, and the lift lets go.
        // (R36: the last of the last round. The two before it cannot beat him, whatever is put into him.)
        LoseRounds(sim, run, figure, downTo: duel.Rounds.Length);
        sim.Figures.Hurt(figure, sim.Guards.DuellistLeft - 1f, sim.Seconds, sim.Events);
        run.Wait(0.1f);
        Assert.False(sim.DuelBeaten);
        sim.Figures.Hurt(figure, 5f, sim.Seconds, sim.Events);
        run.Wait(0.1f);
        Assert.True(sim.DuelBeaten);
        Assert.True(body.IsAlive && !body.IsDown);
        Assert.True(sim.DuelSpared);
        Assert.False(sim.Guards.All[guard].Armed);
        Assert.False(body.HeadProof);

        // Beaten out of sight, he comes out to his cover to be seen; and there he straightens his cuffs.
        // (The test may have beaten him half-way round the back, which no round could: so it may be a walk.)
        run.Wait(45f, () => sim.Guards.All[guard].Stance == Guards.Cuffs);
        Assert.Equal(Guards.Cuffs, sim.Guards.All[guard].Stance);
        Assert.True(Vector3.Distance(body.Position, level.FindPad(Lair.CorvaneCovers[sim.Guards.DuellistPlace])!.Position) < 0.6f, $"Beaten, he stands at {body.Position}, which is not his cover.");
        Assert.False(sim.Guards.Hunting);
        Assert.Contains(sim.Guards.Spoken, line => line.Story && line.Text == Lair.DuelBeaten);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("corvane"));
        Assert.Equal(1, sim.DoorsLetGo);
        Assert.Contains(Lair.LiftOpens, sim.Messages);
        Assert.Equal(MissionOutcome.Playing, sim.Mission.Outcome);
    }

    /// <summary>Has Corvane lose each round of the duel up to the one given, and waits until he is out to fight in that one.</summary>
    internal static void LoseRounds(GameSim sim, LairRun run, int figure, int downTo)
    {
        for (int step = 0; step < 60 * 300 && !(sim.DuelRound == downTo && sim.DuelStage == DuelStage.Out); step++)
        {
            if (sim.DuelStage == DuelStage.Out)
            {
                sim.Figures.Hurt(figure, 1000f, sim.Seconds, sim.Events);
            }

            run.Wait(LairTests.Step);
            sim.Vitals.Heal(100f);
            Assert.False(sim.DuelBeaten);
        }

        Assert.Equal((downTo, DuelStage.Out), (sim.DuelRound, sim.DuelStage));
    }

    /// <summary>Rides across, walks in, and wears Corvane down to the point he yields. His house guard are not there (LairRoundsTests has them).</summary>
    private static (GameSim Sim, LairRun Run, int Guard) Beaten(Level level)
    {
        GameSim sim = LairTests.Quiet(level, "agent", new Vector3(236f, Lair.FloorY, 9f));
        LairRun run = new(sim);

        // (Started on the platform, so the red door is taken as opened with its card.)
        sim.Devices.Status[LairRun.Device(level, Lair.RedReader)].Opened = true;
        run.SendSoldiersAway();
        sim.Guards.Frozen = false;
        RideAcross(sim, run);
        run.Wait(8f);
        sim.Vitals.AddArmour(1000f);
        run.Walk((252.6f, 9f), (258.6f, 9f));
        run.Wait(0.2f);
        int guard = LairRun.Guard(sim, Lair.Corvane);
        FigureState body = sim.Guards.BodyOf(guard);

        // Two rounds lost (R36), and then he is worn down at a moment when he is stood somewhere in plain
        // view, so what follows can be seen.
        LoseRounds(sim, run, sim.Guards.All[guard].Figure, level.Def.Mission!.Duel!.Rounds.Length);
        bool InView() => !sim.Guards.DuellistMoving && level.HasLineOfSight(sim.State, sim.Player.Eye, body.Position + Vector3.UnitY * 1.6f, sim.Player.Room);
        for (int i = 0; i < 60 * 60 && !InView(); i++)
        {
            sim.Step(PlayerCommand.Idle, LairTests.Step);
            sim.Vitals.Heal(100f);
        }

        Assert.True(InView(), $"In a minute he was never stood in view: now at {body.Position}.");
        sim.Figures.Hurt(sim.Guards.All[guard].Figure, sim.Guards.DuellistLeft + 1f, sim.Seconds, sim.Events);
        run.Wait(0.2f);
        Assert.True(sim.DuelBeaten);
        return (sim, run, guard);
    }

    [Fact]
    public void Beaten_LowerYourWeapon_AndHeGoes_Spared_AndTheObjectiveCounts()
    {
        Level level = LairTests.Build();
        (GameSim sim, LairRun run, int guard) = Beaten(level);
        FigureState body = sim.Guards.BodyOf(guard);

        // With a gun up nothing happens, however long you stand there.
        run.Wait(6f);
        Assert.False(sim.DuelLetGo);
        Assert.False(body.Absent);

        // Put it away where he can see, and he goes.
        run.Holster();
        run.Wait(3f, () => sim.DuelLetGo);
        Assert.True(sim.DuelLetGo);
        Assert.Contains(sim.Guards.Spoken, line => line.Story && line.Text == Lair.DuelSpared);
        run.Wait(70f, () => body.Absent);
        Assert.True(body.Absent, $"He never left: at {body.Position}.");
        Assert.True(body.IsAlive);
        Assert.True(sim.DuelSpared);

        // The lift, and it is over: spared, and the objective done all the same.
        run.Walk(ToTheLift);
        run.Wait(0.5f);
        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);
        Assert.True(sim.DuelSpared);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("corvane"));
        Assert.Equal(0, sim.Mission.Stats.Kills);
    }

    [Fact]
    public void Beaten_ShootHim_AndHeDoesNotGo_NotSpared_AndTheObjectiveCountsAllTheSame()
    {
        Level level = LairTests.Build();
        (GameSim sim, LairRun run, int guard) = Beaten(level);
        FigureState body = sim.Guards.BodyOf(guard);
        Assert.Equal(Guards.DuelBeatenHealth, body.Health);

        // One round, anywhere.
        run.Take(Arsenal.Krieg.Id);
        run.FireAt(() => body.Position + Vector3.UnitY * 1.62f, 20, () => !body.IsAlive);
        output.WriteLine($"Shots {sim.Mission.Stats.Shots}, hits {sim.Mission.Stats.Hits}, from {sim.ViewEye} to {body.Position}.");
        Assert.False(body.IsAlive, $"A beaten man took twenty rounds, stood at {body.Position}.");
        run.Wait(0.2f);
        Assert.False(sim.DuelSpared);
        Assert.False(sim.DuelLetGo);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("corvane"));
        Assert.Equal(1, sim.Mission.Stats.Kills);

        // Putting it away now spares nobody.
        run.Holster();
        run.Wait(3f);
        Assert.False(sim.DuelLetGo);
        run.Walk(ToTheLift);
        run.Wait(0.5f);
        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);
        Assert.False(sim.DuelSpared);
    }

    [Fact]
    public void TheTieClip_BlowsOneBlueOrAmberDoor_Once_AndNeverTheRed()
    {
        Level level = LairTests.Build();
        int blue = LairRun.Device(level, Lair.BlueReader), amber = LairRun.Device(level, Lair.AmberReader), red = LairRun.Device(level, Lair.RedReader);
        BypassDef clip = level.Def.Mission!.Bypass!;
        Assert.Equal((1, CardLevel.Amber), (clip.Uses, clip.Upto));

        // At the blue door with no card: told once what the clip would do; the Gadget button sets it.
        GameSim sim = At(level, 74.4f, 7.3f);
        LairRun run = new(sim);
        run.Wait(0.2f);
        Assert.Contains(Lair.ClipHint, sim.Messages);
        Assert.Equal(1, sim.BypassLeft);
        run.Press(CommandButtons.Gadget);
        Assert.True(sim.BypassBurning);
        Assert.Equal(0, sim.BypassLeft);
        Assert.Contains(Lair.ClipSet, sim.Messages);
        Assert.False(sim.Devices.Status[blue].Opened);

        // Stand well back; then the lock is gone and the door is open, and it is a way through.
        run.Walk((73f, 7.6f), (68.4f, 7.4f), (64f, 5.4f));
        int door = SilverSight.Sim.Gear.Devices.DoorNear(level, Lair.BlueGate);
        Assert.True(sim.State.DoorLocked[door]);
        run.Wait(clip.FuseSeconds + 1f, () => !sim.BypassBurning);
        Assert.Equal(1, sim.Explosions);
        Assert.True(sim.Devices.Status[blue].Opened);
        Assert.False(sim.State.DoorLocked[door]);
        Assert.Contains(Lair.ClipDone, sim.Messages);
        Assert.Equal(100f, sim.Vitals.Health);
        run.Walk((68.4f, 7.4f), (73f, 7.6f), (75f, 5.5f), (80f, 6f));
        Assert.Equal(Lair.WorksLobby, run.Room);

        // Stood beside it when it goes, it hurts.
        GameSim near = At(level, 74.4f, 7.3f);
        new LairRun(near).Press(CommandButtons.Gadget);
        LairTests.Run(near, clip.FuseSeconds + 0.5f);
        Assert.True(near.Vitals.Health < 100f, "The clip went off at arm's length and did nothing.");

        // It is spent: at the amber door it does nothing more.
        GameSim spent = At(level, 154.4f, 13.3f);
        LairRun again = new(spent);
        again.Press(CommandButtons.Gadget);
        Assert.True(spent.BypassBurning);
        again.Wait(clip.FuseSeconds + 0.5f);
        Assert.True(spent.Devices.Status[amber].Opened);
        again.Press(CommandButtons.Gadget);
        Assert.False(spent.BypassBurning);
        Assert.Equal(0, spent.BypassLeft);

        // The red door it will not move, and says so; the clip is kept.
        GameSim last = At(level, 228.4f, 10.8f);
        LairRun stuck = new(last);
        stuck.Wait(0.2f);
        Assert.DoesNotContain(Lair.ClipHint, last.Messages);
        stuck.Press(CommandButtons.Gadget);
        Assert.False(last.BypassBurning);
        Assert.Equal(1, last.BypassLeft);
        Assert.Contains(Lair.ClipRefused, last.Messages);
        stuck.Wait(clip.FuseSeconds + 1f);
        Assert.False(last.Devices.Status[red].Opened);

        // With the card in your pocket there is nothing to blow: the button is left alone.
        GameSim carded = At(level, 74.4f, 7.3f);
        carded.Devices.Give(ItemKind.Card, CardLevel.Blue);
        new LairRun(carded).Press(CommandButtons.Gadget);
        Assert.False(carded.BypassBurning);
        Assert.Equal(1, carded.BypassLeft);
    }

    [Fact]
    public void ATechnician_IsLockedIn_TheKeyIsOnSomeoneInThatStretch_OrTheLockIsShotOff_AndFreedTheyAreSeenToGo()
    {
        Level level = LairTests.Build();
        Assert.Equal(ObjectiveState.Waiting, At(level, 15.75f, 20f).Mission.StateOf("technicians"));
        Assert.Equal(4, level.Def.Figures.Count(figure => figure.Role == FigureRole.Hostage));
        Assert.All(Lair.Technicians.Zip(Lair.Cells), pair => Assert.Equal(pair.Second, level.Def.Figures.Single(figure => figure.Id == pair.First).Room));

        // One in the tubes, two in the works, one in the quarters (Gavin: "Scattered, one a stretch").
        float[] at = [.. Lair.Technicians.Select(id => level.Def.Figures.Single(figure => figure.Id == id).Position.X)];
        Assert.True(at[0] < Lair.BlueX && at[1] > Lair.BlueX && at[2] > Lair.BlueX && at[2] < Lair.AmberX && at[3] > Lair.AmberX && at[3] < Lair.RedX);

        // "Each locked in a side room" (R34): a padlock on the outside of each door, which a round
        // knocks off; and its key on one of that stretch's own people.
        float[] stretches = [0f, Lair.BlueX, Lair.AmberX, Lair.RedX];
        for (int cell = 0; cell < Lair.Cells.Count; cell++)
        {
            DeviceDef padlock = level.Def.Devices.Single(device => device.Id == Lair.CellLocks[cell]);
            Assert.Equal((DeviceKind.KeyLock, true, false, Lair.CellKeys[cell]), (padlock.Kind, padlock.ShotOpens, padlock.Armoured, padlock.Key));
            Assert.NotEqual(Lair.Cells[cell], padlock.Room);
            int door = SilverSight.Sim.Gear.Devices.DoorNear(level, padlock.Door!.Value);
            Assert.True(level.Portals.Single(portal => portal.Door == door).Def.Door!.Locked);
            int stretch = cell == 0 ? 0 : cell == 3 ? 2 : 1;
            ItemDef key = level.Def.Items.Single(item => item.Kind == ItemKind.Key && item.Id == Lair.CellKeys[cell]);
            Assert.Equal(Lair.KeyHolders[stretch], key.CarriedBy);
            Assert.InRange(level.Def.Figures.Single(figure => figure.Id == key.CarriedBy).Position.X, stretches[stretch], stretches[stretch + 1]);
        }

        GameSim sim = At(level, 15.75f, 20f, "secret", yaw: MathF.PI);
        LairRun run = new(sim);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("technicians"));

        // With no key the door does not open to a hand.
        Assert.False(run.Try(15.75f, 23.5f, 3f), "Walked through a technician's locked door with no key.");
        Assert.Equal(Lair.SideCave, run.Room);

        // A round on the padlock, and the door is free. Nothing has failed.
        int padlockAt = LairRun.Device(level, Lair.CellLocks[0]);
        run.Walk((15.75f, 20f));
        run.Take(Arsenal.Krieg.Id);
        run.FireAt(() => level.Def.Devices[padlockAt].Position, 8, () => sim.Devices.Status[padlockAt].Opened);
        Assert.True(sim.Devices.Status[padlockAt].Opened, "Eight rounds at the padlock did not shift it.");
        Assert.Contains(SilverSight.Sim.Gear.Devices.LockShotOff, sim.Messages);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("technicians"));
        Assert.Equal(MissionOutcome.Playing, sim.Mission.Outcome);

        // Inside, hold Use on them. They get up and go: out of their own door, to the way out of that stretch.
        run.Walk((15.75f, 21.4f), (15.75f, 23.5f));
        Assert.Equal(Lair.Cells[0], run.Room);
        int figure = LairRun.Figure(level, Lair.Technicians[0]);
        run.UseAt(15.75f, 24.8f, 8f, () => sim.People.PersonOf(figure)!.State == PersonState.Leaving, height: 0.9f);
        Assert.Equal(0, sim.People.HostagesSafe);
        HashSet<string> through = [];
        for (int i = 0; i < 30 * 60 && !sim.Figures.States[figure].Absent; i++)
        {
            sim.Step(PlayerCommand.Idle, LairTests.Step);
            through.Add(level.Rooms[sim.Figures.States[figure].Room].Def.Id);
        }

        output.WriteLine("Freed, the technician went by " + string.Join(", ", through));
        Assert.Contains(Lair.SideCave, through);
        Assert.Contains(Lair.WaysOut[0], through);
        Assert.Equal(1, sim.People.HostagesSafe);
        Assert.True(sim.Figures.States[figure].Absent && sim.Figures.States[figure].IsAlive);

        // The quarters' one, with the key off the man who walks that corridor: the key turns as the
        // door is tried, and they go to the quarters' own way out, not back through two blast doors.
        GameSim keyed = At(level, 164.6f, 11.5f, "secret");
        LairRun second = new(keyed);
        second.Walk((167f, 11.5f));
        Assert.Contains(Lair.CellKeys[3], keyed.Devices.Keys);
        second.Walk((167f, 14.6f));
        Assert.Equal(Lair.Cells[3], second.Room);
        int last = LairRun.Figure(level, Lair.Technicians[3]);
        second.UseAt(167f, 16.2f, 8f, () => keyed.People.PersonOf(last)!.State == PersonState.Leaving, height: 0.9f);
        HashSet<string> way = [];
        for (int i = 0; i < 30 * 60 && !keyed.Figures.States[last].Absent; i++)
        {
            keyed.Step(PlayerCommand.Idle, LairTests.Step);
            way.Add(level.Rooms[keyed.Figures.States[last].Room].Def.Id);
        }

        Assert.Contains(Lair.WaysOut[2], way);
        Assert.DoesNotContain(Lair.WorksEast, way);
        Assert.Equal(1, keyed.People.HostagesSafe);
    }
}
