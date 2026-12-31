using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Art;
using SilverSight.Sim;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Rendering;

/// <summary>
/// Draws the guns that work themselves (<see cref="DroneGunDef"/>, FORTRESS): an arm out of the wall or the floor, a pale housing, three
/// barrels that turn as they spin up, and a lamp that says whose side it is on. A broken one hangs its head, and its lamp is out.
/// </summary>
public sealed class DroneGunView : IDisposable
{
    /// <summary>The lamp's colour while it is against the player, while it cannot fire, and once it is a friend.</summary>
    public static readonly Vector3 Hostile = new(2.4f, 0.2f, 0.12f), Spent = new(1.5f, 0.85f, 0.1f), Friendly = new(0.25f, 2f, 0.45f);

    /// <summary>Turns a second its barrels make at the full, how far a broken one droops, in radians, and how far apart its barrels are, in metres. First guesses.</summary>
    public const float TurnsASecond = 9f, Droop = -0.7f, BarrelsApart = 0.055f;

    private readonly Mesh _box;
    private readonly Texture2D _pale, _dark;
    private readonly DroneGunDef[] _guns;
    private readonly int[] _rooms;
    private readonly Reading[] _now;

    /// <summary>What one looks like at this redraw.</summary>
    private struct Reading
    {
        public bool Out, Broken;
        public float Yaw, Pitch, Turned, Spin;
        public N.Vector3 At;
        public Vector3 Lamp;
    }

    /// <summary>Builds it for a level. A level with none draws nothing.</summary>
    public DroneGunView(GraphicsDevice device, Level level, TextureSet textures)
    {
        _box = new MeshBuilder().AddBox(new Vector3(-0.5f), new Vector3(0.5f), Color.White, 1f).Upload(device);
        _pale = textures.Get("gun_steel");
        _dark = textures.Get("gun_black");
        _guns = level.Def.Mission?.DroneGuns ?? [];
        _rooms = [.. _guns.Select(gun => level.RoomIndex(gun.Room))];
        _now = new Reading[_guns.Length];
    }

    /// <summary>Takes from the sim where each is and what it is about. Called before every redraw.</summary>
    public void Read(GameSim sim)
    {
        for (int i = 0; i < _guns.Length; i++)
        {
            DroneGunState gun = sim.DroneGuns[i];
            ref Reading now = ref _now[i];
            now.Out = sim.DroneGunOut(i) > 0f;
            now.Broken = gun.Stage == DroneGunStage.Broken;
            now.At = sim.DroneGunAt(i);
            now.Yaw = gun.Yaw;
            now.Pitch = now.Broken ? Droop : gun.Pitch;
            now.Spin = gun.Spin;
            now.Lamp = now.Broken ? Vector3.Zero : gun.Friend ? Friendly : gun.Stage == DroneGunStage.Reloading ? Spent : Hostile;
        }
    }

    /// <summary>One frame of the barrels turning.</summary>
    public void Update(float frameSeconds)
    {
        for (int i = 0; i < _now.Length; i++)
        {
            _now[i].Turned = (_now[i].Turned + _now[i].Spin * TurnsASecond * MathHelper.TwoPi * frameSeconds) % MathHelper.TwoPi;
        }
    }

    /// <summary>Draws those that are out in the rooms in view. Returns the triangles drawn.</summary>
    public int Draw(GraphicsDevice device, WorldEffect world, Level level, LevelState state, PortalView inView, Func<int, Fog> fogOf)
    {
        int triangles = 0;
        for (int i = 0; i < _guns.Length; i++)
        {
            if (!_now[i].Out || _rooms[i] < 0 || !inView.IsVisible(_rooms[i]))
            {
                continue;
            }

            world.SetFacingLight(Vector3.Up, 0f);
            world.SetFog(fogOf(_rooms[i]));
            triangles += DrawGun(device, world, _guns[i], _now[i], LightSampler.At(level, state, _now[i].At, N.Vector3.Zero, _rooms[i]).ToXna() + new Vector3(0.16f));
        }

        return triangles;
    }

    private int DrawGun(GraphicsDevice device, WorldEffect world, DroneGunDef gun, in Reading now, Vector3 light)
    {
        light *= now.Broken ? 0.45f : 1f;

        // The arm runs back the way it came out: into the wall, or down into the floor.
        Vector3 back = gun.HiddenBy.ToXna(), at = now.At.ToXna(), middle = at + back / 2f;
        Vector3 thick = new(MathF.Max(0.12f, MathF.Abs(back.X)), MathF.Max(0.12f, MathF.Abs(back.Y)), MathF.Max(0.12f, MathF.Abs(back.Z)));
        int triangles = back.LengthSquared() > 0.001f ? Draw(device, world, _dark, Matrix.CreateScale(thick) * Matrix.CreateTranslation(middle), light * 0.8f) : 0;

        Matrix turned = Matrix.CreateRotationX(now.Pitch) * Matrix.CreateRotationY(now.Yaw) * Matrix.CreateTranslation(at);
        triangles += Draw(device, world, _pale, Matrix.CreateScale(0.36f, 0.3f, 0.46f) * turned, light * 1.25f);
        triangles += Draw(device, world, _dark, Matrix.CreateScale(0.44f, 0.12f, 0.3f) * turned, light * 0.8f);
        triangles += Draw(device, world, _dark, Matrix.CreateScale(0.08f, 0.05f, 0.03f) * Matrix.CreateTranslation(0f, 0.1f, -0.235f) * turned, now.Broken ? light * 0.2f : now.Lamp);
        for (int b = 0; b < 3; b++)
        {
            float round = now.Turned + b * MathHelper.TwoPi / 3f;
            Matrix barrel = Matrix.CreateScale(0.05f, 0.05f, gun.BarrelMetres - 0.2f)
                * Matrix.CreateTranslation(MathF.Cos(round) * BarrelsApart, MathF.Sin(round) * BarrelsApart - 0.03f, -(gun.BarrelMetres + 0.2f) / 2f);
            triangles += Draw(device, world, _dark, barrel * turned, light);
        }

        return triangles;
    }

    private int Draw(GraphicsDevice device, WorldEffect world, Texture2D texture, Matrix placed, Vector3 tint)
    {
        world.SetWorld(placed);
        world.SetTexture(texture);
        world.SetTint(tint);
        world.Draw(device, _box);
        return _box.TriangleCount;
    }

    /// <inheritdoc />
    public void Dispose() => _box.Dispose();
}
