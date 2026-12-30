using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// A place held against waves on a clock (SAFEHOUSE, R18). The level says when each wave sets out and
// which rooms are the heart of each floor; this keeps the clock, sends the waves, keeps them coming,
// works out when a barred door has been forced for long enough, and notes a floor as lost when an
// attacker has been left standing at its heart. All numbers are first guesses until played.
//
// After the first hostile review (24 Dec 2026): the next wave comes early when the last is all but
// down, so a quick shot is not left waiting; each wave is announced with where it is coming from; a bar
// is forced only from the side without the bar; a floor is warned of before it is lost and is not lost
// while the player is on it; the place cannot be held from outside it; and barred doors stop the
// clock that ends the siege, so barring everything delays them and does not run them out of time.
//
// After the second (25 Dec 2026): only a bar being forced stops that clock; a man on a bar's own side
// lifts it; and the men waiting in plain view before the first wave rouse it if they see you or are hit.
public sealed partial class GameSim
{
    /// <summary>Seconds of being forced that a bar on a door holds for.</summary>
    public const float BarHoldSeconds = 20f;

    /// <summary>How near a barred door an attacker must stand to be forcing it, in metres.</summary>
    public const float BarForceMetres = 1.9f;

    /// <summary>Seconds between the thumps of a door being forced: each is a sound, and a warning.</summary>
    public const float BarThumpSeconds = 1.1f;

    /// <summary>Seconds an attacker must be left standing at the heart of a floor for it to be lost; and the share of that at which the player is warned.</summary>
    public const float FloorLostSeconds = 14f;

    /// <inheritdoc cref="FloorLostSeconds"/>
    public const float FloorWarnShare = 0.4f;

    /// <summary>Seconds between reminders to the attackers of where the player is.</summary>
    public const float PressOnSeconds = 4f;

    /// <summary>Seconds before a wave sets out at which the player is warned of it.</summary>
    public const float WaveWarningSeconds = 8f;

    /// <summary>
    /// When no more than this many of the attackers so far are on their feet, and the last wave has been
    /// out at least <see cref="EarlyAfterSeconds"/>, the next wave is brought forward to its warning.
    /// </summary>
    public const int NearlyDownMen = 1;

    /// <inheritdoc cref="NearlyDownMen"/>
    public const float EarlyAfterSeconds = 8f;

    private bool[][]? _floorRooms;
    private bool[]? _awayRooms;
    private float[] _floorHeld = [], _floorY = [];
    private bool[] _floorLost = [], _floorWarned = [];
    private float _pressIn, _thumpIn, _broughtForward, _sinceWave, _overClock;
    private bool _awaySaid;
    private Vector2?[]? _barSides;
    private float[]? _barLifting;
    private bool _forcingNow;

    /// <summary>Seconds an attacker on a bar's own side takes to lift it.</summary>
    public const float BarLiftSeconds = 1.5f;

    /// <summary>How far off a man posted outside a place under siege knows the player when he sees them, in metres.</summary>
    public const float SentrySeesMetres = 30f;

    /// <summary>Seconds the siege's clock has run: it stops while the player is outside the place being held.</summary>
    public float SiegeSeconds { get; private set; }

    /// <summary>How many of the siege's waves have set out.</summary>
    public int SiegeWavesOut { get; private set; }

    /// <summary>True once the siege is over: every wave has come, and its time is up or its attackers are all down.</summary>
    public bool SiegeOver { get; private set; }

    /// <summary>How many of the men left behind (<see cref="SiegeDef.LateWave"/>) have taken their places since the siege ended.</summary>
    public int LateMenOut { get; private set; }

    /// <summary>How many floors have been lost.</summary>
    public int FloorsLost { get; private set; }

    /// <summary>Whether a floor has been lost, by its place in <see cref="SiegeDef.Floors"/>.</summary>
    public bool IsFloorLost(int floor) => floor >= 0 && floor < _floorLost.Length && _floorLost[floor];

    /// <summary>Seconds until the next wave sets out; 0 when there is none to come.</summary>
    public float NextWaveIn => Level.Def.Siege is SiegeDef siege && SiegeWavesOut < siege.WaveSeconds.Length
        ? MathF.Max(0f, siege.WaveSeconds[SiegeWavesOut] - _broughtForward - SiegeSeconds)
        : 0f;

    /// <summary>Once the last wave has come: seconds until the attack is called off whoever is still standing; 0 before, and when it is over.</summary>
    public float SiegeOverIn => Level.Def.Siege is SiegeDef siege && !SiegeOver && SiegeWavesOut >= siege.WaveSeconds.Length
        ? MathF.Max(0f, siege.OverSeconds - _overClock)
        : 0f;

    /// <summary>True while the player stands somewhere that is not the place being held.</summary>
    public bool AwayFromThePlace { get; private set; }

