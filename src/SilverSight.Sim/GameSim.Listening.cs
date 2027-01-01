using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Two things that work at a distance (R63): a voice on somebody's radio, and a microphone that hears what somebody says through
// a window. Every number is a first guess.
public sealed partial class GameSim
{
    /// <summary>How near the middle of the view somebody must be kept to be heard, as a cosine (about 4°).</summary>
    public const float ListenConeCosine = 0.9976f;

    private float[] _heardFor = [];
    private int[] _heardOf = [];

    private ListenDef[] ListenDefs => Level.Def.Mission?.Listening ?? [];

    /// <summary>What the microphone in the hand would do, or is doing.</summary>
    public UsePrompt ListenPrompt { get; private set; } = UsePrompt.None;

    /// <summary>True while somebody is being heard.</summary>
    public bool Listening { get; private set; }

    /// <summary>Whether all of what somebody says has been heard, by their id.</summary>
    public bool HasHeard(string who)
    {
        for (int i = 0; i < _heardFor.Length; i++)
        {
            if (ListenDefs[i].Who == who)
            {
                return _heardFor[i] >= LengthOf(ListenDefs[i]);
            }
        }

        return false;
    }

    /// <summary>Whether a talk has been begun on and not heard to its end.</summary>
    internal bool IsMidTalk
    {
        get
        {
            for (int i = 0; i < _heardFor.Length; i++)
            {
                if (_heardFor[i] > 0f && _heardFor[i] < LengthOf(ListenDefs[i]))
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>How long nobody else comes on the radio after a talk between people has been listened to, in seconds: into the middle of it, or into a breath of the trigger. A first guess.</summary>
    private const float OverhearsSeconds = 1.5f;

    private double _overhearsUntil;

    /// <summary>How long somebody must be listened to, in seconds. A talk line by line takes as long as its lines do, or it would be over, with all that follows, before it had been heard.</summary>
    private static float LengthOf(ListenDef def)
    {
        float whole = def.Said.Length == 0 ? def.Seconds : 0f;
        foreach (HeardLine line in def.Said)
        {
            whole += AirSeconds(line.Text.Length);
        }

        return whole;
    }

    /// <summary>The trigger with the spoofer in the hand: whoever is looked at is told to be somewhere else.</summary>
    private void UseSpoofer()
    {
        int figure = PlayerDead ? -1 : ManLookedAt(ViewEye, Aim.Direction(Player.Yaw, Player.Pitch));
        string said = "NOBODY IN ITS SIGHT";
        if (figure >= 0)
        {
            switch (Guards.SendByRadio(Guards.GuardOf(figure), Player.Position))
            {
                case RadioAnswer.Goes:
                    Events.Add(new SimEvent(SimEventKind.RadioFooled, figure, MarkChest(figure)));
                    Messages.Add("HE'S BEEN CALLED AWAY");
                    return;

                case RadioAnswer.KnowsBetter:
                    said = "HE WON'T FALL FOR IT AGAIN";
                    break;

                case RadioAnswer.Busy:
                    said = "HE ISN'T LISTENING";
                    break;

                default:
                    said = "NOWHERE TO SEND HIM";
                    break;
            }
        }

        // It came to nothing, so it is not spent.
        Weapons.SetUses(Arsenal.Spoofer.Id, 1);
        Messages.Add(said);
    }

    private void StepListening(bool triggerHeld, float stepSeconds)
    {
        ListenPrompt = UsePrompt.None;
        Listening = false;
        ListenDef[] defs = ListenDefs;
        if (defs.Length == 0)
        {
            return;
        }

        if (_heardFor.Length == 0)
        {
            _heardFor = new float[defs.Length];
            _heardOf = [.. defs.Select(def => FigureIndex(def.Who))];
        }

        int mark = Weapons.Phase == WeaponPhase.Ready && Weapons.Current?.Definition.Id == Arsenal.LongEar.Id && !PlayerDead ? MarkToHear(defs) : -1;
        if (mark < 0)
        {
            return;
        }

        ListenDef def = defs[mark];
        float before = _heardFor[mark], whole = LengthOf(def);
        if (before >= whole)
        {
            ListenPrompt = new UsePrompt("HEARD IT ALL", 0f, false);
            return;
        }

        if (def.Said.Length > 0 && Guards.AlarmOn)
        {
            ListenPrompt = new UsePrompt("NOBODY TALKS OVER AN ALARM", before / whole, false);
            return;
        }

        if (!triggerHeld)
        {
            ListenPrompt = new UsePrompt("HOLD FIRE: LISTEN", before / whole, true);
            return;
        }

        Listening = true;
        _overhearsUntil = def.Said.Length > 0 ? Seconds + OverhearsSeconds : _overhearsUntil;
        if (Seconds < _airClearAt && ALineBegins(def, before, before + stepSeconds))
        {
            // Whoever is on the radio finishes first. Nothing of the talk is missed by it, and nothing of it is counted as heard.
            ListenPrompt = new UsePrompt("LISTENING", before / whole, true);
            return;
        }

        float now = _heardFor[mark] = MathF.Min(whole, before + stepSeconds);
        ListenPrompt = new UsePrompt("LISTENING", now / whole, true);

        // Each line as its share of the time begins.
        for (int line = 0; line < def.Lines.Length && def.Said.Length == 0; line++)
        {
            float begins = def.Seconds * line / def.Lines.Length;
            if (begins >= before && begins < now)
            {
                Messages.Add("HEARD: " + def.Lines[line]);
            }
        }

        SayHeard(def, before, now);

        if (now >= whole)
        {
            Events.Add(new SimEvent(SimEventKind.HeardOut, _heardOf[mark], MarkChest(_heardOf[mark])));
        }
    }

    private static bool ALineBegins(ListenDef def, float before, float now)
    {
        float begins = 0f;
        foreach (HeardLine line in def.Said)
        {
            if (begins >= before && begins < now)
            {
                return true;
            }

            begins += AirSeconds(line.Text.Length);
        }

        return false;
    }

    /// <summary>The lines of a talk between two people whose time has come: each has as much of it as it takes to say.</summary>
    private void SayHeard(ListenDef def, float before, float now)
    {
        float gone = 0f;
        foreach (HeardLine line in def.Said)
        {
            float begins = gone;
            gone += AirSeconds(line.Text.Length);
            if (begins >= before && begins < now)
            {
                Messages.Add(Missions.Mission.RadioPrefix + line.Text.ToUpperInvariant());
            }
        }
    }

    /// <summary>Whoever worth hearing is nearest the middle of the view, or −1. Glass is no hindrance, and nor is smoke.</summary>
    private int MarkToHear(ListenDef[] defs)
    {
        Vector3 eye = ViewEye, aim = Aim.Direction(Player.Yaw, Player.Pitch);
        int found = -1;
        float best = ListenConeCosine;
        for (int i = 0; i < defs.Length; i++)
        {
            if (_heardOf[i] < 0 || (defs[i].After is string after && Mission.StateOf(after) != Missions.ObjectiveState.Done) || Figures.States[_heardOf[i]] is { IsDown: true } or { Absent: true })
            {
                continue;
            }

            Vector3 to = MarkChest(_heardOf[i]) - eye;
            float distance = to.Length(), cosine = distance > 0.05f ? Vector3.Dot(to / distance, aim) : 1f;
            if (cosine >= best && distance <= defs[i].Metres && Level.HasLineOfSight(State, eye, MarkChest(_heardOf[i]), Player.Room))
            {
                (found, best) = (i, cosine);
            }
        }

        return found;
    }
}
