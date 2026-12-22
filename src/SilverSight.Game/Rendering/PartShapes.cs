using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;
using SilverSight.Sim.Bodies;

namespace SilverSight.Game.Rendering;

/// <summary>
/// Turns a bone's block into the shape that is drawn: tapered from one end to the other, with its corners cut
/// off where the bone asks, so limbs narrow to their joints and a head narrows to its jaw. The shape always
/// stays inside the bone's block, which is what hit zones will use.
/// </summary>
public static class PartShapes
{
    /// <summary>How much of each half-width is cut from a rounded part's corners.</summary>
    public const float CornerCut = 0.38f;

    /// <summary>Side faces turned at least this far towards the front (−Z) take the front texture.</summary>
    private const float FrontFacing = -0.35f;

    /// <summary>
    /// Adds a bone's shape. Faces towards the front go to <paramref name="front"/>, with the texture laid
    /// flat across the whole front so a face or a uniform wraps round the cut corners; everything else goes
    /// to <paramref name="rest"/>, with the texture wrapped round the part.
    /// </summary>
    public static void Add(Bone bone, MeshBuilder front, MeshBuilder rest)
    {
        Vector3 min = bone.BoxMin.ToXna(), max = bone.BoxMax.ToXna();
        Vector2[] top = Ring(min, max, bone.TopScale, bone.Rounded);
        Vector2[] bottom = Ring(min, max, bone.BottomScale, bone.Rounded);
        Vector3 centre = (min + max) / 2f;
        float width = max.X - min.X, height = max.Y - min.Y;
        int sides = top.Length;

        Vector2 FrontUv(Vector3 p) => new((max.X - p.X) / width, (max.Y - p.Y) / height);

        for (int i = 0; i < sides; i++)
        {
            int next = (i + 1) % sides;
            Vector3 topA = new(top[i].X, max.Y, top[i].Y), topB = new(top[next].X, max.Y, top[next].Y);
            Vector3 bottomA = new(bottom[i].X, min.Y, bottom[i].Y), bottomB = new(bottom[next].X, min.Y, bottom[next].Y);
            Vector3 outward = (topA + topB + bottomA + bottomB) / 4f - centre;
            outward.Y = 0f;
            outward.Normalize();

            if (outward.Z < FrontFacing)
            {
                AddQuad(front, topA, bottomA, bottomB, topB, FrontUv(topA), FrontUv(bottomA), FrontUv(bottomB), FrontUv(topB), outward);
            }
            else
            {
                // Wrapped: twice round the part, so cloth keeps a sensible scale on a thin limb.
                float u0 = 2f * i / sides, u1 = 2f * (i + 1) / sides;
                AddQuad(rest, topA, bottomA, bottomB, topB, new Vector2(u0, 0f), new Vector2(u0, 1f), new Vector2(u1, 1f), new Vector2(u1, 0f), outward);
            }
        }

        // The ends take a sliver of the wrapped texture: its top rows above, its bottom rows below.
        Vector3 topCentre = new(centre.X, max.Y, centre.Z), bottomCentre = new(centre.X, min.Y, centre.Z);
        for (int i = 0; i < sides; i++)
        {
            int next = (i + 1) % sides;
            AddFacing(rest, topCentre, new Vector3(top[i].X, max.Y, top[i].Y), new Vector3(top[next].X, max.Y, top[next].Y),
                new Vector2(0.5f, 0.04f), new Vector2(0.3f, 0.08f), new Vector2(0.7f, 0.08f), Vector3.Up);
            AddFacing(rest, bottomCentre, new Vector3(bottom[i].X, min.Y, bottom[i].Y), new Vector3(bottom[next].X, min.Y, bottom[next].Y),
                new Vector2(0.5f, 0.96f), new Vector2(0.3f, 0.92f), new Vector2(0.7f, 0.92f), Vector3.Down);
        }
    }

    /// <summary>The outline of one end of a part: a rectangle, or an octagon if its corners are cut.</summary>
    private static Vector2[] Ring(Vector3 min, Vector3 max, float scale, bool rounded)
    {
        float cx = (min.X + max.X) / 2f, cz = (min.Z + max.Z) / 2f;
        float hx = (max.X - min.X) / 2f * scale, hz = (max.Z - min.Z) / 2f * scale;
        if (!rounded)
        {
            return [new(cx - hx, cz - hz), new(cx + hx, cz - hz), new(cx + hx, cz + hz), new(cx - hx, cz + hz)];
        }

        float kx = hx * (1f - CornerCut), kz = hz * (1f - CornerCut);
        return
        [
            new(cx - kx, cz - hz), new(cx + kx, cz - hz), new(cx + hx, cz - kz), new(cx + hx, cz + kz),
            new(cx + kx, cz + hz), new(cx - kx, cz + hz), new(cx - hx, cz + kz), new(cx - hx, cz - kz),
        ];
    }

    private static void AddQuad(
        MeshBuilder builder, Vector3 a, Vector3 b, Vector3 c, Vector3 d,
        Vector2 uvA, Vector2 uvB, Vector2 uvC, Vector2 uvD, Vector3 outward)
    {
        AddFacing(builder, a, b, c, uvA, uvB, uvC, outward);
        AddFacing(builder, a, c, d, uvA, uvC, uvD, outward);
    }

    /// <summary>Adds a triangle wound so that it faces <paramref name="outward"/>.</summary>
    private static void AddFacing(
        MeshBuilder builder, Vector3 a, Vector3 b, Vector3 c, Vector2 uvA, Vector2 uvB, Vector2 uvC, Vector3 outward)
    {
        if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) >= 0f)
        {
            builder.AddTriangle(a, b, c, uvA, uvB, uvC, Color.White);
        }
        else
        {
            builder.AddTriangle(a, c, b, uvA, uvC, uvB, Color.White);
        }
    }
}