    /// <summary>One step of a siege, and of barred doors anywhere.</summary>
    private void StepSiege(float stepSeconds)
    {
        StepDoorBars(stepSeconds);
        if (Level.Def.Siege is not SiegeDef siege || PlayerDead)
        {
            return;
        }

        if (SiegeOver)
        {
            // The way out is not empty: the men left behind take their places, never where you can see.
            int posted = Guards.PostLate(SiegeDef.LateWave, SeenPlayer(), siege.LateClearMetres);
            if (posted > 0 && LateMenOut == 0 && siege.LateCall.Length > 0)
            {
                Messages.Add(siege.LateCall);
            }

            LateMenOut += posted;
            return;
        }

        // Out in the street, or down the way out, you are not holding anything: the clock waits.
        _awayRooms ??= RoomSet(siege.Away);
        AwayFromThePlace = Player.Room >= 0 && _awayRooms[Player.Room];
        if (AwayFromThePlace && !_awaySaid && siege.Away.Length > 0)
        {
            Messages.Add(siege.AwayMessage);
        }

        _awaySaid = AwayFromThePlace;
        float before = NextWaveIn;
        float ran = AwayFromThePlace ? 0f : stepSeconds;
        SiegeSeconds += ran;
        _sinceWave += ran;

        // The men posted outside before it starts are not scenery: if one of them sees the player, or is
        // shot at, the first lot come at once.
        if (SiegeWavesOut == 0 && NextWaveIn > 0f && Guards.SentryRoused(SiegeDef.FirstWave, SeenPlayer(), SentrySeesMetres))
        {
            _broughtForward += NextWaveIn;
            Messages.Add("THEY HAVE SEEN YOU");
        }

        // The last lot all but down, and more to come: they do not wait for the clock.
        // A siege may set its own two times (SiegeDef; WORKSHOP's waves are closer together).
        float earlyAfter = siege.EarlyAfterSeconds > 0f ? siege.EarlyAfterSeconds : EarlyAfterSeconds;
        float warning = siege.WarningSeconds > 0f ? siege.WarningSeconds : WaveWarningSeconds;
        bool more = SiegeWavesOut < siege.WaveSeconds.Length;
        if (more && SiegeWavesOut > 0 && _sinceWave > earlyAfter && NextWaveIn > warning
            && Guards.AttackersUp(SiegeDef.FirstWave, null, out _) <= (siege.EarlyWhenUp > 0 ? siege.EarlyWhenUp : NearlyDownMen))
        {
            _broughtForward += NextWaveIn - warning;
        }

        // A word before each wave, with where it is coming from: time to drop a bar or get to a door.
        if (more && before > warning && NextWaveIn <= warning)
        {
            Messages.Add(SiegeWavesOut < siege.Warnings.Length && siege.Warnings[SiegeWavesOut].Length > 0
                ? siege.Warnings[SiegeWavesOut]
                : SiegeWavesOut == 0 ? "THEY ARE COMING" : "MORE OF THEM COMING");
        }

        while (SiegeWavesOut < siege.WaveSeconds.Length && SiegeSeconds >= siege.WaveSeconds[SiegeWavesOut] - _broughtForward)
        {
            // To the player, unless this lot have come for somebody else (GameSim.Snatch.cs).
            (Vector3 goal, int goalRoom) = WaveGoal(SiegeDef.FirstWave + SiegeWavesOut);
            Guards.SendWave(SiegeDef.FirstWave + SiegeWavesOut, goal, goalRoom, Events);
            if (SiegeWavesOut < siege.Calls.Length && siege.Calls[SiegeWavesOut].Length > 0)
            {
                Messages.Add(siege.Calls[SiegeWavesOut]);
            }

            SiegeWavesOut++;
            _sinceWave = 0f;
        }

        _pressIn -= stepSeconds;
        if (_pressIn <= 0f && SiegeWavesOut > 0)
        {
            _pressIn = PressOnSeconds;
            Guards.PressOn(SiegeDef.FirstWave, Player.Position, Player.Room);
        }

        StepFloors(siege, stepSeconds);

        // Over when the last wave has come and nobody who came is still standing; or when its time is
        // up. That time does not run while a door is barred against them or the player is away.
        if (SiegeWavesOut >= siege.WaveSeconds.Length)
        {
            // Only a bar that is being forced holds the clock. A bar nobody is at holds nothing: with
            // any barred door stopping it, a door barred where no attacker could come to it left the
            // siege with no end.
            bool held = AwayFromThePlace || _forcingNow;
            _overClock += held ? 0f : stepSeconds;
            bool allDown = _sinceWave > 1f && Guards.AttackersUp(SiegeDef.FirstWave, null, out _) == 0;
            if (allDown || _overClock >= siege.OverSeconds)
            {
                SiegeOver = true;
                Messages.Add(allDown ? "THAT WAS THE LAST OF THEM" : "THEY HAVE NO MORE TO SEND");
            }
        }
    }

