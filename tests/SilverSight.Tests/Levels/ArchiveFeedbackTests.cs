using System.Numerics;
using SilverSight.Game;
using SilverSight.Game.Audio;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>
/// ARCHIVE after Gavin played it (24 Dec 2026): each thing he asked for or found wrong, as a test. The
/// card at the cage rings nothing; the grid is two upright curtains walked by timing with clear ground at
/// the cabinet; the night staff leave someone working late alone; the Nightcap, the Blinker and the
/// thrown cricket; the Chief's card; the tapes; the drop on the roof; torches; and who may not be killed.
/// </summary>
public sealed class ArchiveFeedbackTests(ITestOutputHelper output)
{
    private const float Step = 1f / 60f;
    private const float F1 = Archive.FirstY, F2 = Archive.SecondY, Below = Archive.BelowY, Floor = Archive.StacksY;
    private const float FaceNorth = 0f, FaceWest = MathF.PI / 2f, FaceEast = -MathF.PI / 2f, FaceSouth = MathF.PI;

    private static GameSim Live(Level level, string difficulty, Vector3 at, float yaw = 0f, bool guards = false)
    {
        GameSim sim = Bays.NewSimAt(level, Archive.Bay, Difficulty.Find(difficulty), at, yaw);
        sim.Devices.Paused = false;
        if (!guards)
        {
            sim.Guards.Frozen = true;
            ArchiveTests.SendGuardsAway(sim);
        }

        return sim;
    }

    private static void Run(GameSim sim, float seconds, Func<bool>? until = null)
    {
        for (int i = 0; i < seconds * 60f && until?.Invoke() != true; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }
    }

    private static int Device(Level level, string id) => Enumerable.Range(0, level.Def.Devices.Count).First(i => level.Def.Devices[i].Id == id);

    private static int Figure(Level level, string id) => Enumerable.Range(0, level.Figures.Count).First(i => level.Figures[i].Def.Id == id);

    /// <summary>Brings a carried thing to the hand and waits for it to be ready.</summary>
    private static void Draw(GameSim sim, string weapon)
    {
        int slot = sim.Weapons.SlotOf(weapon);
        Assert.True(slot >= 0, $"Not carrying {weapon}.");
        sim.Step(PlayerCommand.Idle with { SelectWeapon = slot + 1 }, Step);
        Run(sim, 1.2f, () => sim.Weapons.Phase == WeaponPhase.Ready && sim.Weapons.CurrentIndex == slot);
        Assert.Equal((slot, WeaponPhase.Ready), (sim.Weapons.CurrentIndex, sim.Weapons.Phase));
    }

