using System.Numerics;
using SilverSight.Game;
using SilverSight.Game.Audio;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Levels;

/// <summary>What Gavin asked for once he had played HAVEN (R57, "Feedback").</summary>
public sealed class HavenPlaytestTests
{
    private const float Step = 1f / 60f;
    private static readonly string[] Doses = [Haven.DoseOne, Haven.DoseTwo, Haven.DoseThree], Doors = [Haven.DoorOne, Haven.DoorTwo, Haven.DoorThree];

    private static GameSim At(Vector3 where, string clearance, params string[] worked)
    {
        GameSim sim = Bays.NewSim(HavenWholeRun.Built, Haven.Bay, Difficulty.Find(clearance), seed: 5u);

        // There before anything is done: the mission begins at the doors, which is where the end of it starts from.
        sim.Player.Place(sim.Level, where, 0f);
        foreach (string id in worked)
        {
            Assert.True(sim.WorkForPicture(id), id);
            sim.Step(PlayerCommand.Idle, Step);
        }

        sim.Player.Place(sim.Level, where, 0f);
        return sim;
    }

    private static bool Until(GameSim sim, float seconds, Func<bool> done, Action? each = null)
    {
        for (int i = 0; i < seconds * 60f && !done(); i++)
        {
            sim.Events.Clear();
            sim.Messages.Clear();
            sim.Guards.Spoken.Clear();
            sim.Step(PlayerCommand.Idle, Step);
            sim.Vitals.Heal(100f);
            each?.Invoke();
        }

        return done();
    }

    private static FigureState Body(GameSim sim, string id) => sim.Figures.States[sim.Level.Figures.ToList().FindIndex(one => one.Def.Id == id)];

    private static float Off(FigureState by, FigureState at) =>
        MathF.Abs(MathF.IEEERemainder(MathF.Atan2(by.Position.X - at.Position.X, by.Position.Z - at.Position.Z) - by.Yaw, MathF.Tau));

    /// <summary>"when he saves us he instantly snaps to shots, should just move fast but not instantly"</summary>
    [Fact]
    public void Freeing_SparrowSwingsFromOneToTheNext_AndIsOnEachBeforeTheShot()
    {
        GameSim sim = At(new Vector3(9f, Haven.Bottom, -8f), "agent", Doses);
        Assert.True(Until(sim, 60f, () => sim.CaptureSeconds >= Haven.FirstShotAt - 1f));
        FigureState sparrow = Body(sim, Haven.Sparrow);
        CaptureShot[] shots = sim.Level.Def.Mission!.Capture!.Shots;
        float yaw = sparrow.Yaw, most = 0f;
        int fired = 0;
        List<float> settled = [];
        float onSince = float.MaxValue;
        Until(sim, 6f, () => fired == shots.Length, () =>
        {
            most = MathF.Max(most, MathF.Abs(MathF.IEEERemainder(sparrow.Yaw - yaw, MathF.Tau)));
            yaw = sparrow.Yaw;
            onSince = Off(sparrow, Body(sim, shots[fired].Hits)) < 0.03f ? MathF.Min(onSince, sim.CaptureSeconds) : float.MaxValue;
            if (sim.Events.Exists(one => one.Kind == SimEventKind.GuardFired))
            {
                settled.Add(sim.CaptureSeconds - onSince);
                fired++;
                onSince = float.MaxValue;
            }
        });

        Assert.Equal(shots.Length, fired);
        Assert.True(most < 0.12f, $"turned {most:0.00} radians in a step");
        Assert.True(settled.TrueForAll(seconds => seconds > 0.1f), $"on them for {string.Join(", ", settled.Select(one => one.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)))} s before firing");
    }

    /// <summary>"a flat 5 minutes on all difficulties. We need a line from hask ... letting us know were cvutting it close"</summary>
    [Theory]
    [InlineData("agent")]
    [InlineData("covert")]
    public void FiveMinutesForEverybody_AndHaskSaysWhenItIsClose(string clearance)
    {
        GameSim sim = At(new Vector3(27f, 0f, -12f), clearance);
        Until(sim, 1f, () => sim.ClockLeft(Haven.LaunchClock) > 0f);
        Assert.InRange(sim.ClockLeft(Haven.LaunchClock), 299f, 300f);
        float said = 0f;
        Until(sim, 230f, () => said > 0f, () => said = sim.Messages.Exists(line => line.Contains("CUTTING IT CLOSE", StringComparison.Ordinal)) ? sim.ClockLeft(Haven.LaunchClock) : 0f);
        Assert.InRange(said, 84f, Haven.CloseSeconds);
    }

    [Fact]
    public void TheSecondVest_IsInTheOpenAtTheBottom()
    {
        ItemDef[] vests = [.. HavenWholeRun.Built.Def.Items.Where(item => item.Kind == ItemKind.Armour)];
        Assert.Equal([Haven.ResidenceHigh, Haven.Well], vests.Select(vest => vest.Room));
        Vector3 at = vests[1].Position;
        Assert.Equal(Haven.Bottom, at.Y);
        Assert.DoesNotContain(HavenWholeRun.Built.Props, prop => prop.Def.Room == Haven.Well && prop.Def.Min.Y < at.Y + 1f && prop.Def.Max.Y > at.Y + 0.1f
            && prop.Def.Min.X < at.X + 0.35f && prop.Def.Max.X > at.X - 0.35f && prop.Def.Min.Z < at.Z + 0.35f && prop.Def.Max.Z > at.Z - 0.35f);
    }

