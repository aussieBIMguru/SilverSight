using SilverSight.Game.Audio;
using SilverSight.Game.Design;
using SilverSight.Game.Hud;
using SilverSight.Sim;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Story;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Screens;

/// <summary>Where the ending's camera is at a moment of a scene.</summary>
/// <param name="At">Seconds into the scene.</param>
/// <param name="Eye">Where it is.</param>
/// <param name="YawDegrees">Its turn: 0 faces −Z, positive is left.</param>
/// <param name="PitchDegrees">Its tilt: positive is up.</param>
/// <param name="Cut">True to jump here from wherever it was; false to be moved here from the place before.</param>
public readonly record struct EndingKey(float At, N.Vector3 Eye, float YawDegrees, float PitchDegrees, bool Cut = false)
{
    /// <summary>A place for the camera given by what it looks at.</summary>
    public static EndingKey Look(float at, N.Vector3 eye, N.Vector3 target, bool cut = false)
    {
        N.Vector3 to = target - eye;
        float flat = MathF.Sqrt(to.X * to.X + to.Z * to.Z);
        return new EndingKey(at, eye, MathF.Atan2(-to.X, -to.Z) * 180f / MathF.PI, MathF.Atan2(to.Y, flat) * 180f / MathF.PI, cut);
    }
}

/// <summary>A line said in a scene: shown as a subtitle, and spoken if its clip has been made.</summary>
/// <param name="At">Seconds into the scene.</param>
/// <param name="Speaker">Who says it, as the subtitle names them.</param>
/// <param name="Voice">Whose voice the clip is in (<see cref="Voices"/>).</param>
/// <param name="Text">The words.</param>
public readonly record struct EndingLine(float At, string Speaker, string Voice, string Text)
{
    /// <summary>Seconds it stays on screen: as long as any line of the story does.</summary>
    public float Seconds => HudDirector.StorySeconds(Text.Length);

    /// <summary>What the subtitle says.</summary>
    public string Shown => $"{Speaker}: {Text}";
}

/// <summary>What a cue does.</summary>
public enum EndingCueKind
{
    /// <summary>Plays a sound, by name.</summary>
    Sound,
    /// <summary>A prop, or a figure, that is not there until now.</summary>
    Show,
    /// <summary>A prop, or a figure, that is gone from now on.</summary>
    Hide,
    /// <summary>A prop that lies <see cref="EndingCue.From"/> away from its place until now, and is slid into it over <see cref="EndingCue.Seconds"/>.</summary>
    Slide,
    /// <summary>A moving light that is dark until now.</summary>
    Light,
    /// <summary>A figure that is held by <see cref="EndingCue.Clip"/> from now on, and comes to it over <see cref="EndingCue.Seconds"/>.</summary>
    Pose,
}

/// <summary>Something that happens at a moment of a scene.</summary>
/// <param name="At">Seconds into the scene.</param>
/// <param name="Kind">What happens.</param>
/// <param name="Target">The sound's name, the prop's id or the light's.</param>
public readonly record struct EndingCue(float At, EndingCueKind Kind, string Target)
{
    /// <summary>For a slide: how far from its place the prop starts.</summary>
    public N.Vector3 From { get; init; }

    /// <summary>For a slide, and for a pose: how long it takes.</summary>
    public float Seconds { get; init; }

    /// <summary>For a pose: the clip's name.</summary>
    public string Clip { get; init; } = string.Empty;
}

/// <summary>
/// One scene of the ending as a script (R36; STORY §5): which set it is played on, where the camera is,
/// what is said, and what moves, appears and sounds, all as plain data and all a function of the seconds
/// since the scene began. It decides nothing about drawing: the window builds the set
/// (<see cref="Ending.Build(EndingScene, EndingFacts)"/>), asks this where the camera is and what the
/// set should look like now, and draws that. Every time in it is a first guess, never yet seen running.
/// </summary>
public sealed partial class EndingScript
{
    /// <summary>Seconds of black a scene comes out of, and goes into. First guesses.</summary>
    public const float FadeInSeconds = 1.2f, FadeOutSeconds = 1.3f;

