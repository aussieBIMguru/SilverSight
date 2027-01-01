using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Art;
using SilverSight.Sim;
using SilverSight.Sim.Weapons;
using N = System.Numerics;

namespace SilverSight.Game.Rendering;

/// <summary>Feel numbers for the gun on screen. All first guesses until played.</summary>
public sealed record WeaponViewTuning
{
    /// <summary>The defaults.</summary>
    public static WeaponViewTuning Default { get; } = new();

    /// <summary>Field of view the gun is drawn with, in degrees. Its own, so zooming doesn't stretch it.</summary>
    public float FieldOfViewDegrees { get; init; } = 50f;

    /// <summary>How far below its rest place the gun is when lowered or reloading, in metres.</summary>
    public float LoweredDrop { get; init; } = 0.34f;

    /// <summary>Share of a reload spent dropping the gun out of view, and the same again bringing it back.</summary>
    public float ReloadDipShare { get; init; } = 0.22f;

    /// <summary>How far the gun jumps back on a shot, in metres, at a kick of 1 degree.</summary>
    public float KickBack { get; init; } = 0.022f;

    /// <summary>How far the muzzle rises on a shot, as a multiple of the gun's kick.</summary>
    public float KickRise { get; init; } = 2.2f;

    /// <summary>How quickly a kick dies away, per second.</summary>
    public float KickRecovery { get; init; } = 11f;

    /// <summary>How much of a kick reaches the camera, as a share of the gun's kick.</summary>
    public float CameraKick { get; init; } = 0.3f;

    /// <summary>How far the gun lags behind a turning view, in radians per radian a second.</summary>
    public float Sway { get; init; } = 0.018f;

    /// <summary>The most the gun lags, in radians.</summary>
    public float MaxSway { get; init; } = 0.07f;

    /// <summary>How quickly sway settles, per second.</summary>
    public float SwayEase { get; init; } = 9f;

    /// <summary>How far the gun bobs from side to side at a run, in metres.</summary>
    public float Bob { get; init; } = 0.007f;

    /// <summary>Bob cycles for each metre walked.</summary>
    public float BobPerMetre { get; init; } = 0.9f;

    /// <summary>How far towards the middle of the view the gun moves when aiming, 0 to 1.</summary>
    public float AimCentre { get; init; } = 0.45f;

    /// <summary>How far forward a strike thrusts the gun, in metres.</summary>
    public float StrikeThrust { get; init; } = 0.17f;

    /// <summary>How far a strike carries the gun across towards the middle of the view.</summary>
    public float StrikeAcross { get; init; } = 0.07f;

    /// <summary>How far a strike lifts the gun.</summary>
    public float StrikeLift { get; init; } = 0.06f;

    /// <summary>How far a strike tips the muzzle up, in radians, so the butt leads.</summary>
    public float StrikeTip { get; init; } = 0.95f;

    /// <summary>How far a strike turns the gun inwards, in radians.</summary>
    public float StrikeTurn { get; init; } = 0.5f;

    /// <summary>At the moment one form becomes the other (R40): how far towards the middle it has come, in metres, and how far round it has turned, in radians.</summary>
    public float ChangeAcross { get; init; } = 0.05f;

    /// <inheritdoc cref="ChangeAcross"/>
    public float ChangeTurn { get; init; } = 0.8f;

    /// <summary>Seconds the flash at the muzzle shows.</summary>
    public float FlashSeconds { get; init; } = 0.05f;

    /// <summary>Width of the flash, in metres.</summary>
    public float FlashSize { get; init; } = 0.16f;

    /// <summary>A scoped gun is hidden, for the scope picture, once zoomed in further than this.</summary>
    public float ScopeAtZoom { get; init; } = 0.7f;
}

/// <summary>
/// The gun and hands on screen (ENGINE §5). It only animates what the sim's weapon machine says: raise and
/// lower, the reload dip, the kick of a shot, sway as the view turns, bob while walking, and the move
/// towards the crosshair when aiming. Drawn after the scene on a cleared depth buffer, so it never pokes
/// through a wall.
/// </summary>
public sealed partial class WeaponView : IDisposable
{
    private const string FlashTexture = "muzzle_flash";

    private readonly GraphicsDevice _device;
    private readonly WeaponViewTuning _tuning;
    private readonly Dictionary<string, (GunModel Model, List<(Texture2D Texture, Mesh Mesh)> Meshes)> _guns = new(StringComparer.Ordinal);
    private readonly Mesh _flash;
    private readonly Texture2D _flashTexture;
    private readonly ShaderLight[] _flashLight = new ShaderLight[1];
    private float _kick;
    private float _swayYaw;
    private float _swayPitch;
    private float _bobPhase;
    private float _bobAmount;
    private float _flashLeft;
    private int _shots;

