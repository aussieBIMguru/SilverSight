using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Art;
using SilverSight.Sim;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Rendering;

/// <summary>
/// Draws the level's jet (<see cref="JetDef"/>) where the sim has it, from outside and from the pilot's seat. One design, and our own: a
/// flat black dart for two who sit side by side, all facets, with its engines buried in its back and two fins that lean in.
/// </summary>
public sealed partial class JetView : IDisposable
{
    /// <summary>How far the canopy is raised while nobody is in it, in radians, and how long after they are in it takes to come down, in seconds. First guesses.</summary>
    private const float CanopyUp = 0.75f, CanopySeconds = 1.3f;

    /// <summary>How far the stick leans at its most, in radians, how far the throttles slide, in metres, and how quickly they follow the hand, a redraw. First guesses.</summary>
    private const float StickLeans = 0.22f, ThrottleSlides = 0.17f, ThrottleFollows = 0.15f;

    private static readonly Vector3 TowardsMoon = Vector3.Normalize(new Vector3(0.5f, 0.8f, 0.3f));
    private static readonly Vector3 Night = new(0.6f, 0.64f, 0.72f), Inside = new(0.75f, 0.82f, 0.85f);

    private readonly record struct Part(Texture2D Texture, Mesh Mesh, bool Glow);

    private readonly Part[] _hull, _canopy, _lining, _cockpit, _flame, _stick, _stickHand, _throttles, _throttleHand, _passenger;
    private readonly bool _any;

    /// <summary>The room it stands in, which may have a roof: it is seen wherever that is, as well as wherever there is sky.</summary>
    private readonly int _room;
    private Matrix _turn = Matrix.Identity;
    private Vector3 _foot;
    private Vector2 _stickAt;
    private float _canopyUp, _throttle, _throttleAt;
    private bool _aboard, _seated, _moving, _wrecked;

    /// <summary>Builds the one model. A level with no jet draws nothing.</summary>
    public JetView(GraphicsDevice device, Level level, TextureSet textures)
    {
        _any = level.Def.Mission?.Jet is not null;
        _room = level.Def.Props.FirstOrDefault(prop => prop.Id == level.Def.Mission?.Jet?.Hull) is PropDef hull ? level.RoomIndex(hull.Room) : -1;
        Part[] Made(Func<VehicleModel> model) => !_any ? [] : [.. model().Builders.Select(pair => new Part(textures.Get(pair.Key), pair.Value.Upload(device), pair.Key.EndsWith(RoomMeshBuilder.GlowSuffix, StringComparison.OrdinalIgnoreCase)))];
        _hull = Made(Hull);
        _canopy = Made(Canopy);
        _lining = Made(Lining);
        _cockpit = Made(Cockpit);
        _flame = Made(Flame);
        _stick = Made(Stick);
        _stickHand = Made(StickHand);
        _throttles = Made(Throttles);
        _throttleHand = Made(ThrottleHand);

        // Whoever fought at the player's side comes too. Where there is nobody, the other seat is empty.
        _passenger = level.Def.Mission?.Partner is null ? [] : Made(Passenger);
    }

    /// <summary>How far the eye is drawn from where the last step left it, for whoever is in it; see <see cref="GearView.WithTheEye"/>.</summary>
    public N.Vector3 WithTheEye { get; set; }

    /// <summary>How far up the canopy is, 0 to 1. Pure.</summary>
    public static float CanopyOf(JetStage stage, float seconds) => stage switch
    {
        JetStage.Parked or JetStage.Mounting => 1f,
        JetStage.Seated => 1f - Math.Clamp(seconds / CanopySeconds, 0f, 1f),

        // Started at once, it has not quite shut.
        _ => 0f,
    };

