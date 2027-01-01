using System.Numerics;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

/// <summary>Where the jet has got to (<see cref="JetDef"/>).</summary>
public enum JetStage
{
    /// <summary>Standing on the deck with nobody in it.</summary>
    Parked,
    /// <summary>The player is climbing in.</summary>
    Mounting,
    /// <summary>They are in, and the engines are off.</summary>
    Seated,
    /// <summary>The engines are coming up.</summary>
    Starting,
    /// <summary>The throttle is theirs.</summary>
    Rolling,
    /// <summary>Off the deck, and away.</summary>
    Airborne,
    /// <summary>Off the end of the deck, and not flying.</summary>
    Falling,
    /// <summary>In the sea.</summary>
    Ditched,
    /// <summary>Well away: the mission's <see cref="ObjectiveKind.Board"/> is done.</summary>
    Over,
}

// Flying a jet off a flight deck from the player's own eyes (JetDef; CARRIER, R66). The player is carried where it goes, out past the
// last of the level's rooms, and looks about from the seat.
public sealed partial class GameSim
{
    /// <summary>The pilot's eyes, from the point on the deck under the jet's middle: X to its right, Y up, −Z to its nose. The model is built round it.</summary>
    public static readonly Vector3 JetEye = new(-0.52f, 2.74f, -3.9f);

    /// <summary>How far the pilot can look to either side, down and up, in radians. First guesses.</summary>
    private const float JetLooksAside = 1.25f, JetLooksDown = 0.75f, JetLooksUp = 0.6f;

    /// <summary>Below this, in metres a second, pulling back is the brake and not the take-off. A first guess.</summary>
    public const float JetBrakesBelow = 20f;

    /// <summary>How far back a stick must be pulled to count. A first guess.</summary>
    private const float JetPullsAt = -0.5f;

    /// <summary>How far the nose turns as it goes across the deck, in radians, and how quickly it answers, per second. First guesses.</summary>
    private const float JetSteersRadians = 0.05f, JetAnswers = 4f;

    /// <summary>In the air: how steep it gets and what it eases to as it turns, so that there is a horizon to see it by, in radians, how fast it climbs and comes to, in metres a second and a second again, its most speed, and how fast it gains it. First guesses.</summary>
    private const float JetNoseUp = 0.2f, JetLevels = 0.03f, JetClimbs = 15f, JetClimbQuickens = 11f, JetAirSpeed = 95f, JetAirQuickens = 6f;

    /// <summary>When it begins to turn away, in seconds from leaving the deck, how far over it leans, in radians, and how fast it then turns, in radians a second. First guesses.</summary>
    private const float JetTurnsAfter = 2f, JetLeans = 0.38f, JetTurns = 0.09f;

    /// <summary>Going down: what pulls it, how far its nose drops, in radians, and how high over the water its middle is as it strikes, in metres. First guesses.</summary>
    private const float JetFalls = 9.8f, JetNoseDown = -0.5f, JetStrikesMetres = 0.5f;

    /// <summary>How quickly its nose follows where it is going, per second. A first guess.</summary>
    private const float JetNoseFollows = 1.8f;

    /// <summary>How quickly the stick goes where the hand takes it, per second. A first guess.</summary>
    private const float JetStickFollows = 9f;

    /// <summary>How long it is said that the pull was too soon, in seconds. A first guess.</summary>
    private const float JetSaysTooSoon = 1.1f;

    private int _jetHull = -2;
    private Vector3 _jetFoot, _jetEyeFrom;
    private CommandButtons _jetButtons;
    private float _jetLookYaw, _jetLookPitch, _jetAside, _jetSteer, _jetRise, _jetLock, _jetTooSoon, _jetPastEdge;
    private bool _jetPulled, _jetReady;

    /// <summary>Where it has got to.</summary>
    public JetStage JetStage { get; private set; }

    /// <summary>Seconds in that stage.</summary>
    public float JetSeconds { get; private set; }

    /// <summary>How fast it is going, in metres a second.</summary>
    public float JetSpeed { get; private set; }

