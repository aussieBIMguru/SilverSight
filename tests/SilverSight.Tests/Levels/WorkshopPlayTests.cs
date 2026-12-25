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
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>
/// WORKSHOP played through by a scripted player with everyone in it (R32, rewritten in R34 for six waves
/// in pairs, the gadgets Quill finishes part way through, and Quill seen to the car). It is kept alive,
/// and a man who has had sight of it for a set time goes down: so it says the mission can be done at
/// each clearance and how its time is spent, not whether a person would win it. Whether one would is
/// <see cref="WorkshopFightTests"/>. And the test that every trap is in the way of a wave.
/// </summary>
public sealed class WorkshopPlayTests(ITestOutputHelper output)
{
    /// <summary>
    /// The most of the siege the scripted player may spend with nothing to do, as a share of it (for a
    /// quick hand, who puts a man down in two seconds and so runs out of men, and for a slower one);
    /// and the longest it may go at one stretch, in seconds. SAFEHOUSE's siege was 200 idle seconds in
    /// 240, in stretches of half a minute and more: "mostly waiting". "Nothing to do" is stood where
    /// the last lot was announced from, with nobody in sight and no errand in hand.
    /// </summary>
    public const float MostIdleShare = 0.4f, MostIdleShareSlowHand = 0.25f, LongestIdleSeconds = 9f;

    [Theory]
    [InlineData("agent", WorkshopFight.QuickHandSeconds)]
    [InlineData("secret", WorkshopFight.QuickHandSeconds)]
    [InlineData("covert", WorkshopFight.QuickHandSeconds)]
    [InlineData("agent", WorkshopFight.SlowHandSeconds)]
    [InlineData("secret", WorkshopFight.SlowHandSeconds)]
    public void AScriptedPlayer_HoldsTheArch_SetsTheTraps_SeesQuillToTheCar_AndIsNeverLongWithNothingToDo(string difficulty, float engageSeconds)
    {
        WorkshopFightTests.Played played = WorkshopFightTests.Play(difficulty, null, 0u, engageSeconds);
        WorkshopFight run = played.Run;
        GameSim sim = played.Sim;
        WorkshopFightTests.Report(output, $"{difficulty}, a fight of {engageSeconds:0} s a man", played, said: true);
        string said = string.Join('\n', run.Said);
        Assert.True(played.Won, $"Not finished: {sim.Mission.Outcome} {played.Why}, at {sim.Player.Position} after {sim.Seconds:0} s.\n{said}");
        Assert.Equal(4, sim.Devices.TrapsSet);
        Assert.True(sim.TrapsSprung >= 2, $"Only {sim.TrapsSprung} traps were sprung.");
        Assert.Equal(difficulty == "agent" ? ObjectiveState.Waiting : ObjectiveState.Done, sim.Mission.StateOf("envelope"));

        // About four minutes, and not a minute and a half (R32: 85 to 95 s).
        Assert.InRange(played.Siege, 120f, 250f);
        Assert.InRange(played.Seconds, 150f, 280f);

        // Never long with nothing to do: in all, and at any one stretch.
        float share = engageSeconds > WorkshopFight.QuickHandSeconds ? MostIdleShareSlowHand : MostIdleShare;
        Assert.True(run.Idle <= played.Siege * share, $"Nothing to do for {run.Idle:0} s of a {played.Siege:0} s siege.");
        Assert.True(run.LongestIdle <= LongestIdleSeconds, $"Nothing to do for {run.LongestIdle:0.0} s at a stretch.");

        // Quill was at the car when it ended, and Marsh had said both her lines, the last of them last.
        Assert.Contains(Workshop.MarshLine, run.Spoken);
        Assert.Equal(Workshop.MarshThen, run.Spoken[^1]);
        Assert.Contains(Workshop.QuillKettle, run.Spoken);
        Assert.Contains(Workshop.QuillHook, run.Spoken);
        Assert.Contains(run.Said, line => line.EndsWith("MARSH IS AT THE BACK GATE WITH THE CAR", StringComparison.Ordinal));
    }

