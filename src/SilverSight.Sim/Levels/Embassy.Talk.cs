using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What the reception says to you in passing (play-test: "guests randomly say lines to you if youre near
// them, like the cloakroom guy"). None of it matters, and three of the lines are worth hearing: the
// smoking room's, the attendant's about the coats, and the waiters' about the upper floor.
public static partial class Embassy
{
    /// <summary>Who says what while the evening is quiet.</summary>
    private static readonly SmallTalkDef[] SmallTalk =
    [
        new(["guest.b1", "guest.b3", "guest.b5", "guest.b7", "guest.b8", "guest.h2", "guest.t1", "guest.turn.1"],
        [
            "Have you tried the sturgeon? Don't.",
            "Lovely evening. A shade too many grey suits for my taste.",
            "Forgive me, have we met? Geneva, perhaps.",
            "I asked to see the library and was walked back down the stairs. Private, they said.",
            "Splendid house. One wonders who pays for the candles.",
            "If you want the minister, he went home. If you want his opinions, I have them all.",
        ]),
        new(["guest.b2", "guest.b4", "guest.b6", "guest.b9", "guest.h1", "guest.t2", "guest.turn.2"],
        [
            "That pianist has played the same waltz three times.",
            "You look as if you would rather be somewhere else. So would I.",
            "Do tell me you are not in shipping. Everyone here is in shipping.",
            "The garden is the only place one can breathe.",
        ]),
        new(["guest.s1", "guest.s2", "guest.s3", "guest.s4", "hall.sitter", "terrace.sitter", "guest.t3"],
        [
            "My wife says we leave at midnight. She said that at ten.",
            "Sit down, do. Nobody minds who sits where after nine.",
            "I was told there would be dancing. I was not told by whom.",
        ]),
        new(["guest.f1", "guest.f2", "cards.w", "cards.e"],
        [
            "Close the door, would you? The music carries.",
            "The ambassador does his thinking in this room. After the brandy, mostly.",
            "Thirty years in the service, and they sit me by the fire.",
        ]),
        new(["guest.d1", "guest.d2", "guest.d3"],
        [
            "The soup has been and gone, I'm afraid.",
            "Try the pears. Leave the cheese to braver men.",
        ]),
        new([GreyMan], ["Good evening."]),
        new(["ambassador"], ["Delighted you could come. Do forgive me, I am wanted everywhere at once."]),
        new(["waiter.buffet", "waiter.dining", "waiter.tray"],
        [
            "Champagne? It is the good one until eleven.",
            "The buffet is open, and the terrace is cold.",
            "The cloakroom is off the hall, on the left as you came in.",
            "Guests are asked to keep to the ground floor this evening.",
        ]),
        new(["attendant"],
        [
            "Your ticket when you leave, and not before.",
            "Coats on the rail, hats above. I have never lost a thing.",
            "Nothing to leave? Then I have nothing to give you.",
            "People leave the oddest things behind the coats.",
        ]),
        new(["pianist", "violinist", "cellist", "bassist"],
        [
            "Requests are a matter for the ambassador.",
            "We stop at midnight, and not a bar sooner.",
        ]),

        // Said only to a waiter: a guest in the kitchen has no cover there, and nobody chats to him.
        new(["cook", "maid", "waiter.kitchen"],
        [
            "Trays go up the back stair, not through the hall.",
            "You're new. Keep out of the cellar, the wine is counted.",
            "Mind the floor, it has only just been done.",
        ]),
    ];
}