    /// <summary>How far along the deck it has gone, in metres.</summary>
    public float JetAlong { get; private set; }

    /// <summary>How far the throttle is open, 0 to 1.</summary>
    public float JetThrottle { get; private set; }

    /// <summary>Where the pilot has the stick: X to the right and Y back, each −1 to 1.</summary>
    public Vector2 JetStick { get; private set; }

    /// <summary>What Use would do at it, or what there is to do in it; empty for nothing.</summary>
    public UsePrompt JetPrompt { get; private set; } = UsePrompt.None;

    /// <summary>True from the step the player climbs in.</summary>
    public bool InJet => JetStage != JetStage.Parked;

    /// <summary>The speed from which it will fly at this clearance, in metres a second; 0 where there is no jet.</summary>
    public float JetFliesAt => Level.Def.Mission?.Jet is JetDef def ? Of(def.FliesAt) : 0f;

    /// <summary>Metres of deck left in front of it; 0 past the edge.</summary>
    public float JetDeckLeft => Level.Def.Mission?.Jet is JetDef def ? MathF.Max(def.OpenGround ? 1f : 0f, def.RunMetres - JetAlong) : 0f;

    /// <summary>True while it is on the deck and pulling up would take it off.</summary>
    public bool JetWillFly => JetStage == JetStage.Rolling && FastEnough && _jetLock <= 0f;

    /// <summary>Once it has been fast enough it still is a little under that: the throttle is let go to pull back, and that alone must not spoil it.</summary>
    private bool FastEnough => JetSpeed >= JetFliesAt - (_jetReady ? JetSlack : 0f);

    /// <summary>How far under, in metres a second. A first guess.</summary>
    private const float JetSlack = 2f;

    /// <summary>True once it is away.</summary>
    public bool JetOver => JetStage == JetStage.Over;

    /// <summary>How far round, nose up and over its right wing up the jet is, in radians.</summary>
    public float JetYaw { get; private set; }

    /// <inheritdoc cref="JetYaw"/>
    public float JetPitch { get; private set; }

    /// <inheritdoc cref="JetYaw"/>
    public float JetRoll { get; private set; }

    /// <summary>The point on the deck under its middle, or as far below its middle as that is once it is in the air.</summary>
    public Vector3 JetFoot => _jetFoot;

    /// <summary>A place on the jet, given as <see cref="JetEye"/> is, in the world.</summary>
    public Vector3 JetPoint(Vector3 local) => _jetFoot + Vector3.Transform(local, Quaternion.CreateFromYawPitchRoll(JetYaw, JetPitch, JetRoll));

    private void SetJet(JetStage stage)
    {
        (JetStage, JetSeconds) = (stage, 0f);
        Events.Add(new SimEvent(SimEventKind.Jet, _jetHull, _jetFoot, JetSpeed, Detail: (int)stage));
    }

    /// <summary>One step of it, before anybody is in it and after. Returns true if it took the press of Use.</summary>
    /// <param name="command">What the player asks for, as it came: nothing else answers to it once they are in.</param>
    /// <param name="usePressed">Whether Use was pressed on foot, and nothing else has taken it.</param>
    private bool StepJet(in PlayerCommand command, bool usePressed, float stepSeconds)
    {
        JetPrompt = UsePrompt.None;
        if (Level.Def.Mission?.Jet is not JetDef def)
        {
            return false;
        }

        if (_jetHull == -2)
        {
            _jetHull = PropNamed(def.Hull);
            JetYaw = def.YawDegrees * MathF.PI / 180f;
            _jetFoot = _jetHull >= 0 ? JetStandsAt() : default;
        }

        if (_jetHull < 0)
        {
            return false;
        }

        if (JetStage == JetStage.Parked)
        {
            return StandBy(def, command.Buttons, usePressed);
        }

        bool pressed = (command.Buttons & ~_jetButtons & CommandButtons.Use) != 0;
        _jetButtons = command.Buttons;
        JetSeconds += stepSeconds;
        switch (JetStage)
        {
            case JetStage.Mounting:
                if (JetSeconds >= def.MountSeconds)
                {
                    SetJet(JetStage.Seated);
                }

                break;

            case JetStage.Seated:
                JetPrompt = new UsePrompt("START THE ENGINES", 0f, true);
                if (pressed)
                {
                    JetPrompt = UsePrompt.None;
                    SetJet(JetStage.Starting);
                }

                break;

            case JetStage.Starting:
                if (JetSeconds >= def.StartSeconds)
                {
                    SetJet(JetStage.Rolling);
                }

                break;

            case JetStage.Rolling:
                RollJet(def, command, stepSeconds);
                break;

            case JetStage.Airborne or JetStage.Over:
                FlyJet(def, stepSeconds);
                break;

            case JetStage.Falling:
                DropJet(stepSeconds);
                break;
        }

        SitInJet(def, command, stepSeconds);
        return false;
    }