    /// <summary>Marsh on the boat's radio (STORY §5, word for word).</summary>
    public const string MarshLine = "Do come home. Somebody has to sign for the damage, and I've put your name down.";

    /// <summary>Hask, in Ellery's old chair and hating it. Claude's words, for Gavin to check.</summary>
    public const string HaskChairLine = "I have asked twice for another chair. I am told it goes with the office.";

    /// <summary>
    /// Hask on the summit: STORY §5's sense, as something he would say to somebody. Its own sentences, read out, sounded like the
    /// narrator (Gavin, 31 Dec 2026: "the summit line feels weird, consider a rephrase"). Claude's words, for Gavin to check.
    /// </summary>
    public const string HaskSummitLine = "The summit goes ahead, Sparrow. Everyone is very pleased about it. I find I am not.";

    /// <summary>Hask, if Ellery was taken alive: what she is doing, and the word the Registry now has. Claude's words, for Gavin to check.</summary>
    public const string HaskElleryLine = "Maud is writing it all down for me. They have a name now, Sparrow. Meridian.";

    /// <summary>The names the subtitles give the two who speak.</summary>
    public const string Marsh = "MARSH", Hask = "HASK";

    private EndingScript(EndingScene scene, EndingFacts facts)
    {
        Scene = scene;
        Facts = facts;
    }

    /// <summary>Which scene.</summary>
    public EndingScene Scene { get; }

    /// <summary>What the player did.</summary>
    public EndingFacts Facts { get; }

    /// <summary>How long the scene runs if nothing is pressed.</summary>
    public float Seconds { get; private init; }

    /// <summary>Where the camera is, in order of time.</summary>
    public IReadOnlyList<EndingKey> Camera { get; private init; } = [];

    /// <summary>What is said, in order of time.</summary>
    public IReadOnlyList<EndingLine> Lines { get; private init; } = [];

    /// <summary>What happens, in order of time.</summary>
    public IReadOnlyList<EndingCue> Cues { get; private init; } = [];

    /// <summary>The music under it, by the name it is played by.</summary>
    public string Music { get; private init; } = string.Empty;

    /// <summary>What a prop's id begins with if it falls astern as the scene runs, and how fast, in metres a second; empty for none.</summary>
    public string Recedes { get; private init; } = string.Empty;

    /// <inheritdoc cref="Recedes"/>
    public N.Vector3 RecedesBy { get; private init; }

    /// <summary>What the player did, from the save file: the two choices as the latest runs made them, and whether all sixteen pieces of evidence are on file.</summary>
    /// <param name="file">The file.</param>
    /// <param name="custom">Gavin's own versions of levels, or null.</param>
    /// <param name="act">The act that is ending: the evidence is that act's own. The two choices were made in Act One, and hold.</param>
    public static EndingFacts FactsOf(PersonnelFile file, LevelFiles? custom, int act = 1)
    {
        string summit = string.Empty, lair = string.Empty;
        foreach (CaseEntry entry in Cases.Campaign)
        {
            summit = entry.Level == Summit.Bay ? entry.Id : summit;
            lair = entry.Level == Lair.Bay ? entry.Id : lair;
        }

        return new EndingFacts(
            file.HasFound(summit, StoryChoices.ElleryAlive), file.HasFound(lair, StoryChoices.CorvaneSpared),
            Cases.StoryProgressOf(file, custom, act).Evidence.Count >= StoryProgress.Missions);
    }

    /// <summary>Every way the player's doings can stand: two choices and the evidence, each yes or no.</summary>
    public static IReadOnlyList<EndingFacts> EveryFacts { get; } =
    [
        .. from ellery in (bool[])[false, true] from corvane in (bool[])[false, true] from evidence in (bool[])[false, true] select new EndingFacts(ellery, corvane, evidence),
    ];

