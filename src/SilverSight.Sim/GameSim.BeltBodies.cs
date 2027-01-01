using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Bodies on a conveyor (R67; Gavin, 1 Jan 2027: "if bodies move down conveyors if theyre on them ... and if they trip the alarm devices
// too (they should), people tend to keep off them but we can move bodies ourselves"). Somebody who is down goes where the belt goes, off
// its end on to the next or the floor, and a machine that finds them on the way jams the line as it would for the player.
public sealed partial class GameSim
{
    /// <summary>How far in from a belt's sides somebody is laid on it, and how much of a part's thickness a machine feels, in metres. First guesses.</summary>
    private const float LaidInMetres = 0.35f, PartFeltMetres = 0.08f;

    /// <summary>The most a belt's top may be above the feet of whoever lays a body on it, in metres. A first guess.</summary>
    private const float LaysUpMetres = 1.1f;

    /// <summary>How high over the belt the line is that says whether the way along it is open, in metres.</summary>
    private const float AlongBeltMetres = 0.2f;

    private readonly HashSet<(int Machine, int Figure)> _bodyMet = [];

    /// <summary>The belt a figure lies on, by its place in <see cref="BeltsDef.Belts"/>, or −1.</summary>
    public int BeltUnderBody(int figure) => _beltProps is null || !Rides(Figures.States[figure]) ? -1 : BeltUnder(Figures.States[figure].Position);

    /// <summary>Slumped in a seat is not on a belt; shut in a locker or over a shoulder is nowhere.</summary>
    private static bool Rides(FigureState body) => body is { IsDown: true, Stowed: false, Absent: false, DownClip: null };

    /// <summary>Whoever is taken up off the belts may be sent along them again, and counts afresh.</summary>
    private void ForgetMachinesMetBy(int figure) => _bodyMet.RemoveWhere(met => met.Figure == figure);

    /// <summary>After the guards' step and the people's, which note where everybody was: so a body is drawn sliding and not in jumps.</summary>
    private void StepBodiesOnBelts(float stepSeconds)
    {
        if (Level.Def.Belts is not BeltsDef def || _beltProps is null)
        {
            return;
        }

        for (int i = 0; LineRuns && i < Figures.States.Count; i++)
        {
            FigureState body = Figures.States[i];
            int belt = Rides(body) ? BeltUnder(body.Position) : -1;
            if (belt < 0)
            {
                continue;
            }

            CarryBody(i, body, def.Belts[belt].Speed * stepSeconds);
            FeelForBody(def, i, body);
        }
    }

    /// <summary>One step along, unless something bars the way. Past the end they come to rest on whatever is there: another belt, or the floor clear of this one.</summary>
    private void CarryBody(int figure, FigureState body, Vector2 along)
    {
        Vector3 over = body.Position + Vector3.UnitY * AlongBeltMetres, next = over + new Vector3(along.X, 0f, along.Y);
        int room = Level.FindRoom(next, body.Room);
        if (room < 0 || !Level.HasLineOfSight(State, over, next, body.Room))
        {
            return;
        }

        Vector2 plan = new(next.X, next.Z);
        float y = body.Position.Y;
        if (BeltUnder(new Vector3(plan.X, y, plan.Y)) < 0)
        {
            // Held off the end of the belt and anything else that stands there, as a body put down by hand is.
            Vector2 unused = Vector2.Zero;
            float floor = Level.Rooms[room].FloorAt(plan);
            _carryCollider.Gather(Level, State, plan, floor, LyingShape, room, LyingShape.Radius + 0.3f);
            Vector2 clear = _carryCollider.PushOut(Level, plan, floor, LyingShape, ref unused);
            int landed = Level.FindRoom(new Vector3(clear.X, floor + AlongBeltMetres, clear.Y), room);
            if (landed < 0 || BeltUnder(new Vector3(clear.X, y, clear.Y)) >= 0 || !Level.HasLineOfSight(State, over, new Vector3(clear.X, over.Y, clear.Y), body.Room))
            {
                // Nowhere to fall: they lie at the end of it.
                return;
            }

            (plan, room) = (clear, landed);
            y = _carryCollider.SupportHeight(Level, plan, Level.Rooms[room].FloorAt(plan), LyingShape, Level.Rooms[room].FloorAt(plan));
        }

        Figures.Place(figure, new Vector3(plan.X, y, plan.Y), body.Yaw, room);
    }

    /// <summary>Whether a machine has come on any part of somebody lying there. Each of them sets off each machine once, or one left under a press would do it at every stroke.</summary>
    private void FeelForBody(BeltsDef def, int figure, FigureState body)
    {
        bool placed = false;
        for (int m = 0; m < def.Machines.Length; m++)
        {
            BeltMachineDef machine = def.Machines[m];
            Vector3 shift = machine.ShiftAt(_lineClock), middle = (machine.Min + machine.Max) / 2f + shift, half = (machine.Max - machine.Min) / 2f + new Vector3(PartFeltMetres);

            // Nobody is longer than two metres and a bit: most machines are nowhere near.
            Vector2 off = Vector2.Abs(new Vector2(middle.X - body.Position.X, middle.Z - body.Position.Z));
            if (off.X > half.X + 2.2f || off.Y > half.Z + 2.2f || _bodyMet.Contains((m, figure)))
            {
                continue;
            }

            if (!placed)
            {
                Figures.PlaceParts(figure, Seconds, _carryParts);
                placed = true;
            }

            foreach (Matrix4x4 part in _carryParts)
            {
                Vector3 away = Vector3.Abs(part.Translation - middle);
                if (away.X <= half.X && away.Y <= half.Y && away.Z <= half.Z)
                {
                    _bodyMet.Add((m, figure));
                    MeetMachine(def, m, middle, body.Position, body.Room);
                    return;
                }
            }
        }
    }

    /// <summary>Where on a belt a body goes if that is what is at a place, and the player can lift it so high; or null.</summary>
    private (Vector3 At, int Room)? BeltToLayOn(Vector3 at)
    {
        for (int i = 0; _beltProps is not null && i < _beltProps.Length; i++)
        {
            if (_beltProps[i] < 0)
            {
                continue;
            }

            PropDef belt = Level.Props[_beltProps[i]].Def;
            float up = belt.Max.Y - at.Y;
            if (at.X < belt.Min.X || at.X > belt.Max.X || at.Z < belt.Min.Z || at.Z > belt.Max.Z || up > LaysUpMetres || up < -OnBeltMetres)
            {
                continue;
            }

            Vector3 laid = new(Within(at.X, belt.Min.X, belt.Max.X), belt.Max.Y, Within(at.Z, belt.Min.Z, belt.Max.Z)), over = laid + Vector3.UnitY * AlongBeltMetres;
            int room = Level.FindRoom(over, Player.Room);
            if (room >= 0 && Level.HasLineOfSight(State, Player.Eye, over, Player.Room))
            {
                return (laid, room);
            }
        }

        return null;
    }

    private static float Within(float at, float from, float to)
    {
        float margin = MathF.Min(LaidInMetres, (to - from) / 2f);
        return Math.Clamp(at, from + margin, to - margin);
    }
}
