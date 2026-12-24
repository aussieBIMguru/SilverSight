using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>
/// CAVES' rules (R28), each as Gavin settled it: your own torch, which lights the way and gives you
/// away; a tide that comes in on a clock behind you; charges that open a rockfall and the back door;
/// parties who come down the tunnels; and the shore watch's signal lamp.
/// </summary>
public sealed class CavesRuleTests(ITestOutputHelper output)
{
    private const float Step = CavesTests.Step;

    /// <summary>A live sim with only chosen soldiers in it: the rest are gone, and counted as nobody's doing.</summary>
    private static GameSim With(Level level, string difficulty, Vector3 at, Func<GuardState, bool> keep, float yaw = -MathF.PI / 2f)
    {
        GameSim sim = Bays.NewSimAt(level, Caves.Bay, Difficulty.Find(difficulty), at, yaw);
        foreach (GuardState guard in sim.Guards.All)
        {
            if (!keep(guard))
            {
                sim.Mission.NoteGuardHit(guard.Figure, sim.Tick + 1);
                sim.Figures.States[guard.Figure].Health = 0f;
                sim.Figures.States[guard.Figure].Absent = true;
            }
        }

        return sim;
    }

    private static bool Party(GuardState guard) => guard.Def.Wave >= SiegeDef.FirstWave;

    [Fact]
    public void TheTide_IsAFunctionOfItsClock_AndTurnsOnlyWhenYouAreInTheSeaCave()
    {
        Level level = CavesTests.Build();
        TideDef tide = level.Def.Tide!;

        // The height from the seconds alone: low until it starts, then a straight climb, then the top.
        Assert.Equal(tide.LowY, tide.LevelAt(-1.0, false));
        Assert.Equal(tide.LowY, tide.LevelAt(Caves.TideStartSeconds, false));
        Assert.Equal((tide.LowY + Caves.TideHighY) / 2f, tide.LevelAt(Caves.TideStartSeconds + Caves.TideRiseSeconds / 2f, false), 3);
        Assert.Equal(Caves.TideHighY, tide.LevelAt(10_000.0, false));
        Assert.Equal(Caves.TideHoldY, tide.LevelAt(10_000.0, true));
        Assert.True(tide.LevelAt(40.0, true) < Caves.TideHoldY);

        // It covers the cave and the gallery, to over the gallery's roof, and nothing beyond the climb.
        Assert.True(tide.Covers(60f, 36f) && tide.Covers(110f, 30f));
        Assert.False(tide.Covers(20f, 36f) || tide.Covers(157f, 30f));
        Room gallery = level.Rooms[level.FindRoom(CavesTests.On(level, 110f, 30.5f) + Vector3.UnitY)];
        Assert.True(Caves.TideHighY >= gallery.Def.CeilingY - 0.4f, $"The tide stops {gallery.Def.CeilingY - Caves.TideHighY:0.0} m short of the gallery's roof.");
        Assert.True(Caves.TideHighY < Caves.ChasmY - 0.5f);

        // On the beach it never turns; inside the sea cave it turns at once, and says so.
        GameSim beach = CavesTests.Quiet(level);
        CavesTests.Run(beach, 30f);
        Assert.False(beach.TideTurned);
        Assert.Equal(tide.LowY, beach.TideY);
        GameSim cave = CavesTests.Quiet(level, at: CavesTests.On(level, 50f, 36f));
        CavesTests.Run(cave, 0.1f);
        Assert.True(cave.TideTurned);
        Assert.Contains(tide.TurnMessage, cave.Messages);
        CavesTests.Run(cave, 60f);
        Assert.Equal(tide.LevelAt(cave.TideSeconds, false), cave.TideY, 3);
        Assert.True(cave.TideY > tide.LowY + 0.15f);
    }

