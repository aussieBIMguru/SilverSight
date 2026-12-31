using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>What comes at you in SIEGE (R41): the two window ambushes, the ground floor's two receptions, the parties, and somewhere on every stage for a trip bomb.</summary>
public sealed class SiegeRuleTests(ITestOutputHelper output)
{
    private const float Step = WalkerBot.Step, Deg = MathF.PI / 180f;

    /// <summary>A sim with the player somewhere, and only some of the guards in it.</summary>
    private static GameSim At(Vector3 where, float yawDegrees, Func<GuardState, bool> stay, Difficulty? difficulty = null, bool shoots = false, IReadOnlyList<WeaponDefinition>? loadout = null)
    {
        GameSim sim = new(
            SiegeRun.Build(), where, yawDegrees * Deg, loadout: loadout, difficulty: difficulty ?? Difficulty.SecretAgent, guardTuning: GuardTuning.Default with { Shoots = shoots });
        foreach (GuardState guard in sim.Guards.All.Where(guard => !stay(guard)))
        {
            sim.Figures.States[guard.Figure].Health = 0f;
            sim.Figures.States[guard.Figure].Absent = true;
        }

        return sim;
    }

    private static void Wait(GameSim sim, float seconds, Func<bool>? until = null)
    {
        for (int i = 0; i < seconds * 60f && until?.Invoke() != true; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }
    }

    private static int Out(GameSim sim, int wave) => sim.Guards.All.Count(guard => guard.Wave == wave && guard.Mind != GuardMind.Reserve && !sim.Figures.States[guard.Figure].Absent);

    /// <summary>How far off the way the player looks the nearest of a wave's windows is, in degrees.</summary>
    private static float NearestWindow(GameSim sim, float[] windows) => windows.Min(x =>
    {
        Vector2 to = Vector2.Normalize(new Vector2(x - sim.Player.Position.X, -sim.Player.Position.Z)), look = new(-MathF.Sin(sim.Player.Yaw), -MathF.Cos(sim.Player.Yaw));
        return MathF.Acos(Math.Clamp(Vector2.Dot(to, look), -1f, 1f)) / Deg;
    });

    [Theory]
    [InlineData("agent", 2, 3)]
    [InlineData("secret", 3, 4)]
    [InlineData("covert", 3, 4)]
    public void BothAmbushes_AreSprungOnTheWayThrough_WithTheirWindowsInView(string clearance, int byIndex, int byTyping)
    {
        // Along the only way on, at a run, as a player who knows nothing would. Neither can be missed.
        GameSim sim = At(new Vector3(6.6f, Archive.SecondY, 5.5f), -90f, guard => guard.Wave is Siege.IndexWave or Siege.TypingWave, Difficulty.Find(clearance));
        WalkerBot bot = new(sim);
        float off = 180f;
        foreach ((float x, float z) in SiegeRun.SecondToChief[4..9])
        {
            for (int i = 0; i < 600 && !bot.WalkTo(x, z, seconds: Step) && !sim.PlayerDead; i++)
            {
                off = sim.BreachesSprung == 0 ? NearestWindow(sim, Siege.IndexWindows) : off;
            }
        }

        Assert.Equal(1, sim.BreachesSprung);
        Assert.InRange(off, 0f, 90f);
        Assert.Equal(byIndex, Out(sim, Siege.IndexWave));
        Assert.Equal(0, Out(sim, Siege.TypingWave));

        GameSim below = At(new Vector3(5f, Archive.FirstY, 12.5f), 0f, guard => guard.Wave == Siege.TypingWave, Difficulty.Find(clearance));
        bot = new WalkerBot(below);
        off = 180f;
        foreach ((float x, float z) in SiegeRun.FirstToBack[..4])
        {
            for (int i = 0; i < 600 && !bot.WalkTo(x, z, seconds: Step); i++)
            {
                off = below.BreachesSprung == 0 ? NearestWindow(below, Siege.TypingWindows) : off;
            }
        }

        Assert.Equal(1, below.BreachesSprung);
        Assert.InRange(off, 0f, 90f);
        Assert.Equal(byTyping, Out(below, Siege.TypingWave));
        Wait(below, 4f);
        Assert.All(below.Guards.All.Where(guard => guard.Wave == Siege.TypingWave && !below.Figures.States[guard.Figure].Absent), guard => Assert.Equal(
            Archive.Typing, below.Level.Rooms[below.Figures.States[guard.Figure].Room].Def.Id));
    }

