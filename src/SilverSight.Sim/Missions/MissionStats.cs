using SilverSight.Sim.Bodies;

namespace SilverSight.Sim.Missions;

/// <summary>
/// What the player did, counted as it happens, for the results page (BRIEF §10): time, shots and where they
/// landed, kills and knock-outs apart, alarms, and whether anyone was harmed who shouldn't have been.
/// </summary>
public sealed class MissionStats
{
    /// <summary>Seconds played, up to the moment the mission ended.</summary>
    public float Seconds { get; internal set; }

    /// <summary>Times the trigger was pulled. A shotgun's nine pellets are one shot.</summary>
    public int Shots { get; internal set; }

    /// <summary>Shots that struck somebody.</summary>
    public int Hits { get; internal set; }

    /// <summary>Hits on a head.</summary>
    public int HeadHits { get; internal set; }

    /// <summary>Hits on a torso.</summary>
    public int BodyHits { get; internal set; }

    /// <summary>Hits on an arm, a leg, or a skirt.</summary>
    public int LimbHits { get; internal set; }

    /// <summary>People the player killed: guards, civilians and hostages. Not practice targets.</summary>
    public int Kills { get; internal set; }

    /// <summary>People the player knocked out, who were not then killed.</summary>
    public int KnockOuts { get; internal set; }

    /// <summary>Times the alarm was raised.</summary>
    public int Alarms { get; internal set; }

    /// <summary>Civilians and hostages the player hurt or killed: people, not hits.</summary>
    public int CiviliansHarmed { get; internal set; }

    /// <summary>Civilians and hostages the player killed. A guard's bullet is not counted here.</summary>
    public int CiviliansKilled { get; internal set; }

    /// <summary>True once a guard has spotted the player for certain.</summary>
    public bool Seen { get; internal set; }

    /// <summary>Hostages who reached safety.</summary>
    public int HostagesSaved { get; internal set; }

    /// <summary>Hostages who died, by anyone's hand.</summary>
    public int HostagesLost { get; internal set; }

    /// <summary>The share of shots that struck somebody, 0 to 1; 0 if none were fired.</summary>
    public float Accuracy => Shots == 0 ? 0f : Hits / (float)Shots;

    /// <summary>True when the mission was done without killing anyone: the results page says so.</summary>
    public bool NoKills => Kills == 0;

    internal void NoteShot(bool struck)
    {
        Shots++;
        Hits += struck ? 1 : 0;
    }

    internal void NoteHit(HitZone zone)
    {
        switch (zone)
        {
            case HitZone.Head:
                HeadHits++;
                break;
            case HitZone.Torso:
                BodyHits++;
                break;
            case HitZone.Limb:
                LimbHits++;
                break;
        }
    }
}
