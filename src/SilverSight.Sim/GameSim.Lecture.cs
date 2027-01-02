using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Input;
using SilverSight.Sim.Missions;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// What COMMAND's vents need (R69): a lecture to listen to and break in on, no hands for a gun on the way, and alarms cut for good.
public sealed partial class GameSim
{
    /// <summary>How long alarms that have been cut stay so: longer than anybody plays.</summary>
    private const float CutForGoodSeconds = 1e7f;

    private int _lecturer = -2;
    private bool _alarmsCut;
    private bool[]? _crawled;
    private bool _handsDown;
    private int _heldBeforeCrawl = -1;

    /// <summary>Which line of the lecture it is at, the breath after it included; −1 for none, or once it is over.</summary>
    public int LectureAt { get; private set; } = -1;

    /// <summary>Which line the player broke in on by coming into the room, or −1 if they have not, or it had been broken off before that.</summary>
    public int LectureCutAt { get; private set; } = -1;

    /// <summary>Whether it is over: interrupted, one way or another.</summary>
    public bool LectureOver { get; private set; }

    /// <summary>Whether the player broke in at the very moment for it (<see cref="LectureLine.Ironic"/>).</summary>
    public bool LectureCutIronically => LectureCutAt >= 0 && Level.Def.Mission!.Lecture!.Said[LectureCutAt].Ironic;

    private bool CutInOn(string words) => LectureCutAt >= 0 && Level.Def.Mission!.Lecture!.Said[LectureCutAt].Text == words;

    private void StepLecture()
    {
        if (LectureOver || Level.Def.Mission?.Lecture is not LectureDef def)
        {
            return;
        }

        _lecturer = _lecturer == -2 ? GuardNamed(def.Who) : _lecturer;
        float into = (float)(Seconds % def.LoopSeconds);
        int line = 0;
        while (line < def.Said.Length - 1 && into >= def.Said[line].Seconds)
        {
            into -= def.Said[line].Seconds;
            line++;
        }

        if (_lecturer < 0 || !StillLecturing(_lecturer))
        {
            (LectureOver, LectureAt) = (true, -1);
            return;
        }

        if (Player.Room >= 0 && Level.Rooms[Player.Room].Def.Id == def.Room)
        {
            (LectureOver, LectureCutAt, LectureAt) = (true, line, -1);
            return;
        }

        // From its first word or not at all: somebody who comes in reach half way through a line waits for the next. Nor is it heard over
        // the radio, which is telling the player something; he says it all the same, and the loop keeps its time.
        bool begins = line != LectureAt && Seconds >= _airClearAt && _radioWaiting is not { Count: > 0 };
        LectureAt = line;
        Vector3 mouth = Guards.EyeOf(_lecturer);
        if (begins && Vector3.DistanceSquared(mouth, Player.Eye) <= def.Metres * def.Metres)
        {
            Guards.Spoken.Add(new SpokenLine(_lecturer, def.Said[line].Text, mouth, Shout: true, Story: true));
        }
    }

    private bool StillLecturing(int guard)
    {
        GuardState state = Guards.All[guard];
        FigureState body = Guards.BodyOf(guard);
        return !body.IsDown && !body.Absent && !state.HasSpotted && state.Mind is GuardMind.Post or GuardMind.Patrol or GuardMind.Chat;
    }

    /// <summary>Cuts the alarms once what cuts them is done, and lets them ring again after what does not depend on that wire.</summary>
    private void StepAlarmsCut()
    {
        if (Level.Def.Mission?.AlarmsCut is not AlarmsCutDef def)
        {
            return;
        }

        bool cut = Mission.StateOf(def.After) == ObjectiveState.Done && !(def.Until is string until && Mission.StateOf(until) == ObjectiveState.Done);
        if (cut == _alarmsCut)
        {
            return;
        }

        _alarmsCut = cut;
        if (cut)
        {
            Guards.JamAlarms(CutForGoodSeconds, Events);
        }
        else
        {
            Guards.EndJam();
        }
    }

    /// <summary>Whether the player is on hands and knees in a passage that leaves no hand for a gun.</summary>
    public bool Crawling => Player.Room >= 0 && _crawled is not null && _crawled[Player.Room];

    private PlayerCommand HandsOnTheFloor(in PlayerCommand acted)
    {
        const CommandButtons Never = CommandButtons.Fire | CommandButtons.Aim | CommandButtons.Reload | CommandButtons.Melee | CommandButtons.Holster | CommandButtons.NextWeapon | CommandButtons.PreviousWeapon | CommandButtons.Gadget;
        if (Level.Def.Mission?.Crawl is not CrawlDef def)
        {
            return acted;
        }

        if (_crawled is null)
        {
            _crawled = new bool[Level.Rooms.Count];
            for (int i = 0; i < _crawled.Length; i++)
            {
                _crawled[i] = Array.IndexOf(def.Rooms, Level.Rooms[i].Def.Id) >= 0;
            }
        }

        if (!Crawling)
        {
            if (!_handsDown)
            {
                return acted;
            }

            // On their feet again: what they had is in hand, unless they ask for something else in the same step.
            _handsDown = false;
            return _heldBeforeCrawl < 0 || acted.SelectWeapon != 0 ? acted : acted with { SelectWeapon = _heldBeforeCrawl + 1 };
        }

        if (!_handsDown)
        {
            _handsDown = true;
            _heldBeforeCrawl = Weapons.Phase == WeaponPhase.Holstered ? -1 : Weapons.CurrentIndex;
            Weapons.PutAway();
        }

        // Down whether the key is held or not: there is nowhere up there to be.
        return acted with { Buttons = (acted.Buttons & ~Never) | CommandButtons.Crouch, SelectWeapon = 0 };
    }
}
