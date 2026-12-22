using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SilverSight.Engine.Rendering;

namespace SilverSight.Game.Scenes;

/// <summary>
/// A turning crate in fog. It only proves that the window, device and matrices work; R1 replaces it with a real room.
/// </summary>
public sealed class StartScene : IDisposable
{
    private const float TurnRadiansPerSecond = 0.8f;
    private static readonly Color FogColour = new(70, 84, 98);

    private readonly GraphicsDevice _device;
    private readonly BasicEffect _effect;
    private readonly VertexPositionColor[] _crate = BuildCrate();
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
    /// <param name="proofEffect">The custom proof shader (R1 P1), loaded from content.</param>
    public StartScene(GraphicsDevice device, Effect proofEffect)
    {
        _device = device;
        _proofEffect = proofEffect;
        _proofWorldViewProjection = proofEffect.Parameters["WorldViewProjection"];
        // A slight warm tint, so a broken Tint parameter (black, or ignored) would show.
        proofEffect.Parameters["Tint"].SetValue(new Vector4(1f, 0.9f, 0.9f, 1f));
        _effect = new BasicEffect(device)
        {
            VertexColorEnabled = true,
            FogEnabled = true,
            FogColor = FogColour.ToVector3(),
            FogStart = 3f,
            FogEnd = 9f,
        };
    }

    /// <summary>Advances the scene by one fixed step.</summary>
    /// <param name="deltaSeconds">Length of the step.</param>
    public void Update(float deltaSeconds) => _angle += TurnRadiansPerSecond * deltaSeconds;

    /// <summary>Draws the scene into the low-res target.</summary>
    /// <param name="target">The low-res target.</param>
    /// <param name="view">The camera's view matrix.</param>
    public void Draw(RetroTarget target, Matrix view)
    {
        target.Begin(FogColour);

        _effect.World = Matrix.CreateRotationY(_angle);
        _effect.View = view;
        _effect.Projection = Matrix.CreatePerspectiveFieldOfView(MathHelper.ToRadians(60f), target.Aspect, 0.1f, 50f);

        foreach (EffectPass pass in _effect.CurrentTechnique.Passes)
        {
            pass.Apply();
            _device.DrawUserPrimitives(PrimitiveType.TriangleList, _crate, 0, _crate.Length / 3);
        }

        // The proof triangle stands to the crate's left, drawn with the custom shader.
        Matrix world = Matrix.CreateTranslation(-2.2f, -0.5f, 0f);
        _proofWorldViewProjection.SetValue(world * _effect.View * _effect.Projection);
        foreach (EffectPass pass in _proofEffect.CurrentTechnique.Passes)
        {
            pass.Apply();
            _device.DrawUserPrimitives(PrimitiveType.TriangleList, _proofTriangle, 0, 1);
        }

        target.End();
    }

    /// <inheritdoc />
    public void Dispose() => _effect.Dispose();

    /// <summary>A two-metre cube with counter-clockwise faces, each side a different shade so its facing is obvious.</summary>
    private static VertexPositionColor[] BuildCrate()
    {
        var vertices = new List<VertexPositionColor>();

        void AddFace(Vector3 normal, Vector3 up, Color colour)
        {
            Vector3 right = Vector3.Cross(up, normal);
            Vector3 bottomLeft = normal - right - up;
            Vector3 bottomRight = normal + right - up;
            Vector3 topRight = normal + right + up;
            Vector3 topLeft = normal - right + up;

            foreach (Vector3 corner in (Vector3[])[bottomLeft, bottomRight, topRight, bottomLeft, topRight, topLeft])
            {
                vertices.Add(new VertexPositionColor(corner, colour));
            }
        }

        AddFace(Vector3.UnitY, -Vector3.UnitZ, new Color(214, 176, 106));
        AddFace(-Vector3.UnitY, Vector3.UnitZ, new Color(60, 46, 28));
        AddFace(Vector3.UnitZ, Vector3.UnitY, new Color(172, 134, 74));
        AddFace(-Vector3.UnitZ, Vector3.UnitY, new Color(112, 86, 48));
        AddFace(Vector3.UnitX, Vector3.UnitY, new Color(142, 110, 60));
        AddFace(-Vector3.UnitX, Vector3.UnitY, new Color(128, 98, 54));
        return [.. vertices];
    }
}
