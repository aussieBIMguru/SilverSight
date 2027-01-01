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
                    _player.Play(FavourTune((Favour)simEvent.Detail, sim.Level.Def.Mission?.Favours?.From), FavourVolume);
                    break;

                case SimEventKind.FavourDone when (Favour)simEvent.Detail == Favour.Distraction:
                    Placed(sim, Sounds.LockerShut, simEvent.Position, SteelMetres);
                    break;

                case SimEventKind.FavourDone when (Favour)simEvent.Detail == Favour.Comms:
                    _player.Play(Sounds.RadioVoice, FavourVolume);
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

                case SimEventKind.WentIn:
                    _player.Play(Sounds.BigSplash, 1f);
                    break;

                case SimEventKind.WentUnder:
                    _player.Play(Sounds.GoesUnder, 0.8f);
                    break;

                case SimEventKind.CameUp:
                    // A gasp only from somebody who needed one.
                    _player.Play(simEvent.Amount <GameSim.AirFullSeconds * GaspBelow ? Sounds.Gasp : Sounds.GoesUnder, 0.8f);
                    break;

                case SimEventKind.AirLow:
                    _player.Play(Sounds.AirLow, 1f);
                    break;
            }
        }
    }

    /// <summary>The share of a breath left below which coming up is a gasp, and how loud the hush under the water is. First guesses.</summary>
    public const float GaspBelow = 0.75f, UnderWaterVolume = 0.6f;

    private float _underWater;

    /// <summary>The hush that is all there is to hear under water, come and gone as the head goes in and out of it.</summary>
    private void UpdateWater(GameSim sim, float frameSeconds)
    {
        _underWater += ((sim.Submerged ? 1f : 0f) - _underWater) * (1f - MathF.Exp(-LoopEase * 3f * frameSeconds));
        _player.SetLoop(Sounds.UnderWater, _underWater * UnderWaterVolume * _duck);
    }

    private void HushWater()
    {
        _underWater = 0f;
        _player.SetLoop(Sounds.UnderWater, 0f);
    }

    /// <summary>How loud a partner's tune is. A first guess.</summary>
    public const float FavourVolume = 0.7f;

    /// <summary>Whose tune a favour comes in on: Sparrow's take things away and nobody knows, Eagle's add things and everybody does (ACT3). Pure.</summary>
    /// <param name="favour">Which.</param>
    /// <param name="from">Who does them all in this level, if one of the two does (<see cref="FavoursDef.From"/>).</param>
    public static string FavourTune(Favour favour, string? from = null) =>
        from is not null ? from == "sparrow" ? Sounds.SparrowComing : Sounds.EagleComing
        : favour is Favour.Comms or Favour.Alarm or Favour.Camera or Favour.Lights or Favour.Lock or Favour.Telephone or Favour.Shot ? Sounds.SparrowComing : Sounds.EagleComing;
}