    [Fact]
    public void OnAgent_TheWaterWaitsOverTheKnee_UntilTheRockfallIsPassed()
    {
        Level level = CavesTests.Build();
        GameSim sim = CavesTests.Quiet(level, "agent", CavesTests.On(level, 100f, 45.6f));
        CavesTests.Run(sim, Caves.TideStartSeconds + Caves.TideRiseSeconds + 30f);
        Assert.True(sim.TideHeld);
        Assert.Equal(Caves.TideHoldY, sim.TideY, 3);
        Assert.Equal(Caves.TideHoldY - Caves.CaveY, sim.WaterDepth, 2);
        Assert.Equal(level.Def.Tide!.WadeScale, sim.WadeScale);
        Assert.False(sim.Drowning);
        Assert.Equal(100f, sim.Vitals.Health);
        Assert.Contains("THE WATER IS AT YOUR KNEES", sim.Messages);
        Assert.DoesNotContain("THE GALLERY IS GOING UNDER", sim.Messages);

        // Past the rockfall it is let go, and comes up to where the clock has it.
        GameSim beyond = CavesTests.Quiet(level, "agent", CavesTests.On(level, 121f, 31f));
        CavesTests.Run(beyond, 1f);
        Assert.False(beyond.TideHeld);
        CavesTests.Run(beyond, Caves.TideStartSeconds + Caves.TideRiseSeconds + 5f);
        Assert.Equal(Caves.TideHighY, beyond.TideY, 3);
    }

    [Theory]
    [InlineData("secret")]
    [InlineData("covert")]
    public void AboveAgent_TheWaterWaitsForNobody_AndTheGalleryDrownsWhoeverStaysInIt(string clearance)
    {
        Level level = CavesTests.Build();
        GameSim sim = CavesTests.Quiet(level, clearance, CavesTests.On(level, 100f, 45.6f));
        Assert.False(sim.TideHeld);

        // Up to the waist it only slows; nothing is hurt.
        CavesTests.Run(sim, 600f, () => sim.WaterDepth > 1f);
        Assert.InRange(sim.TideSeconds, 150f, 300f);
        Assert.Equal(100f, sim.Vitals.Health);
        Assert.Equal(level.Def.Tide!.WadeScale, sim.WadeScale);

        // Over the head it kills, in a few seconds, and not at a stroke.
        CavesTests.Run(sim, 600f, () => sim.Drowning);
        Assert.True(sim.Drowning);
        double under = sim.Seconds;
        Assert.Equal(100f, sim.Vitals.Health);
        CavesTests.Run(sim, 60f, () => sim.PlayerDead);
        Assert.True(sim.PlayerDead);
        output.WriteLine($"{clearance}: under at {sim.TideSeconds:0} s after the turn; dead {sim.Seconds - under:0.0} s later.");
        Assert.InRange(sim.Seconds - under, 3.0, 14.0);
    }

    [Fact]
    public void Wading_IsSlowerThanWalking_OnceTheWaterIsOverTheKnee()
    {
        Level level = CavesTests.Build();
        float Walked(float waitFirst)
        {
            GameSim sim = CavesTests.Quiet(level, "agent", CavesTests.On(level, 92f, 45.6f));
            CavesTests.Run(sim, waitFirst);
            float from = sim.Player.Position.X;
            for (int i = 0; i < 60; i++)
            {
                sim.Step(new PlayerCommand(new Vector2(0f, 1f), 0f, 0f, CommandButtons.None), Step);
            }

            return sim.Player.Position.X - from;
        }

        float shallow = Walked(1f), deep = Walked(Caves.TideStartSeconds + Caves.TideRiseSeconds);
        output.WriteLine($"A second's walk: {shallow:0.00} m ankle deep, {deep:0.00} m over the knee.");
        Assert.True(shallow > 2f, $"Walked {shallow:0.00} m in a second.");
        Assert.InRange(deep / shallow, 0.6f, 0.8f);
    }

