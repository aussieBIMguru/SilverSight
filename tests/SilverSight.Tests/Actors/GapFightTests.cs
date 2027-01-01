using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using SilverSight.Tests.World;
using static SilverSight.Tests.Actors.GuardWorld;
using Countdown = SilverSight.Sim.Levels.Countdown;

namespace SilverSight.Tests.Actors;

/// <summary>Two decks with a deep gap between them and a rail along each (R62): suspected since R15 of stopping sight or rounds.</summary>
public sealed class GapFightTests
{
    /// <summary>West deck, x 0..6; gap, x 6..16; east deck, x 16..22. The gap's own floor and ceiling vary as levels' do.</summary>
    private static Level Decks(float gapFloor, float gapTop, float eastY = 4f)
    {
        LevelBuilder b = new("gap");
        static RoomDef Railed(RoomDef room) => room with { Ambient = Lit, RailTexture = "railing", RailHeight = 1.1f };
        b.Box("west", 0f, 0f, 6f, 10f, 4f, 8f, Look, Railed);
        b.Box("gap", 6f, 0f, 16f, 10f, gapFloor, gapTop, Look, Railed);
        b.Box("east", 16f, 0f, 22f, 10f, eastY, eastY + 4f, Look, Railed);
        b.Link("west", "gap", fence: true);
        b.Link("east", "gap", fence: true);
        b.Guard("g", "west", new Vector3(3f, 4f, 5f), -90f, Soldier());
        return TestLevels.Built(b);
    }

    public static TheoryData<float, float, float> Gaps => new()
    {
        { -4f, 8f, 4f },
        { 3.6f, 8f, 4f },
        { -4f, 12f, 4f },
        { -4f, 9f, 5f },
        { -4f, 9f, 2.5f },
    };

    [Theory]
    [MemberData(nameof(Gaps))]
    public void AGuardAcrossAGap_Sees_AndHits(float floor, float top, float eastY)
    {
        GameSim sim = Start(Decks(floor, top, eastY), new Vector3(18f, eastY, 5f), tuning: GuardTuning.Default);
        Assert.True(RunUntil(sim, () => sim.Guards.All[0].HasSpotted, 6f) > 0f, "never saw the player");
        Assert.True(RunUntil(sim, () => sim.Vitals.Health < 100f, 15f) > 0f, "never hit the player");
    }

    /// <summary>The place it was suspected of: COUNTDOWN's silo, from one side of a gantry to the other, past the missile.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void AcrossTheSilo_EitherMayHitTheOther(int gantry)
    {
        const float z = Countdown.Core - 0.6f, x = (Countdown.Core + Countdown.Ring) / 2f;
        float y = Countdown.GantryY(gantry);
        LevelDef silo = Countdown.Build() with { Mission = null, Devices = [] };
        string west = Level.Build(silo) is Level built ? built.Rooms[built.FindRoom(new Vector3(-x, y + 1f, z))].Def.Id : string.Empty;
        Level level = Level.Build(silo with { Figures = [new FigureDef("g", west, new Vector3(-x, y, z), -90f, "idle", "guard", Soldier())] });

        GameSim shot = new(level, new Vector3(x, y, z), MathF.PI / 2f, loadout: [Arsenal.Wren9], guardTuning: Quiet);
        shot.Guards.Frozen = true;
        Run(shot, 1f);
        Vector3 to = Body(shot, 0).Position + Vector3.UnitY * 1.35f - shot.Player.Eye;
        shot.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Fire, LookPitch = MathF.Atan2(to.Y, -to.X) }, Step);
        Assert.True(Body(shot, 0).Health < Figures.FullHealth, "the player's round stopped on the way");

        GameSim sim = Start(level, new Vector3(x, y, z), tuning: GuardTuning.Default);
        Assert.True(RunUntil(sim, () => sim.Guards.All[0].HasSpotted, 8f) > 0f, "the guard never saw the player");
        Assert.True(RunUntil(sim, () => sim.Vitals.Health < 100f, 20f) > 0f, "the guard never hit the player");
    }

    [Theory]
    [MemberData(nameof(Gaps))]
    public void ThePlayer_HitsAGuardAcrossAGap(float floor, float top, float eastY)
    {
        GameSim sim = new(Decks(floor, top, eastY), new Vector3(18f, eastY, 5f), MathF.PI / 2f, loadout: [Arsenal.Wren9], guardTuning: Quiet);
        sim.Guards.Frozen = true;
        Run(sim, 1f);
        Vector3 to = Body(sim, 0).Position + Vector3.UnitY * 1.25f - sim.Player.Eye;
        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Fire, LookPitch = MathF.Atan2(to.Y, -to.X) }, Step);
        Assert.True(Body(sim, 0).Health < Figures.FullHealth, "the round stopped on the way");
    }
}
