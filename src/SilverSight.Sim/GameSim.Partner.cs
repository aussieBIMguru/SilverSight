using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

/// <summary>What somebody who fights beside the player is doing about the job they have (<see cref="PartnerJobDef"/>).</summary>
public enum PartnerDoing
{
    /// <summary>They have none.</summary>
    Nothing,
    /// <summary>There are drone guns to be broken first.</summary>
    WaitsForGuns,
    /// <summary>Going to it.</summary>
    OnTheWay,
    /// <summary>At it.</summary>
    Working,
    /// <summary>There, and shooting.</summary>
    HeldUp,
}

// Somebody who fights beside the player (PartnerDef; HAVEN, R57). They come along the way the player came, a few paces behind;
// they shoot at whoever is nearest; and at a panel they work, and stop when a round finds them or a man gets close. How they
// walk is People.Allies.cs, as for JUNGLE's commandos, and so is how a guard holds a gun on them (Guards.Allies.cs).
public sealed partial class GameSim
{
    /// <summary>How long the partner leaves the work when a round finds them or a man is near, in seconds, and how near is near, in metres. First guesses.</summary>
    public const float PartnerStopsSeconds = 1.6f, PartnerNearMetres = 4f;

    /// <summary>Seconds between two things the partner says about being stopped, and between sending on those who came for them. First guesses.</summary>
    private const float PartnerSaysEverySeconds = 9f, PartnerPressSeconds = 2f;

    /// <summary>How far behind the partner runs harder, and above it does not stop to shoot, in metres; and how fast that is, in metres a second.</summary>
    private const float PartnerBehindMetres = 8f, PartnerRunSpeed = 6.3f;

    /// <summary>Closer than this to the player is no place to stand, in metres.</summary>
    private const float PartnerElbowMetres = 1.2f;

    /// <summary>How near the player a man must be to leave the partner alone, in metres.</summary>
    private const float PartnerLeftForMetres = 5f;

    /// <summary>How far apart the points of the way the player has walked are kept, in metres, and how many.</summary>
    private const float TrailEveryMetres = 0.7f;

    private const int TrailPoints = 64;

    /// <summary>Seconds after the partner is lost that the mission ends.</summary>
    private const float PartnerLostSeconds = 3f;

    /// <summary>How long before they finish somebody off (<see cref="PartnerDef.End"/>) the partner has eyes for nobody else, in seconds; and how nearly the gun must be on them, in radians. First guesses.</summary>
    private const float PartnerEndAimsSeconds = 1.5f, PartnerEndOnTargetRadians = 0.06f;

    private readonly List<Vector3> _trail = new(TrailPoints + 1);
    private readonly HashSet<string> _heldOutByScene = new(StringComparer.Ordinal);
    private Person? _partner;
    private AlliesDef? _partnerFights;
    private float[] _guardAtPartnerIn = [];
    private bool[] _guardSeesPartner = [];
    private bool[]? _jobCalled;
    private int _partnerFigure = -1, _partnerTarget = -1, _partnerWaves, _partnerStopSaid;
    private float _partnerShotIn, _partnerWorked, _partnerPressIn;
    private double _partnerStopUntil, _partnerSaysAt, _partnerEndAt = double.MaxValue;
    private bool _partnerLost, _partnerEnded;

    /// <summary>True once somebody is fighting at the player's side.</summary>
    public bool PartnerIn { get; private set; }

    /// <summary>The figure that is, or −1.</summary>
    public int PartnerFigure => PartnerIn ? _partnerFigure : -1;

    /// <summary>Which of their jobs the partner is on, or −1; how far through it, 0 to 1; and whether they are at it this moment.</summary>
    public int PartnerJob { get; private set; } = -1;

    /// <inheritdoc cref="PartnerJob"/>
    public float PartnerProgress { get; private set; }

    /// <inheritdoc cref="PartnerJob"/>
    public bool PartnerWorking { get; private set; }

    /// <summary>What is to be said of the job they are on just now, for the player to see.</summary>
    public PartnerDoing PartnerDoes { get; private set; }

    /// <summary>What they have left, 0 to 1, on a clearance where they can be hurt; null where nothing hurts them.</summary>
    public float? PartnerHealth => PartnerIn && Level.Def.Mission!.Partner is PartnerDef def && PartnerCanBeHurt(def) ? Math.Clamp(Figures.States[_partnerFigure].Health / def.Health, 0f, 1f) : null;

