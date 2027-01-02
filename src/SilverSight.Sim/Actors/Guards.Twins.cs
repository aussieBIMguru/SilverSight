using System.Numerics;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

// Haoran's twins (TwinsDef; HOTEL, R70): how each moves, fires, and gets out of the way. Their charges are in Guards.TwinCharge.cs, and who
// comes down when, what is said and what the lights do is the sim's (GameSim.Twins.cs).
//
// They think with none of what other guards do: they know where the player is, nothing rouses, blinds, disarms or knocks them out, and their
// health is kept here and not in their bodies, which nothing hurts. What a round does to one is for TwinTakes to say, before it lands.
public sealed partial class Guards
{
    /// <summary>The ground Yin covers getting out of the way of a round, in metres, and how high over the floor it takes her.</summary>
    public const float EvadeMetres = 2.3f, EvadeLiftMetres = 0.25f;

    /// <summary>How near the player a place may be and still be gone to, in metres; and how far off Yang has to be to come.</summary>
    public const float TwinKeepsOffMetres = 5f, YangRunMetres = 5f;

    /// <summary>How often Yin goes to a place by way of the air, when she might have run. A first guess.</summary>
    public const float LeapChance = 0.45f;

    /// <summary>Metres a second of a leap across the floor, the least seconds one takes, and how high it goes for every metre of it.</summary>
    private const float LeapSpeed = 7.5f, LeastLeapSeconds = 0.55f, LeapLift = 0.14f;

    /// <summary>How fast they turn, in degrees a second; and the longest they look for a shot from one place, in seconds.</summary>
    private const float TwinTurnDegrees = 620f, TwinLooksSeconds = 0.9f;

    /// <summary>Seconds a hit holds her fire while she is firing.</summary>
    private const float TwinFlinchSeconds = 0.24f;

    private TwinState[] _twins = [];
    private TwinsDef? _twinsDef;
    private Vector3[] _twinSpots = [];
    private double _twinQuipAt;
    private int _yinQuip, _yangQuip, _yinCall, _yangCall;

    /// <summary>The mission's twins, Yin first; empty until they are placed.</summary>
    public IReadOnlyList<TwinState> Twins => _twins;

    /// <summary>Puts the twins where the level has them: there to be seen and heard, with nothing yet to be done about them.</summary>
    internal void PlaceTwins(TwinsDef def, int yin, int yang, Vector3[] spots)
    {
        _twinsDef = def;
        _twinSpots = spots;
        _twins = [new TwinState(yin, yang: false), new TwinState(yang, yang: true)];
        foreach (TwinState twin in _twins)
        {
            FigureState body = BodyOf(twin.Guard);
            body.Absent = false;
            body.Unhurt = body.HeadProof = true;
            twin.Health = PhaseHealth;
        }
    }

    /// <summary>What a phase takes, in points of health, at this clearance.</summary>
    private float PhaseHealth => Figures.FullHealth * Tuning.HealthScale * (_twinsDef?.PhaseHealth ?? 1f);

    /// <summary>Whether a guard is one of the twins.</summary>
    public bool IsTwin(int guard) => TwinOf(guard) is not null;

    /// <summary>Whether a guard fights by rules of their own: the mission's duellist, or one of the twins.</summary>
    private bool FightsAlone(int guard) => guard == _duellist || IsTwin(guard);

    /// <summary>Which of the twins a guard is, or null.</summary>
    public TwinState? TwinOf(int guard)
    {
        for (int i = 0; i < _twins.Length; i++)
        {
            if (_twins[i].Guard == guard)
            {
                return _twins[i];
            }
        }

        return null;
    }

    /// <summary>Her fight begins.</summary>
    internal void StartTwin(TwinState twin)
    {
        twin.Fighting = true;
        twin.EvadeAt = _now;
        _twinQuipAt = _now + _twinsDef!.QuipEverySeconds * 0.5f;
        DecideTwin(twin);
    }

