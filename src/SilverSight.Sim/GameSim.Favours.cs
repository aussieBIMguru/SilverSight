using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Missions;
using SilverSight.Sim.Player;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Favours from a partner (FavoursDef; R63, D-652). The key puts up a wheel of them about whatever the player looks at, and the view
// holds still while the mouse, or the stick, picks one out. Held, letting go of the key asks for it; tapped, the wheel stays up until
// the trigger or the key asks, or Aim puts it away. One that can't be done says why, and isn't used up. (It was a list worked by the
// wheel and the number keys; Gavin, 1 Jan 2027: "numbers dont feel good in the fingers".) Every number here is a first guess.
public sealed partial class GameSim
{
    /// <summary>Held longer than this, the key asks when it is let go; let go sooner, it leaves the wheel up. In seconds.</summary>
    public const float FavourTapSeconds = 0.25f;

    /// <summary>How far the look must move from the middle of the wheel to pick anything out, and the furthest it is counted, in radians.</summary>
    public const float FavourPointsFrom = 0.03f, FavourPointsTo = 0.09f;

    /// <summary>How far off something can be and still be asked about, in metres.</summary>
    public const float FavourReachMetres = 60f;

    /// <summary>How near the middle of the view it must be, as a cosine (about 5°).</summary>
    public const float FavourConeCosine = 0.996f;

    /// <summary>How long each lasts, in seconds.</summary>
    public const float CameraBlindSeconds = 10f, LightsOutSeconds = 20f, DoorLockedSeconds = 20f, GunOursSeconds = 15f;

    /// <summary>The share of its own light a room keeps while its lights are out.</summary>
    public const float LightsOutShare = 0.15f;

    /// <summary>How far a telephone and a fight are heard, in metres.</summary>
    public const float TelephoneMetres = 25f, FightMetres = 60f;

    /// <summary>How many men three shots are for, and how far apart they may be, in metres.</summary>
    private const int ShotsInThree = 3;

    /// <inheritdoc cref="ShotsInThree"/>
    private const float ThreeShotsMetres = 12f;

    private readonly List<(double At, Action Undo)> _favoursEnd = new(4);
    private (Favour Kind, int Target, Vector3 At, double Due)? _favourComing;
    private float _favourHeld;
    private int _favoursLeft = -1;
    private double _favourFrom;

    private FavoursDef? FavoursOffered => Level.Def.Mission?.Favours is FavoursDef def && (def.Until is not string until || Mission.StateOf(until) != ObjectiveState.Done) ? def : null;

    /// <summary>How long the radios are jammed, the alarms are quiet, and heads stay turned, in seconds; and how far off a bang turns them, in metres.</summary>
    public const float CommsJammedSeconds = 20f, AlarmsQuietSeconds = 30f, HeadsTurnedSeconds = 8f, HeadsTurnedMetres = 16f;

    private (Favour Kind, double Until)? _favourRunning;

    /// <summary>The last favour done that lasts a while, and how many seconds of it are left; null once there are none.</summary>
    public (Favour Kind, float SecondsLeft)? FavourRunning => _favourRunning is { } running && running.Until > Seconds ? (running.Kind, (float)(running.Until - Seconds)) : null;

    /// <summary>How long a favour lasts once it is done, in seconds; 0 for one that is over at once.</summary>
    private static float LastsFor(Favour favour) => favour switch
    {
        Favour.Camera => CameraBlindSeconds,
        Favour.Lights => LightsOutSeconds,
        Favour.Lock => DoorLockedSeconds,
        Favour.DroneGun => GunOursSeconds,
        Favour.Smoke => SmokeSeconds,
        Favour.Comms => CommsJammedSeconds,
        Favour.Alarm => AlarmsQuietSeconds,
        Favour.Distraction => HeadsTurnedSeconds,
        Favour.Line => LineStoppedSeconds,
        Favour.DeadAlarms => AlarmsQuietSeconds,
        _ => 0f,
    };

    /// <summary>How many favours are left, or −1 where nobody is there to do one.</summary>
    public int FavoursLeft => FavoursOffered is not FavoursDef def ? -1
        : _favoursLeft >= 0 ? _favoursLeft : _favoursLeft = def.Counts[Math.Min(Mission.RankOf(Difficulty.Name), def.Counts.Length - 1)];

    /// <summary>Seconds until another can be asked for; 0 when one can.</summary>
    public float FavourWait => (float)Math.Max(0.0, _favourFrom - Seconds);