    private Vector3 JetStandsAt()
    {
        PropDef box = Level.Props[_jetHull].Def;
        return new Vector3((box.Min.X + box.Max.X) / 2f, box.Min.Y, (box.Min.Z + box.Max.Z) / 2f);
    }

    private Vector3 JetForward => new(-MathF.Sin(JetYaw), 0f, -MathF.Cos(JetYaw));

    /// <summary>On the deck beside it: what Use would do, and getting in.</summary>
    private bool StandBy(JetDef def, CommandButtons buttons, bool usePressed)
    {
        if (PlayerDead || Boarded || State.PropGone[_jetHull])
        {
            return false;
        }

        Vector3 seat = JetPoint(JetEye);
        Vector2 to = new(seat.X - Player.Position.X, seat.Z - Player.Position.Z), facing = new(-MathF.Sin(Player.Yaw), -MathF.Cos(Player.Yaw));
        if (to.Length() > def.ReachMetres || MathF.Abs(_jetFoot.Y - Player.Position.Y) > 1.5f || Vector2.Dot(to, facing) < 0.3f * to.Length())
        {
            return false;
        }

        // Once something has failed there is nothing left to wait for: it flies, and the mission is over at the end of it. Standing beside it with no way to finish was worse.
        if (Mission.CanBeCompleted && !Mission.OnlyBoardingLeft)
        {
            JetPrompt = new UsePrompt("NOT YET", 0f, false);
            if (usePressed && Mission.NotYet() is string left)
            {
                Messages.Add(left);
            }

            return usePressed;
        }

        JetPrompt = new UsePrompt("CLIMB IN", 0f, true);
        if (!usePressed)
        {
            return false;
        }

        JetPrompt = UsePrompt.None;
        Boarded = true;
        _jetButtons = buttons;
        _jetEyeFrom = Player.Eye;
        _jetLookYaw = MathF.IEEERemainder(Player.Yaw - JetYaw, MathF.Tau);
        _jetLookPitch = Player.Pitch;
        Devices.LeaveScreen();
        Weapons.StartHolstered();
        SetJet(JetStage.Mounting);
        return true;
    }