    /// <summary>Sends her through the air to a place.</summary>
    /// <param name="twin">Which.</param>
    /// <param name="to">Where.</param>
    /// <param name="flips">True to go over on the way, false for a plain jump.</param>
    /// <param name="lift">How far over the straight line she goes, in metres.</param>
    /// <param name="seconds">How long it takes.</param>
    /// <param name="lands">What she does when she is down.</param>
    /// <param name="hard">Whether the whole room hears it.</param>
    /// <param name="events">Where to report it.</param>
    internal void LeapTwin(TwinState twin, Vector3 to, bool flips, float lift, float seconds, PoseClip lands, bool hard, List<SimEvent> events)
    {
        GuardState guard = _guards[twin.Guard];
        FigureState body = BodyOf(twin.Guard);
        Halt(twin.Guard);
        PutTwinSword(twin, false);
        _figures.SetArms(guard.Figure, null);
        (twin.From, twin.To, twin.FlightSeconds, twin.Apex) = (body.Position, to, MathF.Max(0.1f, seconds), lift);
        (twin.Lands, twin.LandsHard) = (lands, hard);
        SetTwin(twin, TwinAct.Flying, twin.FlightSeconds);
        _figures.Play(guard.Figure, flips ? TwinClips.Somersault : TwinClips.Dropping, 0.06f);
        _figures.SetClipRate(guard.Figure, flips ? TwinClips.Somersault.Length / twin.FlightSeconds : 1f);
        events.Add(new SimEvent(SimEventKind.TwinLeapt, guard.Figure, body.Position, hard ? 1f : 0f));
    }

    /// <summary>Beaten, she goes and kneels somewhere out of the way; or where she is, if there is no way there.</summary>
    internal void WithdrawTwin(TwinState twin, Vector3 to)
    {
        PutTwinSword(twin, false);
        SetTwin(twin, GoTo(twin.Guard, to, Tuning.WarySpeed) ? TwinAct.Withdrawing : TwinAct.Kneeling, 0f);
    }

    /// <summary>She walks to a place and is gone. With no way there she is gone at once.</summary>
    internal void DismissTwin(TwinState twin, Vector3 to)
    {
        PutTwinSword(twin, false);
        _figures.SetArms(_guards[twin.Guard].Figure, null);
        SetTwin(twin, GoTo(twin.Guard, to, Tuning.WarySpeed) ? TwinAct.Leaving : TwinAct.Gone, 0f);
        BodyOf(twin.Guard).Absent = twin.Act == TwinAct.Gone;
    }

    /// <summary>
    /// A round has reached one of the twins, if she does nothing about it. Says what becomes of it, and has her do it: caught out after a
    /// charge it costs her the phase; firing, or just landed, it costs her what such a round costs anybody, to a limit; with the time to see it
    /// coming Yin is somewhere else and Yang has her blade there; and nothing counts while she is not fighting.
    /// </summary>
    /// <param name="index">Which guard.</param>
    /// <param name="damage">What the round does to a torso; 0 for one that hurts nobody.</param>
    /// <param name="part">What it would have struck.</param>
    /// <param name="events">Where to report it.</param>
    internal TwinHit TwinTakes(int index, float damage, BodyPart part, List<SimEvent> events)
    {
        TwinState twin = TwinOf(index)!;
        if (damage <= 0f || !twin.Fighting)
        {
            if (twin.Act == TwinAct.Watching && damage > 0f)
            {
                TurnRound(twin);
            }

            return TwinHit.Turned;
        }

        switch (twin.Act)
        {
            case TwinAct.Open:
                CatchTwin(twin, events);
                return TwinHit.Struck;

            case TwinAct.Evading:
                return TwinHit.Missed;

            case TwinAct.Turning or TwinAct.Warning or TwinAct.Charging or TwinAct.Striking or TwinAct.Struck:
                return TwinHit.Turned;

            case TwinAct.Moving or TwinAct.Aiming when _now >= twin.EvadeAt && EvadeTwin(twin, events):
                twin.Evasions++;
                return twin.IsYang ? TwinHit.Turned : TwinHit.Missed;
        }

        if (!twin.ChargeDue)
        {
            twin.Health -= MathF.Min(damage * HitZones.DamageScale(HitZones.ZoneOf(part)), PhaseHealth * _twinsDef!.MostShareARound);
            twin.ChargeDue = twin.Health <= 0f;
            twin.ChargeAt = twin.ChargeDue ? _now : twin.ChargeAt;
        }

        if (twin.Act is TwinAct.Aiming or TwinAct.Firing)
        {
            if (twin.ChargeDue && _now >= twin.ChargeAt)
            {
                DecideTwin(twin);
            }
            else
            {
                twin.FlinchLeft = TwinFlinchSeconds;
                twin.Left += TwinFlinchSeconds;
            }
        }

        return TwinHit.Struck;
    }

