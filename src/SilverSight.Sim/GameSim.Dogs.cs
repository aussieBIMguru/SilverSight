using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

/// <summary>What a dog is about.</summary>
public enum DogMood
{
    /// <summary>Walking beside its handler, nose down.</summary>
    AtHeel,
    /// <summary>On the player's trail, pulling its handler along.</summary>
    Tracking,
    /// <summary>Busy with a biscuit.</summary>
    Eating,
    /// <summary>Its handler is down: it is off, and will not be back.</summary>
    Leaving,
}

/// <summary>What changes about one dog. There is no health here on purpose: nothing hurts one.</summary>
public sealed class DogState
{
    /// <summary>Where its feet are.</summary>
    public Vector3 Position { get; internal set; }

    /// <summary>Which way it faces, in radians; 0 faces -Z.</summary>
    public float Yaw { get; internal set; }

    /// <summary>How fast it is going, in metres a second.</summary>
    public float Speed { get; internal set; }

    /// <summary>What it is about.</summary>
    public DogMood Mood { get; internal set; }

    /// <summary>Seconds it has been about it.</summary>
    public float MoodSeconds { get; internal set; }

    /// <summary>The guard who has its lead, by his place in <see cref="Guards.All"/>; -1 for a dog that is not here, or has gone.</summary>
    public int Handler { get; internal set; }

    /// <summary>The next footprint it is making for, and the unbroken stretch of trail that one belongs to.</summary>
    internal long Next, Leg;

    /// <summary>Footprints older than this one are nothing to it: it has lost that trail.</summary>
    internal long Forgets;

    internal float VoiceIn, PullIn;
    internal int Called;
    internal Vector3 Biscuit, Bolts;

    /// <summary>Seconds it has been further from its handler than its lead allows.</summary>
    internal float LeftBehind;

    internal readonly BodyCollider Solid = new();

    /// <summary>Where its handler has lately walked, half a metre apart: the way round whatever has come between them.</summary>
    internal readonly Vector3[] Steps = new Vector3[16];
    internal long StepCount;
}

// Dogs that track (DogDef; MANSION, R49), and the biscuit that stops one. The player leaves footprints on ground that holds
// a scent; a dog that comes on them follows them in the order they were laid. Water, or a biscuit, ends it. A dog is not a
// figure: no round, blast or blow ever asks where one is, except the trigger, which will not work on it.
public sealed partial class GameSim
{
    /// <summary>Metres between the footprints the player leaves, and how many seconds one can be smelt for. First guesses.</summary>
    public const float ScentEveryMetres = 1f, ScentSeconds = 60f;

    /// <summary>How near a footprint must be for a dog to come on it, in metres.</summary>
    public const float SniffMetres = 6f;

    /// <summary>How long the lead is, and how fast a dog on a trail pulls its handler: quicker than a crouch, slower than a walk.</summary>
    public const float LeadMetres = 2f, TrackSpeed = 2.8f;

    /// <summary>How fast a dog can go to keep its place on the lead, in metres a second.</summary>
    public const float DogSpeed = 5.5f;

    /// <summary>Seconds between barks on a trail, and how near the player a bark sends somebody to look.</summary>
    public const float BarkEverySeconds = 4f, BarkBringsWithin = 22f;

    /// <summary>How far a dog with nobody holding it runs before it is gone, in metres, and the most seconds it takes about it.</summary>
    public const float BoltMetres = 30f, BoltSeconds = 9f;

    /// <summary>The most men one chase brings by barking.</summary>
    public const int BarkBringsMost = 3;

    /// <summary>How far off a dog smells a biscuit, in metres, and how many seconds one lasts it.</summary>
    public const float BiscuitMetres = 9f, BiscuitSeconds = 12f;

    /// <summary>How near the line of aim a dog must be for the trigger not to work, in metres.</summary>
    public const float DogClearMetres = 0.7f;

    /// <summary>Seconds a dog is shut off from its handler by a hedge before it goes through it.</summary>
    private const float SlipsThroughAfter = 1.5f;

    private static readonly BodyShape DogShape = new(0.28f, 0.65f, 0.4f);

    private const int ScentKept = 96;
    private const float ReachesPrint = 1.8f, PullEverySeconds = 0.5f, DogMiddle = 0.45f;

    private readonly record struct Footprint(Vector3 Position, int Room, double Laid, long Leg);

