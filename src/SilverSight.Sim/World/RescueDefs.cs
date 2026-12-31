using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>
/// A scene seen from the player's own eyes, with the controls taken from them (RESCUE, R58): the view goes from one key to the next, doors
/// open and shut, and at the end the player has their feet and their hands back. What is said in it is the mission's cues, by the same clock.
/// </summary>
/// <param name="Id">Stable name.</param>
/// <param name="Keys">Where the view is, and when, in seconds from the start. It comes to the first from wherever it was. The last is the end.</param>
public sealed record SceneDef(string Id, ViewKey[] Keys)
{
    /// <summary>Ids of rooms: it begins when the player is first in one of them. With none, it begins as <see cref="After"/> is done, or with the level.</summary>
    public string[] Rooms { get; init; } = [];

    /// <summary>The id of an objective that must be done before it can begin, or null.</summary>
    public string? After { get; init; }

    /// <summary>The id of an <see cref="ObjectiveKind.Hold"/> objective that is done as it begins, or null.</summary>
    public string? DoneAtStart { get; init; }

    /// <summary>The id of one that is done as it ends, or null.</summary>
    public string? DoneAtEnd { get; init; }

    /// <summary>Where the player stands when it is over, and which way they face, in degrees.</summary>
    public Vector3? LeavesAt { get; init; }

    /// <summary>With <see cref="LeavesAt"/>: which way they face, in degrees. Without one they are left where the view is, for the next scene to go on from.</summary>
    public float LeavesYaw { get; init; }

    /// <summary>What the screen says as the controls are given back, or null: where to go first.</summary>
    public string? LeavesSaying { get; init; }

    /// <summary>Doors that are opened, or shut and locked, as it goes.</summary>
    public SceneDoor[] Doors { get; init; } = [];

    /// <summary>What the player has to do at the last key for it to end, or null for nothing.</summary>
    public PushDef? Push { get; init; }

    /// <summary>A snowmobile seen going away while it plays, or null.</summary>
    public SceneSled? Sled { get; init; }

    /// <summary>
    /// Seconds into it that the player may go straight to, or 0 for a scene that has to be sat through: whoever lost the mission a minute ago has
    /// heard it. Any button says how, and Use does it.
    /// </summary>
    public float SkipsTo { get; init; }

    /// <summary>How long it plays, but for whatever the player has to do at the end of it.</summary>
    public float Seconds => Keys[^1].At;
}

/// <summary>Where a scene's view is at a moment. From one to the next it starts and stops gently.</summary>
/// <param name="At">Seconds from the scene's start.</param>
/// <param name="Eye">Where the eye is.</param>
/// <param name="YawDegrees">Which way it looks: 0 faces −Z, positive turns left. Turns the short way round.</param>
/// <param name="PitchDegrees">How far up.</param>
/// <param name="RollDegrees">How far the head is over on its side: 180 is upside down.</param>
public readonly record struct ViewKey(float At, Vector3 Eye, float YawDegrees, float PitchDegrees = 0f, float RollDegrees = 0f);

/// <summary>A door worked by a scene.</summary>
/// <param name="At">Seconds from the scene's start.</param>
/// <param name="Door">A point in plan on its doorway.</param>
/// <param name="Y">The height of its floor.</param>
/// <param name="Opens">True to unlock it and open it; false to shut it and lock it.</param>
public readonly record struct SceneDoor(float At, Vector2 Door, float Y, bool Opens);

/// <summary>A snowmobile that goes off along a way during a scene.</summary>
/// <param name="Hull">The id of the prop that stands for it.</param>
/// <param name="Way">Its way, on the ground.</param>
/// <param name="At">Seconds from the scene's start to its moving off.</param>
/// <param name="Rider">The id of whoever is on it.</param>
public sealed record SceneSled(string Hull, Vector3[] Way, float At, string Rider)
{
    /// <summary>How much faster it goes each second, and its most, in metres a second: as <see cref="RideOutDef"/> has them.</summary>
    public float Quickens { get; init; } = 3f;

    /// <inheritdoc cref="Quickens"/>
    public float Speed { get; init; } = 14f;
}

/// <summary>
/// Something pushed across a passage between one pair of boots and the next (RESCUE; Gavin, 30 Dec 2026: "we have to time the parcel push
/// across after the guards feet move past down the corridor otherwise we fail"). One press. Seen, it is the end of the mission.
/// </summary>
/// <param name="Objective">The id of the <see cref="ObjectiveKind.Hold"/> objective that is done as it goes. A <see cref="MoverDef"/> after the same objective is what is seen to slide.</param>
/// <param name="From">One end of the way it goes over the passage's floor, in plan.</param>
/// <param name="To">The other end.</param>
/// <param name="Guards">The ids of those who must not see it.</param>
public sealed record PushDef(string Objective, Vector2 From, Vector2 To, string[] Guards)
{
    /// <summary>What the screen says to do, and when: it is the one press in the mission that can lose all of it.</summary>
    public string Prompt { get; init; } = "ONCE THE BOOTS HAVE PASSED: PUSH THE BOX";

    /// <summary>How near its way a guard sees it whichever way he faces, in metres. A first guess.</summary>
    public float NearMetres { get; init; } = 1.6f;

    /// <summary>
    /// How far off he sees it if it is ahead of him, and how far to the side counts as ahead, as a cosine. Little further than his boots can be
    /// seen through the slot: at 7 m an empty passage could lose the mission. First guesses.
    /// </summary>
    public float SeesMetres { get; init; } = 2.8f;

