using System.Numerics;
using SilverSight.Sim.Achievements;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

/// <summary>Something in the air or lying where it landed: a thrown knife, or a grenade with its fuse running.</summary>
/// <param name="Kind">Knife or grenade.</param>
/// <param name="Position">Where it is.</param>
/// <param name="Velocity">How it is moving, in metres a second.</param>
/// <param name="Room">The room it is in.</param>
/// <param name="Fuse">For a grenade: seconds left.</param>
/// <param name="Resting">True once it has stopped: a knife to pick up, a grenade waiting to go off.</param>
/// <param name="ByGuard">True when a guard threw it.</param>
/// <param name="Age">Seconds since it left the hand.</param>
/// <param name="Warned">For a grenade: whether those near it have been given their chance to see it.</param>
/// <param name="Burst">For a grenade: what it does when it goes off.</param>
public readonly record struct ThrownThing(
    WeaponKind Kind, Vector3 Position, Vector3 Velocity, int Room, float Fuse, bool Resting, bool ByGuard, float Age, bool Warned,
    BurstKind Burst = BurstKind.Blast)
{
    /// <summary>For a rocket that was locked on: the helicopter it follows, by its place in the level's list. -1 for one that flies straight.</summary>
    public int Homes { get; init; } = -1;

    /// <summary>For something that can be taken back: which weapon it belongs to. The knife, unless it says otherwise.</summary>
    public string WeaponId { get; init; } = Arsenal.Knife.Id;

    /// <summary>True for a biscuit thrown for a dog.</summary>
    public bool Biscuit { get; init; }
}

// Thrown things (R9): the knife and grenades fly as small bodies under gravity, by the same rays as
// everything else. A knife sticks where it lands and can be picked up again; a grenade bounces, rolls to a
// stop and goes off by R8's explosion.
public sealed partial class GameSim
{
    /// <summary>How hard thrown things fall, in metres a second squared. A little more than life: flatter arcs read badly.</summary>
    public const float ThrownGravity = 14f;

    /// <summary>How much of that a thrown knife feels: it flies flat, and reaches about fifteen metres from the shoulder.</summary>
    public const float KnifeGravityShare = 0.5f;

    /// <summary>How much of its speed a grenade keeps off a surface, straight back and along it.</summary>
    public const float GrenadeBounce = 0.35f;

    /// <inheritdoc cref="GrenadeBounce"/>
    public const float GrenadeSlide = 0.7f;

    /// <summary>A grenade on the ground moving slower than this, in metres a second, has stopped.</summary>
    public const float GrenadeRestSpeed = 1.3f;

    /// <summary>How far a grenade's blast reaches, in metres. Its damage is the weapon's.</summary>
    public const float GrenadeRadius = 5.5f;

    /// <summary>
    /// What a grenade held until it goes off does to you, on top of its blast: more than a full vest and full
    /// health together, twice over, so the moment of reduced damage after the blast can't save you either.
    /// </summary>
    public const float InTheHandDamage = 1000f;

    /// <summary>How much a grenade is tipped up from where you look when thrown, as a share of the throw.</summary>
    public const float GrenadeLoft = 0.22f;

    /// <summary>Seconds after a grenade leaves the hand before guards near it get their chance to see it.</summary>
    public const float GrenadeSeenAfter = 0.35f;

    /// <summary>How close the player must come to a knife on the ground to take it, in metres.</summary>
    public const float KnifePickUpMetres = 0.9f;

    /// <summary>What a thrown knife does to someone who didn't see it coming, and to someone who did.</summary>
    public const float KnifeThrowUnaware = 200f;

    /// <inheritdoc cref="KnifeThrowUnaware"/>
    public const float KnifeThrowAware = 60f;

    /// <summary>How far guards hear a knife land, and a grenade strike something, in metres; and how long that noise counts for.</summary>
    public const float KnifeLandNoiseMetres = 6f;

    /// <inheritdoc cref="KnifeLandNoiseMetres"/>
    public const float GrenadeLandNoiseMetres = 8f;

