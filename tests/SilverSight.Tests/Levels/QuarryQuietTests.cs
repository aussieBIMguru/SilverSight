using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>That QUARRY's way down can be done quietly on Covert Agent, a stretch at a time (R48).</summary>
public sealed class QuarryQuietTests(ITestOutputHelper output)
{
    private const float Step = 1f / 60f, WaitSeconds = 40f;

    private static readonly Level Built = Bays.BuildRig(Quarry.Bay, RigTime.Day, -1, []);

    /// <summary>Whether anybody near enough to matter is looking the player's way, with nothing between.</summary>
    private static bool Faced(GameSim sim) => sim.Guards.All.Any(guard =>
    {
        FigureState body = sim.Figures.States[guard.Figure];
        Vector3 to = sim.Player.Position - body.Position;
        return !body.Absent && !body.IsDown && to.Length() < 30f
            && MathF.Abs(MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - body.Yaw, MathF.Tau)) < 80f * MathF.PI / 180f
            && sim.Level.HasLineOfSight(sim.State, body.Position + Vector3.UnitY * 1.62f, sim.Player.Eye, body.Room);
    });

    /// <summary>
    /// Somebody crouching with the silencer on, who shoots whoever they see half the time and leaves everybody be the other half,
    /// and waits for a back to turn before each leg. If this gets through now and then, a person who peeks and picks their moment does.
    /// </summary>
    [Theory]
    [InlineData("the rim")]
    [InlineData("the high bench")]
    [InlineData("the middle bench")]
    [InlineData("the low bench")]
    [InlineData("the floor")]
    public void EveryStretchDown_CanBeDoneUnnoticed_OnCovert(string stretch)
    {
        (Vector3 start, (float X, float Z)[] way) = stretch switch
        {
            "the rim" => (Vector3.Zero, new (float, float)[] { (36f, 128f), (62f, 128f), (74f, 128f), (97f, 125f), (97f, 117f), (62f, 117f) }),
            "the high bench" => (new Vector3(57f, Quarry.HighY, 114f), [(56f, 111f), (36f, 111f), (24f, 108f), (12f, 98f), (12f, 78f), (12f, 60f), (12f, 40f), (16f, 20f), (34f, 14f), (48f, 20f), (63f, 20f), (63f, 25f), (98f, 25f)]),
            "the middle bench" => (new Vector3(103f, Quarry.MiddleY, 27f), [(104f, 28f), (124f, 30f), (134f, 48f), (134f, 62f), (136f, 82f), (132f, 96f), (118f, 97f), (98f, 97f), (97f, 93f), (62f, 93f)]),
            "the low bench" => (new Vector3(58f, Quarry.LowY, 91f), [(58f, 89f), (46f, 87f), (37f, 82f), (37f, 66f), (37f, 50f), (50f, 49f), (80f, 49f)]),
            _ => (new Vector3(88f, 0f, 50f), [(92f, 49f), (94f, 58f), (94.6f, 68.6f)]),
        };

        const int tries = 24, atLeast = 4;
        string[] ends = new string[tries];
        Parallel.For(0, tries, new ParallelOptions { MaxDegreeOfParallelism = 4 }, n =>
        {
            GameSim sim = Bays.NewSim(Built, Quarry.Bay, Difficulty.CovertAgent, seed: (uint)(n + 1) * 17u);
            Idle(sim, 1f, CommandButtons.None);
            sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Special }, Step);
            Idle(sim, 2.5f + n % 20, CommandButtons.None);
            if (start != Vector3.Zero)
            {
                sim.Player.Place(sim.Level, start, 0f);
                Assert.True(sim.Player.Room >= 0);
            }

            // Caught is made out, not glimpsed.
            bool Noticed() => sim.Guards.AlarmOn || sim.Guards.All.Any(guard => guard.HasSpotted && !sim.Figures.States[guard.Figure].IsDown);
            LairFighter bot = new(sim, BotSkill.NearPerfect with { Strafes = false }, (uint)n + 1u, 1)
            {
                PullsTheTrigger = true, FightsWhen = n % 2 == 0 ? null : static () => false, Always = CommandButtons.Crouch, Stop = Noticed,
            };
            ends[n] = "through";
            foreach ((float x, float z) in way)
            {
                for (float t = 0f; t < WaitSeconds && Faced(sim) && !Noticed(); t += Step)
                {
                    Idle(sim, Step / 2f, CommandButtons.Crouch);
                }

                if (!bot.GoTo(x, z, floorY: QuarryFightTests.Ground(sim.Level, x, z)))
                {
                    ends[n] = $"({x}, {z}){(sim.PlayerDead ? " dead" : Noticed() ? " alarm " + sim.Guards.AlarmOn + ", noticed by " + NoticedBy(sim) : $" stuck at {sim.Player.Position:0.0} in {(sim.Player.Room < 0 ? "nowhere" : sim.Level.Rooms[sim.Player.Room].Def.Id)}, {sim.Mission.Outcome}")}";
                    break;
                }
            }
        });

        output.WriteLine($"{stretch}: {string.Join(", ", ends.GroupBy(end => end).OrderByDescending(group => group.Count()).Select(group => $"{group.Count()} {group.Key}"))}");
        int through = ends.Count(end => end == "through");
        Assert.True(through >= atLeast, $"{stretch} was crossed unnoticed {through} times in {tries}; {atLeast} were asked. {string.Join(", ", ends)}");
    }

    /// <summary>Whoever is onto the player, and from how far along and how far up or down.</summary>
    private static string NoticedBy(GameSim sim) => string.Join(" and ", sim.Guards.All.Where(guard => guard.Mind is not (GuardMind.Down or GuardMind.Reserve) && (guard.SeesPlayer || guard.HasSpotted)).Take(2).Select(guard =>
    {
        FigureState body = sim.Figures.States[guard.Figure];
        Vector3 to = sim.Player.Position - body.Position;
        return $"{sim.Level.Def.Figures[guard.Figure].Id} at {MathF.Round(new Vector2(to.X, to.Z).Length() / 5f) * 5f:0} m, {to.Y:0} up";
    }));

    private static void Idle(GameSim sim, float seconds, CommandButtons hold)
    {
        for (float t = 0f; t < seconds; t += Step)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = hold }, Step);
        }
    }
}
