using SilverSight.Sim.Core;
using SilverSight.Sim.Levels;

namespace SilverSight.Sim.Achievements;

// Act Three's, as its missions are built.
public sealed partial class AchievementWatch
{
    /// <summary>How little deck may be left as the wheels leave it, in seconds at the speed she is doing.</summary>
    private const float DeckLeftSeconds = 1f;

    /// <summary>How long the microphone may be off whoever is talking and still not have lost them, in seconds: a wobble of the hand. A first guess.</summary>
    public const float WobbleSeconds = 0.25f;

    private void WatchActThree(string level)
    {
        switch (level)
        {
            case Carrier.Bay:
                WatchCarrier();
                break;
            case Factory.Bay:
                WatchFactory();
                break;
        }
    }

    private void WatchFactory()
    {
        // A body sent along the belt sets them off as well as the player does, and is as unexpected.
        On(SimEventKind.MachineMet, _ => Award("factory.item"));

        bool harmed = false;
        OnDown((figure, harm) => harmed |= harm.ByPlayer && _sim.Guards.GuardOf(figure) is >= 0 and int guard && _sim.Guards.All[guard].Def.Unarmed);
        AtTheEnd("factory.unarmed", () => !harmed);

        Figure(Factory.ManagerOnTheFloor);
        Figure(Factory.ManagerAtTheWindow);
        bool lost = false;
        float away = 0f;
        Each(step =>
        {
            away = _sim.IsMidTalk && !_sim.Listening ? away + step : 0f;
            lost |= away > WobbleSeconds;
        });
        On(SimEventKind.HeardOut, _ =>
        {
            if (!lost && _sim.HasHeard(Factory.ManagerOnTheFloor) && _sim.HasHeard(Factory.ManagerAtTheWindow))
            {
                Award("factory.listening");
            }
        });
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
