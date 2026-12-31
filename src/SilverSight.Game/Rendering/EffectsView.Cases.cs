using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SilverSight.Engine.Rendering;
using SilverSight.Sim;
using SilverSight.Sim.Player;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Rendering;

// Empty cases out of your own gun: thrown up and to the right, bounced once off the floor, and gone (picked by Gavin, 1 Jan 2027). The
// numbers are first guesses.
public sealed partial class EffectsView
{
    /// <summary>Most cases about at once; the oldest is replaced.</summary>
    public const int MaxCases = 32;

    /// <summary>How long one lasts, in seconds, from leaving the gun.</summary>
    public const float CaseSeconds = 1.6f;

    /// <summary>Seconds from the shot until a gun worked by hand throws its case.</summary>
    public const float BoltCaseWait = 0.35f;

    /// <summary>How much of its fall comes back as it bounces, and how much of its way along the floor it keeps.</summary>
    private const float CaseBounce = 0.35f, CaseSlide = 0.45f;

    private static readonly Color Brass = new(222, 176, 84), RedShell = new(196, 44, 36);

    private struct Case
    {
        public N.Vector3 Position, Velocity;
        public float Age, Floor, Spin, SpinRate, Long;
        public Color Light;
        public bool Bounced;
    }

    private readonly Case[] _cases = new Case[MaxCases];
    private readonly DynamicMesh _caseMesh;
    private int _nextCase;

    /// <summary>Cases to be seen now.</summary>
    public int CaseCount => _cases.Count(one => one.Age > 0f && one.Age < CaseSeconds);

    /// <summary>
    /// Whether a gun throws a case as it fires: not a rocket, and not the heavy revolver, which keeps its own until it is loaded again.
    /// </summary>
    public static bool ThrowsCases(WeaponDefinition gun) =>
        gun is { Kind: WeaponKind.Gun, Rocket: false, Inert: false } && gun.Ammo is not (AmmoKind.Rocket or AmmoKind.Magnum);

    /// <summary>The player has fired: the case comes out by the gun in their hand.</summary>
    public void AddCase(GameSim sim, WeaponDefinition gun)
    {
        if (!ThrowsCases(gun))
        {
            return;
        }

        float yaw = sim.Player.Yaw;
        N.Vector3 forward = sim.Player.Forward, right = Spectator.Right(yaw), up = N.Vector3.Normalize(N.Vector3.Cross(right, forward));
        N.Vector3 at = sim.Player.Eye + forward * 0.6f + right * 0.17f - up * 0.08f;
        int room = sim.Level.FindRoom(at, sim.Player.Room);
        if (room < 0)
        {
            return;
        }

        bool shell = gun.Ammo == AmmoKind.Shell;
        Vector3 light = LightSampler.At(sim.Level, sim.State, at, N.Vector3.UnitY, room).ToXna();
        _cases[_nextCase] = new Case
        {
            Position = at, Velocity = sim.Player.Velocity + right * (0.6f + 0.5f * Chance()) + up * (1.5f + 0.6f * Chance()) + forward * (0.3f * Chance() - 0.1f),
            Age = gun.Mode == FireMode.Bolt ? -BoltCaseWait : 0.0001f, Floor = sim.Player.Position.Y, Spin = Chance() * MathF.Tau, SpinRate = 14f + 12f * Chance(),
            Long = shell ? 0.034f : gun.Ammo is AmmoKind.Pistol ? 0.02f : 0.03f, Light = LitBy(shell ? RedShell : Brass, light),
        };
        _nextCase = (_nextCase + 1) % MaxCases;
    }

    private void UpdateCases(float frameSeconds)
    {
        for (int i = 0; i < MaxCases; i++)
        {
            ref Case one = ref _cases[i];
            if (one.Long <= 0f || one.Age >= CaseSeconds)
            {
                continue;
            }

            one.Age += frameSeconds;
            if (one.Age <= 0f)
            {
                continue;
            }

            one.Position += one.Velocity * frameSeconds;
            one.Velocity.Y -= GritFalls * frameSeconds;
            one.Spin += one.SpinRate * frameSeconds;
            if (one.Position.Y < one.Floor + 0.01f && one.Velocity.Y < 0f)
            {
                one.Position.Y = one.Floor + 0.01f;
                one.Velocity = one.Bounced ? N.Vector3.Zero : new N.Vector3(one.Velocity.X * CaseSlide, -one.Velocity.Y * CaseBounce, one.Velocity.Z * CaseSlide);
                one.SpinRate = one.Bounced ? 0f : one.SpinRate * 0.6f;
                one.Bounced = true;
            }
        }
    }

    private int DrawCases(GraphicsDevice device, WorldEffect world, Vector3 right, Vector3 up)
    {
        _caseMesh.Clear();
        for (int i = 0; i < MaxCases; i++)
        {
            ref Case one = ref _cases[i];
            if (one.Age <= 0f || one.Age >= CaseSeconds)
            {
                continue;
            }

            // Always side on to the eye, turning end over end; it has no more shape than that at its size.
            (float sine, float cosine) = MathF.SinCos(one.Spin);
            Vector3 along = (right * cosine + up * sine) * one.Long, wide = (up * cosine - right * sine) * one.Long * 0.4f, centre = one.Position.ToXna();
            _caseMesh.AddQuad(centre - along + wide, centre - along - wide, centre + along - wide, centre + along + wide, one.Light);
        }

        if (_caseMesh.Count == 0)
        {
            return 0;
        }

        world.SetWorld(Matrix.Identity);
        world.SetTint(Vector3.One);
        world.SetTexture(_puff);
        return world.Draw(device, _caseMesh);
    }
}
