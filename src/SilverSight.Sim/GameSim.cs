using System.Numerics;
using SilverSight.Sim.Achievements;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Missions;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Player;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

/// <summary>
/// The whole simulation: a level, what changes in it, the player, the guns and the figures. It steps at a
/// fixed rate from plain commands and reports what happened as events; it never draws or plays anything.
/// </summary>
/// <remarks>Being shot at, leaning and dying are in <c>GameSim.Fight.cs</c>.</remarks>
public sealed partial class GameSim
{
    /// <summary>How far a shot is traced, in metres.</summary>
    public const float ShotRange = 400f;

    /// <summary>Damage a Hurt button does, health a Heal button gives, and armour an Armour button gives.</summary>
    public const float ButtonAmount = 20f;

    private const float SpeedCountsAsMoving = 1f;

    private readonly BodyFootprint[] _footprints;
    private readonly SimRandom _random;
    private CommandButtons _previousButtons;
    private float _footNoiseIn;
    private float _shotNoiseIn;

    /// <summary>Starts a level with the player at a given spot, carrying the core four guns.</summary>
    /// <param name="level">The level.</param>
    /// <param name="start">Where the player's feet start.</param>
    /// <param name="yaw">Which way the player faces, in radians.</param>
    /// <param name="tuning">Player feel numbers; the defaults if null.</param>
    /// <param name="seed">Seed for the sim's random numbers (shot spread).</param>
    /// <param name="loadout">The guns carried; the core four if null.</param>
    /// <param name="guardTuning">Guard feel numbers; the defaults if null. The difficulty is laid over them.</param>
    /// <param name="difficulty">The difficulty; the middle one if null.</param>
    public GameSim(
        Level level, Vector3 start, float yaw, PlayerTuning? tuning = null, uint seed = 1,
        IReadOnlyList<WeaponDefinition>? loadout = null, GuardTuning? guardTuning = null, Difficulty? difficulty = null)
    {
        Difficulty = difficulty ?? Difficulty.SecretAgent;
        guardTuning = (guardTuning ?? GuardTuning.Default).For(Difficulty);
        if (level.Def.Mission?.Senses is SensesDef senses)
        {
            // The mission's own guards: how far and how wide they look, and how much of a footstep they hear.
            guardTuning = guardTuning with
            {
                SightMetres = senses.SightMetres > 0f ? senses.SightMetres : guardTuning.SightMetres,
                ClearDegrees = senses.ClearDegrees > 0f ? senses.ClearDegrees : guardTuning.ClearDegrees,
                EdgeDegrees = senses.EdgeDegrees > 0f ? senses.EdgeDegrees : guardTuning.EdgeDegrees,
                EdgeTimeScale = guardTuning.EdgeTimeScale * senses.EdgeTimeScale,
                DifficultyTimeScale = guardTuning.DifficultyTimeScale * senses.NoticeTimeScale,
                WalkStepMetres = guardTuning.WalkStepMetres * senses.StepNoiseScale,
                RunStepMetres = guardTuning.RunStepMetres * senses.StepNoiseScale,
                DarkBelow = senses.DarkBelow > 0f ? senses.DarkBelow : guardTuning.DarkBelow,
                LitAbove = senses.LitAbove > 0f ? senses.LitAbove : guardTuning.LitAbove,
                AccuracyScale = guardTuning.AccuracyScale * (Difficulty.ArmourToFind ? senses.AimScale : senses.HardestAimScale),
            };
        }
        _quietShotMetres = level.Def.Mission?.Senses?.QuietShotMetres ?? 0f;
        Level = level;
        State = new LevelState(level);
        Doors = new Doors(level, State);
        Player = new PlayerBody(level, start, yaw, tuning);
        Weapons = new PlayerWeapons(loadout ?? Arsenal.CoreFour);
        if (level.Def.Mission is { } briefed && (briefed.StartHolstered || briefed.PassengerCover))
        {
            Weapons.StartHolstered();
        }
        Figures = new Figures(level);
        _random = new SimRandom(seed);
        _pick = new SimRandom(seed * 2246822519u + 3266489917u);

        // Guards draw from their own stream, so a change to how they think never shifts where shots land.
        Guards = new Guards(level, State, Doors, Figures, new SimRandom(seed * 7919u + 17u), guardTuning);
        Guards.LeaveOutBelow(Mission.RankOf(Difficulty.Name));
        Guards.SightCapMetres = ClearAirSight;
        if (level.Def.Mission?.Senses?.Vigilant == true)
        {
            Guards.BeVigilant();
        }

        if (level.Def.Mission?.Cabin is CabinDef cabin)
        {
            Guards.SetCover(cabin.Posts, cabin.Holders);

            // Nobody who lives here throws one of those.
            Guards.HoldGrenades = true;
        }

        Devices = new Devices(level, State, Doors, Guards);
        Devices.LeaveOutBelow(Mission.RankOf(Difficulty.Name));
        Mission = new Mission(level, Difficulty);
        Devices.StillToDo = Mission.StillToDo;
        People = new People(level, State, Doors, Figures, Guards, Difficulty, Mission.SafeRooms(level), seed * 31u + 5u);
        if (!Difficulty.ArmourToFind)
        {
            Devices.Withhold(ItemKind.Armour);
        }

        foreach (ItemKind gadget in level.Def.Mission?.Kit ?? [])
        {
            Devices.Give(gadget);
        }

        // What was issued is not also lying in the level to be found.
        foreach (LoadoutItem issued in level.Def.Mission?.Loadout ?? [])
        {
            if (issued.Drop is string drop && issued.IssuedAt(Difficulty))
            {
                Devices.WithholdItem(drop);
            }
        }

        foreach (ItemDef item in level.Def.Items)
        {
            if (item.Upto is string upto && Mission.RankOf(upto) < Mission.RankOf(Difficulty.Name))
            {
                Devices.WithholdItem(item.Id);
            }
        }

        StepBoardsFirst();
        _footprints = new BodyFootprint[1 + level.Figures.Count];
        Feats = new AchievementWatch(this);
    }

