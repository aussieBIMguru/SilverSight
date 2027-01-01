using System.Globalization;
using System.Numerics;

namespace SilverSight;

/// <summary>A camera placement given on the command line.</summary>
/// <param name="Position">Eye position in metres.</param>
/// <param name="YawDegrees">Turn; positive is left, 0 faces −Z.</param>
/// <param name="PitchDegrees">Tilt; positive is up.</param>
public readonly record struct ViewPlacement(Vector3 Position, float YawDegrees, float PitchDegrees);

/// <summary>What the command line asked for.</summary>
public sealed record LaunchOptions
{
    private const string DefaultSmokePath = "smoke.png";

    /// <summary>When set, run for a moment, save the low-res picture here (and the window beside it) and exit.</summary>
    public string? SmokePath { get; init; }

    /// <summary>When set, the free camera starts here instead of the player walking.</summary>
    public ViewPlacement? View { get; init; }

    /// <summary>Start at 320×240 instead of 426×240.</summary>
    public bool FourByThree { get; init; }

    /// <summary>The test bay to start in, such as <c>move</c>; null starts at the rig's usual start.</summary>
    public string? Bay { get; init; }

    /// <summary>Start with the room and portal lines showing.</summary>
    public bool MapLines { get; init; }

    /// <summary>Build the rig for night instead of day.</summary>
    public bool Night { get; init; }

    /// <summary>The difficulty: <c>agent</c>, <c>secret</c> (the usual one) or <c>covert</c>.</summary>
    public string Difficulty { get; init; } = "secret";

    /// <summary>A harmless explosion goes off a few metres ahead of the camera a moment into the run (<c>--blast</c>): for a picture of the fire and smoke.</summary>
    public bool Blast { get; init; }

    /// <summary>Every civilian starts frightened and stays so (<c>--frighten</c>): for a picture of how they cower.</summary>
    public bool Frighten { get; init; }

    /// <summary>
    /// Where the player is stood at the start, and facing (<c>--at x,y,z,yaw,pitch</c>), in place of the bay's
    /// pad: feet, not eyes. For a picture through their own eyes, with the HUD, anywhere in a level.
    /// </summary>
    public ViewPlacement? At { get; init; }

    /// <summary>
    /// Devices, tests and objectives already dealt with, by id and in order (<c>--worked id,id</c>), before <c>--time</c> is run:
    /// for a picture of a mission part-way through, which no launch could reach before.
    /// </summary>
    public IReadOnlyList<string> Worked { get; init; } = [];

    /// <summary>Guards neither sense, decide nor walk; they still react to being hit.</summary>
    public bool FreezeGuards { get; init; }

    /// <summary>The player is made whole after every step of <c>--time</c>, so that a fight can be looked at.</summary>
    public bool Unhurt { get; init; }

    /// <summary>Walk forward for the whole of <c>--time</c>: into a lift, or over an edge (RAID's roof).</summary>
    public bool Forward { get; init; }

    /// <summary>Most guards to leave in the level; −1 leaves them all, 0 gives an empty rig.</summary>
    public int MaxGuards { get; init; } = -1;

    /// <summary>
    /// Clip names for a contact sheet: the guards, in the level's order, are each held in one of these.
    /// See <see cref="ClipAt"/>.
    /// </summary>
    public IReadOnlyList<string> Clips { get; init; } = [];

    /// <summary>How far through its clip each guard named by <see cref="Clips"/> is held, 0..1.</summary>
    public float ClipAt { get; init; } = 1f;

    /// <summary>Start with every door open, to see through them in a picture.</summary>
    public bool DoorsOpen { get; init; }

    /// <summary>Ids of lamps to break before the first frame, to see a room without them.</summary>
    public IReadOnlyList<string> BreakLamps { get; init; } = [];

    /// <summary>
    /// Ids of guns to lay on the floor as if guards had dropped them (<c>--drop krieg,longacre</c>), a metre apart from three
    /// metres in front of where the player stands: for a picture of them.
    /// </summary>
    public IReadOnlyList<string> Drop { get; init; } = [];

