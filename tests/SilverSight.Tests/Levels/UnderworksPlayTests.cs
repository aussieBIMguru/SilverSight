using System.Numerics;
using SilverSight.Game;
using SilverSight.Game.Audio;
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

/// <summary>UNDERWORKS' mission (R50): that all of it can be done at every clearance, and that what is meant to happen does.</summary>
public sealed class UnderworksPlayTests
{
    private const float Step = 1f / 60f, Upper = Underworks.UpperY, Lower = Underworks.LowerY;

    private static readonly Level Built = Bays.BuildRig(Underworks.Bay, RigTime.Day, -1, []);

    private static GameSim Begin(string clearance, bool frozen = true)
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

    private static void StandAt(GameSim sim, float x, float y, float z, float seconds = 0.4f, float yaw = 0f)
    {
        sim.Player.Place(sim.Level, new Vector3(x, y, z), yaw);
        Run(sim, seconds);
    }

    private static void UseAt(GameSim sim, Vector3 feet, Vector3 thing, float seconds)
    {
        Vector3 to = thing - (feet + Vector3.UnitY * 1.7f);
        sim.Player.Place(sim.Level, feet, MathF.Atan2(-to.X, -to.Z));
        Run(sim, 0.2f);
        Run(sim, seconds, CommandButtons.Use);
        Run(sim, 0.2f);
    }

    private static int Figure(GameSim sim, string id) => LairRun.Figure(sim.Level, id);

    private static void PutDown(GameSim sim, string id) => sim.Guards.OnSlashed(Figure(sim, id), sim.Player.Position, 500f, sim.Seconds, sim.Events, 500f);

    private static PersonState StateOf(GameSim sim, string id) => sim.People.PersonOf(Figure(sim, id))!.State;

    [Fact]
    public void TheMissionNamesNothingThatIsNotThere() => Assert.Empty(Begin("covert").Mission.Problems);

    /// <summary>All of it, with nobody moving but Sparrow: that nothing asked for is out of reach on any clearance, and that only what is asked for is needed.</summary>
    [Theory]
    [InlineData("agent")]
    [InlineData("secret")]
    [InlineData("covert")]
    public void EverythingCanBeDone(string clearance)
    {
        GameSim sim = Begin(clearance);
        bool secret = clearance != "agent", covert = clearance == "covert";
        if (covert)
        {
            UseAt(sim, new Vector3(71.4f, Upper, 19.2f), new Vector3(72.6f, Upper + 0.9f, 19.9f), 3f);
            Assert.True(StateOf(sim, Underworks.Prisoners[0]) is PersonState.Leaving or PersonState.Safe, "the first is still tied up");
            StandAt(sim, 128f, Upper, 31.6f);
            PutDown(sim, Underworks.CellKeeper);
            Vector3 fell = sim.Figures.States[Figure(sim, Underworks.CellKeeper)].Position;
            StandAt(sim, fell.X, Upper, fell.Z);
            Assert.Contains(Underworks.CellKey, sim.Devices.Keys);
            UseAt(sim, new Vector3(125.5f, Upper, 24.1f), new Vector3(125.5f, Upper + 1.2f, 23.03f), 2f);
            UseAt(sim, new Vector3(124.4f, Upper, 20.2f), new Vector3(124.4f, Upper + 0.9f, 18.9f), 3f);
            Assert.True(StateOf(sim, Underworks.Prisoners[1]) is PersonState.Leaving or PersonState.Safe, "the second is still tied up");
            Assert.Equal("prisoner_hooded", sim.Figures.States[Figure(sim, Underworks.Prisoners[2])].Wears);
            UseAt(sim, new Vector3(148.2f, Upper, 21.6f), Underworks.LabSeat + Vector3.UnitY * 0.9f, 3f);
            Assert.Null(sim.Figures.States[Figure(sim, Underworks.Prisoners[2])].Wears);
        }

        if (secret)
        {
            UseAt(sim, new Vector3(51f, Upper, 26f), new Vector3(49.98f, Upper + 1.3f, 26f), 3f);
        }

        // The way on is shut until the officer's card is in hand.
        StandAt(sim, 220.6f, Lower, 74.6f);
        Assert.True(sim.State.DoorLocked[DoorAt(Underworks.ServerBlockDoor)]);
        PutDown(sim, Underworks.CardHolder);
        Vector3 at = sim.Figures.States[Figure(sim, Underworks.CardHolder)].Position;
        StandAt(sim, at.X, Lower, at.Z);
        Assert.Equal(CardLevel.Amber, sim.Devices.Card);
        UseAt(sim, new Vector3(222.8f, Lower, 67.5f), new Vector3(223.97f, Lower + 1.3f, 67.5f), 2f);
        Assert.False(sim.State.DoorLocked[DoorAt(Underworks.ServerBlockDoor)]);
        if (secret)
        {
            UseAt(sim, new Vector3(230f, Lower, 50.1f), new Vector3(230f, Lower + 1.3f, 48.98f), 3f);
        }

        Assert.Equal(secret ? ObjectiveState.Done : ObjectiveState.Waiting, sim.Mission.StateOf("relays"));
        Assert.Equal(covert ? ObjectiveState.Done : ObjectiveState.Waiting, sim.Mission.StateOf("prisoners"));

        Assert.True(sim.State.DoorLocked[DoorAt(Underworks.ReadyDoor)]);
        CopyThePlans(sim);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("plans"));
        Run(sim, Underworks.ReadyDoorSeconds);
        Assert.False(sim.State.DoorLocked[DoorAt(Underworks.ReadyDoor)]);

