using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

/// <summary>A rope let down from overhead, for the view to draw.</summary>
/// <param name="Top">Where it hangs from.</param>
/// <param name="BottomY">The height of its end.</param>
public readonly record struct DropRope(Vector3 Top, float BottomY);

// Men on ropes from overhead (SUBWAY, R46; DropDef): when they come, on which rope, and where each rope is
// now. One man's way down is Guards.Drop.cs. Numbers are first guesses.
public sealed partial class GameSim
{
    /// <summary>How long before the first man the ropes themselves fall, in seconds.</summary>
    public const float RopesFirstSeconds = 0.35f;

    /// <summary>Seconds between the first man on one rope and the first on the next.</summary>
    public const float DropStaggerSeconds = 0.25f;

    /// <summary>How far a rope's end hangs off the floor, in metres.</summary>
    private const float RopeEndMetres = 0.15f;

    /// <summary>How far a rope trails below the feet of a man who hangs on it over a drop, in metres.</summary>
    private const float RopeBelowMetres = 2.6f;

    private double _firstFallAt;

    private bool[]? _dropBegun;
    private double[]? _dropDue;
    private readonly List<RopeOut> _ropesOut = new(8);

    /// <summary>How many drops have begun so far.</summary>
    public int DropsBegun { get; private set; }

    /// <summary>The ropes that hang from overhead now, for the view to draw.</summary>
    public List<DropRope> DropRopes { get; } = new(8);

    private void StepDrops()
    {
        // Cleared here, not where they are hung: the player may have a rope of their own (GameSim.RopeIn.cs) in a mission with no other.
        DropRopes.Clear();
        if (Level.Def.Mission?.Drops is not { Length: > 0 } drops)
        {
            // None of its own, but a partner's work may have brought some down (GameSim.Partner.cs).
            HangRopes();
            return;
        }

        _dropBegun ??= new bool[drops.Length];
        _dropDue ??= new double[drops.Length];
        for (int i = 0; i < drops.Length; i++)
        {
            if (!_dropBegun[i] && !PlayerDead && !Guards.Frozen && !FinaleBegun && Due(i, drops[i]))
            {
                _dropBegun[i] = true;
                Drop(drops[i]);
            }
        }

        HangRopes();
    }

    /// <summary>Whether a place that sets something off counts yet (<see cref="DropDef.BoxAfter"/>).</summary>
    private bool BoxCounts(string? after) => after is null || Mission.StateOf(after) == ObjectiveState.Done;

    private bool Due(int index, DropDef drop)
    {
        if (BoxCounts(drop.BoxAfter) && PlayerWithin(drop.Box, drop.Heights) && (!drop.NeedsNotice || Guards.Hunting || Guards.AlarmOn))
        {
            return true;
        }

        if (drop.Helicopter is string helicopter)
        {
            int by = HelicopterIndex(helicopter);
            return by >= 0 && HelicopterDoing(by) == HelicopterStage.Hovering;
        }

        if (drop.After is not string id || Mission.StateOf(id) != ObjectiveState.Done)
        {
            return false;
        }

        // The clock starts when the objective is first seen done.
        _dropDue![index] = _dropDue[index] > 0.0 ? _dropDue[index] : Seconds + drop.AfterSeconds + 1e-3;
        return Seconds >= _dropDue[index];
    }

    /// <summary>Lets the ropes of a drop down and gives each man his place on one. Returns how many there were.</summary>
    private int Drop(DropDef drop)
    {
        float warn = drop.WarnSeconds > 0f ? drop.WarnSeconds : Difficulty.BreachWarnSeconds;
        int first = _ropesOut.Count, sent = 0, waiting = 0;
        for (int g = 0; g < Guards.All.Count; g++)
        {
            waiting += Waits(g, drop.Wave) ? 1 : 0;
        }

        // No more ropes than there are men to come down them: a lower clearance has fewer.
        foreach (DropLine line in drop.Lines)
        {
            if (_ropesOut.Count - first < waiting && Level.FindPad(line.Landing) is PadDef pad)
            {
                _ropesOut.Add(new RopeOut(line, pad.Position, line.From is string from ? PropIndex(from) : -1, Seconds + warn - RopesFirstSeconds, drop.Helicopter is string by ? HelicopterIndex(by) : -1));
            }
        }

        int ropes = _ropesOut.Count - first;
        for (int g = 0; ropes > 0 && g < Guards.All.Count; g++)
        {
            if (!Waits(g, drop.Wave))
            {
                continue;
            }

            int rope = sent % ropes, turn = sent / ropes;
            Guards.BeginDrop(g, first + rope, warn + rope * DropStaggerSeconds + turn * drop.GapSeconds, drop.Hunts);
            sent++;
        }

        if (sent == 0)
        {
            _ropesOut.RemoveRange(first, ropes);
            return 0;
        }

        for (int i = first; i < _ropesOut.Count; i++)
        {
            Foot(_ropesOut[i], out Vector3 top, out _, out _);
            Events.Add(new SimEvent(SimEventKind.DropWarning, i, top, warn));
        }

        if (drop.Message.Length > 0)
        {
            Messages.Add(drop.Message);
        }

        DropsBegun++;
        return sent;
    }

