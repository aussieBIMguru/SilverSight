using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// What LAIR brought (R30): floors that kill (DeadlyFloorDef: its lava) and a car that runs a line on a
// clock and kills whoever is in its way (RailCarDef: its works car). The ride, the duel and the Tie Clip
// are in GameSim.Ride.cs, GameSim.Duel.cs and GameSim.Bypass.cs; all are stepped from here.
public sealed partial class GameSim
{
    /// <summary>Harm that nothing survives: more than any armour and health together.</summary>
    public const float CertainDeath = 1_000_000f;

    private bool[]? _deadlyRoom;
    private bool[]? _carRoom;
    private int[]? _carStopProps, _carGhostProps, _carGhostRooms, _carShutters;
    private bool[]? _carBeside;
    private bool _carWarned;
    private int _carWarnedPass = -1;

    /// <summary>How many people a deadly floor has taken so far, the player included.</summary>
    public int DeadlyFloorDeaths { get; private set; }

    /// <summary>True while the level's rail car is somewhere on its line.</summary>
    public bool RailCarPresent { get; private set; }

    /// <summary>Where the middle of the rail car is along its line.</summary>
    public float RailCarX { get; private set; }

    /// <summary>The stop the rail car is standing at, or −1 while it moves or is off the line.</summary>
    public int RailCarStop { get; private set; } = -1;

    /// <summary>How many people the rail car has struck so far, the player included.</summary>
    public int RailCarStruck { get; private set; }

    /// <summary>One step of the rules LAIR brought, in the order they depend on each other.</summary>
    private void StepHazardsAndRides(in PlayerCommand input, float stepSeconds)
    {
        StepDeadlyFloors();
        StepRailCar();
        StepBelts(stepSeconds);
        StepRide(stepSeconds);
        StepCall(stepSeconds);
        StepLift(stepSeconds);
        StepBeams(stepSeconds);
        StepDuel(stepSeconds);
        StepTwins();
        StepBypass(input);
    }

    /// <summary>The player dies of something that is not a wound: the floor, a car.</summary>
    internal void KillPlayer(string message, Vector3 towardsHarm, string cause)
    {
        if (PlayerDead || (LosingThePlace && cause != _placeCause))
        {
            return;
        }

        if (message.Length > 0)
        {
            Messages.Add(message);
        }

        HurtPlayer(CertainDeath, towardsHarm, Player.Position, wound: false, cause);
    }

    /// <summary>Someone else dies of the same: nobody's doing, least of all the player's.</summary>
    private void KillFigure(int figure)
    {
        Mission.NoteGuardHit(figure, Tick);
        Figures.Hurt(figure, CertainDeath * 4f, Seconds, Events);
    }

    private void StepDeadlyFloors()
    {
        if (Level.Def.DeadlyFloors is not DeadlyFloorDef deadly)
        {
            return;
        }

        if (_deadlyRoom is null)
        {
            _deadlyRoom = new bool[Level.Rooms.Count];
            foreach (string id in deadly.Rooms)
            {
                if (Level.RoomIndex(id) is >= 0 and int room)
                {
                    _deadlyRoom[room] = true;
                }
            }
        }

        if (!PlayerDead && InDeadlyFloor(Player.Position, Player.Room, deadly.ReachMetres))
        {
            DeadlyFloorDeaths++;
            KillPlayer(deadly.Message, -Vector3.UnitY, DeathCauses.Lava);
        }

        for (int i = 0; i < Figures.States.Count; i++)
        {
            FigureState body = Figures.States[i];
            if (body.Solid && InDeadlyFloor(body.Position, body.Room, deadly.ReachMetres))
            {
                DeadlyFloorDeaths++;
                KillFigure(i);
            }
        }
    }

    private bool InDeadlyFloor(Vector3 feet, int room, float reach) =>
        room >= 0 && _deadlyRoom![room] && feet.Y <= Level.Rooms[room].FloorAt(new Vector2(feet.X, feet.Z)) + reach;

