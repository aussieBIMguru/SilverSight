using System.Numerics;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

// The end of each phase of a fight with one of the twins (TwinsDef; HOTEL, R70). Yin runs at the player and strikes three times, a step
// forward to each: back away and none of them land. Yang comes once, in a straight line, fast, and goes on past: step aside. Either is then
// open for a moment, and a hit in it is the only thing that ends the phase.
public sealed partial class Guards
{
    /// <summary>How near Yin gets before her first strike, in metres, and the longest she runs for it, in seconds.</summary>
    /// <remarks>Long enough to cross to somebody, and not to drive whoever backs away all the way to a wall.</remarks>
    public const float YinStrikesFromMetres = 2.6f, YinRunsSeconds = 1.7f;

    /// <summary>When in a strike she is carried forward, and when the blade arrives, in seconds from its beginning.</summary>
    private const float StepFromSeconds = 0.14f, BladeArrivesSeconds = 0.25f;

    /// <summary>The share of a step's ground below which Yang has run into something.</summary>
    private const float BlockedShare = 0.35f;

    /// <summary>How far ahead of her Yang's blow reaches, in metres.</summary>
    private const float YangReachMetres = 1.5f;

    /// <summary>How many places Yang will try for a straight run at the player before she comes whatever is in the way.</summary>
    private const int MostTries = 2;

    private Vector3 _twinPlayer;

    /// <summary>Whether she can come from where she is. Yin always can; Yang wants a run at it, and a clear one.</summary>
    private bool ReadyToCharge(TwinState twin)
    {
        if (!twin.IsYang || twin.Tries >= MostTries)
        {
            return true;
        }

        FigureState body = BodyOf(twin.Guard);
        if (Vector3.Distance(body.Position, _twinPlayer) >= YangRunMetres && LaneClear(body.Position, _twinPlayer, body.Room))
        {
            return true;
        }

        twin.Tries++;
        return false;
    }

    /// <summary>Whether somebody could run from one place to another in a straight line: nothing at the height of a knee, for the width of a body.</summary>
    private bool LaneClear(Vector3 from, Vector3 to, int room)
    {
        Vector3 way = (to - from) with { Y = 0f };
        float metres = way.Length();
        if (metres < 0.5f)
        {
            return true;
        }

        way /= metres;
        Vector3 side = new(-way.Z, 0f, way.X), knee = Vector3.UnitY * 0.45f;
        for (int i = -1; i <= 1; i++)
        {
            if (_level.RayCast(_state, from + knee + side * (i * Figures.BodyRadius), way, metres, room, out _))
            {
                return false;
            }
        }

        return true;
    }

    private void BeginCharge(TwinState twin)
    {
        GuardState guard = _guards[twin.Guard];
        Halt(twin.Guard);
        twin.Charges++;
        twin.Tries = 0;
        PutTwinSword(twin, true);
        _figures.SetArms(guard.Figure, null);
        _figures.Play(guard.Figure, twin.IsYang ? TwinClips.Winds : TwinClips.Calls, 0.1f);
        SetTwin(twin, TwinAct.Warning, twin.IsYang ? _twinsDef!.YangWarnSeconds : _twinsDef!.YinWarnSeconds);
        twin.SwungYet = false;
        SayAsTwin(twin, twin.IsYang ? _twinsDef.YangCharges : _twinsDef.YinCharges, ref (twin.IsYang ? ref _yangCall : ref _yinCall));
    }

    /// <summary>Caught out, and hit: the phase is hers no longer.</summary>
    private void CatchTwin(TwinState twin, List<SimEvent> events)
    {
        GuardState guard = _guards[twin.Guard];
        twin.PhasesLost++;
        twin.ChargeDue = false;
        twin.Health = PhaseHealth;
        twin.CarryLeft = 0f;
        _figures.Play(guard.Figure, TwinClips.Struck, 0.05f);
        SetTwin(twin, TwinAct.Struck, TwinClips.Struck.Length);
        events.Add(new SimEvent(SimEventKind.TwinCaught, guard.Figure, BodyOf(twin.Guard).Position, twin.PhasesLost));
    }

