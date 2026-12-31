using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// The one who runs (RunnerDef; AIRPORT). He shoots the two who came for him, and from then on is about a room ahead: he waits
// at each place until the player has come as far as it says, and nothing they do to him stops him.
public sealed partial class GameSim
{
    /// <summary>Seconds from the first word to the gun coming out, to each of the two shots, and to running.</summary>
    public const float DrawSeconds = 2.8f, FirstShotSeconds = 3.6f, SecondShotSeconds = 4.3f, RunSeconds = 4.9f;

    /// <summary>How near one of his places he has to be to have come to it, in metres.</summary>
    public const float RunnerArrivesMetres = 0.7f;

    /// <summary>How far past a door he is when he slams it, in metres.</summary>
    public const float RunnerPastDoorMetres = 0.9f;

    private int _runner = -1, _runnerStop = -1, _runnerShutFor = -1, _runnerShots;
    private bool _runnerWaits, _runnerDrawn, _runnerHitSaid, _runnerForPlane;
    private double _runnerSince, _runnerLimit;
    private bool[]? _runnerDoorShut;
    private double[]? _runnerDoorDue;

    /// <summary>True from the first shot of the one who runs: from here on the player may fight.</summary>
    public bool RunnerLoose { get; private set; }

    /// <summary>True once he has got where he was going and is gone from sight.</summary>
    public bool RunnerAway { get; private set; }

    /// <summary>Which of his places the runner is at, or making for; −1 before he runs.</summary>
    public int RunnerStop => _runnerStop;

    /// <summary>The runner's figure, once he is loose; −1 before.</summary>
    public int Runner => RunnerLoose ? _runner : -1;

    private void BreakLoose(RunnerDef runner, int index, int figure, int[] officers, float since)
    {
        _runner = figure;
        FigureState body = Figures.States[figure];
        if (!_runnerDrawn && since >= DrawSeconds)
        {
            _runnerDrawn = true;
            Figures.SetGun(figure, runner.Gun);
            Figures.SetArms(figure, GuardClips.AimArms);
            body.Unhurt = true;
            Say(Level.Figures[figure].Def.Id, runner.Shout, shout: true);
        }

        if (_runnerShots < officers.Length && since >= (_runnerShots == 0 ? FirstShotSeconds : SecondShotSeconds))
        {
            int at = officers[_runnerShots++];
            FigureState officer = Figures.States[at];
            Vector3 muzzle = body.Position + Vector3.UnitY * 1.35f, chest = officer.Position + Vector3.UnitY * 1.2f, way = Vector3.Normalize(chest - muzzle);
            People.Stand(figure, officer.Position);
            Mission.NoteGuardHit(at, Tick);
            Figures.Hurt(at, CertainDeath, Seconds, Events);
            Events.Add(new SimEvent(SimEventKind.GuardFired, -1, muzzle, 0f, way));
            Events.Add(new SimEvent(SimEventKind.Tracer, figure, muzzle, Vector3.Distance(muzzle, chest), way, Detail: 1));
            Flash(muzzle + way * 0.4f, 6f);
            if (!RunnerLoose)
            {
                // The rules of a public place go with the first shot, and so does the player's cover.
                RunnerLoose = _publicOver = true;
                Suspicion = 0f;
                Guards.BreakCover();
                Events.Add(new SimEvent(SimEventKind.CrowdPanicked, figure, body.Position));
            }

            People.Panic(body.Position);
        }

        if (since >= RunSeconds)
        {
            Figures.SetArms(figure, null);
            body.GivesWay = true;
            Become(index, WantedStage.Loose);
            _runnerDoorShut = new bool[runner.Stops.Length];
            _runnerDoorDue = new double[runner.Stops.Length];
            RunTo(runner, 0);
        }
    }

    /// <summary>Sends the runner on to one of his places, letting go the door on the way.</summary>
    private void RunTo(RunnerDef runner, int stop)
    {
        _runnerStop = stop;
        _runnerWaits = false;
        _runnerSince = Seconds;
        RunnerStopDef next = runner.Stops[stop];
        if (next.Opens is Vector2 door)
        {
            OpenDoorAt(door, next.DoorY);
        }

        if (Level.FindPad(next.Pad) is PadDef pad)
        {
            // Long enough to run it twice over: after that he is simply there.
            _runnerLimit = Seconds + 4.0 + 2.2 * Vector3.Distance(Figures.States[_runner].Position, pad.Position) / runner.Speed;
            People.Tell(_runner, pad.Position, runner.Speed);
        }
    }

