using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Art;
using SilverSight.Game.Debug;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Player;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Rendering;

/// <summary>What to draw this redraw.</summary>
/// <param name="Camera">Where the camera is.</param>
/// <param name="Look">Picture switches.</param>
/// <param name="FirstPerson">True for the player's own eyes: the gun is drawn. False for the free camera.</param>
/// <param name="Crosshair">Where the crosshair is, as tangents off the view's centre; zero from the hip.</param>
/// <param name="MapLines">Draw the room and portal overlay.</param>
public readonly record struct SceneRequest(CameraPose Camera, WorldLook Look, bool FirstPerson, N.Vector2 Crosshair, bool MapLines);

/// <summary>
/// Turns the sim into the 3D picture: the level, the figures, bullet marks, tracers, live lights and the gun
/// in hand. It reads the sim and its events and never changes it (ENGINE §1).
/// </summary>
public sealed partial class GamePresenter : IDisposable
{
    /// <summary>Where a tracer starts, from the eye: to the right, below and ahead, about where the barrel is.</summary>
    private static readonly N.Vector3 BarrelFromEye = new(0.12f, -0.1f, 0.5f);

    /// <summary>How far a tracer runs when the shot hit nothing, in metres.</summary>
    private const float TracerIntoSky = 80f;

    private readonly GraphicsDevice _device;
    private readonly LevelView _level;
    private readonly WeaponView _weapon;
    private readonly EffectsView _effects;
    private readonly DynamicLights _lights = new();
    private readonly LineBatch _lines;
    private float _sinceRedraw;
    private float _lastYaw;
    private float _lastPitch;
    private Vector2 _turnRate;

    /// <summary>Builds the views for a sim.</summary>
    public GamePresenter(GraphicsDevice device, Effect worldEffect, GameSim sim, TextureSet textures)
    {
        _device = device;
        _level = new LevelView(device, worldEffect, sim.Level, sim.State, textures);
        _weapon = new WeaponView(device, sim.Weapons, textures);
        _effects = new EffectsView(device, textures);
        _lines = new LineBatch(device);
        _setPieces = new SetPieceView(device, sim.Level, textures);
        _level.SetPieces = _setPieces;
        _armoury = new ArmouryView(device, textures);
        _level.Armoury = _armoury;
        _trains = new TrainView(device, sim.Level, textures);
        _level.Trains = _trains;
        _helicopters = new HelicopterView(device, sim.Level, textures);
        _level.Helicopters = _helicopters;
        _speedboats = new SpeedboatView(device, sim.Level, textures);
        _level.Speedboats = _speedboats;
        _snowmobiles = new SnowmobileView(device, sim.Level, textures);
        _level.Snowmobiles = _snowmobiles;
        _jet = new JetView(device, sim.Level, textures);
        _level.Jet = _jet;
        _dogs = new DogView(device, sim.Level, textures);
        _level.Dogs = _dogs;
    }

    private readonly SetPieceView _setPieces;
    /// <summary>How many strikes' worth of sparks come out of a board as it blows.</summary>
    private const int WiringSparks = 7;

    private readonly ArmouryView _armoury;
    private readonly TrainView _trains;
    private readonly HelicopterView _helicopters;
    private readonly SpeedboatView _speedboats;
    private readonly SnowmobileView _snowmobiles;
    private readonly DogView _dogs;

    /// <summary>The level view, for what was in view and how much was drawn.</summary>
    public LevelView Level => _level;

    /// <summary>The gun in hand.</summary>
    public WeaponView Weapon => _weapon;

    /// <summary>Bullet marks and tracers.</summary>
    public EffectsView Effects => _effects;

    /// <summary>Triangles drawn at the last redraw, gun included.</summary>
    public int TriangleCount { get; private set; }