    [Fact]
    public void EveryTrap_IsInTheWayOfAWave_LeftToThemselvesTheLiveWavesSpringAllFour()
    {
        // R32: "It fights from the yard, so only the two traps in the yard were ever sprung. The Kettle
        // and the Hook are proven by their own tests only." Here nobody fights at all. All four are
        // set and both the arch's doors are barred; the player stands up in the signal cabin, kept
        // alive, and the waves are left to come as they come: by the gate, over the wall, for Quill by
        // the range's door and for Quill by the arch's doors. Each way has its trap in it.
        Level level = WorkshopTests.Build();
        GameSim sim = Bays.NewSimAt(level, Workshop.Bay, Difficulty.Agent, new Vector3(-4.6f, Workshop.CabinFloorY, 35.6f), 0f);
        (string Spot, string Item)[] all =
        [
            (Workshop.KettleSpot, Workshop.Kettle), (Workshop.KnockerSpot, Workshop.Knocker), (Workshop.NightingaleSpot, Workshop.Nightingale), (Workshop.HookSpot, Workshop.Hook),
        ];
        foreach ((string spot, string item) in all)
        {
            // Set, as holding Use at its place sets it.
            sim.Devices.Give(ItemKind.Quest, key: item);
            DeviceDef place = WorkshopTests.Device(level, spot);
            float floor = level.Rooms[level.RoomIndex(place.Room)].Def.FloorY;
            Vector2 into = Vector2.Normalize(level.Rooms[level.RoomIndex(place.Room)].Centre - new Vector2(place.Position.X, place.Position.Z));
            Vector2 step = MathF.Abs(into.X) > MathF.Abs(into.Y) ? new Vector2(MathF.Sign(into.X), 0f) : new Vector2(0f, MathF.Sign(into.Y));
            sim.Player.Place(level, new Vector3(place.Position.X + step.X * 0.9f, floor, place.Position.Z + step.Y * 0.9f), 0f);
            WorkshopTests.Face(sim, place.Position);
            WorkshopTests.Run(sim, Devices.TrapSetSeconds + 0.3f, CommandButtons.Use);
            WorkshopTests.Run(sim, 0.1f);
            Assert.True(sim.Devices.Status[WorkshopTests.IndexOf(level, spot)].Opened, $"'{spot}' was not set: '{sim.Devices.Prompt.Text}'.");
        }

        foreach (Vector2 door in (Vector2[])[Workshop.MainDoor, Workshop.RangeDoor])
        {
            sim.State.DoorBarred[Devices.DoorNear(level, door)] = true;
        }

        sim.Player.Place(level, new Vector3(-4.6f, Workshop.CabinFloorY, 35.6f), 0f);
        int[] sprungAt = [-1, -1, -1, -1];
        int[] downAfter = new int[4];
        for (int i = 0; i < 60 * 330 && sim.TrapsSprung < 4; i++)
        {
            sim.Step(PlayerCommand.Idle, 1f / 60f);
            sim.Vitals.Heal(100f);
            foreach (SimEvent e in sim.Events)
            {
                if (e.Kind == SimEventKind.TrapSprung)
                {
                    sprungAt[e.Detail] = sim.SiegeWavesOut;
                    downAfter[e.Detail] = sim.DownedByTraps;
                    output.WriteLine($"{sim.Seconds,5:0.0} s  {(TrapKind)e.Detail} sprung with {sim.SiegeWavesOut} lots out; {sim.DownedByTraps} down to traps so far.");
                }
            }

            sim.Events.Clear();
        }

        Assert.True(sim.TrapsSprung == 4, $"Sprung with how many lots out: steam {sprungAt[0]}, blast {sprungAt[1]}, dazzle {sprungAt[2]}, drop {sprungAt[3]} (-1 is never).");

        // The Kettle by a lot that came for Quill by the range door; the Hook by one that came by the arch's.
        Assert.True(sprungAt[(int)TrapKind.Steam] > Array.FindIndex(Workshop.Squads, squad => squad.Way == Workshop.Way.RangeDoor), "The Kettle went off before anyone had come by the range door.");
        Assert.True(sprungAt[(int)TrapKind.Drop] > Array.FindIndex(Workshop.Squads, squad => squad.Way == Workshop.Way.ArchDoors), "The Hook let go before anyone had come by the arch's doors.");
        Assert.True(sim.DownedByTraps >= 5, $"All four traps put down only {sim.DownedByTraps}.");
    }

