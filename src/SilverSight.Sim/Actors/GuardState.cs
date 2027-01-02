using System.Numerics;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

/// <summary>What a guard is doing. Every state has a way out (ENGINE §7).</summary>
public enum GuardMind
{
    /// <summary>Walking to the next pad of his route.</summary>
    Patrol,
    /// <summary>Standing at a pad: waiting, with the odd habit.</summary>
    Post,
    /// <summary>Stopped to talk to another guard.</summary>
    Chat,
    /// <summary>Noticed something: stopped, head turned towards it.</summary>
    Curious,
    /// <summary>Going to look at where he saw or heard something, gun half raised.</summary>
    Investigate,
    /// <summary>Lost you: checking places nearby.</summary>
    Search,
    /// <summary>Has seen you. In R5 he follows and keeps his gun on you; in R6 he fights.</summary>
    Spotted,
    /// <summary>Kneeling over a body or a sleeper he has found.</summary>
    CheckBody,
    /// <summary>Running for the nearest alarm button.</summary>
    RunForAlarm,
    /// <summary>Hands up, held at gunpoint.</summary>
    HandsUp,
    /// <summary>Waiting out of sight for the alarm: one of a wave. Sees and hears nothing until it rings.</summary>
    Reserve,
    /// <summary>Going to pick up the gun that was shot out of his hand.</summary>
    FetchGun,
    /// <summary>Dead or knocked out. Never thinks again.</summary>
    Down,
    /// <summary>Under fire while others go to look: holding where he is, gun up, facing where the shot came from.</summary>
    Cover,
}

/// <summary>What a guard in a fight is doing between bursts. No cover, no flanking (BRIEF §8).</summary>
public enum FightMove
{
    /// <summary>Stands and fires.</summary>
    Stand,
    /// <summary>Drops to a knee and fires: steadier.</summary>
    Kneel,
    /// <summary>Steps a metre or two to one side.</summary>
    Sidestep,
    /// <summary>Rolls to one side. Rare, and only with room.</summary>
    Roll,
    /// <summary>Walks in to about six metres, firing as he comes.</summary>
    Advance,
}

/// <summary>What changes about one guard while the level runs. Fixed storage: nothing here grows.</summary>
public sealed class GuardState
{
    /// <summary>Creates a guard's state.</summary>
    public GuardState(int figure, FigureDef def)
    {
        Figure = figure;
        Id = def.Id;
        Def = def.Guard!;
        Mind = GuardMind.Post;
        Performing = def.Guard!.Performs;
        NightEyes = def.Guard!.NightEyes;
    }

    /// <summary>True while he is part of a show and sees nothing but it (<see cref="GuardDef.Performs"/>).</summary>
    public bool Performing { get; internal set; }

    /// <summary>True once a man who only watches (<see cref="GuardDef.Watcher"/>) has been sure of the player.</summary>
    public bool SawPlayer { get; internal set; }

    /// <summary>True for a man who only walks his round and falls when he is hit: a dummy, or one who is performing.</summary>
    public bool Senseless => Def.Dummy || Performing;

    /// <summary>True once he has night vision of his own down: the dark hides nobody from him.</summary>
    public bool NightEyes { get; internal set; }

    /// <summary>The figure that is his body.</summary>
    public int Figure { get; }

    /// <summary>His name in the level.</summary>
    public string Id { get; }

    /// <summary>What kind of guard he is and where he patrols.</summary>
    public GuardDef Def { get; }

    /// <summary>What he is doing.</summary>
    public GuardMind Mind { get; internal set; }

    /// <summary>Seconds he has been doing it.</summary>
    public float MindSeconds { get; internal set; }

    /// <summary>How sure he is that he has seen someone, 0..1. At 1 you are spotted.</summary>
    public float Notice { get; internal set; }

    /// <summary>True once anything has put him on his guard: he sees faster and wider from then on.</summary>
    public bool Alert { get; internal set; }

    /// <summary>
    /// True from the moment he spots you until he gives up looking. A blow on a guard who has spotted you
    /// only hurts; on anyone else it knocks out.
    /// </summary>
    public bool HasSpotted { get; internal set; }

    /// <summary>Seconds for which that has been so, for a man who will run for the alarm (<see cref="World.GuardDef.RunsForAlarmAfter"/>).</summary>
    internal float KnownFor { get; set; }

