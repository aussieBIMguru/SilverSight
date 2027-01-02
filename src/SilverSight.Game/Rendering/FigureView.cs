using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Art;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Rendering;

/// <summary>
/// Draws the level's characters: each a set of rigid blocks, one per body part, placed by the sim's skeleton
/// and pose. The head's front carries a face and the chest a uniform. Each figure is lit by one colour and
/// one direction sampled from the room (ENGINE §4), eased so it changes smoothly, plus whatever moving
/// lights reach its room.
/// </summary>
public sealed class FigureView : IDisposable
{
    /// <summary>How quickly a figure's light follows the room's, as a share of the gap closed each redraw.</summary>
    public const float LightEase = 0.2f;

    /// <summary>Height above the feet at which a figure's light is sampled: about the chest.</summary>
    public const float ChestHeight = 1.25f;

    /// <summary>Height above the floor at which the light on someone lying down is sampled.</summary>
    public const float LyingHeight = 0.3f;

    /// <summary>
    /// Makes every figure take its light afresh at the next draw. Call when the light changes for good (a
    /// lamp breaks), since a body lying on the floor otherwise keeps the light it had.
    /// </summary>
    public void ForgetLight() => Array.Fill(_lit, false);

    /// <summary>Metres per repeat of plain cloth on hands, feet and small boxes.</summary>
    private const float ClothMetres = 0.3f;

    // The nose: a small block on the face, placed to sit under the painted one (head space, metres).
    private const float NoseHalfWidth = 0.017f;
    private const float NoseBottom = 0.1f;
    private const float NoseTop = 0.155f;
    private const float NoseLength = 0.022f;

    /// <summary>How far out from the head's middle the face is at nose height, as a share of the block's depth.</summary>
    private const float NoseAtDepth = 0.84f;

    // Long hair (head space, metres). A knot: half its width, how far below the crown it sits, how far it
    // stands out behind. A bob: how far it stands off the head, and the height of its lower edge.
    private const float KnotHalf = 0.045f;
    private const float KnotDrop = 0.03f;
    private const float KnotOut = 0.06f;
    private const float BobOut = 0.014f;
    private const float BobBottom = 0.03f;

    // A cap's peak: how far it sticks out in front of the crown, and how thick it is.
    private const float PeakLength = 0.075f;
    private const float PeakThickness = 0.018f;

    // A bowler, in metres: how far its brim stands out, how high the side of the crown goes, and the round of it above that.
    private const float BowlerBrim = 0.055f, BowlerSide = 0.075f, BowlerDome = 0.045f;

    /// <summary>How far a hood that is down stands up over the shoulders, and out behind the back, in metres. First guesses.</summary>
    private const float HoodRise = 0.09f, HoodDepth = 0.09f;

    /// <summary>In a crowd of this many or more, whoever stands further off than <see cref="PlainMetres"/> is drawn with square corners and no nose: there, they are a few pixels wide (CHAMBERS, R44).</summary>
    public const int CrowdOf = 16;

    /// <inheritdoc cref="CrowdOf"/>
    public const float PlainMetres = 16f;

    /// <summary>Beyond this anybody is drawn so, crowd or none: across a quarry he is four pixels wide (QUARRY, R48).</summary>
    public const float FarMetres = 40f;

    private readonly Dictionary<string, List<(BodyPart Part, Texture2D Texture, Mesh Mesh)>> _outfits = new(StringComparer.OrdinalIgnoreCase), _plain = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>Half the width of a hit mark on a body, in metres. Small: a mark, not a wound (D-24).</summary>
    public const float MarkHalfSize = 0.035f;

    /// <summary>How far a hit mark stands off the part's block.</summary>
    public const float MarkLift = 0.004f;

    private readonly N.Matrix4x4[] _parts = new N.Matrix4x4[Skeleton.PartCount];
    private readonly Dictionary<string, List<(Texture2D Texture, Mesh Mesh)>> _heldGuns = new(StringComparer.Ordinal);
    private readonly Mesh _mark;
    private readonly Texture2D _markTexture;
    private readonly N.Vector3[] _light;
    private readonly N.Vector3[] _towardsLight;
    private readonly bool[] _lit;

