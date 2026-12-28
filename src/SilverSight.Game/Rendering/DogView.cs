using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Art;
using SilverSight.Sim;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Rendering;

/// <summary>
/// Draws the dogs (<see cref="DogDef"/>; MANSION, R49) from where the sim says each is and what it is about: trotting at
/// heel, nose down on a trail, busy with a biscuit, or off at a run with nobody to hold it. And the lead, while somebody holds it.
/// </summary>
public sealed class DogView : IDisposable
{
    /// <summary>How far its legs swing at a run, in radians, and how many radians of stride it takes to a metre. First guesses.</summary>
    public const float StrideRadians = 0.62f, StridePerMetre = 5.2f;

    /// <summary>How far its head hangs, in radians, nose up being positive: at heel, on a trail, and at a biscuit.</summary>
    public const float HeadAtHeel = -0.1f, HeadOnTrail = -0.95f, HeadEating = -1.25f;

    private const float LegMetres = 0.36f, LeadThick = 0.014f, HandMetres = 0.95f;

    private const string Tan = "dog_tan", Saddle = "dog_black", Collar = "cloth_red", Dark = "gun_black";

    private readonly record struct Part(Texture2D Texture, Mesh Mesh);

    private struct Now
    {
        public bool There, Held;
        public Vector3 At, Hand;
        public float Yaw, Speed, Mood;
        public DogMood Doing;
        public int Room;
    }

    private readonly Now[] _now;
    private readonly float[] _stride;
    private readonly Part[] _body, _head, _leg, _tail;
    private readonly Part _lead;
    private double _drawnAt;

    /// <summary>Builds the one dog. A level with none draws nothing.</summary>
    public DogView(GraphicsDevice device, Level level, TextureSet textures)
    {
        _now = new Now[level.Def.Dogs.Count];
        _stride = new float[_now.Length];
        Part Box(string texture, float x0, float y0, float z0, float x1, float y1, float z1) =>
            new(textures.Get(texture), new MeshBuilder().AddBox(new Vector3(x0, y0, z0), new Vector3(x1, y1, z1), Color.White, 0.5f).Upload(device));

        // Standing, nose to -Z, feet at the floor. The head turns about the neck, a leg about its hip, the tail about its root.
        _body = [Box(Tan, -0.13f, 0.34f, -0.34f, 0.13f, 0.56f, 0.36f), Box(Saddle, -0.138f, 0.48f, -0.28f, 0.138f, 0.65f, 0.37f), Box(Tan, -0.12f, 0.32f, -0.43f, 0.12f, 0.6f, -0.27f)];
        _head =
        [
            Box(Tan, -0.085f, -0.04f, -0.18f, 0.085f, 0.2f, 0.08f), Box(Collar, -0.093f, 0.03f, -0.13f, 0.093f, 0.075f, 0.085f),
            Box(Tan, -0.1f, 0.12f, -0.36f, 0.1f, 0.32f, -0.12f), Box(Saddle, -0.058f, 0.13f, -0.53f, 0.058f, 0.225f, -0.36f), Box(Dark, -0.026f, 0.19f, -0.55f, 0.026f, 0.235f, -0.525f),
            Box(Saddle, -0.105f, 0.32f, -0.2f, -0.04f, 0.45f, -0.15f), Box(Saddle, 0.04f, 0.32f, -0.2f, 0.105f, 0.45f, -0.15f),
            Box(Dark, -0.078f, 0.235f, -0.366f, -0.045f, 0.265f, -0.358f), Box(Dark, 0.045f, 0.235f, -0.366f, 0.078f, 0.265f, -0.358f),
        ];
        _leg = [Box(Tan, -0.045f, -LegMetres, -0.05f, 0.045f, 0.06f, 0.05f), Box(Tan, -0.045f, -LegMetres, -0.1f, 0.045f, -LegMetres + 0.06f, 0.05f)];
        _tail = [Box(Saddle, -0.035f, -0.04f, 0f, 0.035f, 0.035f, 0.38f)];
        _lead = Box(Dark, -0.5f, -0.5f, -0.5f, 0.5f, 0.5f, 0.5f);
    }

    /// <summary>Takes from the sim where each is. Called before every redraw.</summary>
    public void Read(GameSim sim)
    {
        for (int i = 0; i < _now.Length; i++)
        {
            _now[i] = default;
            if (i >= sim.Dogs.Count || sim.Dogs[i] is not { Handler: >= 0 } dog)
            {
                continue;
            }

            SilverSight.Sim.Actors.FigureState man = sim.Figures.States[sim.Guards.All[dog.Handler].Figure];
            N.Vector3 hand = man.Position + new N.Vector3(MathF.Cos(man.Yaw) * 0.28f, HandMetres, -MathF.Sin(man.Yaw) * 0.28f);
            _now[i] = new Now
            {
                There = !man.Absent, Held = dog.Mood != DogMood.Leaving && !man.IsDown && N.Vector3.Distance(dog.Position, man.Position) < GameSim.LeadMetres + 0.8f, At = dog.Position.ToXna(), Hand = hand.ToXna(), Yaw = dog.Yaw, Speed = dog.Speed, Mood = dog.MoodSeconds, Doing = dog.Mood,
                Room = sim.Level.FindRoom(dog.Position + N.Vector3.UnitY * 0.4f, man.Room),
            };
        }
    }

