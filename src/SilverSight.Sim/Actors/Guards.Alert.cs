using System.Numerics;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

// Decisions, once something is wrong: curious, investigating, spotted, searching, a body found, the alarm,
// hands up, and the gun shot out of his hand. Every state here has a way back to his post.
public sealed partial class Guards
{
    /// <summary>How near a body he stops to kneel over it, and how near his dropped gun to pick it up, in metres.</summary>
    private const float KneelByMetres = 1.3f;
    private const float PickUpMetres = 0.7f;

    /// <summary>Seconds between plans of a way to someone who is moving.</summary>
    private const float ChaseReplanSeconds = 0.5f;

    /// <summary>How far each side he turns his head and body while looking about, in degrees.</summary>
    private const float LookAboutDegrees = 70f;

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
        if (guard.Notice >= Tuning.SuspiciousAt)
        {
            StartInvestigate(index, Pick(GuardLines.Suspicious));
        }
        else if (guard.Notice < Tuning.CuriousAt * 0.4f && guard.MindSeconds > 1.5f)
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

        guard.ReplanIn = ChaseReplanSeconds;
        if (!GoTo(index, guard.Interest, Tuning.WarySpeed))
        {
            Face(index, guard.Interest);
        }
    }

    private void ThinkInvestigate(int index)
    {
        GuardState guard = _guards[index];

        // While he can still see it move, he keeps heading for where it is now.
        if (guard.SeesPlayer && guard.ReplanIn <= 0f)
        {
            guard.ReplanIn = ChaseReplanSeconds;
            GoTo(index, guard.Interest, Tuning.WarySpeed);
        }

        if (guard.Path.Done || guard.WishSpeed <= 0f || guard.MindSeconds > 30f)
        {
            // Nothing there. A proper search if he has real cause; otherwise one look round and back.
            StartSearch(index, guard.Searches ? Tuning.SearchPlaces : 1);
        }
    }

    /// <summary>Notice 1: spotted. He shouts, and from now on he knows you are there.</summary>
    private void Spot(int index)
    {
        GuardState guard = _guards[index];
        EndChat(index);
        guard.HasSpotted = true;
        guard.Alert = true;
        guard.Notice = 1f;
        guard.Searches = true;
        guard.FoundBody = -1;
        Halt(index);
        SetMind(index, GuardMind.Spotted);
        StartFight(index);
        Say(index, Pick(GuardLines.Spotted), shout: true);
        RaiseOthers(index);

        // An officer points, shouts, and goes for the alarm first if it is nearer to him than you are.
        FigureState body = _figures.States[guard.Figure];
        if (Tuning.Shoots && guard.Def.Kind == GuardKind.Officer && !AlarmOn
            && NearestWorkingAlarm(body.Position, out float toAlarm) >= 0 && toAlarm < Vector3.Distance(body.Position, guard.Interest))
        {
            StartRunForAlarm(index);
        }
    }

    /// <summary>
    /// Spotted. In this round he doesn't shoot: he comes to within a few metres and keeps his gun on you.
    /// Out of his sight for a few seconds, he goes to where he last saw you and searches.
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
        else if (guard.ReplanIn <= 0f && (distance > Tuning.FollowMetres + 0.5f || !guard.SeesPlayer))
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
        bool there = Vector2.Distance(new Vector2(body.Position.X, body.Position.Z), new Vector2(guard.Interest.X, guard.Interest.Z)) < 1f;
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
        if (guard.SearchLeft <= 0 || guard.SearchClock <= 0f || !GoToNextSearchPlace(index))
        {
            GiveUp(index);
        }
    }

    /// <summary>Picks a room next to the one he is in and walks to the middle of it.</summary>
    private bool GoToNextSearchPlace(int index)
    {
        GuardState guard = _guards[index];
        Room room = _level.Rooms[_figures.States[guard.Figure].Room];
        int portals = room.Portals.Count;
        for (int tries = 0; tries < 4 && portals > 0; tries++)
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
        guard.Wary |= hadCause;
        guard.Notice = guard.Wary ? Tuning.WaryNotice : 0f;
        ReturnToPost(index);
    }

    /// <summary>He has seen a body, or someone asleep on the floor: shouts, and runs to it.</summary>
    private void StartCheckBody(int index)
    {
        GuardState guard = _guards[index];
        EndChat(index);
        guard.Alert = true;
        guard.Searches = true;
        guard.CheckLeft = Tuning.CheckBodySeconds;
        SetMind(index, GuardMind.CheckBody);
        Say(index, Pick(GuardLines.Body), shout: true);
        RaiseOthers(index);
        if (!GoTo(index, _figures.States[guard.FoundBody].Position, Tuning.RunSpeed))
        {
            StartRunForAlarm(index);
        }
    }

    private void ThinkCheckBody(int index, float stepSeconds)
    {
        GuardState guard = _guards[index];
        Vector3 lying = _figures.States[guard.FoundBody].Position, mine = _figures.States[guard.Figure].Position;
        bool beside = Vector2.Distance(new Vector2(lying.X, lying.Z), new Vector2(mine.X, mine.Z)) < KneelByMetres;
        if (!beside && !guard.Path.Done && guard.MindSeconds < 20f)
        {
            return;
        }

        // Kneel over him for a moment, then go for the alarm.
        Halt(index);
        Face(index, lying);
        guard.Stance = ReactionClips.KneeRight;
        guard.CheckLeft -= stepSeconds;
        if (guard.CheckLeft <= 0f)
        {
            guard.Interest = lying;
            guard.InterestRoom = _figures.States[guard.FoundBody].Room;
            guard.FoundBody = -1;
            StartRunForAlarm(index);
        }
    }

    /// <summary>Runs for the nearest alarm button he can reach. With none, or the alarm already ringing, he searches.</summary>
    private void StartRunForAlarm(int index)
    {
        GuardState guard = _guards[index];
        FigureState body = _figures.States[guard.Figure];
        guard.FoundBody = -1;
        guard.Alert = true;
        guard.AlarmButton = -1;
        if (!AlarmOn)
        {
            // Nearest first, by the straight line; the first he can find a way to is the one.
            Span<bool> tried = stackalloc bool[_alarmStands.Length];
            _buttonBroken.CopyTo(tried);
            for (int n = 0; n < _alarmStands.Length && guard.AlarmButton < 0; n++)
            {
                int nearest = -1;
                float best = float.MaxValue;
                for (int i = 0; i < _alarmStands.Length; i++)
                {
                    float distance = Vector3.DistanceSquared(_alarmStands[i], body.Position);
                    if (!tried[i] && distance < best)
                    {
                        best = distance;
                        nearest = i;
                    }
                }

                if (nearest < 0)
                {
                    break;
                }

                tried[nearest] = true;
                SetMind(index, GuardMind.RunForAlarm);
                if (GoTo(index, _alarmStands[nearest], guard.Limping ? Tuning.LimpSpeed : Tuning.RunSpeed))
                {
                    guard.AlarmButton = nearest;
                }
            }
        }

        if (guard.AlarmButton < 0)
        {
            guard.Interest = body.Position;
            guard.InterestRoom = body.Room;
            StartSearch(index, Tuning.SearchPlaces);
        }
    }

    private void ThinkRunForAlarm(int index, List<SimEvent> events)
    {
        GuardState guard = _guards[index];
        FigureState body = _figures.States[guard.Figure];
        if (!AlarmOn && guard.AlarmButton >= 0 && !guard.Path.Done && guard.MindSeconds < 60f)
        {
            return;
        }

        // A button shot out while he was on his way is no use to him.
        if (!AlarmOn && guard.AlarmButton >= 0 && guard.Path.Done && !_buttonBroken[guard.AlarmButton])
        {
            RaiseAlarm(_alarmButtons[guard.AlarmButton], events);
        }

        // Raised, by him or by someone else on the way: now he looks for whoever caused it.
        guard.AlarmButton = -1;
        guard.Interest = body.Position;
        guard.InterestRoom = body.Room;
        StartSearch(index, Tuning.SearchPlaces);
    }

    /// <summary>The alarm goes off: it rings, the beacons light, and every guard is on alert from now on.</summary>
    public void RaiseAlarm(int button, List<SimEvent> events)
    {
        ButtonDef def = _level.Def.Buttons[button];
        RaiseAlarmAt(def.Position with { Y = def.Position.Y - 1.3f }, _level.RoomIndex(def.Room), events, button);
    }

    /// <summary>
    /// The alarm goes off from somewhere that isn't a button: a camera that has seen enough. The waves run
    /// to that place unless a guard has seen where the player is.
    /// </summary>
    /// <param name="position">Where it was raised, at floor level.</param>
    /// <param name="room">The room that is in.</param>
    /// <param name="events">Where to report it.</param>
    /// <param name="button">The button pressed, or −1.</param>
    public void RaiseAlarmAt(Vector3 position, int room, List<SimEvent> events, int button = -1)
    {
        if (AlarmOn)
        {
            return;
        }

        AlarmOn = true;
        _state.AlarmOn = true;
        _alarmRaisedAt = position;
        _alarmRaisedRoom = room;

        // The first wave sets out in a moment; raised again after being shut off, the next one does.
        _nextWave = Math.Max(1, _nextWave);
        _waveIn = Tuning.WaveDelaySeconds;
        events.Add(new SimEvent(SimEventKind.AlarmRaised, button, position + Vector3.UnitY * 1.3f));
        for (int i = 0; i < _guards.Length; i++)
        {
            GuardState guard = _guards[i];
            if (!guard.Def.Dummy && guard.Mind is not (GuardMind.Down or GuardMind.Reserve))
            {
                guard.Alert = true;
                CarryGunFor(i);
            }
        }
    }

    /// <summary>Shuts the alarm off. Guards who heard it stay alert.</summary>
    public void StopAlarm(List<SimEvent> events)
    {
        if (!AlarmOn)
        {
            return;
        }

        AlarmOn = false;
        _state.AlarmOn = false;
        events.Add(new SimEvent(SimEventKind.AlarmStopped, -1, default));
    }

    /// <summary>
    /// Holding a guard up: he hasn't spotted you, you are close, and your gun has been on him for half a
    /// second. He freezes, lets the gun go and puts his hands up.
    /// </summary>
    private bool TryHoldUp(int index, in PlayerSeen player, float stepSeconds, List<SimEvent> events)
    {
        GuardState guard = _guards[index];
        FigureState body = _figures.States[guard.Figure];
        if (guard.HasSpotted || guard.Notice >= 1f || !player.GunUp || !player.Alive || guard.Mind == GuardMind.RunForAlarm)
        {
            guard.AimedAtFor = 0f;
            return false;
        }

        Vector3 chest = body.Position + Vector3.UnitY * 1.2f, head = body.Position + Vector3.UnitY * 1.6f;
        Vector3 toChest = chest - player.Eye, toHead = head - player.Eye;
        float distance = toChest.Length();
        float onHim = MathF.Max(Vector3.Dot(player.Aim, Vector3.Normalize(toChest)), Vector3.Dot(player.Aim, Vector3.Normalize(toHead)));
        bool aimedAt = distance <= Tuning.HoldUpMetres
            && onHim >= MathF.Cos(Tuning.HoldUpAimDegrees * MathF.PI / 180f)
            && _level.HasLineOfSight(_state, player.Eye, chest, player.Room);
        guard.AimedAtFor = aimedAt ? guard.AimedAtFor + stepSeconds : 0f;
        if (guard.AimedAtFor < Tuning.HoldUpSeconds)
        {
            return false;
        }

        EndChat(index);
        Halt(index);
        guard.FoundBody = -1;
        guard.UnwatchedFor = 0f;
        guard.AimedAtFor = 0f;
        Vector2 aside = new(-MathF.Cos(body.Yaw), MathF.Sin(body.Yaw));
        DropGun(index, aside, nearby: true, events);
        SetMind(index, GuardMind.HandsUp);
        CarryGunFor(index);
        Face(index, player.Feet);
        Say(index, Pick(GuardLines.HandsUp), shout: false);
        return true;
    }

    /// <summary>
    /// Hands up. He stays that way while you keep him in view and stay near. Look away too long, or walk
    /// off, and he runs for the alarm.
    /// </summary>
    private void ThinkHandsUp(int index, in PlayerSeen player, float stepSeconds)
    {
        GuardState guard = _guards[index];
        FigureState body = _figures.States[guard.Figure];
        Face(index, player.Feet);

        Vector3 chest = body.Position + Vector3.UnitY * 1.2f;
        Vector2 toHim = new(body.Position.X - player.Feet.X, body.Position.Z - player.Feet.Z);
        float distance = toHim.Length();
        Vector2 playerForward = new(-MathF.Sin(player.Yaw), -MathF.Cos(player.Yaw));
        bool inView = distance < 0.3f || Vector2.Dot(toHim / distance, playerForward) >= MathF.Cos(Tuning.WatchedDegrees * MathF.PI / 180f);
        bool watched = player.Alive && distance <= Tuning.UnwatchedMetres && inView && _level.HasLineOfSight(_state, player.Eye, chest, player.Room);
        guard.UnwatchedFor = watched ? 0f : guard.UnwatchedFor + stepSeconds;
        if (guard.UnwatchedFor >= Tuning.UnwatchedSeconds)
        {
            // He takes his chance. From here on he knows exactly who you are.
            guard.HasSpotted = true;
            guard.Interest = player.Feet;
            guard.InterestRoom = player.Room;

            // Four in ten go for the gun at their feet instead of the alarm; never the same man twice.
            bool gunThere = guard.DroppedGun >= 0 && _looseGuns[guard.DroppedGun].There;
            if (Tuning.Shoots && gunThere && !guard.TriedGun && _random.NextFloat() < Tuning.GrabGunChance)
            {
                guard.TriedGun = true;
                SetMind(index, GuardMind.FetchGun);
                guard.PickUpLeft = Tuning.PickUpSeconds;
                GoTo(index, _looseGuns[guard.DroppedGun].Position, Tuning.RunSpeed);
                return;
            }

            StartRunForAlarm(index);
        }
    }

    /// <summary>
    /// His gun has been shot out of his hand. If it is still there and he is nearer to it than you are, he
    /// goes for it; otherwise he runs for the alarm.
    /// </summary>
    private void DecideAboutGun(int index, in PlayerSeen player)
    {
        GuardState guard = _guards[index];
        LooseGun gun = _looseGuns[guard.DroppedGun];
        Vector3 mine = _figures.States[guard.Figure].Position;
        float his = Vector3.Distance(mine, gun.Position), yours = Vector3.Distance(player.Feet, gun.Position);
        EndChat(index);
        guard.Alert = true;
        guard.FoundBody = -1;
        if (gun.There && his <= yours)
        {
            SetMind(index, GuardMind.FetchGun);
            guard.PickUpLeft = Tuning.PickUpSeconds;
            if (his < PickUpMetres || GoTo(index, gun.Position, guard.Limping ? Tuning.LimpSpeed : Tuning.RunSpeed))
            {
                return;
            }
        }

        StartRunForAlarm(index);
    }

    private void ThinkFetchGun(int index, in PlayerSeen player, float stepSeconds, List<SimEvent> events)
    {
        GuardState guard = _guards[index];
        LooseGun gun = guard.DroppedGun >= 0 ? _looseGuns[guard.DroppedGun] : default;
        Vector3 mine = _figures.States[guard.Figure].Position;
        float his = Vector3.Distance(mine, gun.Position), yours = Vector3.Distance(player.Feet, gun.Position);

        // Taken, or you have got between him and it: no gun, so the alarm.
        if (!gun.There || yours + 0.5f < his)
        {
            guard.DroppedGun = gun.There ? guard.DroppedGun : -1;
            StartRunForAlarm(index);
            return;
        }

        if (his > PickUpMetres && !guard.Path.Done)
        {
            return;
        }

        Halt(index);
        Face(index, gun.Position);
        guard.Stance = ReactionClips.KneeRight;
        guard.PickUpLeft -= stepSeconds;
        if (guard.PickUpLeft > 0f)
        {
            return;
        }

        RetrieveGun(index, events);
        guard.Stance = null;
        if (guard.SeesPlayer)
        {
            // Armed again and looking straight at you: spotted, at the next step.
            guard.Notice = 1f;
            SetMind(index, GuardMind.Post);
        }
        else
        {
            StartSearch(index, Tuning.SearchPlaces);
        }
    }

    /// <summary>
    /// He has been hurt and is still up. He is alert from now on, and if he didn't already know where you
    /// are, he has a fair idea where it came from.
    /// </summary>
    private void NoteHurt(int index, Vector3 from)
    {
        GuardState guard = _guards[index];
        if (guard.Def.Dummy)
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
        int room = _level.FindRoom(from, body.Room);
        guard.Notice = MathF.Max(guard.Notice, Suspicious);
        guard.Interest = room >= 0 ? from : body.Position;
        guard.InterestRoom = room >= 0 ? room : body.Room;
        guard.Searches = true;
    }

    /// <summary>What one guard does on hearing a shot: go and look, or turn towards it and stay alert where he is.</summary>
    private void HearShot(int index, Vector3 position, int room, bool respond, ref int going)
    {
        GuardState guard = _guards[index];
        guard.Alert = true;
        if (guard.HasSpotted || guard.Mind is GuardMind.HandsUp or GuardMind.CheckBody or GuardMind.RunForAlarm or GuardMind.FetchGun or GuardMind.Down)
        {
            return;
        }

        EndChat(index);
        if (guard.Responding)
        {
            // Already on his way to an earlier shot: the newest one is where he goes.
            guard.Interest = position;
            guard.InterestRoom = room;
            return;
        }

        if (!respond)
        {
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
        StartInvestigate(index, going == 1 ? Pick(GuardLines.Gunfire) : null);
    }

    /// <summary>
    /// A shout carries. Guards who hear it are alert, and the nearest few who aren't busy come to where the
    /// shouter is looking.
    /// </summary>
    private void RaiseOthers(int shouter)
    {
        GuardState caller = _guards[shouter];
        FigureState body = _figures.States[caller.Figure];
        int going = 0;
        for (int i = 0; i < _guards.Length; i++)
        {
            going += _guards[i].Responding ? 1 : 0;
        }

        for (int i = 0; i < _guards.Length; i++)
        {
            if (i != shouter && Hears(i, body.Position + Vector3.UnitY * Tuning.EyeHeight, body.Room, Tuning.ShoutMetres, out _))
            {
                HearShot(i, caller.Interest, caller.InterestRoom >= 0 ? caller.InterestRoom : body.Room, going < Tuning.MaxResponders, ref going);
            }
        }
    }

    /// <summary>A lamp has gone out. Guards near it look that way, and the nearest comes to check.</summary>
    public void OnLampBroken(Vector3 position, int room)
    {
        const float noticedWithin = 12f;
        int nearest = -1;
        float best = noticedWithin;
        for (int i = 0; i < _guards.Length; i++)
        {
            GuardState guard = _guards[i];
            FigureState body = _figures.States[guard.Figure];
            float distance = Vector3.Distance(body.Position, position);
            bool calm = guard.Mind is GuardMind.Post or GuardMind.Patrol or GuardMind.Chat or GuardMind.Curious;
            if (guard.Def.Dummy || body.IsDown || guard.Posed || Frozen || !calm || distance > noticedWithin
                || !_level.HasLineOfSight(_state, body.Position + Vector3.UnitY * Tuning.EyeHeight, position - Vector3.UnitY * 0.3f, body.Room))
            {
                continue;
            }

            guard.Interest = new Vector3(position.X, body.Position.Y, position.Z);
            guard.InterestRoom = room;
            guard.Notice = MathF.Max(guard.Notice, Tuning.CuriousAt + 0.08f);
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
    }
}
