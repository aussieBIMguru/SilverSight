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
    /// <summary>Off the lead and running ahead of its handler, nose down, to see what is there.</summary>
    Scouting,
    /// <summary>On the player's trail, and then on the player: it stands off and barks until somebody comes.</summary>
    Tracking,
    /// <summary>On its way to a biscuit that is its own, whatever it was at before.</summary>
    Fetching,
    /// <summary>Busy with the biscuit. Nothing else is of any interest.</summary>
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

    /// <summary>The guard whose dog it is, by his place in <see cref="Guards.All"/>; -1 for a dog that is not here, or has gone.</summary>
    public int Handler { get; internal set; }

    /// <summary>Whether it has run the player down, and is holding them where they are with its noise.</summary>
    public bool HasFound { get; internal set; }

    /// <summary>The next footprint it is making for, and the unbroken stretch of trail that one belongs to.</summary>
    internal long Next, Leg;

    /// <summary>Footprints older than this one are nothing to it: it has lost that trail.</summary>
    internal long Forgets;

    internal float VoiceIn, PullIn, PlanIn, NoseIn, Stuck;
    internal int Called, Room = -1;
    internal Vector3 Biscuit, Bolts;
    internal readonly BodyCollider Solid = new();
    internal readonly RoutePath Path = new();
}
// Dogs that track (DogDef; MANSION, R49), and the biscuit that stops one. They run ahead of their handlers. The player leaves
// footprints on ground that holds a scent; a dog that comes on them, or winds the player, runs them down and barks until
// somebody comes. Water, or a biscuit, ends it: one biscuit, one dog. A dog is not a figure: no round, blast or blow ever asks where one is, except the trigger, which will not work on it.
public sealed partial class GameSim
{
    /// <summary>Metres between the footprints the player leaves, and how many seconds one can be smelt for. First guesses.</summary>
    public const float ScentEveryMetres = 1f, ScentSeconds = 75f;

    /// <summary>How near an old footprint must be for a dog to come on it, and how near the player themselves, in metres. First guesses.</summary>
    public const float SniffMetres = 8f, WindsMetres = 14f;

    /// <summary>Seconds a dog stands and gives voice when it has the scent, before it comes: time to get a biscuit out. A first guess.</summary>
    public const float GivesVoiceSeconds = 1.2f;

    /// <summary>How far ahead of its handler a dog scouts, in metres.</summary>
    public const float ScoutMetres = 9f;

    /// <summary>How fast a dog goes scouting and hunting, in metres a second: nobody outruns the second. And its handler, coming after it.</summary>
    public const float ScoutSpeed = 3.6f, HuntSpeed = 6.6f, TrackSpeed = 3.6f;

    /// <summary>How near a dog stands to somebody it has found, in metres.</summary>
    public const float StandsOffMetres = 1.7f;

    /// <summary>Seconds between barks on a trail, and at somebody it has found, and how near the player a bark sends somebody to look.</summary>
    public const float BarkEverySeconds = 4f, FoundBarkSeconds = 1.6f, BarkBringsWithin = 22f;
    /// <summary>How far a dog with nobody holding it runs before it is gone, in metres, and the most seconds it takes about it.</summary>
    public const float BoltMetres = 30f, BoltSeconds = 9f;

    /// <summary>The most men one chase brings by barking.</summary>
    public const int BarkBringsMost = 3;

    /// <summary>How far off a dog smells a biscuit it can see, and one it can't, in metres; how many seconds one lasts it, and how many more its nose is no use. First guesses.</summary>
    public const float BiscuitMetres = 16f, BiscuitUnseenMetres = 7f, BiscuitSeconds = 45f, FullSeconds = 45f;

    /// <summary>How near the line of aim a dog must be for the trigger not to work, in metres.</summary>
    public const float DogClearMetres = 0.7f;

    /// <summary>Seconds a dog is stopped by something it can find no way round before it goes through it.</summary>
    private const float SlipsThroughAfter = 1.5f;

    private static readonly BodyShape DogShape = new(0.28f, 0.65f, 0.4f);

    private const int ScentKept = 96;
    private const float ReachesPrint = 1.8f, PullEverySeconds = 0.5f, DogMiddle = 0.45f, FetchMostSeconds = 9f, WeaveMetres = 1.8f;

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
                dog.PlanIn -= stepSeconds;
                dog.NoseIn -= stepSeconds;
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
                    _dogs[i].Room = man.Room;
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
        GuardState handler = Guards.All[dog.Handler];
        FigureState man = Figures.States[handler.Figure];
        if (dog.Mood == DogMood.Leaving || !Guards.HasHisDog(dog.Handler))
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

        if (dog.Mood == DogMood.Fetching)
        {
            if (Vector2.Distance(new Vector2(dog.Position.X, dog.Position.Z), new Vector2(dog.Biscuit.X, dog.Biscuit.Z)) < 0.6f || dog.MoodSeconds > FetchMostSeconds)
            {
                SetMood(dog, DogMood.Eating);
                Events.Add(new SimEvent(SimEventKind.DogFed, index, dog.Biscuit));
                Messages.Add("GOOD DOG");
                return dog.Position;
            }

            return dog.Biscuit;
        }

