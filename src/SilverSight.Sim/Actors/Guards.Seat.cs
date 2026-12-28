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

    /// <summary>
    /// True while any man on his feet has the player in sight. For the HUD: crouching behind something
    /// with nobody looking is hiding, and the screen should not tell a hidden player to stand up.
    /// </summary>
    public bool AnyoneSees
    {
        get
        {
            for (int i = 0; i < _guards.Length; i++)
            {
                GuardState guard = _guards[i];
                if (guard.SeesPlayer && !_figures.States[guard.Figure].IsDown && !guard.Senseless && guard.Mind is not (GuardMind.Reserve or GuardMind.Down))
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>True while anyone has the player in sight or is out looking for them.</summary>
    public bool Hunting
    {
        get
        {
            for (int i = 0; i < _guards.Length; i++)
            {
                GuardState guard = _guards[i];
                if (_figures.States[guard.Figure].IsDown || guard.Senseless || guard.GaveUpForGood || guard.Mind is GuardMind.Reserve or GuardMind.Down)
                {
                    continue;
                }

                if (guard.SeesPlayer || guard.HasSpotted || guard.Mind is GuardMind.Investigate or GuardMind.Search or GuardMind.Spotted or GuardMind.Curious or GuardMind.Cover)
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>
    /// Takes a guard out of the level for good: he was aboard something that has been left behind. He
    /// senses nothing, goes nowhere, fires at nobody, and no alarm brings him. (Hiding his figure was not
    /// enough: the men in TRAIN's dropped coach went on thinking, and an alarm ran them to a door that
    /// opened on the night, where they shot the player unseen.)
    /// </summary>
    public void CarryAway(int index)
    {
        GuardState guard = _guards[index];
        guard.Posed = true;
        guard.Seated = guard.Asleep = false;
        guard.Mind = GuardMind.Down;
        guard.Alert = guard.SeesPlayer = guard.HasSpotted = false;
        guard.Notice = 0f;
        guard.WishSpeed = 0f;
        guard.Path.Clear();
    }

    /// <summary>Sits a guard where the level put him, at the start.</summary>
    private void Sit(GuardState guard)
    {
        guard.Seated = true;
        _figures.Play(guard.Figure, Poses.Find("sit"), 0f);

        // Struck before he is up, he slumps where he sits.
        _figures.States[guard.Figure].DownClip = Poses.Find("sit_slump");
    }

    /// <summary>Whether a seated man has no reason yet to get up.</summary>
    /// <remarks>
    /// Seeing the player gets him up only when they are plainly not one of his own or a passenger. Under
    /// a cover that holds, a man going down the aisle is nothing to stand for: it is doubt that gets him up.
    /// </remarks>
    private bool StaysSeated(GuardState guard) =>
        !guard.Blind && guard.Mind == GuardMind.Post && guard.Notice < Suspicious && !guard.Alert && !(guard.SeesPlayer && !Disguised) && !AlarmOn;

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
    /// Moves a seated man forward off his seat, once: standing up, he needs floor. Sat where
    /// the level put him he is inside the seat's box.
    /// </summary>
    private void LeaveSeat(GuardState guard)
    {
        guard.Seated = false;
        FigureState body = _figures.States[guard.Figure];
        body.DownClip = null;
        if (body.Room < 0)
        {
            return;
        }

        // Forward if there is floor there; with a table in front, out to one side or the other, as far
        // as it takes to be clear of the seat he was on.
        Vector3 forward = new(-MathF.Sin(body.Yaw), 0f, -MathF.Cos(body.Yaw)), side = new(forward.Z, 0f, -forward.X);
        ReadOnlySpan<Vector3> ways = [forward, side * 1.5f, -side * 1.5f, side * 2.2f, -side * 2.2f, forward * 1.5f, side, -side];
        foreach (Vector3 way in ways)
        {
            Vector3 there = body.Position + way * OffSeatMetres;
            if (FloorIsClear(there, body.Room))
            {
                body.Position = there;
                return;
            }
        }
    }

    /// <summary>Whether a spot is inside a room, a body's width clear of its walls, and not inside anything standing on its floor.</summary>
    private bool FloorIsClear(Vector3 at, int room)
    {
        const float Body = 0.3f;
        foreach ((float dx, float dz) in ((float, float)[])[(0f, 0f), (Body, 0f), (-Body, 0f), (0f, Body), (0f, -Body)])
        {
            if (!_level.Rooms[room].ContainsPlan(new Vector2(at.X + dx, at.Z + dz)))
            {
                return false;
            }
        }

        foreach (PropDef prop in _level.Def.Props)
        {
            // What is only looked at, or is going by outside, is in nobody's way.
            if (prop.Scenery || prop.Passing)
            {
                continue;
            }

            if (prop.Min.Y < at.Y + 0.3f && prop.Max.Y > at.Y && at.X > prop.Min.X - Body && at.X < prop.Max.X + Body && at.Z > prop.Min.Z - Body && at.Z < prop.Max.Z + Body)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// A man who takes the player for one of his own, or for a passenger, does not stand in their way:
    /// the player can brush past him in a corridor. The moment he suspects them he is solid again.
    /// </summary>
    private void GiveWayToThoseHeTrusts()
    {
        for (int i = 0; i < _guards.Length; i++)
        {
            GuardState guard = _guards[i];
            FigureState body = _figures.States[guard.Figure];
            body.GivesWay = Disguised && Fault is DisguiseFault.None or DisguiseFault.TooClose && !body.IsDown && !guard.HasSpotted && !guard.Alert
                && guard.Notice < Suspicious && guard.Mind is GuardMind.Post or GuardMind.Patrol or GuardMind.Chat;
        }
    }
}