    /// <summary>Builds the part meshes for every outfit the level's figures wear.</summary>
    public FigureView(GraphicsDevice device, Level level, TextureSet textures)
    {
        _light = new N.Vector3[level.Figures.Count];
        _towardsLight = new N.Vector3[level.Figures.Count];
        _lit = new bool[level.Figures.Count];
        MeshBuilder mark = new();
        mark.AddTriangle(new Vector3(-MarkHalfSize, MarkHalfSize, 0f), new Vector3(-MarkHalfSize, -MarkHalfSize, 0f), new Vector3(MarkHalfSize, -MarkHalfSize, 0f), new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), Color.White);
        mark.AddTriangle(new Vector3(-MarkHalfSize, MarkHalfSize, 0f), new Vector3(MarkHalfSize, -MarkHalfSize, 0f), new Vector3(MarkHalfSize, MarkHalfSize, 0f), new Vector2(0, 0), new Vector2(1, 1), new Vector2(1, 0), Color.White);
        _mark = mark.Upload(device);
        _markTexture = textures.Get("hit_mark");

        foreach (string gunId in HeldGunIds)
        {
            List<(Texture2D, Mesh)> gun = [];
            foreach ((string texture, MeshBuilder builder) in BuildHeldGun(gunId))
            {
                gun.Add((textures.Get(texture), builder.Upload(device)));
            }

            _heldGuns[gunId] = gun;
        }