    [Fact]
    public void TheTorch_IsOnWhileYouStand_OutWhileYouCrouch_AndWhoeverCarriesItIsSeenFromFarOff()
    {
        // In the sea cave, on the trodden way, with one man at the post seventeen metres off looking this way. Crouched from
        // the first step, so the torch has never shown.
        Level level = CavesTests.Build();
        GameSim sim = With(level, "agent", CavesTests.On(level, 52f, 37f), guard => guard.Id == "cave.post.b");
        GuardState watcher = sim.Guards.All.First(guard => guard.Id == "cave.post.b");
        CavesRun run = new(sim);
        Assert.True(level.Def.Mission!.Torch!.StartsOn && level.Def.Mission.Torch.DousedCrouching);

        // The men taken out of the level for this are not left lying where he can find them.
        foreach (GuardState gone in sim.Guards.All.Where(guard => guard != watcher))
        {
            sim.Figures.States[gone.Figure].Position = new Vector3(-400f, -400f, -400f);
        }

        run.Hold(CommandButtons.Crouch, 2.5f);
        Assert.True(sim.Player.Crouched);
        Assert.False(sim.TorchOn);
        Assert.False(sim.TorchBeam(out _));
        Assert.Empty(sim.TorchRooms);
        Assert.Equal(0f, sim.Guards.PlayerTorchSeenScale);
        Assert.True(sim.Guards.PlayerDarkness > 0.6f, $"It is not dark where the player crouches: {sim.Guards.PlayerDarkness:0.00}.");
        Assert.False(watcher.HasSpotted);
        Assert.True(watcher.Mind is GuardMind.Post or GuardMind.Patrol, $"He is already up to something with the torch never shown: {watcher.Mind}, notice {watcher.Notice:0.00}, body found {watcher.FoundBody}.");

        // Stand: it is on, with no key pressed. A cone of light the way the player looks, in this room
        // and the ones it reaches into. The Gadget button does nothing to it.
        sim.Events.Clear();
        run.Wait(1f);
        Assert.False(sim.Player.Crouched);
        Assert.True(sim.TorchOn);
        Assert.Contains(sim.Events, happened => happened.Kind == SimEventKind.TorchSwitched && happened.Amount == 1f);
        run.Press(CommandButtons.Gadget);
        Assert.True(sim.TorchOn);
        Assert.True(sim.TorchBeam(out LightBeam beam));
        Vector3 ahead = sim.ViewEye + new Vector3(10f, -0.5f, 0f), behind = sim.ViewEye - new Vector3(10f, 0f, 0f), beside = sim.ViewEye + new Vector3(2f, 0f, 9f);
        Assert.True(MovingLights.Strength(beam, ahead) > 0.2f);
        Assert.Equal(0f, MovingLights.Strength(beam, behind));
        Assert.Equal(0f, MovingLights.Strength(beam, beside));
        Assert.Equal(0f, MovingLights.Strength(beam, sim.ViewEye + new Vector3(level.Def.Mission!.Torch!.RangeMetres + 2f, 0f, 0f)));
        Assert.Contains(sim.Player.Room, sim.TorchRooms);
        Assert.True(sim.TorchRooms.Count > 1 && sim.TorchRooms.Count <= GameSim.MostTorchRooms);

        // And the price: he sees it, though he saw nothing a moment ago.
        run.Wait(8f, () => watcher.HasSpotted);
        Assert.Equal(0f, sim.Guards.PlayerDarkness);
        Assert.True(watcher.HasSpotted, $"A man looking straight at a lit torch across the cave saw nothing: notice {watcher.Notice:0.00}, mind {watcher.Mind}, line {level.HasLineOfSight(sim.State, sim.ViewEye, sim.Figures.States[watcher.Figure].Position + Vector3.UnitY * 1.6f, sim.Player.Room)}, torch {sim.TorchOn}, scale {sim.Guards.PlayerTorchSeenScale}, at {sim.Player.Position}.");

        // Down again: out again, and no light drawn.
        run.Hold(CommandButtons.Crouch, 1f);
        Assert.False(sim.TorchOn);
        Assert.Empty(sim.TorchRooms);
        Assert.Equal(0f, sim.Guards.PlayerTorchSeenScale);
    }

    [Fact]
    public void TheFirstStepUnderTheRock_IsLit_TheTorchIsOnWithNothingPressed()
    {
        Level level = CavesTests.Build();
        // Under the moon it is out; one step under the rock and it is on.
        GameSim beach = Bays.NewSim(level, Caves.Bay, Difficulty.Agent);
        beach.Guards.Frozen = true;
        beach.Step(PlayerCommand.Idle, 1f / 60f);
        Assert.False(beach.TorchOn);
        GameSim sim = Bays.NewSimAt(level, Caves.Bay, Difficulty.Agent, CavesTests.On(level, 50f, 36f), -MathF.PI / 2f);
        sim.Guards.Frozen = true;
        sim.Step(PlayerCommand.Idle, 1f / 60f);
        Assert.True(sim.TorchOn);
        Assert.True(sim.TorchBeam(out _));
        Assert.Contains(GameSim.TorchHint, sim.Messages);
    }