    /// <inheritdoc cref="KnifeLandNoiseMetres"/>
    public const float LandNoiseSeconds = 0.5f;

    /// <summary>A grenade striking a surface slower than this, in metres a second, makes no sound.</summary>
    public const float GrenadeClinkSpeed = 1.5f;

    private readonly List<ThrownThing> _thrown = new(8);

    /// <summary>Everything thrown that is still in the world: in flight, lying, or about to go off.</summary>
    public IReadOnlyList<ThrownThing> Thrown => _thrown;

    /// <summary>The knife, or a star, leaves the hand along the crosshair.</summary>
    private void ThrowKnife()
    {
        WeaponDefinition blade = Weapons.Current?.Definition ?? Arsenal.Knife;
        Vector3 aim = Aim.Direction(Player.Yaw, Player.Pitch);
        Vector3 from = HandAhead(aim, 0f);
        _thrown.Add(new ThrownThing(WeaponKind.Knife, from, aim * blade.ThrowSpeed, Level.FindRoom(from, Player.Room), 0f, false, false, 0f, true) { WeaponId = blade.Id });
        Events.Add(new SimEvent(SimEventKind.Thrown, -1, from, Direction: aim, Detail: (int)WeaponKind.Knife));
    }

    /// <summary>
    /// The grenade leaves the hand, tipped up a little from where you look, with whatever is left of its
    /// fuse. Held to the end, it goes off where you stand.
    /// </summary>
    private void ThrowGrenade()
    {
        WeaponDefinition grenade = Weapons.Current?.Definition ?? Arsenal.Grenade;
        Vector3 aim = Vector3.Normalize(Aim.Direction(Player.Yaw, Player.Pitch) + Vector3.UnitY * GrenadeLoft);
        float fuse = MathF.Max(0f, grenade.FuseSeconds - Weapons.Cooked);
        Vector3 from = HandAhead(aim, GrenadeHandDrop);
        if (fuse <= 0f && grenade.Burst != BurstKind.Blast)
        {
            // Held to the end, but there is nothing in it to kill anyone: you get all of what it does.
            GoOff(grenade.Burst, from, Level.FindRoom(from, Player.Room), with: grenade.Id);
            return;
        }

        if (fuse <= 0f)
        {
            // It never left the hand. No difficulty softens that: the blast, and then whatever is left of you.
            Explode(new Blast(from, Level.FindRoom(from, Player.Room), GrenadeRadius, grenade.Damage) { By = grenade.Id });
            if (!PlayerDead)
            {
                HurtPlayer(InTheHandDamage, aim, from, cause: DeathCauses.Blast);
            }

            return;
        }

        // Smoke breaks where it lands: holding it first shortens nothing. Nobody runs from Act Two's three
        // (Warned already): they hurt nobody, and a guard who ran clear of every one would never be caught.
        fuse = grenade.Burst == BurstKind.Smoke ? grenade.FuseSeconds : fuse;
        bool harmless = grenade.Burst != BurstKind.Blast;
        _thrown.Add(new ThrownThing(WeaponKind.Grenade, from, aim * grenade.ThrowSpeed, Level.FindRoom(from, Player.Room), fuse, false, false, 0f, harmless, grenade.Burst) { WeaponId = grenade.Id });
        Events.Add(new SimEvent(SimEventKind.Thrown, -1, from, Direction: aim, Detail: (int)WeaponKind.Grenade));
    }

    /// <summary>How far ahead of the eye a thrown thing leaves the hand, and how far below it a grenade does, in metres.</summary>
    private const float HandAheadMetres = 0.3f;

    /// <inheritdoc cref="HandAheadMetres"/>
    private const float GrenadeHandDrop = 0.1f;

    /// <summary>Clear space asked for beyond the hand, in metres, before a throw starts from it.</summary>
    private const float HandClearance = 0.1f;

