using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Missions;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

/// <summary>What has become of somebody wanted.</summary>
public enum WantedStage
{
    /// <summary>Somewhere in the crowd, and nobody has put a name to them.</summary>
    About,
    /// <summary>Known: staff are to come for them.</summary>
    Known,
    /// <summary>Staff are on their way.</summary>
    Approached,
    /// <summary>They are being spoken to.</summary>
    Spoken,
    /// <summary>They are being led away.</summary>
    Led,
    /// <summary>Gone from the level.</summary>
    Gone,
    /// <summary>They have shot their way out and are running (GameSim.Runner.cs).</summary>
    Loose,
}

// People to be found in a crowd (HuntDef; AIRPORT). The radar and the scanner are in GameSim.Radar.cs, the one who runs in
// GameSim.Runner.cs; here are the public, and the staff who come for whoever is known.
public sealed partial class GameSim
{
    /// <summary>How fast staff walk up to somebody, and lead them off, in metres a second. First guesses.</summary>
    public const float OfficerSpeed = 2.7f, LedSpeed = 1.7f;

    /// <summary>How near they come before the one they want stops for them, and before anything is said, in metres.</summary>
    public const float HailMetres = 6f, SpeakMetres = 1.7f;

    /// <summary>Seconds until the answer, and until they walk; and the longest any part of it may take before it happens anyway.</summary>
    public const float ReplySeconds = 3.2f, LeaveSeconds = 5.4f, StageLimitSeconds = 32f;

    /// <summary>The longest anybody is led, in seconds: long enough to walk the length of a terminal, so that nobody goes out like a light half way.</summary>
    public const float LedLimitSeconds = 90f;

    private int[]? _wanted;
    private int[][]? _officers;
    private int[] _security = [];
    private WantedStage[] _wantedStage = [];
    private double[] _wantedSince = [];
    private bool[] _wantedReplied = [];
    private float _gunSeen;
    private double _publicEndsAt = double.PositiveInfinity;
    private string _publicWhy = string.Empty;
    private bool _publicOver;

    private HuntDef? Hunt => Level.Def.Mission?.Hunt;

    /// <summary>True while the player is among the public, where a weapon ends the mission.</summary>
    public bool InPublic => Hunt is not null && !_publicOver;

    /// <summary>True once the one who runs has fired: whatever the player had to keep to among the public, they kept to.</summary>
    public bool PublicIsOver => _publicOver;

    /// <summary>True once the public has been frightened by the player, or security has them: the mission ends a moment later.</summary>
    public bool PublicBroken { get; private set; }

    /// <summary>How sure security is that the player is worth a word, 0 to 1.</summary>
    public float Suspicion { get; private set; }

    /// <summary>How many of those wanted are known.</summary>
    public int WantedKnown { get; private set; }

    /// <summary>What has become of somebody wanted, by their place in the mission's list.</summary>
    public WantedStage WantedNow(int wanted) => wanted >= 0 && wanted < _wantedStage.Length ? _wantedStage[wanted] : WantedStage.About;

    /// <summary>One step of the hunt.</summary>
    /// <param name="triggerHeld">Whether the trigger is held, for the scanner.</param>
    /// <param name="stepSeconds">Length of the step.</param>
    private void StepHunt(bool triggerHeld, float stepSeconds)
    {
        if (Hunt is not HuntDef hunt)
        {
            return;
        }

        if (_wanted is null)
        {
            SetUpHunt(hunt);
        }

        if (PublicBroken)
        {
            if (Seconds >= _publicEndsAt)
            {
                Mission.EndFailed(_publicWhy);
            }

            ScanPrompt = UsePrompt.None;
            return;
        }

        if (PlayerDead)
        {
            return;
        }

        Suspicion = MathF.Max(0f, Suspicion - stepSeconds / hunt.ForgetSeconds);
        StepRadar(hunt, triggerHeld, stepSeconds);
        if (!_publicOver)
        {
            WatchThePublic(hunt, stepSeconds);
        }
        else if (Mission.Stats.CiviliansHarmed > 0 && !Boarded)
        {
            // The same end as in the halls, and told there and then: not at the top of the ramp five minutes later.
            PublicBroken = true;
            _publicWhy = "YOU HURT SOMEBODY";
            _publicEndsAt = Seconds + hunt.EndsAfterSeconds;
        }

        StepLast(hunt);
        for (int i = 0; i < hunt.Wanted.Length && !PublicBroken; i++)
        {
            StepWanted(hunt, i);
        }

        StepRunner(hunt, stepSeconds);
    }