    /// <summary>Draws every dog in a room in view. Returns the triangles drawn.</summary>
    public int Draw(GraphicsDevice device, WorldEffect world, Level level, LevelState state, PortalView inView, Func<int, Fog> fogOf, double simSeconds)
    {
        float since = Math.Clamp((float)(simSeconds - _drawnAt), 0f, 0.1f);
        _drawnAt = simSeconds;
        int triangles = 0;
        for (int i = 0; i < _now.Length; i++)
        {
            ref readonly Now now = ref _now[i];
            _stride[i] = (_stride[i] + now.Speed * StridePerMetre * since) % MathHelper.TwoPi;
            if (!now.There || now.Room < 0 || !inView.IsVisible(now.Room))
            {
                continue;
            }

            world.SetFog(fogOf(now.Room));
            world.SetFacingLight(Vector3.Normalize(new Vector3(0.3f, 1f, 0.2f)), 0.6f);
            Vector3 light = LightSampler.At(level, state, new N.Vector3(now.At.X, now.At.Y + 0.5f, now.At.Z), N.Vector3.Zero, now.Room).ToXna();
            triangles += DrawDog(device, world, now, _stride[i], light, (float)simSeconds, out Vector3 collar);
            if (now.Held)
            {
                // The lead: a line from the collar to the hand.
                Vector3 along = now.Hand - collar;
                float far = MathF.Max(0.05f, along.Length()), flat = MathF.Sqrt(along.X * along.X + along.Z * along.Z);
                Matrix line = Matrix.CreateScale(LeadThick, LeadThick, far) * Matrix.CreateRotationX(MathF.Atan2(along.Y, flat)) * Matrix.CreateRotationY(MathF.Atan2(-along.X, -along.Z))
                    * Matrix.CreateTranslation(collar + along / 2f);
                triangles += Draw(device, world, _lead, line, light);
            }
        }

        world.SetFacingLight(Vector3.Up, 0f);
        world.SetTint(Vector3.One);
        world.SetWorld(Matrix.Identity);
        return triangles;
    }

    private int DrawDog(GraphicsDevice device, WorldEffect world, in Now now, float stride, Vector3 light, float seconds, out Vector3 collar)
    {
        Matrix placed = Matrix.CreateRotationY(now.Yaw) * Matrix.CreateTranslation(now.At);
        bool eats = now.Doing == DogMood.Eating && now.Speed < 0.2f;
        float swing = StrideRadians * MathHelper.Clamp(now.Speed / 2f, 0f, 1f);

        Matrix body = placed;
        int triangles = Draw(device, world, _body, body, light);

        float nod = eats ? 0.09f * MathF.Sin(seconds * 9f) : now.Doing == DogMood.Tracking ? 0.07f * MathF.Sin(seconds * 6f) : 0f;
        float pitch = (eats ? HeadEating : now.Doing == DogMood.Tracking ? HeadOnTrail : HeadAtHeel) + nod;
        Matrix head = Matrix.CreateRotationX(pitch) * Matrix.CreateTranslation(0f, 0.55f, -0.37f) * body;
        triangles += Draw(device, world, _head, head, light);
        collar = Vector3.Transform(new Vector3(0f, 0.06f, 0.05f), head);

        // It wags for a biscuit.
        float wag = eats ? 0.7f * MathF.Sin(seconds * 16f) : 0.16f * MathF.Sin(seconds * 5f);
        Matrix tail = Matrix.CreateRotationX(now.Doing == DogMood.AtHeel ? 0.75f : -0.2f) * Matrix.CreateRotationY(wag) * Matrix.CreateTranslation(0f, 0.57f, 0.35f) * body;
        triangles += Draw(device, world, _tail, tail, light);

        for (int leg = 0; leg < 4; leg++)
        {
            float x = leg % 2 == 0 ? -0.085f : 0.085f;
            bool front = leg < 2;
            // A trot: each front leg goes with the back leg across from it.
            float phase = stride + (leg is 0 or 3 ? 0f : MathHelper.Pi);
            Matrix limb = Matrix.CreateRotationX(MathF.Sin(phase) * swing) * Matrix.CreateTranslation(x, LegMetres, front ? -0.32f : 0.28f) * placed;

            triangles += Draw(device, world, _leg, limb, light * 0.92f);
        }

        return triangles;
    }

    private static int Draw(GraphicsDevice device, WorldEffect world, Part[] parts, Matrix placed, Vector3 tint)
    {
        int triangles = 0;
        foreach (Part part in parts)
        {
            triangles += Draw(device, world, part, placed, tint);
        }

        return triangles;
    }

    private static int Draw(GraphicsDevice device, WorldEffect world, Part part, Matrix placed, Vector3 tint)
    {
        world.SetWorld(placed);
        world.SetTexture(part.Texture);
        world.SetTint(tint);
        world.Draw(device, part.Mesh);
        return part.Mesh.TriangleCount;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (Part part in (Part[])[.. _body, .. _head, .. _leg, .. _tail, _lead])
        {
            part.Mesh.Dispose();
        }
    }
}
