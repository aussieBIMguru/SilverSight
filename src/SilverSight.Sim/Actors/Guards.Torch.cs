using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

// Torches (ARCHIVE; Gavin, 24 Dec 2026: "guards and torch extents will be needed so you know when/where
// they will see you"). A guard with a torch throws a cone of light as wide as he sees clearly and a
// little longer than he sees at all, from near his eyes and along the line they look. It is a light like
// any other: whoever stands in it is lit, and a lit man is seen from further and sooner. So the pool on
// the floor is a fair picture of where he will see you, and the dark beside it of where he will not
// until he is close. Sight itself is still the rooms' and portals' rays; the torch adds no second rule.
public sealed partial class Guards
{
    /// <summary>How far below level a torch is pointed, in degrees, and how high it is held, in metres. First guesses.</summary>
    public const float TorchDropDegrees = 12f;

    /// <inheritdoc cref="TorchDropDegrees"/>
    public const float TorchHeight = 1.5f;

    /// <summary>
    /// How much further than he sees a torch's light is reckoned to reach. A light fades to nothing at
    /// the end of its range, so one that ended where his sight does would show no pool for the last
    /// third of it; this much further, the floor is still faintly lit at the limit of what he sees.
    /// </summary>
    public const float TorchReachScale = 1.25f;

    /// <summary>
    /// A torch's colour at its brightest: a warm white, and strong, because it is held low and strikes
    /// the floor at a shallow angle (at a third of this the pool could not be made out in a still).
    /// </summary>
    public static readonly Vector3 TorchColour = new(4.2f, 3.7f, 2.7f);

    /// <summary>
    /// A guard's torch at this moment. False if he has none, or is in no state to hold one up: down, sat
    /// at his post, or kept in reserve.
    /// </summary>
    /// <param name="index">Which guard.</param>
    /// <param name="beam">The cone of light.</param>
    /// <param name="room">The room he stands in.</param>
    public bool TorchBeam(int index, out LightBeam beam, out int room)
    {
        beam = default;
        room = -1;
        if (index < 0 || index >= _guards.Length)
        {
            return false;
        }

        GuardState guard = _guards[index];
        FigureState body = _figures.States[guard.Figure];
        if (!guard.Def.Torch || guard.Seated || body.IsDown || body.Absent || body.Room < 0 || guard.Mind is GuardMind.Down or GuardMind.Reserve)
        {
            return false;
        }

        float drop = TorchDropDegrees * MathF.PI / 180f;
        Vector3 forward = new(-MathF.Sin(body.Yaw) * MathF.Cos(drop), -MathF.Sin(drop), -MathF.Cos(body.Yaw) * MathF.Cos(drop));
        Vector3 hand = body.Position + Vector3.UnitY * TorchHeight + new Vector3(forward.X, 0f, forward.Z) * 0.3f;
        beam = new LightBeam(hand, forward, TorchColour, Tuning.SightMetres * TorchReachScale, MathF.Cos(Tuning.ClearDegrees * MathF.PI / 180f));
        room = body.Room;
        return true;
    }

    /// <summary>
    /// Whether a torch held in one room lights another: the same room, or one next to it through an
    /// opening that is not a shut door. Light does not go through walls (D-53).
    /// </summary>
    public bool TorchReaches(int torchRoom, int room)
    {
        if (torchRoom == room)
        {
            return true;
        }

        if (torchRoom < 0 || room < 0)
        {
            return false;
        }

        IReadOnlyList<int> portals = _level.Rooms[torchRoom].Portals;
        for (int i = 0; i < portals.Count; i++)
        {
            Portal portal = _level.Portals[portals[i]];
            if (portal.Other(torchRoom) == room && (portal.Door < 0 || _state.DoorOpen[portal.Door] >= DoorRules.BlocksRaysBelow))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The light every torch throws on a point, each only if it has a clear line to it.</summary>
    private Vector3 TorchLightOn(Vector3 point, int room)
    {
        Vector3 total = Vector3.Zero;
        for (int i = 0; i < _guards.Length; i++)
        {
            if (!_guards[i].Def.Torch || !TorchBeam(i, out LightBeam beam, out int torchRoom) || !TorchReaches(torchRoom, room))
            {
                continue;
            }

            float strength = MovingLights.Strength(beam, point);
            if (strength > 0f && _level.HasLineOfSight(_state, beam.Position, point, torchRoom))
            {
                total += beam.Colour * strength;
            }
        }

        return total;
    }
}
