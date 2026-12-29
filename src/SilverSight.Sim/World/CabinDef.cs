using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>
/// The rules of a fight in an aeroplane that is flying (PLANE, R52): men who use the seats, a side door that can be let go, and
/// what a grenade does up here.
/// </summary>
public sealed record CabinDef
{
    /// <summary>Where a man can get down behind something and fight from.</summary>
    public CoverPostDef[] Posts { get; init; } = [];

    /// <summary>
    /// Men who dig in and stay: up at once when the player comes into <see cref="HoldersWakeIn"/>, down behind what is nearest,
    /// and firing at where the player is whether they can see them or not (Gavin: "a series of henchmen laying down heavy fire").
    /// </summary>
    public string[] Holders { get; init; } = [];

    /// <summary>The rooms that wake them, and where they fire at the player unseen.</summary>
    public string[] HoldersWakeIn { get; init; } = [];

    /// <summary>What the nearest man shouts when the player pulls the pin of a grenade. His own voice: there is a clip in each (<see cref="Actors.GuardLines.PinPulled"/>).</summary>
    public bool ShoutsAtPin { get; init; }

    /// <summary>How far off a man may be and still shout about it, in metres. A first guess.</summary>
    public float ShoutMetres { get; init; } = 22f;

    /// <summary>What the screen says when a grenade goes off: that is the end of the plane and of everybody in it. Empty where a blast is only a blast.</summary>
    public string LostToBlast { get; init; } = string.Empty;

    /// <summary>The side door, or null.</summary>
    public BlowoutDef? Blowout { get; init; }
}

/// <summary>A place to fight from behind something: down out of sight, then up over it or out beside it to fire, then down again.</summary>
/// <param name="Room">The room it is in.</param>
/// <param name="At">Where his feet go.</param>
/// <param name="Towards">The way he faces, over what he is behind: a level direction of length 1. It is cover only from somebody on that side.</param>
public sealed record CoverPostDef(string Room, Vector3 At, Vector2 Towards)
{
    /// <summary>Where he steps out to, to fire past the end of it, as a point in plan; null where there is no room to.</summary>
    public Vector2? Beside { get; init; }
}

/// <summary>
/// A door in the side of an aeroplane, let go from inside. A few seconds' warning, then it opens, and everything loose in the
/// one compartment goes out of it: every guard, and the player if they are out in the open there. Then it shuts for good.
/// Every number is a first guess until played.
/// </summary>
/// <param name="After">The id of the objective that lets it go.</param>
/// <param name="Room">The compartment it is in: nobody anywhere else feels it.</param>
/// <param name="Hole">The middle of the doorway, at its floor.</param>
public sealed record BlowoutDef(string After, string Room, Vector3 Hole)
{
    /// <summary>The id of the staged prop that is the door, and which way it slides to be out of the way.</summary>
    public string Door { get; init; } = string.Empty;

    /// <inheritdoc cref="Door"/>
    public Vector3 Slides { get; init; }

    /// <summary>Seconds between being let go and opening.</summary>
    public float WarnSeconds { get; init; } = 3f;

    /// <summary>Seconds it stands open, and how long it takes to slide either way.</summary>
    public float OpenSeconds { get; init; } = 6f;

    /// <inheritdoc cref="OpenSeconds"/>
    public float SlideSeconds { get; init; } = 0.35f;

    /// <summary>
    /// Where there is nothing to hold on to, each as west, north, east, south: the aisles, and the space before the door.
    /// Anywhere else in the compartment is between two rows, and the player keeps their feet.
    /// </summary>
    public float[][] Open { get; init; } = [];

    /// <summary>How fast somebody is taken at most, in metres a second, and the seconds that takes to build up.</summary>
    public float PullSpeed { get; init; } = 9f;

    /// <inheritdoc cref="PullSpeed"/>
    public float BuildSeconds { get; init; } = 1.1f;

    /// <summary>What the screen says as it is let go, and when it has shut.</summary>
    public string Warning { get; init; } = string.Empty;

    /// <inheritdoc cref="Warning"/>
    public string ShutMessage { get; init; } = string.Empty;

    /// <summary>Why the mission is over, for a player who went out with them.</summary>
    public string TakenOut { get; init; } = string.Empty;
}

/// <summary>A copy that only runs while the player stays with it (PLANE's cabin at the tail; Gavin: "leaving the room resets that countdown").</summary>
/// <param name="Device">The id of the plant spot the copier goes on.</param>
/// <param name="Room">The room to stay in.</param>
public sealed record StayDef(string Device, string Room)
{
    /// <summary>What the radio says when the player leaves it: one after another, and then the last again.</summary>
    public string[] Radio { get; init; } = [];

    /// <summary>Seconds out of the room before it starts again: enough to be knocked through a doorway and come back. A first guess.</summary>
    public float GraceSeconds { get; init; } = 1f;
}

/// <summary>
/// A mission that ends with the player taken (PLANE). They come into a room when there is nothing else left to do, and find
/// nobody. From there nothing they press does anything: they are walked in, facing the front, and a few seconds later somebody
/// speaks behind them. It counts as completed.
/// </summary>
/// <param name="Room">The room.</param>
/// <param name="Speaker">The id of the figure who speaks. Never seen: they are not there to be drawn, hit or walked into.</param>
/// <param name="Lines">What is said, and when, in seconds from coming in.</param>
public sealed record TakenDef(string Room, string Speaker, TakenLine[] Lines)
{
    /// <summary>The way in, as a point in plan: shut behind the player as they are spoken to.</summary>
    public Vector2 Door { get; init; }

    /// <summary>Where they are walked to as they come in, as a point in plan, and what they are turned to look at: away from whoever speaks.</summary>
    public Vector2 Stand { get; init; }

    /// <inheritdoc cref="Stand"/>
    public Vector3 LooksAt { get; init; }

    /// <summary>Seconds in the room before the gun goes down: at the first word.</summary>
    public float HoldsSeconds { get; init; } = 4.5f;

    /// <summary>Seconds in the room until it is over.</summary>
    public float EndSeconds { get; init; } = 22f;

    /// <summary>
    /// Those who step out as it begins (RETREAT), and are seen: the speaker may be one. Empty for nobody, and a speaker who is
    /// only ever a voice. Everyone else still on their feet in the level is gone from it then: this is all there is now.
    /// </summary>
    public TakenCast[] Cast { get; init; } = [];

    /// <summary>What the player is offered, and has to shake on before it is over; null for a mission that ends after <see cref="EndSeconds"/>.</summary>
    public OfferDef? Offer { get; init; }
}

/// <summary>Something said to a player who has been taken.</summary>
/// <param name="At">Seconds from coming in.</param>
/// <param name="Text">The words.</param>
public sealed record TakenLine(float At, string Text)
{
    /// <summary>The id of the figure who says it, or null for the one who speaks as a rule (<see cref="TakenDef.Speaker"/>).</summary>
    public string? Who { get; init; }

    /// <summary>True for something said in the player's ear, over the radio, that nobody else in the room can hear.</summary>
    public bool InEar { get; init; }

    /// <summary>True for something nobody says: what the player sees, put on the screen.</summary>
    public bool Seen { get; init; }
}
