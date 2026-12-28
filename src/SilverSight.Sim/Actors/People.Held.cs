using SilverSight.Sim.Bodies;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

// Hostages with a name, who go to safety by themselves while the player goes on (HeldDef; SIEGE, R41):
// they wait until the way up is clear, and are counted safe once the player has left them to it.
public sealed partial class People
{
    /// <summary>What the screen calls someone who is held: their name, or null where the level gives none.</summary>
    public string? NameOf(int figure) => _level.Figures[figure].Def.Held is { Name.Length: > 0 } held ? held.Name : null;

    /// <summary>
    /// Whether someone freed is still waiting for their floor and those above it to be clear. A man who has
    /// given up for good is no longer in their way; one only held up is.
    /// </summary>
    private bool WaitsForClear(Person person)
    {
        if (person.Def.Held?.ClearFromY is not float from)
        {
            return false;
        }

        for (int i = 0; i < _guards.All.Count; i++)
        {
            GuardState guard = _guards.All[i];
            FigureState body = _figures.States[guard.Figure];
            if (!body.IsDown && !body.Absent && !guard.GaveUpForGood && guard.Mind is not (GuardMind.Reserve or GuardMind.Down) && body.Position.Y > from - FloorSlack)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>How far above their feet someone standing speaks from, in metres.</summary>
    private const float MouthHeight = 1.6f;

    /// <summary>How far under a floor's height still counts as being on it, in metres.</summary>
    private const float FloorSlack = 0.3f;

    /// <summary>
    /// Counts how long the player has been a floor or more away from someone freed who is on their own
    /// way; true once it is long enough to call them safe. A moment back on their floor starts it again.
    /// </summary>
    private bool LeftToIt(Person person, FigureState body, in PlayerSeen player, float stepSeconds)
    {
        bool onTheirWay = person.State == PersonState.Leaving || (person.State == PersonState.Cowering && person.Before == PersonState.Leaving);
        if (!onTheirWay || person.Def.Held is not { AwayMetres: > 0f } held || MathF.Abs(player.Feet.Y - body.Position.Y) < held.AwayMetres)
        {
            person.AwayFor = 0f;
            return false;
        }

        person.AwayFor += stepSeconds;
        return person.AwayFor >= held.AwaySeconds;
    }

    /// <summary>Counts a hostage as safe, and says so.</summary>
    private void CountOneSafe(Person person, List<string> messages)
    {
        HostagesSafe++;
        if (person.Def.Held is { Stays: true } stays)
        {
            messages.Add($"{stays.Name} IS SAFE");
            return;
        }

        // Of those who have somewhere to run to: the ones who bolt their own door are nobody's count but the objective's.
        int safe = 0, of = 0;
        for (int i = 0; i < _people.Length; i++)
        {
            bool counts = _people[i].Def.Role == FigureRole.Hostage && _people[i].Def.Held is not { Stays: true };
            of += counts ? 1 : 0;
            safe += counts && _people[i].State == PersonState.Safe ? 1 : 0;
        }

        messages.Add(person.Def.Held is { Name.Length: > 0 } held ? $"{held.Name} IS SAFE: {safe} OF {of}" : $"HOSTAGE SAFE: {safe} OF {of}");
    }

    /// <summary>What the screen says as someone is freed.</summary>
    private string FreedMessage(Person person)
    {
        string who = NameOf(person.Figure) ?? "HOSTAGE";
        return person.State == PersonState.Following ? $"{who} FREED: THEY WILL FOLLOW YOU"
            : WayOutShut ? $"{who} FREED: THEY WILL WAIT UNTIL THE WAY OUT IS OPEN"
            : WaitsForClear(person) ? $"{who} FREED: CLEAR THE FLOOR AND THEY WILL GO UP"
            : $"{who} FREED: THEY ARE MAKING FOR THE WAY OUT";
    }

    /// <summary>
    /// One captor may hold several people. He turns on one of them, once: from then on none of the
    /// others is the next (R41; before, two hostages with the same captor would have started two counts).
    /// </summary>
    private void WarnedForAll(int captor)
    {
        for (int i = 0; i < _people.Length; i++)
        {
            _people[i].Warned |= _people[i].Captor == captor;
        }
    }
}
