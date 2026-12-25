using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Somebody's end, staged (ReckoningDef, R36): a few last lines, and then whoever he answered to deals
// with him, by the place's own guns or by gas. It took the place of R31's floor that went.
public sealed partial class GameSim
{
    private double _reckoningBegan = -1.0, _gasNext;
    private int _reckoningLine, _reckoningFigure = -2;
    private bool _reckoningTurned, _reckoningFiring;

    /// <summary>True once the mission's staged end has begun: its scene is being played.</summary>
    public bool ReckoningBegun => _reckoningBegan >= 0.0;

    /// <summary>True once it has turned on him: the guns are swinging round, or the gas is coming in.</summary>
    public bool ReckoningTurned => _reckoningTurned;

    /// <summary>True once he is dead of it.</summary>
    public bool ReckoningDone { get; private set; }

    private double _starNext;

    /// <summary>How many marks the guns have put on the glass he is behind.</summary>
    public int ReckoningStars { get; private set; }

    /// <summary>How far from where the player is looking through a pane its stars are scattered, in metres.</summary>
    public const float StarScatterMetres = 0.9f;

    /// <summary>Half the width of a usual star in armoured glass, in metres: far bigger than a bullet's hole, to be seen across a room. A first guess.</summary>
    public const float StarHalfMetres = 0.16f;

    /// <summary>
    /// Stars a pane where a round from inside has struck it: a mark on the face that is towards the
    /// player, near where the line from their eye to someone behind it crosses it. The pane holds.
    /// </summary>
    private void StarPane(int prop, Vector3 behind)
    {
        if (prop < 0 || State.PropGone[prop])
        {
            return;
        }

        // A pane is thin one way: that is the way through it.
        PropDef pane = Level.Props[prop].Def;
        Vector3 size = pane.Max - pane.Min, eye = Player.Eye, middle = (pane.Min + pane.Max) / 2f;
        bool alongX = size.X < size.Z;
        float side = alongX ? MathF.Sign(eye.X - middle.X) : MathF.Sign(eye.Z - middle.Z);
        side = side == 0f ? 1f : side;
        float face = alongX ? (side > 0f ? pane.Max.X : pane.Min.X) : (side > 0f ? pane.Max.Z : pane.Min.Z);
        float from = alongX ? eye.X : eye.Z, to = alongX ? behind.X : behind.Z;
        float share = MathF.Abs(to - from) > 1e-3f ? Math.Clamp((face - from) / (to - from), 0f, 1f) : 0.5f;
        Vector3 through = Vector3.Lerp(eye, behind, share);

        // Scattered about that by an amount that goes round with the count: no dice.
        float round = ReckoningStars * 2.399f;
        float across = MathF.Sin(round) * StarScatterMetres, up = MathF.Cos(round * 1.31f) * StarScatterMetres * 0.6f;
        Vector3 at = alongX
            ? new Vector3(face, Math.Clamp(through.Y + up, pane.Min.Y + 0.1f, pane.Max.Y - 0.1f), Math.Clamp(through.Z + across, pane.Min.Z + 0.1f, pane.Max.Z - 0.1f))
            : new Vector3(Math.Clamp(through.X + across, pane.Min.X + 0.1f, pane.Max.X - 0.1f), Math.Clamp(through.Y + up, pane.Min.Y + 0.1f, pane.Max.Y - 0.1f), face);
        ReckoningStars++;
        Events.Add(new SimEvent(SimEventKind.PaneStarred, prop, at, StarHalfMetres * (0.7f + 0.6f * MathF.Abs(MathF.Sin(round))), alongX ? new Vector3(side, 0f, 0f) : new Vector3(0f, 0f, side)));
    }

    private void StepReckoning()
    {
        if (Level.Def.Mission?.Reckoning is not ReckoningDef def || PlayerDead || ReckoningDone)
        {
            return;
        }

        if (!ReckoningBegun)
        {
            if (Mission.StateOf(def.After) != ObjectiveState.Done)
            {
                return;
            }

            _reckoningBegan = Seconds;
            if (def.StartMessage.Length > 0)
            {
                Messages.Add(def.StartMessage);
            }
        }

        double since = Seconds - _reckoningBegan;
        _reckoningFigure = _reckoningFigure == -2 ? FigureIndex(def.Who) : _reckoningFigure;
        if (_reckoningFigure < 0)
        {
            ReckoningDone = true;
            return;
        }

        FigureState who = Figures.States[_reckoningFigure];
        bool alive = who.IsAlive && !who.Absent;
        while (_reckoningLine < def.Lines.Length && since >= def.Lines[_reckoningLine].AtSeconds)
        {
            if (alive)
            {
                SayOverSpeakers(_reckoningFigure, def.Lines[_reckoningLine].Text);
                if (def.Lines[_reckoningLine].Clip.Length > 0)
                {
                    Figures.Play(_reckoningFigure, Bodies.Poses.Find(def.Lines[_reckoningLine].Clip), 0.5f);
                }
            }

            _reckoningLine++;
        }

        if (alive && !_reckoningTurned && since >= def.TurnSeconds)
        {
            // It turns on him, and he sees it.
            _reckoningTurned = true;
            if (def.TurnMessage.Length > 0)
            {
                Messages.Add(def.TurnMessage);
            }

            if (def.NoticeClip.Length > 0)
            {
                Figures.Play(_reckoningFigure, Bodies.Poses.Find(def.NoticeClip), 0.3f);
            }

            foreach (string id in def.Means == ReckoningMeans.Guns ? def.Turrets : [])
            {
                OrderTurret(TurretIndex(id), _reckoningFigure, fire: false);
            }
        }

        if (alive && _reckoningTurned && def.Means == ReckoningMeans.Gas && Seconds >= _gasNext)
        {
            // Seen to come in: a puff of it about him every so often, for the view to draw.
            _gasNext = Seconds + def.GasEverySeconds;
            float round = (float)since * 3.1f;
            Events.Add(new SimEvent(SimEventKind.GasVented, _reckoningFigure, who.Position + new Vector3(MathF.Sin(round) * 1.2f, 0.4f + 0.5f * MathF.Abs(MathF.Cos(round * 1.3f)), MathF.Cos(round) * 0.9f), def.GasMetres));
        }

        if (alive && !_reckoningFiring && since >= def.FireSeconds && def.Means == ReckoningMeans.Guns)
        {
            _reckoningFiring = true;
            foreach (string id in def.Turrets)
            {
                OrderTurret(TurretIndex(id), _reckoningFigure, fire: true);
            }
        }

        if (alive && _reckoningFiring && def.Stars.Length > 0 && Seconds >= _starNext)
        {
            _starNext = Seconds + def.StarSeconds;
            StarPane(PropIndex(def.Stars[ReckoningStars % def.Stars.Length]), who.Position + Vector3.UnitY * 1.2f);
        }

        if (alive && since >= def.DeadSeconds)
        {
            // The gas has done its work; or a gun that could not bear on him is not waited for.
            KillFigure(_reckoningFigure);
            alive = false;
        }

        if (alive)
        {
            return;
        }

        // He is dead where he stood, and stays there to be seen. The guns stay on him.
        ReckoningDone = true;
        foreach (string id in def.Means == ReckoningMeans.Guns ? def.Turrets : [])
        {
            OrderTurret(TurretIndex(id), _reckoningFigure, fire: false);
        }

        if (def.EndMessage.Length > 0)
        {
            Messages.Add(def.EndMessage);
        }
    }
}
