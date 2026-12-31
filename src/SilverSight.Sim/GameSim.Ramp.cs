using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

/// <summary>Where the last stand on a plane's ramp has got to (<see cref="RampDef"/>).</summary>
public enum RampStage
{
    /// <summary>Not begun.</summary>
    None,
    /// <summary>The run to it, which is a scene.</summary>
    Running,
    /// <summary>In the hold, the plane standing, with the player's own hands.</summary>
    Held,
    /// <summary>Rolling, and then off the ground: the player looks and fires.</summary>
    Rolling,
    /// <summary>What the clock counted to has come down behind them.</summary>
    Landed,
    /// <summary>It is over: the mission's <see cref="ObjectiveKind.Board"/> is done.</summary>
    Over,
}

// The back of a plane, held until it goes (RampDef; HAVEN, R57). The player really goes with it: they are carried down the runway,
// so that whoever they shoot at is as far behind as they look. What is drawn of the plane was built high above and is shifted, as
// AIRPORT's is (GameSim.Boarding.cs), and while it stands its floor and sides are the level's own.
public sealed partial class GameSim
{
    /// <summary>How fast the view is turned on the run, in degrees a second; seconds at the end of it to turn round and face out; and how far down the way it looks, in metres. First guesses.</summary>
    private const float RampTurnDegreesPerSecond = 230f, RampTurnRoundSeconds = 0.9f, RampLooksAheadMetres = 3f;

    /// <summary>How much faster than the player whoever is with them runs to get in front, and how far to one side they pass, in metres. First guesses.</summary>
    private const float RampCatchesUp = 1.6f, RampPassesByMetres = 0.9f;

    /// <summary>Seconds into the roll after which nothing reaches them. A first guess.</summary>
    private const float RampSafeSeconds = 4f;

    /// <summary>How far behind the hold, in metres, whoever is on the ramp as it rolls comes off it.</summary>
    private const float RampThrowsOffMetres = 7f;

    /// <summary>How long the wave that catches the plane shakes it, in seconds. A first guess.</summary>
    public const float WaveShakesSeconds = 5f;

    /// <summary>How near the door to the front of the plane somebody is when it opens for them, in metres, and how long it takes to slide, in seconds. First guesses.</summary>
    private const float RampDoorOpensMetres = 3.4f, RampDoorSeconds = 0.35f;

    private int[]? _rampHull;
    private int[] _rampDoorLeaf = [];
    private float _rampAlong, _rampPressIn, _rampRise, _rampDoorOpen;
    private int _rampLine, _rampWaves, _rampThrough;
    private bool _clockHeld, _waveCame;

    /// <summary>Where it has got to.</summary>
    public RampStage RampStage { get; private set; }

    /// <summary>Seconds in that stage.</summary>
    public float RampSeconds { get; private set; }

    /// <summary>How far the plane has gone from where it stood, and how fast it is going, in metres a second.</summary>
    public Vector3 RampOffset { get; private set; }

    /// <inheritdoc cref="RampOffset"/>
    public float RampSpeed { get; private set; }

    /// <summary>True when it has played out.</summary>
    public bool RampOver => RampStage == RampStage.Over;

    /// <summary>Seconds since it came down behind them; below 0 for how long until it does, once the plane rolls; null before.</summary>
    public float? SinceLanding => RampStage switch
    {
        RampStage.Rolling => -ClockLeft(Level.Def.Mission!.Ramp!.Clock),
        RampStage.Landed => RampSeconds,
        RampStage.Over => Level.Def.Mission!.Ramp!.EndSeconds + RampSeconds,
        _ => null,
    };

    /// <summary>How hard the wave is shaking the plane at this moment, 0 to 1.</summary>
    public float RampShake => _waveCame && SinceLanding is float since ? Math.Clamp(1f - (since - WaveDelay()) / WaveShakesSeconds, 0f, 1f) : 0f;

    /// <summary>True while the plane is moving, with the player in the back of it.</summary>
    public bool RampMoving => RampStage is RampStage.Rolling or RampStage.Landed or RampStage.Over;

    /// <summary>True while the player is carried and does not walk.</summary>
    private bool CarriedOnRamp => RampStage is not (RampStage.None or RampStage.Held);

    /// <summary>True when nothing can hurt them any more, or not for the moment.</summary>
    private bool RampSpares => RampStage is RampStage.Running or RampStage.Landed or RampStage.Over || (RampStage == RampStage.Rolling && RampSeconds > RampSafeSeconds);