    /// <summary>Keep a flash burning in front of the camera, to see what a muzzle flash lights.</summary>
    public bool Flash { get; init; }

    /// <summary>Seconds of sim time to run before the first frame, to catch a moving light at a chosen moment.</summary>
    public float StartSeconds { get; init; }

    /// <summary>The gun to have in hand at the first frame, 1 to 9; 0 leaves the first.</summary>
    public int Weapon { get; init; }

    /// <summary>Buttons held for the whole of a smoke run, <c>--time</c> included, to picture firing or aiming.</summary>
    public SilverSight.Sim.Input.CommandButtons Hold { get; init; }

    /// <summary>When they start to be held, in seconds of <c>--time</c> (<c>--hold use@54</c>): 0 for from the start.</summary>
    public float HoldFrom { get; init; }

    /// <summary>
    /// Buttons pressed and let go once, part-way through <c>--time</c> (<c>--tap fire@1.5</c>): to picture a
    /// thing thrown or laid, which wants a fresh press with it already in the hand.
    /// </summary>
    public SilverSight.Sim.Input.CommandButtons Tap { get; init; }

    /// <summary>When <see cref="Tap"/> is pressed, in seconds of <c>--time</c>.</summary>
    public float TapAt { get; init; }

    /// <summary>A smoke run's picture is of the very end of <c>--time</c>, not of half a second after it: for a stroke or a toss.</summary>
    public bool Still { get; init; }

    /// <summary>An achievement's id (<c>--toast any.hats</c>): its slip comes up as if it had just been earned, for a picture. Nothing is kept.</summary>
    public string? Toast { get; init; }

    /// <summary>How many times it is pressed,<see cref="TapGapSeconds"/> apart (<c>--tap fire@1x3</c>): to picture the third of something.</summary>
    public int TapTimes { get; init; } = 1;

    /// <summary>Seconds from one of several taps to the next.</summary>
    public const float TapGapSeconds = 0.7f;

    /// <summary>Whether <see cref="Tap"/> is down at a moment, each press lasting <paramref name="pressSeconds"/>.</summary>
    public bool Tapping(double at, float pressSeconds)
    {
        int press = Math.Clamp((int)((at - TapAt) / TapGapSeconds), 0, TapTimes - 1);
        double since = at - TapAt - press * TapGapSeconds;
        return since >= 0.0 && since < pressSeconds;
    }

    /// <summary>Draw the HUD from made-up state instead of the game's, to see every part of it at once.</summary>
    public bool HudDemo { get; init; }

    /// <summary>With <see cref="HudDemo"/>: the panel to show over it (<c>--hud-demo terminal|safe|inventory</c>).</summary>
    public SilverSight.Game.Hud.HudScreen HudDemoScreen { get; init; }

    /// <summary>How strong auto-aim is when it is on, 0 to 1 (<c>--auto-aim x</c>). It is on while the gamepad is in use.</summary>
    public float AutoAim { get; init; } = 1f;

    /// <summary>Auto-aim for the mouse too (<c>--auto-aim-always</c>): for trying it without a pad.</summary>
    public bool AutoAimAlways { get; init; }

    /// <summary>Start with the pause menu up (<c>--paused</c>): for a picture of it.</summary>
    public bool Paused { get; init; }

    /// <summary>
    /// List the development tools on the pause menu (<c>--debug</c>): the test bays, the difficulty and the
    /// time of day. A player's menu has none of them (R35).
    /// </summary>
    public bool Debug { get; init; }

    /// <summary>Start paused on the menu page with its options up (<c>--options</c>): for a picture of them.</summary>
    public bool PauseOptions { get; init; }

    /// <summary>
    /// When set, measure instead of play (<c>--bench [file.txt]</c>): the camera goes round the rig's widest
    /// views with the frame rate unlimited, the cost of every frame is noted, the report is written here,
    /// and the game exits. Reads no devices, like a smoke run.
    /// </summary>
    public string? BenchPath { get; init; }