    /// <summary>True when he is being held in one moment of a clip for a picture, and does nothing.</summary>
    public bool Posed { get; internal set; }

    /// <summary>True while he is asleep: he sees nothing, and a shot, a blast, the alarm or a blow wakes him.</summary>
    public bool Asleep { get; internal set; }

    /// <summary>True while he is sat down with nothing troubling him: he senses as usual, and stands when something does.</summary>
    public bool Seated { get; internal set; }

    /// <summary>True once he has told the player to go back where they belong: he says it once.</summary>
    public bool Warned { get; internal set; }

    /// <summary>Seconds left of the time he gives them to go.</summary>
    public float WarnLeft { get; internal set; }

    /// <summary>True for the rest of the mission once he has lost you after a search.</summary>
    public bool Wary { get; internal set; }

    /// <summary>The way he is walking now.</summary>
    public RoutePath Path { get; } = new();

    /// <summary>How fast he is trying to go, in metres per second; 0 stands still.</summary>
    public float WishSpeed { get; internal set; }

    /// <summary>How fast he is actually going.</summary>
    public float Speed { get; internal set; }

    /// <summary>A direction he is turning to face while standing or walking, when <see cref="Facing"/> is set.</summary>
    public float FaceYaw { get; internal set; }

    /// <summary>True while <see cref="FaceYaw"/> overrides facing the way he walks.</summary>
    public bool Facing { get; internal set; }

    /// <summary>Which pad of his route he is at or heading for.</summary>
    public int RouteIndex { get; internal set; }

    /// <summary>The place he last saw or heard something worth going to.</summary>
    public Vector3 Interest { get; internal set; }

    /// <summary>The room that place is in.</summary>
    public int InterestRoom { get; internal set; } = -1;

    /// <summary>True when he can see you at this step (any of the three rays is clear and you are in his cone).</summary>
    public bool SeesPlayer { get; internal set; }

    /// <summary>How much of you he could see when last checked: 0, 1/3, 2/3 or 1.</summary>
    public float Exposure { get; internal set; }

    /// <summary>Seconds since he last saw you.</summary>
    public float UnseenSeconds { get; internal set; } = 999f;

    /// <summary>Seconds he will go on running from a grenade before he thinks of anything else.</summary>
    public float FleeLeft { get; internal set; }

    /// <summary>Seconds until the grenade he has shouted about leaves his hand; 0 when he isn't throwing.</summary>
    public float ThrowIn { get; internal set; }

    /// <summary>Grenades he still carries.</summary>
    public int Grenades { get; internal set; }

    /// <summary>Seconds left of the reaction to a hit he is playing; he does nothing else meanwhile.</summary>
    public float ReactionLeft { get; internal set; }

    /// <summary>How heavy the reaction he is playing is; a heavier one interrupts, a lighter one waits.</summary>
    public int ReactionWeight { get; internal set; }

    /// <summary>Seconds since his last small reaction began.</summary>
    public float SinceReaction { get; internal set; } = 999f;

    /// <summary>Seconds left on one knee after a leg hit.</summary>
    public float KneeLeft { get; internal set; }

    /// <summary>True once a leg hit has left him limping.</summary>
    public bool Limping { get; internal set; }

    /// <summary>Index of his gun among the things lying on the floor, when it has been shot out of his hand; else −1.</summary>
    public int DroppedGun { get; internal set; } = -1;

    /// <summary>True while he holds his gun.</summary>
    public bool Armed { get; internal set; } = true;

    /// <summary>The body or sleeper he is going to or kneeling over, as a figure index; else −1.</summary>
    public int FoundBody { get; internal set; } = -1;

    /// <summary>The alarm button he is running for; else −1.</summary>
    public int AlarmButton { get; internal set; } = -1;

    /// <summary>How many times he has pressed a dead one since he set off for it, and the seconds until he does again (Guards.Jammed.cs).</summary>
    internal int DeadPresses { get; set; }

    /// <inheritdoc cref="DeadPresses"/>
    internal float PressIn { get; set; }

    /// <summary>Seconds for which he won't run for an alarm, having found one dead.</summary>
    public float LeavesAlarms { get; internal set; }

    /// <summary>The guard he is talking to; else −1.</summary>
    public int ChatPartner { get; internal set; } = -1;