    private float WaveDelay() => Vector3.Distance(Level.Def.Mission!.Ramp!.Lands, Player.Position) / Level.Def.Mission.Ramp.WaveSpeed;

    private void SetRamp(RampStage stage) => (RampStage, RampSeconds) = (stage, 0f);

    /// <summary>One step of it, after the player has moved, and in place of their moving while they are carried.</summary>
    /// <param name="acted">What the player asks for, after aiming has had its share of it.</param>
    private void StepRamp(in PlayerCommand acted, float stepSeconds)
    {
        if (Level.Def.Mission?.Ramp is not RampDef def || PlayerDead)
        {
            return;
        }

        if (_rampHull is null)
        {
            _rampHull = PropsNamed(def.Hull);
            _rampDoorLeaf = def.Door.Length > 0 ? PropsNamed(def.Door) : [];
            DrawHull(def);
        }

        RampSeconds += stepSeconds;
        SlideRampDoor(def, stepSeconds);
        switch (RampStage)
        {
            case RampStage.None:
                if (PlayerIn(def.Room) && Mission.StateOf(def.After) == ObjectiveState.Done)
                {
                    BeginRampRun(def);
                }

                break;

            case RampStage.Running:
                RampRun(def, stepSeconds);
                break;

            case RampStage.Held:
                HoldRamp(def, stepSeconds);
                break;

            case RampStage.Over:
                Player.Fly(Level, Vector3.Zero);
                break;

            default:
                RampRolls(def, acted, stepSeconds);
                break;
        }
    }

    private void BeginRampRun(RampDef def)
    {
        SetRamp(RampStage.Running);
        _heldOutByScene.Add(def.Objective);
        _clockHeld = true;
        MeasureWay([Player.Position, .. def.Way]);
        Devices.LeaveScreen();
        Weapons.StartHolstered();
        if (PartnerFigure >= 0)
        {
            // The scene's from here, and no more to be hurt in it than the player is.
            _partner!.Led = true;
            Figures.States[PartnerFigure].Unhurt = true;
        }
    }

    private void RampRun(RampDef def, float stepSeconds)
    {
        while (_rampLine < def.RunLines.Length && RampSeconds >= def.RunLines[_rampLine].At)
        {
            SayTaken(def.RunLines[_rampLine++]);
        }

        float whole = _wayMetres[^1], before = _rampAlong;
        _rampAlong = MathF.Min(whole, _rampAlong + def.RunSpeed * stepSeconds);
        Player.Fly(Level, AlongWay(_rampAlong) - Player.Position, belowFloor: 1.5f, straighten: StraightensSpeed * stepSeconds);
        RunAhead(def, whole, stepSeconds);
        if (_rampAlong < whole)
        {
            Vector3 ahead = AlongWay(MathF.Min(whole, _rampAlong + RampLooksAheadMetres)) - AlongWay(MathF.Max(0f, whole < _rampAlong + 0.5f ? whole - 0.5f : _rampAlong));
            Player.TurnTowards(MathF.Atan2(-ahead.X, -ahead.Z), 0f, RampTurnDegreesPerSecond * MathF.PI / 180f * stepSeconds);
            return;
        }

        if (def.Through.Length > 0 && PartnerFigure >= 0 && Figures.States[PartnerFigure] is { IsDown: false, Absent: false })
        {
            // Whoever is to fly it is seen through the door first.
            TurnPlayerTo(def.Through[0] + Vector3.UnitY * CastMouth, RampTurnDegreesPerSecond, stepSeconds);
            return;
        }

        // There: round to face out, and then it is theirs to hold.
        _rampRise = before < whole ? 0f : _rampRise + stepSeconds;
        TurnPlayerTo(def.LooksAt, RampTurnDegreesPerSecond, stepSeconds);
        if (_rampRise < RampTurnRoundSeconds)
        {
            return;
        }

        _rampRise = 0f;
        Player.Land(AlongWay(whole).Y);
        SetRamp(RampStage.Held);
        _clockHeld = false;
        PutClock(def.Clock, Math.Clamp(ClockLeft(def.Clock), def.LeastSeconds, def.MostSeconds));
        Weapons.DrawAgain();
        Vitals.Heal(def.LeastHealth - Vitals.Health);
        if (def.StandLine.Length > 0)
        {
            SayNow(def.StandLine);
        }
    }

