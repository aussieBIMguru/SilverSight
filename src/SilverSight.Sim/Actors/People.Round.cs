using System.Numerics;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

// Civilians with somewhere to be (EMBASSY): a waiter between the kitchen and the buffet, a guest taking
// a turn from the hall to the terrace. They walk a round of pads at a stroll and stand a while at each.
// It is only life: nothing depends on where they are, and a fright stops them like anyone else.
public sealed partial class People
{
    /// <summary>How fast someone on a round walks, in metres a second, and how long they stand at each stop. First guesses.</summary>
    public const float StrollSpeed = 1.25f;

    /// <inheritdoc cref="StrollSpeed"/>
    public const float RoundWaitSeconds = 7f;

    /// <summary>One step of a round: stand out the wait, then walk to the next pad, and turn the way it faces.</summary>
    private void Stroll(Person person, FigureState body, float stepSeconds, List<SimEvent> events)
    {
        if (person.RoundWait > 0f)
        {
            person.RoundWait -= stepSeconds;
            Walk(person, body, 0f, stepSeconds, events);
            return;
        }

        if (person.Path.Done)
        {
            // Arrived, or not yet set out: the next pad, and a wait before going if there is no way to it.
            person.RoundAt = (person.RoundAt + 1) % person.Def.Round.Length;
            PadDef? pad = _level.FindPad(person.Def.Round[person.RoundAt]);
            int room = pad is null ? -1 : _level.RoomIndex(pad.Room);
            if (pad is null || room < 0 || !_planner.Plan(body.Position, body.Room, pad.Position, room, person.Path))
            {
                person.Path.Clear();
                person.RoundWait = RoundWaitSeconds;
                return;
            }
        }

        Walk(person, body, StrollSpeed, stepSeconds, events);
        if (person.Path.Done)
        {
            // There: face the way the pad does, and stand. Each waits a little differently, so two on
            // the same round fall out of step.
            PadDef? here = _level.FindPad(person.Def.Round[person.RoundAt]);
            if (here is not null)
            {
                _figures.Place(person.Figure, body.Position, here.YawDegrees * MathF.PI / 180f, body.Room);
            }

            person.RoundWait = RoundWaitSeconds + person.Figure % 5;
        }
    }
}