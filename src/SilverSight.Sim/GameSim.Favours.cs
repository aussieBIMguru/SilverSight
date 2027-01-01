using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Missions;
using SilverSight.Sim.Player;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Favours from a partner (FavoursDef; R63, D-652). A tap of the key asks for whatever fits what the player looks at; held, it
// lists what there is, the wheel or the number keys choose, and letting go asks. One that can't be done says why, and isn't
// used up. Every number here is a first guess.
public sealed partial class GameSim
{
    /// <summary>Held longer than this, the key shows the list, in seconds.</summary>
    public const float FavourListSeconds = 0.35f;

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
    private bool _favourKeyDown;
    private int _favoursLeft = -1;
    private double _favourFrom;

    private FavoursDef? FavoursOffered => Level.Def.Mission?.Favours;

    /// <summary>How many favours are left, or −1 where nobody is there to do one.</summary>
    public int FavoursLeft => FavoursOffered is not FavoursDef def ? -1
        : _favoursLeft >= 0 ? _favoursLeft : _favoursLeft = def.Counts[Math.Min(Mission.RankOf(Difficulty.Name), def.Counts.Length - 1)];

    /// <summary>Seconds until another can be asked for; 0 when one can.</summary>
    public float FavourWait => (float)Math.Max(0.0, _favourFrom - Seconds);

    /// <summary>Whether the list is up.</summary>
    public bool FavourListOpen { get; private set; }

    /// <summary>Which of <see cref="FavoursDef.Kinds"/> is picked out in the list.</summary>
    public int FavourPicked { get; private set; }

    /// <summary>What a favour is called in the list.</summary>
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
        _ => "START A FIGHT",
    };

    /// <summary>Reads the key, and keeps from the guns whatever the list is using.</summary>
    private PlayerCommand StepFavourKey(in PlayerCommand input, float stepSeconds)
    {
        if (FavoursOffered is not FavoursDef def || def.Kinds.Length == 0 || PlayerDead)
        {
            FavourListOpen = false;
            return input;
        }

        bool down = input.IsHeld(CommandButtons.Favour), released = _favourKeyDown && !down;
        _favourKeyDown = down;
        PlayerCommand rest = input;
        if (down)
        {
            _favourHeld += stepSeconds;
            if (!FavourListOpen && _favourHeld >= FavourListSeconds)
            {
                FavourListOpen = true;
                FavourPicked = Math.Max(0, Array.FindIndex(def.Kinds, kind => Refusal(kind, out _, out _) is null));
            }

            if (FavourListOpen)
            {
                const CommandButtons Turning = CommandButtons.NextWeapon | CommandButtons.PreviousWeapon;
                CommandButtons turned = input.Buttons & ~_favourTurned & Turning;
                _favourTurned = input.Buttons & Turning;
                int step = (turned & CommandButtons.NextWeapon) != 0 ? 1 : turned != 0 ? def.Kinds.Length - 1 : 0;
                FavourPicked = input.SelectWeapon >= 1 && input.SelectWeapon <= def.Kinds.Length ? input.SelectWeapon - 1 : (FavourPicked + step) % def.Kinds.Length;
                rest = input with { Buttons = input.Buttons & ~Turning, SelectWeapon = 0 };
            }
        }

        if (released)
        {
            AskFavour(def, FavourListOpen ? def.Kinds[FavourPicked] : null);
            FavourListOpen = false;
        }

        _favourHeld = down ? _favourHeld : 0f;
        return rest;
    }

    private CommandButtons _favourTurned;

    /// <summary>Asks for one, or for whichever fits best if none is named.</summary>
    private void AskFavour(FavoursDef def, Favour? named)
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

        string? why = "NOTHING I CAN DO THERE.";
        Favour[] tries = named is Favour one ? [one] : [.. def.Kinds.OrderBy(Precedence)];
        foreach (Favour kind in tries)
        {
            string? refused = Refusal(kind, out int target, out Vector3 at);
            if (refused is null)
            {
                _favourComing = (kind, target, at, Seconds + def.LandsSeconds);
                _favoursLeft = FavoursLeft - 1;
                Events.Add(new SimEvent(SimEventKind.FavourAsked, target, at, def.LandsSeconds, Detail: (int)kind));
                return;
            }

            why = named is null ? why : refused;
        }

        SayNow(why);
        Events.Add(new SimEvent(SimEventKind.FavourRefused, -1, Player.Eye));
    }

    /// <summary>A tap asks for what is most particularly about the thing looked at: a man, a machine or a door before a room, and a room before a noise somewhere else.</summary>
    private static int Precedence(Favour kind) => kind switch
    {
        Favour.Shot or Favour.ThreeShots => 0,
        Favour.DroneGun or Favour.Camera => 1,
        Favour.Lock or Favour.Telephone => 2,
        Favour.Lights or Favour.Smoke => 3,
        _ => 4,
    };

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
        }

        // A door or a room: whatever the middle of the view rests on.
        if (Player.Room < 0 || !Level.RayCast(State, eye, forward, FavourReachMetres, Player.Room, out RayHit hit))
        {
            return "THAT'S TOO FAR OFF.";
        }

        at = hit.Point;
        if (kind == Favour.Lock)
        {
            target = hit.Kind == RayHitKind.Door ? hit.Index : -1;
            return target < 0 ? "THERE'S NO SHUT DOOR THERE." : State.DoorLocked[target] || State.DoorBarred[target] ? "IT'S LOCKED ALREADY." : null;
        }

        target = hit.Room;
        bool outside = target < 0 || Level.Rooms[target].Def.OpenSky;
        return outside ? "NOT OUT OF DOORS." : kind == Favour.Lights && !HasLightToLose(target) ? "IT'S DARK ALREADY." : null;
    }

    private bool Spared(string id) => Array.IndexOf(FavoursOffered!.Never, id) >= 0;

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

        _favourFrom = Seconds + FavoursOffered!.WaitSeconds;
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

    /// <summary>A room's lamps and most of its own light go, and come back. A lamp broken meanwhile stays broken.</summary>
    private void PutOutLights(int room)
    {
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