    /// <summary>Whoever is with the player runs in front of them, and at the end is through to the front of the plane.</summary>
    private void RunAhead(RampDef def, float whole, float stepSeconds)
    {
        if (PartnerFigure < 0 || Figures.States[PartnerFigure] is not { IsDown: false, Absent: false } body)
        {
            return;
        }

        float at = _rampAlong + def.AheadMetres;
        if (at >= whole)
        {
            if (_rampThrough >= def.Through.Length)
            {
                body.Absent = true;
                return;
            }

            Vector3 on = def.Through[_rampThrough] - body.Position;
            float stride = def.RunSpeed * stepSeconds;
            _rampThrough += on.Length() <= stride ? 1 : 0;
            RunPartnerTo(def, body, on.Length() <= stride ? body.Position + on : body.Position + Vector3.Normalize(on) * stride, on);
            return;
        }

        // From wherever they were, up to their place in a second or two, past the player's shoulder and not through their eyes.
        Vector3 next = AlongWay(at), ahead = next - Player.Position;
        float behind = Math.Clamp(Vector3.Distance(next, body.Position) / def.AheadMetres, 0f, 1f);
        next += Vector3.Normalize(new Vector3(-ahead.Z, 0f, ahead.X) + Vector3.UnitX * 1e-4f) * (behind * RampPassesByMetres);
        Vector3 to = next - body.Position;
        float most = def.RunSpeed * RampCatchesUp * stepSeconds;
        next = to.Length() > most ? body.Position + Vector3.Normalize(to) * most : next;
        Vector2 clear = Flat(next) - Flat(Player.Position);
        if (clear.Length() < RampPassesByMetres)
        {
            // They may have been standing right against the player as it began.
            Vector2 aside = Vector2.Normalize(clear + new Vector2(-ahead.Z, ahead.X) * 0.1f + Vector2.UnitY * 1e-4f) * RampPassesByMetres;
            next = new Vector3(Player.Position.X + aside.X, next.Y, Player.Position.Z + aside.Y);
        }

        RunPartnerTo(def, body, next, to);
    }

    /// <summary>One step of the partner's run, facing the way they are going.</summary>
    private void RunPartnerTo(RampDef def, FigureState body, Vector3 next, Vector3 to)
    {
        Figures.Place(PartnerFigure, next, to.X * to.X + to.Z * to.Z > 1e-6f ? MathF.Atan2(-to.X, -to.Z) : body.Yaw, Level.FindRoom(next + Vector3.UnitY * 0.5f, body.Room));
        Figures.SetArms(PartnerFigure, null);
        Figures.Play(PartnerFigure, GuardClips.Run.Clip, CastStepOffBlend, restart: false);
        Figures.SetClipRate(PartnerFigure, def.RunSpeed / GuardClips.Run.StrideMetres * GuardClips.Run.Clip.Length);
    }

    /// <summary>Sets a clock to so many seconds, and running, whatever it was doing.</summary>
    private void PutClock(string id, float seconds)
    {
        if (ClockIndex(id) is >= 0 and int clock && _clockLeft is not null)
        {
            _clockLeft[clock] = seconds;
            _clockPhase![clock] = ClockPhase.Running;
        }
    }

    private void HoldRamp(RampDef def, float stepSeconds)
    {
        while (_rampWaves < def.Waves.Length && RampSeconds >= def.Waves[_rampWaves].At)
        {
            Guards.SendWave(def.Waves[_rampWaves++].Wave, Player.Position, Player.Room, Events);
        }

        _rampPressIn -= stepSeconds;
        if (_rampPressIn <= 0f)
        {
            _rampPressIn = PartyPressSeconds;
            foreach (RampWave wave in def.Waves)
            {
                Guards.PressOnWave(wave.Wave, Player.Position, Player.Room);
            }
        }

        // They stay in the hold: there is nowhere else to be, and it goes without a word of warning to anybody on the ground.
        if (def.Hold.Length == 4)
        {
            Vector2 at = Flat(Player.Position), kept = new(Math.Clamp(at.X, def.Hold[0], def.Hold[2]), Math.Clamp(at.Y, def.Hold[1], def.Hold[3]));
            if (kept != at)
            {
                Player.Nudge(Level, State, kept - at);
            }
        }

        if (ClockLeft(def.Clock) <= def.RollsAt)
        {
            SetRamp(RampStage.Rolling);
            ThrowOffTheRamp(def);
            foreach (int prop in def.Stops.Length > 0 ? PropsNamed(def.Stops) : [])
            {
                State.PropGone[prop] = true;
            }

            Events.Add(new SimEvent(SimEventKind.PlaneMoved, -1, Player.Position, Detail: 0));
            if (def.RollLine.Length > 0)
            {
                SayNow(def.RollLine);
            }
        }
    }

