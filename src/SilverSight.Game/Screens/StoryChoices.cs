using SilverSight.Sim;
using SilverSight.Sim.Levels;

namespace SilverSight.Game.Screens;

/// <summary>
/// The two choices the story remembers (STORY.md, missions 11, 15 and 16): whether Ellery was taken alive
/// on the mountain, and whether Corvane was let go after the duel. A mission reports what its run did
/// (<see cref="Made"/>), the personnel file keeps it (<see cref="PersonnelFile.WithChoice"/>), and the last
/// mission is started with whatever help they earned (<see cref="BayFor"/>). Neither is ever needed to win.
/// </summary>
public static class StoryChoices
{
    /// <summary>The names the choices are kept under in a save file. Never change them.</summary>
    public const string ElleryAlive = "choice.ellery_alive", CorvaneSpared = "choice.corvane_spared";

    /// <summary>What a finished run chose, for the missions that have a choice; empty for the rest.</summary>
    public static List<(string Name, bool Made)> Made(GameSim sim)
    {
        List<(string Name, bool Made)> made = [];
        if (sim.Level.Def.Mission?.Duel is { Withdraws: false })
        {
            // (A duellist who withdraws is nobody the player could have let go: UNDERWORKS has no choice to keep.)
            made.Add((CorvaneSpared, sim.DuelSpared));
        }

        for (int i = 0; i < sim.Level.Figures.Count; i++)
        {
            // Ellery is only ever in the dome: alive at the end is taken alive.
            if (sim.Level.Figures[i].Def.Id == Summit.Ellery && sim.Level.Def.Mission?.Title == "Summit")
            {
                made.Add((ElleryAlive, sim.Figures.States[i].IsAlive));
            }
        }

        return made;
    }

    /// <summary>
    /// The bay a case is played in for this file, where the story's choices change it: COUNTDOWN with
    /// Ellery's code, Corvane's open door, both or neither. Null for every other case.
    /// </summary>
    public static string? BayFor(CaseEntry entry, PersonnelFile file)
    {
        if (entry.Source != CaseSource.Campaign || entry.Level != SilverSight.Sim.Levels.Countdown.Bay)
        {
            return null;
        }

        bool ellery = file.HasFound(IdOf(Summit.Bay), ElleryAlive), corvane = file.HasFound(IdOf(Lair.Bay), CorvaneSpared);
        return ellery && corvane ? SilverSight.Sim.Levels.Countdown.BothBay
            : ellery ? SilverSight.Sim.Levels.Countdown.ElleryBay
            : corvane ? SilverSight.Sim.Levels.Countdown.CorvaneBay
            : SilverSight.Sim.Levels.Countdown.Bay;
    }

    private static string IdOf(string level)
    {
        foreach (CaseEntry entry in Cases.Campaign)
        {
            if (entry.Level == level)
            {
                return entry.Id;
            }
        }

        return string.Empty;
    }
}
