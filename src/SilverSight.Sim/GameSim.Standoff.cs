using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

/// <summary>How a stand-off (<see cref="StandoffDef"/>) stands.</summary>
public enum StandoffStage
{
    /// <summary>The level has none.</summary>
    None,
    /// <summary>They don't know of the player.</summary>
    Quiet,
    /// <summary>The leader has stopped the player and is talking; then the radio is.</summary>
    Stopped,
    /// <summary>The radio is counting, or has said the word and the shot is due.</summary>
    Counting,
    /// <summary>The screens are out and the hostages are running.</summary>
    Broken,
    /// <summary>They have started on the hostages. There is no way back from it.</summary>
    Lost,
}

// A hall held on television, and the one way to break it (StandoffDef; CHAMBERS, R44).
public sealed partial class GameSim
{
    private const float CountSeconds = 4f, FirstShotAfter = 1.8f, BetweenShots = 0.4f, OverAfter = 2.6f;

    private StandoffIds? _standoff;
    private double _standoffAt;
    private float _seenFor = -1f, _watchedFor, _tooNearFor, _seizedLeft;
    private int _counted, _shotDown;
    private bool _loudShot, _loudBlast, _toldOfRows, _ordersGiven, _marksmanFired, _eyesDown;

    /// <summary>How the mission's stand-off stands.</summary>
    public StandoffStage Standoff { get; private set; }

    /// <summary>Why the stand-off was lost, in capitals; null until it is.</summary>
    public string? StandoffLostBy { get; private set; }

    /// <summary>Seconds left before a man who has seen the player is heard from the stage; negative while nobody has.</summary>
    public float SeenClock => Standoff is StandoffStage.Quiet or StandoffStage.Stopped or StandoffStage.Counting ? _seenFor : -1f;

    /// <summary>Seconds left for the hostage who has been seized; 0 when nobody is.</summary>
    public float SeizedLeft => Standoff == StandoffStage.Broken ? _seizedLeft : 0f;

    /// <summary>Seconds until the radio says the word: negative once it has. Only while <see cref="StandoffStage.Counting"/>.</summary>
    public float UntilTheWord => Standoff == StandoffStage.Counting ? (float)(_standoffAt + CountSeconds - 1f - Seconds) : float.MaxValue;

    // The level's names for things, looked up once.
    private sealed record StandoffIds(int Leader, int[] Watchers, int[] Rows, int[] Others, int[] Captors, int[] Hostages, int[] Bystanders, int Seized, int Mine, int His, int MyLamp, int HisLamp, bool[] Hall, bool[] Around);

    private Countdown? StandoffShown => SeenClock >= 0f ? new Countdown("SEEN: STOP HIM", SeenClock) : SeizedLeft > 0f ? new Countdown("HOSTAGE SEIZED", SeizedLeft) : null;

    private int ByRank(int count) => Math.Clamp(Mission.RankOf(Difficulty.Name), 0, count - 1);

    private bool Up(int figure) => figure >= 0 && !Figures.States[figure].IsDown && !Figures.States[figure].Absent;

    private bool AnyUp(int[] figures)
    {
        for (int i = 0; i < figures.Length; i++)
        {
            if (Up(figures[i]))
            {
                return true;
            }
        }

        return false;
    }

    private StandoffIds LookUp(StandoffDef def)
    {
        // Only those who are there at this clearance.
        int[] Of(string[] ids) => [.. ids.Select(FigureIndex).Where(i => i >= 0 && !(Level.Figures[i].Def.Guard is GuardDef guard && Mission.RankOf(guard.From) > Mission.RankOf(Difficulty.Name)))];
        int Prop(string id) => Enumerable.Range(0, Level.Props.Count).Where(i => Level.Props[i].Def.Id == id).DefaultIfEmpty(-1).First();
        int Lamp(string id) => Enumerable.Range(0, Level.Lamps.Count).Where(i => Level.Lamps[i].Def.Id == id).DefaultIfEmpty(-1).First();
        bool[] Rooms(string[] ids) => [.. Enumerable.Range(0, Level.Rooms.Count).Select(i => ids.Contains(Level.Rooms[i].Def.Id))];
        bool[] hall = Rooms(def.Hall), around = Rooms(def.Around);

        // A doorway into the hall is a short passage of its own: a shot in it is heard as well as one a step further on.
        for (int d = 0; d < Level.Doors.Count; d++)
        {
            Portal door = Level.Portals[Level.Doors[d]];
            if (hall[door.RoomA] || hall[door.RoomB] || EndsIn(door, hall))
            {
                around[door.RoomA] = around[door.RoomB] = true;
            }
        }

        return new StandoffIds(FigureIndex(def.Leader), Of(def.Watchers), Of(def.Rows), Of(def.Others), Of(def.Captors), Of(def.Hostages), Of(def.Bystanders),
            def.Seized is string seized ? FigureIndex(seized) : -1, Prop(def.PlayersScreen), Prop(def.MarksmansScreen), Lamp(def.PlayersLamp), Lamp(def.MarksmansLamp), hall, around);
    }

