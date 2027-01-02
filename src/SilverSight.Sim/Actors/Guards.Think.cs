using System.Numerics;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

// Decisions, the calm half: posts, patrols, habits and chat, and the switch that sends each state to its
// handler. What a guard does once something is wrong is in Guards.Alert.cs.
public sealed partial class Guards
{
    /// <summary>How far from his pad he can be and still count as at it, in metres.</summary>
    private const float AtPadMetres = 0.6f;

    private PadDef[][] _routes = [];
    private int[] _chatPartners = [];
    private Vector3[] _alarmStands = [];
    private int[] _alarmButtons = [];
    private int _lastChat = -1;
    private readonly Dictionary<string[], int> _lineTurns = [];

    /// <summary>True while the alarm is ringing.</summary>
    public bool AlarmOn { get; private set; }

    /// <summary>Looks up routes, chat partners and where to stand at each alarm button, once.</summary>
    private void SetUpThinking()
    {
        _routes = new PadDef[_guards.Length][];
        _chatPartners = new int[_guards.Length];
        for (int i = 0; i < _guards.Length; i++)
        {
            List<PadDef> pads = [];
            foreach (string id in _guards[i].Def.Route ?? [])
            {
                if (_level.FindPad(id) is PadDef pad)
                {
                    pads.Add(pad);
                }
            }

            _routes[i] = [.. pads];
            _chatPartners[i] = Array.FindIndex(_guards, other => other.Id == _guards[i].Def.ChatsWith);
        }

        // A guard can't stand in the wall a button is on: find the spot in front of it.
        List<int> buttons = [];
        List<Vector3> stands = [];
        for (int i = 0; i < _level.Def.Buttons.Count; i++)
        {
            ButtonDef button = _level.Def.Buttons[i];
            int room = _level.RoomIndex(button.Room);
            if (button.Action != ButtonAction.Alarm || room < 0)
            {
                continue;
            }

            Vector2 at = new(button.Position.X, button.Position.Z);
            foreach (Vector2 offset in new[] { new Vector2(0.6f, 0f), new Vector2(-0.6f, 0f), new Vector2(0f, 0.6f), new Vector2(0f, -0.6f) })
            {
                if (_level.Rooms[room].ContainsPlan(at + offset, -(Figures.BodyRadius + 0.05f)))
                {
                    buttons.Add(i);
                    stands.Add(new Vector3(at.X + offset.X, _level.Rooms[room].FloorAt(at + offset), at.Y + offset.Y));
                    break;
                }
            }
        }

        _alarmButtons = [.. buttons];
        _alarmStands = [.. stands];
        _buttonBroken = new bool[_alarmButtons.Length];
        _buttonHits = new int[_alarmButtons.Length];
    }

    /// <summary>Changes what a guard is doing, starts the clock on it, and drops whatever habit he was in.</summary>
    private void SetMind(int index, GuardMind mind)
    {
        GuardState guard = _guards[index];
        if (guard.Mind == mind)
        {
            return;
        }

        // Whatever he goes on to, he is no longer taking his turn to fire.
        if (guard.Mind == GuardMind.Spotted)
        {
            StopFiring(guard);

            // Nor is he behind anything: should he fight again it is from where he then is.
            if (index < _covers.Length)
            {
                _covers[index] = default;
            }
        }

        guard.Mind = mind;
        guard.MindSeconds = 0f;
        guard.InHabit = false;

        // A man on one knee from a leg wound stays there whatever he decides.
        if (guard.KneeLeft <= 0f)
        {
            guard.Stance = null;
        }

        CarryGunFor(index);
    }

    /// <summary>How he holds his gun for what he is doing: at his side, ready, half raised, aimed, or not at all.</summary>
    private void CarryGunFor(int index)
    {
        GuardState guard = _guards[index];
        Pose? arms = guard.Mind switch
        {
            GuardMind.HandsUp => GuardClips.HandsUpArms,
            _ when !guard.Armed => null,
            _ when guard.Drop == DropStage.Hanging => BreachClips.RopeAimArms,
            GuardMind.Spotted or GuardMind.Cover => GuardClips.AimArms,
            GuardMind.Investigate or GuardMind.Search => GuardClips.HalfRaisedArms,
            GuardMind.CheckBody or GuardMind.RunForAlarm or GuardMind.FetchGun => null,
            _ => guard.Alert || guard.Wary ? GuardClips.ReadyArms : null,
        };
        _figures.SetArms(guard.Figure, arms);
    }

