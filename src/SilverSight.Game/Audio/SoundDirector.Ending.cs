using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// The endings' own music (R36, R59): pieces played once each. An act's are rendered the first time its
// ending is reached and not at start-up, since most runs of the game never get there.
public sealed partial class SoundDirector
{
    /// <summary>How loud the ending's pieces are played, 0 to 1: as a level's calm theme is. A first guess, unheard.</summary>
    public const float EndingVolume = LevelVolume;

    private readonly HashSet<string> _endingLoaded = new(StringComparer.Ordinal);
    private string? _endingPiece;

    /// <summary>
    /// Starts one of the ending's pieces from its first note (<see cref="Music.EndingPiecesWith"/>), stopping
    /// whichever was playing; null, or any other name, only stops it. A line still being said in the scene
    /// before is cut off with it: a key can move a scene on in the middle of one.
    /// </summary>
    public void EndingMusic(string? piece)
    {
        _player.CutSpeech();
        if (_endingPiece is string playing)
        {
            _player.Stop(playing);
            _endingPiece = null;
        }

        IReadOnlyList<string> pieces = piece is null ? [] : Music.EndingPiecesWith(piece);
        if (piece is null || pieces.Count == 0)
        {
            return;
        }

        if (_endingLoaded.Add(piece))
        {
            foreach (string name in pieces)
            {
                _endingLoaded.Add(name);
                _player.LoadLoop(name, Music.RenderEnding(name), looped: false);
            }
        }

        if (MusicOn)
        {
            _player.Restart(piece, EndingVolume);
            _endingPiece = piece;
        }
    }

    /// <summary>What the clip of a spoken line is called, before its own name.</summary>
    private const string SpokenPrefix = "say_";

    /// <summary>
    /// Plays something a scene of an ending asks for. A line is played as speech, so that it can be cut off
    /// when its scene is; and only if voices are wanted.
    /// </summary>
    public static void PlayEndingSound(SoundPlayer player, string sound, bool spokenWords)
    {
        if (!sound.StartsWith(SpokenPrefix, StringComparison.Ordinal))
        {
            player.Play(sound);
        }
        else if (spokenWords)
        {
            player.PlaySpeech(sound, 1f);
        }
    }
}
