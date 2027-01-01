using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>FACTORY in one life, from the crate to the air.</summary>
internal sealed class FactoryWholeRun(string clearance, string skill, uint seed, bool frozen = false) : SparrowRun(World, Factory.Bay, clearance, skill, seed, frozen)
{
    internal static readonly Level World = Bays.BuildRig(Factory.Bay, RigTime.Day, -1, []);

    protected override bool Loud => Done(Factory.Loud);

    protected override bool IsMeridian(string id) => Factory.Meridian.Contains(id);

    /// <summary>The two it is told to listen to are left standing, or there would be nothing to hear.</summary>
    protected override bool Harmless(Sim.Actors.GuardState guard) => guard.Id is Factory.ManagerOnTheFloor or Factory.Engineer or Factory.ManagerAtTheWindow || base.Harmless(guard);

    protected override bool All() => TheCrate() && TheFirstTalk() && TheWayRound() && TheCleanRoom() && TheCall() && TheWayBack() && TheApron() && TheJet();

    /// <summary>The achievements the run earned (R68).</summary>
    public IReadOnlyList<string> Earned => Sim.Feats.Earned;

    private bool TheCrate()
    {
        Next("the crate");
        Until(() => PlayerCommand.Idle, 20f, () => Sim.Stow == StowStage.Arrived);
        Press(CommandButtons.Use);
        Until(() => PlayerCommand.Idle, 3f, () => !Sim.Stowed);
        Sim.Guards.Frozen = Frozen;
        return !Sim.Stowed;
    }

    /// <summary>Through the lockers and up the west side of the hall, to hear them from behind what stands there.</summary>
    private bool TheFirstTalk()
    {
        if (Rank >= 1)
        {
            Next("the sheet");
            if (!Creep((-6f, -12.4f), (-3f, -12.6f), (-0.6f, -12.9f), (8f, -13.4f), (18.6f, -13.4f), (22f, -14f), (22f, -20f), (22.6f, -37.4f), (30.6f, -37f)) || !Take("measure", Factory.MeasureSheet)
                || !Creep((22.6f, -37.4f), (22f, -20f), (22f, -14f), (18.6f, -13.4f), (8f, -13.4f), (-0.6f, -12.9f), (-5f, -12.6f)))
            {
                return false;
            }
        }

        Next("the first talk");
        return Creep((-11f, -13f), (-19f, -14f), (-22.4f, -14.4f), (-22.4f, -25f), (-18f, -25f), (-18.2f, -33f), (-15.6f, -34.5f)) && Hear(Factory.ManagerOnTheFloor, Factory.FirstTalk);
    }

    /// <summary>Points the microphone at somebody and holds the trigger until it has been heard.</summary>
    private bool Hear(string who, string objective)
    {
        int figure = World.Def.Figures.ToList().FindIndex(one => one.Id == who);

        // The telephone call is over a minute of it, with the radio's lines in between.
        const float longestTalk = 90f;

        // Anybody who is taking notice is dealt with first; whoever can't be is put up with.
        for (int tries = 0; tries < 12 && !Done(objective) && !Sim.PlayerDead && Sim.Mission.Outcome == MissionOutcome.Playing; tries++)
        {
            TakeOut("long_ear");
            double since = Sim.Seconds;
            Until(() => AimAt(Sim.Figures.States[figure].Position + Vector3.UnitY * 1.25f, CommandButtons.Fire) is var aimed ? aimed with { Buttons = aimed.Buttons | CommandButtons.Crouch } : default, longestTalk, () => Done(objective) || (!Frozen && Sim.Seconds - since > 6.0 && Darts > 0 && Sim.Guards.All.Any(guard => guard.SeesPlayer && guard.Notice > 0.5f && !Harmless(guard))));
            TakeOut("lullaby");
            _ = Dart.Hold(Done(objective) ? 0.1f : 3f, () => Done(objective));
        }

        return Done(objective);
    }

    /// <summary>The line, which is the one way into the assembly hall; and then the order, where there is one to fetch, by the stores' door and back through it.</summary>
    private bool TheWayRound()
    {
        Next("the way round");
        return Creep((-18.2f, -37.4f), (-18.6f, -42.6f), (-14f, -50f)) && TheLine()
            && (Rank < 2 || (Creep((-20f, -78f), (-20f, -74.4f), (-24f, -73f), (-30.2f, -73.6f)) && Take("order", Factory.OrderSheet) && Creep((-24f, -73f), (-20f, -74.4f), (-20f, -78f))));
    }

