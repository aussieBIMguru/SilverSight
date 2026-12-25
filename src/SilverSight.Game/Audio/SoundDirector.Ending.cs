namespace SilverSight.Game.Audio;

// The ending's own music (R36): two pieces played once each. They are rendered the first time the
// ending is reached and not at start-up, since most runs of the game never get there.
public sealed partial class SoundDirector
{
    /// <summary>How loud the ending's pieces are played, 0 to 1: as a level's calm theme is. A first guess, unheard.</summary>
    public const float EndingVolume = LevelVolume;

    private string? _endingPiece;
    private bool _endingLoaded;

    /// <summary>
    /// Starts one of the ending's pieces from its first note (<see cref="Music.EndingPieces"/>), stopping
    /// whichever was playing; null, or any other name, only stops it.
    /// </summary>
    public void EndingMusic(string? piece)
    {
        if (_endingPiece is string playing)
        {
            _player.Stop(playing);
            _endingPiece = null;
        }

        if (piece is null || !Music.EndingPieces.Contains(piece))
        {
            return;
        }

        if (!_endingLoaded)
        {
            _endingLoaded = true;
            foreach (string name in Music.EndingPieces)
            {
                _player.LoadLoop(name, Music.RenderEnding(name), looped: false);
            }
        }

        if (MusicOn)
        {
            _player.Restart(piece, EndingVolume);
            _endingPiece = piece;
        }
    }
}
