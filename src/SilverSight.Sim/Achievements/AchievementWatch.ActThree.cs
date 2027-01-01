using SilverSight.Sim.Core;
using SilverSight.Sim.Levels;

namespace SilverSight.Sim.Achievements;

// Act Three's, as its missions are built.
public sealed partial class AchievementWatch
{
    /// <summary>How little deck may be left as the wheels leave it, in seconds at the speed she is doing.</summary>
    private const float DeckLeftSeconds = 1f;

    private void WatchActThree(string level)
    {
        if (level == Carrier.Bay)
        {
            WatchCarrier();
        }
    }

    private void WatchCarrier()
    {
        int lookout = Figure("crew.lookout");
        On(SimEventKind.FigureKnockedOut, e =>
        {
            if (e.Subject == lookout && _sim.Figures.DownBy(lookout).ByPlayer)
            {
                Award("carrier.sleep");
            }
        });
        On(SimEventKind.Jet, e =>
        {
            if (e.Detail == (int)JetStage.Airborne && _sim.JetSpeed > 0f && _sim.JetDeckLeft / _sim.JetSpeed < DeckLeftSeconds)
            {
                Award("carrier.close");
            }
        });
        On(SimEventKind.PlayerDied, _ =>
        {
            if (DiedOf(DeathCauses.MissedTakeoff))
            {
                Award("carrier.ocean");
            }
        });
    }
}