    /// <summary>
    /// On to the belt, and along it crouched: under the bar, and up to each of the other two machines, where it walks back against the belt until
    /// the thing has just gone out of the way.
    /// </summary>
    private bool TheLine()
    {
        Next("the line");
        const float middle = -12f, off = -79.5f;
        Until(() => Along(Vector2.UnitY, MathF.PI * 1.5f), 4f, () => MathF.Abs(Sim.Player.Position.X - middle) < 0.3f);
        foreach ((string machine, float waits, float past) in ((string, float, float)[])[("machine.press", -65.6f, -69f), ("machine.arm", -70.6f, -73.2f)])
        {
            int prop = World.Def.Props.ToList().FindIndex(one => one.Id == machine);
            float was = Sim.State.PropShift[prop].Length();
            bool goes = false;
            Until(() =>
            {
                float now = Sim.State.PropShift[prop].Length();
                goes |= Sim.Player.Position.Z < waits + 0.5f && now > was && now > 1f;
                was = now;
                return Along(goes || Sim.Player.Position.Z > waits ? Vector2.UnitY : -Vector2.UnitY, 0f);
            }, 60f, () => Sim.Player.Position.Z < past);
        }

        Until(() => Along(Vector2.UnitY, 0f), 10f, () => Sim.Player.Position.Z < off);
        Until(() => Along(Vector2.UnitY, MathF.PI * 0.5f), 4f, () => Sim.Player.Position.X < -14f);
        return Sim.MachinesMet == 0 && Sim.Player.Position.X < -13f;
    }

    private PlayerCommand Along(Vector2 move, float yaw) => PlayerCommand.Idle with { Move = move, Buttons = CommandButtons.Crouch, LookYaw = Math.Clamp(MathF.IEEERemainder(yaw - Sim.Player.Yaw, MathF.Tau), -0.2f, 0.2f) };

    private bool TheCleanRoom()
    {
        Next("the clean room");

        // From behind the case by the west wall until whoever walks round the ring is on this side of it, and then across behind them, as anybody would who had watched for a minute.
        const float mostSeconds = 70f, thisSide = -6f;
        int walker = World.Def.Figures.ToList().FindIndex(one => one.Id == "crew.assembly.guard");
        if (!Frozen)
        {
            _ = Creep((-19f, -79.8f));
            _ = Dart.Hold(mostSeconds, () => Sim.Figures.States[walker].IsDown || (Sim.Figures.States[walker].Position.X < thisSide && Sim.Figures.States[walker].Position.Z < -104f));
        }

        return Creep((-15f, -79.4f), (-9f, -78f), (-4f, -81f), (2f, -79f), (8f, -79f), (14f, -78.4f), (14f, -73.6f), (12.6f, -71.1f)) && Take(Factory.Part, Factory.Prototype) && Creep((14f, -73.6f), (14f, -78.4f), (18.4f, -83.4f));
    }

    private bool TheCall()
    {
        Next("the call");
        _ = Dart.Hold(40f, () => !Sim.Figures.States[World.Def.Figures.ToList().FindIndex(one => one.Id == Factory.ManagerAtTheWindow)].Absent);
        return Hear(Factory.ManagerAtTheWindow, Factory.Loud);
    }

    /// <summary>The way it came, loudly.</summary>
    private bool TheWayBack()
    {
        Next("the way back");

        // The works' own are still at their posts until the ropes come down, and there is a guard in the passage: quietly, then, as on the way in.
        _ = Creep((11f, -80f), (-2.8f, -78f), (-4.2f, -73f));
        Sim.Guards.Frozen = false;
        TakeOut("wren9_s");

        // There is time to get out by the door before they are down the ropes, and they have to come in at it one at a time.
        if (!Rifle.GoTo(-4.2f, -73f, 30f, 0f))
        {
            return false;
        }

        _ = Rifle.Hold(40f, () => false);
        Loot();
        return Fight(10f, (-4.2f, -73f)) && Fight(3f, (-3f, -72f), (-3f, -62f), (5.2f, -57.4f), (-4.2f, -50.2f), (-3f, -38f), (8.7f, -29.4f), (10f, -18f), (9.8f, -7f));
    }

    private bool TheApron()
    {
        Next("the apron");
        _ = Rifle.Hold(8f, () => false);
        if (!Fight(8f, (4f, -5f), (2.4f, -1f), (0.2f, 6.6f)))
        {
            return false;
        }

        // From behind the blocks by the door until nobody is left, and then from nearer, for whoever stays where they are.
        _ = Rifle.Hold(75f, () => Done("clear") && (Rank < 1 || Done("helicopter")));
        foreach ((float x, float z) in ((float, float)[])[(4.5f, 13.6f), (-7.4f, 14.4f), (12.8f, 19f), (6.8f, 26f), (-6f, 33.4f), (4.5f, 13.6f), (0.2f, 6.6f)])
        {
            if (Done("clear") && (Rank < 1 || Done("helicopter")))
            {
                return true;
            }

            if (!Fight(14f, (x, z)))
            {
                return false;
            }
        }

        return Done("clear");
    }

    private bool TheJet()
    {
        Next("the jet");
        _ = Rifle.Hold(3f, () => false);
        if (!Rifle.GoTo(3.4f, 42f, 60f, 0f))
        {
            return false;
        }

        Until(() => AimAt(Sim.JetPoint(GameSim.JetEye), CommandButtons.None) with { Move = Vector2.UnitY }, 10f, () => Sim.JetPrompt.Text.Length > 0);
        Press(CommandButtons.Use);
        Until(() => PlayerCommand.Idle, 5f, () => Sim.JetStage == JetStage.Seated);
        Press(CommandButtons.Use);
        Until(() => PlayerCommand.Idle, 5f, () => Sim.JetStage == JetStage.Rolling);
        Until(() => PlayerCommand.Idle with { Move = new Vector2(Steer(), 1f) }, 60f, () => Sim.JetWillFly);
        Until(() => PlayerCommand.Idle, 0.3f, () => false);
        Send(PlayerCommand.Idle with { Move = -Vector2.UnitY });
        Until(() => PlayerCommand.Idle, 12f, () => false);
        return Sim.Mission.Outcome == MissionOutcome.Complete;
    }

