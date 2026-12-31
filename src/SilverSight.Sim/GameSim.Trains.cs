using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

/// <summary>One line's train at this moment (<see cref="TrainDef"/>).</summary>
/// <param name="Present">Whether there is one on the line.</param>
/// <param name="NoseX">Where its nose is.</param>
public readonly record struct TrainNow(bool Present, float NoseX);

/// <summary>The light a train throws ahead of it (<see cref="TrainDef"/>).</summary>
/// <param name="Beam">Its cone.</param>
/// <param name="Rooms">By room: whether it is one of the line's or open to one, which is as far as the light goes.</param>
/// <param name="FromX">The west end of the line's rooms: a train still outside them shines in from there.</param>
/// <param name="ToX">The east end.</param>
public readonly record struct TrainHeadlamp(LightBeam Beam, bool[] Rooms, float FromX, float ToX);

// Trains on a clock, and the live rail beside one of them (SUBWAY, R46). How guards keep out of a train's
// way is Guards.Trains.cs. LAIR's works car is a rule of its own (GameSim.Hazards.cs) and this leaves it be.
public sealed partial class GameSim
{
    /// <summary>How much brighter than a lamp a train's headlamps are, how far they reach, and how wide their cone is, in degrees either side.</summary>
    public static readonly Vector3 HeadlampColour = new(3.4f, 3.1f, 2.4f);

    /// <inheritdoc cref="HeadlampColour"/>
    public const float HeadlampMetres = 55f, HeadlampDegrees = 26f, HeadlampHeight = 1.2f;

    /// <summary>How long after the player first stands in a train's way with one due they are told so again, in seconds.</summary>
    private const double TrainWarnAgain = 8.0;

    private TrainNow[]? _trains;
    private bool[][]? _trainRooms, _byTrainRooms;
    private (float From, float To)[]? _trainEnds;
    private int[][]? _signalReds, _signalGreens;
    private double _trainWarnedAt = double.MinValue;
    private bool[][]? _liveRooms;
    private double _shockedAt = double.MinValue;

    /// <summary>Every line's train as it is now, in the level's order. Empty for a level with none.</summary>
    public IReadOnlyList<TrainNow> Trains => _trains ?? [];

    /// <summary>How many people trains have struck so far, the player included, and how many shocks the live rail has given.</summary>
    public int TrainStruck { get; private set; }

    /// <inheritdoc cref="TrainStruck"/>
    public int Shocks { get; private set; }

    /// <summary>How long until a train reaches the player, while they stand on its line and its signals work; null otherwise.</summary>
    public Countdown? TrainDue { get; private set; }

    /// <summary>Whether a line's lamps work: always, unless it says what works them.</summary>
    public bool SignalsWork(int line) => Level.Def.Trains[line].SignalsFrom is not string id || DeviceWorked(id);

    /// <summary>The headlamps of every train on its line now: for the view, and for what guards can see by.</summary>
    public List<TrainHeadlamp> Headlamps { get; } = new(2);

    /// <summary>Whether a room is a line's bed.</summary>
    public bool OnLine(int line, int room)
    {
        SetUpTrains();
        return room >= 0 && _trainRooms![line][room];
    }

    /// <summary>Whether a room is a line's bed, or open to it: a platform, a nook.</summary>
    public bool ByLine(int line, int room)
    {
        SetUpTrains();
        return room >= 0 && _byTrainRooms![line][room];
    }

    private void SetUpTrains()
    {
        if (_trains is not null)
        {
            return;
        }

        IReadOnlyList<TrainDef> lines = Level.Def.Trains;
        _trains = new TrainNow[lines.Count];
        _trainRooms = [.. lines.Select(line => RoomsNamed(line.Rooms))];
        _byTrainRooms = [.. _trainRooms.Select(Beside)];
        _trainEnds = [.. _trainRooms.Select(Ends)];
        _signalReds = [.. lines.Select(line => line.Signals.Select(signal => PropIndex(signal.Red)).ToArray())];
        _signalGreens = [.. lines.Select(line => line.Signals.Select(signal => PropIndex(signal.Green)).ToArray())];
        _liveRooms = [.. Level.Def.LiveRails.Select(rail => RoomsNamed(rail.Rooms))];

        bool[] RoomsNamed(string[] ids)
        {
            bool[] named = new bool[Level.Rooms.Count];
            foreach (string id in ids)
            {
                if (Level.RoomIndex(id) is >= 0 and int room)
                {
                    named[room] = true;
                }
            }

            return named;
        }

        bool[] Beside(bool[] beds)
        {
            bool[] beside = [.. beds];
            foreach (Portal portal in Level.Portals)
            {
                beside[portal.RoomA] |= beds[portal.RoomB];
                beside[portal.RoomB] |= beds[portal.RoomA];
            }

            return beside;
        }

        (float From, float To) Ends(bool[] beds)
        {
            IEnumerable<Room> rooms = Level.Rooms.Where((_, i) => beds[i]);
            return rooms.Any() ? (rooms.Min(room => room.BoundsMin.X), rooms.Max(room => room.BoundsMax.X)) : (0f, 0f);
        }
    }

