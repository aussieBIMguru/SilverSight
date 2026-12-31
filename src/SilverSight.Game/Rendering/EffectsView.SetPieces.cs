using Microsoft.Xna.Framework;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Rendering;

// What R36's set pieces throw up, out of the same pools as an explosion's fire and smoke: the dust of a
// slab landing, a flame off a burning floor, a puff of gas. Seen only in stills: first guesses.
public sealed partial class EffectsView
{
    /// <summary>Clouds of dust a landing throws up.</summary>
    public const int DustPerLanding = 7;

    /// <summary>Dust where something heavy has landed: smoke with no fire, the colour of concrete, that spreads low and thins.</summary>
    public void AddDust(Level level, LevelState state, N.Vector3 position, float radius)
    {
        int room = level.FindRoom(position);
        Color light = room >= 0 ? LightSampler.At(level, state, position, N.Vector3.UnitY, room).ToColour() : Color.Gray;
        Color dust = new(Math.Max((int)light.R, 96), Math.Max((int)light.G, 88), Math.Max((int)light.B, 78));
        for (int i = 0; i < DustPerLanding; i++)
        {
            N.Vector3 out3 = Scatter();
            float wide = radius * 0.5f * (0.7f + 0.3f * Chance());
            _smoke[_nextSmoke] = new Puff
            {
                Position = position + new N.Vector3(out3.X, 0f, out3.Z) * radius * 0.2f, Velocity = new N.Vector3(out3.X, 0.25f, out3.Z) * radius * 0.45f,
                Age = -0.03f * i, Life = SmokeSeconds * 0.7f * (0.6f + 0.4f * Chance()), From = wide * 0.4f, To = wide, Light = dust,
            };
            _nextSmoke = (_nextSmoke + 1) % MaxSmoke;
        }
    }

    /// <summary>One flame off a burning floor: a small piece of fire that rises and is gone.</summary>
    public void AddFlame(N.Vector3 position, float wide)
    {
        _fire[_nextFire] = new Puff
        {
            Position = position, Velocity = new N.Vector3((Chance() - 0.5f) * 0.4f, 1.6f + Chance(), (Chance() - 0.5f) * 0.4f),
            Age = 0f, Life = FireSeconds * (0.8f + 0.5f * Chance()), From = wide * 0.6f, To = wide, Light = Color.White,
        };
        _nextFire = (_nextFire + 1) % MaxFire;
    }

    /// <summary>
    /// One piece of fire thrown down out of something that burns as it goes up (HAVEN's missiles): white-hot at the mouth, wider and redder
    /// the further it has got, and nowhere the same twice.
    /// </summary>
    /// <param name="mouth">The middle of where it comes out.</param>
    /// <param name="across">Half how wide that is, in metres.</param>
    /// <param name="rose">How far the mouth has come since last time, so that a fast one leaves no gaps.</param>
    /// <param name="thrown">How fast it is thrown down, in metres a second.</param>
    /// <param name="wide">How wide it gets.</param>
    public void AddThrownFire(N.Vector3 mouth, float across, float rose, float thrown, float wide)
    {
        N.Vector3 off = new((Chance() * 2f - 1f) * across * 0.6f, -rose * Chance(), (Chance() * 2f - 1f) * across * 0.6f);
        _fire[_nextFire] = new Puff
        {
            Position = mouth + off, Velocity = new N.Vector3(off.X * 2.4f, -thrown * (0.7f + 0.6f * Chance()), off.Z * 2.4f),
            Life = FireSeconds * (0.9f + 0.6f * Chance()), From = across * 1.3f, To = wide * (0.7f + 0.5f * Chance()), Light = Color.White,
        };
        _nextFire = (_nextFire + 1) % MaxFire;
    }

    /// <summary>A puff of gas: thick, pale and greenish, hanging where it is let in.</summary>
    public void AddGas(N.Vector3 position, float wide)
    {
        _smoke[_nextSmoke] = new Puff
        {
            Position = position, Velocity = new N.Vector3((Chance() - 0.5f) * 0.5f, 0.1f, (Chance() - 0.5f) * 0.5f),
            Age = 0f, Life = SmokeSeconds * 1.3f, From = wide * 0.5f, To = wide, Light = new Color(150, 178, 120),
        };
        _nextSmoke = (_nextSmoke + 1) % MaxSmoke;
    }
}
