using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Art;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Rendering;

/// <summary>
/// Draws things to pick up so that each looks like what it is (Gavin, 25 Dec 2026: "guns are guns but ammo
/// looks more like suitable ammo for those gun types ... body armor and other items should also look like
/// what it actually is"). A gun is the gun's own model; ammunition is a carton, a magazine, a clip or a
/// handful of shells by its kind; a vest is a vest. Each is a few boxes, drawn well over life size, turning
/// slowly and riding up and down so it catches the eye. Until R35 every one of them was a single tinted box.
/// </summary>
public sealed partial class PickupView : IDisposable
{
    /// <summary>How much bigger than life a gun to pick up is drawn: it must read across a room at this resolution.</summary>
    public const float GunScale = 1.5f;

    /// <summary>How bright a thing to pick up is drawn whatever the room's light: it is meant to be found.</summary>
    public const float Glow = 1.5f;

    /// <summary>
    /// How much bigger than life a dropped gun is, how high the middle of it lies, in metres, and the least light it is drawn
    /// by, so it can be made out on a dark floor. First guesses.
    /// </summary>
    public const float DroppedScale = 1.25f, DroppedLiftMetres = 0.05f, DroppedLeastLight = 0.6f;

    private static readonly Vector3 White = new(Glow);
    private static readonly Vector3 Dark = new(0.5f);
    private static readonly Vector3 Red = new(1.9f, 0.3f, 0.25f);
    private static readonly Vector3 Green = new(0.4f, 1.8f, 0.5f);
    private static readonly Vector3 Army = new(0.42f, 0.55f, 0.24f);
    private static readonly Vector3 Lens = new(0.3f, 2.6f, 0.4f);
    private static readonly Vector3 Olive = new(0.75f, 0.9f, 0.5f);
    private static readonly Vector3 Copper = new(1.6f, 0.8f, 0.45f);
    private static readonly Vector3 Putty = new(1.5f, 1.35f, 1f);
    private static readonly Vector3 Slate = new(0.7f, 0.75f, 0.85f);
    private static readonly Vector3 Manila = new(1.5f, 1.3f, 0.85f);

    private static readonly Vector3 Yellow = new(1.9f, 1.45f, 0.2f);
    private static readonly Vector3 Blueprint = new(0.35f, 0.65f, 1.5f);
    private static readonly Vector3 Agent = new(0.2f, 1.9f, 2.2f);
    private static readonly Vector3 Leather = new(0.75f, 0.42f, 0.26f);

    private readonly Mesh _box;
    private readonly Texture2D _steel, _black, _silver, _tan, _brass, _paper;
    private readonly Dictionary<string, List<(Texture2D Texture, Mesh Mesh)>> _guns = new(StringComparer.Ordinal);

    // Where the thing being drawn is, and how far round it has turned: set once for each, read by every part.
    private GraphicsDevice _device = null!;
    private WorldEffect _world = null!;
    private Vector3 _at;
    private float _spin;
    private int _triangles;

    /// <summary>Builds a model for every weapon there is, without the hand that holds it, and one unit box.</summary>
    public PickupView(GraphicsDevice device, TextureSet textures)
    {
        _box = new MeshBuilder().AddBox(new Vector3(-0.5f), new Vector3(0.5f), Color.White, 1f).Upload(device);
        _steel = textures.Get("gun_steel");
        _black = textures.Get("gun_black");
        _silver = textures.Get("gun_silver");
        _tan = textures.Get("gun_tan");
        _brass = textures.Get("brass");
        _paper = textures.Get("paper");
        foreach (string id in ModelIds)
        {
            List<(Texture2D, Mesh)> meshes = [];
            foreach ((string texture, MeshBuilder builder) in GunModels.BuildLoose(id))
            {
                meshes.Add((textures.Get(texture), builder.Upload(device)));
            }

            _guns[id] = meshes;
        }
    }

