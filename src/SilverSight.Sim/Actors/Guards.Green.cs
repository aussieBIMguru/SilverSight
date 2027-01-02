using SilverSight.Sim.Core;

namespace SilverSight.Sim.Actors;

// People who have not done this before (GuardDef.YieldsAfter; COMMAND's recruits, R69): they fight until enough of those beside them are down.
public sealed partial class Guards
{
    /// <summary>How often each of them looks round, in steps, and how far he sees what has become of the others, in metres. First guesses.</summary>
    private const int LooksRoundEverySteps = 15;

    /// <inheritdoc cref="LooksRoundEverySteps"/>
    private const float LooksRoundMetres = 16f;

    /// <summary>Whether he has had enough, and throws his gun down. He has to know what he is up against, and nobody does it from across the building.</summary>
    private bool LosesHeart(int index, List<SimEvent> events)
    {
        GuardState guard = _guards[index];
        if (guard.Def.YieldsAfter <= 0 || !guard.HasSpotted || !guard.Armed || (_steps + index * 5) % LooksRoundEverySteps != 0)
        {
            return false;
        }

        FigureState body = _figures.States[guard.Figure];
        int down = 0;
        for (int i = 0; i < _guards.Length; i++)
        {
            FigureState other = _figures.States[_guards[i].Figure];
            down += i != index && other.IsDown && !other.Absent && other.Room == body.Room
                && System.Numerics.Vector3.DistanceSquared(other.Position, body.Position) < LooksRoundMetres * LooksRoundMetres ? 1 : 0;
        }

        if (down < guard.Def.YieldsAfter || !GivesUp(index, events))
        {
            return false;
        }

        guard.GaveUpForGood = true;
        Say(index, Pick(GuardLines.HandsUp), shout: false);
        return true;
    }
}
