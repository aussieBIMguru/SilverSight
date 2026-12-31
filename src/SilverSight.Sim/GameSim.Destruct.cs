using System.Numerics;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// A place coming apart round the player (DestructDef, R36): shudders, explosions that chase, and floor
// that burns. The clock that says how long there is belongs to ClockDef; what falls, to FallDef.
public sealed partial class GameSim
{
    /// <summary>Seconds between one bite of a burning floor and the next. The harm is the fire's own rate times this.</summary>
    public const float FireBiteSeconds = 0.25f;

    private double _destructBegan = -1.0, _destructDue = -1.0, _rumbleNext;
    private int _rumbles;
    private bool[]? _burst;
    private double[]? _burstDue;
    private float _fireBiteIn;

    /// <summary>True from the moment the mission's place begins to come apart: its beacons are lit and its alarm sounds.</summary>
    public bool DestructRunning => _destructBegan >= 0.0;

    /// <summary>Seconds it has been coming apart for; 0 before it starts.</summary>
    public float DestructSeconds => DestructRunning ? (float)(Seconds - _destructBegan) : 0f;

    /// <summary>How many of its explosions have gone off so far.</summary>
    public int BurstsGone { get; private set; }

    /// <summary>How many times a burning floor has hurt the player so far.</summary>
    public int FireBites { get; private set; }

    /// <summary>For a picture of a mission part-way through: a device is as someone who had dealt with it would leave it, a thing that is wanted is in the player's pocket, a guard is gone, and a test or an objective is behind the player. False if there is nothing of that name.</summary>
    public bool WorkForPicture(string device)
    {
        for (int i = 0; i < Level.Def.Devices.Count; i++)
        {
            if (Level.Def.Devices[i].Id == device)
            {
                Devices.Status[i].Opened = true;
                Devices.Status[i].State = Gear.DeviceState.Off;
                if (Level.Def.Devices[i].Holds is { Length: > 0 } held)
                {
                    Devices.Give(ItemKind.Quest, key: held);
                }

                return true;
            }
        }

        if (Level.Def.Items.Any(item => item.Id == device && item.Kind == ItemKind.Quest))
        {
            Devices.Give(ItemKind.Quest, key: device);
            return true;
        }

        // A word somebody gives whoever sits beside them (VIENNA's) is never lying in the level.
        if (Level.Def.Seats.Any(seat => seat.Gives == device))
        {
            Devices.Give(ItemKind.Quest, key: device);
            return true;
        }

        if (FigureIndex(device) is >= 0 and int figure && Level.Figures[figure].Def.Guard is not null)
        {
            (Figures.States[figure].Absent, Figures.States[figure].Health, Figures.States[figure].Position) = (true, 0f, new System.Numerics.Vector3(0f, -100f, 0f));
            return true;
        }

        // A helicopter comes down as soon as it stays to fight ("heli.1.falls"): its own name is its objective's.
        const string falls = ".falls";
        if (device.EndsWith(falls, StringComparison.Ordinal) && HelicopterIndex(device[..^falls.Length]) is >= 0 and int helicopter)
        {
            _fallsForPicture = helicopter;
            return true;
        }

        // Something that can be wrecked, such as a snowmobile, goes up.
        for (int i = 0; i < Level.Props.Count; i++)
        {
            if (Level.Props[i].Def is { Explosive: true } prop && prop.Id == device)
            {
                Explode((prop.Min + prop.Max) / 2f, 1.5f, 500f);
                return true;
            }
        }

        PassScenesForPicture(device);
        return FinishStationForPicture(device) | Mission.FinishForPicture(device);
    }

    private void StepDestruct()
    {
        if (Level.Def.Mission?.Destruct is not DestructDef def)
        {
            return;
        }

        if (!DestructRunning)
        {
            if (Mission.StateOf(def.After) != ObjectiveState.Done)
            {
                return;
            }

            _destructDue = _destructDue < 0.0 ? Seconds + def.AfterSeconds : _destructDue;
            if (Seconds < _destructDue - 1e-3)
            {
                return;
            }

            _destructBegan = Seconds;
            _rumbleNext = Seconds;
            _burst = new bool[def.Bursts.Length];
            _burstDue = new double[def.Bursts.Length];
            Events.Add(new SimEvent(SimEventKind.DestructBegan, -1, Player.Position));
            if (def.Message.Length > 0)
            {
                Messages.Add(def.Message);
            }
        }

        if (PlayerDead || Mission.Outcome != MissionOutcome.Playing)
        {
            return;
        }

        // The whole place shudders: felt and heard everywhere, hurting nobody.
        if (def.RumbleSeconds.Length > 0 && Seconds >= _rumbleNext)
        {
            float strength = def.RumbleStrength.Length > 0 ? def.RumbleStrength[_rumbles % def.RumbleStrength.Length] : 0.4f;
            _rumbleNext = Seconds + MathF.Max(0.3f, def.RumbleSeconds[_rumbles % def.RumbleSeconds.Length]);
            _rumbles++;
            Events.Add(new SimEvent(SimEventKind.Rumble, -1, Player.Position, strength));
        }

        Vector3 feet = Player.Position;
        for (int i = 0; i < def.Bursts.Length; i++)
        {
            BurstDef burst = def.Bursts[i];
            if (_burst![i])
            {
                continue;
            }

            if (_burstDue![i] <= 0.0)
            {
                bool inBox = burst.Box.Length == 4 && feet.X >= burst.Box[0] && feet.Z >= burst.Box[1] && feet.X <= burst.Box[2] && feet.Z <= burst.Box[3];
                bool late = burst.AtSeconds > 0f && DestructSeconds >= burst.AtSeconds;
                if (!inBox && !late)
                {
                    continue;
                }

                _burstDue[i] = Seconds + (inBox ? burst.DelaySeconds : 0f) + 1e-3;
            }

            if (Seconds < _burstDue[i])
            {
                continue;
            }

            _burst[i] = true;
            BurstsGone++;
            int room = Level.FindRoom(burst.At + Vector3.UnitY * 0.1f, Player.Room);
            if (room >= 0)
            {
                Explode(new Blast(burst.At, room, burst.Radius, burst.Damage) { ByPlace = true });
            }
        }

        StepSpread(def);
    }

    /// <summary>Whatever is burning, from the start or since the place began to come apart: a bite of it for whoever stands in it.</summary>
    private void StepFires(float stepSeconds)
    {
        if (Level.Def.Mission is not MissionDef mission || PlayerDead || Mission.Outcome != MissionOutcome.Playing)
        {
            return;
        }

        _fireBiteIn -= stepSeconds;
        if (_fireBiteIn <= 0f && !BurntBy(mission.Fires, spreads: false) && DestructRunning)
        {
            BurntBy(mission.Destruct?.Fires ?? [], spreads: true);
        }
    }

    private bool BurntBy(FireDef[] fires, bool spreads)
    {
        Vector3 feet = Player.Position;
        for (int i = 0; i < fires.Length; i++)
        {
            FireDef fire = fires[i];
            if (fire.Holds(feet) && (!spreads || FireIsLit(i)))
            {
                _fireBiteIn = FireBiteSeconds;
                FireBites++;
                HurtPlayer(fire.DamagePerSecond * FireBiteSeconds, -Vector3.UnitY, feet, wound: false, DeathCauses.Fire);
                return true;
            }
        }

        return false;
    }
}