    /// <summary>
    /// Acts on what the sim reported since last time: re-bakes rooms, starts flashes and tracers, leaves
    /// bullet marks, kicks the gun. Does not empty the list; the caller does, once every listener has seen it.
    /// </summary>
    public void ApplyEvents(GameSim sim)
    {
        foreach (SimEvent simEvent in sim.Events)
        {
            // Whatever jolts the view: an explosion, a hit, a slab landing, the place shuddering (ViewShake).
            _shake.Jolt(ViewShake.For(simEvent, sim.Player.Eye));
            switch (simEvent.Kind)
            {
                case SimEventKind.RockFell:
                    // A piece of roof landing throws up dust where it fell (R36).
                    _effects.AddDust(sim.Level, sim.State, simEvent.Position, ViewShake.LandingRadius);
                    break;

                case SimEventKind.DropWarning:
                    // Grit out of the shaft men are about to come down (R46).
                    _effects.AddDust(sim.Level, sim.State, simEvent.Position - N.Vector3.UnitY * 0.4f, DropGritMetres);
                    break;

                case SimEventKind.BurstWentOff:
                    _effects.AddBurst(sim.Level, sim.State, simEvent.Position, (BurstKind)simEvent.Detail, simEvent.Amount);
                    break;

                case SimEventKind.LiftCarried:
                    _effects.CarryMarks(sim.Level.Rooms[simEvent.Subject], simEvent.Amount);
                    break;

                case SimEventKind.WindowCrashed:
                    _effects.AddShards(sim.Level, sim.State, simEvent.Position, simEvent.Direction);
                    break;

                case SimEventKind.PaneStarred:
                    _effects.AddMark(sim.Level, sim.State, simEvent.Position, simEvent.Direction, SurfaceKind.Glass, simEvent.Amount, simEvent.Subject);
                    break;

                case SimEventKind.GasVented:
                    _effects.AddGas(simEvent.Position, simEvent.Amount);
                    break;

                case SimEventKind.LampBroken:
                    // Only noted here: a blast that breaks three lamps should bake their rooms once, not thrice.
                    _level.NoteLampBroken(simEvent.Subject);
                    break;

                case SimEventKind.PowerSwitched:
                    _level.NotePowerSwitched();
                    break;

                case SimEventKind.FireCaught:
                    // It goes up with a puff, and lights the place from then on.
                    _effects.AddExplosion(sim.Level, sim.State, simEvent.Position + N.Vector3.UnitY * 0.6f, CatchPuffMetres);
                    if (simEvent.Subject >= 0)
                    {
                        _level.NoteLampLit(simEvent.Subject);
                    }

                    break;

                case SimEventKind.Flash:
                    _lights.AddFlash(sim.Level, sim.State, simEvent.Position, simEvent.Amount);
                    break;

                case SimEventKind.Explosion:
                    // The sim asks for the flash itself; the scorch is ours (and the jolt, above).
                    _effects.AddScorch(sim.Level, sim.State, simEvent.Position, simEvent.Amount);
                    _effects.AddExplosion(sim.Level, sim.State, simEvent.Position, simEvent.Amount);
                    break;

                case SimEventKind.IceBroken:
                    _effects.AddIceBreak(simEvent.Position, simEvent.Amount);
                    break;

                case SimEventKind.Geyser:
                    _effects.AddGeyser(simEvent.Position, simEvent.Amount);
                    break;

                case SimEventKind.GuardFired:
                    // A guard's shot: a flash at his muzzle. Its streak comes with the round's own event.
                    _lights.AddFlash(sim.Level, sim.State, simEvent.Position, GuardFlashRadius);
                    break;

                case SimEventKind.ShotFired:
                    if (simEvent.Detail >= 0 && simEvent.Detail < sim.Weapons.Slots.Count)
                    {
                        _weapon.OnShot(sim.Weapons.Slots[simEvent.Detail].Definition);
                        _effects.AddCase(sim, sim.Weapons.Slots[simEvent.Detail].Definition);
                    }

                    break;

                case SimEventKind.Lightning:
                    Lightning(sim);
                    break;

                case SimEventKind.Tracer:
                    (N.Vector3 from, N.Vector3 to) = TracerOf(simEvent);
                    _effects.AddTracer(from, to);
                    if (EffectsView.SeaMetBy(sim.Level.Def.Sky, simEvent.Position, simEvent.Direction, simEvent.Amount, sim.Seconds) is N.Vector3 sea)
                    {
                        _effects.AddImpact(sim.Level, sim.State, sea, N.Vector3.UnitY, ImpactLooks.Of(sim.Level.Def.Sky.SeaTexture, SurfaceKind.Water), N.Vector3.Distance(sea, sim.ViewEye));
                    }

                    break;

                case SimEventKind.RoundTurned:
                    // Sparks off a blade, and nothing for a mark to be left on.
                    _effects.AddImpact(sim.Level, sim.State, simEvent.Position, simEvent.Direction, ImpactLooks.Of(string.Empty, SurfaceKind.Metal), N.Vector3.Distance(simEvent.Position, sim.ViewEye));
                    break;

                case SimEventKind.WiringBlown:
                    // The same sparks, several times over, each a little way from the last.
                    for (int i = 0; i < WiringSparks; i++)
                    {
                        (float sin, float cos) = MathF.SinCos(i * MathF.Tau / WiringSparks);
                        N.Vector3 off = new(simEvent.Direction.Z * sin, cos, simEvent.Direction.X * sin);
                        _effects.AddImpact(sim.Level, sim.State, simEvent.Position + off * 0.12f, N.Vector3.Normalize(simEvent.Direction + off * 0.5f), ImpactLooks.Of(string.Empty, SurfaceKind.Metal), N.Vector3.Distance(simEvent.Position, sim.ViewEye));
                    }

                    break;

                case SimEventKind.BulletHit:
                    if (simEvent.Subject >= 0 || (SurfaceKind)simEvent.Detail != SurfaceKind.Flesh)
                    {
                        // The player being hit names nobody, and would be a cloud in their own eyes.
                        _effects.AddImpact(sim.Level, sim.State, simEvent.Position, simEvent.Direction, ImpactLooks.Of(simEvent.Texture, (SurfaceKind)simEvent.Detail), N.Vector3.Distance(simEvent.Position, sim.ViewEye));
                    }

                    // A door moves, so a mark on one belongs to the door; a mark on a prop goes with it (EffectsView.Marks.cs).
                    if (simEvent.Door >= 0)
                    {
                        _level.AddDoorMark(simEvent.Door, simEvent.Position, simEvent.Direction, (SurfaceKind)simEvent.Detail);
                    }
                    else
                    {
                        _effects.AddMark(sim.Level, sim.State, simEvent.Position, simEvent.Direction, (SurfaceKind)simEvent.Detail, prop: simEvent.Prop);
                    }

                    break;
            }
        }

        _level.RebuildBrokenLamps();
    }

