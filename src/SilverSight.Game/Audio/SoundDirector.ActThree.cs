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

                case SimEventKind.RoundTurned:
                    Placed(sim, Sounds.RoundTurned, simEvent.Position, SteelMetres);
                    break;

                case SimEventKind.OverloaderSet:
                    _player.Play(simEvent.Amount > 0f ? Sounds.OverloaderOn : Sounds.OverloaderOff, 0.9f);
                    break;

                case SimEventKind.WiringBlown:
                    Placed(sim, Sounds.WiringBlows, simEvent.Position, SteelMetres);
                    break;

                case SimEventKind.CradleMoved:
                    _player.Play(simEvent.Amount > 0f ? Sounds.LineStarts : Sounds.CradleStops, LineVolume);
                    break;

                case SimEventKind.TwinLeapt:
                    Placed(sim, Sounds.TwinLeaps, simEvent.Position, BladeMetres);
                    break;

                case SimEventKind.TwinLanded:
                    Placed(sim, simEvent.Amount > 0f ? Sounds.YangLands : Sounds.TwinLands, simEvent.Position, SteelMetres);
                    break;

                case SimEventKind.TwinCaught:
                    Placed(sim, Sounds.TwinCaught, simEvent.Position, SteelMetres);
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

                case SimEventKind.LineStopped:
                    _player.Play(Sounds.LineStops, LineVolume);
                    break;

                case SimEventKind.LineStarted:
                    _player.Play(Sounds.LineStarts, LineVolume);
                    break;

                case SimEventKind.MachineMet:
                    Placed(sim, Sounds.MachineJams, simEvent.Position, SteelMetres);
                    break;

                case SimEventKind.AlarmPressedDead:
                    Placed(sim, Sounds.DeadButton, simEvent.Position, BladeMetres);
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

        // A winch sounds as a belt does, and there are never both (HOTEL's cradle).
        float near = sim.Cradle == CradleStage.Going ? CradleShare : sim.LineRuns ? BeltShare(sim.MetresToBelt(sim.Player.Eye)) : 0f;
        _belts += (near - _belts) * (1f - MathF.Exp(-LoopEase * frameSeconds));
        _player.SetLoop(Sounds.BeltRuns, _belts * BeltVolume * _duck);
    }

    /// <summary>How loud the line stopping and starting is, how loud the belts are beside one, and from how far off they are heard at all, in metres. First guesses.</summary>
    public const float LineVolume = 0.7f, BeltVolume = 0.35f, BeltHeardMetres = 16f;

    /// <summary>How loud the cradle's winch is to somebody in it, as a share of a belt beside one. A first guess.</summary>
    public const float CradleShare = 0.7f;

    private float _belts;

    /// <summary>How much of the belts is heard from so far off. Pure.</summary>
    public static float BeltShare(float metres) => Math.Clamp(1f - metres / BeltHeardMetres, 0f, 1f);

    private void HushWater()
    {
        _underWater = _belts = 0f;
        _player.SetLoop(Sounds.UnderWater, 0f);
        _player.SetLoop(Sounds.BeltRuns, 0f);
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