    private readonly Footprint[] _scent = new Footprint[ScentKept];
    private long _scentCount, _scentLeg;
    private bool _onScentGround;
    private bool[]? _scentRooms;
    private DogState[] _dogs = [];
    private float _dogRefusedIn;

    /// <summary>Every dog, in the level's order. Empty until the first step.</summary>
    public IReadOnlyList<DogState> Dogs => _dogs;

    private void StepDogs(float stepSeconds)
    {
        IReadOnlyList<DogDef> defs = Level.Def.Dogs;
        if (defs.Count == 0)
        {
            return;
        }

        if (_scentRooms is null)
        {
            SetUpDogs(defs);
        }

        _dogRefusedIn -= stepSeconds;
        LayScent();
        for (int i = 0; i < _dogs.Length && !Guards.Frozen; i++)
        {
            DogState dog = _dogs[i];
            if (dog.Handler >= 0)
            {
                dog.MoodSeconds += stepSeconds;
                dog.VoiceIn -= stepSeconds;
                dog.PullIn -= stepSeconds;
                Vector3 wants = Think(i, dog);
                MoveDog(dog, wants, stepSeconds);
                if (dog.Mood == DogMood.Leaving && (dog.MoodSeconds > BoltSeconds || Vector3.Distance(dog.Position, dog.Bolts) < 1.5f))
                {
                    dog.Handler = -1;
                }
            }
        }
    }

    private void SetUpDogs(IReadOnlyList<DogDef> defs)
    {
        _scentRooms = new bool[Level.Rooms.Count];
        _dogs = new DogState[defs.Count];
        for (int i = 0; i < defs.Count; i++)
        {
            foreach (string room in defs[i].Ground)
            {
                if (Level.RoomIndex(room) is >= 0 and int index)
                {
                    _scentRooms[index] = true;
                }
            }

            _dogs[i] = new DogState { Handler = -1 };
            for (int g = 0; g < Guards.All.Count; g++)
            {
                // A man who is not out tonight has no dog out either.
                FigureState man = Figures.States[Guards.All[g].Figure];
                if (Guards.All[g].Id == defs[i].Handler && !man.Absent)
                {
                    _dogs[i].Handler = g;
                    _dogs[i].Position = AtHeel(man);
                    _dogs[i].Yaw = man.Yaw;
                }
            }
        }
    }

    /// <summary>The player leaves a footprint every metre. Off that ground (into water, up a trellis) the trail breaks, and what comes after is another.</summary>
    private void LayScent()
    {
        bool on = Player.Room >= 0 && _scentRooms![Player.Room];
        if (!on)
        {
            _onScentGround = false;
            return;
        }

        if (!Player.Grounded && _onScentGround)
        {
            return;
        }

        if (!_onScentGround)
        {
            _onScentGround = true;
            _scentLeg++;
        }
        else if (_scentCount > 0 && Vector3.DistanceSquared(Print(_scentCount - 1).Position, Player.Position) < ScentEveryMetres * ScentEveryMetres)
        {
            return;
        }

        _scent[_scentCount++ % ScentKept] = new Footprint(Player.Position, Player.Room, Seconds, _scentLeg);
    }

    private ref readonly Footprint Print(long number) => ref _scent[number % ScentKept];

    private bool CanSmell(long number) => number >= 0 && number < _scentCount && _scentCount - number <= ScentKept && Seconds - Print(number).Laid <= ScentSeconds;

    /// <summary>A dog's place beside its handler, on his right.</summary>
    private static Vector3 AtHeel(FigureState man) => man.Position + new Vector3(MathF.Cos(man.Yaw), 0f, -MathF.Sin(man.Yaw)) * 0.8f;