    /// <summary>
    /// The two ends of a round's streak. The player's shot leaves the eye but is drawn from the barrel
    /// (ENGINE §5); a guard's from his muzzle. It ends where the round did, or a long way off if nothing
    /// stopped it. Pure, so it can be tested with no picture.
    /// </summary>
    public static (N.Vector3 From, N.Vector3 To) TracerOf(in SimEvent tracer)
    {
        N.Vector3 direction = tracer.Direction;
        N.Vector3 to = tracer.Position + direction * MathF.Min(tracer.Amount, TracerIntoSky);
        if (tracer.Detail != 0)
        {
            return (tracer.Position, to);
        }

        N.Vector3 across = N.Vector3.Cross(direction, N.Vector3.UnitY);
        N.Vector3 right = across.LengthSquared() > 1e-6f ? N.Vector3.Normalize(across) : N.Vector3.UnitX;
        N.Vector3 up = N.Vector3.Cross(right, direction);

        // A round that stops nearer than the barrel is long (a muzzle against a wall) leaves no streak to speak of.
        float ahead = MathF.Min(BarrelFromEye.Z, tracer.Amount);
        return (tracer.Position + right * BarrelFromEye.X + up * BarrelFromEye.Y + direction * ahead, to);
    }

    /// <summary>How wide the grit falls from a shaft men are coming down, in metres.</summary>
    public const float DropGritMetres = 0.9f;

    /// <summary>Seconds between one puff of a trail and the next.</summary>
    private const float TrailSeconds = 0.05f;

    private float _trail;