    /// <summary>Whether the wheel is up.</summary>
    public bool FavourWheelOpen { get; private set; }

    /// <summary>Which of <see cref="FavoursDef.Kinds"/> is picked out on it, clockwise from the top, or −1 for none.</summary>
    public int FavourPicked { get; private set; } = -1;

    /// <summary>For each of them, why it can't be done for what was looked at when the wheel went up, or null if it can.</summary>
    public IReadOnlyList<string?> FavourRefusals => _favourWhy;

    /// <summary>What a favour is called on the wheel.</summary>
    public static string NameOf(Favour favour) => favour switch
    {
        Favour.Camera => "BLIND THE CAMERA",
        Favour.Lights => "PUT OUT THE LIGHTS",
        Favour.Lock => "LOCK THE DOOR",
        Favour.Telephone => "RING THE TELEPHONE",
        Favour.Shot => "ONE SHOT",
        Favour.ThreeShots => "THREE SHOTS",
        Favour.DroneGun => "TURN THE GUN",
        Favour.Smoke => "SMOKE",
        Favour.Comms => "JAM THEIR RADIOS",
        Favour.Alarm => "SILENCE THE ALARM",
        Favour.Distraction => "MAKE A NOISE",
        Favour.Line => "STOP THE LINE",
        Favour.DeadAlarms => "JAM THE ALARMS",
        Favour.Switchboard => "BLOW THE SWITCHBOARD",
        _ => "START A FIGHT",
    };

    /// <summary>Works the wheel, and keeps from the view and the guns whatever it is using.</summary>
    private PlayerCommand StepFavourKey(in PlayerCommand input, float stepSeconds)
    {
        // Whatever put the wheel away is not also a shot, or the sights coming up, until it has been let go.
        _favourHides &= input.Buttons;
        if (FavoursOffered is not FavoursDef def || def.Kinds.Length == 0 || PlayerDead)
        {
            FavourWheelOpen = false;
            return input with { Buttons = input.Buttons & ~_favourHides };
        }

        const CommandButtons Deciding = CommandButtons.Favour | CommandButtons.Fire | CommandButtons.Aim;
        CommandButtons pressed = input.Buttons & ~_favourWas & Deciding, released = _favourWas & ~input.Buttons;
        _favourWas = input.Buttons & Deciding;
        if (!FavourWheelOpen)
        {
            if ((pressed & CommandButtons.Favour) == 0)
            {
                return input with { Buttons = input.Buttons & ~_favourHides };
            }

            OpenFavourWheel(def);
            pressed = CommandButtons.None;
        }

        _favourHeld += stepSeconds;
        PointAtFavour(def, input.LookYaw, input.LookPitch);
        bool letGo = _favourHolding && (released & CommandButtons.Favour) != 0;
        _favourHolding &= !letGo;
        bool away = (pressed & CommandButtons.Aim) != 0;
        if (away || pressed != CommandButtons.None || (letGo && _favourHeld >= FavourTapSeconds))
        {
            FavourWheelOpen = false;
            if (!away && FavourPicked >= 0)
            {
                AskFavour(def, FavourPicked);
            }
        }

        const CommandButtons Used = CommandButtons.Fire | CommandButtons.Aim | CommandButtons.NextWeapon | CommandButtons.PreviousWeapon;
        _favourHides = input.Buttons & Used;
        return input with { Buttons = input.Buttons & ~Used, SelectWeapon = 0, LookYaw = 0f, LookPitch = 0f };
    }

    private CommandButtons _favourWas, _favourHides;
    private bool _favourHolding;
    private Vector2 _favourPointer;
    private string?[] _favourWhy = [];
    private (int Target, Vector3 At)[] _favourFor = [];

    /// <summary>Puts the wheel up, and settles what each favour on it would be done to: a man may walk on while the player chooses, and is still the one meant.</summary>
    private void OpenFavourWheel(FavoursDef def)
    {
        (FavourWheelOpen, FavourPicked, _favourHeld, _favourHolding, _favourPointer) = (true, -1, 0f, true, Vector2.Zero);
        if (_favourWhy.Length != def.Kinds.Length)
        {
            _favourWhy = new string?[def.Kinds.Length];
            _favourFor = new (int, Vector3)[def.Kinds.Length];
        }

        for (int i = 0; i < def.Kinds.Length; i++)
        {
            _favourWhy[i] = Refusal(def.Kinds[i], out int target, out Vector3 at);
            _favourFor[i] = (target, at);
        }
    }