    /// <summary>A guard says something: text for the screen and a voice for the speaker.</summary>
    private void Say(int index, string text, bool shout)
    {
        GuardState guard = _guards[index];
        if (guard.Def.Watcher)
        {
            return;
        }

        guard.LastLine = text;
        Spoken.Add(new SpokenLine(index, text, EyeOf(index), shout));
    }

    /// <summary>
    /// One of a few lines for the same moment, taken in turn so that none is heard twice until all have been. Each level begins at a place
    /// of its own, or the first man to see you would say the same thing in every one. No random number is drawn: it would change the fights.
    /// </summary>
    private string Pick(string[] lines)
    {
        if (!_lineTurns.TryGetValue(lines, out int turn))
        {
            foreach (char letter in _level.Def.Id)
            {
                turn = (turn * 31 + letter) & 0xFFFF;
            }
        }

        _lineTurns[lines] = turn + 1;
        return lines[turn % lines.Length];
    }

    /// <summary>One guard's decisions for this step. Each state says what he does and how he leaves it.</summary>
    private void Think(int index, in PlayerSeen player, float stepSeconds, double seconds, List<SimEvent> events)
    {
        GuardState guard = _guards[index];
        guard.ChatAgainIn -= stepSeconds;
        guard.ReplanIn -= stepSeconds;

        // A dummy only walks his route.
        if (guard.Senseless)
        {
            ThinkCalm(index, stepSeconds);
            return;
        }

        if (KeepsOutOfIt(index))
        {
            return;
        }

        // What overrides whatever he was doing, most pressing first.
        if (guard.Mind != GuardMind.HandsUp)
        {
            if (TryHoldUp(index, player, stepSeconds, events) || LosesHeart(index, events))
            {
                return;
            }

            bool busy = guard.Mind is GuardMind.Spotted or GuardMind.FetchGun or GuardMind.RunForAlarm;
            if (!guard.Armed && guard.DroppedGun >= 0 && guard.Mind is not (GuardMind.FetchGun or GuardMind.RunForAlarm))
            {
                DecideAboutGun(index, player);
            }
            else if (guard.Notice >= 1f && !busy && (guard.SeesPlayer || !guard.HasSpotted))
            {
                // Spotted for the first time, or caught sight of again by a man who was searching. One who
                // has lost you stays sure you are about, but that alone must not send him round in circles.
                Spot(index);
            }
            else if (guard.FoundBody >= 0 && !busy && guard.Mind != GuardMind.CheckBody)
            {
                ComeOnBody(index);
            }
            else if (guard.Def.RunsForAlarmAfter is float after)
            {
                BreakOffForAlarm(index, after, stepSeconds);
            }
        }

        if (ThinkDrawn(index, stepSeconds))
        {
            return;
        }

        switch (guard.Mind)
        {
            case GuardMind.Post:
            case GuardMind.Patrol:
            case GuardMind.Chat:
                if (guard.Notice >= Tuning.CuriousAt)
                {
                    BecomeCurious(index);
                }
                else
                {
                    ThinkCalm(index, stepSeconds);
                }

                break;

            case GuardMind.Curious:
                ThinkCurious(index);
                break;
            case GuardMind.Investigate:
                ThinkInvestigate(index, stepSeconds);
                break;
            case GuardMind.Cover:
                ThinkCover(index);
                break;
            case GuardMind.Search:
                ThinkSearch(index, stepSeconds);
                break;
            case GuardMind.Spotted:
                // With a gun in his hand he fights (R6). Without one, or with shooting switched off, he
                // only comes close and holds his ground (R5).
                if (Tuning.Shoots && guard.Armed)
                {
                    ThinkFight(index, player, stepSeconds, events);
                }
                else if (guard.Def.Unarmed)
                {
                    StayOutOfReach(index, player);
                }
                else
                {
                    ThinkSpotted(index, player);
                }

                break;
            case GuardMind.CheckBody:
                ThinkCheckBody(index, stepSeconds);
                break;
            case GuardMind.RunForAlarm:
                ThinkRunForAlarm(index, stepSeconds, events);
                break;
            case GuardMind.HandsUp:
                ThinkHandsUp(index, player, stepSeconds);
                break;
            case GuardMind.FetchGun:
                ThinkFetchGun(index, player, stepSeconds, events);
                break;
        }
    }