    /// <summary>How many times the partner has been stopped at the work, and has been brought up from a long way behind.</summary>
    public int PartnerStops { get; private set; }

    /// <inheritdoc cref="PartnerStops"/>
    public int PartnerBroughtUp { get; private set; }

    private void StepPartner(float stepSeconds)
    {
        if (Level.Def.Mission?.Partner is not PartnerDef def || (!PartnerIn && !BringInPartner(def)) || _partnerLost)
        {
            return;
        }

        FigureState body = Figures.States[_partnerFigure];
        if (!body.IsAlive)
        {
            LosePartner(def);
            return;
        }

        if (RampStage != RampStage.None || PlayerDead)
        {
            // On the run to the plane they are the scene's (GameSim.Ramp.cs), and after it they are flying it.
            return;
        }

        if (InJet)
        {
            // In the seat beside the player: what is seen of them there is the jet's (JetView).
            body.Absent = true;
            (PartnerWorking, PartnerDoes) = (false, PartnerDoing.Nothing);
            return;
        }

        NoteTrail();
        PartnerJobDef? job = JobNow(def);
        PadDef? post = job is not null && DronesBroken(job) ? Level.FindPad(job.Pad) : PartnerEndDue(def) ? Level.FindPad(def.End!.Pad) : null;
        bool there = post is not null && Vector2.Distance(Flat(body.Position), Flat(post.Position)) < People.AllyArriveMetres + 0.2f && MathF.Abs(body.Position.Y - post.Position.Y) < 1.2f;
        if (Threatened(body))
        {
            StopPartner(there && job is not null ? job : null);
        }

        PartnerWorking = there && job is not null && Seconds >= _partnerStopUntil;
        PartnerDoes = job is null ? PartnerDoing.Nothing : PartnerWorking ? PartnerDoing.Working : there ? PartnerDoing.HeldUp : post is null ? PartnerDoing.WaitsForGuns : PartnerDoing.OnTheWay;
        People.Pose(_partnerFigure, PartnerWorking ? StoryClips.AtPanel : null);
        SendPartner(def, body, post);
        if (PartnerWorking)
        {
            PartnerWorks(job!, stepSeconds);
        }
        else
        {
            PartnerShoots(def, body, post is null, stepSeconds);
        }

        GuardsAtPartner(def, body, job, stepSeconds);
        StepPartnerEnd(def, there);
    }

    private bool BringInPartner(PartnerDef def)
    {
        if (Captive || Mission.StateOf(def.After) != ObjectiveState.Done || FigureIndex(def.Who) is not (>= 0 and int figure) || People.PersonOf(figure) is not Person person)
        {
            return false;
        }

        (PartnerIn, _partnerFigure, _partner) = (true, figure, person);
        People.BringInAllies(def.Gun, def.Health, helmets: true);
        Figures.States[figure].Unhurt = !PartnerCanBeHurt(def);
        _partnerFights = new AlliesDef([def.Who], def.After) { Gun = def.Gun, RangeMetres = def.RangeMetres, HitChance = def.HitChance, MissSpread = def.MissSpread };
        _guardAtPartnerIn = new float[Guards.All.Count];
        _guardSeesPartner = new bool[Guards.All.Count];
        _jobCalled = new bool[def.Jobs.Length];
        return true;
    }

    private bool PartnerCanBeHurt(PartnerDef def) => def.HurtFrom is string from && Mission.RankOf(Difficulty.Name) >= Mission.RankOf(from);

    private void LosePartner(PartnerDef def)
    {
        _partnerLost = true;
        PartnerWorking = false;
        PartnerDoes = PartnerDoing.Nothing;
        Messages.Add(def.LostWhy);
        (_failsAt, _failsFor) = (Seconds + PartnerLostSeconds, def.LostWhy);
    }

    /// <summary>Where the player has walked, so that somebody can come after them the same way.</summary>
    private void NoteTrail()
    {
        if (!Player.Grounded || (_trail.Count > 0 && Vector3.DistanceSquared(_trail[^1], Player.Position) < TrailEveryMetres * TrailEveryMetres))
        {
            return;
        }

        _trail.Add(Player.Position);
        if (_trail.Count > TrailPoints)
        {
            _trail.RemoveAt(0);
        }
    }

    /// <summary>The point of that way so many metres of walking behind the player.</summary>
    private Vector3 Behind(float metres)
    {
        float along = 0f;
        Vector3 at = Player.Position;
        for (int i = _trail.Count - 1; i >= 0 && along < metres; i--)
        {
            along += Vector3.Distance(at, _trail[i]);
            at = _trail[i];
        }

        return at;
    }

