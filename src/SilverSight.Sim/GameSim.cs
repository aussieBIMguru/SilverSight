using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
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
        Level = level;
        State = new LevelState(level);
        Doors = new Doors(level, State);
        Player = new PlayerBody(level, start, yaw, tuning);
        Weapons = new PlayerWeapons(loadout ?? Arsenal.CoreFour);
        Figures = new Figures(level);
        _random = new SimRandom(seed);

        // Guards draw from their own stream, so a change to how they think never shifts where shots land.
        Guards = new Guards(level, State, Doors, Figures, new SimRandom(seed * 7919u + 17u), guardTuning);
        Devices = new Devices(level, State, Doors, Guards);
        _footprints = new BodyFootprint[1 + level.Figures.Count];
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
    public Vector3 ViewEye => Player.Eye + LeanOffset;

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
        Level level, string padId, PlayerTuning? tuning = null, GuardTuning? guardTuning = null, Difficulty? difficulty = null, uint seed = 1)
    {
        if (level.FindPad(padId) is PadDef pad)
        {
            return new GameSim(level, pad.Position, pad.YawDegrees * MathF.PI / 180f, tuning, seed, guardTuning: guardTuning, difficulty: difficulty);
        }

        Room first = level.Rooms[0];
        return new GameSim(
            level, new Vector3(first.Centre.X, first.FloorAt(first.Centre), first.Centre.Y), 0f, tuning, seed, guardTuning: guardTuning, difficulty: difficulty);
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

        // Once the player is down nothing they press does anything; the world goes on without them.
        PlayerCommand input = PlayerDead ? PlayerCommand.Idle : command;
        DeadSeconds = PlayerDead ? DeadSeconds + stepSeconds : 0f;
        ShowInventory = input.IsHeld(CommandButtons.Inventory);
        StepBlasts(input, stepSeconds);

        // At a terminal or a safe the controls go to it, and the body stands still.
        if (Devices.Mode != ScreenMode.None)
        {
            Devices.StepScreen(input, stepSeconds, Events, Messages);
            input = PlayerCommand.Idle;
        }

        bool usePressed = input.IsHeld(CommandButtons.Use) && (_previousButtons & CommandButtons.Use) == 0;
        _previousButtons = input.Buttons;

        // Aim first: while aiming it turns look into crosshair movement and keeps the wheel for zoom.
        bool gunUp = Weapons.Phase is WeaponPhase.Ready or WeaponPhase.Firing;
        PlayerCommand acted = Aim.Step(input, gunUp ? Weapons.Current?.Definition : null, stepSeconds);
        StepLean(input, stepSeconds);
        Player.SpeedScale = 1f + (Aim.Tuning.MoveScale - 1f) * Aim.Zoom;
        Player.Step(Level, State, acted, stepSeconds, Events);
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
        }

        // Devices first: holding Use on a reader mustn't also open the door beside it with the same press.
        bool deviceTookUse = Devices.Step(SeenPlayer(), input.IsHeld(CommandButtons.Use), usePressed, stepSeconds, Seconds, Events, Messages);
        if (usePressed && !deviceTookUse)
        {
            UseWhatIsAhead();
        }

        MakeFootstepNoise(stepSeconds);
        Guards.Step(SeenPlayer(), stepSeconds, Seconds, Events);
        ResolveGuardShots();
        KeepPlayerOffBodies();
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
    }

    /// <summary>
    /// Walking over a gun on the floor takes its magazine: the rounds go to the same gun if the player
    /// carries one. (Taking the gun itself as a new weapon comes with pickups, in a later round.)
    /// </summary>
    private void PickUpGuns()
    {
        if (!Guards.TakeGunNear(Player.Position, out string gunId))
        {
            return;
        }

        for (int i = 0; i < Weapons.Slots.Count; i++)
        {
            WeaponDefinition gun = Weapons.Slots[i].Definition;
            if (gun.Id == gunId)
            {
                Weapons.AddAmmo(i, gun.MagazineSize);
                Events.Add(new SimEvent(SimEventKind.GunPickedUp, -1, Player.Position, gun.MagazineSize, Detail: i));
                Messages.Add($"{gun.Name.ToUpperInvariant()}: {gun.MagazineSize} ROUNDS");
                return;
            }
        }

        Events.Add(new SimEvent(SimEventKind.GunPickedUp, -1, Player.Position, Detail: -1));
    }

    /// <summary>How often the player's footsteps and gunfire are passed to the guards' ears, in seconds.</summary>
    public const float NoiseEverySeconds = 0.25f;

    /// <summary>
    /// The noise of the player's feet, a few times a second: running carries, walking carries a little,
    /// crouching makes none (the round's hearing table).
    /// </summary>
    private void MakeFootstepNoise(float stepSeconds)
    {
        _shotNoiseIn -= stepSeconds;
        _footNoiseIn -= stepSeconds;
        if (_footNoiseIn > 0f)
        {
            return;
        }

        _footNoiseIn = NoiseEverySeconds;
        float speed = new Vector2(Player.Velocity.X, Player.Velocity.Z).Length();
        GuardTuning tuning = Guards.Tuning;
        float metres = !Player.Grounded || Player.Crouched || speed < SpeedCountsAsMoving ? 0f
            : speed > tuning.RunningAbove ? tuning.RunStepMetres
            : tuning.WalkStepMetres;
        if (metres > 0f)
        {
            Guards.OnNoise(Player.Position + Vector3.UnitY * 0.2f, Player.Room, metres, gunshot: false, NoiseEverySeconds);
            Devices.OnNoise(Player.Position + Vector3.UnitY * 0.2f, Player.Room, metres);
        }
    }

    /// <summary>What guards may know of the player at this step.</summary>
    private PlayerSeen SeenPlayer()
    {
        Vector3 velocity = Player.Velocity;
        bool gunUp = Weapons.Phase is WeaponPhase.Ready or WeaponPhase.Firing;
        return new PlayerSeen(
            Player.Position, ViewEye, Player.Height, Player.Room, new Vector2(velocity.X, velocity.Z).Length(),
            Player.Crouched, Player.Yaw, Aim.Direction(Player.Yaw, Player.Pitch), gunUp, !Vitals.IsDown, MathF.Abs(Lean) > 0.3f);
    }

    /// <summary>
    /// Anyone on their feet is solid: the player is moved out of them. The player gives way, never the
    /// figure, so a guard can't be shoved about; walls are sorted out by the player's own step that follows.
    /// </summary>
    private void KeepPlayerOffBodies()
    {
        float apart = Player.Tuning.Radius + Figures.BodyRadius;
        for (int i = 0; i < Figures.States.Count; i++)
        {
            FigureState figure = Figures.States[i];
            Vector2 offset = new(Player.Position.X - figure.Position.X, Player.Position.Z - figure.Position.Z);
            float distanceSquared = offset.LengthSquared();
            bool sameLevel = Player.Position.Y < figure.Position.Y + Guards.Tuning.Height && Player.Position.Y + Player.Height > figure.Position.Y;
            if (!figure.Solid || !sameLevel || distanceSquared >= apart * apart)
            {
                continue;
            }

            float distance = MathF.Sqrt(distanceSquared);

            // Standing exactly on it (never in play): back out the way the player came.
            Vector2 away = distance > 1e-4f ? offset / distance : new Vector2(MathF.Sin(Player.Yaw), MathF.Cos(Player.Yaw));
            Player.Nudge(away * (apart - distance));
        }
    }

    /// <summary>
    /// Traces the shot just fired: from the eye, through the crosshair, off by the gun's spread. The nearest
    /// thing wins, whether wall, prop, door or body part (BRIEF §2). Reports the shot, what it struck, and
    /// its flash.
    /// </summary>
    private void FireShot()
    {
        WeaponDefinition gun = Weapons.Current!.Definition;
        Vector3 eye = ViewEye;
        bool moving = new Vector2(Player.Velocity.X, Player.Velocity.Z).Length() > SpeedCountsAsMoving || !Player.Grounded;

        // Spread: tilt the aim by a random point in a disc whose radius is the tangent of the spread angle.
        // The shot that was just fired has already added its own bloom, which belongs to the next one.
        Vector3 aim = Aim.Direction(Player.Yaw, Player.Pitch);
        float degrees = MathF.Max(0f, Weapons.SpreadDegrees(moving, Aim.Aiming) - gun.SpreadPerShotDegrees * (Aim.Aiming ? gun.AimSpreadScale : 1f));
        float spread = MathF.Tan(degrees * MathF.PI / 180f);
        Vector2 off = _random.NextInDisc() * spread;
        Vector3 right = Vector3.Normalize(Vector3.Cross(aim, Vector3.UnitY));
        Vector3 up = Vector3.Cross(right, aim);
        Vector3 direction = Vector3.Normalize(aim + right * off.X + up * off.Y);

        Events.Add(new SimEvent(SimEventKind.ShotFired, -1, eye, Weapons.LastShotNoiseMetres, direction, Weapons.CurrentIndex));
        if (gun.FlashRadius > 0f)
        {
            Flash(eye + aim * 0.6f, gun.FlashRadius);
        }

        int eyeRoom = Level.FindRoom(eye, Player.Room);

        // Guards hear it by the same routes the player's ears use. A burst is one noise, not ten.
        if (_shotNoiseIn <= 0f)
        {
            _shotNoiseIn = NoiseEverySeconds;
            Guards.OnNoise(eye, eyeRoom, Weapons.LastShotNoiseMetres, gunshot: true);
            Devices.OnNoise(eye, eyeRoom, Weapons.LastShotNoiseMetres);
        }

        bool hitWorld = Level.RayCast(State, eye, direction, ShotRange, eyeRoom, out RayHit worldHit);
        float reach = hitWorld ? worldHit.Distance : ShotRange;

        if (Figures.RayCast(eye, direction, reach, Seconds, out int figure, out BodyHit bodyHit))
        {
            Vector3 point = eye + direction * bodyHit.Distance;
            float roundDamage = gun.DamageAt(bodyHit.Distance);
            FigureHit result = Figures.ApplyHit(figure, bodyHit, roundDamage, direction, point, Seconds, Events);
            Guards.OnShot(figure, result, bodyHit.Part, bodyHit.LocalPoint, direction, eye, roundDamage, Events);
            Events.Add(new SimEvent(SimEventKind.BulletHit, figure, point, bodyHit.Distance, -direction, (int)SurfaceKind.Flesh));
            return;
        }

        if (!hitWorld)
        {
            return;
        }

        // A shot that strikes a lamp's fitting puts it out; one on an alarm button breaks it.
        StrikeWorld(worldHit);
    }

    /// <summary>How far a strike with a gun reaches, in metres across the floor. A first guess.</summary>
    public const float MeleeReach = 1.5f;

    /// <summary>How far off the view's centre line someone can be and still be struck, as a cosine (about 40°).</summary>
    public const float MeleeConeCosine = 0.77f;

    /// <summary>
    /// The moment a strike connects. Someone on their feet within reach and ahead, with nothing between, is
    /// knocked out: down for good, but alive (D-81). Otherwise the gun thumps whatever is in front, or
    /// swings through air.
    /// </summary>
    /// <remarks>
    /// For now every figure counts as unaware, so every blow knocks out. When guards arrive (M4) the same
    /// blow will knock out only one who is unaware or has surrendered, and merely hurt one who is fighting.
    /// </remarks>
    private void LandStrike()
    {
        Vector3 eye = Player.Eye;
        int eyeRoom = Level.FindRoom(eye, Player.Room);
        int figure = Figures.FindInReach(eye, Player.Yaw, MeleeReach, MeleeConeCosine);
        if (figure >= 0)
        {
            Vector3 point = Figures.StrikePoint(figure);
            if (Level.HasLineOfSight(State, eye, point, eyeRoom))
            {
                // Knocked out if he didn't see it coming or has his hands up; otherwise only hurt.
                Guards.OnStruck(figure, Player.Position, Seconds, Events);
                Events.Add(new SimEvent(SimEventKind.MeleeHit, figure, point, Detail: (int)SurfaceKind.Flesh));
                return;
            }
        }

        Vector3 forward = Spectator.Forward(Player.Yaw, Player.Pitch);
        if (Level.RayCast(State, eye, forward, MeleeReach, eyeRoom, out RayHit hit))
        {
            SurfaceKind surface = Surfaces.FromTexture(Level.TextureAt(hit));
            Events.Add(new SimEvent(SimEventKind.MeleeHit, -1, hit.Point, Direction: hit.Normal, Detail: (int)surface));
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

    /// <summary>Use: the nearest button within reach and ahead, or failing that the nearest door.</summary>
    private void UseWhatIsAhead()
    {
        PlayerTuning tuning = Player.Tuning;
        Vector3 eye = Player.Eye;
        Vector3 forward = Spectator.Forward(Player.Yaw, 0f);

        int button = -1;
        float nearest = tuning.UseReach;
        for (int i = 0; i < Level.Def.Buttons.Count; i++)
        {
            Vector3 to = Level.Def.Buttons[i].Position - eye;
            float distance = to.Length();
            Vector3 flat = new(to.X, 0f, to.Z);
            bool ahead = flat.LengthSquared() < 0.01f || Vector3.Dot(Vector3.Normalize(flat), forward) >= tuning.UseConeCosine;
            if (distance < nearest && ahead && Level.HasLineOfSight(State, eye, Level.Def.Buttons[i].Position - Vector3.Normalize(to) * 0.1f, Player.Room))
            {
                nearest = distance;
                button = i;
            }
        }

        if (button >= 0)
        {
            PressButton(button);
            return;
        }

        int door = Doors.FindUsable(eye, Player.Yaw, Player.Room, tuning.UseReach, tuning.UseConeCosine);
        if (door < 0)
        {
            return;
        }

        // A locked door, or one with no handle on this side, says so and stays shut.
        if (Devices.MayOpen(door, Player.Room, new Vector2(Player.Position.X, Player.Position.Z), out string why))
        {
            Doors.Use(door, Events);
        }
        else
        {
            Messages.Add(why);
            Events.Add(new SimEvent(SimEventKind.Refused, door, eye));
        }
    }

    private void PressButton(int index)
    {
        ButtonDef button = Level.Def.Buttons[index];
        Events.Add(new SimEvent(SimEventKind.ButtonPressed, index, button.Position));
        switch (button.Action)
        {
            case ButtonAction.Hurt:
                Vector3 towards = button.Position - Player.Eye;
                Vitals.Hurt(ButtonAmount, towards.LengthSquared() > 0f ? Vector3.Normalize(towards) : Vector3.UnitX, Player.Position, Events);
                Messages.Add(Vitals.IsDown ? "YOU ARE DOWN" : "HIT");
                break;

            case ButtonAction.Heal:
                Vitals.Heal(ButtonAmount);
                Messages.Add("HEALTH");
                break;

            case ButtonAction.Armour:
                Vitals.AddArmour(PlayerVitals.MaxArmour);
                Messages.Add("BODY ARMOUR");
                break;

            case ButtonAction.Ammo:
                for (int i = 0; i < Weapons.Slots.Count; i++)
                {
                    Weapons.AddAmmo(i, Weapons.Slots[i].Definition.MagazineSize);
                }

                Messages.Add("AMMUNITION");
                break;

            case ButtonAction.Alarm:
                // The player can shut the alarm off at a button, but has no reason to raise it. A button that
                // has been shot out does nothing for anyone.
                if (Guards.IsAlarmButtonBroken(index))
                {
                    Messages.Add("BROKEN");
                }
                else if (Guards.AlarmOn)
                {
                    Guards.StopAlarm(Events);
                    Messages.Add("ALARM OFF");
                }

                break;
        }
    }
}
