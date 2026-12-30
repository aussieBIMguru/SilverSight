using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SilverSight.Engine.Rendering;

namespace SilverSight.Game.Rendering;

/// <summary>
/// The aurora (SkyDef.Aurora; SURFACE, R56): curtains of light hung on the inside of the sky's dome, brightest along their lower hem and
/// gone by their tops, with rays standing up in them. Light added to the sky, so it never darkens anything. It is drawn after the sky and
/// before all else. Every number is a first guess until seen.
/// </summary>
public sealed class AuroraView : IDisposable
{
    /// <summary>One curtain: where along the horizon it runs, in degrees round from the east by way of the south, how high its hem and its top are, and how it hangs.</summary>
    /// <param name="From">Where it begins.</param>
    /// <param name="To">Where it ends.</param>
    /// <param name="Hem">Degrees above the horizon its hem is.</param>
    /// <param name="Tall">Degrees from its hem to its top.</param>
    /// <param name="Folds">How many folds it has.</param>
    /// <param name="Strength">How bright it is against the others.</param>
    private readonly record struct Curtain(float From, float To, float Hem, float Tall, float Folds, float Strength);

    // North is 270. The first hangs over the bunker, the second behind it and higher, and the last is a scrap low in the south.
    private static readonly Curtain[] Curtains = [new(196f, 318f, 17f, 25f, 3.5f, 1f), new(236f, 352f, 33f, 30f, 2.5f, 0.6f), new(52f, 128f, 21f, 22f, 2f, 0.55f)];

    private const int Columns = 72;
    private const float Radius = 140f, FoldDegrees = 3.4f;

    /// <summary>How much of a curtain's height its bright hem takes, and how far a curtain wanders to and fro, in degrees.</summary>
    private const float HemShare = 0.16f, WanderDegrees = 3f;

    private readonly Mesh[] _meshes = new Mesh[Curtains.Length];
    private readonly Texture2D _white;

    /// <summary>Hangs the curtains.</summary>
    /// <param name="device">The graphics device.</param>
    /// <param name="colour">Their colour at its brightest.</param>
    public AuroraView(GraphicsDevice device, Vector3 colour)
    {
        _white = new Texture2D(device, 1, 1);
        _white.SetData([Color.White]);

        // The tops go over to violet, as the real ones do.
        Vector3 high = new(colour.Y * 0.42f, colour.Y * 0.16f, colour.Y * 0.6f);
        for (int c = 0; c < Curtains.Length; c++)
        {
            MeshBuilder builder = new();
            for (int column = 0; column < Columns; column++)
            {
                AddColumn(builder, Curtains[c], column, colour, high);
            }

            _meshes[c] = builder.Upload(device);
            TriangleCount += _meshes[c].TriangleCount;
        }
    }

    /// <summary>Triangles drawn by <see cref="Draw"/>.</summary>
    public int TriangleCount { get; }

    /// <summary>Draws it round the eye, with nothing written to depth. Leaves the world matrix and the tint as they were at the start: none.</summary>
    /// <param name="device">The graphics device.</param>
    /// <param name="world">The world shader, with its fog off.</param>
    /// <param name="eye">Where the camera is.</param>
    /// <param name="seconds">The level's clock: they wander, and swell and fade, by it.</param>
    public void Draw(GraphicsDevice device, WorldEffect world, Vector3 eye, double seconds)
    {
        BlendState blend = device.BlendState;
        device.BlendState = BlendState.Additive;
        world.SetTexture(_white);
        for (int c = 0; c < _meshes.Length; c++)
        {
            float slow = (float)(seconds * 0.05 % MathHelper.TwoPi), glow = Curtains[c].Strength * (0.78f + 0.22f * MathF.Sin(slow * 3f + c * 2.1f));
            world.SetWorld(Matrix.CreateRotationY(MathHelper.ToRadians(WanderDegrees) * MathF.Sin(slow + c * 1.3f)) * Matrix.CreateTranslation(eye));
            world.SetTint(new Vector3(glow));
            world.Draw(device, _meshes[c]);
        }

        device.BlendState = blend;
        world.SetTint(Vector3.One);
        world.SetWorld(Matrix.Identity);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (Mesh mesh in _meshes)
        {
            mesh.Dispose();
        }

        _white.Dispose();
    }

