using System.Numerics;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Gear;

// Breaking things and cutting their power. A bullet and a blast break a device by the one rule (Break), so
// what follows from it (a jammed door, a dead circuit, a mission told that something it needed is gone) can't
// differ between them.
public sealed partial class Devices
{
    /// <summary>A bullet landing this close to a device, or a spotlight's lamp, breaks it, in metres.</summary>
    public const float HitRadius = 0.3f;

    /// <summary>A round flying this close to a camera's middle strikes it, in metres: about what is drawn. A first guess.</summary>
    public const float CameraRadius = 0.2f;

    /// <summary>A spotlight's lamp is a bigger thing to hit than a card reader: its radius, as a multiple of <see cref="HitRadius"/>.</summary>
    private const float SpotlightHitScale = 1.42f;

    // Spotlights that can never come back on: shot out, or their generator destroyed.
    private readonly bool[] _spotDead;

    /// <summary>
    /// Whether a bullet breaks this kind of device. The small electrics do. A safe is a steel box, a
    /// generator takes a blast, and a plant spot is a mark on something, not a thing itself.
    /// </summary>
    public static bool BulletBreaks(DeviceKind kind) =>
        kind is DeviceKind.CardReader or DeviceKind.KeyLock or DeviceKind.Camera or DeviceKind.Microphone
            or DeviceKind.BreakerBox or DeviceKind.Terminal;

    /// <summary>
    /// Whether a blast breaks this kind of device: everything a bullet does, and generators. A safe survives
    /// (and stays shut); a charge waiting on its spot goes off in its own time.
    /// </summary>
    public static bool BlastBreaks(DeviceKind kind) => BulletBreaks(kind) || kind == DeviceKind.Generator;

