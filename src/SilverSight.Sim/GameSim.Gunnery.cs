using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Somebody else's mounted guns, worked by looking (GunneryDef; TRIAL, R47. Gavin, 28 Dec 2026: "save quill using
// drone guns that we activate and see through 1 way glass").
public sealed partial class GameSim
{
    private bool _gunsOn, _gunsWoke, _gunsClear, _sparedSaid;
    private int _gunsTarget = -1;

    /// <summary>True once the guns have been switched on, until there is nobody left for them.</summary>
    public bool GunsOn => _gunsOn && !_gunsClear;

    /// <summary>The figure the guns have been given, or −1.</summary>
    public int GunsTarget => _gunsTarget;

    /// <summary>True once nobody the guns were for is left standing.</summary>
    public bool GunsClear => _gunsClear;

    private void PressGuns()
    {
        if (Level.Def.Mission?.Course?.Rescue?.Guns is not GunneryDef guns || !CourseRescueOn)
        {
            Messages.Add("NOTHING HAPPENS");
            return;
        }

        if (!_gunsOn)
        {
            _gunsOn = true;
            Messages.Add("GUNS ON: LOOK AT A MAN");
            SayOnTheAir(guns.OnLine);
        }
    }

    private void StepGunnery(CourseRescueDef rescue)
    {
        if (rescue.Guns is not GunneryDef guns || _gunsClear)
        {
            return;
        }

        int room = Level.RoomIndex(guns.Room), standing = 0;
        for (int i = 0; i < Guards.All.Count; i++)
        {
            FigureState body = Figures.States[Guards.All[i].Figure];
            standing += body.Room == room && !body.IsDown && !body.Absent ? 1 : 0;
        }

        if (standing == 0)
        {
            ClearTheRoom(guns);
            return;
        }

        if (!_gunsOn)
        {
            return;
        }

        int looked = PlayerIn(guns.From) ? LookedAt(guns, room) : -1;
        bool spared = looked >= 0 && Array.IndexOf(guns.Spare, Level.Figures[looked].Def.Id) >= 0;
        if (spared && !_sparedSaid)
        {
            _sparedSaid = true;
            SayOnTheAir(guns.SpareLine);
        }

        if (spared)
        {
            _gunsTarget = -1;
        }
        else if (looked >= 0)
        {
            _gunsTarget = looked;
        }

        // Looking away does not call them off: a man once given is finished with.
        _gunsTarget = _gunsTarget >= 0 && Figures.States[_gunsTarget].IsDown ? -1 : _gunsTarget;
        int fired = 0;
        for (int i = 0; i < Turrets.Count; i++)
        {
            OrderTurret(i, _gunsTarget, fire: true);
            fired += Turrets[i].Shots;
        }

        if (fired > 0 && !_gunsWoke)
        {
            _gunsWoke = true;
            for (int i = 0; i < Guards.All.Count; i++)
            {
                // One who is only here at a harder clearance is not here to be woken.
                if (Figures.States[Guards.All[i].Figure] is { IsDown: false, Absent: false } body && body.Room == room)
                {
                    Guards.EndPerformance(i, Player.Position, Player.Room);
                }
            }
        }
    }

    /// <summary>Whoever in the guns' room is nearest the middle of the player's view, or −1. The glass is no bar: it is glass from this side.</summary>
    private int LookedAt(GunneryDef guns, int room)
    {
        Vector3 eye = ViewEye, aim = Aim.Direction(Player.Yaw, Player.Pitch);
        int best = -1;
        float bestCosine = guns.AimCosine;
        for (int i = 0; i < Figures.States.Count; i++)
        {
            FigureState body = Figures.States[i];
            if (body.Room != room || body.IsDown || body.Absent)
            {
                continue;
            }

            // Anywhere on him will do, head to knees: the nearest point on the line up his middle.
            for (float height = 0.5f; height <= 1.7f; height += 0.3f)
            {
                float cosine = Vector3.Dot(Vector3.Normalize(body.Position + Vector3.UnitY * height - eye), aim);
                if (cosine > bestCosine)
                {
                    (best, bestCosine) = (i, cosine);
                }
            }
        }

        return best;
    }

    private void ClearTheRoom(GunneryDef guns)
    {
        _gunsClear = true;
        _gunsTarget = -1;
        for (int i = 0; i < Turrets.Count; i++)
        {
            OrderTurret(i, -1, fire: false);
        }

        int door = Gear.Devices.DoorNear(Level, guns.Door, Level.Rooms[Level.RoomIndex(guns.Room)].Def.FloorY);
        if (door >= 0)
        {
            State.DoorLocked[door] = State.DoorBarred[door] = false;
            if (Doors.Phase(door) == DoorPhase.Closed)
            {
                Doors.Use(door, Events);
            }
        }

        SayOnTheAir(guns.ClearLine);
    }

    /// <summary>The door to the guns' room is barred from the start of the rescue: the men in there would have to break it down.</summary>
    private void BarTheGunsDoor(GunneryDef guns)
    {
        int door = Gear.Devices.DoorNear(Level, guns.Door, Level.Rooms[Level.RoomIndex(guns.Room)].Def.FloorY);
        if (door >= 0)
        {
            State.DoorLocked[door] = State.DoorBarred[door] = true;
        }
    }
}
