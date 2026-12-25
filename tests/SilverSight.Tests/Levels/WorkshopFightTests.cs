using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>
/// WORKSHOP fought by a bot against the live waves, at each clearance (R34). R32's play test kept its
/// player alive and put a man down for every two seconds he had sight of it; this one shoots, is shot,
/// runs out of rounds and dies. It does what a player who has read the briefing does: the gun from
/// Quill, the two finished gadgets to their places, the rifle and a vest off the range's table, a post
/// in the yard, back to Quill for the Kettle and the Hook as he finishes them, a fresh vest when the
/// one it has is gone, their rifles off the cobbles when it runs low, the envelope where it is asked
/// for, and Quill seen to the car.
/// </summary>
public sealed class WorkshopFightTests(ITestOutputHelper output)
{
    /// <summary>How one run ended.</summary>
    internal sealed record Played(bool Won, bool Died, float Seconds, float Siege, WorkshopFight Run, GameSim Sim, int Down, string Why);

    /// <summary>Where to stand to take each vest: the open side of whatever it lies on.</summary>
    internal static Vector3 StandFor(ItemDef vest) => vest.Id switch
    {
        Workshop.RangeVest => new Vector3(12.95f, 0f, 14.3f),
        Workshop.ShopVest => new Vector3(8.6f, 0f, 9.85f),
        Workshop.LoftVest => new Vector3(10.1f, Workshop.LoftY, 13.45f),
        _ => new Vector3(vest.Position.X, 0f, vest.Position.Z - 0.45f),
    };