    /// <summary>Nothing wrong: stand at a post, walk to the next, or talk.</summary>
    private void ThinkCalm(int index, float stepSeconds)
    {
        GuardState guard = _guards[index];
        switch (guard.Mind)
        {
            case GuardMind.Patrol:
                if (guard.Path.Done)
                {
                    ArriveAtPost(index);
                }

                break;

            case GuardMind.Chat:
                ThinkChat(index, stepSeconds);
                break;

            default:
                ThinkAtPost(index, stepSeconds);
                break;
        }
    }

    /// <summary>At a pad: wait, perhaps talk or fidget, then set off for the next one.</summary>
    private void ThinkAtPost(int index, float stepSeconds)
    {
        GuardState guard = _guards[index];
        PadDef[] route = _routes[index];
        if (route.Length == 0)
        {
            return;
        }

        // Not at his pad (just placed, or back from looking at something): walk to it first.
        FigureState body = _figures.States[guard.Figure];
        PadDef here = route[guard.RouteIndex % route.Length];
        bool away = Vector2.Distance(new Vector2(body.Position.X, body.Position.Z), new Vector2(here.Position.X, here.Position.Z)) > AtPadMetres;
        if (away)
        {
            if (guard.WishSpeed <= 0f && guard.ReplanIn <= 0f)
            {
                guard.ReplanIn = 2f;
                if (GoTo(index, here.Position, PatrolSpeed(guard)))
                {
                    SetMind(index, GuardMind.Patrol);
                }
            }

            return;
        }

        if (!guard.Senseless)
        {
            if (TryStartChat(index))
            {
                return;
            }

            ThinkHabit(index, stepSeconds);
        }

        if (route.Length < 2 || guard.MindSeconds < Tuning.PostSeconds || guard.InHabit)
        {
            return;
        }

        guard.RouteIndex = (guard.RouteIndex + 1) % route.Length;
        if (GoTo(index, route[guard.RouteIndex].Position, PatrolSpeed(guard)))
        {
            SetMind(index, GuardMind.Patrol);
        }
        else
        {
            // No way there just now: wait here and try the one after.
            guard.MindSeconds = 0f;
        }
    }

    /// <summary>Reached a pad: stand facing the way it faces.</summary>
    private void ArriveAtPost(int index)
    {
        GuardState guard = _guards[index];
        PadDef[] route = _routes[index];
        Halt(index);
        SetMind(index, GuardMind.Post);
        if (route.Length > 0)
        {
            guard.FaceYaw = route[guard.RouteIndex % route.Length].YawDegrees * MathF.PI / 180f;
            guard.Facing = true;
        }
    }

    /// <summary>Back to his round after something that came to nothing.</summary>
    private void ReturnToPost(int index)
    {
        GuardState guard = _guards[index];
        Halt(index);
        guard.Facing = false;
        guard.ReplanIn = 0f;
        SetMind(index, GuardMind.Post);
        CarryGunFor(index);
    }

    private float PatrolSpeed(GuardState guard) => guard.Limping ? Tuning.LimpSpeed : Tuning.WalkSpeed;