    /// <summary>What a rocket leaves behind it, and a helicopter that has been hit or lies burning.</summary>
    private void Smoke(GameSim sim, float frameSeconds)
    {
        _trail += frameSeconds;
        if (_trail < TrailSeconds)
        {
            return;
        }

        _trail = 0f;
        Powder(sim);
        foreach (ThrownThing thing in sim.Thrown)
        {
            if (thing.Kind == SilverSight.Sim.Weapons.WeaponKind.Rocket)
            {
                _effects.AddSmoke(thing.Position - thing.Velocity * 0.03f, 0.7f, 1.1f, new Color(176, 170, 160), burning: false);
            }
        }

        for (int i = 0; i < sim.Level.Def.Helicopters.Count; i++)
        {
            HelicopterStage stage = sim.HelicopterDoing(i);
            if (stage == HelicopterStage.Falling)
            {
                _effects.AddSmoke(sim.HelicopterPoint(i, new N.Vector3(0f, 1.1f, 1.6f)), 2.6f, 2f, new Color(44, 40, 38), burning: true);
            }
            else if (stage == HelicopterStage.Sinking)
            {
                // Steam, where what was burning meets the water.
                _effects.AddSmoke(sim.HelicopterCrash(i) + N.Vector3.UnitY * 0.8f, 3f, 1.6f, new Color(206, 214, 222), burning: false);
            }
            else if (sim.TankBurns(i) && stage is HelicopterStage.Attacking or HelicopterStage.Hovering)
            {
                N.Vector3 tank = SilverSight.Sim.GameSim.TankPlace;
                _effects.AddSmoke(sim.HelicopterPoint(i, tank with { X = tank.X * sim.CrewOf(i)!.TankHit, Z = tank.Z + 1f }), 1.4f, 1.3f, new Color(52, 48, 46), burning: true);
            }
            else if (stage == HelicopterStage.Down && !sim.HelicopterSinks(i) && sim.Level.Def.Helicopters[i].Gunners > 0 && (int)(sim.Seconds * 4.0) != (int)((sim.Seconds - TrailSeconds) * 4.0))
            {
                _effects.AddSmoke(sim.Level.Def.Helicopters[i].CrashAt + N.Vector3.UnitY * 1.4f, 2.4f, 3.4f, new Color(40, 36, 34), burning: true);
            }
        }
    }

    /// <summary>What a snowmobile with men on it throws up behind it, and what a wrecked one gives off.</summary>
    private void Powder(GameSim sim)
    {
        for (int i = 0; i < sim.Level.Def.Sleds.Count; i++)
        {
            SledSeen sled = sim.SledAt(i);
            N.Vector3 forward = new(-MathF.Sin(sled.Yaw), 0f, -MathF.Cos(sled.Yaw));
            if (sled.Speed > 3f)
            {
                _effects.AddPowder(sled.At - forward * 1.5f + N.Vector3.UnitY * 0.2f, forward * sled.Speed);
            }
            else if (sled.Stage == SledStage.Wrecked && (int)(sim.Seconds * 3.0) != (int)((sim.Seconds - TrailSeconds) * 3.0))
            {
                _effects.AddSmoke(sled.At + N.Vector3.UnitY * 0.6f, 1.3f, 2.4f, new Color(44, 40, 38), burning: true);
            }
        }
    }

    /// <summary>How far a guard's muzzle flash lights, in metres.</summary>
    public const float GuardFlashRadius = 5f;

    /// <summary>Advances everything that animates by one frame.</summary>
    public void Update(GameSim sim, float frameSeconds)
    {
        _sinceRedraw += frameSeconds;
        _lights.Update(frameSeconds);
        _effects.Update(frameSeconds);
        Smoke(sim, frameSeconds);
        _weapon.Update(sim, frameSeconds, _turnRate);
        _shake.Jolt(TrainView.ShakeAt(sim, sim.Player.Eye));
        _shake.Jolt(PlaneShake(sim));
        _shake.Jolt(JetShake(sim));
        LaunchTrail(sim, frameSeconds);
        _shake.Update(frameSeconds);
        _setPieces.Update(sim, _effects, frameSeconds);
    }