    private void NoteLoudShot() => _loudShot = true;

    /// <summary>An explosion of the player's making, and the room it was in: as loud as any shot, wherever the player is by then.</summary>
    private void NoteLoudBlast(int room) => _loudBlast |= _standoff is StandoffIds ids && room >= 0 && (ids.Hall[room] || ids.Around[room]);

    /// <summary>
    /// While the hall holds, a round or a grenade of their own that finds the men on the stage or the people kneeling
    /// there does nothing: the player was losing the mission by other men's bad shooting (hostile review, R44).
    /// </summary>
    private bool StandoffSpares(int figure) => _standoff is StandoffIds ids && Standoff is StandoffStage.Quiet or StandoffStage.Stopped or StandoffStage.Counting
        && (Array.IndexOf(ids.Captors, figure) >= 0 || Array.IndexOf(ids.Hostages, figure) >= 0 || Array.IndexOf(ids.Bystanders, figure) >= 0);

    /// <summary>Whether men sent after the player should stop short of the hall: they would not start a gunfight in front of the cameras.</summary>
    private bool HallHoldsThemOff => Standoff is StandoffStage.Quiet or StandoffStage.Stopped or StandoffStage.Counting && Player.Room >= 0 && _standoff!.Hall[Player.Room];

    private bool Inside(float[] box) => box.Length == 4 && Player.Position.X >= box[0] && Player.Position.X <= box[2] && Player.Position.Z >= box[1] && Player.Position.Z <= box[3];

    private void StepStandoff(float stepSeconds)
    {
        if (Level.Def.Mission?.Standoff is not StandoffDef def)
        {
            return;
        }

        if (_standoff is null)
        {
            _standoff = LookUp(def);
            Standoff = StandoffStage.Quiet;
        }

        StandoffIds ids = _standoff;
        bool loud = _loudShot, blast = _loudBlast;
        (_loudShot, _loudBlast) = (false, false);
        if (Mission.Outcome != MissionOutcome.Playing || PlayerDead)
        {
            return;
        }

        switch (Standoff)
        {
            case StandoffStage.Lost:
                StepLostHall(def, ids);
                return;
            case StandoffStage.Broken:
                StepBrokenHall(def, ids, stepSeconds);
                return;
        }

        if (WhyItIsLost(def, ids, loud, blast, stepSeconds) is string why)
        {
            LoseTheHall(def, ids, why);
            return;
        }

        switch (Standoff)
        {
            case StandoffStage.Quiet when Player.Room >= 0 && ids.Hall[Player.Room] && (Inside(def.Line) || Inside(def.TooNear)):
                if (AnyUp(ids.Rows))
                {
                    if (!_toldOfRows && def.RowsLine.Length > 0)
                    {
                        _toldOfRows = true;
                        OnTheRadio(def.RowsLine);
                    }

                    break;
                }

                // He is heard out: not over the radio, nor with somebody still shooting at the player. But nobody gets past him.
                if (_tooNearFor <= 0f && (Seconds < _airClearAt || Guards.AnyoneSeesThePlayer))
                {
                    break;
                }

                (Standoff, _standoffAt) = (StandoffStage.Stopped, Seconds);
                SayFor(ids.Leader, def.WarningLine);
                break;

            case StandoffStage.Stopped:
                if (!_ordersGiven && Seconds >= _standoffAt + def.WarningSeconds)
                {
                    _ordersGiven = true;
                    OnTheRadio(def.OrdersLine);
                }

                if (Seconds >= _standoffAt + def.WarningSeconds + def.OrdersSeconds)
                {
                    (Standoff, _standoffAt, _counted) = (StandoffStage.Counting, Seconds, 0);
                }

                break;
        }

        if (Standoff == StandoffStage.Counting)
        {
            StepCount(def, ids);
        }

        WarnAtTheDoors(def, ids);
    }