    /// <summary>Whoever has got as far as the ramp or the hold is off it again as it goes from under them.</summary>
    private void ThrowOffTheRamp(RampDef def)
    {
        for (int g = 0; g < Guards.All.Count; g++)
        {
            FigureState body = Guards.BodyOf(g);
            Vector3 at = body.Position;
            bool aboard = at.X > def.Hold[0] - RampThrowsOffMetres && at.X < def.Hold[2] + RampThrowsOffMetres && at.Z > def.Hold[1] - 0.6f && at.Z < def.Hold[3] + 0.6f;
            if (aboard && !body.Absent)
            {
                if (!body.IsDown)
                {
                    Events.Add(new SimEvent(SimEventKind.FallScream, Guards.All[g].Figure, at));
                    KillFigure(Guards.All[g].Figure);
                }

                body.Absent = true;
            }
        }
    }

    private void RampRolls(RampDef def, in PlayerCommand acted, float stepSeconds)
    {
        float rolled = RampStage == RampStage.Rolling ? RampSeconds : def.RollsAt + RampSeconds;
        RampSpeed = MathF.Min(def.TopSpeed, RampSpeed + def.Quickens * stepSeconds);
        if (rolled >= def.LiftSeconds && _rampRise <= 0f)
        {
            Events.Add(new SimEvent(SimEventKind.PlaneMoved, -1, Player.Position, Detail: 2));
        }

        _rampRise = rolled >= def.LiftSeconds ? MathF.Min(def.ClimbSpeed, _rampRise + def.ClimbSpeed / 2.5f * stepSeconds) : 0f;
        Vector3 go = def.Heading * (RampSpeed * stepSeconds) + Vector3.UnitY * (_rampRise * stepSeconds);
        Player.Look(acted.LookYaw, acted.LookPitch);
        if (Player.Fly(Level, go, belowFloor: 1.5f))
        {
            RampOffset += go;
        }

        DrawHull(def);
        if (RampStage == RampStage.Rolling)
        {
            if (ClockLeft(def.Clock) > stepSeconds)
            {
                return;
            }

            // Out, and nobody is under it but those who sent it.
            _clockPhase![ClockIndex(def.Clock)] = ClockPhase.Stopped;
            SetRamp(RampStage.Landed);
            Events.Add(new SimEvent(SimEventKind.MissileLanded, -1, def.Lands, Vector3.Distance(def.Lands, Player.Position)));
            return;
        }

        if (!_waveCame && RampSeconds >= WaveDelay())
        {
            _waveCame = true;
            Events.Add(new SimEvent(SimEventKind.BlastWave, -1, Player.Position, WaveShakesSeconds));
        }

        if (RampSeconds >= def.EndSeconds)
        {
            SetRamp(RampStage.Over);
            if (!Mission.OnlyBoardingLeft)
            {
                Mission.EndFailed(Mission.FailedBecause ?? "SOMETHING WAS LEFT UNDONE");
            }
        }
    }

    /// <summary>The door to the front of the plane: open while the partner is by it, and shut behind them.</summary>
    private void SlideRampDoor(RampDef def, float stepSeconds)
    {
        if (_rampDoorLeaf.Length == 0 || def.Through.Length == 0)
        {
            return;
        }

        bool open = RampStage == RampStage.Running && PartnerFigure >= 0 && Figures.States[PartnerFigure] is { Absent: false } body && Vector3.Distance(body.Position, def.Through[0]) < RampDoorOpensMetres;
        float to = Math.Clamp(_rampDoorOpen + (open ? stepSeconds : -stepSeconds) / RampDoorSeconds, 0f, 1f);
        if (to != _rampDoorOpen)
        {
            _rampDoorOpen = to;
            DrawHull(def);
        }
    }

    private void DrawHull(RampDef def)
    {
        Vector3 shift = RampOffset - Vector3.UnitY * def.BuiltAbove;
        foreach (int prop in _rampHull!)
        {
            State.PropShift[prop] = shift;
        }

        foreach (int leaf in _rampDoorLeaf)
        {
            State.PropShift[leaf] = shift + def.DoorSlides * _rampDoorOpen;
        }
    }
}