    /// <summary>
    /// Plays the mission through once, with a bot of a skill that really fights or (with a yardstick)
    /// a player who is kept alive and puts down each man who has had sight of it that many seconds.
    /// </summary>
    /// <param name="difficulty">The clearance.</param>
    /// <param name="skill">The bot's skill, or null with a yardstick.</param>
    /// <param name="seed">The bot's form on the day.</param>
    /// <param name="yardstick">Seconds a man is in sight before he goes down, for a player who is kept alive; 0 for a bot that fights.</param>
    /// <param name="inside">
    /// True to hold from inside the arch, a few paces back from its doors, where they must come through a
    /// doorway to get at you and the fight is at five metres and not twenty. False to hold from the yard,
    /// which is the only way to let none of them inside (Covert Agent).
    /// </param>
    internal static Played Play(string difficulty, BotSkill? skill, uint seed, float yardstick = 0f, bool inside = false)
    {
        Level level = WorkshopTests.Build();
        GameSim sim = Bays.NewSim(level, Workshop.Bay, Difficulty.Find(difficulty));
        WorkshopFight run = new(sim, level, skill, seed, yardstick);
        int quill = Enumerable.Range(0, level.Figures.Count).First(i => level.Figures[i].Def.Id == Workshop.Quill);
        HashSet<string> givenUp = [];

        // Where to stand for whoever was last announced: a player reads "TWO OVER THE WALL" and turns to
        // face the coal stage. Each is in the yard, a few paces from the arch, with a clear view of that way in.
        string PostRoom() => inside ? Workshop.Shop : Workshop.YardMain;
        Vector3 Post()
        {
            if (inside)
            {
                return new Vector3(6.5f, 0f, 11f);
            }

            int next = sim.SiegeWavesOut < Workshop.Squads.Length && sim.NextWaveIn <= Workshop.WarningSeconds ? sim.SiegeWavesOut : sim.SiegeWavesOut - 1;
            return (next >= 0 ? Workshop.Squads[next].Way : Workshop.Way.Gate) switch
            {
                Workshop.Way.Wall => new Vector3(2.2f, 0f, 20.4f),
                Workshop.Way.RangeDoor => new Vector3(9.6f, 0f, 20.2f),
                Workshop.Way.ArchDoors => new Vector3(8.2f, 0f, 21.4f),
                _ => new Vector3(6.4f, 0f, 23.4f),
            };
        }
        bool Set(string spot) => sim.Devices.Status[WorkshopTests.IndexOf(level, spot)].Opened;
        bool Playing() => !sim.PlayerDead && sim.Mission.Outcome == MissionOutcome.Playing && sim.Seconds < 900.0;

        void SetAt(string spot, float x, float y, float z)
        {
            DeviceDef place = WorkshopTests.Device(level, spot);
            if (!run.Go(new Vector3(x, y, z), place.Room, 60f) || !run.Work(place.Position, Devices.TrapSetSeconds + 0.3f, () => Set(spot)))
            {
                run.Wait(0.5f, errand: true);
            }
        }

        void ToQuill()
        {
            Vector3 at = sim.Figures.States[quill].Position, away = sim.Player.Position - at;
            away.Y = 0f;
            away = away.LengthSquared() > 0.01f ? Vector3.Normalize(away) : Vector3.UnitZ;
            run.Go(at + away * 1.6f, Workshop.Shop, 30f);
            run.Wait(0.4f, errand: true);
        }

        // To Quill for the gun; the two finished gadgets off their benches; the rifle and a vest off the range's table.
        ToQuill();
        run.Arm("harrow12");
        run.Go(new Vector3(1.4f, 0f, 9.3f), Workshop.Shop);
        run.Go(new Vector3(1.4f, 0f, 4.3f), Workshop.Shop);
        run.Go(new Vector3(12.9f, 0f, 13.8f), Workshop.Range);
        run.Arm(WorkshopFight.Rifle);

        // The Door-Knocker at the gate (its hands off the gate itself), the Nightingale at the foot of the stage.
        run.Go(new Vector3(9f, 0f, 30f), Workshop.YardMain);
        run.OpensDoors = false;
        SetAt(Workshop.KnockerSpot, WorkshopTests.Device(level, Workshop.KnockerSpot).Position.X, 0f, Workshop.YardZ1 - 0.9f);
        run.OpensDoors = true;
        SetAt(Workshop.NightingaleSpot, Workshop.StageX1 - 0.6f, 0f, Workshop.StageZ1 + 0.9f);

        // The siege: an errand whenever there is one, the post when there is not.
        bool secret = difficulty != "agent", envelopeTried = false;
        while (!sim.SiegeOver && Playing())
        {
            bool kettleDue = sim.SiegeWavesOut >= Workshop.SquadsBefore(3) && !Set(Workshop.KettleSpot) && !givenUp.Contains(Workshop.Kettle);
            bool hookDue = sim.SiegeWavesOut >= Workshop.SquadsBefore(4) && !Set(Workshop.HookSpot) && !givenUp.Contains(Workshop.Hook);
            double began = sim.Seconds;

            // While anyone who has come for Quill is on his feet, or is about to set out, no errand:
            // the doors he will come by are watched until he is down.
            bool forQuill = run.SnatchersUp() || (sim.SiegeWavesOut < Workshop.Squads.Length && sim.NextWaveIn <= Workshop.WarningSeconds
                && Workshop.Squads[sim.SiegeWavesOut].Way is Workshop.Way.RangeDoor or Workshop.Way.ArchDoors);
            if (run.Mortal && sim.Vitals.Health + sim.Vitals.Armour < WorkshopFight.FleeBelow && !givenUp.Contains(Workshop.Medical))
            {
                // Badly hurt: it breaks off and runs for Quill's medicine chest, and presses until it
                // has done what it can. (Whoever is after it follows it in, and is fought from there.)
                ButtonDef chest = level.Def.Buttons.Single(button => button.Id == Workshop.Medical);
                run.Fleeing = true;
                bool there = run.Go(new Vector3(chest.Position.X, 0f, chest.Position.Z + 0.85f), Workshop.Shop, 30f);
                bool mended = there && run.Press(chest.Position, 5f, () => sim.Vitals.Health >= 95f);
                run.Fleeing = false;
                if (!mended)
                {
                    run.Wait(0.3f, errand: true);
                }
            }
            else if (forQuill)
            {
                if (Vector3.Distance(sim.Player.Position, Post()) > 1.5f)
                {
                    run.Go(Post(), PostRoom(), 20f);
                }
                else
                {
                    run.Wait(0.5f, () => sim.SiegeOver);
                }
            }
            else if (kettleDue && !sim.Devices.Quest.Contains(Workshop.Kettle))
            {
                ToQuill();
            }
            else if (kettleDue)
            {
                SetAt(Workshop.KettleSpot, 12.2f, 0f, 15.1f);
            }
            else if (hookDue && !sim.Devices.Quest.Contains(Workshop.Hook))
            {
                ToQuill();
            }
            else if (hookDue)
            {
                SetAt(Workshop.HookSpot, Workshop.MainDoor.X, Workshop.LoftY, 15.1f);
            }
            else if (secret && !envelopeTried && sim.SiegeWavesOut >= Workshop.SquadsBefore(2))
            {
                ItemDef item = level.Def.Items.Single(thing => thing.Id == Workshop.Envelope);
                envelopeTried = run.Go(new Vector3(item.Position.X + 0.4f, Workshop.CabinFloorY, item.Position.Z), item.Room, 60f);
            }
            else if (run.Mortal && sim.Vitals.Health < 70f && !givenUp.Contains(Workshop.Medical))
            {
                // Hurt, and nobody about: the medicine chest.
                ButtonDef chest = level.Def.Buttons.Single(button => button.Id == Workshop.Medical);
                if (!run.Go(new Vector3(chest.Position.X, 0f, chest.Position.Z + 0.85f), Workshop.Shop, 40f) || !run.Press(chest.Position, 4f, () => sim.Vitals.Health >= 95f))
                {
                    run.Wait(0.3f, errand: true);
                }
            }
            else if (run.Mortal && sim.Vitals.Armour < 25f && sim.Difficulty.ArmourToFind && run.NearestVest() is ItemDef vest && !givenUp.Contains(vest.Id))
            {
                // A fresh vest, from wherever the nearest one is.
                run.Go(StandFor(vest), vest.Room, 40f);
                run.Wait(0.3f, errand: true);
                if (sim.Vitals.Armour < 25f)
                {
                    givenUp.Add(vest.Id);
                }
            }
            else if ((run.Low && run.NearestGun() is not null) || (run.CouldUseRounds && run.NearestGun(14f) is not null))
            {
                // Their rifles, off the cobbles: far when it is nearly out, near whenever it is not full.
                Vector3 gun = run.NearestGun(run.Low ? 30f : 14f)!.Value;
                run.Go(gun, level.Rooms[Math.Max(0, level.FindRoom(gun + Vector3.UnitY * 0.3f, sim.Player.Room))].Def.Id, 20f);
                run.Wait(0.2f, errand: true);
            }
            else if (Vector3.Distance(sim.Player.Position, Post()) > 1.5f)
            {
                // Taking position for whoever was last announced is something to do, and is counted as such.
                run.Go(Post(), PostRoom(), 20f);
            }
            else
            {
                run.Wait(0.5f, () => sim.SiegeOver);
            }

            // Nothing in this loop may spin without the clock moving.
            if (sim.Seconds - began < 0.01)
            {
                run.Wait(0.25f);
            }
        }

        float siege = sim.SiegeSeconds;

        // Quill to the car: stand where the yard, the gate they come by and the back gate can all be seen, until he is through.
        run.Go(new Vector3(15f, 0f, 25f), Workshop.YardMain, 30f);
        run.Wait(90f, () => sim.People.IsOut(quill) || !sim.Figures.States[quill].IsAlive || !Playing());
        run.Go(new Vector3(Workshop.LaneCarX0 + 0.8f, 0f, 21.5f), Workshop.LaneCar, 30f);
        run.Wait(20f, () => !Playing());
        int down = sim.Guards.All.Count(guard => sim.Figures.States[guard.Figure].IsDown);
        return new Played(sim.Mission.Outcome == MissionOutcome.Complete, sim.PlayerDead, (float)sim.Seconds, siege, run, sim, down, sim.Mission.FailedBecause ?? string.Empty);
    }

