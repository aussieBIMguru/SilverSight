using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

// Someone who makes for the way out by themselves (WORKSHOP, R32; LeaverDef): a civilian who, when the
// sim says so, goes as a freed hostage goes, and is gone a moment after getting there.
public sealed partial class People
{
    /// <summary>
    /// Sends a civilian to the way out. Returns false if the figure is not a civilian who can go: a
    /// guard, a hostage, someone dead or already on their way.
    /// </summary>
    /// <param name="figure">The figure's index.</param>
    public bool SendOut(int figure)
    {
        if (PersonOf(figure) is not Person person || person.Def.Role != FigureRole.Civilian || !_figures.States[figure].IsAlive
            || person.State is PersonState.Leaving or PersonState.Safe or PersonState.Dead)
        {
            return false;
        }

        if (person.State == PersonState.Cowering)
        {
            // On the floor just now: they go when they get up.
            person.Before = PersonState.Leaving;
            person.Fleeing = false;
            return true;
        }

        person.State = PersonState.Leaving;
        person.Path.Clear();
        person.ReplanIn = 0f;
        _figures.Play(figure, Idle, 0.2f);
        return true;
    }

    /// <summary>Somebody held, or standing by, runs for the way out and lets no shot stop them (CHAMBERS). False for the dead and those already gone.</summary>
    /// <param name="figure">The figure's index.</param>
    public bool Run(int figure)
    {
        if (PersonOf(figure) is not Person person || !_figures.States[figure].IsAlive || person.State is PersonState.Leaving or PersonState.Safe or PersonState.Dead)
        {
            return false;
        }

        person.Unafraid = true;
        person.State = PersonState.Leaving;
        person.Path.Clear();
        person.ReplanIn = 0f;
        _figures.States[figure].GivesWay = true;
        _figures.Play(figure, Idle, 0.2f);
        if (person.Def.Held is { Says.Length: > 0 } speaks)
        {
            _guards.Spoken.Add(new SpokenLine(SpeakerOf(figure), speaks.Says, _figures.States[figure].Position + System.Numerics.Vector3.UnitY * MouthHeight, Shout: false, Story: true));
        }

        return true;
    }

    /// <summary>Whether a figure has got to the way out and is safe there (or has since gone from the level).</summary>
    public bool IsOut(int figure) => PersonOf(figure) is { State: PersonState.Safe };
}