    /// <summary>
    /// Where a thrown thing starts: a little ahead of the eye, or at the eye itself when there is a wall that
    /// close (pressed against it, or leaning out past a corner), so nothing ever starts outside the level.
    /// </summary>
    private Vector3 HandAhead(Vector3 aim, float drop)
    {
        Vector3 eye = ViewEye;
        int room = Level.FindRoom(eye, Player.Room);
        Vector3 hand = eye + aim * HandAheadMetres - Vector3.UnitY * drop;
        bool blocked = room < 0
            || Level.RayCast(State, eye, aim, HandAheadMetres + HandClearance, room, out _)
            || Level.FindRoom(hand, room) < 0;
        return blocked ? eye : hand;
    }

    /// <summary>Puts a grenade into the world: a guard's throw, or a test's.</summary>
    public void AddGrenade(Vector3 from, Vector3 velocity, float fuse, bool byGuard)
    {
        int room = Level.FindRoom(from, Player.Room);
        if (room >= 0)
        {
            _thrown.Add(new ThrownThing(WeaponKind.Grenade, from, velocity, room, fuse, false, byGuard, 0f, byGuard));
            Events.Add(new SimEvent(SimEventKind.Thrown, -1, from, Direction: velocity, Detail: (int)WeaponKind.Grenade));
        }
    }

    /// <summary>One step of everything thrown, and of the grenades guards have decided to throw.</summary>
    private void StepThrown(float stepSeconds)
    {
        for (int i = 0; i < Guards.Throws.Count; i++)
        {
            GuardThrow thrown = Guards.Throws[i];
            AddGrenade(thrown.From, thrown.Velocity, thrown.Fuse, byGuard: true);
        }

        Guards.Throws.Clear();
        for (int i = _thrown.Count - 1; i >= 0; i--)
        {
            ThrownThing thing = _thrown[i] with { Age = _thrown[i].Age + stepSeconds };
            if (thing.Kind == WeaponKind.Rocket)
            {
                bool spent = StepRocket(ref thing, stepSeconds);
                _thrown[i] = thing;
                if (spent)
                {
                    _thrown.RemoveAt(i);
                }

                continue;
            }

            if (!thing.Resting)
            {
                thing = Fly(thing, stepSeconds);
            }

            if (thing.Kind == WeaponKind.Grenade)
            {
                thing = thing with { Fuse = thing.Fuse - stepSeconds };
                if (!thing.Warned && thing.Age >= GrenadeSeenAfter)
                {
                    // Anyone who can see it lying there, or coming, shouts and runs.
                    thing = thing with { Warned = true };
                    Guards.OnGrenade(thing.Position, thing.Room, Events);
                }

                if (thing.Fuse <= 0f)
                {
                    _thrown.RemoveAt(i);
                    GoOff(thing.Burst, thing.Position, thing.Room, thing.ByGuard, thing.WeaponId);
                    continue;
                }
            }
            else if (thing.Kind == WeaponKind.Tool)
            {
                // The cricket: it starts up where it stops, and can be taken back later.
                if (thing.Biscuit ? StepBiscuit(thing) : StepLureThing(thing))
                {
                    _thrown.RemoveAt(i);
                    continue;
                }
            }
            else if (thing.Resting && !PlayerDead && Vector3.Distance(thing.Position, Player.Position + Vector3.UnitY * 0.5f) < KnifePickUpMetres + 0.5f
                && Vector2.Distance(new Vector2(thing.Position.X, thing.Position.Z), new Vector2(Player.Position.X, Player.Position.Z)) < KnifePickUpMetres)
            {
                // Your own knife, back in your hand, or whatever else of yours it is.
                _thrown.RemoveAt(i);
                TakeBackThrown(thing);
                continue;
            }

            _thrown[i] = thing;
        }
    }

