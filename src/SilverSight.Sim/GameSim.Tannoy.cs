using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// A voice on the loudspeakers that is never quiet (TannoyDef), and a floor that goes with whoever is on
// it after a few last lines (CollapseDef). Both are COUNTDOWN's, and both speak in lines of the story:
// subtitles, heard wherever the player is.
public sealed partial class GameSim
{
    /// <summary>Seconds after a new set of lines comes into use before its first is said. A first guess.</summary>
    public const float TannoyTurnSeconds = 2.5f;

    private int _tannoyFigure = -2, _tannoySet = -1, _tannoyLine;
    private double _tannoyNext;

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
        if (Level.Def.Mission?.Tannoy is not TannoyDef def || PlayerDead || Mission.Outcome != MissionOutcome.Playing)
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
        if (Seconds < _tannoyNext || lines.Lines.Length == 0 || (_tannoyLine >= lines.Lines.Length && !lines.Loop))
        {
            return;
        }

        TannoyLast = lines.Lines[_tannoyLine % lines.Lines.Length];
        _tannoyLine++;
        TannoyLines++;
        _tannoyNext = Seconds + def.EverySeconds;
        SayOverSpeakers(_tannoyFigure, TannoyLast);
    }

    private double _collapseBegan = -1.0;
    private int _collapseLine, _collapseFigure = -2;

    /// <summary>True once the mission's floor has begun to go: its scene is being played.</summary>
    public bool CollapseBegun => _collapseBegan >= 0.0;

    /// <summary>True once the floor has gone.</summary>
    public bool CollapseDone { get; private set; }

    private double _collapseFell = -1.0;
    private float[]? _collapseFrom;

    /// <summary>
    /// The floor has let go and whoever was on it is on the way down with it: each step they are a
    /// little lower, and when it is out of sight they are dead and gone (nobody's kill).
    /// </summary>
    private void StepCollapseDrop(CollapseDef def)
    {
        float t = (float)(Seconds - _collapseFell);
        bool landed = t >= def.DropSeconds;
        if (_collapseFrom is null)
        {
            // The height each stood at when it went; not a number until then.
            _collapseFrom = new float[Level.Figures.Count];
            Array.Fill(_collapseFrom, float.NaN);
        }

        for (int figure = 0; figure < Level.Figures.Count; figure++)
        {
            if (Array.IndexOf(def.Figures, Level.Figures[figure].Def.Id) < 0 || Figures.States[figure].Absent)
            {
                continue;
            }

            FigureState body = Figures.States[figure];
            if (float.IsNaN(_collapseFrom[figure]))
            {
                _collapseFrom[figure] = body.Position.Y;
            }

            body.PreviousPosition = body.Position;
            body.Position = body.Position with { Y = _collapseFrom[figure] - 0.5f * FallPull * t * t };
            if (landed)
            {
                Mission.NoteGuardHit(figure, Tick);
                body.Health = 0f;
                body.Absent = true;
            }
        }

        _collapseFell = landed ? -1.0 : _collapseFell;
    }

    private void StepCollapse()
    {
        if (Level.Def.Mission?.Collapse is not CollapseDef def || PlayerDead)
        {
            return;
        }

        if (_collapseFell >= 0.0)
        {
            StepCollapseDrop(def);
        }

        if (CollapseDone)
        {
            return;
        }

        if (!CollapseBegun)
        {
            if (Mission.StateOf(def.After) != ObjectiveState.Done)
            {
                return;
            }

            _collapseBegan = Seconds;
            if (def.StartMessage.Length > 0)
            {
                Messages.Add(def.StartMessage);
            }
        }

        double since = Seconds - _collapseBegan;
        _collapseFigure = _collapseFigure == -2 ? FigureIndex(def.Who) : _collapseFigure;
        while (_collapseLine < def.Lines.Length && since >= def.Lines[_collapseLine].AtSeconds)
        {
            if (_collapseFigure >= 0 && Figures.States[_collapseFigure].IsAlive && !Figures.States[_collapseFigure].Absent)
            {
                SayOverSpeakers(_collapseFigure, def.Lines[_collapseLine].Text);
                if (def.Lines[_collapseLine].Clip.Length > 0)
                {
                    Figures.Play(_collapseFigure, Bodies.Poses.Find(def.Lines[_collapseLine].Clip), 0.5f);
                }
            }

            _collapseLine++;
        }

        if (since < def.FallSeconds)
        {
            return;
        }

        CollapseDone = true;
        Vector3 at = Player.Position;
        for (int prop = 0; prop < Level.Props.Count; prop++)
        {
            if (Array.IndexOf(def.Props, Level.Props[prop].Def.Id) >= 0)
            {
                at = (Level.Props[prop].Def.Min + Level.Props[prop].Def.Max) / 2f;
                if (def.DropSeconds <= 0f)
                {
                    State.PropGone[prop] = true;
                }
            }
        }

        // Seen to go, if it is given the time: the floor and what stood on it drop away, and whoever
        // was on it with them. Otherwise all of it is gone at once.
        if (def.DropSeconds > 0f)
        {
            MoveProps(def.Props, -FallPull, def.DropSeconds, thenGone: true);
        }

        _collapseFell = Seconds;
        StepCollapseDrop(def);

        Events.Add(new SimEvent(SimEventKind.FloorCollapsed, -1, at));
        if (def.FallMessage.Length > 0)
        {
            Messages.Add(def.FallMessage);
        }

        if (Player.Room >= 0 && Array.IndexOf(def.Rooms, Level.Rooms[Player.Room].Def.Id) >= 0)
        {
            HurtPlayer(PlayerLostDamage, -Vector3.UnitY, Player.Position, wound: false);
        }
    }

    /// <summary>What going down with a floor does to the player: more than anyone has.</summary>
    public const float PlayerLostDamage = 10_000f;
}
