using System.Numerics;
using SilverSight.Sim.Core;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Things that are seen to go (R34): a prop that rises or drops at a steady pull and is then gone or at
// rest (LevelState.PropLift), and the things a mission has come down as the player passes (FallDef).
// A missile leaving, a floor going and a roof coming in are all this.
public sealed partial class GameSim
{
    /// <summary>The pull on anything that falls, in metres a second, each second.</summary>
    public const float FallPull = 9.8f;

    private struct PropMove
    {
        public int Prop;
        public double Began;
        public float From, Pull, Seconds, Damage;
        public bool ThenGone, Struck, Silent;
    }

    private readonly List<PropMove> _propMoves = [];

    /// <summary>How many props are on their way up or down at this moment.</summary>
    public int PropsMoving => _propMoves.Count;

    /// <summary>
    /// Sets a prop moving straight up or down from where it is now drawn: it gains <paramref name="pull"/>
    /// metres a second each second (negative is downwards) for <paramref name="seconds"/>, and is then
    /// gone, or at rest where the level put it. A <paramref name="silent"/> one is a part of something bigger, whose landing is its own.
    /// </summary>
    private void MoveProp(int prop, float from, float pull, float seconds, bool thenGone, float damage = 0f, bool silent = false)
    {
        State.PropLift[prop] = from;
        _propMoves.Add(new PropMove { Prop = prop, Began = Seconds, From = from, Pull = pull, Seconds = seconds, ThenGone = thenGone, Damage = damage, Silent = silent });
    }

    /// <summary>Sets every prop with one of these ids moving, as <see cref="MoveProp"/> does.</summary>
    private void MoveProps(string[] ids, float pull, float seconds, bool thenGone)
    {
        for (int prop = 0; prop < Level.Props.Count; prop++)
        {
            if (!State.PropGone[prop] && Array.IndexOf(ids, Level.Props[prop].Def.Id) >= 0)
            {
                MoveProp(prop, 0f, pull, seconds, thenGone);
            }
        }
    }

    private void StepSetPieces()
    {
        StepFalls();
        for (int i = _propMoves.Count - 1; i >= 0; i--)
        {
            PropMove move = _propMoves[i];
            float t = (float)(Seconds - move.Began);
            float lift = t < move.Seconds ? move.From + 0.5f * move.Pull * t * t : 0f;
            PropDef prop = Level.Props[move.Prop].Def;
            if (move.Damage > 0f && !move.Struck && !PlayerDead && prop.Min.Y + lift <= Player.Position.Y + Player.Height)
            {
                // It has come down as far as the player's head. Under it, they are hurt, once; then it
                // is solid, and they are pushed out from under as they would be from anything.
                move.Struck = true;
                _propMoves[i] = move;
                (Vector2 min, Vector2 max) = PropShape.Bounds(prop);
                Vector3 feet = Player.Position;
                if (feet.X > min.X - Player.Tuning.Radius && feet.X < max.X + Player.Tuning.Radius && feet.Z > min.Y - Player.Tuning.Radius && feet.Z < max.Y + Player.Tuning.Radius
                    && feet.Y < prop.Max.Y + lift)
                {
                    HurtPlayer(move.Damage, Vector3.UnitY, feet + Vector3.UnitY * Player.Height, wound: false, DeathCauses.Crushed);
                }
            }

            if (t < move.Seconds)
            {
                State.PropLift[move.Prop] = lift;
                continue;
            }

            _propMoves.RemoveAt(i);
            State.PropLift[move.Prop] = 0f;
            if (move.ThenGone)
            {
                State.PropGone[move.Prop] = true;
                continue;
            }

            // Landed. It is where the level put it from now on.
            if (!move.Silent)
            {
                Events.Add(new SimEvent(SimEventKind.RockFell, move.Prop, (prop.Min + prop.Max) / 2f));
            }
        }
    }

    private bool[]? _fell;
    private double[]? _fallDue;
    private int[]? _fallProp;

    /// <summary>How many of the mission's falls have let go so far.</summary>
    public int FallsBegun { get; private set; }

    private void StepFalls()
    {
        FallDef[] falls = Level.Def.Mission?.Falls ?? [];
        if (falls.Length == 0)
        {
            return;
        }

        if (_fell is null)
        {
            // Until it falls, what falls is not there (LevelState starts it gone).
            _fell = new bool[falls.Length];
            _fallDue = new double[falls.Length];
            _fallProp = new int[falls.Length];
            for (int i = 0; i < falls.Length; i++)
            {
                _fallProp[i] = -1;
                for (int prop = 0; prop < Level.Props.Count; prop++)
                {
                    if (Level.Props[prop].Def.Id == falls[i].Prop)
                    {
                        _fallProp[i] = prop;
                    }
                }
            }
        }

        if (PlayerDead)
        {
            return;
        }

        for (int i = 0; i < falls.Length; i++)
        {
            FallDef fall = falls[i];
            if (_fell[i] || _fallProp![i] < 0 || (fall.After is string after && Mission.StateOf(after) != ObjectiveState.Done))
            {
                continue;
            }

            if (_fallDue![i] <= 0.0)
            {
                bool inBox = fall.Box.Length == 4 && Player.Position.X >= fall.Box[0] && Player.Position.Z >= fall.Box[1] && Player.Position.X <= fall.Box[2] && Player.Position.Z <= fall.Box[3];
                if (!inBox)
                {
                    continue;
                }

                _fallDue[i] = Seconds + fall.DelaySeconds + 1e-3;
            }

            if (Seconds < _fallDue[i])
            {
                continue;
            }

            _fell[i] = true;
            FallsBegun++;
            State.PropGone[_fallProp[i]] = false;
            float drop = MathF.Max(0.1f, fall.DropMetres);
            MoveProp(_fallProp[i], drop, -FallPull, MathF.Sqrt(2f * drop / FallPull), thenGone: false, fall.Damage);
            if (fall.Message.Length > 0)
            {
                Messages.Add(fall.Message);
            }
        }
    }
}