    /// <summary>One step of flight: gravity, then a ray along the way it is going. Returns it as it is afterwards.</summary>
    private ThrownThing Fly(ThrownThing thing, float stepSeconds)
    {
        // A knife is thrown hard and flat; it drops half as fast as a lobbed grenade.
        WeaponDefinition? flies = thing.Kind == WeaponKind.Knife ? Arsenal.Find(thing.WeaponId) ?? Arsenal.Knife : null;
        float gravity = flies is null ? ThrownGravity : ThrownGravity * (flies.ThrownGravityShare ?? KnifeGravityShare);
        Vector3 velocity = thing.Velocity - Vector3.UnitY * (gravity * stepSeconds);
        Vector3 move = velocity * stepSeconds;
        float length = move.Length();
        if (length < 1e-6f)
        {
            return thing with { Velocity = velocity };
        }

        Vector3 direction = move / length;
        bool hitWorld = Level.RayCast(State, thing.Position, direction, length + 0.05f, thing.Room, out RayHit hit);
        float reach = hitWorld ? hit.Distance : length;

        if (thing.Kind == WeaponKind.Knife && Figures.RayCast(thing.Position, direction, reach, Seconds, out int figure, out BodyHit body))
        {
            // It finds someone: deadly if he never saw it coming, a wound if he did. It drops at his feet.
            Vector3 point = thing.Position + direction * body.Distance;
            WeaponDefinition blade = Arsenal.Find(thing.WeaponId) ?? Arsenal.Knife;
            Harm before = Blame(new Harm(HarmKind.ThrownBlade, blade.Id));
            Guards.OnSlashed(
                figure, Player.Position, blade.ThrownDamage > 0f ? blade.ThrownDamage : KnifeThrowAware, Seconds, Events,
                blade.ThrownUnawareDamage > 0f ? blade.ThrownUnawareDamage : KnifeThrowUnaware);
            Figures.Doing = before;
            Events.Add(new SimEvent(SimEventKind.MeleeHit, figure, point, 1f, Detail: (int)SurfaceKind.Flesh));
            Vector3 feet = Figures.States[figure].Position;
            return thing with { Position = new Vector3(point.X, feet.Y + 0.05f, point.Z), Velocity = Vector3.Zero, Resting = true, Room = Figures.States[figure].Room };
        }

        if (!hitWorld)
        {
            Vector3 next = thing.Position + move;
            int room = Level.FindRoom(next, thing.Room);

            // Out of the world altogether (through a gap in the level): it stops where it was.
            return room < 0
                ? thing with { Velocity = Vector3.Zero, Resting = true }
                : thing with { Position = next, Velocity = velocity, Room = room };
        }

        SurfaceKind surface = Surfaces.FromTexture(Level.TextureAt(hit));
        if (thing.Kind == WeaponKind.Knife)
        {
            // It sticks, or clatters down: either way it stays where it struck, and makes a small noise.
            Events.Add(new SimEvent(SimEventKind.ThrownLanded, -1, hit.Point, velocity.Length(), hit.Normal, (int)surface));
            Guards.OnNoise(hit.Point, hit.Room, flies?.ThrownLandMetres ?? KnifeLandNoiseMetres, gunshot: false, LandNoiseSeconds);
            return thing with { Position = hit.Point + hit.Normal * 0.04f, Velocity = Vector3.Zero, Resting = true, Room = hit.Room };
        }

        // A grenade: back off the surface with a third of its speed, and along it with most.
        float into = Vector3.Dot(velocity, hit.Normal);
        Vector3 along = velocity - hit.Normal * into;
        Vector3 after = along * GrenadeSlide - hit.Normal * (into * GrenadeBounce);
        bool onFloor = hit.Normal.Y > 0.6f;
        bool stops = onFloor && after.Length() < GrenadeRestSpeed;
        if (-into > GrenadeClinkSpeed)
        {
            Events.Add(new SimEvent(SimEventKind.ThrownLanded, -1, hit.Point, -into, hit.Normal, (int)surface));
            Guards.OnNoise(hit.Point, hit.Room, GrenadeLandNoiseMetres, gunshot: false, LandNoiseSeconds);
        }

        return thing with
        {
            // A smoke bomb is glass: the first floor it meets breaks it.
            Fuse = onFloor && thing.Burst == BurstKind.Smoke ? 0f : thing.Fuse,
            Position = hit.Point + hit.Normal * 0.06f,
            Velocity = stops ? Vector3.Zero : after,
            Resting = stops,
            Room = hit.Room,
        };
    }
}