    /// <summary>A clip he holds while standing still, such as a habit or a kneel; null for the plain idle.</summary>
    public PoseClip? Stance { get; internal set; }

    /// <summary>True while he is in the middle of a habit at his post: he notices a little more slowly.</summary>
    public bool InHabit { get; internal set; }

    /// <summary>True while he is one of the few sent to look at a noise or a shout.</summary>
    public bool Responding { get; internal set; }

    /// <summary>True when what he is looking into deserves a proper search, not one glance round.</summary>
    public bool Searches { get; internal set; }

    /// <summary>True for a while after a shot that concerned him: he knows somebody is shooting at them (R39).</summary>
    public bool UnderFire => UnderFireLeft > 0f;

    /// <summary>Seconds left of that, and seconds since it began.</summary>
    public float UnderFireLeft { get; internal set; }

    /// <inheritdoc cref="UnderFireLeft"/>
    public float UnderFireFor { get; internal set; }

    /// <summary>Where the last shot that concerned him came from.</summary>
    public Vector3 ThreatAt { get; internal set; }

    /// <summary>The room that place is in.</summary>
    public int ThreatRoom { get; internal set; } = -1;

    /// <summary>True while he is one of those going, together, to where a shot came from.</summary>
    public bool ClosingIn { get; internal set; }

    /// <summary>His place among them: the first stops nearest and looks at the spot itself.</summary>
    public int TeamPlace { get; internal set; }

    /// <summary>True once a bullet in the head has staggered him: the next kills.</summary>
    public bool HeadStaggered { get; internal set; }

    /// <summary>True while he reels from it: he does nothing at all.</summary>
    public bool Staggered => ReactionLeft > 0f && ReactionWeight >= Guards.StaggerWeight;

    /// <summary>Seconds left of a flash's blindness (Guards.Blind.cs).</summary>
    public float BlindLeft { get; internal set; }

    /// <summary>True while he can see nothing: he stands where he is, and anyone can walk up and put him down.</summary>
    public bool Blind => BlindLeft > 0f;

    /// <summary>True while smoke has him groping about (Guards.Smoke.cs): like a blind man, anyone can walk up and put him down.</summary>
    public bool Lost { get; internal set; }

    // Where he is feeling his way to, and seconds left of going there or of standing still.
    internal Vector3 LostTo;
    internal float LostIn;

    // What he has been made to look at, and seconds left of looking at it (Guards.Jammed.cs).
    internal Vector3 DrawnTo;
    internal float DrawnLeft;

    /// <summary>How far he has got with coming in through a window (Guards.Breach.cs).</summary>
    public BreachStage Breach { get; internal set; }

    /// <summary>His way in, while <see cref="Breach"/> says he is on it.</summary>
    public BreachPath BreachPath { get; internal set; }

    // Seconds left of the stage he is at, and how long it was; and how fast he is falling, if he was killed on the way.
    internal float BreachIn, BreachFor, BreachFall;

    /// <summary>How far he has got with coming down a rope from overhead (Guards.Drop.cs).</summary>
    public DropStage Drop { get; internal set; }

    // His rope among those that are out; where it hangs from, the floor under it and its room; whether anybody is stood there.
    internal int DropLine;
    internal System.Numerics.Vector3 DropTop;
    internal float DropFloorY, DropIn, DropHeld, DropFall;
    internal int DropRoom;
    internal bool DropTaken, DropHunts;

    // The height he hangs at, on a rope that he does not leave; null on any other.
    internal float? DropHangY;

    /// <summary>Where he is on a machine that carries him about, if he is on one (Guards.Ride.cs).</summary>
    public RideSeat Ride { get; internal set; }

    // Where his seat is, which way the machine points and how fast it goes; and how he falls if he is killed on it.
    internal Vector3 RideAt, RideGoing;
    internal float RideYaw, RideFall;
    internal int RideRoom;

    /// <summary>True while he is getting out of a train's way (Guards.Trains.cs).</summary>
    public bool SteppingAside { get; internal set; }

    // The refuge he is making for.
    internal System.Numerics.Vector3 AsideTo;

    // Whether he was blind at the last step, so the moment it passes is noticed; and rounds he has yet to fire wild.
    internal bool WasBlind;
    internal int WildLeft;