    /// <summary>One step along the deck with the throttle in the player's hand.</summary>
    private void RollJet(JetDef def, in PlayerCommand command, float stepSeconds)
    {
        _jetLock = MathF.Max(0f, _jetLock - stepSeconds);
        _jetTooSoon = MathF.Max(0f, _jetTooSoon - stepSeconds);
        bool pulling = command.Move.Y < JetPullsAt || command.IsHeld(CommandButtons.Jump), pulled = pulling && !_jetPulled;
        _jetPulled = pulling;
        StickTo(new Vector2(_jetSteer, pulling ? 1f : 0f), stepSeconds);

        bool onDeck = def.OpenGround || JetAlong < def.RunMetres;
        JetThrottle = onDeck && _jetLock <= 0f ? Math.Clamp(command.Move.Y, 0f, 1f) : 0f;
        float gains = JetThrottle > 0f ? def.Accelerates * JetThrottle : pulling && JetSpeed < JetBrakesBelow ? -def.Brakes : -def.Coasts;
        gains *= gains > 0f && JetAlong >= def.RunMetres ? def.RoughGains : 1f;
        JetSpeed = onDeck ? Math.Clamp(JetSpeed + gains * stepSeconds, 0f, def.TopSpeed) : JetSpeed;

        // Across the deck only as fast as it is going along it, and never over the side.
        _jetSteer += (Math.Clamp(command.Move.X, -1f, 1f) - _jetSteer) * MathF.Min(1f, JetAnswers * stepSeconds);
        float share = MathF.Min(1f, JetSpeed / JetBrakesBelow), aside = Math.Clamp(_jetAside + _jetSteer * def.AsideSpeed * share * stepSeconds, -def.SteersMetres, def.SteersMetres);
        float across = aside - _jetAside;
        _jetAside = aside;
        float heading = def.YawDegrees * MathF.PI / 180f;
        Vector3 forward = new(-MathF.Sin(heading), 0f, -MathF.Cos(heading)), right = new(-forward.Z, 0f, forward.X);
        JetAlong += JetSpeed * stepSeconds;
        JetYaw = heading - (across != 0f ? _jetSteer * JetSteersRadians * share : 0f);
        _jetFoot += forward * (JetSpeed * stepSeconds) + right * across;

        MeetWhatIsInTheWay(def, forward, right);
        if (JetStage != JetStage.Rolling)
        {
            return;
        }

        bool fast = FastEnough;
        if (fast && !_jetReady)
        {
            Events.Add(new SimEvent(SimEventKind.JetReady, _jetHull, _jetFoot, JetSpeed));
        }

        _jetReady = fast;
        if (JetAlong >= def.RunMetres && !def.OpenGround)
        {
            // Over the edge. Fast enough, it hangs there for a moment, and that is the last chance there is.
            _jetPastEdge += stepSeconds;
            _jetRise -= JetFalls * stepSeconds;
            _jetFoot.Y += _jetRise * stepSeconds;
            if (fast && pulling)
            {
                SetJet(JetStage.Airborne);
            }
            else if (!fast || _jetPastEdge > Of(def.EdgeGraceSeconds))
            {
                JetThrottle = 0f;
                SetJet(JetStage.Falling);
            }
        }
        else if (pulled && fast && _jetLock <= 0f)
        {
            SetJet(JetStage.Airborne);
        }
        else if (pulled && !fast && JetSpeed >= JetBrakesBelow)
        {
            // The nose comes up, and drops back. It costs a little, and nobody is lost by doing it once.
            JetSpeed *= def.TooSoonKeeps;
            _jetLock = def.TooSoonSeconds;
            _jetTooSoon = JetSaysTooSoon;
            Events.Add(new SimEvent(SimEventKind.JetTooSoon, _jetHull, _jetFoot, JetSpeed));
        }

        // Up by a hair while it is trying to fly, and back.
        NoseTo(_jetLock > def.TooSoonSeconds / 2f ? JetNoseUp / 3f : 0f, stepSeconds * 3f);
        JetPrompt = JetStage != JetStage.Rolling ? UsePrompt.None
            : _jetTooSoon > 0f ? new UsePrompt("TOO SOON", 0f, false)
            : JetWillFly ? new UsePrompt("PULL BACK", 0f, true)
            : JetSpeed < 1f ? new UsePrompt("PUSH FORWARD", 0f, true) : UsePrompt.None;
    }

    private void StickTo(Vector2 to, float stepSeconds) => JetStick += (to - JetStick) * MathF.Min(1f, JetStickFollows * stepSeconds);

    private void NoseTo(float pitch, float stepSeconds) => JetPitch += (pitch - JetPitch) * MathF.Min(1f, JetNoseFollows * stepSeconds);

