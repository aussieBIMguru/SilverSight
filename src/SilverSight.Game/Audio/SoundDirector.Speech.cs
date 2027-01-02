using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Player;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Audio;

// Words that are part of the story, and what stands back for them (R36). Gavin, of LAIR's ride:
// "Corvane's voice lines didn't play, and couldn't be heard when you were on the monorail". They did
// play: a man's talk carries fourteen metres, his words had four openings to come through from his car
// to yours (a metre and a half lost at each), and what was left, a fifth of a quiet clip, was under the
// ride's own rumble. Guards' talk is meant to fade like that. A line of the story is not: it is always
// heard, from where he stands, and the loops of the place stand back while anyone is speaking it.
public sealed partial class SoundDirector
{
    /// <summary>The quietest a line of the story is ever played, 0 to 1: however far off or round however many corners its speaker is. A first guess.</summary>
    public const float StoryLeastVolume = 0.9f;

    /// <summary>
    /// How much of a place's loops (a ride's rumble, a room's hum, the wind, lava, a works car) is left
    /// while a line of the story or the radio is being spoken, and how fast they fall and come back, per
    /// second. First guesses.
    /// </summary>
    public const float SpeechDuckTo = 0.2f, SpeechDuckEase = 6f;

    /// <summary>
    /// How much of a level's music is left meanwhile. (Calm, it is three quarters as loud as a man
    /// talking; tense, half as loud again as he is.) A first guess.
    /// </summary>
    public const float SpeechMusicDuckTo = 0.3f;

    /// <summary>Seconds a spoken line is taken to last when its clip's length is not known: a breath, and its letters at a talking pace.</summary>
    public const float SpeechLeadSeconds = 0.4f, SpeechLettersPerSecond = 15f;

    private float _speechLeft, _duck = 1f;

    /// <summary>What the loops of a place are multiplied by just now: 1, or less while someone is speaking a line of the story.</summary>
    public float SpeechDuck => _duck;

    /// <summary>How long a line takes to say, by its letters: for when there is no clip to measure.</summary>
    public static float SpeechSeconds(int letters) => SpeechLeadSeconds + letters / SpeechLettersPerSecond;

    /// <summary>What the loops are brought to while there are this many seconds of speech still to come.</summary>
    public static float DuckFor(float speechSecondsLeft) => speechSecondsLeft > 0f ? SpeechDuckTo : 1f;

    /// <summary>Where the loops have got to a moment later, on their way down for speech or back up after it.</summary>
    /// <param name="duck">What they are multiplied by now.</param>
    /// <param name="speechSecondsLeft">How much speech is still to come.</param>
    /// <param name="frameSeconds">How long the moment is.</param>
    public static float DuckAfter(float duck, float speechSecondsLeft, float frameSeconds) =>
        duck + (DuckFor(speechSecondsLeft) - duck) * (1f - MathF.Exp(-SpeechDuckEase * frameSeconds));

    /// <summary>What a level's music is multiplied by when the place's loops are multiplied by this: it stands back with them, by less.</summary>
    public static float MusicDuckFor(float duck) => 1f - (1f - duck) * (1f - SpeechMusicDuckTo) / (1f - SpeechDuckTo);

    /// <summary>
    /// How a spoken line should be played for a listener. A guard's talk and shouts go by the routes any
    /// sound takes (<see cref="Place"/>), and may not arrive at all. A line of the story always arrives,
    /// clear, at <see cref="StoryLeastVolume"/> or more, from the side its speaker is on.
    /// </summary>
    /// <param name="level">The level.</param>
    /// <param name="state">Door positions.</param>
    /// <param name="line">What was said, and where.</param>
    /// <param name="ear">Where the listener's head is.</param>
    /// <param name="earRoom">The room the listener is in.</param>
    /// <param name="yaw">Which way the listener faces.</param>
    public static SoundPlacement PlaceSpoken(Level level, LevelState state, in SpokenLine line, N.Vector3 ear, int earRoom, float yaw)
    {
        SoundPlacement routed = Place(level, state, line.Position, line.Shout ? ShoutMetres : TalkMetres, ear, earRoom, yaw);
        if (!line.Story)
        {
            return routed;
        }

        // Where he is, straight: the routes may have lost him altogether, and then they gave no side either.
        N.Vector2 flat = new(line.Position.X - ear.X, line.Position.Z - ear.Z);
        float pan = 0f;
        if (flat.LengthSquared() > 0.01f)
        {
            N.Vector3 right = Spectator.Right(yaw);
            pan = N.Vector2.Dot(N.Vector2.Normalize(flat), new N.Vector2(right.X, right.Z)) * WidestPan;
        }

        return new SoundPlacement(MathF.Max(routed.Volume, StoryLeastVolume), routed.Volume > 0f ? routed.Pan : pan, false);
    }

