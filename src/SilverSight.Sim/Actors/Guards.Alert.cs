using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

// Decisions, once something is wrong: the ladder from curious, through investigating and spotted, to
// searching and giving up. Every state here has a way back to his post. Bodies and the alarm are in
// Guards.Alarm.cs; hold-ups and dropped guns in Guards.HoldUp.cs; who answers a noise in Guards.Hear.cs.
public sealed partial class Guards
{
    /// <summary>Seconds between plans of a way to someone who is moving.</summary>
    private const float ChaseReplanSeconds = 0.5f;

    /// <summary>How far each side he turns his head and body while looking about, in degrees.</summary>
    private const float LookAboutDegrees = 70f;

    /// <summary>
    /// A curious guard loses interest when his notice falls to this share of what made him curious, and no
    /// sooner than this many seconds after he stopped to look.
    /// </summary>
    private const float CuriousEndsShare = 0.4f;

    /// <inheritdoc cref="CuriousEndsShare"/>
    private const float CuriousLeastSeconds = 1.5f;

    /// <summary>How far above a wary guard's resting notice still counts as "nothing came of it".</summary>
    private const float CuriousEndsMargin = 0.01f;

    /// <summary>Seconds after which a guard gives up walking to something he can't seem to reach.</summary>
    private const float InvestigateMostSeconds = 30f;

    /// <summary>Within this of where he was going, in metres, a search starts where he stands.</summary>
    private const float SearchStartsWithin = 1f;

    /// <summary>How far past the distance he follows at he lets you get before closing up again, in metres.</summary>
    private const float FollowSlackMetres = 0.5f;

    /// <summary>Notice 0.35: he stops what he is doing and looks your way.</summary>
    private void BecomeCurious(int index)
    {
        GuardState guard = _guards[index];
        EndChat(index);
        Halt(index);
        SetMind(index, GuardMind.Curious);
        Face(index, guard.Interest);
        Say(index, Pick(GuardLines.Curious), shout: false);
    }

    private void ThinkCurious(int index)
    {
        GuardState guard = _guards[index];
        Face(index, guard.Interest);

        // The way out is measured from where his notice rests: a wary guard's never drains to nothing, and
        // one fixed line under that would leave him standing curious for the rest of the mission.
        float rests = guard.Wary ? Tuning.WaryNotice : 0f;
        float lostInterestBelow = MathF.Max(Tuning.CuriousAt * CuriousEndsShare, rests + CuriousEndsMargin);
        if (guard.Notice >= Tuning.SuspiciousAt)
        {
            StartInvestigate(index, Pick(GuardLines.Suspicious));
        }
        else if (guard.Notice < lostInterestBelow && guard.MindSeconds > CuriousLeastSeconds)
        {
            // Nothing came of it.
            ReturnToPost(index);
        }
    }

    /// <summary>Notice 0.7: he turns fully, gun half raised, and walks to where he saw or heard it.</summary>
    private void StartInvestigate(int index, string? line)
    {
        GuardState guard = _guards[index];
        EndChat(index);
        SetMind(index, GuardMind.Investigate);
        if (line is not null)
        {
            Say(index, line, shout: false);
        }

        guard.ClosingIn = false;
        guard.Pausing = false;
        guard.AimLeft = 0f;
        guard.ReplanIn = ChaseReplanSeconds;
        if (!GoTo(index, guard.Interest, Tuning.WarySpeed))
        {
            Face(index, guard.Interest);
        }
    }

    private void ThinkInvestigate(int index, float stepSeconds)
    {
        GuardState guard = _guards[index];
        if (guard.ClosingIn && ThinkCloseIn(index, stepSeconds))
        {
            return;
        }

        // While he can still see it move, he keeps heading for where it is now.
        if (guard.SeesPlayer && guard.ReplanIn <= 0f)
        {
            guard.ReplanIn = ChaseReplanSeconds;
            GoTo(index, guard.Interest, Tuning.WarySpeed);
        }

        if (guard.Path.Done || guard.WishSpeed <= 0f || guard.MindSeconds > InvestigateMostSeconds)
        {
            // Nothing there. A proper search if he has real cause; otherwise one look round and back.
            StartSearch(index, guard.Searches ? Tuning.SearchPlaces : 1);
        }
    }

    /// <summary>Notice 1: spotted. He shouts, and from now on he knows you are there.</summary>
    private void Spot(int index)
    {
        GuardState guard = _guards[index];
        if (OnlyTells(index) || WarnsFirst(index))
        {
            return;
        }

        EndChat(index);
        _faceKnown = true;
        guard.HasSpotted = true;
        guard.Alert = true;
        guard.Notice = 1f;
        guard.Searches = true;
        guard.FoundBody = -1;
        Halt(index);
        SetMind(index, GuardMind.Spotted);
        StartFight(index);
        Say(index, Pick(GuardLines.Spotted), shout: true);
        RaiseOthers(index, Cause.Spotted);

        // An officer points, shouts, and goes for the alarm first if it is nearer to him than you are. If
        // there is no way to a button he stays and fights: leaving to search would only have him spot you
        // afresh at the next step, and the one after, without ever firing.
        FigureState body = _figures.States[guard.Figure];
        if (Tuning.Shoots && guard.Def.Kind == GuardKind.Officer && !AlarmOn
            && NearestWorkingAlarm(body.Position, out float toAlarm) >= 0 && toAlarm < Vector3.Distance(body.Position, guard.Interest))
        {
            StartRunForAlarm(index, searchIfNone: false);
        }
    }

