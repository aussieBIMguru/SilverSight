using System.Numerics;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

/// <summary>What someone who isn't a guard is doing (BRIEF §9).</summary>
public enum PersonState
{
    /// <summary>A civilian going about their business.</summary>
    Calm,
    /// <summary>Down and covering their head: frightened by a gun or a shot.</summary>
    Cowering,
    /// <summary>A hostage where they are kept, until freed.</summary>
    Held,
    /// <summary>A freed hostage keeping a few paces behind the player.</summary>
    Following,
    /// <summary>A freed hostage making for the way out alone.</summary>
    Leaving,
    /// <summary>A hostage who has reached the way out.</summary>
    Safe,
    /// <summary>Dead.</summary>
    Dead,
    /// <summary>A fighter on the player's side (<c>People.Allies.cs</c>).</summary>
    Ally,
    /// <summary>Going where the sim has told them to, or standing there (<c>People.Told.cs</c>).</summary>
    Told,
}

/// <summary>One civilian or hostage.</summary>
public sealed class Person
{
    internal Person(int figure, FigureDef def, int captor)
    {
        Figure = figure;
        Def = def;
        Captor = captor;
        Unafraid = def.Steady;
        State = def.Role == FigureRole.Hostage ? PersonState.Held : def.Role == FigureRole.Ally ? PersonState.Ally : PersonState.Calm;
    }

    /// <summary>What they do on their feet with nowhere to go, if not simply stand there.</summary>
    internal PoseClip? Standing { get; set; }

    /// <summary>Which figure they are.</summary>
    public int Figure { get; }

    /// <summary>Their definition in the level.</summary>
    public FigureDef Def { get; }

    /// <summary>The guard holding them, as an index into the guards; −1 for none.</summary>
    public int Captor { get; }

    /// <summary>What they are doing.</summary>
    public PersonState State { get; internal set; }

    /// <summary>Seconds left before their captor shoots; 0 when no warning is running.</summary>
    public float WarningLeft { get; internal set; }

    /// <summary>How far through being freed they are, 0 to 1.</summary>
    public float FreeProgress { get; internal set; }

    /// <summary>What they were doing before they took fright, to go back to.</summary>
    internal PersonState Before;
    internal float FrightLeft;
    internal bool Unafraid;
    internal bool Awake;
    internal float Rising, LayYaw, StandsYaw;
    internal Vector3 LayAt, StandsAt;
    internal PadDef[] RunsTo = [];
    internal int Leg;
    internal float Speed;
    internal float ReplanIn;
    internal bool Warned;
    internal bool Threatened;
    internal float AwayFor;
    internal bool Fleeing;
    internal int RoundAt;
    internal float RoundWait;
    internal float SafeSeconds;
    internal float TalkWait;
    internal float NearSeconds;
    internal int LastLine = -1;

    // Where the sim has told them to go, or face (People.Told.cs).
    internal Vector3 ToldTo, ToldFacing;
    internal int ToldRoom = -1;
    internal float ToldSpeed;

    // An ally's orders (People.Allies.cs): where to go, and what to keep a gun on until when.
    internal Vector3 AllyGoal;
    internal int AllyGoalRoom = -1;
    internal Vector3 AllyAim;
    internal double AllyAimUntil;

    // How fast an ally goes there, and which way they face once they have, if it matters.
    internal float AllySpeed = People.RunSpeed;
    internal float? AllyFacing;

    // True while a scene moves them (GameSim.Ramp.cs), and they go nowhere of themselves.
    internal bool Led;
    internal readonly RoutePath Path = new();
}

/// <summary>
/// Civilians and hostages (BRIEF §9): everyone in a level who is neither a guard nor a practice target.
/// Hostages are held until freed by holding Use, then follow or make for the way out, drop when shooting
/// starts, and are safe when they get there. A captor who has seen the player, with the player in the
/// hostage's room, turns on his hostage and counts: a clock, never a coin toss. Civilians cower at a drawn gun or a shot.
/// </summary>
/// <remarks>How they walk is in <c>People.Walk.cs</c>; those with names who go up by themselves, in <c>People.Held.cs</c>.</remarks>
public sealed partial class People
{
    /// <summary>Seconds of holding Use to free a hostage.</summary>
    public const float FreeSeconds = 1.5f;

