using System.Collections.Concurrent;
using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>
/// What R46's hostile review broke in SUBWAY, held to: that Covert Agent's "never be seen" can be done in every
/// stretch, that nobody chasing is run down, and that what is said is true when it is said.
/// </summary>
public sealed class SubwayQuietTests(ITestOutputHelper output)
{
    private static readonly Level Built = SubwayRun.Build();

    private static bool Seen(GameSim sim) => sim.Mission.StateOf("unseen") == ObjectiveState.Failed;

    /// <summary>Whether anybody near enough to matter is looking the player's way, with nothing between.</summary>
    private static bool Faced(GameSim sim) => sim.Guards.All.Any(guard =>
    {
        FigureState body = sim.Figures.States[guard.Figure];
        Vector3 to = sim.Player.Position - body.Position;
        return !body.Absent && !body.IsDown && to.Length() < 26f
            && MathF.Abs(MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - body.Yaw, MathF.Tau)) < 80f * MathF.PI / 180f
            && sim.Level.HasLineOfSight(sim.State, body.Position + Vector3.UnitY * 1.62f, sim.Player.Eye, body.Room);
    });

    /// <summary>
    /// A crouching player with the silencer on, who shoots whoever they see half the time and leaves everybody be the other half, waits for a back to turn before
    /// each leg, and never leans or puts out a lamp. If this gets through now and then, a person who does those things gets through.
    /// </summary>
    [Theory]
    [InlineData("the ticket hall")]
    [InlineData("the first platform")]
    [InlineData("the north line")]
    [InlineData("the junction, to the map")]
    [InlineData("the south platform")]
    [InlineData("the south line")]
    [InlineData("the lost station")]
    public void EveryStretch_CanBeCrossedUnseen_OnCovert(string stretch)
    {
        (Vector3 start, float yaw, (float X, float Z, float? Y, int Line)[] way) = stretch switch
        {
            "the ticket hall" => (new Vector3(-0.6f, Subway.HallY, 25.4f), -90f, new (float, float, float?, int)[] { (1f, 26f, Subway.HallY, -1), (4.4f, 25f, Subway.HallY, -1), (11.6f, 24.5f, Subway.HallY, -1), (16.6f, 24.2f, Subway.HallY, -1), (18f, 19f, Subway.HallY, -1), (18f, 9.8f, 0f, -1) }),
            "the first platform" => (new Vector3(18f, 0f, 9.8f), 180f, [(19.4f, 6.4f, 0f, -1), (18.4f, 9.4f, 0f, -1), (19.4f, 6.4f, 0f, -1), (36.6f, 4.4f, 0f, -1), (40f, 0.9f, null, -1)]),
            "the north line" => (new Vector3(38.6f, 0f, 0.9f), -90f, [(48f, -4.3f, null, 0), (60f, -4.3f, null, 0), (72f, -4.3f, null, 0), (81f, 0.9f, null, 0)]),
            "the junction, to the map" => (new Vector3(82f, -0.2f, 0.9f), -90f, [(86f, 1.2f, 0f, -1), (92f, 4.6f, 0f, -1), (92f, 7.8f, 0f, -1), (96.4f, 10f, 0f, -1), (103f, 10.75f, 0f, -1)]),
            "the south platform" => (new Vector3(99.4f, 0f, 12.6f), 180f, [(99.4f, 15.6f, 0f, -1), (120.8f, 17f, 0f, -1), (123.5f, 19.2f, null, -1)]),
            "the south line" => (new Vector3(123.5f, -0.1f, 19.2f), -90f, [(131f, 19.3f, null, 1), (141f, 19.3f, null, 1), (151f, 19.3f, null, 1), (161.6f, 24.4f, null, 1)]),
            _ => (new Vector3(161.6f, -0.2f, 24.4f), -90f, [(166f, 24.6f, 0f, -1), (168.5f, 24.5f, 0f, -1), (177f, 24.5f, 0f, -1), (185.5f, 24.5f, 0f, -1), (194f, 24.5f, 0f, -1), (202.5f, 26.8f, 0f, -1), (205.9f, 32f, 0f, -1)]),
        };

        const int tries = 24, atLeast = 4;
        ConcurrentBag<string> ends = [];
        Parallel.For(1, tries + 1, new ParallelOptions { MaxDegreeOfParallelism = 4 }, n =>
        {
            GameSim sim = Bays.NewSim(Built, Subway.Bay, Difficulty.CovertAgent, seed: (uint)n * 17u);
            sim.Step(PlayerCommand.Idle with { SelectWeapon = 1 }, SubwayRun.Step);
            ChambersRun.Run(sim, 1f);
            sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Special }, SubwayRun.Step);
            ChambersRun.Run(sim, 2.5f + n % 20);
            sim.Player.Place(sim.Level, start, yaw * MathF.PI / 180f);
            LairFighter bot = new(sim, BotSkill.NearPerfect with { Strafes = false }, (uint)n, 1) { PullsTheTrigger = true, MindsBystanders = true, FightsWhen = n % 2 == 0 ? null : () => false, Always = CommandButtons.Crouch, Stop = () => Seen(sim) };
            bool there = true;
            string at = string.Empty;
            for (int i = 0; i < way.Length && there; i++)
            {
                (float x, float z, float? y, int line) = way[i];
                at = $"({x}, {z})";
                if (line >= 0)
                {
                    TrainDef train = Built.Def.Trains[line];
                    float from = sim.Player.Position.X, need = MathF.Min(MathF.Abs(from - x) / 2f + 1.5f, 12f);
                    there = bot.Hold(90f, () => MathF.Min(train.SecondsUntil(from, sim.Seconds, 1f), train.SecondsUntil(x, sim.Seconds, 1f)) > need);
                }

                // As anybody would: let him look away, or walk off, before going on.
                _ = bot.Hold(25f, () => !Faced(sim));
                there = there && bot.GoTo(x, z, 90f, y);
            }

            string by = string.Join("+", sim.Guards.All.Where(guard => guard.HasSpotted).Select(guard => guard.Id));
            ends.Add(there && !Seen(sim) ? "unseen" : Seen(sim) ? $"seen by {by} going to {at}" : $"{(sim.PlayerDead ? "dead" : "stuck")} going to {at}");
        });

        int unseen = ends.Count(end => end == "unseen");
        output.WriteLine($"{stretch}: unseen {unseen} times in {tries}; " + string.Join(", ", ends.Where(end => end != "unseen").GroupBy(end => end).OrderByDescending(group => group.Count()).Select(group => $"{group.Key} x{group.Count()}")));
        Assert.True(unseen >= atLeast, $"Across {stretch} unseen {unseen} times in {tries}; {atLeast} were asked.");
    }

    [Fact]
    public void JustInsideTheStreetDoor_OnCovert_ThereIsTimeToLook()
    {
        GameSim sim = SubwayRun.NewSimAt("covert", new Vector3(3f, Subway.HallY, 26f), -90f * MathF.PI / 180f);
        ChambersRun.Run(sim, 10f, () => Seen(sim), CommandButtons.Crouch);
        Assert.False(Seen(sim));
    }

    [Theory]
    [InlineData(187f, 26f)]
    [InlineData(187f, 14f)]
    [InlineData(100f, 17f)]
    public void NobodyChasing_IsRunDown(float x, float z)
    {
        ConcurrentBag<string> struck = [];
        Parallel.For(1, 9, new ParallelOptions { MaxDegreeOfParallelism = 4 }, n =>
        {
            GameSim sim = Bays.NewSimAt(Built, Subway.Bay, Difficulty.SecretAgent, new Vector3(x, 0f, z), n * 0.7f);
            ChambersRun.Run(sim, n * 1.9f);
            sim.Guards.RaiseAlarmAt(sim.Player.Position, sim.Player.Room, sim.Events);
            for (int i = 0; i < 80 * 60; i++)
            {
                sim.Vitals.Heal(100f);
                int before = sim.TrainStruck;
                if (Vector2.Distance(new Vector2(x, z), new Vector2(sim.Player.Position.X, sim.Player.Position.Z)) > 0.6f)
                {
                    // Jostled off their place by the men about them, and it is those men who are being asked about.
                    sim.Player.Place(sim.Level, new Vector3(x, 0f, z), sim.Player.Yaw);
                }

                sim.Step(PlayerCommand.Idle, SubwayRun.Step);
                if (sim.TrainStruck > before && struck.Count < 30)
                {
                    struck.Add($"#{n} at {sim.Seconds:0.0} s, player at {sim.Player.Position:0.0}, dead {sim.PlayerDead}: " + string.Join(" ", sim.Guards.All.Where(guard => sim.Guards.LineAt(sim.Figures.States[guard.Figure].Position, sim.Figures.States[guard.Figure].Room) >= 0).Select(guard => $"{guard.Id} {guard.Mind} at {sim.Figures.States[guard.Figure].Position:0.0} for {guard.AsideTo:0.0}")));
                }
            }
        });
        output.WriteLine(string.Join(Environment.NewLine, struck));
        Assert.Empty(struck);
    }

    [Fact]
    public void WhatWaitsForItsTurnOnTheRadio_IsDroppedOnceItIsNoLongerTrue()
    {
        // Straight through the shelter to the bell, faster than the lines about them can be said.
        GameSim sim = SubwayRun.NewSimAt("agent", new Vector3(198f, 0f, 50f), 90f * MathF.PI / 180f);
        ChambersRun.Clear(sim, id => id.StartsWith("above", StringComparison.Ordinal));
        TowerTests.Player player = new(sim);
        player.Walk((190f, 50.2f), (187f, 51.8f), (181.1f, 49.2f));
        player.UseAt(180.06f, 48.4f, 2f, () => sim.Devices.Status[TowerTests.Device(sim.Level, Subway.Bell)].Opened);
        int rung = sim.Messages.Count;
        ChambersRun.Run(sim, 20f);
        output.WriteLine(string.Join(Environment.NewLine, sim.Messages));
        Assert.DoesNotContain(sim.Messages.Skip(rung), line => line.Contains("RING IT", StringComparison.Ordinal) || line.Contains("KETTLE", StringComparison.Ordinal));
        Assert.DoesNotContain(string.Empty, sim.Messages);
        Assert.True(sim.Messages.FindIndex(line => line.Contains("MIND THE VENTS", StringComparison.Ordinal)) is >= 0 and int told && told < sim.Messages.IndexOf("THE VENTS!"), "The vents came before the warning.");
    }

    [Fact]
    public void SettingOffAtOnce_StillHearsTheFirstWord_AndTheDarkSignalsAreSpokenOf()
    {
        GameSim sim = SubwayRun.NewSimAt("secret", new Vector3(5f, Subway.HallY, 25f));
        ChambersRun.Clear(sim, _ => false);
        ChambersRun.Run(sim, 5f);
        Assert.Contains(sim.Messages, line => line.Contains("GONE TO GROUND", StringComparison.Ordinal));

        foreach ((string clearance, bool said) in ((string, bool)[])[("secret", true), ("agent", false)])
        {
            GameSim south = SubwayRun.NewSimAt(clearance, new Vector3(100f, 0f, 16f));
            ChambersRun.Clear(south, _ => false);
            ChambersRun.Run(south, 5f);
            Assert.Equal(said, south.Messages.Any(line => line.Contains("SIGNALS ARE STILL DARK", StringComparison.Ordinal)));
        }
    }

    [Fact]
    public void TheOuterDoor_StaysOpen_WhileTheSignalsAreStillDark()
    {
        GameSim sim = SubwayRun.NewSimAt("secret", new Vector3(181.1f, 0f, 49.2f));
        ChambersRun.Clear(sim, _ => false);
        new TowerTests.Player(sim).UseAt(180.06f, 48.4f, 2f, () => sim.Devices.Status[TowerTests.Device(sim.Level, Subway.Bell)].Opened);
        ChambersRun.Run(sim, Subway.LocksSeconds + 2f);
        sim.Player.Place(sim.Level, new Vector3(176f, 0f, 50f), 0f);
        ChambersRun.Run(sim, Subway.InnerSeconds + 2f);
        Assert.False(sim.State.DoorLocked[Devices.DoorNear(sim.Level, Subway.QuillDoor, Subway.PlatformY)]);
    }

    [Fact]
    public void KilledByATrain_TheFormSaysTrain_AndByABlast_Blast()
    {
        // Gavin, 28 Dec 2026: "lost in field if hit by train says gunfire, it should say Train".
        GameSim sim = SubwayRun.NewSimAt("agent", new Vector3(48f, -0.38f, -2f));
        ChambersRun.Clear(sim, _ => false);
        Assert.Equal(string.Empty, sim.CauseOfDeath);
        ChambersRun.Run(sim, 60f, () => sim.PlayerDead);
        Assert.True(sim.PlayerDead);
        Assert.Equal("TRAIN", sim.CauseOfDeath);

        GameSim other = SubwayRun.NewSimAt("agent", new Vector3(168f, 0f, 50f));
        other.Explode(other.Player.Position + Vector3.UnitY, 6f, 100000f);
        Assert.True(other.PlayerDead);
        Assert.Equal(DeathCauses.Blast, other.CauseOfDeath);
    }

    [Fact]
    public void Quill_IsAfraidOfNobody()
    {
        GameSim sim = SubwayRun.NewSimAt("agent", new Vector3(168f, 0f, 50f), 90f * MathF.PI / 180f);
        ChambersRun.Run(sim, 2f);
        Assert.Equal(PersonState.Calm, sim.People.All.Single(person => person.Def.Id == Subway.Quill).State);
    }

    [Theory]
    [InlineData(true, 90f, true)]
    [InlineData(false, 90f, false)]
    [InlineData(true, 180f, false)]
    public void ATrain_WhitesOutTheGoggles_ForWhoeverLooksAtIt(bool goggles, float yaw, bool white)
    {
        GameSim sim = SubwayRun.NewSimAt("agent", new Vector3(28f, 0f, 0.8f), yaw * MathF.PI / 180f);
        ChambersRun.Clear(sim, _ => false);
        sim.Step(PlayerCommand.Idle with { Buttons = goggles ? CommandButtons.Gadget : CommandButtons.None }, SubwayRun.Step);
        float most = 0f;
        ChambersRun.Run(sim, 20f, () =>
        {
            most = MathF.Max(most, sim.WhiteOut);
            return false;
        });
        Assert.Equal(white, most > 0.5f);
    }

    [Fact]
    public void TheTins_RattleForWhoeverWalksThroughThem()
    {
        GameSim sim = SubwayRun.NewSimAt("agent", new Vector3(205f, 0f, 34.4f), MathF.PI);
        ChambersRun.Clear(sim, _ => false);
        ChambersRun.Run(sim, 2f);
        Assert.Equal(0, sim.Rattles);
        new TowerTests.Player(sim).Walk((205f, 41.6f));
        Assert.InRange(sim.Rattles, 1, 3);
    }

    [Fact]
    public void QuillHurt_IsNotATrackWorkerHarmed()
    {
        GameSim sim = SubwayRun.NewSim("agent");
        ChambersRun.Run(sim, 0.5f);
        sim.Figures.Hurt(ChambersRun.Figure(sim, Subway.Quill), 5f, sim.Seconds, null);
        ChambersRun.Run(sim, 0.5f);
        Assert.NotEqual(ObjectiveState.Failed, sim.Mission.StateOf("workers"));
        Assert.Equal(1, sim.Mission.Stats.CiviliansHarmed);
    }
}