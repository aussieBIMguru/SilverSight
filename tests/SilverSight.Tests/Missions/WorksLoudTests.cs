using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Input;
using SilverSight.Sim.Missions;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Missions;

/// <summary>The rules FACTORY's loud half needed (R67): places that count only on the way back, those who got out counted, and a helicopter brought down by a partner or with its men still aboard.</summary>
public sealed class WorksLoudTests
{
    private const int Party = 5, Ropes = 6, Aboard = 7;
    private const float HoverY = 12f;
    private static readonly GuardDef Worker = new() { Unarmed = true };
    private static readonly float[] Everywhere = [0f, 0f, 60f, 60f];

    private static GameSim Fresh(Level level, Vector3 player) => new(level, player, MathF.PI / 2f, seed: 1, guardTuning: Quiet);

    /// <summary>A place crossed on the way in, and again on the way back: only the second time is anybody waiting for it.</summary>
    [Fact]
    public void APlaceThatCountsAfterSomething_SetsNothingOffBeforeIt()
    {
        Level level = TwoHalls(null, b =>
        {
            b.Pad("land", "east", new Vector3(22f, 0f, 5f), 90f);
            b.Guard("party", "east", new Vector3(22f, 0f, 8f), 90f, Soldier() with { Wave = Party, Hidden = true });
            b.Guard("rope", "east", new Vector3(22f, 0f, 2f), 90f, Soldier() with { Wave = Ropes, Hidden = true });
            b.Mission = new MissionDef("TEST")
            {
                Objectives = [new ObjectiveDef("far", ObjectiveKind.Reach, "Get there") { Targets = ["east"] }, new ObjectiveDef("wait", ObjectiveKind.Hold, "Wait")],
                Parties = [new PartyDef(Party) { Box = Everywhere, BoxAfter = "far" }],
                Drops = [new DropDef(Ropes, [new DropLine("land", 3.5f)]) { Box = Everywhere, BoxAfter = "far" }],
            };
        });
        GameSim sim = Fresh(level, new Vector3(5f, 0f, 5f));
        Run(sim, 2f);
        Assert.Equal((0, 0), (sim.PartiesOut, sim.DropsBegun));

        sim.Player.Place(sim.Level, new Vector3(20f, 0f, 5f), MathF.PI / 2f);
        Run(sim, 1f);
        Assert.Equal((1, 1), (sim.PartiesOut, sim.DropsBegun));
    }

    [Fact]
    public void WhenItIsOver_TheScreenSaysHowManyGotOut_Once()
    {
        Level level = TwoHalls(null, b =>
        {
            b.Guard("worker", "west", new Vector3(8f, 0f, 3f), 90f, Worker);
            b.Pad("away", "west", new Vector3(3f, 0f, 3f), 0f);
            b.Mission = new MissionDef("TEST")
            {
                FleeTo = ["away"],
                Truce = new TruceDef("there", ["enemy"]) { Hunted = true, AfterSeconds = 0.5f, CountedAt = "far" },
                Objectives = [new ObjectiveDef("there", ObjectiveKind.Reach, "Get there") { Targets = ["west"] }, new ObjectiveDef("far", ObjectiveKind.Reach, "Get on") { Targets = ["east"] }, new ObjectiveDef("wait", ObjectiveKind.Hold, "Wait")],
            };
        });
        GameSim sim = Fresh(level, new Vector3(1f, 0f, 9f));
        Assert.True(RunUntil(sim, () => sim.Guards.GotAway == 1, 6f) > 0f);
        Run(sim, 0.5f);
        Assert.DoesNotContain(sim.Messages, line => line.Contains("GOT OUT", StringComparison.Ordinal));

        sim.Player.Place(sim.Level, new Vector3(20f, 0f, 5f), MathF.PI / 2f);
        Run(sim, 1f);
        Assert.Equal("1 OF 1 GOT OUT ALIVE", Assert.Single(sim.Messages, line => line.Contains("GOT OUT", StringComparison.Ordinal)));
    }

