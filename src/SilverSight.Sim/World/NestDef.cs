namespace SilverSight.Sim.World;

/// <summary>What a man in a nest does from it.</summary>
public enum NestKind
{
    /// <summary>A marksman: he finds you through his scope, and after a moment's aim he fires.</summary>
    Sniper,
    /// <summary>A spotter: he works a spotlight, and whoever it catches has the patrols sent to them.</summary>
    Spotter,
}

/// <summary>
/// Makes a guard a man in a nest (SHIPYARD; Gavin, 24 Dec 2026: "its more of a sniping level with snipers
/// around as well. Clear out the nests"). He stays where he was put and watches the ground in front of
/// him, a long way out. Give him <see cref="GuardDef.Dummy"/> as well, so that the ordinary senses of a
/// guard on his feet do not also run: what a nest sees is here. Every number is a first guess.
/// </summary>
/// <param name="Kind">Marksman or spotter.</param>
public sealed record NestDef(NestKind Kind)
{
    /// <summary>For a spotter: the id of the spotlight he works. It goes dark when he goes down.</summary>
    public string? Light { get; init; }

    /// <summary>How far out he watches, in metres.</summary>
    public float RangeMetres { get; init; } = 90f;

    /// <summary>
    /// How far out he finds whoever has just fired a loud shot in the open, in metres, whichever way he
    /// was faced: he turns to the flash and the crack.
    /// </summary>
    public float ShotRangeMetres { get; init; } = 170f;

    /// <summary>Degrees either side of the way he was faced that he watches.</summary>
    public float ConeDegrees { get; init; } = 60f;

    /// <summary>Inside this many metres he sees you in his arc whatever the light.</summary>
    public float NearMetres { get; init; } = 16f;

    /// <summary>
    /// Beyond <see cref="NearMetres"/> he sees you only while you are lit: while the dark on you
    /// (<see cref="Actors.Guards.PlayerDarkness"/>, 0 lit to 1 dark) is under this.
    /// </summary>
    public float DarkAbove { get; init; } = 0.55f;

    /// <summary>
    /// Seconds a marksman looks for whoever just missed him, or hit him and left him standing: for that long he finds them
    /// whatever the light and whichever way he was faced, however quiet the gun. 0 for one who doesn't notice (SHIPYARD's).
    /// </summary>
    public float WokenSeconds { get; init; }

    /// <summary>A marksman's seconds of aim, glint showing and beam on you, before he fires.</summary>
    public float AimSeconds { get; init; } = 1.5f;

    /// <summary>How fast his aim is lost while he cannot see you, in seconds of aim a second.</summary>
    public float LoseAimRate { get; init; } = 2f;

    /// <summary>A marksman's seconds between shots.</summary>
    public float ReloadSeconds { get; init; } = 4f;

    /// <summary>What a marksman's round does to you.</summary>
    public float Damage { get; init; } = 55f;

    /// <summary>
    /// How far from where you stand the patrols are called when a marksman fires at you or a spotter's
    /// light holds you, in metres.
    /// </summary>
    public float CallMetres { get; init; } = 55f;

    /// <summary>A spotter's seconds between calls while his light stays on you.</summary>
    public float CallEverySeconds { get; init; } = 6f;
}

/// <summary>
/// A storm over a level (SHIPYARD; Gavin: "time to thunder rolls after lightning strikes, predictable
/// timing that way, fun mechanic"). Lightning comes on a fixed rhythm, the same every time, and the thunder
/// follows each flash after the same wait: count from the flash and fire under the roll, and the shot is
/// not heard. Pure of the sim's clock. Every number is a first guess.
/// </summary>
public sealed record StormDef
{
    /// <summary>Seconds from the start of the level to the first flash.</summary>
    public float FirstSeconds { get; init; } = 9f;

    /// <summary>Seconds from each flash to the next, used in turn, round and round.</summary>
    public float[] GapsSeconds { get; init; } = [16f, 21f, 14f, 19f];

    /// <summary>Seconds from a flash to the start of its thunder: always the same, so it can be counted.</summary>
    public float ThunderDelaySeconds { get; init; } = 3f;

