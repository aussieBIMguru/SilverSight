using SilverSight.Sim.Actors;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// A voice on the loudspeakers that is never quiet (TannoyDef; COUNTDOWN). It speaks in lines of the
// story: subtitles, heard wherever the player is. (R31's floor that went with whoever was on it was
// here too; R36 took it out for a staged end, GameSim.Reckoning.cs.)
public sealed partial class GameSim
{
    /// <summary>Seconds after a new set of lines comes into use before its first is said. A first guess.</summary>
    public const float TannoyTurnSeconds = 2.5f;

    /// <summary>
    /// How long the radio or the base's own voice is taken to need for a line: a breath, and its letters
    /// at a pace slower than any of the clips are read (a test holds them to it).
    /// </summary>
    public const float AirLeadSeconds = 1.3f, AirLettersPerSecond = 10.5f;

    private int _tannoyFigure = -2, _tannoySet = -1, _tannoyLine;
    private double _tannoyNext, _airClearAt;

    /// <inheritdoc cref="AirLeadSeconds"/>
    public static float AirSeconds(int letters) => AirLeadSeconds + letters / AirLettersPerSecond;

    private Queue<string>? _radioWaiting;

    /// <summary>Where the radio takes turns (<see cref="MissionDef.RadioTakesTurns"/>), keeps back what this step put on it until the air is clear, and lets the next one go when it is.</summary>
    /// <param name="from">How many messages there were when the step began.</param>
    private void TakeTurnsOnTheAir(int from)
    {
        if (Level.Def.Mission is not { RadioTakesTurns: true })
        {
            return;
        }

        _radioWaiting ??= new Queue<string>();
        if (Standoff is StandoffStage.Stopped or StandoffStage.Counting)
        {
            // A count waits for nobody, and nothing that was waiting is worth saying over it.
            _radioWaiting.Clear();
            return;
        }
        for (int i = from; i < Messages.Count; i++)
        {
            if (Messages[i].StartsWith(Mission.RadioPrefix, StringComparison.Ordinal))
            {
                _radioWaiting.Enqueue(Messages[i]);
                Messages.RemoveAt(i--);
            }
        }

        if (_radioWaiting.Count > 0 && Seconds >= _airClearAt)
        {
            Messages.Add(_radioWaiting.Dequeue());
        }
    }

    /// <summary>
    /// Notes what this step put on the radio or in the base's own voice, so that the man on the
    /// loudspeakers lets it finish. (Gavin, 26 Dec 2026: the radio and Varrick talked over each other.)
    /// </summary>
    /// <param name="from">How many messages there were when the step began.</param>
    private void NoteTheAir(int from)
    {
        for (int i = from; i < Messages.Count; i++)
        {
            string message = Messages[i];
            int prefix = message.StartsWith(Mission.RadioPrefix, StringComparison.Ordinal) ? Mission.RadioPrefix.Length
                : message.StartsWith(Mission.SpeakerPrefix, StringComparison.Ordinal) ? Mission.SpeakerPrefix.Length : 0;
            if (prefix > 0)
            {
                _airClearAt = Math.Max(_airClearAt, Seconds + AirSeconds(message.Length - prefix));
            }
        }
    }

    /// <summary>How many lines the loudspeakers have said so far.</summary>
    public int TannoyLines { get; private set; }

    /// <summary>The last thing the loudspeakers said; empty before the first.</summary>
    public string TannoyLast { get; private set; } = string.Empty;

    private int FigureIndex(string id)
    {
        for (int i = 0; i < Level.Figures.Count; i++)
        {
            if (Level.Figures[i].Def.Id == id)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Says a line of the story in a figure's voice, at the player's ear.</summary>
    private void SayOverSpeakers(int figure, string text) =>
        Guards.Spoken.Add(new SpokenLine(People.SpeakerOf(figure), text, Player.Eye, Shout: false, Story: true));

    private void StepTannoy()
    {
        if (Level.Def.Mission?.Tannoy is not TannoyDef def || PlayerDead || Mission.Outcome != MissionOutcome.Playing || TauntHush())
        {
            return;
        }

        _tannoyFigure = _tannoyFigure == -2 ? FigureIndex(def.Who) : _tannoyFigure;
        if (_tannoyFigure < 0 || !Figures.States[_tannoyFigure].IsAlive || Figures.States[_tannoyFigure].Absent
            || (def.Until is string until && Mission.StateOf(until) == ObjectiveState.Done))
        {
            return;
        }

        // The set in use is the last whose objective is done.
        int set = -1;
        for (int i = 0; i < def.Sets.Length; i++)
        {
            set = def.Sets[i].After is not string after || Mission.StateOf(after) == ObjectiveState.Done ? i : set;
        }

        if (set < 0)
        {
            return;
        }

        if (_tannoySet < 0 && def.Clip.Length > 0)
        {
            // How he stands to say it, from his first word on.
            Figures.Play(_tannoyFigure, Bodies.Poses.Find(def.Clip), 0.4f);
        }

        if (set != _tannoySet)
        {
            _tannoyNext = _tannoySet < 0 ? def.FirstSeconds : Math.Min(_tannoyNext, Seconds + TannoyTurnSeconds);
            (_tannoySet, _tannoyLine) = (set, 0);
        }

        TannoySet lines = def.Sets[set];
        if (Seconds < _tannoyNext || Seconds < _airClearAt || lines.Lines.Length == 0 || (_tannoyLine >= lines.Lines.Length && !lines.Loop))
        {
            return;
        }

        TannoyLast = lines.Lines[_tannoyLine % lines.Lines.Length];
        _tannoyLine++;
        TannoyLines++;
        _tannoyNext = Seconds + def.EverySeconds;
        SayOverSpeakers(_tannoyFigure, TannoyLast);
    }
}