    /// <summary>A field with a helicopter that brings two and goes, a partner, and an objective that wants both of the two.</summary>
    private static GameSim UnderAHelicopter(float? partnerHits)
    {
        LevelBuilder b = new("field");
        b.Box("field", 0f, 0f, 80f, 40f, 0f, 4f, Look, room => room with { Ambient = Lit, OpenSky = true });
        b.Scenery("heli.body", "field", new Vector3(38.5f, HoverY, 17f), new Vector3(41.5f, HoverY + 2f, 23f), "steel");
        b.Scenery("wreck.body", "field", new Vector3(58f, 0f, 33f), new Vector3(62f, 1.6f, 39f), "steel");
        b.Glass("pane.near", "field", new Vector3(69f, 0f, 35f), new Vector3(69.1f, 2f, 37f));
        b.Glass("pane.far", "field", new Vector3(77f, 0f, 35f), new Vector3(77.1f, 2f, 37f));
        b.Pad("land", "field", new Vector3(40f, 0f, 20f), 90f);
        b.Ally("friend", "field", new Vector3(12f, 0f, 20f), -90f, "guard");
        foreach (int i in (int[])[1, 2])
        {
            b.Guard($"rope.{i}", "field", new Vector3(76f, 0f, 30f + i), 90f, Soldier() with { Wave = Aboard, Hidden = true });
        }

        b.Mission = new MissionDef("TEST")
        {
            Partner = new PartnerDef("friend", "go") { HitChance = 0f },
            Objectives = [new ObjectiveDef("go", ObjectiveKind.Reach, "Go") { Targets = ["field"] }, new ObjectiveDef("clear", ObjectiveKind.Eliminate, "Clear them") { Targets = ["rope.1", "rope.2"] }, new ObjectiveDef("wait", ObjectiveKind.Hold, "Wait")],
            Drops = [new DropDef(Aboard, [new DropLine("land", HoverY) { From = "heli.body" }]) { Helicopter = "one" }],
        };
        LevelDef def = b.Build() with
        {
            Helicopters =
            [
                new HelicopterDef("one", "heli.", "heli.body")
                {
                    After = "go", AfterSeconds = 1f, From = new Vector3(0f, 10f, -60f), Away = new Vector3(0f, 25f, 90f), FlySeconds = 6f, HoverSeconds = 3f, CrashAt = new Vector3(60f, 0f, 36f), ShattersMetres = 13f, Wreck = "wreck.", PartnerHits = partnerHits,
                },
            ],
        };
        Assert.Empty(b.Problems);
        return new GameSim(Level.Build(def), new Vector3(16f, 0f, 20f), -MathF.PI / 2f, loadout: [Arsenal.Launcher], guardTuning: Quiet);
    }

    [Theory]
    [InlineData(1f, true)]
    [InlineData(null, false)]
    public void ThePartnerHitsItsTank_AsItTurnsAway_WhereThatIsAskedFor(float? after, bool down)
    {
        GameSim sim = UnderAHelicopter(after);
        Assert.True(RunUntil(sim, () => sim.HelicopterDoing(0) == HelicopterStage.Leaving, 30f) > 0f);
        Assert.Equal(1, sim.DropsBegun);
        RunUntil(sim, () => sim.HelicopterDoing(0) is HelicopterStage.Down or HelicopterStage.Left, 20f);
        Assert.Equal(down ? HelicopterStage.Down : HelicopterStage.Left, sim.HelicopterDoing(0));
        Assert.Equal(down, sim.Messages.Contains(GameSim.TankGoneMessage));

        // The pane by the wreck is out of its blast's reach, and breaks all the same; one a long way off doesn't.
        bool Gone(string pane) => sim.State.PropGone[sim.Level.Props.ToList().FindIndex(prop => prop.Def.Id == pane)];
        Assert.Equal((down, false), (Gone("pane.near"), Gone("pane.far")));
    }

    /// <summary>Hit on its way in, with everybody still aboard: none of them can ever be found on the ground, so they have to count as dealt with.</summary>
    [Fact]
    public void BroughtDownBeforeItsRopesAreOut_ItTakesItsMenWithIt()
    {
        GameSim sim = UnderAHelicopter(null);
        Assert.True(RunUntil(sim, () => sim.HelicopterDoing(0) == HelicopterStage.Coming, 12f) > 0f);

        // Followed in the sight, and the rocket loosed as soon as it has hold of it.
        for (int i = 0; i < 600 && sim.HelicopterDoing(0) == HelicopterStage.Coming; i++)
        {
            Vector3 to = Vector3.Normalize(sim.HelicopterAt(0) - sim.ViewEye), aim = sim.Aim.Direction(sim.Player.Yaw, sim.Player.Pitch);
            float yaw = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - MathF.Atan2(-aim.X, -aim.Z), MathF.Tau);
            sim.Step(PlayerCommand.Idle with { LookYaw = yaw, LookPitch = MathF.Asin(to.Y) - MathF.Asin(aim.Y), Buttons = CommandButtons.Aim | (sim.Locked ? CommandButtons.Fire : CommandButtons.None) }, Step);
        }

        Assert.Equal(HelicopterStage.Falling, sim.HelicopterDoing(0));
        Assert.Equal(0, sim.DropsBegun);
        Run(sim, 6f);
        Assert.Equal(0, sim.DropsBegun);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("clear"));
    }
}
