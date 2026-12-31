using Microsoft.Xna.Framework;
using SilverSight.Game.Rendering;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using SilverSight.Tests.Levels;
using static SilverSight.Tests.Actors.GuardWorld;
using N = System.Numerics;

namespace SilverSight.Tests.Rendering;

/// <summary>
/// Bullet marks on things that move, break or shut. Gavin, 1 Jan 2027: "if i shoot bullets on things then they shut/move, the bullet impact
/// holes stay floating". Doors had their own (<see cref="DoorMarkTests"/>); everything else was marked in the world.
/// </summary>
public sealed class PropMarkTests
{
    private static GameSim ByACrate() => new(
        Hall(b => b.Prop("crate", "hall", new N.Vector3(11f, 0f, 4f), new N.Vector3(12f, 2f, 6f), "crate_metal")),
        new N.Vector3(8f, 0f, 5f), -MathF.PI / 2f, loadout: [Arsenal.Crimson8]);

    [Fact]
    public void AStrikeOnAProp_SaysWhichPropItWas()
    {
        GameSim sim = ByACrate();
        Run(sim, 1f);
        sim.Events.Clear();
        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Fire }, 1f / 60f);
        SimEvent hit = Assert.Single(sim.Events, one => one.Kind == SimEventKind.BulletHit);
        Assert.Equal("crate", sim.Level.Props[hit.Prop].Def.Id);
    }

    [Fact]
    public void AMark_GoesWhereItsPropGoes()
    {
        GameSim sim = ByACrate();
        int crate = sim.Level.Props.ToList().FindIndex(one => one.Def.Id == "crate");
        PropDef def = sim.Level.Props[crate].Def;
        Vector3 struck = new(11f, 1.5f, 5.2f);
        Matrix still = EffectsView.PropPlacement(def, sim.State, crate);
        Assert.True(Vector3.Distance(struck, Vector3.Transform(EffectsView.PointAsBuilt(def, still, struck), still)) < 1e-3f);

        // Shifted and lifted, by just that much.
        sim.State.PropShift[crate] = new N.Vector3(0f, 0f, 1.5f);
        sim.State.PropLift[crate] = 0.25f;
        Matrix moved = EffectsView.PropPlacement(def, sim.State, crate);
        Assert.True(Vector3.Distance(struck + new Vector3(0f, 0.25f, 1.5f), Vector3.Transform(struck, moved)) < 1e-3f);

        // Struck where it is drawn, it is the same place on it; and struck where it was built, though it is drawn elsewhere, it is on it too.
        Assert.True(Vector3.Distance(struck, EffectsView.PointAsBuilt(def, moved, struck + new Vector3(0f, 0.25f, 1.5f))) < 1e-3f);
        sim.State.PropShift[crate] = new N.Vector3(0f, 0f, 30f);
        Assert.Equal(struck, EffectsView.PointAsBuilt(def, EffectsView.PropPlacement(def, sim.State, crate), struck));

        // Lying down about its foot, what was 1.5 m up it is by the floor.
        sim.State.PropShift[crate] = default;
        sim.State.PropLift[crate] = 0f;
        sim.State.PropTilt[crate] = MathF.PI / 2f;
        sim.State.PropHingeY[crate] = 0f;
        Vector3 down = Vector3.Transform(new Vector3(11f, 1.5f, 5f), EffectsView.PropPlacement(def, sim.State, crate));
        Assert.InRange(down.Y, -0.01f, 0.01f);
        Assert.InRange(MathF.Abs(down.Z - 5f), 1.49f, 1.51f);
    }

    /// <summary>TRIAL's range: the holes are in the board, flat on its face, and lie down with it.</summary>
    [Fact]
    public void AStrikeOnABoard_IsOnTheFaceOfThatBoard()
    {
        GameSim sim = TrialRun.NewSimAt("secret", 8f, -3f);
        TrialRun.Shoot(sim, _ => false, () => sim.BoardsDown > 0);
        SimEvent hit = sim.Events.Last(one => one.Kind == SimEventKind.BulletHit);
        Assert.True(hit.Prop >= 0);
        Assert.Equal(1f, MathF.Abs(hit.Direction.Z));
        PropDef board = sim.Level.Props[hit.Prop].Def;
        Vector3 on = EffectsView.PointAsBuilt(board, EffectsView.PropPlacement(board, sim.State, hit.Prop), hit.Position.ToXna());
        Assert.InRange(on.Y, board.Min.Y, board.Max.Y);
        Assert.InRange(on.X, board.Min.X, board.Max.X);
    }
}