    /// <summary>The look moves a pointer out from the middle of the wheel: whichever favour lies that way is picked out. Back in the middle, none is.</summary>
    private void PointAtFavour(FavoursDef def, float lookYaw, float lookPitch)
    {
        // Right is less yaw.
        _favourPointer += new Vector2(-lookYaw, lookPitch);
        float length = _favourPointer.Length();
        if (length > FavourPointsTo)
        {
            _favourPointer *= FavourPointsTo / length;
        }

        float share = MathF.Atan2(_favourPointer.X, _favourPointer.Y) / MathF.Tau * def.Kinds.Length;
        FavourPicked = length < FavourPointsFrom ? -1 : ((int)MathF.Round(share) + def.Kinds.Length) % def.Kinds.Length;
    }

    /// <summary>Asks for one of them, for what it was settled on when the wheel went up.</summary>
    private void AskFavour(FavoursDef def, int which)
    {
        if (FavoursLeft == 0)
        {
            Messages.Add("NO FAVOURS LEFT");
            return;
        }

        if (_favourComing is not null || FavourWait > 0f)
        {
            Messages.Add("NOT YET");
            return;
        }

        if (_favourWhy[which] is string why)
        {
            SayNow(why);
            Events.Add(new SimEvent(SimEventKind.FavourRefused, -1, Player.Eye));
            return;
        }

        (int target, Vector3 at) = _favourFor[which];
        _favourComing = (def.Kinds[which], target, at, Seconds + def.LandsSeconds);
        _favoursLeft = FavoursLeft - 1;
        Events.Add(new SimEvent(SimEventKind.FavourAsked, target, at, def.LandsSeconds, Detail: (int)def.Kinds[which]));
    }

    /// <summary>Why a favour can't be done for what the player looks at now, or null if it can: then what it is for, and where.</summary>
    private string? Refusal(Favour kind, out int target, out Vector3 at)
    {
        FavoursDef def = FavoursOffered!;
        target = -1;
        at = Player.Eye;
        Vector3 eye = ViewEye, forward = Aim.Direction(Player.Yaw, Player.Pitch);
        switch (kind)
        {
            case Favour.Shot or Favour.ThreeShots:
                target = ManLookedAt(eye, forward);
                if (target < 0)
                {
                    return "I CAN'T SEE A MAN THERE.";
                }

                at = MarkChest(target);
                return Spared(Level.Figures[target].Def.Id) ? "NOT THAT ONE. WE NEED HIM." : null;

            case Favour.Camera:
                for (int i = 0; i < Level.Def.Devices.Count; i++)
                {
                    DeviceDef device = Level.Def.Devices[i];
                    if (device.Kind == DeviceKind.Camera && Devices.Status[i].State == Gear.DeviceState.Working && InMiddle(eye, forward, device.Position))
                    {
                        target = i;
                        at = device.Position;
                        return Spared(device.Id) ? "I CAN'T TOUCH THAT CAMERA." : null;
                    }
                }

                return "I DON'T SEE A CAMERA THERE.";

            case Favour.DroneGun:
                for (int i = 0; i < DroneGunDefs.Length; i++)
                {
                    if (!DroneGuns[i].Friend && DroneGuns[i].Stage is not (DroneGunStage.Hidden or DroneGunStage.Broken) && InMiddle(eye, forward, DroneGunAt(i)))
                    {
                        target = i;
                        at = DroneGunAt(i);
                        return null;
                    }
                }

                return "THERE'S NO GUN THERE TO TURN.";

            case Favour.Telephone:
                target = Array.FindIndex(def.Telephones, telephone => InMiddle(eye, forward, telephone));
                at = target >= 0 ? def.Telephones[target] : at;
                return target >= 0 ? null : "I DON'T SEE A TELEPHONE THERE.";

            case Favour.Fight:
                at = def.Front ?? at;
                return def.Front is null ? "THERE'S NOBODY HERE TO FIGHT." : null;

            case Favour.Switchboard:
                return SwitchboardRefusal(def, eye, forward, out target, out at);

            case Favour.Comms:
                return null;

            case Favour.Alarm or Favour.DeadAlarms:
                return Guards.HasAlarms || Guards.AlarmOn ? null : "THERE'S NO ALARM HERE.";

            case Favour.Line:
                return LineRuns ? null : "IT ISN'T RUNNING.";
        }

        // A door or a room: whatever the middle of the view rests on.
        if (Player.Room < 0 || !Level.RayCast(State, eye, forward, FavourReachMetres, Player.Room, out RayHit hit))
        {
            return "THAT'S TOO FAR OFF.";
        }

        at = hit.Point;
        if (kind == Favour.Distraction)
        {
            // Just this side of what was looked at. A man looked at is looked past: it is the place that matters.
            at -= forward * 0.2f;
            return Guards.WouldTurnTo(at, HeadsTurnedMetres) > 0 ? null : "NOBODY WOULD HEAR IT THERE.";
        }

        if (kind == Favour.Lock)
        {
            target = hit.Kind == RayHitKind.Door ? hit.Index : -1;
            return target < 0 ? "THERE'S NO SHUT DOOR THERE." : State.DoorLocked[target] || State.DoorBarred[target] ? "IT'S LOCKED ALREADY." : null;
        }

        target = hit.Room;
        bool outside = target < 0 || Level.Rooms[target].Def.OpenSky;
        return outside ? "NOT OUT OF DOORS." : kind == Favour.Lights && !HasLightToLose(target) ? "IT'S DARK ALREADY." : null;
    }

