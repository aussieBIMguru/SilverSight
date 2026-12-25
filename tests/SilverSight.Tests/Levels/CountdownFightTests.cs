using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;
using Xunit.Abstractions;
using Silo = SilverSight.Sim.Levels.Countdown;

namespace SilverSight.Tests.Levels;

/// <summary>
/// COUNTDOWN fought against its live garrison by a bot, and what R34's review changed about the fight:
/// the count's numbers, the men who keep their posts, the pairs who come, the junction boxes that cannot
/// be shot from the door, and the roof that comes in. R31 never played the fight: its whole-mission
/// runs have nobody in them.
/// </summary>
public sealed class CountdownFightTests(ITestOutputHelper output)
{
    internal static SiloRun Play(string clearance, BotSkill skill, uint seed, string bay = Silo.Bay)
    {
        Level level = CountdownTests.Build(bay);
        GameSim sim = Bays.NewSim(level, bay, Difficulty.Find(clearance));
        return new CountdownBot(sim, skill, seed, bay).Play();
    }

    private void Say(string clearance, BotSkill skill, uint seed, SiloRun run) =>
        output.WriteLine($"{clearance}, {skill.Name} #{seed}: {(run.Done ? "DONE" : run.Died ? "died" : "stopped")} at {run.Seconds:0} s in '{run.Job}'; count stopped at {run.StoppedAt:0} s with {run.LeftAtStop:0} left, "
            + $"least shown {run.LeastLeft:0}; health {run.Health:0}, kills {run.Kills}. {run.Why} [{run.Marks}]");

    [Fact]
    public void OnAgent_ARegularPlayersBot_FinishesEveryTime_TakesMinutesNotOne_AndTheCountIsNeverWhyItLoses()
    {
        // As R31 left it this bot was on the boat in 163 s with the count never under 3:32, and the
        // average bot never got off the first gantry. Now: three goes of three finished, each over
        // three minutes of fighting (a person is perhaps twice as slow as a bot that never looks about
        // it), with the count showing under 2:40 on the first leg and never near nothing.
        float slowest = 0f;
        for (uint seed = 1; seed <= 3; seed++)
        {
            SiloRun run = Play("agent", BotSkill.Good, seed);
            Say("agent", BotSkill.Good, seed, run);
            Assert.True(run.Done, $"The good bot did not finish on Agent (#{seed}): {run.Job}. {run.Why}");
            Assert.True(run.Seconds > 180f, $"Over in {run.Seconds:0} s: the game's last level should take minutes.");
            Assert.True(run.Kills >= 34, $"Only {run.Kills} of them were fought: the rest were walked past.");
            Assert.InRange(run.LeastLeft, 60f, Silo.StartSeconds[0] - 15f);
            slowest = MathF.Max(slowest, run.StoppedAt);

            // The rule the numbers were set by: on Agent, somebody four times as slow as this to each
            // terminal still stops the count. (Five times, as it stands; four is what is held to.)
            float first = run.GuidanceAt, second = run.FuelAt - run.GuidanceAt, third = run.StoppedAt - run.FuelAt;
            float left = Silo.StartSeconds[0] - 4f * first;
            Assert.True(left > 0f, $"Four times slower to guidance ({4f * first:0} s) and the count has run out.");
            left += Silo.TerminalAdds[0] - 4f * second;
            Assert.True(left > 0f, $"Four times slower to the fuel ({4f * second:0} s) and the count has run out.");
            left += Silo.TerminalAdds[0] - 4f * third;
            Assert.True(left > 0f, $"Four times slower to the clamps ({4f * third:0} s) and the count has run out.");
        }

        output.WriteLine($"Agent: the count was stopped by {slowest:0} s at the latest; it starts at {Silo.StartSeconds[0]:0} and each terminal adds {Silo.TerminalAdds[0]:0}.");
    }

