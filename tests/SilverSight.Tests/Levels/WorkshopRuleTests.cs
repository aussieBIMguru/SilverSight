using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using Xunit.Abstractions;
using static SilverSight.Tests.Levels.WorkshopTests;

namespace SilverSight.Tests.Levels;

/// <summary>
/// WORKSHOP's own rules (R32), one test each: the four traps (carried to a marked place, set by holding
/// Use, armed after a moment, sprung once by whoever steps into them), the bars, the waves, the ground
/// that is lost if they get inside, the clock that waits while you are away, Quill's gun, his leaving,
/// the back gate, Marsh's word, and the trains.
/// </summary>
public sealed class WorkshopRuleTests(ITestOutputHelper output)
{
    private static int FigureOf(Level level, string id) => Enumerable.Range(0, level.Figures.Count).First(i => level.Figures[i].Def.Id == id);

    private static int TrapOf(Level level, string id) => Enumerable.Range(0, level.Def.Traps.Count).First(i => level.Def.Traps[i].Id == id);

    /// <summary>Stands the player at a trap's place with what it wants in their pockets, and sets it.</summary>
    private static GameSim SetAt(Level level, string spot, string item, Vector3 stand, string difficulty = "agent")
    {
        GameSim sim = At(level, stand, 0f, difficulty);
        sim.Devices.Give(ItemKind.Quest, key: item);
        Face(sim, Device(level, spot).Position);
        Run(sim, Devices.TrapSetSeconds + 0.3f, CommandButtons.Use);
        Run(sim, 0.1f);
        Assert.True(sim.Devices.Status[IndexOf(level, spot)].Opened, $"'{spot}' was not set from {stand}: the prompt was '{sim.Devices.Prompt.Text}'.");
        Assert.DoesNotContain(item, sim.Devices.Quest);
        return sim;
    }

    [Fact]
    public void EachGadget_LiesOnItsBench_AndItsPlaceAsksForItByName()
    {
        Level level = Build();
        (string Item, string Spot, string Needs)[] all =
        [
            (Workshop.Kettle, Workshop.KettleSpot, "NEEDS THE TRAVELLING KETTLE"), (Workshop.Knocker, Workshop.KnockerSpot, "NEEDS THE DOOR KNOCKER"),
            (Workshop.Nightingale, Workshop.NightingaleSpot, "NEEDS THE NIGHTINGALE"), (Workshop.Hook, Workshop.HookSpot, "NEEDS THE OBLIGING HOOK"),
        ];
        Assert.Equal(4, level.Def.Traps.Count);
        foreach ((string item, string spot, string needs) in all)
        {
            // On a bench in the shop, within reach of someone stood at the bench.
            ItemDef lying = level.Def.Items.Single(thing => thing.Id == item);
            Assert.Equal(Workshop.Shop, lying.Room);
            Assert.Equal(ItemKind.Quest, lying.Kind);

            // Its place, come to empty-handed, says what to fetch; nothing is set.
            DeviceDef place = Device(level, spot);
            Assert.Equal(DeviceKind.TrapSpot, place.Kind);
            Assert.Equal(item, place.Key);
            Assert.Single(level.Def.Traps, trap => trap.Spot == spot);
            Vector3 stand = StandAt(level, place);
            GameSim sim = At(level, stand, 0f);
            Face(sim, place.Position);
            Run(sim, 0.1f);
            Assert.Equal(needs, sim.Devices.Prompt.Text);
            Run(sim, Devices.TrapSetSeconds + 0.5f, CommandButtons.Use);
            Assert.False(sim.Devices.Status[IndexOf(level, spot)].Opened);
            Assert.Equal(0, sim.Devices.TrapsSet);
        }
    }

