using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Gear;

/// <summary>Where a laser beam is at a moment.</summary>
/// <param name="From">One end.</param>
/// <param name="To">The other.</param>
/// <param name="On">Whether it would trip the alarm now.</param>
/// <param name="Warning">True while a switching beam flickers before it comes on.</param>
public readonly record struct LaserBeam(Vector3 From, Vector3 To, bool On, bool Warning);

// Laser beams (R8, D-39, D-40): touching one raises the alarm and never hurts. They hold still, sweep, or
// switch on and off with a warning, all on the sim clock. Low ones are stepped over at a walk, high ones
// ducked under; the rest are a matter of timing. A jump clears whatever passes under your feet.
public sealed partial class Devices
{
    /// <summary>A beam at or below this height above your feet is stepped over, as long as you aren't running.</summary>
    public const float StepOverMetres = 0.45f;

    /// <summary>Seconds after tripping a beam before another trip counts: the alarm is already ringing.</summary>
    public const float TripQuietSeconds = 2f;

    /// <summary>How near the middle of your body a beam must pass to touch you, in metres.</summary>
    public const float TouchRadius = 0.27f;

    /// <summary>True while nothing here rings an alarm: a beam touched or a camera's sight of the player is only counted (<see cref="CourseDef"/>).</summary>
    internal bool Hushed { get; set; }

    /// <summary>True while the beams let the player by.</summary>
    internal bool BeamsSpareThePlayer { get; set; }

    private readonly bool[] _laserOff;
    private readonly bool[] _laserDead;
    private readonly int[] _laserRooms;
    private float _tripQuiet;

    /// <summary>How many times a beam has been tripped.</summary>
    public int LaserTrips { get; private set; }

    /// <summary>Whether a beam has no power: switched off, or its generator destroyed.</summary>
    public bool LaserIsOff(int index) => _laserOff[index];

    /// <summary>Switches one beam off, or back on if there is still power to it: somebody else is working it (<see cref="BeamsDef"/>).</summary>
    internal void HoldLaser(int index, bool off) => _laserOff[index] = off || _laserDead[index];

    /// <summary>Forgets the last trip: the beams have been lit again for somebody starting over.</summary>
    internal void WatchBeamsAfresh() => _tripQuiet = 0f;

    /// <summary>Where a beam is, and whether it is live, at a time. A pure function of the sim clock.</summary>
    public static LaserBeam BeamAt(LaserDef def, double seconds)
    {
        float cycle = (float)(seconds / MathF.Max(def.PeriodSeconds, 0.05f) + def.Phase);
        cycle -= MathF.Floor(cycle);
        switch (def.Pattern)
        {
            case LaserPattern.Sweep:
            {
                // There and back, easing at each end.
                Vector3 moved = def.Travel * (0.5f - 0.5f * MathF.Cos(cycle * MathF.Tau));
                return new LaserBeam(def.From + moved, def.To + moved, true, false);
            }

            case LaserPattern.Switch:
            {
                bool on = cycle < def.OnShare;
                bool warning = !on && cycle > 1f - def.WarnSeconds / MathF.Max(def.PeriodSeconds, 0.05f);
                return new LaserBeam(def.From, def.To, on, warning);
            }

            default:
                return new LaserBeam(def.From, def.To, true, false);
        }
    }

    /// <summary>
    /// Whether a beam touches someone standing at a place: it passes within reach of the line up the middle
    /// of their body, between the lowest part of them that counts and the top of their head.
    /// </summary>
    /// <param name="beam">The beam.</param>
    /// <param name="feet">Where they stand.</param>
    /// <param name="height">How tall they stand now.</param>
    /// <param name="steppingOver">True when they are walking, not running or crouched: low beams are stepped over.</param>
    public static bool Touches(in LaserBeam beam, Vector3 feet, float height, bool steppingOver)
    {
        if (!beam.On)
        {
            return false;
        }

        // Low enough to step over, and they are walking: it doesn't count at all.
        if (steppingOver && MathF.Max(beam.From.Y, beam.To.Y) - feet.Y <= StepOverMetres)
        {
            return false;
        }

        // The body is as wide as it touches, so its lowest point is that far up from the feet: measured from the
        // feet themselves, a beam that passed well under a jump still tripped (RAID, 28 Dec 2026).
        Vector3 low = feet + Vector3.UnitY * TouchRadius;
        Vector3 high = feet + Vector3.UnitY * height;
        return SegmentDistance(beam.From, beam.To, low, high) < TouchRadius;
    }

    /// <summary>The shortest distance between two segments.</summary>
    public static float SegmentDistance(Vector3 a0, Vector3 a1, Vector3 b0, Vector3 b1)
    {
        Vector3 u = a1 - a0, v = b1 - b0, w = a0 - b0;
        float a = Vector3.Dot(u, u), b = Vector3.Dot(u, v), c = Vector3.Dot(v, v), d = Vector3.Dot(u, w), e = Vector3.Dot(v, w);
        float denominator = a * c - b * b;
        float s = denominator > 1e-8f ? Math.Clamp((b * e - c * d) / denominator, 0f, 1f) : 0f;
        float t = c > 1e-8f ? Math.Clamp((b * s + e) / c, 0f, 1f) : 0f;

        // With t fixed at its clamp, the best s may have moved.
        s = a > 1e-8f ? Math.Clamp((b * t - d) / a, 0f, 1f) : 0f;
        return Vector3.Distance(a0 + u * s, b0 + v * t);
    }

    /// <summary>One step of the beams: any live one the player touches raises the alarm, from where they stand.</summary>
    private void WatchLasers(in PlayerSeen player, float stepSeconds, double seconds, List<SimEvent> events)
    {
        _tripQuiet = MathF.Max(0f, _tripQuiet - stepSeconds);
        if (Paused || !player.Alive || _tripQuiet > 0f || BeamsSpareThePlayer)
        {
            return;
        }

        bool steppingOver = !player.Crouched && player.Speed <= _guards.Tuning.RunningAbove;
        for (int i = 0; i < _laserOff.Length; i++)
        {
            if (_laserOff[i] || _laserRooms[i] < 0)
            {
                continue;
            }

            LaserDef def = _level.Def.Lasers[i];
            if (Touches(BeamAt(def, seconds), player.Feet, player.Height, steppingOver))
            {
                LaserTrips++;
                _tripQuiet = TripQuietSeconds;
                events.Add(new SimEvent(SimEventKind.LaserTripped, i, player.Feet));
                if (Hushed)
                {
                    return;
                }

                _guards.NotePlayerSeenAt(player.Feet, player.Room);
                _guards.RaiseAlarmAt(player.Feet, player.Room, events);
                return;
            }
        }
    }
}
