using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using SilverSight.Game.Input;
using SilverSight.Sim.Input;

namespace SilverSight.Tests.Input;

/// <summary>Device state in, <see cref="PlayerCommand"/> out.</summary>
public sealed class CommandReaderTests
{
    private static readonly MouseState NoMouse = default;
    private static readonly GamePadState NoPad = GamePadState.Default;

    [Fact]
    public void MouseRight_TurnsRight()
    {
        var reader = new CommandReader();

        reader.AddFrame(new Point(10, 0), Vector2.Zero, 0, 1f / 60f);

        Assert.True(reader.PendingYaw < 0f);
    }

    [Fact]
    public void MouseUp_LooksUp_AndInvertYFlipsIt()
    {
        var normal = new CommandReader();
        var inverted = new CommandReader(look: LookTuning.Default with { InvertY = true });

        normal.AddFrame(new Point(0, -10), Vector2.Zero, 0, 1f / 60f);
        inverted.AddFrame(new Point(0, -10), Vector2.Zero, 0, 1f / 60f);

        Assert.True(normal.PendingPitch > 0f);
        Assert.True(inverted.PendingPitch < 0f);
    }

    [Fact]
    public void Look_GatheredOverSeveralFrames_IsHandedToTheNextCommandOnce()
    {
        var reader = new CommandReader();
        reader.AddFrame(new Point(5, 0), Vector2.Zero, 0, 1f / 120f);
        reader.AddFrame(new Point(5, 0), Vector2.Zero, 0, 1f / 120f);

        PlayerCommand first = reader.TakeCommand(default, NoMouse, NoPad);
        PlayerCommand second = reader.TakeCommand(default, NoMouse, NoPad);

        Assert.Equal(-10 * LookTuning.Default.MouseRadiansPerCount, first.LookYaw, 6);
        Assert.Equal(0f, second.LookYaw);
        Assert.Equal(0f, reader.PendingYaw);
    }

    [Fact]
    public void Diagonal_IsNoFasterThanStraight()
    {
        var reader = new CommandReader();

        PlayerCommand command = reader.TakeCommand(new KeyboardState(Keys.W, Keys.D), NoMouse, NoPad);

        Assert.Equal(1f, command.Move.Length(), 5);
        Assert.True(command.Move.X > 0f && command.Move.Y > 0f);
    }

    [Fact]
    public void LeftMouse_Fires_RightMouse_Aims()
    {
        var reader = new CommandReader();
        var mouse = new MouseState(0, 0, 0, ButtonState.Pressed, ButtonState.Released, ButtonState.Pressed,
            ButtonState.Released, ButtonState.Released);

        PlayerCommand command = reader.TakeCommand(default, mouse, NoPad);

        Assert.True(command.IsHeld(CommandButtons.Fire | CommandButtons.Aim));
    }

    [Fact]
    public void ShiftWalks_ControlCrouches_SpaceJumps()
    {
        var reader = new CommandReader();

        PlayerCommand command = reader.TakeCommand(
            new KeyboardState(Keys.LeftShift, Keys.LeftControl, Keys.Space), NoMouse, NoPad);

        Assert.True(command.IsHeld(CommandButtons.Walk | CommandButtons.Crouch | CommandButtons.Jump));
    }

    [Fact]
    public void WheelNotch_HoldsNextWeaponForOneStepOnly()
    {
        var reader = new CommandReader();
        reader.AddFrame(Point.Zero, Vector2.Zero, -120, 1f / 60f);

        PlayerCommand first = reader.TakeCommand(default, NoMouse, NoPad);
        PlayerCommand second = reader.TakeCommand(default, NoMouse, NoPad);

        Assert.True(first.IsHeld(CommandButtons.NextWeapon));
        Assert.False(second.IsHeld(CommandButtons.NextWeapon));
    }

    [Fact]
    public void RightStick_TurnsAtTheTunedRate()
    {
        var reader = new CommandReader();

        reader.AddFrame(Point.Zero, new Vector2(1f, 0f), 0, 0.5f);

        Assert.Equal(-LookTuning.Default.StickYawRadiansPerSecond * 0.5f, reader.PendingYaw, 5);
    }

    [Fact]
    public void Nothing_Held_GivesAnIdleCommand()
    {
        var reader = new CommandReader();

        Assert.Equal(PlayerCommand.Idle, reader.TakeCommand(default, NoMouse, NoPad));
    }
}