    /// <summary>A place to stand to work a device: a pace out from the wall it is on, into its room.</summary>
    private static Vector3 StandAt(Level level, DeviceDef device)
    {
        Room room = level.Rooms[level.RoomIndex(device.Room)];
        Vector2 at = new(device.Position.X, device.Position.Z), towards = Vector2.Normalize(room.Centre - at);

        // Square to the nearer wall: the device is on one, and the room's middle may be a long way along it.
        Vector2 step = MathF.Abs(towards.X) > MathF.Abs(towards.Y) ? new Vector2(MathF.Sign(towards.X), 0f) : new Vector2(0f, MathF.Sign(towards.Y));
        foreach (Vector2 way in (Vector2[])[step, new Vector2(step.Y, step.X), -new Vector2(step.Y, step.X)])
        {
            Vector2 stand = at + way * 0.9f;
            if (level.FindRoom(new Vector3(stand.X, room.Def.FloorY + 0.5f, stand.Y), -1) == room.Index)
            {
                return new Vector3(stand.X, room.Def.FloorY, stand.Y);
            }
        }

        return new Vector3(at.X, room.Def.FloorY, at.Y);
    }

    [Fact]
    public void TheKettle_HungInTheRangeDoor_ScaldsWhoeverComesIn_AndFillsTheRangeWithSteam_Once()
    {
        Level level = Build();
        GameSim sim = SetAt(level, Workshop.KettleSpot, Workshop.Kettle, StandAt(level, Device(level, Workshop.KettleSpot)));
        Assert.Contains("THE KETTLE IS SET: STEAM FOR WHOEVER COMES IN BY THE RANGE DOOR", sim.Messages);
        int range = level.RoomIndex(Workshop.Range), trap = TrapOf(level, "trap.kettle");
        Assert.True(sim.IsTrapSet(trap));

        // It waits. Then a man comes to the range's yard door.
        Run(sim, 4f);
        Assert.False(sim.IsTrapSprung(trap));
        Assert.Equal(0f, sim.State.Steam[range]);
        GuardState man = Put(sim, 0, new Vector3(Workshop.RangeDoor.X, 0f, Workshop.YardZ0 + 0.8f), Workshop.YardMain);
        float before = sim.Figures.States[man.Figure].Health;
        Run(sim, 0.2f);
        Assert.True(sim.IsTrapSprung(trap));
        Assert.Contains("THE KETTLE HAS GONE OFF IN THE RANGE DOOR", sim.Messages);
        Assert.True(sim.State.Steam[range] > 20f, "The range is not full of steam.");
        Assert.True(sim.Figures.States[man.Figure].Health < before || sim.Figures.States[man.Figure].IsDown, "He was not scalded.");
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.TrapSprung && e.Detail == (int)TrapKind.Steam);

