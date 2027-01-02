using System.Numerics;

namespace SilverSight.Sim.Core;

/// <summary>Things that happen once in the sim. The view turns each into sound, effects or rebuilt meshes.</summary>
public enum SimEventKind
{
    /// <summary>The player left the ground by jumping.</summary>
    Jumped,
    /// <summary>The player landed. Amount is the downward speed in metres per second.</summary>
    Landed,
    /// <summary>A door started to open. Subject is the door index.</summary>
    DoorOpening,
    /// <summary>A door reached fully open.</summary>
    DoorOpened,
    /// <summary>A door started to close.</summary>
    DoorClosing,
    /// <summary>A door reached fully shut.</summary>
    DoorClosed,
    /// <summary>A lamp was broken. Subject is the lamp index.</summary>
    LampBroken,
    /// <summary>A short flash of light, such as a muzzle flash. Amount is its radius in metres.</summary>
    Flash,
    /// <summary>
    /// A shot left the player's gun. Position is the eye, Direction the way it went, Amount how far it is
    /// heard in metres, Detail the weapon slot.
    /// </summary>
    ShotFired,
    /// <summary>
    /// A bullet struck something. Position is where, Direction the surface's normal, Detail the
    /// surface kind, Subject the figure hit (or −1), Door the door hit (or −1), Amount the distance it flew.
    /// </summary>
    BulletHit,
    /// <summary>The trigger clicked on an empty gun.</summary>
    DryFire,
    /// <summary>A reload began. Detail is the weapon slot.</summary>
    ReloadStarted,
    /// <summary>The magazine clicked in.</summary>
    ReloadClicked,
    /// <summary>The gun in hand changed, came out or was put away.</summary>
    WeaponSwitched,
    /// <summary>The player was hurt. Direction points from the player towards the harm; Amount is the damage taken.</summary>
    PlayerHurt,
    /// <summary>A wall button was pressed. Subject is the button index.</summary>
    ButtonPressed,
    /// <summary>A figure's hat was shot off. Subject is the figure index.</summary>
    HatShotOff,
    /// <summary>A figure went down. Subject is the figure index.</summary>
    FigureDown,
    /// <summary>The player swung the gun as a club.</summary>
    MeleeSwing,
    /// <summary>
    /// A strike connected. Position is where, Detail the surface kind, Subject the figure struck (or −1 for
    /// a wall or prop).
    /// </summary>
    MeleeHit,
    /// <summary>A figure was knocked out, alive. Subject is the figure index.</summary>
    FigureKnockedOut,
    /// <summary>A gun hit the floor: shot out of a guard's hand, or let go as he fell. Subject is the figure.</summary>
    GunDropped,
    /// <summary>The player picked a gun up off the floor for its rounds. Detail is the weapon slot they went to.</summary>
    GunPickedUp,
    /// <summary>A guard picked his gun back up. Subject is the figure.</summary>
    GunRetrieved,
    /// <summary>The alarm was raised. Subject is the button index; Position is the button.</summary>
    AlarmRaised,
    /// <summary>The alarm was shut off at a button.</summary>
    AlarmStopped,
    /// <summary>A guard flinched from a hit that didn't put him down. Subject is the figure.</summary>
    FigureFlinched,
    /// <summary>
    /// A guard fired. Subject is the figure, Position the muzzle, Direction the way the shot went, Detail 1
    /// for a rifle and 0 for a pistol.
    /// </summary>
    GuardFired,
    /// <summary>A guard began to reload. Subject is the figure.</summary>
    GuardReloading,
    /// <summary>A guard finished reloading.</summary>
    GuardReloaded,
    /// <summary>The player's health ran out.</summary>
    PlayerDied,
    /// <summary>An alarm button was shot out: nobody can raise the alarm from it now. Subject is the button.</summary>
    AlarmButtonBroken,
    /// <summary>An alarm button took a bullet and still works. Subject is the button; Amount is how many it has taken.</summary>
    AlarmButtonHit,
    /// <summary>A wave of guards set out in answer to the alarm. Detail is which wave, 1 or 2.</summary>
    WaveSetOut,
    /// <summary>The player picked something up. Subject is the item's index; Detail its kind.</summary>
    ItemPickedUp,
    /// <summary>A device was worked: a reader accepted a card, a lock a key, a breaker was thrown. Subject is the device.</summary>
    DeviceUsed,
    /// <summary>The decoder beeped while working on a reader. Subject is the device.</summary>
    DecoderBeep,
    /// <summary>A device was broken by a bullet. Subject is the device.</summary>
    DeviceBroken,
    /// <summary>A camera was jammed. Subject is the device.</summary>
    CameraJammed,
    /// <summary>A camera has seen enough and raised the alarm. Subject is the device.</summary>
    CameraAlarm,
    /// <summary>A pane of glass broke. Subject is the prop's index.</summary>
    GlassBroken,
    /// <summary>A spotlight's lamp was shot out. Subject is the moving light's index.</summary>
    SpotlightBroken,
    /// <summary>The player tried something that needs what they haven't got: a locked door, a reader without its card.</summary>
    Refused,
    /// <summary>A safe's dial passed a mark. Detail is 1 when it is the number being sought: a heavier click.</summary>
    SafeTick,
    /// <summary>One of a safe's numbers was set. Detail is how many are set now.</summary>
    SafeNumberSet,
    /// <summary>A gadget was planted. Subject is the device (the spot); Detail the kind of gadget.</summary>
    GadgetPlanted,
    /// <summary>Something blew up. Position is where; Amount its radius in metres.</summary>
    Explosion,
    /// <summary>The player touched a laser beam. Subject is the beam's index.</summary>
    LaserTripped,
    /// <summary>
    /// Something a mission needs was destroyed. Subject is the device. Objectives arrive later; the event is
    /// raised now so one that depended on it can fail at once.
    /// </summary>
    NeededThingDestroyed,
    /// <summary>A grenade's pin was pulled by the player.</summary>
    GrenadePin,
    /// <summary>Something was thrown. Detail is the kind of weapon; Direction the way it went.</summary>
    Thrown,
    /// <summary>Something thrown struck the world. Amount is how hard, in metres a second; Detail the surface.</summary>
    ThrownLanded,
    /// <summary>The player took a step. Detail is the surface underfoot; Amount 1 for a run, less for a walk.</summary>
    Footstep,
    /// <summary>
    /// A round's flight, for the streak it leaves: Position is where it was fired from (the eye, or a
    /// guard's muzzle), Direction the way it went, Amount how far it flew before something stopped it (the
    /// gun's whole range if nothing did), Detail 1 when a guard fired it and 0 for the player. One for each
    /// shot, whatever it hit, so the view never has to guess which strike belongs to which shot.
    /// </summary>
    Tracer,
    /// <summary>An objective was done. Subject is its place in the mission's list.</summary>
    ObjectiveDone,
    /// <summary>An objective can no longer be done. Subject is its place in the mission's list.</summary>
    ObjectiveFailed,
    /// <summary>Every objective is done and the way out reached.</summary>
    MissionComplete,
    /// <summary>A thrown lure has come to rest and started up: a whistle from where it lies.</summary>
    LureWhistle,
    /// <summary>A lure chirped where it lies.</summary>
    LureChirp,
    /// <summary>The stun device was worked: a short hard buzz at the hand.</summary>
    StunBuzz,
    /// <summary>A mission's staged last moment has begun: the shooting has stopped (GameSim.Finale.cs).</summary>
    FinaleBegan,
    /// <summary>In that moment, the allies have turned on the player, who can do nothing more.</summary>
    FinaleTurned,
    /// <summary>Lightning: the sky is lit for a moment. Amount is how long, in seconds.</summary>
    Lightning,
    /// <summary>Thunder starts to roll. Amount is how long it lasts, in seconds.</summary>
    Thunder,
    /// <summary>A blizzard's wind is rising: a whiteout is a few seconds off. Amount is how many.</summary>
    WhiteoutWarned,
    /// <summary>A whiteout has closed in. Amount is how long it lasts, in seconds.</summary>
    WhiteoutBegan,
    /// <summary>The player's torch was switched. Amount is 1 for on and 0 for off.</summary>
    TorchSwitched,
    /// <summary>One of the mission's clocks has started (COUNTDOWN). Subject is the clock; Amount is its seconds.</summary>
    ClockStarted,
    /// <summary>Time was added to a clock. Subject is the clock; Amount is the seconds added.</summary>
    ClockAdded,
    /// <summary>A clock was stopped in time. Subject is the clock; Amount is what was left.</summary>
    ClockStopped,
    /// <summary>A clock ran out. Subject is the clock.</summary>
    ClockRanOut,
    /// <summary>A trap the player set was sprung (GameSim.Traps.cs). Subject is the trap's place in the level's list; Detail its kind; Amount its reach in metres.</summary>
    TrapSprung,
    /// <summary>Something heavy has started to go over the level: a train on a viaduct. Amount is how long it takes, in seconds.</summary>
    OverheadBegan,
    /// <summary>Something heavy has come down and landed (<c>FallDef</c>; COUNTDOWN's trench). Position is where; Subject is the prop.</summary>
    RockFell,
    /// <summary>A car on a line (RailCarDef) sounds its horn as it sets off: coming onto the line, or leaving a stop. Position is where it is; Direction.X the way it is going.</summary>
    RailCarHorn,
    /// <summary>The car has pulled up at a stop. Position is where; Subject the stop.</summary>
    RailCarStopped,
    /// <summary>A ride (RideDef) has set off, or has arrived. Amount is 1 for setting off and 0 for arriving.</summary>
    RideMoved,
    /// <summary>A lift (LiftDef) has set off from a stop, or has got to one. Subject is the stop; Amount is 1 for setting off and 0 for arriving.</summary>
    LiftMoved,
    /// <summary>The player, and all that lies in the lift's car with them, has been moved to the next car (LiftDef). Subject is the room they were in; Amount how far up, in metres.</summary>
    LiftCarried,
    /// <summary>A place has begun to come apart (<c>DestructDef</c>, R36; COUNTDOWN's way out): its alarm starts.</summary>
    DestructBegan,
    /// <summary>The whole place shudders (<c>DestructDef</c>): felt and heard wherever the player is. Amount is how hard, 0 to 1.</summary>
    Rumble,
    /// <summary>A puff of gas let into a room (<c>ReckoningDef</c>). Position is where; Amount is how wide, in metres.</summary>
    GasVented,
    /// <summary>Armoured glass struck from behind: it stars and holds (<c>ReckoningDef.Stars</c>). Position and Direction are its face; Amount is half the star's width, in metres.</summary>
    PaneStarred,
    /// <summary>What is in hand has begun to change to its other form (R40). Detail is the weapon slot; Amount how long it takes, in seconds.</summary>
    FormChanging,
    /// <summary>What is in hand has become its other form. Detail is the weapon slot.</summary>
    FormChanged,
    /// <summary>A flashbang, stun grenade or smoke bomb went off. Detail is its <c>BurstKind</c>; Amount its reach in metres.</summary>
    BurstWentOff,
    /// <summary>A trip bomb was fixed to a wall. Direction is the way its beam goes; Amount the seconds until it is live.</summary>
    TripBombLaid,
    /// <summary>A trip bomb has gone live.</summary>
    TripBombArmed,
    /// <summary>The player took a trip bomb back.</summary>
    TripBombTaken,
    /// <summary>A man has come down a rope outside a window. Subject is his figure; Amount the seconds until he swings.</summary>
    RopeDown,
    /// <summary>A man on a rope has come through the glass. Subject is his figure; Direction the way in.</summary>
    WindowCrashed,
    /// <summary>A man who came in by a window has hit the floor. Subject is his figure.</summary>
    BreachLanded,
    /// <summary>The player has gone over the edge with a parachute (<c>JumpDef</c>; RAID's roof).</summary>
    JumpBegan,
    /// <summary>The parachute has opened.</summary>
    CanopyOpened,
    /// <summary>A building's power went off, or came back: Subject is which cut, Amount 1 for on and 0 for off.</summary>
    PowerSwitched,
    /// <summary>The player's goggles pulled down (Amount 1) or pushed up (0).</summary>
    GogglesSwitched,
    /// <summary>A train has come on to its line (<c>TrainDef</c>), still some way off. Subject is the line; Direction.X the way it is going.</summary>
    TrainComing,
    /// <summary>The player has touched a live rail. Subject is the rail; Position where.</summary>
    LiveRailShock,
    /// <summary>Men are about to come down a rope (<c>DropDef</c>): a clang overhead and falling grit. Position is where it hangs from; Amount the seconds until the first of them.</summary>
    DropWarning,
    /// <summary>A helicopter goes on to what it does next (<c>HelicopterDef</c>). Subject is its place in the level's list; Position where it is; Detail the <c>HelicopterStage</c>.</summary>
    Helicopter,
    /// <summary>A man has started down a rope. Subject is his figure; Position where it hangs from.</summary>
    RopeSlide,
    /// <summary>Somebody has walked into a wire with tins on it. Subject is the wire; Position where.</summary>
    TinsRattled,
    /// <summary>Somebody beats on a door that has been shut on them (<c>UnlockDef.ShutsBehind</c>). Subject is the door; Position where.</summary>
    DoorPounded,
    /// <summary>One of a course's tests (<c>StationDef</c>) has been passed. Subject is which.</summary>
    StationPassed,
    /// <summary>One of a course's tests has been failed. Subject is which.</summary>
    StationFailed,
    /// <summary>A painted board has swung up (<c>BoardDef</c>). Subject is which; Position its head.</summary>
    BoardUp,
    /// <summary>A painted board has been knocked down by a shot in the head. Subject is which.</summary>
    BoardDown,
    /// <summary>Somebody at the other end of the radio taps on the microphone (<c>HackStep.Taps</c>).</summary>
    RadioTap,
    /// <summary>The launcher's sight has a helicopter in it. Subject is which; Amount how far it is locked on, 0 to 1.</summary>
    LockTone,
    /// <summary>A dog on the player's trail barks (<c>DogDef</c>). Subject is which; Position its mouth.</summary>
    DogBarked,
    /// <summary>Somebody asleep has stirred. Subject is the figure; Position where; Amount 1 if they have woken.</summary>
    SleeperStirred,
    /// <summary>A dog has found a biscuit. Subject is which; Position where.</summary>
    DogFed,
    /// <summary>A man killed on a rope over a drop falls, screaming (<c>DropLine.HangsAtY</c>). Subject is his figure; Position where from; Amount the seconds until he is at the bottom.</summary>
    FallScream,
    /// <summary>A tray has gone onto the belt at customs, or been stopped on it (<c>ScreeningDef</c>). Position where; Amount 1 if it was stopped.</summary>
    TrayMoved,
    /// <summary>The scanner's radar has beeped (<c>HuntDef</c>). Amount is how near the metal is, 0 to 1; Detail 1 if the player faces it.</summary>
    RadarBeep,
    /// <summary>A face has been scanned. Subject is the figure, or −1 for a bag; Position where; Amount 1 if it was wanted.</summary>
    FaceScanned,
    /// <summary>The public has been frightened by the player, or by the one who runs. Position where from.</summary>
    CrowdPanicked,
    /// <summary>The plane has started to move, been reached, left the ground, and shut its ramp (<c>BoardingDef</c>). Detail 0 to 3; Position the ramp's foot.</summary>
    PlaneMoved,
    /// <summary>A side door has been let go, has opened, and has shut again (<c>BlowoutDef</c>). Detail 1 to 3; Position the hole.</summary>
    SideDoor,
    /// <summary>The player has come to where they are taken (<c>TakenDef</c>).</summary>
    TakenBegan,
    /// <summary>Somebody is behind the player, and nothing they press does anything now.</summary>
    TakenHeld,
    /// <summary>The player has shaken a hand held out to them (<c>OfferDef</c>). Subject is the figure whose it is.</summary>
    HandShaken,
    /// <summary>A friend's red light has settled on somebody (<c>OverwatchDef</c>). Subject is the figure; Position where.</summary>
    Marked,
    /// <summary>That friend has fired. Subject is the figure shot; Position the rifle; Amount the metres; Direction the way.</summary>
    MarkShot,
    /// <summary>The player has got on the machine they leave by (<c>RideOutDef</c>). Subject is its prop; Position its middle.</summary>
    RideBegan,
    /// <summary>A drone gun's panel has begun to slide (<c>DroneGunDef</c>). Subject is which; Position the gun; Amount the seconds until it is out.</summary>
    DroneGunComesOut,
    /// <summary>A drone gun's barrels have begun to spin up. Subject is which; Position the gun; Amount the seconds until its first round.</summary>
    DroneGunSpins,
    /// <summary>A drone gun has stopped to reload. Subject is which; Position the gun; Amount the seconds it takes.</summary>
    DroneGunReloads,
    /// <summary>A drone gun has been shot to pieces. Subject is which; Position the gun.</summary>
    DroneGunBroken,
    /// <summary>A friend has taken a drone gun over. Subject is which; Position the gun.</summary>
    DroneGunJoined,
    /// <summary>A helicopter has gone through the ice (<c>IceSiteDef</c>). Subject is which; Position the middle of the hole; Amount how far out it goes.</summary>
    IceBroken,
    /// <summary>It has blown up at the bottom, and the water comes up. Subject is which; Position the hole; Amount how far out it goes.</summary>
    Geyser,
    /// <summary>A snowmobile with men on it goes on to what it does next (<c>SledDef</c>). Subject is its place in the level's list; Position where it is; Detail the <c>SledStage</c>.</summary>
    Sled,
    /// <summary>What the last clock counted to has come down behind the plane (<c>RampDef</c>). Position where; Amount how far off, in metres.</summary>
    MissileLanded,
    /// <summary>The wave of it has caught the plane up. Position the player; Amount the seconds it shakes for.</summary>
    BlastWave,
    /// <summary>A patch of floor has caught fire (<c>SpreadDef</c>; HAVEN's way out). Subject is the lamp that is its light, or −1; Position its middle.</summary>
    FireCaught,
    /// <summary>A round has rung a helmet and knocked it off. Subject is the figure; Position where it struck.</summary>
    HelmetRang,
    /// <summary>A guard has his sword out and is coming. Subject is the figure.</summary>
    SwordDrawn,
    /// <summary>It is over his head. Subject is the figure; Amount the seconds until it comes down.</summary>
    SwordRaised,
    /// <summary>It has come down, whether or not it met anything. Subject is the figure.</summary>
    SwordSwung,
    /// <summary>The player's blade has stopped a guard's. Subject is his figure; Position between the two.</summary>
    SwordsClashed,
    /// <summary>The player has taken up a body to carry it. Subject is the figure.</summary>
    BodyTaken,
    /// <summary>They have let go of it. Subject is the figure.</summary>
    BodyDropped,
    /// <summary>It has been shut in a locker. Subject is the figure.</summary>
    BodyStowed,
    /// <summary>A favour has been asked for and is on its way. Position is what it is for; Amount the seconds until it is done; Detail the <c>Favour</c>.</summary>
    FavourAsked,
    /// <summary>It has been done. Position and Detail as for the asking.</summary>
    FavourDone,
    /// <summary>It can't be: the reason is on the radio.</summary>
    FavourRefused,
    /// <summary>Somebody has believed the voice on their radio. Subject is the figure.</summary>
    RadioFooled,
    /// <summary>All of what somebody had to say has been heard from far off. Subject is the figure.</summary>
    HeardOut,
    /// <summary>A line has been fired to a marked point. Position is the point.</summary>
    GrappleFired,
    /// <summary>It has brought the player to where it goes.</summary>
    GrappleLanded,
    /// <summary>The player has gone into deep water with a splash. Position is where, on its surface; Amount is how fast, in metres a second.</summary>
    WentIn,
    /// <summary>The water has closed over the player's eyes. Amount is the seconds of air they have.</summary>
    WentUnder,
    /// <summary>Their eyes are out of it again. Amount is the seconds of air they had left.</summary>
    CameUp,
    /// <summary>Their air is running out.</summary>
    AirLow,
    /// <summary>The jet goes on to what it does next (<c>JetDef</c>). Subject is its prop; Position the point under its middle; Amount how fast, in metres a second; Detail the <c>JetStage</c>.</summary>
    Jet,
    /// <summary>It is going fast enough to fly. As for <see cref="Jet"/>.</summary>
    JetReady,
    /// <summary>It was pulled up before it was, and has dropped back. As for <see cref="Jet"/>.</summary>
    JetTooSoon,
    /// <summary>The conveyors have stopped (<c>BeltsDef</c>). Amount is for how many seconds.</summary>
    LineStopped,
    /// <summary>They are running again.</summary>
    LineStarted,
    /// <summary>The player has met a machine over a belt. Subject is which; Position its middle.</summary>
    MachineMet,
    /// <summary>Somebody has pressed an alarm button and nothing has happened. Subject is the button; Position where it is.</summary>
    AlarmPressedDead,
    /// <summary>One of the twins has left the floor (<c>TwinsDef</c>). Subject is the figure; Amount 1 for a jump with no grace in it.</summary>
    TwinLeapt,
    /// <summary>She is down again. As for <see cref="TwinLeapt"/>.</summary>
    TwinLanded,
    /// <summary>A round has been turned on a blade. Subject is the figure; Position where it met; Direction back the way it came.</summary>
    RoundTurned,
    /// <summary>One of the twins has been hit when it counts. Subject is the figure; Amount how many times that is.</summary>
    TwinCaught,
    /// <summary>The Overloader has been put on a wall, with Amount 1, or taken off it, with 0.</summary>
    OverloaderSet,
    /// <summary>A switchboard or the Overloader has blown. Subject is how many it put down; Amount how far it reaches; Direction out from the wall.</summary>
    WiringBlown,
    /// <summary>The cleaners' cradle has set off, with Amount 1, or stopped, with 0.</summary>
    CradleMoved,
}

