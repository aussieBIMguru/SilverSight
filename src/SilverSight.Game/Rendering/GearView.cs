using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Art;
using SilverSight.Sim.Gear;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Rendering;

/// <summary>
/// Draws what R7 added to the world: devices on the walls, things to pick up, and panes of glass. Each is a
/// box or two, coloured to say what it is and what state it is in: a reader shows the colour of the card it
/// wants, a camera's lamp goes from green to amber to red as it makes you out. Simple shapes; they are read
/// from across a room.
/// </summary>
public sealed class GearView : IDisposable
{
    private static readonly Vector3 Dead = new(0.12f, 0.12f, 0.13f);
    private static readonly Vector3 GlassSheen = new(0.1f, 0.14f, 0.16f);

    private readonly Mesh _box;
    private readonly Texture2D _plain;
    private readonly Texture2D _panel;
    private readonly Texture2D _glass;
    private readonly List<(int Prop, Mesh Mesh)> _panes = [];
    private readonly int[] _deviceRooms;
    private readonly int[] _itemRooms;

    /// <summary>Builds the few meshes it needs: one unit box, and a box for each pane of glass.</summary>
    public GearView(GraphicsDevice device, Level level, TextureSet textures)
    {
        _box = new MeshBuilder().AddBox(new Vector3(-0.5f), new Vector3(0.5f), Color.White, 1f).Upload(device);
        _plain = textures.Get("gun_steel");
        _panel = textures.Get("console");
        _glass = textures.Get("glass");
        for (int i = 0; i < level.Props.Count; i++)
        {
            PropDef prop = level.Props[i].Def;
            if (prop.Glass)
            {
                _panes.Add((i, new MeshBuilder().AddBox(prop.Min.ToXna(), prop.Max.ToXna(), Color.White, 1f).Upload(device)));
            }
        }

        _deviceRooms = [.. level.Def.Devices.Select(d => level.RoomIndex(d.Room))];
        _itemRooms = [.. level.Def.Items.Select(i => level.RoomIndex(i.Room))];
    }

    /// <summary>The colour that stands for a card level, on readers and on the cards themselves.</summary>
    public static Vector3 ColourOf(CardLevel card) => card switch
    {
        CardLevel.Blue => new Vector3(0.35f, 0.6f, 1.7f),
        CardLevel.Amber => new Vector3(1.7f, 1.15f, 0.25f),
        CardLevel.Red => new Vector3(1.8f, 0.3f, 0.25f),
        _ => new Vector3(0.9f, 0.9f, 0.9f),
    };

    /// <summary>The colour of a camera's lamp for what it is doing: green watching, amber making someone out, red sure.</summary>
    public static Vector3 CameraLamp(DeviceStatus status, double seconds) => status.State switch
    {
        DeviceState.Broken or DeviceState.Off => Dead,

        // Jammed: a slow blue blink.
        DeviceState.Jammed => seconds % 1.0 < 0.5 ? new Vector3(0.3f, 0.5f, 1.8f) : Dead,
        _ => status.Seen >= 0.99f ? new Vector3(2.2f, 0.15f, 0.1f)
            : status.Seen > 0.05f ? new Vector3(2f, 1.3f, 0.2f)
            : new Vector3(0.25f, 1.6f, 0.4f),
    };

