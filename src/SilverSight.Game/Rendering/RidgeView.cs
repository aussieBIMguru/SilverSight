using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SilverSight.Engine.Rendering;

namespace SilverSight.Game.Rendering;

/// <summary>
/// Mountains all round the horizon (SkyDef.Ridge; FACTORY, R67): two ranges, the further one higher, paler and smoother. They go with the eye as the
/// sky does, so that nobody ever comes any nearer to them, and everything else is drawn over them. Every number is a first guess until seen.
/// </summary>
public sealed class RidgeView : IDisposable
{
    /// <summary>One range: how far down the sky it stands, how high its peaks may be and how low its passes, in degrees, how jagged it is, and its colours at the foot and the top.</summary>
    private readonly record struct Range(float Radius, float Low, float High, int Seed, Vector3 Foot, Vector3 Top);

    private static readonly Range[] Ranges =
    [
        new(146f, 3.4f, 10.5f, 3, new Vector3(0.92f, 0.9f, 0.9f), new Vector3(0.72f, 0.72f, 0.8f)),
        new(143f, 1f, 5.4f, 11, new Vector3(0.9f, 0.83f, 0.74f), new Vector3(0.66f, 0.55f, 0.48f)),
    ];

    private const int Columns = 180;

    /// <summary>How many times the texture goes round, and how far below the horizon a range begins, in degrees: the ground is drawn over that.</summary>
    private const float Repeats = 14f, BelowDegrees = -2f;

    private readonly Mesh _mesh;
    private readonly Texture2D _rock;

    /// <summary>Raises the mountains.</summary>
    public RidgeView(GraphicsDevice device, Texture2D rock)
    {
        _rock = rock;
        MeshBuilder builder = new();
        foreach (Range range in Ranges)
        {
            for (int column = 0; column < Columns; column++)
            {
                float left = HeightAt(range, column), right = HeightAt(range, (column + 1) % Columns);
                Vector3 a = At(range, column, BelowDegrees), b = At(range, column + 1, BelowDegrees), c = At(range, column + 1, right), d = At(range, column, left);
                float u0 = column * Repeats / Columns, u1 = (column + 1) * Repeats / Columns;

                // Lit from the east side of the sky: a slope that falls away from it is darker.
                float light = right < left ? 1f : 0.84f;
                Color foot = new(range.Foot), top = new(range.Top * light);
                Vector2 uvA = new(u0, 1f), uvB = new(u1, 1f), uvC = new(u1, 1f - (right - BelowDegrees) / 9f), uvD = new(u0, 1f - (left - BelowDegrees) / 9f);
                SkyView.AddInward(builder, a, b, c, uvA, uvB, uvC, foot, foot, top);
                SkyView.AddInward(builder, a, c, d, uvA, uvC, uvD, foot, top, top);
            }
        }

        _mesh = builder.Upload(device);
    }

    /// <summary>Triangles drawn by <see cref="Draw"/>.</summary>
    public int TriangleCount => _mesh.TriangleCount;

    /// <summary>Draws it, with the world shader set as the sky's dome was: round the eye, with nothing written to depth.</summary>
    public void Draw(GraphicsDevice device, WorldEffect world)
    {
        world.SetTexture(_rock);
        world.Draw(device, _mesh);
    }

    /// <inheritdoc />
    public void Dispose() => _mesh.Dispose();

    /// <summary>How high a range stands at a column, in degrees: broad shoulders, peaks on them, and broken rock on those. It closes on itself.</summary>
    private static float HeightAt(in Range range, int column)
    {
        float around = MathHelper.TwoPi * column / Columns;
        float broad = 0.5f + 0.5f * MathF.Sin(around * 3f + range.Seed), peaks = MathF.Abs(MathF.Sin(around * 8f + range.Seed * 1.7f)), rough = MathF.Abs(MathF.Sin(around * 23f + range.Seed * 0.6f)), broken = 0.5f + 0.5f * MathF.Sin(around * 61f + range.Seed);
        float share = 0.38f * broad + 0.36f * (1f - peaks) + 0.18f * (1f - rough) + 0.08f * broken;
        return MathHelper.Lerp(range.Low, range.High, share);
    }

    private static Vector3 At(in Range range, int column, float upDegrees)
    {
        float around = MathHelper.TwoPi * column / Columns, up = MathHelper.ToRadians(upDegrees);
        return new Vector3(MathF.Cos(around) * MathF.Cos(up), MathF.Sin(up), MathF.Sin(around) * MathF.Cos(up)) * range.Radius;
    }
}
