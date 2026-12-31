using System.Numerics;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

// Somebody woken in bed (SleepersDef; MANSION, R49): up on the edge of it, on to their feet, and off to the front door.
public sealed partial class People
{
    /// <summary>Seconds it takes to turn out from under the covers, and to be up and running. First guesses.</summary>
    public const float TurnOutSeconds = 0.6f, RiseSeconds = 1.4f;

    private const float SitsUntil = 1.1f;

    /// <summary>
    /// Somebody asleep has been woken: they get out on one side of the bed and run for it.
    /// </summary>
    /// <param name="figure">Whose figure.</param>
    /// <param name="beside">Where their feet come down.</param>
    /// <param name="yaw">Which way they face as they sit on the edge, in radians.</param>
    /// <param name="to">Where they run, one place after another.</param>
    public void Wake(int figure, Vector3 beside, float yaw, PadDef[] to)
    {
        if (PersonOf(figure) is not Person person || person.State != PersonState.Calm)
        {
            return;
        }

        FigureState body = _figures.States[figure];
        _talkOver = true;
        person.Awake = true;
        person.Before = person.State;
        person.State = PersonState.Cowering;
        person.Fleeing = true;
        person.Rising = 0f;
        person.Speed = 0f;
        (person.LayAt, person.LayYaw, person.StandsAt, person.StandsYaw, person.RunsTo) = (body.Position, body.Yaw, beside, yaw, to);

        // Struck from here on, they fall like anybody else.
        body.DownClip = null;
        _figures.Play(figure, Poses.Find("sit"), TurnOutSeconds);
    }

    /// <summary>Whether somebody has been woken, and got up.</summary>
    public bool HasWoken(int figure) => PersonOf(figure) is { Awake: true };

    /// <summary>Sets out for the next place on the way out. False if there is none, or no way to it.</summary>
    private bool NextLeg(Person person, FigureState body) => person.Leg < person.RunsTo.Length && person.RunsTo[person.Leg++] is PadDef next
        && _level.RoomIndex(next.Room) is >= 0 and int room && _planner.Plan(body.Position, body.Room, next.Position, room, person.Path);

    /// <summary>Getting up. True until they are on their feet, with somewhere to run.</summary>
    private bool StepRising(Person person, FigureState body, float stepSeconds)
    {
        if (!person.Awake || person.Rising >= RiseSeconds)
        {
            return false;
        }

        float before = person.Rising;
        person.Rising += stepSeconds;
        float turned = Math.Clamp(person.Rising / TurnOutSeconds, 0f, 1f), eased = turned * turned * (3f - 2f * turned);
        _figures.Place(person.Figure, Vector3.Lerp(person.LayAt, person.StandsAt, eased), person.LayYaw + MathF.IEEERemainder(person.StandsYaw - person.LayYaw, MathF.Tau) * eased, body.Room);
        if (before < SitsUntil && person.Rising >= SitsUntil)
        {
            _figures.Play(person.Figure, Idle, RiseSeconds - SitsUntil);
        }

        if (person.Rising >= RiseSeconds && !NextLeg(person, body))
        {
            // No way out: down on the floor, like anyone else.
            person.Fleeing = false;
            _figures.Play(person.Figure, Cower, 0.2f);
        }

        return true;
    }
}