    private void StepRailCar()
    {
        if (Level.Def.RailCar is not RailCarDef car)
        {
            return;
        }

        if (_carRoom is null)
        {
            _carRoom = new bool[Level.Rooms.Count];
            _carGhostRooms = new int[car.Rooms.Length];
            for (int i = 0; i < car.Rooms.Length; i++)
            {
                _carGhostRooms[i] = Level.RoomIndex(car.Rooms[i]);
                if (_carGhostRooms[i] >= 0)
                {
                    _carRoom[_carGhostRooms[i]] = true;
                }
            }

            _carStopProps = [.. car.Stops.Select(stop => PropIndex(stop.Prop))];
            _carGhostProps = [.. car.Ghosts.Select(PropIndex)];
            _carShutters = [.. car.Shutters.Select(PropIndex)];

            // Beside the line: every room that opens onto it. Someone there is told the car is coming too.
            _carBeside = new bool[Level.Rooms.Count];
            foreach (int rail in _carGhostRooms)
            {
                foreach (int portal in rail >= 0 ? Level.Rooms[rail].Portals : [])
                {
                    _carBeside[Level.Portals[portal].Other(rail)] = true;
                }
            }
        }

        (bool present, float x, int stop, int way, int pass) = car.At(Seconds);

        // Once the mission's ride has left, the line behind it is nobody's business: the car is put away.
        present &= Ride == RideStage.Waiting;
        bool wasMoving = RailCarPresent && RailCarStop < 0;
        int wasAt = RailCarStop;
        RailCarPresent = present;
        RailCarX = x;
        RailCarStop = present ? stop : -1;
        bool moving = present && stop < 0;
        float half = car.Length / 2f;

        // Heard (R34): a horn as it sets off, onto the line or away from a stop, and its brakes as it pulls up.
        Vector3 at = new(x, car.FloorY + 1.2f, (car.Z0 + car.Z1) / 2f);
        if (moving && !wasMoving)
        {
            Events.Add(new SimEvent(SimEventKind.RailCarHorn, -1, at, Direction: new Vector3(way, 0f, 0f)));
        }
        else if (present && stop >= 0 && stop != wasAt)
        {
            Events.Add(new SimEvent(SimEventKind.RailCarStopped, stop, at));
        }

        // The shutters where the line goes through a wall: up as it comes, down behind it.
        for (int i = 0; i < _carShutters!.Length; i++)
        {
            if (_carShutters[i] >= 0)
            {
                PropDef shutter = Level.Props[_carShutters[i]].Def;
                State.PropGone[_carShutters[i]] = present && MathF.Abs((shutter.Min.X + shutter.Max.X) / 2f - x) < car.ShutterMetres;
            }
        }

        StepRailCarDue(car);

        // Standing, it is the stop's own prop, as solid as a wall; moving, it is scenery drawn where it is.
        for (int i = 0; i < _carStopProps!.Length; i++)
        {
            if (_carStopProps[i] >= 0)
            {
                State.PropGone[_carStopProps[i]] = !(present && stop == i);
            }
        }

        for (int i = 0; i < _carGhostProps!.Length && i < _carGhostRooms!.Length; i++)
        {
            int prop = _carGhostProps[i], room = _carGhostRooms[i];
            if (prop < 0 || room < 0)
            {
                continue;
            }

            Room rail = Level.Rooms[room];
            PropDef ghost = Level.Props[prop].Def;
            State.PropGone[prop] = !(moving && x + half > rail.BoundsMin.X && x - half < rail.BoundsMax.X);
            State.PropShift[prop] = new Vector3(x - (ghost.Min.X + ghost.Max.X) / 2f, 0f, 0f);
        }

        bool onLine = !PlayerDead && Player.Room >= 0 && _carRoom[Player.Room];
        if (moving)
        {
            if (onLine && CarReaches(car, x, Player.Position, Player.Tuning.Radius, Player.Height))
            {
                RailCarStruck++;
                KillPlayer(car.StruckMessage, new Vector3(-way, 0f, 0f), DeathCauses.WorksCar);
            }

            for (int i = 0; i < Figures.States.Count; i++)
            {
                FigureState body = Figures.States[i];
                if (body.Solid && body.Room >= 0 && _carRoom[body.Room] && CarReaches(car, x, body.Position, Figures.BodyRadius, Guards.Tuning.Height))
                {
                    RailCarStruck++;
                    KillFigure(i);
                }
            }
        }

        // Said once each time the player is on the line with the car on it or about to be.
        if (pass != _carWarnedPass)
        {
            _carWarnedPass = pass;
            _carWarned = false;
        }

        bool coming = present || car.At(Seconds + car.WarnSeconds).Present;
        _carWarned &= onLine;
        if (onLine && coming && !_carWarned && car.WarnMessage.Length > 0)
        {
            _carWarned = true;
            Messages.Add(car.WarnMessage);
        }
    }

    /// <summary>
    /// How long until the car reaches the player, while they are on the line or in a room that opens
    /// onto it and the car is no more than <see cref="RailCarDef.DueSeconds"/> off: for the count at the
    /// top of the screen (R34: the only warning was a line of text to someone already on the rail).
    /// Null when it is not coming, or is stood beside them.
    /// </summary>
    public Countdown? RailCarDue { get; private set; }

    private void StepRailCarDue(RailCarDef car)
    {
        RailCarDue = null;
        int room = Player.Room;
        if (car.DueLabel.Length == 0 || PlayerDead || Ride != RideStage.Waiting || room < 0 || !(_carRoom![room] || _carBeside![room]))
        {
            return;
        }

        // Where it will be, a tenth of a second at a time: the first moment it is moving and alongside.
        float reach = car.Length / 2f + 1f;
        for (float ahead = 0f; ahead <= car.DueSeconds; ahead += 0.1f)
        {
            (bool present, float x, int stop, int _, int _) = car.At(Seconds + ahead);
            if (present && MathF.Abs(x - Player.Position.X) < reach)
            {
                RailCarDue = stop < 0 && ahead > 0f ? new Countdown(car.DueLabel, ahead) : null;
                return;
            }
        }
    }

    /// <summary>Whether the car, with its middle at a place, has reached a body.</summary>
    private static bool CarReaches(RailCarDef car, float x, Vector3 feet, float radius, float height) =>
        MathF.Abs(feet.X - x) < car.Length / 2f + radius && feet.Z > car.Z0 - radius && feet.Z < car.Z1 + radius
        && feet.Y < car.FloorY + car.Height && feet.Y + height > car.FloorY;

    /// <summary>The place of a prop in the level's list by its id, or −1.</summary>
    private int PropIndex(string id)
    {
        for (int i = 0; i < Level.Props.Count; i++)
        {
            if (Level.Props[i].Def.Id == id)
            {
                return i;
            }
        }

        return -1;
    }
}