    /// <summary>How near a hostage must be to be freed, in metres, and how squarely faced (cosine).</summary>
    public const float FreeReach = 1.8f;

    /// <inheritdoc cref="FreeReach"/>
    public const float FreeConeCosine = 0.7f;

    /// <summary>Seconds a captor counts before he shoots, on the easiest difficulty and on the others.</summary>
    public const float WarningSecondsEasy = 6f;

    /// <inheritdoc cref="WarningSecondsEasy"/>
    public const float WarningSeconds = 4f;

    /// <summary>A follower stops this close behind the player, and runs to catch up beyond the second distance. Metres.</summary>
    public const float FollowGap = 2.2f;

    /// <inheritdoc cref="FollowGap"/>
    public const float CatchUpGap = 6f;

    /// <summary>How fast they walk and run, in metres per second.</summary>
    public const float WalkSpeed = 2.4f;

    /// <inheritdoc cref="WalkSpeed"/>
    public const float RunSpeed = 4.4f;

    /// <summary>A shot within this many metres frightens them; so does a drawn gun pointed their way within the second.</summary>
    public const float ShotFrightMetres = 14f;

    /// <inheritdoc cref="ShotFrightMetres"/>
    public const float GunFrightMetres = 8f;

    /// <summary>Seconds after reaching safety before a hostage is gone from the level.</summary>
    public const float GoneAfterSeconds = 4f;

    /// <summary>Seconds of quiet before someone frightened gets up again.</summary>
    public const float FrightSeconds = 3.5f;

    /// <summary>What a captor shouts when he turns on his hostage. A list, like the guards' other lines, so it gets a voice clip.</summary>
    public static readonly string[] HostageThreat = ["Back off or the hostage dies!"];

    private static readonly PoseClip Idle = Poses.Find("idle");
    private static readonly PoseClip Held = Poses.Find("held");
    private static readonly PoseClip Cower = Poses.Find("cower");

    /// <summary>How far forward of a seat someone who gets up out of it stands, in metres: on the floor in front, not in the seat.</summary>
    public const float OffSeatMetres = 0.75f;

    /// <summary>How someone with nothing to fear holds themselves: standing, or sat down if the level sat them.</summary>
    private static PoseClip RestOf(Person person) => person.Awake ? Cower : person.Def.Clip is "sit" or "asleep" or "surrender" ? Poses.Find(person.Def.Clip) : Idle;

    private readonly Level _level;
    private readonly LevelState _state;
    private readonly Doors _doors;
    private readonly Figures _figures;
    private readonly Guards _guards;
    private readonly Person[] _people;
    private readonly int[] _personOfFigure;
    private readonly float _warningSeconds;
    private readonly int[] _exitRooms;
    private bool _doneUntilReleased;