    /// <summary>One dog's mind for this step. Returns where it wants to be.</summary>
    private Vector3 Think(int index, DogState dog)
    {
        FigureState man = Figures.States[Guards.All[dog.Handler].Figure];
        Vector3 heel = AtHeel(man);
        if (dog.Mood == DogMood.Leaving || !Guards.HoldsLead(dog.Handler))
        {
            if (dog.Mood != DogMood.Leaving)
            {
                // One bark, and off the other way from whoever did that.
                SetMood(dog, DogMood.Leaving);
                Events.Add(new SimEvent(SimEventKind.DogBarked, index, dog.Position + Vector3.UnitY * DogMiddle));
                Vector3 away = (dog.Position - Player.Position) with { Y = 0f };
                dog.Bolts = dog.Position + (away.LengthSquared() > 0.01f ? Vector3.Normalize(away) : Vector3.UnitZ) * BoltMetres;
            }

            return dog.Bolts;
        }

        if (dog.Mood == DogMood.Eating)
        {
            if (dog.MoodSeconds < BiscuitSeconds)
            {
                // He comes as far as the lead makes him and waits for it. A man with the player to chase lets go of the lead.
                bool held = Guards.MayFollowDog(dog.Handler);
                if (held && dog.PullIn <= 0f)
                {
                    dog.PullIn = PullEverySeconds;
                    Guards.WaitForDog(dog.Handler, dog.Biscuit, Level.FindRoom(dog.Biscuit + Vector3.UnitY * 0.4f, man.Room), TrackSpeed);
                }

                return held ? OnTheLead(man, dog.Biscuit) : dog.Biscuit;
            }

            // What it was following before has gone clean out of its head.
            dog.Forgets = _scentCount;
            SetMood(dog, DogMood.AtHeel);
        }

        if (!Guards.MayFollowDog(dog.Handler))
        {
            SetMood(dog, DogMood.AtHeel);
            return heel;
        }

        if (dog.Mood == DogMood.AtHeel && !ComesOnTrail(index, dog))
        {
            return heel;
        }

        return Follow(index, dog, man);
    }

    private bool ComesOnTrail(int index, DogState dog)
    {
        // The newest it can smell from here: that is the way they went.
        for (long n = _scentCount - 1; n >= dog.Forgets && CanSmell(n); n--)
        {
            Footprint print = Print(n);
            if (Vector3.DistanceSquared(print.Position, dog.Position) <= SniffMetres * SniffMetres
                && Level.HasLineOfSight(State, dog.Position + Vector3.UnitY * DogMiddle, print.Position + Vector3.UnitY * DogMiddle, print.Room))
            {
                dog.Next = n + 1;
                dog.Leg = print.Leg;
                dog.Called = 0;
                dog.VoiceIn = dog.PullIn = 0f;
                SetMood(dog, DogMood.Tracking);
                Messages.Add("A DOG HAS YOUR SCENT");
                return true;
            }
        }

        return false;
    }

    private Vector3 Follow(int index, DogState dog, FigureState man)
    {
        while (CanSmell(dog.Next) && Print(dog.Next).Leg == dog.Leg && Vector3.DistanceSquared(Print(dog.Next).Position, dog.Position) < ReachesPrint * ReachesPrint)
        {
            dog.Next++;
        }

        // At the end of it: either they are right here, or they have gone where a nose can't follow.
        bool here = dog.Next >= _scentCount && _onScentGround && dog.Leg == _scentLeg;
        if (!here && !(CanSmell(dog.Next) && Print(dog.Next).Leg == dog.Leg))
        {
            dog.Forgets = _scentCount;
            SetMood(dog, DogMood.AtHeel);
            Guards.DogLostIt(dog.Handler);
            Messages.Add("THE DOG HAS LOST YOU");
            return man.Position;
        }

        (Vector3 to, int room) = here ? (Player.Position, Player.Room) : (Print(dog.Next).Position, Print(dog.Next).Room);
        if (dog.PullIn <= 0f)
        {
            dog.PullIn = PullEverySeconds;
            Guards.FollowDog(dog.Handler, to, room, TrackSpeed);
        }

        if (dog.VoiceIn <= 0f)
        {
            dog.VoiceIn = BarkEverySeconds;
            Events.Add(new SimEvent(SimEventKind.DogBarked, index, dog.Position + Vector3.UnitY * DogMiddle));
            if (dog.Called < BarkBringsMost && Vector3.Distance(dog.Position, Player.Position) < BarkBringsWithin && Guards.SendNearestToLook(to, room))
            {
                dog.Called++;
            }
        }

        // As far ahead of him, along the trail, as the lead lets it go.
        return OnTheLead(man, to);
    }

    private static Vector3 OnTheLead(FigureState man, Vector3 to)
    {
        Vector3 ahead = to - man.Position;
        float far = ahead.Length();
        return far <= LeadMetres ? to : man.Position + ahead * (LeadMetres / far);
    }