    /// <summary>Every weapon and tool that can lie in a level to be taken.</summary>
    public static IReadOnlyList<string> ModelIds { get; } =
    [
        .. Arsenal.Everything.Select(weapon => weapon.Id), .. Arsenal.Later.Select(weapon => weapon.Id), Arsenal.LongacreQuiet.Id,
        Arsenal.Kettle.Id, Arsenal.Camera.Id, Arsenal.Cricket.Id, Arsenal.Nightcap.Id, Arsenal.Blinker.Id, Arsenal.Detonator.Id,
        .. Arsenal.ActTwo.Select(weapon => weapon.Id), Arsenal.Crimson8Quiet.Id, Arsenal.SuitcaseGun.Id, Arsenal.Launcher.Id,
        .. Arsenal.ActThree.Select(weapon => weapon.Id),
    ];

    /// <summary>
    /// What a weapon left in the level is drawn as: the gun, or, when the player already carries that gun
    /// and taking it is only worth its rounds, that kind of ammunition. None means "the gun itself".
    /// </summary>
    public static AmmoKind ShownAsAmmo(string? weaponId, PlayerWeapons? carried)
    {
        WeaponDefinition? weapon = Arsenal.Find(weaponId ?? string.Empty);
        return weapon is { Kind: WeaponKind.Gun } && carried is not null && carried.SlotOf(weapon.Id) >= 0 ? weapon.Ammo : AmmoKind.None;
    }

