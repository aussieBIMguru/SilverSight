using System.Numerics;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

/// <summary>What guards can know about the player at one step. The sim fills it in; guards never reach into the player.</summary>
/// <param name="Feet">Where the player's feet are.</param>
/// <param name="Eye">Where the player's eye is.</param>
/// <param name="Height">How tall the player stands now.</param>
/// <param name="Room">The room the player is in.</param>
/// <param name="Speed">How fast the player is moving across the floor.</param>
/// <param name="Crouched">Whether the player is crouched.</param>
/// <param name="Yaw">Which way the player faces.</param>
/// <param name="Aim">The way the player's gun points.</param>
/// <param name="GunUp">Whether the player has a gun up and ready.</param>
/// <param name="Alive">Whether the player is still on their feet.</param>
/// <param name="Leaning">Whether the player is leaning out: only the head is where <paramref name="Eye"/> is.</param>
/// <param name="OpeningCase">Whether the player is in the act of opening something innocent into a gun: whoever sees that is not fooled again.</param>
public readonly record struct PlayerSeen(
    Vector3 Feet, Vector3 Eye, float Height, int Room, float Speed, bool Crouched, float Yaw, Vector3 Aim, bool GunUp, bool Alive = true,
    bool Leaning = false, bool OpeningCase = false);

/// <summary>Something a guard said: text for the bottom of the screen, and a voice for the speaker.</summary>
/// <param name="Guard">Who said it.</param>
/// <param name="Text">The words.</param>
/// <param name="Position">Where he was.</param>
/// <param name="Shout">True for a shout, which carries; false for talk you have to be near to catch.</param>
/// <param name="Story">True for a line of the story (a handover): it is always shown, and stays long enough to read.</param>
public readonly record struct SpokenLine(int Guard, string Text, Vector3 Position, bool Shout, bool Story = false);

/// <summary>
/// The guards: figures that walk, notice and react. This class owns their state and runs them each step, in
/// a fixed order so a run repeats exactly: senses, decisions, then movement. Their bodies, poses and hit
/// zones are the <see cref="Figures"/>'; their paths come from the rooms and portals.
/// </summary>
/// <remarks>
/// Split by concern: movement in <c>Guards.Move.cs</c>; reactions, falls and guns on the floor in
/// <c>Guards.React.cs</c>; eyes in <c>Guards.Sense.cs</c> and ears in <c>Guards.Hear.cs</c>; calm decisions in
/// <c>Guards.Think.cs</c>, the ladder from curious to searching in <c>Guards.Alert.cs</c>, bodies and the alarm
/// in <c>Guards.Alarm.cs</c>, hold-ups in <c>Guards.HoldUp.cs</c>, the fight in <c>Guards.Fight.cs</c>,
/// grenades and the knife in <c>Guards.Arsenal.cs</c>, what they find broken in <c>Guards.Traces.cs</c>, and
/// how they answer fire as a group in <c>Guards.Group.cs</c>.
/// </remarks>
public sealed partial class Guards
{
    private readonly Level _level;
    private readonly LevelState _state;
    private readonly Doors _doors;
    private readonly Figures _figures;
    private readonly SimRandom _random;
    private readonly GuardState[] _guards;
    private readonly int[] _guardOfFigure;
    private readonly BodyCollider _collider = new();
    private readonly RoutePlanner _planner;
    private readonly BodyShape _shape;

    /// <summary>Creates a guard for every figure in the level that is one.</summary>
    public Guards(Level level, LevelState state, Doors doors, Figures figures, SimRandom random, GuardTuning? tuning = null)
    {
        _level = level;
        _state = state;
        _doors = doors;
        _figures = figures;
        _random = random;
        Tuning = tuning ?? GuardTuning.Default;
        _shape = new BodyShape(Figures.BodyRadius, Tuning.Height, Tuning.StepUp) { KeepsOff = true };
        _planner = new RoutePlanner(level, _shape);

        _guardOfFigure = new int[level.Figures.Count];
        Array.Fill(_guardOfFigure, -1);
        List<GuardState> guards = [];
        for (int i = 0; i < level.Figures.Count; i++)
        {
            FigureDef def = level.Figures[i].Def;
            if (def.Guard is null)
            {
                continue;
            }

            _guardOfFigure[i] = guards.Count;
            GuardState guard = Issue(i, def);
            guards.Add(guard);
            if (guard.Wave > 0)
            {
                guard.Mind = GuardMind.Reserve;
                figures.States[i].Absent = def.Guard.Hidden;
            }
        }

        _guards = [.. guards];
        foreach (GuardState guard in _guards)
        {
            if (guard.Def.Asleep)
            {
                Sleep(guard);
            }
            else if (guard.Def.Seated)
            {
                Sit(guard);
            }
        }

        Restrict(level.Def.Mission?.Restricted ?? []);
        _bodyKnown = new bool[level.Figures.Count];
        _looseGuns = new LooseGun[_guards.Length + 4];
        SetUpThinking();
    }