    /// <summary>
    /// Seconds a roll of thunder lasts: the window a shot is lost in. Short, so that it has to be counted
    /// to (Gavin, 24 Dec 2026: "a rumbling thunder sound to last 1s or so where we can safely shoot").
    /// </summary>
    public float ThunderSeconds { get; init; } = 1.5f;

    /// <summary>How far a shot fired under the thunder is heard, in metres: 0 for not at all.</summary>
    public float MaskedNoiseMetres { get; init; }

    /// <summary>
    /// How far a loud shot fired outside the thunder carries, in metres, if that is further than the
    /// weapon's own: a rifle in the open is heard the length of a quay (Gavin: "i generally sniped without
    /// drawing any attention regardless"). 0 leaves the weapon's own.
    /// </summary>
    public float LoudShotMetres { get; init; }

    /// <summary>
    /// True where hiding shots under the thunder is what the mission is about, so the screen says when one
    /// is heard. False for a storm that is only weather (SIEGE, which is a fight from the first minute).
    /// </summary>
    public bool TellsOfShots { get; init; } = true;

    /// <summary>Seconds a flash lights the sky for: two strokes, the second fading.</summary>
    public float FlashSeconds { get; init; } = 0.6f;

    /// <summary>
    /// How brightly the sky is lit at a time, 0 to 1: a full stroke, a dip, then a second that fades.
    /// </summary>
    public float FlashStrength(double seconds)
    {
        double flash = LastFlash(seconds);
        if (flash < 0.0 || FlashSeconds <= 0f || seconds - flash >= FlashSeconds)
        {
            return 0f;
        }

        float through = (float)((seconds - flash) / FlashSeconds);
        return through < 0.25f ? 1f : through < 0.4f ? 0.25f : (1f - through) / 0.6f * 0.9f;
    }

    /// <summary>True where it is raining.</summary>
    public bool Rain { get; init; } = true;

    /// <summary>
    /// When the last flash at or before a time was, in seconds; negative before the first.
    /// </summary>
    public double LastFlash(double seconds)
    {
        if (seconds < FirstSeconds || GapsSeconds.Length == 0)
        {
            return seconds < FirstSeconds ? -1.0 : FirstSeconds;
        }

        double round = 0.0;
        foreach (float gap in GapsSeconds)
        {
            round += Math.Max(1f, gap);
        }

        double into = (seconds - FirstSeconds) % round, flash = seconds - into;
        foreach (float gap in GapsSeconds)
        {
            double length = Math.Max(1f, gap);
            if (into < length)
            {
                break;
            }

            into -= length;
            flash += length;
        }

        return flash;
    }

    /// <summary>Whether the sky is lit by a flash at a time.</summary>
    public bool FlashAt(double seconds)
    {
        double flash = LastFlash(seconds);
        return flash >= 0.0 && seconds - flash < FlashSeconds;
    }

    /// <summary>Whether thunder is rolling at a time.</summary>
    public bool ThunderAt(double seconds)
    {
        // The roll may still be going when the next flash comes, so the one before is looked at too.
        double flash = LastFlash(seconds);
        if (flash < 0.0)
        {
            return false;
        }

        double since = seconds - flash;
        if (since >= ThunderDelaySeconds && since < ThunderDelaySeconds + ThunderSeconds)
        {
            return true;
        }

        double before = LastFlash(flash - 0.01);
        return before >= 0.0 && seconds - before >= ThunderDelaySeconds && seconds - before < ThunderDelaySeconds + ThunderSeconds;
    }
}

/// <summary>
/// Something your handler says over the radio when you come somewhere, or when someone goes down: once.
/// </summary>
/// <param name="Line">The words.</param>
public sealed record RadioCueDef(string Line)
{
    /// <summary>Ids of rooms: said the first time the player stands in any of them. Empty for none.</summary>
    public string[] Rooms { get; init; } = [];

    /// <summary>
    /// A rectangle in plan, as west, north, east, south: said the first time the player stands in it.
    /// For open ground, where one room may be most of a quay. Empty for none.
    /// </summary>
    public float[] Box { get; init; } = [];

    /// <summary>The id of a figure: said when they go down. Null for none.</summary>
    public string? WhenDown { get; init; }