    /// <summary>The level.</summary>
    public Level Level { get; }

    /// <summary>Door positions and lamps.</summary>
    public LevelState State { get; }

    /// <summary>The door mover.</summary>
    public Doors Doors { get; }

    /// <summary>The player's body.</summary>
    public PlayerBody Player { get; }

    /// <summary>The player's guns.</summary>
    public PlayerWeapons Weapons { get; }

    /// <summary>Precision aim.</summary>
    public PlayerAim Aim { get; } = new();

    /// <summary>The player's health and armour.</summary>
    public PlayerVitals Vitals { get; } = new();

    /// <summary>Every character's body: posed targets and guards alike.</summary>
    public Figures Figures { get; }

    /// <summary>The guards: the figures that walk, notice and react.</summary>
    public Guards Guards { get; }

    /// <summary>What can be picked up, used, jammed, switched or broken, and what the player carries of it.</summary>
    public Devices Devices { get; }

    /// <summary>The level's objectives, and the count of what the player has done. There is always one, even with nothing to do.</summary>
    public Mission Mission { get; }

    /// <summary>Civilians and hostages: everyone who is neither a guard nor a practice target.</summary>
    public People People { get; }

    /// <summary>True while the player holds the button that shows what they carry.</summary>
    public bool ShowInventory { get; private set; }

    /// <summary>The difficulty this sim runs at.</summary>
    public Difficulty Difficulty { get; }

    /// <summary>True once the player's health has run out. Nothing they press does anything after that.</summary>
    public bool PlayerDead => Vitals.IsDown;

    /// <summary>Seconds since the player died; 0 while alive. The view tips and fades by it.</summary>
    public float DeadSeconds { get; private set; }

    /// <summary>How far the player is leaning out while aiming: −1 fully left, 1 fully right.</summary>
    public float Lean { get; private set; }

    /// <summary>Where the player sees and shoots from: the eye, moved sideways by a lean.</summary>
    public Vector3 ViewEye => Player.Eye + LeanOffset + SeatOffset;

    /// <summary>How far the eye is moved by leaning, after any wall in the way.</summary>
    public Vector3 LeanOffset { get; private set; }

    /// <summary>How far a full lean moves the eye, in metres, and how fast a lean comes on, per second.</summary>
    public const float LeanMetres = 0.5f;

    /// <inheritdoc cref="LeanMetres"/>
    public const float LeanPerSecond = 6f;

    /// <summary>Steps taken so far. The sim's only clock.</summary>
    public long Tick { get; private set; }

    /// <summary>What has happened since the view last emptied this list.</summary>
    public List<SimEvent> Events { get; } = [];

