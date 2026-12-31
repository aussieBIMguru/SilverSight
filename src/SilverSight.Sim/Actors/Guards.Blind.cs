using System.Numerics;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

// A guard blinded by a flash (R40): he sees nothing, stands where he is with his hands to his eyes, and may
// loose a few rounds at where he last knew the player to be. When it passes he goes looking. While it lasts
// he can be struck down like a man who never saw it coming.
public sealed partial class Guards
{
    /// <summary>The chance that a man who had the player in his sights fires blind, and the most rounds he spends. First guesses.</summary>
    public const float WildChance = 0.6f;

    /// <inheritdoc cref="WildChance"/>
    public const int WildRounds = 4;

    /// <summary>Seconds before the first of them, and between one and the next.</summary>
    private const float WildAfterSeconds = 0.7f, WildGapSeconds = 0.3f;

    /// <summary>How wide of where he last knew the player his blind rounds go, in degrees either side.</summary>
    private const float WildDegrees = 16f;

    /// <summary>
    /// Blinds a guard. Does nothing to one who is down, asleep, waiting out of the level, or has his hands
    /// up, nor to the mission's duellist, who fights by his own rules.
    /// </summary>
    /// <param name="index">Which guard.</param>
    /// <param name="seconds">For how long.</param>
    /// <param name="at">Where the flash was: what he goes to look at afterwards, if he had seen nobody.</param>
    /// <param name="room">The room that is in.</param>
    public void Blind(int index, float seconds, Vector3 at, int room)
    {
        GuardState guard = _guards[index];
        if (_figures.States[guard.Figure].IsDown || guard.Posed || guard.Senseless || index == _duellist
            || guard.Mind is GuardMind.Reserve or GuardMind.HandsUp or GuardMind.Down)
        {
            return;
        }

        EndChat(index);
        StopFiring(guard);
        guard.BlindLeft = MathF.Max(guard.BlindLeft, seconds);
        guard.FleeLeft = guard.ThrowIn = 0f;
        guard.Alert = true;
        guard.WildLeft = 0;
        if (guard.HasSpotted && guard.Armed && guard.Magazine > 0 && Tuning.Shoots && !CatchesNotShoots && _random.NextFloat() < WildChance)
        {
            guard.WildLeft = Math.Min(WildRounds, guard.Magazine);
            guard.ShotIn = WildAfterSeconds;
        }

        if (!guard.HasSpotted)
        {
            guard.Interest = at;
            guard.InterestRoom = room;
        }

        Halt(index);
    }

    /// <summary>One step of being blind.</summary>
    private void StepBlind(int index, float stepSeconds, List<SimEvent> events)
    {
        GuardState guard = _guards[index];
        guard.SeesPlayer = false;
        guard.ClearRays = 0;
        guard.Exposure = 0f;
        guard.UnseenSeconds += stepSeconds;
        if (guard.BlindLeft <= 0f)
        {
            SeesAgain(index);
            return;
        }

        // Whatever he has heard meanwhile may have changed his mind; it doesn't get him walking.
        Halt(index);
        bool firing = guard.WildLeft > 0;
        if (guard.KneeLeft <= 0f)
        {
            guard.Stance = firing ? null : ReactionClips.Blinded;
        }

        _figures.SetArms(guard.Figure, firing ? GuardClips.AimArms : null);
        guard.WasBlind = true;
        if (firing)
        {
            Face(index, _lastKnownPlayer);
            guard.ShotIn -= stepSeconds;
            if (guard.ShotIn <= 0f)
            {
                FireWild(index, events);
            }
        }
    }

    private void FireWild(int index, List<SimEvent> events)
    {
        GuardState guard = _guards[index];
        guard.WildLeft--;
        guard.Magazine--;
        guard.ShotIn = WildGapSeconds;
        Vector3 muzzle = MuzzleOf(index);
        float off = (_random.NextFloat() * 2f - 1f) * WildDegrees * MathF.PI / 180f;
        float yaw = _figures.States[guard.Figure].Yaw + off;
        Vector3 aim = Vector3.Normalize(new Vector3(-MathF.Sin(yaw), (_random.NextFloat() - 0.5f) * 0.2f, -MathF.Cos(yaw)));
        bool officer = guard.Def.Kind == GuardKind.Officer;
        Shots.Add(new GuardShot(index, muzzle, aim, (officer ? Tuning.PistolDamage : Tuning.RifleDamage) * Tuning.DamageScale, guard.Gun));
        events.Add(new SimEvent(SimEventKind.GuardFired, guard.Figure, muzzle, 0f, aim, officer ? 0 : 1));
    }

    /// <summary>His eyes clear: he goes to look, unless he is one of those already storming the place, who come on.</summary>
    private void SeesAgain(int index)
    {
        GuardState guard = _guards[index];
        guard.WasBlind = false;
        guard.BlindLeft = 0f;
        guard.WildLeft = 0;
        guard.FoundBody = guard.AlarmButton = -1;
        guard.ClosingIn = false;
        guard.Notice = MathF.Max(guard.Notice, Suspicious);
        if (guard.KneeLeft <= 0f)
        {
            guard.Stance = null;
        }

        if (!guard.Armed && guard.DroppedGun >= 0)
        {
            SetMind(index, GuardMind.Post);
        }
        else if (guard.Wave >= SiegeDef.FirstWave)
        {
            GoTo(index, guard.Interest, Tuning.WarySpeed);
        }
        else
        {
            StartSearch(index, Tuning.SearchPlaces);
        }

        CarryGunFor(index);
    }
}
