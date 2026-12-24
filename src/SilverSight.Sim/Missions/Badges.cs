using SilverSight.Sim.World;

namespace SilverSight.Sim.Missions;

/// <summary>
/// A commendation a mission can be finished with (R20; Gavin, 24 Dec 2026: "I like the never seen, no
/// kills etc., can they be recorded as achievements or 'badges' against missions"). Each is a condition
/// over what the mission counted. They need not be earned together.
/// </summary>
public enum BadgeKind
{
    /// <summary>No guard spotted you for certain, and no alarm rang.</summary>
    NeverSeen,
    /// <summary>You killed nobody. Knocking out is not killing.</summary>
    NoKills,
    /// <summary>The alarm never rang.</summary>
    NoAlarm,
    /// <summary>You hurt no civilian and no hostage.</summary>
    NoneHarmed,
    /// <summary>The mission's time to beat was beaten.</summary>
    OnTime,
    /// <summary>Every other badge the mission offers, in one run.</summary>
    SilverSight,
}

/// <summary>
/// Which badges a mission offers and which a finished run earned. Pure: it reads the level's data and the
/// mission's count, and keeps nothing.
/// </summary>
public static class Badges
{
    /// <summary>The badges that are conditions of their own, in the order they are shown. <see cref="BadgeKind.SilverSight"/> is not one: it is all of the others.</summary>
    public static IReadOnlyList<BadgeKind> Plain { get; } = [BadgeKind.NeverSeen, BadgeKind.NoKills, BadgeKind.NoAlarm, BadgeKind.NoneHarmed, BadgeKind.OnTime];

    /// <summary>A badge's name as the player is shown it. Each fits eleven letters, for the dossier's columns.</summary>
    public static string NameOf(BadgeKind badge) => badge switch
    {
        BadgeKind.NeverSeen => "Never seen",
        BadgeKind.NoKills => "No kills",
        BadgeKind.NoAlarm => "No alarm",
        BadgeKind.NoneHarmed => "None harmed",
        BadgeKind.OnTime => "On time",
        _ => "SilverSight",
    };

    /// <summary>
    /// The badges up for grabs in a level, <see cref="BadgeKind.SilverSight"/> last: only those that can
    /// be earned there. Worked out from the level's own data, less whatever its mission rules out by name
    /// (<see cref="MissionDef.BadgesNotOffered"/>). A level with no mission offers none.
    /// </summary>
    /// <remarks>
    /// The rules: nothing about going unseen, unheard or bloodless where the mission is to hold a place
    /// against men sent to take it; no "no kills" where someone must be killed; "no alarm" only where
    /// there is an alarm to ring; "none harmed" only where there is someone who is not to be harmed; "on
    /// time" only where there is a time to beat.
    /// </remarks>
    public static IReadOnlyList<BadgeKind> OnOffer(LevelDef level)
    {
        MissionDef? mission = level.Mission;
        List<BadgeKind> offered = [];
        if (mission is null || mission.Objectives.Length == 0)
        {
            return offered;
        }

        bool siege = false, mustKill = false, alarmButton = false, bystanders = false;
        foreach (ObjectiveDef objective in mission.Objectives)
        {
            // Only what is asked at every clearance rules a badge out: one that can be earned at the
            // easiest is on offer, since a case's badges are not kept apart by clearance.
            bool always = Mission.RankOf(objective.From) == 0;
            siege |= always && objective.Kind == ObjectiveKind.Hold;
            if (always && objective.Kind == ObjectiveKind.Eliminate)
            {
                // Someone the mission's staged shot kills is not the player's to kill (VIENNA's contact).
                foreach (string target in objective.Targets)
                {
                    mustKill |= target != mission.Ambush?.Victim;
                }
            }
        }

        foreach (ButtonDef button in level.Buttons)
        {
            alarmButton |= button.Action == ButtonAction.Alarm;
        }

        foreach (FigureDef figure in level.Figures)
        {
            bystanders |= figure.Role != FigureRole.None;
        }

        foreach (BadgeKind badge in Plain)
        {
            bool possible = badge switch
            {
                BadgeKind.NeverSeen => !siege,
                BadgeKind.NoKills => !siege && !mustKill,
                BadgeKind.NoAlarm => !siege && alarmButton,
                BadgeKind.NoneHarmed => bystanders,
                _ => mission.TargetSeconds > 0f,
            };
            if (possible && Array.IndexOf(mission.BadgesNotOffered, badge) < 0)
            {
                offered.Add(badge);
            }
        }

        // One badge alone is not a set worth a badge of its own.
        if (offered.Count > 1 && Array.IndexOf(mission.BadgesNotOffered, BadgeKind.SilverSight) < 0)
        {
            offered.Add(BadgeKind.SilverSight);
        }

        return offered;
    }

    /// <summary>Whether a finished run met one plain badge's condition.</summary>
    public static bool Met(BadgeKind badge, MissionStats stats, float targetSeconds) => badge switch
    {
        BadgeKind.NeverSeen => !stats.Seen && stats.Alarms == 0,
        BadgeKind.NoKills => stats.NoKills,
        BadgeKind.NoAlarm => stats.Alarms == 0,
        BadgeKind.NoneHarmed => stats.CiviliansHarmed == 0,
        BadgeKind.OnTime => targetSeconds > 0f && stats.Seconds <= targetSeconds,
        _ => false,
    };

    /// <summary>
    /// The badges a run earned, of those the level offers; none unless the mission was completed. All of
    /// the plain ones on offer together earn <see cref="BadgeKind.SilverSight"/> as well.
    /// </summary>
    public static IReadOnlyList<BadgeKind> Earned(LevelDef level, Mission mission)
    {
        List<BadgeKind> earned = [];
        if (mission.Outcome != MissionOutcome.Complete)
        {
            return earned;
        }

        IReadOnlyList<BadgeKind> offered = OnOffer(level);
        float target = level.Mission?.TargetSeconds ?? 0f;
        int plain = 0;
        foreach (BadgeKind badge in offered)
        {
            if (badge == BadgeKind.SilverSight)
            {
                continue;
            }

            plain++;
            if (Met(badge, mission.Stats, target))
            {
                earned.Add(badge);
            }
        }

        if (earned.Count == plain && offered.Contains(BadgeKind.SilverSight))
        {
            earned.Add(BadgeKind.SilverSight);
        }

        return earned;
    }
}
