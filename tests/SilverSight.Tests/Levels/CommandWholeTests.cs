using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>COMMAND in one life, from the vents to the front door, doing each favour as it is asked.</summary>
internal sealed class CommandWholeRun(string clearance, string skill, uint seed, bool frozen = false, bool obliging = true) : SparrowRun(World, Command.Bay, clearance, skill, seed, frozen)
{
    internal static readonly Level World = Bays.BuildRig(Command.Bay, RigTime.Day, -1, []);

    /// <summary>Where each panel is worked from.</summary>
    private static readonly (string Panel, float X, float Z)[] Before = [(Command.AskHall, 22f, -43.2f), (Command.AskSchool, 27.1f, -59f), (Command.AskDesks, 24.4f, -63.1f), (Command.AskOffices, 48.6f, -83.2f)];

    protected override bool Loud => Done(Command.Dropped);

    protected override bool IsMeridian(string id) => !Command.Squads.Contains(id);

    protected override bool All() => TheVents() && TheHall() && TheSchool() && TheOffices() && TheGallery() && TheRacks() && TheMainframe() && TheWayOut();

    /// <summary>On hands and knees to a place, with nothing between: nobody plans a route in a pipe.</summary>
    private bool Crawl(float x, float z, float seconds = 16f)
    {
        bool There() => new Vector2(Sim.Player.Position.X - x, Sim.Player.Position.Z - z).Length() < 0.2f;
        Until(() => Towards(x, z) with { Move = Vector2.UnitY, Buttons = CommandButtons.Crouch }, seconds, There);
        return There();
    }

    private PlayerCommand Towards(float x, float z) =>
        PlayerCommand.Idle with { LookYaw = Math.Clamp(MathF.IEEERemainder(MathF.Atan2(Sim.Player.Position.X - x, Sim.Player.Position.Z - z) - Sim.Player.Yaw, MathF.Tau), -0.15f, 0.15f) };

    private void Work(string panel, Func<bool> until, float seconds = 9f)
    {
        Vector3 at = World.Def.Devices.Single(device => device.Id == panel).Position;
        Until(() => AimAt(at, CommandButtons.Use, 0.06f) is var aimed ? aimed with { Buttons = aimed.Buttons | CommandButtons.Crouch } : default, seconds, until);
    }

    /// <summary>Straight through the vents and out, without stopping for anything but the alarms.</summary>
    /// <returns>Seconds from landing to Eagle's having something to say about it, or −1 if they never got down.</returns>
    internal float Hurry()
    {
        if (!Crawl(0f, -10f) || !Crawl(0f, -19.1f))
        {
            return -1f;
        }

        Work(Command.AlarmPanel, () => Done(Command.AlarmsDone));
        _ = Crawl(1.6f, -19.45f) && Crawl(Command.GrilleDoor.X, -19.45f);
        Push(60f);
        double landed = Sim.Seconds;
        Until(() => PlayerCommand.Idle, 10f, () => Shown.Any(IsTheQuip));
        return Done(Command.Dropped) ? (float)(Sim.Seconds - landed) : -1f;
    }

    /// <summary>Whether a line is what Eagle says on landing: there are two, by what the trainer was saying.</summary>
    internal static bool IsTheQuip(string line) => line.EndsWith(Command.Quip, StringComparison.OrdinalIgnoreCase) || line.EndsWith(Command.OrderedQuip, StringComparison.OrdinalIgnoreCase);

    /// <summary>The last grille is looked at, pushed, and gone through.</summary>
    private void Push(float seconds) =>
        Until(() => AimAt(new Vector3(Command.GrilleDoor.X, 3.6f, -20.1f), Sim.Tick % 30 == 0 ? CommandButtons.Use : CommandButtons.None, 0.1f) is var aimed ? aimed with { Move = Vector2.UnitY, Buttons = aimed.Buttons | CommandButtons.Crouch } : default, seconds, () => Done(Command.Dropped));

    private bool TheVents()
    {
        Next("the vents");
        Sim.Guards.Frozen = Frozen;
        if (!Crawl(0f, -10f) || !Crawl(0f, -19.1f))
        {
            return false;
        }

        Work(Command.AlarmPanel, () => Done(Command.AlarmsDone));
        if (!Done(Command.AlarmsDone) || !Crawl(1.6f, -19.45f) || !Crawl(11.8f, -19.45f))
        {
            return false;
        }

        Until(() => PlayerCommand.Idle with { Buttons = CommandButtons.Crouch }, 20f, () => Sim.Ask is not null);
        if (obliging)
        {
            Work(Command.AskVent, () => Sim.AsksDone > 0);
        }
        else
        {
            // The grille waits for it to be done or too late.
            Until(() => PlayerCommand.Idle with { Buttons = CommandButtons.Crouch }, 35f, () => Sim.Ask is null);
        }

        if (!Crawl(Command.GrilleDoor.X, -19.45f))
        {
            return false;
        }

        Until(() => AimAt(new Vector3(Command.GrilleDoor.X, 3.6f, -20.1f), CommandButtons.None) with { Buttons = CommandButtons.Crouch }, 1.5f, () => false);
        Push(8f);
        return Done(Command.Dropped);
    }