    private bool Spared(string id) => FavoursOffered is { } offered && Array.IndexOf(offered.Never, id) >= 0;

    private bool HasLightToLose(int room) => State.AmbientShare[room] >= 1f
        && Enumerable.Range(0, Level.Lamps.Count).Any(lamp => Level.Lamps[lamp].Room == room && State.LampLit[lamp] && !Spared(Level.Lamps[lamp].Def.Id));

    private bool InMiddle(Vector3 eye, Vector3 forward, Vector3 point)
    {
        Vector3 to = point - eye;
        float distance = to.Length();

        // Things on a wall are looked at just this side of it.
        return distance is > 0.1f and < FavourReachMetres && Vector3.Dot(to / distance, forward) >= FavourConeCosine
            && Level.HasLineOfSight(State, eye, point - to / distance * MathF.Min(0.3f, distance / 2f), Player.Room);
    }

    /// <summary>The guard nearest the middle of the view, as a figure, or −1. Nobody who has given up, or is down, or is not there.</summary>
    private int ManLookedAt(Vector3 eye, Vector3 forward)
    {
        int found = -1;
        float best = FavourConeCosine;
        for (int i = 0; i < Guards.All.Count; i++)
        {
            int figure = Guards.All[i].Figure;
            Vector3 chest = MarkChest(figure);
            float cosine = Vector3.Dot(Vector3.Normalize(chest - eye), forward);
            if (cosine >= best && Guards.CanFight(i) && InMiddle(eye, forward, chest))
            {
                best = cosine;
                found = figure;
            }
        }

        return found;
    }

    /// <summary>Does what was asked once its time has come, and puts right what has lasted long enough.</summary>
    private void StepFavours()
    {
        for (int i = _favoursEnd.Count - 1; i >= 0; i--)
        {
            if (Seconds >= _favoursEnd[i].At)
            {
                Action undo = _favoursEnd[i].Undo;
                _favoursEnd.RemoveAt(i);
                undo();
            }
        }

        if (_favourComing is not { } coming || Seconds < coming.Due)
        {
            return;
        }

        _favourComing = null;
        if (!DoFavour(coming.Kind, coming.Target, coming.At))
        {
            // Gone while it was on its way: it is not counted.
            _favoursLeft++;
            SayNow("TOO LATE. THAT ONE'S STILL YOURS.");
            return;
        }

        // The last one may land after they have ended.
        _favourFrom = Seconds + Level.Def.Mission!.Favours!.WaitSeconds;
        if (LastsFor(coming.Kind) is > 0f and float lasts)
        {
            _favourRunning = (coming.Kind, Seconds + lasts);
        }

        Events.Add(new SimEvent(SimEventKind.FavourDone, coming.Target, coming.At, Detail: (int)coming.Kind));
    }