    /// <summary>A blow with a hand or a blade: it counts if it finds her open, and otherwise she is not there for it. Returns false for anybody who is not one of the twins.</summary>
    private bool TwinStruckByHand(int index, List<SimEvent> events)
    {
        if (TwinOf(index) is not TwinState twin)
        {
            return false;
        }

        if (twin is { Fighting: true, Act: TwinAct.Open })
        {
            CatchTwin(twin, events);
        }

        return true;
    }

    /// <summary>Gets her out of the way: Yang turns it where she stands, and Yin goes over sideways or backwards, whichever there is room for. False if there is none.</summary>
    private bool EvadeTwin(TwinState twin, List<SimEvent> events)
    {
        twin.EvadeAt = _now + _twinsDef!.EvadeAgainSeconds + Tuning.ReactionSeconds * _twinsDef.EvadePerReaction;
        if (twin.IsYang)
        {
            TurnRound(twin);
            return true;
        }

        GuardState guard = _guards[twin.Guard];
        FigureState body = BodyOf(twin.Guard);
        Vector2 forward = new(-MathF.Sin(body.Yaw), -MathF.Cos(body.Yaw)), right = new(-forward.Y, forward.X);
        int first = (int)(_random.NextFloat() * 3f);
        for (int i = 0; i < 3; i++)
        {
            (Vector2 way, PoseClip clip) = ((first + i) % 3) switch
            {
                0 => (right, TwinClips.CartwheelRight),
                1 => (-right, TwinClips.CartwheelLeft),
                _ => (-forward, TwinClips.Backflip),
            };
            if (ClearAhead(body, way) < EvadeMetres + Figures.BodyRadius)
            {
                continue;
            }

            Halt(twin.Guard);
            PutTwinSword(twin, false);
            _figures.SetArms(guard.Figure, null);
            _figures.Play(guard.Figure, clip, 0.05f);
            (twin.Way, twin.CarrySpeed, twin.CarryLeft) = (way, EvadeMetres / clip.Length, EvadeMetres);
            SetTwin(twin, TwinAct.Evading, clip.Length);
            events.Add(new SimEvent(SimEventKind.TwinLeapt, guard.Figure, body.Position));
            return true;
        }

        return false;
    }

    /// <summary>The blade across, and back. Out of a fight it changes nothing else she is doing.</summary>
    private void TurnRound(TwinState twin)
    {
        GuardState guard = _guards[twin.Guard];
        PutTwinSword(twin, true);
        _figures.SetArms(guard.Figure, null);
        _figures.Play(guard.Figure, TwinClips.Deflect, 0.04f);
        SetTwin(twin, twin.Fighting ? TwinAct.Turning : TwinAct.Watching, TwinClips.Deflect.Length);
    }