    private void StepRunner(HuntDef hunt, float stepSeconds)
    {
        if (_runnerStop < 0 || hunt.Runner is not RunnerDef runner)
        {
            return;
        }

        StepRunnerDoors(runner);
        FigureState body = Figures.States[_runner];
        if (!_runnerHitSaid && body.Shrugged > 0 && runner.HitRadio.Length > 0)
        {
            _runnerHitSaid = true;
            Messages.Add(Mission.RadioPrefix + runner.HitRadio.ToUpperInvariant());
        }

        if (RunnerAway)
        {
            return;
        }

        if (_runnerForPlane)
        {
            RunForThePlane(runner, body);
            return;
        }

        RunnerStopDef stop = runner.Stops[_runnerStop];
        PadDef? pad = Level.FindPad(stop.Pad);
        if (pad is null)
        {
            return;
        }

        if (!_runnerWaits)
        {
            // He slams it as he goes through, not from the far end of the room: somebody close behind would be past it by then.
            if (stop.Shuts && stop.Opens is Vector2 way && Vector2.Distance(Flat(body.Position), Flat(pad.Position)) < Vector2.Distance(way, Flat(pad.Position)) - RunnerPastDoorMetres)
            {
                ShutBehindRunner(stop, pad);
            }

            bool there = Vector3.Distance(body.Position, pad.Position) < RunnerArrivesMetres;
            if (!there && Seconds < _runnerLimit)
            {
                return;
            }

            if (!there && Level.RoomIndex(pad.Room) is >= 0 and int room)
            {
                Figures.Place(_runner, pad.Position, body.Yaw, room);
            }

            _runnerWaits = true;
            People.Stand(_runner, Player.Position);
            ShutBehindRunner(stop, pad);
        }

        // Off again when the player has come as far as they were to, or is nearly on him.
        string at = Player.Room >= 0 ? Level.Rooms[Player.Room].Def.Id : string.Empty;
        bool near = Vector3.Distance(Player.Position, body.Position) < runner.LeadMetres && Level.HasLineOfSight(State, Player.Eye, Figures.StrikePoint(_runner), Player.Room);
        if (!near && Array.IndexOf(stop.Until, at) < 0)
        {
            return;
        }

        if (_runnerStop + 1 < runner.Stops.Length)
        {
            RunTo(runner, _runnerStop + 1);
        }
        else if (Level.Def.Mission?.Boarding is not null)
        {
            _runnerForPlane = true;
        }
    }

    /// <summary>He has got aboard when he reaches the foot of the ramp, wherever that is by now.</summary>
    private void RunForThePlane(RunnerDef runner, FigureState body)
    {
        Vector3 foot = RampFootNow;
        if (Vector2.Distance(new Vector2(foot.X, foot.Z), new Vector2(body.Position.X, body.Position.Z)) < 1.6f || Boarded)
        {
            body.Absent = true;
            RunnerAway = true;
        }
        else if (Tick % 15 == 0)
        {
            People.Tell(_runner, foot, runner.Speed);
        }
    }

    private static Vector2 Flat(Vector3 at) => new(at.X, at.Z);

    /// <summary>The door he came by, shut and barred behind him: but not on a player who is already through it.</summary>
    private void ShutBehindRunner(RunnerStopDef stop, PadDef pad)
    {
        // Once: it may have been let go again before he has got to where he is going.
        if (!stop.Shuts || _runnerShutFor == _runnerStop || stop.Opens is not Vector2 at || Devices.DoorNear(Level, at, stop.DoorY) is not (>= 0 and int door))
        {
            return;
        }

        Vector2 player = Flat(Player.Position), his = Flat(pad.Position);
        if (Vector2.Distance(player, his) < Vector2.Distance(at, his) + 1.5f)
        {
            return;
        }

        _runnerShutFor = _runnerStop;
        State.DoorLocked[door] = State.DoorBarred[door] = true;
        if (Doors.Phase(door) is DoorPhase.Open or DoorPhase.Opening)
        {
            Doors.Use(door, Events);
        }

        _runnerDoorShut![_runnerStop] = true;
        _runnerDoorDue![_runnerStop] = Seconds + stop.ShutSeconds;
        string said = StillToDo(stop) ? stop.ShutUntilRadio : stop.ShutRadio;
        if (said.Length > 0)
        {
            Messages.Add(Mission.RadioPrefix + said.ToUpperInvariant());
        }
    }

    /// <summary>Whether what a shut door waits for is one of the mission's at this clearance, and not done yet.</summary>
    private bool StillToDo(RunnerStopDef stop) => stop.ShutUntil is string id && Mission.Has(id) && Mission.StateOf(id) != ObjectiveState.Done;

    /// <summary>Whether anything a door of his waits for is still to be done, on whichever side of that door the player is.</summary>
    private bool RunnerLeavesUndone
    {
        get
        {
            RunnerStopDef[] stops = Hunt?.Runner?.Stops ?? [];
            for (int i = 0; i < stops.Length; i++)
            {
                if (stops[i].Shuts && StillToDo(stops[i]))
                {
                    return true;
                }
            }

            return false;
        }
    }

    private void StepRunnerDoors(RunnerDef runner)
    {
        for (int i = 0; i < runner.Stops.Length; i++)
        {
            RunnerStopDef stop = runner.Stops[i];
            if (!_runnerDoorShut![i])
            {
                continue;
            }

            if (Seconds < _runnerDoorDue![i] || StillToDo(stop))
            {
                continue;
            }

            _runnerDoorShut[i] = false;
            OpenDoorAt(stop.Opens!.Value, stop.DoorY);
            if (stop.OpenMessage.Length > 0)
            {
                Messages.Add(stop.OpenMessage);
            }
        }
    }

    /// <summary>Whether a door the runner shut is still held against the player, for a level's tests and its bots.</summary>
    public bool RunnerHoldsADoor => _runnerDoorShut is not null && Array.IndexOf(_runnerDoorShut, true) >= 0;
}
