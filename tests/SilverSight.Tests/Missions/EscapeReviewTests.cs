using System.Numerics;
using SilverSight.Game;
using SilverSight.Game.Rendering;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Missions;

/// <summary>What the hostile reviews of ESCAPE found (30 Dec 2026), each held to what it should do.</summary>
public sealed class EscapeReviewTests
{
    private const float Step = 1f / 60f;

    private static readonly PlayerCommand Use = PlayerCommand.Idle with { Buttons = CommandButtons.Use };

    private static int Index(GameSim sim, string id) => Enumerable.Range(0, sim.Level.Figures.Count).Single(i => sim.Level.Figures[i].Def.Id == id);

    private static void Run(GameSim sim, float seconds, PlayerCommand? command = null, Func<bool>? until = null, Action? each = null)
    {
        for (int i = 0; i < seconds * 60f && until?.Invoke() != true; i++)
        {
            sim.Step(command ?? PlayerCommand.Idle, Step);
            each?.Invoke();
        }
    }

    private static void GetOn(GameSim sim, PlayerCommand? held = null)
    {
        PlayerCommand command = held ?? PlayerCommand.Idle;
        Run(sim, 0.05f, command with { Buttons = command.Buttons | CommandButtons.Use });
        Assert.True(sim.Riding);
    }