    /// <summary>One-line messages for the HUD since the view last emptied this list.</summary>
    public List<string> Messages { get; } = [];

    /// <summary>Sim time in seconds: the sum of every step so far. Moving lights and clips run on it.</summary>
    public double Seconds { get; private set; }

    /// <summary>Starts at a named pad. Falls back to the middle of the first room if the pad is missing.</summary>
    public static GameSim AtPad(
        Level level, string padId, PlayerTuning? tuning = null, GuardTuning? guardTuning = null, Difficulty? difficulty = null, uint seed = 1,
        IReadOnlyList<WeaponDefinition>? loadout = null)
    {
        if (level.FindPad(padId) is PadDef pad)
        {
            return new GameSim(level, pad.Position, pad.YawDegrees * MathF.PI / 180f, tuning, seed, loadout, guardTuning, difficulty);
        }

        Room first = level.Rooms[0];
        return new GameSim(
            level, new Vector3(first.Centre.X, first.FloorAt(first.Centre), first.Centre.Y), 0f, tuning, seed, loadout, guardTuning, difficulty);
    }

    /// <summary>
    /// Breaks a lamp, if it can be broken and still works: the room goes darker for everyone, and the view is
    /// told to re-bake it. Returns true if it broke.
    /// </summary>
    public bool BreakLamp(int lamp)
    {
        if (lamp < 0 || lamp >= Level.Lamps.Count || !State.LampLit[lamp] || !Level.Lamps[lamp].Def.Breakable)
        {
            return false;
        }

        State.LampLit[lamp] = false;
        Events.Add(new SimEvent(SimEventKind.LampBroken, lamp, Level.Lamps[lamp].Def.Position));
        Guards.OnLampBroken(Level.Lamps[lamp].Def.Position, Level.Lamps[lamp].Room);
        return true;
    }

    /// <summary>The working lamp nearest a point, or −1. For the debug key that breaks one.</summary>
    public int NearestLitLamp(Vector3 point) => NearestLitLamp(point, float.MaxValue);

    /// <summary>Reports a short flash of light, such as a muzzle flash, for the view to draw.</summary>
    /// <param name="position">Where it is.</param>
    /// <param name="radius">How far it lights, in metres.</param>
    public void Flash(Vector3 position, float radius) =>
        Events.Add(new SimEvent(SimEventKind.Flash, -1, position, radius));

