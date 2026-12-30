namespace SilverSight.Game.Screens;

// Who is credited with what, scene by scene. The first ten are Gavin's and the same in both acts; the silly ones are each act's own.
public sealed partial class CreditsReel
{
    private static (ReelScene, int, float[], ReelCredit[])[] OneScenes() =>
    [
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
        (ReelScene.Name, 4, [0f], []),
    ];

    // Gavin, 31 Dec 2026: "same credits, but maybe for the sillier ones customize them to suit the act vs redoing them, e.g. stunt coordinator
    // and onwards can change. The pretty much everything by claude can change to LITERALLY EVERYTHING maybe".
    private static (ReelScene, int, float[], ReelCredit[])[] TwoScenes() =>
    [
        (ReelScene.Frost, 4, [8f], []),
        (ReelScene.TwoBirds, 6, [0f, 8f, 16f],
        [
            new("DIRECTED BY", Gavin), new("IDEAS BY", Gavin),
            new("BRIEFING BY", Gavin), new("HUMAN TESTING BY", Gavin),
            new("CODING BY", Claude), new("DEVELOPMENT BY", Claude),
        ]),
        (ReelScene.Cards, 4, [0f, 1f, 4f, 8f, 9f, 12f],
        [
            new("GRAPHICS BY", Claude), new("SOUND AND MUSIC BY", Claude),
            new("TESTING BY", Claude), new("GAMEPLAY BY", Claude),
        ]),
        (ReelScene.Chairs, 4, [0f, 4f, 8f, 12f],
        [
            new("GRAMMAR CORRECTED BY", "MR STROUD"), new("IT IS 'FEWER', NOT 'LESS'", "ALSO MR STROUD"),
            new("WHO THIS CREDIT IS FOR", "'WHOM', SURELY"), new("MR STROUD'S CHAIR", "NOW VACANT"),
        ]),
        (ReelScene.Holiday, 8, [0f, 8f, 12f, 16f, 20f, 24f, 28f],
        [
            new("HOLIDAY CUT SHORT BY", "HELICOPTERS"), new("AND THEN BY", "BOATS"),
            new("SUN CREAM", "UNOPENED"), new("SPARROW'S ANNUAL LEAVE", "STILL OWED"),
            new("DECKCHAIRS HARMED", "ONE"), new("WATERFALL PLUMBING BY", Claude),
            new("OUT OF OFFICE REPLY BY", "SPARROW"), new("HOLIDAY REFUNDED TO", "GAVIN'S WALLET"),
        ]),
        (ReelScene.Prison, 8, [0f, 8f, 16f, 24f, 28f],
        [
            new("EARPIECE UNDER THE DOOR BY", "ROOM SERVICE"), new("CASTLE HEATING BY", "NOBODY"),
            new("NIGHT SHIFT COMPLAINTS BY", "HENCHMAN NO. 4"), new("OVERTIME, UNPAID", "HENCHMAN NO. 7"),
            new("HELMETS THAT DON'T HELP", "HENCHMAN NO. 9"), new("DENTAL PLAN", "THERE ISN'T ONE"),
            new("CELL DOORS OPENED BY", "SPARROW"), new("CREDIT FOR IT TAKEN BY", "NO COMMENT"),
        ]),
        (ReelScene.Clouds, 8, [0f, 4f, 8f, 12f, 16f, 20f, 24f],
        [
            new("ROCKETS CALMED DOWN BY", "MR QUILL"), new("ELEVEN LOCKS BY", "ALSO MR QUILL"),
            new("TESTED FIRST ON", "MR PEMBERTON"), new("MR PEMBERTON'S DIALOGUE", "THREE WORDS"),
            new("CLOUDS BY", Claude), new("GOING VIRAL", "NOT LIKE THIS"),
            new("MOPPING UP BY", "NOBODY YET"), new("ICE CAP REPLACEMENT", "ON BACK ORDER"),
        ]),

        // Two bars of runway in the ice's colours, and then it goes off.
        (ReelScene.Blast, 8, [0f, 8f, 16f, 24f],
        [
            new("PILOT", "SPARROW"), new("PILOT'S LICENCE", "EXPIRED"),
            new("EXPLOSIONS BY", Claude), new("MUCH LARGER EXPLOSIONS BY", "ALSO CLAUDE CODE"),
            new("REAR RAMP LEFT OPEN BY", "EAGLE"), new("NOT LOOKING BACK AT IT", "SPARROW"),
            new("WRITING 5,300 TESTS", Claude), new("READING 5,300 TESTS", "STILL NOBODY"),
        ]),
        (ReelScene.Together, 4, [0f], [new("LITERALLY EVERYTHING BY", Claude)]),
        (ReelScene.Dawn, 8, [0f], []),
        (ReelScene.Return, 4, [0f], []),
    ];
}