    [Fact]
    public void OnSecretAgent_TheSameBot_CanFinish_AndAnAverageOneOnAgentGetsOffTheFirstGantry()
    {
        // Secret Agent is meant to be hard: one go in three is enough to say it can be done. (As R31
        // left it, none in three: once a pair was out, all thirty-two came up the stairs at once.)
        int done = 0;
        for (uint seed = 1; seed <= 3; seed++)
        {
            SiloRun run = Play("secret", BotSkill.Good, seed);
            Say("secret", BotSkill.Good, seed, run);
            done += run.Done ? 1 : 0;
            Assert.True(run.StoppedAt > 0f, $"The good bot never stopped the count on Secret Agent (#{seed}): {run.Job}.");
        }

        Assert.True(done >= 1, "The good bot never finished on Secret Agent.");

        // The average bot stands still in the open and sprays: a poor player. It is not asked to win,
        // only not to be stopped at the first door: two goes in three shut guidance down.
        int past = 0;
        for (uint seed = 1; seed <= 3; seed++)
        {
            SiloRun run = Play("agent", BotSkill.Average, seed);
            Say("agent", BotSkill.Average, seed, run);
            past += run.GuidanceAt > 0f ? 1 : 0;
        }

        Assert.True(past >= 2, $"The average bot shut guidance down only {past} times in 3 on Agent.");
    }

    [Fact]
    public void TheMenOfAStage_KeepTheirPosts_ItIsThePairsWhoCome()
    {
        // Live, the player stood in the lift. Guidance goes down: gantry two's four are called out and
        // two pairs set out. A quarter of a minute on, the pairs have moved towards the player and the
        // four are where the level put them. (R31: all of them ran for the player together, and by the
        // time anyone reached the pit it was empty.)
        Level level = CountdownTests.Build();
        GameSim sim = Bays.NewSim(level, Silo.Bay, Difficulty.Agent);
        Assert.Equal(Silo.PartyEast, level.Def.Mission!.PartiesPressFrom);
        Assert.All(level.Def.Mission.Parties, party => Assert.True(party.Wave >= Silo.PartyEast));
        Assert.All((int[])[Silo.WaveTwo, Silo.WaveOne, Silo.WavePit, Silo.WaveTrench], wave => Assert.True(wave < Silo.PartyEast));
        sim.Devices.Status[CavesRun.Device(level, Silo.Terminal(3))].Opened = true;
        CountdownTests.Run(sim, 16f);
        Assert.Equal(2, sim.PartiesOut);
        foreach (FigureDef man in level.Def.Figures.Where(figure => figure.Guard?.Wave == Silo.WaveTwo))
        {
            FigureState body = sim.Figures.States[CavesRun.Figure(level, man.Id)];
            Assert.False(body.Absent);
            Assert.True(Vector3.Distance(body.Position, man.Position) < 1.5f, $"'{man.Id}' has left his post: {Vector3.Distance(body.Position, man.Position):0.0} m from it.");
        }

        // The pair on the east stair has come up it to the gate: off the landing they appeared on.
        FigureDef stair = level.Def.Figures.First(figure => figure.Guard?.Wave == Silo.PartyEast);
        Assert.True(Vector3.Distance(sim.Figures.States[CavesRun.Figure(level, stair.Id)].Position, stair.Position) > 3f, "The east stair's pair never set out.");
        Assert.All(level.Def.Figures.Where(figure => figure.Guard?.Wave == Silo.PartyLift), man => Assert.False(sim.Figures.States[CavesRun.Figure(level, man.Id)].Absent));
    }

