using System.Diagnostics;
using SilverSight.Game.Screens;
using SilverSight.Sim.Levels;

namespace SilverSight;

// The closing credits in the window (R37). They are drawn by the flow's own screens; what is done here is
// to start their music with their first frame and then to keep the picture on the music's time.
public sealed partial class GameHost
{
    private readonly Stopwatch _creditsWatch = new();
    private bool _creditsUp;

    /// <summary>
    /// Once a frame, before the flow's clock moves: has the credits' music written while it is likely to be
    /// wanted, holds the reel at its first moment until it is ready, starts both together, and from then on
    /// sets the reel's clock by how long the music has been playing.
    /// </summary>
    private void KeepTheCreditsInTime(float frameSeconds)
    {
        if (_flow is null || _sounds is null)
        {
            return;
        }

        if (_flow.Screen != FlowScreen.EndCredits)
        {
            if (_creditsUp)
            {
                _creditsUp = false;
                _creditsWatch.Reset();
                _sounds.StopCreditsMusic();
            }

            // The ending has begun, or the drawer offers the credits: they may be next.
            if (_flow.EndingNow is EndingScript script)
            {
                _sounds.PrepareCredits(Ending.ActOf(script.Scene));
            }
            else if (_flow.Screen is FlowScreen.Files or FlowScreen.CreditsChoice && _flow.CreditsEarned)
            {
                _sounds.PrepareCredits(_flow.CreditsNextAct);
            }

            return;
        }

        if (!_creditsUp)
        {
            // Opened part way through, for a picture: no music, since it could only start at the wrong bar.
            bool fromTheTop = _flow.Clock < FlowSounds.SkipSeconds;
            _flow.CreditsHeld = fromTheTop && ReadsDevices && _sounds.CreditsAreComing(_flow.CreditsAct);
            if (_flow.CreditsHeld)
            {
                return;
            }

            _creditsUp = true;
            if (fromTheTop && _sounds.StartCreditsMusic(_flow.CreditsAct))
            {
                _creditsWatch.Restart();
            }
        }
        else if (_creditsWatch.IsRunning)
        {
            // The flow adds this frame's time straight after, which brings it to the music's own.
            _flow.KeepCreditsTime((float)_creditsWatch.Elapsed.TotalSeconds - frameSeconds);
        }
    }
}