    /// <summary>One press of the trigger, and a moment after it.</summary>
    private static void Trigger(GameSim sim)
    {
        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Fire }, Step);
        Run(sim, 0.1f);
    }

    [Fact]
    public void UsingTheCardAtTheCage_RingsNothing()
    {
        // Stood at the reader with the Chief's card, everything that watches switched on: the camera
        // used to look straight at this spot and ring the alarm on whoever stood at it.
        Level level = ArchiveTests.Build();
        GameSim sim = Live(level, "agent", new Vector3(16f, Floor, 5.5f), FaceSouth);
        sim.Devices.Give(ItemKind.Card, CardLevel.Red);
        int reader = Device(level, Archive.CageReader);
        ArchiveTests.Hold(sim, CommandButtons.Use, 4f, () => sim.Devices.Status[reader].Opened);
        Assert.True(sim.Devices.Status[reader].Opened, $"The card did not open the cage. Prompt: '{sim.Devices.Prompt.Text}'.");

        // Two whole sweeps of every camera, stood where the card was used.
        Run(sim, 20f);
        Assert.False(sim.Guards.AlarmOn, "The alarm rang on someone using the card at the cage.");
        Assert.Equal(0, sim.Devices.LaserTrips);
        Assert.DoesNotContain(sim.Events, e => e.Kind is SimEventKind.CameraAlarm or SimEventKind.LaserTripped);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("quiet"));
    }

    [Fact]
    public void TheGrid_IsTwoCurtainsOfUprightBeams_ThatSlideAcross_AndTheCabinetStandsInTheClear()
    {
        Level level = ArchiveTests.Build();
        Assert.Equal(Archive.Grid, level.Def.Lasers.Select(laser => laser.Id));
        Assert.Equal(2 * Archive.CurtainBeams, level.Def.Lasers.Count);
        Assert.All(level.Def.Lasers, laser =>
        {
            // Upright, floor to over head height, sliding sideways only: nothing lies along the floor.
            Assert.Equal(LaserPattern.Sweep, laser.Pattern);
            Assert.Equal((laser.From.X, laser.From.Z), (laser.To.X, laser.To.Z));
            Assert.True(laser.To.Y - laser.From.Y > 2.3f && laser.From.Y - Floor < 0.1f);
            Assert.Equal((0f, 0f), (laser.Travel.Y, laser.Travel.Z));
            Assert.True(laser.From.Z + Devices.TouchRadius < Archive.GridClearZ, "A beam reaches the clear ground by the cabinet.");
        });
        Assert.Equal(2, level.Def.Lasers.Select(laser => laser.From.Z).Distinct().Count());
        DeviceDef cabinet = level.Def.Devices[Device(level, Archive.Cabinet)];
        Assert.True(cabinet.Position.Z - 0.9f > Archive.GridClearZ, "There is no room to stand at the cabinet clear of the beams.");

        // Stood in a curtain's path, it rings the alarm, fails the mission and hurts nobody.
        LaserDef first = level.Def.Lasers[2];
        GameSim sim = Live(level, "agent", new Vector3(first.From.X, Floor, first.From.Z));
        Run(sim, 0.5f);
        Assert.True(sim.Devices.LaserTrips >= 1);
        Assert.True(sim.Guards.AlarmOn);
        Assert.Equal(ObjectiveState.Failed, sim.Mission.StateOf("quiet"));
        Assert.Equal(100f, sim.Vitals.Health);

        // Stood at the cabinet for three whole turns of both curtains, nothing touches you.
        GameSim clear = Live(level, "agent", new Vector3(15f, Floor, cabinet.Position.Z - 0.7f), FaceSouth);
        Run(clear, Archive.CurtainSeconds * 3f);
        Assert.Equal(0, clear.Devices.LaserTrips);
        Assert.False(clear.Guards.AlarmOn);
    }

    [Fact]
    public void TheGrid_IsWalkedByTimingAlone_TheFileRead_AndWalkedOutOfAgain()
    {
        Level level = ArchiveTests.Build();
        GameSim sim = Live(level, "agent", new Vector3(16f, Floor, 5.5f), FaceSouth);
        sim.Devices.Give(ItemKind.Card, CardLevel.Red);
        sim.Devices.Give(ItemKind.Code, key: Archive.ShelfMark);
        int reader = Device(level, Archive.CageReader);
        ArchiveTests.Hold(sim, CommandButtons.Use, 4f, () => sim.Devices.Status[reader].Opened);
        ArchiveTests.CrossGrid(sim, inward: true);
        Assert.Equal(Archive.Cage, sim.Level.Rooms[sim.Player.Room].Def.Id);
        Assert.True(sim.Player.Position.Z > Archive.GridClearZ);

        // The file, with every beam live the whole time it takes.
        WalkerBot bot = new(sim);
        Assert.True(bot.WalkTo(15f, 10.1f, seconds: 4f));
        for (int i = 0; i < 90; i++)
        {
            float off = MathF.IEEERemainder(FaceSouth - sim.Player.Yaw, MathF.Tau);
            sim.Step(new PlayerCommand(Vector2.Zero, Math.Clamp(off, -0.2f, 0.2f), 0f, CommandButtons.None), Step);
        }

        ArchiveTests.Hold(sim, CommandButtons.Use, 8f, () => sim.Devices.Quest.Contains(Archive.WardenFile));
        Assert.Contains(Archive.WardenFile, sim.Devices.Quest);
        ArchiveTests.CrossGrid(sim, inward: false);
        output.WriteLine($"In, read and out in {sim.Seconds:0.0} s.");
        Assert.Equal(0, sim.Devices.LaserTrips);
        Assert.False(sim.Guards.AlarmOn);
        Assert.All(Enumerable.Range(0, level.Def.Lasers.Count), beam => Assert.False(sim.Devices.LaserIsOff(beam)));
    }

    [Fact]
    public void SomeoneWorkingLate_RunningAboutTheHall_BringsNobodyToLook()
    {
        // The hall has a microphone. Every step under cover used to fetch the nearest guard to search
        // round where you stood ("guards on ground act a bit weird when youre around").
        Level level = ArchiveTests.Build();
        GameSim sim = Bays.NewSimAt(level, Archive.Bay, Difficulty.CovertAgent, new Vector3(15f, 0f, 7.5f), 0f);
        sim.Devices.Paused = false;
        WalkerBot bot = new(sim);
        bool ran = false, looked = false;
        (float X, float Z)[] loop = [(12f, 7f), (18f, 7f), (18.4f, 8.8f), (12f, 8.8f)];
        for (int lap = 0; lap < 4; lap++)
        {
            foreach ((float x, float z) in loop)
            {
                Vector2 target = new(x, z);
                for (int i = 0; i < 8 * 60 && Vector2.Distance(target, new Vector2(sim.Player.Position.X, sim.Player.Position.Z)) > 0.4f; i++)
                {
                    bot.WalkTo(x, z, seconds: Step);
                    ran |= new Vector2(sim.Player.Velocity.X, sim.Player.Velocity.Z).Length() > sim.Guards.Tuning.RunningAbove;
                    looked |= sim.Guards.All.Any(guard => guard.Mind is GuardMind.Investigate or GuardMind.Curious or GuardMind.Search or GuardMind.Spotted);
                }
            }
        }

        Assert.True(ran, "The test's player never ran, so it proved nothing.");
        Assert.Equal(DisguiseFault.None, sim.Guards.Fault);
        Assert.False(looked, "A guard went to look at someone working late.");
        Assert.All(sim.Guards.All, guard => Assert.False(guard.HasSpotted));
        Assert.Equal(0, sim.TimesCaught);
    }

    [Fact]
    public void TheNightStaff_SeeAsFarAsTheirTorches_AndAreSlowAtTheEdgeOfTheirView()
    {
        Level level = ArchiveTests.Build();
        GameSim sim = Live(level, "secret", new Vector3(15f, 0f, 7.5f));
        GuardTuning usual = GuardTuning.Default.For(Difficulty.SecretAgent), theirs = sim.Guards.Tuning;
        Assert.Equal((Archive.GuardSightMetres, Archive.GuardClearDegrees, Archive.GuardEdgeDegrees), (theirs.SightMetres, theirs.ClearDegrees, theirs.EdgeDegrees));
        Assert.True(theirs.SightMetres < usual.SightMetres && theirs.EdgeDegrees < usual.EdgeDegrees);
        Assert.Equal(usual.EdgeTimeScale * Archive.GuardEdgeTimeScale, theirs.EdgeTimeScale, 3);
        Assert.Equal(usual.WalkStepMetres * Archive.StepNoiseScale, theirs.WalkStepMetres, 3);
        Assert.Equal(usual.RunStepMetres * Archive.StepNoiseScale, theirs.RunStepMetres, 3);

        // The torch is the picture of it: as long as he sees, as wide as he sees clearly, pointing where he looks.
        GameSim lit = Bays.NewSimAt(level, Archive.Bay, Difficulty.SecretAgent, new Vector3(15f, 0f, 7.5f), 0f);
        lit.Guards.Frozen = true;
        int walker = Enumerable.Range(0, lit.Guards.All.Count).First(i => lit.Guards.All[i].Id == "guard.top");
        int sitter = Enumerable.Range(0, lit.Guards.All.Count).First(i => lit.Guards.All[i].Id == "guard.desk");
        Assert.True(lit.Guards.TorchBeam(walker, out LightBeam beam, out int room));
        Assert.False(lit.Guards.TorchBeam(sitter, out _, out _));
        FigureState body = lit.Figures.States[lit.Guards.All[walker].Figure];
        Assert.Equal(body.Room, room);
        Assert.Equal(theirs.SightMetres * Guards.TorchReachScale, beam.Range, 3);
        Assert.Equal(MathF.Cos(theirs.ClearDegrees * MathF.PI / 180f), beam.ConeCosine, 4);
        Vector2 looks = new(-MathF.Sin(body.Yaw), -MathF.Cos(body.Yaw));
        Assert.True(Vector2.Dot(Vector2.Normalize(new Vector2(beam.Direction.X, beam.Direction.Z)), looks) > 0.999f);

        // And it lights whoever stands in it: the same spot is darker with him gone.
        Vector3 ahead = body.Position + new Vector3(looks.X, 0f, looks.Y) * 5f;
        GameSim inBeam = Bays.NewSimAt(level, Archive.Bay, Difficulty.SecretAgent, ahead, 0f);
        Run(inBeam, 0.2f);
        float withTorch = inBeam.Guards.PlayerDarkness;
        GameSim noBeam = Bays.NewSimAt(level, Archive.Bay, Difficulty.SecretAgent, ahead, 0f);
        ArchiveTests.SendGuardsAway(noBeam);
        Run(noBeam, 0.2f);
        output.WriteLine($"Darkness five metres in front of the top tier's guard: {withTorch:0.00} in his torch, {noBeam.Guards.PlayerDarkness:0.00} without it.");
        Assert.True(withTorch < noBeam.Guards.PlayerDarkness - 0.2f);
    }

    [Fact]
    public void TheNightcap_PutsAGuardToSleep_EvenOneWhoSeesYou_ThenWantsHalfAMinute()
    {
        Level level = ArchiveTests.Build();

        // Behind the ground floor's guard, in the corridor where you may be.
        GameSim sim = Bays.NewSimAt(level, Archive.Bay, Difficulty.Agent, new Vector3(1.6f, 0f, 12.5f), FaceEast);
        sim.Guards.Frozen = true;
        int guard = Enumerable.Range(0, sim.Guards.All.Count).First(i => sim.Guards.All[i].Id == "guard.ground");
        int figure = sim.Guards.All[guard].Figure;
        Draw(sim, Arsenal.Nightcap.Id);

        // In the hand it is a telephone: nobody minds it.
        Assert.Equal(DisguiseFault.None, sim.Guards.Fault);
        sim.Guards.All[guard].HasSpotted = true;
        Trigger(sim);
        Assert.True(sim.Figures.States[figure].KnockedOut);
        Assert.True(sim.Figures.States[figure].Health > 0f);
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.StunBuzz);
        Run(sim, 0.2f);
        Assert.Equal((1, 0), (sim.Mission.Stats.KnockOuts, sim.Mission.Stats.Kills));
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("nobody"));

        // Spent: nothing for half a minute, then it is ready again, and it never runs out.
        WeaponSlot slot = sim.Weapons.Slots[sim.Weapons.SlotOf(Arsenal.Nightcap.Id)];
        Assert.Equal(0, slot.Magazine);
        Assert.InRange(slot.RechargeLeft, Arsenal.Nightcap.RechargeSeconds - 1f, Arsenal.Nightcap.RechargeSeconds);
        Run(sim, 1.2f);
        Trigger(sim);
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.DryFire);
        Run(sim, Arsenal.Nightcap.RechargeSeconds - 3.5f);
        Assert.Equal(0, slot.Magazine);
        Run(sim, 2.5f);
        Assert.Equal((1, 0f), (slot.Magazine, slot.RechargeLeft));

        // Pointed at nobody, the use is given back.
        sim.Player.Place(level, new Vector3(15f, 0f, 7.5f), FaceSouth);
        ArchiveTests.SendGuardsAway(sim);
        Trigger(sim);
        Assert.Contains("NOBODY IN REACH", sim.Messages);
        Assert.Equal(1, slot.Magazine);
    }

    [Fact]
    public void OnCovert_TheNightcap_CountsAsAKnockOut()
    {
        // Gavin, 24 Dec 2026: "Counts as a knock-out".
        Level level = ArchiveTests.Build();
        GameSim sim = Bays.NewSimAt(level, Archive.Bay, Difficulty.CovertAgent, new Vector3(1.6f, 0f, 12.5f), FaceEast);
        sim.Guards.Frozen = true;
        sim.TakeWeapon(Arsenal.Nightcap);
        Draw(sim, Arsenal.Nightcap.Id);
        Trigger(sim);
        Run(sim, 0.2f);
        Assert.Equal(1, sim.Mission.Stats.KnockOuts);
        Assert.Equal(ObjectiveState.Failed, sim.Mission.StateOf("trace"));
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("nobody"));
    }

    [Fact]
    public void TheBlinker_BlindsTheCameraItIsPointedAt_ForAQuarterOfAMinute()
    {
        Level level = ArchiveTests.Build();

        // In the corridor below stairs, out of the camera's range, facing it.
        GameSim sim = Live(level, "agent", new Vector3(12f, Below, 12.5f), FaceWest);
        int camera = Device(level, Archive.BelowCamera);
        Draw(sim, Arsenal.Blinker.Id);
        Assert.Equal(DeviceState.Working, sim.Devices.Status[camera].State);
        Trigger(sim);
        Assert.Equal(DeviceState.Jammed, sim.Devices.Status[camera].State);
        Assert.InRange(sim.Devices.Status[camera].JamLeft, GameSim.BlinkerSeconds - 0.5f, GameSim.BlinkerSeconds);
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.CameraJammed);

        // Blind, it does not see someone walk right up under it.
        sim.Player.Place(level, new Vector3(4f, Below, 12.5f), FaceWest);
        Run(sim, GameSim.BlinkerSeconds - 3f);
        Assert.False(sim.Guards.AlarmOn);
        Assert.Equal(DeviceState.Jammed, sim.Devices.Status[camera].State);

        // Then it is back, and sees.
        Run(sim, 8f, () => sim.Guards.AlarmOn);
        Assert.Equal(DeviceState.Working, sim.Devices.Status[camera].State);
        Assert.True(sim.Guards.AlarmOn, "The camera never came back.");

        // Half a minute between uses; pointed at a wall, the use is given back.
        WeaponSlot slot = sim.Weapons.Slots[sim.Weapons.SlotOf(Arsenal.Blinker.Id)];
        Assert.Equal(0, slot.Magazine);
        Run(sim, Arsenal.Blinker.RechargeSeconds);
        Assert.Equal(1, slot.Magazine);
        sim.Player.Place(level, new Vector3(12f, Below, 12.5f), FaceEast);
        Trigger(sim);
        Assert.Contains("NO CAMERA IN ITS SIGHT", sim.Messages);
        Assert.Equal(1, slot.Magazine);
    }

    [Fact]
    public void TheCricket_IsThrown_WhistlesWhereItLands_BringsAGuard_AndCanBePickedUpAndThrownAgain()
    {
        Level level = ArchiveTests.Build();

        // In the first floor's corridor, where you may be; its guard starts at the far end.
        GameSim sim = Bays.NewSimAt(level, Archive.Bay, Difficulty.Agent, new Vector3(8f, F1, 12.5f), FaceEast);
        sim.Devices.Paused = true;
        Draw(sim, Arsenal.Cricket.Id);
        Vector3 from = sim.Player.Position;
        Trigger(sim);
        Assert.Contains(sim.Thrown, thing => thing.Kind == WeaponKind.Tool);
        Assert.Null(sim.LureAt);
        Assert.Equal(0, sim.Weapons.Slots[sim.Weapons.SlotOf(Arsenal.Cricket.Id)].Magazine);

        // It lands some way off, whistles, and lies there.
        Run(sim, 4f, () => sim.LureAt is not null);
        Assert.NotNull(sim.LureAt);
        Vector3 lure = sim.LureAt!.Value;
        output.WriteLine($"Thrown from {from}, came to rest at {lure}: {Vector3.Distance(from, lure):0.0} m.");
        Assert.True(Vector3.Distance(from, lure) > 3f, "It dropped at your feet.");
        Assert.True(level.FindRoom(lure) >= 0);
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.LureWhistle);
        Assert.Contains("THE CRICKET IS DOWN", sim.Messages);

        // It chirps, and somebody comes to see.
        Run(sim, GameSim.LureDelaySeconds + 2.5f);
        Assert.True(sim.LureChirping);
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.LureChirp);
        GuardState? coming = sim.Guards.All.FirstOrDefault(guard => guard.Mind is GuardMind.Investigate or GuardMind.Curious or GuardMind.Search);
        Assert.NotNull(coming);

        // He walks to it, past someone working late in the corridor, and takes no notice of them.
        FigureState body = sim.Figures.States[coming!.Figure];
        Run(sim, GameSim.LureSeconds, () => Vector3.Distance(body.Position, lure) < 2.5f);
        Assert.True(Vector3.Distance(body.Position, lure) < 2.5f, $"{coming.Id} stopped at {body.Position}, short of the cricket at {lure}; he is minded to {coming.Mind}.");
        Assert.False(coming.HasSpotted);
        Assert.Equal(0, sim.TimesCaught);

        // It runs down, and stays where it is until it is fetched.
        Run(sim, GameSim.LureSeconds + GameSim.LureDelaySeconds + 1f, () => !sim.LureChirping);
        Assert.False(sim.LureChirping);
        Assert.NotNull(sim.LureAt);
        ArchiveTests.SendGuardsAway(sim);
        new WalkerBot(sim).WalkTo(lure.X, lure.Z, seconds: 8f);
        Run(sim, 0.2f);
        Assert.Null(sim.LureAt);
        Assert.DoesNotContain(sim.Thrown, thing => thing.Kind == WeaponKind.Tool);
        Assert.Contains("CRICKET PICKED UP", sim.Messages);
        Assert.Equal(1, sim.Weapons.Slots[sim.Weapons.SlotOf(Arsenal.Cricket.Id)].Magazine);

        // And goes again.
        Draw(sim, Arsenal.Cricket.Id);
        Trigger(sim);
        Assert.Contains(sim.Thrown, thing => thing.Kind == WeaponKind.Tool);
    }

    [Fact]
    public void TheChief_IsInHerOffice_AndGivesYouHerCard_WithAWord()
    {
        Level level = ArchiveTests.Build();
        MissionDef mission = level.Def.Mission!;
        HandoverDef handover = Assert.Single(mission.Handovers);
        Assert.Equal((Archive.TheChief, Archive.ChiefLine, CardLevel.Red), (handover.Who, handover.Line, handover.Card));
        Assert.DoesNotContain(level.Def.Devices, device => device.Kind == DeviceKind.KeyLock);
        Assert.DoesNotContain(level.Def.Items, item => item.Kind == ItemKind.Card);

        // Across the room she says nothing and gives nothing.
        GameSim sim = Live(level, "agent", new Vector3(25f, F2, 9.8f));
        List<SpokenLine> said = [];
        for (int i = 0; i < 60; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
            said.AddRange(sim.Guards.Spoken);
        }

        Assert.Equal(CardLevel.None, sim.Devices.Card);
        Assert.Empty(said);

        // At her desk she does, once.
        sim.Player.Place(level, new Vector3(25.5f, F2, 4.4f), FaceNorth);
        for (int i = 0; i < 120; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
            said.AddRange(sim.Guards.Spoken);
        }

        Assert.Equal(CardLevel.Red, sim.Devices.Card);
        Assert.True(sim.HandedOver(0));
        SpokenLine line = Assert.Single(said.DistinctBy(spoken => spoken.Text));
        Assert.Equal(Archive.ChiefLine, line.Text);
        Assert.Equal(People.SpeakerOf(Figure(level, Archive.TheChief)), line.Guard);
        Assert.Contains("GIVEN: RED KEYCARD", sim.Messages);
        Assert.Equal(Voices.ChiefVoice, Voices.OfSpeaker(level, sim.Guards.All, line.Guard));
    }

    [Theory]
    [InlineData(Archive.Marsh)]
    [InlineData(Archive.TheChief)]
    [InlineData("typist")]
    [InlineData("guard.desk")]
    public void KillingAnyoneOfTheRegistry_FailsTheMission(string who)
    {
        Level level = ArchiveTests.Build();
        GameSim sim = Bays.NewSimAt(level, Archive.Bay, Difficulty.Agent, new Vector3(15f, 0f, 7.5f), 0f);
        sim.Guards.Frozen = true;
        Run(sim, 0.1f);
        Assert.True(sim.Mission.CanBeCompleted);
        sim.Figures.Hurt(Figure(level, who), 1000f, sim.Seconds, sim.Events);
        Run(sim, 0.1f);
        Assert.Equal(1, sim.Mission.Stats.Kills);
        Assert.Equal(ObjectiveState.Failed, sim.Mission.StateOf("nobody"));
        Assert.False(sim.Mission.CanBeCompleted);
    }

    [Fact]
    public void OnCovert_TheTapesAreWiped_InTheSurveillanceRoom()
    {
        Level level = ArchiveTests.Build();
        DeviceDef recorder = level.Def.Devices[Device(level, Archive.Recorder)];
        Assert.Equal((Archive.Watch, DeviceKind.Recorder), (recorder.Room, recorder.Kind));
        Assert.Contains(level.Def.Figures, figure => figure.Id == "guard.watch" && figure.Room == Archive.Watch && figure.Guard!.Seated);

        GameSim sim = Live(level, "covert", new Vector3(recorder.Position.X, Below, recorder.Position.Z - 0.8f), FaceSouth);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("tapes"));
        ArchiveTests.Hold(sim, CommandButtons.Use, Archive.WipeSeconds - 1f);
        Assert.False(sim.Devices.Status[Device(level, Archive.Recorder)].Opened, "It should take the whole of its time.");
        ArchiveTests.Hold(sim, CommandButtons.Use, 3f, () => sim.Devices.Status[Device(level, Archive.Recorder)].Opened);
        Run(sim, 0.1f);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("tapes"));
        Assert.Contains(sim.Messages, message => message.StartsWith("THE TAPES ARE WIPED", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("secret")]
    [InlineData("covert")]
    public void AboveAgent_TheTwoInstruments_AreADeadDropOnTheRoof(string difficulty)
    {
        Level level = ArchiveTests.Build();
        ItemDef stun = level.Def.Items.Single(item => item.Id == Archive.DropStun), jammer = level.Def.Items.Single(item => item.Id == Archive.DropJammer);
        GameSim sim = Live(level, difficulty, stun.Position);
        Run(sim, 0.2f);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("drop"));
        sim.Player.Place(level, jammer.Position, 0f);
        Run(sim, 0.2f);
        Assert.Equal(["cricket", "nightcap", "blinker"], sim.Weapons.Slots.Select(slot => slot.Definition.Id));
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("drop"));
    }

    [Fact]
    public void Marsh_SpeaksUpAloud_AndTheWomenHaveAVoice()
    {
        Level level = ArchiveTests.Build();
        GameSim sim = Bays.NewSimAt(level, Archive.Bay, Difficulty.Agent, new Vector3(15.5f, F1, 6.5f), 0f);
        sim.Guards.Frozen = true;
        sim.Guards.CaughtBy = 2;
        sim.Step(PlayerCommand.Idle, Step);
        MissionDef mission = level.Def.Mission!;
        SpokenLine vouch = Assert.Single(sim.Guards.Spoken, line => line.Text == mission.Escort!.VouchWords);
        Assert.Equal(Voices.MarshVoice, Voices.OfSpeaker(level, sim.Guards.All, vouch.Guard));

        // Marsh has her own voice, the Chief hers, any other woman the women's, a man his turn of the four.
        Assert.Equal(Voices.MarshVoice, Voices.OfFigure(Archive.Marsh, "marsh", -3));
        Assert.Equal(Voices.ChiefVoice, Voices.OfFigure(Archive.TheChief, "chief", -4));
        Assert.Equal(Voices.Woman, Voices.OfFigure("typist", "traveller_woman", -5));
        Assert.Equal(Voices.Woman, Voices.OfFigure("guard.ground", "registry_woman", 1));
        Assert.Equal(Voices.OfGuard(2), Voices.OfFigure("guard.first", "registry", 2));
        Assert.Equal(3, new[] { Voices.Woman, Voices.MarshVoice, Voices.ChiefVoice }.Select(Voices.CastOf).Distinct().Count());

        // And every line a woman can say has a clip to be made for it.
        IReadOnlyList<VoiceLine> clips = Voices.AllLines();
        Assert.All(mission.SmallTalk.Single(talk => talk.Who.Contains(Archive.Marsh)).Lines, text => Assert.Contains(clips, clip => clip.Voice == Voices.MarshVoice && clip.Text == text));
        Assert.Contains(clips, clip => clip.Voice == Voices.MarshVoice && clip.Text == mission.Escort!.VouchWords);
        Assert.Contains(clips, clip => clip.Voice == Voices.ChiefVoice && clip.Text == Archive.ChiefLine);
        Assert.All(mission.SmallTalk.Single(talk => talk.Who.Contains("typist")).Lines, text => Assert.Contains(clips, clip => clip.Voice == Voices.Woman && clip.Text == text));
        Assert.All(GuardLines.Trespass, text => Assert.Contains(clips, clip => clip.Voice == Voices.Woman && clip.Text == text));
    }
}
