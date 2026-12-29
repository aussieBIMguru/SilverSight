using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Taken, and made an offer (TakenDef.Cast, OfferDef; RETREAT, R53): men step out with guns up, one of them talks, somebody else
// talks in the player's ear, and a hand is held out that has to be shaken. The rest of being taken is in GameSim.Cabin.cs.
public sealed partial class GameSim
{
    /// <summary>How fast the cast walk to their marks, in metres a second, and how near counts as there. First guesses.</summary>
    private const float CastWalkSpeed = 1.5f, CastThereMetres = 0.04f;

    /// <summary>Seconds the player's arm takes to come up, and to go down again after. A first guess.</summary>
    private const float ArmSeconds = 0.45f;

    /// <summary>Where a line spoken by one of the cast comes from: this far above their feet.</summary>
    private const float CastMouth = 1.6f;

    /// <summary>How fast one of the cast turns to keep facing the player, in radians a second; seconds to go from standing to walking, and back; and how far behind the player's shoulder a voice that is never seen is. First guesses.</summary>
    private const float CastTurnSpeed = 5f, CastStepOffBlend = 0.2f, CastStopBlend = 0.25f, UnseenVoiceMetres = 1.2f;

    private int[]? _castFigures;
    private bool[]? _castThere;
    private int[]? _armProps;
    private float _armUp, _askedFor;
    private int _offerLine;
    private bool _waitingSaid, _useDown, _useLetGo;

    /// <summary>True while a hand is being held out to the player and has not been shaken yet.</summary>
    public bool HandOffered { get; private set; }

    /// <summary>True once it has been shaken.</summary>
    public bool HandShaken { get; private set; }

    /// <summary>Seconds since it was shaken.</summary>
    public float ShakenSeconds { get; private set; }

    /// <summary>What Use would do about a hand held out, and how far through it is.</summary>
    public UsePrompt OfferPrompt { get; private set; } = UsePrompt.None;

    /// <summary>How far through the shake the player is, 0 to 1.</summary>
    private float _shake;

    /// <summary>Notes whether Use is held, before anything takes the player's commands away from them.</summary>
    private void NoteUse(in PlayerCommand command) => _useDown = command.IsHeld(CommandButtons.Use);

    /// <summary>Whether a figure is one of those who step out at the end, and so is nobody's to see or shoot before it.</summary>
    private void HideCast(TakenDef def)
    {
        _castFigures = new int[def.Cast.Length];
        _castThere = new bool[def.Cast.Length];
        for (int i = 0; i < def.Cast.Length; i++)
        {
            _castFigures[i] = FigureIndex(def.Cast[i].Who);
            if (_castFigures[i] >= 0)
            {
                Figures.States[_castFigures[i]].Absent = true;
            }
        }

        _armProps = def.Offer is { Arm.Length: > 0 } offer ? PropsNamed(offer.Arm) : [];
        foreach (int prop in _armProps)
        {
            State.PropGone[prop] = true;
        }
    }

    /// <summary>The moment it begins: the cast are there, with their guns up, and nobody else is left on their feet.</summary>
    private void BringOnCast(TakenDef def)
    {
        if (_castFigures is null || def.Cast.Length == 0)
        {
            return;
        }

        for (int g = 0; g < Guards.All.Count; g++)
        {
            GuardState guard = Guards.All[g];
            FigureState body = Figures.States[guard.Figure];
            if (!body.IsDown && !body.Absent)
            {
                Guards.CarryAway(g);
                body.Absent = true;
            }
        }

        // Whatever was in the air as the player came in lands on nobody, and a pin already pulled is put back: what is in the
        // hand is put away now, or it would be let go of when the controls go.
        _thrown.Clear();
        if (Weapons.Phase == Sim.Weapons.WeaponPhase.Cooking)
        {
            Weapons.StartHolstered();
        }

        Devices.LeaveScreen();
        for (int i = 0; i < _castFigures.Length; i++)
        {
            if (_castFigures[i] is >= 0 and int figure)
            {
                Figures.States[figure].Absent = false;
                Figures.SetGun(figure, def.Cast[i].Gun);
                Figures.SetArms(figure, def.Cast[i].Gun is null ? null : GuardClips.AimArms);
                Figures.Play(figure, Poses.Find("idle"), 0f);
            }
        }
    }

    private void StepCast(TakenDef def, float stepSeconds)
    {
        for (int i = 0; _castFigures is not null && i < _castFigures.Length; i++)
        {
            TakenCast one = def.Cast[i];
            if (_castFigures[i] < 0 || TakenSeconds < one.At)
            {
                continue;
            }

            int figure = _castFigures[i];
            FigureState body = Figures.States[figure];
            Vector2 at = new(body.Position.X, body.Position.Z), to = one.Mark - at;
            float left = to.Length(), yaw = YawTo(body.Position, Player.Position);
            if (!_castThere![i] && left > CastThereMetres)
            {
                // A gun stays on the player all the way; anybody else looks where they are going.
                Vector2 next = at + to / left * MathF.Min(left, CastWalkSpeed * stepSeconds);
                Figures.Play(figure, GuardClips.Walk.Clip, CastStepOffBlend, restart: false);
                Figures.SetClipRate(figure, CastWalkSpeed / GuardClips.Walk.StrideMetres * GuardClips.Walk.Clip.Length);
                yaw = one.Gun is null ? MathF.Atan2(-to.X, -to.Y) : yaw;
                Figures.Place(figure, new Vector3(next.X, body.Position.Y, next.Y), yaw, Level.FindRoom(new Vector3(next.X, body.Position.Y + 0.5f, next.Y), body.Room));
                continue;
            }

            if (!_castThere[i])
            {
                _castThere[i] = true;
                Figures.Play(figure, Poses.Find("idle"), CastStopBlend);
            }

            float turn = MathF.IEEERemainder(yaw - body.Yaw, MathF.Tau), most = CastTurnSpeed * stepSeconds;
            Figures.Place(figure, body.Position, body.Yaw + Math.Clamp(turn, -most, most), body.Room);
        }
    }

