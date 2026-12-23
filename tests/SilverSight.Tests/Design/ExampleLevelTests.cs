using SilverSight.Game;
using SilverSight.Game.Design;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Design;
using SilverSight.Sim.Input;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Design;

/// <summary>
/// The designer's worked example (R11): a level made by pointer events alone is sound, is the file in the
/// repository, and can be played.
/// </summary>
public sealed class ExampleLevelTests
{
    private static string ExampleFile => Path.Combine(RepoPaths.Root, "assets", "levels", LevelFiles.CustomFolder, ExampleLevel.Name + ".json");

    [Fact]
    public void TheExample_HasNothingWrongWithIt()
    {
        LevelDef level = ExampleLevel.Build();

        Assert.Empty(LevelCheck.Problems(level).Select(problem => problem.Text));
        Assert.Empty(Level.Build(level).Problems);
        Assert.Equal(["yard", "guardroom", "vault", "corridor"], level.Rooms.Take(4).Select(room => room.Id));
        Assert.Equal(3, level.Portals.Count(portal => portal.Door is not null));
        Assert.Single(level.Portals, portal => portal.Door is { Locked: true });
        DeviceDef reader = level.Devices.Single(device => device.Kind == DeviceKind.CardReader);
        Assert.Equal("corridor", reader.Room);
        Assert.Equal(new System.Numerics.Vector2(17f, 4.15f), reader.Door);
        string camera = level.Devices.Single(device => device.Kind == DeviceKind.Camera).Id;
        Assert.Equal([camera], level.Devices.Single(device => device.Kind == DeviceKind.BreakerBox).Links);
        Assert.Equal(2, level.Figures.Single().Guard!.Route!.Length);
    }

    [Fact]
    public void TheFileInTheRepository_IsWhatTheRecipeMakes()
    {
        Assert.True(File.Exists(ExampleFile), $"{ExampleFile} is missing. Write it with: .\\dev.ps1 levels");

        string onDisk = File.ReadAllText(ExampleFile).Replace("\r\n", "\n", StringComparison.Ordinal);
        string fromRecipe = LevelJson.Write(ExampleLevel.Build()).Replace("\r\n", "\n", StringComparison.Ordinal);

        Assert.True(onDisk == fromRecipe, "assets/levels/custom/example.json is out of step with ExampleLevel. Bring it back with: .\\dev.ps1 levels");
    }

    [Fact]
    public void TheExample_IsPlayed_TheGuardWalksHisPatrol_AndTheVaultStaysShutWithoutTheCard()
    {
        Level level = Level.Build(ExampleLevel.Build());
        GameSim sim = GameSim.AtPad(level, LevelCheck.StartPad, difficulty: Difficulty.Find("agent"));
        System.Numerics.Vector3 guardAtStart = sim.Figures.States[sim.Guards.All[0].Figure].Position;

        for (int step = 0; step < 60 * 20; step++)
        {
            sim.Step(PlayerCommand.Idle, 1f / 60f);
        }

        // Twenty seconds on: the player is still standing in the yard, the guard has gone somewhere, and the
        // vault's door has not moved.
        Assert.Equal("yard", level.Rooms[sim.Player.Room].Def.Id);
        Assert.True(System.Numerics.Vector3.Distance(guardAtStart, sim.Figures.States[sim.Guards.All[0].Figure].Position) > 1f, "The guard never left his post.");
        int vaultDoor = SilverSight.Sim.Gear.Devices.DoorNear(level, new System.Numerics.Vector2(17f, 4.15f));
        Assert.Equal(0f, sim.State.DoorOpen[vaultDoor]);
    }
}
