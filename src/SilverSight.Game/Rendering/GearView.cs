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
    private readonly List<int> _drums = [];
    private readonly List<(int Prop, Texture2D Texture, Mesh? Tiled)> _loose = [];
    private readonly Texture2D _coat, _cap, _jacket;
    private readonly PickupView _pickups;

    /// <summary>How far the eye is drawn from where the last step left it, while a parachute hangs over it (<see cref="JumpDef"/>); zero otherwise.</summary>
    public N.Vector3 WithTheEye { get; set; }

    /// <summary>Whether a piece of scenery moves with the player just now: the parachute over them, or the plane they are aboard.</summary>
    internal static bool KeepsWithTheEye(MissionDef? mission, string prop) =>
        (mission?.Jump is JumpDef jump && prop.StartsWith(jump.Canopy, StringComparison.Ordinal))
        || (mission?.Ramp is RampDef ramp && prop.StartsWith(ramp.Hull, StringComparison.Ordinal))
        || (mission?.Boarding is BoardingDef plane && (prop.StartsWith(plane.Plane, StringComparison.Ordinal) || prop.StartsWith(plane.Ramp, StringComparison.Ordinal)));

    /// <summary>How bright the land going by a moving level is drawn: moonlight on snow.</summary>
    private static readonly Vector3 PassingLight = new(0.2f, 0.23f, 0.3f);
    private readonly int[] _laserRooms;
    private readonly int[] _deviceRooms;
    private readonly int[] _itemRooms;
    private readonly int[] _buttonRooms;
    private readonly Texture2D[] _buttonFaces;
    private readonly Vector3[] _buttonSizes;

    /// <summary>Builds the few meshes it needs: one unit box, and a box for each pane of glass.</summary>
    public GearView(GraphicsDevice device, Level level, TextureSet textures)
    {
        _box = new MeshBuilder().AddBox(new Vector3(-0.5f), new Vector3(0.5f), Color.White, 1f).Upload(device);
        _plain = textures.Get("gun_steel");
        _panel = textures.Get("console");
        _glass = textures.Get("glass");
        _coat = textures.Get("greatcoat");
        _cap = textures.Get("cap_fur");
        _jacket = textures.Get("jacket_white");
        _pickups = new PickupView(device, textures);
        for (int i = 0; i < level.Props.Count; i++)
        {
            PropDef prop = level.Props[i].Def;
            if (prop.Glass)
            {
                _panes.Add((i, new MeshBuilder().AddBox(prop.Min.ToXna(), prop.Max.ToXna(), Color.White, 1f).Upload(device)));
            }
            else if (prop.Model is not null || HelicopterView.Hides(level.Def, prop.Id) || SpeedboatDef.Hides(level.Def, prop.Id) || SnowmobileDef.Hides(level.Def, prop.Id) || JetDef.Hides(level.Def, prop.Id))
            {
                // Drawn as what it is (ModelView, HelicopterView, SpeedboatView, SnowmobileView, JetView).
                continue;
            }
            else if (prop.Explosive)
            {
                _drums.Add(i);
            }
            else if (prop.Breaks > 0 || PropShape.Turned(prop) || prop.Passing || prop.Ghost || MoverDef.Any(level.Def, prop.Id) || HelicopterDef.Any(level.Def, prop.Id))
            {
                // A crate that can burst, or a box set at an angle: not baked into its room, which only
                // knows boxes that stay and stand square.
                // A big one has a mesh of its own, tiled at its metres: stretched from the unit box, a
                // block of houses wore one storey's windows across its whole front (TurnedBoxes).
                // And a thin one with holes in its picture (a palm's fronds) has no edges. Only a cut-out is made
                // with the one level (MipChain); a solid panel keeps its edges, which look like what they are.
                Texture2D texture = textures.Get(prop.Texture);
                // Nor can the unit box show only the part of a texture that has the picture on it (a lit sign, a plywood man).
                _loose.Add((i, texture, TurnedBoxes.Tiled(prop) || WholePictures.ShareOf(prop.Texture) != Vector2.One || (TurnedBoxes.Sheet(prop) && texture.LevelCount == 1) ? TurnedBoxes.Build(prop).Upload(device) : null));
            }
        }

        _laserRooms = [.. level.Def.Lasers.Select(l => level.RoomIndex(l.Room))];

        _deviceRooms = [.. level.Def.Devices.Select(d => level.RoomIndex(d.Room))];
        _itemRooms = [.. level.Def.Items.Select(i => level.RoomIndex(i.Room))];

        // Each wall button's face, and a plate a hair bigger than the one built into the room, thin along
        // the wall it is on: drawn over the room's own when the button has been shot.
        int buttons = level.Def.Buttons.Count;
        _buttonRooms = new int[buttons];
        _buttonFaces = new Texture2D[buttons];
        _buttonSizes = new Vector3[buttons];
        const float proud = 0.006f;
        for (int i = 0; i < buttons; i++)
        {
            ButtonDef button = level.Def.Buttons[i];
            _buttonRooms[i] = level.RoomIndex(button.Room);
            _buttonFaces[i] = textures.Get(button.Texture);
            float wide = (RoomMeshBuilder.ButtonHalfSize + proud) * 2f, thin = (RoomMeshBuilder.ButtonDepth + proud) * 2f;
            bool alongX = false;
            if (_buttonRooms[i] >= 0)
            {
                N.Vector2 plan = new(button.Position.X, button.Position.Z);
                RoomEdge nearest = level.Rooms[_buttonRooms[i]].Edges.MinBy(edge => MathF.Abs(N.Vector2.Dot(plan - edge.A, edge.InwardNormal)))!;
                alongX = MathF.Abs(nearest.InwardNormal.X) > 0.5f;
            }

            _buttonSizes[i] = new Vector3(alongX ? thin : wide, wide, alongX ? wide : thin);
        }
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

    /// <summary>The colour of the lamp over a panel somebody may ask for (<see cref="AskedDef"/>): dark until then, amber and beating while it is wanted, green once it has been worked.</summary>
    public static Vector3 PanelLamp(PanelCall call, double seconds) => call switch
    {
        PanelCall.Wanted => new Vector3(2.2f, 1.3f, 0.2f) * (0.65f + 0.35f * MathF.Sin((float)seconds * 7f)),
        PanelCall.Answered => new Vector3(0.3f, 1.7f, 0.4f),
        _ => Dead,
    };

    /// <summary>
    /// The fog of a room as the level's view has it just now (lightning, a whiteout), where the view has
    /// said how to work it out; the room's own otherwise.
    /// </summary>
    public Func<int, Fog>? RoomFog { get; set; }

    private Fog FogAt(Level level, int room) => RoomFog is null ? level.Rooms[room].Def.Fog.ToFog() : RoomFog(room);

    /// <summary>Draws everything in the rooms in view and returns the triangles drawn.</summary>
    /// <param name="device">The graphics device.</param>
    /// <param name="world">The world shader, with camera and look set.</param>
    /// <param name="level">The level.</param>
    /// <param name="state">Lamps, and which panes are broken.</param>
    /// <param name="inView">The rooms in view.</param>
    /// <param name="gear">Devices and items in the sim.</param>
    /// <param name="simSeconds">Sim time, for anything that blinks.</param>
    public int Draw(
        GraphicsDevice device, WorldEffect world, Level level, LevelState state, PortalView inView, Devices gear, double simSeconds,
        SilverSight.Sim.Weapons.PlayerWeapons? carried = null)
    {
        int triangles = 0;
        world.SetFacingLight(Vector3.Up, 0f);
        for (int i = 0; i < level.Def.Devices.Count; i++)
        {
            int room = _deviceRooms[i];
            DeviceDef def = level.Def.Devices[i];
            if (def.Bare || room < 0 || !inView.IsVisible(room))
            {
                continue;
            }

            DeviceStatus status = gear.Status[i];
            world.SetFog(FogAt(level, room));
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

                case DeviceKind.Terminal:
                    // A box of a monitor with a screen that glows green while it has power.
                    triangles += Box(device, world, _panel, def.Position, new Vector3(0.5f, 0.4f, 0.4f), 0f, light * 0.7f);
                    triangles += Box(device, world, _plain, def.Position, new Vector3(0.4f, 0.3f, 0.44f), 0f,
                        alive ? new Vector3(0.25f, 1.5f, 0.5f) * (gear.Active == i ? 1.4f : 1f) : Dead);
                    break;

                case DeviceKind.Safe:
                {
                    // A steel door with a dial that really turns, and three lamps: one for each number set.
                    triangles += Box(device, world, _plain, def.Position, new Vector3(0.6f, 0.7f, 0.6f), 0f, status.Opened ? light * 0.25f : light * 0.8f);
                    float turn = gear.Active == i ? gear.Dial / Devices.DialMarks * MathHelper.TwoPi : 0f;
                    Matrix dial = Matrix.CreateScale(0.2f, 0.03f, 0.7f) * Matrix.CreateRotationZ(turn) * Matrix.CreateTranslation(def.Position.ToXna());
                    triangles += Draw(device, world, _plain, dial, new Vector3(1.3f, 1.25f, 1.1f) * light);
                    triangles += Draw(device, world, _plain, Matrix.CreateScale(0.7f, 0.03f, 0.2f) * Matrix.CreateRotationX(turn) * Matrix.CreateTranslation(def.Position.ToXna()),
                        new Vector3(1.3f, 1.25f, 1.1f) * light);
                    for (int n = 0; n < def.Combination.Length; n++)
                    {
                        Vector3 lamp = status.Opened || n < status.Stage ? new Vector3(0.3f, 1.8f, 0.4f) : Dead;
                        triangles += Box(device, world, _plain, def.Position + new N.Vector3(0f, 0.44f, (n - 1) * 0.12f), new Vector3(0.66f, 0.05f, 0.05f), 0f, lamp);
                        triangles += Box(device, world, _plain, def.Position + new N.Vector3((n - 1) * 0.12f, 0.44f, 0f), new Vector3(0.05f, 0.05f, 0.66f), 0f, lamp);
                    }

                    break;
                }

                case DeviceKind.PlantSpot:
                {
                    // An outline of a mark while empty, blinking slowly so it can be found; the gadget itself once planted.
                    Vector3 colour = PlantColour(def.Plant);
                    if (status.State == DeviceState.Broken || status.LeftOut)
                    {
                        break;
                    }

                    if (!status.Planted)
                    {
                        float blink = 0.35f + 0.25f * MathF.Sin((float)simSeconds * 4f);
                        triangles += Box(device, world, _plain, def.Position, new Vector3(0.14f, 0.14f, 0.14f), 0f, colour * blink);
                    }
                    else
                    {
                        bool flash = def.Plant == ItemKind.Charge ? simSeconds % 0.4 < 0.2 : status.Ready || simSeconds % 1.2 < 0.6;
                        triangles += Box(device, world, _plain, def.Position, new Vector3(0.2f, 0.16f, 0.2f), 0f, light * 0.5f);
                        triangles += Box(device, world, _plain, def.Position + N.Vector3.UnitY * 0.1f, new Vector3(0.06f), 0f, flash ? colour * 1.6f : Dead);
                    }

                    break;
                }

                case DeviceKind.Coupling:
                    // A red lever on a steel plate: up until it has been pulled.
                    triangles += Box(device, world, _plain, def.Position, new Vector3(0.22f, 0.3f, 0.12f), 0f, light * 0.6f);
                    triangles += Box(device, world, _plain, def.Position + N.Vector3.UnitY * (status.Opened ? -0.16f : 0.2f), new Vector3(0.07f, 0.3f, 0.07f), 0f,
                        status.Opened ? Dead : new Vector3(1.7f, 0.25f, 0.2f));
                    break;

                case DeviceKind.Brake:
                    // A red handle hanging from a chain box on the wall: down once it has been pulled.
                    triangles += Box(device, world, _plain, def.Position + N.Vector3.UnitY * 0.25f, new Vector3(0.24f, 0.14f, 0.12f), 0f, light * 0.6f);
                    triangles += Box(device, world, _plain, def.Position + N.Vector3.UnitY * (status.Opened ? -0.22f : 0.02f), new Vector3(0.05f, 0.34f, 0.05f), 0f, light * 0.8f);
                    triangles += Box(device, world, _plain, def.Position + N.Vector3.UnitY * (status.Opened ? -0.42f : -0.18f), new Vector3(0.2f, 0.08f, 0.1f), 0f,
                        status.Opened ? Dead : new Vector3(1.7f, 0.25f, 0.2f));
                    break;

                case DeviceKind.Tap:
                    // A brass tap over a small basin.
                    triangles += Box(device, world, _plain, def.Position, new Vector3(0.08f, 0.08f, 0.2f), 0f, new Vector3(1.4f, 1.1f, 0.4f) * light);
                    triangles += Box(device, world, _plain, def.Position - N.Vector3.UnitY * 0.22f, new Vector3(0.4f, 0.1f, 0.3f), 0f, light * 0.9f);
                    break;
                case DeviceKind.DoorBar:
                {
                    // A timber bar: stood in its bracket beside the door until it is dropped across it. It
                    // shudders as the door is forced. Broken, there is only the bracket.
                    triangles += Box(device, world, _plain, def.Position - N.Vector3.UnitY * 0.5f, new Vector3(0.16f, 0.1f, 0.16f), 0f, light * 0.5f);
                    if (status.State == DeviceState.Broken || def.Door is not N.Vector2 doorAt)
                    {
                        break;
                    }

                    Vector3 timber = new Vector3(0.75f, 0.5f, 0.28f) * light;
                    if (!gear.IsBarDown(i))
                    {
                        triangles += Box(device, world, _plain, def.Position, new Vector3(0.1f, 1.3f, 0.1f), 0f, timber);
                        break;
                    }

                    N.Vector2 along = doorAt - new N.Vector2(def.Position.X, def.Position.Z);
                    bool alongX = MathF.Abs(along.X) > MathF.Abs(along.Y);
                    float shake = gear.BarStrain(i, SilverSight.Sim.GameSim.BarHoldSeconds) * 0.025f * MathF.Sin((float)simSeconds * 31f);
                    N.Vector3 across = alongX
                        ? new N.Vector3(doorAt.X, def.Position.Y - 0.15f + shake, def.Position.Z)
                        : new N.Vector3(def.Position.X, def.Position.Y - 0.15f + shake, doorAt.Y);
                    triangles += Box(device, world, _plain, across, alongX ? new Vector3(1.7f, 0.14f, 0.1f) : new Vector3(0.1f, 0.14f, 1.7f), 0f, timber);
                    break;
                }

                case DeviceKind.Stove:
                    // The fire door: a low glow until the papers have gone in, then roaring for a while, then ash.
                    triangles += Box(device, world, _plain, def.Position, new Vector3(0.34f, 0.26f, 0.06f), 0f,
                        status.Opened ? new Vector3(1.9f, 0.8f, 0.2f) * (0.7f + 0.3f * MathF.Sin((float)simSeconds * 13f)) : new Vector3(0.9f, 0.3f, 0.08f));
                    break;

                case DeviceKind.Generator:
                    // Its housing is a prop; this is the lamp on top that says whether it runs.
                    triangles += Box(device, world, _plain, def.Position, new Vector3(0.12f, 0.12f, 0.12f), 0f,
                        status.State == DeviceState.Broken ? Dead : new Vector3(0.3f, 1.7f, 0.4f));
                    break;

                case DeviceKind.TrapSpot:
                {
                    // A hook on a plate, with a tag blinking beside it until the thing is hung there; then
                    // the thing itself, brass, with one small lamp that says it is set.
                    triangles += Box(device, world, _plain, def.Position, new Vector3(0.3f, 0.3f, 0.3f) * 0.5f, 0f, light * 0.45f);
                    if (!status.Opened)
                    {
                        float blink = 0.5f + 0.4f * MathF.Sin((float)simSeconds * 4f);
                        triangles += Box(device, world, _plain, def.Position - N.Vector3.UnitY * 0.22f, new Vector3(0.16f, 0.2f, 0.16f), 0f, new Vector3(1.6f, 1.1f, 0.3f) * blink);
                    }
                    else
                    {
                        triangles += Box(device, world, _plain, def.Position - N.Vector3.UnitY * 0.18f, new Vector3(0.3f, 0.34f, 0.3f), 0f, new Vector3(1.3f, 1f, 0.4f) * light);
                        triangles += Box(device, world, _plain, def.Position + N.Vector3.UnitY * 0.06f, new Vector3(0.07f), 0f,
                            simSeconds % 1.0 < 0.5 && status.State != DeviceState.Broken ? new Vector3(0.3f, 1.7f, 0.4f) : Dead);
                    }

                    break;
                }

                default:
                    triangles += Box(device, world, _panel, def.Position, new Vector3(0.34f, 0.46f, 0.34f), 0f, alive ? light : light * 0.35f);
                    break;
            }

            if (status.Call != PanelCall.None && status.State != DeviceState.Broken)
            {
                // One that waits to be asked for has a lamp over it, to be seen down a corridor.
                triangles += Box(device, world, _plain, def.Position + N.Vector3.UnitY * 0.36f, new Vector3(0.4f, status.Call == PanelCall.Wanted ? 0.16f : 0.06f, 0.4f), 0f, PanelLamp(status.Call, simSeconds));
            }
        }

        // Fuel drums: red, with a pale band, until they go up.
        foreach (int prop in _drums)
        {
            int room = level.Props[prop].Room;
            if (state.PropGone[prop] || !inView.IsVisible(room))
            {
                continue;
            }

            PropDef drum = level.Props[prop].Def;
            N.Vector3 middle = (drum.Min + drum.Max) / 2f;
            N.Vector3 size = drum.Max - drum.Min;
            world.SetFog(FogAt(level, room));
            Vector3 light = LightSampler.At(level, state, middle, N.Vector3.Zero, room).ToXna() + new Vector3(0.1f);
            triangles += Box(device, world, _plain, middle, size.ToXna(), 0f, new Vector3(1.5f, 0.28f, 0.2f) * light);
            triangles += Box(device, world, _plain, middle + N.Vector3.UnitY * size.Y * 0.2f, new Vector3(size.X + 0.03f, 0.1f, size.Z + 0.03f), 0f, new Vector3(1.5f, 1.4f, 1.1f) * light);
        }

        // Crates and turned boxes, each in its own texture, lit by where it stands. Turned scenery (a
        // cabin's roof) is drawn whenever the outdoors is in view, as other scenery is; and whenever its
        // own room is, so a turned thing hung indoors (the window on the inside of a hut's wall) is seen
        // from inside with the door shut. Until 24 Dec 2026 it was not: those panes showed only with sky
        // in view.
        foreach ((int prop, Texture2D texture, Mesh? tiled) in _loose)
        {
            if (state.PropGone[prop])
            {
                continue;
            }

            int built = level.Props[prop].Room, room = level.RoomOfProp(state, prop);
            PropDef box = level.Props[prop].Def;
            if (!((box.Scenery && inView.SeesSky) || inView.IsVisible(room) || inView.IsVisible(built)))
            {
                continue;
            }

            // Its place; what the sim has moved (PropShift: a car, a boat, a load) is added further down.
            N.Vector3 middle = (box.Min + box.Max) / 2f;
            middle.Y += state.PropLift[prop];
            world.SetFog(FogAt(level, room));
            if (box.Passing && level.Def.Passing is PassingDef passing)
            {
                // It goes by: where it would be now if the land were moving, come round again when it leaves.
                // On a sea that leans and lifts, it rides the water.
                middle.X = passing.Where(middle.X, state.LandTravelled);
                middle.Y += level.Def.Sky.SeaSway?.LiftAt(middle.Z, simSeconds) ?? 0f;
                triangles += Box(device, world, texture, middle, (box.Max - box.Min).ToXna(), box.YawDegrees * MathF.PI / 180f, passing.Light?.ToXna() ?? PassingLight);
                continue;
            }

            // Scenery the sim moves (a car on a line) is drawn where the sim has it now.
            middle += state.PropShift[prop];
            if (WithTheEye != N.Vector3.Zero && KeepsWithTheEye(level.Def.Mission, box.Id))
            {
                // Overhead and moving with the player, it has to keep time with the eye, which is drawn between steps.
                middle += WithTheEye;
            }

            // A thing in a texture named as a glow shows at its own brightness, as such scenery does in a room's own mesh.
            Vector3 light = box.Scenery && box.Texture.EndsWith(RoomMeshBuilder.GlowSuffix, StringComparison.OrdinalIgnoreCase) ? new Vector3(LooseGlow)
                : LightSampler.At(level, state, middle with { Y = box.Max.Y + 0.05f }, N.Vector3.UnitY, room).ToXna();
            if (tiled is not null)
            {
                float up = state.PropTilt[prop] != 0f ? middle.Y - state.PropHingeY[prop] : 0f;
                world.SetWorld(Matrix.CreateRotationY(box.YawDegrees * MathF.PI / 180f) * Matrix.CreateTranslation(0f, up, 0f)
                    * Matrix.CreateRotationX(state.PropTilt[prop]) * Matrix.CreateTranslation(middle.X, middle.Y - up, middle.Z));
                world.SetTexture(texture);
                world.SetTint(light);
                world.Draw(device, tiled);
                triangles += tiled.TriangleCount;
                continue;
            }

            if (state.PropTilt[prop] != 0f)
            {
                // Swung over about its foot: a painted board on its way up or down.
                N.Vector3 foot = middle with { Y = state.PropHingeY[prop] };
                triangles += Draw(device, world, texture, Matrix.CreateScale((box.Max - box.Min).ToXna()) * Matrix.CreateTranslation((middle - foot).ToXna())
                    * Matrix.CreateRotationX(state.PropTilt[prop]) * Matrix.CreateTranslation(foot.ToXna()), light);
                continue;
            }

            triangles += Box(device, world, texture, middle, (box.Max - box.Min).ToXna(), box.YawDegrees * MathF.PI / 180f, light);
        }

        // Things to pick up: floating at knee height, turning slowly and bobbing, so they catch the eye.
        float spin = (float)(simSeconds * 1.5);
        for (int i = 0; i < level.Def.Items.Count; i++)
        {
            ItemDef item = level.Def.Items[i];
            if (gear.ItemTaken[i] || gear.ItemHeld(i) || _itemRooms[i] < 0)
            {
                continue;
            }

            // Something a guard dropped lies where he fell, which may not be the room it was listed in.
            N.Vector3 lies = gear.ItemPosition(i);
            int room = lies == item.Position ? _itemRooms[i] : level.FindRoom(lies + N.Vector3.UnitY * 0.3f, _itemRooms[i]);
            if (room < 0 || !inView.IsVisible(room))
            {
                continue;
            }

            world.SetFog(FogAt(level, room));
            if (item.Kind == ItemKind.Uniform && level.Def.Mission is { UniformName: not "IN UNIFORM" })
            {
                // Not a soldier's coat and cap but a servant's jacket: hung up at shoulder height, white.
                // (Folded on the floor with a cap on it, it read as a head lying in the corridor.)
                N.Vector3 hung = lies + N.Vector3.UnitY * 1.15f;
                triangles += Box(device, world, _jacket, hung, new Vector3(0.16f, 0.7f, 0.46f), 0.7f, new Vector3(1.4f));
                continue;
            }

            if (item.Kind == ItemKind.Uniform)
            {
                // A greatcoat folded square with the fur cap on top of it: plainly a uniform, lying still.
                N.Vector3 on = lies + N.Vector3.UnitY * 0.12f;
                triangles += Box(device, world, _coat, on, new Vector3(0.5f, 0.2f, 0.4f), 0.5f, new Vector3(1.5f));
                triangles += Box(device, world, _coat, on + new N.Vector3(0.02f, 0.11f, 0f), new Vector3(0.36f, 0.03f, 0.05f), 0.5f, new Vector3(0.5f, 0.42f, 0.3f));
                triangles += Box(device, world, _cap, on + N.Vector3.UnitY * 0.21f, new Vector3(0.24f, 0.14f, 0.26f), 0.5f, new Vector3(1.6f));
                continue;
            }

            triangles += _pickups.Draw(device, world, item.Kind, item.Card, item.Kind == ItemKind.Quest ? item.Id : item.Weapon, lies, spin, carried);
        }

        foreach ((CardLevel card, N.Vector3 position) in gear.LooseCards)
        {
            triangles += _pickups.Draw(device, world, ItemKind.Card, card, null, position, spin, carried);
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

        // Laser beams: a bright core in a wider glow, both added on. One about to come on flickers, thin.
        for (int i = 0; i < level.Def.Lasers.Count; i++)
        {
            if (_laserRooms[i] < 0 || !inView.IsVisible(_laserRooms[i]) || gear.LaserIsOff(i))
            {
                continue;
            }

            world.SetFog(FogAt(level, _laserRooms[i]));

            LaserBeam beam = Devices.BeamAt(level.Def.Lasers[i], simSeconds);
            if (beam.On)
            {
                triangles += Beam(device, world, beam, LaserCoreMetres, LaserCore);
                triangles += Beam(device, world, beam, LaserGlowMetres, LaserGlow);
            }
            else if (beam.Warning && simSeconds % 0.12 < 0.06)
            {
                triangles += Beam(device, world, beam, LaserCoreMetres, LaserGlow);
            }
        }

        // A trap that makes beams (TrapKind.Dazzle), once it is set and until it has gone off: three
        // from where it stands, fanned low across the ground that springs it.
        foreach (TrapDef trap in level.Def.Traps)
        {
            if (trap.Kind != TrapKind.Dazzle || trap.Box.Length != 4)
            {
                continue;
            }

            for (int i = 0; i < level.Def.Devices.Count; i++)
            {
                if (level.Def.Devices[i].Id != trap.Spot || !gear.Status[i].Opened || gear.Status[i].State == DeviceState.Broken
                    || _deviceRooms[i] < 0 || !inView.IsVisible(_deviceRooms[i]))
                {
                    continue;
                }

                world.SetFog(FogAt(level, _deviceRooms[i]));
                N.Vector3 from = trap.At ?? level.Def.Devices[i].Position;
                float floor = level.Rooms[_deviceRooms[i]].Def.FloorY;
                for (int b = 0; b < TrapBeams; b++)
                {
                    float along = b / (float)(TrapBeams - 1);
                    N.Vector3 to = new(trap.Box[0], floor + 0.35f + 0.45f * b, trap.Box[1] + (trap.Box[3] - trap.Box[1]) * along);
                    LaserBeam beam = new(from, to, true, false);
                    triangles += Beam(device, world, beam, LaserCoreMetres, TrapBeamCore);
                    triangles += Beam(device, world, beam, LaserGlowMetres, TrapBeamGlow);
                }
            }
        }

        device.BlendState = blend;
        device.DepthStencilState = depth;
        world.SetTint(Vector3.One);
        return triangles;
    }

    /// <summary>How big the burnt-out lump drawn over a destroyed alarm button is, in metres.</summary>
    public const float BurntButtonMetres = 0.22f;

    /// <summary>
    /// How bright an alarm button that has been shot is drawn, against one that hasn't: darker with each
    /// bullet, so you can see you are getting somewhere (Gavin, 23 Dec 2026), and nearly black once destroyed.
    /// </summary>
    /// <param name="hits">Bullets it has taken.</param>
    /// <param name="broken">Whether it has been destroyed.</param>
    public static float ButtonShade(int hits, bool broken) =>
        broken ? 0.1f : MathF.Max(0.25f, 1f - 0.35f * Math.Max(0, hits));

    /// <summary>
    /// Draws each alarm button that has been shot: its own face again, a hair proud of the wall plate and
    /// darker with each bullet; and once it has been destroyed, a burnt lump over it, so a glance says it is
    /// no use to anyone. The blast leaves its own scorch on the wall round it.
    /// </summary>
    public int DrawAlarmButtons(
        GraphicsDevice device, WorldEffect world, Level level, LevelState state, PortalView inView, SilverSight.Sim.Actors.Guards guards)
    {
        int triangles = 0;
        world.SetFacingLight(Vector3.Up, 0f);
        for (int i = 0; i < level.Def.Buttons.Count; i++)
        {
            ButtonDef button = level.Def.Buttons[i];
            int hits = button.Action == ButtonAction.Alarm ? guards.AlarmButtonHits(i) : 0;
            int room = _buttonRooms[i];
            if (hits <= 0 || room < 0 || !inView.IsVisible(room))
            {
                continue;
            }

            bool broken = guards.IsAlarmButtonBroken(i);
            world.SetFog(FogAt(level, room));
            Vector3 light = LightSampler.At(level, state, button.Position, N.Vector3.Zero, room).ToXna() + new Vector3(0.12f);
            triangles += Box(device, world, _buttonFaces[i], button.Position, _buttonSizes[i], 0f, light * ButtonShade(hits, broken));
            if (broken)
            {
                triangles += Box(device, world, _plain, button.Position, new Vector3(BurntButtonMetres), 0f, Dead);
            }
        }

        world.SetTint(Vector3.One);
        return triangles;
    }

    /// <summary>
    /// Draws thrown things (R9): a knife as a sliver of steel, turning end over end in flight and lying flat
    /// after; a grenade as a dark lump that tumbles, with a red spark that quickens as its fuse runs down.
    /// </summary>
    public int DrawThrown(
        GraphicsDevice device, WorldEffect world, Level level, LevelState state, PortalView inView,
        IReadOnlyList<SilverSight.Sim.ThrownThing> thrown, double simSeconds)
    {
        int triangles = 0;
        world.SetFacingLight(Vector3.Up, 0f);
        for (int i = 0; i < thrown.Count; i++)
        {
            SilverSight.Sim.ThrownThing thing = thrown[i];
            if (thing.Room < 0 || !inView.IsVisible(thing.Room))
            {
                continue;
            }

            world.SetFog(FogAt(level, thing.Room));
            Vector3 light = LightSampler.At(level, state, thing.Position, N.Vector3.Zero, thing.Room).ToXna() + new Vector3(0.15f);
            float heading = MathF.Atan2(-thing.Velocity.X, -thing.Velocity.Z);
            float tumble = thing.Resting ? 0f : thing.Age * 22f;
            if (thing.WeaponId == SilverSight.Sim.Weapons.Arsenal.ThrowingStar.Id)
            {
                // Two thin plates crossed, spinning flat; over life size, to be found again.
                Matrix spun = Matrix.CreateRotationY(thing.Resting ? thing.Position.X * 3f : thing.Age * 30f) * Matrix.CreateTranslation(thing.Position.ToXna() + Vector3.Up * 0.02f);
                triangles += Draw(device, world, _plain, Matrix.CreateScale(0.2f, 0.012f, 0.035f) * spun, light * 1.5f);
                triangles += Draw(device, world, _plain, Matrix.CreateScale(0.035f, 0.012f, 0.2f) * spun, light * 1.5f);
                continue;
            }

            if (thing.WeaponId == SilverSight.Sim.Weapons.Arsenal.HarpoonGun.Id)
            {
                // The shaft lying where it stopped, with a yellow band to find it by.
                Matrix lies = Matrix.CreateRotationY(heading + thing.Position.X) * Matrix.CreateTranslation(thing.Position.ToXna() + Vector3.Up * 0.02f);
                triangles += Draw(device, world, _plain, Matrix.CreateScale(0.022f, 0.022f, 0.8f) * lies, light * 1.4f);
                triangles += Draw(device, world, _plain, Matrix.CreateScale(0.034f, 0.034f, 0.1f) * lies, light * new Vector3(2f, 1.6f, 0.3f));
                continue;
            }

            if (thing.Burst == SilverSight.Sim.Weapons.BurstKind.Pulse)
            {
                // A flat puck, its lights going round faster than the eye can follow.
                Matrix flat = Matrix.CreateRotationY(thing.Age * 9f) * Matrix.CreateTranslation(thing.Position.ToXna() + Vector3.Up * 0.03f);
                triangles += Draw(device, world, _plain, Matrix.CreateScale(0.17f, 0.035f, 0.17f) * flat, light * 0.4f);
                triangles += Draw(device, world, _plain, Matrix.CreateScale(0.12f, 0.045f, 0.12f) * flat, new Vector3(0.4f, 1.3f, 2f));
                continue;
            }

            if (thing.Kind == SilverSight.Sim.Weapons.WeaponKind.Knife)
            {
                Matrix placed = Matrix.CreateScale(0.02f, 0.035f, 0.28f) * Matrix.CreateRotationX(tumble)
                    * Matrix.CreateRotationY(thing.Resting ? thing.Position.X * 3f : heading) * Matrix.CreateTranslation(thing.Position.ToXna());
                triangles += Draw(device, world, _plain, placed, light * 1.4f);
                continue;
            }

            if (thing.Kind == SilverSight.Sim.Weapons.WeaponKind.Rocket)
            {
                // A stick of steel with a nose, fins, and a flame behind it that never holds still.
                float climb = MathF.Atan2(thing.Velocity.Y, new N.Vector2(thing.Velocity.X, thing.Velocity.Z).Length());
                Matrix along = Matrix.CreateRotationX(climb) * Matrix.CreateRotationY(heading) * Matrix.CreateTranslation(thing.Position.ToXna());
                float flicker = 0.7f + 0.3f * MathF.Sin(thing.Age * 90f);
                triangles += Draw(device, world, _plain, Matrix.CreateScale(0.05f, 0.05f, 0.16f) * Matrix.CreateTranslation(0f, 0f, -0.32f) * along, light * 0.9f);
                triangles += Draw(device, world, _plain, Matrix.CreateScale(0.3f, 0.015f, 0.12f) * Matrix.CreateTranslation(0f, 0f, 0.2f) * along, light * 0.5f);
                triangles += Draw(device, world, _plain, Matrix.CreateScale(0.015f, 0.3f, 0.12f) * Matrix.CreateTranslation(0f, 0f, 0.2f) * along, light * 0.5f);
                triangles += Draw(device, world, _plain, Matrix.CreateScale(0.09f, 0.09f, 0.5f) * along, light * 0.6f);
                triangles += Draw(device, world, _plain, Matrix.CreateScale(0.2f * flicker, 0.2f * flicker, 0.7f * flicker) * Matrix.CreateTranslation(0f, 0f, 0.55f) * along, new Vector3(2.6f, 1.5f, 0.5f));
                continue;
            }

            if (thing.Biscuit)
            {
                // Over life size, like the cricket, so it can be seen where it fell.
                triangles += Draw(device, world, _plain, Matrix.CreateScale(0.17f, 0.04f, 0.11f) * Matrix.CreateRotationX(tumble) * Matrix.CreateRotationY(thing.Resting ? thing.Position.X * 3f : heading)
                    * Matrix.CreateTranslation(thing.Position.ToXna() + Vector3.Up * 0.03f), light * new Vector3(1.2f, 0.85f, 0.45f));
                continue;
            }

            if (thing.Kind == SilverSight.Sim.Weapons.WeaponKind.Tool)
            {
                // The cricket: a tin body the size of a matchbox, drawn over life size so it can be found
                // again, with a key in its back that glints while it is still going.
                Matrix tin = Matrix.CreateScale(0.12f, 0.07f, 0.18f) * Matrix.CreateRotationX(tumble) * Matrix.CreateRotationY(thing.Resting ? thing.Position.X * 3f : heading)
                    * Matrix.CreateTranslation(thing.Position.ToXna() + Vector3.Up * 0.035f);
                triangles += Draw(device, world, _plain, tin, light * new Vector3(0.5f, 0.85f, 0.45f) * 1.3f);
                triangles += Box(device, world, _plain, thing.Position + N.Vector3.UnitY * 0.1f, new Vector3(0.05f, 0.05f, 0.02f), (float)simSeconds * 6f, new Vector3(1.8f, 1.5f, 0.5f));
                continue;
            }

            if (thing.Burst != SilverSight.Sim.Weapons.BurstKind.Blast)
            {
                // Act Two's (R40): a canister with a band to tell it by, or a pale ball. No red spark: that
                // is the sign of something that kills.
                bool ball = thing.Burst == SilverSight.Sim.Weapons.BurstKind.Smoke, flash = thing.Burst == SilverSight.Sim.Weapons.BurstKind.Flash;
                Matrix spun = Matrix.CreateRotationX(tumble) * Matrix.CreateRotationY(heading) * Matrix.CreateTranslation(thing.Position.ToXna() + Vector3.Up * 0.04f);
                triangles += Draw(device, world, _plain, (ball ? Matrix.CreateScale(0.11f) : Matrix.CreateScale(0.08f, 0.08f, 0.17f)) * spun, light * (ball ? 1.3f : flash ? 1.1f : 0.4f));
                triangles += Draw(device, world, _plain, (ball ? Matrix.CreateScale(0.115f, 0.02f, 0.115f) : Matrix.CreateScale(0.084f, 0.084f, 0.035f)) * spun,
                    ball ? light * 0.4f : flash ? new Vector3(1.6f, 1.7f, 1.9f) : new Vector3(1.6f, 1.2f, 0.3f));
                continue;
            }

            Matrix body = Matrix.CreateScale(0.1f, 0.12f, 0.1f) * Matrix.CreateRotationX(tumble) * Matrix.CreateRotationY(heading)
                * Matrix.CreateTranslation(thing.Position.ToXna() + Vector3.Up * 0.04f);
            triangles += Draw(device, world, _plain, body, light * 0.45f);

            // The spark: blinks faster as the fuse runs out, so a glance tells you how long you have.
            double blink = 0.12 + Math.Max(0f, thing.Fuse) * 0.12;
            if (simSeconds % blink < blink / 2)
            {
                triangles += Box(device, world, _plain, thing.Position + N.Vector3.UnitY * 0.12f, new Vector3(0.04f), 0f, new Vector3(2.4f, 0.4f, 0.2f));
            }
        }

        world.SetTint(Vector3.One);
        return triangles;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _box.Dispose();
        _pickups.Dispose();
        foreach ((_, Mesh mesh) in _panes)
        {
            mesh.Dispose();
        }

        foreach ((_, _, Mesh? tiled) in _loose)
        {
            tiled?.Dispose();
        }
    }

    /// <inheritdoc cref="PickupView.DrawDropped"/>
    public int DrawDropped(GraphicsDevice device, WorldEffect world, string gunId, N.Vector3 position, float yaw, N.Vector3 light) =>
        _pickups.DrawDropped(device, world, gunId, position, yaw, light);

    // Things to pick up are drawn by PickupView (R35): each as what it is, stood up and well over life
    // size, because lying flat a card was a two-centimetre sliver that could not be found at this
    // resolution (Gavin, play-test of R7).

    /// <summary>How high off the floor the middle of something to pick up floats, in metres. A first guess.</summary>
    public const float PickupLiftMetres = 0.4f;

    /// <summary>How far it rides up and down, in metres, and how fast against its turning.</summary>
    public const float PickupBobMetres = 0.05f;

    /// <inheritdoc cref="PickupBobMetres"/>
    public const float PickupBobRate = 1.3f;

    /// <summary>How thick a laser beam's bright core and its glow are drawn, in metres.</summary>
    public const float LaserCoreMetres = 0.025f;

    /// <inheritdoc cref="LaserCoreMetres"/>
    public const float LaserGlowMetres = 0.09f;

    /// <summary>How bright a loose thing that glows is drawn, in the dark or out of it. A first guess.</summary>
    public const float LooseGlow = 1.6f;

    /// <summary>How many beams a set trap that makes beams shows.</summary>
    public const int TrapBeams = 3;

    // A trap's beams are a pale green, to tell them from an alarm's red: these are yours.
    private static readonly Vector3 TrapBeamCore = new(0.6f, 2.2f, 1.2f);
    private static readonly Vector3 TrapBeamGlow = new(0.05f, 0.4f, 0.2f);

    private static readonly Vector3 LaserCore = new(2.4f, 0.5f, 0.4f);
    private static readonly Vector3 LaserGlow = new(0.5f, 0.04f, 0.03f);

    /// <summary>The colour that stands for a gadget, on its mark and on the gadget itself.</summary>
    public static Vector3 PlantColour(ItemKind kind) => kind switch
    {
        ItemKind.Bug => new Vector3(0.4f, 1.5f, 0.5f),
        ItemKind.Tracker => new Vector3(0.4f, 0.8f, 1.7f),
        ItemKind.Copier => new Vector3(1.6f, 1.5f, 0.5f),
        ItemKind.Charge => new Vector3(1.8f, 0.3f, 0.2f),
        _ => new Vector3(1f),
    };

    /// <summary>A box stretched from one end of a beam to the other.</summary>
    private int Beam(GraphicsDevice device, WorldEffect world, in LaserBeam beam, float thickness, Vector3 tint)
    {
        Vector3 from = beam.From.ToXna(), to = beam.To.ToXna();
        Vector3 along = to - from;
        float length = along.Length();
        if (length < 0.01f)
        {
            return 0;
        }

        along /= length;
        Vector3 up = MathF.Abs(along.Y) > 0.95f ? Vector3.Right : Vector3.Up;
        return Draw(device, world, _plain, Matrix.CreateScale(thickness, thickness, length) * Matrix.CreateWorld((from + to) / 2f, along, up), tint);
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