    private void SetUpHunt(HuntDef hunt)
    {
        _wanted = PickWanted(hunt);
        _officers = [.. hunt.Wanted.Select(wanted => wanted.Officers.Select(FigureIndex).Where(figure => figure >= 0).ToArray())];
        _security = [.. hunt.Security.Select(FigureIndex).Where(figure => figure >= 0)];
        _wantedStage = new WantedStage[hunt.Wanted.Length];
        _wantedSince = new double[hunt.Wanted.Length];
        _wantedReplied = new bool[hunt.Wanted.Length];

        // One who had been frightened by a glimpse of a gun would crouch or run for good, and could never be scanned.
        foreach (Person person in People.All)
        {
            person.Unafraid |= Array.IndexOf(_wanted, person.Figure) >= 0;
        }

        SetUpRadar(hunt);
    }

    /// <summary>A weapon where somebody can see it, a shot, or anybody hurt: any of them sends the whole place running.</summary>
    private void WatchThePublic(HuntDef hunt, float stepSeconds)
    {
        if (Mission.Stats.CiviliansHarmed > 0)
        {
            FrightenThePublic(hunt, "YOU HURT SOMEBODY");
            return;
        }

        // He has a pistol out himself: whoever goes for their own in the second before he fires has done the right thing.
        if (_runnerDrawn)
        {
            return;
        }

        if (People.ShotsHeard > 0)
        {
            FrightenThePublic(hunt, "YOU FIRED IN A CROWDED AIRPORT");
            return;
        }

        // Out of its case or on its way out of it; a scanner or a shut suitcase is nothing.
        bool gun = Weapons.OpeningAGun || (Weapons.Phase != WeaponPhase.Holstered && Weapons.Current?.Definition.Kind is WeaponKind.Gun or WeaponKind.Knife or WeaponKind.Grenade or WeaponKind.Sword);
        _gunSeen = gun && GunIsSeen(hunt.GunSeenMetres) ? _gunSeen + stepSeconds : MathF.Max(0f, _gunSeen - stepSeconds);
        if (_gunSeen >= hunt.GunSeenSeconds)
        {
            FrightenThePublic(hunt, "SOMEBODY SAW THE GUN");
        }
    }

    /// <summary>Whether anybody near enough, and not looking the other way, has a clear line to what is in the player's hands.</summary>
    private bool GunIsSeen(float metres)
    {
        IReadOnlyList<Person> people = People.All;
        for (int i = 0; i < people.Count; i++)
        {
            FigureState body = Figures.States[people[i].Figure];
            if (body.IsDown || body.Absent)
            {
                continue;
            }

            Vector3 eyes = body.Position + Vector3.UnitY * 1.6f, to = ViewEye - eyes;
            float distance = to.Length();
            Vector3 facing = new(-MathF.Sin(body.Yaw), 0f, -MathF.Cos(body.Yaw));
            if (distance < metres && Vector3.Dot(to, facing) > -0.2f * distance && Level.HasClearSight(State, ViewEye, eyes, Player.Room))
            {
                return true;
            }
        }

        return false;
    }

    private void FrightenThePublic(HuntDef hunt, string why)
    {
        People.Panic(Player.Position);
        Events.Add(new SimEvent(SimEventKind.CrowdPanicked, -1, Player.Position));
        EndInPublic(hunt, why);
    }

    /// <summary>Ends the mission a moment from now, with the objective about the public failed and the reason kept for the screen.</summary>
    private void EndInPublic(HuntDef hunt, string why)
    {
        PublicBroken = true;
        _publicWhy = why;
        _publicEndsAt = Seconds + hunt.EndsAfterSeconds;
        foreach (ObjectiveDef objective in Level.Def.Mission!.Objectives)
        {
            if (objective is { Kind: ObjectiveKind.Avoid, Rule: AvoidRule.Public })
            {
                Mission.FailByClock(this, objective.Id, why);
            }
        }
    }