    /// <summary>Finds everyone in the level who is a civilian or a hostage.</summary>
    /// <param name="level">The level.</param>
    /// <param name="state">Doors and lamps.</param>
    /// <param name="doors">The door mover, for those who walk.</param>
    /// <param name="figures">Their bodies.</param>
    /// <param name="guards">The guards, some of whom are captors.</param>
    /// <param name="difficulty">The difficulty: it sets how long a captor counts.</param>
    /// <param name="exitRooms">The rooms a hostage is safe in: the mission's way out.</param>
    /// <param name="talkSeed">Seeds which line of small talk is said.</param>
    public People(Level level, LevelState state, Doors doors, Figures figures, Guards guards, Difficulty difficulty, IReadOnlyList<int> exitRooms, uint talkSeed = 1u)
    {
        _level = level;
        _state = state;
        _doors = doors;
        _figures = figures;
        _guards = guards;
        _exitRooms = [.. exitRooms];
        _warningSeconds = Mission.RankOf(difficulty.Name) == 0 ? WarningSecondsEasy : WarningSeconds;
        _shape = new BodyShape(Figures.BodyRadius, guards.Tuning.Height, guards.Tuning.StepUp) { KeepsOff = true };
        _planner = new RoutePlanner(level, _shape);
        _personOfFigure = new int[level.Figures.Count];
        Array.Fill(_personOfFigure, -1);

        List<Person> people = [];
        for (int i = 0; i < level.Figures.Count; i++)
        {
            FigureDef def = level.Figures[i].Def;
            if (def.Role == FigureRole.None || def.Guard is not null)
            {
                continue;
            }

            int captor = -1;
            for (int g = 0; g < guards.All.Count && def.Captor is not null; g++)
            {
                captor = guards.All[g].Id == def.Captor ? g : captor;
            }

            _personOfFigure[i] = people.Count;
            Person person = new(i, def, captor);
            people.Add(person);
            figures.Play(i, person.State == PersonState.Held ? Held : RestOf(person), 0f);

            // Struck where they sit or lie, they stay there: slumped in the seat, or as they lay. Between
            // two seats there is no floor a body's length long to fall on.
            figures.States[i].DownClip = def.Clip == "sit" ? Poses.Find("sit_slump") : def.Clip == "asleep" ? Poses.Find("asleep") : null;
            figures.States[i].Wears = def.Held?.UntilFreedWears;
            Hostages += def.Role == FigureRole.Hostage ? 1 : 0;
            if (def.Role == FigureRole.Ally)
            {
                // Nowhere until they are brought in (People.Allies.cs).
                figures.States[i].Absent = true;
            }
        }

        _people = [.. people];
        SetUpSmallTalk(talkSeed);
    }

    /// <summary>Everyone, in the level's order.</summary>
    public IReadOnlyList<Person> All => _people;

    /// <summary>What Use would do to the hostage in front of the player; empty if there is none in reach.</summary>
    public UsePrompt Prompt { get; private set; } = UsePrompt.None;

    /// <summary>How many hostages the level has, how many are safe, and how many are dead.</summary>
    public int Hostages { get; }

    /// <summary>
    /// True while the way to safety is not open yet (<see cref="World.MissionDef.SafeAfter"/>): a freed
    /// hostage who would make for it stays where they are. Set by the sim.
    /// </summary>
    public bool WayOutShut { get; set; }

    /// <inheritdoc cref="Hostages"/>
    public int HostagesSafe { get; private set; }

    /// <inheritdoc cref="Hostages"/>
    public int HostagesDead { get; private set; }

    /// <summary>The person a figure is, or null if it is a guard or a practice target.</summary>
    public Person? PersonOf(int figure) => _personOfFigure[figure] >= 0 ? _people[_personOfFigure[figure]] : null;

    /// <summary>How many shots and blasts there have been, anybody's.</summary>
    public int ShotsHeard { get; private set; }

    /// <summary>A shot or a blast went off: anyone near enough takes fright.</summary>
    public void OnGunshot(Vector3 at)
    {
        _talkOver = true;
        ShotsHeard++;
        _shotAt = at;
        float near = Crowd?.FrightMetres ?? ShotFrightMetres;
        for (int i = 0; i < _people.Length; i++)
        {
            Person person = _people[i];
            if (Vector3.DistanceSquared(at, _figures.States[person.Figure].Position) < near * near)
            {
                Frighten(person);
            }
        }
    }

