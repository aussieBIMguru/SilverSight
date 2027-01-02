namespace SilverSight.Sim.Gear;

/// <summary>What a device is doing.</summary>
public enum DeviceState
{
    /// <summary>Working as it should.</summary>
    Working,
    /// <summary>No power, or its wire cut. A breaker box can bring it back if power was all it lacked.</summary>
    Off,
    /// <summary>A camera blinded by the jammer for a while.</summary>
    Jammed,
    /// <summary>Shot or blown up. It never works again.</summary>
    Broken,
}

/// <summary>What a panel that waits to be asked for is doing (<see cref="World.AskedDef"/>).</summary>
public enum PanelCall
{
    /// <summary>It isn't one of those.</summary>
    None,
    /// <summary>Nobody has asked, or it is too late: it does nothing.</summary>
    Asleep,
    /// <summary>Somebody is waiting for it to be worked.</summary>
    Wanted,
    /// <summary>It was worked in time.</summary>
    Answered,
}

/// <summary>What changes about one device while the level runs.</summary>
public sealed class DeviceStatus
{
    /// <summary>What it is doing.</summary>
    public DeviceState State { get; internal set; }

    /// <summary>How far through being used it is, 0..1. Long jobs keep their progress if you let go.</summary>
    public float Progress { get; internal set; }

    /// <summary>
    /// For a terminal: how far its files have been copied, 0..1. Kept apart from <see cref="Progress"/>, which
    /// is the hold to sit down, so a copy half done is still half done when you get up and come back.
    /// </summary>
    public float Copy { get; internal set; }

    /// <summary>For a reader or lock: true once it has opened its door.</summary>
    public bool Opened { get; internal set; }

    /// <summary>For a camera: which way it points now, in radians.</summary>
    public float Yaw { get; internal set; }

    /// <summary>For a camera: how sure it is that it sees someone, 0..1. At 1 it raises the alarm.</summary>
    public float Seen { get; internal set; }

    /// <summary>For a camera: seconds of jamming left.</summary>
    public float JamLeft { get; internal set; }

    /// <summary>True when its wire was cut by hand, which a breaker can't undo.</summary>
    public bool Cut { get; internal set; }

    /// <summary>For a safe: how many of its numbers have been set. Kept if you get up and come back.</summary>
    public int Stage { get; internal set; }

    /// <summary>For a plant spot: true once its gadget is on it.</summary>
    public bool Planted { get; internal set; }

    /// <summary>For a planted charge: seconds to the bang. For a planted copier: seconds until it has finished.</summary>
    public float Timer { get; internal set; }

    /// <summary>For a planted copier: true when it has finished and waits to be collected.</summary>
    public bool Ready { get; internal set; }

    /// <summary>For a gadget's spot: true where the difficulty has no use for it (<c>DeviceDef.From</c>).</summary>
    public bool LeftOut { get; internal set; }

    /// <summary>True for something that has not been brought into the level yet (<c>MoverDef.BringsDevices</c>): nobody sees it or works it.</summary>
    public bool NotHereYet { get; internal set; }

    /// <summary>For a panel somebody on the radio may ask the player to work (<see cref="World.AskedDef"/>): whether it is wanted.</summary>
    public PanelCall Call { get; internal set; }

    internal float BeepIn;
    internal float QuietFor;

    /// <summary>For a breaker box that restores itself: seconds until its power comes back.</summary>
    internal float RestoreLeft;
    internal int Door = -1;
    internal int Room = -1;
}

/// <summary>What pressing Use would do right now: the one prompt on screen.</summary>
/// <param name="Text">What it says, or empty for nothing in reach.</param>
/// <param name="Progress">How far through a job that takes time, 0..1.</param>
/// <param name="Possible">False when it names something you lack ("Needs amber card").</param>
public readonly record struct UsePrompt(string Text, float Progress, bool Possible)
{
    /// <summary>Nothing in reach.</summary>
    public static UsePrompt None => new(string.Empty, 0f, false);
}

/// <summary>What a device has to say to a press of Use.</summary>
internal enum UseAnswer
{
    /// <summary>
    /// Nothing: it has been used already, or isn't something you use. It may still say a word ("UNLOCKED"),
    /// but it doesn't take the press, so a door or a button beside it still gets it.
    /// </summary>
    Nothing,
    /// <summary>It would work if you had what it asks for. It takes the press, to say no.</summary>
    Lacking,
    /// <summary>It can be worked now.</summary>
    Possible,
}
