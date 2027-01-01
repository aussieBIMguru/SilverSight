using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

// Who answers when something is heard, felt or seen to go wrong at a distance: a shot, a shout, a wound, a
// lamp going out. One rule decides who goes to look: the few who heard it best and aren't already busy.
public sealed partial class Guards
{
    /// <summary>How far away a guard notices a lamp going out, in metres.</summary>
    private const float LampNoticedWithin = 12f;

    /// <summary>How far over the line that makes him curious a lamp going out puts his notice.</summary>
    private const float LampNoticeMargin = 0.08f;

    /// <summary>
    /// He has been hurt and is still up. He is alert from now on, and if he didn't already know where you
    /// are, he has a fair idea where it came from.
    /// </summary>
    private void NoteHurt(int index, Vector3 from)
    {
        // A seated man is not stood up here: being alert gets him up on his next step, if he is still
        // alive for it. Stood up first, a man killed by the same shot fell back through his seat.
        Wake(index);
        GuardState guard = _guards[index];
        if (guard.Senseless)
        {
            return;
        }

        EndChat(index);
        guard.Alert = true;
        if (guard.HasSpotted || guard.Mind == GuardMind.HandsUp)
        {
            return;
        }

        FigureState body = _figures.States[guard.Figure];
        int room = Unplaced(from, body.Position) ? -1 : _level.FindRoom(from, body.Room);
        guard.Notice = MathF.Max(guard.Notice, Suspicious);
        guard.Interest = room >= 0 ? from : body.Position;
        guard.InterestRoom = room >= 0 ? room : body.Room;
        guard.Searches = true;
    }

    /// <summary>
    /// How many guards are out looking into a noise at this moment. A man who has gone down is not one of
    /// them: counting the dead would leave nobody free to answer the next shot.
    /// </summary>
    private int CountResponding()
    {
        int going = 0;
        for (int i = 0; i < _guards.Length; i++)
        {
            going += _guards[i].Responding && !_figures.States[_guards[i].Figure].IsDown ? 1 : 0;
        }

        return going;
    }

    /// <summary>How far above or below a man a noise may be and still be on his own floor, in metres: less than a storey.</summary>
    private const float OwnFloorMetres = 2.6f;

    /// <summary>
    /// Something loud is heard: a shot, or a guard's shout. Everyone who hears it is alert from now on. Those
    /// who heard it best, up to the few who may go at once, go to look; the rest turn towards it.
    /// </summary>
    /// <param name="heardAt">Where the sound was made.</param>
    /// <param name="heardRoom">The room that is in.</param>
    /// <param name="loudnessMetres">How far it carries in the open.</param>
    /// <param name="lookAt">Where those who go should go: for a shout, where the shouter is looking.</param>
    /// <param name="lookRoom">The room that is in.</param>
    /// <param name="except">A guard who doesn't count as hearing it (the one who shouted), or −1.</param>
    /// <param name="cause">What it was.</param>
    private void SendToLook(Vector3 heardAt, int heardRoom, float loudnessMetres, Vector3 lookAt, int lookRoom, int except, Cause cause)
    {
        Span<int> heard = stackalloc int[_guards.Length];
        Span<float> how = stackalloc float[_guards.Length];
        int count = 0;
        for (int i = 0; i < _guards.Length; i++)
        {
            GuardDef def = _guards[i].Def;
            float within = def.AnswersWithin;
            Vector3 stands = _figures.States[_guards[i].Figure].Position;
            bool ownFloor = def.AnswersOwnFloor && MathF.Abs(stands.Y - heardAt.Y) < OwnFloorMetres;
            if (within > 0f && !ownFloor && Vector3.DistanceSquared(stands, heardAt) > within * within)
            {
                continue;
            }

            if (i != except && Reached(_figures.States[_guards[i].Figure].Room, heardRoom) && Hears(i, heardAt, heardRoom, loudnessMetres, out float strength))
            {
                heard[count] = i;
                how[count++] = strength;
            }
        }

        Dispatch(heard, how, count, lookAt, lookRoom, cause);
    }

    /// <summary>
    /// Decides what each of those who know something is wrong does about it: up to the few who may go at once
    /// go, together, and the rest hold. While any of those who went for a shot are still up nobody follows
    /// them, or they would come in one at a time; a man who has seen the player always calls the numbers up.
    /// </summary>
    /// <param name="heard">The guards who know. Used up.</param>
    /// <param name="how">How well each knows it: the best go.</param>
    /// <param name="count">How many of them there are.</param>
    /// <param name="lookAt">Where those who go should go.</param>
    /// <param name="lookRoom">The room that is in.</param>
    /// <param name="cause">Why.</param>
    private void Dispatch(Span<int> heard, Span<float> how, int count, Vector3 lookAt, int lookRoom, Cause cause)
    {
        int going = CountResponding();
        if (going == 0)
        {
            _teamAge = 0f;
        }

        bool mayJoin = cause != Cause.Shot || _teamAge < Tuning.TeamFormSeconds;

        // Strongest first; ties go to the earlier guard, so a run repeats exactly.
        while (count > 0)
        {
            int best = 0;
            for (int i = 1; i < count; i++)
            {
                if (how[i] > how[best])
                {
                    best = i;
                }
            }

            int index = heard[best];
            heard[best] = heard[count - 1];
            how[best] = how[--count];
            HearShot(index, lookAt, lookRoom, respond: mayJoin && going < Tuning.MaxResponders, cause, ref going);
        }
    }

