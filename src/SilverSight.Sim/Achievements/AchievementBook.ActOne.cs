using static SilverSight.Sim.Achievements.Reveal;

namespace SilverSight.Sim.Achievements;

public static partial class AchievementBook
{
    private static IReadOnlyList<Achievement> ActOne =>
    [
        One("barracks", "tourist", "YOU'RE A TOURIST", "Pick up the disguise after you have opened the safe"),
        One("barracks", "silent", "SILENT BUT NOT DEADLY", "Finish without being seen or killing anybody"),
        One("barracks", "bed", "BACK TO BED", "Knock out the commandant while he sleeps"),

        One("train", "pot", "A WATCHED POT NEVER BOILS", "Finish without letting off the Travelling Kettle"),
        One("train", "commute", "DAILY COMMUTE", "Sit down as a passenger"),
        One("train", "goose", "GOOSE", "Be hit by something over the line while you are on the roof", Titled),

        One("vienna", "corners", "CUTTING CORNERS", "Knock out your contact before Corvane can shoot him", Hidden),
        One("vienna", "father", "FORGIVE ME, FATHER", "Sit with our agent in the church for an awkward length of time: a full minute", Titled),
        One("vienna", "roofs", "HE'S FLYING ON ROOFTOPS", "Get up on one of the roofs"),

        One("safehouse", "bro", "COME AT ME, BRO", "Finish without a charge set or a door barred"),
        One("safehouse", "delivery", "SPECIAL DELIVERY", "Take out at least one guard with each of the three charges"),
        One("safehouse", "dead", "PLAY DEAD", "Knock out every tenant on the way up, and kill none of them", Titled),

        One("embassy", "pistol", "I'M MEANT TO BE BACK HERE", "Collect your pistol"),
        One("embassy", "waiter", "YOU'RE A WAITER, NOT A TOURIST", "Put on the waiter's jacket"),
        One("embassy", "vine", "I'M VINE, THANKS", "Climb the ivy or the trellis on the terrace"),

        One("archive", "blinkers", "BLINKERS ON", "Blind three cameras with the Blinker"),
        One("archive", "power", "PLAYING WITH POWER", "Finish without cutting the power at either box"),
        One("archive", "cheep", "CHEEP CHEEP", "Knock out whoever comes to look at the cricket"),

        One("shipyard", "scoped", "360 NO SCOPED", "Take out a sniper without using a sniper rifle"),
        One("shipyard", "thunder", "WHO NEEDS THUNDER", "Find the silenced Longacre", Titled),
        One("shipyard", "sniping", "I <3 SNIPING", "Take out every sniper and both searchlights before you go through the first gate"),

        One("jungle", "pistols", "PISTOLS ONLY", "Open the gate having used nothing but a pistol"),
        One("jungle", "charges", "NOT PRESSING CHARGES", "Open the gate without setting a charge on it", Titled),
        One("jungle", "dream", "DREAM TEAM", "Take the base with at least three of your allies still standing"),

        One("prison", "stabby", "STABBY STABBY", "Take out the first two guards with the knife"),
        One("prison", "wait", "WAIT HERE", "Talk to the prisoner only once you have the last keycard"),
        One("prison", "slap", "SLAP HAPPY", "Reach your gear without a shot, a throw or a blade"),

        One("workshop", "gale", "GALE FORCE", "Catch somebody with the Nightingale"),
        One("workshop", "knock", "KNOCK KNOCK", "Catch somebody with the Door Knocker"),
        One("workshop", "bonk", "BONK", "Drop the hoist's load with the Obliging Hook", Titled),

        One("summit", "intended", "AS INTENDED", "Pick up the sniper rifle before you have taken out a sniper"),
        One("summit", "merciful", "MERCIFUL", "Spare Ellery", Hidden),
        One("summit", "merciless", "MERCILESS", "Kill Ellery", Hidden),

        One("tower", "stepper", "LIGHT STEPPER", "Open the safe with the lasers on, and without touching one"),
        One("tower", "panda", "TRASH PANDA", "Open the safe before anybody has seen you or rung for help"),
        One("tower", "switch", "LIGHT SWITCH", "Switch the lasers off"),

        One("freighter", "hot", "HOT START", "Kill four guards in the first eight seconds"),
        One("freighter", "thunder", "THUNDERSTRUCK", "Kill a guard out on deck while the thunder rolls"),
        One("freighter", "captain", "CAPTAIN'S RUN", "Reach the bridge without once falling below half health"),

        One("caves", "dark", "SCARED OF THE DARK", "Finish without crouching"),
        One("caves", "diving", "CAVE DIVING", "Fall to your death in the chasm", Titled),
        One("caves", "shotgun", "CALLING SHOTGUN", "Find the shotgun"),

        One("lair", "business", "STRAIGHT TO BUSINESS", "Cut Corvane's speech short", Titled),
        One("lair", "bald", "BALD PATCH", "Shoot off Corvane's hat", Titled),
        One("lair", "live", "LIVE AND LET LIVE", "Spare Corvane", Hidden),

        One("countdown", "time", "ALL THE TIME IN THE WORLD", "Stop the launch with two minutes to spare"),
        One("countdown", "warned", "HE DID WARN YOU", "Set off the fuel on the second gantry", Titled),
        One("countdown", "shot", "WORTH A SHOT", "Shoot the glass of Varrick's booth thirty times", Titled),

        One("platform", "computerless", "COMPUTERLESS", "Wreck the generator before you go upstairs"),
        One("platform", "showoff", "SHOWOFF", "Crack the safe by its dial with the lasers on, and without touching one"),
        One("platform", "declined", "DECLINED", "Open a card lock with the decoder"),

        OfAct(1, "badges", "BADGES OF HONOUR", "Earn every badge in Act One, at any clearance and over any number of runs"),
        OfAct(1, "evidence", "CLUE FINDER", "Find the evidence in every case of Act One, over any number of runs"),
        OfAct(1, "day", "SAVING THE DAY", "Close the last case of Act One"),
        OfAct(1, "more", "YOU DID IT, NOW DO MORE", "Close Act One's bonus file as a Covert Agent"),
        OfAct(1, "all", "ACTING UP", "Earn every achievement of Act One"),
    ];
}
