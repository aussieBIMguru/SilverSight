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
        // The platform is its own level, always at night; every other bay is a part of the first rig.
        LevelDef def = bay == PlatformRig.Bay ? PlatformRig.Build(out IReadOnlyList<string> builderProblems)
            : bay == Barracks.Bay ? Barracks.Build(out builderProblems)
            : bay == Train.Bay ? Train.Build(out builderProblems)
            : bay == Vienna.Bay ? Vienna.Build(out builderProblems)
            : bay == Safehouse.Bay ? Safehouse.Build(out builderProblems)
            : bay == Embassy.Bay ? Embassy.Build(out builderProblems)
            : bay == Archive.Bay ? Archive.Build(out builderProblems)
            : bay == Jungle.Bay ? Jungle.Build(out builderProblems)
            : bay == Tower.Bay ? Tower.Build(out builderProblems)
            : bay == Prison.Bay ? Prison.Build(out builderProblems)
            : bay == Summit.Bay ? Summit.Build(out builderProblems)
            : bay == Caves.Bay || Caves.StageBays.Contains(bay) ? Caves.Build(out builderProblems)
            : bay == Shipyard.Bay || bay == Shipyard.LampBay ? Shipyard.Build(out builderProblems)
            : bay is not null && SilverSight.Sim.Levels.Countdown.Bays.Contains(bay) ? SilverSight.Sim.Levels.Countdown.Build(out builderProblems, bay)
            : bay == Workshop.Bay ? Workshop.Build(out builderProblems)
            : bay == Freighter.Bay || Freighter.StageBays.Contains(bay) ? Freighter.Build(out builderProblems)
            : bay == Lair.Bay || Lair.StageBays.Contains(bay) ? Lair.Build(out builderProblems)
            : bay == Siege.Bay ? Siege.Build(out builderProblems)
            : bay == Streets.Bay ? Streets.Build(out builderProblems)
            : bay == Raid.Bay ? Raid.Build(out builderProblems)
            : bay == Chambers.Bay ? Chambers.Build(out builderProblems)
            : bay == Subway.Bay ? Subway.Build(out builderProblems)
            : bay == Trial.Bay ? Trial.Build(out builderProblems)
            : bay == Quarry.Bay ? Quarry.Build(out builderProblems)
            : bay == Mansion.Bay ? Mansion.Build(out builderProblems)
            : bay == Underworks.Bay ? Underworks.Build(out builderProblems)
            : bay == Airport.Bay ? Airport.Build(out builderProblems)
            : bay is Plane.Bay or Plane.GrenadeBay ? Plane.Build(out builderProblems, bay == Plane.GrenadeBay)
            : bay == Retreat.Bay ? Retreat.Build(out builderProblems)
            : bay == Escape.Bay ? Escape.Build(out builderProblems)
            : bay == Fortress.Bay ? Fortress.Build(out builderProblems)
            : bay == Surface.Bay ? Surface.Build(out builderProblems)
            : bay == Haven.Bay ? Haven.Build(out builderProblems)
            : bay == Rescue.Bay ? Rescue.Build(out builderProblems)
            : bay == Carrier.Bay || Carrier.StageBays.Contains(bay) ? Carrier.Build(out builderProblems)
            : bay == Factory.Bay || Factory.StageBays.Contains(bay) ? Factory.Build(out builderProblems)
            : bay == Command.Bay || Command.StageBays.Contains(bay) ? Command.Build(out builderProblems)
            : bay == ArmouryBay.Bay ? ArmouryBay.Build(out builderProblems)
            : bay == ProvingBay.Bay ? ProvingBay.Build(out builderProblems)
            : bay == JetBay.Bay ? JetBay.Build(out builderProblems)
            : bay == BeltsBay.Bay ? BeltsBay.Build(out builderProblems)
            : bay == PickupsBay.Bay ? PickupsBay.Build(out builderProblems)
            : bay == TracksBay.Bay ? TracksBay.Build(out builderProblems)
            : bay == BlackoutBay.Bay ? BlackoutBay.Build(out builderProblems)
            : bay is TwinsBay.Bay or TwinsBay.YangBay ? TwinsBay.Build(out builderProblems, yangAlone: bay == TwinsBay.YangBay)
            : bay == WiringBay.Bay ? WiringBay.Build(out builderProblems)
            : Ending.TryParse(bay, out EndingScene scene, out EndingFacts facts) ? Ending.Build(scene, facts, out builderProblems)
            : HalcyonRig.Build(time, out builderProblems, guards: GuardsFor(bay, maxGuards));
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
        GameSim sim = GameSim.AtPad(level, StartPad(level, bay, out _), difficulty: difficulty, seed: seed, loadout: LoadoutOf(level, difficulty));
        Equip(sim, bay);
        return sim;
    }

    /// <summary>
    /// The seed to play a level with: a new one each time where who is wanted is drawn anew (AIRPORT), and the usual one for every
    /// other, which have been played and passed as they are.
    /// </summary>
    /// <param name="level">The level.</param>
    /// <param name="repeatable">True for a picture or a bench, which always get the usual one so that two can be compared.</param>
    public static uint SeedFor(Level level, bool repeatable) =>
        repeatable || level.Def.Mission?.Hunt is null ? 1u : (uint)Random.Shared.Next(1, int.MaxValue);

    /// <summary>
    /// A fresh sim with the player standing somewhere other than the bay's start: for swapping day and
    /// night where you stand. The same difficulty, weapons and armour as the bay gives.
    /// </summary>
    public static GameSim NewSimAt(Level level, string? bay, Difficulty difficulty, N.Vector3 position, float yaw)
    {
        GameSim sim = new(level, position, yaw, loadout: LoadoutOf(level, difficulty), difficulty: difficulty);
        sim.PassOpeningScene();
        Equip(sim, bay);
        return sim;
    }

    /// <summary>
    /// What you start a level with: the weapons its mission issues, in its order, or every weapon there is
    /// if it issues none (a test bay). A knife or grenades come in the number the mission says.
    /// </summary>
    /// <param name="level">The level.</param>
    /// <param name="difficulty">The clearance: some things are issued only up to one, and left in the level above it. Null for everything.</param>
    public static IReadOnlyList<WeaponDefinition> LoadoutOf(Level level, Difficulty? difficulty = null)
    {
        if (level.Def.Mission?.StartsUnarmed == true)
        {
            return [];
        }

        LoadoutItem[] issued = level.Def.Mission?.Loadout ?? [];
        if (issued.Length == 0)
        {
            // A test bay with no mission has every gun there is, the later ones on keys 8 and 9 (R35);
            // a mission that names no loadout keeps the first seven, as it always had.
            return level.Def.Mission is null ? Arsenal.All : Arsenal.Everything;
        }

        issued = [.. issued.Where(item => difficulty is null || item.IssuedAt(difficulty))];
        if (issued.Length == 0)
        {
            // Everything it issues is left in the level at this clearance (RESCUE on Covert Agent): empty hands, and not a test bay's armful.
            return [];
        }

        List<WeaponDefinition> loadout = [];
        foreach (LoadoutItem item in issued)
        {
            if (Arsenal.Find(item.Weapon) is WeaponDefinition weapon)
            {
                WeaponDefinition given = Arsenal.Issued(weapon, item.Count);
                if (item.Spare is int spare)
                {
                    given = given with { StartingReserve = spare };
                }

                loadout.Add(item.FormLocked ? given with { FormLocked = true } : given);
            }
        }

        return loadout.Count > 0 ? loadout : Arsenal.Everything;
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
