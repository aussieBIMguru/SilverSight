using System.Numerics;
using SilverSight.Sim.Bodies;

namespace SilverSight.Sim.Actors;

// People who keep down (CARRIER, R66): a sailor with no gun once the alarm is ringing, and the whole crew once somebody worse than the
// player has come aboard (GameSim.Truce.cs).
public sealed partial class Guards
{
    private static readonly PoseClip KeepsDown = Poses.Find("cower");

    /// <summary>Somebody stops being against the player for good: they forget them, and keep down. Whoever was still to come never does.</summary>
    public void StandDown(int index)
    {
        GuardState guard = _guards[index];
        FigureState body = _figures.States[guard.Figure];
        if (guard.Mind == GuardMind.Reserve)
        {
            CarryAway(index);
            return;
        }

        if (body.IsDown || body.Absent)
        {
            return;
        }

        EndChat(index);
        StopFiring(guard);
        Halt(index);
        guard.Truce = true;

        // Not one of those out looking any more: counted as one, he kept the newcomers from being sent.
        guard.Responding = guard.ClosingIn = false;
        if (guard.Seated)
        {
            StandUp(index);
        }
    }

    /// <summary>Whether somebody who has stood down has a gun and is fit to use it.</summary>
    public bool FightsInTruce(int index)
    {
        GuardState guard = _guards[index];
        FigureState body = _figures.States[guard.Figure];
        return guard is { Truce: true, Armed: true, Posed: false, Asleep: false } && !body.IsDown && !body.Absent;
    }

    /// <summary>Has one of them stand and hold a gun on a newcomer until a time.</summary>
    public void AimInTruce(int index, Vector3 at, double untilSeconds) => HoldOnAlly(index, at, untilSeconds);

    /// <summary>One step of somebody who has stood down: nothing they see or hear of the player is anything to them.</summary>
    private void StepTruce(int index)
    {
        GuardState guard = _guards[index];
        guard.SeesPlayer = guard.HasSpotted = false;
        guard.Notice = 0f;
        guard.FoundBody = -1;
        guard.Mind = GuardMind.Post;

        // A shot or a shout will have set them off to look: not now.
        Halt(index);
        bool aims = guard.Armed && _now < guard.AllyUntil;
        if (aims)
        {
            Face(index, guard.AllyAt);
        }

        guard.Stance = aims ? null : KeepsDown;
        guard.InHabit = false;
        _figures.SetArms(guard.Figure, aims ? GuardClips.AimArms : null);
    }

    /// <summary>A man with no gun who knows the player, and isn't on his way to a button: he stops where he is, and comes no nearer. Five who came close, as a man who has lost his gun does, walled the player in.</summary>
    private void StayOutOfReach(int index, in PlayerSeen player)
    {
        GuardState guard = _guards[index];
        guard.Notice = 1f;
        if (!guard.SeesPlayer && guard.UnseenSeconds >= Tuning.LoseSeconds)
        {
            StartSearch(index, Tuning.SearchPlaces);
            return;
        }

        Halt(index);
        if (guard.SeesPlayer)
        {
            Face(index, player.Feet);
        }
    }

    /// <summary>A man with no gun, and the alarm ringing: he has done what he can, and gets down where he is. True if that is all he does this step.</summary>
    private bool KeepsOutOfIt(int index)
    {
        GuardState guard = _guards[index];
        if (!guard.Def.Unarmed || guard.Mind == GuardMind.HandsUp)
        {
            return false;
        }

        if (!AlarmOn)
        {
            if (guard.Stance == KeepsDown)
            {
                guard.Stance = null;
            }

            return false;
        }

        Halt(index);
        guard.Stance = KeepsDown;
        return true;
    }
}