    /// <summary>Takes from the sim where it is. Called before every redraw.</summary>
    public void Read(GameSim sim)
    {
        if (!_any)
        {
            return;
        }

        _turn = Matrix.CreateFromYawPitchRoll(sim.JetYaw, sim.JetPitch, sim.JetRoll);
        _foot = sim.JetFoot.ToXna();
        _aboard = sim.InJet;
        _seated = sim.JetStage is not (JetStage.Parked or JetStage.Mounting);
        _moving = sim.JetStage is JetStage.Rolling or JetStage.Airborne or JetStage.Over or JetStage.Falling;
        _wrecked = sim.JetStage == JetStage.Ditched;
        _throttle = sim.JetThrottle;
        _throttleAt += (_throttle - _throttleAt) * ThrottleFollows;
        _stickAt = new Vector2(sim.JetStick.X, sim.JetStick.Y);
        _canopyUp += (CanopyOf(sim.JetStage, sim.JetSeconds) * CanopyUp - _canopyUp) * (sim.JetStage == JetStage.Parked ? 1f : 0.12f);
    }

    /// <summary>Draws it. Returns the triangles drawn.</summary>
    public int Draw(GraphicsDevice device, WorldEffect world, PortalView inView, Fog fog)
    {
        if (!_any || _wrecked || !(_aboard || inView.SeesSky || inView.IsVisible(_room)))
        {
            return 0;
        }

        Matrix placed = _turn * Matrix.CreateTranslation(_aboard ? _foot + WithTheEye.ToXna() : _foot);
        world.SetFog(fog);
        world.SetFacingLight(TowardsMoon, 0.5f);
        int triangles = Draw(device, world, _hull, placed, Night);

        // The canopy turns about its back edge.
        Vector3 hinge = new(0f, SillY, GlassBack);
        Matrix lid = Matrix.CreateTranslation(-hinge) * Matrix.CreateRotationX(_canopyUp) * Matrix.CreateTranslation(hinge) * placed;
        triangles += Draw(device, world, _canopy, lid, Night);
        if (!_seated)
        {
            // From the seat it is clear: what lines it is for whoever sees it raised.
            triangles += Draw(device, world, _lining, lid, Night);
        }

        triangles += Draw(device, world, _cockpit, placed, Inside);
        if (_aboard)
        {
            triangles += Draw(device, world, _passenger, placed, Inside);
        }

        Matrix stick = Matrix.CreateTranslation(-StickFoot) * Matrix.CreateRotationX(_stickAt.Y * StickLeans) * Matrix.CreateRotationZ(-_stickAt.X * StickLeans) * Matrix.CreateTranslation(StickFoot) * placed;
        Matrix throttles = Matrix.CreateTranslation(0f, 0f, -_throttleAt * ThrottleSlides) * placed;
        triangles += Draw(device, world, _stick, stick, Inside) + Draw(device, world, _throttles, throttles, Inside);
        if (_seated)
        {
            triangles += Draw(device, world, _stickHand, stick, Inside) + Draw(device, world, _throttleHand, throttles, Inside);
        }

        world.SetFacingLight(Vector3.Up, 0f);
        if (_moving && _throttle > 0f)
        {
            triangles += Draw(device, world, _flame, placed, Vector3.One);
        }

        world.SetTint(Vector3.One);
        world.SetWorld(Matrix.Identity);
        return triangles;
    }

    private static int Draw(GraphicsDevice device, WorldEffect world, Part[] parts, Matrix placed, Vector3 tint)
    {
        int triangles = 0;
        world.SetWorld(placed);
        foreach (Part part in parts)
        {
            world.SetTexture(part.Texture);
            world.SetTint(part.Glow ? Vector3.One : tint);
            world.Draw(device, part.Mesh);
            triangles += part.Mesh.TriangleCount;
        }

        return triangles;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (Part part in (Part[])[.. _hull, .. _canopy, .. _lining, .. _cockpit, .. _flame, .. _stick, .. _stickHand, .. _throttles, .. _throttleHand, .. _passenger])
        {
            part.Mesh.Dispose();
        }
    }
}