    /// <summary>Draws everything in the rooms in view and returns the triangles drawn.</summary>
    /// <param name="device">The graphics device.</param>
    /// <param name="world">The world shader, with camera and look set.</param>
    /// <param name="level">The level.</param>
    /// <param name="state">Lamps, and which panes are broken.</param>
    /// <param name="inView">The rooms in view.</param>
    /// <param name="gear">Devices and items in the sim.</param>
    /// <param name="simSeconds">Sim time, for anything that blinks.</param>
    public int Draw(GraphicsDevice device, WorldEffect world, Level level, LevelState state, PortalView inView, Devices gear, double simSeconds)
    {
        int triangles = 0;
        world.SetFacingLight(Vector3.Up, 0f);
        for (int i = 0; i < level.Def.Devices.Count; i++)
        {
            int room = _deviceRooms[i];
            if (room < 0 || !inView.IsVisible(room))
            {
                continue;
            }

            DeviceDef def = level.Def.Devices[i];
            DeviceStatus status = gear.Status[i];
            world.SetFog(level.Rooms[room].Def.Fog.ToFog());
            Vector3 light = LightSampler.At(level, state, def.Position, N.Vector3.Zero, room).ToXna() + new Vector3(0.12f);
            bool alive = status.State is DeviceState.Working or DeviceState.Jammed;
            switch (def.Kind)
            {
                case DeviceKind.CardReader:
                    triangles += Box(device, world, _plain, def.Position, new Vector3(0.16f, 0.24f, 0.16f), 0f, light * 0.6f);
                    triangles += Box(device, world, _plain, def.Position, new Vector3(0.09f, 0.09f, 0.2f), 0f,
                        status.State == DeviceState.Broken ? Dead : status.Opened ? new Vector3(0.3f, 1.7f, 0.4f) : ColourOf(def.Card));
                    break;

                case DeviceKind.KeyLock:
                    triangles += Box(device, world, _plain, def.Position, new Vector3(0.12f, 0.18f, 0.14f), 0f, new Vector3(1.3f, 1f, 0.4f) * light);
                    break;

                case DeviceKind.Camera:
                {
                    // The body turns with the sweep and looks down; the lamp sits under its lens.
                    float pitch = Devices.CameraPitchDegrees * MathF.PI / 180f;
                    Matrix turned = Matrix.CreateScale(0.16f, 0.14f, 0.34f) * Matrix.CreateRotationX(pitch) * Matrix.CreateRotationY(status.Yaw)
                        * Matrix.CreateTranslation(def.Position.ToXna());
                    triangles += Draw(device, world, _plain, turned, light * 0.7f);
                    Vector3 forward = new(-MathF.Sin(status.Yaw) * MathF.Cos(pitch), MathF.Sin(pitch), -MathF.Cos(status.Yaw) * MathF.Cos(pitch));
                    triangles += Box(device, world, _plain, def.Position + (forward * 0.19f).ToNumerics(), new Vector3(0.07f), status.Yaw, CameraLamp(status, simSeconds));
                    break;
                }

                case DeviceKind.Microphone:
                    triangles += Box(device, world, _plain, def.Position, new Vector3(0.08f, 0.08f, 0.08f), 0f, alive ? light * 0.5f : Dead);
                    break;

                default:
                    triangles += Box(device, world, _panel, def.Position, new Vector3(0.34f, 0.46f, 0.34f), 0f, alive ? light : light * 0.35f);
                    break;
            }
        }

        // Things to pick up: lifted a hand's breadth off the floor and turning slowly, so they catch the eye.
        float spin = (float)(simSeconds * 1.5);
        for (int i = 0; i < level.Def.Items.Count; i++)
        {
            ItemDef item = level.Def.Items[i];
            if (gear.ItemTaken[i] || _itemRooms[i] < 0 || !inView.IsVisible(_itemRooms[i]))
            {
                continue;
            }

            world.SetFog(level.Rooms[_itemRooms[i]].Def.Fog.ToFog());
            triangles += Item(device, world, item.Kind, item.Card, item.Position, spin);
        }

        foreach ((CardLevel card, N.Vector3 position) in gear.LooseCards)
        {
            triangles += Item(device, world, ItemKind.Card, card, position, spin);
        }

        // Glass last, added onto what is behind it: a sheen, not a surface. It writes no depth.
        BlendState blend = device.BlendState;
        DepthStencilState depth = device.DepthStencilState;
        device.BlendState = BlendState.Additive;
        device.DepthStencilState = DepthStencilState.DepthRead;
        world.SetWorld(Matrix.Identity);
        world.SetTexture(_glass);
        world.SetTint(GlassSheen);
        foreach ((int prop, Mesh mesh) in _panes)
        {
            if (!state.PropGone[prop] && inView.IsVisible(level.Props[prop].Room))
            {
                world.Draw(device, mesh);
                triangles += mesh.TriangleCount;
            }
        }

        device.BlendState = blend;
        device.DepthStencilState = depth;
        world.SetTint(Vector3.One);
        return triangles;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _box.Dispose();
        foreach ((_, Mesh mesh) in _panes)
        {
            mesh.Dispose();
        }
    }

    private int Item(GraphicsDevice device, WorldEffect world, ItemKind kind, CardLevel card, N.Vector3 position, float spin)
    {
        (Vector3 size, Vector3 tint) = kind switch
        {
            ItemKind.Card => (new Vector3(0.2f, 0.02f, 0.13f), ColourOf(card)),
            ItemKind.Key => (new Vector3(0.16f, 0.02f, 0.06f), new Vector3(1.6f, 1.3f, 0.4f)),
            ItemKind.Decoder => (new Vector3(0.14f, 0.07f, 0.22f), new Vector3(0.5f, 1.5f, 0.6f)),
            _ => (new Vector3(0.12f, 0.12f, 0.18f), new Vector3(0.5f, 0.7f, 1.6f)),
        };
        return Box(device, world, _plain, position + N.Vector3.UnitY * 0.12f, size, spin, tint);
    }

    private int Box(GraphicsDevice device, WorldEffect world, Texture2D texture, N.Vector3 at, Vector3 size, float yaw, Vector3 tint) =>
        Draw(device, world, texture, Matrix.CreateScale(size) * Matrix.CreateRotationY(yaw) * Matrix.CreateTranslation(at.ToXna()), tint);

    private int Draw(GraphicsDevice device, WorldEffect world, Texture2D texture, Matrix placed, Vector3 tint)
    {
        world.SetWorld(placed);
        world.SetTexture(texture);
        world.SetTint(tint);
        world.Draw(device, _box);
        return _box.TriangleCount;
    }
}