    /// <summary>Every line any version of the three scenes can say, once each: what there must be a clip for.</summary>
    public static IReadOnlyList<EndingLine> EveryLine()
    {
        List<EndingLine> lines = [];
        foreach (EndingFacts facts in EveryFacts)
        {
            foreach (EndingScene scene in Enum.GetValues<EndingScene>())
            {
                foreach (EndingLine line in For(scene, facts).Lines)
                {
                    if (!lines.Exists(had => had.Voice == line.Voice && had.Text == line.Text))
                    {
                        lines.Add(line);
                    }
                }
            }
        }

        return lines;
    }

    /// <summary>The script of a scene for what the player did.</summary>
    public static EndingScript For(EndingScene scene, EndingFacts facts) => scene switch
    {
        EndingScene.Escape => Escape(facts),
        EndingScene.Office => Office(facts),
        EndingScene.News => News(facts),
        EndingScene.Workshop => Workshop(facts),
        EndingScene.Promotion => Promotion(facts),
        EndingScene.Handshake => Handshake(facts),
        EndingScene.Table => Table(facts),
        _ => Room(facts),
    };

    /// <summary>
    /// The escape: at the wheel, looking back at the volcano as it falls astern; Marsh on the radio; and
    /// a slow turn to the bow and the sun coming up over it.
    /// </summary>
    private static EndingScript Escape(EndingFacts facts)
    {
        N.Vector3 helm = Ending.Helm;
        EndingLine marsh = new(3.4f, Marsh, Voices.MarshRadio, MarshLine);
        return new EndingScript(EndingScene.Escape, facts)
        {
            Seconds = 20f,
            Camera =
            [
                new EndingKey(0f, helm, 90f, 5f), new EndingKey(9.5f, helm, 90f, 2f),
                new EndingKey(15f, helm, 270f, 3f), new EndingKey(20f, helm + new N.Vector3(0.3f, 0f, 0f), 270f, 2f),
            ],
            Lines = [marsh],
            Cues = [new EndingCue(3.1f, EndingCueKind.Sound, Sounds.RadioClick), new EndingCue(marsh.At + marsh.Seconds, EndingCueKind.Sound, Sounds.RadioClick)],
            Music = Audio.Music.EndingEscape,
            Recedes = Ending.VolcanoPrefix,
            RecedesBy = new N.Vector3(-Ending.BoatSpeed, 0f, 0f),
        };
    }