    /// <summary>One step of everyone. Returns true if holding Use was spent on freeing a hostage.</summary>
    /// <param name="player">Where the player is and what they hold.</param>
    /// <param name="useHeld">Whether Use is held.</param>
    /// <param name="stepSeconds">Length of the step.</param>
    /// <param name="seconds">Sim time.</param>
    /// <param name="tick">The sim's step count, for saying whose doing a death was.</param>
    /// <param name="mission">The mission, which is told when a captor shoots.</param>
    /// <param name="events">Where to report what happens.</param>
    /// <param name="messages">Lines for the HUD.</param>
    public bool Step(in PlayerSeen player, bool useHeld, float stepSeconds, double seconds, long tick, Mission mission, List<SimEvent> events, List<string> messages)
    {
        _doneUntilReleased &= useHeld;
        Prompt = UsePrompt.None;
        bool tookUse = false;
        Person? inReach = Nearest(player);
        StepSmallTalk(player, stepSeconds);
        for (int i = 0; i < _people.Length; i++)
        {
            Person person = _people[i];
            FigureState body = _figures.States[person.Figure];
            _figures.RememberPlace(person.Figure);
            if (person.State == PersonState.Dead)
            {
                continue;
            }

            if (!body.IsAlive)
            {
                HostagesDead += person.Def.Role == FigureRole.Hostage ? 1 : 0;
                if (person.Def.Held is { Name.Length: > 0 } lost)
                {
                    messages.Add($"{lost.Name} IS DEAD");
                }

                EndWarning(person);
                person.State = PersonState.Dead;
                body.GivesWay = false;
                continue;
            }

            if (body.KnockedOut)
            {
                EndWarning(person);
                continue;
            }

            if (LeftToIt(person, body, player, stepSeconds))
            {
                // They have had the time to get there, and nobody is there to see that they had not.
                person.State = PersonState.Safe;
                person.Path.Clear();
                body.Absent = true;
                CountOneSafe(person, messages);
                continue;
            }

            switch (person.State)
            {
                case PersonState.Held:
                    StepCaptor(person, body, player, stepSeconds, seconds, tick, mission, events, messages);
                    if (person == inReach && body.IsAlive)
                    {
                        tookUse |= StepFreeing(person, body, useHeld, stepSeconds, messages);
                    }
                    else
                    {
                        person.FreeProgress = 0f;
                    }

                    break;

                case PersonState.Calm:
                    // A civilian who can see a gun pointed their way doesn't wait for it to go off.
                    if (player.OpeningCase && player.Alive && SeesCase(player, body))
                    {
                        _guards.BreakCover();
                        Frighten(person);
                    }
                    else if (player.GunUp && player.Alive && Crowd is null && SeesGun(player, body))
                    {
                        Frighten(person);
                    }
                    else if (person.Def.Round.Length > 1)
                    {
                        Stroll(person, body, stepSeconds, events);
                    }

                    break;

                case PersonState.Cowering when person.Fleeing:
                    if (StepRising(person, body, stepSeconds))
                    {
                        break;
                    }

                    // Running for somewhere safer. Once there, down on the floor like anyone else.
                    Walk(person, body, Crowd?.RunSpeed ?? FleeSpeed, stepSeconds, events);
                    if (person.Path.Done && !NextLeg(person, body))
                    {
                        person.Fleeing = false;
                        if (Crowd is not null || person.Awake)
                        {
                            person.State = PersonState.Safe;
                            break;
                        }

                        _figures.Play(person.Figure, Cower, 0.2f);
                    }

                    break;

                case PersonState.Cowering:
                    person.FrightLeft -= stepSeconds;
                    bool calmed = person == inReach && useHeld && !_doneUntilReleased;
                    if (calmed)
                    {
                        tookUse = _doneUntilReleased = true;
                    }
                    else if (person == inReach && person.Before is PersonState.Following or PersonState.Leaving)
                    {
                        Prompt = new UsePrompt("CALM THEM", 0f, true);
                    }

                    if (person.FrightLeft <= 0f && Crowd is not null && person.Before == PersonState.Calm)
                    {
                        // Up and away; with nowhere to go they stay down.
                        person.Fleeing = PlanWayOff(person);
                        person.FrightLeft = Crowd.CrouchSeconds;
                        break;
                    }

                    if (person.FrightLeft <= 0f || calmed)
                    {
                        person.State = person.Before;
                        _figures.Play(person.Figure, person.Before == PersonState.Calm ? RestOf(person) : Idle, 0.3f);
                    }

                    break;

                case PersonState.Following:
                    Follow(person, body, player, stepSeconds, events);
                    ArriveIfSafe(person, body, messages);
                    break;

                case PersonState.Leaving:
                    if (WayOutShut || WaitsForClear(person))
                    {
                        // Nowhere to go yet: they stay where they were freed.
                        person.Path.Clear();
                        Walk(person, body, 0f, stepSeconds, events);
                        break;
                    }

                    Leave(person, body, stepSeconds, events);
                    ArriveIfSafe(person, body, messages);
                    break;

                case PersonState.Told:
                    StepTold(person, body, stepSeconds, events);
                    break;

                case PersonState.Ally:
                    StepAlly(person, body, stepSeconds, seconds, events);
                    break;

                case PersonState.Safe:
                    // The last few paces, clear of the way in; then they stand a moment, and are gone:
                    // lifted off, as far as the mission is concerned, while you go on.
                    Walk(person, body, person.Path.Done ? 0f : WalkSpeed, stepSeconds, events);
                    person.SafeSeconds += stepSeconds;
                    if (person.Def.Held is { Stays: true })
                    {
                        break;
                    }

                    if (Crowd is CrowdDef crowd && person.Def.Role == FigureRole.Civilian ? GoneFromTheStreet(person, body, crowd, player) : person.SafeSeconds >= GoneAfterSeconds)
                    {
                        body.Absent = true;
                    }

                    break;
            }
        }

        return tookUse;
    }

