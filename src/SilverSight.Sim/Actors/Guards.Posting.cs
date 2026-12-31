using SilverSight.Sim.Bodies;
using SilverSight.Sim.Missions;

namespace SilverSight.Sim.Actors;

// Who is on duty at all (SIEGE, R41): men who are only there from a clearance up, and men who take their
// posts part-way through, warned or not.
public sealed partial class Guards
{
    /// <summary>Takes out of the level every guard who is only there on a harder clearance than this one (<see cref="World.GuardDef.From"/>).</summary>
    /// <param name="rank">The clearance's rank, 0 for the easiest.</param>
    internal void LeaveOutBelow(int rank)
    {
        for (int i = 0; i < _guards.Length; i++)
        {
            if (Mission.RankOf(_guards[i].Def.From) > rank)
            {
                CarryAway(i);
                _figures.States[_guards[i].Figure].Absent = true;
            }
        }
    }

    /// <summary>A guard says something he was given to say, loud enough to be heard across a room.</summary>
    internal void SayAloud(int index, string line) => Say(index, line, shout: true);

    /// <summary>
    /// Brings out everyone held in reserve for a wave to stand at their posts with nothing on their minds:
    /// they have not been told of anybody. <see cref="CallOut"/> is the same for men who have.
    /// </summary>
    /// <param name="wave">The <see cref="World.GuardDef.Wave"/> number.</param>
    public void PostUnwarned(int wave)
    {
        for (int i = 0; i < _guards.Length; i++)
        {
            GuardState guard = _guards[i];
            FigureState body = _figures.States[guard.Figure];
            if (guard.Wave != wave || guard.Mind != GuardMind.Reserve || body.IsDown)
            {
                continue;
            }

            body.Absent = false;
            guard.Mind = GuardMind.Post;
        }
    }
}
