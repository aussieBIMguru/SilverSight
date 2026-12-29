using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// A friend with a rifle across the yard (OverwatchDef; ESCAPE): a red light settles on one man at a time as the player comes on, a word
// over the radio, and he is shot. Theirs and not the player's: nothing of it is on the player's record.
public sealed partial class GameSim
{
    /// <summary>How far back along its way a round is looked for from, in metres, so that nothing but the man it is for is in it.</summary>
    private const float MarkRayMetres = 1.6f;

    /// <summary>What a round from that rifle does to a man. More than anybody has.</summary>
    private const float MarkDamage = 1000f;

    private int[]? _markFigures;
    private int _marksCalled;
    private double _markFrom, _markNextAt;

    /// <summary>The man the light is on, as a figure, or −1.</summary>
    public int MarkedFigure { get; private set; } = -1;

    /// <summary>How many the friend with the rifle has shot.</summary>
    public int MarksShot { get; private set; }

    /// <summary>The line of light from the rifle to the man it is on, for whoever draws it; null while it is out.</summary>
    public NestSight? OverwatchSight
    {
        get
        {
            if (MarkedFigure < 0 || Level.Def.Mission?.Overwatch is not OverwatchDef def)
            {
                return null;
            }

            float aim = Math.Clamp((float)(Seconds - _markFrom) / def.SettleSeconds, 0f, 1f);
            return new NestSight(MarkedFigure, def.From, MarkChest(MarkedFigure), aim);
        }
    }

    private Vector3 MarkChest(int figure) => Figures.States[figure].Position + Vector3.UnitY * AllyChestHeight;

    private void StepOverwatch()
    {
        if (Level.Def.Mission?.Overwatch is not OverwatchDef def || PlayerDead)
        {
            MarkedFigure = -1;
            return;
        }

        _markFigures ??= [.. def.Marks.Select(FigureIndex)];
        if (MarkedFigure >= 0)
        {
            if (Figures.States[MarkedFigure].IsDown)
            {
                // The player got there first.
                MarkedFigure = -1;
                _markNextAt = Seconds + def.BetweenSeconds;
            }
            else if (Seconds - _markFrom >= def.SettleSeconds)
            {
                ShootMark(def, MarkedFigure);
                MarkedFigure = -1;
                _markNextAt = Seconds + def.BetweenSeconds;
            }

            return;
        }

        // Nor while they are still saying something: a word that came after the shot would be no warning of it.
        if (Seconds < _markNextAt || Seconds < _cutInAt)
        {
            return;
        }

        for (int i = 0; i < _markFigures.Length; i++)
        {
            int figure = _markFigures[i], guard = figure < 0 ? -1 : Guards.GuardOf(figure);
            if (guard < 0 || Figures.States[figure] is not { IsDown: false, Absent: false } body || Guards.All[guard].Mind == GuardMind.Reserve)
            {
                continue;
            }

            if (Vector2.Distance(new Vector2(body.Position.X, body.Position.Z), new Vector2(Player.Position.X, Player.Position.Z)) > def.NearMetres)
            {
                continue;
            }

            MarkedFigure = figure;
            _markFrom = Seconds;
            Events.Add(new SimEvent(SimEventKind.Marked, figure, MarkChest(figure)));
            if (def.Lines.Length > 0)
            {
                SayNow(def.Lines[MarksLeft() <= 1 ? ^1 : Math.Min(_marksCalled, Math.Max(0, def.Lines.Length - 2))]);
            }

            _marksCalled++;
            return;
        }
    }

    /// <summary>How many of them are still on their feet, whether they have come out yet or not.</summary>
    private int MarksLeft()
    {
        int left = 0;
        foreach (int figure in _markFigures!)
        {
            left += figure >= 0 && !Figures.States[figure].IsDown ? 1 : 0;
        }

        return left;
    }

    /// <summary>Says something over the radio at once, over whatever is being said on it.</summary>
    private void SayNow(string line)
    {
        _cutsIn = Mission.RadioPrefix + line.ToUpperInvariant();
        Messages.Add(_cutsIn);
    }

    private void ShootMark(OverwatchDef def, int figure)
    {
        Vector3 chest = MarkChest(figure), way = Vector3.Normalize(chest - def.From);
        Vector3 from = chest - way * MarkRayMetres;
        Events.Add(new SimEvent(SimEventKind.MarkShot, figure, def.From, Vector3.Distance(def.From, chest), way));
        Events.Add(new SimEvent(SimEventKind.Tracer, -1, def.From, Vector3.Distance(def.From, chest), way, Detail: 1));
        Mission.NoteGuardHit(figure, Tick);
        MarksShot++;
        if (Figures.RayCast(from, way, MarkRayMetres * 2f, Seconds, out int struck, out BodyHit hit) && struck == figure)
        {
            Vector3 point = from + way * hit.Distance;
            FigureHit result = Figures.ApplyHit(figure, hit, MarkDamage, way, point, Seconds, Events);
            Guards.OnShot(figure, result, hit.Part, hit.LocalPoint, way, def.From, MarkDamage, Events, byGuard: true);
            Events.Add(new SimEvent(SimEventKind.BulletHit, figure, point, hit.Distance, -way, (int)SurfaceKind.Flesh));
        }

        // Bent double, or with somebody in front of him, he is shot all the same.
        if (!Figures.States[figure].IsDown)
        {
            Figures.Hurt(figure, MarkDamage, Seconds, Events);
        }
    }
}