    /// <summary>How many of some hostages are safe, and how many dead. With no figures named, all of them.</summary>
    /// <param name="figures">Figure indices, or empty for every hostage.</param>
    /// <param name="dead">Receives how many are dead.</param>
    /// <param name="of">Receives how many were meant.</param>
    public int CountSafe(ReadOnlySpan<int> figures, out int dead, out int of)
    {
        int safe = 0;
        dead = of = 0;
        for (int i = 0; i < _people.Length; i++)
        {
            Person person = _people[i];
            if (person.Def.Role != FigureRole.Hostage || (figures.Length > 0 && !figures.Contains(person.Figure)))
            {
                continue;
            }

            of++;
            safe += person.State == PersonState.Safe ? 1 : 0;
            dead += person.State == PersonState.Dead || !_figures.States[person.Figure].IsAlive ? 1 : 0;
        }

        return safe;
    }

    /// <summary>The hostage or frightened follower the player is facing and near enough to reach, if any.</summary>
    private Person? Nearest(in PlayerSeen player)
    {
        Person? nearest = null;
        float best = FreeReach * FreeReach;
        Vector2 facing = new(-MathF.Sin(player.Yaw), -MathF.Cos(player.Yaw));
        for (int i = 0; i < _people.Length; i++)
        {
            Person person = _people[i];
            FigureState body = _figures.States[person.Figure];
            if (person.State is not (PersonState.Held or PersonState.Cowering) || body.IsDown)
            {
                continue;
            }

            Vector2 to = new(body.Position.X - player.Feet.X, body.Position.Z - player.Feet.Z);
            float distanceSquared = to.LengthSquared();
            bool faced = distanceSquared < 0.25f || Vector2.Dot(to / MathF.Sqrt(distanceSquared), facing) > FreeConeCosine;
            if (distanceSquared < best && faced && MathF.Abs(body.Position.Y - player.Feet.Y) < 1.2f)
            {
                best = distanceSquared;
                nearest = person;
            }
        }

        return nearest;
    }

    /// <summary>Holding Use on a held hostage unties them. One hold frees one.</summary>
    private bool StepFreeing(Person person, FigureState body, bool useHeld, float stepSeconds, List<string> messages)
    {
        if (!useHeld || _doneUntilReleased)
        {
            person.FreeProgress = 0f;
            Prompt = new UsePrompt("FREE HOSTAGE", 0f, true);
            return false;
        }

        person.FreeProgress += stepSeconds / FreeSeconds;
        Prompt = new UsePrompt("FREEING", MathF.Min(1f, person.FreeProgress), true);
        if (person.FreeProgress < 1f)
        {
            return true;
        }

        // Free: on their feet, and from now on nobody walks into them.
        person.FreeProgress = 0f;
        _doneUntilReleased = true;
        EndWarning(person);
        bool wayOut = _exitRooms.Length > 0;
        person.State = person.Def.Held is { Stays: true } ? PersonState.Safe : person.Def.Follows || !wayOut ? PersonState.Following : PersonState.Leaving;
        body.GivesWay = true;
        body.Wears = null;
        _figures.Play(person.Figure, Idle, 0.4f);
        if (person.State == PersonState.Safe)
        {
            CountOneSafe(person, messages);
        }
        else
        {
            messages.Add(FreedMessage(person));
        }

        if (person.Def.Held is { Says.Length: > 0 } speaks)
        {
            _guards.Spoken.Add(new SpokenLine(SpeakerOf(person.Figure), speaks.Says, body.Position + Vector3.UnitY * MouthHeight, Shout: false, Story: true));
        }

        return true;
    }

