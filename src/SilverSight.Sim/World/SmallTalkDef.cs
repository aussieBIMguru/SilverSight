namespace SilverSight.Sim.World;

/// <summary>
/// Idle talk for some of a level's people (EMBASSY play-test: "guests randomly say lines to you if youre
/// near them"): when the player stands near one of them with nothing wrong, they say one of these.
/// </summary>
/// <param name="Who">Ids of the figures who may say them. Civilians only: a guard has his own lines.</param>
/// <param name="Lines">What they may say, a line at a time.</param>
public sealed record SmallTalkDef(string[] Who, string[] Lines);