    /// <summary>What one guard does on hearing a shot or a shout: go and look with the others, or hold where he is.</summary>
    private void HearShot(int index, Vector3 position, int room, bool respond, Cause cause, ref int going)
    {
        GuardState guard = _guards[index];
        guard.Alert = true;
        if (cause != Cause.Body && guard.Mind is not (GuardMind.HandsUp or GuardMind.Down))
        {
            PutUnderFire(guard, position, room);
        }

        // Being shot at gets a man up off his knees beside a body; anything else can wait for him.
        bool answersFire = cause != Cause.Body && ActsWithOthers(guard);
        if (guard.HasSpotted || guard.Mind is GuardMind.HandsUp or GuardMind.RunForAlarm or GuardMind.FetchGun or GuardMind.Down
            || (guard.Mind == GuardMind.CheckBody && !answersFire))
        {
            return;
        }

        if (guard.Staggered)
        {
            // He is in no state to go anywhere: he will come to it when his head clears.
            guard.Interest = position;
            guard.InterestRoom = room;
            return;
        }

        EndChat(index);
        if (answersFire)
        {
            guard.FoundBody = -1;
        }

        if (guard.Responding)
        {
            // Already on his way to an earlier shot: the newest one is where he goes. If he had got as far
            // as searching and this one is from somewhere else, he sets off again.
            bool elsewhere = Vector3.Distance(guard.Interest, position) > NewPlaceMetres;
            guard.Interest = position;
            guard.InterestRoom = room;
            if (answersFire && guard.Mind != GuardMind.Investigate && (guard.Mind != GuardMind.Search || elsewhere))
            {
                CloseIn(index, null);
            }

            return;
        }

        if (!respond)
        {
            if (answersFire && StopsToHold(guard.Mind))
            {
                TakeCover(index);
                return;
            }

            if (guard.Mind is GuardMind.Post or GuardMind.Chat)
            {
                SetMind(index, GuardMind.Post);
                Face(index, position);
            }

            CarryGunFor(index);
            return;
        }

        going++;
        guard.Responding = true;
        guard.Searches = true;
        guard.Interest = position;
        guard.InterestRoom = room;
        guard.Notice = MathF.Max(guard.Notice, Suspicious);
        guard.TeamPlace = going - 1;
        if (cause == Cause.Body)
        {
            // One man has the body in hand. The others look for whoever did it, each in a different place.
            SearchRoundAbout(index, Tuning.SearchPlaces, room);
            return;
        }

        string? line = going == 1 ? Pick(GuardLines.Gunfire) : null;
        if (answersFire)
        {
            CloseIn(index, line);
        }
        else
        {
            StartInvestigate(index, line);
        }
    }

    /// <summary>Sets off for where a shot came from as one of those going together (Guards.Group.cs).</summary>
    private void CloseIn(int index, string? line)
    {
        GuardState guard = _guards[index];
        StartInvestigate(index, line);
        guard.ClosingIn = true;
        guard.WaitLeft = Tuning.TeamWaitSeconds;
    }

    /// <summary>
    /// A shout carries. Guards who hear it are alert, and the nearest few who aren't busy come to where the
    /// shouter is looking; or, for a body, search round it.
    /// </summary>
    private void RaiseOthers(int shouter, Cause cause)
    {
        GuardState caller = _guards[shouter];
        FigureState body = _figures.States[caller.Figure];
        SendToLook(
            body.Position + Vector3.UnitY * Tuning.EyeHeight, body.Room, Tuning.ShoutMetres,
            caller.Interest, caller.InterestRoom >= 0 ? caller.InterestRoom : body.Room, except: shouter, cause);
    }

    /// <summary>A lamp has gone out. Guards near it look that way, and the nearest comes to check.</summary>
    public void OnLampBroken(Vector3 position, int room)
    {
        int nearest = -1;
        ulong sawIt = 0UL;
        float best = LampNoticedWithin;
        for (int i = 0; i < _guards.Length; i++)
        {
            GuardState guard = _guards[i];
            FigureState body = _figures.States[guard.Figure];
            float distance = Vector3.Distance(body.Position, position);
            bool calm = guard.Mind is GuardMind.Post or GuardMind.Patrol or GuardMind.Chat or GuardMind.Curious;
            if (guard.Senseless || body.IsDown || guard.Posed || Frozen || !calm || distance > LampNoticedWithin
                || !_level.HasClearSight(_state, body.Position + Vector3.UnitY * Tuning.EyeHeight, position - Vector3.UnitY * 0.3f, body.Room))
            {
                continue;
            }

            guard.Interest = new Vector3(position.X, body.Position.Y, position.Z);
            guard.InterestRoom = room;
            guard.Notice = MathF.Max(guard.Notice, Tuning.CuriousAt + LampNoticeMargin);
            sawIt |= i < 64 ? 1UL << i : 0UL;
            if (distance < best)
            {
                best = distance;
                nearest = i;
            }
        }

        if (nearest >= 0)
        {
            _guards[nearest].Notice = MathF.Max(_guards[nearest].Notice, Suspicious);
        }

        LeaveDeadLamp(position, room, sawIt);
    }
}