    /// <summary>Advances one fixed step.</summary>
    public void Step(in PlayerCommand command, float stepSeconds)
    {
        Tick++;
        Seconds += stepSeconds;
        int messagesBefore = Messages.Count;
        Feats.Begin();
        _commanded = command.Buttons;

        // Once the player is down nothing they press does anything; the world goes on without them.
        // Nor in a mission's staged last moment (GameSim.Finale.cs), nor under a parachute (GameSim.Jump.cs).
        // Nor once they are aboard a plane (GameSim.Boarding.cs).
        // From coming in to be taken, they are walked to where they are to stand (GameSim.Cabin.cs).
        // Nor on the way in by helicopter, and down its rope (GameSim.RopeIn.cs).
        BeginRopeIn();
        BeginStowed();
        NoteUse(command);
        // Nor while they are held at gunpoint, or run to a plane (GameSim.Capture.cs, GameSim.Ramp.cs).
        // Nor in a scene played from their own eyes (GameSim.Scenes.cs).
        BeginScenes();
        PlayerCommand input = PlayerDead || FinaleHolds || Jumping || Boarded || RopingIn || Grappling || Cradle == CradleStage.Going || InScene || RampStage == RampStage.Running ? PlayerCommand.Idle
            : Captive ? WalkedTo(Level.Def.Mission!.Capture!.Stand) : TakenBegun ? WalkedIn() : command;
        DeadSeconds = PlayerDead ? DeadSeconds + stepSeconds : 0f;
        ShowInventory = input.IsHeld(CommandButtons.Inventory);
        StepBlasts(input, stepSeconds);
        StepTorch(input);
        StepGoggles(input, stepSeconds);
        StepOverloader(input);

        // At a terminal or a safe the controls go to it, and the body stands still. Whatever is still held
        // on getting up counts for nothing until it has been let go.
        bool atScreen = Devices.Mode != ScreenMode.None;
        input = WithoutButtonsHeldFromScreen(input, atScreen);
        if (atScreen)
        {
            Devices.StepScreen(input, stepSeconds, Events, Messages);
            input = PlayerCommand.Idle;
        }

        if (Stowed)
        {
            // There is nothing to do in a crate but look out of it, and get out (GameSim.Stowed.cs).
            input = PlayerCommand.Idle with { LookYaw = input.LookYaw, LookPitch = input.LookPitch };
        }

        input = StepFavourKey(input, stepSeconds);
        bool usePressed = input.IsHeld(CommandButtons.Use) && (_previousButtons & CommandButtons.Use) == 0;
        _previousButtons = input.Buttons;

        // Aim first: while aiming it turns look into crosshair movement and keeps the wheel for zoom.
        bool gunUp = Weapons.Phase is WeaponPhase.Ready or WeaponPhase.Firing;
        if (_reloadNextStep)
        {
            // Last step's Use found nothing to use: on a gamepad that means reload.
            _reloadNextStep = false;
            input = input with { Buttons = input.Buttons | CommandButtons.Reload };
        }

        // A sword has no sights: Aim puts it up to block, and the view stays as it was.
        gunUp &= Weapons.Current?.Definition.Kind != WeaponKind.Sword;
        PlayerCommand acted = SeatedCommand(Aim.Step(input, gunUp ? Weapons.Current?.Definition : null, stepSeconds));
        acted = SparesDogs(acted);
        StepLean(input, stepSeconds);
        Player.SpeedScale = (1f + (Aim.Tuning.MoveScale - 1f) * Aim.Zoom) * WadeScale
            * (Weapons.Phase == WeaponPhase.Holstered ? 1f : Weapons.Current?.Definition.CarryScale ?? 1f);
        acted = HandsOnTheFloor(HandsInWater(WhileCarrying(acted)));
        bool wasSwimming = Player.Swimming;
        float falling = -Player.Velocity.Y;
        if (Jumping)
        {
            StepJump(command.Buttons, stepSeconds);
        }
        else if (Stowed)
        {
            StepStowed(command, stepSeconds);
        }
        else if (RopingIn || Grappling || Cradle == CradleStage.Going)
        {
            Player.Look(command.LookYaw, command.LookPitch);
        }
        else if (InScene)
        {
            StepScenes(command, stepSeconds);
        }
        else if (!Boarded && !CarriedOnRamp)
        {
            Player.Step(Level, State, acted, stepSeconds, Events);
            WatchTheEdge(command.Buttons);
            StepFall();
        }

        StepWater(stepSeconds, wasSwimming, falling);

        // After the player has moved, and in place of their moving once they are aboard.
        StepBoarding(stepSeconds);
        StepRamp(acted, stepSeconds);

        Vitals.Step(stepSeconds);

        switch (Weapons.Step(acted, stepSeconds))
        {
            case WeaponSignal.Fired:
                FireShot();
                break;
            case WeaponSignal.DryFire:
                Events.Add(new SimEvent(SimEventKind.DryFire, -1, Player.Eye));
                break;
            case WeaponSignal.ReloadStarted:
                Events.Add(new SimEvent(SimEventKind.ReloadStarted, -1, Player.Eye, Detail: Weapons.CurrentIndex));
                break;
            case WeaponSignal.ReloadClicked:
                Events.Add(new SimEvent(SimEventKind.ReloadClicked, -1, Player.Eye, Detail: Weapons.CurrentIndex));
                break;
            case WeaponSignal.Switched:
                Events.Add(new SimEvent(SimEventKind.WeaponSwitched, -1, Player.Eye, Detail: Weapons.CurrentIndex));
                break;
            case WeaponSignal.StrikeStarted:
                Events.Add(new SimEvent(SimEventKind.MeleeSwing, -1, Player.Eye));
                break;
            case WeaponSignal.StrikeLanded:
                LandStrike();
                break;
            case WeaponSignal.KnifeThrown:
                ThrowKnife();
                break;
            case WeaponSignal.GrenadePinPulled:
                Events.Add(new SimEvent(SimEventKind.GrenadePin, -1, Player.Eye));
                NotePin();
                break;
            case WeaponSignal.GrenadeThrown:
                ThrowGrenade();
                break;
            case WeaponSignal.ToolUsed:
                UseTool();
                break;
            case WeaponSignal.ChangeStarted:
                Events.Add(new SimEvent(SimEventKind.FormChanging, -1, Player.Eye, PlayerWeapons.ChangeSeconds, Detail: Weapons.CurrentIndex));
                break;
            case WeaponSignal.FormChanged:
                Events.Add(new SimEvent(SimEventKind.FormChanged, -1, Player.Eye, Detail: Weapons.CurrentIndex));
                break;
            case WeaponSignal.ChangeRefused:
                Messages.Add("NO SILENCER TO FIT");
                break;
        }

        StepWhiteOut(stepSeconds);
        StepThrown(stepSeconds);
        StepDarts();
        StepTripBombs(stepSeconds);

        // Devices first: holding Use on a reader mustn't also open the door beside it with the same press.
        bool deviceTookUse = Devices.Step(SeenPlayer(), input.IsHeld(CommandButtons.Use), usePressed, stepSeconds, Seconds, Events, Messages);

        StepSteamAndCouplings(input, stepSeconds);
        deviceTookUse |= StepScreening(usePressed && !deviceTookUse, stepSeconds);
        deviceTookUse |= StepRideOut(usePressed && !deviceTookUse, stepSeconds);
        deviceTookUse |= StepJet(command, usePressed && !deviceTookUse, stepSeconds);
        StepHunt(input.IsHeld(CommandButtons.Fire), stepSeconds);
        StepListening(input.IsHeld(CommandButtons.Fire), stepSeconds);
        bool ambushTookUse = StepAmbush(usePressed && !deviceTookUse, stepSeconds);
        StepSiege(stepSeconds);
        StepLure(stepSeconds);
        StepHandovers();
        StepFinale(stepSeconds);
        StepCabin(stepSeconds);
        StepCapture(stepSeconds);
        StepFugitive(stepSeconds);
        StepAllies(stepSeconds);

        // Before the partner, who would otherwise have a step in which the crew are still fair game.
        StepWalkOffs();
        StepTruce(stepSeconds);
        StepPartner(stepSeconds);
        StepPlug(stepSeconds);
        StepAsked();
        StepLecture();
        StepAlarmsCut();
        StepStormDoors(stepSeconds);
        StepParties(stepSeconds);
        StepReinforcements(stepSeconds);
        StepPursuit(stepSeconds);
        StepBreaches();
        StepHelicopters(stepSeconds);
        StepLock(stepSeconds);
        StepMouths(stepSeconds);
        StepDogs(stepSeconds);
        StepSleepers(stepSeconds);
        StepPressure();
        StepDrops();
        StepRopeIn(command.Buttons, stepSeconds);
        StepSleds(stepSeconds);
        StepLockdown();
        StepUnlocks();
        StepDoorHolds();

        // After the locks, so that whoever is let go looks for a way out through a door that is already open.
        StepJailbreak();
        StepHanging(stepSeconds);
        StepOverwatch();
        StepFavours();
        StepWallRun(stepSeconds);
        StepWitnesses();
        StepAlarmRunsOut(stepSeconds);
        StepReception();
        StepChanges();
        StepFilm();
        StepPower();
        StepTide(stepSeconds);
        StepStorm();
        StepBlizzard();
        StepNests(stepSeconds);
        StepCourse(stepSeconds);
        StepHack(stepSeconds);
        StepRadioCues();
        StepClocks(stepSeconds);
        StepTannoy();
        StepReckoning();
        StepTurrets(stepSeconds);
        StepDroneGuns(stepSeconds);
        StepTanks(stepSeconds);
        StepSetPieces();
        StepDestruct();
        StepFires(stepSeconds);
        StepTraps(stepSeconds);
        StepLeavers();
        StepOverhead();
        StepHazardsAndRides(input, stepSeconds);
        StepTrains();
        StepGlare(stepSeconds);
        StepWires();
        Guards.Headlamps = Headlamps;
        StepSnatch(stepSeconds);
        StepStandoff(stepSeconds);
        StepMovers(stepSeconds);
        StepCradle(stepSeconds);

        // A weapon left in the level comes to hand; a uniform is on from the moment it is taken.
        while (Devices.WeaponsFound.Count > 0)
        {
            (string id, int count) = Devices.WeaponsFound.Dequeue();
            if (Arsenal.Find(id) is WeaponDefinition left)
            {
                if (count > 0 && left.Kind == WeaponKind.Gun)
                {
                    TakeWeapon(left, count);
                }
                else
                {
                    TakeWeapon(count > 0 ? left with { StartingMagazine = count } : left);
                }
            }
        }

        bool wasDisguised = Guards.Disguised;
        if (Devices.HasUniform && !Guards.WearsUniform && !HandsInnocent)
        {
            // Said once, as the coat goes on: the one thing most likely to give it away at once.
            Messages.Add("PUT YOUR WEAPON AWAY");
        }

        // Where the mission starts you as one of the crowd, that is a disguise too, with nothing to put on.
        Guards.WearsUniform = Devices.HasUniform || PassesForOneOfThem();
        NoteUniformPutOn();

        // Armour picked up is put on at once.
        while (_armourWorn < Devices.ArmourTaken)
        {
            _armourWorn++;
            Vitals.AddArmour(PlayerVitals.MaxArmour);
        }

        // Then people: a hostage is freed by the same hold, unless a device already has it.
        int spokenBefore = Guards.Spoken.Count;
        bool personTookUse = People.Step(SeenPlayer(), input.IsHeld(CommandButtons.Use) && !deviceTookUse, stepSeconds, Seconds, Tick, Mission, Events, Messages);
        TakeTurnsToSpeak(spokenBefore);
        bool bombTookUse = StepTakeTripBomb(input.IsHeld(CommandButtons.Use), !deviceTookUse && !personTookUse && !ambushTookUse, stepSeconds);
        bombTookUse |= StepTakeOverloader(usePressed, !deviceTookUse && !personTookUse && !ambushTookUse && !bombTookUse);
        bool sitTookUse = StepSitting(usePressed && !deviceTookUse && !personTookUse && !ambushTookUse && !bombTookUse && Devices.Prompt.Text.Length == 0, stepSeconds);
        bool useLeft = usePressed && !deviceTookUse && !personTookUse && !ambushTookUse && !bombTookUse && !sitTookUse && !UseWhatIsAhead();
        useLeft &= !StepGrapple(useLeft && Devices.Prompt.Text.Length == 0, stepSeconds);
        bool bodyTookUse = StepCarry(useLeft && Devices.Prompt.Text.Length == 0, input.IsHeld(CommandButtons.Use), stepSeconds);
        if (useLeft && !bodyTookUse && UseAlsoReloads && Devices.Prompt.Text.Length == 0)
        {
            _reloadNextStep = true;
        }

        MakeFootstepNoise(stepSeconds);
        Guards.HoldWave = WaveWouldBeSeen();
        Guards.Step(SeenPlayer(), stepSeconds, Seconds, Events);
        ResolveBreaches();
        ReportFallsFromRopes();
        if (wasDisguised && !Guards.Disguised)
        {
            Messages.Add(Devices.HasUniform ? "THE UNIFORM IS NO USE NOW" : "THEY KNOW YOUR FACE NOW");
        }

        ResolveGuardShots();
        ResolveGuardSwings();
        StepEscort();
        KeepPlayerOffBodies();
        StepBodiesOnBelts(stepSeconds);
        PickUpGuns();
        Figures.Step(stepSeconds);

        // Doors don't shut on anyone standing: the player, or a figure on its feet.
        int bodies = 0;
        _footprints[bodies++] = new BodyFootprint(new Vector2(Player.Position.X, Player.Position.Z), Player.Tuning.Radius);
        for (int i = 0; i < Figures.States.Count; i++)
        {
            FigureState figure = Figures.States[i];
            if (figure.Solid)
            {
                _footprints[bodies++] = new BodyFootprint(new Vector2(figure.Position.X, figure.Position.Z), Figures.BodyRadius);
            }
        }

        Doors.Step(stepSeconds, _footprints.AsSpan(0, bodies), Events);

        // Last, so it judges the step as it ended: what was done, who went down, what is left.
        Mission.Step(this, stepSeconds);
        TakeTurnsOnTheAir(messagesBefore);
        NoteTheAir(messagesBefore);

        // And then the achievements, which only look (R68).
        Feats.Step(stepSeconds);
    }

