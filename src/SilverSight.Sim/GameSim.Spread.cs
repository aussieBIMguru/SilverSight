using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// A place that goes a piece at a time (SpreadDef; HAVEN): fires that catch and roof that comes down as the player climbs through it, and
// not all of it in the one moment that the alarm goes.
public sealed partial class GameSim
{
    /// <summary>How far above or below a piece the player may be for coming near it to count: the storeys are further apart than this. In metres.</summary>
    public const float SpreadSameFloorMetres = 2.5f;

    private bool[]? _spreadDone;

    /// <summary>How many pieces of the place have gone so far.</summary>
    public int SpreadsDone { get; private set; }

    /// <summary>Whether one of the fires of a place that is coming apart (<see cref="DestructDef.Fires"/>, by its place in the list) is alight.</summary>
    public bool FireIsLit(int fire)
    {
        if (!DestructRunning || Level.Def.Mission?.Destruct is not DestructDef def)
        {
            return false;
        }

        for (int i = 0; i < def.Spreads.Length; i++)
        {
            if (def.Spreads[i].Fire == fire)
            {
                return _spreadDone is not null && _spreadDone[i];
            }
        }

        return true;
    }

    private void StepSpread(DestructDef def)
    {
        _spreadDone ??= new bool[def.Spreads.Length];
        for (int i = 0; i < def.Spreads.Length; i++)
        {
            SpreadDef piece = def.Spreads[i];
            if (_spreadDone[i])
            {
                continue;
            }

            Vector3 feet = Player.Position;
            bool near = MathF.Abs(feet.Y - piece.At.Y) <= SpreadSameFloorMetres && InPlan(feet, piece.At) <= piece.WithinMetres;
            if ((near || DestructSeconds >= piece.AtSeconds) && IsClear(piece))
            {
                _spreadDone[i] = true;
                SpreadsDone++;
                Spread(piece);
            }
        }
    }

    private static float InPlan(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.X, a.Z), new Vector2(b.X, b.Z));

    /// <summary>Whether nobody who can be hurt is standing where a piece is about to go.</summary>
    private bool IsClear(SpreadDef piece)
    {
        bool InTheWay(Vector3 feet) => MathF.Abs(feet.Y - piece.At.Y) <= SpreadSameFloorMetres && InPlan(feet, piece.At) < piece.ClearMetres;
        if (InTheWay(Player.Position))
        {
            return false;
        }

        for (int i = 0; i < Figures.States.Count; i++)
        {
            FigureState body = Figures.States[i];
            if (!body.Absent && !body.IsDown && InTheWay(body.Position))
            {
                return false;
            }
        }

        return true;
    }

    private void Spread(SpreadDef piece)
    {
        SetGone(piece.Shows, gone: false);
        if (piece.DropMetres > 0f)
        {
            // It is seen to fall, all of it together, and lands as one thing.
            float seconds = MathF.Sqrt(2f * piece.DropMetres / FallPull);
            for (int i = 0; i < piece.Shows.Length; i++)
            {
                foreach (int prop in PropsCalled(piece.Shows[i]))
                {
                    MoveProp(prop, piece.DropMetres, -FallPull, seconds, thenGone: false, silent: i > 0);
                }
            }
        }

        int lamp = -1;
        for (int i = 0; piece.Lamp is not null && i < Level.Lamps.Count; i++)
        {
            lamp = Level.Lamps[i].Def.Id == piece.Lamp ? i : lamp;
        }

        if (lamp >= 0)
        {
            State.LampLit[lamp] = true;
        }

        if (piece.Fire >= 0)
        {
            Events.Add(new SimEvent(SimEventKind.FireCaught, lamp, piece.At));
        }
    }
}
