using System.Numerics;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

// What guards do as a group when they are shot at (R39; Gavin, 27 Dec 2026: "they all just walk about and
// check out men down one by one ... and if i began shooting at groups they dont clue on that theyre being
// shot at"). A shot that concerns a man puts him under fire for a while. A few close in together and stop
// short of the place; the rest hold where they are, guns up, facing it. Who hears what is in Guards.Hear.cs,
// and how the few get there in Guards.CloseIn.cs.
public sealed partial class Guards
{
    /// <summary>Why men are being sent to look.</summary>
    private enum Cause
    {
        /// <summary>A shot, or somebody hit by one.</summary>
        Shot,
        /// <summary>A shout from a man who has seen the player.</summary>
        Spotted,
        /// <summary>A shout over a body: nobody knows where the danger is.</summary>
        Body,
    }

    // Bodies somebody has already found, by figure: one man kneels over each, once.
    private bool[] _bodyKnown = [];
    private float _bodyTenseLeft;

    // Seconds since the first of those now out looking was sent.
    private float _teamAge;

    // Seconds until those who held come forward, once everyone who went is down.
    private float _nextTeamIn;

    /// <summary>True for a siege's or a party's men: they come straight for the player, and neither hold nor form up.</summary>
    private static bool Storms(GuardState guard) => guard.Wave >= SiegeDef.FirstWave && !guard.Def.OnRounds;

    /// <summary>Whether a guard answers fire as one of a group: not a man storming a house, nor a colleague who only catches.</summary>
    private bool ActsWithOthers(GuardState guard) => !Storms(guard) && !CatchesNotShoots;

    /// <summary>
    /// Whether a guard knows he is under attack: he has spotted the player, or has been under fire for long
    /// enough to have taken it in. The very shot that tells him doesn't count.
    /// </summary>
    public bool KnowsOfAttack(int index)
    {
        GuardState guard = _guards[index];
        return guard.HasSpotted || (guard.UnderFire && guard.UnderFireFor >= Tuning.KnowsAfterSeconds);
    }

    /// <summary>
    /// Whether a round that is about to strike a man's head staggers him instead of killing him. Only a man
    /// who knows he is under attack, only the first time, and never with a gun that always kills. Asking
    /// decides it, by chance on the middle difficulty: ask once for each round that lands.
    /// </summary>
    /// <param name="figure">The figure struck.</param>
    /// <param name="gun">What it was fired from.</param>
    public bool HeadShotStaggers(int figure, WeaponDefinition gun)
    {
        int index = GuardOf(figure);
        if (index < 0 || gun.HeadAlwaysKills || gun.Pellets > 1 || Tuning.HeadStaggerChance <= 0f)
        {
            return false;
        }

        GuardState guard = _guards[index];
        if (guard.HeadStaggered || guard.Senseless || guard.Posed || guard.Mind == GuardMind.HandsUp || !KnowsOfAttack(index))
        {
            return false;
        }

        return Tuning.HeadStaggerChance >= 1f || _random.NextFloat() < Tuning.HeadStaggerChance;
    }

    /// <summary>Counts down how long the group's memory lasts. Once a step.</summary>
    private void StepGroup(float stepSeconds)
    {
        _teamAge += stepSeconds;
        _bodyTenseLeft = MathF.Max(0f, _bodyTenseLeft - stepSeconds);
        if (_nextTeamIn <= 0f)
        {
            return;
        }

        _nextTeamIn -= stepSeconds;
        if (_nextTeamIn <= 0f && !Frozen && CountResponding() == 0)
        {
            SendNextTeam();
        }
    }

    /// <summary>
    /// One of those who went to look has gone down. If he was the last of them, those who held come next, a
    /// few together, in a moment: a garrison doesn't go to sleep because its first three are dead.
    /// </summary>
    private void NoteResponderDown()
    {
        if (CountResponding() == 0)
        {
            _nextTeamIn = Tuning.NextTeamSeconds;
        }
    }

    /// <summary>Sends the nearest few of those still holding to where they think the shots came from.</summary>
    private void SendNextTeam()
    {
        Span<int> holding = stackalloc int[_guards.Length];
        Span<float> how = stackalloc float[_guards.Length];
        int count = 0, nearest = -1;
        float best = float.MinValue;
        for (int i = 0; i < _guards.Length; i++)
        {
            GuardState guard = _guards[i];
            FigureState body = _figures.States[guard.Figure];
            if (guard.Mind != GuardMind.Cover || !guard.UnderFire || body.IsDown)
            {
                continue;
            }

            float strength = -Vector3.Distance(body.Position, guard.ThreatAt);
            holding[count] = i;
            how[count++] = strength;
            if (strength > best)
            {
                best = strength;
                nearest = i;
            }
        }

        if (nearest >= 0)
        {
            Dispatch(holding, how, count, _guards[nearest].ThreatAt, _guards[nearest].ThreatRoom, Cause.Shot);
        }
    }

    /// <summary>Set by the sim as the player fires: a silenced round from further off than this, in metres, is not placed. 0 where every shot is.</summary>
    internal float UnplacedBeyond { get; set; }