    /// <summary>Does what Sparrow wants, if anything is wanted, fighting whoever minds.</summary>
    private void Oblige()
    {
        if (!obliging || Sim.Ask is not AskOut ask)
        {
            return;
        }

        string panel = World.Def.Devices.Single(device => device.Position == ask.Panel).Id;
        int there = Array.FindIndex(Before, one => one.Panel == panel);
        if (there >= 0 && Rifle.GoTo(Before[there].X, Before[there].Z, 30f, 0f))
        {
            _ = Rifle.Use(ask.Panel.X, ask.Panel.Z, ask.Panel.Y, 20f, () => Sim.Ask is null);
        }
    }

    private bool Go(float stops, params (float X, float Z)[] way)
    {
        foreach ((float x, float z) in way)
        {
            Oblige();
            if (!Fight(0.1f, (x, z)))
            {
                return false;
            }

            _ = Rifle.Hold(stops, () => Sim.Ask is not null || !HasRounds());
            Oblige();
            Loot();
        }

        return !Sim.PlayerDead && Sim.Mission.Outcome == MissionOutcome.Playing;
    }

    /// <summary>Takes something lying about, as anybody would who was fighting.</summary>
    private bool Pick(string objective, string item, float x, float z)
    {
        Vector3 at = World.Def.Items.Single(one => one.Id == item).Position;
        return Go(1f, (x, z)) && Rifle.Use(at.X, at.Z, at.Y, 8f, () => Done(objective)) && Done(objective);
    }

    /// <summary>For cover first, and then the shooting.</summary>
    private void Dash(float x, float z)
    {
        Dashing = true;
        _ = Rifle.GoTo(x, z, 6f, 0f);
        Dashing = false;
    }

    private bool TheHall()
    {
        Next("the hall");
        Dash(12.5f, -23.5f);
        _ = Rifle.Hold(25f, () => !HasRounds());
        return Go(6f, (18f, -24.6f), (20f, -33f), (22.6f, -37f));
    }

    private bool TheSchool()
    {
        Next("the school");
        if (Rank >= 1 && !(Go(3f, (20f, -41f), (16f, -42.6f), (16f, -46f)) && Pick("plan", Command.Plan, 12.6f, -45.8f) && Go(1f, (16f, -46f), (16f, -42.6f))))
        {
            return false;
        }

        return Go(4f, (24f, -29f), (24.6f, -26f), (28f, -27f), (28f, -35f), (28.6f, -40f), (28f, -47f), (28f, -52.6f), (28.2f, -59.6f));
    }

    private bool TheOffices()
    {
        Next("the offices");
        if (!Go(5f, (28.2f, -64.6f), (30.6f, -69f)))
        {
            return false;
        }

        if (Rank >= 2 && !(Go(3f, (27f, -82f), (27f, -87f)) && Pick("register", Command.Register, 29.6f, -91.9f) && Go(2f, (27f, -87f), (27f, -82f))))
        {
            return false;
        }

        return Go(3f, (31f, -79f), (34f, -83f), (34f, -86f), (38.1f, -86.3f), (42f, -86f), (42f, -83f)) && Go(5f, (42f, -78.6f), (48.6f, -79f)) && Go(14f, (51f, -79f));
    }

    private bool TheGallery()
    {
        Next("the gallery");
        if (!Go(1f, (54.6f, -79f), (58.6f, -79f), (59f, -71f)))
        {
            return false;
        }

        // Anybody would stop and look.
        _ = Rifle.Hold(40f, () => false);
        return Go(1f, (59f, -61f), (59f, -50f), (58.3f, -44f));
    }

    private bool TheRacks()
    {
        Next("the racks");
        Dash(56f, -36f);
        return Go(8f, (56f, -35.6f)) && Go(3f, (60f, -31f), (60f, -24f));
    }