    internal static void Report(ITestOutputHelper output, string who, Played played, bool said = false)
    {
        if (said)
        {
            foreach (string line in played.Run.Said)
            {
                output.WriteLine(line);
            }
        }

        WorkshopFight run = played.Run;
        GameSim sim = played.Sim;
        output.WriteLine($"{who}: {(played.Died ? "DIED" : sim.Mission.Outcome.ToString())} {played.Why} at {played.Seconds:0} s; siege {played.Siege:0} s; health {sim.Vitals.Health:0}; down {played.Down} of {sim.Guards.All.Count}, by traps {sim.DownedByTraps}.");
        output.WriteLine($"   Fighting {run.Fighting:0.0} s, errands {run.Errands:0.0} s, nothing to do {run.Idle:0.0} s (longest {run.LongestIdle:0.0} s). Traps: steam {run.Sprung[0]}, blast {run.Sprung[1]}, dazzle {run.Sprung[2]}, drop {run.Sprung[3]}. Ground lost {sim.FloorsLost}. Quill held longest {run.QuillHeld:0.0} s{(sim.SnatchDone ? " and killed by them" : string.Empty)}, vests {sim.Devices.ArmourTaken}. Rounds left {sim.Weapons.Current?.Magazine}+{sim.Weapons.Current?.Reserve}.");
    }

