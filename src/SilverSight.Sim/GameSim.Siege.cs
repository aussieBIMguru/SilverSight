using System.Numerics;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// A place held against waves on a clock (SAFEHOUSE, R18). The level says when each wave sets out and
// which rooms are the heart of each floor; this keeps the clock, sends the waves, keeps them coming,
// works out when a barred door has been forced for long enough, and notes a floor as lost when an
// attacker has been left standing at its heart. All numbers are first guesses until played.
public sealed partial class GameSim
{
    /// <summary>Seconds of being forced that a bar on a door holds for.</summary>
    public const float BarHoldSeconds = 20f;

    /// <summary>How near a barred door an attacker must stand to be forcing it, in metres.</summary>
    public const float BarForceMetres = 1.9f;

    /// <summary>Seconds between the thumps of a door being forced: each is a sound, and a warning.</summary>
    public const float BarThumpSeconds = 1.1f;

    /// <summary>Seconds an attacker must be left standing at the heart of a floor for it to be lost.</summary>
    public const float FloorLostSeconds = 10f;

    /// <summary>Seconds between reminders to the attackers of where the player is.</summary>
    public const float PressOnSeconds = 4f;

    /// <summary>Seconds before a wave sets out at which the player is warned of it.</summary>
    public const float WaveWarningSeconds = 10f;

    private bool[][]? _floorRooms;
    private float[] _floorHeld = [];
    private bool[] _floorLost = [];
    private float _pressIn, _thumpIn;

    /// <summary>Seconds since the siege began: the start of the level.</summary>
    public float SiegeSeconds { get; private set; }

    /// <summary>How many of the siege's waves have set out.</summary>
    public int SiegeWavesOut { get; private set; }

    /// <summary>True once the siege is over: every wave has come, and its time is up or its attackers are all down.</summary>
    public bool SiegeOver { get; private set; }

    /// <summary>How many floors have been lost.</summary>
    public int FloorsLost { get; private set; }

    /// <summary>Whether a floor has been lost, by its place in <see cref="SiegeDef.Floors"/>.</summary>
    public bool IsFloorLost(int floor) => floor >= 0 && floor < _floorLost.Length && _floorLost[floor];

    /// <summary>Seconds until the next wave sets out; 0 when there is none to come.</summary>
    public float NextWaveIn => Level.Def.Siege is SiegeDef siege && SiegeWavesOut < siege.WaveSeconds.Length
        ? MathF.Max(0f, siege.WaveSeconds[SiegeWavesOut] - SiegeSeconds)
        : 0f;

    /// <summary>One step of a siege, and of barred doors anywhere.</summary>
    private void StepSiege(float stepSeconds)
    {
        StepDoorBars(stepSeconds);
        if (Level.Def.Siege is not SiegeDef siege || SiegeOver || PlayerDead)
        {
            return;
        }

        // A word before each wave, so there is time to drop a bar or get to a window.
        float before = NextWaveIn;
        SiegeSeconds += stepSeconds;
        if (before > WaveWarningSeconds && NextWaveIn <= WaveWarningSeconds && SiegeWavesOut < siege.WaveSeconds.Length)
        {
            Messages.Add(SiegeWavesOut == 0 ? "THEY ARE COMING" : "MORE OF THEM COMING");
        }

        while (SiegeWavesOut < siege.WaveSeconds.Length && SiegeSeconds >= siege.WaveSeconds[SiegeWavesOut])
        {
            Guards.SendWave(SiegeDef.FirstWave + SiegeWavesOut, Player.Position, Player.Room, Events);
            if (SiegeWavesOut < siege.Calls.Length && siege.Calls[SiegeWavesOut].Length > 0)
            {
                Messages.Add(siege.Calls[SiegeWavesOut]);
            }

            SiegeWavesOut++;
        }

        _pressIn -= stepSeconds;
        if (_pressIn <= 0f && SiegeWavesOut > 0)
        {
            _pressIn = PressOnSeconds;
            Guards.PressOn(SiegeDef.FirstWave, Player.Position, Player.Room);
        }

        StepFloors(siege, stepSeconds);

        // Over when the last wave has come and gone: its time is up, or nobody who came is still standing.
        if (SiegeWavesOut >= siege.WaveSeconds.Length)
        {
            float since = SiegeSeconds - siege.WaveSeconds[^1];
            if (since >= siege.OverSeconds || (since > 1f && Guards.AttackersUp(SiegeDef.FirstWave, null, out _) == 0))
            {
                SiegeOver = true;
                Messages.Add("THEY ARE FALLING BACK");
            }
        }
    }

    /// <summary>A floor is lost when an attacker has stood at its heart, unanswered, for long enough.</summary>
    private void StepFloors(SiegeDef siege, float stepSeconds)
    {
        if (_floorRooms is null)
        {
            _floorRooms = new bool[siege.Floors.Length][];
            _floorHeld = new float[siege.Floors.Length];
            _floorLost = new bool[siege.Floors.Length];
            for (int i = 0; i < siege.Floors.Length; i++)
            {
                _floorRooms[i] = new bool[Level.Rooms.Count];
                foreach (string id in siege.Floors[i].Rooms)
                {
                    if (Level.RoomIndex(id) is >= 0 and int room)
                    {
                        _floorRooms[i][room] = true;
                    }
                }
            }
        }

        for (int i = 0; i < _floorRooms.Length; i++)
        {
            if (_floorLost[i])
            {
                continue;
            }

            Guards.AttackersUp(SiegeDef.FirstWave, _floorRooms[i], out int there);
            _floorHeld[i] = there > 0 ? _floorHeld[i] + stepSeconds : 0f;
            if (_floorHeld[i] >= FloorLostSeconds)
            {
                _floorLost[i] = true;
                FloorsLost++;
                Messages.Add(siege.Floors[i].Name + " IS LOST");
            }
        }
    }

    /// <summary>
    /// Every barred door with an attacker at it is being forced: the seconds add up, with a thump to hear,
    /// and at the bar's limit it breaks and the door is thrown open.
    /// </summary>
    private void StepDoorBars(float stepSeconds)
    {
        bool thump = false;
        _thumpIn -= stepSeconds;
        for (int door = 0; door < State.DoorBarred.Length; door++)
        {
            if (!State.DoorBarred[door])
            {
                continue;
            }

            Portal portal = Level.Portals[Level.Doors[door]];
            Vector2 middle = (portal.A + portal.B) / 2f;
            Vector3 at = new(middle.X, portal.Sill, middle.Y);
            if (!Guards.AnyoneNear(at, BarForceMetres))
            {
                continue;
            }

            State.BarForced[door] += stepSeconds;
            if (State.BarForced[door] >= BarHoldSeconds)
            {
                Devices.BreakBar(door, Events, Messages);
            }
            else if (_thumpIn <= 0f)
            {
                thump = true;
                Events.Add(new SimEvent(SimEventKind.Refused, door, at + Vector3.UnitY));
            }
        }

        if (thump)
        {
            _thumpIn = BarThumpSeconds;
        }
    }
}