    private bool TheMainframe()
    {
        Next("the mainframe");
        if (!Go(4f, (60f, -18.2f), (57f, -14f), (57.6f, -12f), (60f, -12.1f)))
        {
            return false;
        }

        Vector3 console = World.Def.Devices.Single(device => device.Id == Command.Console).Position;
        _ = Rifle.Use(console.X, console.Z, console.Y, 20f, () => Done(Command.Begun));
        if (!Done(Command.Begun) || !Go(0.1f, (56f, -8.6f)))
        {
            return false;
        }

        for (int i = 0; i < 20 && !Done(Command.Copied) && !Sim.PlayerDead; i++)
        {
            _ = Rifle.Hold(8f, () => Done(Command.Copied) || !HasRounds());
            Fetch();
            if (!HasRounds() || Sim.Player.Position.X < 52f)
            {
                return false;
            }
        }

        return Done(Command.Copied);
    }

    private bool TheWayOut()
    {
        Next("the way out");
        bool there = Go(5f, (53.6f, -15.7f), (49.4f, -15.7f), (44.8f, -15.5f)) && Go(6f, (40.4f, -15.4f), (40.4f, -12f)) && Go(3f, (38f, -8f), (30.4f, -5f), (28f, 0.6f));
        _ = Rifle.GoTo(28f, 6f, 20f, 0f);
        Until(() => PlayerCommand.Idle, 6f, () => false);
        return Sim.Mission.Outcome == MissionOutcome.Complete || (there && Sim.Mission.Outcome == MissionOutcome.Complete);
    }
}

/// <summary>The whole of COMMAND: with nobody awake to it, for the way and the words; and then with everybody.</summary>
public sealed class CommandWholeTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData("agent")]
    [InlineData("secret")]
    [InlineData("covert")]
    public void EverythingCanBeDone(string clearance)
    {
        CommandWholeRun run = new(clearance, "near-perfect", 1u, frozen: true);
        string end = run.Play();
        output.WriteLine(end);
        output.WriteLine(string.Join("\n", run.Shown));
        Assert.True(end.StartsWith("won", StringComparison.Ordinal), end);
        Assert.Equal(0, run.Sim.AsksMissed);
        Assert.Equal(3 + Mission.RankOf(clearance), run.Sim.AsksDone);

        string[] inOrder =
        [
            "SOMEBODY DUSTS", "THAT'S THE ALARMS", "THERE'S A PRESS AT THE END", "LIVE COMBAT, BOYS", "IN PLYWOOD", "IN THE PUBLIC EYE", "IRREFUTABLE", "CLOSE IT. ALL OF IT.", "SOUNDED VERY FINAL", "THIS IS NOT A REHEARSAL",
            "SOMETHING'S GOING DOWN", "GOOD, BECAUSE", "SHOOTING AT THE WORKERS", "THE MISSION REMAINS", "WHERE ARE YOU?", "AT THE LOADING DOORS",
        ];
        int at = -1;
        foreach (string words in inOrder)
        {
            int next = run.Shown.FindIndex(line => words == "LIVE COMBAT, BOYS" ? CommandWholeRun.IsTheQuip(line) : line.Contains(words, StringComparison.Ordinal));
            Assert.True(next > at, $"\"{words}\" was {(next < 0 ? "never said" : "said too soon")}:\n{string.Join("\n", run.Shown)}");
            at = next;
        }
    }

    /// <summary>
    /// Whoever crawled straight on dropped before the vents' favour had been asked, which then was, with its panel three metres up a wall: a
    /// certain miss, and on Covert the mission (R69's review). And the quip comes on landing, whoever was speaking.
    /// </summary>
    [Fact]
    public void WhoeverHurriesThroughTheVents_IsAskedBeforeTheGrilleGives_AndQuipsOnLanding()
    {
        CommandWholeRun run = new("agent", "average", 1u, frozen: true);
        float quipped = run.Hurry();
        output.WriteLine(string.Join("\n", run.Shown));
        Assert.InRange(quipped, 0f, 0.5f);
        Assert.Equal(AskState.Missed, run.Sim.Asks[0]);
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
            CommandWholeRun run = new(clearance, player, (uint)n + 1u);
            ends[n] = run.Play();
            inShort[n] = $"{run.InShort} asks {run.Sim.AsksDone}/{run.Sim.AsksMissed}";
        });
        output.WriteLine(string.Join("\n", inShort));
        int won = ends.Count(end => end.StartsWith("won", StringComparison.Ordinal));
        string all = $"{clearance}/{player}: {won} of {runs}\n  {string.Join("\n  ", ends)}";
        output.WriteLine(all);
        Assert.DoesNotContain(ends, end => end.StartsWith("stuck", StringComparison.Ordinal));
        Assert.True(won >= atLeast, all);
    }
}
