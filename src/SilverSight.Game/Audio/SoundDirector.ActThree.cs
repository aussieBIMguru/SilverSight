using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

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

                case SimEventKind.BodyTaken or SimEventKind.BodyDropped:
                    Placed(sim, Sounds.BodyDragged, simEvent.Position, BladeMetres);
                    break;

                case SimEventKind.BodyStowed:
                    Placed(sim, Sounds.LockerShut, simEvent.Position, BladeMetres);
                    break;

                case SimEventKind.FavourAsked:
                    _player.Play(FavourTune((Favour)simEvent.Detail), FavourVolume);
                    break;

                case SimEventKind.FavourRefused:
                    _player.Play(Sounds.FavourRefused, FavourVolume);
                    break;

                case SimEventKind.RadioFooled:
                    Placed(sim, Sounds.RadioVoice, simEvent.Position, SteelMetres);
                    break;

                case SimEventKind.GrappleFired:
                    _player.Play(Sounds.GrappleShot, 1f);
                    break;

                case SimEventKind.GrappleLanded:
                    _player.Play(Sounds.GrappleEnds, 1f);
                    break;
            }
        }
    }

    /// <summary>How loud a partner's tune is. A first guess.</summary>
    public const float FavourVolume = 0.7f;

    /// <summary>Whose tune a favour comes in on: Sparrow's take things away and nobody knows, Eagle's add things and everybody does (ACT3). Pure.</summary>
    public static string FavourTune(Favour favour) =>
        favour is Favour.Camera or Favour.Lights or Favour.Lock or Favour.Telephone or Favour.Shot ? Sounds.SparrowComing : Sounds.EagleComing;
}