    /// <summary>Seconds a bench spends at each view (<c>--bench-seconds n</c>).</summary>
    public float BenchSeconds { get; init; } = 3f;

    /// <summary>
    /// During a bench, have the lights of the room each view is in go out at its start, as the favour does it (<c>--bench-lights</c>).
    /// They come back after <see cref="SilverSight.Sim.GameSim.LightsOutSeconds"/>, so give each view longer than that to measure both.
    /// </summary>
    public bool BenchLights { get; init; }

    /// <summary>
    /// With <see cref="Paused"/>: how many pages on from its first the wrist computer opens
    /// (<c>--wrist objectives|briefing|kit|status|menu</c>, which also pauses).
    /// </summary>
    public int WristPage { get; init; }

    /// <summary>
    /// Open on one screen of the front end, for a picture of it (<c>--screen credits|spy|title|files|clearance|
    /// cases|dossier|death|report</c>). In a smoke run the save files are a scratch set, never the player's own.
    /// </summary>
    public string? Screen { get; init; }

    /// <summary>
    /// What the player is pretended to have done, for the ending (<c>--ending ellery,corvane,evidence</c>,
    /// any of the three, or <c>--ending none</c>): Ellery taken alive, Corvane spared, all the evidence
    /// found. With no <c>--screen</c> it plays the whole ending from its first scene; with
    /// <c>--screen ending.escape|ending.office|ending.room|ending.credits</c> it opens on that one. Null
    /// leaves it to the save file.
    /// </summary>
    public SilverSight.Sim.Levels.EndingFacts? Ending { get; init; }

    /// <summary>Skip the credits and the spy: open on the title (<c>--no-intro</c>).</summary>
    public bool NoIntro { get; init; }

    /// <summary>Show Act Two's tab and its credits line in a copy built for release, which says nothing of it (<c>--act-two</c>).</summary>
    public bool ActTwo { get; init; }

    /// <summary>Show Act Three's tab in a copy built for release, which says nothing of it until it is finished (<c>--act-three</c>).</summary>
    public bool ActThree { get; init; }

    /// <summary>Play a level from a file instead of the rig (<c>--level name</c>): one from <c>assets/levels/custom</c>.</summary>
    public string? LevelName { get; init; }

    /// <summary>
    /// When set, write the rig as a level file into this folder and exit without opening a window
    /// (<c>--dump-levels [folder]</c>). The file in <c>assets/levels</c> is made this way, and a test fails
    /// if it and the builder differ.
    /// </summary>
    public string? DumpLevelsPath { get; init; }

    /// <summary>When set, write every sound as a WAV file into this folder and exit without opening a window.</summary>
    public string? DumpSoundsPath { get; init; }

    /// <summary>Writes Eaglet's candidate riffs to this folder to be listened to, then exits (<c>--dump-riffs</c>).</summary>
    public string? DumpRiffsPath { get; init; }

    /// <summary>Makes every spoken line's clip with the speech program at this path, then exits (<c>--make-voices</c>).</summary>
    public string? MakeVoicesWith { get; init; }

    /// <summary>Arguments that couldn't be read; reported, never fatal.</summary>
    public IReadOnlyList<string> Warnings { get; init; } = [];

