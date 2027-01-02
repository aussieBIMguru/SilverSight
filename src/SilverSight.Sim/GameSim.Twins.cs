using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

/// <summary>Where the meeting with the twins has got to (<see cref="TwinsDef"/>).</summary>
public enum TwinsStage
{
    /// <summary>The player has not come in yet, or there are no twins.</summary>
    None,
    /// <summary>They are on the balcony, and have something to say.</summary>
    Greeting,
    /// <summary>Yin is on her way down.</summary>
    YinComes,
    /// <summary>The fight with Yin.</summary>
    YinFights,
    /// <summary>She kneels, and Yang has something to say about it.</summary>
    Between,
    /// <summary>Yang is on her way down; then it is dark, and there is a moment before she begins.</summary>
    YangComes,
    /// <summary>The fight with Yang, in the dark.</summary>
    YangFights,
    /// <summary>Both are beaten.</summary>
    Beaten,
    /// <summary>They are on their way back up.</summary>
    Climbing,
    /// <summary>They say goodbye.</summary>
    Farewell,
    /// <summary>They walk out.</summary>
    Leaving,
    /// <summary>They have gone: the objective of kind <see cref="ObjectiveKind.Duel"/> is done.</summary>
    Over,
}

// Two fights in one room, one after the other (TwinsDef; HOTEL, R70): who is down, what is said, and when it is dark. What the twins do
// while they fight is in Actors/Guards.Twins.cs and Guards.TwinCharge.cs.
public sealed partial class GameSim
{
    /// <summary>Seconds each takes to come down from the balcony, and how high over the rail it takes them, in metres. First guesses.</summary>
    public const float YinDropSeconds = 1.15f, YangDropSeconds = 0.8f, YinDropLift = 1.5f, YangDropLift = 0.4f;

    /// <summary>The least seconds a leap of the way back up takes, the fastest it goes in metres a second, its height over the straight line in metres, and how long after her sister Yang sets off.</summary>
    public const float ClimbSeconds = 0.6f, ClimbSpeed = 10f, ClimbLift = 0.9f, ClimbApartSeconds = 0.5f;

    private int _twinLine, _yinClimb, _yangClimb;
    private double _twinLineAt, _twinsWaitTo, _lightsOffAt = double.MaxValue;
    private bool _twinsSetUp, _yinPerformed, _yinHinted, _yangHinted;
    private bool[] _twinRooms = [];

    /// <summary>Where the meeting with the twins has got to.</summary>
    public TwinsStage Twins { get; private set; }

    /// <summary>True while one of them is fighting the player.</summary>
    public bool TwinsFight => Twins is TwinsStage.YinFights or TwinsStage.YangFights;

    /// <summary>True from the moment Yin is beaten: what follows is Yang's.</summary>
    public bool YangsTurn => Twins >= TwinsStage.Between;

    private void StepTwins()
    {
        if (Level.Def.Mission?.Twins is not TwinsDef def || Twins == TwinsStage.Over || PlayerDead)
        {
            return;
        }

        if (!_twinsSetUp && !SetUpTwins(def))
        {
            Twins = TwinsStage.Over;
            return;
        }

        TwinState yin = Guards.Twins[0], yang = Guards.Twins[1];
        switch (Twins)
        {
            case TwinsStage.None when Player.Room >= 0 && _twinRooms[Player.Room]:
                BeginTwinLines(TwinsStage.Greeting);
                break;

            case TwinsStage.Greeting when TwinLinesDone(def.Greeting):
                Guards.LeapTwin(yin, TwinPad(def.YinLands), flips: true, YinDropLift, YinDropSeconds, def.YinPerforms.Length > 0 ? TwinClips.LightLanding : TwinClips.HeroLanding, hard: false, Events);
                Twins = TwinsStage.YinComes;
                break;

            case TwinsStage.YinComes when yin.Act == TwinAct.Watching && !_yinPerformed && def.YinPerforms.Length > 0:
                // Whoever stands in the way of it doesn't get to see it.
                _yinPerformed = true;
                Guards.TumbleTwin(yin, TwinPad(def.YinPerforms), TwinClips.HeroLanding);
                break;

            case TwinsStage.YinComes when yin.Act == TwinAct.Watching && def.YinYields:
                yin.Beaten = true;
                BeginTwinLines(TwinsStage.Between);
                break;

            case TwinsStage.YinComes when yin.Act == TwinAct.Watching:
                Guards.StartTwin(yin);
                Twins = TwinsStage.YinFights;
                break;

            case TwinsStage.YinFights:
                HintAtCharge(yin, def.YinHint, ref _yinHinted);
                if (yin.Beaten)
                {
                    BeginTwinLines(TwinsStage.Between);
                }

                break;

            case TwinsStage.Between when TwinLinesDone(def.Between):
                Guards.LeapTwin(yang, TwinPad(def.YangLands), flips: false, YangDropLift, YangDropSeconds, TwinClips.HeavyLanding, hard: true, Events);
                Guards.WithdrawTwin(yin, TwinPad(def.YinRests));
                Twins = TwinsStage.YangComes;
                _twinsWaitTo = 0.0;
                break;

            case TwinsStage.YangComes when yang.Act == TwinAct.Watching:
                if (_twinsWaitTo == 0.0)
                {
                    // Down, up, and then the dark; and time for eyes to get used to it.
                    _twinsWaitTo = Seconds + def.BreatherSeconds + Guards.Tuning.ReactionSeconds * def.BreatherPerReaction;
                    SetPower(def.Cut, on: false);
                    SayOverRadio(def.DarkRadio);
                }
                else if (Seconds >= _twinsWaitTo)
                {
                    Guards.StartTwin(yang);
                    Twins = TwinsStage.YangFights;
                }

                break;

            case TwinsStage.YangFights:
                StepYangsLights(def, yang);
                if (yang.Beaten)
                {
                    SetPower(def.Cut, on: true);
                    BeginTwinLines(TwinsStage.Beaten);
                }

                break;

            case TwinsStage.Beaten when TwinLinesDone(def.Beaten):
                _twinsWaitTo = Seconds + ClimbApartSeconds;
                Twins = TwinsStage.Climbing;
                break;

            case TwinsStage.Climbing:
                bool up = ClimbBack(yin, def.YinClimbs, ref _yinClimb);
                up &= Seconds >= _twinsWaitTo && ClimbBack(yang, def.YangClimbs, ref _yangClimb);
                if (up)
                {
                    BeginTwinLines(TwinsStage.Farewell);
                }

                break;

            case TwinsStage.Farewell when TwinLinesDone(def.Farewell):
                Guards.DismissTwin(yin, TwinPad(def.LeavesBy));
                Guards.DismissTwin(yang, TwinPad(def.LeavesBy));
                Twins = TwinsStage.Leaving;
                break;

            case TwinsStage.Leaving when yin.Act == TwinAct.Gone && yang.Act == TwinAct.Gone:
                Twins = TwinsStage.Over;
                break;
        }
    }