    /// <summary>A hand could shut the garage door again, and the ride went out through it.</summary>
    [Fact]
    public void AGarageDoorShutAgain_IsUpByTheTimeTheRideReachesIt()
    {
        GameSim sim = EscapeSystemsTests.AtTheMachine();
        int door = Devices.DoorNear(sim.Level, Escape.GarageDoor, Escape.ShedY);
        Run(sim, 5f);
        sim.Player.Place(sim.Level, new Vector3(-14.6f, Escape.ShedY, 86f), MathF.PI / 2f);
        Run(sim, 0.4f);
        Run(sim, 0.05f, Use);
        Run(sim, 5f);
        Assert.True(sim.State.DoorOpen[door] < 0.01f, "it was not shut to begin with");

        sim.Player.Place(sim.Level, new Vector3(-8f, Escape.ShedY, 84.6f), MathF.PI);
        Run(sim, 0.1f);
        GetOn(sim);
        float least = 1f;
        Run(sim, 30f, until: () => sim.Mission.Outcome != MissionOutcome.Playing, each: () =>
        {
            if (MathF.Abs(sim.Player.Position.X - Escape.GarageDoor.X) < 2.5f)
            {
                least = MathF.Min(least, sim.State.DoorOpen[door]);
            }
        });
        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);
        Assert.True(least > 0.95f, $"went out through a door {least:0.00} open");
    }

    /// <summary>Got on while crouched, the whole ride was seen from inside the machine: its screen is 1.12 m up.</summary>
    [Fact]
    public void WhoeverGetsOnCrouched_SitsUp()
    {
        GameSim sim = EscapeSystemsTests.AtTheMachine();
        PlayerCommand low = PlayerCommand.Idle with { Buttons = CommandButtons.Crouch };
        Run(sim, 1f, low);
        Assert.True(sim.Player.Crouched);
        GetOn(sim, low);
        Run(sim, 2f, low);
        Assert.True(sim.ViewEye.Y - Escape.ShedY > 1.13f, $"the eye is {sim.ViewEye.Y - Escape.ShedY:0.00} m up");
    }

    /// <summary>Drawn where the last step left it, under an eye drawn between steps, the machine shook.</summary>
    [Fact]
    public void TheMachineRidden_IsDrawnInTimeWithTheEye()
    {
        Vector3 foot = new(-100f, Escape.ShedY, 86f), behind = new(0.2f, 0f, 0f);
        Assert.Equal(foot + behind, SnowmobileView.DrawnAt(foot, underWay: true, behind));
        Assert.Equal(foot, SnowmobileView.DrawnAt(foot, underWay: false, behind));
    }

    /// <summary>Once it is over the view is as still as they are, however long the last picture is up.</summary>
    [Fact]
    public void OnceTheRideIsOver_NothingMoves()
    {
        GameSim sim = EscapeSystemsTests.AtTheMachine();
        GetOn(sim);
        Run(sim, 30f, until: () => sim.RideOver);
        Assert.True(sim.RideOver);
        Run(sim, 0.1f);
        Assert.Equal(sim.Player.Position, sim.Player.PreviousPosition);
    }

    /// <summary>Nothing stops a body from standing where the machine goes, so it went through whoever was left. It knocks them down, and that is on nobody's record.</summary>
    [Fact]
    public void WhoeverIsInTheWay_IsKnockedDown()
    {
        GameSim sim = EscapeSystemsTests.AtTheMachine(spare: "shed.2");
        int man = Index(sim, "shed.2"), kills = sim.Mission.Stats.Kills;
        GetOn(sim);
        Run(sim, 10f, until: () => sim.Figures.States[man].IsDown, each: () =>
        {
            if (!sim.Figures.States[man].IsDown)
            {
                sim.Figures.Place(man, new Vector3(-13f, Escape.ShedY, 86f), 0f, sim.Level.RoomIndex(Escape.Shed));
            }
        });
        Assert.True(sim.Figures.States[man].IsDown);
        Assert.InRange(sim.Player.Position.X, -14.5f, -10f);
        Assert.Equal(kills, sim.Mission.Stats.Kills);
    }

    /// <summary>Guns on the floor of the shed were taken up from the seat, in the middle of the last scene.</summary>
    [Fact]
    public void NoGunIsPickedUp_OnceAboard()
    {
        // One of them is blown up beside the way out, and what he had lies on it.
        GameSim sim = EscapeSystemsTests.AtTheMachine(spare: "shed.2");
        sim.Figures.Place(Index(sim, "shed.2"), new Vector3(-12f, Escape.ShedY, 86f), 0f, sim.Level.RoomIndex(Escape.Shed));
        sim.Explode(new Vector3(-12f, Escape.ShedY + 1f, 86f), 1.2f, 500f);
        Run(sim, 2f);
        Assert.Contains(sim.Guards.LooseGuns.ToArray(), gun => gun.There && Vector3.Distance(gun.Position, new Vector3(-12f, Escape.ShedY, 86f)) < 1.5f);
        GetOn(sim);
        sim.Messages.Clear();
        int guns = sim.Weapons.Slots.Count, rounds = sim.Weapons.Slots.Sum(slot => slot.Magazine + slot.Reserve);
        Run(sim, 14f);
        Assert.Equal(guns, sim.Weapons.Slots.Count);
        Assert.Equal(rounds, sim.Weapons.Slots.Sum(slot => slot.Magazine + slot.Reserve));
        Assert.DoesNotContain(sim.Messages, line => line.Contains("PICKED UP", StringComparison.Ordinal));
    }

    /// <summary>The box came in behind whoever was at the window, and nothing said so.</summary>
    [Fact]
    public void ABoxNobodyHasTouched_IsPointedOut_AndOneInHandIsNot()
    {
        const string Words = "SOMETHING HAS COME UNDER THE DOOR";
        GameSim sim = Bays.NewSim(Level.Build(Escape.Build()), Escape.Bay, Difficulty.Agent);
        Run(sim, Escape.QuietSeconds + Escape.ParcelSeconds);
        Assert.DoesNotContain(Words, sim.Messages);
        Run(sim, Escape.UnseenSeconds + 1f);
        Assert.Single(sim.Messages, Words);

        sim = Bays.NewSim(Level.Build(Escape.Build()), Escape.Bay, Difficulty.Agent);
        sim.Player.Place(sim.Level, new Vector3(3.5f, Escape.CellY, 7.6f), MathF.PI);
        Run(sim, 30f, until: () => sim.MoversArrived > 0);
        Run(sim, 2f, Use);
        Run(sim, 20f);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("earpiece"));
        Assert.DoesNotContain(Words, sim.Messages);
    }

    /// <summary>The whiteouts ran by the level's clock and fell between two crossings. They start from the wall, whenever that is come to, and there is one before it is crossed.</summary>
    [Theory]
    [InlineData(0f)]
    [InlineData(47f)]
    public void TheWhiteout_ClosesIn_AsYouComeOutOnTheWall(float dawdling)
    {
        GameSim sim = EscapeSystemsTests.OnTheWall();
        sim.Player.Place(sim.Level, new Vector3(4.6f, Escape.CellY, 7.6f), 0f);
        Run(sim, dawdling);
        Assert.Equal(0f, sim.WhiteoutStrength);
        sim.Player.Place(sim.Level, new Vector3(54.5f, Escape.WallY, 7.2f), -MathF.PI / 2f);
        double began = sim.Seconds;
        Run(sim, 20f, until: () => sim.Whiteout);
        Assert.InRange(sim.Seconds - began, 3.0, 7.0);
    }

    /// <summary>Gavin, 30 Dec 2026: "only one vest before the shed fight, no second vest".</summary>
    [Fact]
    public void ThereIsOneVest_AndItIsBeforeTheShed()
    {
        ItemDef vest = Assert.Single(Escape.Build().Items, item => item.Kind == ItemKind.Armour);
        Assert.Equal(Escape.Bunks, vest.Room);
    }

    /// <summary>The words went with the men and not with the order they were marked in, so "the last of them" was said with more to come.</summary>
    [Fact]
    public void TheLastOfThem_IsSaid_OfTheLastOfThem()
    {
        GameSim sim = EscapeSystemsTests.OnTheWall();
        string[] lines = [.. sim.Level.Def.Mission!.Overwatch!.Lines.Select(line => Mission.RadioPrefix + line.ToUpperInvariant())];
        int[] marks = [.. Escape.Marks.Select(id => Index(sim, id))];

        // The player has the first two; everybody else is stood round them out of turn, the last-named nearest the head of the list's end.
        sim.Figures.Hurt(marks[0], 1000f, sim.Seconds, sim.Events);
        sim.Figures.Hurt(marks[4], 1000f, sim.Seconds, sim.Events);
        List<string> said = [];
        void Hear()
        {
            said.AddRange(sim.Messages.Where(line => lines.Contains(line)));
            sim.Messages.Clear();
        }

        // Down the last wall first, then the first, then the second.
        foreach ((Vector3 at, float yaw) in new[] { (new Vector3(80f, Escape.WallY, 56f), 0f), (new Vector3(84f, Escape.WallY, 7.2f), 0f), (new Vector3(97.6f, Escape.WallY, 40f), 0f) })
        {
            sim.Player.Place(sim.Level, at, yaw);
            Run(sim, 25f, each: () =>
            {
                Hear();
                sim.Vitals.Heal(100f);
            });
        }

        int left = marks.Count(figure => !sim.Figures.States[figure].IsDown);
        Assert.True(left == 0, $"{left} are left; said:\n{string.Join("\n", said)}");
        Assert.Equal(5, said.Count);
        Assert.Equal(lines[..4], said[..4]);
        Assert.Equal(lines[^1], said[^1]);
    }
}
