using System.Numerics;
using SilverSight.Game;
using SilverSight.Game.Rendering;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;
using SilverSight.Tests.Levels;

namespace SilverSight.Tests.World;

/// <summary>
/// R36's general rules away from the level that brought them: how the view is shaken, how a count is said
/// and shown, and that a level which asks for none of it has none of it.
/// </summary>
public sealed class SetPieceRuleTests
{
    [Fact]
    public void TheViewShakesInPulses_HarderForNearer_NeverWeakerForASecond_AndNotAtAllIfTurnedOff()
    {
        SimEvent Blast(float metres) => new(SimEventKind.Explosion, -1, new Vector3(metres, 0f, 0f), 5f);
        Assert.Equal(1f, ViewShake.For(Blast(4f), Vector3.Zero));
        Assert.True(ViewShake.For(Blast(8f), Vector3.Zero) > ViewShake.For(Blast(14f), Vector3.Zero));
        Assert.Equal(0f, ViewShake.For(Blast(21f), Vector3.Zero));

        // The place shuddering is felt the same wherever it is said to be; a footstep is not felt.
        Assert.Equal(0.6f, ViewShake.For(new SimEvent(SimEventKind.Rumble, -1, new Vector3(500f, 0f, 0f), 0.6f), Vector3.Zero));
        Assert.True(ViewShake.For(new SimEvent(SimEventKind.RockFell, -1, new Vector3(3f, 0f, 0f)), Vector3.Zero) > 0.5f);
        Assert.Equal(0f, ViewShake.For(new SimEvent(SimEventKind.ClockAdded, -1, Vector3.Zero, 60f), Vector3.Zero));

        ViewShake shake = new();
        shake.Jolt(0.8f);
        shake.Jolt(0.3f);
        Assert.Equal(0.8f, shake.Strength);
        float most = 0f;
        for (int i = 0; i < 20; i++)
        {
            shake.Update(1f / 60f);
            most = MathF.Max(most, MathF.Abs(shake.Offset.Yaw) + MathF.Abs(shake.Offset.Pitch));
        }

        Assert.InRange(most, 0.001f, 2f * ViewShake.Radians);
        shake.Calm = true;
        Assert.Equal((0f, 0f), shake.Offset);
        shake.Calm = false;
        shake.Update(ViewShake.Seconds);
        Assert.Equal(0f, shake.Strength);
    }

    [Theory]
    [InlineData(10f, "ten seconds")]
    [InlineData(60f, "one minute")]
    [InlineData(75f, "seventy five seconds")]
    [InlineData(90f, "ninety seconds")]
    [InlineData(120f, "two minutes")]
    [InlineData(150f, "two minutes thirty seconds")]
    [InlineData(0.4f, "one second")]
    public void ACountIsSaid_AsTheNumberThatIsShown(float seconds, string said)
    {
        Assert.Equal(said, ClockWords.Of(seconds));
        Assert.Equal(SilverSight.Sim.Countdown.WholeOf(seconds), ClockWords.SecondsIn(said.ToUpperInvariant()));
    }

    [Fact]
    public void ALevelThatAsksForNoneOfIt_HasNoneOfIt()
    {
        Level level = CavesTests.Build();
        Assert.True(level.Def.Mission is { Boards.Length: 0, Turrets.Length: 0, Reckoning: null, Destruct: null });
        Assert.All(level.Def.Mission!.Parties, party => Assert.Empty(party.DoorUp));
        Assert.All(level.Def.Mission.Unlocks, unlock => Assert.False(unlock.WaveWhenUp));
        GameSim sim = Bays.NewSim(level, SilverSight.Sim.Levels.Caves.Bay, Difficulty.Agent);
        CavesTests.Run(sim, 2f);
        Assert.False(sim.DestructRunning || sim.ReckoningBegun);
        Assert.Empty(sim.Turrets);
        Assert.Equal(0, sim.BoardShows(0).Whole);
    }
}
