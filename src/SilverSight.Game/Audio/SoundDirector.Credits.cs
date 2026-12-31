namespace SilverSight.Game.Audio;

// The closing credits' pieces (R37, R59), one to an act. Two minutes of orchestra take a while to render, so it is done on
// another thread once the credits look likely, and never for a player who doesn't get there.
public sealed partial class SoundDirector
{
    /// <summary>How loud the credits' pieces are played, 0 to 1: as a level's theme with the alarm up. A first guess, unheard.</summary>
    public const float CreditsVolume = TenseVolume;

    private readonly Task<short[]>?[] _creditsPieces = new Task<short[]>?[2];
    private readonly bool[] _creditsLoaded = new bool[2];

    /// <summary>Starts writing an act's credits' piece in the background, if that hasn't been done.</summary>
    public void PrepareCredits(int act) => _creditsPieces[act - 1] ??= Task.Run(() => Music.RenderCreditsOf(act));

    /// <summary>
    /// True while the credits should wait for their piece: music is wanted, there is something to play it
    /// on, and it is still being written. Starts it if nothing has.
    /// </summary>
    public bool CreditsAreComing(int act)
    {
        if (!MusicOn || _player.Silent)
        {
            return false;
        }

        PrepareCredits(act);
        return !_creditsPieces[act - 1]!.IsCompleted;
    }

    /// <summary>Starts an act's credits' piece from its first note. True if it is now playing.</summary>
    public bool StartCreditsMusic(int act)
    {
        if (!MusicOn || _player.Silent || _creditsPieces[act - 1] is not { IsCompletedSuccessfully: true } piece)
        {
            return false;
        }

        string name = Music.CreditsOf(act);
        if (!_creditsLoaded[act - 1])
        {
            _creditsLoaded[act - 1] = true;
            _player.LoadLoop(name, piece.Result, looped: false);
        }

        _player.Restart(name, CreditsVolume);
        return !_player.Silent;
    }

    /// <summary>Stops either act's credits' piece.</summary>
    public void StopCreditsMusic()
    {
        _player.Stop(Music.Credits);
        _player.Stop(Music.CreditsTwo);
    }
}