    private bool SetUpTwins(TwinsDef def)
    {
        _twinsSetUp = true;
        int yin = -1, yang = -1;
        for (int i = 0; i < Guards.All.Count; i++)
        {
            yin = Guards.All[i].Id == def.Yin ? i : yin;
            yang = Guards.All[i].Id == def.Yang ? i : yang;
        }

        if (yin < 0 || yang < 0)
        {
            return false;
        }

        _twinRooms = new bool[Level.Rooms.Count];
        foreach (string id in def.Rooms)
        {
            if (Level.RoomIndex(id) is >= 0 and int room)
            {
                _twinRooms[room] = true;
            }
        }

        Guards.PlaceTwins(def, yin, yang, [.. def.Spots.Select(Level.FindPad).OfType<PadDef>().Select(pad => pad.Position)]);
        return true;
    }

    /// <summary>The place of a pad; where the player is if there is none, which the level's own check would have said.</summary>
    private Vector3 TwinPad(string id) => Level.FindPad(id)?.Position ?? Player.Position;

    private void BeginTwinLines(TwinsStage stage)
    {
        Twins = stage;
        _twinLine = 0;
        _twinLineAt = Seconds + TwinLeadSeconds;
    }

    /// <summary>The breath before the first of their lines, and after the last, in seconds.</summary>
    private const float TwinLeadSeconds = 0.5f;

    /// <summary>Says the next line once the last has been said. True once they all have been.</summary>
    private bool TwinLinesDone(TwinLine[] lines)
    {
        if (Seconds < _twinLineAt)
        {
            return false;
        }

        if (_twinLine >= lines.Length)
        {
            return true;
        }

        TwinLine line = lines[_twinLine++];
        int guard = Guards.Twins[line.Yang ? 1 : 0].Guard;
        Guards.Spoken.Add(new SpokenLine(guard, line.Text, Guards.EyeOf(guard), Shout: false, Story: true));

        // A line that trails off is picked up at once by the other; after any other there is a breath.
        bool broken = line.Text.EndsWith("...", StringComparison.Ordinal);
        _twinLineAt = Seconds + (line.Seconds > 0f ? line.Seconds : AirSeconds(line.Text.Length)) + (broken ? TwinPickUpSeconds : TwinBreathSeconds);
        return false;
    }

    /// <summary>Seconds between one sister leaving off in the middle of a sentence and the other finishing it, and between one sentence and the next. First guesses.</summary>
    public const float TwinPickUpSeconds = 0.02f, TwinBreathSeconds = 0.35f;

    private bool ClimbBack(TwinState twin, string[] pads, ref int next)
    {
        if (twin.Act is not (TwinAct.Watching or TwinAct.Kneeling))
        {
            return false;
        }

        if (next >= pads.Length)
        {
            return true;
        }

        // The first is from wherever she was beaten, which may be the far end of the room: over the floor, and not through the air.
        Vector3 to = TwinPad(pads[next]);
        if (next == 0)
        {
            next++;
            Guards.CrossTwin(twin, to);
            return false;
        }

        float seconds = MathF.Max(ClimbSeconds, Vector3.Distance(Guards.EyeOf(twin.Guard), to) / ClimbSpeed);
        Guards.LeapTwin(twin, to, flips: !twin.IsYang || next == pads.Length - 1, ClimbLift, seconds, TwinClips.LightLanding, hard: false, Events);
        next++;
        return false;
    }

    /// <summary>Whoever has the lights throws them on as Yang draws herself up, and has them off again once she has gone by.</summary>
    private void StepYangsLights(TwinsDef def, TwinState yang)
    {
        bool comes = yang.Act is TwinAct.Warning or TwinAct.Charging;
        if (comes)
        {
            _lightsOffAt = Seconds + def.LightsAfterSeconds;
            if (SetPower(def.Cut, on: true) && !_yangHinted)
            {
                SayOverRadio(def.LightsRadio);
            }
        }
        else if (Seconds >= _lightsOffAt)
        {
            _lightsOffAt = double.MaxValue;
            SetPower(def.Cut, on: false);
        }

        HintAtCharge(yang, def.YangHint, ref _yangHinted);
    }

    private void HintAtCharge(TwinState twin, string hint, ref bool given)
    {
        if (given || twin.Charges == 0)
        {
            return;
        }

        given = true;
        if (hint.Length > 0)
        {
            Messages.Add(hint);
        }
    }
}