    /// <summary>
    /// Whether a line is one of the man's who has the loudspeakers (Varrick). He never starts over the
    /// radio (GameSim.Tannoy.cs); and if the radio has something to say while he is talking, he is cut
    /// off, because the radio is telling the player where to go.
    /// </summary>
    public static bool IsOnTheLoudspeakers(Level level, in SpokenLine line)
    {
        if (!line.Story || level.Def.Mission?.Tannoy is not TannoyDef tannoy)
        {
            return false;
        }

        for (int i = 0; i < level.Figures.Count; i++)
        {
            if (level.Figures[i].Def.Id == tannoy.Who)
            {
                return line.Guard == People.SpeakerOf(i);
            }
        }

        return false;
    }

    /// <summary>The clip the man who runs (<see cref="FugitiveDef"/>) was last heard in.</summary>
    private string? _fugitiveSpeech;

    /// <summary>
    /// Whether a speaker, by the number their lines go under, is the one who runs from the player: what they are saying stops when they are
    /// put down, heard and written (Gavin, 1 Jan 2027, of Stroud: "his talking to be cut off immediately if we kill him mid lecture").
    /// </summary>
    public static bool IsFugitives(Level level, int speaker)
    {
        if (level.Def.Mission?.Fugitive is not FugitiveDef runs)
        {
            return false;
        }

        for (int i = 0; i < level.Figures.Count; i++)
        {
            if (level.Figures[i].Def.Id == runs.Who)
            {
                return speaker == People.SpeakerOf(i);
            }
        }

        return false;
    }

    /// <summary>Somebody has gone down: if it is the one who runs, and it is their words that are being heard, they stop there.</summary>
    private void SilenceFallen(GameSim sim, int figure)
    {
        if (_fugitiveSpeech is not null && _player.Speech == _fugitiveSpeech && IsFugitives(sim.Level, People.SpeakerOf(figure)))
        {
            _player.CutSpeech();
            _speechLeft = 0f;
        }
    }

    /// <summary>Whether something said is a line of the level's lecture (<see cref="LectureDef"/>).</summary>
    public static bool IsLecture(Level level, in SpokenLine line) => level.Def.Mission?.Lecture is LectureDef lecture && lecture.Has(line);

    /// <summary>Stops whoever was lecturing in the middle of the word once they have been interrupted: they have other things to say.</summary>
    private void SilenceLecture(GameSim sim)
    {
        if (sim.LectureOver && _player.Talk is not null)
        {
            _player.CutTalk();
        }
    }

    /// <summary>Plays a spoken line, and has the place's loops stand back for it if it is one of the story's.</summary>
    private void PlaySpoken(GameSim sim, string sound, in SpokenLine line, float pitch)
    {
        SoundPlacement placement = PlaceSpoken(sim.Level, sim.State, line, sim.Player.Eye, sim.Level.FindRoom(sim.Player.Eye, sim.Player.Room), sim.Player.Yaw);
        if (IsLecture(sim.Level, line))
        {
            // Talk in a room, and not a word to the player: nothing stands back for it, and it stops when he does (SilenceLecture).
            _player.PlayTalk(sound, placement.Volume, placement.Pan, pitch);
            return;
        }

        if (IsOnTheLoudspeakers(sim.Level, line) || IsFugitives(sim.Level, line.Guard) || (sim.Captive && sim.CaptureSeenBefore && line.Story))
        {
            // In a scene that can be skipped, too: what is being said as it is gives way to what is said next.
            _player.PlaySpeech(sound, placement.Volume, placement.Pan, pitch);
            _fugitiveSpeech = IsFugitives(sim.Level, line.Guard) ? sound : _fugitiveSpeech;
        }
        else
        {
            _player.Play(sound, placement.Volume, placement.Pan, placement.Muffled, pitch);
        }

        if (line.Story)
        {
            SpeechBegins(sound, line.Text.Length);
        }
    }

    /// <summary>Someone has begun a line that everything else should stand back for: the loops are ducked until it is over.</summary>
    private void SpeechBegins(string clip, int letters)
    {
        float seconds = _player.SecondsOf(clip);
        _speechLeft = MathF.Max(_speechLeft, seconds > 0f ? seconds : SpeechSeconds(letters));
    }

    /// <summary>Runs the speech clock, and eases the loops down for it and back.</summary>
    private void UpdateSpeech(float frameSeconds)
    {
        _speechLeft = MathF.Max(0f, _speechLeft - frameSeconds);
        _duck = DuckAfter(_duck, _speechLeft, frameSeconds);
    }

    private void HushSpeech()
    {
        _player.CutSpeech();
        _player.CutTalk();
        _speechLeft = 0f;
        _duck = 1f;
    }
}