    private void StepTrains()
    {
        if (Level.Def.Trains.Count > 0)
        {
            SetUpTrains();
            TrainDue = null;
            State.Trains.Clear();
            Headlamps.Clear();
            for (int line = 0; line < _trains!.Length; line++)
            {
                StepLine(line, Level.Def.Trains[line]);
            }
        }

        StepLiveRails();
    }

    private void StepLine(int line, TrainDef def)
    {
        bool was = _trains![line].Present;
        bool present = def.NoseAt(Seconds, out float nose);
        _trains[line] = new TrainNow(present, nose);
        (Vector3 min, Vector3 max) = def.BoxAt(nose);
        if (present)
        {
            State.Trains.Add((min, max));
            if (!was)
            {
                Events.Add(new SimEvent(SimEventKind.TrainComing, line, new Vector3(nose, def.FloorY + 1.5f, (def.Z0 + def.Z1) / 2f), Direction: new Vector3(def.Way, 0f, 0f)));
            }

            Vector3 lamp = new(nose, def.FloorY + HeadlampHeight, (def.Z0 + def.Z1) / 2f);
            Headlamps.Add(new TrainHeadlamp(new LightBeam(lamp, new Vector3(def.Way, 0f, 0f), HeadlampColour, HeadlampMetres, MathF.Cos(HeadlampDegrees * MathF.PI / 180f)),
                _byTrainRooms![line], _trainEnds![line].From, _trainEnds[line].To));
            StrikeWithTrain(line, def, min, max);
        }

        bool signalled = SignalsWork(line);
        for (int i = 0; i < def.Signals.Length; i++)
        {
            bool due = def.SecondsUntil(def.Signals[i].X, Seconds) <= def.DueSeconds;
            SetLamp(_signalReds![line][i], signalled && due);
            SetLamp(_signalGreens![line][i], signalled && !due);
        }

        WarnOfTrain(line, def, signalled);

        void SetLamp(int prop, bool lit)
        {
            if (prop >= 0)
            {
                State.PropGone[prop] = !lit;
            }
        }
    }

    private void StrikeWithTrain(int line, TrainDef def, Vector3 min, Vector3 max)
    {
        if (!PlayerDead && OnLine(line, Player.Room) && Reaches(Player.Position, Player.Tuning.Radius, Player.Height))
        {
            TrainStruck++;
            KillPlayer(def.StruckMessage, new Vector3(-def.Way, 0f, 0f), DeathCauses.Train);
        }

        for (int i = 0; i < Figures.States.Count; i++)
        {
            FigureState body = Figures.States[i];
            if (body.Solid && OnLine(line, body.Room) && Reaches(body.Position, Figures.BodyRadius, Guards.Tuning.Height))
            {
                TrainStruck++;
                KillFigure(i);
            }
        }

        bool Reaches(Vector3 feet, float radius, float height) =>
            feet.X > min.X - radius && feet.X < max.X + radius && feet.Z > min.Z - radius && feet.Z < max.Z + radius
            && feet.Y < max.Y && feet.Y + height > min.Y;
    }

    /// <summary>Somebody stood on a line with a train due is told so, and shown how long they have if its signals work.</summary>
    private void WarnOfTrain(int line, TrainDef def, bool signalled)
    {
        if (PlayerDead || !OnLine(line, Player.Room))
        {
            return;
        }

        float left = def.SecondsUntil(Player.Position.X, Seconds, Player.Tuning.Radius);
        if (left <= 0f || left > def.DueSeconds)
        {
            return;
        }

        if (signalled && def.DueLabel.Length > 0 && (TrainDue is not Countdown sooner || left < sooner.Seconds))
        {
            TrainDue = new Countdown(def.DueLabel, left);
        }

        if (def.WarnMessage.Length > 0 && Seconds - _trainWarnedAt >= TrainWarnAgain)
        {
            _trainWarnedAt = Seconds;
            Messages.Add(def.WarnMessage);
        }
    }

    private void StepLiveRails()
    {
        IReadOnlyList<LiveRailDef> rails = Level.Def.LiveRails;
        if (rails.Count == 0 || PlayerDead || Seconds - _shockedAt < LiveRailDef.EverySeconds || Player.Room < 0)
        {
            return;
        }

        SetUpTrains();
        Vector3 feet = Player.Position;
        for (int i = 0; i < rails.Count; i++)
        {
            LiveRailDef rail = rails[i];
            if (!_liveRooms![i][Player.Room] || feet.Y > rail.TopY || feet.X < rail.X0 || feet.X > rail.X1 || feet.Z < rail.Z0 || feet.Z > rail.Z1)
            {
                continue;
            }

            // Armour is no help against it, and it is never what kills.
            _shockedAt = Seconds;
            Shocks++;
            Vector3 middle = new(feet.X, rail.TopY, (rail.Z0 + rail.Z1) / 2f);
            Vitals.Shock(MathF.Min(rail.Damage, Vitals.Health - LiveRailDef.LeavesHealth), Player.Position, Events);
            Events.Add(new SimEvent(SimEventKind.LiveRailShock, i, middle));
            Messages.Add(rail.Message);
            float side = feet.Z >= middle.Z ? 1f : -1f;
            Player.Shove(new Vector2(0f, side) * Player.Tuning.HitShoveSpeed);
            return;
        }
    }
}