    private static void AddColumn(MeshBuilder builder, in Curtain curtain, int column, Vector3 colour, Vector3 high)
    {
        (float Around, float Hem, float Light) left = At(curtain, column), right = At(curtain, column + 1);
        float hemTall = curtain.Tall * HemShare;

        // Dark below the hem to its full light in a few degrees, down to half by the middle, and to nothing at the top.
        ReadOnlySpan<(float Up, float Light, float Violet)> rows = [(-1.5f, 0f, 0f), (hemTall * 0.5f, 1f, 0f), (hemTall * 2f, 0.55f, 0.15f), (curtain.Tall * 0.6f, 0.24f, 0.7f), (curtain.Tall, 0f, 1f)];
        for (int row = 0; row + 1 < rows.Length; row++)
        {
            Vector3 a = OnDome(left.Around, left.Hem + rows[row].Up), b = OnDome(right.Around, right.Hem + rows[row].Up);
            Vector3 c = OnDome(right.Around, right.Hem + rows[row + 1].Up), d = OnDome(left.Around, left.Hem + rows[row + 1].Up);
            Color low = Lit(rows[row], left.Light), lowRight = Lit(rows[row], right.Light), topRight = Lit(rows[row + 1], right.Light), top = Lit(rows[row + 1], left.Light);
            SkyView.AddInward(builder, a, b, c, Vector2.Zero, Vector2.Zero, Vector2.Zero, low, lowRight, topRight);
            SkyView.AddInward(builder, a, c, d, Vector2.Zero, Vector2.Zero, Vector2.Zero, low, topRight, top);
        }

        Color Lit((float Up, float Light, float Violet) row, float light) => new(Vector3.Lerp(colour, high, row.Violet) * (row.Light * light));
    }

    /// <summary>One edge of a column: where round the sky it is, how high its hem hangs there, and how bright the ray in it is.</summary>
    private static (float Around, float Hem, float Light) At(in Curtain curtain, int column)
    {
        float along = column / (float)Columns, fold = along * curtain.Folds * MathHelper.TwoPi;

        // It doubles back on itself a little at each fold, which is what makes a curtain of a band.
        float whole = curtain.To - curtain.From, around = MathHelper.Lerp(curtain.From, curtain.To, along) + FoldDegrees * MathF.Sin(fold * 2f + 0.4f);

        // Where it turns, three layers of it lie over each other and nearly edge on: without this they were hard bright bars down the sky.
        float turning = MathF.Abs(1f + FoldDegrees * 2f * curtain.Folds * MathHelper.TwoPi / whole * MathF.Cos(fold * 2f + 0.4f));
        float thin = MathHelper.Lerp(0.2f, 1f, MathF.Min(1f, turning));
        float hem = curtain.Hem + 4f * MathF.Sin(fold + 1f) + 1.6f * MathF.Sin(fold * 2.7f);
        float ray = 0.62f + 0.26f * MathF.Sin(column * 1.9f) + 0.12f * MathF.Sin(column * 4.3f + 1f);
        float ends = MathF.Min(1f, MathF.Min(along, 1f - along) * 6f);
        return (around, hem, ray * ends * thin);
    }

    private static Vector3 OnDome(float aroundDegrees, float upDegrees)
    {
        float around = MathHelper.ToRadians(aroundDegrees), up = MathHelper.ToRadians(upDegrees);
        return new Vector3(MathF.Cos(around) * MathF.Cos(up), MathF.Sin(up), MathF.Sin(around) * MathF.Cos(up)) * Radius;
    }
}