    /// <inheritdoc cref="SeesMetres"/>
    public float SeesCosine { get; init; } = 0.3f;

    /// <summary>Seconds it takes to cross, all of which it can be seen in.</summary>
    public float Seconds { get; init; } = 1.4f;

    /// <summary>Seconds from its being seen to the end of the mission, in which the alarm rings.</summary>
    public float LostSeconds { get; init; } = 2.2f;

    /// <summary>What the screen says as he sees it, and why the mission was lost.</summary>
    public string SeenMessage { get; init; } = "HE HAS SEEN THE BOX";

    /// <inheritdoc cref="SeenMessage"/>
    public string Why { get; init; } = "A GUARD STOPPED THE BOX";
}

/// <summary>
/// Being one of them, and nobody to know otherwise (RESCUE; Gavin, 31 Dec 2026, on being spotted: "Depends on level"; on what comes after:
/// "No witnesses"). Until the cells open an alarm loses the mission, and on Covert Agent being recognised does. From then on,
/// everybody who has seen the player must be down before the last door will open.
/// </summary>
/// <param name="Door">A point in plan on the last door.</param>
/// <param name="DoorY">The height of its floor.</param>
/// <param name="Rooms">Ids of the rooms before it, where the player is told how many are left.</param>
public sealed record WitnessDef(Vector2 Door, float DoorY, string[] Rooms)
{
    /// <summary>Why the mission was lost, when the alarm rang, and when somebody knew the player's face on Covert Agent.</summary>
    public string AlarmWhy { get; init; } = "THE ALARM WAS RAISED BEFORE THE CELLS WERE OPEN";

    /// <inheritdoc cref="AlarmWhy"/>
    public string SeenWhy { get; init; } = "YOU WERE RECOGNISED";

    /// <summary>The id of the room behind the last door: no scene begins in it while anybody still knows them, however the door came to be open, and it isn't locked on somebody inside. Null for none.</summary>
    public string? Behind { get; init; }

    /// <summary>What is shown as one of them runs for the alarm before the cells are open.</summary>
    public string RunningMessage { get; init; } = "ONE OF THEM IS RUNNING FOR THE ALARM";

    /// <summary>Seconds before the player is told again how many still know them. A first guess.</summary>
    public float TellAgainSeconds { get; init; } = 8f;
}

/// <summary>
/// Somebody who runs for it while the player clears the way (RESCUE): <see cref="OverwatchDef"/> from its other end. They go along one
/// stretch after another, and stop short of anybody still on his feet; men come at them, and if one of them gets there, that is that.
/// </summary>
/// <param name="Who">The runner's figure. It has no role and no guard's mind.</param>
/// <param name="Rooms">Ids of the rooms the player shoots from: they set off once the cells are open and the player is in one.</param>
/// <param name="Stretches">The stretches, in order.</param>
/// <param name="Objective">The id of the <see cref="ObjectiveKind.Hold"/> objective that is done when they are across.</param>
public sealed record WallRunDef(string Who, string[] Rooms, WallStretch[] Stretches, string Objective)
{
    /// <summary>The id of the same person before they set off, or null: somebody in a cell, who goes out with the rest. Shot by the player, that is the end too.</summary>
    public string? WhoBefore { get; init; }

    /// <summary>The id of another that is done with it, or null: that nobody reached them.</summary>
    public string? AlsoDone { get; init; }

    /// <summary>How fast they run, in metres a second, and how far short of a man they stop. First guesses.</summary>
    public float Speed { get; init; } = 3.6f;

    /// <inheritdoc cref="Speed"/>
    public float StopsShort { get; init; } = 20f;

    /// <summary>How fast the men come, on each clearance, and seconds from one setting out to the next. First guesses.</summary>
    public float[] MenSpeed { get; init; } = [0.85f, 1.25f, 1.55f];

    /// <inheritdoc cref="MenSpeed"/>
    public float Between { get; init; } = 2.5f;

    /// <summary>How near is there, in metres; and how long the runner holds out then, on each clearance, in seconds. First guesses.</summary>
    public float ReachMetres { get; init; } = 6f;

    /// <inheritdoc cref="ReachMetres"/>
    public float[] HoldsOut { get; init; } = [9f, 2.5f, 0.8f];

    /// <summary>What the player says as the scope first rests on each of them; the last is kept for the last.</summary>
    public string[] Lines { get; init; } = [];

    /// <summary>The cue that has to have been said before any of those, by its line, or null.</summary>
    public string? LinesAfter { get; init; }

    /// <summary>What the screen says as somebody gets there; why the mission was lost then; and why, if the player shot the runner.</summary>
    public string ReachedMessage { get; init; } = "ONE OF THEM IS ON EAGLET";

    /// <inheritdoc cref="ReachedMessage"/>
    public string Why { get; init; } = "THEY REACHED EAGLET";

    /// <inheritdoc cref="ReachedMessage"/>
    public string ShotWhy { get; init; } = "YOU SHOT EAGLET";
}

/// <summary>One stretch of a runner's way (<see cref="WallRunDef"/>).</summary>
/// <param name="Way">The points they run through, in plan.</param>
/// <param name="Men">The ids of the guards who come at them. Nowhere until it begins; each then starts where the level put him.</param>
/// <param name="ComeBy">The point in plan the men come through first.</param>
public sealed record WallStretch(Vector2[] Way, string[] Men, Vector2 ComeBy);