    /// <summary>
    /// The office: Hask behind the desk with the door open on the corridor; then the desk itself, with
    /// what is in the out-tray and what he has in front of him; then the plain room.
    /// </summary>
    private static EndingScript Office(EndingFacts facts)
    {
        N.Vector3 desk = Ending.Blotter, tray = Ending.OutTray, table = Ending.PlainTable;

        // Pemberton waves, and is done waving before a word is said: with his arm going he looked like the one speaking (Gavin, 31 Dec
        // 2026). The chair's line is 6.7 s long as it is spoken, and then Hask lets it lie before he says the other, which is 8.
        const float waved = 2.1f, chair = 3f, summit = 11.6f, deskAt = 20.2f;
        List<EndingLine> lines = [new EndingLine(chair, Hask, Voices.HaskVoice, HaskChairLine), new EndingLine(summit, Hask, Voices.HaskVoice, HaskSummitLine)];

        // Taken alive, she is writing it all down, and he says so. If she was not, nothing is said in that room.
        float plainAt = deskAt + 5.8f, ends = plainAt + 5.5f;
        if (facts.ElleryAlive)
        {
            EndingLine word = new(plainAt + 0.9f, Hask, Voices.HaskVoice, HaskElleryLine);
            lines.Add(word);
            ends = word.At + word.Seconds + 0.4f;
        }

        return new EndingScript(EndingScene.Office, facts)
        {
            Seconds = ends,
            Camera =
            [
                EndingKey.Look(0f, new N.Vector3(7.3f, 1.62f, 6.35f), new N.Vector3(2.9f, 1.15f, 2.75f)),
                EndingKey.Look(deskAt, new N.Vector3(5.3f, 1.45f, 4.6f), new N.Vector3(3.8f, 1.15f, 1.9f)),

                // The desk: from the out-tray, along to what lies in front of him. Nobody speaks over it.
                EndingKey.Look(deskAt, new N.Vector3(tray.X + 0.25f, 1.36f, tray.Z + 0.95f), tray + new N.Vector3(-0.05f, 0.1f, 0f), cut: true),
                EndingKey.Look(deskAt + 1.8f, new N.Vector3(tray.X + 0.22f, 1.35f, tray.Z + 0.93f), tray + new N.Vector3(-0.08f, 0.1f, 0f)),
                EndingKey.Look(plainAt, new N.Vector3(desk.X + 0.3f, 1.34f, desk.Z + 0.85f), desk + new N.Vector3(0f, 0.04f, -0.06f)),

                // The plain room.
                EndingKey.Look(plainAt, new N.Vector3(table.X + 1.45f, 1.5f, table.Z + 1.75f), table + new N.Vector3(0f, 0.2f, -0.35f), cut: true),
                EndingKey.Look(ends, new N.Vector3(table.X + 1.2f, 1.45f, table.Z + 1.5f), table + new N.Vector3(0f, 0.2f, -0.35f)),
            ],
            Lines = lines,
            Cues = [new EndingCue(waved, EndingCueKind.Pose, Ending.Pemberton) { Clip = "idle", Seconds = 0.5f }, new EndingCue(deskAt, EndingCueKind.Sound, Sounds.PaperMove)],
            Music = Audio.Music.Dossier,
        };
    }

    /// <summary>
    /// The room: down the long table from its foot; then the head of it, where Varrick's file is stamped
    /// and another is slid over; then, if every piece of evidence was found, the grey-haired man's face
    /// in the light and the file opened; and last his cufflink.
    /// </summary>
    private static EndingScript Room(EndingFacts facts)
    {
        N.Vector3 file = Ending.FilePlace, next = Ending.NextFilePlace, wrist = Ending.Wrist;
        N.Vector3 over = new(11.02f, 1.3f, 3.82f), overNext = new(11.04f, 1.3f, 4.26f), close = wrist + new N.Vector3(0.03f, 0.07f, 0.25f);
        List<EndingKey> camera =
        [
            // From under the level of the lamps' shades, so everyone is a shape against the wall behind.
            new EndingKey(0f, new N.Vector3(2.3f, 1.27f, 3.5f), 270f, -3f), new EndingKey(7.5f, new N.Vector3(3.3f, 1.24f, 3.5f), 270f, -3f),
            EndingKey.Look(7.5f, over, file, cut: true), EndingKey.Look(11.4f, over + new N.Vector3(0.02f, -0.04f, -0.03f), file),
            EndingKey.Look(13f, overNext, next),
        ];
        List<EndingCue> cues =
        [
            new EndingCue(9.4f, EndingCueKind.Show, Ending.WrittenOff), new EndingCue(9.4f, EndingCueKind.Sound, Sounds.Stamp),
            new EndingCue(11.6f, EndingCueKind.Slide, Ending.NextFile) { From = Ending.NextFileFrom, Seconds = 1.2f }, new EndingCue(11.6f, EndingCueKind.Sound, Sounds.PaperMove),
        ];

        float settleFrom = 14.6f;
        if (facts.AllEvidence)
        {
            // His face comes into the light, and he opens the file, which is marked SPARROW.
            cues.Add(new EndingCue(14.8f, EndingCueKind.Light, Ending.FaceLight));
            camera.Add(EndingKey.Look(16.6f, new N.Vector3(10.7f, 1.22f, 3.98f), Ending.GreyFace + new N.Vector3(0f, -0.08f, 0f)));
            camera.Add(EndingKey.Look(18.4f, new N.Vector3(10.72f, 1.22f, 3.98f), Ending.GreyFace + new N.Vector3(0f, -0.08f, 0f)));
            cues.Add(new EndingCue(18.8f, EndingCueKind.Hide, Ending.NextFile));
            cues.Add(new EndingCue(18.8f, EndingCueKind.Show, Ending.NextFileOpen));
            cues.Add(new EndingCue(18.8f, EndingCueKind.Show, Ending.NextFilePage));
            cues.Add(new EndingCue(18.8f, EndingCueKind.Sound, Sounds.PageTurn));
            camera.Add(EndingKey.Look(20.2f, overNext, next));
            camera.Add(EndingKey.Look(22.6f, overNext + new N.Vector3(0.02f, -0.05f, -0.03f), next));
            settleFrom = 22.6f;
        }

        // The view settles on the cufflink, and stays there.
        float settled = settleFrom + 5f, ends = settled + 5.4f;
        camera.Add(EndingKey.Look(settled, close, wrist));
        camera.Add(EndingKey.Look(ends, close + new N.Vector3(0.02f, -0.02f, -0.05f), wrist));
        return new EndingScript(EndingScene.Room, facts)
        {
            Seconds = ends,
            Camera = camera,
            Cues = cues,
            Music = facts.AllEvidence ? Audio.Music.EndingRoomLong : Audio.Music.EndingRoom,
        };
    }

