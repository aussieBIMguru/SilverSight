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
        // Anybody who is taking notice is dealt with first; whoever can't be is put up with.
        for (int tries = 0; tries < 12 && !Done(objective) && !Sim.PlayerDead && Sim.Mission.Outcome == MissionOutcome.Playing; tries++)
        {
            TakeOut("long_ear");
            double since = Sim.Seconds;
            Until(() => AimAt(Sim.Figures.States[figure].Position + Vector3.UnitY * 1.25f, CommandButtons.Fire) is var aimed ? aimed with { Buttons = aimed.Buttons | CommandButtons.Crouch } : default, 60f, () => Done(objective) || (!Frozen && Sim.Seconds - since > 6.0 && Darts > 0 && Sim.Guards.All.Any(guard => guard.SeesPlayer && guard.Notice > 0.5f && !Harmless(guard))));
            TakeOut("lullaby");
            _ = Dart.Hold(Done(objective) ? 0.1f : 3f, () => Done(objective));
        }

        return Done(objective);
    }

    /// <summary>The sheets, where there are any to fetch, and round by the tool room and the stores.</summary>
    private bool TheWayRound()
    {
        Next("the way round");
        return Creep((-18.2f, -37.4f), (-18.6f, -42.6f), (-22f, -43.2f), (-29f, -43.2f), (-28.4f, -45.6f), (-27.8f, -49.6f), (-25f, -50.6f), (-25f, -58.8f), (-26f, -62f)) && (Rank < 2 || (Creep((-31f, -62f), (-31f, -70f), (-30.2f, -73.6f)) && Take("order", Factory.OrderSheet) && Creep((-24f, -73f))))
            && (Rank == 2 || Creep((-20.5f, -62.6f))) && Creep((-20f, -74.6f), (-20f, -78f));
    }

    private bool TheCleanRoom()
    {
        Next("the clean room");
        return Creep((-15f, -80f), (-4f, -81f), (7.4f, -83.4f), (14f, -78.4f), (14f, -73.6f), (12.6f, -71.1f)) && Take(Factory.Part, Factory.Prototype) && Creep((14f, -73.6f), (14f, -78.4f), (18.4f, -83.4f));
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
        return Fight(10f, (-4.2f, -73f)) && Fight(3f, (-3f, -78f), (-3f, -72f), (-3f, -62f), (5.2f, -57.4f), (-4.2f, -50.2f), (-3f, -38f), (8.7f, -29.4f), (10f, -18f), (9.8f, -7f));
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
            inShort[n] = run.InShort;
        });
        output.WriteLine(string.Join("\n", inShort));
        int won = ends.Count(end => end.StartsWith("won", StringComparison.Ordinal));
        string all = $"{clearance}/{player}: {won} of {runs}\n  {string.Join("\n  ", ends)}";
        output.WriteLine(all);
        Assert.DoesNotContain(ends, end => end.StartsWith("stuck", StringComparison.Ordinal));
        Assert.True(won >= atLeast, all);
    }
}