    [Fact]
    public void TheSpans_HaveARopeOnOneSideOnly_AndSteppingOffTheOtherIsTheWholeDrop()
    {
        // On the west span, in its middle. North is roped; south is open.
        Level level = CavesTests.Build();
        GameSim sim = With(level, "agent", new Vector3(149.5f, Caves.ChasmY, 26.9f), _ => false);
        CavesRun run = new(sim);
        run.Wait(0.3f);
        run.Push(new Vector2(0f, -1f), 2f);
        Assert.True(sim.Player.Position.Z > Caves.SpanWestZ0 - 0.05f, $"Walked through the rope to {sim.Player.Position}.");
        Assert.False(sim.PlayerDead);
        run.Push(new Vector2(0f, 1f), 4f, () => sim.PlayerDead);
        Assert.True(sim.PlayerDead, $"Stepped off the open side and lived: at {sim.Player.Position}, health {sim.Vitals.Health:0}, last drop {sim.LastHardDropMetres:0.0} m.");
        Assert.True(sim.LastHardDropMetres > 12f);
    }
    [Fact]
    public void TheRockfall_ShutsTheGallery_UntilAChargeAndTheDetonatorOpenIt_AndThenTheyComeOverTheChasm()
    {
        Level level = CavesTests.Build();
        GameSim sim = With(level, "agent", CavesTests.On(level, 112f, 31f), Party);
        CavesRun run = new(sim);
        int rockfall = CavesRun.Prop(level, Caves.Rockfall), charge = CavesRun.Device(level, Caves.RockfallCharge);
        int[] party = [.. Enumerable.Range(0, level.Figures.Count).Where(i => level.Figures[i].Def.Guard?.Wave == Caves.PartyChasm)];
        Assert.Equal(4, party.Length);

        // It is in the way, wall to wall, and the detonator has nothing to set off.
        Assert.False(run.Try(119.4f, 31f, 3f), "Walked through the rockfall.");
        Assert.False(run.Try(119.4f, 32.6f, 3f), "Walked round the rockfall.");
        run.Detonate();
        Assert.Contains("NO CHARGE IS SET", sim.Messages);
        Assert.False(sim.State.PropGone[rockfall]);

        // The charge, well back, the detonator.
        run.Walk((116.3f, 31f));
        run.UseAt(Caves.RockfallX, 31f, 5f, () => sim.Devices.Status[charge].Planted, height: 1.4f);
        Assert.Equal(Caves.ChargesIssued - 1, sim.Devices.Charges);
        Assert.Equal(1, sim.Devices.ChargesWaiting);
        run.Walk((106f, 30.8f));
        run.Detonate();
        run.Wait(0.3f);
        Assert.True(sim.State.PropGone[rockfall]);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("rockfall"));
        Assert.Equal(100f, sim.Vitals.Health);

