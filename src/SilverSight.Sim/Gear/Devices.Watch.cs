using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Gear;

// The watching eyes: cameras that sweep and raise the alarm, microphones that send a guard, spotlights that
// give you away. Each can be got past in more than one way, and the loud ways leave something to be found.
public sealed partial class Devices
{
    /// <summary>Seconds a camera must see the whole of you, lit, before it raises the alarm.</summary>
    public const float CameraSeconds = 0.9f;

    /// <summary>How fast a camera forgets what it saw, against how fast it noticed.</summary>
    public const float CameraForgetScale = 0.5f;

    /// <summary>How far down a camera looks, in degrees.</summary>
    public const float CameraPitchDegrees = -24f;

    /// <summary>In full dark a camera sees this share of its usual range.</summary>
    public const float CameraDarkScale = 0.5f;

    /// <summary>Seconds before a microphone that has sent a guard will send another.</summary>
    public const float MicrophoneQuietSeconds = 8f;

    /// <summary>How strong a spotlight's beam must be on you, 0..1, to count as caught in it.</summary>
    public const float CaughtStrength = 0.35f;

    private static readonly float[] SeenHeights = [0.92f, 0.6f, 0.22f];
    private long _steps;

    /// <summary>How many times a camera has been sure of the player where that rings no alarm.</summary>
    public int CameraCatches { get; private set; }

    /// <summary>True at any step when the player stands in a working spotlight's beam.</summary>
    public bool InSpotlight { get; private set; }

    /// <summary>When true, nothing watches or listens: cameras, microphones and spotlights hold still. For pictures and tests.</summary>
    public bool Paused { get; set; }

    /// <summary>
    /// A noise has been made. A working microphone that hears it, by the same routes a guard's ears use,
    /// sends the nearest free guard to where the noise was.
    /// </summary>
    public void OnNoise(Vector3 position, int room, float loudnessMetres)
    {
        if (room < 0 || Paused)
        {
            return;
        }

        for (int i = 0; i < _status.Length; i++)
        {
            DeviceDef def = _level.Def.Devices[i];
            DeviceStatus status = _status[i];
            if (def.Kind != DeviceKind.Microphone || status.State != DeviceState.Working || status.QuietFor > 0f || status.Room < 0
                || Vector3.DistanceSquared(def.Position, position) > loudnessMetres * loudnessMetres)
            {
                continue;
            }

            if (SoundPaths.Heard(_level, _state, position, room, loudnessMetres, def.Position, status.Room).Strength > 0f
                && _guards.SendNearestToLook(position, room))
            {
                status.QuietFor = MicrophoneQuietSeconds;
            }
        }
    }

    /// <summary>Where a camera points at a moment: swinging to and fro about its middle, on the sim clock.</summary>
    public static float CameraYaw(DeviceDef def, double seconds)
    {
        float swing = MathF.Sin((float)(seconds / MathF.Max(def.PeriodSeconds, 0.1f) * Math.Tau));
        return (def.YawDegrees + swing * def.SweepDegrees / 2f) * MathF.PI / 180f;
    }

    /// <summary>One step of everything that watches or listens.</summary>
    private void Watch(in PlayerSeen player, float stepSeconds, double seconds, List<SimEvent> events)
    {
        if (Paused)
        {
            return;
        }

        _steps++;
        for (int i = 0; i < _status.Length; i++)
        {
            DeviceDef def = _level.Def.Devices[i];
            DeviceStatus status = _status[i];
            status.QuietFor = MathF.Max(0f, status.QuietFor - stepSeconds);
            if (def.Kind is not (DeviceKind.Camera or DeviceKind.Microphone))
            {
                continue;
            }

            if (status.State == DeviceState.Jammed)
            {
                status.JamLeft -= stepSeconds;
                if (status.JamLeft <= 0f)
                {
                    status.State = DeviceState.Working;
                }
            }

            if (def.Kind != DeviceKind.Camera)
            {
                continue;
            }

            if (status.State != DeviceState.Working)
            {
                status.Seen = 0f;
                continue;
            }

            status.Yaw = CameraYaw(def, seconds);
            float share = player.Alive ? CameraSees(def, status, player, (int)(_steps % SeenHeights.Length)) : 0f;
            if (share <= 0f)
            {
                status.Seen = MathF.Max(0f, status.Seen - stepSeconds / CameraSeconds * CameraForgetScale);
                continue;
            }

            status.Seen = MathF.Min(1f, status.Seen + stepSeconds / CameraSeconds * share);
            if (status.Seen >= 1f && Hushed)
            {
                status.Seen = 0f;
                CameraCatches++;
                continue;
            }

            if (status.Seen >= 1f && !_guards.AlarmOn)
            {
                _guards.NotePlayerSeenAt(player.Feet, player.Room);
                _guards.RaiseAlarmAt(player.Feet, player.Room, events);
                events.Add(new SimEvent(SimEventKind.CameraAlarm, i, def.Position));
            }
        }

        WatchSpotlights(player, seconds);
    }

    /// <summary>
    /// How much of the player a camera sees: 0 if they are out of its cone, its range or its sight; otherwise
    /// 1, or a third when only one height of them was in sight on this step's ray. Darkness shortens its range.
    /// </summary>
    private float CameraSees(DeviceDef def, DeviceStatus status, in PlayerSeen player, int ray)
    {
        Vector3 target = ray == 0 ? player.Eye : player.Feet + Vector3.UnitY * (player.Height * SeenHeights[ray]);
        Vector3 to = target - def.Position;
        float distance = to.Length();
        float range = def.RangeMetres * (1f + (CameraDarkScale - 1f) * _guards.PlayerDarkness);
        if (distance > range || distance < 0.05f)
        {
            return 0f;
        }

        float pitch = CameraPitchDegrees * MathF.PI / 180f;
        Vector3 looks = new(-MathF.Sin(status.Yaw) * MathF.Cos(pitch), MathF.Sin(pitch), -MathF.Cos(status.Yaw) * MathF.Cos(pitch));
        if (Vector3.Dot(to / distance, looks) < MathF.Cos(def.ConeDegrees / 2f * MathF.PI / 180f))
        {
            return 0f;
        }

        return _level.HasClearSight(_state, def.Position + looks * 0.15f, target, status.Room) ? 1f : 0f;
    }

    /// <summary>A spotlight on the player gives them away to every guard who can see them.</summary>
    private void WatchSpotlights(in PlayerSeen player, double seconds)
    {
        InSpotlight = false;
        if (!player.Alive)
        {
            return;
        }

        Vector3 chest = player.Feet + Vector3.UnitY * (player.Height * 0.6f);
        for (int i = 0; i < _level.MovingLights.Count; i++)
        {
            MovingLight light = _level.MovingLights[i];
            if (!light.Def.Spotlight || _state.MovingLightOff[i] || !MovingLights.Reaches(light, player.Room))
            {
                continue;
            }

            LightBeam beam = MovingLights.BeamAt(light.Def, seconds);
            if (MovingLights.Strength(beam, chest) >= CaughtStrength && _level.HasClearSight(_state, beam.Position, chest, light.Room))
            {
                // A beam on a man in uniform shows the guards a man in uniform.
                InSpotlight = true;
                if (!_guards.Disguised)
                {
                    _guards.CaughtInSpotlight();
                }

                return;
            }
        }
    }
}
