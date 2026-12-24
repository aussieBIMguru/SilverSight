using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Design;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>
/// SAFEHOUSE after Gavin played it (24 Dec 2026): nothing in the house floats; men are already inside,
/// waiting on the way up; and a few more take fixed places below once the siege is over, never in view.
/// </summary>
public sealed class SafehousePlaytestTests(ITestOutputHelper output)
{
    private const float Step = 1f / 60f;

    private static Level Build() => Bays.BuildRig(Safehouse.Bay, RigTime.Night, -1, []);

    private const float Touch = 0.04f, WallReach = 0.12f, LampReach = 0.2f;

    private static bool PlanOverlap(PropDef a, PropDef c, float slack) =>
        a.Min.X < c.Max.X + slack && c.Min.X < a.Max.X + slack && a.Min.Z < c.Max.Z + slack && c.Min.Z < a.Max.Z + slack;

    /// <summary>How far a box is from the nearest wall of its room, in plan: 0 or less if it touches one.</summary>
    private static float WallGap(Room room, Vector3 min, Vector3 max)
    {
        float nearest = float.MaxValue;
        foreach (RoomEdge edge in room.Edges)
        {
            foreach (Vector2 corner in (Vector2[])[new(min.X, min.Z), new(min.X, max.Z), new(max.X, min.Z), new(max.X, max.Z)])
            {
                nearest = MathF.Min(nearest, Vector2.Dot(corner - edge.A, edge.InwardNormal));
            }
        }

        return nearest;
    }

    /// <summary>
    /// Gavin, 24 Dec 2026: "Some floating objects in rooms like on the roof". Everything the house draws
    /// must be held up by something: the floor, the ceiling, a wall, or another thing that is itself
    /// held up (standing on it, hanging under it, or fixed to its side). The same for lamp fittings,
    /// wall plates, bars and the things you pick up.
    /// </summary>
    [Fact]
    public void NothingInTheHouseFloats()
    {
        Level level = Build();
        LevelDef def = level.Def;
        PropDef[] props = [.. def.Props.Where(prop => !prop.Passing)];
        bool[] held = new bool[props.Length];
        for (int i = 0; i < props.Length; i++)
        {
            Room room = level.Rooms[level.RoomIndex(props[i].Room)];
            held[i] = props[i].Min.Y <= room.Def.FloorY + Touch
                || (!room.Def.OpenSky && props[i].Max.Y >= room.Def.CeilingY - Touch)
                || WallGap(room, props[i].Min, props[i].Max) <= WallReach;
        }

        for (bool grew = true; grew;)
        {
            grew = false;
            for (int i = 0; i < props.Length; i++)
            {
                if (held[i])
                {
                    continue;
                }

                PropDef a = props[i];
                for (int j = 0; j < props.Length && !held[i]; j++)
                {
                    PropDef c = props[j];
                    if (!held[j] || j == i)
                    {
                        continue;
                    }

                    bool onTop = PlanOverlap(a, c, -0.01f) && MathF.Abs(a.Min.Y - c.Max.Y) <= Touch;
                    bool under = PlanOverlap(a, c, -0.01f) && MathF.Abs(a.Max.Y - c.Min.Y) <= Touch;
                    bool beside = PlanOverlap(a, c, Touch) && a.Min.Y < c.Max.Y && c.Min.Y < a.Max.Y;
                    held[i] = onTop || under || beside;
                }

                grew |= held[i];
            }
        }

        List<string> floating = [.. Enumerable.Range(0, props.Length).Where(i => !held[i]).Select(i => $"{props[i].Id} in {props[i].Room} (from {props[i].Min.Y - level.Rooms[level.RoomIndex(props[i].Room)].Def.FloorY:0.00} m up)")];

        // A point fitting is held if it is at the ceiling, on a wall, or on or against a thing.
        bool PointHeld(string roomId, Vector3 at, float reach, bool ceilingCounts)
        {
            Room room = level.Rooms[level.RoomIndex(roomId)];
            Vector3 slack = new(reach);
            return (ceilingCounts && !room.Def.OpenSky && at.Y >= room.Def.CeilingY - reach)
                || at.Y <= room.Def.FloorY + Touch
                || WallGap(room, at, at) <= reach
                || props.Any(prop => at.X >= prop.Min.X - reach && at.X <= prop.Max.X + reach && at.Y >= prop.Min.Y - reach && at.Y <= prop.Max.Y + reach
                    && at.Z >= prop.Min.Z - reach && at.Z <= prop.Max.Z + reach);
        }

        floating.AddRange(def.Lamps.Where(lamp => !lamp.Bare && !PointHeld(lamp.Room, lamp.Position, LampReach, true)).Select(lamp => $"lamp {lamp.Id} in {lamp.Room} at {lamp.Position}"));
        floating.AddRange(def.Buttons.Where(button => !PointHeld(button.Room, button.Position, WallReach, false)).Select(button => $"button {button.Id}"));
        floating.AddRange(def.Devices.Where(device => device.Kind != DeviceKind.Stove && !PointHeld(device.Room, device.Position, WallReach, false)).Select(device => $"device {device.Id}"));
        floating.AddRange(def.Items.Where(item => item.CarriedBy is null && !PointHeld(item.Room, item.Position, Touch, false)).Select(item => $"item {item.Id} at {item.Position}"));
        Assert.True(floating.Count == 0, $"{floating.Count} things hang in the air:\n  " + string.Join("\n  ", floating));
    }