    [Theory]
    [InlineData(Workshop.Way.RangeDoor)]
    [InlineData(Workshop.Way.ArchDoors)]
    public void ALotThatComesForQuill_GoesToHimByItsDoor_NotToYou_AndLeftAloneKillsHim_WithAWarningAndAClock(Workshop.Way way)
    {
        // R32: "Nobody goes for Quill ... keeping him alive is therefore easy." The player is up in
        // the loft, out of everyone's sight, and does nothing.
        Level level = WorkshopTests.Build();
        GameSim sim = Bays.NewSimAt(level, Workshop.Bay, Difficulty.Agent, new Vector3(2f, Workshop.LoftY, 13f), 0f);
        int lot = Array.FindIndex(Workshop.Squads, squad => squad.Way == way), wave = SiegeDef.FirstWave + lot;
        int quill = Enumerable.Range(0, level.Figures.Count).First(i => level.Figures[i].Def.Id == Workshop.Quill);
        Assert.Contains(wave, level.Def.Snatch!.Waves);
        Assert.Contains("QUILL", Workshop.Squads[lot].Warning);

        // Only this lot comes: everyone else is kept back.
        foreach (GuardState guard in sim.Guards.All)
        {
            guard.Wave = guard.Wave == wave ? wave : 99;
        }

        Vector2 door = way == Workshop.Way.RangeDoor ? Workshop.RangeDoor : Workshop.MainDoor;
        bool byTheDoor = false, reachedSaid = false;
        float clockFrom = -1f;
        double sent = -1.0, reached = -1.0;
        for (int i = 0; i < 60 * 240 && sim.Figures.States[quill].IsAlive; i++)
        {
            sim.Step(PlayerCommand.Idle, 1f / 60f);
            sim.Vitals.Heal(100f);
            sent = sent < 0.0 && sim.SiegeWavesOut > lot ? sim.Seconds : sent;
            foreach (GuardState guard in sim.Guards.All)
            {
                Vector3 at = sim.Figures.States[guard.Figure].Position;
                byTheDoor |= guard.Wave == wave && Vector2.Distance(new Vector2(at.X, at.Z), door) < 1.2f;
            }

            if (sim.Messages.Contains("THEY HAVE GOT TO QUILL: GET THEM OFF HIM"))
            {
                reachedSaid = true;
                reached = reached < 0.0 ? sim.Seconds : reached;
            }

            if (clockFrom < 0f && sim.Waiting is { Label: "THEY HAVE QUILL" } clock)
            {
                clockFrom = clock.Seconds;
            }

            sim.Messages.Clear();
            sim.Events.Clear();
        }

        WorkshopTests.Run(sim, 0.2f);
        output.WriteLine($"{way}: sent at {sent:0.0} s, at Quill {reached:0.0} s, Quill dead at {sim.Seconds:0.0} s: {sim.Mission.FailedBecause}.");
        Assert.True(byTheDoor, $"Nobody of the lot came by the door at {door}.");
        Assert.True(reachedSaid, "The screen never said they had got to Quill.");
        Assert.InRange(clockFrom, Workshop.QuillSeconds - 0.5f, Workshop.QuillSeconds);
        Assert.False(sim.Figures.States[quill].IsAlive);
        Assert.True(sim.SnatchDone);
        Assert.Equal(ObjectiveState.Failed, sim.Mission.StateOf("quill"));
        Assert.Equal("KEEP QUILL ALIVE: THEY ARE DEAD", sim.Mission.FailedBecause);

        // Fair: from the warning to the end is long enough to cross the yard and do something about it.
        Assert.True(sim.Seconds - sent >= Workshop.QuillSeconds + 4.0, $"He was dead {sim.Seconds - sent:0.0} s after they set out.");
    }

    [Fact]
    public void MenStoodOverQuill_WhoAreDrivenOffInTime_KillNobody_AndTheClockRunsBack()
    {
        Level level = WorkshopTests.Build();
        int quill = Enumerable.Range(0, level.Figures.Count).First(i => level.Figures[i].Def.Id == Workshop.Quill);
        GameSim sim = Bays.NewSimAt(level, Workshop.Bay, Difficulty.Agent, new Vector3(2f, Workshop.LoftY, 13f), 0f);

        // Only the men this test puts there are in it; they are live, and keep to Quill as he walks
        // about. The one who stands over him is of the last pair, who go straight to him by no door.
        foreach (GuardState guard in sim.Guards.All)
        {
            guard.Wave = guard.Id == "last.1" ? Workshop.PartyLast : guard.Wave == SiegeDef.FirstWave ? 98 : 99;
        }

        Vector3 beside = sim.Figures.States[quill].Position + new Vector3(1.2f, 0f, 0f);
        GuardState man = sim.Guards.All.First(guard => guard.Id == "last.1");
        sim.Guards.SendWave(Workshop.PartyLast, beside, level.RoomIndex(Workshop.Shop), sim.Events);
        sim.Figures.Place(man.Figure, beside, 0f, level.RoomIndex(Workshop.Shop));
        WorkshopTests.Run(sim, Workshop.QuillSeconds - 2f);
        Assert.InRange(sim.SnatchHeldSeconds, Workshop.QuillSeconds - 3.5f, Workshop.QuillSeconds - 1.9f);
        Assert.Equal("THEY HAVE QUILL", sim.Waiting?.Label);
        sim.Figures.Hurt(man.Figure, 10000f, sim.Seconds, sim.Events);
        WorkshopTests.Run(sim, 3f);
        Assert.True(sim.Figures.States[quill].IsAlive);
        Assert.InRange(sim.SnatchHeldSeconds, 1.5f, 3.6f);
        WorkshopTests.Run(sim, 5f);
        Assert.Equal(0f, sim.SnatchHeldSeconds);
        Assert.NotEqual("THEY HAVE QUILL", sim.Waiting?.Label);
        Assert.False(sim.SnatchDone);

        // A man of a lot that came for you, stood beside him, is no danger to him.
        GuardState other = sim.Guards.All.First(guard => guard.Wave == 98);
        Assert.DoesNotContain(98, level.Def.Snatch!.Waves);
        sim.Guards.SendWave(98, sim.Figures.States[quill].Position, sim.Figures.States[quill].Room, sim.Events);
        sim.Figures.Place(other.Figure, sim.Figures.States[quill].Position + new Vector3(1.2f, 0f, 0f), 0f, sim.Figures.States[quill].Room);
        WorkshopTests.Run(sim, 2f);
        Assert.Equal(0f, sim.SnatchHeldSeconds);
    }
}