    [Fact]
    public void WithYourBackToTheWindows_TheyWait_ForAsLongAsItTakes()
    {
        GameSim sim = At(new Vector3(5f, Archive.FirstY, 9f), 180f, guard => guard.Wave == Siege.TypingWave);
        Wait(sim, GameSim.BreachWaitSeconds * 3f);
        Assert.Equal(0, sim.BreachesSprung);
        Assert.Equal(0, sim.BreachesCalledOff);
        sim.Step(PlayerCommand.Idle with { LookYaw = MathF.PI }, Step);
        Wait(sim, 0.1f);
        Assert.Equal(1, sim.BreachesSprung);
    }

    [Fact]
    public void WhileSomebodyFreedIsInTheRoom_NobodyComesInOnThem()
    {
        GameSim sim = At(new Vector3(5f, Archive.FirstY, 9f), 0f, guard => guard.Wave == Siege.TypingWave);
        int figure = sim.People.All.Single(person => person.Def.Id == Siege.Marsh).Figure;
        sim.Figures.Place(figure, new Vector3(8.8f, Archive.FirstY, 9.4f), 0f, sim.Level.RoomIndex(Archive.Typing));
        Wait(sim, 6f);
        Assert.Equal(0, sim.BreachesSprung);
        sim.Figures.Place(figure, new Vector3(8.8f, Archive.FirstY, 12.5f), 0f, sim.Level.RoomIndex(Siege.FirstWest));
        Wait(sim, 0.1f);
        Assert.Equal(1, sim.BreachesSprung);
    }

    [Theory]
    [InlineData("agent", false, 4)]
    [InlineData("secret", false, 6)]
    [InlineData("secret", true, 6)]
    [InlineData("covert", true, 6)]
    public void TheGroundFloor_IsReadyForYou_UnlessTheSurveillanceIsRunning(string clearance, bool restarted, int men)
    {
        GameSim sim = At(new Vector3(30.9f, Archive.BelowY, 3.2f), 180f, guard => guard.Wave is Siege.UnwarnedWave or Siege.ReadyWave, Difficulty.Find(clearance));
        sim.Devices.Status[TowerTests.Device(sim.Level, Siege.Surveillance)].Opened = restarted;
        Wait(sim, 0.2f);
        Assert.True(sim.ReceptionPosted);
        Assert.Equal(restarted, sim.ReceptionUnwarned);
        Assert.Equal(restarted ? men : 0, Out(sim, Siege.UnwarnedWave));
        Assert.Equal(restarted ? 0 : men, Out(sim, Siege.ReadyWave));

        // Unwarned, none of them is looking the way you come from, and you can stand up in the post room unseen.
        sim.Player.Place(sim.Level, new Vector3(28.4f, 0f, 4.4f), 90f * Deg);
        Wait(sim, 3f);
        GuardState[] here = [.. sim.Guards.All.Where(guard => guard.Mind is not (GuardMind.Reserve or GuardMind.Down))];
        Assert.DoesNotContain(here, guard => guard.HasSpotted);
        Assert.All(here, guard => Assert.Equal(!restarted, guard.Wary));
        Assert.DoesNotContain(here, guard => sim.Level.Rooms[sim.Figures.States[guard.Figure].Room].Def.Id == Archive.Post);
    }

    [Fact]
    public void TheMonitorsAreDead_UntilTheSurveillanceIsRestarted_OnAgentToo()
    {
        GameSim sim = At(new Vector3(7.6f, Archive.BelowY, 16.2f), 180f, _ => false, Difficulty.Agent);
        bool Shown(string id) => !sim.State.PropGone[Enumerable.Range(0, sim.Level.Props.Count).Single(i => sim.Level.Props[i].Def.Id == id)];
        Wait(sim, 0.1f);
        Assert.True(Shown("watch.monitors.dark"));
        Assert.False(Shown("watch.monitors.lit"));
        new TowerTests.Player(sim).UseAt(7.6f, 17.28f, Siege.SurveillanceSeconds + 1f, () => sim.Devices.Status[TowerTests.Device(sim.Level, Siege.Surveillance)].Opened);
        Wait(sim, 0.1f);
        Assert.False(Shown("watch.monitors.dark"));
        Assert.True(Shown("watch.monitors.lit"));
    }

