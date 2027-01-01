namespace SilverSight.Sim.Achievements;

/// <summary>How much of an achievement is shown before it has been earned. Everything is shown once it has been, or once its mission has been closed.</summary>
public enum Reveal
{
    /// <summary>Its name and what it is for.</summary>
    Open,

    /// <summary>Its name, and not what it is for: that would give something away, or take the fun out of finding it.</summary>
    Titled,

    /// <summary>Only that there is one: even the name would say what happens.</summary>
    Hidden,
}

/// <summary>Something done well, or badly enough to be worth remembering (R68).</summary>
/// <param name="Id">The name it is kept under in a save file. Never change one.</param>
/// <param name="Act">Which act it belongs to, or 0 for any mission at all.</param>
/// <param name="Level">The level it can be earned in, or null for one that is not any single mission's.</param>
/// <param name="Name">What it is called, in capitals.</param>
/// <param name="For">What it is for, as a sentence without its full stop.</param>
/// <param name="Reveal">How much of it shows beforehand.</param>
public sealed record Achievement(string Id, int Act, string? Level, string Name, string For, Reveal Reveal = Reveal.Open);