        // Once. The next man through gets nothing.
        GuardState next = sim.Guards.All.First(guard => guard.Wave == SiegeDef.FirstWave && guard != man);
        float full = sim.Figures.States[next.Figure].Health;
        sim.Figures.Place(next.Figure, new Vector3(Workshop.RangeDoor.X, 0f, Workshop.YardZ0 + 0.8f), 0f, level.RoomIndex(Workshop.YardMain));
        Run(sim, 1f);
        Assert.Equal(1, sim.TrapsSprung);
        Assert.Equal(full, sim.Figures.States[next.Figure].Health);
    }

    [Fact]
    public void TheDoorKnocker_SetAtTheGate_GoesOffUnderWhoeverComesThroughIt()
    {
        Level level = Build();
        GameSim sim = SetAt(level, Workshop.KnockerSpot, Workshop.Knocker, StandAt(level, Device(level, Workshop.KnockerSpot)));
        sim.Player.Place(level, new Vector3(5.5f, 0f, 20f), 0f);
        Run(sim, 3f);
        Assert.Equal(0, sim.Explosions);
        GuardState man = Put(sim, 0, new Vector3(Workshop.StreetGate.X, 0f, Workshop.YardZ1 - 0.9f), Workshop.YardSouth);
        Run(sim, 0.2f);
        Assert.True(sim.IsTrapSprung(TrapOf(level, "trap.knocker")));
        Assert.True(sim.Explosions >= 1);
        Assert.True(sim.Figures.States[man.Figure].IsDown, "The man in the gateway is still on his feet.");
        Assert.True(sim.DownedByTraps >= 1);
        Assert.False(sim.PlayerDead);
    }

    [Fact]
    public void TheNightingale_AtTheFootOfTheCoalStage_PutsDownEveryoneWhoCanSeeIt_AndNobodyWhoCannot()
    {
        Level level = Build();
        GameSim sim = SetAt(level, Workshop.NightingaleSpot, Workshop.Nightingale, StandAt(level, Device(level, Workshop.NightingaleSpot)));
        Run(sim, 3f);

        // Wave two comes over the wall: one at the foot of the stage, one half way down it, one still in the lot.
        sim.Guards.SendWave(SiegeDef.FirstWave + 1, sim.Player.Position, sim.Player.Room, sim.Events);
        GuardState[] men = [.. sim.Guards.All.Where(guard => guard.Wave == SiegeDef.FirstWave + 1)];
        Assert.Equal(Workshop.Waves[1].Wall, men.Length);
        sim.Figures.Place(men[1].Figure, new Vector3(-6.2f, 1.25f, 17.8f), 0f, level.RoomIndex("stage.5"));
        sim.Figures.Place(men[0].Figure, new Vector3(-3.4f, 0f, 17.8f), 0f, level.RoomIndex(Workshop.YardMain));
        Run(sim, 0.2f);
        Assert.True(sim.IsTrapSprung(TrapOf(level, "trap.nightingale")));
        Assert.True(sim.Figures.States[men[0].Figure].KnockedOut, "The man at the foot of the stage is not out.");
        Assert.True(sim.Figures.States[men[1].Figure].KnockedOut, "The man on the stage is not out.");
        Assert.False(sim.Figures.States[men[2].Figure].IsDown, "A man in the lot, behind the wall, went down.");
        Assert.True(sim.Figures.States[men[0].Figure].IsAlive);
        Assert.Equal(2, sim.DownedByTraps);
    }

    [Fact]
    public void TheHook_FittedInTheLoft_DropsTheHoistsLoadOnWhoeverIsAtTheDoors()
    {
        Level level = Build();
        DeviceDef spot = Device(level, Workshop.HookSpot);
        Assert.Equal(Workshop.Loft, spot.Room);
        GameSim sim = SetAt(level, Workshop.HookSpot, Workshop.Hook, new Vector3(spot.Position.X, Workshop.LoftY, spot.Position.Z - 0.9f));
        int load = Enumerable.Range(0, level.Props.Count).First(i => level.Props[i].Def.Id == Workshop.HoistLoad);
        Run(sim, 3f);
        Assert.False(sim.State.PropGone[load]);
        GuardState man = Put(sim, 0, new Vector3(Workshop.MainDoor.X, 0f, Workshop.YardZ0 + 1f), Workshop.YardMain);
        Run(sim, 0.2f);
        Assert.True(sim.IsTrapSprung(TrapOf(level, "trap.hook")));
        Assert.True(sim.State.PropGone[load], "The load is still on the hoist.");
        Assert.True(sim.Figures.States[man.Figure].IsDown);
        Assert.Contains("THE HOOK HAS LET GO", sim.Messages);
    }

    [Fact]
    public void ATrap_TakesTwoSecondsToArm_SoItDoesNotGoOffInTheHandsThatSetIt()
    {
        Level level = Build();
        DeviceDef spot = Device(level, Workshop.KnockerSpot);
        GameSim sim = At(level, StandAt(level, spot), 0f);
        sim.Devices.Give(ItemKind.Quest, key: Workshop.Knocker);
        Put(sim, 0, new Vector3(Workshop.StreetGate.X, 0f, Workshop.YardZ1 + 1f), Workshop.Street);
        Face(sim, spot.Position);
        Run(sim, Devices.TrapSetSeconds + 0.1f, CommandButtons.Use);
        Assert.True(sim.IsTrapSet(TrapOf(level, "trap.knocker")));
        Run(sim, level.Def.Traps[TrapOf(level, "trap.knocker")].ArmSeconds - 0.6f);
        Assert.Equal(0, sim.TrapsSprung);
        Run(sim, 1f);
        Assert.Equal(1, sim.TrapsSprung);
    }

    [Fact]
    public void TwoBars_EachBarsTheArchDoorBesideIt_FromInside_AndTheStreetGateHasNone()
    {
        Level level = Build();
        (string Bar, Vector2 Door)[] bars = [(Workshop.MainBar, Workshop.MainDoor), (Workshop.RangeBar, Workshop.RangeDoor)];
        Assert.Equal(bars.Length, level.Def.Devices.Count(device => device.Kind == DeviceKind.DoorBar));
        foreach ((string id, Vector2 at) in bars)
        {
            DeviceDef bar = Device(level, id);
            GameSim sim = At(level, StandAt(level, bar), 0f);
            int door = Devices.DoorNear(level, at);
            Assert.Equal(door, sim.Devices.Status[IndexOf(level, id)].Door);
            Face(sim, bar.Position);
            Run(sim, 0.1f);
            Assert.Equal("BAR THE DOOR", sim.Devices.Prompt.Text);
            Run(sim, Devices.BarSeconds + 0.2f, CommandButtons.Use);
            Assert.True(sim.State.DoorBarred[door], $"'{id}' did not bar its door.");
        }
    }

    [Fact]
    public void FiveWaves_ComeCloseTogether_ByTheGateAndOverTheWall_AndWaitWhereTheyCannotBeSeen()
    {
        Level level = Build();
        GameSim sim = At(level, new Vector3(5.5f, 0f, 14f), 0f);
        int Present() => sim.Guards.All.Count(guard => guard.Wave >= SiegeDef.FirstWave && guard.Wave < Workshop.PartyLast && !sim.Figures.States[guard.Figure].Absent);
        int[] size = [.. Workshop.Waves.Select(wave => wave.Gate + wave.Wall)];
        Assert.Equal(5, size.Length);
        Assert.Equal(26, size.Sum());
        Assert.Equal(size.Sum() + 2, sim.Guards.All.Count);
        Assert.Equal(0, Present());

        // Every one of them waits round the street's corner or in the lot beyond the wall.
        Assert.All(level.Def.Figures.Where(figure => figure.Guard is not null), figure =>
        {
            Assert.True(figure.Guard!.Hidden);
            Assert.Contains(figure.Room, (string[])[Workshop.StreetCorner, Workshop.Lot]);
        });

        // No gap between waves is longer than forty seconds: SAFEHOUSE's sixty-five were mostly waiting.
        Assert.True(Workshop.WaveGapSeconds <= 40f && Workshop.FirstWaveSeconds <= 30f);
        int expected = 0;
        for (int wave = 0; wave < size.Length; wave++)
        {
            Run(sim, (wave == 0 ? Workshop.FirstWaveSeconds : Workshop.WaveGapSeconds) - (wave == 0 ? 1f : 2f));
            Assert.Equal(wave, sim.SiegeWavesOut);
            Assert.Contains(Workshop.Siege.Warnings[wave], sim.Messages);
            Run(sim, 2f);
            expected += size[wave];
            Assert.Equal(wave + 1, sim.SiegeWavesOut);
            Assert.Equal(expected, Present());
            Assert.Contains(Workshop.Siege.Calls[wave], sim.Messages);
        }

        Assert.False(sim.SiegeOver);
        Run(sim, Workshop.OverSeconds + 1f);
        Assert.True(sim.SiegeOver);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("hold"));
        output.WriteLine($"Called off at {sim.SiegeSeconds:0} s with nobody put down.");
        Assert.True(sim.SiegeSeconds <= level.Def.Mission!.TargetSeconds);
    }

    [Theory]
    [InlineData("agent", false)]
    [InlineData("secret", false)]
    [InlineData("covert", true)]
    public void OneOfThemInsideTheArch_ForFiveSeconds_LosesItsGround_EvenWithYouInIt_WhichOnlyCovertMinds(string difficulty, bool fails)
    {
        Level level = Build();
        GameSim sim = At(level, new Vector3(2f, 0f, 3f), 0f, difficulty);

        // A man in the yard loses nothing, however long he stands there.
        GuardState man = Put(sim, 0, new Vector3(8f, 0f, 24f), Workshop.YardMain);
        Run(sim, Workshop.InsideSeconds * 3f);
        Assert.Equal(0, sim.FloorsLost);

        // In the shop, with you in it, he does.
        sim.Figures.Place(man.Figure, new Vector3(8f, 0f, 8f), 0f, level.RoomIndex(Workshop.Shop));
        Run(sim, Workshop.InsideSeconds - 0.5f);
        Assert.Equal(0, sim.FloorsLost);
        Assert.Contains("THEY HOLD THE ARCH: DRIVE THEM OUT", sim.Messages);
        Run(sim, 1f);
        Assert.Equal(1, sim.FloorsLost);
        Assert.Contains("THEY ARE IN THE ARCH: ITS GROUND IS LOST", sim.Messages);
        Assert.Equal(fails, sim.Mission.StateOf("ground") == ObjectiveState.Failed);
        if (fails)
        {
            // What failed, and why, stays to be read.
            Assert.Equal("LET NONE OF THEM INSIDE THE ARCH: THE RULE WAS BROKEN", sim.Mission.FailedBecause);
        }
    }

    [Fact]
    public void OneOfThemPutOutOfTheArchInTime_LosesNothing()
    {
        Level level = Build();
        GameSim sim = At(level, new Vector3(2f, 0f, 3f), 0f, "covert");
        GuardState man = Put(sim, 0, new Vector3(8f, 0f, 8f), Workshop.Shop);
        Run(sim, Workshop.InsideSeconds - 1f);
        sim.Figures.Hurt(man.Figure, 1000f, sim.Seconds, sim.Events);
        Run(sim, Workshop.InsideSeconds * 2f);
        Assert.Equal(0, sim.FloorsLost);
        Assert.NotEqual(ObjectiveState.Failed, sim.Mission.StateOf("ground"));
    }

    [Theory]
    [InlineData(Workshop.Street, 6f, 42f)]
    [InlineData(Workshop.Lot, -14f, 20f)]
    public void TheArchIsNotHeldFromTheStreetOrTheLot_TheClockWaits(string room, float x, float z)
    {
        Level level = Build();
        float y = room == Workshop.Lot ? Workshop.StageTop : 0f;
        GameSim sim = At(level, new Vector3(x, y, z), 0f);
        Assert.Equal(room, level.Rooms[sim.Player.Room].Def.Id);
        Run(sim, Workshop.FirstWaveSeconds + Workshop.WaveGapSeconds * (Workshop.Waves.Length - 1) + Workshop.OverSeconds + 20f);
        Assert.True(sim.AwayFromThePlace);
        Assert.Contains("THE ARCH IS NOT HELD FROM OUT HERE", sim.Messages);
        Assert.True(sim.SiegeSeconds < 1f);
        Assert.Equal(0, sim.SiegeWavesOut);
        Assert.False(sim.SiegeOver);
    }

    [Fact]
    public void YouArriveWithNothing_AndQuillHandsYouAGun_WithAWordAboutPemberton()
    {
        Level level = Build();
        GameSim sim = Bays.NewSim(level, Workshop.Bay, Difficulty.Agent);
        sim.Guards.Frozen = true;
        Assert.Empty(sim.Weapons.Slots);
        Assert.Equal(Workshop.Front, level.Rooms[sim.Player.Room].Def.Id);
        Run(sim, 0.5f);
        Assert.False(sim.HandedOver(0));

        // Walk up the shop to him.
        Vector3 quill = sim.Figures.States[FigureOf(level, Workshop.Quill)].Position;
        sim.Player.Place(level, quill + new Vector3(-1.5f, 0f, 1.5f), 0f);
        Face(sim, quill);
        Run(sim, 0.3f);
        Assert.True(sim.HandedOver(0));
        Assert.Contains("harrow12", sim.Weapons.Slots.Select(slot => slot.Definition.Id));
        Assert.Contains(sim.Guards.Spoken, line => line.Text == Workshop.QuillLine && line.Story);
        Assert.Contains("Pemberton", Workshop.QuillLine);
        sim.Guards.Spoken.Clear();
        Run(sim, 6.5f);
        Assert.Contains(sim.Guards.Spoken, line => line.Text == Workshop.QuillThen);
    }

    [Fact]
    public void TheBackGateIsShutToEveryone_UntilQuillHasPacked_ThenHeGoesToTheCar_AndMarshSaysWhereElleryWent()
    {
        Level level = Build();
        GameSim sim = At(level, new Vector3(18.6f, 0f, 24f), 0f);
        int gate = Devices.DoorNear(level, Workshop.BackGate), quill = FigureOf(level, Workshop.Quill);
        Assert.True(sim.State.DoorLocked[gate]);
        Assert.False(sim.Devices.MayOpen(gate, sim.Player.Room, new Vector2(18.6f, 24f), out string why));
        Assert.Equal("LOCKED", why);

        // Nobody comes (they are held still, and none is sent by hand): the clock runs out.
        sim.Guards.Frozen = false;
        foreach (GuardState guard in sim.Guards.All)
        {
            guard.Wave = 99;
        }

        Run(sim, Workshop.FirstWaveSeconds + Workshop.WaveGapSeconds * (Workshop.Waves.Length - 1) + 3f);
        Assert.True(sim.SiegeOver);
        Assert.False(sim.State.DoorLocked[gate]);
        Assert.Contains("A CAR AT THE BACK GATE", sim.Messages);
        Assert.Equal(1, sim.LeaversSent);
        Assert.Contains(sim.Guards.Spoken, line => line.Text == Workshop.QuillLeaves);

        // He makes his own way to the car, by the gate, and is gone; nobody counts him as a hostage.
        for (int i = 0; i < 60 * 60 && !sim.People.IsOut(quill); i++)
        {
            sim.Step(PlayerCommand.Idle, 1f / 60f);
        }

        Assert.True(sim.People.IsOut(quill), $"Quill is at {sim.Figures.States[quill].Position} in {level.Rooms[sim.Figures.States[quill].Room].Def.Id}.");
        Assert.Equal(0, sim.People.HostagesSafe);
        Assert.DoesNotContain(sim.Messages, message => message.StartsWith("HOSTAGE", StringComparison.Ordinal));
        Assert.NotEqual(ObjectiveState.Failed, sim.Mission.StateOf("quill"));

        // Marsh is at the mouth of the lane: what she says is said on the way to the car.
        sim.Guards.Spoken.Clear();
        sim.Player.Place(level, new Vector3(22f, 0f, 24f), 0f);
        Run(sim, 0.3f);
        Assert.Contains(sim.Guards.Spoken, line => line.Text == Workshop.MarshLine && line.Story);
        Assert.Contains("warrant", Workshop.MarshLine);
        Assert.Equal(MissionOutcome.Playing, sim.Mission.Outcome);
        sim.Player.Place(level, new Vector3(Workshop.LaneCarX0 + 1.5f, 0f, 23f), 0f);
        Run(sim, 0.3f);
        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);
    }

    [Fact]
    public void IfQuillDies_TheMissionSaysSo()
    {
        Level level = Build();
        GameSim sim = At(level, new Vector3(5.5f, 0f, 14f), 0f);
        sim.Figures.Hurt(FigureOf(level, Workshop.Quill), 10000f, sim.Seconds, sim.Events);
        Run(sim, 0.2f);
        Assert.Equal(ObjectiveState.Failed, sim.Mission.StateOf("quill"));
        Assert.Equal("KEEP QUILL ALIVE: THEY ARE DEAD", sim.Mission.FailedBecause);
    }

    [Theory]
    [InlineData("agent", false)]
    [InlineData("secret", true)]
    [InlineData("covert", true)]
    public void MarshsEnvelope_IsInTheSignalCabin_AndIsAskedForFromSecretAgentUp(string difficulty, bool asked)
    {
        Level level = Build();
        ItemDef envelope = level.Def.Items.Single(item => item.Id == Workshop.Envelope);
        Assert.Equal(Workshop.Cabin, envelope.Room);
        GameSim sim = At(level, new Vector3(-5.3f, 0f, 33f), 0f, difficulty);
        Assert.Equal(asked, sim.Mission.StateOf("envelope") == ObjectiveState.Open);
        sim.Player.Place(level, new Vector3(envelope.Position.X + 0.4f, 0f, envelope.Position.Z), 0f);
        Run(sim, 0.2f);
        Assert.Contains(Workshop.Envelope, sim.Devices.Quest);
        Assert.Equal(asked, sim.Mission.StateOf("envelope") == ObjectiveState.Done);
    }

    [Fact]
    public void TheLastMansDocket_FallsWhereHeDoes_AndCanBeTaken()
    {
        Level level = Build();
        GameSim sim = At(level, new Vector3(5.5f, 0f, 20f), 0f);
        int item = Enumerable.Range(0, level.Def.Items.Count).First(i => level.Def.Items[i].Id == Workshop.Evidence);
        Assert.Equal(Workshop.Leader, level.Def.Items[item].CarriedBy);
        Assert.True(sim.Devices.ItemHeld(item));
        GuardState leader = Put(sim, Workshop.Waves.Length - 1, new Vector3(8f, 0f, 30f), Workshop.YardMain);
        Assert.Equal(Workshop.Leader, leader.Id);
        sim.Figures.Hurt(leader.Figure, 10000f, sim.Seconds, sim.Events);
        Run(sim, 1f);
        Assert.False(sim.Devices.ItemHeld(item));
        sim.Player.Place(level, sim.Devices.ItemPosition(item) with { Y = 0f }, 0f);
        Run(sim, 0.2f);
        Assert.Contains(Workshop.Evidence, sim.Devices.Quest);
    }

    [Fact]
    public void ATrainGoesOver_EveryFortyEightSeconds_AndItsCarriagesComeRoundWithIt()
    {
        Level level = Build();
        GameSim sim = At(level, new Vector3(5.5f, 0f, 25f), 0f);
        List<double> heard = [];
        for (int i = 0; i < 60 * 110; i++)
        {
            sim.Step(PlayerCommand.Idle, 1f / 60f);
            if (sim.Events.Any(e => e.Kind == SimEventKind.OverheadBegan))
            {
                heard.Add(sim.Seconds);
            }

            sim.Events.Clear();
        }

        Assert.Equal(3, heard.Count);
        Assert.InRange(heard[0], Workshop.TrainFirstSeconds - 0.1, Workshop.TrainFirstSeconds + 0.1);
        Assert.InRange(heard[1] - heard[0], Workshop.TrainEverySeconds - 0.1, Workshop.TrainEverySeconds + 0.1);

        // As each is heard, the head of the train is coming on over the yard's west wall, and it is
        // gone to the east before the sound stops.
        PassingDef passing = level.Def.Passing!;
        float headAt(double seconds) => passing.Where(Workshop.TrainHeadX, passing.Speed * seconds);
        Assert.InRange(headAt(Workshop.TrainFirstSeconds), Workshop.YardX0 - 6f, Workshop.YardX0 + 6f);
        float tail = Workshop.TrainHeadX - Workshop.Carriages * (Workshop.CarriageMetres + Workshop.CarriageGap);
        Assert.True(passing.Where(tail, passing.Speed * (Workshop.TrainFirstSeconds + Workshop.TrainSeconds)) > Workshop.YardX1);
        Assert.Equal(Workshop.Carriages, level.Def.Props.Count(prop => prop.Passing));
        Assert.True(level.Def.Overhead!.Over(Workshop.TrainFirstSeconds + 1.0));
        Assert.False(level.Def.Overhead.Over(Workshop.TrainFirstSeconds + Workshop.TrainSeconds + 1.0));
    }

    [Fact]
    public void ThereIsOneWayOut_TheLane_AndNothingElseLeadsToIt()
    {
        // The stage's gap and the street gate lead only to places that are dead ends; the lane is
        // joined to the yard by the back gate and to nothing else.
        Level level = Build();
        HashSet<int> beyond = [];
        Queue<int> queue = new([level.RoomIndex(Workshop.LaneCar)]);
        int backGate = Devices.DoorNear(level, Workshop.BackGate);
        while (queue.Count > 0)
        {
            int here = queue.Dequeue();
            if (!beyond.Add(here))
            {
                continue;
            }

            foreach (int index in level.Rooms[here].Portals)
            {
                Portal portal = level.Portals[index];
                if (portal.Door != backGate && !portal.Def.Fence)
                {
                    queue.Enqueue(portal.Other(here));
                }
            }
        }

        // Shut the back gate, and from the car you can walk to the lane and to the half of the gate's own doorway on that side.
        string[] ids = [.. beyond.Select(room => level.Rooms[room].Def.Id).Order()];
        output.WriteLine(string.Join(", ", ids));
        Assert.Contains(Workshop.Lane, ids);
        Assert.DoesNotContain(Workshop.YardMain, ids);
        Assert.DoesNotContain(Workshop.Street, ids);
        Assert.DoesNotContain(Workshop.Lot, ids);
        Assert.True(ids.Length <= 3, $"The lane reaches {ids.Length} rooms with its gate shut.");
    }
}
