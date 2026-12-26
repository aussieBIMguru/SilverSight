namespace SilverSight.Game.Audio;

// The closing credits' piece (R37). Two minutes of orchestra take a while to render, so it is done on
// another thread once the credits look likely, and never for a player who doesn't get there.
public sealed partial class SoundDirector
{
    /// <summary>How loud the credits' piece is played, 0 to 1: as a level's theme with the alarm up. A first guess, unheard.</summary>
    public const float CreditsVolume = TenseVolume;

    private Task<short[]>? _creditsPiece;
    private bool _creditsLoaded;

    /// <summary>Starts writing the credits' piece in the background, if that hasn't been done.</summary>
    public void PrepareCredits() => _creditsPiece ??= Task.Run(() => Music.RenderCredits());

    /// <summary>
    /// True while the credits should wait for their piece: music is wanted, there is something to play it
    /// on, and it is still being written. Starts it if nothing has.
    /// </summary>
    public bool CreditsAreComing()
    {
        if (!MusicOn || _player.Silent)
        {
            return false;
        }

        PrepareCredits();
        return !_creditsPiece!.IsCompleted;
    }

    /// <summary>Starts the credits' piece from its first note, or stops it. True if it is now playing.</summary>
    public bool CreditsMusic(bool playing)
    {
        if (!playing)
        {
            _player.Stop(Music.Credits);
            return false;
        }

        if (!MusicOn || _player.Silent || _creditsPiece is not { IsCompletedSuccessfully: true })
        {
            return false;
        }

        if (!_creditsLoaded)
        {
            _creditsLoaded = true;
            _player.LoadLoop(Music.Credits, _creditsPiece.Result, looped: false);
        }

        _player.Restart(Music.Credits, CreditsVolume);
        return !_player.Silent;
    }
}
