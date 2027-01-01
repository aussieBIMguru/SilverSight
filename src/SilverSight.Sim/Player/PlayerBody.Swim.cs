using System.Numerics;
using SilverSight.Sim.Input;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Player;

// The body in water deep enough to swim in (R64; RoomDef.WaterY). It has no weight there: it goes where the view looks, rises with
// Jump and sinks with Crouch, and the surface holds it with the eyes just out.
public sealed partial class PlayerBody
{
    private bool _leaping;

    /// <summary>True while swimming: the feet are on nothing, and nothing pulls them down.</summary>
    public bool Swimming { get; private set; }

    /// <summary>Whether there is water here to swim in, over ground too deep to stand on. Needs what is round the body to have been gathered.</summary>
    private bool InDeepWater(Level level, Vector2 plan, float feet, float rise)
    {
        if (level.Rooms[Room].Def.WaterY is not float surface)
        {
            return false;
        }

        // On the way up out of it after a leap: in the air until the leap is spent.
        _leaping &= rise > 0f;
        if (_leaping)
        {
            return false;
        }

        // Once swimming, on into the shallows until the feet are all but on the ground; on foot, out until it is over the chest.
        float ground = _collider.SupportHeight(level, plan, feet, Shape, level.Rooms[Room].FloorAt(plan));
        return surface - ground > (Swimming ? _tuning.StandDepth : _tuning.SwimDepth) && feet < surface - _tuning.FloatDepth + 0.05f;
    }

    /// <summary>One step's change of speed in the water.</summary>
    private void Stroke(in PlayerCommand command, Vector2 across, float surface, float feet, bool jumpPressed, float stepSeconds, ref Vector2 planVelocity, ref float rise)
    {
        // At the surface a fresh press of Jump is a leap for the edge; held from below, it only brings you up.
        bool afloat = feet >= surface - _tuning.FloatDepth - 0.1f;
        if (afloat && jumpPressed)
        {
            _leaping = true;
            Swimming = false;
            rise = MathF.Sqrt(2f * _tuning.Gravity * _tuning.LeapHeight);
            return;
        }

        float up = (command.IsHeld(CommandButtons.Jump) ? 1f : 0f) - (command.IsHeld(CommandButtons.Crouch) ? 1f : 0f);
        float ahead = command.Move.Y, climb = MathF.Sin(Pitch);

        // Looking slightly down while afloat, as anybody does crossing a pool, is not a wish to dive.
        if (afloat && Pitch > -_tuning.DivePitch)
        {
            climb = MathF.Max(0f, climb);
        }

        Vector2 forward = new(-MathF.Sin(Yaw), -MathF.Cos(Yaw));
        float level = MathF.Sqrt(1f - climb * climb);
        Vector2 plan = across - forward * (ahead * (1f - level));
        Vector3 wish = new(plan.X, ahead * climb + up, plan.Y);
        if (wish.LengthSquared() > 1f)
        {
            wish = Vector3.Normalize(wish);
        }

        Vector3 wanted = wish * (command.IsHeld(CommandButtons.Walk) ? _tuning.SwimSpeed * 0.5f : _tuning.SwimSpeed);
        Vector3 now = new(planVelocity.X, rise, planVelocity.Y), change = wanted - now;
        float most = _tuning.SwimAcceleration * stepSeconds, size = change.Length();
        now = size <= most ? wanted : now + change * (most / size);
        planVelocity = new Vector2(now.X, now.Z);
        rise = now.Y;
    }
}
