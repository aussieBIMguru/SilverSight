using System.Numerics;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

// Men sat down (TRAIN; Gavin, 24 Dec 2026: "some carriages have guards who are sitting but stand and
// face and gun at you"). Unlike a sleeper, a seated man sees and hears as well as anyone. He stays in his
// seat while nothing troubles him; the moment he is suspicious, hears something, is hurt or the alarm
// goes, he is on his feet in front of the seat and is an ordinary guard from then on. He does not sit again.
public sealed partial class Guards
{
    /// <summary>How far in front of his seat a man stands up, or falls, in metres.</summary>
    public const float OffSeatMetres = People.OffSeatMetres;

    /// <summary>Seconds to blend from sitting to standing.</summary>
    public const float StandUpSeconds = 0.35f;

    /// <summary>
    /// Drops a guard to one knee for a moment, unhurt, to get under something coming: the men on a
    /// train's roofs know the line, and duck for its gantries.
    /// </summary>
    public void Duck(int index, float seconds)
    {
        GuardState guard = _guards[index];
        if (_figures.States[guard.Figure].IsDown || guard.Posed || guard.Seated || guard.Mind == GuardMind.Reserve || guard.KneeLeft >= seconds)
        {
            return;
        }

        guard.KneeLeft = seconds;
        guard.Stance = ReactionClips.KneeRight;
    }

    /// <summary>
    /// Brings out everyone held in reserve for a wave, with no alarm: they appear where the level left
    /// them and walk their routes, wary, looking for someone and not knowing where he is.
    /// </summary>
    public void CallOut(int wave)
    {
        for (int i = 0; i < _guards.Length; i++)
        {
            GuardState guard = _guards[i];
            if (guard.Wave != wave || guard.Mind != GuardMind.Reserve || _figures.States[guard.Figure].IsDown)
            {
                continue;
            }

            _figures.States[guard.Figure].Absent = false;
            guard.Mind = GuardMind.Post;
            guard.Wary = true;
            guard.Notice = MathF.Max(guard.Notice, Tuning.WaryNotice);
        }
    }

    /// <summary>
    /// Set by the sim while nothing has happened yet that would set anyone against the player (before a
    /// mission's staged shot): nobody senses them at all. A man posted outside a door is then only a man
    /// outside a door.
    /// </summary>
    public bool Unsuspecting { get; set; }

    /// <summary>True while anyone has the player in sight or is out looking for them.</summary>
    public bool Hunting
    {
        get
        {
            for (int i = 0; i < _guards.Length; i++)
            {
                GuardState guard = _guards[i];
                if (_figures.States[guard.Figure].IsDown || guard.Def.Dummy || guard.Mind is GuardMind.Reserve or GuardMind.Down)
                {
                    continue;
                }

                if (guard.SeesPlayer || guard.HasSpotted || guard.Mind is GuardMind.Investigate or GuardMind.Search or GuardMind.Spotted or GuardMind.Curious)
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>Sits a guard where the level put him, at the start.</summary>
    private void Sit(GuardState guard)
    {
        guard.Seated = true;
        _figures.Play(guard.Figure, Poses.Find("sit"), 0f);
    }

    /// <summary>Whether a seated man has no reason yet to get up.</summary>
    private bool StaysSeated(GuardState guard) =>
        guard.Mind == GuardMind.Post && guard.Notice < Suspicious && !guard.Alert && !guard.SeesPlayer && !AlarmOn;

    /// <summary>Gets a seated man to his feet in front of his seat. Does nothing to anyone else.</summary>
    private void StandUp(int index)
    {
        GuardState guard = _guards[index];
        if (!guard.Seated)
        {
            return;
        }

        LeaveSeat(guard);
        if (!_figures.States[guard.Figure].IsDown)
        {
            _figures.Play(guard.Figure, Poses.Find("idle"), StandUpSeconds);
        }
    }

    /// <summary>
    /// Moves a seated man forward off his seat, once: standing up, or falling, he needs floor. Sat where
    /// the level put him he is inside the seat's box.
    /// </summary>
    private void LeaveSeat(GuardState guard)
    {
        guard.Seated = false;
        FigureState body = _figures.States[guard.Figure];
        Vector3 there = body.Position + new Vector3(-MathF.Sin(body.Yaw), 0f, -MathF.Cos(body.Yaw)) * OffSeatMetres;
        if (body.Room >= 0 && _level.Rooms[body.Room].ContainsPlan(new Vector2(there.X, there.Z)))
        {
            body.Position = there;
        }
    }
}