    /// <summary>The first job not done yet, if it is time for it.</summary>
    private PartnerJobDef? JobNow(PartnerDef def)
    {
        for (int i = 0; i < def.Jobs.Length; i++)
        {
            PartnerJobDef job = def.Jobs[i];
            if (_heldOutByScene.Contains(job.Objective) || Mission.StateOf(job.Objective) is ObjectiveState.Done or ObjectiveState.Failed)
            {
                continue;
            }

            if (job.After is string after && Mission.StateOf(after) != ObjectiveState.Done)
            {
                break;
            }

            if (PartnerJob != i)
            {
                (PartnerJob, PartnerProgress, _partnerWorked, _partnerWaves, _partnerStopSaid) = (i, 0f, 0f, 0, 0);
            }

            return job;
        }

        (PartnerJob, PartnerProgress) = (-1, 0f);
        return null;
    }

    private bool DronesBroken(PartnerJobDef job)
    {
        for (int i = 0; i < DroneGunDefs.Length; i++)
        {
            if (Array.IndexOf(job.DroneGuns, DroneGunDefs[i].Id) >= 0 && DroneGunIsThere(DroneGunDefs[i]) && DroneGuns[i].Stage != DroneGunStage.Broken)
            {
                return false;
            }
        }

        return true;
    }