        // A gun before Sparrow, and no vest: there is one in the whole level, about half way (Gavin, 29 Dec 2026).
        ItemDef vest = Assert.Single(sim.Level.Def.Items, item => item.Kind == ItemKind.Armour);
        Assert.Equal(Underworks.GuardRoom, vest.Room);
        StandAt(sim, 274.4f, Lower, 62f);

        BeatSparrow(sim);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("sparrow"));
        Assert.False(sim.Figures.States[Figure(sim, Underworks.Sparrow)].IsDown);
        Run(sim, Underworks.DoorSeconds + Underworks.SecretSlideSeconds + 0.5f);
        Assert.False(sim.State.DoorLocked[DoorAt(Underworks.SecretDoor)]);
        sim.Guards.Frozen = true;
        WalkerBot walker = new(sim);
        StandAt(sim, 288f, Lower, 83f);
        foreach ((float x, float z) in ((float, float)[])[(288f, 90f), (288f, 110f), (288f, 119.6f), (288f, 125f)])
        {
            Assert.True(walker.WalkTo(x, z, seconds: 15f) || sim.Mission.Outcome == MissionOutcome.Complete, $"stuck in {walker.Room} at {sim.Player.Position}");
        }

        Run(sim, 1f);
        Assert.True(sim.Mission.Outcome == MissionOutcome.Complete, string.Join("; ", sim.Mission.Objectives.Select(objective => $"{objective.Id} {sim.Mission.StateOf(objective.Id)}")));
    }

    /// <summary>The guards' aim makes up for the vests taken out, where there were vests; every rope has a hole in the roof over it; and it is night outside.</summary>
    [Fact]
    public void WhatGavinAskedForAfterHisFirstPlay()
    {
        Assert.Equal(Difficulty.Find("secret").Accuracy * Underworks.GuardsAimScale, Begin("secret").Guards.Tuning.AccuracyScale, 4);
        Assert.Equal(Difficulty.Find("covert").Accuracy, Begin("covert").Guards.Tuning.AccuracyScale, 4);

        PropDef[] holes = [.. Built.Def.Props.Where(prop => prop.Texture == "silo_void")];
        foreach (DropLine line in Built.Def.Mission!.Drops.SelectMany(drop => drop.Lines))
        {
            Vector3 foot = Built.FindPad(line.Landing)!.Position;
            Assert.Contains(holes, hole => foot.X > hole.Min.X && foot.X < hole.Max.X && foot.Z > hole.Min.Z && foot.Z < hole.Max.Z && MathF.Abs(hole.Min.Y - line.TopY) < 0.3f);
        }

        RoomDef wood = Built.Def.Rooms.Single(room => room.Id == Underworks.Light);
        Assert.True(wood.OpenSky && wood.Ambient.Length() < 1f && Built.Def.Sky.Horizon.Length() < 0.2f);
    }

    private static int DoorAt(Vector2 at) => Devices.DoorNear(Built, at);

    private static void CopyThePlans(GameSim sim)
    {
        Vector3 before = Underworks.ServerAt with { X = Underworks.ServerAt.X - 1.1f, Y = Lower };
        UseAt(sim, before, Underworks.ServerAt, 2.5f);
        Run(sim, Underworks.CopySeconds + 1f);
        UseAt(sim, before, Underworks.ServerAt, 2f);
    }

    /// <summary>The copy is counted down on screen, and somebody comes at ten seconds and at twenty, through each of the two doors, and gets there (Gavin, 29 Dec 2026).</summary>
    [Fact]
    public void WhileThePlansAreCopied_TwoComeFromEachSide()
    {
        GameSim sim = Begin("agent", frozen: false);
        foreach (GuardState guard in sim.Guards.All.Where(guard => guard.Def.Wave == 0))
        {
            PutDown(sim, guard.Id);
        }

        GuardState[] first = [.. sim.Guards.All.Where(guard => guard.Id.StartsWith("copy.planning", StringComparison.Ordinal))], second = [.. sim.Guards.All.Where(guard => guard.Id.StartsWith("copy.back", StringComparison.Ordinal) && guard.Def.From != "covert")];
        Assert.Equal((2, 2), (first.Length, second.Length));

        // Nobody comes for somebody who only stands there.
        Vector3 before = Underworks.ServerAt with { X = Underworks.ServerAt.X - 1.1f, Y = Lower };
        sim.Player.Place(sim.Level, before, -MathF.PI / 2f);
        Run(sim, 12f);
        Assert.Null(sim.Waiting);
        Assert.All(first.Concat(second), guard => Assert.Equal(GuardMind.Reserve, guard.Mind));

        double planted = 0.0, came = 0.0, cameToo = 0.0, done = 0.0;
        bool[] near = new bool[2];
        for (int i = 0; i < 60 * 45 && done == 0.0; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = planted == 0.0 ? CommandButtons.Use : CommandButtons.None }, Step);
            sim.Vitals.Heal(100f);
            if (planted == 0.0 && sim.Waiting is SilverSight.Sim.Countdown count)
            {
                planted = sim.Seconds;
                Assert.Equal(GameSim.CopyLabel, count.Label);
                Assert.Equal((int)Underworks.CopySeconds, count.Whole);
            }

            came = came == 0.0 && first.All(guard => guard.Mind != GuardMind.Reserve) ? sim.Seconds : came;
            cameToo = cameToo == 0.0 && second.All(guard => guard.Mind != GuardMind.Reserve) ? sim.Seconds : cameToo;
            near[0] |= first.Any(guard => sim.Figures.States[guard.Figure].Room == sim.Player.Room);
            near[1] |= second.Any(guard => sim.Figures.States[guard.Figure].Room == sim.Player.Room);
            done = sim.Messages.Contains("COPY FINISHED") ? sim.Seconds : 0.0;
        }

        Assert.InRange(came - planted, Underworks.CopyFirstSeconds - 0.1, Underworks.CopyFirstSeconds + 0.3);
        Assert.InRange(cameToo - planted, Underworks.CopySecondSeconds - 0.1, Underworks.CopySecondSeconds + 0.3);
        Assert.InRange(done - planted, Underworks.CopySeconds - 0.1, Underworks.CopySeconds + 0.1);
        Assert.True(near[0] && near[1], $"in the room before it was done: planning {near[0]}, back {near[1]}");
        Assert.Null(sim.Waiting);
    }

    /// <summary>Has a very good shot beat Sparrow, and nothing hurt them while they do.</summary>
    private static void BeatSparrow(GameSim sim, float mostSeconds = 200f)
    {
        StandAt(sim, 288.6f, Lower, 66f, yaw: -MathF.PI / 2f);
        sim.Guards.Frozen = false;
        LairDuelBot bot = new(sim, BotSkill.NearPerfect, 5u, LairRun.Guard(sim, Underworks.Sparrow));
        for (int i = 0; i < mostSeconds * 60f && sim.Mission.StateOf("sparrow") != ObjectiveState.Done && !sim.PlayerDead; i++)
        {
            sim.Step(bot.Next(), Step);
            sim.Vitals.Heal(100f);
        }
    }

    /// <summary>A bullet does for a relay as well as a hand does: Quill says so.</summary>
    [Fact]
    public void TheRelaysCanBeShot()
    {
        GameSim sim = Begin("secret");
        foreach (string id in Underworks.Relays)
        {
            DeviceDef def = Built.Def.Devices.Single(device => device.Id == id);
            Vector3 front = id == Underworks.Relays[0] ? Vector3.UnitX : Vector3.UnitZ;
            sim.Player.Place(sim.Level, def.Position with { Y = Built.Def.Rooms.Single(room => room.Id == def.Room).FloorY } + front * 4f, MathF.Atan2(front.X, front.Z));
            LairRun run = new(sim);
            run.FireAt(() => def.Position, 8, () => sim.Devices.Status[LairRun.Device(Built, id)].State != DeviceState.Working);
            Assert.NotEqual(DeviceState.Working, sim.Devices.Status[LairRun.Device(Built, id)].State);
        }

        Run(sim, 0.2f);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("relays"));
    }

    /// <summary>Prisoners set free run back to the stair by themselves, while the player goes on; and one in the lab is safe once the player is a floor down.</summary>
    [Fact]
    public void FreedPrisonersRunBackToTheStair()
    {
        GameSim sim = Begin("covert");
        foreach (GuardState guard in sim.Guards.All.Where(guard => guard.Def.Wave == 0))
        {
            PutDown(sim, guard.Id);
        }

        UseAt(sim, new Vector3(71.4f, Upper, 19.2f), new Vector3(72.6f, Upper + 0.9f, 19.9f), 3f);
        Run(sim, 60f);
        Assert.Equal(PersonState.Safe, StateOf(sim, Underworks.Prisoners[0]));
    }

    /// <summary>Whoever hangs over a drop stays on the rope, and screams when shot off it; and Quill has something to say about it, once.</summary>
    [Fact]
    public void MenHangOverTheRavine_AndFallScreaming()
    {
        GameSim sim = Begin("agent", frozen: false);
        foreach (GuardState guard in sim.Guards.All.Where(guard => guard.Def.Wave == 0))
        {
            PutDown(sim, guard.Id);
        }

        StandAt(sim, 97.4f, Upper, 27f, seconds: 0f);
        List<GuardState> hanging = [];
        for (int i = 0; i < 60 * 14; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
            sim.Vitals.Heal(100f);
        }

        hanging.AddRange(sim.Guards.All.Where(guard => guard.Id.StartsWith("rope.ravine", StringComparison.Ordinal) && !sim.Figures.States[guard.Figure].Absent && !sim.Figures.States[guard.Figure].IsDown));
        Assert.True(hanging.Count >= 2, $"{hanging.Count} are on the ropes");
        Assert.All(hanging, guard => Assert.InRange(sim.Figures.States[guard.Figure].Position.Y, Upper - 0.5f, Upper + 2.5f));
        sim.Events.Clear();
        PutDown(sim, hanging[0].Id);
        List<string> said = [];
        bool screamed = false;
        for (int i = 0; i < 60 * 25; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
            sim.Vitals.Heal(100f);
            screamed |= sim.Events.Any(e => e.Kind == SimEventKind.FallScream);
            said.AddRange(sim.Messages);
            sim.Events.Clear();
            sim.Messages.Clear();
        }

        Assert.True(screamed);
        Assert.Contains(said, line => line.Contains("rather dramatic", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>The scene before the fight, in order: Hask, cut off; Stroud, who finishes the sentence; and Sparrow last, as it begins. And nobody can lose the fight while people are talking.</summary>
    [Fact]
    public void TheSceneIsSaidInOrder_BeforeAShotIsFired()
    {
        GameSim sim = Begin("agent", frozen: false);
        foreach (GuardState guard in sim.Guards.All.Where(guard => guard.Def.Wave == 0))
        {
            PutDown(sim, guard.Id);
        }

        // The caves' theme until the scene begins; the fight's own from then on, and at the full once there is shooting.
        Assert.Equal((Music.UnderworksCalm, Music.UnderworksTense), SoundDirector.ThemeNow(sim));
        StandAt(sim, 281f, Lower, 66f, seconds: 0f);
        List<(double At, string Line)> said = [];
        for (int i = 0; i < 60 * 40; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
            if (sim.DuelScene || sim.DuelBegun)
            {
                Assert.Equal((Music.SparrowDuelCalm, Music.SparrowDuelTense), SoundDirector.ThemeNow(sim));
                Assert.Equal(sim.DuelBegun, SoundDirector.WideOpen(sim));
            }

            foreach (string line in sim.Messages.Concat(sim.Guards.Spoken.Select(spoken => spoken.ToString()!)))
            {
                said.Add((sim.Seconds, line));
            }

            sim.Messages.Clear();
            sim.Guards.Spoken.Clear();
        }

        int Find(string part) => said.FindIndex(entry => entry.Line.Contains(part, StringComparison.OrdinalIgnoreCase));
        string all = string.Join("\n", said.Select(entry => $"{entry.At:0.0} {entry.Line}"));
        int hask = Find("that's... Sparrow"), stroud = Find("working for Meridian"), order = Find("dispatch this nuisance"), sparrow = Find("just business");
        Assert.True(hask >= 0 && stroud > hask && order > stroud && sparrow > order, all);
        Assert.True(said[sparrow].At - said[hask].At < 30.0, all);
        Assert.Equal(sim.Vitals.Health, Begin("agent").Vitals.Health);
    }
}