        // They heard it: the party beyond comes for whoever did it, and the way is open to walk.
        Assert.All(party, figure => Assert.True(sim.Figures.States[figure].Absent));
        run.Wait(6f, () => sim.PartiesOut > 0);
        Assert.Contains("THEY HEARD THAT: THEY ARE COMING OVER THE CHASM", sim.Messages);
        Assert.All(party, figure => Assert.False(sim.Figures.States[figure].Absent));
        float before = party.Min(figure => Vector3.Distance(sim.Figures.States[figure].Position, sim.Player.Position));
        run.Wait(10f, () => sim.PlayerDead);
        float after = party.Min(figure => Vector3.Distance(sim.Figures.States[figure].Position, sim.Player.Position));
        Assert.True(after < before - 12f, $"They have not come on: {before:0} m, then {after:0} m.");
    }

    [Fact]
    public void APartyComesOutOfTheGallery_WhenThePlayerIsWellIntoTheSeaCave()
    {
        Level level = CavesTests.Build();
        int[] party = [.. Enumerable.Range(0, level.Figures.Count).Where(i => level.Figures[i].Def.Guard?.Wave == Caves.PartyCave)];
        GameSim sim = With(level, "agent", CavesTests.On(level, 52f, 36f), Party);
        CavesTests.Run(sim, 0.1f);
        Assert.Equal(1, sim.PartiesOut);
        Assert.Contains("MORE OF THEM, OUT OF THE GALLERY", sim.Messages);
        Assert.All(party, figure => Assert.False(sim.Figures.States[figure].Absent));
        float before = party.Min(figure => Vector3.Distance(sim.Figures.States[figure].Position, sim.Player.Position));
        Assert.True(before > 30f, $"They appear {before:0} m off.");

        // Round a corner from where the player is: none of them is in plain view as he appears.
        Assert.All(party, figure => Assert.False(level.HasLineOfSight(sim.State, sim.ViewEye, sim.Figures.States[figure].Position + Vector3.UnitY * 1.5f, sim.Player.Room)));
        CavesTests.Run(sim, 12f, () => sim.PlayerDead);
        float after = party.Min(figure => Vector3.Distance(sim.Figures.States[figure].Position, sim.Player.Position));
        Assert.True(after < before - 8f, $"They have not come on: {before:0} m, then {after:0} m.");
    }

    [Fact]
    public void EveryPartyThatComesAsYouGetOn_AppearsOutOfSightOfWhereYouAre()
    {
        // The three that set out when the player reaches a place: stood anywhere in that place, at head
        // height, none of the men who appear can be seen.
        Level level = CavesTests.Build();
        GameSim sim = CavesTests.Quiet(level);
        foreach (PartyDef party in level.Def.Mission!.Parties.Where(party => party.Box.Length == 4))
        {
            int[] men = [.. Enumerable.Range(0, level.Figures.Count).Where(i => level.Figures[i].Def.Guard?.Wave == party.Wave)];
            Assert.NotEmpty(men);
            int looked = 0;
            for (float x = party.Box[0] + 0.5f; x < party.Box[2]; x += 1.5f)
            {
                for (float z = party.Box[1] + 0.5f; z < party.Box[3]; z += 1.5f)
                {
                    if (!CavesTests.TryOn(level, x, z, out Vector3 feet))
                    {
                        continue;
                    }

                    Vector3 eye = feet + Vector3.UnitY * 1.6f;
                    int room = level.FindRoom(eye);
                    if (room < 0)
                    {
                        continue;
                    }
                    looked++;
                    foreach (int man in men)
                    {
                        Vector3 head = level.Figures[man].Def.Position + Vector3.UnitY * 1.6f;
                        Assert.False(level.HasLineOfSight(sim.State, eye, head, room), $"Party {party.Wave}'s man at {level.Figures[man].Def.Position} is in plain view from ({x}, {z}).");
                    }
                }
            }

            Assert.True(looked > 8, $"Party {party.Wave}'s place was looked from only {looked} times.");
        }
    }

    [Fact]
    public void TheBackDoor_IsBlownOnALongFuse_AndTheGarrisonComeOutTwiceWhileItBurns()
    {
        Level level = CavesTests.Build();
        GameSim sim = With(level, "agent", CavesTests.On(level, 233f, 41.8f), Party);
        CavesRun run = new(sim);
        int leaf = CavesRun.Prop(level, Caves.DoorLeaf), charge = CavesRun.Device(level, Caves.DoorCharge);
        int[] first = [.. Enumerable.Range(0, level.Figures.Count).Where(i => level.Figures[i].Def.Guard?.Wave == Caves.PartyDoor)];
        int[] second = [.. Enumerable.Range(0, level.Figures.Count).Where(i => level.Figures[i].Def.Guard?.Wave == Caves.PartyDoorAgain)];

        // Shut: nobody walks into the base, and standing in the chamber is reaching the door.
        Assert.False(run.Try(239f, 41f, 3f), "Walked through the back door.");
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("reach"));
        Assert.Equal(ObjectiveState.Waiting, sim.Mission.StateOf("door"));
        run.Walk((235.3f, 41f));
        run.UseAt(Caves.DoorX, Caves.DoorZ, 5f, () => sim.Devices.Status[charge].Planted);
        double set = sim.Seconds;
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("fuse"));
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("door"));
        Assert.Equal(0, sim.Devices.ChargesWaiting);
        Assert.Equal(0, sim.PartiesOut);

        // The detonator does nothing to it: it is on its fuse.
        run.Detonate();
        Assert.False(sim.State.PropGone[leaf]);

        // The garrison's answer, twice, out of the hatch tunnel.
        CavesTests.Run(sim, 60f, () => sim.PartiesOut >= 1);
        Assert.InRange(sim.Seconds - set, Caves.DoorPartySeconds - 0.1, Caves.DoorPartySeconds + 1.5);
        Assert.Contains("THE GARRISON ARE COMING OUT: KEEP THEM OFF THE CHARGE", sim.Messages);
        Assert.All(first, figure => Assert.False(sim.Figures.States[figure].Absent));
        Assert.All(second, figure => Assert.True(sim.Figures.States[figure].Absent));

        // (The first four are taken away here, so that the player lives to see the second.)
        void Away(int[] who)
        {
            foreach (int figure in who)
            {
                sim.Mission.NoteGuardHit(figure, sim.Tick + 1);
                sim.Figures.States[figure].Health = 0f;
                sim.Figures.States[figure].Absent = true;
            }
        }

        Away(first);
        CavesTests.Run(sim, 60f, () => sim.PartiesOut >= 2);
        Assert.InRange(sim.Seconds - set, Caves.DoorPartyAgainSeconds - 0.1, Caves.DoorPartyAgainSeconds + 1.5);
        Assert.All(second, figure => Assert.False(sim.Figures.States[figure].Absent));
        Away(second);

        // And the door goes when the fuse says, whoever is still standing.
        CavesTests.Run(sim, 60f, () => sim.State.PropGone[leaf]);
        Assert.True(sim.State.PropGone[leaf]);
        Assert.InRange(sim.Seconds - set, Caves.DoorFuseSeconds - 0.5, Caves.DoorFuseSeconds + 0.5);
    }

    [Theory]
    [InlineData(false, ObjectiveState.Done)]
    [InlineData(true, ObjectiveState.Failed)]
    public void OnCovert_TheSignalLampMustBePutOut_BeforeAnyoneRingsTheAlarm(bool alarmFirst, ObjectiveState rule)
    {
        Level level = CavesTests.Build();
        GameSim sim = With(level, "covert", CavesTests.On(level, 28.4f, 17.4f), _ => false);
        CavesRun run = new(sim);
        int light = Enumerable.Range(0, level.MovingLights.Count).First(i => level.MovingLights[i].Def.Id == Caves.SignalLamp);
        int button = Enumerable.Range(0, level.Def.Buttons.Count).First(i => level.Def.Buttons[i].Id == Caves.BeachAlarm);
        MovingLightDef lamp = level.MovingLights[light].Def;
        Assert.True(lamp.OnAlarm && lamp.Spotlight);
        Assert.False(MovingLights.IsLit(lamp, sim.Guards.AlarmOn));
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("lamp"));
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("unlit"));

        if (alarmFirst)
        {
            // Someone on the beach reaches the alarm: the lamp is lit, and that is that.
            sim.Guards.RaiseAlarm(button, sim.Events);
            run.Wait(0.2f);
            Assert.True(sim.Guards.AlarmOn);
            Assert.True(MovingLights.IsLit(lamp, sim.Guards.AlarmOn));
            Assert.False(sim.State.MovingLightOff[light]);
        }

        run.FireAt(lamp.Position + new Vector3(0.3f, 0f, 0f), 6, () => sim.State.MovingLightOff[light]);
        run.Wait(0.3f);
        Assert.True(sim.State.MovingLightOff[light], "Six rounds at the lamp's housing did not put it out.");
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("lamp"));
        Assert.Equal(rule, sim.Mission.StateOf("unlit"));

        // Below Covert neither is asked.
        Mission agent = new(level, Difficulty.Agent);
        Assert.Equal(ObjectiveState.Waiting, agent.StateOf("lamp"));
        Assert.Equal(ObjectiveState.Waiting, agent.StateOf("unlit"));
    }

    [Fact]
    public void TheShoreWatch_RunForTheirAlarm_WhenTheySeeSomeoneOnTheBeach()
    {
        // Stood in the light of their fire, in front of the two who sit at it.
        Level level = CavesTests.Build();
        GameSim sim = Bays.NewSimAt(level, Caves.Bay, Difficulty.Agent, CavesTests.On(level, 27.6f, 31.4f), MathF.PI / 2f);
        CavesTests.Run(sim, 40f, () => sim.Guards.AlarmOn || sim.PlayerDead);
        output.WriteLine($"After {sim.Seconds:0.0} s: alarm {sim.Guards.AlarmOn}, health {sim.Vitals.Health:0}, seen {sim.Mission.Stats.Seen}.");
        Assert.True(sim.Mission.Stats.Seen, "Nobody at the fire saw someone stood in its light.");
    }
}