    /// <summary>
    /// Walking over a gun on the floor takes it: its magazine as ammunition if the player already carries
    /// one like it, the gun itself if not. Nobody aboard anything leans out for one.
    /// </summary>
    private void PickUpGuns()
    {
        if (!Boarded && Guards.TakeGunNear(Player.Position, out string gunId) && Arsenal.Find(gunId) is WeaponDefinition found)
        {
            TakeWeapon(found);
        }
    }

    private int _armourWorn;

    /// <summary>
    /// A weapon comes into the player's hands (R9): one already carried gives its magazine as ammunition, a
    /// new one joins the number keys. You carry everything you find.
    /// </summary>
    /// <param name="weapon">What it is.</param>
    /// <param name="rounds">How many rounds come with it in all, or 0 for what it holds: a pistol that holds one dart is no find by itself.</param>
    public void TakeWeapon(WeaponDefinition weapon, int rounds = 0)
    {
        int all = Math.Max(weapon.MagazineSize, rounds), slot = Weapons.Give(weapon, out bool isNew);
        if (all > weapon.MagazineSize)
        {
            Weapons.AddAmmo(slot, all - weapon.MagazineSize);
        }

        Events.Add(new SimEvent(SimEventKind.GunPickedUp, -1, Player.Position, all, Detail: slot));
        Messages.Add(isNew ? "PICKED UP " + weapon.Name
            : weapon.Kind == WeaponKind.Gun ? $"{weapon.Name}: {all} ROUNDS"
            : weapon.Name);
    }

