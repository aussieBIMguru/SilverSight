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

namespace SilverSight.Tests.Levels;

/// <summary>What the first hostile review of UNDERWORKS found (R50), a test for each.</summary>
public sealed class UnderworksReviewTests
{
    private const float Step = 1f / 60f, Lower = Underworks.LowerY, FacingEast = -MathF.PI / 2f;

    private static readonly Level Built = Bays.BuildRig(Underworks.Bay, RigTime.Day, -1, []);

    private static GameSim Begin(string clearance, bool frozen)
    {
        GameSim sim = Bays.NewSim(Built, Underworks.Bay, Difficulty.Find(clearance), seed: 7u);
        sim.Guards.Frozen = frozen;
        sim.Step(PlayerCommand.Idle, Step);
        return sim;
    }

    private static void Run(GameSim sim, float seconds, CommandButtons hold = CommandButtons.None)
    {
        for (int i = 0; i < seconds * 60f; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = hold }, Step);
        }
    }

    private static FigureState BodyOf(GameSim sim, string id) => sim.Figures.States[LairRun.Figure(sim.Level, id)];

    private static void Hit(GameSim sim, string id, Vector3 from, float damage, float knock) =>
        sim.Guards.OnSlashed(LairRun.Figure(sim.Level, id), from, damage, sim.Seconds, sim.Events, knock);

    /// <summary>Puts down everybody who is not waiting to be sent for, but for one.</summary>
    private static void ClearTheWay(GameSim sim, string? but = null)
    {
        foreach (GuardState guard in sim.Guards.All.Where(guard => guard.Def.Wave == 0 && guard.Id != but))
        {
            Hit(sim, guard.Id, sim.Player.Position, 500f, 0f);
        }
    }

    /// <summary>A man hit on the brink stays on it. The amber card went to the bottom of the chasm with the officer who had it, and the mission with it.</summary>
    [Fact]
    public void NobodyIsKnockedOverTheEdge()
    {
        GameSim sim = Begin("agent", frozen: false);
        ClearTheWay(sim, Underworks.CardHolder);
        int figure = LairRun.Figure(sim.Level, Underworks.CardHolder);
        Vector3 brink = new(216.1f, Lower, 64f);
        for (int i = 0; i < 6; i++)
        {
            // A blast behind him, each time as he stands on the very edge.
            sim.Figures.Place(figure, brink, 0f, sim.Level.FindRoom(brink + Vector3.UnitY * 0.5f, -1));
            sim.Guards.OnBlast(figure, brink + Vector3.UnitX * 2f, died: false, sim.Events);
            Run(sim, 0.6f);
            FigureState body = BodyOf(sim, Underworks.CardHolder);
            Assert.True(body.Position.Y > Lower - 0.5f, $"he went over, to {body.Position}");

            // Nor left with his heels on the brink and the rest of him over the drop: his next step took him down it.
            Assert.DoesNotContain(Built.Rooms[body.Room].Def.Id, Underworks.Chasms);
        }
    }

    /// <summary>And if he ends up down there all the same, the card lies where he last stood.</summary>
    [Fact]
    public void ACardIsNeverLostDownTheChasm()
    {
        GameSim sim = Begin("agent", frozen: true);
        Run(sim, 0.2f);
        Vector3 stood = BodyOf(sim, Underworks.CardHolder).Position;
        int pit = Built.RoomIndex(Underworks.Chasms[^2]);
        Assert.True(pit >= 0);
        RoomDef under = Built.Rooms[pit].Def;
        Vector3 bottom = new(under.Outline.Average(corner => corner.X), under.FloorY, under.Outline.Average(corner => corner.Y));
        sim.Figures.Place(LairRun.Figure(sim.Level, Underworks.CardHolder), bottom, 0f, pit);
        Run(sim, 0.1f);
        Hit(sim, Underworks.CardHolder, bottom, 500f, 0f);
        Run(sim, 0.2f);
        sim.Player.Place(sim.Level, stood, 0f);
        Run(sim, 0.5f);
        Assert.Equal(CardLevel.Amber, sim.Devices.Card);
    }

    /// <summary>Sparrow's helpers trouble somebody who stands well back from the drop, on the easiest clearance too.</summary>
    [Fact]
    public void TheHelpersReachWhoeverStandsBack()
    {
        GameSim sim = Begin("agent", frozen: false);
        ClearTheWay(sim);
        sim.Player.Place(sim.Level, new Vector3(285f, Lower, 67.4f), FacingEast);
        LairDuelBot bot = new(sim, BotSkill.NearPerfect with { Strafes = false }, 5u, LairRun.Guard(sim, Underworks.Sparrow));
        HashSet<int> helpers = [.. sim.Guards.All.Where(guard => guard.Id.StartsWith("round.", StringComparison.Ordinal)).Select(guard => guard.Figure)];
        int fired = 0;
        for (int i = 0; i < 60 * 150 && !sim.DuelBeaten; i++)
        {
            // It fights until the ropes come, and then only stands there.
            sim.Step(sim.DuelBegun && sim.DuelRound < 2 ? bot.Next() : PlayerCommand.Idle, Step);
            sim.Vitals.Heal(100f);
            fired += sim.Events.Count(e => e.Kind == SimEventKind.GuardFired && helpers.Contains(e.Subject));
            sim.Events.Clear();
        }

        Assert.True(fired >= 10, $"they fired {fired} times");
    }

    /// <summary>Straight in after the copy, with half the radio still waiting: the scene is said in its own time all the same, and nothing else over it.</summary>
    [Fact]
    public void TheSceneKeepsTheAir_HoweverMuchWasWaiting()
    {
        GameSim sim = Begin("agent", frozen: false);
        ClearTheWay(sim);
        foreach (Vector3 stop in (Vector3[])[new(17f, Underworks.UpperY, 3f), new(72f, Underworks.UpperY, 9.4f), new(126.5f, Underworks.UpperY, 26f), new(166f, Lower, 66f), new(262f, Lower, 66f), new(272f, Lower, 64f)])
        {
            sim.Player.Place(sim.Level, stop, FacingEast);
            Run(sim, 0.4f);
        }

        sim.Messages.Clear();
        sim.Player.Place(sim.Level, new Vector3(281f, Lower, 66f), FacingEast);
        List<string> said = [];
        for (int i = 0; i < 60 * 40 && !sim.DuelBegun; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
            said.AddRange(sim.Messages.Where(line => line.StartsWith(Mission.RadioPrefix, StringComparison.Ordinal)));
            sim.Messages.Clear();
        }

        string all = string.Join("\n", said);
        Assert.True(said.Count == 4, all);
        Assert.Contains("SPARROW! WHY", said[0], StringComparison.OrdinalIgnoreCase);
        Assert.Contains("DISPATCH THIS NUISANCE", said[3], StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Withdrawn, Sparrow is out of sight: from nowhere on our side of the drop can either place be seen.</summary>
    [Fact]
    public void WhereSparrowWaitsCannotBeSeen()
    {
        GameSim sim = Begin("agent", frozen: true);
        RoomDef near = Built.Def.Rooms.Single(room => room.Id == Underworks.ArenaNear);
        int room = Built.RoomIndex(near.Id);
        float x0 = near.Outline.Min(corner => corner.X) + 0.4f, x1 = near.Outline.Max(corner => corner.X) - 0.3f, z0 = near.Outline.Min(corner => corner.Y) + 0.4f, z1 = near.Outline.Max(corner => corner.Y) - 0.4f;
        foreach (string way in Built.Def.Mission!.Duel!.Ways)
        {
            Vector3 stands = Built.FindPad(way)!.Position;
            for (float x = x0; x <= x1; x += 0.75f)
            {
                for (float z = z0; z <= z1; z += 0.75f)
                {
                    foreach (float height in (float[])[0.9f, 1.3f, 1.75f])
                    {
                        Assert.False(Built.HasLineOfSight(sim.State, new Vector3(x, Lower + 1.7f, z), stands + Vector3.UnitY * height, room), $"{way} can be seen from {x:0.0}, {z:0.0}");
                    }
                }
            }
        }
    }

    /// <summary>What sends men down the ropes lies on solid ground, never on a bridge with nothing to get behind (D-404).</summary>
    [Fact]
    public void NobodyIsSentForWhileThePlayerIsOnABridge()
    {
        foreach (DropDef drop in Built.Def.Mission!.Drops.Where(drop => drop.Box.Length == 4))
        {
            foreach (RoomDef bridge in Built.Def.Rooms.Where(room => room.Id.Contains("bridge", StringComparison.Ordinal) && room.Id != Underworks.BridgePier))
            {
                float x0 = bridge.Outline.Min(corner => corner.X), x1 = bridge.Outline.Max(corner => corner.X), z0 = bridge.Outline.Min(corner => corner.Y), z1 = bridge.Outline.Max(corner => corner.Y);
                bool overlaps = drop.Box[0] < x1 - 0.05f && drop.Box[2] > x0 + 0.05f && drop.Box[1] < z1 && drop.Box[3] > z0;
                Assert.False(overlaps, $"wave {drop.Wave} is sent for from {bridge.Id}, x {x0} to {x1}");
            }
        }
    }

    /// <summary>Everything there is to throw, and a blade, from the first moment of the scene to the end: Sparrow is never down, never dead, and the fight is still won in its three rounds.</summary>
    [Fact]
    public void NothingPutsSparrowDown()
    {
        GameSim sim = Begin("agent", frozen: false);
        ClearTheWay(sim);
        sim.Player.Place(sim.Level, new Vector3(288.6f, Lower, 66f), FacingEast);
        int figure = LairRun.Figure(sim.Level, Underworks.Sparrow);
        LairDuelBot bot = new(sim, BotSkill.NearPerfect, 5u, LairRun.Guard(sim, Underworks.Sparrow));
        for (int i = 0; i < 60 * 200 && !sim.DuelBeaten; i++)
        {
            sim.Step(sim.DuelBegun ? bot.Next() : PlayerCommand.Idle, Step);
            sim.Vitals.Heal(100f);
            FigureState body = sim.Figures.States[figure];
            if (i % 90 == 30 && !body.Absent)
            {
                sim.Explode(body.Position + Vector3.UnitX, 6f, 400f);
                Hit(sim, Underworks.Sparrow, body.Position - Vector3.UnitX, 500f, 500f);
                sim.Guards.OnStruck(figure, body.Position - Vector3.UnitX, sim.Seconds, sim.Events, certain: true);
            }

            Assert.False(body.IsDown, $"down at {sim.Seconds:0.0} s, in round {sim.DuelRound}, scene {sim.DuelScene}");
            Assert.True(body.IsAlive);
        }

        Assert.True(sim.DuelBeaten, $"not over after {sim.Seconds:0} s, in round {sim.DuelRound}");
    }

    /// <summary>Out of the arena again in the middle of the scene, or of the fight, and back: it still goes on to its end.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void LeavingTheArenaBreaksNothing(bool inTheFight)
    {
        GameSim sim = Begin("agent", frozen: false);
        ClearTheWay(sim);
        sim.Player.Place(sim.Level, new Vector3(288.6f, Lower, 66f), FacingEast);
        Run(sim, inTheFight ? Underworks.SceneSeconds + 6f : 5f);
        Assert.Equal(inTheFight, sim.DuelBegun);
        sim.Player.Place(sim.Level, new Vector3(272f, Lower, 68f), FacingEast);
        for (int i = 0; i < 60 * 30; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
            sim.Vitals.Heal(100f);
        }

        sim.Player.Place(sim.Level, new Vector3(288.6f, Lower, 66f), FacingEast);
        LairDuelBot bot = new(sim, BotSkill.NearPerfect, 5u, LairRun.Guard(sim, Underworks.Sparrow));
        for (int i = 0; i < 60 * 200 && !sim.DuelBeaten; i++)
        {
            sim.Step(sim.DuelBegun ? bot.Next() : PlayerCommand.Idle, Step);
            sim.Vitals.Heal(100f);
        }

        Assert.True(sim.DuelBeaten, $"not over after {sim.Seconds:0} s, in round {sim.DuelRound}");
    }

    /// <summary>A grenade does for the relays as well as a hand does; and the server, its reader and the plans live through one.</summary>
    [Fact]
    public void ABlastDoesForTheRelays_AndNotForThePlans()
    {
        GameSim sim = Begin("secret", frozen: true);
        foreach (string id in (string[])[.. Underworks.Relays, "server.reader", Underworks.Server])
        {
            DeviceDef def = Built.Def.Devices.Single(device => device.Id == id);
            RoomDef room = Built.Def.Rooms.Single(room => room.Id == def.Room);
            Vector3 middle = new(room.Outline.Average(corner => corner.X), def.Position.Y, room.Outline.Average(corner => corner.Y));
            sim.Explode(def.Position + Vector3.Normalize(middle - def.Position) * 0.8f, 6f, 300f);
            Run(sim, 0.2f);
            bool works = sim.Devices.Status[LairRun.Device(Built, id)].State == DeviceState.Working;
            Assert.Equal(!Underworks.Relays.Contains(id), works);
        }

        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("relays"));
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("plans"));
    }

    /// <summary>A prisoner killed fails that objective, and the screen says so. The mission plays on, as after nearly every failure.</summary>
    [Fact]
    public void KillingAPrisonerFailsTheObjective_AndSaysSo()
    {
        GameSim sim = Begin("covert", frozen: true);
        sim.Messages.Clear();
        sim.Figures.Hurt(LairRun.Figure(sim.Level, Underworks.Prisoners[2]), 1000f, sim.Seconds, sim.Events);
        Run(sim, 0.5f);
        Assert.Equal(ObjectiveState.Failed, sim.Mission.StateOf("prisoners"));
        Assert.Contains(sim.Messages, line => line.Contains("FREE ALL THREE PRISONERS", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>The guns on our side of the arena can be walked to and are taken, and are worth something to whoever has the same already.</summary>
    [Theory]
    [InlineData("arena.rifle")]
    [InlineData("arena.krieg")]
    public void TheSpareGunsCanBeReached(string id)
    {
        GameSim sim = Begin("covert", frozen: true);
        ItemDef gun = Built.Def.Items.Single(item => item.Id == id);
        sim.Player.Place(sim.Level, new Vector3(288f, Lower, 68f), 0f);
        WalkerBot walker = new(sim);
        walker.WalkTo(gun.Position.X, gun.Position.Z, seconds: 15f);
        int index = Built.Def.Items.ToList().IndexOf(gun);
        Assert.True(sim.Devices.ItemTaken[index], $"{id} was not taken from {sim.Player.Position}");

        // There is another by and by, but not while the player stands over the place.
        Run(sim, Underworks.SpareGunSeconds + 1f);
        Assert.True(sim.Devices.ItemTaken[index], "it came back under the player's hand");
        sim.Player.Place(sim.Level, new Vector3(288f, Lower, 68f), 0f);
        Run(sim, 0.2f);
        Assert.False(sim.Devices.ItemTaken[index], $"{id} never came back");
    }
}