    private bool DoFavour(Favour kind, int target, Vector3 at)
    {
        switch (kind)
        {
            case Favour.Camera:
                Devices.PulseNear(at, 0.1f, CameraBlindSeconds, Events);
                return true;

            case Favour.Lights:
                // The last lamp may have been broken since the wheel went up.
                if (!HasLightToLose(target))
                {
                    return false;
                }

                PutOutLights(target);
                return true;

            case Favour.Lock:
                // Opened since, or locked by something else, whose lock is not ours to undo.
                if (Doors.Phase(target) != DoorPhase.Closed || State.DoorLocked[target] || State.DoorBarred[target])
                {
                    return false;
                }

                State.DoorBarred[target] = true;
                _favoursEnd.Add((Seconds + DoorLockedSeconds, () => State.DoorBarred[target] = false));
                return true;

            case Favour.Telephone:
                Guards.SendNearestToLook(at, Level.FindRoom(at));
                return true;

            case Favour.Fight:
                Guards.OnNoise(at, Level.FindRoom(at), FightMetres, gunshot: true);
                return true;

            case Favour.Smoke:
                State.Smoke[target] = SmokeSeconds;
                return true;

            case Favour.Comms:
                Guards.Jam(CommsJammedSeconds);
                return true;

            case Favour.Alarm:
                Guards.QuietAlarms(AlarmsQuietSeconds, Events);
                return true;

            case Favour.DeadAlarms:
                Guards.JamAlarms(AlarmsQuietSeconds, Events);
                return true;

            case Favour.Line:
                // Jammed since it was asked for: it is not wasted on a line that stands still.
                if (!LineRuns)
                {
                    return false;
                }

                StopLine(LineStoppedSeconds);
                return true;

            case Favour.Switchboard:
                return BlowSwitchboard(target);

            case Favour.Distraction:
                return Guards.TurnHeads(at, HeadsTurnedMetres, HeadsTurnedSeconds) > 0;

            case Favour.DroneGun:
                DroneGunState gun = DroneGuns[target];
                if (gun.Friend || gun.Stage == DroneGunStage.Broken)
                {
                    return false;
                }

                TurnGun(gun, friend: true);
                Events.Add(new SimEvent(SimEventKind.DroneGunJoined, target, at));
                _favoursEnd.Add((Seconds + GunOursSeconds, () => TurnGun(gun, friend: false)));
                return true;

            default:
                return ShootMen(target, kind == Favour.ThreeShots ? ShotsInThree : 1);
        }
    }

    private static void TurnGun(DroneGunState gun, bool friend)
    {
        gun.Friend = friend;
        gun.Target = -1;
        if (gun.Stage is not (DroneGunStage.Hidden or DroneGunStage.Emerging or DroneGunStage.Broken))
        {
            SetDroneGun(gun, DroneGunStage.Watching);
        }
    }

    /// <summary>The man asked for, then whoever of theirs is nearest him and in sight of the player. From over the player's shoulder: it is their window that is shot through.</summary>
    private bool ShootMen(int first, int shots)
    {
        if (Figures.States[first] is { IsDown: true } or { Absent: true })
        {
            return false;
        }

        Vector3 from = ViewEye + Vector3.UnitY * 0.6f, his = Figures.States[first].Position;
        int[] men = [.. Enumerable.Range(0, Guards.All.Count)
            .Where(guard => Guards.CanFight(guard) && !Spared(Level.Figures[Guards.All[guard].Figure].Def.Id))
            .Select(guard => Guards.All[guard].Figure)
            .Where(figure => figure != first && Vector3.Distance(Figures.States[figure].Position, his) <= ThreeShotsMetres
                && Level.HasLineOfSight(State, ViewEye, MarkChest(figure), Player.Room))
            .OrderBy(figure => Vector3.DistanceSquared(Figures.States[figure].Position, his))
            .Take(shots - 1)
            .Prepend(first)];
        foreach (int figure in men)
        {
            ShootMark(from, figure);
        }

        return true;
    }

    /// <summary>A room's lamps and most of its own light go, and come back. A lamp broken meanwhile stays broken. Nothing happens in a room with none to lose.</summary>
    public void PutOutLights(int room)
    {
        if (room < 0 || !HasLightToLose(room))
        {
            return;
        }

        List<int> went = [];
        for (int lamp = 0; lamp < Level.Lamps.Count; lamp++)
        {
            if (Level.Lamps[lamp].Room == room && State.LampLit[lamp] && !Spared(Level.Lamps[lamp].Def.Id))
            {
                went.Add(lamp);
                State.LampLit[lamp] = false;
            }
        }

        State.AmbientShare[room] = LightsOutShare;
        Events.Add(new SimEvent(SimEventKind.PowerSwitched, -1, Level.Lamps[went[0]].Def.Position, 0f));
        _favoursEnd.Add((Seconds + LightsOutSeconds, () =>
        {
            State.AmbientShare[room] = 1f;
            foreach (int lamp in went)
            {
                State.LampLit[lamp] = true;
            }

            Events.Add(new SimEvent(SimEventKind.PowerSwitched, -1, Level.Lamps[went[0]].Def.Position, 1f));
        }));
    }
}