    /// <summary>
    /// A bullet has struck the world here. A device or a spotlight's lamp this close is broken, and leaves a
    /// trace for a guard to find. Returns true if something broke.
    /// </summary>
    public bool OnBulletHit(Vector3 point, List<SimEvent> events, List<string> messages)
    {
        for (int i = 0; i < _status.Length; i++)
        {
            DeviceDef def = _level.Def.Devices[i];
            if (_status[i].State == DeviceState.Broken || def.Armoured || def.ChargeOnly || !BulletBreaks(def.Kind)
                || Vector3.DistanceSquared(def.Position, point) > HitRadius * HitRadius)
            {
                continue;
            }

            Break(i, events, messages);
            _guards.AddTrace(def.Position, _status[i].Room, loud: true);
            return true;
        }

        float lampRadius = HitRadius * SpotlightHitScale;
        for (int i = 0; i < _level.MovingLights.Count; i++)
        {
            MovingLight light = _level.MovingLights[i];
            if (light.Def.Spotlight && !_state.MovingLightOff[i] && Vector3.DistanceSquared(light.Def.Position, point) < lampRadius * lampRadius)
            {
                _state.MovingLightOff[i] = true;
                _spotDead[i] = true;
                events.Add(new SimEvent(SimEventKind.SpotlightBroken, i, light.Def.Position));
                _guards.AddTrace(light.Def.Position, light.Room, loud: true);
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// A round has flown from one point to another. A camera stands out from its wall on a bracket, so one
    /// struck from the side is broken in the air, however far off the round then lands (R49).
    /// </summary>
    public void OnBulletPassed(Vector3 from, Vector3 to, List<SimEvent> events, List<string> messages)
    {
        Vector3 flight = to - from;
        float lengthSquared = MathF.Max(flight.LengthSquared(), 1e-6f);
        for (int i = 0; i < _status.Length; i++)
        {
            DeviceDef def = _level.Def.Devices[i];
            if (def.Kind != DeviceKind.Camera || _status[i].State == DeviceState.Broken || def.Armoured)
            {
                continue;
            }

            Vector3 nearest = from + flight * Math.Clamp(Vector3.Dot(def.Position - from, flight) / lengthSquared, 0f, 1f);
            if (Vector3.DistanceSquared(nearest, def.Position) <= CameraRadius * CameraRadius)
            {
                Break(i, events, messages);
                _guards.AddTrace(def.Position, _status[i].Room, loud: true);
            }
        }
    }

    /// <summary>
    /// A blast has reached a device (the sim has checked there is no wall between). Anything a blast can
    /// break, breaks; a generator takes everything it powers with it, for good. Returns true if it broke.
    /// </summary>
    public bool OnBlast(int index, List<SimEvent> events, List<string> messages)
    {
        if (index < 0 || index >= _status.Length || _status[index].State == DeviceState.Broken || _level.Def.Devices[index].Armoured
            || !BlastBreaks(_level.Def.Devices[index].Kind))
        {
            return false;
        }

        Break(index, events, messages);
        return true;
    }

    /// <summary>What the screen says when a padlock (<see cref="DeviceDef.ShotOpens"/>) is knocked off its door.</summary>
    public const string LockShotOff = "LOCK SHOT OFF: THE DOOR IS FREE";

    /// <summary>
    /// The one way a device is destroyed. It never works again; anyone sitting at it is thrown out; a reader
    /// or lock jams its door shut; a generator's circuit dies with it; and if a mission needed it whole, that
    /// is said at once, on screen and as an event.
    /// </summary>
    private void Break(int index, List<SimEvent> events, List<string> messages)
    {
        DeviceDef def = _level.Def.Devices[index];
        DeviceStatus status = _status[index];
        status.State = DeviceState.Broken;
        status.Seen = 0f;
        if (Active == index)
        {
            LeaveScreen();
        }

        if (def.Kind == DeviceKind.KeyLock && def.ShotOpens && status.Door >= 0)
        {
            // A padlock is the other way about: knocked off, it holds nothing.
            status.Opened = true;
            _state.DoorLocked[status.Door] = false;
            messages.Add(LockShotOff);
        }
        else if (def.Kind is DeviceKind.CardReader or DeviceKind.KeyLock && status.Door >= 0)
        {
            // Said aloud: a reader shot off the wall used to seal its door without a word, and whatever
            // lay behind it was out of reach with nothing to tell the player so (first review of PLATFORM).
            _state.DoorLocked[status.Door] = true;
            messages.Add(def.Kind == DeviceKind.CardReader ? "READER DESTROYED: THE DOOR IS SEALED" : "LOCK DESTROYED: THE DOOR IS SEALED");
        }

        events.Add(new SimEvent(SimEventKind.DeviceBroken, index, def.Position, Detail: (int)def.Kind));
        if (def.Kind == DeviceKind.Generator)
        {
            SwitchLinks(def, powered: false, forGood: true);
            messages.Add("POWER OUT");
        }

        if (def.Needed)
        {
            events.Add(new SimEvent(SimEventKind.NeededThingDestroyed, index, def.Position));
            messages.Add("DESTROYED: THAT WAS NEEDED");
        }
    }

    /// <summary>Counts down every breaker that restores itself, and brings its power back when the time is up.</summary>
    private void RestoreBreakers(float stepSeconds, List<string> messages)
    {
        for (int i = 0; i < _status.Length; i++)
        {
            DeviceStatus status = _status[i];
            if (status.RestoreLeft <= 0f)
            {
                continue;
            }

            status.RestoreLeft -= stepSeconds;
            if (status.RestoreLeft <= 0f && status.State == DeviceState.Off)
            {
                status.State = DeviceState.Working;
                SwitchLinks(_level.Def.Devices[i], powered: true);
                messages.Add("POWER BACK ON");
            }
        }
    }

    /// <summary>Seconds until a breaker that restores itself comes back on; 0 if it is on, or stays off.</summary>
    public float RestoreLeft(int device) => device >= 0 && device < _status.Length ? MathF.Max(0f, _status[device].RestoreLeft) : 0f;

    /// <summary>Takes a device off its power for good: a camera whose alarm has been shut off at the board.</summary>
    public void CutForGood(string id)
    {
        for (int i = 0; i < _status.Length; i++)
        {
            if (_level.Def.Devices[i].Id == id && _status[i].State != DeviceState.Broken)
            {
                _status[i].State = DeviceState.Off;
                _status[i].Cut = true;
                _status[i].Seen = 0f;
            }
        }
    }

    /// <summary>
    /// A breaker box switches what it is linked to. Cutting the power leaves a dark camera or spotlight for a
    /// guard to wonder at; things that are broken, or whose wire was cut by hand, stay as they are.
    /// </summary>
    /// <param name="breaker">The device doing the switching: a breaker box, a terminal or a dead generator.</param>
    /// <param name="powered">On or off.</param>
    /// <param name="forGood">True when the source of power is gone: nothing brings these back.</param>
    private void SwitchLinks(DeviceDef breaker, bool powered, bool forGood = false)
    {
        foreach (string id in breaker.Links)
        {
            for (int i = 0; i < _level.Def.Lasers.Count; i++)
            {
                if (_level.Def.Lasers[i].Id == id && !_laserDead[i])
                {
                    _laserOff[i] = !powered;
                    _laserDead[i] = forGood;
                }
            }

            for (int i = 0; i < _status.Length; i++)
            {
                DeviceStatus linked = _status[i];
                if (_level.Def.Devices[i].Id != id || linked.State == DeviceState.Broken || linked.Cut)
                {
                    continue;
                }

                linked.State = powered ? DeviceState.Working : DeviceState.Off;
                linked.Cut = forGood;
                linked.Seen = 0f;
                if (Active == i && !powered)
                {
                    LeaveScreen();
                }

                if (!powered)
                {
                    _guards.AddTrace(_level.Def.Devices[i].Position, linked.Room, loud: false);
                }
            }

            for (int i = 0; i < _level.MovingLights.Count; i++)
            {
                MovingLight light = _level.MovingLights[i];
                if (light.Def.Id != id || _spotDead[i])
                {
                    continue;
                }

                _state.MovingLightOff[i] = !powered;
                _spotDead[i] = forGood;
                if (!powered)
                {
                    _guards.AddTrace(light.Def.Position, light.Room, loud: false);
                }
            }
        }
    }
}