    /// <summary>The id of a figure who must still be up for a room's line to be said, or null: no warning of a man already dealt with.</summary>
    public string? Unless { get; init; }

    /// <summary>The id of an objective that must still be to do for the line to be said, or null: no orders for what has been done.</summary>
    public string? UnlessDone { get; init; }

    /// <summary>With <see cref="UnlessDone"/>: true for a line that may be said before that objective has even been given (FACTORY). Without it such a line is lost, as if it had been done.</summary>
    public bool OrNotYetGiven { get; init; }

    /// <summary>The hardest clearance it is said at, or null for all of them: something only the easier ones see happen (SURFACE's doors, on Agent).</summary>
    public string? Upto { get; init; }

    /// <summary>The easiest clearance it is said at.</summary>
    public string From { get; init; } = "agent";

    /// <summary>
    /// True for the second breath of a line too long for one: said next after the line listed before this one, wherever the player has gone
    /// meanwhile. Whoever breaks in may still come between. With nothing said before it, it is never said.
    /// </summary>
    public bool Follows { get; init; }

    /// <summary>
    /// True for what the place's own loudspeakers say, and not the radio (SURFACE's launch notice). It waits for nobody, and whoever is on the
    /// radio waits for it. Give it the base's voice as its <see cref="Voice"/>, so that a clip is made.
    /// </summary>
    public bool Loudspeaker { get; init; }

    /// <summary>The id of a helicopter: said when it has gone through the ice, or come down. Null for none.</summary>
    public string? WhenHelicopterDown { get; init; }

    /// <summary>The id of an item that must still be lying there for the line to be said, or null: no word of a key already in the pocket, or a book gone up with its van.</summary>
    public string? UnlessTaken { get; init; }

    /// <summary>The wave of a party (<see cref="PartyDef"/>) that must not have set out yet for the line to be said, or null: no "it's very quiet" once the ambush is sprung.</summary>
    public int? UnlessPartyOut { get; init; }

    /// <summary>True for the last that is heard of whoever is on the radio: after it only a cue with a <see cref="Voice"/> of its own is said.</summary>
    public bool LosesRadio { get; init; }

    /// <summary>True for a line that is not said while there is anything left to do but be taken (<see cref="TakenDef"/>). It waits: come back with the rest done and it is said then.</summary>
    public bool WhenOnlyTheEndIsLeft { get; init; }

    /// <summary>True for a line that is only right while the pursuit has not broken loose (<see cref="PursuitDef"/>): how to walk, who is folding a newspaper.</summary>
    public bool WhileQuiet { get; init; }

    /// <summary>
    /// The id of a figure who is gone from the level from this moment, or null: someone glimpsed a long
    /// way off, who is not there when you arrive. With this, <see cref="Line"/> may be empty.
    /// </summary>
    public string? Hides { get; init; }

    /// <summary>The id of an objective that must be done before the line can be said at all, or null: something true only on the way back (TRIAL).</summary>
    public string? OnlyAfter { get; init; }

    /// <summary>True for a line said only if the mission's time to beat has been beaten so far; false, only if it hasn't; null, either way.</summary>
    public bool? InTime { get; init; }

    /// <summary>The id of an objective: said once it is done, wherever the player is. Null for none.</summary>
    public string? WhenDone { get; init; }

    /// <summary>With <see cref="WhenDone"/>, for an objective about several devices: said once this many are dealt with. 0 waits for all of it.</summary>
    public int DoneCount { get; init; }

    /// <summary>The id of an item: said once it has been taken. Null for none.</summary>
    public string? WhenTaken { get; init; }

    /// <summary>The id of a helicopter: said when it is first on its way. Null for none.</summary>
    public string? WhenHelicopter { get; init; }

    /// <summary>The id of a helicopter: said when it has put its men down and turns to fight. Null for none.</summary>
    public string? WhenHelicopterFights { get; init; }

    /// <summary>True to say it while a helicopter is on its way in or hanging there, none has been brought down, and there is a rocket left or none has been fired.</summary>
    public bool WhileHelicopter { get; init; }

    /// <summary>True to say it once a man has fallen from a rope over a drop (<see cref="DropLine.HangsAtY"/>), <see cref="AfterSeconds"/> after the first of them (UNDERWORKS).</summary>
    public bool WhenFallen { get; init; }

