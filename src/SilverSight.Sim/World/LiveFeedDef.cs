using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>
/// A television camera and the screens that show what it sees, as it happens (CHAMBERS, R44; Gavin: "it
/// shows the live feed behind as well on it playing"). The picture is the level itself, drawn a second
/// time from the camera. Only looked at: it stops nobody and no bullet.
/// </summary>
/// <param name="Lens">Where the camera's lens is: inside a room.</param>
/// <param name="Subject">The id of the figure it is kept on. It turns with them as they walk.</param>
public sealed record LiveFeedDef(Vector3 Lens, string Subject)
{
    /// <summary>The screens it is shown on.</summary>
    public LiveScreenDef[] Screens { get; init; } = [];

    /// <summary>Scenes to go between in turn, in place of the one lens and its subject. Empty for a camera kept on somebody.</summary>
    public FeedCutDef[] Cuts { get; init; } = [];

    /// <summary>How long each of <see cref="Cuts"/> is up. A first guess.</summary>
    public float CutSeconds { get; init; } = 5f;

    /// <summary>When the first of <see cref="Cuts"/> goes up, in seconds of the level's own time. Until then it is waiting to begin.</summary>
    public float CutsFrom { get; init; }

    /// <summary>True for a film that is shown once and stays on its last scene, rather than going round.</summary>
    public bool Once { get; init; }

    /// <summary>The picture's size in its own pixels, across: coarse, as such a screen was, and finer where one is meant to walk up to it. Its height follows, at sixteen to nine.</summary>
    public int PixelsWide { get; init; } = 144;

    /// <summary>How brightly the screens show it: the light in a dark hall, or less in a white room. First guesses.</summary>
    public float Glow { get; init; } = 1.7f;

    /// <summary>How much it takes in from top to bottom, in degrees: head and shoulders to a whole stage. A first guess.</summary>
    public float ViewDegrees { get; init; } = 34f;

    /// <summary>How far above their feet it is aimed, in metres.</summary>
    public float AimHeight { get; init; } = 1.35f;
}

/// <summary>One screen of a <see cref="LiveFeedDef"/>.</summary>
/// <param name="Id">Stable name.</param>
/// <param name="Room">The id of the room it hangs in.</param>
/// <param name="Centre">The middle of its face.</param>
/// <param name="Faces">Which way its face looks, in plan (X, Z): a unit vector out from the wall it is on.</param>
/// <param name="Width">How wide it is, in metres. Its height follows, at sixteen to nine.</param>
public sealed record LiveScreenDef(string Id, string Room, Vector3 Centre, Vector2 Faces, float Width)
{
    /// <summary>The id of the pane of glass over its face, or null: with that shot out, the screen is dead.</summary>
    public string? Pane { get; init; }

    /// <summary>The id of the power cut (<see cref="PowerCutDef"/>) that puts it out, or null if it has a supply of its own.</summary>
    public string? DiesWith { get; init; }
}