    /// <summary>How long an explosion's jolt to the view lasts at its strongest, and how far it tips the view (<see cref="ViewShake"/>).</summary>
    public const float ShakeSeconds = ViewShake.Seconds;

    /// <inheritdoc cref="ShakeSeconds"/>
    public const float ShakeRadians = ViewShake.Radians;

    /// <summary>True when the player has turned flashes and shake off: nothing jolts the view.</summary>
    public bool Calm
    {
        get => _shake.Calm;
        set => _shake.Calm = value;
    }

    private readonly ViewShake _shake = new();

    /// <summary>The jolt to the view, for anything that wants to know how hard it is being shaken.</summary>
    public ViewShake Shake => _shake;

    /// <summary>
    /// How hard an explosion jolts the view, 0 to 1: full within its radius, fading to nothing at four times that.
    /// </summary>
    public static float ShakeFor(float distance, float radius) => ViewShake.ForBlast(distance, radius);

    /// <summary>
    /// The player's camera for this redraw, and where the crosshair is. Look that hasn't reached the sim yet
    /// is applied at once: to the view from the hip, or to the crosshair while aiming, so neither waits for a
    /// step. A shot's kick tips the view up a little.
    /// </summary>
    public CameraPose PlayerCamera(GameSim sim, float alpha, float pendingYaw, float pendingPitch, out N.Vector2 crosshair)
    {
        crosshair = N.Vector2.Zero;
        if (sim.InScene)
        {
            // Not theirs to turn: a look would be there for a moment, and gone at the next step.
            pendingYaw = pendingPitch = 0f;
        }

        if (sim.Aim.Aiming && sim.Weapons.Current is WeaponSlot slot)
        {
            (crosshair, pendingYaw, pendingPitch) = PlayerAim.ApplyLook(
                sim.Aim.Offset, pendingYaw, pendingPitch, sim.Aim.FieldOfViewDegrees, sim.Aim.Tuning,
                PlayerAim.HasFreeCrosshair(slot.Definition));
        }

        CameraPose camera = CameraView.FromPlayer(sim.Level, sim.Player, alpha, pendingYaw, pendingPitch);

        // Leaning moves the eye out sideways. Dying drops it towards the floor and tips it back.
        float fallen = MathF.Min(1f, sim.DeadSeconds / DeathFallSeconds);
        fallen = fallen * fallen * (3f - 2f * fallen);

        // An explosion's jolt: two quick wobbles that die away.
        (float joltYaw, float joltPitch) = _shake.Offset;
        return camera with
        {
            // Flown out past the last room, the eye still counts as in the one it left: its air, and its view of the sky.
            Room = camera.Room < 0 && sim.InJet ? sim.Player.Room : camera.Room,
            Eye = camera.Eye + sim.LeanOffset + sim.SeatOffset - N.Vector3.UnitY * (DeathDropMetres * fallen),
            Yaw = camera.Yaw + joltYaw,
            Pitch = camera.Pitch + _weapon.CameraKickRadians + DeathTipRadians * fallen + joltPitch,
            Roll = sim.PreviousViewRoll + (sim.ViewRoll - sim.PreviousViewRoll) * alpha,
        };
    }

    /// <summary>When the player dies: how far the view drops, how far it tips back, and over how long.</summary>
    public const float DeathDropMetres = 1.1f;

    /// <inheritdoc cref="DeathDropMetres"/>
    public const float DeathTipRadians = 0.7f;

    /// <inheritdoc cref="DeathDropMetres"/>
    public const float DeathFallSeconds = 0.8f;