    /// <summary>
    /// Reads the arguments: <c>--smoke [file.png]</c>, <c>--bay name</c>, <c>--view x,y,z,yaw,pitch</c>
    /// (degrees), <c>--4x3</c>, <c>--map</c>, <c>--doors-open</c>, <c>--break lampId,lampId</c>,
    /// <c>--flash</c>, <c>--time seconds</c>, <c>--weapon n</c>, <c>--hold fire,aim</c> (or <c>--hold use@3</c>, from then on) and
    /// <c>--hud-demo</c>. Unknown arguments are ignored; malformed ones are skipped with a warning.
    /// </summary>
    public static LaunchOptions Parse(IReadOnlyList<string> args)
    {
        LaunchOptions options = new();
        List<string> warnings = [];

        for (int i = 0; i < args.Count; i++)
        {
            switch (args[i])
            {
                case "--smoke":
                    options = options with { SmokePath = HasValue(args, i) ? args[++i] : DefaultSmokePath };
                    break;

                case "--bay":
                    if (HasValue(args, i))
                    {
                        options = options with { Bay = args[++i] };
                    }
                    else
                    {
                        warnings.Add("--bay needs a name, e.g. --bay move");
                    }

                    break;

                case "--view":
                    if (HasValue(args, i) && TryParseView(args[i + 1], out ViewPlacement placement))
                    {
                        options = options with { View = placement };
                        i++;
                    }
                    else
                    {
                        warnings.Add("--view needs x,y,z,yaw,pitch (metres and degrees), e.g. --view 0,1.6,-9,180,0");
                    }

                    break;

                case "--paused":
                    options = options with { Paused = true };
                    break;

                case "--debug":
                    options = options with { Debug = true };
                    break;

                case "--options":
                    // A picture of the pause menu's options: paused, on the menu page, with them up.
                    options = options with { Paused = true, WristPage = (int)SilverSight.Game.Hud.WristPage.Menu, PauseOptions = true };
                    break;

                case "--bench":
                    options = options with { BenchPath = HasValue(args, i) ? args[++i] : "bench.txt" };
                    break;

                case "--bench-lights":
                    options = options with { BenchLights = true };
                    break;

                case "--bench-seconds":
                    if (HasValue(args, i) && float.TryParse(args[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out float each) && each is > 0f and <= 60f)
                    {
                        options = options with { BenchSeconds = each };
                        i++;
                    }
                    else
                    {
                        warnings.Add("--bench-seconds needs seconds from 0 to 60, e.g. --bench-seconds 3");
                    }

                    break;

                case "--4x3":
                    options = options with { FourByThree = true };
                    break;

                case "--map":
                    options = options with { MapLines = true };
                    break;

                case "--night":
                    options = options with { Night = true };
                    break;

                case "--difficulty":
                    if (HasValue(args, i) && SilverSight.Sim.Core.Difficulty.All.Any(d => string.Equals(d.Name, args[i + 1], StringComparison.OrdinalIgnoreCase)))
                    {
                        options = options with { Difficulty = args[++i].ToLowerInvariant() };
                    }
                    else
                    {
                        warnings.Add("--difficulty needs agent, secret or covert");
                    }

                    break;

                case "--blast":
                    options = options with { Blast = true };
                    break;

                case "--frighten":
                    options = options with { Frighten = true };
                    break;

                case "--forward":
                    options = options with { Forward = true };
                    break;

                case "--unhurt":
                    options = options with { Unhurt = true };
                    break;

                case "--freeze-guards":
                    options = options with { FreezeGuards = true };
                    break;

                case "--guards":
                    if (HasValue(args, i) && int.TryParse(args[i + 1], NumberStyles.None, CultureInfo.InvariantCulture, out int guards))
                    {
                        options = options with { MaxGuards = guards };
                        i++;
                    }
                    else
                    {
                        warnings.Add("--guards needs a number, e.g. --guards 0 for an empty rig");
                    }

                    break;

                case "--clips":
                    if (HasValue(args, i))
                    {
                        options = options with { Clips = args[++i].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) };
                    }
                    else
                    {
                        warnings.Add("--clips needs clip names, e.g. --clips death_back,death_front");
                    }

                    break;

                case "--clip-at":
                    if (HasValue(args, i) && float.TryParse(args[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out float share) && share is >= 0f and <= 1f)
                    {
                        options = options with { ClipAt = share };
                        i++;
                    }
                    else
                    {
                        warnings.Add("--clip-at needs a share from 0 to 1, e.g. --clip-at 0.5");
                    }

                    break;

                case "--doors-open":
                    options = options with { DoorsOpen = true };
                    break;

                case "--flash":
                    options = options with { Flash = true };
                    break;

                case "--hud-demo":
                    options = options with { HudDemo = true };
                    if (HasValue(args, i) && Enum.TryParse(args[i + 1], ignoreCase: true, out SilverSight.Game.Hud.HudScreen panel))
                    {
                        options = options with { HudDemoScreen = panel };
                        i++;
                    }

                    break;

                case "--auto-aim-always":
                    options = options with { AutoAimAlways = true };
                    break;

                case "--screen":
                    options = options with { Screen = HasValue(args, i) ? args[++i].ToLowerInvariant() : "title" };
                    break;

                case "--act-two":
                    options = options with { ActTwo = true };
                    break;

                case "--act-three":
                    options = options with { ActThree = true };
                    break;

                case "--no-intro":
                    options = options with { NoIntro = true };
                    break;

                case "--ending":
                {
                    // Any of the three things done, by name; anything else in the list (or no list) is "not done".
                    string done = HasValue(args, i) ? args[++i].ToLowerInvariant() : string.Empty;
                    string[] named = done.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                    options = options with
                    {
                        Ending = new SilverSight.Sim.Levels.EndingFacts(named.Contains("ellery"), named.Contains("corvane"), named.Contains("evidence")),
                        Screen = options.Screen ?? "ending",
                    };
                    break;
                }

                case "--wrist":
                    // Opens paused, on a page of the wrist computer, for a picture of it.
                    if (HasValue(args, i) && Enum.TryParse(args[i + 1], ignoreCase: true, out SilverSight.Game.Hud.WristPage page))
                    {
                        options = options with { Paused = true, WristPage = (int)page };
                        i++;
                    }
                    else
                    {
                        warnings.Add("--wrist needs a page: objectives, briefing, kit, status or menu");
                    }

                    break;

                case "--auto-aim":
                    if (HasValue(args, i) && float.TryParse(args[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out float autoAim))
                    {
                        options = options with { AutoAim = Math.Clamp(autoAim, 0f, 1f) };
                        i++;
                    }
                    else
                    {
                        warnings.Add("--auto-aim needs a number from 0 to 1");
                    }

                    break;

                case "--level":
                    if (HasValue(args, i))
                    {
                        options = options with { LevelName = args[++i] };
                    }
                    else
                    {
                        warnings.Add("--level needs the name of a level in assets/levels/custom, e.g. --level cellar");
                    }

                    break;

                case "--dump-levels":
                    options = options with { DumpLevelsPath = HasValue(args, i) ? args[++i] : "levels" };
                    break;

                case "--make-voices":
                    if (HasValue(args, i))
                    {
                        options = options with { MakeVoicesWith = args[++i] };
                    }
                    else
                    {
                        warnings.Add("--make-voices needs the path of piper.exe");
                    }

                    break;

                case "--dump-riffs":
                    options = options with { DumpRiffsPath = HasValue(args, i) ? args[++i] : Path.Combine("artifacts", "eaglet") };
                    break;

                case "--dump-sounds":
                    options = options with { DumpSoundsPath = HasValue(args, i) ? args[++i] : "sounds" };
                    break;

                case "--weapon":
                    if (HasValue(args, i) && int.TryParse(args[i + 1], NumberStyles.None, CultureInfo.InvariantCulture, out int weapon) && weapon is >= 1 and <= 9)
                    {
                        options = options with { Weapon = weapon };
                        i++;
                    }
                    else
                    {
                        warnings.Add("--weapon needs a number from 1 to 9, e.g. --weapon 3");
                    }

                    break;

                case "--hold":
                    string[] hold = HasValue(args, i) ? args[i + 1].Split('@') : [];
                    float holdFrom = 0f;
                    if (hold.Length is 1 or 2 && TryParseButtons(hold[0], out SilverSight.Sim.Input.CommandButtons buttons)
                        && (hold.Length == 1 || (float.TryParse(hold[1], NumberStyles.Float, CultureInfo.InvariantCulture, out holdFrom) && holdFrom >= 0f)))
                    {
                        options = options with { Hold = buttons, HoldFrom = holdFrom };
                        i++;
                    }
                    else
                    {
                        warnings.Add("--hold needs button names, e.g. --hold fire,aim or --hold use@3");
                    }

                    break;

                case "--toast":
                    if (HasValue(args, i))
                    {
                        options = options with { Toast = args[++i].ToLowerInvariant() };
                    }
                    else
                    {
                        warnings.Add("--toast needs an achievement's id, e.g. --toast any.hats");
                    }

                    break;

                case "--still":
                    options = options with { Still = true };
                    break;

                case "--tap":
                    string[] tap = HasValue(args, i) ? args[i + 1].Split('@') : [];
                    string[] when = tap.Length == 2 ? tap[1].Split('x') : [];
                    int times = 1;
                    if (when.Length is 1 or 2 && TryParseButtons(tap[0], out SilverSight.Sim.Input.CommandButtons tapped)
                        && float.TryParse(when[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float tapAt) && tapAt >= 0f
                        && (when.Length == 1 || (int.TryParse(when[1], NumberStyles.None, CultureInfo.InvariantCulture, out times) && times >= 1)))
                    {
                        options = options with { Tap = tapped, TapAt = tapAt, TapTimes = times };
                        i++;
                    }
                    else
                    {
                        warnings.Add("--tap needs button names and a time, e.g. --tap fire@1.5");
                    }

                    break;

                case "--break":
                    if (HasValue(args, i))
                    {
                        options = options with { BreakLamps = args[++i].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) };
                    }
                    else
                    {
                        warnings.Add("--break needs lamp ids, e.g. --break light.hall.1,light.hall.2");
                    }

                    break;

                case "--drop":
                    if (HasValue(args, i))
                    {
                        options = options with { Drop = args[++i].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) };
                    }
                    else
                    {
                        warnings.Add("--drop needs gun ids, e.g. --drop krieg,longacre");
                    }

                    break;

                case "--at":
                    if (HasValue(args, i) && TryParseView(args[i + 1], out ViewPlacement stood))
                    {
                        options = options with { At = stood };
                        i++;
                    }
                    else
                    {
                        warnings.Add("--at needs x,y,z,yaw,pitch (metres and degrees), e.g. --at 0,0,-9,180,0");
                    }

                    break;

                case "--worked":
                    if (HasValue(args, i))
                    {
                        options = options with { Worked = args[++i].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) };
                    }
                    else
                    {
                        warnings.Add("--worked needs the ids of devices, tests or objectives, e.g. --worked terminal.3,terminal.2");
                    }

                    break;

                case "--time":
                    if (HasValue(args, i) && float.TryParse(args[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out float seconds) && seconds is >= 0f and <= 600f)
                    {
                        options = options with { StartSeconds = seconds };
                        i++;
                    }
                    else
                    {
                        warnings.Add("--time needs seconds from 0 to 600, e.g. --time 2.5");
                    }

                    break;
            }
        }

        return options with { Warnings = warnings };
    }

    // A value may start with a minus sign (a negative x in --view), but not with two.
    private static bool HasValue(IReadOnlyList<string> args, int i) =>
        i + 1 < args.Count && !args[i + 1].StartsWith("--", StringComparison.Ordinal);

    private static bool TryParseButtons(string text, out SilverSight.Sim.Input.CommandButtons buttons)
    {
        buttons = SilverSight.Sim.Input.CommandButtons.None;
        foreach (string name in text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!Enum.TryParse(name, ignoreCase: true, out SilverSight.Sim.Input.CommandButtons one) || int.TryParse(name, out _))
            {
                return false;
            }

            buttons |= one;
        }

        return buttons != SilverSight.Sim.Input.CommandButtons.None;
    }

    private static bool TryParseView(string text, out ViewPlacement placement)
    {
        placement = default;
        string[] parts = text.Split(',');
        if (parts.Length != 5)
        {
            return false;
        }

        float[] values = new float[5];
        for (int i = 0; i < 5; i++)
        {
            if (!float.TryParse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out values[i]))
            {
                return false;
            }
        }

        placement = new ViewPlacement(new Vector3(values[0], values[1], values[2]), values[3], values[4]);
        return true;
    }
}