    /// <summary>Whether a man is one of a wave's, and still to be sent.</summary>
    private bool Waits(int guard, int wave) => Guards.All[guard].Wave == wave && Guards.All[guard].Mind == GuardMind.Reserve && !Figures.States[Guards.All[guard].Figure].IsDown;

    /// <summary>Where a rope hangs from now, and the floor under it.</summary>
    private void Foot(RopeOut rope, out Vector3 top, out float floorY, out int room)
    {
        top = rope.Pad with { Y = rope.Line.TopY };
        if (rope.Prop >= 0)
        {
            PropDef from = Level.Props[rope.Prop].Def;
            top = new Vector3((from.Min.X + from.Max.X) / 2f, from.Min.Y, (from.Min.Z + from.Max.Z) / 2f) + State.PropShift[rope.Prop] + rope.Line.Offset;
        }

        // The floor it comes down to: under it, if that is still in the level, or else where it was meant to.
        Vector3 under = new(top.X, rope.Pad.Y + 0.5f, top.Z);
        room = Level.FindRoom(under, rope.Room);
        if (room < 0)
        {
            room = rope.Room >= 0 ? rope.Room : Level.FindRoom(rope.Pad + Vector3.UnitY * 0.5f);
            top = top with { X = rope.Pad.X, Z = rope.Pad.Z };
        }

        rope.Room = room;
        floorY = room >= 0 ? Level.Rooms[room].FloorAt(new Vector2(top.X, top.Z)) : rope.Pad.Y;
    }

    /// <summary>Moves every rope that is out to where it hangs now, and tells the men on it.</summary>
    private void HangRopes()
    {
        for (int i = 0; i < _ropesOut.Count; i++)
        {
            RopeOut rope = _ropesOut[i];
            Foot(rope, out Vector3 top, out float floorY, out int room);
            if (Seconds >= rope.FallsAt && !rope.Cut)
            {
                // It pays out at the speed of anything dropped, and hangs there from then on.
                float fallen = 0.5f * ThrownGravity * (float)((Seconds - rope.FallsAt) * (Seconds - rope.FallsAt)) + 1f;
                float end = rope.Line.HangsAtY is float hangs ? hangs - RopeBelowMetres : floorY + RopeEndMetres;
                DropRopes.Add(new DropRope(top, MathF.Max(end, top.Y - fallen)));
            }

            for (int g = 0; g < Guards.All.Count; g++)
            {
                if (Guards.All[g].Drop != DropStage.None && Guards.All[g].DropLine == i)
                {
                    Guards.SetRope(g, top, floorY, room, !LandingFree(top with { Y = floorY }, g), rope.Line.HangsAtY);
                }
            }
        }
    }

    /// <summary>Whether a rope hangs from a helicopter.</summary>
    private bool HangsFrom(int rope, int helicopter) => rope >= 0 && rope < _ropesOut.Count && _ropesOut[rope].Helicopter == helicopter;

    /// <summary>Whether any man of a helicopter's is still up in it or on his way down.</summary>
    private bool MenOnRopesOf(int helicopter)
    {
        for (int g = 0; g < Guards.All.Count; g++)
        {
            if (Guards.All[g].Drop is DropStage.Above or DropStage.Sliding && HangsFrom(Guards.All[g].DropLine, helicopter))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>A helicopter's ropes are gone, though a man falling from one still falls.</summary>
    private void CutRopesOf(int helicopter)
    {
        foreach (RopeOut rope in _ropesOut)
        {
            rope.Cut |= rope.Helicopter == helicopter;
        }
    }

    private void ReportFallsFromRopes()
    {
        foreach (Vector3 at in Guards.FellFromRope)
        {
            Events.Add(new SimEvent(SimEventKind.BreachLanded, -1, at));
        }

        Guards.FellFromRope.Clear();
        _firstFallAt = _firstFallAt == 0.0 && Guards.LongFalls > 0 ? Seconds : _firstFallAt;
    }

    /// <summary>Whether the first man to fall from a rope over a drop did so at least this long ago (<see cref="RadioCueDef.WhenFallen"/>).</summary>
    private bool FellBefore(float seconds) => _firstFallAt > 0.0 && Seconds >= _firstFallAt + seconds;

    /// <summary>A rope that has been let down, or is about to be.</summary>
    private sealed class RopeOut(DropLine line, Vector3 pad, int prop, double fallsAt, int helicopter)
    {
        public DropLine Line { get; } = line;

        public Vector3 Pad { get; } = pad;

        public int Prop { get; } = prop;

        public double FallsAt { get; } = fallsAt;

        /// <summary>The helicopter it hangs from, or -1.</summary>
        public int Helicopter { get; } = helicopter;

        /// <summary>True once it no longer hangs there.</summary>
        public bool Cut { get; set; }

        public int Room { get; set; } = -1;
    }
}