    /// <summary>Draws the scene into the low-res target and leaves the target closed.</summary>
    public void DrawScene(RetroTarget target, GameSim sim, in SceneRequest request)
    {
        CameraPose camera = request.Camera;
        if (_sinceRedraw > 0f)
        {
            _turnRate = new Vector2(
                MathHelper.WrapAngle(camera.Yaw - _lastYaw) / _sinceRedraw, (camera.Pitch - _lastPitch) / _sinceRedraw);
            _sinceRedraw = 0f;
        }

        _lastYaw = camera.Yaw;
        _lastPitch = camera.Pitch;

        float fieldOfView = request.FirstPerson ? sim.Aim.FieldOfViewDegrees : LevelView.FieldOfViewDegrees;
        // Alarm beacons turn for the alarm, and for a place that is coming apart (DestructDef).
        _lights.AlarmOn = sim.State.AlarmOn || sim.DestructRunning;
        _setPieces.Read(sim);
        _armoury.Read(sim, request.FirstPerson);
        _trains.Read(sim);
        _helicopters.Read(sim);
        _speedboats.Read(sim);
        _snowmobiles.Read(sim);
        _jet.Read(sim);
        _dogs.Read(sim);
        _lights.Headlamps = sim.Headlamps;
        _lights.Off = sim.State.MovingLightOff;
        _lights.Torches = sim.Guards;
        _lights.PlayerTorch = sim.TorchBeam(out SilverSight.Sim.World.LightBeam torch) ? torch : null;
        _lights.PlayerTorchRooms = sim.TorchRooms;
        _lights.PlayerTorchSpill = sim.Level.Def.Mission?.Torch is SilverSight.Sim.World.TorchDef carried ? (carried.SpillShare, carried.SpillMetres) : (0f, 0f);
        _level.WaterY = sim.TideY;
        _level.SkyFlash = SkyFlash(sim);
        _level.Whiteout = MathF.Max(sim.WhiteoutStrength, WaveWhite(sim));
        _level.SinceBlast = sim.SinceLanding;
        _level.NightVision = request.FirstPerson ? sim.GogglesDown : 0f;
        DrawFeed(sim, request.Look);
        _level.WithTheEye = (sim.Jumping || sim.Boarded || sim.RopingIn || sim.RampMoving) && request.FirstPerson ? camera.Eye - sim.ViewEye : N.Vector3.Zero;
        _jet.WithTheEye = _snowmobiles.WithTheEye = _helicopters.WithTheEye = _level.WithTheEye;
        _level.Draw(target, camera, request.Look, _lights, sim.Seconds, sim.Figures, _effects, fieldOfView, sim.Guards, sim.Devices, sim.Thrown, sim.Weapons);
        int triangles = _level.TriangleCount;

        // Tracers are things in the world: a wall or a crate in front of one hides it. The debug lines
        // after them are a plan, and show through everything.
        _effects.AddTracerLines(_lines);
        AddWeather(sim, camera);
        _lines.Draw(_level.View, _level.Projection, depthTested: true);
        if (request.MapLines)
        {
            LevelOverlay.Add(_lines, sim.Level, sim.State, _level.Portals, sim.Player);
            GuardOverlay.Add(_lines, sim);
        }

        _lines.Draw(_level.View, _level.Projection);

        if (request.FirstPerson && !sim.Jumping && !sim.Boarded && !sim.RopingIn && !sim.Stowed && !sim.InScene)
        {
            // The gun takes the light where the player stands: the room's, plus any beam he is caught in.
            N.Vector3 light = LightSampler.ForCharacter(sim.Level, sim.State, camera.Eye, camera.Room, out N.Vector3 towards);
            light += MovingLights.LightAt(sim.Level, sim.Seconds, camera.Eye, camera.Room);
            Vector3 towardsInView = Vector3.TransformNormal(towards.ToXna(), _level.View);
            triangles += _weapon.Draw(
                _level.World, sim, target.Aspect, request.Look, Vector3.Min(light.ToXna(), Vector3.One), towardsInView,
                new Vector2(request.Crosshair.X, request.Crosshair.Y));
        }

        target.End();
        TriangleCount = triangles;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _level.Dispose();
        _weapon.Dispose();
        _effects.Dispose();
        _lines.Dispose();
        _setPieces.Dispose();
        _armoury.Dispose();
        _trains.Dispose();
        _helicopters.Dispose();
        _speedboats.Dispose();
        _snowmobiles.Dispose();
        _jet.Dispose();
        _dogs.Dispose();
        _feed?.Dispose();
    }
}
