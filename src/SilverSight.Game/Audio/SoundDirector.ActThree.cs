using SilverSight.Sim;
using SilverSight.Sim.Core;

namespace SilverSight.Game.Audio;

// Act Three's helmets and swords (R62): which sound each thing the sim reports makes.
public sealed partial class SoundDirector
{
    /// <summary>How far steel on steel is heard, and a sword being drawn or swung, in metres. First guesses.</summary>
    public const float SteelMetres = 45f, BladeMetres = 24f;

    private void ApplyActThreeEvents(GameSim sim)
    {
        foreach (SimEvent simEvent in sim.Events)
        {
            switch (simEvent.Kind)
            {
                case SimEventKind.HelmetRang:
                    Placed(sim, Sounds.HelmetRing, simEvent.Position, SteelMetres);
                    break;

                case SimEventKind.SwordDrawn:
                    Placed(sim, Sounds.SwordDrawn, simEvent.Position, BladeMetres);
                    break;

                case SimEventKind.SwordSwung:
                    Placed(sim, Sounds.SwordSwing, simEvent.Position, BladeMetres);
                    break;

                case SimEventKind.SwordsClashed:
                    Placed(sim, Sounds.SwordsClash, simEvent.Position, SteelMetres);
                    break;
            }
        }
    }
}