    private static float YawTo(Vector3 from, Vector3 to) => MathF.Atan2(-(to.X - from.X), -(to.Z - from.Z));

    /// <summary>Says a line: out of the mouth of whoever says it, or in the player's ear; or only shows it.</summary>
    private void SayTaken(TakenDef def, TakenLine line)
    {
        if (line.Seen)
        {
            Messages.Add(line.Text);
            return;
        }

        if (line.InEar)
        {
            SayOnTheAir(line.Text);
            return;
        }

        int figure = line.Who is null ? _takenSpeaker : FigureIndex(line.Who);

        // A voice that is never seen comes from just behind the player's shoulder, wherever they are looking.
        bool seen = figure >= 0 && !Figures.States[figure].Absent;
        Vector3 from = seen ? Figures.States[figure].Position + Vector3.UnitY * CastMouth : Player.Eye - Player.Forward with { Y = 0f } * UnseenVoiceMetres;
        Guards.Spoken.Add(new SpokenLine(People.SpeakerOf(figure), line.Text, from, Shout: false, Story: true));
    }

    /// <summary>One step of the hand. Returns true once it is all over.</summary>
    private bool StepOffer(TakenDef taken, OfferDef def, float stepSeconds)
    {
        OfferPrompt = UsePrompt.None;
        if (TakenSeconds < def.AskAt)
        {
            return false;
        }

        if (!HandShaken)
        {
            if (!HandOffered)
            {
                HandOffered = true;
                if (FigureIndex(def.Who) is >= 0 and int hand)
                {
                    Figures.Play(hand, StoryClips.OfferHand, 0.4f);
                }
            }

            // A key already down as the hand comes out is not an answer to it.
            _useLetGo |= !_useDown;
            _askedFor += stepSeconds;
            _shake = _useDown && _useLetGo ? MathF.Min(1f, _shake + stepSeconds / def.HoldSeconds) : MathF.Max(0f, _shake - stepSeconds / def.HoldSeconds);
            if (!_waitingSaid && _askedFor >= def.WaitingSeconds && def.Waiting.Length > 0)
            {
                _waitingSaid = true;
                SayTaken(taken, new TakenLine(0f, def.Waiting) { Who = def.Who });
            }

            MoveArm(def, _shake > 0f, stepSeconds);
            OfferPrompt = new UsePrompt(def.Prompt, _shake, true);
            if (_shake < 1f)
            {
                return false;
            }

            (HandShaken, HandOffered) = (true, false);
            OfferPrompt = UsePrompt.None;
            Events.Add(new SimEvent(SimEventKind.HandShaken, FigureIndex(def.Who), Player.Eye));
        }

        ShakenSeconds += stepSeconds;
        bool holding = ShakenSeconds < ShakeHeldSeconds;
        MoveArm(def, holding, stepSeconds);
        if (!holding && !_handBack && FigureIndex(def.Who) is >= 0 and int whose)
        {
            _handBack = true;
            Figures.Play(whose, Poses.Find("idle"), 0.4f);
        }

        while (_offerLine < def.Then.Length && ShakenSeconds >= def.Then[_offerLine].At)
        {
            SayTaken(taken, def.Then[_offerLine++]);
        }

        return ShakenSeconds >= def.EndSeconds;
    }

    /// <summary>Seconds the two hands stay together once it has been agreed: up, down, and up again. A first guess.</summary>
    private const float ShakeHeldSeconds = 1.1f;

    /// <summary>How far the hands go up and down as they are shaken, in metres, and how many times a second.</summary>
    private const float PumpMetres = 0.035f, PumpsPerSecond = 2.2f;

    private bool _handBack;

    private void MoveArm(OfferDef def, bool up, float stepSeconds)
    {
        _armUp = Math.Clamp(_armUp + (up ? stepSeconds : -stepSeconds) / ArmSeconds, 0f, 1f);
        float eased = _armUp * _armUp * (3f - 2f * _armUp);
        Vector3 pump = HandShaken ? Vector3.UnitY * (PumpMetres * MathF.Sin(ShakenSeconds * PumpsPerSecond * MathF.Tau) * eased) : Vector3.Zero;
        foreach (int prop in _armProps ?? [])
        {
            State.PropGone[prop] = _armUp <= 0f;
            State.PropShift[prop] = def.ArmFrom * (1f - eased) + pump;
        }
    }
}