    private bool Threatened(FigureState body)
    {
        for (int g = 0; g < Guards.All.Count; g++)
        {
            if (Guards.CanFight(g) && Vector3.DistanceSquared(Guards.BodyOf(g).Position, body.Position) < PartnerNearMetres * PartnerNearMetres
                && Level.HasClearSight(State, body.Position + Vector3.UnitY * AllyEyeHeight, ChestOf(g), body.Room))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The partner looks up from whatever they are doing and shoots.</summary>
    private void StopPartner(PartnerJobDef? job)
    {
        if (PartnerWorking && job is not null)
        {
            PartnerStops++;
            if (_partnerStopSaid < job.Stopped.Length && Seconds >= _partnerSaysAt)
            {
                // Each once: after that they have said what they had to say about it.
                _partnerSaysAt = Seconds + PartnerSaysEverySeconds;
                PartnerSays(job.Stopped[_partnerStopSaid++]);
            }
        }

        PartnerWorking = false;
        _partnerStopUntil = Seconds + PartnerStopsSeconds;
    }

    private void PartnerSays(string text)
    {
        if (text.Length > 0)
        {
            Guards.Spoken.Add(new SpokenLine(People.SpeakerOf(_partnerFigure), text, Figures.States[_partnerFigure].Position + Vector3.UnitY * CastMouth, Shout: false, Story: true));
        }
    }

    private void SendPartner(PartnerDef def, FigureState body, PadDef? post)
    {
        Person partner = _partner!;
        float gap = Vector3.Distance(body.Position, Player.Position);
        partner.AllySpeed = gap > PartnerBehindMetres ? PartnerRunSpeed : People.RunSpeed;
        partner.AllyFacing = post is PadDef at ? at.YawDegrees * MathF.PI / 180f : null;
        Vector3 goal = post?.Position ?? Behind(def.FollowMetres);
        if (post is null && gap <= def.FollowMetres && Vector3.Distance(goal, Player.Position) < PartnerElbowMetres)
        {
            // Near enough, and the player has hardly moved since they met: there is no way behind to stand on yet, and without this they would stand in the player.
            goal = body.Position;
        }

        if (post is not null || Vector3.DistanceSquared(goal, partner.AllyGoal) > 1f)
        {
            People.SendAlly(partner, goal);
        }

        if (post is null && gap > def.CatchUpMetres && !InSight(body.Position))
        {
            BringUp(def);
        }
    }

    /// <summary>Whether the player is looking at a place, with nothing between.</summary>
    private bool InSight(Vector3 at)
    {
        Vector3 to = at + Vector3.UnitY * AllyChestHeight - ViewEye;
        return Vector3.Dot(to, Player.Forward) > 0.2f * to.Length() && Level.HasLineOfSight(State, ViewEye, ViewEye + to, Player.Room);
    }

    /// <summary>Puts a partner who has been left a long way behind back on the way the player came, nearer, where nobody sees it done.</summary>
    private void BringUp(PartnerDef def)
    {
        for (float metres = def.FollowMetres * 2f; metres < def.CatchUpMetres; metres += TrailEveryMetres * 2f)
        {
            Vector3 at = Behind(metres);
            if (!InSight(at) && Level.FindRoom(at + Vector3.UnitY * 0.5f) is >= 0 and int room)
            {
                Figures.Place(_partnerFigure, at, YawTo(at, Player.Position), room);
                Figures.RememberPlace(_partnerFigure);
                _partner!.Path.Clear();
                _partner.ReplanIn = 0f;
                PartnerBroughtUp++;
                return;
            }
        }
    }

    private void PartnerWorks(PartnerJobDef job, float stepSeconds)
    {
        if (!_jobCalled![PartnerJob])
        {
            _jobCalled[PartnerJob] = true;
            PartnerSays(job.Call);
        }

        _partnerWorked += stepSeconds;
        PartnerProgress = Math.Clamp(_partnerWorked / MathF.Max(1f, Of(job.Seconds)), 0f, 1f);
        while (_partnerWaves < job.Waves.Length && PartnerProgress >= job.Waves[_partnerWaves].Share)
        {
            PartnerWaveDef wave = job.Waves[_partnerWaves++];
            if (wave.Flown)
            {
                continue;
            }

            if (wave.Ropes.Length > 0)
            {
                Drop(new DropDef(wave.Wave, wave.Ropes));
            }
            else
            {
                Guards.SendWave(wave.Wave, Player.Position, Player.Room, Events);
            }
        }

        if (PartnerProgress >= 1f)
        {
            PartnerWorking = false;
            _heldOutByScene.Add(job.Objective);
            if (Level.Def.Mission!.Partner!.Mends)
            {
                Figures.States[_partnerFigure].Health = Level.Def.Mission.Partner.Health;
            }
        }
    }

    private void PartnerShoots(PartnerDef def, FigureState body, bool following, float stepSeconds)
    {
        _partnerShotIn -= stepSeconds;
        if (Tick % AllyLookEverySteps == 0)
        {
            _partnerTarget = NearestGuardFor(body, def.RangeMetres);
        }

        if (_partnerTarget < 0 || !Guards.CanFight(_partnerTarget))
        {
            _partnerTarget = -1;
            return;
        }

        FigureState him = Guards.BodyOf(_partnerTarget);
        if (!following || Vector3.Distance(body.Position, Player.Position) < PartnerBehindMetres)
        {
            People.AimAlly(_partner!, him.Position, Seconds + AllyHoldSeconds);
        }

        if (_partnerShotIn <= 0f)
        {
            _partnerShotIn = def.ShotSeconds * (0.75f + 0.5f * Roll(_partnerFigure, 1));
            AllyFires(_partnerFigure, body, him, _partnerFights!, _partnerFigure);
        }
    }

    /// <summary>The other way: whoever cannot see the player, and about half of those who came for the work, shoot at the partner.</summary>
    private void GuardsAtPartner(PartnerDef def, FigureState body, PartnerJobDef? job, float stepSeconds)
    {
        _partnerPressIn -= stepSeconds;
        bool press = job is not null && _partnerPressIn <= 0f;
        _partnerPressIn = press ? PartnerPressSeconds : _partnerPressIn;
        for (int w = 0; press && w < job!.Waves.Length; w++)
        {
            // Whoever has lost sight of everybody is sent to where the noise is.
            Guards.PressOnWave(job.Waves[w].Wave, body.Position, body.Room);
        }

        for (int g = 0; g < Guards.All.Count; g++)
        {
            _guardAtPartnerIn[g] -= stepSeconds;
            FigureState him = Guards.BodyOf(g);
            bool first = job is not null && g % 2 == 0 && CameFor(job, Guards.All[g].Wave)
                && Vector3.DistanceSquared(him.Position, Player.Position) > PartnerLeftForMetres * PartnerLeftForMetres;
            Guards.SetAllyFirst(g, first);
            if (!Guards.CanFight(g) || (Guards.All[g].SeesPlayer && !first))
            {
                _guardSeesPartner[g] = false;
                continue;
            }

            Vector3 chest = body.Position + Vector3.UnitY * AllyChestHeight;
            if ((Tick + g) % AllyLookEverySteps == 0)
            {
                Vector3 eye = him.Position + Vector3.UnitY * Guards.Tuning.EyeHeight;
                _guardSeesPartner[g] = Vector3.DistanceSquared(eye, chest) < def.RangeMetres * def.RangeMetres && Level.HasClearSight(State, eye, chest, him.Room);
            }

            if (!_guardSeesPartner[g])
            {
                continue;
            }

            Guards.HoldOnAlly(g, body.Position, Seconds + AllyHoldSeconds);
            if (_guardAtPartnerIn[g] <= 0f)
            {
                _guardAtPartnerIn[g] = def.GuardShotSeconds * (0.75f + 0.5f * Roll(g, 2));
                Vector3 muzzle = Guards.MuzzleOf(g);
                Vector3 aim = ShotWay(muzzle, chest, Roll(g, 3) < def.GuardHitChance, def.MissSpread * 2f, g + 50);
                Guards.Shots.Add(new GuardShot(g, muzzle, aim, 0f, Guards.GunOf(g)));
                Events.Add(new SimEvent(SimEventKind.GuardFired, Guards.All[g].Figure, muzzle, 0f, aim, Guards.All[g].Def.Kind != GuardKind.Officer ? 1 : 0));
            }
        }
    }

    private static bool CameFor(PartnerJobDef job, int wave)
    {
        for (int w = 0; w < job.Waves.Length; w++)
        {
            if (job.Waves[w].Wave == wave)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>A round or a blast that is not the player's has reached a figure: whether it is the partner's, and does them no harm. It stops them at their work whether it hurts or not.</summary>
    private bool PartnerSpares(int figure)
    {
        if (figure != PartnerFigure || figure < 0)
        {
            return false;
        }

        PartnerDef def = Level.Def.Mission!.Partner!;
        StopPartner(PartnerJob >= 0 ? def.Jobs[PartnerJob] : null);
        return !PartnerCanBeHurt(def);
    }

    /// <summary>Whether the player has been left with somebody for the partner to finish off.</summary>
    private bool PartnerEndDue(PartnerDef def) =>
        def.End is PartnerEndDef end && !_partnerEnded && Mission.StateOf(end.After) == ObjectiveState.Done && !IsDown(end.Who);

    private void StepPartnerEnd(PartnerDef def, bool there)
    {
        if (!PartnerEndDue(def))
        {
            return;
        }

        PartnerEndDef end = def.End!;
        _partnerEndAt = _partnerEndAt == double.MaxValue ? Seconds + end.Seconds : _partnerEndAt;

        // At the pad the gun is on them all the while, but for anybody else who has to be seen to; and near the end, whoever else there is.
        int who = FigureIndex(end.Who);
        FigureState body = Figures.States[_partnerFigure], him = Figures.States[who];
        bool due = Seconds >= _partnerEndAt, late = Seconds >= _partnerEndAt + PartnerPressSeconds * 2.0;
        if ((there && _partnerTarget < 0) || Seconds >= _partnerEndAt - PartnerEndAimsSeconds)
        {
            People.AimAlly(_partner!, him.Position, Seconds + AllyHoldSeconds);
        }

        // Done on the second if they are there with the gun on them; kept from it somehow, a little after, from wherever they are.
        bool on = MathF.Abs(MathF.IEEERemainder(YawTo(body.Position, him.Position) - body.Yaw, MathF.Tau)) < PartnerEndOnTargetRadians;
        if (!due || (!late && !(there && on)))
        {
            return;
        }

        _partnerEnded = true;
        SureShot(_partnerFigure, who, kills: true);
        PartnerSays(end.Line);
    }

    /// <summary>A shot of the story's: it does not miss, and it is on nobody's record. Whoever fires it is to have been turned to them by then: it used to turn them itself, all at once.</summary>
    private void SureShot(int by, int at, bool kills)
    {
        FigureState shooter = Figures.States[by], him = Figures.States[at];
        Vector3 from = shooter.Position + Vector3.UnitY * AllyMuzzleHeight, chest = him.Position + Vector3.UnitY * AllyChestHeight;
        Vector3 way = Vector3.Normalize(chest - from);
        from += way * 0.45f;
        float metres = Vector3.Distance(from, chest);
        Events.Add(new SimEvent(SimEventKind.GuardFired, by, from, 0f, way, 1));
        Events.Add(new SimEvent(SimEventKind.Tracer, by, from, metres, way, Detail: 1));
        Events.Add(new SimEvent(SimEventKind.BulletHit, at, chest, metres, -way, (int)SurfaceKind.Flesh));
        if (kills)
        {
            him.Unhurt = false;
            Mission.NoteGuardHit(at, Tick);
            Figures.Hurt(at, MarkDamage, Seconds, Events);
        }
    }
}