    /// <summary>One step of a charge, from the warning to what comes of it.</summary>
    private void StepTwinCharge(TwinState twin, GuardState guard, FigureState body, in PlayerSeen player, float stepSeconds, List<SimEvent> events)
    {
        switch (twin.Act)
        {
            case TwinAct.Warning:
                if (!twin.IsYang || twin.Left > _twinsDef!.YangCommitSeconds)
                {
                    TurnTwin(twin, player.Feet, stepSeconds);
                }

                if (!twin.SwungYet)
                {
                    twin.SwungYet = true;
                    events.Add(new SimEvent(SimEventKind.SwordDrawn, guard.Figure, body.Position));
                }

                if (twin.Left <= 0f)
                {
                    SetOff(twin, guard, body, player);
                }

                break;

            case TwinAct.Charging when twin.IsYang:
                RunPast(twin, guard, body, player, stepSeconds, events);
                break;

            case TwinAct.Charging:
                RunAt(twin, guard, body, player, stepSeconds, events);
                break;

            case TwinAct.Striking:
                StepStrike(twin, guard, body, player, stepSeconds, events);
                break;

            case TwinAct.Open:
                CarryTwin(twin, stepSeconds);
                twin.CarrySpeed *= MathF.Exp(-4f * stepSeconds);
                if (twin.Left <= 0f)
                {
                    // Nobody made her pay for it.
                    twin.ChargeAt = _now + _twinsDef!.AgainSeconds;
                    _twinQuipAt = Math.Min(_twinQuipAt, _now);
                    Quip(twin);
                    DecideTwin(twin);
                }

                break;

            case TwinAct.Struck:
                if (twin.Left <= 0f)
                {
                    twin.Beaten = twin.PhasesLost >= _twinsDef!.Phases;
                    twin.Fighting = !twin.Beaten;
                    if (twin.Beaten)
                    {
                        SetTwin(twin, TwinAct.Kneeling, 0f);
                    }
                    else
                    {
                        twin.EvadeAt = _now;
                        DecideTwin(twin);
                    }
                }

                break;
        }
    }

    private void SetOff(TwinState twin, GuardState guard, FigureState body, in PlayerSeen player)
    {
        twin.SwungYet = false;
        if (!twin.IsYang)
        {
            twin.ReplanIn = 0f;
            _figures.SetArms(guard.Figure, TwinClips.TrailedArms);
            SetTwin(twin, TwinAct.Charging, YinRunsSeconds);
            return;
        }

        // Where the player is as she goes, and not where they get to.
        Vector2 to = new(player.Feet.X - body.Position.X, player.Feet.Z - body.Position.Z), ahead = new(-MathF.Sin(body.Yaw), -MathF.Cos(body.Yaw));
        float metres = to.Length();
        twin.Way = ahead;
        (twin.CarrySpeed, twin.CarryLeft) = (_twinsDef!.YangChargeSpeed, metres + _twinsDef.YangPastMetres);
        _figures.Play(guard.Figure, GuardClips.Run.Clip, 0.08f);
        _figures.SetClipRate(guard.Figure, twin.CarrySpeed / GuardClips.Run.StrideMetres * GuardClips.Run.Clip.Length * 0.6f);
        _figures.SetArms(guard.Figure, TwinClips.TrailedArms);
        SetTwin(twin, TwinAct.Charging, twin.CarryLeft / twin.CarrySpeed + 0.5f);
    }

    /// <summary>Yin, on her way: to wherever the player is now, until she is near enough, or has run far enough.</summary>
    private void RunAt(TwinState twin, GuardState guard, FigureState body, in PlayerSeen player, float stepSeconds, List<SimEvent> events)
    {
        twin.ReplanIn -= stepSeconds;
        if (twin.ReplanIn <= 0f)
        {
            twin.ReplanIn = SwordReplanSeconds;
            GoTo(twin.Guard, player.Feet, _twinsDef!.YinChargeSpeed);
        }

        Move(twin.Guard, player, guard.WishSpeed, stepSeconds, events);
        Vector2 to = new(player.Feet.X - body.Position.X, player.Feet.Z - body.Position.Z);
        if (twin.Left <= 0f || to.Length() <= YinStrikesFromMetres)
        {
            Halt(twin.Guard);
            twin.Strike = 0;
            BeginStrike(twin, guard, body, player);
        }
    }

