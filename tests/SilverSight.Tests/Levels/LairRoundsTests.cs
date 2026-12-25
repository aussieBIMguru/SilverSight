using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>
/// What Gavin asked of LAIR's last two scenes (R36): you are turned to Corvane while he speaks; the
/// crater goes by the side windows; he is seen to get out and walk in ahead of you; and the duel is
/// fought in rounds, his house guard first and then himself.
/// </summary>
public sealed class LairRoundsTests(ITestOutputHelper output)
{
    private static readonly Vector3 OnThePlatform = new(236f, Lair.FloorY, 9f);

    /// <summary>Aboard, and under way. Everyone who can think is thinking.</summary>
    private static (GameSim Sim, LairRun Run) Aboard(Level level, string clearance = "agent")
    {
        GameSim sim = LairTests.Quiet(level, clearance, OnThePlatform);
        LairRun run = new(sim);
        run.Walk((239f, 9f), (244.8f, 9f));
        run.Wait(8f, () => sim.Ride == RideStage.Riding);
        Assert.Equal(RideStage.Riding, sim.Ride);
        sim.Guards.Frozen = false;
        return (sim, run);
    }

    /// <summary>How far round from Corvane's face the player's view is, in degrees.</summary>
    private static float OffHim(GameSim sim, FigureState him)
    {
        Vector3 to = him.Position - sim.Player.Eye;
        return MathF.Abs(MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - sim.Player.Yaw, MathF.Tau)) * 180f / MathF.PI;
    }

    [Fact]
    public void WhileHeSpeaks_YouAreTurnedToHim_AndHeldNearHim_UntilHeStopsOrYouFire()
    {
        // "ideally you're forced to look at him"
        Level level = LairTests.Build();
        RideDef ride = level.Def.Mission!.Ride!;
        (GameSim sim, LairRun run) = Aboard(level);
        FigureState him = sim.Figures.States[LairRun.Figure(level, Lair.Corvane)];

        // Before he says anything the view is your own: turned the other way, it stays there.
        run.Face(new Vector3(244.8f, 1.6f, 0f));
        run.Wait(0.5f);
        Assert.False(sim.RideFacing);
        Assert.True(OffHim(sim, him) > 150f);

        // He speaks: you are looking at him within two seconds, with nobody touching the controls.
        run.Wait(10f, () => sim.RideFacing);
        Assert.InRange(sim.RideSeconds, Lair.Offer[0].At - 0.1f, Lair.Offer[0].At + 0.1f);
        run.Wait(2f);
        Assert.True(OffHim(sim, him) <= 3f, $"Two seconds into his first line you look {OffHim(sim, him):0} degrees off him.");

        // And nothing stands between, wherever in the car you are: his face is in plain sight.
        foreach (float x in new[] { 241.4f, 242.4f, 243.6f, 244.8f, 246f, 248.2f })
        {
            // (As far as his glass, which stops a round and so counts as solid to the sim.)
            Vector3 eye = new(x, 1.6f, 9f), face = him.Position + Vector3.UnitY * 1.6f;
            float glass = level.Props[LairRun.Prop(level, "ride.other.pane")].Def.Min.Z - 0.05f;
            Assert.True(level.HasLineOfSight(sim.State, eye, Vector3.Lerp(eye, face, (glass - eye.Z) / (face.Z - eye.Z)), level.RoomIndex(Lair.RideCar)), $"From {x} something hides him.");
        }

        // Pull away as hard as you like: a little either way, and no further.
        float furthest = 0f;
        for (int i = 0; i < 60; i++)
        {
            sim.Step(new PlayerCommand(Vector2.Zero, 0.03f, 0f, CommandButtons.None), LairTests.Step);
            furthest = MathF.Max(furthest, OffHim(sim, him));
        }

        Assert.True(sim.RideFacing);
        Assert.InRange(furthest, ride.FaceFreeDegrees - 1f, ride.FaceFreeDegrees + 3f);

        // The line over, you may look where you like until the next.
        run.Wait(8f, () => !sim.RideFacing);
        Assert.True(sim.RideSeconds < Lair.Offer[1].At, "He was still being looked at when he spoke again.");
        for (int i = 0; i < 60; i++)
        {
            sim.Step(new PlayerCommand(Vector2.Zero, 0.03f, 0f, CommandButtons.None), LairTests.Step);
        }

        Assert.True(OffHim(sim, him) > 60f);

        // A shot is an answer, and nothing holds you after it. (The gun works while you are held.)
        run.Wait(10f, () => sim.RideFacing);
        run.Take(Arsenal.Krieg.Id);
        Assert.True(sim.RideFacing);
        run.Press(CommandButtons.Fire);
        run.Wait(0.2f);
        Assert.True(sim.RideShotFired && !sim.RideFacing);
    }

    [Fact]
    public void TheWholeCrater_SlidesByAtTheCarsSpeed_NearThingsFasterToTheEye_AndNothingPops()
    {
        // "The larger scenery pieces didn't move"
        Level level = LairTests.Build();
        PassingDef passing = level.Def.Passing!;
        PropDef[] crater = [.. level.Def.Props.Where(prop => prop.Id.StartsWith("crater.", StringComparison.Ordinal))];

        // Everything out there goes by but the two beams the cars ride on, which look the same all along.
        Assert.Equal(["crater.beam.far", "crater.beam.near"], crater.Where(prop => !prop.Passing).Select(prop => prop.Id).Order().ToArray());
        Assert.True(crater.Count(prop => prop.Id.StartsWith("crater.rim.", StringComparison.Ordinal)) > 100);

        // At no moment of the ride does any of it come round: it slides, the whole way, as one piece.
        Assert.All(crater.Where(prop => prop.Passing), prop =>
            Assert.All(Enumerable.Range(0, 9), eighth =>
                Assert.Equal(prop.Min.X - Lair.CraterMetres * eighth / 8f, passing.Where(prop.Min.X, -Lair.CraterMetres * eighth / 8f), 0.01f)));

        // Ten seconds in and two seconds later, from the north window: what is near has crossed much
        // more of the view than what is far, and both have gone the way they should.
        (GameSim sim, LairRun run) = Aboard(level);
        run.Wait(20f, () => sim.RideSeconds >= 10f);
        double before = sim.State.LandTravelled;
        run.Wait(2f);
        double after = sim.State.LandTravelled;
        Assert.Equal(-Lair.RideSpeed * 2f, after - before, 0);
        float Turned(PropDef prop)
        {
            float away = MathF.Abs((prop.Min.Z + prop.Max.Z) / 2f - sim.Player.Eye.Z);
            float x0 = passing.Where(prop.Min.X, before) - sim.Player.Eye.X, x1 = passing.Where(prop.Min.X, after) - sim.Player.Eye.X;
            return (MathF.Atan2(x0, away) - MathF.Atan2(x1, away)) * 180f / MathF.PI;
        }

        bool Beside(PropDef prop, float metres) => prop.Passing && prop.Max.Z < 0f && MathF.Abs(passing.Where(prop.Min.X, before) - sim.Player.Eye.X) < metres;
        float rim = crater.Where(prop => prop.Id.StartsWith("crater.rim.", StringComparison.Ordinal) && Beside(prop, 120f)).Average(Turned);
        float rocks = crater.Where(prop => prop.Id.StartsWith("crater.spire.", StringComparison.Ordinal) && Beside(prop, 60f)).Average(Turned);
        output.WriteLine($"In two seconds the rim crosses {rim:0.0} degrees of the window and the rocks in the lake {rocks:0.0}.");
        Assert.True(rim > 4f, $"The rim moved {rim:0.0} degrees in two seconds: it might as well stand still.");
        Assert.True(rocks > rim * 1.5f, $"The rocks moved {rocks:0.0} degrees and the rim {rim:0.0}.");
    }

    [Fact]
    public void AtTheFarSide_HeGetsOutOfHisCar_AndIsSeenToWalkInAheadOfYou_NeverGoneForAStep()
    {
        // "he just vanishes at the end, he should run into the area ahead of you"
        Level level = LairTests.Build();
        (GameSim sim, LairRun run) = Aboard(level);
        FigureState him = sim.Figures.States[LairRun.Figure(level, Lair.Corvane)];
        run.Wait(10f, () => !him.Absent);
        Assert.Equal(Lair.RideOther, level.Rooms[him.Room].Def.Id);

        // Until the cars all but stop he is at his glass; then he goes, on his feet, room by room.
        List<string> through = [Lair.RideOther];
        Vector3 last = him.Position;
        float seen = 0f, atStop = -1f;
        void Step(PlayerCommand command)
        {
            sim.Step(command, LairTests.Step);
            Assert.False(him.Absent, $"He was gone at {sim.RideSeconds:0.0} s, at {him.Position}.");
            Assert.True(Vector3.Distance(last, him.Position) < 0.25f, $"He jumped from {last} to {him.Position}.");
            last = him.Position;
            string room = level.Rooms[him.Room].Def.Id;
            if (through[^1] != room && !room.StartsWith("door.", StringComparison.Ordinal))
            {
                through.Add(room);
            }

            if (sim.Ride == RideStage.Arrived)
            {
                atStop = atStop < 0f ? him.Position.X : atStop;
                seen += level.HasLineOfSight(sim.State, sim.Player.Eye, him.Position + Vector3.UnitY * 1.4f, sim.Player.Room) ? LairTests.Step : 0f;
            }
        }

        for (int i = 0; i < 40 * 60 && sim.Ride != RideStage.Arrived; i++)
        {
            Step(PlayerCommand.Idle);
            Assert.True(sim.RideSeconds < Lair.RideSeconds - Lair.CorvaneLeadSeconds - 0.1f == (Vector2.Distance(new Vector2(him.Position.X, him.Position.Z), Lair.CorvaneRidesAt) < 0.05f)
                || sim.RideSeconds > Lair.RideSeconds - Lair.CorvaneLeadSeconds - 0.5f, $"At {sim.RideSeconds:0.0} s he was at {him.Position}.");
        }

        Assert.Equal(RideStage.Arrived, sim.Ride);
        Assert.InRange(atStop < 0f ? him.Position.X : atStop, 247.5f, 251.5f);

        // Out of your own car as soon as its door lets you, and on to the landing: he is ahead all the way.
        for (int i = 0; i < 60 * 14 && !(through.Contains(Lair.GalleryPart(Lair.GallerySouth, 0)) && sim.Guards.DuellistEntering is false); i++)
        {
            Vector3 to = new Vector3(sim.Player.Position.X < 252.4f ? 252.6f : sim.Player.Position.X, 0f, 9f) - sim.Player.Position;
            float turn = MathF.IEEERemainder(-MathF.PI / 2f - sim.Player.Yaw, MathF.Tau);
            Step(new PlayerCommand(to.X > 0.05f && MathF.Abs(turn) < 0.3f ? new Vector2(0f, 1f) : Vector2.Zero, Math.Clamp(turn, -0.1f, 0.1f), 0f, CommandButtons.None));
        }

        output.WriteLine($"He went by {string.Join(", ", through)}; in the player's sight for {seen:0.0} s after the cars stopped (from {sim.Player.Position}).");
        Assert.Equal([Lair.RideOther, Lair.RideHis, Lair.Dining], through.Take(3).ToArray());
        Assert.Contains("stair.s.foot", through);
        Assert.Equal(Lair.GalleryPart(Lair.GallerySouth, 0), through[^1]);
        Assert.True(seen > 1.5f, $"He was in sight for {seen:0.0} s after the cars stopped.");
        Assert.False(sim.DuelBegun);

        // And there he waits, at the back of his box, for you to come in.
        Assert.True(Vector3.Distance(him.Position, level.FindPad(Lair.CorvaneEntersBy)!.Position) < 0.6f, $"He waits at {him.Position}.");
    }

    [Theory]
    [InlineData("agent", 2, 2, 2)]
    [InlineData("secret", 2, 2, 3)]
    [InlineData("covert", 2, 3, 4)]
    public void TheDuel_IsThreeRounds_HisHouseGuardAndThenHim_HurtOnlyWhileOut_AndAThirdARound(string clearance, params int[] helpers)
    {
        Level level = LairTests.Build();
        DuelDef duel = level.Def.Mission!.Duel!;
        (GameSim sim, LairRun run) = Aboard(level, clearance);
        run.Wait(Lair.RideSeconds + 2f, () => sim.Ride == RideStage.Arrived);
        int figure = LairRun.Figure(level, Lair.Corvane);
        FigureState him = sim.Figures.States[figure];
        void Nothing(float seconds, Func<bool> until)
        {
            for (int i = 0; i < seconds * 60f && !until(); i++)
            {
                sim.Step(PlayerCommand.Idle, LairTests.Step);
                sim.Vitals.Heal(100f);
                sim.Vitals.AddArmour(100f);
            }
        }

        // The rest of the garrison was left behind; the house guard are nowhere until their round.
        Assert.Equal(0, sim.DuelHelpersUp);
        run.Walk((252.6f, 9f), LairFightTests.DuelStand);
        float full = sim.Guards.DuellistFull;
        for (int round = 1; round <= helpers.Length; round++)
        {
            Nothing(20f, () => sim.DuelRound == round);
            Assert.Equal((round, DuelStage.Helpers), (sim.DuelRound, sim.DuelStage));
            Assert.Contains(Lair.RoundCalls[round - 1], sim.Messages);
            Assert.Equal(helpers[round - 1], sim.DuelHelpersUp);

            // While they are at it he is out of reach, and out of reach he cannot be hurt.
            Nothing(1f, () => false);
            float left = full * (helpers.Length + 1 - round) / helpers.Length;
            Assert.True(sim.Guards.DuellistAway);
            sim.Figures.Hurt(figure, 50f, sim.Seconds, sim.Events);
            Nothing(0.1f, () => false);
            Assert.Equal(left, sim.Guards.DuellistLeft, 1);

            // They come for you: by the time he would come out without them, you have been shot at.
            int fired = sim.Events.Count(e => e.Kind == SimEventKind.GuardFired && e.Subject != figure);
            Nothing(duel.OutAfterSeconds - 3f, () => sim.Events.Count(e => e.Kind == SimEventKind.GuardFired && e.Subject != figure) > fired);
            Assert.True(sim.Events.Count(e => e.Kind == SimEventKind.GuardFired && e.Subject != figure) > fired, $"Round {round}: nobody came.");

            // Down they go, and out he comes.
            foreach (GuardState guard in sim.Guards.All.Where(guard => guard.Id != Lair.Corvane && !sim.Figures.States[guard.Figure].Absent && guard.Wave >= Lair.RoundWaves[0]))
            {
                sim.Figures.Hurt(guard.Figure, 1000f, sim.Seconds, sim.Events);
            }

            Nothing(duel.OutBeatSeconds + 1f, () => sim.DuelStage == DuelStage.Out);
            Assert.Equal(DuelStage.Out, sim.DuelStage);
            Assert.Equal(0, sim.DuelHelpersUp);

            // The first round he is left alone, and goes back by himself with the round still his; then he is out again.
            if (round == 1)
            {
                int spells = sim.DuelSpells;
                float most = duel.OutSeconds + sim.Guards.Tuning.ReactionSeconds * duel.OutPerReaction;
                Nothing(most + 1f, () => sim.DuelStage == DuelStage.Away);
                Assert.Equal(DuelStage.Away, sim.DuelStage);
                Assert.Contains(Lair.CorvaneBack, sim.Messages);
                Nothing(duel.AwaySeconds + 1f, () => sim.DuelStage == DuelStage.Out);
                Assert.Equal((1, spells + 1), (sim.DuelRound, sim.DuelSpells));
            }

            // Whatever is put into him now, a third is all it costs him.
            sim.Figures.Hurt(figure, 1000f, sim.Seconds, sim.Events);
            Nothing(0.1f, () => false);
            Assert.True(him.IsAlive);
            Assert.Equal(round == helpers.Length, sim.DuelBeaten);
            if (!sim.DuelBeaten)
            {
                Assert.Equal(full * (helpers.Length - round) / helpers.Length, sim.Guards.DuellistLeft, 1);
                Assert.Equal(DuelStage.Between, sim.DuelStage);
                Assert.Contains(Lair.CorvaneRoundLost, sim.Messages);
            }
        }

        Assert.True(sim.DuelSpared);
        Assert.Equal(DuelStage.None, sim.DuelStage);
    }

    [Fact]
    public void Beaten_WhoeverIsLeftOfHisHouseGuardGivesUp_SoTheChoiceIsMadeInPeace()
    {
        Level level = LairTests.Build();
        (GameSim sim, LairRun run) = Aboard(level);
        run.Wait(Lair.RideSeconds + 2f, () => sim.Ride == RideStage.Arrived);
        run.Walk((252.6f, 9f), LairFightTests.DuelStand);
        int figure = LairRun.Figure(level, Lair.Corvane);

        // Nobody touches the house guard: he comes out all the same, each round, and loses it.
        for (int i = 0; i < 60 * 180 && !sim.DuelBeaten; i++)
        {
            sim.Step(PlayerCommand.Idle, LairTests.Step);
            sim.Vitals.Heal(100f);
            sim.Vitals.AddArmour(100f);
            if (sim.DuelStage == DuelStage.Out)
            {
                sim.Figures.Hurt(figure, 1000f, sim.Seconds, sim.Events);
            }
        }

        Assert.True(sim.DuelBeaten);
        GuardState[] left = [.. sim.Guards.All.Where(guard => Lair.RoundWaves.Contains(guard.Wave) && !sim.Figures.States[guard.Figure].IsDown)];
        Assert.True(left.Length >= 3, $"{left.Length} of his house guard are on their feet."); // (One of them may have been in the way of another's round.)
        int fired = sim.Events.Count(e => e.Kind == SimEventKind.GuardFired);
        run.Wait(20f);
        Assert.All(left, guard => Assert.Equal((GuardMind.HandsUp, false), (guard.Mind, guard.Armed)));
        Assert.Equal(fired, sim.Events.Count(e => e.Kind == SimEventKind.GuardFired));
        Assert.False(sim.Guards.Hunting);
    }
}