    /// <summary>Too many wrong faces: whoever is nearest in security comes over, and that is that.</summary>
    private void Caught(HuntDef hunt)
    {
        int nearest = -1;
        float best = float.MaxValue;
        foreach (int figure in _security)
        {
            FigureState body = Figures.States[figure];
            float distance = Vector3.DistanceSquared(body.Position, Player.Position);
            if (!body.IsDown && !body.Absent && distance < best)
            {
                (nearest, best) = (figure, distance);
            }
        }

        if (nearest >= 0)
        {
            Say(Level.Figures[nearest].Def.Id, hunt.CaughtLine);
            People.Tell(nearest, Player.Position, OfficerSpeed * 1.5f);
        }

        EndInPublic(hunt, "SECURITY WANTED A WORD WITH YOU");
    }

    private void StepWanted(HuntDef hunt, int index)
    {
        int figure = _wanted![index];
        if (figure < 0)
        {
            return;
        }

        WantedDef wanted = hunt.Wanted[index];
        FigureState body = Figures.States[figure];
        int[] officers = _officers![index];
        double since = Seconds - _wantedSince[index];
        switch (_wantedStage[index])
        {
            case WantedStage.Known:
                // The last of them is left until the others are out of it, whatever order they were found in.
                if (index == hunt.Wanted.Length - 1 && hunt.Runner is not null && !OthersTaken(index))
                {
                    return;
                }

                foreach (int officer in officers)
                {
                    Figures.States[officer].Absent = false;
                }

                Become(index, WantedStage.Approached);
                break;

            case WantedStage.Approached:
                float nearest = float.MaxValue;
                for (int i = 0; i < officers.Length; i++)
                {
                    FigureState officer = Figures.States[officers[i]];
                    float gap = Vector3.Distance(officer.Position, body.Position);
                    nearest = MathF.Min(nearest, gap);
                    if (gap <= SpeakMetres)
                    {
                        People.Stand(officers[i], body.Position);
                    }
                    else if (Tick % 20 == 0)
                    {
                        // Beside them and not on top of them, one at each shoulder.
                        Vector3 aside = new(i % 2 == 0 ? 0.6f : -0.6f, 0f, i % 2 == 0 ? 0.9f : 0.9f);
                        if (!People.Tell(officers[i], body.Position + aside, OfficerSpeed))
                        {
                            People.Tell(officers[i], body.Position, OfficerSpeed);
                        }
                    }
                }

                if (nearest < HailMetres && officers.Length > 0)
                {
                    People.Stand(figure, Figures.States[officers[0]].Position);
                }

                if (nearest <= SpeakMetres || since > StageLimitSeconds)
                {
                    foreach (int officer in officers)
                    {
                        People.Stand(officer, body.Position);
                    }

                    Say(wanted.Officers.Length > 0 ? wanted.Officers[0] : string.Empty, wanted.Line);
                    Become(index, WantedStage.Spoken);
                }

                break;

            case WantedStage.Spoken when hunt.Runner is RunnerDef runner && index == hunt.Wanted.Length - 1:
                BreakLoose(runner, index, figure, officers, (float)since);
                break;

            case WantedStage.Spoken:
                if (!_wantedReplied[index] && since >= ReplySeconds)
                {
                    _wantedReplied[index] = true;
                    Say(Level.Figures[figure].Def.Id, wanted.Reply);
                }

                if (since < LeaveSeconds)
                {
                    break;
                }

                if (Level.FindPad(wanted.LeaveBy) is PadDef pad)
                {
                    People.Tell(figure, pad.Position, LedSpeed);
                    for (int i = 0; i < officers.Length; i++)
                    {
                        People.Tell(officers[i], pad.Position, LedSpeed);
                    }
                }

                Become(index, WantedStage.Led);
                break;

            case WantedStage.Led:
                bool there = Level.FindPad(wanted.LeaveBy) is not PadDef gone || Vector3.Distance(body.Position, gone.Position) < 1f;
                if (there || since > LedLimitSeconds)
                {
                    body.Absent = true;
                    foreach (int officer in officers)
                    {
                        Figures.States[officer].Absent = true;
                    }

                    Become(index, WantedStage.Gone);
                }

                break;
        }
    }

    private bool OthersTaken(int but)
    {
        for (int i = 0; i < _wantedStage.Length; i++)
        {
            if (i != but && _wantedStage[i] is not (WantedStage.Led or WantedStage.Gone))
            {
                return false;
            }
        }

        return true;
    }

    private void Become(int index, WantedStage stage)
    {
        _wantedStage[index] = stage;
        _wantedSince[index] = Seconds;
    }
}