/// <summary>One event.</summary>
/// <param name="Kind">What happened.</param>
/// <param name="Subject">Index of the thing it happened to, or −1.</param>
/// <param name="Position">Where, for sound and effects.</param>
/// <param name="Amount">A size that depends on the kind.</param>
/// <param name="Direction">A direction that depends on the kind.</param>
/// <param name="Detail">A whole number that depends on the kind.</param>
/// <param name="Door">
/// For a bullet strike, the door it landed on, or −1. A door moves, so anything left on it has to be fixed
/// to the door, not to the world.
/// </param>
/// <param name="Prop">
/// For a bullet strike, the prop it landed on, or −1. A prop may be moved, broken or taken away, and what is left on it goes with
/// it. <see cref="OnTheMove"/> for something with no place in the level at all, which keeps no mark.
/// </param>
/// <param name="Texture">For a bullet strike on the level, the texture of what it landed on: what flies off it depends on that. Null for anything else.</param>
public readonly record struct SimEvent(
    SimEventKind Kind, int Subject, Vector3 Position, float Amount = 0f, Vector3 Direction = default, int Detail = 0,
    int Door = -1, int Prop = -1, string? Texture = null)
{
    /// <summary>As a strike's <see cref="Prop"/>: it landed on something that is never still (a helicopter, a snowmobile, a train, a drone gun on its mount).</summary>
    public const int OnTheMove = -2;
}

/// <summary>
/// The sim's own random numbers: a small generator seeded once, so a run can be replayed exactly. Nothing in
/// the sim may use any other source of chance.
/// </summary>
public sealed class SimRandom
{
    private uint _state;

    /// <summary>Starts from a seed.</summary>
    public SimRandom(uint seed) => _state = seed == 0 ? 0x9E3779B9u : seed;

    /// <summary>The next value from 0 up to, but not including, 1.</summary>
    public float NextFloat()
    {
        _state ^= _state << 13;
        _state ^= _state >> 17;
        _state ^= _state << 5;
        return (_state >> 8) / 16777216f;
    }

    /// <summary>A random point in the unit disc, evenly spread.</summary>
    public Vector2 NextInDisc()
    {
        float angle = NextFloat() * MathF.Tau;
        float radius = MathF.Sqrt(NextFloat());
        return new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * radius;
    }
}
