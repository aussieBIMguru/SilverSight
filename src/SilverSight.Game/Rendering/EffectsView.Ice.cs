using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Rendering;

// Ice giving way under a helicopter, the water its end throws up, and the snow a machine leaves behind it (SURFACE, R56). First guesses.
public sealed partial class EffectsView
{
    /// <summary>Pieces of water in the column, and of spray that falls back round it.</summary>
    private const int GeyserPieces = 22, GeyserSpray = 18;

    /// <summary>How fast the column leaves the hole, in metres a second. It is slowed as all smoke is, so this is near enough its height over two.</summary>
    private const float GeyserSpeed = 34f;

    private static readonly Color Water = new(214, 232, 244), Powder = new(226, 232, 242);

    /// <summary>Ice broken: a ring of powder thrown outwards, and splinters up out of the middle.</summary>
    public void AddIceBreak(N.Vector3 position, float radius)
    {
        for (int i = 0; i < 16; i++)
        {
            float turn = i * MathF.Tau / 16f;
            N.Vector3 way = new(MathF.Cos(turn), 0.35f + 0.3f * Chance(), MathF.Sin(turn));
            Puffed(position + way * radius * 0.4f, way * radius * 2.2f, 1.8f, radius * 0.25f, radius * 0.7f, Powder, 0f);
        }

        for (int i = 0; i < 10; i++)
        {
            _fire[_nextFire] = new Puff
            {
                Position = position + Scatter() * radius * 0.4f, Velocity = Scatter() * 5f + N.Vector3.UnitY * (8f + 6f * Chance()), Life = 0.9f, From = 0.5f, To = 0.2f,
                Light = Water, Cold = true,
            };
            _nextFire = (_nextFire + 1) % MaxFire;
        }
    }

    /// <summary>A column of water straight up out of the hole, with spray falling back round it.</summary>
    public void AddGeyser(N.Vector3 position, float radius)
    {
        for (int i = 0; i < GeyserPieces; i++)
        {
            // The first pieces go highest, so that it stands as a column and not a ball.
            float share = i / (float)GeyserPieces;
            N.Vector3 side = Scatter() with { Y = 0f };
            Puffed(position + side * 0.6f, side * 1.4f + N.Vector3.UnitY * GeyserSpeed * (1f - 0.75f * share), 2.4f, radius * 0.35f, radius * (0.6f + 0.35f * share), Water, 0.015f * i);
        }

        for (int i = 0; i < GeyserSpray; i++)
        {
            float turn = i * MathF.Tau / GeyserSpray;
            N.Vector3 way = new(MathF.Cos(turn), 0f, MathF.Sin(turn));
            Puffed(position + way * radius * 0.5f, way * radius * 1.8f + N.Vector3.UnitY * (6f + 5f * Chance()), 2f, radius * 0.2f, radius * 0.55f, Powder, 0.1f + 0.2f * Chance());
        }
    }

    /// <summary>Snow off the track of a machine going by.</summary>
    public void AddPowder(N.Vector3 position, N.Vector3 going) => Puffed(position, going * 0.25f + Scatter() * 0.8f + N.Vector3.UnitY * 1.6f, 0.9f, 0.35f, 1.5f, Powder, 0f);

    private void Puffed(N.Vector3 position, N.Vector3 velocity, float seconds, float from, float to, Color colour, float wait)
    {
        _smoke[_nextSmoke] = new Puff { Position = position, Velocity = velocity, Age = -wait, Life = seconds * (0.75f + 0.25f * Chance()), From = from, To = to, Light = colour };
        _nextSmoke = (_nextSmoke + 1) % MaxSmoke;
    }
}