    [Fact]
    public void NoJunctionBox_CanBeShotFromThePitsDoorway_EachIsShotFromInFrontOfIt_AndEachBringsTwoMore()
    {
        // R31: all four were in plain sight from the door you come into the pit by, so the fight was
        // four shots, a wait on the stair and a dash. Each is in an alcove now.
        Level level = CountdownTests.Build();
        GameSim sim = CountdownTests.Quiet(level);
        int south = level.RoomIndex(Silo.PitSide("s"));
        Vector3 At(int box) => new(Silo.BoxesAt[box].At.X * 0.985f, Silo.PitY + 1.3f, Silo.BoxesAt[box].At.Y * 0.985f);
        foreach (float x in (float[])[-8.1f, -7.5f, -6.9f])
        {
            foreach (float z in (float[])[9.3f, 8.6f, 7.9f, 7.2f])
            {
                for (int box = 0; box < Silo.Boxes.Count; box++)
                {
                    Assert.False(level.HasLineOfSight(sim.State, new Vector3(x, Silo.PitY + 1.6f, z), At(box), south), $"Box {box + 1} can be shot from ({x}, {z}), by the pit's door.");
                }
            }
        }

        // From three metres in front of it, each can.
        for (int box = 0; box < Silo.Boxes.Count; box++)
        {
            (Vector2 at, string room) = Silo.BoxesAt[box];
            bool sideWall = MathF.Abs(at.X) > MathF.Abs(at.Y) || room == Silo.Apron;
            Vector3 front = sideWall ? new Vector3(at.X - MathF.Sign(at.X) * 3f, Silo.PitY + 1.6f, at.Y) : new Vector3(at.X, Silo.PitY + 1.6f, at.Y - MathF.Sign(at.Y) * 3f);
            Assert.True(level.HasLineOfSight(sim.State, front, At(box), level.FindRoom(front, south)), $"Box {box + 1} cannot be seen from in front of it.");
        }

        // And there is nowhere in the pit to stand and shoot all four: it has to be gone round.
        int most = 0;
        for (float x = -9f; x <= 9f; x += 0.5f)
        {
            for (float z = -19f; z <= 9f; z += 0.5f)
            {
                Vector3 eye = new(x, Silo.PitY + 1.6f, z);
                int from = level.FindRoom(eye, south);
                int seen = from < 0 ? 0 : Enumerable.Range(0, Silo.Boxes.Count).Count(box => level.HasLineOfSight(sim.State, eye, At(box), from));
                most = Math.Max(most, seen);
            }
        }

        output.WriteLine($"The most junction boxes in sight from any one place in the pit: {most}.");
        Assert.InRange(most, 1, 3);

        // "Break them under fire": live, each of the first three that goes brings a pair out of a ready
        // room, and the fourth is what lets the shutter go.
        // (The player is stood in the lift and is kept alive: nobody comes for the dead.)
        GameSim live = Bays.NewSim(level, Silo.Bay, Difficulty.Agent);
        void Live(float seconds, Func<bool> until)
        {
            for (int i = 0; i < seconds * 60f && !until(); i++)
            {
                live.Vitals.AddArmour(100f);
                live.Step(SilverSight.Sim.Input.PlayerCommand.Idle, CountdownTests.Step);
            }
        }

        foreach (int gantry in (int[])[3, 2, 1])
        {
            live.Devices.Status[CavesRun.Device(level, Silo.Terminal(gantry))].Opened = true;
            Live(0.2f, () => false);
        }

        Live(Silo.PartySeconds + GameSim.PartyHoldSeconds + 1f, () => live.PartiesOut >= 4);
        Assert.Equal(4, live.PartiesOut);
        (int Wave, string Call)[] ready =
        [
            (Silo.PartyReadyOne, "ONE BOX DOWN: TWO MORE, FROM THE WEST READY ROOM"), (Silo.PartyReadyTwo, "TWO BOXES DOWN: TWO MORE, FROM BESIDE THE BOOTH"),
            (Silo.PartyReadyThree, "THREE BOXES DOWN: THE LAST OF THEM, FROM THE WEST"),
        ];
        for (int box = 0; box < 3; box++)
        {
            Assert.Equal(box, live.Mission.DevicesDealtWith(live, "shutters"));
            Assert.DoesNotContain(ready[box].Call, live.Messages);
            live.Devices.Status[CavesRun.Device(level, Silo.Boxes[box])].State = DeviceState.Broken;
            Live(Silo.ReadyPartySeconds + 1f, () => live.PartiesOut >= 5 + box);
            Assert.Equal(5 + box, live.PartiesOut);
            Assert.Contains(ready[box].Call, live.Messages);
            FigureDef one = level.Def.Figures.First(figure => figure.Guard?.Wave == ready[box].Wave);
            Assert.StartsWith("ready.", one.Room);
            Assert.False(live.Figures.States[CavesRun.Figure(level, one.Id)].Absent);
            Assert.Equal(ObjectiveState.Open, live.Mission.StateOf("shutters"));
        }

        live.Devices.Status[CavesRun.Device(level, Silo.Boxes[3])].State = DeviceState.Broken;
        Live(0.5f, () => false);
        Assert.Equal(ObjectiveState.Done, live.Mission.StateOf("shutters"));
        Assert.Equal(4, live.Mission.DevicesDealtWith(live, "shutters"));
        Assert.Equal(7, live.PartiesOut);
    }

