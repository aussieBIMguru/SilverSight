namespace SilverSight.Game.Screens;

/// <summary>The closing credits' scenes, Act One's (R37) and then Act Two's (R59), each in the order they play.</summary>
public enum ReelScene
{
    /// <summary>The Meridian's mark is drawn on black and cut in two.</summary>
    Mark,
    /// <summary>Two spies shooting at each other across a split picture.</summary>
    Duel,
    /// <summary>Sparrows going past, over the wires.</summary>
    Sparrows,
    /// <summary>A yin and yang of two agents: whose side is anybody on.</summary>
    Halves,
    /// <summary>Bullets on the march, and devices counting down.</summary>
    Devices,
    /// <summary>Missiles launching. The first colour in the reel.</summary>
    Missiles,
    /// <summary>Money piling up while bombs go off.</summary>
    Money,
    /// <summary>The volcano.</summary>
    Volcano,
    /// <summary>The mark again, and the credit that sums it up.</summary>
    Everything,
    /// <summary>What the game is a homage to.</summary>
    Homage,
    /// <summary>The game's name.</summary>
    Name,

    /// <summary>Act Two's first: the mark drawn in frost, and cracked.</summary>
    Frost,
    /// <summary>Two birds crossing over the ice.</summary>
    TwoBirds,
    /// <summary>A pack of the agency's own cards, dealt face up.</summary>
    Cards,
    /// <summary>The long table, with fewer at it every bar.</summary>
    Chairs,
    /// <summary>A holiday, and what came over the headland.</summary>
    Holiday,
    /// <summary>A cell, a window, and somebody upside down outside it.</summary>
    Prison,
    /// <summary>Rockets leaving, and the clouds they leave filling the picture.</summary>
    Clouds,
    /// <summary>A plane taking off, and what goes off behind it. The first red in Act Two's reel.</summary>
    Blast,
    /// <summary>Both agents' marks as one, and the credit that sums it up.</summary>
    Together,
    /// <summary>What the game is a homage to, over the plane going home.</summary>
    Dawn,
    /// <summary>The game's name, and who will return.</summary>
    Return,
}

/// <summary>One credit.</summary>
/// <param name="Role">What was done.</param>
/// <param name="Name">Who did it.</param>
public sealed record ReelCredit(string Role, string Name);

/// <summary>Where a scene stands in its reel.</summary>
/// <param name="Scene">Which.</param>
/// <param name="Bar">The bar it starts on.</param>
/// <param name="Bars">How many bars it lasts.</param>
/// <param name="Hits">Beats from its start at which something goes off: seen in the picture and struck in the music.</param>
/// <param name="Credits">Its credits, in pairs: one pair every <see cref="CreditsReel.PairBars"/> bars.</param>
public sealed record ReelPart(ReelScene Scene, int Bar, int Bars, IReadOnlyList<float> Hits, IReadOnlyList<ReelCredit> Credits)
{
    /// <summary>The beat it starts on.</summary>
    public float StartBeat => Bar * CreditsReel.BeatsPerBar;

    /// <summary>How many beats it lasts.</summary>
    public float Beats => Bars * CreditsReel.BeatsPerBar;

    /// <summary>Seconds a beat of its reel lasts.</summary>
    public float BeatSeconds { get; init; }

    /// <summary>Beats after a pair's first credit that its second lands.</summary>
    public float SecondCreditBeats { get; init; }
}

/// <summary>
/// An act's closing credits as a timeline (R37, R59): what is on when, in bars and beats. The picture
/// (<see cref="ReelPainter"/>) and the music (<c>Music.RenderCredits</c>) both read it and nothing else,
/// so a shot seen is a drum heard, and moving one moves both. Pure, so it is tested.
/// </summary>
public sealed partial class CreditsReel
{
    /// <summary>Beats in a bar.</summary>
    public const int BeatsPerBar = 4;

    /// <summary>Bars a pair of credits is up for. The first lands on the pair's first beat, the second <see cref="ReelPart.SecondCreditBeats"/> later.</summary>
    public const int PairBars = 2;

    /// <summary>The most letters a role may have, so that it fits a 4:3 picture and the shape it is set in.</summary>
    public const int LongestRole = 32;

    private const string Gavin = "GAVIN NICHOLLS", Claude = "CLAUDE CODE";

    /// <summary>What the game is a homage to: the games Gavin asked to have named (26 Dec 2026).</summary>
    public static IReadOnlyList<string> Homage { get; } = ["A HOMAGE", "HEAVILY INSPIRED BY 90'S", "NINTENDO 64 MAINSTAYS SUCH AS", "PERFECT DARK", "AND", "GOLDENEYE"];

