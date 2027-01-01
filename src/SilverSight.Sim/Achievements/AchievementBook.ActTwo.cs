using static SilverSight.Sim.Achievements.Reveal;

namespace SilverSight.Sim.Achievements;

public static partial class AchievementBook
{
    private static IReadOnlyList<Achievement> ActTwo =>
    [
        Two("siege", "ankle", "ANKLE BITER", "Kill somebody with a trip bomb"),
        Two("siege", "wren", "WHERE'S MY WREN AT", "Finish without firing the Crimson 8"),
        Two("siege", "wipe", "WIPE OUT", "Take out everybody on the ground floor within five seconds, first to last"),

        Two("streets", "trust", "LOW TRUST", "Stun the two men who tail you before you go into the arcade"),
        Two("streets", "aid", "FIRST AID, FIRST", "Find the vest in the chemist's. It is not there at Covert"),
        Two("streets", "trucker", "MOTHER TRUCKER", "Take out two guards with one charge"),

        Two("raid", "lift", "YOU LIFT ME UP", "Get through both of the lift's stops without being hit"),
        Two("raid", "smooth", "SMOOTH MOVES", "Carry the plans back through the lasers without touching one"),
        Two("raid", "lava", "THE ROOF IS LAVA", "Jump within ten seconds of reaching the roof", Titled),

        Two("chambers", "fame", "15 SECONDS OF FAME", "Kill Lucan on live television, fifteen seconds or more after he gives his name", Titled),
        Two("chambers", "dark", "HELLO DARKNESS", "Finish without once putting the goggles on"),
        Two("chambers", "prepared", "PRE-PREPARED", "Clear the men from the rows while a sniper is still up"),

        Two("subway", "see", "I SEE YOU THERE", "Take out both guards by the telephone boxes before anybody sees you"),
        Two("subway", "trains", "I LIKE TRAINS", "Be hit by a train", Titled),
        Two("subway", "crispy", "CRISPY", "Touch the live rail", Titled),

        Two("trial", "sharp", "SHARPSHOT", "Pass the range at the first attempt, hitting every target"),
        Two("trial", "sparrow", "YOU'RE NO SPARROW", "Fail one of the trials"),
        Two("trial", "job", "THAT'S NOT YOUR JOB", "Harm Pemberton", Hidden),

        Two("quarry", "tapped", "TAPPED OUT", "Throw a wrong switch in the relay"),
        Two("quarry", "anvil", "SILENCER NOT INCLUDED", "Find the Anvil", Titled),
        Two("quarry", "landings", "HAPPY LANDINGS", "Bring down all three helicopters with the Anvil", Titled),

        Two("mansion", "doggy", "NICE DOGGY", "Feed one of the dogs"),
        Two("mansion", "boys", "THE GOODEST OF BOYS", "Climb the trellis without a dog ever having found your trail"),
        Two("mansion", "sneaky", "THE POWER OF MY SNEAKINESS", "Get from the attic to the alarm controls unseen"),

        Two("underworks", "catch", "CATCH THIS", "Send a man on a rope into the drop with the knife", Titled),
        Two("underworks", "aim", "SPARROW CAN'T AIM", "Win the fight with Sparrow without being hit", Hidden),
        Two("underworks", "plot", "PLOT ARMOUR", "Hit Sparrow in the head", Hidden),

        Two("airport", "declare", "NOTHING TO DECLARE", "Be found out before you are through customs", Titled),
        Two("airport", "impatient", "IMPATIENT", "Send your tray through at the wrong moment"),
        Two("airport", "packing", "PACKING EXPLOSIVES", "Board with the grenade from lost property still on you", Titled),

        Two("plane", "spark", "BRIGHT SPARK", "Set off a grenade inside the plane", Titled),
        Two("plane", "stowaway", "STOWAWAY", "Get from the hold to the cabin unseen"),
        Two("plane", "depress", "DEPRESSURIZED", "Be pulled out of the side door yourself", Titled),

        Two("retreat", "vacation", "ACTUALLY ON VACATION", "Sit for a full minute with the wireless still off", Titled),
        Two("retreat", "coconuts", "NUTS ABOUT COCONUTS", "Knock out the first two men up the beach with coconuts", Hidden),
        Two("retreat", "side", "THE DARK SIDE", "Shake hands with the Meridian", Hidden),

        Two("escape", "yoink", "YOINK", "Take a jailer's pistol"),
        Two("escape", "wait", "THAT'S OK, I CAN WAIT", "Let Sparrow take every mark on the ramparts", Hidden),
        Two("escape", "mobile", "NO-MOBILE", "Blow up a snowmobile in the shed"),

        Two("fortress", "proof", "DRONE-PROOF", "Get into the house without a drone gun hitting you"),
        Two("fortress", "choking", "CHOKING HAZARD", "Shoot one of the tanks in the laboratory", Titled),
        Two("fortress", "friendly", "FRIENDLY FIRE", "Have Quill's drone guns kill four guards", Titled),

        Two("surface", "hands", "LOOK MA, NO HANDS!", "Shoot only the driver off a snowmobile, and let it crash by itself"),
        Two("surface", "missile", "SNOW MISSILE", "Shoot both men off a snowmobile before it blows up"),
        Two("surface", "little", "THE LITTLE GUN THAT COULD", "Bring down a helicopter by its tanks with the Crimson 8 alone"),

        Two("haven", "sings", "THE SPARROW SINGS", "Let Sparrow finish Stroud", Hidden),
        Two("haven", "grammar", "GRAMMAR SUX", "Finish Stroud yourself", Hidden),
        Two("haven", "ramp", "WAIT FOR IT...", "Hold the ramp until the plane is away", Hidden),

        OfAct(2, "badges", "DO YOU WANT A MEDAL?", "Earn every badge in Act Two, at any clearance and over any number of runs"),
        OfAct(2, "evidence", "EVIDENTLY", "Find the evidence in every case of Act Two, over any number of runs"),
        OfAct(2, "world", "SAVING THE WORLD", "Close the last case of Act Two"),
        OfAct(2, "more", "TWO DOWN, ONE TO GO", "Close Act Two's bonus file as a Covert Agent"),
        OfAct(2, "all", "ACTING OUT", "Earn every achievement of Act Two"),
    ];
}