        if (dog.Mood == DogMood.Eating)
        {
            if (dog.MoodSeconds < BiscuitSeconds)
            {
                return dog.Position;
            }

            // What it was following before has gone clean out of its head.
            dog.Forgets = _scentCount;
            dog.NoseIn = FullSeconds;
            SetMood(dog, DogMood.Scouting);
        }

        return dog.Mood == DogMood.Scouting && !ComesOnTrail(index, dog) ? AheadOf(index, handler, man) : Follow(index, dog);
    }

    /// <summary>Where a dog scouts: along the way its handler is going, from side to side of it; and round about him while he stands.</summary>
    private Vector3 AheadOf(int index, GuardState handler, FigureState man)
    {
        float swing = MathF.Sin((float)Seconds * 0.9f + index * 2f);
        Vector3 from = man.Position;
        float left = ScoutMetres;
        for (int i = handler.Path.Next; i < handler.Path.Count; i++)
        {
            Vector3 to = handler.Path.Point(i), leg = (to - from) with { Y = 0f };
            float metres = leg.Length();
            if (metres >= left || i == handler.Path.Count - 1)
            {
                Vector3 along = metres > 0.01f ? leg / metres : Vector3.Zero, spot = from + along * MathF.Min(left, metres);
                Vector3 aside = spot + new Vector3(-along.Z, 0f, along.X) * swing * WeaveMetres;
                return HoldsScent(aside) ? aside : spot;
            }

            left -= metres;
            from = to;
        }

        float turn = (float)Seconds * 0.45f + index * 2f;
        Vector3 round = man.Position + new Vector3(MathF.Cos(turn), 0f, MathF.Sin(turn)) * (3f + swing);
        return HoldsScent(round) ? round : AtHeel(man);
    }

    private bool HoldsScent(Vector3 at) => Level.FindRoom(at + Vector3.UnitY * 0.4f, -1) is >= 0 and int room && _scentRooms![room];

    /// <summary>Whether ground that holds a scent lies all the way between two places: a nose doesn't carry over water.</summary>
    private bool DryBetween(Vector3 from, Vector3 to)
    {
        int steps = (int)MathF.Ceiling(Vector3.Distance(from, to));
        for (int i = 1; i < steps; i++)
        {
            if (!HoldsScent(Vector3.Lerp(from, to, i / (float)steps)))
            {
                return false;
            }
        }

        return true;
    }

    private bool ComesOnTrail(int index, DogState dog)
    {
        if (dog.NoseIn > 0f || dog.PullIn > 0f)
        {
            return false;
        }

        // Looked for twice a second. The newest it can smell from here: that is the way they went. The last of all is where they are now, and that carries further.
        dog.PullIn = PullEverySeconds;
        for (long n = _scentCount - 1; n >= dog.Forgets && CanSmell(n); n--)
        {
            Footprint print = Print(n);
            float carries = n == _scentCount - 1 && _onScentGround ? WindsMetres : SniffMetres;
            if (Vector3.DistanceSquared(print.Position, dog.Position) <= carries * carries && DryBetween(dog.Position, print.Position)
                && Level.HasLineOfSight(State, dog.Position + Vector3.UnitY * DogMiddle, print.Position + Vector3.UnitY * DogMiddle, print.Room))
            {
                dog.Next = n + 1;
                dog.Leg = print.Leg;
                dog.Called = 0;
                dog.HasFound = false;
                dog.VoiceIn = dog.PullIn = 0f;
                SetMood(dog, DogMood.Tracking);
                Messages.Add("A DOG HAS YOUR SCENT");
                return true;
            }
        }

        return false;
    }

    private Vector3 Follow(int index, DogState dog)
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
            dog.HasFound = false;
            SetMood(dog, DogMood.Scouting);
            Guards.DogLostIt(dog.Handler);
            Messages.Add("THE DOG HAS LOST YOU");
            return dog.Position;
        }

        (Vector3 to, int room) = here ? (Player.Position, Player.Room) : (Print(dog.Next).Position, Print(dog.Next).Room);
        float far = Vector3.Distance(dog.Position, Player.Position);
        if (here && !dog.HasFound && far < StandsOffMetres + 0.8f)
        {
            dog.HasFound = true;
            dog.VoiceIn = 0f;
            Messages.Add("THE DOG HAS FOUND YOU");
        }

        dog.HasFound &= far < SniffMetres;
        if (dog.PullIn <= 0f)
        {
            dog.PullIn = PullEverySeconds;
            if (Guards.MayFollowDog(dog.Handler))
            {
                Guards.FollowDog(dog.Handler, to, room, TrackSpeed);
            }
        }

        if (dog.VoiceIn <= 0f)
        {
            dog.VoiceIn = dog.HasFound ? FoundBarkSeconds : BarkEverySeconds;
            Events.Add(new SimEvent(SimEventKind.DogBarked, index, dog.Position + Vector3.UnitY * DogMiddle));
            if (dog.Called < BarkBringsMost && far < BarkBringsWithin && Guards.SendNearestToLook(to, room))
            {
                dog.Called++;
            }
        }

        if (dog.MoodSeconds < GivesVoiceSeconds)
        {
            return dog.Position;
        }

        // Up to them, and no nearer: it never bites.
        return here && far > 0.01f ? Player.Position + (dog.Position - Player.Position) / far * StandsOffMetres : to;
    }
    private static void SetMood(DogState dog, DogMood mood)
    {
        if (dog.Mood != mood)
        {
            dog.Mood = mood;
            dog.MoodSeconds = 0f;
        }
    }

    /// <summary>The next place to make for on the way to another: straight there if it is in plain sight, and round whatever is between if not.</summary>
    private Vector3 WayRound(DogState dog, Vector3 wants)
    {
        Vector3 up = Vector3.UnitY * DogMiddle;
        if (dog.Mood == DogMood.Leaving || Vector3.DistanceSquared(wants, dog.Position) < 1f || Level.HasLineOfSight(State, dog.Position + up, wants + up, dog.Room))
        {
            dog.Path.Clear();
            return wants;
        }

        if (dog.PlanIn <= 0f || dog.Path.Count == 0)
        {
            dog.PlanIn = PullEverySeconds;
            int room = Level.FindRoom(wants + Vector3.UnitY * 0.4f, dog.Room);
            if (room < 0 || dog.Room < 0 || !Guards.Planner.Plan(dog.Position, dog.Room, wants, room, dog.Path))
            {
                dog.Path.Clear();
                return wants;
            }
        }

        while (dog.Path.Next < dog.Path.Count - 1 && Vector3.DistanceSquared(dog.Path.Point(dog.Path.Next) with { Y = dog.Position.Y }, dog.Position) < 0.36f)
        {
            dog.Path.Next++;
        }

        return dog.Path.Count > 0 ? dog.Path.Point(Math.Min(dog.Path.Next, dog.Path.Count - 1)) : wants;
    }

    private void MoveDog(DogState dog, Vector3 wants, float stepSeconds)
    {
        wants = WayRound(dog, wants);
        float pace = dog.Mood == DogMood.Scouting ? ScoutSpeed : HuntSpeed;
        Vector2 was = new(dog.Position.X, dog.Position.Z), at = was, way = new Vector2(wants.X, wants.Z) - at;
        float far = way.Length();
        dog.Speed = 0f;
        if (far > 0.12f)
        {
            at += way / far * MathF.Min(far, pace * MathF.Min(1f, far) * stepSeconds);
        }

        // Round hedges, not through them. One that is stopped by something all the same slips through, sooner than be stuck there.
        float feet = dog.Position.Y;
        BodyCollider solid = dog.Solid;
        solid.Gather(Level, State, at, feet, DogShape, dog.Room, DogShape.Radius + 0.2f);
        if (dog.Stuck < SlipsThroughAfter)
        {
            Vector2 going = Vector2.Zero;
            at = solid.PushOut(Level, at, feet, DogShape, ref going);
        }

        // Not over water for a scent or for company: only for a biscuit, or to be gone. One that is in it already may come out.
        if (dog.Mood is DogMood.Scouting or DogMood.Tracking && !HoldsScent(new Vector3(at.X, feet, at.Y)) && HoldsScent(dog.Position))
        {
            at = was;
        }

        float went = Vector2.Distance(at, was);
        dog.Stuck = far > 0.5f && went < pace * stepSeconds * 0.15f ? dog.Stuck + stepSeconds : MathF.Max(0f, dog.Stuck - stepSeconds * 2f);
        dog.Speed = went / stepSeconds;
        Vector2 faces = dog.HasFound && dog.Mood == DogMood.Tracking ? new Vector2(Player.Position.X, Player.Position.Z) - at : far > 0.12f ? way : Vector2.Zero;
        if (faces.LengthSquared() > 0.01f)
        {
            float turn = MathF.IEEERemainder(MathF.Atan2(-faces.X, -faces.Y) - dog.Yaw, MathF.Tau);
            dog.Yaw += Math.Clamp(turn, -8f * stepSeconds, 8f * stepSeconds);
        }

        int room = Level.FindRoom(new Vector3(at.X, feet + 0.4f, at.Y), dog.Room);
        if (room < 0)
        {
            if (dog.Mood == DogMood.Leaving)
            {
                // The edge of the park. It is through the fence and away.
                dog.Handler = -1;
            }

            return;
        }

        dog.Room = room;
        float floor = Level.Rooms[room].FloorAt(at);
        dog.Position = new Vector3(at.X, solid.SupportHeight(Level, at, MathF.Max(feet, floor), DogShape, floor), at.Y);
    }
}