    /// <summary>One step of one of the twins, in place of everything any other guard does.</summary>
    private void StepTwin(TwinState twin, in PlayerSeen player, float stepSeconds, List<SimEvent> events)
    {
        GuardState guard = _guards[twin.Guard];
        FigureState body = BodyOf(twin.Guard);
        StepTwinLeaps(events);
        twin.Left -= stepSeconds;
        twin.FlinchLeft -= stepSeconds;
        if (twin.Act == TwinAct.Gone || (Frozen && twin.Act != TwinAct.Flying))
        {
            return;
        }

        if (twin.Fighting && !player.Alive && twin.Act is not (TwinAct.Flying or TwinAct.Evading or TwinAct.Watching))
        {
            // It is over. She stands and looks.
            twin.Fighting = false;
            Halt(twin.Guard);
            _figures.SetArms(guard.Figure, null);
            SetTwin(twin, TwinAct.Watching, 0f);
        }

        switch (twin.Act)
        {
            case TwinAct.Watching:
                if (twin.Left <= 0f)
                {
                    PutTwinSword(twin, false);
                    _figures.Play(guard.Figure, Idle, 0.25f, restart: false);
                }

                TurnTwin(twin, player.Feet, stepSeconds);
                break;

            case TwinAct.Flying:
                FlyTwin(twin, guard, body, events);
                break;

            case TwinAct.Landing:
                TurnTwin(twin, player.Feet, stepSeconds);
                if (twin.Left <= 0f)
                {
                    Settle(twin);
                }

                break;

            case TwinAct.Moving:
                Move(twin.Guard, player, guard.WishSpeed, stepSeconds, events);
                Quip(twin);
                if (guard.Path.Done || guard.WishSpeed <= 0f)
                {
                    TakeAim(twin);
                }

                break;

            case TwinAct.Aiming or TwinAct.Firing:
                StepTwinAim(twin, guard, body, player, stepSeconds, events);
                break;

            case TwinAct.Evading:
                CarryTwin(twin, stepSeconds);
                float share = 1f - Math.Clamp(twin.Left / MathF.Max(0.01f, EvadeMetres / twin.CarrySpeed), 0f, 1f);
                LiftTwin(twin, body, EvadeLiftMetres * 4f * share * (1f - share));
                if (twin.Left <= 0f)
                {
                    LiftTwin(twin, body, 0f);
                    Quip(twin);
                    DecideTwin(twin);
                }

                break;

            case TwinAct.Turning:
                TurnTwin(twin, player.Feet, stepSeconds);
                if (twin.Left <= 0f)
                {
                    Quip(twin);
                    DecideTwin(twin);
                }

                break;

            case TwinAct.Withdrawing or TwinAct.Leaving:
                Move(twin.Guard, player, guard.WishSpeed, stepSeconds, events);
                if (guard.Path.Done || guard.WishSpeed <= 0f)
                {
                    Halt(twin.Guard);
                    bool goes = twin.Act == TwinAct.Leaving;
                    body.Absent = goes;
                    SetTwin(twin, goes ? TwinAct.Gone : TwinAct.Kneeling, 0f);
                }

                break;

            case TwinAct.Kneeling:
                PutTwinSword(twin, true);
                _figures.Play(guard.Figure, TwinClips.Kneels, 0.3f, restart: false);
                TurnTwin(twin, player.Feet, stepSeconds * 0.3f);
                break;

            default:
                StepTwinCharge(twin, guard, body, player, stepSeconds, events);
                break;
        }
    }

    private void FlyTwin(TwinState twin, GuardState guard, FigureState body, List<SimEvent> events)
    {
        float share = 1f - Math.Clamp(twin.Left / twin.FlightSeconds, 0f, 1f);
        Vector3 at = Vector3.Lerp(twin.From, twin.To, share) + Vector3.UnitY * (twin.Apex * 4f * share * (1f - share));
        Vector2 way = new(twin.To.X - twin.From.X, twin.To.Z - twin.From.Z);
        float yaw = way.LengthSquared() > 0.01f ? MathF.Atan2(-way.X, -way.Y) : body.Yaw;
        int room = _level.FindRoom(at + Vector3.UnitY * 0.3f, body.Room);
        _figures.Place(guard.Figure, at, TurnTowards(body.Yaw, yaw, 0.3f), room >= 0 ? room : body.Room);
        if (twin.Left > 0f)
        {
            return;
        }

        PoseClip lands = twin.Lands ?? TwinClips.LightLanding;
        _figures.Play(guard.Figure, lands, 0.06f);
        SetTwin(twin, TwinAct.Landing, lands.Length);
        events.Add(new SimEvent(SimEventKind.TwinLanded, guard.Figure, at, twin.LandsHard ? 1f : 0f));
    }