    /// <summary>
    /// Small habits at a post, every so often and never the same twice running. While he is in the middle
    /// of one he is a little slower to notice, which rewards waiting for the moment.
    /// </summary>
    private void ThinkHabit(int index, float stepSeconds)
    {
        GuardState guard = _guards[index];
        if (guard.InHabit)
        {
            guard.HabitLeft -= stepSeconds;
            if (guard.HabitLeft <= 0f)
            {
                guard.InHabit = false;
                guard.Stance = null;
                guard.HabitIn = Tuning.HabitGapMin + (Tuning.HabitGapMax - Tuning.HabitGapMin) * _random.NextFloat();
            }

            return;
        }

        guard.HabitIn -= stepSeconds;
        if (guard.HabitIn > 0f || guard.Alert || guard.Wary || guard.KneeLeft > 0f)
        {
            return;
        }

        int habit = (int)(_random.NextFloat() * GuardClips.Habits.Count) % GuardClips.Habits.Count;
        if (habit == guard.LastHabit)
        {
            habit = (habit + 1) % GuardClips.Habits.Count;
        }

        guard.LastHabit = habit;
        guard.InHabit = true;
        guard.HabitLeft = GuardClips.Habits[habit].Length;
        guard.Stance = GuardClips.Habits[habit];
        _figures.Play(guard.Figure, GuardClips.Habits[habit], 0.3f);
    }

    /// <summary>Two guards who know each other, both idle at posts near one another, stop and talk.</summary>
    private bool TryStartChat(int index)
    {
        GuardState guard = _guards[index];
        int partner = _chatPartners[index];
        if (partner < 0 || guard.ChatAgainIn > 0f || guard.Alert || guard.InHabit)
        {
            return false;
        }

        GuardState other = _guards[partner];
        Vector3 mine = _figures.States[guard.Figure].Position, theirs = _figures.States[other.Figure].Position;
        bool free = other.Mind == GuardMind.Post && !other.Alert && other.Notice < Tuning.CuriousAt && other.ChatAgainIn <= 0f && !other.InHabit;
        if (!free || Vector3.Distance(mine, theirs) > Tuning.ChatMetres)
        {
            return false;
        }

        int script = (int)(_random.NextFloat() * GuardLines.Chats.Length) % GuardLines.Chats.Length;
        if (script == _lastChat)
        {
            script = (script + 1) % GuardLines.Chats.Length;
        }

        _lastChat = script;
        foreach (int who in (ReadOnlySpan<int>)[index, partner])
        {
            GuardState talker = _guards[who];
            Halt(who);
            SetMind(who, GuardMind.Chat);
            talker.ChatPartner = who == index ? partner : index;
            talker.ChatLeads = who == index;
            talker.ChatScript = script;
            talker.ChatLine = 0;
            talker.ChatLineLeft = 0.6f;
        }

        Face(index, theirs);
        Face(partner, mine);
        return true;
    }

    /// <summary>The one who started it keeps the talk going: a line each in turn, then back to work.</summary>
    private void ThinkChat(int index, float stepSeconds)
    {
        GuardState guard = _guards[index];

        // The way out if the other man has gone, for whatever reason: back to work.
        if (guard.ChatPartner < 0 || _guards[guard.ChatPartner].Mind != GuardMind.Chat)
        {
            EndChat(index);
            SetMind(index, GuardMind.Post);
            return;
        }

        if (!guard.ChatLeads)
        {
            return;
        }

        guard.ChatLineLeft -= stepSeconds;
        if (guard.ChatLineLeft > 0f)
        {
            return;
        }

        string[] lines = GuardLines.Chats[guard.ChatScript];
        if (guard.ChatLine >= lines.Length)
        {
            EndChat(index);
            SetMind(index, GuardMind.Post);
            return;
        }

        Say(guard.ChatLine % 2 == 0 ? index : guard.ChatPartner, lines[guard.ChatLine], shout: false);
        guard.ChatLine++;
        guard.ChatLineLeft = Tuning.ChatLineSeconds;
    }

    /// <summary>
    /// Breaks off a talk, for both of them. The other goes back to his post; the caller decides what this
    /// one does next.
    /// </summary>
    private void EndChat(int index)
    {
        GuardState guard = _guards[index];
        int partner = guard.ChatPartner;
        guard.ChatPartner = -1;
        guard.ChatLeads = false;
        guard.ChatAgainIn = Tuning.ChatAgainSeconds;
        if (partner < 0)
        {
            return;
        }

        GuardState other = _guards[partner];
        other.ChatPartner = -1;
        other.ChatLeads = false;
        other.ChatAgainIn = Tuning.ChatAgainSeconds;
        if (other.Mind == GuardMind.Chat)
        {
            SetMind(partner, GuardMind.Post);
        }
    }
}
