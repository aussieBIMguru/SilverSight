using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Weapons;

namespace SilverSight.Game.Audio;

// Act Two's armoury and the window ambush (R40): which sound each thing the sim reports makes.
public sealed partial class SoundDirector
{
    /// <summary>How far the rope and boots outside a window are heard, and the crash of one coming in, in metres. First guesses.</summary>
    public const float RopeSoundMetres = 22f, WindowCrashMetres = 60f;

    /// <summary>How far each kind of burst is heard, in metres.</summary>
    public const float BangMetres = 90f, SmokeSoundMetres = 20f;

    private void ApplyActTwoEvents(GameSim sim)
    {
        foreach (SimEvent simEvent in sim.Events)
        {
            switch (simEvent.Kind)
            {
                case SimEventKind.FormChanging:
                    // What is in the hand is still the old form when a change begins.
                    WeaponDefinition? from = simEvent.Detail >= 0 && simEvent.Detail < sim.Weapons.Slots.Count ? sim.Weapons.Slots[simEvent.Detail].Definition : null;
                    _player.Play(from is not null && (from.Id == Arsenal.Suitcase.Id || from.Id == Arsenal.SuitcaseGun.Id) ? Sounds.CaseCatches : Sounds.SilencerTurn, 0.9f);
                    break;

                case SimEventKind.BurstWentOff:
                    BurstKind kind = (BurstKind)simEvent.Detail;
                    Placed(sim, kind switch { BurstKind.Flash => Sounds.FlashbangBang, BurstKind.Smoke => Sounds.SmokeHiss, BurstKind.Pulse => Sounds.PulseBurst, _ => Sounds.StunThump },
                        simEvent.Position, kind == BurstKind.Smoke ? SmokeSoundMetres : BangMetres);
                    break;

                case SimEventKind.TripBombLaid:
                    Placed(sim, Sounds.TripClamp, simEvent.Position, SmallSoundMetres);
                    break;

                case SimEventKind.TripBombArmed:
                    Placed(sim, Sounds.TripLive, simEvent.Position, SmallSoundMetres);
                    break;

                case SimEventKind.TripBombTaken:
                    _player.Play(Sounds.TripClamp, 0.8f, pitch: 0.2f);
                    break;

                case SimEventKind.RopeDown:
                    Placed(sim, Sounds.RopeOnGlass, simEvent.Position, RopeSoundMetres);
                    break;

                case SimEventKind.WindowCrashed:
                    Placed(sim, Sounds.WindowCrash, simEvent.Position, WindowCrashMetres);
                    break;

                case SimEventKind.LiftMoved:
                    // Setting off, or arriving.
                    _player.Play(simEvent.Amount > 0f ? Sounds.LiftStarts : Sounds.LiftStops, 0.9f);
                    break;

                case SimEventKind.JumpBegan:
                    _player.Play(Sounds.OverTheEdge);
                    break;

                case SimEventKind.CanopyOpened:
                    _player.Play(Sounds.CanopyFills);
                    break;

                case SimEventKind.BreachLanded:
                    Placed(sim, Sounds.BootsLand, simEvent.Position, SmallSoundMetres);
                    break;
            }
        }
    }
}