    /// <summary>The numbers guards run on.</summary>
    public GuardTuning Tuning { get; }

    /// <summary>Every guard, in the level's order.</summary>
    public IReadOnlyList<GuardState> All => _guards;

    /// <summary>What guards have said since the view last emptied this list.</summary>
    public List<SpokenLine> Spoken { get; } = [];

    /// <summary>When true nobody senses, decides or walks: they still react to hits. For pictures and tests.</summary>
    public bool Frozen { get; set; }

    /// <summary>The planner guards find their way with.</summary>
    public RoutePlanner Planner => _planner;

    /// <summary>The guard whose body a figure is, or −1 for a posed figure.</summary>
    public int GuardOf(int figure) => figure >= 0 && figure < _guardOfFigure.Length ? _guardOfFigure[figure] : -1;

    /// <summary>The id of the gun a kind of guard carries where the level does not say: the rifle, or an officer's pistol.</summary>
    public static string GunOf(GuardKind kind) => kind == GuardKind.Officer ? "wren9" : "kolt_varga_74";

    /// <summary>The id of the gun a guard was issued.</summary>
    public string GunOf(int guard) => _guards[guard].Gun;

    /// <summary>Advances every guard one step.</summary>
    /// <param name="player">What can be known of the player.</param>
    /// <param name="stepSeconds">Length of the step.</param>
    /// <param name="seconds">Sim time.</param>
    /// <param name="events">Where to report what happens.</param>
    public void Step(in PlayerSeen player, float stepSeconds, double seconds, List<SimEvent> events)
    {
        _now = seconds;
        SampleLightOnPlayer(player, seconds);
        NoteFault(player);
        GiveWayToThoseHeTrusts();
        StepJammed(stepSeconds);
        StepWaves(stepSeconds, events);
        StepGroup(stepSeconds);
        _steps++;
        for (int i = 0; i < _guards.Length; i++)
        {
            GuardState guard = _guards[i];
            FigureState body = _figures.States[guard.Figure];
            _figures.RememberPlace(guard.Figure);
            if (_twins.Length > 0 && TwinOf(i) is TwinState twin)
            {
                // Haoran's twins go by none of what follows (Guards.Twins.cs).
                _twinPlayer = player.Feet;
                if (guard.Posed)
                {
                    // Held for a picture, blade and all.
                    PutTwinSword(twin, drawn: true);
                }
                else
                {
                    StepTwin(twin, player, stepSeconds, events);
                }

                continue;
            }

            if (body.IsDown)
            {
                if (guard.Seated)
                {
                    // He slumps where he sits (his figure's DownClip): between two seats there is no floor to fall on.
                    guard.Seated = false;
                }

                if (guard.Mind != GuardMind.Down)
                {
                    GoDown(i);
                }

                if (guard.Breach != BreachStage.None)
                {
                    FallFromBreach(i, stepSeconds);
                }

                if (guard.Drop != DropStage.None)
                {
                    FallFromDrop(i, stepSeconds, events);
                }

                if (guard.Ride != RideSeat.None)
                {
                    FallFromRide(i, stepSeconds);
                }

                continue;
            }

            if (guard.Posed || guard.Mind == GuardMind.Reserve)
            {
                continue;
            }

            if (guard.Breach != BreachStage.None)
            {
                StepBreach(i, player, stepSeconds, events);
                continue;
            }

            if (guard.Drop != DropStage.None)
            {
                StepDrop(i, player, stepSeconds, events);
                continue;
            }

            if (guard.Ride != RideSeat.None)
            {
                StepRide(i, player, stepSeconds, events);
                continue;
            }

            if (guard.Tailing)
            {
                StepTail(i, player, stepSeconds);
                Move(i, player, guard.WishSpeed, stepSeconds, events);
                continue;
            }

            if (guard.Seated)
            {
                // Sat down he still looks and listens; he does nothing else until something gets him up.
                // What he heard since his last look counts before the look: a noise that made him
                // suspicious used to be calmed away again by the sight of a passenger in the same step.
                bool roused = !StaysSeated(guard);
                if (!roused && !Frozen && !guard.Senseless && !Unsuspecting)
                {
                    Sense(i, player, stepSeconds, seconds);
                }

                if (!roused && StaysSeated(guard))
                {
                    continue;
                }

                StandUp(i);
            }

            guard.MindSeconds += stepSeconds;
            guard.SinceReaction += stepSeconds;
            guard.UnderFireLeft = MathF.Max(0f, guard.UnderFireLeft - stepSeconds);
            guard.UnderFireFor += stepSeconds;
            guard.BlindLeft = MathF.Max(0f, guard.BlindLeft - stepSeconds);
            bool reacting = StepReaction(i, stepSeconds);
            if (!reacting && !Frozen && (guard.Blind || guard.WasBlind))
            {
                StepBlind(i, stepSeconds, events);
            }
            else if (!reacting && !Frozen && (guard.Lost || InSmoke(i)))
            {
                StepLost(i, stepSeconds);
            }
            else if (!reacting && !Frozen && StepFlee(i, stepSeconds))
            {
                // Running from a grenade: nothing else gets a thought until he is clear or out of time.
            }
            else if (!reacting && !Frozen && StepsAside(i))
            {
                // A train is due and he is on its line: out of the way first (Guards.Trains.cs).
            }
            else if (!reacting && !Frozen && guard.LeavesFor is not null)
            {
                // Off out of the level, and minding nothing else (Guards.Leave.cs).
                StepLeaving(i, stepSeconds);
            }
            else if (!reacting && !Frozen && guard.Truce)
            {
                // Somebody worse than the player has come (Guards.Truce.cs).
                StepTruce(i);
            }
            else if (!reacting && !Frozen && guard.TurnedOnHostage)
            {
                // He has turned on his hostage and is counting (BRIEF §9): he stands, faces them, and does
                // nothing else until the count ends or someone stops him. This is the player's window.
                Halt(i);
                Face(i, guard.HostageAt);
                _figures.SetArms(guard.Figure, GuardClips.AimArms);
            }
            else if (!reacting && !Frozen && i == _duellist)
            {
                // The mission's one hard man has a way of fighting of his own (Guards.Duel.cs).
                StepDuellist(i, player, stepSeconds, seconds, events);
            }
            else if (!reacting && !Frozen)
            {
                // A dummy walks his route and reacts to hits, but sees and hears nothing.
                if (!guard.Senseless && !Unsuspecting)
                {
                    Sense(i, player, stepSeconds, seconds);
                }

                // Told of an ally and with no sight of the player, he holds on the ally (Guards.Allies.cs).
                if (!HoldsOnAlly(i))
                {
                    Think(i, player, stepSeconds, seconds, events);
                }
            }

            // No walking while a reaction plays, or while he is down on one knee.
            Move(i, player, reacting || Frozen || guard.KneeLeft > 0f || WaitsForTrain(i) ? 0f : guard.WishSpeed, stepSeconds, events);
        }
    }

