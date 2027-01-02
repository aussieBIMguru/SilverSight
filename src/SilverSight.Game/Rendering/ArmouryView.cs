using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Art;
using SilverSight.Sim;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Rendering;

/// <summary>
/// What Act Two's armoury leaves in the world (R40): trip bombs on walls and the beam of each, the beam one
/// would have if it were laid now, and the ropes men have come in by. Read from the sim before every redraw.
/// </summary>
public sealed class ArmouryView : IDisposable
{
    /// <summary>How thick a trip bomb's beam is drawn, and its glow, in metres: thinner than an alarm's, to be found by looking.</summary>
    public const float BeamCoreMetres = 0.014f, BeamGlowMetres = 0.05f;

    /// <summary>How thick a rope is drawn, in metres: over life size, so it shows at this resolution.</summary>
    public const float RopeMetres = 0.045f;

    /// <summary>How far below a man's boots his rope goes on, in metres.</summary>
    private const float RopeBelowMetres = 3f;

    /// <summary>How thick the arm is that a rope hangs from, in metres.</summary>
    private const float ArmMetres = 0.09f;

    /// <summary>How often the lamp of one that is not yet live blinks, in seconds.</summary>
    private const double ArmBlinkSeconds = 0.25;

    private static readonly Vector3 LiveCore = new(1.5f, 0.35f, 0.2f), LiveGlow = new(0.22f, 0.03f, 0.02f);
    private static readonly Vector3 PlannedCore = new(0.35f, 0.9f, 1.1f);
    private static readonly Vector3 LampLive = new(2.4f, 0.3f, 0.2f), LampArming = new(2f, 1.5f, 0.3f), RopeTint = new(0.5f, 0.42f, 0.3f), ArmTint = new(0.7f, 0.7f, 0.75f);

    private readonly Mesh _box;
    private readonly Texture2D _steel, _dark, _rope;
    private readonly List<TripBombState> _bombs = new(8);
    private readonly List<BreachRope> _ropes = new(8);
    private readonly List<DropRope> _drops = new(8);
    private TripBombState? _planned;

    /// <summary>Builds its one box.</summary>
    public ArmouryView(GraphicsDevice device, TextureSet textures)
    {
        _box = new MeshBuilder().AddBox(new Vector3(-0.5f), new Vector3(0.5f), Color.White, 1f).Upload(device);
        _steel = textures.Get("gun_steel");
        _dark = textures.Get("gun_black");
        _rope = textures.Get("gun_tan");
    }

    /// <summary>Takes from the sim what there is to draw. Called before every redraw.</summary>
    /// <param name="sim">The sim, read only.</param>
    /// <param name="planning">Whether to show where a bomb in hand would go: in the player's own view only.</param>
    public void Read(GameSim sim, bool planning)
    {
        _bombs.Clear();
        for (int i = 0; i < sim.TripBombs.Count; i++)
        {
            _bombs.Add(sim.TripBombs[i]);
        }

        _ropes.Clear();
        for (int i = 0; i < sim.Ropes.Count; i++)
        {
            _ropes.Add(sim.Ropes[i]);
        }

        _drops.Clear();
        for (int i = 0; i < sim.DropRopes.Count; i++)
        {
            _drops.Add(sim.DropRopes[i]);
        }

        _planned = planning && sim.TripPreview(out TripBombState place) ? place : null;
        _overloader = sim.Overloader;
    }

    private OverloaderState? _overloader;

    /// <summary>The Overloader on its wall (HOTEL): a box with two prongs and a lamp, amber while it waits and out once it has gone off.</summary>
    private int DrawOverloader(GraphicsDevice device, WorldEffect world, Level level, LevelState state, in OverloaderState box, double simSeconds)
    {
        Vector3 light = LightSampler.At(level, state, box.Position, N.Vector3.Zero, box.Room).ToXna() + new Vector3(0.14f);
        Matrix placed = Matrix.CreateWorld(box.Position.ToXna(), -box.Normal.ToXna(), Vector3.Up);
        int triangles = Draw(device, world, _dark, Matrix.CreateScale(0.17f, 0.24f, 0.07f) * placed, light)
            + Draw(device, world, _steel, Matrix.CreateScale(0.13f, 0.1f, 0.02f) * Matrix.CreateTranslation(0f, -0.04f, 0.04f) * placed, light)
            + Draw(device, world, _steel, Matrix.CreateScale(0.02f, 0.1f, 0.02f) * Matrix.CreateTranslation(-0.05f, 0.16f, 0f) * placed, light)
            + Draw(device, world, _steel, Matrix.CreateScale(0.02f, 0.1f, 0.02f) * Matrix.CreateTranslation(0.05f, 0.16f, 0f) * placed, light);
        bool on = !box.Spent && simSeconds % (ArmBlinkSeconds * 4) < ArmBlinkSeconds * 3;
        return triangles + Draw(device, world, _steel, Matrix.CreateScale(0.035f) * Matrix.CreateTranslation(0f, 0.07f, 0.04f) * placed, on ? LampArming : light * 0.3f);
    }