    /// <summary>Draws one thing to pick up. Returns the triangles drawn.</summary>
    /// <param name="device">The graphics device.</param>
    /// <param name="world">The world shader, with camera, look and fog set.</param>
    /// <param name="kind">What it is.</param>
    /// <param name="card">For a keycard, its level: its colour.</param>
    /// <param name="weaponId">For a weapon, which; for something a mission is about, its id, since a few have a look of their own.</param>
    /// <param name="lies">Where it lies: the floor, or the top of what it is on.</param>
    /// <param name="spin">How far it has turned, in radians.</param>
    /// <param name="carried">The player's guns, to tell a gun worth taking from one worth only its rounds; null draws the gun.</param>
    public int Draw(GraphicsDevice device, WorldEffect world, ItemKind kind, CardLevel card, string? weaponId, N.Vector3 lies, float spin, PlayerWeapons? carried)
    {
        float bob = MathF.Sin(spin * GearView.PickupBobRate) * GearView.PickupBobMetres;
        _device = device;
        _world = world;
        _at = lies.ToXna() + Vector3.Up * (GearView.PickupLiftMetres + bob);
        _spin = spin;
        _triangles = 0;
        switch (kind)
        {
            case ItemKind.Weapon:
                AmmoKind rounds = ShownAsAmmo(weaponId, carried);
                if (rounds != AmmoKind.None)
                {
                    Ammo(rounds);
                }
                else
                {
                    Model(weaponId ?? string.Empty);
                }

                break;
            case ItemKind.Kettle:
                Model(Arsenal.Kettle.Id);
                break;
            case ItemKind.Camera:
                Model(Arsenal.Camera.Id);
                break;
            case ItemKind.Armour:
                Vest();
                break;
            case ItemKind.Card:
                // A card stood on edge, in its level's colour, with the dark stripe a reader reads.
                Part(_silver, 0f, 0f, 0f, 0.3f, 0.19f, 0.03f, GearView.ColourOf(card));
                Part(_black, 0f, 0.05f, 0f, 0.3f, 0.035f, 0.034f, Dark);
                break;
            case ItemKind.Key:
                // A bow, a shaft and two wards.
                Part(_brass, -0.1f, 0f, 0f, 0.11f, 0.11f, 0.025f, White);
                Part(_brass, 0.05f, 0f, 0f, 0.2f, 0.03f, 0.025f, White);
                Part(_brass, 0.1f, -0.035f, 0f, 0.03f, 0.045f, 0.025f, White);
                Part(_brass, 0.14f, -0.03f, 0f, 0.025f, 0.035f, 0.025f, White);
                break;
            case ItemKind.Decoder:
                // A handset: a lit green window over a pad of keys, and a stub of aerial.
                Part(_black, 0f, 0f, 0f, 0.16f, 0.27f, 0.06f, White);
                Part(_silver, 0f, 0.07f, -0.032f, 0.12f, 0.08f, 0.01f, Green);
                Part(_steel, 0f, -0.05f, -0.032f, 0.12f, 0.11f, 0.01f, White);
                Part(_steel, 0.055f, 0.18f, 0f, 0.016f, 0.1f, 0.016f, White);
                break;
            case ItemKind.Jammer:
                // A squat box with two aerials and a red lamp.
                Part(_black, 0f, 0f, 0f, 0.22f, 0.12f, 0.12f, White);
                Part(_steel, -0.07f, 0.13f, 0f, 0.014f, 0.16f, 0.014f, White);
                Part(_steel, 0.07f, 0.11f, 0f, 0.014f, 0.12f, 0.014f, White);
                Part(_silver, 0f, 0.02f, -0.062f, 0.03f, 0.03f, 0.01f, Red);
                break;
            case ItemKind.Bug:
                // A button of a thing with a whisker of wire.
                Part(_black, 0f, 0f, 0f, 0.13f, 0.035f, 0.13f, White);
                Part(_silver, 0f, 0.022f, 0f, 0.04f, 0.012f, 0.04f, GearView.PlantColour(kind));
                Part(_steel, 0.05f, 0.07f, 0f, 0.008f, 0.12f, 0.008f, White);
                break;
            case ItemKind.Tracker:
                // A flat pack on two magnet feet, with its lamp.
                Part(_steel, 0f, 0.01f, 0f, 0.16f, 0.06f, 0.1f, White);
                Part(_black, -0.05f, -0.035f, 0f, 0.04f, 0.03f, 0.08f, White);
                Part(_black, 0.05f, -0.035f, 0f, 0.04f, 0.03f, 0.08f, White);
                Part(_silver, 0.04f, 0.045f, 0f, 0.03f, 0.014f, 0.03f, GearView.PlantColour(kind));
                break;
            case ItemKind.Copier:
                // A slab with a slot, a tell-tale and a tail of cable.
                Part(_steel, 0f, 0f, 0f, 0.24f, 0.15f, 0.05f, White);
                Part(_black, 0f, 0.03f, -0.027f, 0.16f, 0.02f, 0.006f, Dark);
                Part(_silver, 0.08f, -0.04f, -0.027f, 0.03f, 0.03f, 0.006f, GearView.PlantColour(kind));
                Part(_black, -0.15f, -0.03f, 0f, 0.08f, 0.02f, 0.02f, White);
                break;
            case ItemKind.Charge:
                // Two blocks of putty taped together, a clock face on the front and red wire over the top.
                Part(_tan, 0f, 0.035f, 0f, 0.25f, 0.06f, 0.11f, Putty);
                Part(_tan, 0f, -0.035f, 0f, 0.25f, 0.06f, 0.11f, Putty);
                Part(_black, 0f, 0f, 0f, 0.03f, 0.14f, 0.115f, White);
                Part(_black, 0.07f, 0.01f, -0.06f, 0.09f, 0.07f, 0.02f, White);
                Part(_silver, 0.07f, 0.01f, -0.072f, 0.03f, 0.03f, 0.006f, GearView.PlantColour(kind));
                Part(_silver, -0.02f, 0.072f, 0f, 0.2f, 0.012f, 0.012f, Red);
                break;
            case ItemKind.Code:
                // A slip of paper.
                Part(_paper, 0f, 0f, 0f, 0.18f, 0.24f, 0.012f, White);
                break;
            case ItemKind.Quest when weaponId is not null && weaponId.EndsWith("night_vision_goggles", StringComparison.Ordinal):
                // Two fat olive tubes with green eyes on a black mount, and the strap that goes round behind.
                Part(_black, 0f, 0.03f, 0f, 0.44f, 0.17f, 0.12f, Dark);
                foreach (float x in (ReadOnlySpan<float>)[-0.11f, 0.11f])
                {
                    Part(_tan, x, 0f, -0.15f, 0.15f, 0.15f, 0.2f, Army);
                    Part(_black, x, 0f, -0.255f, 0.17f, 0.17f, 0.03f, Dark);
                    Part(_silver, x, 0f, -0.274f, 0.115f, 0.115f, 0.012f, Lens);
                    Part(_tan, x * 1.9f, 0.04f, 0.17f, 0.022f, 0.07f, 0.26f, Army);
                }

                Part(_tan, 0f, 0.04f, 0.3f, 0.44f, 0.07f, 0.022f, Army);
                break;
            case ItemKind.Quest when weaponId is not null && weaponId.EndsWith("broadcast_tape", StringComparison.Ordinal):
                // A reel of wide tape between two bright flanges.
                Part(_black, 0f, 0f, 0f, 0.27f, 0.27f, 0.05f, White);
                Part(_silver, 0f, 0f, 0.032f, 0.34f, 0.11f, 0.01f, White);
                Part(_silver, 0f, 0f, 0.032f, 0.11f, 0.34f, 0.01f, White);
                Part(_silver, 0f, 0f, -0.032f, 0.34f, 0.11f, 0.01f, White);
                Part(_silver, 0f, 0f, -0.032f, 0.11f, 0.34f, 0.01f, White);
                Part(_silver, 0f, 0f, 0f, 0.08f, 0.08f, 0.075f, Red);
                break;
            case ItemKind.Quest when weaponId is not null && weaponId.EndsWith("insider_file", StringComparison.Ordinal):
                // A plain grey file with a slip on it, signed with a small bird's footprint: three toes forward and one back.
                Part(_silver, 0f, 0f, 0f, 0.27f, 0.34f, 0.03f, Slate);
                Part(_paper, 0.012f, 0.012f, 0f, 0.25f, 0.33f, 0.014f, White);
                foreach (float side in (ReadOnlySpan<float>)[-1f, 1f])
                {
                    Part(_paper, 0f, -0.02f, side * 0.017f, 0.17f, 0.2f, 0.004f, White);
                    Part(_black, 0f, 0.015f, side * 0.02f, 0.014f, 0.09f, 0.004f, Dark);
                    Part(_black, 0f, -0.06f, side * 0.02f, 0.014f, 0.06f, 0.004f, Dark);
                    foreach (float toe in (ReadOnlySpan<float>)[-1f, 1f])
                    {
                        Part(_black, toe * 0.018f, -0.01f, side * 0.02f, 0.016f, 0.03f, 0.004f, Dark);
                        Part(_black, toe * 0.036f, 0.012f, side * 0.02f, 0.016f, 0.03f, 0.004f, Dark);
                    }
                }

                break;
            case ItemKind.Quest when weaponId is not null && weaponId.EndsWith("snowmobile_key", StringComparison.Ordinal):
                // A steel key on a ring, and a fat yellow tag the colour of the machine it is for.
                Part(_silver, -0.1f, 0.06f, 0f, 0.12f, 0.1f, 0.03f, White);
                Part(_silver, 0.06f, 0.06f, 0f, 0.22f, 0.035f, 0.025f, White);
                Part(_silver, 0.11f, 0.025f, 0f, 0.03f, 0.05f, 0.025f, White);
                Part(_silver, 0.15f, 0.03f, 0f, 0.025f, 0.04f, 0.025f, White);
                Part(_steel, -0.13f, -0.01f, 0f, 0.014f, 0.07f, 0.014f, White);
                Part(_silver, -0.13f, -0.11f, 0f, 0.13f, 0.16f, 0.03f, Yellow);
                break;
            case ItemKind.Quest when weaponId is not null && weaponId.EndsWith("your_own_gear", StringComparison.Ordinal):
                // A canvas bag, strapped twice round, with a handle.
                Part(_steel, 0f, 0f, 0f, 0.46f, 0.22f, 0.22f, Olive);
                Part(_steel, 0f, 0.12f, 0f, 0.4f, 0.03f, 0.16f, Olive);
                foreach (float x in (ReadOnlySpan<float>)[-0.13f, 0.13f])
                {
                    Part(_tan, x, 0.005f, 0f, 0.035f, 0.245f, 0.235f, Putty);
                    Part(_black, x, 0.18f, 0f, 0.02f, 0.09f, 0.02f, White);
                }

                Part(_black, 0f, 0.225f, 0f, 0.28f, 0.02f, 0.03f, White);
                break;
            case ItemKind.Quest when weaponId is not null && weaponId.EndsWith("rescue.bundle", StringComparison.Ordinal):
                // Something in sacking tied both ways with cord, a coil of rope over it, and the end of a small set's aerial sticking out.
                Part(_tan, 0f, 0f, 0f, 0.4f, 0.17f, 0.26f, Putty);
                Part(_tan, 0f, 0.09f, 0f, 0.32f, 0.03f, 0.2f, Putty);
                Part(_black, 0f, 0.005f, 0f, 0.02f, 0.19f, 0.27f, White);
                Part(_black, 0f, 0.005f, 0f, 0.41f, 0.185f, 0.02f, White);
                foreach (float side in (ReadOnlySpan<float>)[-1f, 1f])
                {
                    Part(_tan, side * 0.1f, 0.125f, 0f, 0.03f, 0.04f, 0.2f, White);
                    Part(_tan, 0f, 0.125f, side * 0.085f, 0.2f, 0.04f, 0.03f, White);
                }

                Part(_silver, 0.17f, 0.14f, 0.09f, 0.012f, 0.2f, 0.012f, White);
                break;
            case ItemKind.Quest when weaponId is not null && weaponId.EndsWith("haven_plans", StringComparison.Ordinal):
                // Two sheets of blueprint rolled up together, white at the ends, with a band round them.
                Part(_silver, 0f, 0.035f, 0f, 0.44f, 0.08f, 0.08f, Blueprint);
                Part(_silver, 0.03f, -0.04f, 0.02f, 0.4f, 0.075f, 0.075f, Blueprint);
                Part(_paper, 0f, 0.035f, 0f, 0.45f, 0.05f, 0.05f, White);
                Part(_paper, 0.03f, -0.04f, 0.02f, 0.41f, 0.045f, 0.045f, White);
                Part(_silver, 0f, 0f, 0.01f, 0.03f, 0.18f, 0.12f, Red);
                break;
            case ItemKind.Quest when weaponId is not null && weaponId.EndsWith("sealed_sample", StringComparison.Ordinal):
                // Four stoppered tubes of something cyan standing in a steel rack, with a red warning label on the front.
                Part(_steel, 0f, -0.14f, 0f, 0.42f, 0.03f, 0.13f, White);
                Part(_steel, 0f, 0.04f, 0f, 0.42f, 0.02f, 0.13f, White);
                foreach (float side in (ReadOnlySpan<float>)[-0.2f, 0.2f])
                {
                    Part(_steel, side, -0.05f, 0f, 0.02f, 0.2f, 0.13f, White);
                }

                for (int i = 0; i < 4; i++)
                {
                    float x = -0.135f + i * 0.09f;
                    Part(_silver, x, -0.045f, 0f, 0.052f, 0.17f, 0.052f, Agent);
                    Part(_paper, x, 0.095f, 0f, 0.05f, 0.11f, 0.05f, White);
                    Part(_black, x, 0.17f, 0f, 0.06f, 0.045f, 0.06f, Dark);
                }

                Part(_paper, 0f, -0.1f, -0.068f, 0.16f, 0.06f, 0.006f, White);
                Part(_silver, 0f, -0.1f, -0.072f, 0.12f, 0.025f, 0.006f, Red);
                break;
            default:
                // Something else a mission is about, by what sort of thing it is.
                Quest(LookOf(weaponId));
                break;
        }

        world.SetTint(Vector3.One);
        world.SetWorld(Matrix.Identity);
        return _triangles;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _box.Dispose();
        foreach (List<(Texture2D Texture, Mesh Mesh)> gun in _guns.Values)
        {
            foreach ((_, Mesh mesh) in gun)
            {
                mesh.Dispose();
            }
        }
    }