    [Fact]
    public void TheRoofComesInAsYouRunTheTrench_APieceAtATime_AheadOfYou_AndWhoeverIsUnderOneIsHurt()
    {
        Level level = CountdownTests.Build();
        FallDef[] falls = level.Def.Mission!.Falls;
        Assert.Equal(6, falls.Length);
        int[] pieces = [.. falls.Select(fall => CavesRun.Prop(level, fall.Prop))];
        Assert.All(pieces, piece => Assert.True(PropShape.Turned(level.Props[piece].Def), "A piece of the roof that is built into its room cannot be seen to fall."));

        // Until Varrick is gone none of it is there, wherever the player stands.
        GameSim sim = Bays.NewSimAt(level, Silo.Bay, Difficulty.Agent, new Vector3(18f, Silo.PitY, 1f), -MathF.PI / 2f);
        sim.Guards.Frozen = true;
        CavesRun run = new(sim);
        run.SendSoldiersAway();
        run.Wait(2f);
        Assert.Equal(0, sim.FallsBegun);
        Assert.All(pieces, piece => Assert.True(sim.State.PropGone[piece]));

        // He goes. The player is stood where the first two let go: both are on their way down, above
        // head height and not yet in anybody's way; then they land, with a noise, and are solid.
        foreach (int gantry in (int[])[3, 2, 1])
        {
            sim.Devices.Status[CavesRun.Device(level, Silo.Terminal(gantry))].Opened = true;
            run.Wait(0.1f);
        }

        foreach (string box in Silo.Boxes)
        {
            sim.Devices.Status[CavesRun.Device(level, box)].State = DeviceState.Off;
        }

        run.Wait(Silo.FloorGoesSeconds + Silo.FloorDropSeconds + 1f, () => sim.FallsBegun >= 2);
        Assert.Equal(2, sim.FallsBegun);
        Assert.Contains("THE ROOF IS COMING IN", sim.Messages);
        run.Wait(0.1f);
        Assert.False(sim.State.PropGone[pieces[0]]);
        Assert.True(sim.State.PropLift[pieces[0]] > 2f && sim.State.PropAway(pieces[0]));
        Assert.False(sim.State.PropGone[pieces[2]] && sim.FallsBegun > 2);
        Assert.DoesNotContain(sim.Events, e => e.Kind == SimEventKind.RockFell);
        run.Wait(1.2f);
        Assert.Equal(0f, sim.State.PropLift[pieces[0]]);
        Assert.False(sim.State.PropAway(pieces[1]));
        Assert.Equal(2, sim.Events.Count(e => e.Kind == SimEventKind.RockFell));
        Assert.Equal(100f, sim.Vitals.Health);

        // They land on alternate sides: the run weaves, and is run all the way to the boat.
        float[] sides = [.. pieces.Select(piece => (level.Props[piece].Def.Min.Z + level.Props[piece].Def.Max.Z) / 2f)];
        for (int i = 1; i < sides.Length; i++)
        {
            Assert.True(sides[i] * sides[i - 1] < 0f, $"Pieces {i} and {i + 1} of the roof land on the same side.");
        }

        run.Walk(CountdownPlayTests.OutByTheTrench[7..]);
        run.Wait(0.5f);
        Assert.Equal(6, sim.FallsBegun);
        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);
        Assert.Equal(100f, sim.Vitals.Health);

        // Stood where one lands, you are hurt by it, a third of a life, and not killed.
        PropDef second = level.Props[pieces[1]].Def;
        GameSim under = Bays.NewSimAt(level, Silo.Bay, Difficulty.Agent, new Vector3((second.Min.X + second.Max.X) / 2f, Silo.PitY, (second.Min.Z + second.Max.Z) / 2f), -MathF.PI / 2f);
        under.Guards.Frozen = true;
        CavesRun slow = new(under);
        slow.SendSoldiersAway();
        foreach (int gantry in (int[])[3, 2, 1])
        {
            under.Devices.Status[CavesRun.Device(level, Silo.Terminal(gantry))].Opened = true;
            slow.Wait(0.1f);
        }

        foreach (string box in Silo.Boxes)
        {
            under.Devices.Status[CavesRun.Device(level, box)].State = DeviceState.Off;
        }

        slow.Wait(Silo.FloorGoesSeconds + Silo.FloorDropSeconds + 1f, () => under.FallsBegun >= 1);
        Assert.Equal(1, under.FallsBegun);
        slow.Wait(1.5f);
        Assert.Contains(under.Events, e => e.Kind == SimEventKind.RockFell);
        Assert.InRange(under.Vitals.Health, 100f - Silo.RoofDamage - 0.5f, 100f - Silo.RoofDamage * Difficulty.Agent.DamageToYou * 0.5f);
        Assert.False(under.PlayerDead);
    }
}