    private bool[] RoomSet(string[] ids)
    {
        bool[] set = new bool[Level.Rooms.Count];
        foreach (string id in ids)
        {
            if (Level.RoomIndex(id) is >= 0 and int room)
            {
                set[room] = true;
            }
        }

        return set;
    }

    /// <summary>
    /// A floor is lost when an attacker has stood at its heart, unanswered, for long enough. While the
    /// player is on that floor it is being fought for, not lost: the count waits. Part of the way there
    /// the player is told which floor.
    /// </summary>
    private void StepFloors(SiegeDef siege, float stepSeconds)
    {
        if (_floorRooms is null)
        {
            _floorRooms = new bool[siege.Floors.Length][];
            _floorHeld = new float[siege.Floors.Length];
            _floorY = new float[siege.Floors.Length];
            _floorLost = new bool[siege.Floors.Length];
            _floorWarned = new bool[siege.Floors.Length];
            for (int i = 0; i < siege.Floors.Length; i++)
            {
                _floorRooms[i] = RoomSet(siege.Floors[i].Rooms);
                int first = siege.Floors[i].Rooms.Length > 0 ? Level.RoomIndex(siege.Floors[i].Rooms[0]) : -1;
                _floorY[i] = first >= 0 ? Level.Rooms[first].Def.FloorY : float.MinValue;
            }
        }

        for (int i = 0; i < _floorRooms.Length; i++)
        {
            if (_floorLost[i])
            {
                continue;
            }

            Guards.AttackersUp(SiegeDef.FirstWave, _floorRooms[i], out int there);
            bool playerThere = MathF.Abs(Player.Position.Y - _floorY[i]) < Guards.SameFloorMetres;
            if (there == 0)
            {
                _floorHeld[i] = 0f;
                _floorWarned[i] = false;
                continue;
            }

            // A floor may set its own time, and may be lost with the player on it (SiegeFloor; WORKSHOP).
            float lostAfter = siege.Floors[i].LostSeconds > 0f ? siege.Floors[i].LostSeconds : FloorLostSeconds;
            _floorHeld[i] += playerThere && !siege.Floors[i].EvenWithPlayer ? 0f : stepSeconds;
            if (!_floorWarned[i] && _floorHeld[i] >= lostAfter * FloorWarnShare)
            {
                _floorWarned[i] = true;
                Messages.Add("THEY HOLD " + siege.Floors[i].Name + ": DRIVE THEM OUT");
            }

            if (_floorHeld[i] >= lostAfter)
            {
                _floorLost[i] = true;
                FloorsLost++;
                Messages.Add(siege.Floors[i].LostMessage.Length > 0 ? siege.Floors[i].LostMessage : siege.Floors[i].Name + " IS LOST");
            }
        }
    }

    /// <summary>
    /// Every barred door with an attacker at it, on the side without the bar, is being forced: the
    /// seconds add up, with a thump to hear, and at the bar's limit it breaks and the door is thrown open.
    /// </summary>
    private void StepDoorBars(float stepSeconds)
    {
        bool thump = false;
        _forcingNow = false;
        _thumpIn -= stepSeconds;
        for (int door = 0; door < State.DoorBarred.Length; door++)
        {
            // One the mission holds has no bar on it to break, however long they beat on it.
            if (!State.DoorBarred[door] || _heldShut?[door] == true)
            {
                continue;
            }

            _barSides ??= new Vector2?[State.DoorBarred.Length];
            Portal portal = Level.Portals[Level.Doors[door]];
            Vector2 middle = (portal.A + portal.B) / 2f, along = Vector2.Normalize(portal.B - portal.A), across = new(-along.Y, along.X);
            _barSides[door] ??= Devices.BarSideOf(door) is Vector2 bar ? across * (Vector2.Dot(bar - middle, across) >= 0f ? -1f : 1f) : Vector2.Zero;
            Vector3 at = new(middle.X, portal.Def.SillY, middle.Y);
            Vector2 farSide = _barSides[door]!.Value;

            // A man on the bar's own side does not stand looking at it: he lifts it.
            _barLifting ??= new float[State.DoorBarred.Length];
            if (farSide != Vector2.Zero && Guards.AnyoneForcing(at, -farSide, BarForceMetres))
            {
                _barLifting[door] += stepSeconds;
                if (_barLifting[door] >= BarLiftSeconds)
                {
                    _barLifting[door] = 0f;
                    Devices.LiftBar(door, Messages);
                    continue;
                }
            }
            else
            {
                _barLifting[door] = 0f;
            }

            if (!Guards.AnyoneForcing(at, farSide, BarForceMetres))
            {
                continue;
            }

            _forcingNow = true;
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