    /// <summary>Builds the models for the guns the player carries.</summary>
    public WeaponView(GraphicsDevice device, PlayerWeapons weapons, TextureSet textures, WeaponViewTuning? tuning = null)
    {
        _device = device;
        _tuning = tuning ?? WeaponViewTuning.Default;
        // Every weapon there is, not only those carried now: anything can be picked up later (R9).
        foreach (WeaponDefinition weapon in Drawn.Concat(weapons.Slots.Select(slot => slot.Definition)))
        {
            if (_guns.ContainsKey(weapon.Id))
            {
                continue;
            }

            GunModel model = GunModels.Build(weapon.Id);
            List<(Texture2D, Mesh)> meshes = [];
            foreach ((string texture, MeshBuilder builder) in model.Parts)
            {
                meshes.Add((textures.Get(texture), builder.Upload(device)));
            }

            _guns[weapon.Id] = (model, meshes);
        }

        float half = _tuning.FlashSize / 2f;
        MeshBuilder flash = new();
        flash.AddTriangle(new Vector3(-half, half, 0f), new Vector3(-half, -half, 0f), new Vector3(half, -half, 0f), new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), Color.White);
        flash.AddTriangle(new Vector3(-half, half, 0f), new Vector3(half, -half, 0f), new Vector3(half, half, 0f), new Vector2(0, 0), new Vector2(1, 1), new Vector2(1, 0), Color.White);
        _flash = flash.Upload(device);
        _flashTexture = textures.Get(FlashTexture);
    }

    /// <summary>
    /// Every weapon that has a model in the hand from the start, issued or not. One found in a level and missing from here is
    /// carried but never seen: QUARRY's launcher was, until Gavin asked where its look had gone (28 Dec 2026).
    /// </summary>
    public static IReadOnlyList<WeaponDefinition> Drawn { get; } =
        [.. Arsenal.Everything, .. Arsenal.Later, Arsenal.LongacreQuiet, .. Arsenal.ActTwo, Arsenal.Crimson8Quiet, Arsenal.SuitcaseGun, Arsenal.Launcher,
            Arsenal.Kettle, Arsenal.Camera, Arsenal.Cricket, Arsenal.Nightcap, Arsenal.Blinker, Arsenal.Detonator, .. Arsenal.ActThree];

    /// <summary>How far the camera is tipped up by the last shot's kick, in radians. Dies away quickly.</summary>
    public float CameraKickRadians { get; private set; }

    /// <summary>True when the gun is hidden because the view is through its scope; the HUD draws the scope.</summary>
    public bool Scoped { get; private set; }

    /// <summary>Tells the view a shot was fired, so it kicks and flashes.</summary>
    public void OnShot(WeaponDefinition gun)
    {
        _kick = 1f;
        _shots++;
        if (gun.FlashRadius > 0f)
        {
            _flashLeft = _tuning.FlashSeconds;
        }
    }

    /// <summary>Advances the animation by one frame.</summary>
    /// <param name="sim">The sim, read only.</param>
    /// <param name="frameSeconds">Length of the frame.</param>
    /// <param name="turnRate">How fast the view is turning: yaw and pitch in radians a second.</param>
    public void Update(GameSim sim, float frameSeconds, Vector2 turnRate)
    {
        _kick *= MathF.Exp(-_tuning.KickRecovery * frameSeconds);
        _flashLeft = MathF.Max(0f, _flashLeft - frameSeconds);

        float ease = 1f - MathF.Exp(-_tuning.SwayEase * frameSeconds);
        float wantedYaw = Math.Clamp(turnRate.X * _tuning.Sway, -_tuning.MaxSway, _tuning.MaxSway);
        float wantedPitch = Math.Clamp(turnRate.Y * _tuning.Sway, -_tuning.MaxSway, _tuning.MaxSway);
        _swayYaw += (wantedYaw - _swayYaw) * ease;
        _swayPitch += (wantedPitch - _swayPitch) * ease;

        float speed = new N.Vector2(sim.Player.Velocity.X, sim.Player.Velocity.Z).Length();
        bool walking = sim.Player.Grounded && speed > 0.3f;
        _bobPhase += speed * frameSeconds * _tuning.BobPerMetre * MathHelper.TwoPi;
        _bobAmount += ((walking ? MathF.Min(1f, speed / sim.Player.Tuning.RunSpeed) : 0f) - _bobAmount) * ease;

        _block += ((sim.Weapons.Blocking ? 1f : 0f) - _block) * (1f - MathF.Exp(-BlockEase * frameSeconds));
        WeaponDefinition? gun = sim.Weapons.Current?.Definition;
        CameraKickRadians = gun is null ? 0f : MathHelper.ToRadians(gun.KickDegrees * _tuning.CameraKick) * _kick;
        Scoped = gun is not null && gun.SecondAimFieldOfViewDegrees > 0f && sim.Aim.Zoom > _tuning.ScopeAtZoom;
    }

    /// <summary>Draws the gun over the finished scene.</summary>
    /// <param name="world">The world shader.</param>
    /// <param name="sim">The sim, read only.</param>
    /// <param name="aspect">Width over height of the picture.</param>
    /// <param name="look">Picture switches.</param>
    /// <param name="light">The light on the player, 0..1 per channel.</param>
    /// <param name="towardsLightInView">Unit direction towards that light, in view space.</param>
    /// <param name="crosshair">Where the crosshair is, as tangents off the view's centre; zero from the hip.</param>
    public int Draw(WorldEffect world, GameSim sim, float aspect, WorldLook look, Vector3 light, Vector3 towardsLightInView, Vector2 crosshair)
    {
        PlayerWeapons weapons = sim.Weapons;
        if (weapons.Current is not WeaponSlot slot || weapons.Phase == WeaponPhase.Holstered || weapons.BareHanded || Scoped || !slot.Usable ||
            !_guns.TryGetValue(slot.Definition.Id, out (GunModel Model, List<(Texture2D Texture, Mesh Mesh)> Meshes) gun))
        {
            return 0;
        }

        WeaponDefinition definition = slot.Definition;
        float up = RaisedAmount(weapons.Phase, weapons.PhaseProgress, _tuning.ReloadDipShare);
        float zoom = sim.Aim.Zoom;

        // Where the gun sits: its rest place, pulled towards the middle when aiming, dropped when lowered,
        // bobbing with the walk and knocked back by a shot.
        Vector3 place = gun.Model.Rest;
        place.X *= 1f - _tuning.AimCentre * zoom;
        place.Y -= (1f - up) * _tuning.LoweredDrop;
        place.X += MathF.Sin(_bobPhase) * _tuning.Bob * _bobAmount * (1f - zoom);
        place.Y += MathF.Abs(MathF.Cos(_bobPhase)) * _tuning.Bob * 0.6f * _bobAmount * (1f - zoom);
        place.Z += _kick * definition.KickDegrees * _tuning.KickBack;

        // Which way it points: lagging behind a turn, tipped up by the kick and down when lowered, and
        // turned towards the crosshair when aiming.
        float yaw = _swayYaw - MathF.Atan(crosshair.X) * 0.9f;
        float pitch = _swayPitch + MathF.Atan(crosshair.Y) * 0.9f
            + MathHelper.ToRadians(definition.KickDegrees * _tuning.KickRise) * _kick
            - (1f - up) * 0.9f;
        float roll = 0f;
        if (definition.Kind == WeaponKind.Sword)
        {
            PlaceSword(weapons, ref place, ref yaw, ref pitch, ref roll);
        }

        else if (definition.ThrownFromHip && weapons.Phase == WeaponPhase.Firing)
        {
            Apply(Through(Toss, weapons.PhaseProgress), ref place, ref yaw, ref pitch, ref roll);
        }

        else if (weapons.Phase == WeaponPhase.Striking)
        {
            // A strike: the gun is thrust forward and across, tipped up so the butt leads.
            float swing = StrikeAmount(weapons.PhaseProgress, PlayerWeapons.StrikeLandsSeconds / PlayerWeapons.StrikeSeconds);
            place += new Vector3(-_tuning.StrikeAcross, _tuning.StrikeLift, -_tuning.StrikeThrust) * swing;
            pitch += _tuning.StrikeTip * swing;
            yaw += _tuning.StrikeTurn * swing;
        }

        else if (weapons.Phase == WeaponPhase.Changing)
        {
            // A silencer going on or a case being opened: brought in to the middle and turned over in the hands.
            float turned = 1f - up;
            place.X -= _tuning.ChangeAcross * turned;
            yaw += _tuning.ChangeTurn * turned;
        }

        else if (weapons.Phase == WeaponPhase.Cooking)
        {
            // The pin is out: the hand comes up and back by the shoulder, further the longer it is held.
            float back = CookAmount(weapons.PhaseSeconds);
            place += new Vector3(0.03f, 0.1f, 0.12f) * back;
            pitch += 0.5f * back;
        }

        Matrix placed = Matrix.CreateRotationX(pitch) * Matrix.CreateRotationZ(roll) * Matrix.CreateRotationY(yaw) * Matrix.CreateTranslation(place);

        // Its own projection and a clean depth buffer: the gun is in view space, in front of everything.
        _device.Clear(ClearOptions.DepthBuffer, Color.Black, 1f, 0);
        Matrix projection = Matrix.CreatePerspectiveFieldOfView(MathHelper.ToRadians(_tuning.FieldOfViewDegrees), aspect, 0.02f, 4f);
        world.SetCamera(Matrix.Identity, projection);
        world.SetLook(look with { FogEnabled = false });
        world.SetWorld(placed);
        world.SetFacingLight(towardsLightInView, 1f);

        Vector3 muzzle = Vector3.Transform(gun.Model.Muzzle, placed);
        if (_flashLeft > 0f)
        {
            _flashLight[0] = ShaderLight.Point(muzzle + new Vector3(0f, 0.03f, 0.05f), new Vector3(1.6f, 1.3f, 0.8f), 0.8f);
            world.SetLights(_flashLight);
        }
        else
        {
            world.SetLights([]);
        }

        world.SetTint(Vector3.Max(light, new Vector3(0.12f)));
        int triangles = 0;
        foreach ((Texture2D texture, Mesh mesh) in gun.Meshes)
        {
            world.SetTexture(texture);
            world.Draw(_device, mesh);
            triangles += mesh.TriangleCount;
        }

        if (_flashLeft > 0f)
        {
            // The flash: a bright star at the muzzle, facing the eye, turned differently each shot.
            world.SetLights([]);
            world.SetFacingLight(Vector3.Up, 0f);
            world.SetTint(new Vector3(2f));
            world.SetWorld(Matrix.CreateRotationZ(_shots * 2.4f) * Matrix.CreateTranslation(muzzle + new Vector3(0f, 0f, -0.01f)));
            world.SetTexture(_flashTexture);
            world.Draw(_device, _flash);
            triangles += _flash.TriangleCount;
        }

        world.SetLights([]);
        world.SetFacingLight(Vector3.Up, 0f);
        world.SetTint(Vector3.One);
        world.SetWorld(Matrix.Identity);
        return triangles;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        foreach ((_, List<(Texture2D Texture, Mesh Mesh)> meshes) in _guns.Values)
        {
            foreach ((_, Mesh mesh) in meshes)
            {
                mesh.Dispose();
            }
        }

        _flash.Dispose();
    }

    /// <summary>
    /// How far back the hand is drawn with a grenade's pin out, 0 to 1: most of the way in the first third
    /// of a second, then creeping on, so a long cook looks like one.
    /// </summary>
    /// <param name="seconds">Seconds the pin has been out.</param>
    public static float CookAmount(float seconds) =>
        Math.Clamp(0.7f * MathF.Min(1f, seconds / 0.3f) + 0.3f * MathF.Min(1f, seconds / 3f), 0f, 1f);

    /// <summary>
    /// How far through its swing a strike is, 0 (at rest) to 1 (fully out): it snaps out to land, then comes
    /// back more slowly.
    /// </summary>
    /// <param name="progress">How far through the whole strike, 0 to 1.</param>
    /// <param name="landsAt">The share of the strike at which it connects.</param>
    public static float StrikeAmount(float progress, float landsAt)
    {
        float amount = progress <= landsAt ? progress / landsAt : 1f - (progress - landsAt) / (1f - landsAt);
        amount = Math.Clamp(amount, 0f, 1f);
        return amount * amount * (3f - 2f * amount);
    }

    /// <summary>The share of a change of form at which the one becomes the other.</summary>
    private const float ChangeTurns = PlayerWeapons.ChangeTurnsSeconds / PlayerWeapons.ChangeSeconds;

    /// <summary>
    /// How far up the gun is, 0 (out of view) to 1 (at rest), from what the weapon machine is doing.
    /// A reload drops it at the start and brings it back at the end, with the click in between.
    /// </summary>
    /// <param name="phase">What the gun is doing.</param>
    /// <param name="progress">How far through that it is, 0 to 1.</param>
    /// <param name="reloadDipShare">Share of a reload spent dropping, and again rising.</param>
    public static float RaisedAmount(WeaponPhase phase, float progress, float reloadDipShare)
    {
        float amount = phase switch
        {
            WeaponPhase.Raising => progress,
            WeaponPhase.Lowering => 1f - progress,
            WeaponPhase.Holstered => 0f,
            WeaponPhase.Reloading => progress < reloadDipShare ? 1f - progress / reloadDipShare
                : progress > 1f - reloadDipShare ? (progress - (1f - reloadDipShare)) / reloadDipShare
                : 0f,

            // A change of form (R40) dips it out of view just as the one becomes the other.
            WeaponPhase.Changing => progress < ChangeTurns ? 1f - progress / ChangeTurns : (progress - ChangeTurns) / (1f - ChangeTurns),
            _ => 1f,
        };

        // Ease both ends, so the gun doesn't start or stop dead.
        return amount * amount * (3f - 2f * amount);
    }
}
