using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>Where a moving light is pointing at one moment.</summary>
/// <param name="Position">Where the lamp is.</param>
/// <param name="Direction">Unit direction of the middle of its beam.</param>
/// <param name="Colour">Colour at full strength.</param>
/// <param name="Range">Metres at which it has faded to nothing.</param>
/// <param name="ConeCosine">Cosine of half the cone's width: the beam's edge.</param>
public readonly record struct LightBeam(Vector3 Position, Vector3 Direction, Vector3 Colour, float Range, float ConeCosine);

/// <summary>
/// Searchlights and alarm beacons. Their motion is a pure function of the sim's clock, so it is the same in a
/// test, a replay and on screen. The view draws the beams; this also answers, with a real ray, whether a point
/// is caught in one, which is what will make the player easier for guards to see (ENGINE §4).
/// </summary>
public static class MovingLights
{
    /// <summary>
    /// How much of the way from the cone's edge to its middle the beam takes to reach full strength.
    /// The shader's <c>LightEdge</c> is the same number.
    /// </summary>
    public const float EdgeSoftness = 0.35f;

    /// <summary>Where a light points at a time.</summary>
    /// <param name="def">The light.</param>
    /// <param name="seconds">Sim time in seconds.</param>
    public static LightBeam BeamAt(MovingLightDef def, double seconds)
    {
        double turns = seconds / Math.Max(0.01, def.PeriodSeconds);
        float yawDegrees = def.Kind == MovingLightKind.Spin
            ? def.YawDegrees + (float)(turns % 1.0) * 360f
            : def.YawDegrees + def.SweepDegrees * 0.5f * (float)Math.Sin(turns * Math.Tau);

        float yaw = yawDegrees * MathF.PI / 180f, pitch = def.PitchDegrees * MathF.PI / 180f;
        float level = MathF.Cos(pitch);
        Vector3 direction = new(-MathF.Sin(yaw) * level, MathF.Sin(pitch), -MathF.Cos(yaw) * level);
        return new LightBeam(def.Position, direction, def.Colour, def.Range, MathF.Cos(def.ConeDegrees * 0.5f * MathF.PI / 180f));
    }

    /// <summary>How strongly a beam lights a point, 0..1, ignoring anything in the way.</summary>
    public static float Strength(in LightBeam beam, Vector3 point)
    {
        Vector3 toPoint = point - beam.Position;
        float distance = toPoint.Length();
        if (distance >= beam.Range || distance < 1e-3f)
        {
            return 0f;
        }

        float along = Vector3.Dot(toPoint / distance, beam.Direction);
        float edge = Math.Clamp((along - beam.ConeCosine) / MathF.Max(1e-4f, (1f - beam.ConeCosine) * EdgeSoftness), 0f, 1f);
        float fade = 1f - distance / beam.Range;
        return edge * edge * (3f - 2f * edge) * fade * fade;
    }

    /// <summary>
    /// The light falling on a point from every moving light that reaches its room and has a clear line to it.
    /// </summary>
    /// <param name="level">The level.</param>
    /// <param name="seconds">Sim time in seconds.</param>
    /// <param name="point">The point, such as a body's chest.</param>
    /// <param name="room">The room the point is in.</param>
    /// <param name="state">Whether the alarm is on, for beacons that shine only then; null counts as off.</param>
    public static Vector3 LightAt(Level level, double seconds, Vector3 point, int room, LevelState? state = null)
    {
        Vector3 total = Vector3.Zero;
        IReadOnlyList<MovingLight> lights = level.MovingLights;
        for (int i = 0; i < lights.Count; i++)
        {
            MovingLight light = lights[i];
            bool dark = state is not null && state.MovingLightOff[i];
            if (dark || !Reaches(light, room) || !IsLit(light.Def, state?.AlarmOn ?? false))
            {
                continue;
            }

            LightBeam beam = BeamAt(light.Def, seconds);
            float strength = Strength(beam, point);
            if (strength <= 0f)
            {
                continue;
            }

            Vector3 toPoint = point - beam.Position;
            float distance = toPoint.Length();
            if (!level.RayCast(null, beam.Position, toPoint / distance, distance - LightSampler.SurfaceOffset, light.Room, out _, light: true))
            {
                total += beam.Colour * strength;
            }
        }

        return total;
    }

    /// <summary>Whether a moving light is shining: always, unless it is an alarm beacon and the alarm is off.</summary>
    public static bool IsLit(MovingLightDef def, bool alarmOn) => !def.OnAlarm || alarmOn;

    /// <summary>True if a moving light's beam can fall in a room.</summary>
    public static bool Reaches(MovingLight light, int room)
    {
        // A short list walked in place: this runs for every room drawn, every frame.
        IReadOnlyList<int> rooms = light.Reaches;
        for (int i = 0; i < rooms.Count; i++)
        {
            if (rooms[i] == room)
            {
                return true;
            }
        }

        return false;
    }
}