    /// <summary>What guards may know of the player at this step.</summary>
    private PlayerSeen SeenPlayer()
    {
        Vector3 velocity = Player.Velocity;
        // The kettle in the hand is a kettle: nobody takes it for a weapon.
        // Changing its silencer over, it is as plain to see as ever; a suitcase counts once it has come open.
        bool gunUp = Weapons.Phase is WeaponPhase.Ready or WeaponPhase.Firing or WeaponPhase.Changing && Weapons.Current?.Definition.Kind != WeaponKind.Tool;
        return new PlayerSeen(
            Player.Position, ViewEye, Player.Height, Player.Room, new Vector2(velocity.X, velocity.Z).Length(),
            Player.Crouched, Player.Yaw, Aim.Direction(Player.Yaw, Player.Pitch), gunUp, !Vitals.IsDown && !Submerged && !Jumping && !Boarded && !RopingIn && !Stowed && !Captive && !InScene && RampStage is not (RampStage.Running or RampStage.Landed or RampStage.Over), MathF.Abs(Lean) > 0.3f, Weapons.OpeningAGun);
    }

    /// <summary>
    /// Anyone on their feet is solid: the player is moved out of them. The player gives way, never the
    /// figure, so a guard can't be shoved about; walls are sorted out by the player's own step that follows.
    /// </summary>
    private void KeepPlayerOffBodies()
    {
        float apart = Player.Tuning.Radius + Figures.BodyRadius;
        for (int i = 0; i < Figures.States.Count && !Boarded && !InScene && !CarriedOnRamp; i++)
        {
            FigureState figure = Figures.States[i];
            Vector2 offset = new(Player.Position.X - figure.Position.X, Player.Position.Z - figure.Position.Z);
            float distanceSquared = offset.LengthSquared();
            bool sameLevel = Player.Position.Y < figure.Position.Y + Guards.Tuning.Height && Player.Position.Y + Player.Height > figure.Position.Y;
            if (!figure.Solid || figure.GivesWay || !sameLevel || distanceSquared >= apart * apart)
            {
                continue;
            }

            float distance = MathF.Sqrt(distanceSquared);

            // Standing exactly on it (never in play): back out the way the player came.
            Vector2 away = distance > 1e-4f ? offset / distance : new Vector2(MathF.Sin(Player.Yaw), MathF.Cos(Player.Yaw));
            Player.Nudge(Level, State, away * (apart - distance));
        }
    }

    /// <summary>A bullet landing this close to a lamp breaks it, in metres. The fitting is 0.6 m across.</summary>
    public const float LampHitRadius = 0.45f;

    private int NearestLitLamp(Vector3 point, float within)
    {
        int nearest = -1;
        float best = within * within;
        for (int i = 0; i < Level.Lamps.Count; i++)
        {
            float distance = Vector3.DistanceSquared(point, Level.Lamps[i].Def.Position);
            if (State.LampLit[i] && Level.Lamps[i].Def.Breakable && distance < best)
            {
                best = distance;
                nearest = i;
            }
        }

        return nearest;
    }

}