    /// <summary>
    /// Spotted, with no gun in his hand or with shooting switched off: he comes to within a few metres and
    /// faces you. Out of his sight for a few seconds, he goes to where he last saw you and searches.
    /// </summary>
    private void ThinkSpotted(int index, in PlayerSeen player)
    {
        GuardState guard = _guards[index];
        FigureState body = _figures.States[guard.Figure];
        guard.Notice = 1f;
        if (!guard.SeesPlayer && guard.UnseenSeconds >= Tuning.LoseSeconds)
        {
            StartSearch(index, Tuning.SearchPlaces);
            return;
        }

        float distance = Vector2.Distance(new Vector2(body.Position.X, body.Position.Z), new Vector2(guard.Interest.X, guard.Interest.Z));
        bool closeEnough = guard.SeesPlayer && distance <= Tuning.FollowMetres;
        if (closeEnough)
        {
            Halt(index);
        }
        else if (guard.ReplanIn <= 0f && (distance > Tuning.FollowMetres + FollowSlackMetres || !guard.SeesPlayer))
        {
            guard.ReplanIn = ChaseReplanSeconds;
            GoTo(index, guard.Interest, guard.Limping ? Tuning.LimpSpeed : Tuning.WarySpeed);
        }

        if (guard.SeesPlayer)
        {
            Face(index, player.Feet);
        }
    }

    /// <summary>Goes to where he last saw or heard you, then checks a few places nearby.</summary>
    private void StartSearch(int index, int places)
    {
        GuardState guard = _guards[index];
        SetMind(index, GuardMind.Search);
        guard.SearchLeft = Math.Max(1, places);
        guard.SearchClock = Tuning.SearchSeconds;
        guard.LookAboutLeft = 0f;
        guard.LookingAbout = false;
        FigureState body = _figures.States[guard.Figure];
        bool there = Vector2.Distance(new Vector2(body.Position.X, body.Position.Z), new Vector2(guard.Interest.X, guard.Interest.Z)) < SearchStartsWithin;
        if (there || !GoTo(index, guard.Interest, Tuning.WarySpeed))
        {
            Halt(index);
        }
    }

    private void ThinkSearch(int index, float stepSeconds)
    {
        GuardState guard = _guards[index];
        guard.SearchClock -= stepSeconds;
        if (guard.WishSpeed > 0f && !guard.Path.Done && guard.SearchClock > 0f)
        {
            return;
        }

        // Arrived: stand and look about, left and right.
        FigureState body = _figures.States[guard.Figure];
        if (!guard.LookingAbout)
        {
            Halt(index);
            guard.LookingAbout = true;
            guard.LookAboutLeft = Tuning.LookAboutSeconds;
            guard.LookBase = body.Yaw;
        }

        guard.LookAboutLeft -= stepSeconds;
        float through = 1f - MathF.Max(0f, guard.LookAboutLeft) / Tuning.LookAboutSeconds;
        guard.FaceYaw = guard.LookBase + MathF.Sin(through * MathF.Tau) * (LookAboutDegrees * MathF.PI / 180f);
        guard.Facing = true;
        if (guard.LookAboutLeft > 0f)
        {
            return;
        }

        guard.LookingAbout = false;
        guard.SearchLeft--;
        if (guard.SearchLeft <= 0 || guard.SearchClock <= 0f || !GoToNextSearchPlace(index, body.Room))
        {
            GiveUp(index);
        }
    }

    /// <summary>How many rooms he thinks of before giving up, and of how many he will leave to a man already searching there.</summary>
    private const int SearchPlaceTries = 6;

    /// <inheritdoc cref="SearchPlaceTries"/>
    private const int SearchPlaceTriesApart = 4;

    /// <summary>Picks a room next to one, for choice one nobody else is searching, and walks to the middle of it.</summary>
    private bool GoToNextSearchPlace(int index, int from)
    {
        if (from < 0)
        {
            return false;
        }

        Room room = _level.Rooms[from];
        int portals = room.Portals.Count;
        for (int tries = 0; tries < SearchPlaceTries && portals > 0; tries++)
        {
            Portal portal = _level.Portals[room.Portals[(int)(_random.NextFloat() * portals) % portals]];
            if (!_planner.CanCross(portal, room.Index))
            {
                continue;
            }

            // A doorway's own little room is no place to search: go on through to what is beyond it.
            Room beyond = _level.Rooms[portal.Other(room.Index)];
            if (beyond.Portals.Count == 2 && Vector2.Distance(beyond.Centre, (portal.A + portal.B) / 2f) < 0.4f)
            {
                int onward = beyond.Portals[0] == portal.Index ? beyond.Portals[1] : beyond.Portals[0];
                beyond = _level.Rooms[_level.Portals[onward].Other(beyond.Index)];
            }

            if (tries < SearchPlaceTriesApart && SearchedByAnother(index, beyond.Index))
            {
                continue;
            }

            Vector3 middle = new(beyond.Centre.X, beyond.FloorAt(beyond.Centre), beyond.Centre.Y);
            if (GoTo(index, middle, Tuning.WarySpeed))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// The search came to nothing. He says so and goes back to his round, but if he had real cause he stays
    /// wary for the rest of the mission: gun ready, and quicker to notice.
    /// </summary>
    private void GiveUp(int index)
    {
        GuardState guard = _guards[index];
        bool hadCause = guard.HasSpotted || guard.Searches;
        Say(index, Pick(guard.HasSpotted ? GuardLines.Lost : hadCause ? GuardLines.NothingHere : GuardLines.Nothing), shout: false);
        guard.HasSpotted = false;
        guard.Searches = false;
        guard.Responding = false;
        guard.ClosingIn = false;
        guard.Wary |= hadCause;
        guard.Notice = guard.Wary ? Tuning.WaryNotice : 0f;
        ReturnToPost(index);
    }
}