    private static void SetMood(DogState dog, DogMood mood)
    {
        if (dog.Mood != mood)
        {
            dog.Mood = mood;
            dog.MoodSeconds = 0f;
        }
    }

    /// <summary>The way back to a handler who has gone round a hedge: the newest of his footsteps that can be seen from here.</summary>
    private Vector3 WayRound(DogState dog, FigureState man, Vector3 wants)
    {
        Vector3 up = Vector3.UnitY * DogMiddle;
        int kept = dog.Steps.Length;
        if (dog.StepCount == 0 || Vector3.DistanceSquared(dog.Steps[(dog.StepCount - 1) % kept], man.Position) > 0.25f)
        {
            dog.Steps[dog.StepCount++ % kept] = man.Position;
        }

        if (dog.Mood is DogMood.Eating or DogMood.Leaving || Level.HasLineOfSight(State, man.Position + up, dog.Position + up, man.Room))
        {
            return wants;
        }

        for (long n = dog.StepCount - 1; n >= Math.Max(0, dog.StepCount - kept); n--)
        {
            Vector3 step = dog.Steps[n % kept];
            if (Level.HasLineOfSight(State, step + up, dog.Position + up, man.Room))
            {
                return step;
            }
        }

        return wants;
    }

    private void MoveDog(DogState dog, Vector3 wants, float stepSeconds)
    {
        FigureState man = Guards.BodyOf(dog.Handler);
        wants = WayRound(dog, man, wants);
        Vector2 at = new(dog.Position.X, dog.Position.Z), way = new Vector2(wants.X, wants.Z) - at;
        float far = way.Length();
        dog.Speed = 0f;
        if (far > 0.12f)
        {
            float step = MathF.Min(far, DogSpeed * MathF.Min(1f, far) * stepSeconds);
            at += way / far * step;
            dog.Speed = step / stepSeconds;
            float turn = MathF.IEEERemainder(MathF.Atan2(-way.X, -way.Y) - dog.Yaw, MathF.Tau);
            dog.Yaw += Math.Clamp(turn, -8f * stepSeconds, 8f * stepSeconds);
        }

        // Round hedges, not through them. One shut off from its handler all the same slips through after him, sooner than be left.
        float feet = dog.Position.Y;
        int from = Level.FindRoom(dog.Position + Vector3.UnitY * 0.4f, man.Room);
        BodyCollider solid = dog.Solid;
        solid.Gather(Level, State, at, feet, DogShape, from, DogShape.Radius + 0.2f);
        dog.LeftBehind = Vector3.Distance(dog.Position, man.Position) > LeadMetres * 1.5f && dog.Mood is not (DogMood.Eating or DogMood.Leaving) ? dog.LeftBehind + stepSeconds : 0f;
        if (dog.LeftBehind < SlipsThroughAfter)
        {
            Vector2 going = Vector2.Zero;
            at = solid.PushOut(Level, at, feet, DogShape, ref going);
        }

        int room = Level.FindRoom(new Vector3(at.X, wants.Y + 0.4f, at.Y), man.Room);
        if (room < 0 && dog.Mood == DogMood.Leaving)
        {
            // The edge of the park. It is through the fence and away.
            dog.Handler = -1;
            return;
        }

        float floor = room >= 0 ? Level.Rooms[room].FloorAt(at) : wants.Y;
        dog.Position = new Vector3(at.X, solid.SupportHeight(Level, at, MathF.Max(feet, floor), DogShape, floor), at.Y);
    }

    /// <summary>A biscuit has come to rest. The nearest dog that can smell it goes to it; returns true when it is eaten and gone.</summary>
    private bool StepBiscuit(in ThrownThing thing)
    {
        if (!thing.Resting)
        {
            return false;
        }

        for (int i = 0; i < _dogs.Length; i++)
        {
            DogState dog = _dogs[i];
            if (dog.Mood is DogMood.AtHeel or DogMood.Tracking && dog.Handler >= 0 && !Guards.Frozen
                && Vector3.Distance(dog.Position, thing.Position) <= BiscuitMetres
                && Level.HasLineOfSight(State, thing.Position + Vector3.UnitY * 0.3f, dog.Position + Vector3.UnitY * DogMiddle, thing.Room))
            {
                bool wasTracking = dog.Mood == DogMood.Tracking;
                dog.Biscuit = thing.Position;
                SetMood(dog, DogMood.Eating);
                if (wasTracking)
                {
                    Guards.DogLostIt(dog.Handler);
                }

                Events.Add(new SimEvent(SimEventKind.DogFed, i, thing.Position));
                Messages.Add("GOOD DOG");
                return true;
            }
        }

        return false;
    }