    /// <summary>A weapon's own model, on its side to the eye as it turns: barrel level, over life size.</summary>
    private void Model(string id)
    {
        if (!_guns.TryGetValue(id, out List<(Texture2D Texture, Mesh Mesh)>? gun))
        {
            gun = _guns[Arsenal.Wren9.Id];
        }

        _world.SetTint(White);
        _world.SetWorld(Matrix.CreateTranslation(0f, 0f, ToMiddle(id)) * Matrix.CreateScale(GunScale) * Matrix.CreateRotationY(_spin) * Matrix.CreateTranslation(_at));
        Gun(gun);
    }

    /// <summary>
    /// Draws a gun a guard has dropped: that gun's own model, lying still on its side on the floor, and always the gun, even
    /// when the player carries one like it (Gavin, 31 Dec 2026). Until R61 it was the few boxes made for a guard's hand, in
    /// which an SMG passed for a rifle, and a gun with no such boxes was not there to be seen.
    /// </summary>
    /// <param name="device">The graphics device.</param>
    /// <param name="world">The world shader, with camera, look, fog and lights set.</param>
    /// <param name="gunId">Which gun.</param>
    /// <param name="position">Where it lies.</param>
    /// <param name="yaw">Which way it points.</param>
    /// <param name="light">The light on it.</param>
    public int DrawDropped(GraphicsDevice device, WorldEffect world, string gunId, N.Vector3 position, float yaw, N.Vector3 light)
    {
        if (!_guns.TryGetValue(gunId, out List<(Texture2D Texture, Mesh Mesh)>? gun))
        {
            return 0;
        }

        _device = device;
        _world = world;
        _triangles = 0;
        world.SetTint(Vector3.Max(light.ToXna(), new Vector3(DroppedLeastLight)));
        world.SetWorld(Matrix.CreateTranslation(0f, 0f, ToMiddle(gunId)) * Matrix.CreateRotationZ(MathHelper.PiOver2) * Matrix.CreateScale(DroppedScale)
            * Matrix.CreateRotationY(yaw) * Matrix.CreateTranslation(position.ToXna() + Vector3.Up * DroppedLiftMetres));
        Gun(gun);
        world.SetTint(Vector3.One);
        world.SetWorld(Matrix.Identity);
        return _triangles;
    }

