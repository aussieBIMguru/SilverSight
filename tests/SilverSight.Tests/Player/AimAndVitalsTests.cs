using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Player;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using SilverSight.Tests.World;

namespace SilverSight.Tests.Player;

/// <summary>Precision aim, health and armour, wall buttons, and how far noise carries.</summary>
public sealed class AimAndVitalsTests
{
    private const float Step = 1f / 60f;
    private const float East = -MathF.PI / 2f;

    private static readonly PlayerCommand Aim = new(Vector2.Zero, 0f, 0f, CommandButtons.Aim);

    private static GameSim InRoom(params WeaponDefinition[] loadout)
    {
        GameSim sim = new(TestLevels.OneRoom(), new Vector3(5f, 0f, 8f), 0f, loadout: loadout.Length > 0 ? loadout : null);
        Run(sim, PlayerCommand.Idle, 0.6f);
        return sim;
    }

    private static void Run(GameSim sim, PlayerCommand command, float seconds)
    {
        for (int i = 0; i < (int)MathF.Round(seconds / Step); i++)
        {
            sim.Step(command, Step);
        }
    }

    [Fact]
    public void Aiming_Zooms_SlowsMovement_AndLettingGoUndoesBoth()
    {
        GameSim sim = InRoom();

        Run(sim, Aim with { Move = new Vector2(0f, 1f) }, 0.5f);
        Assert.True(sim.Aim.Aiming);
        Assert.Equal(Arsenal.Wren9.AimFieldOfViewDegrees, sim.Aim.FieldOfViewDegrees, 2);
        float aimedSpeed = new Vector2(sim.Player.Velocity.X, sim.Player.Velocity.Z).Length();
        Assert.Equal(sim.Player.Tuning.RunSpeed * sim.Aim.Tuning.MoveScale, aimedSpeed, 2);

        Run(sim, PlayerCommand.Idle, 0.5f);
        Assert.False(sim.Aim.Aiming);
        Assert.Equal(sim.Aim.Tuning.HipFieldOfViewDegrees, sim.Aim.FieldOfViewDegrees, 2);
        Assert.Equal(Vector2.Zero, sim.Aim.Offset);
    }

