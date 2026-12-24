using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Levels;

/// <summary>
/// What the second hostile review of SAFEHOUSE found broken (25 Dec 2026), each as a test that failed
/// before its fix: a bar that could shut you out with nobody able to move it; a charge that blasted
/// through the wall it was fixed to; men in the street who could be shot from a window and could not
/// answer; and two watchers who were scenery.
/// </summary>
public sealed class SafehouseReviewTests
{
    private const float Step = 1f / 60f;

    private static Level Build() => Bays.BuildRig(Safehouse.Bay, RigTime.Night, -1, []);

    private static GameSim At(Level level, Vector3 where, string difficulty = "agent")
    {
        GameSim sim = Bays.NewSimAt(level, Safehouse.Bay, Difficulty.Find(difficulty), where, 0f);
        sim.Guards.Frozen = true;
        return sim;
    }

    private static void Run(GameSim sim, float seconds, CommandButtons hold = CommandButtons.None)
    {
        for (int i = 0; i < seconds * 60f; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = hold }, Step);
        }
    }

    private static void Face(GameSim sim, Vector3 point)
    {
        Vector3 to = point - sim.Player.Eye;
        float yaw = MathF.Atan2(-to.X, -to.Z), pitch = MathF.Atan2(to.Y, new Vector2(to.X, to.Z).Length());
        sim.Step(PlayerCommand.Idle with { LookYaw = MathF.IEEERemainder(yaw - sim.Player.Yaw, MathF.Tau), LookPitch = pitch - sim.Player.Pitch }, Step);
    }

    private static int IndexOf(Level level, string id) => Enumerable.Range(0, level.Def.Devices.Count).First(i => level.Def.Devices[i].Id == id);

    /// <summary>A place to stand in a bar's own room, a pace from it towards the middle of the room.</summary>
    private static Vector3 BesideBar(Level level, DeviceDef bar)
    {
        Room room = level.Rooms[level.RoomIndex(bar.Room)];
        Vector2 middle = Vector2.Zero;
        foreach (Vector2 corner in room.Def.Outline)
        {
            middle += corner / room.Def.Outline.Length;
        }

        Vector2 at = new(bar.Position.X, bar.Position.Z);
        Vector2 stand = at + Vector2.Normalize(middle - at) * 0.9f;
        return new Vector3(stand.X, room.Def.FloorY, stand.Y);
    }

    [Fact]
    public void EveryBar_DropsOnlyAcrossAShutDoor_FromItsOwnRoom_SoYouCannotStepThroughAndLeaveItBarredBehindYou()
    {
        Level level = Build();
        DeviceDef[] bars = [.. level.Def.Devices.Where(device => device.Kind == DeviceKind.DoorBar)];
        Assert.Equal(11, bars.Length);
        foreach (DeviceDef bar in bars)
        {
            GameSim sim = At(level, BesideBar(level, bar));
            int door = sim.Devices.Status[IndexOf(level, bar.Id)].Door;
            Face(sim, bar.Position);
            Run(sim, 0.1f);
            Assert.True(sim.Devices.Prompt.Text == "BAR THE DOOR", $"'{bar.Id}': from beside it the prompt was '{sim.Devices.Prompt.Text}'.");

            // Open the door: the bar will not drop across it, however long Use is held.
            sim.Doors.Use(door, sim.Events);
            Run(sim, 0.2f);
            Assert.Equal("SHUT THE DOOR FIRST", sim.Devices.Prompt.Text);
            Run(sim, 0.4f, CommandButtons.Use);
            Assert.False(sim.State.DoorBarred[door], $"'{bar.Id}' dropped across an open door.");

            // Shut, it drops; and whoever dropped it is in the bar's own room, on the bar's side.
            for (int i = 0; i < 60 * 12 && sim.Doors.Phase(door) != DoorPhase.Closed; i++)
            {
                if (sim.Doors.Phase(door) == DoorPhase.Open)
                {
                    sim.Doors.Use(door, sim.Events);
                }

                sim.Step(PlayerCommand.Idle, Step);
            }

            Assert.Equal(DoorPhase.Closed, sim.Doors.Phase(door));
            Run(sim, Devices.BarSeconds + 0.3f, CommandButtons.Use);
            Assert.True(sim.State.DoorBarred[door], $"'{bar.Id}' did not drop across its shut door.");
            Assert.Equal(bar.Room, level.Rooms[sim.Player.Room].Def.Id);
        }
    }

    [Fact]
    public void WithEveryDoorBarred_AndTheAttackersWhereverTheyMayBe_TheSiegeStillEnds()
    {
        // Fails without the fixes: with the clock stopped by any barred door, and men on a bar's own
        // side able neither to force nor to lift it, the reviewer's run was not over at 900 seconds.
        Level level = Build();
        GameSim sim = Bays.NewSimAt(level, Safehouse.Bay, Difficulty.Agent, new Vector3(7.8f, Safehouse.FloorY(Safehouse.Top), 3f), 0f);
        foreach (DeviceDef bar in level.Def.Devices.Where(device => device.Kind == DeviceKind.DoorBar))
        {
            sim.State.DoorBarred[sim.Devices.Status[IndexOf(level, bar.Id)].Door] = true;
        }

        for (int i = 0; i < 60 * 500 && !sim.SiegeOver; i++)
        {
            sim.Vitals.Heal(100f);
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.True(sim.SiegeOver, $"Not over at {sim.SiegeSeconds:0} s with {sim.State.DoorBarred.Count(barred => barred)} doors still barred.");
    }

    [Fact]
    public void AManOnTheBarsOwnSide_LiftsIt()
    {
        Level level = Build();
        DeviceDef bar = level.Def.Devices.First(device => device.Id == Safehouse.Bar("west", 1));
        float y = Safehouse.FloorY(1);
        GameSim sim = At(level, new Vector3(1.8f, y, 3f));
        int door = sim.Devices.Status[IndexOf(level, bar.Id)].Door;
        sim.State.DoorBarred[door] = true;
        sim.Guards.SendWave(SiegeDef.FirstWave, new Vector3(4.9f, y, 3f), level.RoomIndex(bar.Room), sim.Events);
        GuardState man = sim.Guards.All.First(guard => guard.Wave == SiegeDef.FirstWave);
        sim.Figures.Place(man.Figure, new Vector3(4.9f, y, 3f), 0f, level.RoomIndex(bar.Room));
        Run(sim, GameSim.BarLiftSeconds + 0.5f);
        Assert.False(sim.State.DoorBarred[door]);
        Assert.Equal(0, sim.Devices.BarsBroken);
        Assert.Contains("THEY HAVE LIFTED A BAR", sim.Messages);
    }

    [Fact]
    public void AChargeByALandingDoor_DoesNotTripOrBlastThroughTheWallItIsOn_AndTheCaretakerIsNotTouched()
    {
        // Fails without the fix: a man inside the flat a metre from the charge, door shut, set it off
        // and died of it; the caretaker lost 45 through two walls every time.
        Level level = Build();
        DeviceDef spot = level.Def.Devices.First(device => device.Id == Safehouse.ChargeSpot(1, west: false));
        float y = Safehouse.FloorY(1);
        Room landing = level.Rooms[level.RoomIndex(spot.Room)];
        Vector2 middle = Vector2.Zero;
        foreach (Vector2 corner in landing.Def.Outline)
        {
            middle += corner / landing.Def.Outline.Length;
        }

        Vector2 on = new(spot.Position.X, spot.Position.Z);
        Vector2 intoRoom = Vector2.Normalize(new Vector2(middle.X - on.X, 0f));
        Vector2 stand = on + intoRoom * 0.9f;
        GameSim sim = At(level, new Vector3(stand.X, y, stand.Y));
        Face(sim, spot.Position);
        Run(sim, Devices.PlantSeconds + 0.3f, CommandButtons.Use);
        int index = IndexOf(level, spot.Id);
        Assert.True(sim.Devices.Status[index].Planted, $"The charge was not set from {sim.Player.Position} in {level.Rooms[sim.Player.Room].Def.Id}.");
        int caretaker = Enumerable.Range(0, level.Figures.Count).First(i => level.Figures[i].Def.Id == Safehouse.Caretaker);
        float before = sim.Figures.States[caretaker].Health;

        // A man in the flat, the other side of the wall the charge is on, a metre from it.
        Vector2 behind = on - intoRoom * 1f;
        int flat = level.FindRoom(new Vector3(behind.X, y + 1f, behind.Y), -1);
        Assert.True(flat >= 0 && flat != level.RoomIndex(spot.Room), "There should be a room behind the charge's wall.");
        sim.Guards.SendWave(SiegeDef.FirstWave, sim.Player.Position, sim.Player.Room, sim.Events);
        GuardState[] men = [.. sim.Guards.All.Where(guard => guard.Wave == SiegeDef.FirstWave).Take(2)];
        sim.Figures.Place(men[0].Figure, new Vector3(behind.X, y, behind.Y), 0f, flat);
        Run(sim, Devices.TripArmSeconds + 2f);
        Assert.NotEqual(DeviceState.Broken, sim.Devices.Status[index].State);

        // The second comes onto the landing, and that is what it was waiting for. The first, behind the
        // wall, and the caretaker in his back room, feel nothing; the player a pace from it does.
        float mine = sim.Vitals.Health, behindWall = sim.Figures.States[men[0].Figure].Health;
        sim.Figures.Place(men[1].Figure, new Vector3(stand.X, y, stand.Y + 1.2f), 0f, level.RoomIndex(spot.Room));
        Run(sim, 0.4f);
        Assert.Equal(DeviceState.Broken, sim.Devices.Status[index].State);
        Assert.True(sim.Figures.States[men[1].Figure].IsDown);
        Assert.False(sim.Figures.States[men[0].Figure].IsDown);
        Assert.Equal(behindWall, sim.Figures.States[men[0].Figure].Health);
        Assert.Equal(before, sim.Figures.States[caretaker].Health);
        Assert.True(sim.Vitals.Health < mine);
    }

    [Fact]
    public void FromAWindow_YouCannotShootTheMenInTheStreet_AndTheyCannotSeeYou_ItIsNeitherWay()
    {
        // Fails without the rule: aimed pistol fire from a first floor window killed a man below who
        // had no line of sight back.
        Level level = Build();
        GameSim sim = At(level, new Vector3(5.9f, Safehouse.FloorY(1), 0.7f));
        GuardState watcher = sim.Guards.All.First(guard => guard.Id == "street.1");
        FigureState body = sim.Figures.States[watcher.Figure];
        Vector3 chest = body.Position + Vector3.UnitY * 1.2f;
        Assert.False(level.HasLineOfSight(sim.State, chest + Vector3.UnitY * 0.4f, sim.Player.Eye, body.Room));
        Assert.False(level.HasLineOfSight(sim.State, sim.Player.Eye, chest, sim.Player.Room));

        float whole = body.Health;
        Run(sim, 1f);
        Assert.Equal(WeaponPhase.Ready, sim.Weapons.Phase);
        int rounds = sim.Weapons.Current!.Magazine;
        for (int shot = 0; shot < 10; shot++)
        {
            Face(sim, chest);
            sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Fire }, Step);
            Run(sim, 0.4f);
        }

        Assert.True(sim.Weapons.Current.Magazine < rounds, "No round was fired.");
        Assert.Equal(whole, body.Health);
        Assert.Equal(0, sim.SiegeWavesOut);
        Assert.DoesNotContain("THEY HAVE SEEN YOU", sim.Messages);

        // The same pistol, the same man, with him in the room: it works as it always did.
        sim.Figures.Place(watcher.Figure, new Vector3(8.5f, Safehouse.FloorY(1), 3.5f), 0f, sim.Player.Room);
        for (int shot = 0; shot < 6 && !body.IsDown; shot++)
        {
            Face(sim, body.Position + Vector3.UnitY * 1.2f);
            sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Fire }, Step);
            Run(sim, 0.4f);
        }

        Assert.True(body.Health < whole);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheTwoMenInTheStreet_AreNotScenery_SeenByThemOrShootingOne_BringsTheFirstLotAtOnce(bool shootOne)
    {
        // Fails without the rule: the reviewer stood three metres in front of them for twelve seconds,
        // then shot one dead, and neither moved.
        Level level = Build();
        GameSim sim = shootOne
            ? Bays.NewSimAt(level, Safehouse.Bay, Difficulty.Agent, new Vector3(8f, 0f, 2.6f), MathF.PI)
            : Bays.NewSimAt(level, Safehouse.Bay, Difficulty.Agent, new Vector3(12f, 0f, -3f), MathF.PI);
        GuardState[] watchers = [.. sim.Guards.All.Where(guard => guard.Id is "street.1" or "street.2")];
        Assert.Equal(Safehouse.StreetWatchers, watchers.Length);
        Assert.All(watchers, watcher => Assert.False(sim.Figures.States[watcher.Figure].Absent));
        if (shootOne)
        {
            // Indoors with the street door shut they have not seen you; ten seconds, and nothing.
            Run(sim, 10f);
            Assert.Equal(0, sim.SiegeWavesOut);
            sim.Figures.Hurt(watchers[0].Figure, 30f, sim.Seconds, sim.Events);
        }

        Run(sim, 1f);
        Assert.Contains("THEY HAVE SEEN YOU", sim.Messages);
        Assert.Equal(1, sim.SiegeWavesOut);
        Assert.All(watchers.Where(watcher => !sim.Figures.States[watcher.Figure].IsDown), watcher => Assert.NotEqual(GuardMind.Reserve, watcher.Mind));
    }

    [Fact]
    public void TheHouseGunsSayWhatTheyAre_AndNobodyStandsInsideTheirFurniture()
    {
        Level level = Build();
        ItemDef[] guns = [.. level.Def.Items.Where(item => item.Kind == ItemKind.Weapon)];
        Assert.Equal(2, guns.Length);
        Assert.All(guns, gun => Assert.NotNull(Arsenal.Find(gun.Weapon ?? string.Empty)));

        // Walk onto the rifle: the message names it.
        ItemDef rifle = guns.First(gun => gun.Id == "safehouse.rifle");
        GameSim sim = At(level, rifle.Position + new Vector3(0f, 0f, -0.2f));
        Run(sim, 0.5f);
        Assert.Contains("TAKEN: " + Arsenal.Find(rifle.Weapon!)!.Name, sim.Messages);
        Assert.DoesNotContain("DEAD DROP", sim.Messages);

        // The widow stood inside her armchair. Nobody on their feet stands inside a solid thing.
        foreach (Figure figure in level.Figures.Where(figure => figure.Def.Role == FigureRole.Civilian && figure.Def.Clip != "sit"))
        {
            Vector3 at = figure.Def.Position;
            foreach (Prop prop in level.Props.Where(prop => !prop.Def.Scenery && prop.Room == level.RoomIndex(figure.Def.Room)))
            {
                bool inside = at.X > prop.Def.Min.X && at.X < prop.Def.Max.X && at.Z > prop.Def.Min.Z && at.Z < prop.Def.Max.Z
                    && prop.Def.Min.Y < at.Y + 1.5f && prop.Def.Max.Y > at.Y + 0.1f;
                Assert.False(inside, $"'{figure.Def.Id}' stands inside '{prop.Def.Id}'.");
            }
        }
    }
}