    private bool Unplaced(Vector3 from, Vector3 at) => UnplacedBeyond > 0f && Vector3.DistanceSquared(from, at) > UnplacedBeyond * UnplacedBeyond;

    /// <summary>He knows he is being shot at, and from where.</summary>
    private void PutUnderFire(GuardState guard, Vector3 from, int room)
    {
        if (!guard.UnderFire)
        {
            guard.UnderFireFor = 0f;
        }

        guard.UnderFireLeft = Tuning.UnderFireSeconds;
        guard.ThreatAt = from;
        guard.ThreatRoom = room;
    }

    /// <summary>
    /// A man has been hit, and may have gone down. Whoever saw it, and whoever stands close by whichever way
    /// he looks, knows they are being shot at. Any who can see who did it have spotted them; of the rest a
    /// few go to look, together, and the others hold.
    /// </summary>
    /// <param name="victim">The guard hit.</param>
    /// <param name="shotFrom">Where it was fired from.</param>
    /// <param name="fell">Whether he went down.</param>
    /// <param name="victimAnswers">Whether he is fit to answer it himself.</param>
    private void RouseNear(int victim, Vector3 shotFrom, bool fell, bool victimAnswers)
    {
        if (Frozen)
        {
            return;
        }

        int figure = _guards[victim].Figure;
        FigureState hit = _figures.States[figure];
        int room = Unplaced(shotFrom, hit.Position) ? -1 : _level.FindRoom(shotFrom, hit.Room);
        Vector3 lookAt = room >= 0 ? shotFrom : hit.Position;
        int lookRoom = room >= 0 ? room : hit.Room;
        Vector3 chest = hit.Position + Vector3.UnitY;
        Span<int> roused = stackalloc int[_guards.Length];
        Span<float> how = stackalloc float[_guards.Length];
        int count = 0;
        if (victimAnswers && !_guards[victim].HasSpotted && !_guards[victim].Senseless && ActsWithOthers(_guards[victim]))
        {
            roused[count] = victim;
            how[count++] = float.MaxValue;
        }

        for (int i = 0; i < _guards.Length; i++)
        {
            GuardState guard = _guards[i];
            if (i == victim || i == _duellist || !CanBeRoused(guard))
            {
                continue;
            }

            FigureState body = _figures.States[guard.Figure];
            Vector3 eye = body.Position + Vector3.UnitY * Tuning.EyeHeight;
            Vector3 to = chest - eye;
            float distance = to.Length();
            Vector2 flat = new(to.X, to.Z);
            Vector2 forward = new(-MathF.Sin(body.Yaw), -MathF.Cos(body.Yaw));
            bool inView = distance <= Tuning.SightMetres
                && (flat.LengthSquared() < 0.25f || Vector2.Dot(Vector2.Normalize(flat), forward) >= MathF.Cos(Tuning.EdgeDegrees * MathF.PI / 180f));
            bool near = distance <= Tuning.FriendHitMetres;
            if ((!inView && !near) || !_level.HasClearSight(_state, eye, chest, body.Room))
            {
                continue;
            }

            guard.Alert = true;
            if (fell)
            {
                guard.BodiesSeen[figure] = true;
                _bodyKnown[figure] = true;
            }

            if (guard.SeesPlayer)
            {
                PutUnderFire(guard, lookAt, lookRoom);
                guard.Notice = 1f;
            }
            else if (guard.HasSpotted)
            {
                PutUnderFire(guard, lookAt, lookRoom);
            }
            else if (ActsWithOthers(guard))
            {
                roused[count] = i;
                how[count++] = -distance;
            }
            else if (fell)
            {
                guard.Notice = MathF.Max(guard.Notice, Suspicious);
                guard.Interest = lookAt;
                guard.InterestRoom = lookRoom;
                guard.Searches = true;
            }
        }

        Dispatch(roused, how, count, lookAt, lookRoom, Cause.Shot);
    }

    /// <summary>
    /// A round has flown from one point to another. Any guard it went close by, or landed beside, knows he is
    /// being shot at, however quiet the gun.
    /// </summary>
    /// <param name="from">Where it was fired from.</param>
    /// <param name="to">Where it ended.</param>
    /// <param name="struck">The figure it hit, who is told in his own way, or −1.</param>
    public void OnRoundPassed(Vector3 from, Vector3 to, int struck)
    {
        if (Frozen || Unsuspecting)
        {
            return;
        }

        Span<int> roused = stackalloc int[_guards.Length];
        Span<float> how = stackalloc float[_guards.Length];
        int count = 0;
        Vector3 flight = to - from;
        float lengthSquared = MathF.Max(flight.LengthSquared(), 1e-6f);
        for (int i = 0; i < _guards.Length; i++)
        {
            GuardState guard = _guards[i];
            if (guard.Figure == struck || i == _duellist || guard.HasSpotted || !CanBeRoused(guard) || !ActsWithOthers(guard))
            {
                continue;
            }

            FigureState body = _figures.States[guard.Figure];
            Vector3 eye = body.Position + Vector3.UnitY * Tuning.EyeHeight;
            Vector3 nearest = from + flight * Math.Clamp(Vector3.Dot(eye - from, flight) / lengthSquared, 0f, 1f);
            float distance = Vector3.Distance(nearest, eye);

            // Most rounds end on a wall: look at a point just this side of it.
            Vector3 nearSide = Vector3.Lerp(nearest, eye, 0.1f);
            if (distance <= Tuning.NearMissMetres && _level.HasClearSight(_state, eye, nearSide, body.Room))
            {
                roused[count] = i;
                how[count++] = -distance;
            }
        }

        if (count == 0)
        {
            return;
        }

        FigureState nearestTo = _figures.States[_guards[roused[0]].Figure];
        if (Unplaced(from, nearestTo.Position))
        {
            Dispatch(roused, how, count, nearestTo.Position, nearestTo.Room, Cause.Shot);
            return;
        }

        int room = _level.FindRoom(from, nearestTo.Room);
        Dispatch(roused, how, count, from, room >= 0 ? room : nearestTo.Room, Cause.Shot);
    }

