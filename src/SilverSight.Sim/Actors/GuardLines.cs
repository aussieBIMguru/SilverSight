namespace SilverSight.Sim.Actors;

/// <summary>
/// What guards say. Shown as text, and spoken if a clip of the line has been made (tools/voicegen); if not, the
/// voice is a garbled synth. Each
/// moment has a few lines, taken in turn. All original, dry, and nothing that needs the story.
/// </summary>
public static class GuardLines
{
    /// <summary>Notice 0.35: something caught his eye.</summary>
    public static readonly string[] Curious = ["Hm?", "What was that?", "Something moved."];

    /// <summary>Notice 0.7: he is coming to look.</summary>
    public static readonly string[] Suspicious = ["Who's there?", "Show yourself.", "Someone there?"];

    /// <summary>To someone he takes for a guest or a passenger who is where they may not be: said once, before anything else.</summary>
    public static readonly string[] Trespass = ["This part is private. Back the way you came, please.", "You can't be in here. Out, please.", "Not through here. Go back, please."];

    /// <summary>Spotted.</summary>
    public static readonly string[] Spotted = ["Intruder!", "You there! Stop!", "Hold it!"];

    /// <summary>Lost sight of someone he had spotted, after searching.</summary>
    public static readonly string[] Lost = ["Lost him.", "Gone. Keep your eyes open.", "He's about somewhere."];

    /// <summary>Searched with real cause and found nothing.</summary>
    public static readonly string[] NothingHere = ["Nothing here.", "All clear. For now.", "Whoever it was, he's gone."];

    /// <summary>A small suspicion that came to nothing.</summary>
    public static readonly string[] Nothing = ["Must be the wind.", "Rats again.", "Seeing things."];

    /// <summary>Found a body, or someone out cold.</summary>
    public static readonly string[] Body = ["Man down!", "Over here! He's down!", "We've a man down!"];

    /// <summary>Held at gunpoint.</summary>
    public static readonly string[] HandsUp = ["All right. All right.", "Easy. Don't shoot.", "Steady. I'm not moving."];

    /// <summary>Hit by one of his own side.</summary>
    public static readonly string[] WatchIt = ["Watch it!", "That's me, you fool!", "Mind your fire!"];

    /// <summary>Heard gunfire and is going to look.</summary>
    public static readonly string[] Gunfire = ["That's gunfire, over there!", "Shots! That way!", "That was a shot."];

    /// <summary>On seeing a grenade land near him.</summary>
    public static readonly string[] GrenadeSeen = ["Grenade!", "Everybody, get back!", "Down!"];

    /// <summary>On seeing the pin of a grenade come out in an aeroplane (PLANE; the words are Gavin's).</summary>
    public static readonly string[] PinPulled = ["What the hell are you doing? You'll kill us all!"];

    /// <summary>Before throwing one of his own.</summary>
    public static readonly string[] GrenadeOut = ["Grenade out!", "Flush him out!", "Fire in the hole!"];

    /// <summary>What two guards say to each other at a post: two voices, a line each in turn.</summary>
    public static readonly string[][] Chats =
    [
        [
            "Stew again tonight.",
            "It was stew last night.",
            "That was soup. Tonight they leave the water out.",
            "I'll take the soup.",
        ],
        [
            "Can't feel my hands.",
            "You said that yesterday.",
            "Couldn't feel them yesterday either.",
            "Then you've lost nothing.",
        ],
        [
            "Whose turn on the night watch?",
            "Yours.",
            "It was mine on Tuesday.",
            "And it's yours again. Somebody likes you.",
        ],
        [
            "He was round again with his clipboard.",
            "What did he want?",
            "Boots. He looked at my boots for a full minute.",
            "Then polish them and he'll look at mine.",
        ],
        [
            "Hear the supply boat's late.",
            "It's always late.",
            "This is late for late.",
            "Then it's stew for the rest of the week.",
        ],
        [
            "My radio's dead again.",
            "Batteries?",
            "New yesterday. It's the damp.",
            "Everything out here is the damp.",
        ],
    ];
}