    /// <summary>
    /// A place on each stage to lay a trip bomb (the feet, and the way to face the wall), where the player
    /// then goes, and who comes through it: men on their rounds, or men who heard something, or a party.
    /// </summary>
    public static TheoryData<string, float[], float, float[], string[], bool> BombSpots => new()
    {
        { "the roof: the stair's door", [8.6f, Archive.RoofY, 14.7f], 0f, [1f, Archive.SecondY, 16f], ["roof.1", "roof.2"], true },
        { "the second floor's corridor", [3.6f, Archive.SecondY, 12.5f], 0f, [6.4f, Archive.SecondY, 5.5f], ["second.w"], false },
        { "the first floor's corridor", [18f, Archive.FirstY, 12.5f], 0f, [23.6f, Archive.FirstY, 6f], ["first.e"], false },
        { "the back stair", [21f, Archive.FirstY, 16f], 90f, [20.6f, Archive.BelowY, 12.5f], ["party.back.1", "party.back.2"], false },
        { "below stairs", [13.5f, Archive.BelowY, 12.4f], 180f, [15f, Archive.BelowY, 9f], ["below.1"], false },
        { "the way into the stacks", [26.9f, Archive.TopTierY, 18.8f], -90f, [15f, Archive.StacksY, 7.8f], ["party.stacks.1", "party.stacks.2"], false },
        { "the ground floor: the post room's door", [20.55f, 0f, 5.4f], 0f, [27.6f, 0f, 8f], ["ground.b.1", "ground.b.2", "ground.b.4"], true },
    };

    [Theory]
    [MemberData(nameof(BombSpots))]
    public void EveryStage_HasSomewhereForATripBomb_ThatSomebodyWalksInto(string stage, float[] lay, float yaw, float[] then, string[] comes, bool called)
    {
        GameSim sim = At(new Vector3(lay[0], lay[1], lay[2]), yaw, guard => comes.Contains(guard.Id), loadout: [Arsenal.TripBomb]);
        sim.Guards.Frozen = true;
        Wait(sim, 1f);
        Assert.True(sim.TripPreview(out TripBombState bomb), $"No bomb can be laid at {stage}.");
        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Fire }, Step);
        Wait(sim, 0.1f);
        Assert.Single(sim.TripBombs);
        sim.Player.Place(sim.Level, new Vector3(then[0], then[1], then[2]), 0f);
        Wait(sim, GameSim.TripArmSeconds + 0.2f);
        Assert.Single(sim.TripBombs);
        sim.Guards.Frozen = false;
        if (comes[0].StartsWith("ground.", StringComparison.Ordinal))
        {
            sim.Guards.CallOut(Siege.ReadyWave);
        }

        if (comes[0].StartsWith("party.stacks", StringComparison.Ordinal))
        {
            sim.Guards.SendWave(Siege.StacksWave, sim.Player.Position, sim.Player.Room, sim.Events);
        }

        double from = sim.Seconds;
        bool blew = false;
        for (int i = 0; i < 40 * 60 && !blew; i++)
        {
            if (called && i % 300 == 0)
            {
                // A shot from beside it, by somebody who then got out of sight.
                Vector3 beside = new(lay[0], lay[1] + 1f, lay[2]);
                sim.Guards.OnNoise(beside, sim.Level.FindRoom(beside, sim.Player.Room), 60f, gunshot: true);
            }

            sim.Step(PlayerCommand.Idle, Step);
            blew = sim.Events.Any(e => e.Kind == SimEventKind.Explosion);
            sim.Events.Clear();
        }

        Assert.True(blew, $"Nobody walked into it at {stage}: " + string.Join("; ", sim.Guards.All.Where(guard => comes.Contains(guard.Id)).Select(guard => $"{guard.Id} {guard.Mind} at {sim.Figures.States[guard.Figure].Position}")));
        Assert.Contains(sim.Guards.All, guard => comes.Contains(guard.Id) && sim.Figures.States[guard.Figure].Health <= 0f);
        Assert.False(sim.PlayerDead);
        output.WriteLine($"{stage}: {sim.Seconds - from:0.0} s, beam {Vector3.Distance(bomb.Position, bomb.End):0.0} m, "
            + $"{comes.Count(id => sim.Figures.States[sim.Guards.All.Single(guard => guard.Id == id).Figure].Health <= 0f)} of {comes.Length} down.");
    }

    [Fact]
    public void ThePartyOnTheBackStair_ComesDownBehindYou_WithNobodySeeingItAppear()
    {
        GameSim sim = At(new Vector3(28.5f, 0f, 14.9f), 90f, guard => guard.Wave == Siege.BackStairWave);
        TowerTests.Player player = new(sim);
        player.Walk((21f, 14.9f));
        Assert.Equal(0, sim.PartiesOut);
        player.Walk((21f, 12.5f));
        Assert.Equal(1, sim.PartiesOut);
        FigureState first = sim.Figures.States[sim.Guards.All.Single(guard => guard.Id == "party.back.1").Figure];
        Assert.True(first.Position.Y > Archive.SecondY - 2f);
        Wait(sim, 30f, () => first.Position.Y < Archive.BelowY + 0.5f);
        Assert.True(first.Position.Y < Archive.BelowY + 0.5f, $"He had only got to {first.Position}.");
    }
}