    /// <summary>Away from the next thing on the strip, to whichever side of it has more room. The nose is south: its right is west.</summary>
    private float Steer()
    {
        const float looks = 130f, clear = 3.4f;
        PropDef? next = World.Def.Props.Where(prop => prop.Id.StartsWith(Factory.OnTheStrip, StringComparison.Ordinal) && !prop.Scenery && prop.Max.Z > Sim.JetFoot.Z - 8f && prop.Min.Z < Sim.JetFoot.Z + looks).MinBy(prop => prop.Min.Z);
        if (next is null)
        {
            return 0f;
        }

        float middle = (next.Min.X + next.Max.X) / 2f, half = (next.Max.X - next.Min.X) / 2f, to = middle > 0f ? middle - half - clear : middle + half + clear, off = to - Sim.JetFoot.X;
        return Math.Clamp(-off, -1f, 1f);
    }
}

/// <summary>The whole of FACTORY: with nobody awake to it until it is loud, and then with everybody.</summary>
public sealed class FactoryWholeTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData("agent")]
    [InlineData("secret")]
    [InlineData("covert")]
    public void EverythingCanBeDone(string clearance)
    {
        FactoryWholeRun run = new(clearance, "near-perfect", 1u, frozen: true);
        string end = run.Play();
        output.WriteLine(end);
        output.WriteLine(string.Join("\n", run.Shown));
        Assert.True(end.StartsWith("won", StringComparison.Ordinal), end);

        // What is said, in the order it makes sense in: nothing of a talk is over before it has been heard, and nobody answers a thing before it is asked.
        string[] inOrder =
        [
            "COMFORTABLE?", "IN A BOX", "I'LL STOP A BELT", "NOBODY GETS HURT", "HOLD THE TRIGGER DOWN", "HOW FLAT IS IT", "I ADVISE YOU TO DO THE SAME", "BEYOND MILITARY GRADE", "IT WEIGHS NOTHING", "HAS A CALL BOOKED",
            "LATE WITH MY FIGURES", "JEWEL OF THE MANDARIN", "NINE IN THE EVENING", "CLOSE IT. ALL OF IT.", "SOUNDED VERY FINAL", "SOMETHING'S GOING DOWN", "GOOD, BECAUSE", "SHOOTING AT THE WORKERS", "THE MISSION REMAINS",
            "WHERE ARE YOU?", "AT THE LOADING DOORS", "ROUND OUR JET",
        ];
        int at = -1;
        foreach (string words in inOrder)
        {
            int next = run.Shown.FindIndex(line => line.Contains(words, StringComparison.Ordinal));
            Assert.True(next > at, $"\"{words}\" was {(next < 0 ? "never said" : "said too soon")}:\n{string.Join("\n", run.Shown)}");
            at = next;
        }

        int asked = run.Shown.FindIndex(line => line.Contains("WHERE ARE YOU?", StringComparison.Ordinal));
        Assert.True(run.Shown.FindIndex(line => line.Contains("LAST OF THEM", StringComparison.Ordinal)) > asked);
        Assert.Contains(run.Shown, line => line.Contains("GOT OUT ALIVE", StringComparison.Ordinal));

        // Both talks were heard straight through, in among the radio's lines; and the line was ridden without touching anything.
        Assert.Contains("factory.listening", run.Earned);
        Assert.Contains("factory.unarmed", run.Earned);
        Assert.DoesNotContain("factory.item", run.Earned);
    }

    [Theory]
    [InlineData("agent", "average", 12, 6)]
    [InlineData("secret", "good", 12, 6)]
    [InlineData("covert", "near-perfect", 12, 5)]
    public void TheWholeWay_CanBeDoneInOneLife(string clearance, string player, int runs, int atLeast)
    {
        string[] ends = new string[runs], inShort = new string[runs];
        Parallel.For(0, runs, new ParallelOptions { MaxDegreeOfParallelism = 4 }, n =>
        {
            FactoryWholeRun run = new(clearance, player, (uint)n + 1u);
            ends[n] = run.Play();
            inShort[n] = $"{run.InShort} [{string.Join(' ', run.Earned)}]";
        });
        output.WriteLine(string.Join("\n", inShort));
        int won = ends.Count(end => end.StartsWith("won", StringComparison.Ordinal));
        string all = $"{clearance}/{player}: {won} of {runs}\n  {string.Join("\n  ", ends)}";
        output.WriteLine(all);
        Assert.DoesNotContain(ends, end => end.StartsWith("stuck", StringComparison.Ordinal));
        Assert.True(won >= atLeast, all);
    }
}