        foreach (Figure figure in level.Figures)
        {
            BuildFor(device, figure.Def.Outfit, textures);
            if (figure.Def.Held?.UntilFreedWears is string first)
            {
                BuildFor(device, first, textures);
            }
        }
    }

    private void BuildFor(GraphicsDevice device, string name, TextureSet textures)
    {
        Outfit outfit = Outfit.Find(name);
        if (!_outfits.ContainsKey(outfit.Name))
        {
            _outfits[outfit.Name] = BuildOutfit(device, outfit.Skeleton, outfit, textures);
            _plain[outfit.Name] = BuildOutfit(device, outfit.Skeleton, outfit, textures, plain: true);
        }
    }

    /// <summary>
    /// The fog of a room as the level's view has it just now (lightning, a whiteout), where the view has
    /// said how to work it out; the room's own otherwise.
    /// </summary>
    public Func<int, Fog>? RoomFog { get; set; }

    private Fog FogAt(Level level, int room) => RoomFog is null ? level.Rooms[room].Def.Fog.ToFog() : RoomFog(room);

    /// <summary>How far anything of a person may reach from the middle of them, in metres: lying full length, arms out, a long gun in hand.</summary>
    public const float ReachMetres = 2.6f;

    /// <summary>True if any of somebody standing, lying or hanging at <paramref name="feet"/> could be inside what the camera takes in.</summary>
    public static bool InSight(BoundingFrustum seen, N.Vector3 feet) =>
        seen.Intersects(new BoundingSphere((feet + N.Vector3.UnitY * ChestHeight).ToXna(), ReachMetres));

    /// <summary>Draws every figure standing in a room that is in view, and returns the triangles drawn.</summary>
    /// <param name="device">The graphics device.</param>
    /// <param name="world">The world shader, with camera and look set.</param>
    /// <param name="level">The level.</param>
    /// <param name="state">Which lamps work.</param>
    /// <param name="inView">The rooms in view.</param>
    /// <param name="lights">Moving lights and flashes.</param>
    /// <param name="simSeconds">Sim time: it sets each figure's pose and where moving lights point.</param>
    /// <param name="figures">The figures' state in the sim: pose, hat, hit marks.</param>
    /// <param name="eye">Where it is seen from: in a crowd, those far from it are drawn plainer.</param>
    /// <param name="seen">What the camera takes in: whoever is wholly outside it is left out.</param>
    /// <param name="magnified">How many times larger a sight makes everything: far off is measured by how it looks, not by the tape.</param>
    public int Draw(
        GraphicsDevice device, WorldEffect world, Level level, LevelState state, PortalView inView,
        DynamicLights lights, double simSeconds, Figures figures, N.Vector3 eye, BoundingFrustum seen, float magnified = 1f)
    {
        Span<ShaderLight> reaching = stackalloc ShaderLight[WorldEffect.MaxLights];
        int triangles = 0, shown = 0;
        for (int i = 0; i < level.Figures.Count; i++)
        {
            shown += !figures.States[i].Absent && !figures.States[i].Stowed && inView.IsVisible(figures.States[i].Room) ? 1 : 0;
        }

        for (int i = 0; i < level.Figures.Count; i++)
        {
            Figure figure = level.Figures[i];
            FigureState figureState = figures.States[i];
            int room = figureState.Room;
            // Someone aboard what was uncoupled is out of the level, but is still seen riding away in it
            // until the dark has it: an empty coach falling behind looked wrong.
            bool carried = figureState.CarriedAway && inView.SeesSky && state.LeftBehindMetres < LevelView.LeftBehindSeenMetres;
            if (carried ? room < 0 : figureState.Absent || figureState.Stowed || !inView.IsVisible(room))
            {
                continue;
            }

            // Indoors, whoever is past the end of the fog can't be told from it (SUBWAY's lines run 130 m).
            if (!carried && !level.Rooms[room].Def.OpenSky && N.Vector3.Distance(eye, figureState.Position) > FogAt(level, room).End + ChestHeight)
            {
                continue;
            }

            Matrix carriedBy = carried ? Matrix.CreateTranslation(state.LeftBehindMetres, 0f, 0f) : Matrix.Identity;

            // A body that has settled on the floor keeps the light it had: it lies there all mission, so it
            // must cost as little as a prop.
            // Unless it has been carried somewhere else, which may be darker.
            if (!(figureState.Settled && _lit[i]) || figureState.Moved)
            {
                N.Vector3 chest = figureState.Position + N.Vector3.UnitY * (figureState.IsDown ? LyingHeight : ChestHeight);
                N.Vector3 light = LightSampler.ForCharacter(level, state, chest, room, out N.Vector3 towards);
                if (_lit[i])
                {
                    _light[i] = N.Vector3.Lerp(_light[i], light, LightEase);
                    _towardsLight[i] = N.Vector3.Normalize(N.Vector3.Lerp(_towardsLight[i], towards, LightEase));
                }
                else
                {
                    _light[i] = light;
                    _towardsLight[i] = towards;
                    _lit[i] = true;
                }
            }

            // A room in view may hold a crowd behind the camera. Their light is kept up above, so nobody changes as the player turns round.
            if (!carried && !figureState.HatLoose && !InSight(seen, figureState.Position))
            {
                continue;
            }

            figures.PlaceParts(i, simSeconds, _parts);

            world.SetFog(FogAt(level, room));
            world.SetLights(reaching[..lights.Gather(level, simSeconds, room, reaching)]);
            world.SetTint(_light[i].ToXna());
            world.SetFacingLight(_towardsLight[i].ToXna(), 1f);

            float plainFrom = (shown >= CrowdOf ? PlainMetres : FarMetres) * magnified;
            bool plain = N.Vector3.DistanceSquared(figureState.Position, eye) > plainFrom * plainFrom;
            foreach ((BodyPart part, Texture2D texture, Mesh mesh) in (plain ? _plain : _outfits)[Outfit.Find(figureState.Wears ?? figure.Def.Outfit).Name])
            {
                Matrix placed = _parts[(int)part].ToXna();
                if (part == BodyPart.Hat && !figureState.HatOn)
                {
                    if (!figureState.HatLoose)
                    {
                        continue;
                    }

                    // Shot off: it tumbles through the air and lies where it lands.
                    placed = Matrix.CreateRotationX(figureState.HatTumble) * Matrix.CreateTranslation(figureState.HatPosition.ToXna());
                }

                world.SetWorld(carried ? placed * carriedBy : placed);
                world.SetTexture(texture);
                world.Draw(device, mesh);
                triangles += mesh.TriangleCount;
            }

            // The gun he carries rides in his right hand.
            string? held = figureState.SwordOut && !figureState.IsDown ? SwordOf(figure.Def.Outfit) : figureState.Gun;
            if (held is not null && _heldGuns.TryGetValue(held, out List<(Texture2D Texture, Mesh Mesh)>? gun))
            {
                world.SetWorld(_parts[(int)BodyPart.HandRight].ToXna());
                triangles += DrawGun(device, world, gun);
            }

            // Red marks where shots landed, each fixed to its part so it moves with the body.
            if (figureState.Marks.Count > 0)
            {
                world.SetTexture(_markTexture);
                foreach (BodyMark mark in figureState.Marks)
                {
                    world.SetWorld(MarkPlacement(mark) * _parts[(int)mark.Part].ToXna());
                    world.Draw(device, _mark);
                    triangles += _mark.TriangleCount;
                }
            }
        }

        world.SetFacingLight(Vector3.Up, 0f);
        world.SetTint(Vector3.One);
        world.SetWorld(Matrix.Identity);
        return triangles;
    }

    private static int DrawGun(GraphicsDevice device, WorldEffect world, List<(Texture2D Texture, Mesh Mesh)> gun)
    {
        int triangles = 0;
        foreach ((Texture2D texture, Mesh mesh) in gun)
        {
            world.SetTexture(texture);
            world.Draw(device, mesh);
            triangles += mesh.TriangleCount;
        }

        return triangles;
    }

    /// <summary>
    /// Every gun a figure may carry: each has a model for the hand. One that is not here is not seen at all, as the Crimson 8
    /// was not until R61. On the floor a gun is <see cref="PickupView.DrawDropped"/>'s.
    /// </summary>
    public static IReadOnlyList<string> HeldGunIds { get; } = ["wren9", "halden_s", "kolt_varga_74", "krieg", "krieg_s", "opus_magnum", "longacre", "harrow12", "crimson8", Sword, StraightSword];

    /// <summary>What a guard has in his hand in place of his gun while his sword is out (R62).</summary>
    private const string Sword = "katana";

    /// <summary>What the twins have (R70): a straight sword with two edges, as Shanghai makes them, and a red tassel.</summary>
    private const string StraightSword = "jian";

    /// <summary>Which sword goes with an outfit. Pure.</summary>
    public static string SwordOf(string outfit) => outfit == Outfit.Yin.Name || outfit == Outfit.Yang.Name ? StraightSword : Sword;

    /// <summary>
    /// A gun as a guard holds it, in the space of his right hand: the arm hangs along −Y, so the barrel runs
    /// that way and points where the arm does. A few boxes: it is seen from across a room.
    /// </summary>
    public static List<(string Texture, MeshBuilder Builder)> BuildHeldGun(string gunId)
    {
        const float metres = 0.3f;
        if (gunId == Sword)
        {
            // On from the end of the arm, so that it goes up when his arms do; wider than life, to be seen coming.
            return
            [
                ("gun_black", new MeshBuilder().AddBox(new Vector3(-0.016f, -0.1f, -0.045f), new Vector3(0.016f, 0.16f, -0.01f), Color.White, metres)),
                ("brass", new MeshBuilder().AddBox(new Vector3(-0.045f, -0.115f, -0.07f), new Vector3(0.045f, -0.1f, 0.015f), Color.White, metres)),
                ("gun_silver", new MeshBuilder().AddBox(new Vector3(-0.007f, -0.86f, -0.05f), new Vector3(0.007f, -0.115f, -0.005f), Color.White, metres)),
            ];
        }

        if (gunId == StraightSword)
        {
            // Three lengths, each narrower than the last, for a point; the tassel hangs off the other end.
            return
            [
                ("gun_black", new MeshBuilder().AddBox(new Vector3(-0.014f, -0.1f, -0.042f), new Vector3(0.014f, 0.12f, -0.013f), Color.White, metres)),
                ("brass", new MeshBuilder()
                    .AddBox(new Vector3(-0.02f, -0.125f, -0.075f), new Vector3(0.02f, -0.1f, 0.02f), Color.White, metres)
                    .AddBox(new Vector3(-0.02f, 0.12f, -0.048f), new Vector3(0.02f, 0.15f, -0.007f), Color.White, metres)),
                ("gun_silver", new MeshBuilder()
                    .AddBox(new Vector3(-0.006f, -0.68f, -0.05f), new Vector3(0.006f, -0.125f, -0.005f), Color.White, metres)
                    .AddBox(new Vector3(-0.005f, -0.84f, -0.043f), new Vector3(0.005f, -0.68f, -0.012f), Color.White, metres)
                    .AddBox(new Vector3(-0.004f, -0.92f, -0.034f), new Vector3(0.004f, -0.84f, -0.021f), Color.White, metres)),
                ("cloth_banquet", new MeshBuilder().AddBox(new Vector3(-0.016f, 0.15f, -0.044f), new Vector3(0.016f, 0.34f, -0.011f), Color.White, metres)),
            ];
        }

        if (gunId is "wren9" or "halden_s")
        {
            return
            [
                ("gun_black", new MeshBuilder().AddBox(new Vector3(-0.015f, -0.1f, -0.05f), new Vector3(0.015f, -0.02f, -0.01f), Color.White, metres)),
                ("gun_steel", new MeshBuilder().AddBox(new Vector3(-0.016f, -0.27f, -0.085f), new Vector3(0.016f, -0.07f, -0.045f), Color.White, metres)),
            ];
        }

        if (gunId == "opus_magnum")
        {
            // Pale grips, a bright frame and cylinder, and a barrel half as long again as the pistol's:
            // it must be told from the pistol across a room, so the silver is what is big.
            return
            [
                ("gun_tan", new MeshBuilder().AddBox(new Vector3(-0.017f, -0.1f, -0.05f), new Vector3(0.017f, -0.01f, -0.005f), Color.White, metres)),
                ("gun_silver", new MeshBuilder()
                    .AddBox(new Vector3(-0.024f, -0.18f, -0.1f), new Vector3(0.024f, -0.07f, -0.04f), Color.White, metres)
                    .AddBox(new Vector3(-0.012f, -0.4f, -0.095f), new Vector3(0.012f, -0.18f, -0.06f), Color.White, metres)),
            ];
        }

        if (gunId is "krieg" or "krieg_s")
        {
            // Short and all black and steel, with a straight magazine well forward and no wooden stock:
            // half the rifle's length. Silenced, a fat tube on the front.
            MeshBuilder black = new MeshBuilder()
                .AddBox(new Vector3(-0.02f, -0.3f, -0.095f), new Vector3(0.02f, 0.05f, -0.045f), Color.White, metres)
                .AddBox(new Vector3(-0.014f, -0.04f, -0.045f), new Vector3(0.014f, 0.03f, 0.03f), Color.White, metres);
            if (gunId == "krieg_s")
            {
                black.AddBox(new Vector3(-0.018f, -0.62f, -0.09f), new Vector3(0.018f, -0.4f, -0.052f), Color.White, metres);
            }

            return
            [
                ("gun_black", black),
                ("gun_steel", new MeshBuilder()
                    .AddBox(new Vector3(-0.011f, -0.42f, -0.082f), new Vector3(0.011f, -0.3f, -0.06f), Color.White, metres)
                    .AddBox(new Vector3(-0.012f, -0.23f, -0.045f), new Vector3(0.012f, -0.18f, 0.1f), Color.White, metres)),
            ];
        }

        if (gunId == "crimson8")
        {
            // A wooden grip, a slab of a frame with the magazine ahead of it, and a long thin barrel.
            return
            [
                ("gun_wood", new MeshBuilder().AddBox(new Vector3(-0.016f, -0.1f, -0.05f), new Vector3(0.016f, -0.02f, -0.005f), Color.White, metres)),
                ("gun_steel", new MeshBuilder()
                    .AddBox(new Vector3(-0.016f, -0.2f, -0.095f), new Vector3(0.016f, -0.06f, -0.045f), Color.White, metres)
                    .AddBox(new Vector3(-0.015f, -0.19f, -0.045f), new Vector3(0.015f, -0.14f, 0f), Color.White, metres)
                    .AddBox(new Vector3(-0.009f, -0.36f, -0.088f), new Vector3(0.009f, -0.2f, -0.07f), Color.White, metres)),
            ];
        }

        if (gunId == "longacre")
        {
            // The sniper's: a black stock with no wood on it, a longer thinner barrel than the rifle's, and the scope along the top.
            return
            [
                ("gun_black", new MeshBuilder()
                    .AddBox(new Vector3(-0.02f, 0.1f, -0.1f), new Vector3(0.02f, 0.34f, -0.03f), Color.White, metres)
                    .AddBox(new Vector3(-0.022f, -0.42f, -0.085f), new Vector3(0.022f, -0.14f, -0.045f), Color.White, metres)
                    .AddBox(new Vector3(-0.018f, -0.22f, -0.165f), new Vector3(0.018f, 0.06f, -0.13f), Color.White, metres)),
                ("gun_steel", new MeshBuilder()
                    .AddBox(new Vector3(-0.02f, -0.2f, -0.105f), new Vector3(0.02f, 0.1f, -0.055f), Color.White, metres)
                    .AddBox(new Vector3(-0.009f, -0.86f, -0.1f), new Vector3(0.009f, -0.2f, -0.082f), Color.White, metres)
                    .AddBox(new Vector3(-0.008f, -0.12f, -0.13f), new Vector3(0.008f, -0.04f, -0.105f), Color.White, metres)),
            ];
        }

        // Anything else is drawn as the rifle: body and barrel, a wooden stock back along the forearm, a magazine.
        return
        [
            ("gun_black", new MeshBuilder()
                .AddBox(new Vector3(-0.02f, -0.38f, -0.095f), new Vector3(0.02f, 0.1f, -0.045f), Color.White, metres)
                .AddBox(new Vector3(-0.009f, -0.66f, -0.08f), new Vector3(0.009f, -0.38f, -0.062f), Color.White, metres)
                .AddBox(new Vector3(-0.014f, -0.26f, -0.045f), new Vector3(0.014f, -0.17f, 0.05f), Color.White, metres)),
            ("gun_wood", new MeshBuilder()
                .AddBox(new Vector3(-0.018f, 0.1f, -0.1f), new Vector3(0.018f, 0.34f, -0.03f), Color.White, metres)
                .AddBox(new Vector3(-0.022f, -0.34f, -0.1f), new Vector3(0.022f, -0.2f, -0.05f), Color.White, metres)),
        ];
    }

    /// <summary>
    /// Where a hit mark sits in its part's own space: flat on the face that was struck, a little proud of it.
    /// </summary>
    public static Matrix MarkPlacement(in BodyMark mark)
    {
        Vector3 normal = mark.LocalNormal.ToXna();

        // The mark's mesh faces +Z; turn that to the face's direction.
        Matrix turn = MathF.Abs(normal.Y) > 0.5f
            ? Matrix.CreateRotationX(normal.Y > 0f ? -MathHelper.PiOver2 : MathHelper.PiOver2)
            : Matrix.CreateRotationY(MathF.Atan2(normal.X, normal.Z));
        return turn * Matrix.CreateTranslation(mark.LocalPoint.ToXna() + normal * MarkLift);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _mark.Dispose();
        foreach (List<(Texture2D Texture, Mesh Mesh)> gun in _heldGuns.Values)
        {
            foreach ((_, Mesh mesh) in gun)
            {
                mesh.Dispose();
            }
        }

        foreach (List<(BodyPart Part, Texture2D Texture, Mesh Mesh)> parts in _outfits.Values.Concat(_plain.Values))
        {
            foreach ((_, _, Mesh mesh) in parts)
            {
                mesh.Dispose();
            }
        }
    }

    /// <summary>
    /// Builds an outfit's blocks as plain triangles, grouped by part and texture. Separate from the upload so
    /// it can be tested without a graphics device.
    /// </summary>
    /// <param name="skeleton">Its bones.</param>
    /// <param name="outfit">What it wears.</param>
    /// <param name="plain">True for the far version: every part four-sided, and no nose.</param>
    public static List<(BodyPart Part, string Texture, MeshBuilder Builder)> BuildParts(Skeleton skeleton, Outfit outfit, bool plain = false)
    {
        List<(BodyPart, string, MeshBuilder)> parts = [];
        foreach (Bone shaped in skeleton.Bones)
        {
            Bone bone = plain ? shaped with { Rounded = false } : shaped;
            Vector3 min = bone.BoxMin.ToXna(), max = bone.BoxMax.ToXna();

            // An empty sleeve (R36): nothing below the left elbow.
            if (outfit.EmptySleeve && bone.Part is BodyPart.LowerArmLeft or BodyPart.HandLeft)
            {
                continue;
            }

            switch (bone.Part)
            {
                case BodyPart.Head:
                {
                    // The face wraps the front and its cut corners; hair covers the rest. A small nose
                    // stands out from the face, so the head has a profile.
                    MeshBuilder face = new(), hair = new();
                    PartShapes.Add(bone, face, hair);
                    parts.Add((bone.Part, outfit.Face, face));
                    parts.Add((bone.Part, outfit.Head, hair));
                    if (!plain)
                    {
                        parts.Add((bone.Part, outfit.Nose ?? outfit.Skin, new MeshBuilder().AddBox(
                            new Vector3(-NoseHalfWidth, NoseBottom, min.Z * NoseAtDepth - NoseLength),
                            new Vector3(NoseHalfWidth, NoseTop, min.Z * NoseAtDepth), Color.White, ClothMetres)));
                    }

                    // Long hair is a shaped piece on the back of the head: a knot high up, or a bob that
                    // hangs to the jaw and wraps the sides. It stays within a few centimetres of the
                    // head's own block, which is what a shot is tested against.
                    if (outfit.Hair is not null)
                    {
                        parts.Add((bone.Part, outfit.Hair, outfit.HairUp
                            ? new MeshBuilder().AddBox(
                                new Vector3(-KnotHalf, max.Y - KnotDrop - KnotHalf * 2f, max.Z - 0.02f),
                                new Vector3(KnotHalf, max.Y - KnotDrop, max.Z + KnotOut), Color.White, ClothMetres)
                            : new MeshBuilder().AddBox(
                                new Vector3(min.X - BobOut, BobBottom, -0.01f),
                                new Vector3(max.X + BobOut, max.Y + BobOut * 0.5f, max.Z + BobOut), Color.White, ClothMetres)));
                    }

                    break;
                }

                case BodyPart.Skirt:
                {
                    // Only some builds have one. It is the cloth of the outfit, shaped by its own block.
                    if (skeleton.HasSkirt)
                    {
                        MeshBuilder skirt = new();
                        PartShapes.Add(bone, skirt, skirt);
                        parts.Add((bone.Part, outfit.Cloth, skirt));
                    }

                    break;
                }

                case BodyPart.UpperArmLeft or BodyPart.LowerArmLeft or BodyPart.UpperArmRight or BodyPart.LowerArmRight:
                {
                    MeshBuilder arm = new();
                    PartShapes.Add(bone, arm, arm);
                    parts.Add((bone.Part, (bone.Part == BodyPart.LowerArmLeft ? outfit.NewArm : null) ?? outfit.Arms ?? outfit.Cloth, arm));
                    break;
                }

                case BodyPart.UpperLegLeft or BodyPart.LowerLegLeft or BodyPart.UpperLegRight or BodyPart.LowerLegRight:
                {
                    MeshBuilder leg = new();
                    PartShapes.Add(bone, leg, leg);
                    parts.Add((bone.Part, outfit.Legs ?? outfit.Cloth, leg));
                    break;
                }

                case BodyPart.Torso:
                {
                    MeshBuilder chest = new(), back = new();
                    PartShapes.Add(bone, chest, back);
                    parts.Add((bone.Part, outfit.Chest, chest));
                    parts.Add((bone.Part, outfit.Cloth, back));
                    if (outfit.HoodDown is not null)
                    {
                        // A thick roll behind the neck, and a lower one on each shoulder.
                        MeshBuilder hood = new();
                        hood.AddBox(new Vector3(min.X * 0.72f, max.Y - 0.05f, max.Z - 0.06f), new Vector3(max.X * 0.72f, max.Y + HoodRise, max.Z + HoodDepth), Color.White, ClothMetres);
                        hood.AddBox(new Vector3(min.X * 0.78f, max.Y - 0.04f, min.Z * 0.5f), new Vector3(min.X * 0.42f, max.Y + HoodRise * 0.6f, max.Z), Color.White, ClothMetres);
                        hood.AddBox(new Vector3(max.X * 0.42f, max.Y - 0.04f, min.Z * 0.5f), new Vector3(max.X * 0.78f, max.Y + HoodRise * 0.6f, max.Z), Color.White, ClothMetres);
                        parts.Add((bone.Part, outfit.HoodDown, hood));
                    }

                    break;
                }

                case BodyPart.Hat:
                {
                    if (outfit.Hat is null)
                    {
                        break;
                    }

                    // The crown, with the badge on its front, and a peak sticking forward from its brim.
                    MeshBuilder badge = new(), crown = new();
                    if (outfit.Bowler)
                    {
                        // Two tiers for the round of the crown, and a thin brim that stands out all round.
                        Vector3 brim = new(BowlerBrim, 0f, BowlerBrim);
                        float shoulder = min.Y + BowlerSide;
                        PartShapes.Add(bone with { BoxMax = new N.Vector3(max.X, shoulder, max.Z), TopScale = 0.96f, BottomScale = 1f }, badge, crown);
                        PartShapes.Add(bone with { BoxMin = new N.Vector3(min.X, shoulder, min.Z), BoxMax = new N.Vector3(max.X, shoulder + BowlerDome, max.Z), TopScale = 0.55f, BottomScale = 0.96f }, badge, crown);
                        PartShapes.Add(bone with { BoxMin = (min - brim).ToNumerics(), BoxMax = new N.Vector3(max.X + BowlerBrim, min.Y + PeakThickness, max.Z + BowlerBrim), TopScale = 1f, BottomScale = 0.94f }, badge, crown);
                        parts.Add((bone.Part, outfit.Hat, badge));
                        parts.Add((bone.Part, outfit.HatCloth ?? outfit.Cloth, crown));
                        break;
                    }

                    PartShapes.Add(bone, badge, crown);
                    crown.AddBox(
                        new Vector3(min.X * 0.8f, 0f, min.Z - PeakLength), new Vector3(max.X * 0.8f, PeakThickness, min.Z + 0.02f),
                        Color.White, ClothMetres);
                    parts.Add((bone.Part, outfit.Hat, badge));
                    parts.Add((bone.Part, outfit.HatCloth ?? outfit.Cloth, crown));
                    break;
                }

                case BodyPart.HandLeft or BodyPart.HandRight:
                    parts.Add((bone.Part, (bone.Part == BodyPart.HandLeft ? outfit.NewArm : null) ?? outfit.Skin, new MeshBuilder().AddBox(min, max, Color.White, ClothMetres)));
                    break;

                case BodyPart.FootLeft or BodyPart.FootRight:
                    parts.Add((bone.Part, outfit.Boot, new MeshBuilder().AddBox(min, max, Color.White, ClothMetres)));
                    break;

                default:
                {
                    MeshBuilder cloth = new();
                    PartShapes.Add(bone, cloth, cloth);
                    parts.Add((bone.Part, outfit.Cloth, cloth));
                    break;
                }
            }
        }

        return parts;
    }

    private static List<(BodyPart, Texture2D, Mesh)> BuildOutfit(GraphicsDevice device, Skeleton skeleton, Outfit outfit, TextureSet textures, bool plain = false)
    {
        List<(BodyPart, Texture2D, Mesh)> built = [];
        foreach ((BodyPart part, string texture, MeshBuilder builder) in BuildParts(skeleton, outfit, plain))
        {
            built.Add((part, textures.Get(texture), builder.Upload(device)));
        }

        return built;
    }
}
