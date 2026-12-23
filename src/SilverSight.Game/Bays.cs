using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game;

/// <summary>
/// The rules of the rig's test bays: who is on the rig in each, where you start, what you start with, and
/// when a death may be tried again. Kept out of the window's code so a test or a bot starts a bay exactly as
/// the game does.
/// </summary>
public static class Bays
{
    /// <summary>Seconds after dying before a press starts the bay again: long enough not to be an accident.</summary>
    public const float RestartAfterSeconds = 0.5f;

    /// <summary>
    /// Who is on the rig in a bay. The garrison is there only in the <c>guards</c> bay, or when a number of
    /// guards is asked for by hand: the other bays are for trying something else, and a patrol walking in
    /// would get in the way.
    /// </summary>
    /// <param name="bay">The bay's name, or null for the rig's usual start.</param>
    /// <param name="maxGuards">The most guards asked for on the command line; −1 for no such request.</param>
    public static RigGuards GuardsFor(string? bay, int maxGuards) => bay switch
    {
        "ambush" => RigGuards.Ambush,
        "devices" => RigGuards.Wing,
        "guards" => RigGuards.Garrison,
        "all" => RigGuards.All,
        _ => maxGuards >= 0 ? RigGuards.Garrison : RigGuards.None,
    };

    /// <summary>Whether a bay starts you with the armour your difficulty allows: the ones where guards shoot.</summary>
    public static bool StartsArmoured(string? bay) => bay is "guards" or "ambush" or "all";

    /// <summary>Builds the rig for a bay and a time of day.</summary>
    /// <param name="bay">The bay's name, or null.</param>
    /// <param name="time">Day or night.</param>
    /// <param name="maxGuards">Keep the posed targets and this many guards, dropping the rest; −1 keeps everyone.</param>
    /// <param name="problems">Receives anything the builder or the level had trouble with.</param>
    public static Level BuildRig(string? bay, RigTime time, int maxGuards, List<string> problems)
    {
        LevelDef def = HalcyonRig.Build(time, out IReadOnlyList<string> builderProblems, guards: GuardsFor(bay, maxGuards));
        if (maxGuards >= 0)
        {
            int kept = 0;
            def = def with { Figures = [.. def.Figures.Where(figure => figure.Guard is null || kept++ < maxGuards)] };
        }

        Level level = Level.Build(def);
        problems.AddRange(builderProblems);
        problems.AddRange(level.Problems);
        return level;
    }

    /// <summary>The pad a bay starts at: its own, or the rig's usual start if there is no bay of that name.</summary>
    /// <param name="level">The level.</param>
    /// <param name="bay">The bay's name, or null.</param>
    /// <param name="found">False when a bay was named and the level has no pad for it.</param>
    public static string StartPad(Level level, string? bay, out bool found)
    {
        string pad = bay is null ? HalcyonRig.StartPad : $"bay.{bay}";
        found = level.FindPad(pad) is not null;
        return found ? pad : HalcyonRig.StartPad;
    }

    /// <summary>
    /// A fresh sim at a bay's start. Every bay starts with every weapon: these are test bays, and each one
    /// should be to hand in all of them (D-115).
    /// </summary>
    /// <param name="level">The rig, built for this bay.</param>
    /// <param name="bay">The bay's name, or null.</param>
    /// <param name="difficulty">The difficulty.</param>
    /// <param name="seed">The sim's seed: the same seed and the same commands give the same run.</param>
    public static GameSim NewSim(Level level, string? bay, Difficulty difficulty, uint seed = 1)
    {
        GameSim sim = GameSim.AtPad(level, StartPad(level, bay, out _), difficulty: difficulty, seed: seed, loadout: Arsenal.Everything);
        Equip(sim, bay);
        return sim;
    }

    /// <summary>
    /// A fresh sim with the player standing somewhere other than the bay's start: for swapping day and
    /// night where you stand. The same difficulty, weapons and armour as the bay gives.
    /// </summary>
    public static GameSim NewSimAt(Level level, string? bay, Difficulty difficulty, N.Vector3 position, float yaw)
    {
        GameSim sim = new(level, position, yaw, loadout: Arsenal.Everything, difficulty: difficulty);
        Equip(sim, bay);
        return sim;
    }

    /// <summary>
    /// Whether a bay should start again: the player is down, has been for a moment, and something has been
    /// freshly pressed. Held is not pressed: dying with the trigger down must not skip the fall.
    /// </summary>
    public static bool ShouldRestart(GameSim sim, bool freshPress) =>
        sim.PlayerDead && sim.DeadSeconds > RestartAfterSeconds && freshPress;

    private static void Equip(GameSim sim, string? bay)
    {
        if (StartsArmoured(bay))
        {
            sim.Vitals.AddArmour(sim.Difficulty.StartArmour);
        }
    }
}
