using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Art;

namespace SilverSight.Game.Scenes;

/// <summary>
/// A turning crate on a tiled floor in fog, drawn with the world shader, plus the P1 proof triangle.
/// Proves the retro renderer (R1 P3); P4 replaces it with a real room.
/// </summary>
public sealed class StartScene : IDisposable
{
    private const float TurnRadiansPerSecond = 0.8f;
    private const float FieldOfViewDegrees = 60f;
    private static readonly Fog SceneFog = new(new Color(70, 84, 98), Start: 3f, End: 14f);

    private readonly GraphicsDevice _device;
    private readonly WorldEffect _world;
    private readonly Mesh _crate;
    private readonly Mesh _floor;
    private readonly Texture2D _crateTexture;
    private readonly Texture2D _floorTexture;
    private readonly Effect _proofEffect;
    private readonly EffectParameter _proofWorldViewProjection;
    private readonly VertexPositionColor[] _proofTriangle =
    [
        new(new Vector3(-0.5f, 0f, 0f), Color.Red),
        new(new Vector3(0.5f, 0f, 0f), Color.Lime),
        new(new Vector3(0f, 1f, 0f), Color.Blue),
    ];
    private float _angle;

    /// <summary>Creates the scene's GPU resources.</summary>
    /// <param name="device">The graphics device.</param>
    /// <param name="worldEffect">The world shader, loaded from content.</param>
    /// <param name="proofEffect">The custom proof shader (R1 P1), loaded from content.</param>
    public StartScene(GraphicsDevice device, Effect worldEffect, Effect proofEffect)
    {
        _device = device;
        _world = new WorldEffect(worldEffect);
        _proofEffect = proofEffect;
        _proofWorldViewProjection = proofEffect.Parameters["WorldViewProjection"];
        proofEffect.Parameters["Tint"].SetValue(new Vector4(1f, 0.9f, 0.9f, 1f));

        _crateTexture = CodeTexture.Create(device, Textures.Size, Textures.Size, Textures.Crate);
        _floorTexture = CodeTexture.Create(device, Textures.Size, Textures.Size, Textures.FloorTiles);

        // Stand-in light until M2 bakes it: tops bright, sides by direction, so the shape reads.
        _crate = new MeshBuilder()
            .AddBox(new Vector3(-1f), new Vector3(1f), ShadeByFacing, metresPerRepeat: 2f)
            .Upload(device);
        _floor = new MeshBuilder()
            .AddQuadFacing(
                new Vector3(-20f, -1f, -20f), new Vector3(-20f, -1f, 20f),
                new Vector3(20f, -1f, 20f), new Vector3(20f, -1f, -20f),
                new Color(200, 200, 200), Vector3.UnitY, metresPerRepeat: 2f)
            .Upload(device);
    }

    /// <summary>Triangles drawn per redraw, for the debug overlay.</summary>
    public int TriangleCount => _crate.TriangleCount + _floor.TriangleCount + 1;

    /// <summary>Advances the scene by one fixed step.</summary>
    /// <param name="deltaSeconds">Length of the step.</param>
    public void Update(float deltaSeconds) => _angle += TurnRadiansPerSecond * deltaSeconds;

    /// <summary>Draws the scene into the low-res target.</summary>
    /// <param name="target">The low-res target.</param>
    /// <param name="view">The camera's view matrix.</param>
    /// <param name="look">Picture switches.</param>
    public void Draw(RetroTarget target, Matrix view, WorldLook look)
    {
        target.Begin(SceneFog.Colour);

        Matrix projection = Matrix.CreatePerspectiveFieldOfView(
            MathHelper.ToRadians(FieldOfViewDegrees), target.Aspect, 0.1f, 100f);
        _world.SetCamera(view, projection);
        _world.SetFog(SceneFog);
        _world.SetLook(look);

        _world.SetTexture(_floorTexture);
        _world.SetWorld(Matrix.Identity);
        _world.Draw(_device, _floor);

        _world.SetTexture(_crateTexture);
        _world.SetWorld(Matrix.CreateRotationY(_angle));
        _world.Draw(_device, _crate);

        // The proof triangle stands to the crate's left, drawn with the custom shader.
        Matrix triangleWorld = Matrix.CreateTranslation(-2.2f, -0.5f, 0f);
        _proofWorldViewProjection.SetValue(triangleWorld * view * projection);
        foreach (EffectPass pass in _proofEffect.CurrentTechnique.Passes)
        {
            pass.Apply();
            _device.DrawUserPrimitives(PrimitiveType.TriangleList, _proofTriangle, 0, 1);
        }

        target.End();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _crate.Dispose();
        _floor.Dispose();
        _crateTexture.Dispose();
        _floorTexture.Dispose();
    }

    private static Color ShadeByFacing(Vector3 outward)
    {
        float light = 0.6f + 0.3f * outward.Y + 0.1f * outward.X + 0.05f * outward.Z;
        return new Color(new Vector3(light));
    }
}
