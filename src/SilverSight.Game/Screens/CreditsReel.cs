namespace SilverSight.Game.Screens;

/// <summary>The closing credits' scenes, in the order they play (R37).</summary>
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
}

/// <summary>One credit.</summary>
/// <param name="Role">What was done.</param>
/// <param name="Name">Who did it.</param>
public sealed record ReelCredit(string Role, string Name);

/// <summary>Where a scene stands in the reel.</summary>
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
}

/// <summary>
/// The closing credits as a timeline (R37): what is on when, in bars and beats. The picture
/// (<see cref="ReelPainter"/>) and the music (<c>Music.RenderCredits</c>) both read it and nothing else,
/// so a shot seen is a drum heard, and moving one moves both. Pure, so it is tested.
/// </summary>
public static class CreditsReel
{
    /// <summary>Beats a minute. 120, so that a beat is half a second and a bar is two. A first guess, unheard.</summary>
    public const float Tempo = 120f;

    /// <summary>Beats in a bar.</summary>
    public const int BeatsPerBar = 4;

    /// <summary>Seconds a beat lasts.</summary>
    public const float BeatSeconds = 60f / Tempo;

    /// <summary>Bars a pair of credits is up for. The first lands on the pair's first beat, the second <see cref="SecondCreditBeats"/> later.</summary>
    public const int PairBars = 2;

    /// <inheritdoc cref="PairBars"/>
    public const float SecondCreditBeats = 2f;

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

    /// <summary>What is said under <see cref="Thanks"/>, so that nobody takes the homage for a licence.</summary>
    public static IReadOnlyList<string> NotAffiliated { get; } = ["SILVERSIGHT IS NOT AFFILIATED", "WITH OR ENDORSED BY ANY OF THEM"];

    /// <summary>The beat of the homage's scene on which <see cref="Thanks"/> takes the place of <see cref="Homage"/>.</summary>
    public const float ThanksBeat = 9f;

    /// <summary>The line under the name, at the very end.</summary>
    public const string LastLine = "SPARROW WILL BE BACK, TOKENS PERMITTING.";

    /// <summary>What it says instead where there is an Act Two to play (Gavin, 27 Dec 2026).</summary>
    public const string ActTwoLine = "ACT 2 UNLOCKED";

    /// <summary>The scenes, end to end.</summary>
    public static IReadOnlyList<ReelPart> Parts { get; } = Laid(
        (ReelScene.Mark, 4, [8f], []),
        (ReelScene.Duel, 6, [0f, 2f, 8f, 10f, 16f, 18f, 20f, 21f, 22f, 23f],
        [
            new("DIRECTED BY", Gavin), new("IDEAS BY", Gavin),
            new("BRIEFING BY", Gavin), new("HUMAN TESTING BY", Gavin),
            new("CODING BY", Claude), new("DEVELOPMENT BY", Claude),
        ]),
        (ReelScene.Sparrows, 6, [0f, 8f, 16f],
        [
            new("GRAPHICS BY", Claude), new("SOUND AND MUSIC BY", Claude),
            new("TESTING BY", Claude), new("GAMEPLAY BY", Claude),
            new("STUNT COORDINATION BY", Claude), new("CATERING BY", Claude),
        ]),

        // Each pair is one of each: a thing Gavin did, and Claude's side of it.
        (ReelScene.Halves, 6, [0f, 2f, 8f, 10f, 16f, 18f],
        [
            new("HAVING EYES", Gavin), new("NEVER ONCE SEEING IT MOVE", Claude),
            new("HAVING EARS", Gavin), new("COMPOSING WITHOUT ANY", Claude),
            new("GOING TO BED", Gavin), new("CARRYING ON REGARDLESS", Claude),
        ]),
        (ReelScene.Devices, 6, [0f, 2f, 8f, 10f, 16f, 18f],
        [
            new("WEAPONS HANDLING, WITHOUT HANDS", Claude), new("GUNS THAT WENT PEW PEW", Claude),
            new("SAYING THEY WENT PEW PEW", Gavin), new("BUGS BY", Claude),
            new("BUG FIXES BY", Claude), new("BUGS IN THE BUG FIXES BY", Claude),
        ]),
        (ReelScene.Missiles, 6, [0f, 8f, 16f],
        [
            new("ROCKET SCIENCE BY", Claude), new("NOT A ROCKET SCIENTIST", Gavin),
            new("COUNTING BACKWARDS FROM TEN", Claude), new("WRITING 2,900 TESTS", Claude),
            new("READING 2,900 TESTS", "NOBODY"), new("SUPERVISING CLAUDE CODE", Claude),
        ]),
        (ReelScene.Money, 6, [0f, 2f, 4f, 6f, 8f, 10f, 12f, 14f, 16f, 18f, 20f, 22f],
        [
            new("FINANCED BY", "GAVIN'S WALLET"), new("TOKENS SPENT BY", Claude),
            new("EXPLOSIONS BY", Claude), new("LARGER EXPLOSIONS BY", Claude),
            new("INSURANCE", "DECLINED"), new("THE DOOR THAT WENT SKY HIGH", Claude),
        ]),
        (ReelScene.Volcano, 6, [0f, 8f, 16f, 20f],
        [
            new("VOLCANO WRANGLER", Claude), new("MR PEMBERTON'S OTHER ARM", Claude),
            new("GRAVITY AND LAVA", Claude), new("CLAUDE CODE PLAYED BY", Claude),
            new("THIS CREDIT", Claude), new("THE NEXT CREDIT", "ALSO CLAUDE CODE"),
        ]),
        (ReelScene.Everything, 4, [0f], [new("PRETTY MUCH EVERYTHING BY", Claude)]),
        (ReelScene.Homage, 6, [0f], []),
        (ReelScene.Name, 4, [0f], []));

    /// <summary>Seconds the whole reel lasts.</summary>
    public static float Seconds { get; } = (Parts[^1].StartBeat + Parts[^1].Beats) * BeatSeconds;

    /// <summary>The part with a scene in it.</summary>
    public static ReelPart PartOf(ReelScene scene) => Parts[(int)scene];

    /// <summary>What is playing at a moment, and how many beats into it: the last part, once the reel is over.</summary>
    public static ReelPart At(float seconds, out float beats)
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
        since = beats - pair * pairBeats - slot * SecondCreditBeats;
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

    private static ReelPart[] Laid(params (ReelScene Scene, int Bars, float[] Hits, ReelCredit[] Credits)[] scenes)
    {
        ReelPart[] parts = new ReelPart[scenes.Length];
        int bar = 0;
        for (int i = 0; i < scenes.Length; i++)
        {
            parts[i] = new ReelPart(scenes[i].Scene, bar, scenes[i].Bars, scenes[i].Hits, scenes[i].Credits);
            bar += scenes[i].Bars;
        }

        return parts;
    }
}