    /// <summary>At a place: she takes aim, fires what she has for it, and goes on. With nothing to fire at she looks for a moment, and goes on.</summary>
    private void StepTwinAim(TwinState twin, GuardState guard, FigureState body, in PlayerSeen player, float stepSeconds, List<SimEvent> events)
    {
        Face(twin.Guard, player.Feet);
        guard.Stance = twin.FlinchLeft > 0f ? TwinClips.Flinches : null;
        _figures.SetArms(guard.Figure, twin.FlinchLeft > 0f ? null : GuardClips.AimArms);
        Move(twin.Guard, player, 0f, stepSeconds, events);
        if (twin.Left > 0f || twin.FlinchLeft > 0f)
        {
            return;
        }

        if (!TwinSees(body, player, out Vector3 target))
        {
            if (twin.Left < -TwinLooksSeconds)
            {
                DecideTwin(twin);
            }

            return;
        }

        if (twin.ShotsLeft <= 0)
        {
            DecideTwin(twin);
            return;
        }

        twin.Act = TwinAct.Firing;
        twin.ShotsLeft--;
        twin.Left = _twinsDef!.ShotGapSeconds + Tuning.ReactionSeconds * _twinsDef.ShotGapPerReaction;
        FireTwin(twin.Guard, guard, player, target, events);
    }

    /// <summary>Whether she has a shot, and at what: the head if that is all there is.</summary>
    private bool TwinSees(FigureState body, in PlayerSeen player, out Vector3 target)
    {
        Vector3 eye = body.Position + Vector3.UnitY * Tuning.EyeHeight;
        target = player.Feet + Vector3.UnitY * (player.Height * 0.68f);
        if (_level.HasLineOfSight(_state, eye, target, body.Room))
        {
            return true;
        }

        target = player.Eye - Vector3.UnitY * 0.05f;
        return _level.HasLineOfSight(_state, eye, target, body.Room);
    }

    private void FireTwin(int index, GuardState guard, in PlayerSeen player, Vector3 target, List<SimEvent> events)
    {
        float chance = _twinsDef!.HitChance * Tuning.AccuracyScale;
        chance *= player.Speed > Tuning.RunningAbove ? Tuning.RunningHitScale : player.Speed > 1f ? Tuning.StrafingHitScale : 1f;
        chance *= player.Crouched ? Tuning.CrouchedHitScale : 1f;
        bool hit = _random.NextFloat() < chance;
        Vector3 muzzle = MuzzleOf(index), aim = Vector3.Normalize(target - muzzle);
        if (!hit)
        {
            Vector3 side = Vector3.Normalize(Vector3.Cross(aim, Vector3.UnitY));
            float off = Tuning.MissMinMetres + (Tuning.MissMaxMetres - Tuning.MissMinMetres) * _random.NextFloat();
            aim = Vector3.Normalize(target + side * (_random.NextFloat() < 0.5f ? -off : off) + Vector3.UnitY * ((_random.NextFloat() - 0.35f) * 0.6f) - muzzle);
        }

        Shots.Add(new GuardShot(index, muzzle, aim, _twinsDef.ShotDamage * Tuning.DamageScale, guard.Gun, Wide: !hit));
        events.Add(new SimEvent(SimEventKind.GuardFired, guard.Figure, muzzle, hit ? 1f : 0f, aim, 0));
    }