    /// <summary>On his feet, awake, and able to take notice.</summary>
    private bool CanBeRoused(GuardState guard)
    {
        FigureState body = _figures.States[guard.Figure];
        return !guard.Senseless && !guard.Posed && !guard.Truce && !body.IsDown && !body.Absent
            && guard.Mind is not (GuardMind.HandsUp or GuardMind.Reserve or GuardMind.Down);
    }

    // ── Holding ───────────────────────────────────────────────────────────────────────────────────────

    /// <summary>Whether a man doing this drops it to hold his ground when a shot is fired and others are going.</summary>
    private static bool StopsToHold(GuardMind mind) =>
        mind is GuardMind.Post or GuardMind.Patrol or GuardMind.Chat or GuardMind.Curious or GuardMind.Search or GuardMind.CheckBody or GuardMind.Cover;

    /// <summary>He stops where he is, gun up, facing where the shot came from.</summary>
    private void TakeCover(int index)
    {
        Halt(index);
        SetMind(index, GuardMind.Cover);
        Face(index, _guards[index].ThreatAt);
    }

    private void ThinkCover(int index)
    {
        GuardState guard = _guards[index];
        if (guard.SeesPlayer)
        {
            guard.ThreatAt = guard.Interest;
            guard.ThreatRoom = guard.InterestRoom;
        }

        Face(index, guard.ThreatAt);
        if (guard.UnderFire)
        {
            return;
        }

        // Quiet for a while. A man on a round looks into the rooms about him before going back to it; one
        // posted to a place stays there. Both are wary from now on.
        guard.Searches = true;
        if (_routes[index].Length > 1)
        {
            FigureState body = _figures.States[guard.Figure];
            guard.Interest = body.Position;
            guard.InterestRoom = body.Room;
            SearchRoundAbout(index, Tuning.AfterCoverPlaces, body.Room);
        }
        else
        {
            GiveUp(index);
        }
    }

    // ── Bodies ────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// He has come on a body. The first man to find one kneels over it and shouts. After that, or with shots
    /// still in the air, it is a reason to look about and not something to gather round.
    /// </summary>
    private void ComeOnBody(int index)
    {
        GuardState guard = _guards[index];
        int body = guard.FoundBody;
        bool inHand = _bodyKnown[body] || _bodyTenseLeft > 0f;
        _bodyKnown[body] = true;
        if (Tuning.BodyRaisesAlarm || (!guard.UnderFire && !inHand))
        {
            _bodyTenseLeft = Tuning.BodyTenseSeconds;
            StartCheckBody(index);
            return;
        }

        guard.FoundBody = -1;
        guard.Alert = true;
        guard.Searches = true;
        if (guard.Mind is GuardMind.Post or GuardMind.Patrol or GuardMind.Chat or GuardMind.Curious)
        {
            EndChat(index);
            FigureState lying = _figures.States[body];
            guard.Interest = lying.Position;
            guard.InterestRoom = lying.Room;
            SearchRoundAbout(index, Tuning.SearchPlaces, lying.Room);
        }
    }

    /// <summary>Searches the rooms round one, starting with a room nobody else is searching, and not the one itself.</summary>
    private void SearchRoundAbout(int index, int places, int room)
    {
        GuardState guard = _guards[index];
        SetMind(index, GuardMind.Search);
        guard.SearchLeft = Math.Max(1, places);
        guard.SearchClock = Tuning.SearchSeconds;
        guard.LookAboutLeft = 0f;
        guard.LookingAbout = false;
        if (!GoToNextSearchPlace(index, room))
        {
            // Nowhere to go from there: he looks about where he stands.
            Halt(index);
        }
    }

    /// <summary>Whether another man on his feet is searching a room, or on his way to.</summary>
    private bool SearchedByAnother(int index, int room)
    {
        for (int i = 0; i < _guards.Length; i++)
        {
            GuardState other = _guards[i];
            if (i != index && other.Mind == GuardMind.Search && other.DestinationRoom == room && !_figures.States[other.Figure].IsDown)
            {
                return true;
            }
        }

        return false;
    }
}
