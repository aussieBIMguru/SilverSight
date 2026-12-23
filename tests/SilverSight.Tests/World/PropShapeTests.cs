using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Input;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.World;

/// <summary>
/// Boxes set at an angle, and crates that burst (Gavin, 23 Dec 2026: "objects at angles system is
/// needed"; "boxes should ideally blow up after 3 shots or so unless they're hard boxes").
/// </summary>
public sealed class PropShapeTests
{
    /// <summary>A long thin box across the hall at (20, 5), four metres by forty centimetres, turned 45 degrees.</summary>
    private static Level WithATurnedBox(float yaw = 45f) => Hall(b => b.Prop("plank", "hall", new Vector3(18f, 0f, 4.8f), new Vector3(22f, 1.5f, 5.2f), "crate_metal", 1f, yaw));

    [Fact]
    public void ATurnedBox_StopsARayWhereItReallyIs_AndNotWhereItWouldBeSquare()
    {
        Level level = WithATurnedBox();

        // Square, it would reach x = 22 along z = 5. Turned 45 degrees left, its east end is up at about (21.4, 3.6).
        Assert.False(level.RayCast(null, new Vector3(21.9f, 1f, 9f), -Vector3.UnitZ, 8f, 0, out _), "a ray down x = 21.9 should miss the turned box");
        Assert.True(level.RayCast(null, new Vector3(21f, 1f, 9f), -Vector3.UnitZ, 8f, 0, out RayHit hit));
        Assert.Equal(RayHitKind.Prop, hit.Kind);
        Assert.InRange(hit.Point.Z, 3.9f, 4.6f);

        // The face it struck leans: its normal is neither along X nor along Z.
        Assert.InRange(MathF.Abs(hit.Normal.X), 0.6f, 0.8f);
        Assert.InRange(MathF.Abs(hit.Normal.Z), 0.6f, 0.8f);

        // Sight agrees with the ray, both ways.
        Assert.False(level.HasLineOfSight(null, new Vector3(19f, 1f, 3f), new Vector3(21f, 1f, 7f)));
        Assert.True(level.HasLineOfSight(null, new Vector3(21.9f, 1f, 9f), new Vector3(21.9f, 1f, 1f)));
    }

    [Fact]
    public void ABody_IsKeptOutOfATurnedBox_AndWalksPastWhereItsSquareCornerWouldBe()
    {
        GameSim sim = new(WithATurnedBox(), new Vector3(20f, 0f, 9f), 0f);
        PropDef box = sim.Level.Props[0].Def;

        // Straight at its middle, pushing north for three seconds: it slides along the leaning face and
        // may get round the end, but is never inside the box, by its own measure.
        bool slid = false;
        for (int i = 0; i < 180; i++)
        {
            sim.Step(PlayerCommand.Idle with { Move = new Vector2(0f, 1f) }, Step);
            Vector2 here = PropShape.ToLocal(box, new Vector2(sim.Player.Position.X, sim.Player.Position.Z));
            Vector2 nearest = Vector2.Clamp(here, new Vector2(box.Min.X, box.Min.Z), new Vector2(box.Max.X, box.Max.Z));
            Assert.True(Vector2.Distance(here, nearest) > 0.25f, $"The player is inside the box: {here} in its own frame.");
            slid |= MathF.Abs(sim.Player.Position.X - 20f) > 0.5f;
        }

        Assert.True(slid, "a leaning face should turn a push straight at it into a slide along it");

        // Down the line x = 21.9, through where the square box's end would have been: clear.
        GameSim past = new(WithATurnedBox(), new Vector3(21.9f, 0f, 9f), 0f);
        Assert.True(new SilverSight.Tests.Support.WalkerBot(past).WalkTo(21.9f, 1f, seconds: 6f));
    }

    [Fact]
    public void AProp_TurnedOutOfItsRoom_IsReported_AndASquareOneThatFitsIsNot()
    {
        LevelBuilder snug = new("snug");
        snug.Box("room", 0f, 0f, 4f, 4f, 0f, 3f, Look);
        snug.Prop("fits", "room", new Vector3(0.2f, 0f, 1.8f), new Vector3(3.8f, 1f, 2.2f), "crate_metal");
        Assert.Empty(Level.Build(snug.Build()).Problems);

        LevelBuilder poking = new("poking");
        poking.Box("room", 0f, 0f, 4f, 4f, 0f, 3f, Look);
        poking.Prop("pokes", "room", new Vector3(0.2f, 0f, 0.4f), new Vector3(3.8f, 1f, 0.8f), "crate_metal", 1f, 40f);
        Assert.Contains(Level.Build(poking.Build()).Problems, problem => problem.Contains("'pokes'", StringComparison.Ordinal));
    }

    [Fact]
    public void ACrate_TakesThreeBullets_ThenBurstsAndIsNoLongerInTheWay_AndASteelBoxNeverDoes()
    {
        Level level = Hall(b =>
        {
            b.Crate("crate", "hall", new Vector3(13f, 0f, 4.5f), new Vector3(14f, 1.9f, 5.5f));
            b.Prop("steel", "hall", new Vector3(13f, 0f, 7f), new Vector3(14f, 1.9f, 8f), "crate_metal");
        });

        // Facing east at the crate, with a pistol, one shot at a time.
        GameSim sim = new(level, new Vector3(8f, 0f, 5f), -MathF.PI / 2f, loadout: [Arsenal.Find("wren9")!]);
        Run(sim, 1f);
        void Shoot()
        {
            sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Fire }, Step);
            Run(sim, 0.6f);
        }

        Shoot();
        Shoot();
        Assert.False(sim.State.PropGone[0]);
        Assert.Equal(2, sim.State.PropHits[0]);
        Assert.False(level.HasLineOfSight(sim.State, new Vector3(12f, 1f, 5f), new Vector3(15f, 1f, 5f)));

        Shoot();
        Assert.True(sim.State.PropGone[0]);
        Assert.Contains(sim.Events, e => e.Kind == SilverSight.Sim.Core.SimEventKind.Explosion);
        Assert.True(level.HasLineOfSight(sim.State, new Vector3(12f, 1f, 5f), new Vector3(15f, 1f, 5f)));
        Assert.True(new SilverSight.Tests.Support.WalkerBot(sim).WalkTo(15f, 5f, seconds: 6f));

        // Steel: as many as you like.
        GameSim hard = new(level, new Vector3(8f, 0f, 7.5f), -MathF.PI / 2f, loadout: [Arsenal.Find("wren9")!]);
        Run(hard, 1f);
        for (int i = 0; i < 6; i++)
        {
            hard.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Fire }, Step);
            Run(hard, 0.6f);
        }

        Assert.False(hard.State.PropGone[1]);
    }
}
