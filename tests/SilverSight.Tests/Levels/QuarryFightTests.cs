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
using SilverSight.Tests.Support;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>
/// QUARRY fought with everybody live (R48), by a bot that keeps to the road, shoots whoever it sees and hides from
/// nobody (<see cref="LairFighter"/>): down it from the start, and up it once the bearings are copied.
/// </summary>
public sealed class QuarryFightTests(ITestOutputHelper output)
{
    /// <summary>
    /// The farthest off anybody stops to trade shots, in metres. The best shot's own 45 has it duel with the whole pit from the
    /// foot of the first ramp, for five minutes, while the tunnels send more: nobody climbing out for their life does that.
    /// </summary>
    private const float FarthestDuel = 26f;

    /// <summary>The road from the relay to the truck, by the stretch.</summary>
    private static readonly (string Name, (float X, float Z)[] Places)[] Up =
    [
        ("the floor", [(90f, 65f), (100f, 54f), (92f, 49f)]),
        ("the first ramp", [(80f, 49f), (50f, 49f)]),
        ("the low bench", [(37f, 50f), (37f, 82f), (46f, 87f), (57f, 90.6f)]),
        ("the second ramp", [(57f, 91f), (62f, 93f), (97f, 93f)]),
        ("the middle bench", [(97f, 98f), (124f, 98f), (132f, 90f), (132f, 40f), (127f, 29f), (110f, 28f), (103f, 25f)]),
        ("the third ramp", [(98f, 25f), (63f, 25f)]),
        ("the high bench", [(63f, 16f), (36f, 14f), (13f, 20f), (13f, 104f), (24f, 110f), (56f, 111f), (57f, 117f)]),
        ("the last ramp", [(62f, 117f), (97f, 117f)]),
        ("the rim", [(97f, 125f), (74f, 126f), (44f, 126f), (12f, 125f), (8f, 116f), (8f, 67f)]),
    ];

    private sealed record Run(bool Won, string Where, string Log, float Took);

    private static Run Climb(string clearance, BotSkill skill, uint seed) => Climb(clearance, skill, seed, launcher: true);