    [Fact]
    public void WhileAiming_LookMovesTheCrosshair_AndOnlyTurnsTheViewAtTheEdge()
    {
        GameSim sim = InRoom();
        Run(sim, Aim, 0.3f);
        float yawBefore = sim.Player.Yaw;

        // Look is slowed to suit the zoom, so the crosshair crosses the screen at the pace the view would turn.
        float scale = PlayerAim.LookScale(sim.Aim.FieldOfViewDegrees, sim.Aim.Tuning);
        Assert.InRange(scale, 0.7f, 0.85f);

        // A small look to the right: the crosshair moves, the view doesn't.
        sim.Step(Aim with { LookYaw = -0.05f, LookPitch = 0.02f }, Step);
        Assert.Equal(0.05f * scale, sim.Aim.Offset.X, 4);
        Assert.Equal(0.02f * scale, sim.Aim.Offset.Y, 4);
        Assert.Equal(yawBefore, sim.Player.Yaw);

        // A big one: the crosshair stops at the edge of its area and the rest turns the view.
        sim.Step(Aim with { LookYaw = -1f }, Step);
        float limit = MathF.Tan(sim.Aim.FieldOfViewDegrees * MathF.PI / 360f) * sim.Aim.Tuning.Aspect * sim.Aim.Tuning.FreeArea;
        Assert.Equal(limit, sim.Aim.Offset.X, 4);
        Assert.Equal(yawBefore - (1.05f * scale - limit), sim.Player.Yaw, 3);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ThroughTheScope_LookTurnsTheViewItself_Smoothly_NotInJumps(bool secondZoom)
    {
        // Play-test, R4: the scope "feels locked to a grid". One count of the mouse moved the scoped picture
        // 1.5 low-res pixels at the first zoom and 3.4 at the second, and look went into a crosshair the
        // scope doesn't show before it turned the view.
        GameSim sim = InRoom(Arsenal.Longacre);
        Run(sim, Aim, 0.4f);
        if (secondZoom)
        {
            sim.Step(Aim with { Buttons = CommandButtons.Aim | CommandButtons.NextWeapon }, Step);
            Run(sim, Aim, 0.4f);
        }

        float mouseCount = SilverSight.Game.Input.LookTuning.Default.MouseRadiansPerCount;
        float yawBefore = sim.Player.Yaw, pitchBefore = sim.Player.Pitch;
        sim.Step(Aim with { LookYaw = -mouseCount, LookPitch = -mouseCount }, Step);

        // All of it turned the view, at once, and none went into a hidden crosshair.
        float turned = yawBefore - sim.Player.Yaw;
        Assert.True(turned > 0f, "the very first count should turn the view");
        Assert.Equal(turned, pitchBefore - sim.Player.Pitch, 5);
        Assert.Equal(Vector2.Zero, sim.Aim.Offset);

        // And by less than one low-res pixel of the 240-line picture, so the view glides.
        float radiansPerPixel = sim.Aim.FieldOfViewDegrees * MathF.PI / 180f / 240f;
        Assert.InRange(turned / radiansPerPixel, 0.05f, 1f);
    }

    [Fact]
    public void LookIsSlowedInProportionToTheZoom()
    {
        AimTuning tuning = AimTuning.Default;

        Assert.Equal(1f, PlayerAim.LookScale(tuning.HipFieldOfViewDegrees, tuning), 4);
        Assert.InRange(PlayerAim.LookScale(20f, tuning), 0.29f, 0.32f);
        Assert.InRange(PlayerAim.LookScale(9f, tuning), 0.13f, 0.14f);
    }

    [Fact]
    public void Shots_GoWhereTheCrosshairPoints()
    {
        GameSim sim = InRoom(Arsenal.Wren9 with { BaseSpreadDegrees = 0f, AimSpreadScale = 0f });
        Run(sim, Aim, 0.3f);
        sim.Step(Aim with { LookYaw = -0.1f }, Step);
        sim.Events.Clear();

        sim.Step(Aim with { Buttons = CommandButtons.Aim | CommandButtons.Fire }, Step);

        // Facing north from x = 5, z = 8, the wall is 8 m off: the shot lands 8 m times the crosshair's offset to the right.
        SimEvent hit = Assert.Single(sim.Events, e => e.Kind == SimEventKind.BulletHit);
        Assert.True(sim.Aim.Offset.X > 0.05f);
        Assert.Equal(5f + 8f * sim.Aim.Offset.X, hit.Position.X, 2);
        Assert.Equal(sim.Player.Eye.Y, hit.Position.Y, 2);
    }

    [Fact]
    public void Wheel_ChangesZoomOnAScopedGun_InsteadOfChangingWeapon()
    {
        GameSim sim = InRoom(Arsenal.Longacre, Arsenal.Wren9);
        Run(sim, Aim, 0.4f);
        Assert.Equal(Arsenal.Longacre.AimFieldOfViewDegrees, sim.Aim.FieldOfViewDegrees, 2);

        sim.Step(Aim with { Buttons = CommandButtons.Aim | CommandButtons.NextWeapon }, Step);
        Run(sim, Aim, 0.4f);

        Assert.Equal(Arsenal.Longacre.SecondAimFieldOfViewDegrees, sim.Aim.FieldOfViewDegrees, 2);
        Assert.Equal(0, sim.Weapons.CurrentIndex);

        // Not aiming, the wheel changes weapon as usual.
        Run(sim, PlayerCommand.Idle, 0.3f);
        sim.Step(new PlayerCommand(Vector2.Zero, 0f, 0f, CommandButtons.NextWeapon), Step);
        Run(sim, PlayerCommand.Idle, 1.2f);
        Assert.Equal(1, sim.Weapons.CurrentIndex);
    }

    [Fact]
    public void CannotAim_WhileReloadingOrHolstered()
    {
        GameSim sim = InRoom();
        sim.Step(new PlayerCommand(Vector2.Zero, 0f, 0f, CommandButtons.Holster), Step);
        Run(sim, PlayerCommand.Idle, 0.5f);

        Run(sim, Aim, 0.3f);

        Assert.False(sim.Aim.Aiming);
    }

    [Fact]
    public void Armour_SoaksDamageFirst_ThenHealth()
    {
        PlayerVitals vitals = new();
        vitals.AddArmour(30f);

        vitals.Hurt(20f, Vector3.UnitX, Vector3.Zero);
        Assert.Equal((100f, 10f), (vitals.Health, vitals.Armour));

        vitals.Step(1f);
        vitals.Hurt(25f, Vector3.UnitX, Vector3.Zero);
        Assert.Equal((85f, 0f), (vitals.Health, vitals.Armour));
    }

    [Fact]
    public void HitsCloseTogether_DoLess_SoABurstCannotDeleteYou()
    {
        PlayerVitals vitals = new();
        List<SimEvent> events = [];

        vitals.Hurt(20f, Vector3.UnitX, Vector3.Zero, events);
        vitals.Step(0.1f);
        float second = vitals.Hurt(20f, Vector3.UnitX, Vector3.Zero, events);
        vitals.Step(PlayerVitals.ShieldedSeconds + 0.1f);
        float third = vitals.Hurt(20f, Vector3.UnitX, Vector3.Zero, events);

        Assert.Equal(10f, second);
        Assert.Equal(20f, third);
        Assert.Equal(50f, vitals.Health);
        Assert.Equal(3, events.Count(e => e.Kind == SimEventKind.PlayerHurt));
    }

    [Fact]
    public void Health_NeverGoesBelowNothing_OrAboveFull()
    {
        PlayerVitals vitals = new();

        vitals.Hurt(500f, Vector3.UnitX, Vector3.Zero);
        Assert.Equal(0f, vitals.Health);
        Assert.True(vitals.IsDown);

        vitals.Heal(500f);
        vitals.AddArmour(500f);
        Assert.Equal((PlayerVitals.MaxHealth, PlayerVitals.MaxArmour), (vitals.Health, vitals.Armour));
    }

    [Fact]
    public void Buttons_HurtHealArmourAndGiveAmmo_WhenUsedFromInFront()
    {
        Level level = TestLevels.OneRoom(b =>
        {
            b.Button("hurt", "room", new Vector3(5f, 1.3f, 0.02f), ButtonAction.Hurt, "sign_danger");
            b.Button("ammo", "room", new Vector3(9.98f, 1.3f, 5f), ButtonAction.Ammo, "sign_exit");
        });
        GameSim sim = new(level, new Vector3(5f, 0f, 1.2f), 0f);
        PlayerCommand use = new(Vector2.Zero, 0f, 0f, CommandButtons.Use);
        Run(sim, PlayerCommand.Idle, 0.5f);

        sim.Step(use, Step);
        Assert.Equal(PlayerVitals.MaxHealth - GameSim.ButtonAmount, sim.Vitals.Health);
        SimEvent hurt = Assert.Single(sim.Events, e => e.Kind == SimEventKind.PlayerHurt);
        Assert.True(hurt.Direction.Z < -0.5f);
        Assert.Contains("HIT", sim.Messages);

        // Facing away from it, nothing happens; the ammo button across the room is out of reach.
        sim.Step(new PlayerCommand(Vector2.Zero, MathF.PI, 0f, CommandButtons.None), Step);
        sim.Step(use, Step);
        Assert.Equal(PlayerVitals.MaxHealth - GameSim.ButtonAmount, sim.Vitals.Health);
        Assert.Equal(Arsenal.Wren9.StartingReserve + Arsenal.HaldenS.StartingReserve, sim.Weapons.Slots[0].Reserve);
    }

    [Fact]
    public void Sound_FadesWithDistance_AndIsUnheardBeyondItsReach()
    {
        Level level = TestLevels.OneRoom();
        LevelState state = new(level);

        HeardSound near = SoundPaths.Heard(level, state, new Vector3(1f, 1f, 1f), 0, 20f, new Vector3(3f, 1f, 1f), 0);
        HeardSound far = SoundPaths.Heard(level, state, new Vector3(1f, 1f, 1f), 0, 20f, new Vector3(9f, 1f, 9f), 0);
        HeardSound beyond = SoundPaths.Heard(level, state, new Vector3(1f, 1f, 1f), 0, 5f, new Vector3(9f, 1f, 9f), 0);

        Assert.Equal(0.9f, near.Strength, 3);
        Assert.True(far.Strength < near.Strength && far.Strength > 0f);
        Assert.Equal(0f, beyond.Strength);
        Assert.False(near.Muffled);
    }

    [Fact]
    public void ARifleNextDoor_IsHeardThroughAShutDoor_ButASilencedPistolIsNot()
    {
        Level level = TestLevels.TwoRooms(new DoorDef(DoorKind.Slide, "door"));
        LevelState state = new(level);
        Vector3 shooter = new(-3f, 1.5f, 3f), listener = new(3f, 1.5f, 3f);
        int west = level.RoomIndex("west"), east = level.RoomIndex("east");

        HeardSound rifle = SoundPaths.Heard(level, state, shooter, west, Arsenal.KoltVarga74.NoiseMetres, listener, east);
        HeardSound silenced = SoundPaths.Heard(level, state, shooter, west, Arsenal.HaldenS.NoiseMetres, listener, east);

        Assert.True(rifle.Strength > 0.2f);
        Assert.True(rifle.Muffled);
        Assert.Equal(0f, silenced.Strength);

        // It seems to come from the doorway, not through the wall.
        Assert.InRange(rifle.From.X, -0.1f, 0.4f);

        // With the door open the rifle is louder and clear.
        state.DoorOpen[0] = 1f;
        HeardSound open = SoundPaths.Heard(level, state, shooter, west, Arsenal.KoltVarga74.NoiseMetres, listener, east);
        Assert.True(open.Strength > rifle.Strength + 0.2f);
        Assert.False(open.Muffled);
    }

    [Fact]
    public void Sound_GoesRoundByTheDoorway_NotStraightThroughTheWall()
    {
        Level level = TestLevels.TwoRooms();
        LevelState state = new(level);

        // Both hard against the dividing wall but far from the doorway: 1 m apart through the wall, about 5 m by the door.
        HeardSound heard = SoundPaths.Heard(
            level, state, new Vector3(-0.5f, 1f, 0.5f), level.RoomIndex("west"), 20f, new Vector3(0.8f, 1f, 0.5f), level.RoomIndex("east"));

        Assert.InRange(heard.Strength, 0.4f, 0.75f);
    }
}
