using SilverSight.Sim;
using SilverSight.Sim.World;

namespace SilverSight.Game.Rendering;

// What the jet adds to the picture (R66): itself, and what whoever flies it feels.
public sealed partial class GamePresenter
{
    /// <summary>How hard the jet shakes the view as its engines come up, flat out along the deck, in the air, and going down, each 0 to 1. First guesses.</summary>
    public const float JetStartShake = 0.05f, JetDeckShake = 0.24f, JetAirShake = 0.05f, JetFallShake = 0.3f;

    private readonly JetView _jet;

    /// <summary>How hard the jet shakes the view at this moment, 0 to 1. Pure.</summary>
    public static float JetShake(GameSim sim) => sim.JetStage switch
    {
        JetStage.Starting => JetStartShake,

        // Past the end of the deck there is nothing under the wheels to shake them.
        JetStage.Rolling when sim.JetDeckLeft > 0f && sim.Level.Def.Mission?.Jet is JetDef jet => MathF.Max(JetStartShake, JetDeckShake * sim.JetSpeed / jet.TopSpeed),
        JetStage.Airborne or JetStage.Over or JetStage.Rolling => JetAirShake,
        JetStage.Falling => JetFallShake,
        _ => 0f,
    };
}