    [Theory]
    [InlineData("agent", 1u, true)]
    [InlineData("agent", 2u, false)]
    [InlineData("secret", 1u, true)]
    [InlineData("secret", 2u, true)]
    public void AGoodBot_WinsAtAgentAndSecretAgent_InThreeToFourMinutes_WithQuillAtTheCar(string difficulty, uint seed, bool inside)
    {
        // "Good" aims, fires in bursts and plants its feet. R32's level killed it at both clearances.
        Played played = Play(difficulty, BotSkill.Good, seed, inside: inside);
        Report(output, $"{difficulty}, good #{seed}{(inside ? " from inside the doors" : " from the yard")}", played, said: true);
        Assert.True(played.Won, $"{(played.Died ? "Died" : "Not finished")} {played.Why} at {played.Seconds:0} s with {played.Down} down.");
        Assert.InRange(played.Seconds, 150f, 280f);
        Assert.True(played.Run.LongestIdle <= WorkshopPlayTests.LongestIdleSeconds, $"Nothing to do for {played.Run.LongestIdle:0.0} s at a stretch.");
        Assert.True(played.Sim.TrapsSprung >= 2);
        Assert.False(played.Sim.SnatchDone);
    }

    [Fact]
    public void ANearPerfectBot_WinsAtCovertAgent_FromTheYard_WithNoneOfThemInsideTheArch()
    {
        // Covert Agent is for the best: no vests, and one of them inside the arch for five seconds fails it.
        Played played = Play("covert", BotSkill.NearPerfect, 1u);
        Report(output, "covert, near-perfect #1 from the yard", played, said: true);
        Assert.True(played.Won, $"{(played.Died ? "Died" : "Not finished")} {played.Why} at {played.Seconds:0} s with {played.Down} down.");
        Assert.Equal(0, played.Sim.FloorsLost);
        Assert.Equal(ObjectiveState.Done, played.Sim.Mission.StateOf("envelope"));
    }

    [Theory]
    [InlineData(1u)]
    [InlineData(2u)]
    [InlineData(3u)]
    public void AnAverageBot_WhoStandsAndHoldsTheTriggerDown_IsMeasuredAtAgent_AndIsNotExpectedToWin(uint seed)
    {
        // Said plainly: the "average" bot (a beat slow, sprays from the hip, never crouches or uses a
        // doorway) has not won this at Agent in any run tried (0 of 12 on 25 Dec 2026; it puts down
        // 10 to 37 of the 38). The good bot wins every time. This keeps the number in view: how far it
        // gets, and that what there is to help it (traps, vests, the medicine chest) is used.
        Played played = Play("agent", BotSkill.Average, seed, inside: true);
        Report(output, $"agent, average #{seed} from inside the doors", played);
        Assert.True(played.Down >= 8, $"Only {played.Down} down.");
        Assert.True(played.Sim.TrapsSprung >= 2);
    }
}