    /// <summary>Where the camera is at a moment: moved smoothly from each place to the next, and jumped at a cut.</summary>
    public (N.Vector3 Eye, float YawDegrees, float PitchDegrees) CameraAt(float seconds)
    {
        if (Camera.Count == 0)
        {
            return default;
        }

        // The last place whose time has come. Two places may share a time: a cut lands at the end of a move.
        int at = 0;
        for (int i = 1; i < Camera.Count && Camera[i].At <= seconds; i++)
        {
            at = i;
        }

        EndingKey from = Camera[at];
        if (at + 1 >= Camera.Count || Camera[at + 1].Cut)
        {
            return (from.Eye, from.YawDegrees, from.PitchDegrees);
        }

        EndingKey to = Camera[at + 1];
        float span = to.At - from.At;
        float amount = span <= 1e-4f ? 1f : Math.Clamp((seconds - from.At) / span, 0f, 1f);
        amount = amount * amount * (3f - 2f * amount);
        return (N.Vector3.Lerp(from.Eye, to.Eye, amount), from.YawDegrees + (to.YawDegrees - from.YawDegrees) * amount, from.PitchDegrees + (to.PitchDegrees - from.PitchDegrees) * amount);
    }

    /// <summary>True if the camera has jumped between two moments: whatever follows it from frame to frame should start afresh.</summary>
    public bool CutBetween(float before, float after)
    {
        for (int i = 0; i < Camera.Count; i++)
        {
            if (Camera[i].Cut && Camera[i].At > before && Camera[i].At <= after)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The line on screen at a moment, and how solid it is drawn (it fades as it goes); null for none.</summary>
    public EndingLine? LineAt(float seconds, out float alpha)
    {
        alpha = 0f;
        EndingLine? shown = null;
        for (int i = 0; i < Lines.Count; i++)
        {
            if (Lines[i].At <= seconds && seconds < Lines[i].At + Lines[i].Seconds)
            {
                shown = Lines[i];
                alpha = MathF.Min(1f, (Lines[i].At + Lines[i].Seconds - seconds) / 0.5f);
            }
        }

        return shown;
    }

    /// <summary>How black the picture is at a moment, 0 to 1: out of black at the start and into it at the end.</summary>
    public float BlackAt(float seconds)
    {
        float rising = FadesIn ? 1f - seconds / FadeInSeconds : seconds < BlackFor ? 1f : 0f, falling = FadesOut ? (seconds - (Seconds - FadeOutSeconds)) / FadeOutSeconds : 0f;
        return Math.Clamp(MathF.Max(rising, falling), 0f, 1f);
    }

    /// <summary>
    /// The sounds, and the clips of the lines, whose moments lie after one time and up to another: what to
    /// play this frame. After a jump in time (a picture taken part way through) only what is under way is
    /// left out, never played late.
    /// </summary>
    public void Heard(float before, float after, List<string> into)
    {
        if (after - before > FlowSounds.SkipSeconds)
        {
            return;
        }

        for (int i = 0; i < Cues.Count; i++)
        {
            if (Cues[i].Kind == EndingCueKind.Sound && Cues[i].At > before && Cues[i].At <= after)
            {
                into.Add(Cues[i].Target);
            }
        }

        for (int i = 0; i < Lines.Count; i++)
        {
            if (Lines[i].At > before && Lines[i].At <= after)
            {
                into.Add(Voices.Name(Lines[i].Voice, Lines[i].Text));
            }
        }
    }

    /// <summary>
    /// Puts the set as it should be at a moment: what has appeared, what has gone, how far what is slid
    /// has come, which lights are lit, and how far astern what falls astern has fallen. A function of
    /// the time alone, so a picture of any moment can be had by asking for it. Allocates nothing.
    /// </summary>
    public void Apply(GameSim sim, float seconds)
    {
        Level level = sim.Level;
        LevelState state = sim.State;
        for (int prop = 0; prop < level.Props.Count; prop++)
        {
            string id = level.Props[prop].Def.Id;
            bool gone = false;
            N.Vector3 shift = Recedes.Length > 0 && id.StartsWith(Recedes, StringComparison.Ordinal) ? RecedesBy * MathF.Max(0f, seconds) : N.Vector3.Zero;
            for (int i = 0; i < Cues.Count; i++)
            {
                EndingCue cue = Cues[i];
                if (cue.Target != id)
                {
                    continue;
                }

                switch (cue.Kind)
                {
                    case EndingCueKind.Show:
                        gone = seconds < cue.At;
                        break;

                    case EndingCueKind.Hide:
                        gone = seconds >= cue.At;
                        break;

                    case EndingCueKind.Slide:
                        float left = cue.Seconds <= 1e-4f ? (seconds < cue.At ? 1f : 0f) : 1f - Math.Clamp((seconds - cue.At) / cue.Seconds, 0f, 1f);
                        shift += cue.From * (left * left * (3f - 2f * left));
                        break;
                }
            }

            state.PropGone[prop] = gone;
            state.PropShift[prop] = shift;
        }

        for (int figure = 0; figure < level.Figures.Count; figure++)
        {
            string id = level.Figures[figure].Def.Id;
            bool gone = false;
            for (int i = 0; i < Cues.Count; i++)
            {
                EndingCue cue = Cues[i];
                if (cue.Target != id)
                {
                    continue;
                }

                if (cue.Kind is EndingCueKind.Show or EndingCueKind.Hide)
                {
                    gone = cue.Kind == EndingCueKind.Show ? seconds < cue.At : seconds >= cue.At;
                }
                else if (cue.Kind == EndingCueKind.Pose && seconds >= cue.At)
                {
                    sim.Figures.Play(figure, Poses.Find(cue.Clip), cue.Seconds, restart: false);
                }
            }

            // Only whoever a cue names: nobody else on a set is ever sent away.
            if (gone != sim.Figures.States[figure].Absent)
            {
                sim.Figures.SetAbsent(figure, gone);
            }
        }

        // Every moving light on an ending's set is dark until its cue.
        for (int light = 0; light < level.MovingLights.Count; light++)
        {
            bool lit = false;
            for (int i = 0; i < Cues.Count; i++)
            {
                lit |= Cues[i].Kind == EndingCueKind.Light && Cues[i].Target == level.MovingLights[light].Def.Id && seconds >= Cues[i].At;
            }

            state.MovingLightOff[light] = !lit;
        }
    }
}