    /// <summary>Said each time the player comes up to a door of the hall from outside while it is still watched.</summary>
    private void WarnAtTheDoors(StandoffDef def, StandoffIds ids)
    {
        bool at = false;
        for (int door = 0; door < Level.Doors.Count && AnyUp(ids.Watchers); door++)
        {
            Portal portal = Level.Portals[Level.Doors[door]];
            at |= (ids.Hall[portal.RoomA] || ids.Hall[portal.RoomB] || IsWayIn(portal, ids)) && !ids.Hall[Math.Max(0, Player.Room)] && MathF.Abs(portal.Sill - Player.Position.Y) < Guards.SameFloorMetres
                && Vector2.Distance((portal.A + portal.B) / 2f, new Vector2(Player.Position.X, Player.Position.Z)) < def.DoorMetres;
        }

        if (at && !_atHallDoor && def.DoorMessage.Length > 0)
        {
            Messages.Add(def.DoorMessage);
        }

        _atHallDoor = at;
    }

    // A door has a short passage of its own on each side of it: it is a way in if either end of that is the hall.
    private bool IsWayIn(Portal door, StandoffIds ids) => EndsIn(door, ids.Hall);

    private bool EndsIn(Portal door, bool[] hall)
    {
        for (int end = 0; end < 2; end++)
        {
            IReadOnlyList<int> portals = Level.Rooms[end == 0 ? door.RoomA : door.RoomB].Portals;
            for (int i = 0; i < portals.Count && portals.Count <= 2; i++)
            {
                Portal next = Level.Portals[portals[i]];
                if (hall[next.RoomA] || hall[next.RoomB])
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Three, two, one, now: a second apart; the marksman fires on the word, and the player has their moment after it.</summary>
    private void StepCount(StandoffDef def, StandoffIds ids)
    {
        if (_counted < def.CountLines.Length && Seconds >= _standoffAt + _counted)
        {
            OnTheRadio(def.CountLines[_counted++]);
        }

        if (!_marksmanFired && UntilTheWord <= 0f)
        {
            _marksmanFired = true;
            if (ids.His >= 0 && !State.PropGone[ids.His])
            {
                PropDef screen = Level.Props[ids.His].Def;
                Vector3 middle = (screen.Min + screen.Max) / 2f, to = middle - def.MarksmanAt;
                Events.Add(new SimEvent(SimEventKind.Tracer, -1, def.MarksmanAt, to.Length(), Vector3.Normalize(to), Detail: 1));
                BreakScreen(ids.His, ids.HisLamp);
            }
        }

        if (ids.Mine >= 0 && State.PropGone[ids.Mine] && _marksmanFired)
        {
            BreakTheHall(def, ids);
        }
    }

    private void BreakScreen(int prop, int lamp)
    {
        PropDef screen = Level.Props[prop].Def;
        if (!State.PropGone[prop])
        {
            State.PropGone[prop] = true;
            Events.Add(new SimEvent(SimEventKind.GlassBroken, prop, (screen.Min + screen.Max) / 2f, Direction: Vector3.UnitZ));
        }

        if (lamp >= 0 && State.LampLit[lamp])
        {
            State.LampLit[lamp] = false;
            Events.Add(new SimEvent(SimEventKind.LampBroken, lamp, Level.Lamps[lamp].Def.Position));
        }
    }

    /// <summary>Everything that ends it before the shot. Null while it holds.</summary>
    private string? WhyItIsLost(StandoffDef def, StandoffIds ids, bool loud, bool blast, float stepSeconds)
    {
        int room = Player.Room;
        bool inHall = room >= 0 && ids.Hall[room], near = inHall || (room >= 0 && ids.Around[room]);
        bool shotDue = UntilTheWord <= def.EarlySeconds;

        // In the hall with a man up above who can see the whole of it.
        _watchedFor = inHall && AnyUp(ids.Watchers) ? _watchedFor + stepSeconds : 0f;
        if (_watchedFor > def.WatchedSeconds)
        {
            return "SEEN FROM THE GALLERY";
        }

        for (int i = 0; i < ids.Captors.Length; i++)
        {
            FigureState body = Figures.States[ids.Captors[i]];
            if (body.IsDown || Guards.All[Guards.GuardOf(ids.Captors[i])].SinceReaction < stepSeconds * 2f)
            {
                return "THE MEN ON THE STAGE WERE ATTACKED";
            }
        }

        bool mine = ids.Mine >= 0 && State.PropGone[ids.Mine], his = ids.His >= 0 && State.PropGone[ids.His];
        if ((mine && !shotDue) || (his && !_marksmanFired))
        {
            return "A SCREEN WENT OUT TOO SOON";
        }

        if ((blast || (loud && near)) && !shotDue)
        {
            return "THEY HEARD THAT";
        }

        // A step too many is taken back by anyone who heard him say so; it is those who come on who mean it.
        _tooNearFor = inHall && Inside(def.TooNear) && !mine ? _tooNearFor + stepSeconds : 0f;
        if (_tooNearFor > def.TooNearSeconds)
        {
            return "TOO NEAR THE STAGE";
        }

        if (UntilTheWord < -def.ShotSeconds[ByRank(def.ShotSeconds.Length)] && !mine)
        {
            return "THE SHOT CAME TOO LATE";
        }

        return SeenTooLong(def, ids, stepSeconds) ? "SEEN" : null;
    }

    /// <summary>Whether somebody has seen the player and had time to say so. Drop everyone who has and it is as if they never did.</summary>
    private bool SeenTooLong(StandoffDef def, StandoffIds ids, float stepSeconds)
    {
        if (!(HasSeen(ids.Rows) || HasSeen(ids.Others) || HasSeen(ids.Watchers)))
        {
            _seenFor = -1f;
            return false;
        }

        if (_seenFor < 0f)
        {
            _seenFor = def.SeenSeconds[ByRank(def.SeenSeconds.Length)];
            if (_seenFor > 0f)
            {
                Messages.Add("SEEN! STOP HIM BEFORE HE WARNS THE STAGE");
            }
        }

        _seenFor = MathF.Max(0f, _seenFor - stepSeconds);
        return _seenFor <= 0f;

        bool HasSeen(int[] figures)
        {
            for (int i = 0; i < figures.Length; i++)
            {
                if (Up(figures[i]) && Guards.All[Guards.GuardOf(figures[i])] is { HasSpotted: true, Mind: not GuardMind.HandsUp })
                {
                    return true;
                }
            }

            return false;
        }
    }

    private void LoseTheHall(StandoffDef def, StandoffIds ids, string why)
    {
        (Standoff, _standoffAt, _shotDown, StandoffLostBy) = (StandoffStage.Lost, Seconds, 0, why);
        Messages.Add(why);
        SayFor(ids.Leader, def.EndedLine);
        Release(ids.Captors);
    }

    /// <summary>One after another, and then it is over. If there is nobody left to do it, nobody does it.</summary>
    private void StepLostHall(StandoffDef def, StandoffIds ids)
    {
        while (_shotDown < ids.Hostages.Length && Seconds >= _standoffAt + FirstShotAfter + _shotDown * BetweenShots)
        {
            int hostage = ids.Hostages[_shotDown], captor = -1;
            for (int i = 0; i < ids.Captors.Length && captor < 0; i++)
            {
                int candidate = ids.Captors[(_shotDown + i) % ids.Captors.Length];
                captor = Up(candidate) ? candidate : -1;
            }

            _shotDown++;
            if (captor >= 0 && Figures.States[hostage].IsAlive)
            {
                ShootHostage(captor, hostage);
            }
        }

        if (Seconds >= _standoffAt + FirstShotAfter + ids.Hostages.Length * BetweenShots + OverAfter)
        {
            Mission.EndFailed(def.LostReason);
        }
    }

    private void ShootHostage(int captor, int hostage)
    {
        int guard = Guards.GuardOf(captor);
        Vector3 muzzle = Guards.MuzzleOf(guard), chest = Figures.States[hostage].Position + Vector3.UnitY;
        Mission.NoteGuardHit(hostage, Tick);
        Events.Add(new SimEvent(SimEventKind.GuardFired, guard, muzzle, 60f, Vector3.Normalize(chest - muzzle)));
        Figures.Hurt(hostage, 1000f, Seconds, Events);
    }

    /// <summary>The screens are out: the doors are thrown open, everybody runs who can, and one is held back.</summary>
    private void BreakTheHall(StandoffDef def, StandoffIds ids)
    {
        (Standoff, _standoffAt) = (StandoffStage.Broken, Seconds);
        BreakScreen(ids.Mine, ids.MyLamp);
        Devices.HandOver(def.Token, Player.Eye, Events, Messages, "THE SCREENS ARE OUT");
        for (int i = 0; i < def.Doors.Length; i++)
        {
            if (Gear.Devices.DoorNear(Level, def.Doors[i], def.DoorsY) is >= 0 and int door)
            {
                State.DoorLocked[door] = false;
                Doors.Use(door, Events);
            }
        }

        for (int i = 0; i < ids.Hostages.Length; i++)
        {
            if (ids.Hostages[i] != ids.Seized)
            {
                People.Run(ids.Hostages[i]);
            }
        }

        for (int i = 0; i < ids.Bystanders.Length; i++)
        {
            People.Run(ids.Bystanders[i]);
        }

        if (Up(ids.Seized) && AnyUp(ids.Captors))
        {
            _seizedLeft = def.SeizedSeconds[ByRank(def.SeizedSeconds.Length)];
        }
        else if (ids.Seized >= 0)
        {
            People.Run(ids.Seized);
        }
    }

    private void StepBrokenHall(StandoffDef def, StandoffIds ids, float stepSeconds)
    {
        // The men on the stage are as blind as anybody for a moment.
        if (!_eyesDown && Seconds >= _standoffAt + def.ScrambleSeconds)
        {
            _eyesDown = true;
            SayFor(ids.Leader, def.DarkLine);
            Release(ids.Captors);
        }

        if (_seizedLeft <= 0f)
        {
            return;
        }

        // Whoever is nearest has hold of them: stop him, or get to them, and they are away.
        int captor = -1;
        float best = float.MaxValue;
        for (int i = 0; i < ids.Captors.Length; i++)
        {
            float away = Vector3.DistanceSquared(Figures.States[ids.Captors[i]].Position, Figures.States[ids.Seized].Position);
            if (Up(ids.Captors[i]) && ids.Captors[i] != ids.Leader && (_holder < 0 || _holder == ids.Captors[i]) && away < best)
            {
                (captor, best) = (ids.Captors[i], away);
            }
        }

        if (_holder < 0 && captor >= 0)
        {
            _holder = captor;
            GuardState him = Guards.All[Guards.GuardOf(captor)];
            (him.TurnedOnHostage, him.HostageAt) = (true, Figures.States[ids.Seized].Position);
            Messages.Add(Figures.States[ids.Seized].Position.X < Player.Position.X ? "HE HAS HOLD OF ONE OF THEM: ON THE LEFT" : "HE HAS HOLD OF ONE OF THEM: ON THE RIGHT");
        }

        bool held = People.PersonOf(ids.Seized) is { State: PersonState.Held };
        if (captor < 0 || !held)
        {
            _seizedLeft = 0f;
            if (_holder >= 0)
            {
                Guards.All[Guards.GuardOf(_holder)].TurnedOnHostage = false;
            }

            People.Run(ids.Seized);
            return;
        }

        _seizedLeft -= stepSeconds;
        if (_seizedLeft <= 0f)
        {
            _seizedLeft = 0f;
            Guards.All[Guards.GuardOf(captor)].TurnedOnHostage = false;
            ShootHostage(captor, ids.Seized);
            Messages.Add("A HOSTAGE HAS BEEN KILLED");
        }
    }

    private bool _atHallDoor;
    private int _holder = -1;

    /// <summary>The show is over for them: each sees in the dark from now on, and comes for the player.</summary>
    private void Release(int[] captors)
    {
        for (int i = 0; i < captors.Length; i++)
        {
            Guards.EndPerformance(Guards.GuardOf(captors[i]), Player.Position, Player.Room);
        }
    }

    private void SayFor(int figure, string line)
    {
        if (figure >= 0 && line.Length > 0 && Figures.States[figure].IsAlive)
        {
            SayOverSpeakers(figure, line);
        }
    }

    private void OnTheRadio(string line)
    {
        if (line.Length > 0 && Mission.RadioUp)
        {
            Messages.Add(Mission.RadioPrefix + line.ToUpperInvariant());
        }
    }
}