    /// <summary>Draws them. Returns the triangles drawn.</summary>
    public int Draw(GraphicsDevice device, WorldEffect world, Level level, LevelState state, PortalView inView, Func<int, Fog> fogOf, double simSeconds)
    {
        if (_bombs.Count + _ropes.Count + _drops.Count == 0 && _planned is null && _overloader is null)
        {
            return 0;
        }

        int triangles = 0;
        world.SetFacingLight(Vector3.Up, 0f);
        for (int i = 0; i < _ropes.Count; i++)
        {
            Vector3 top = _ropes[i].Top.ToXna();
            float length = top.Y - _ropes[i].Boots.Y + RopeBelowMetres;
            triangles += Draw(device, world, _rope, Matrix.CreateScale(RopeMetres, length, RopeMetres) * Matrix.CreateTranslation(top - Vector3.Up * (length / 2f)), RopeTint);
            if (_ropes[i].FixedAt is N.Vector3 wall)
            {
                // The steel arm on the side of the building that holds it clear of the wall.
                Vector3 along = top - wall.ToXna();
                triangles += Draw(device, world, _dark, Matrix.CreateScale(MathF.Abs(along.X) + ArmMetres, ArmMetres, MathF.Abs(along.Z) + ArmMetres) * Matrix.CreateTranslation(wall.ToXna() + along / 2f), ArmTint);
            }
        }

        // Ropes from overhead: each as long as it has been let down (R46).
        for (int i = 0; i < _drops.Count; i++)
        {
            float length = _drops[i].Top.Y - _drops[i].BottomY;
            triangles += Draw(device, world, _rope, Matrix.CreateScale(RopeMetres, length, RopeMetres) * Matrix.CreateTranslation(_drops[i].Top.ToXna() - Vector3.Up * (length / 2f)), RopeTint);
        }

        for (int i = 0; i < _bombs.Count; i++)
        {
            TripBombState bomb = _bombs[i];
            if (!inView.IsVisible(bomb.Room))
            {
                continue;
            }

            world.SetFog(fogOf(bomb.Room));
            Vector3 light = LightSampler.At(level, state, bomb.Position, N.Vector3.Zero, bomb.Room).ToXna() + new Vector3(0.14f);
            Matrix placed = Matrix.CreateWorld(bomb.Position.ToXna(), -bomb.Normal.ToXna(), Vector3.Up);
            triangles += Draw(device, world, _dark, Matrix.CreateScale(0.2f, 0.14f, 0.03f) * Matrix.CreateTranslation(0f, 0f, -0.035f) * placed, light);
            triangles += Draw(device, world, _steel, Matrix.CreateScale(0.17f, 0.11f, 0.06f) * placed, light);
            triangles += Draw(device, world, _dark, Matrix.CreateScale(0.045f, 0.045f, 0.02f) * Matrix.CreateTranslation(0f, 0f, 0.035f) * placed, light);
            if (bomb.Armed || simSeconds % ArmBlinkSeconds < ArmBlinkSeconds / 2)
            {
                triangles += Draw(device, world, _steel, Matrix.CreateScale(0.022f) * Matrix.CreateTranslation(0.055f, 0.03f, 0.035f) * placed, bomb.Armed ? LampLive : LampArming);
            }
        }

        if (_overloader is OverloaderState box && inView.IsVisible(box.Room))
        {
            world.SetFog(fogOf(box.Room));
            triangles += DrawOverloader(device, world, level, state, box, simSeconds);
        }

        // The beams last: they are light, added to what is behind them.
        BlendState blend = device.BlendState;
        DepthStencilState depth = device.DepthStencilState;
        device.BlendState = BlendState.Additive;
        device.DepthStencilState = DepthStencilState.DepthRead;
        for (int i = 0; i < _bombs.Count; i++)
        {
            if (_bombs[i].Armed && inView.IsVisible(_bombs[i].Room))
            {
                world.SetFog(fogOf(_bombs[i].Room));
                triangles += Beam(device, world, _bombs[i], BeamCoreMetres, LiveCore) + Beam(device, world, _bombs[i], BeamGlowMetres, LiveGlow);
            }
        }

        if (_planned is TripBombState planned)
        {
            world.SetFog(fogOf(planned.Room));
            triangles += Beam(device, world, planned, BeamCoreMetres, PlannedCore);
            triangles += Draw(device, world, _steel, Matrix.CreateScale(0.17f, 0.11f, 0.06f) * Matrix.CreateWorld(planned.Position.ToXna(), -planned.Normal.ToXna(), Vector3.Up), PlannedCore * 0.4f);
        }

        device.BlendState = blend;
        device.DepthStencilState = depth;
        world.SetTint(Vector3.One);
        return triangles;
    }

    /// <inheritdoc />
    public void Dispose() => _box.Dispose();

    private int Beam(GraphicsDevice device, WorldEffect world, in TripBombState bomb, float thick, Vector3 tint)
    {
        Vector3 from = bomb.Position.ToXna(), to = bomb.End.ToXna(), along = to - from;
        float length = along.Length();
        return length < 0.01f
            ? 0
            : Draw(device, world, _steel, Matrix.CreateScale(thick, thick, length) * Matrix.CreateWorld((from + to) / 2f, along / length, Vector3.Up), tint);
    }

    private int Draw(GraphicsDevice device, WorldEffect world, Texture2D texture, Matrix placed, Vector3 tint)
    {
        world.SetWorld(placed);
        world.SetTexture(texture);
        world.SetTint(tint);
        world.Draw(device, _box);
        return _box.TriangleCount;
    }
}