    /// <summary>
    /// The captor's clock. It starts only when the player comes into the hostage's room with the captor
    /// there and warned: he has seen the player for certain, or the alarm rings. Then he shouts, turns on
    /// the hostage, and counts. If he is still on his feet and hasn't surrendered when the count ends, he shoots.
    /// </summary>
    /// <remarks>
    /// An alarm somewhere else on the level kills nobody (Gavin, 23 Dec 2026): the count is a moment in
    /// the room, with a chance to stop it, and never something that happens out of sight.
    /// </remarks>
    private void StepCaptor(
        Person person, FigureState body, in PlayerSeen player, float stepSeconds, double seconds, long tick, Mission mission, List<SimEvent> events,
        List<string> messages)
    {
        if (person.Captor < 0)
        {
            return;
        }

        GuardState captor = _guards.All[person.Captor];
        FigureState his = _figures.States[captor.Figure];
        if (his.IsDown || captor.Mind is GuardMind.HandsUp or GuardMind.Down)
        {
            EndWarning(person);
            return;
        }

        // Reeling from a bullet in the head he neither turns on them nor goes on counting (R39).
        // Nor while a flash has blinded him or smoke has him lost (R40).
        if (captor.Staggered || captor.Blind || captor.Lost)
        {
            return;
        }

        if (person.WarningLeft <= 0f)
        {
            // Only once: a captor who has shouted and been stopped doesn't start again.
            bool inTheRoom = player.Alive && player.Room == body.Room && his.Room == body.Room;
            if (!person.Warned && inTheRoom && (captor.HasSpotted || _guards.AlarmOn))
            {
                WarnedForAll(person.Captor);
                person.Threatened = true;
                person.WarningLeft = _warningSeconds;
                captor.TurnedOnHostage = true;
                captor.HostageAt = body.Position;
                _guards.Spoken.Add(new SpokenLine(person.Captor, HostageThreat[0], his.Position, Shout: true));
                messages.Add(person.Def.Held is { Name.Length: > 0 } held ? $"{held.Name} IS IN DANGER" : "A HOSTAGE IS IN DANGER");
            }

            return;
        }

        person.WarningLeft -= stepSeconds;
        if (person.WarningLeft > 0f)
        {
            return;
        }

        // Time is up. It is his doing, not the player's, and is counted so.
        EndWarning(person);
        mission.NoteGuardHit(person.Figure, tick);
        events.Add(new SimEvent(SimEventKind.GuardFired, person.Captor, _guards.MuzzleOf(person.Captor), 60f, Vector3.Normalize(body.Position + Vector3.UnitY - _guards.MuzzleOf(person.Captor))));
        _figures.Hurt(person.Figure, 1000f, seconds, events);
        if (person.Def.Held is not { Name.Length: > 0 })
        {
            // Someone with a name is said to be dead by it, whoever's doing it was (Step, above).
            messages.Add("A HOSTAGE HAS BEEN KILLED");
        }
    }

    private void EndWarning(Person person)
    {
        person.WarningLeft = 0f;
        if (person.Threatened)
        {
            // Only the one he turned on lets him off: he may hold others too.
            person.Threatened = false;
            _guards.All[person.Captor].TurnedOnHostage = false;
        }
    }

    /// <summary>Frightens everyone who can be, and keeps them so for a long time: for a picture of how they cower.</summary>
    public void FrightenAllForPicture()
    {
        foreach (Person person in _people)
        {
            Frighten(person);
            person.FrightLeft = 3600f;
        }
    }