    /// <summary>One step of climbing away, which it goes on doing once it is over.</summary>
    private void FlyJet(JetDef def, float stepSeconds)
    {
        JetThrottle = 1f;
        JetSpeed = MathF.Min(JetAirSpeed, JetSpeed + JetAirQuickens * stepSeconds);
        _jetRise = MathF.Min(JetClimbs, _jetRise + JetClimbQuickens * stepSeconds);
        float turning = JetStage == JetStage.Over ? 1f : Smooth(Math.Clamp((JetSeconds - JetTurnsAfter) / 2f, 0f, 1f));
        StickTo(new Vector2(turning * 0.5f, 0.7f * (1f - turning)), stepSeconds);
        NoseTo(JetNoseUp + (JetLevels - JetNoseUp) * turning, stepSeconds);
        JetRoll = -JetLeans * turning;
        JetYaw -= JetTurns * turning * stepSeconds;
        _jetFoot += JetForward * (JetSpeed * stepSeconds) + Vector3.UnitY * (_jetRise * stepSeconds);
        if (JetStage == JetStage.Airborne && JetSeconds >= def.AwaySeconds)
        {
            SetJet(JetStage.Over);
            if (!Mission.OnlyBoardingLeft)
            {
                Mission.EndFailed(Mission.FailedBecause ?? "SOMETHING WAS LEFT UNDONE");
            }
        }
    }

    /// <summary>One step of going down, to the water.</summary>
    private void DropJet(float stepSeconds)
    {
        _jetRise -= JetFalls * stepSeconds;
        NoseTo(JetNoseDown, stepSeconds);
        _jetFoot += JetForward * (JetSpeed * stepSeconds) + Vector3.UnitY * (_jetRise * stepSeconds);
        float water = Level.Def.Sky.SeaLevel + JetStrikesMetres;
        if (_jetFoot.Y > water)
        {
            return;
        }

        _jetFoot.Y = water;
        Events.Add(new SimEvent(SimEventKind.WentIn, -1, JetPoint(JetEye), -_jetRise));
        JetSpeed = _jetRise = 0f;
        SetJet(JetStage.Ditched);
        KillPlayer(string.Empty, JetForward, DeathCauses.MissedTakeoff);
    }

    /// <summary>The box that stands for it, and the player, go where it is; and the player looks about.</summary>
    private void SitInJet(JetDef def, in PlayerCommand command, float stepSeconds)
    {
        State.PropShift[_jetHull] = _jetFoot - JetStandsAt();
        Vector3 eye = JetPoint(JetEye);
        if (JetStage == JetStage.Mounting)
        {
            // Up and over the side: the height first, then across.
            float on = Math.Clamp(JetSeconds / def.MountSeconds, 0f, 1f), up = Smooth(MathF.Min(1f, on * 1.6f)), over = Smooth(MathF.Max(0f, (on - 0.3f) / 0.7f));
            eye = new Vector3(_jetEyeFrom.X + (eye.X - _jetEyeFrom.X) * over, _jetEyeFrom.Y + (eye.Y + 0.25f * MathF.Sin(over * MathF.PI) - _jetEyeFrom.Y) * up, _jetEyeFrom.Z + (eye.Z - _jetEyeFrom.Z) * over);
            float ease = MathF.Min(1f, 3.5f * stepSeconds);
            _jetLookYaw -= _jetLookYaw * ease;
            _jetLookPitch -= _jetLookPitch * ease;
        }
        else if (JetStage != JetStage.Ditched)
        {
            _jetLookYaw = Math.Clamp(_jetLookYaw + command.LookYaw, -JetLooksAside, JetLooksAside);
            _jetLookPitch = Math.Clamp(_jetLookPitch + command.LookPitch, -JetLooksDown, JetLooksUp);
        }

        Player.Ride(Level, eye - Player.Eye, StraightensSpeed * stepSeconds);

        // To the side, the jet's nose coming up is a lean, and its lean is the nose coming up.
        float ahead = MathF.Cos(_jetLookYaw), beside = MathF.Sin(_jetLookYaw);
        Player.TurnTowards(JetYaw + _jetLookYaw, _jetLookPitch + JetPitch * ahead - JetRoll * beside, MathF.Tau);
        PreviousViewRoll = ViewRoll;
        ViewRoll = -(JetRoll * ahead + JetPitch * beside);
    }
}
