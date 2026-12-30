using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;

namespace SilverSight.Game.Rendering;

/// <summary>A thing on the move being put together out of flat pieces, one mesh to a texture: a helicopter, a speedboat.</summary>
internal sealed class VehicleModel
{
    /// <summary>What has been built so far, by texture.</summary>
    public Dictionary<string, MeshBuilder> Builders { get; } = [];

    /// <summary>The mesh in one texture, begun if there isn't one yet.</summary>
    public MeshBuilder In(string texture)
    {
        if (!Builders.TryGetValue(texture, out MeshBuilder? builder))
        {
            Builders[texture] = builder = new MeshBuilder();
        }

        return builder;
    }

    /// <summary>A box that stands square to the model.</summary>
    public void Box(string texture, float x0, float y0, float z0, float x1, float y1, float z1) => In(texture).AddBox(new Vector3(x0, y0, z0), new Vector3(x1, y1, z1), Color.White, 1.2f);

    /// <summary>A flat piece seen from both sides, given as four corners in order.</summary>
    public void Sheet(string texture, Vector3 a, Vector3 b, Vector3 c, Vector3 d) =>
        In(texture).AddQuad(a, b, c, d, Color.White, 1.6f).AddQuad(d, c, b, a, Color.White, 1.6f);

    /// <summary>
    /// A flat piece of any four corners, in order, seen from both sides. <see cref="Sheet"/> takes its last corner from the other three, which
    /// leaves a slit beside a piece that is narrower at one end than the other.
    /// </summary>
    public void Skin(string texture, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float metres = 1f)
    {
        Vector3 u = Vector3.Normalize(d - a), v = Vector3.Normalize(b - a);
        Vector2 Uv(Vector3 p) => new(Vector3.Dot(p - a, u) / metres, Vector3.Dot(p - a, v) / metres);
        In(texture).AddTriangle(a, b, c, Uv(a), Uv(b), Uv(c), Color.White).AddTriangle(a, c, d, Uv(a), Uv(c), Uv(d), Color.White)
            .AddTriangle(c, b, a, Uv(c), Uv(b), Uv(a), Color.White).AddTriangle(d, c, a, Uv(d), Uv(c), Uv(a), Color.White);
    }

    /// <summary>
    /// One plate of a hull: any four corners, in order, seen only from the side that <paramref name="outward"/> points to. A mesh's own quads
    /// take their third corner from the other three, so a hull that narrows to its bow came out as a heap of skewed slats.
    /// </summary>
    public void Plate(string texture, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, float metres = 1.4f)
    {
        if (Vector3.Dot(Vector3.Cross(b - a, c - a) + Vector3.Cross(c - a, d - a), outward) < 0f)
        {
            (a, b, c, d) = (d, c, b, a);
        }

        Vector3 u = Vector3.Normalize(d - a), v = Vector3.Normalize(b - a);
        Vector2 Uv(Vector3 p) => new(Vector3.Dot(p - a, u) / metres, Vector3.Dot(p - a, v) / metres);
        In(texture).AddTriangle(a, b, c, Uv(a), Uv(b), Uv(c), Color.White).AddTriangle(a, c, d, Uv(a), Uv(c), Uv(d), Color.White);
    }

    /// <summary>A wing: a thin wedge from its root to its tip, thick in the middle and sharp at both edges.</summary>
    public void Wing(string texture, Vector3 rootFront, Vector3 rootBack, Vector3 tipFront, Vector3 tipBack, Vector3 up, float thick)
    {
        Vector3 root = (rootFront + rootBack) / 2f, tip = (tipFront + tipBack) / 2f;
        foreach (float side in (float[])[1f, -1f])
        {
            Vector3 lift = up * (side * thick / 2f), high = root + lift, far = tip + lift * 0.4f;
            In(texture).AddQuadFacing(rootFront, high, far, tipFront, Color.White, up * side, 1.6f).AddQuadFacing(high, rootBack, tipBack, far, Color.White, up * side, 1.6f);
        }
    }
}
