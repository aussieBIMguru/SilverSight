using System.Numerics;
using SilverSight.Sim.Input;
using SilverSight.Sim.Player;

namespace SilverSight.Tests.Player;

/// <summary>The free camera used to look round rooms before the player body exists.</summary>
public sealed class SpectatorTests
{
    private const float Step = 1f / 60f;

    [Fact]
    public void Forward_AtYawZero_FacesMinusZ()
    {
        Vector3 forward = Spectator.Forward(0f, 0f);

        Assert.Equal(-1f, forward.Z, 5);
        Assert.Equal(0f, forward.X, 5);
    }

    [Fact]
    public void PositiveYaw_TurnsLeft()
    {
        Vector3 forward = Spectator.Forward(MathF.PI / 2f, 0f);

        Assert.Equal(-1f, forward.X, 5);
    }

    [Fact]
    public void OneSecondForward_MovesRunSpeedAlongTheView()
    {
        var spectator = new Spectator(Vector3.Zero, 0f, 0f);
        var forward = new PlayerCommand(new Vector2(0f, 1f), 0f, 0f, CommandButtons.None);

        for (int i = 0; i < 60; i++)
        {
            spectator.Step(forward, Step);
        }

        Assert.Equal(-SpectatorTuning.Default.RunSpeed, spectator.Position.Z, 3);
    }

    [Fact]
    public void Walk_IsSlowerThanRun()
    {
        var running = new Spectator(Vector3.Zero, 0f, 0f);
        var walking = new Spectator(Vector3.Zero, 0f, 0f);

        running.Step(new PlayerCommand(Vector2.UnitY, 0f, 0f, CommandButtons.None), Step);
        walking.Step(new PlayerCommand(Vector2.UnitY, 0f, 0f, CommandButtons.Walk), Step);

        Assert.True(walking.Position.Length() < running.Position.Length());
    }

    [Fact]
    public void Strafe_Right_MovesPlusXAtYawZero()
    {
        var spectator = new Spectator(Vector3.Zero, 0f, 0f);

        spectator.Step(new PlayerCommand(Vector2.UnitX, 0f, 0f, CommandButtons.None), Step);

        Assert.True(spectator.Position.X > 0f);
    }

    [Fact]
    public void Pitch_IsClampedToTheTuningLimit()
    {
        var spectator = new Spectator(Vector3.Zero, 0f, 0f);

        spectator.Step(new PlayerCommand(Vector2.Zero, 0f, 10f, CommandButtons.None), Step);

        Assert.Equal(SpectatorTuning.Default.MaxPitch, spectator.Pitch);
    }

    [Fact]
    public void Step_KeepsThePreviousPositionForSmoothDrawing()
    {
        var spectator = new Spectator(Vector3.Zero, 0f, 0f);
        spectator.Step(new PlayerCommand(Vector2.UnitY, 0f, 0f, CommandButtons.None), Step);
        Vector3 afterFirst = spectator.Position;

        spectator.Step(new PlayerCommand(Vector2.UnitY, 0f, 0f, CommandButtons.None), Step);

        Assert.Equal(afterFirst, spectator.PreviousPosition);
    }

    [Fact]
    public void JumpAndCrouch_FlyUpAndDown()
    {
        var up = new Spectator(Vector3.Zero, 0f, 0f);
        var down = new Spectator(Vector3.Zero, 0f, 0f);

        up.Step(new PlayerCommand(Vector2.Zero, 0f, 0f, CommandButtons.Jump), Step);
        down.Step(new PlayerCommand(Vector2.Zero, 0f, 0f, CommandButtons.Crouch), Step);

        Assert.True(up.Position.Y > 0f);
        Assert.True(down.Position.Y < 0f);
    }
}