    /// <summary>What next: at the player, if it has come to that, and otherwise on to another place.</summary>
    private void DecideTwin(TwinState twin)
    {
        GuardState guard = _guards[twin.Guard];
        guard.Stance = null;
        if (!twin.Fighting)
        {
            SetTwin(twin, TwinAct.Watching, 0f);
            return;
        }

        if (twin.ChargeDue && _now >= twin.ChargeAt && ReadyToCharge(twin))
        {
            BeginCharge(twin);
            return;
        }

        FigureState body = BodyOf(twin.Guard);
        int spot = ChooseSpot(twin, body);
        if (spot < 0)
        {
            TakeAim(twin);
            return;
        }

        twin.Spot = spot;
        Vector3 to = _twinSpots[spot];
        PutTwinSword(twin, twin.IsYang);
        _figures.SetArms(guard.Figure, twin.IsYang ? TwinClips.TrailedArms : null);
        float speed = twin.IsYang ? _twinsDef!.YangSpeed : _twinsDef!.YinSpeed;
        bool leaps = !twin.IsYang && _random.NextFloat() < LeapChance && ClearForLeap(body, to);
        if (!leaps && GoTo(twin.Guard, to, speed))
        {
            SetTwin(twin, TwinAct.Moving, 0f);
            return;
        }

        if (!leaps)
        {
            TakeAim(twin);
            return;
        }

        _twinLeaps.Add((twin, to, Vector3.Distance(body.Position, to)));
    }

    // Leaps decided on this step: begun once the list of events is to hand.
    private readonly List<(TwinState Twin, Vector3 To, float Metres)> _twinLeaps = new(2);

    /// <summary>Begins whatever leaps have been settled on.</summary>
    private void StepTwinLeaps(List<SimEvent> events)
    {
        for (int i = 0; i < _twinLeaps.Count; i++)
        {
            (TwinState twin, Vector3 to, float metres) = _twinLeaps[i];
            LeapTwin(twin, to, flips: true, 0.9f + metres * LeapLift, MathF.Max(LeastLeapSeconds, metres / LeapSpeed), TwinClips.LightLanding, hard: false, events);
        }

        _twinLeaps.Clear();
    }

    /// <summary>A place to go: not this one, nor where the other is, not on top of the player, and for a charge one with a straight run at them.</summary>
    private int ChooseSpot(TwinState twin, FigureState body)
    {
        int best = -1;
        float most = float.MinValue;
        for (int i = 0; i < _twinSpots.Length; i++)
        {
            Vector3 spot = _twinSpots[i];
            float off = Vector3.Distance(spot, _twinPlayer);
            if (i == twin.Spot || off < TwinKeepsOffMetres || Vector3.Distance(spot, body.Position) < 2f)
            {
                continue;
            }

            float worth = _random.NextFloat() * 2f + (_level.HasLineOfSight(_state, spot + Vector3.UnitY * Tuning.EyeHeight, _twinPlayer + Vector3.UnitY * 1.5f, body.Room) ? 1f : 0f);
            worth += twin.ChargeDue && twin.IsYang && LaneClear(spot, _twinPlayer, body.Room) ? 3f + off * 0.1f : 0f;
            if (worth > most)
            {
                (most, best) = (worth, i);
            }
        }

        return best;
    }

    /// <summary>Whether there is nothing over the height of her feet, at the top of a leap, between here and there.</summary>
    private bool ClearForLeap(FigureState body, Vector3 to)
    {
        Vector3 up = Vector3.UnitY * 1.9f;
        return _level.HasLineOfSight(_state, body.Position + up, to + up, body.Room);
    }

    private void TakeAim(TwinState twin)
    {
        Halt(twin.Guard);
        PutTwinSword(twin, false);
        twin.ShotsLeft = _twinsDef!.ShotsAPlace;
        SetTwin(twin, TwinAct.Aiming, _twinsDef.AimSeconds + Tuning.ReactionSeconds * _twinsDef.AimPerReaction);
    }