    /// <summary>True if a body's width stood at a place is clear of every solid thing in its room.</summary>
    private static bool ClearFloor(LevelDef def, string room, Vector3 at) => !def.Props.Any(prop =>
        prop.Room == room && at.X > prop.Min.X - 0.35f && at.X < prop.Max.X + 0.35f && at.Z > prop.Min.Z - 0.35f && at.Z < prop.Max.Z + 0.35f
        && prop.Min.Y < at.Y + 1.8f && prop.Max.Y > at.Y + 0.05f);

    [Fact]
    public void MenAreAlreadyInside_OnEveryFloorOfTheClimb_FacingTheDoorYouComeThrough_WithASightOfIt()
    {
        Level level = Build();
        GameSim sim = Bays.NewSim(level, Safehouse.Bay, Difficulty.Agent);
        Assert.Equal([1, 2, 3], Safehouse.Insiders.Select(man => man.Floor).Distinct().Order());
        foreach ((string id, int floor, string part, float x, float z, Vector2 watches) in Safehouse.Insiders)
        {
            GuardState guard = sim.Guards.All.First(g => level.Def.Figures[g.Figure].Id == id);
            FigureState body = sim.Figures.States[guard.Figure];
            Vector3 at = new(x, Safehouse.FloorY(floor), z);

            // In the level from the first step, on duty, and not one of the siege's men.
            Assert.False(body.Absent, $"{id} is not there.");
            Assert.NotEqual(GuardMind.Reserve, guard.Mind);
            Assert.True(guard.Wave < SiegeDef.FirstWave, $"{id} would count as a siege attacker.");
            Assert.Equal(level.RoomIndex(Safehouse.Room(floor, part)), body.Room);
            Assert.True(ClearFloor(level.Def, Safehouse.Room(floor, part), at), $"{id} stands in the furniture.");

            // His face is to the door, and nothing stands between his eyes and it.
            Vector2 to = Vector2.Normalize(watches - new Vector2(x, z));
            Vector2 facing = new(-MathF.Sin(body.Yaw), -MathF.Cos(body.Yaw));
            Assert.True(Vector2.Dot(to, facing) > 0.98f, $"{id} is not facing his door.");
            Vector3 door = new(watches.X - to.X * 0.4f, at.Y + 1.5f, watches.Y - to.Y * 0.4f);
            Assert.True(level.HasLineOfSight(sim.State, at + Vector3.UnitY * 1.6f, door, body.Room), $"{id} cannot see his door.");
        }

        // Left to stand at the heart of a floor, they lose nobody anything: only a wave's men do.
        for (int i = 0; i < 60 * 30; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.Equal(0, sim.FloorsLost);
        Assert.DoesNotContain(sim.Messages, message => message.Contains("THEY HOLD"));
    }

    [Fact]
    public void AnAttackerOfAWave_DoesNotStopOverAFallenMan_HeKeepsComing()
    {
        // Fails without the rule: with the men inside shot down on the climb, eight of the eighteen
        // attackers were still standing over them or searching when the siege was called off.
        Level level = Build();
        GameSim sim = Bays.NewSim(level, Safehouse.Bay, Difficulty.Agent);
        (string id, int floor, string part, float x, float z, _) = Safehouse.Insiders[0];
        GuardState fallen = sim.Guards.All.First(g => level.Def.Figures[g.Figure].Id == id);
        sim.Figures.Hurt(fallen.Figure, 10000f, sim.Seconds, sim.Events);
        for (int i = 0; i < 90; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.True(sim.Figures.States[fallen.Figure].IsDown);
        Vector3 beside = new(x + 2.2f, Safehouse.FloorY(floor), z);
        int room = level.RoomIndex(Safehouse.Room(floor, part));
        sim.Guards.SendWave(SiegeDef.FirstWave, beside, room, sim.Events);
        GuardState man = sim.Guards.All.First(guard => guard.Wave == SiegeDef.FirstWave);
        sim.Figures.Place(man.Figure, beside, 90f * MathF.PI / 180f, room);
        for (int i = 0; i < 60 * 5; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
            Assert.NotEqual(GuardMind.CheckBody, man.Mind);
        }
    }

    /// <summary>A sim in which no wave ever comes, run until the siege is called off, with the player stood somewhere.</summary>
    private static GameSim AfterTheSiege(Level level, Vector3 where, float yaw, out int lateBefore)
    {
        GameSim sim = Bays.NewSimAt(level, Safehouse.Bay, Difficulty.Agent, where, yaw);
        sim.Guards.Frozen = true;
        foreach (GuardState guard in sim.Guards.All)
        {
            if (guard.Wave is >= SiegeDef.FirstWave and < SiegeDef.LateWave)
            {
                guard.Wave = 99;
            }
        }

        for (int i = 0; i < 60 * 400 && !sim.SiegeOver; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.True(sim.SiegeOver);
        lateBefore = sim.LateMenOut;
        for (int i = 0; i < 120; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        return sim;
    }

    private static FigureState Late(GameSim sim, string id) => sim.Figures.States[sim.Guards.All.First(g => sim.Level.Def.Figures[g.Figure].Id == id).Figure];

    [Fact]
    public void TheMenLeftBehind_AreNowhereUntilTheSiegeIsOver_ThenStandOnTheWayDown()
    {
        Level level = Build();
        GameSim fresh = Bays.NewSim(level, Safehouse.Bay, Difficulty.Agent);
        Assert.Equal(4, Safehouse.LateMen.Length);
        foreach ((string id, string room, float x, float y, float z, _) in Safehouse.LateMen)
        {
            Assert.True(Late(fresh, id).Absent, $"{id} is there from the start.");
            Assert.True(ClearFloor(level.Def, room, new Vector3(x, y, z)), $"{id} would stand in the furniture.");
            Assert.True(y <= Safehouse.FloorY(Safehouse.Ground), $"{id} is not lower down.");
        }

        // From the study, where the hold is fought: all of them, the moment it is over, with a word of warning.
        DeviceDef stove = level.Def.Devices.First(device => device.Id == Safehouse.Stove);
        GameSim sim = AfterTheSiege(level, new Vector3(stove.Position.X, Safehouse.FloorY(Safehouse.Top), stove.Position.Z + 0.9f), 0f, out int before);
        Assert.Equal(0, before);
        Assert.Equal(Safehouse.LateMen.Length, sim.LateMenOut);
        Assert.Contains(Safehouse.LateCall, sim.Messages);
        foreach ((string id, string room, float x, float y, float z, _) in Safehouse.LateMen)
        {
            FigureState body = Late(sim, id);
            Assert.False(body.Absent);
            Assert.Equal(level.RoomIndex(room), body.Room);
            Assert.True(Vector3.Distance(body.Position, new Vector3(x, y, z)) < 0.05f, $"{id} is not at his place.");
        }
    }

    [Fact]
    public void AManLeftBehind_DoesNotAppearWhereYouCanSee_OnlyOnceYouHaveGone()
    {
        // Stood in the coal cellar looking at his place: the other three come, he does not.
        Level level = Build();
        (string id, string room, float x, float y, float z, _) = Safehouse.LateMen[2];
        GameSim sim = AfterTheSiege(level, new Vector3(5.2f, y, 4f), 180f, out _);
        Assert.True(level.HasLineOfSight(sim.State, new Vector3(x, y + 1.5f, z), sim.Player.Eye, level.RoomIndex(room)), "The test's player cannot see the place.");
        Assert.True(Late(sim, id).Absent, "He appeared in plain view.");
        Assert.Equal(Safehouse.LateMen.Length - 1, sim.LateMenOut);

        // Out through the stair door and up: once the place is out of sight and far enough, he is there.
        Support.WalkerBot bot = new(sim);
        Assert.True(bot.WalkTo(2.4f, 3f), $"Stopped at {sim.Player.Position}.");
        Assert.True(bot.WalkTo(0.85f, 5.6f));
        Assert.True(bot.WalkTo(0.85f, 10f, seconds: 20f));
        for (int i = 0; i < 60 * 8 && Late(sim, id).Absent; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.False(Late(sim, id).Absent, $"He never came, with the player at {sim.Player.Position}.");
        Assert.False(level.HasLineOfSight(sim.State, new Vector3(x, y + 1.5f, z), sim.Player.Eye, level.RoomIndex(room)));
    }

    /// <summary>
    /// The whole mission with a scripted player and live attackers, for how busy each stretch is: up to
    /// the stove, the burn, the hold from the study, and down to the culvert.
    /// </summary>
    [Theory]
    [InlineData("agent")]
    [InlineData("secret")]
    public void TheWholeMission_WithLiveAttackers_IsBusyOnTheWayUp_AndOnTheWayDown(string difficulty)
    {
        Level level = Build();
        GameSim sim = Bays.NewSim(level, Safehouse.Bay, Difficulty.Find(difficulty));
        SafehouseFightRun run = new(sim, level);
        DeviceDef stove = level.Def.Devices.First(device => device.Id == Safehouse.Stove);

        Assert.True(run.Go(new Vector3(stove.Position.X, Safehouse.FloorY(Safehouse.Top), stove.Position.Z + 0.9f), stove.Room), $"Never reached the stove: stopped at {sim.Player.Position}.");
        float climbSeconds = (float)sim.Seconds, climbFight = run.Fighting;
        int climbMet = run.Met;
        for (int tries = 0; tries < 6 && sim.Mission.StateOf("burn") != ObjectiveState.Done; tries++)
        {
            run.Face(stove.Position);
            run.Wait(Safehouse.BurnSeconds + 0.5f, () => sim.Mission.StateOf("burn") == ObjectiveState.Done, CommandButtons.Use);
        }

        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("burn"));
        run.Wait(600f, () => sim.SiegeOver);
        Assert.True(sim.SiegeOver, "The siege never ended.");
        output.WriteLine("Still up when it ended: " + string.Join(", ", sim.Guards.All
            .Where(guard => guard.Wave is >= SiegeDef.FirstWave and < SiegeDef.LateWave && !sim.Figures.States[guard.Figure].IsDown)
            .Select(guard => $"{level.Def.Figures[guard.Figure].Id} {guard.Mind} in {level.Rooms[sim.Figures.States[guard.Figure].Room].Def.Id}")));
        float holdSeconds = (float)sim.Seconds - climbSeconds, holdFight = run.Fighting - climbFight;
        int holdMet = run.Met - climbMet;

        Assert.True(run.Go(new Vector3(Safehouse.Width + 1.5f, Safehouse.FloorY(Safehouse.Cellar), 6f), Safehouse.Culvert), $"Never reached the culvert: stopped at {sim.Player.Position}.");
        float downSeconds = (float)sim.Seconds - climbSeconds - holdSeconds, downFight = run.Fighting - climbFight - holdFight;
        int downMet = run.Met - climbMet - holdMet;
        run.Wait(3f);

        output.WriteLine($"{difficulty}: up and burn {climbSeconds:0} s ({climbFight:0.0} s fighting, {climbMet} met); hold {holdSeconds:0} s ({holdFight:0.0} s, {holdMet} met); down {downSeconds:0} s ({downFight:0.0} s, {downMet} met). Whole: {sim.Seconds:0} s, {run.Fighting:0.0} s fighting, {run.Met} met. Outcome {sim.Mission.Outcome}.");
        Assert.Empty(run.AppearedInView);
        Assert.True(climbMet >= Safehouse.Insiders.Length - 1, $"Only {climbMet} met on the way up.");
        Assert.True(downMet >= Safehouse.LateMen.Length - 1, $"Only {downMet} met on the way down.");
        Assert.True(holdMet >= 12, $"Only {holdMet} of the waves' men reached the study while it was held.");
        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);
    }
}