    /// <summary>Sends a guard walking to a place. Returns false if there is no way there.</summary>
    /// <param name="guard">Which guard.</param>
    /// <param name="point">Where to go.</param>
    /// <param name="speed">How fast, in metres per second.</param>
    public bool GoTo(int guard, Vector3 point, float speed)
    {
        GuardState state = _guards[guard];
        FigureState body = _figures.States[state.Figure];
        int room = _level.FindRoom(point + Vector3.UnitY * 0.5f, body.Room);
        if (room < 0 || !_planner.Plan(body.Position, body.Room, point, room, state.Path))
        {
            state.Path.Clear();
            state.WishSpeed = 0f;
            return false;
        }

        state.Destination = point;
        state.DestinationRoom = room;
        state.WishSpeed = speed;
        state.Facing = false;
        state.Stance = null;
        return true;
    }

    /// <summary>Stops a guard where he stands.</summary>
    public void Halt(int guard)
    {
        _guards[guard].Path.Clear();
        _guards[guard].WishSpeed = 0f;
    }

    /// <summary>Turns a guard to face a point, whether standing or walking.</summary>
    public void Face(int guard, Vector3 point)
    {
        GuardState state = _guards[guard];
        Vector3 to = point - _figures.States[state.Figure].Position;
        if (to.X * to.X + to.Z * to.Z > 1e-4f)
        {
            state.FaceYaw = MathF.Atan2(-to.X, -to.Z);
            state.Facing = true;
        }
    }

    /// <summary>A guard's body.</summary>
    public FigureState BodyOf(int guard) => _figures.States[_guards[guard].Figure];

    /// <summary>Anybody's body, guard or not, by figure.</summary>
    internal FigureState FigureAt(int figure) => _figures.States[figure];

    /// <summary>Where a guard's eyes are.</summary>
    public Vector3 EyeOf(int guard) => _figures.States[_guards[guard].Figure].Position + Vector3.UnitY * Tuning.EyeHeight;

    /// <summary>A guard goes down for good: he stops, drops what he was doing, and never thinks again.</summary>
    private void GoDown(int guard)
    {
        GuardState state = _guards[guard];
        state.Mind = GuardMind.Down;
        state.MindSeconds = 0f;
        state.Path.Clear();
        state.WishSpeed = 0f;
        state.Speed = 0f;
        state.Notice = 0f;
        state.SeesPlayer = false;
        state.ReactionLeft = 0f;
        state.FleeLeft = state.BlindLeft = 0f;
        state.Lost = false;

        // He is no longer one of the few out looking into a noise: the next shot needs someone free to answer it.
        if (state.Responding)
        {
            state.Responding = false;
            NoteResponderDown();
        }

        state.ClosingIn = false;
        StopFiring(state);
        _figures.SetArms(state.Figure, null);
        EndChat(guard);
        if (state.Def.Kind == GuardKind.Officer)
        {
            NoteOfficerDown();
        }
    }
}