    /// <summary>What he is doing with his sword, if he carries one (Guards.Sword.cs).</summary>
    public SwordStage SwordStage { get; internal set; }

    // Seconds left of that stage; with the sword away, seconds before he would come again.
    internal float SwordLeft;

    /// <summary>What he is doing in a fight just now.</summary>
    public FightMove Move { get; internal set; }

    /// <summary>True while it is his turn to fire: only a few may at once.</summary>
    public bool Firing { get; internal set; }

    /// <summary>Rounds left in his gun.</summary>
    public int Magazine { get; internal set; }

    /// <summary>The id of the gun he was issued: his own, or what the level arms his kind with.</summary>
    public string Gun { get; internal set; } = string.Empty;

    /// <summary>Rounds in a full magazine of it.</summary>
    public int FullMagazine { get; internal set; }

    /// <summary>True if it is a magnum: each round does more, and he waits longer between them.</summary>
    public bool HeavyGun { get; internal set; }

    /// <summary>Seconds left of a reload; he can't fire meanwhile.</summary>
    public float ReloadLeft { get; internal set; }

    /// <summary>Which alarm wave he waits in reserve for: 1 or 2; 0 for a guard already on the rig.</summary>
    public int Wave { get; internal set; }

    /// <summary>A line he has just said, for the debug overlay.</summary>
    public string LastLine { get; internal set; } = string.Empty;

    internal float StuckFor;

    /// <summary>True while he follows the player on foot with his gun put away, as one of the crowd (Guards.Pursuit.cs).</summary>
    public bool Tailing { get; internal set; }

    // How far off he holds, and how fast he walks to do it.
    internal float TailMetres, TailSpeed;

    // Closing in: aiming at the place, waiting for the others, and how much waiting he has left in him.
    internal float AimLeft;
    internal bool Pausing;
    internal float WaitLeft;

    // Where an ally of the player's is, and until when he holds his gun on it (Guards.Allies.cs).
    internal Vector3 AllyAt;
    internal double AllyUntil;

    /// <summary>True once somebody worse than the player has come, and he is against the player no more (Guards.Truce.cs).</summary>
    public bool Truce { get; internal set; }

    /// <summary>Where he is off to, and minds nothing else until he is there and gone (Guards.Leave.cs); null for somebody who is staying.</summary>
    public Vector3? LeavesFor { get; internal set; }

    internal float LeaveSpeed;
    internal bool LeaveRuns;
    internal int LeaveTries;

    /// <summary>True for one told off to deal with the player's partner, who does so though he can see the player (<see cref="PartnerDef"/>).</summary>
    internal bool AllyFirst;

    /// <summary>True while he has turned on the hostage he holds and is counting down. Set and cleared by <see cref="People"/>.</summary>
    public bool TurnedOnHostage { get; internal set; }

    internal Vector3 HostageAt;
    internal float SqueezeLeft;
    internal int Replans;
    internal Vector3 Destination;
    internal int DestinationRoom = -1;
    internal Vector2 Knock;
    internal float HabitIn;
    internal int LastHabit = -1;
    internal int LastReaction = -1;
    internal float AimedAtFor;
    internal float UnwatchedFor;
    internal float ChatAgainIn;
    internal int ChatLine;
    internal int ChatScript;
    internal float ChatLineLeft;
    internal int SearchLeft;
    internal float SearchClock;
    internal float LookAboutLeft;
    internal int SightRay;
    internal int ClearRays;
    internal float PickUpLeft;

    // The bodies he has already found, by figure index: one flag each, so a level may hold any number.
    internal bool[] BodiesSeen = [];
    internal float HabitLeft;
    internal float CheckLeft;
    internal float LookBase;
    internal bool LookingAbout;
    internal bool ChatLeads;
    internal float ReplanIn;
    internal float MoveLeft;
    internal FightMove LastMove;
    internal int BurstLeft;
    internal float ShotIn;
    internal float PauseLeft;
    internal bool FirstShot;
    internal float ReactionDelay;

    /// <summary>Whether he has had his one surprise (<see cref="SilverSight.Sim.World.GuardDef.StartledSeconds"/>).</summary>
    internal bool WasStartled;

    internal bool TriedGun;

    /// <summary>His hands are up because the fight is over (a duel's helpers, its man beaten): he does not try his luck, watched or not.</summary>
    internal bool GaveUpForGood;
}