    /// <summary>How far back a weapon is moved so its middle is over the spot: long guns are longer ahead of the grip than behind it.</summary>
    private static float ToMiddle(string id) =>
        Arsenal.Find(id) is { Kind: WeaponKind.Gun } weapon && weapon.RaiseSeconds >= 0.32f && weapon.Ammo != AmmoKind.Magnum ? 0.2f : 0.06f;

    private void Gun(List<(Texture2D Texture, Mesh Mesh)> gun)
    {
        foreach ((Texture2D texture, Mesh mesh) in gun)
        {
            _world.SetTexture(texture);
            _world.Draw(_device, mesh);
            _triangles += mesh.TriangleCount;
        }
    }

    /// <summary>Ammunition, by its kind: what you would find it in.</summary>
    private void Ammo(AmmoKind kind)
    {
        switch (kind)
        {
            case AmmoKind.Pistol:
                // A small carton with its lid off and a row of short rounds standing in it.
                Part(_tan, 0f, -0.02f, 0f, 0.22f, 0.1f, 0.13f, Manila);
                for (int i = 0; i < 5; i++)
                {
                    Part(_brass, -0.08f + i * 0.04f, 0.055f, -0.025f, 0.028f, 0.05f, 0.028f, White);
                    Part(_brass, -0.08f + i * 0.04f, 0.055f, 0.025f, 0.028f, 0.05f, 0.028f, White);
                }

                break;
            case AmmoKind.Machine:
                // A long magazine with a bend in it, a round showing at the lips.
                Part(_black, 0f, 0.07f, 0f, 0.075f, 0.17f, 0.12f, White, pitch: 7f);
                Part(_black, 0f, -0.08f, 0.018f, 0.075f, 0.17f, 0.12f, White, pitch: -9f);
                Part(_steel, 0f, -0.165f, 0.03f, 0.08f, 0.02f, 0.125f, White, pitch: -9f);
                Part(_brass, 0f, 0.165f, -0.012f, 0.05f, 0.03f, 0.1f, White, pitch: 7f);
                break;
            case AmmoKind.Magnum:
                // A red carton and six fat rounds stood on it, in two rows of three.
                Part(_silver, 0f, -0.04f, 0f, 0.2f, 0.08f, 0.14f, Red);
                for (int i = 0; i < 3; i++)
                {
                    Part(_brass, -0.055f + i * 0.055f, 0.05f, -0.032f, 0.04f, 0.1f, 0.04f, White);
                    Part(_brass, -0.055f + i * 0.055f, 0.05f, 0.032f, 0.04f, 0.1f, 0.04f, White);
                    Part(_silver, -0.055f + i * 0.055f, 0.11f, -0.032f, 0.03f, 0.025f, 0.03f, Dark);
                    Part(_silver, -0.055f + i * 0.055f, 0.11f, 0.032f, 0.03f, 0.025f, 0.03f, Dark);
                }

                break;
            case AmmoKind.Rifle:
                // Five long rounds in a charger clip: brass cases, copper points.
                Part(_steel, 0f, -0.11f, 0f, 0.27f, 0.025f, 0.05f, White);
                for (int i = 0; i < 5; i++)
                {
                    Part(_brass, -0.1f + i * 0.05f, 0f, 0f, 0.036f, 0.2f, 0.036f, White);
                    Part(_brass, -0.1f + i * 0.05f, 0.13f, 0f, 0.024f, 0.07f, 0.024f, Copper);
                }

                break;
            case AmmoKind.Rocket:
                // Two rockets side by side: olive, with dark noses and fins.
                foreach (float x in (float[])[-0.07f, 0.07f])
                {
                    Part(_steel, x, 0f, 0.02f, 0.075f, 0.075f, 0.36f, Army);
                    Part(_black, x, 0f, -0.21f, 0.045f, 0.045f, 0.12f, White);
                    Part(_steel, x, 0f, 0.2f, 0.13f, 0.012f, 0.07f, Dark);
                    Part(_steel, x, 0f, 0.2f, 0.012f, 0.13f, 0.07f, Dark);
                }

                break;
            default:
                // Four shotgun shells standing together: red cases on brass heads.
                for (int i = 0; i < 4; i++)
                {
                    float x = i % 2 == 0 ? -0.035f : 0.035f, z = i < 2 ? -0.035f : 0.035f;
                    Part(_silver, x, 0.025f, z, 0.058f, 0.13f, 0.058f, Red);
                    Part(_brass, x, -0.06f, z, 0.062f, 0.045f, 0.062f, White);
                }

                break;
        }
    }