    private static Run Climb(string clearance, BotSkill skill, uint seed, bool launcher)
    {
        Level level = Bays.BuildRig(Quarry.Bay, RigTime.Day, -1, []);
        GameSim sim = Bays.NewSimAt(level, Quarry.Bay, Difficulty.Find(clearance), new Vector3(94.6f, 0f, 68.8f), MathF.PI);

        // The bearings are his before anybody knows he is there.
        sim.Guards.Frozen = true;
        sim.Devices.Give(ItemKind.Quest, key: Quarry.Unlocked);
        for (int i = 0; i < 600 && sim.Mission.StateOf("bearings") != ObjectiveState.Done; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = i > 5 ? CommandButtons.Use : CommandButtons.None }, 1f / 60f);
        }

        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("bearings"));
        // The launcher is from the store, if he went by it: found as anybody finds it.
        if (launcher)
        {
            Vector3 stood = sim.Player.Position;
            sim.Player.Place(level, new Vector3(24.2f, Quarry.MiddleY, 63f), 0f);
            for (int i = 0; i < 90; i++)
            {
                sim.Step(PlayerCommand.Idle, 1f / 60f);
            }

            Assert.True(sim.Weapons.SlotOf("anvil") >= 0);
            sim.Player.Place(level, stood, MathF.PI);
        }

        // And the relay is down, which the truck asks for (28 Dec 2026).
        sim.Explode(new Vector3(98f, 0.6f, 72f), 3f, 500f, planted: true);
        sim.Vitals.Heal(100f);
        sim.Guards.Frozen = false;
        return Go(sim, skill, seed, Up);
    }

    /// <summary>The height of the ground at a point: the open ground is first in the level's list, before the tunnels under it.</summary>
    internal static float Ground(Level level, float x, float z) =>
        level.Rooms.First(room => x >= room.Def.Outline.Min(corner => corner.X) && x <= room.Def.Outline.Max(corner => corner.X)
            && z >= room.Def.Outline.Min(corner => corner.Y) && z <= room.Def.Outline.Max(corner => corner.Y)).FloorAt(new Vector2(x, z));

    /// <summary>
    /// One step against a helicopter that is fighting and near enough, as a person would who has the launcher: get it out,
    /// hold the sight on until it locks, fire, wait to see. Without the launcher it goes on its way and leaves it be.
    /// </summary>
    private static PlayerCommand? AtTheHelicopter(GameSim sim, BotSkill skill, uint seed, int step, int krieg)
    {
        const float near = 45f;
        int slot = sim.Weapons.SlotOf("anvil");
        bool holding = slot >= 0 && sim.Weapons.CurrentIndex == slot;
        int target = -1;
        for (int i = 0; i < 3; i++)
        {
            if (sim.HelicopterDoing(i) == HelicopterStage.Attacking && Vector3.Distance(sim.HelicopterAt(i), sim.ViewEye) < near)
            {
                target = i;
            }
        }

        bool any = slot >= 0 && sim.Weapons.Slots[slot].Magazine + sim.Weapons.Slots[slot].Reserve > 0;
        // Ten seconds of trying with nothing to show for it: walk on for five.
        bool wasted = step % 900 >= 600 && !sim.Locked;
        if (target < 0 || !any || wasted)
        {
            return holding ? PlayerCommand.Idle with { SelectWeapon = krieg + 1 } : null;
        }

        if (!holding)
        {
            return PlayerCommand.Idle with { SelectWeapon = slot + 1 };
        }

        // One in the air already: see what it does.
        if (sim.Thrown.Any(thing => thing.Kind == SilverSight.Sim.Weapons.WeaponKind.Rocket))
        {
            return PlayerCommand.Idle;
        }

        // The error wanders round slowly, as a hand does.
        float off = skill.AimErrorDegrees * MathF.PI / 180f * 0.5f, turn = step * 0.05f + seed;
        Vector3 to = Vector3.Normalize(sim.HelicopterAt(target) - sim.ViewEye);
        float yaw = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) + off * MathF.Sin(turn) - sim.Player.Yaw, MathF.Tau);
        float pitch = MathF.Asin(to.Y) + off * MathF.Cos(turn * 1.3f) - sim.Player.Pitch;
        return new PlayerCommand(Vector2.Zero, Math.Clamp(yaw, -0.12f, 0.12f), Math.Clamp(pitch, -0.12f, 0.12f), CommandButtons.Aim | (sim.Locked && step % 6 == 0 ? CommandButtons.Fire : CommandButtons.None));
    }
    private static Run Go(GameSim sim, BotSkill skill, uint seed, (string Name, (float X, float Z)[] Places)[] way)
    {
        double from = sim.Seconds;
        int krieg = Math.Max(0, sim.Weapons.SlotOf("krieg"));
        int steps = 0;
        float engage = skill.AimErrorDegrees > 3f ? 11f : 18f + (skill.AimErrorDegrees > 1f ? 0f : FarthestDuel);
        LairFighter bot = new(sim, skill, seed, krieg + 1) { PullsTheTrigger = true, EngageMetres = MathF.Min(FarthestDuel, engage), AlsoFights = () => AtTheHelicopter(sim, skill, seed, steps++, krieg) };
        List<string> log = [];
        foreach ((string name, (float X, float Z)[] places) in way)
        {
            double began = sim.Seconds;
            float health = sim.Vitals.Health + sim.Vitals.Armour;
            bool done = places.All(place => bot.GoTo(place.X, place.Z, floorY: Ground(sim.Level, place.X, place.Z)));
            log.Add($"  {name}{(done ? string.Empty : " (STOPPED)")} took {sim.Seconds - began:0} s and {health - sim.Vitals.Health - sim.Vitals.Armour:0} (door gun {sim.DoorGunHurt:0}): {sim.Vitals.Health:0}+{sim.Vitals.Armour:0}, down {sim.Guards.All.Count(guard => sim.Figures.States[guard.Figure].IsDown)}, heli {sim.HelicopterDoing(0)} {sim.HelicopterDoing(1)} {sim.HelicopterDoing(2)}, {sim.MouthMenSent} out of tunnels, rounds {string.Join(' ', sim.Weapons.Slots.Select(slot => $"{slot.Definition.Id}:{slot.Magazine}+{slot.Reserve}"))}, at {sim.Player.Position:0.0}");
            if (sim.Mission.Outcome == MissionOutcome.Complete)
            {
                break;
            }

            if (!done || sim.PlayerDead)
            {
                return new Run(false, name, string.Join(Environment.NewLine, log), (float)(sim.Seconds - from));
            }
        }

        return new Run(true, string.Empty, string.Join(Environment.NewLine, log), (float)(sim.Seconds - from));
    }

    [Theory]
    [InlineData("agent", "average", 12, 5)]
    [InlineData("secret", "good", 12, 5)]
    [InlineData("covert", "near-perfect", 12, 3)]
    public void TheWayUp_CanBeFought_WithEverySentryStillThere(string clearance, string player, int runs, int atLeast) =>
        Report("up", clearance, player, runs, atLeast, Climb);

    /// <summary>Whoever passed the store by can still get out on the first clearance.</summary>
    [Fact]
    public void TheWayUp_CanBeFoughtWithoutTheLauncher_OnAgent() =>
        Report("up without", "agent", "average", 12, 3, static (clearance, skill, seed) => Climb(clearance, skill, seed, launcher: false));

    private void Report(string way, string clearance, string player, int runs, int atLeast, Func<string, BotSkill, uint, Run> play)
    {
        BotSkill skill = BotSkill.All.Single(candidate => candidate.Name == player);
        Run[] done = new Run[runs];
        Parallel.For(0, runs, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i => done[i] = play(clearance, skill, (uint)i + 1u));
        for (int i = 0; i < runs; i++)
        {
            output.WriteLine($"#{i + 1} {way} {clearance}/{player}: {(done[i].Won ? "THROUGH" : "stopped on " + done[i].Where)} after {done[i].Took:0} s");
            output.WriteLine(done[i].Log);
        }

        int won = done.Count(run => run.Won);
        output.WriteLine($"{way} {clearance}/{player}: through {won} times in {runs}, in {string.Join(' ', done.Where(run => run.Won).Select(run => run.Took.ToString("0")))} s.");
        Assert.True(won >= atLeast, $"On {clearance} a player who is {player} got {way} {won} times in {runs}; {atLeast} were asked.");
    }

    [Theory]
    [InlineData("agent", "average", 12, 5)]
    [InlineData("secret", "good", 12, 5)]
    [InlineData("covert", "near-perfect", 12, 3)]
    public void TheWayDown_CanBeFought(string clearance, string player, int runs, int atLeast) =>
        Report("down", clearance, player, runs, atLeast, static (difficulty, skill, seed) =>
        {
            GameSim sim = Bays.NewSim(Bays.BuildRig(Quarry.Bay, RigTime.Day, -1, []), Quarry.Bay, Difficulty.Find(difficulty));
            (string Name, (float X, float Z)[] Places)[] down = [.. Up.Reverse().Select(stretch => (stretch.Name, stretch.Places.Reverse().ToArray()))];
            down[0].Places = [(44f, 126f), (74f, 126f), (97f, 125f)];
            return Go(sim, skill, seed, down);
        });
}