    /// <summary>True to say it once the plane has begun to roll (<see cref="BoardingDef"/>), which is when it was first seen (AIRPORT).</summary>
    public bool WhenPlaneRolls { get; init; }

    /// <summary>
    /// With <see cref="WhenDone"/>: seconds after it was first seen done before the line is said (SUBWAY's man behind his eleven
    /// locks). With <see cref="OnlyAfter"/>: the soonest it may be said after that, wherever it is said (UNDERWORKS' corridor).
    /// </summary>
    public float AfterSeconds { get; init; }

    /// <summary>True for somebody who breaks in on the line before it, and doesn't wait for the end of it. For a mission whose radio takes turns.</summary>
    public bool CutsIn { get; init; }

    /// <summary>With <see cref="CutsIn"/>: true for a line that doesn't wait for the sentence either, and stops whoever is speaking dead (COMMAND's, on landing).</summary>
    public bool AtOnce { get; init; }

    /// <summary>A line of the lecture (<see cref="LectureLine.Text"/>): said only if that is the one the player broke in on. Null for whichever it was.</summary>
    public string? IfCutInOn { get; init; }

    /// <summary>The other way about: not said if that is the line the player broke in on. Null for none.</summary>
    public string? UnlessCutInOn { get; init; }

    /// <summary>The panel of a favour (<see cref="AskDef.Panel"/>) that must be done, missed or not asked at all before the line can be said, or null.</summary>
    public string? AfterAsk { get; init; }

    /// <summary>
    /// Above 0 for somebody who breaks in on the very line listed before this one: that many seconds after it began, and not at all if it
    /// was never said. MANSION's correction means nothing without the slip it corrects. Give it <see cref="CutsIn"/> as well.
    /// </summary>
    public float IntoLineBefore { get; init; }

    /// <summary>
    /// The id of a scene (<see cref="SceneDef"/>): said <see cref="AfterSeconds"/> into it, and at no other time. It waits for nobody: the
    /// scene's own clock keeps its lines apart. Null for none.
    /// </summary>
    public string? InScene { get; init; }

    /// <summary>Who the subtitle says is speaking, in capitals, where it is not the player's own radio; null for "RADIO".</summary>
    public string? Caption { get; init; }

    /// <summary>
    /// The id of a clock (<see cref="ClockDef"/>): said once it has run out, over everything, whatever else was being said (HAVEN's last
    /// words). A clock with any of these is not a time to be shot in: the player is not hurt from then on. Null for none.
    /// </summary>
    public string? WhenClockOut { get; init; }

    /// <summary>The id of a clock: said once it is running with <see cref="ClockSeconds"/> or less left on it, as soon as the air is clear. Null for none.</summary>
    public string? WhenClockLeft { get; init; }

    /// <inheritdoc cref="WhenClockLeft"/>
    public float ClockSeconds { get; init; }

    /// <summary>Points in plan on doorways: said once the player has tried any of those doors, on the ground floor, and found it shut to them (FACTORY). Empty for none.</summary>
    public System.Numerics.Vector2[] WhenRefusedAt { get; init; } = [];

    /// <summary>True to say it when the player first harms a bystander (STREETS), wherever they are.</summary>
    public bool WhenHarmed { get; init; }

    /// <summary>Seconds into the mission before which it is not said.</summary>
    public float NotBefore { get; init; }

    /// <summary>
    /// True for something noticed, not said: the line is put on screen as it stands, with no radio and no
    /// voice. For what a briefing used to give away and the place itself now shows (R35; Gavin, 25 Dec
    /// 2026: "the mission briefing gives away too much of what to do"). Keep it to <see cref="SeenLetters"/>.
    /// </summary>
    public bool Seen { get; init; }

    /// <summary>
    /// The voice it is said in, where it is not the usual one on this mission's radio: somebody else's
    /// words, picked up (SIEGE). Null for the usual. The name is one the game's voices know: the sim only carries it.
    /// </summary>
    public string? Voice { get; init; }

    /// <summary>The most letters of a <see cref="Seen"/> line: it is one line on the screen, not a wrapped subtitle.</summary>
    public const int SeenLetters = 60;
}
