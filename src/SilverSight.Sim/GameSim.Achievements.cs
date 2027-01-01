using SilverSight.Sim.Achievements;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Weapons;

namespace SilverSight.Sim;

// What the achievements (R68) have to be told because nothing else in the sim keeps it: what put each person down, what the
// last shot did, and a handful of things that happened once. None of it changes how anything plays.
public sealed partial class GameSim
{
    private readonly List<int> _shotProps = new(8);
    private HelicopterEnd[]? _heliEnd;
    private bool[]? _tankTouchedByOther;

    /// <summary>The achievements this run has earned, as they are earned.</summary>
    public AchievementWatch Feats { get; }

    /// <summary>What the player's last shot did. Meaningful on the step a <see cref="Core.SimEventKind.ShotFired"/> is raised.</summary>
    internal PlayerShot LastShot { get; set; } = new(string.Empty, 0f, false, false, -1);

    /// <summary>The props that shot landed on.</summary>
    internal IReadOnlyList<int> ShotProps => _shotProps;

    /// <summary>What last hurt the player (<see cref="DeathCauses"/>).</summary>
    internal string LastHurtBy { get; set; } = string.Empty;

    /// <summary>Whether the kettle has been emptied on anybody.</summary>
    internal bool KettleUsed { get; private set; }

    /// <summary>The step at which the camera blinker last found a camera, or −1.</summary>
    internal long BlinkerTick { get; private set; } = -1;

    /// <summary>The guard the cricket sent to look, by place in <see cref="Guards.All"/>, or −1.</summary>
    internal int LuredGuard { get; private set; } = -1;

    /// <summary>How many wrong switches have been thrown in a hack done by ear.</summary>
    internal int HackMistakes => _hackWrong;

    /// <summary>Whether the partner has finished somebody off for the story.</summary>
    internal bool PartnerFinished => _partnerEnded;

    /// <summary>How one of the level's helicopters was brought down.</summary>
    internal HelicopterEnd EndOfHelicopter(int index) => _heliEnd?[index] ?? HelicopterEnd.Other;

    /// <summary>The two men of a snowmobile, by figure (−1 for an empty seat), and whether it was the player who blew it up.</summary>
    internal (int Driver, int Passenger, bool BlownUpByPlayer) SledCrew(int index)
    {
        if (_sledRuns is null)
        {
            return (-1, -1, false);
        }

        Sled sled = _sledRuns[index];
        return (FigureOf(sled.Driver), FigureOf(sled.Passenger), sled.ByPlayer);

        int FigureOf(int guard) => guard >= 0 ? Guards.All[guard].Figure : -1;
    }

    /// <summary>Says what whoever goes down from here on was put down by. Returns what was being said before, to be put back.</summary>
    private Harm Blame(in Harm harm)
    {
        Harm before = Figures.Doing;
        Figures.Doing = harm;
        return before;
    }

    private void NoteLastShot(WeaponDefinition gun, bool struck)
    {
        bool hat = false;
        int head = -1;
        for (int i = 0; i < _shotHitCount; i++)
        {
            hat |= _shotHits[i].Result.Zone == HitZone.Hat;
            head = _shotHits[i].Result.Zone == HitZone.Head ? _shotHits[i].Figure : head;
        }

        LastShot = new PlayerShot(gun.Id, Weapons.LastShotNoiseMetres, struck, hat, head);
    }

    private void NoteHelicopterEnd(int index, HelicopterEnd end)
    {
        _heliEnd ??= new HelicopterEnd[Level.Def.Helicopters.Count];
        _heliEnd[index] = end;
    }

    /// <summary>A helicopter's tank has been hit, and with what: one that nothing but the Crimson 8 ever touched is a feat of its own.</summary>
    private void NoteTankHit(int index)
    {
        _tankTouchedByOther ??= new bool[Level.Def.Helicopters.Count];
        _tankTouchedByOther[index] |= Figures.Doing.With is not ("crimson8" or "crimson8_s");
    }
}