    /// <summary>"as the plane flies away and as we walk away from the base the alarm quitens until we cant hear it,its in the base, not the plane"</summary>
    [Fact]
    public void TheAlarm_IsLeftBehindWithTheBase()
    {
        GameSim sim = At(new Vector3(9f, Haven.Bottom, -8f), "agent", [.. Doses, Haven.Freed, .. Doors, Haven.Finished]);
        Assert.True(Until(sim, 60f, () => sim.DestructRunning));
        Assert.Equal(1f, SoundDirector.DestructHeard(sim));

        sim.Player.Place(sim.Level, new Vector3(28f, 0f, -11.6f), 0f);
        Assert.True(Until(sim, 5f, () => sim.RampStage == RampStage.Running));
        float last = 1f;
        void NeverLouder()
        {
            float now = SoundDirector.DestructHeard(sim);

            // A step or two about the hold is neither here nor there.
            Assert.True(now <= last + 0.01f, $"{last:0.00} then {now:0.00}, {sim.RampStage}");
            last = now;
        }

        Assert.True(Until(sim, 30f, () => sim.RampStage == RampStage.Held, NeverLouder));
        Assert.InRange(last, 0.2f, 0.6f);
        Assert.True(Until(sim, 70f, () => sim.RampStage == RampStage.Rolling, NeverLouder));
        Assert.True(Until(sim, 30f, () => sim.RampOffset.Y > 0f, NeverLouder));
        Assert.Equal(0f, last);
    }

    /// <summary>"Add a door to the back that sparrow goes through story wise to get the plane started, and maybe he calls in Quill for asistance"</summary>
    [Fact]
    public void SparrowGoesThroughTheDoorToTheFront_AndAsksQuillHowToStartIt_BeforeItRolls()
    {
        // Long enough at the bottom first for what is said there to have been said; and hardly anything left on the clock, which is the shortest the stand can be.
        GameSim sim = At(new Vector3(9f, Haven.Bottom, -8f), "agent", [.. Doses, Haven.Freed, .. Doors, Haven.Finished]);
        Assert.True(Until(sim, 260f, () => sim.ClockLeft(Haven.ImpactClock) is > 0f and < 15f), $"{sim.ClockLeft(Haven.ImpactClock)} dead {sim.PlayerDead} {sim.CauseOfDeath} captive {sim.Captive} {sim.Mission.Outcome} at {sim.Player.Position} {sim.Seconds}");
        sim.Player.Place(sim.Level, new Vector3(28f, 0f, -11.6f), 0f);
        int leaf = sim.Level.Props.ToList().FindIndex(prop => prop.Def.Id == Haven.HullDoor);
        List<(double At, string Line)> said = [];
        void Listen() => said.AddRange(sim.Messages.Select(line => (sim.Seconds, line)));
        Assert.True(Until(sim, 10f, () => sim.RampStage == RampStage.Running, Listen), $"{sim.ClockLeft(Haven.ImpactClock)} dead {sim.PlayerDead} {sim.CauseOfDeath} captive {sim.Captive} {sim.Mission.Outcome} {sim.Mission.EndedBy} at {sim.Player.Position} {sim.Seconds}");
        FigureState sparrow = Body(sim, Haven.Sparrow);
        float shut = sim.State.PropShift[leaf].Z, openAtDoor = -1f, looked = -1f;
        Assert.True(Until(sim, 20f, () => sparrow.Absent, () =>
        {
            Listen();
            if (openAtDoor < 0f && sparrow.Position.X > Haven.HoldFront - 0.4f)
            {
                openAtDoor = sim.State.PropShift[leaf].Z - shut;
                looked = Vector3.Dot(sim.Player.Forward, Vector3.Normalize(sparrow.Position + Vector3.UnitY - sim.Player.Position - Vector3.UnitY * 1.6f));
            }
        }));
        Assert.True(openAtDoor > Haven.DoorHalf * 2f, $"open by {openAtDoor:0.00} m");
        Assert.True(looked > 0.9f, $"the player's eyes were {looked:0.00} on them");
        Assert.True(Until(sim, 3f, () => sim.RampStage == RampStage.Held, Listen));
        Assert.Equal(shut, sim.State.PropShift[leaf].Z);

        // All four lines, by the length of the clips themselves, are over before "We're rolling".
        Assert.True(Until(sim, 60f, () => sim.RampStage == RampStage.Rolling, Listen));
        double rolls = sim.Seconds;
        string[] lines = ["Quill. I can fly it. How do I start it?", "Pumps on, then the starters over your head, left to right. There are four.", "There are five.", "Then don't touch the fifth!"];
        double free = 0;
        foreach (string line in lines)
        {
            (double at, string found) = said.Find(one => one.Line.EndsWith(line.ToUpperInvariant(), StringComparison.Ordinal));
            Assert.True(found is not null, $"never said: {line}; rolls {rolls:0.0}, now {sim.RampStage} {sim.RampSeconds:0.0} dead {sim.PlayerDead}\n{string.Join("\n", said)}");
            VoiceLine spoken = Voices.AllLines().First(one => one.Text == line);
            Assert.True(at >= free - 0.05, $"'{line}' at {at:0.0} is over the one before, which ends at {free:0.0}");
            free = at + HavenScriptTests.Seconds(Voices.Name(spoken.Voice, spoken.Text));
        }

        Assert.True(free < rolls, $"still talking at {free:0.0}; it rolls at {rolls:0.0}");
    }
}