    /// <summary>Drops someone to the floor with their hands over their head. A held hostage is already as low as they can get.</summary>
    private void Frighten(Person person)
    {
        if (person.Unafraid || person.State is PersonState.Held or PersonState.Safe or PersonState.Dead or PersonState.Ally or PersonState.Told || _figures.States[person.Figure].IsDown)
        {
            return;
        }

        if (person.State != PersonState.Cowering)
        {
            // A fright ends the evening's small talk, for everyone.
            _talkOver = true;
            person.Before = person.State;
            person.State = PersonState.Cowering;
            person.Path.Clear();
            person.Speed = 0f;
            // Sat down they cower where they sit; in bed they lie still. Neither gets up and runs.
            bool sat = person.Def.Clip == "sit", inBed = person.Def.Clip == "asleep";
            person.Fleeing = !sat && !inBed && person.Before == PersonState.Calm && (Crowd is CrowdDef crowd ? !DropsFirst(crowd, person) && PlanWayOff(person) : PlanFlight(person));
            if (!person.Fleeing)
            {
                _figures.Play(person.Figure, sat ? Poses.Find("sit_cower") : inBed ? Poses.Find("asleep") : Cower, 0.2f);
            }
        }

        person.FrightLeft = Crowd is CrowdDef running ? (person.FrightLeft > 0f ? person.FrightLeft : running.CrouchSeconds) : FrightSeconds;
    }

    /// <summary>Whether a civilian can see the player's gun: near, in front of them or not, and with a clear line to it.</summary>
    private bool SeesGun(in PlayerSeen player, FigureState body)
    {
        Vector3 eyes = body.Position + Vector3.UnitY * 1.6f;
        Vector3 to = eyes - player.Eye;
        float distance = to.Length();
        return distance < GunFrightMetres && distance > 1e-3f && Vector3.Dot(to / distance, player.Aim) > 0.6f
            && _level.HasClearSight(_state, player.Eye, eyes, player.Room);
    }

    /// <summary>How far off someone notices a suitcase being opened into a gun, in metres. A first guess.</summary>
    public const float CaseSeenMetres = 14f;

    /// <summary>Whether someone going about their business can see the player's suitcase come open: in front of them, near enough, and nothing in the way.</summary>
    private bool SeesCase(in PlayerSeen player, FigureState body)
    {
        Vector3 eyes = body.Position + Vector3.UnitY * 1.6f, chest = player.Feet + Vector3.UnitY * (player.Height * 0.6f);
        Vector3 to = chest - eyes;
        return to.Length() < CaseSeenMetres && to.X * -MathF.Sin(body.Yaw) + to.Z * -MathF.Cos(body.Yaw) > 0f
            && _level.HasClearSight(_state, eyes, chest, body.Room);
    }

    /// <summary>
    /// A flash has gone off in someone's face, or a stun grenade near someone the player is here for: they
    /// drop where they are and stay there until it passes. An ally of the player's is made of sterner stuff.
    /// </summary>
    public void Daze(int figure, float seconds)
    {
        if (PersonOf(figure) is not Person person)
        {
            return;
        }

        Frighten(person);
        if (person.State != PersonState.Cowering)
        {
            return;
        }

        if (person.Fleeing)
        {
            // Nobody runs who can't see where to.
            person.Fleeing = false;
            person.Path.Clear();
            person.Speed = 0f;
            _figures.Play(person.Figure, Cower, 0.2f);
        }

        person.FrightLeft = MathF.Max(person.FrightLeft, seconds);
    }

    /// <summary>A hostage who has reached the way out is safe: they stay there, and nothing more can happen to them in the count.</summary>
    private void ArriveIfSafe(Person person, FigureState body, List<string> messages)
    {
        if (Array.IndexOf(_exitRooms, body.Room) < 0)
        {
            return;
        }

        // Safe, and they walk on into the middle of the place: someone who stopped in the way in would
        // keep the next one out.
        person.State = PersonState.Safe;
        Room exit = _level.Rooms[body.Room];
        Vector3 middle = new(exit.Centre.X, exit.FloorAt(exit.Centre), exit.Centre.Y);
        if (!_planner.Plan(body.Position, body.Room, middle, body.Room, person.Path))
        {
            person.Path.Clear();
        }

        if (person.Def.Role != FigureRole.Hostage)
        {
            // Someone who left by themselves (People.Go.cs): not a hostage, and not counted as one.
            return;
        }

        CountOneSafe(person, messages);
    }
}
