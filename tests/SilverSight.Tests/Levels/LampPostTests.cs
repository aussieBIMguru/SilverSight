using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Levels;

/// <summary>
/// A lamp on a post lights the ground at the post's foot. Fails with a post as tall as its lamp: BARRACKS'
/// path lamps and VIENNA's street lamps both threw a square shadow some metres across where the light
/// should have been brightest, and a man standing there counted as in the dark (first review of BARRACKS,
/// 24 Dec 2026).
/// </summary>
public sealed class LampPostTests
{
    [Fact]
    public void NoStreetLampInVienna_ShadowsItsOwnFoot()
    {
        Level level = Bays.BuildRig(Vienna.Bay, RigTime.Night, -1, []);
        GuardTuning tuning = new();
        LampDef[] lamps = [.. level.Def.Lamps.Where(lamp => lamp.Id.StartsWith("street.lamp.", StringComparison.Ordinal))];
        Assert.True(lamps.Length >= 15);
        foreach (LampDef lamp in lamps)
        {
            // A pace off on each side that is street: at least two of them, and every one of those lit.
            int sides = 0;
            foreach ((float dx, float dz) in new[] { (0.9f, 0f), (-0.9f, 0f), (0f, 0.9f), (0f, -0.9f) })
            {
                Vector3 chest = new(lamp.Position.X + dx, 1.2f, lamp.Position.Z + dz);
                int room = level.FindRoom(chest);
                if (room < 0)
                {
                    continue;
                }

                sides++;
                Vector3 light = LightSampler.ForCharacter(level, null, chest, room, out _);
                float brightness = (light.X + light.Y + light.Z) / 3f;
                Assert.True(brightness > tuning.LitAbove * 0.8f, $"A pace from '{lamp.Id}', ({dx}, {dz}) off, the light is only {brightness:0.00}.");
            }

            Assert.True(sides >= 2, $"'{lamp.Id}' has street on only {sides} sides.");
        }
    }
}