    private void BeginStrike(TwinState twin, GuardState guard, FigureState body, in PlayerSeen player)
    {
        Vector2 to = new(player.Feet.X - body.Position.X, player.Feet.Z - body.Position.Z);
        float metres = to.Length();
        twin.Way = metres > 0.05f ? to / metres : new Vector2(-MathF.Sin(body.Yaw), -MathF.Cos(body.Yaw));
        twin.CarryLeft = Math.Clamp(metres - 1.1f, 0.25f, _twinsDef!.StrikeStepMetres);
        twin.CarrySpeed = twin.CarryLeft / (BladeArrivesSeconds - StepFromSeconds);
        twin.SwungYet = false;
        _figures.SetArms(guard.Figure, null);
        _figures.Play(guard.Figure, TwinClips.Strikes[twin.Strike % TwinClips.Strikes.Count], 0.08f);
        SetTwin(twin, TwinAct.Striking, _twinsDef.StrikeSeconds);
    }

    private void StepStrike(TwinState twin, GuardState guard, FigureState body, in PlayerSeen player, float stepSeconds, List<SimEvent> events)
    {
        float gone = _twinsDef!.StrikeSeconds - twin.Left;
        if (gone < StepFromSeconds)
        {
            TurnTwin(twin, player.Feet, stepSeconds);
        }
        else
        {
            CarryTwin(twin, stepSeconds);
        }

        if (!twin.SwungYet && gone >= BladeArrivesSeconds)
        {
            twin.SwungYet = true;
            Swings.Add(new GuardSwing(twin.Guard, _twinsDef.YinStrikeDamage * Tuning.DamageScale));
            events.Add(new SimEvent(SimEventKind.SwordSwung, guard.Figure, body.Position));
        }

        if (twin.Left > 0f)
        {
            return;
        }

        if (++twin.Strike < _twinsDef.Strikes)
        {
            BeginStrike(twin, guard, body, player);
            return;
        }

        LeaveOpen(twin, guard, TwinClips.Falters);
        (twin.CarrySpeed, twin.CarryLeft) = (0.6f, 0.3f);
    }

    /// <summary>Yang, on her way: straight on, a blow at whoever is in the way of it, and past them.</summary>
    private void RunPast(TwinState twin, GuardState guard, FigureState body, in PlayerSeen player, float stepSeconds, List<SimEvent> events)
    {
        float got = CarryTwin(twin, stepSeconds);
        Vector2 to = new(player.Feet.X - body.Position.X, player.Feet.Z - body.Position.Z);
        float ahead = Vector2.Dot(to, twin.Way), aside = MathF.Abs(to.X * twin.Way.Y - to.Y * twin.Way.X);
        if (!twin.SwungYet && ahead < YangReachMetres)
        {
            // It comes round as she gets to them, whether or not they are still there.
            twin.SwungYet = true;
            _figures.SetArms(guard.Figure, TwinClips.SweptArms);
            events.Add(new SimEvent(SimEventKind.SwordSwung, guard.Figure, body.Position, 1f));
            if (ahead > -0.3f && aside <= _twinsDef!.YangLaneMetres)
            {
                Swings.Add(new GuardSwing(twin.Guard, _twinsDef.YangStrikeDamage * Tuning.DamageScale));
            }
        }

        if (got < BlockedShare || twin.CarryLeft <= 0f || twin.Left <= 0f)
        {
            LeaveOpen(twin, guard, TwinClips.Overshoots);
            (twin.CarrySpeed, twin.CarryLeft) = (got < BlockedShare ? 0f : 4f, 1f);
        }
    }

    private void LeaveOpen(TwinState twin, GuardState guard, PoseClip clip)
    {
        Halt(twin.Guard);
        _figures.SetArms(guard.Figure, null);
        _figures.Play(guard.Figure, clip, 0.15f);
        SetTwin(twin, TwinAct.Open, _twinsDef!.OpenSeconds + Tuning.ReactionSeconds * _twinsDef.OpenPerReaction);
    }
}