    /// <summary>Down and up again: on with the fight, or stood where she is.</summary>
    private void Settle(TwinState twin)
    {
        if (!twin.Fighting)
        {
            SetTwin(twin, TwinAct.Watching, 0f);
        }
        else if (twin.ChargeDue && _now >= twin.ChargeAt)
        {
            DecideTwin(twin);
        }
        else
        {
            TakeAim(twin);
        }
    }

    private void SetTwin(TwinState twin, TwinAct act, float seconds)
    {
        twin.Act = act;
        twin.Left = seconds;
        _guards[twin.Guard].Stance = null;
        BodyOf(twin.Guard).GivesWay = act is TwinAct.Charging or TwinAct.Flying;
    }

    private void PutTwinSword(TwinState twin, bool drawn) => BodyOf(twin.Guard).SwordOut = drawn;

    /// <summary>Something to say, if it is a while since the last.</summary>
    private void Quip(TwinState twin)
    {
        string[] quips = twin.IsYang ? _twinsDef!.YangQuips : _twinsDef!.YinQuips;
        if (quips.Length == 0 || _now < _twinQuipAt || !twin.Fighting)
        {
            return;
        }

        SayAsTwin(twin, quips, ref (twin.IsYang ? ref _yangQuip : ref _yinQuip));
    }

    private void SayAsTwin(TwinState twin, string[] lines, ref int next)
    {
        if (lines.Length == 0)
        {
            return;
        }

        _twinQuipAt = _now + _twinsDef!.QuipEverySeconds;
        Spoken.Add(new SpokenLine(twin.Guard, lines[next++ % lines.Length], EyeOf(twin.Guard), Shout: false, Story: true));
    }

    /// <summary>Turns her on the spot, whatever she is playing.</summary>
    private void TurnTwin(TwinState twin, Vector3 towards, float stepSeconds)
    {
        FigureState body = BodyOf(twin.Guard);
        Vector2 to = new(towards.X - body.Position.X, towards.Z - body.Position.Z);
        if (to.LengthSquared() > 0.04f)
        {
            float yaw = TurnTowards(body.Yaw, MathF.Atan2(-to.X, -to.Y), TwinTurnDegrees * MathF.PI / 180f * stepSeconds);
            _figures.Place(_guards[twin.Guard].Figure, body.Position, yaw, body.Room);
        }
    }

    /// <summary>Carries her over the floor the way she is going, off walls and furniture. Returns what share of it she got.</summary>
    private float CarryTwin(TwinState twin, float stepSeconds)
    {
        float metres = MathF.Min(twin.CarryLeft, twin.CarrySpeed * stepSeconds);
        if (metres <= 1e-5f)
        {
            return 1f;
        }

        FigureState body = BodyOf(twin.Guard);
        Vector2 from = new(body.Position.X, body.Position.Z), plan = from + twin.Way * metres, velocity = twin.Way * twin.CarrySpeed;
        twin.CarryLeft -= metres;
        float floorY = _level.Rooms[body.Room].FloorAt(from);
        _collider.Gather(_level, _state, plan, floorY, _shape, body.Room, _shape.Radius + 0.3f);
        plan = _collider.PushOut(_level, plan, floorY, _shape, ref velocity);
        int room = _level.FindRoom(new Vector3(plan.X, floorY + 0.6f, plan.Y), body.Room);
        if (room < 0 || MathF.Abs(_level.Rooms[room].FloorAt(plan) - floorY) > _shape.StepUp)
        {
            return 0f;
        }

        _figures.Place(_guards[twin.Guard].Figure, new Vector3(plan.X, _level.Rooms[room].FloorAt(plan), plan.Y), body.Yaw, room);
        return Vector2.Dot(plan - from, twin.Way) / metres;
    }

    /// <summary>Puts her so far over the floor she is above.</summary>
    private void LiftTwin(TwinState twin, FigureState body, float over)
    {
        float floor = _level.Rooms[body.Room].FloorAt(new Vector2(body.Position.X, body.Position.Z));
        _figures.Place(_guards[twin.Guard].Figure, body.Position with { Y = floor + over }, body.Yaw, body.Room);
    }
}