    /// <summary>
    /// Whose those things are, on the card after it (Gavin, 26 Dec 2026): each thing, and who to thank for it.
    /// The notices file says it in full.
    /// </summary>
    public static IReadOnlyList<ReelCredit> Thanks { get; } =
    [
        new("GOLDENEYE 007 AND PERFECT DARK", "RARE"),
        new("THE NINTENDO 64", "NINTENDO"),
        new("THE WORLD OF JAMES BOND", "IAN FLEMING"),
    ];

    /// <summary>What is said under <see cref="Thanks"/>, so that nobody takes the homage for a licence, nor anybody in the story for themselves.</summary>
    public static IReadOnlyList<string> NotAffiliated { get; } = ["SILVERSIGHT IS NOT AFFILIATED", "WITH OR ENDORSED BY ANY OF THEM", "PEOPLE AND EVENTS ARE FICTITIOUS"];

    /// <summary>What Act One's says under the name where there is an Act Two to play (Gavin, 31 Dec 2026; "ACT 2 UNLOCKED" before that).</summary>
    public const string ActTwoLine = "THE STORY CONTINUES IN ACT 2";

    /// <summary>The scenes that say what the game is a homage to, and the ones with its name on: one of each to a reel.</summary>
    public static bool IsName(ReelScene scene) => scene is ReelScene.Name or ReelScene.Return;

    /// <summary>Act One's credits.</summary>
    public static CreditsReel ActOne { get; } = new(120f, 2f, 9f, "SPARROW WILL BE BACK, TOKENS PERMITTING.", OneScenes());

    /// <summary>Act Two's credits: quicker, so that thirty-six silly ones fit in two minutes.</summary>
    public static CreditsReel ActTwo { get; } = new(132f, 1f, 12f, "THE REGISTRY WILL RETURN IN ACT 3", TwoScenes());

    /// <summary>An act's credits.</summary>
    public static CreditsReel Of(int act) => act == 2 ? ActTwo : ActOne;

    private CreditsReel(float tempo, float secondCreditBeats, float thanksBeat, string lastLine, (ReelScene Scene, int Bars, float[] Hits, ReelCredit[] Credits)[] scenes)
    {
        Tempo = tempo;
        ThanksBeat = thanksBeat;
        LastLine = lastLine;
        ReelPart[] parts = new ReelPart[scenes.Length];
        int bar = 0;
        for (int i = 0; i < scenes.Length; i++)
        {
            parts[i] = new ReelPart(scenes[i].Scene, bar, scenes[i].Bars, scenes[i].Hits, scenes[i].Credits) { BeatSeconds = BeatSeconds, SecondCreditBeats = secondCreditBeats };
            bar += scenes[i].Bars;
        }

        Parts = parts;
        Seconds = bar * BeatsPerBar * BeatSeconds;
    }

    /// <summary>Beats a minute. First guesses, unheard.</summary>
    public float Tempo { get; }

    /// <summary>Seconds a beat lasts.</summary>
    public float BeatSeconds => 60f / Tempo;

    /// <summary>The beat of the homage's scene on which <see cref="Thanks"/> takes the place of <see cref="Homage"/>.</summary>
    public float ThanksBeat { get; }

    /// <summary>The line under the name, at the very end.</summary>
    public string LastLine { get; }

    /// <summary>The scenes, end to end.</summary>
    public IReadOnlyList<ReelPart> Parts { get; }

    /// <summary>Seconds the whole reel lasts.</summary>
    public float Seconds { get; }

    /// <summary>The part with a scene in it. The scene must be one of this act's.</summary>
    public ReelPart PartOf(ReelScene scene) => Parts[scene - Parts[0].Scene];

    /// <summary>What is playing at a moment, and how many beats into it: the last part, once the reel is over.</summary>
    public ReelPart At(float seconds, out float beats)
    {
        float beat = MathF.Max(0f, seconds) / BeatSeconds;
        int at = Parts.Count - 1;
        while (at > 0 && Parts[at].StartBeat > beat)
        {
            at--;
        }

        beats = beat - Parts[at].StartBeat;
        return Parts[at];
    }

    /// <summary>
    /// A part's credit that is up at a moment, first or second of its pair; null for none.
    /// <paramref name="since"/> is how many beats it has been up.
    /// </summary>
    public static ReelCredit? CreditAt(ReelPart part, float beats, int slot, out float since)
    {
        const float pairBeats = PairBars * BeatsPerBar;
        int pair = (int)(beats / pairBeats), index = pair * 2 + slot;
        since = beats - pair * pairBeats - slot * part.SecondCreditBeats;
        return since >= 0f && index < part.Credits.Count ? part.Credits[index] : null;
    }

    /// <summary>Beats since something last went off in a part; a large number before the first.</summary>
    public static float SinceHit(ReelPart part, float beats)
    {
        float since = 1000f;
        for (int i = 0; i < part.Hits.Count && part.Hits[i] <= beats; i++)
        {
            since = beats - part.Hits[i];
        }

        return since;
    }
}