    private void ThrowBiscuit()
    {
        Vector3 aim = Vector3.Normalize(Aim.Direction(Player.Yaw, Player.Pitch) + Vector3.UnitY * LureLoft);
        Vector3 from = HandAhead(aim, GrenadeHandDrop);
        _thrown.Add(new ThrownThing(WeaponKind.Tool, from, aim * Arsenal.Biscuit.ThrowSpeed, Level.FindRoom(from, Player.Room), 0f, false, false, 0f, true) { Biscuit = true });
        Events.Add(new SimEvent(SimEventKind.Thrown, -1, from, Direction: aim, Detail: (int)WeaponKind.Tool));
    }

    /// <summary>
    /// The trigger does nothing while a dog is what it points at. A biscuit is the one thing that may be aimed at one,
    /// and a grenade already live in the hand may be let go anywhere: it does a dog no harm.
    /// </summary>
    private PlayerCommand SparesDogs(in PlayerCommand command)
    {
        if (_dogs.Length == 0 || !command.IsHeld(CommandButtons.Fire) || Weapons.Current is not { Definition.Kind: not WeaponKind.Tool } || Weapons.Cooked > 0f || !AimsAtDog())
        {
            return command;
        }

        if (_dogRefusedIn <= 0f)
        {
            _dogRefusedIn = 2f;
            Messages.Add("NOT THE DOG");
        }

        return command with { Buttons = command.Buttons & ~CommandButtons.Fire };
    }

    /// <summary>Whether a dog is what the crosshair is on, with nothing in the way.</summary>
    public bool AimsAtDog()
    {
        Vector3 eye = ViewEye, aim = Aim.Direction(Player.Yaw, Player.Pitch);

        // A man squarely in the sights is what is being aimed at, with his dog beside him or behind.
        float man = Figures.RayCast(eye, aim, ShotRange, Seconds, out int _, out Bodies.BodyHit hit) ? hit.Distance : float.MaxValue;
        foreach (DogState dog in _dogs)
        {
            Vector3 middle = dog.Position + Vector3.UnitY * DogMiddle, to = middle - eye;
            float along = Vector3.Dot(to, aim);
            if (dog.Handler >= 0 && along > 0f && along < man - DogNearerMetres && Vector3.DistanceSquared(eye + aim * along, middle) < DogClearMetres * DogClearMetres
                && Level.HasLineOfSight(State, eye, middle, Player.Room))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>How much nearer than a man in the sights a dog must be to stop the shot, in metres.</summary>
    private const float DogNearerMetres = 0.3f;

    /// <summary>The player's feet on a floor that is wired (<see cref="PressureDef"/>).</summary>
    private void StepPressure()
    {
        if (Level.Def.Mission?.Pressure is not PressureDef wired)
        {
            return;
        }

        if (!_floorsOff && Mission.StateOf(wired.Until) == Missions.ObjectiveState.Done)
        {
            _floorsOff = true;
            for (int i = 0; i < Level.Lamps.Count; i++)
            {
                State.LampLit[i] &= Array.IndexOf(wired.Lamps, Level.Lamps[i].Def.Id) < 0;
            }

            // The bells are on the same switch, and what rings them.
            Guards.StopAlarm(Events);
            foreach (string id in wired.Bells)
            {
                if (ButtonIndex(id) is >= 0 and int button)
                {
                    Guards.CutAlarmButton(button);
                }

                Devices.CutForGood(id);
            }
        }

        if (_floorsOff || PlayerDead || Guards.AlarmOn || !Player.Grounded || Player.Room < 0
            || Array.IndexOf(wired.Rooms, Level.Rooms[Player.Room].Def.Id) < 0
            || Player.Position.Y - Level.Rooms[Player.Room].FloorAt(new Vector2(Player.Position.X, Player.Position.Z)) > OffTheFloor)
        {
            return;
        }

        Messages.Add(wired.Message);
        Guards.RaiseAlarmAt(Player.Position, Player.Room, Events);
    }

    private bool _floorsOff;

    /// <summary>Feet further than this above a wired floor, in metres, are on something and not on it.</summary>
    private const float OffTheFloor = 0.25f;
}