    /// <summary>A vest of body armour: a slab for the chest, two straps over the shoulders, a plate and two pouches on the front.</summary>
    private void Vest()
    {
        Part(_steel, 0f, -0.02f, 0f, 0.44f, 0.42f, 0.15f, Olive);
        Part(_steel, -0.15f, 0.25f, 0f, 0.12f, 0.14f, 0.15f, Olive);
        Part(_steel, 0.15f, 0.25f, 0f, 0.12f, 0.14f, 0.15f, Olive);
        Part(_silver, 0f, 0.06f, -0.08f, 0.26f, 0.18f, 0.02f, new Vector3(0.75f, 0.8f, 0.85f));
        Part(_black, -0.1f, -0.13f, -0.085f, 0.13f, 0.12f, 0.04f, White);
        Part(_black, 0.1f, -0.13f, -0.085f, 0.13f, 0.12f, 0.04f, White);
        Part(_black, 0f, -0.2f, 0f, 0.45f, 0.04f, 0.155f, White);
    }

    /// <summary>One box of the thing being drawn, placed in its own space (X across, Y up, −Z its front) and turned with it.</summary>
    private void Part(Texture2D texture, float x, float y, float z, float width, float height, float length, Vector3 tint, float pitch = 0f)
    {
        _world.SetWorld(
            Matrix.CreateScale(width, height, length) * Matrix.CreateRotationX(MathHelper.ToRadians(pitch)) * Matrix.CreateTranslation(x, y, z)
            * Matrix.CreateRotationY(_spin) * Matrix.CreateTranslation(_at));
        _world.SetTexture(texture);
        _world.SetTint(tint);
        _world.Draw(_device, _box);
        _triangles += _box.TriangleCount;
    }
}
