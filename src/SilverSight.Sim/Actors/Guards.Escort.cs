using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

// Guards who are on your own side (ARCHIVE; Gavin, 24 Dec 2026: "walked out once, then fail"). Where a
// mission has an EscortDef nobody fires. A man who is sure of you comes after you at a run, and when he
// reaches you, you are caught. What follows is the sim's business (GameSim.Escort.cs).
public sealed partial class Guards
{
    /// <summary>True where the mission's guards catch and never shoot.</summary>
    public bool CatchesNotShoots => _level.Def.Mission?.Escort is not null;

    /// <summary>The guard who has just reached the player, or −1. The sim reads it each step and clears it.</summary>
    public int CaughtBy { get; set; } = -1;

    /// <summary>A guard who has seen the player for what they are, where nobody shoots: he closes in.</summary>
    private void ThinkCatch(int index, in PlayerSeen player)
    {
        GuardState guard = _guards[index];
        FigureState body = _figures.States[guard.Figure];
        StopFiring(guard);
        if (!guard.SeesPlayer)
        {
            if (guard.UnseenSeconds >= Tuning.LoseSeconds)
            {
                StartSearch(index, Tuning.SearchPlaces);
            }
            else if (guard.ReplanIn <= 0f)
            {
                guard.ReplanIn = ChaseReplanSeconds;
                GoTo(index, guard.Interest, Tuning.RunSpeed);
            }

            return;
        }

        _lastKnownPlayer = player.Feet;
        _lastKnownRoom = player.Room;
        float reach = _level.Def.Mission?.Escort?.CatchMetres ?? 0f;
        if (Vector3.Distance(body.Position, player.Feet) <= reach)
        {
            Halt(index);
            Face(index, player.Feet);
            CaughtBy = index;
            return;
        }

        if (guard.ReplanIn <= 0f)
        {
            guard.ReplanIn = ChaseReplanSeconds;
            if (!GoTo(index, player.Feet, Tuning.RunSpeed))
            {
                Face(index, player.Feet);
            }
        }
    }

    /// <summary>
    /// Everybody stands down: nobody is sure of anything any more, nobody is looking, the alarm is off,
    /// and each goes back to his round. What happens after someone has been walked back to the desk.
    /// </summary>
    public void StandDown(List<Core.SimEvent> events)
    {
        StopAlarm(events);
        CaughtBy = -1;
        for (int i = 0; i < _guards.Length; i++)
        {
            GuardState guard = _guards[i];
            if (guard.Senseless || guard.Posed || guard.Mind is GuardMind.Down or GuardMind.Reserve or GuardMind.HandsUp)
            {
                continue;
            }

            StopFiring(guard);
            guard.HasSpotted = false;
            guard.Notice = 0f;
            guard.Alert = false;
            guard.Searches = false;
            guard.Responding = false;
            guard.ClosingIn = false;
            guard.UnderFireLeft = 0f;
            guard.Warned = false;
            guard.WarnLeft = 0f;
            guard.UnseenSeconds = 999f;
            ReturnToPost(i);
        }
    }

    /// <summary>A guard says a line the level gives him: for the one who does the catching.</summary>
    public void SayLine(int index, string text)
    {
        if (index >= 0 && index < _guards.Length && text.Length > 0)
        {
            Say(index, text, shout: false);
        }
    }
}