using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>
/// RAID's decks passed without a shot (R43, P5; Gavin: "quietly or not"). A player who looks before going:
/// at each corner it waits until nobody is facing the stretch ahead, then goes down it crouched. It never
/// fires, so what it can do a patient person can.
/// </summary>
public sealed class RaidSneakTests(ITestOutputHelper output)
{
    /// <summary>The corners from the yard to the lever frame, with the height of each floor.</summary>
    internal static readonly (float X, float Z, float Y)[] Corners =
    [
        (6f, 38f, 0f), (6f, 31.5f, 0f), (34f, 31.5f, 0f), (38f, 28f, 0f), (38f, 14f, 0f), (43.3f, 10.3f, 0f), (43.3f, 30.3f, Raid.DeckOneY),
        (34f, 30.3f, Raid.DeckOneY), (21.4f, 28.6f, Raid.DeckOneY), (21.4f, 24.8f, Raid.DeckOneY), (21.4f, 28.6f, Raid.DeckOneY), (8f, 26f, Raid.DeckOneY), (8f, 12f, Raid.DeckOneY), (-3.3f, 10.3f, Raid.DeckOneY), (-3.3f, 25.2f, Raid.DeckTwoY + 0.7f),
        (-3f, 30.3f, Raid.DeckTwoY), (8f, 28f, Raid.DeckTwoY), (8f, 13f, Raid.DeckTwoY), (14f, 14.6f, Raid.DeckTwoY), (24f, 14.6f, Raid.DeckTwoY), (28.6f, 10f, Raid.DeckTwoY), (28.6f, 6f, Raid.DeckTwoY),
        (27.4f, 4f, Raid.DeckTwoY), (24.4f, 3.4f, Raid.DeckTwoY), (20f, 2f, Raid.DeckTwoY), (15f, 4f, Raid.DeckTwoY),
    ];

    /// <summary>
    /// The corners where a torch comes and goes out of sight: who carries it, and that he has gone off along
    /// Z the way given (-1 north, 1 south) past a line. Anybody waiting there watches him do it.
    /// </summary>
    private static readonly (int Corner, string Who, float Way, float Past)[] LetHimGoBy = [(10, "p1.2", -1f, 22f), (15, "p2.1", 1f, 27.5f)];

    /// <summary>Whether anybody on his feet could see somebody crouched at a place: near enough, more or less facing it, nothing between.</summary>
    private static bool Watched(GameSim sim, Vector3 at, float metres)
    {
        int room = sim.Level.FindRoom(at + Vector3.UnitY * 0.5f);
        foreach (GuardState guard in sim.Guards.All)
        {
            FigureState body = sim.Figures.States[guard.Figure];
            Vector3 to = at - body.Position;
            if (body.IsDown || body.Absent || guard.Mind == GuardMind.Reserve || MathF.Abs(to.Y) > 2f || to.Length() > metres)
            {
                continue;
            }

            Vector3 facing = new(-MathF.Sin(body.Yaw), 0f, -MathF.Cos(body.Yaw));
            // One on his rounds may turn at any moment: he is given room whichever way he faces.
            bool mightTurn = guard.Def.Route is { Length: > 0 } && to.Length() < 9f;
            if ((mightTurn || Vector3.Dot(Vector3.Normalize(to), facing) > 0.1f) && sim.Level.HasLineOfSight(sim.State, at + Vector3.UnitY * 0.8f, body.Position + Vector3.UnitY * 1.6f, room))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>One run: null if the worm went in with nobody having so much as reached for a radio, or what went wrong.</summary>
    private static string? Sneak(Level level, uint seed, Action<string>? note = null) =>
        SneakIn(Bays.NewSim(level, Raid.Bay, Difficulty.CovertAgent, seed: seed * 31u + 5u), note);

    /// <summary>The same in a sim of the caller's, left standing at the lever frame.</summary>
    internal static string? SneakIn(GameSim sim, Action<string>? note = null)
    {
        WalkerBot bot = new(sim);
        string? Trouble(int corner)
        {
            if (sim.Caller < 0 && !sim.CallIsOut && !sim.PlayerDead)
            {
                return null;
            }

            string who = sim.Caller >= 0 ? $"{sim.Guards.All[sim.Caller].Id} at {Vector3.Distance(sim.Figures.States[sim.Guards.All[sim.Caller].Figure].Position, sim.Player.Position):0} m (standing at {sim.Figures.States[sim.Guards.All[sim.Caller].Figure].Position:0.0}, turned {sim.Figures.States[sim.Guards.All[sim.Caller].Figure].Yaw * 180f / MathF.PI:0})" : "somebody";
            return $"seen by {who} before corner {corner} at {sim.Player.Position:0.0}, {sim.Seconds:0} s";
        }

        for (int corner = 0; corner < Corners.Length; corner++)
        {
            (float x, float z, float y) = Corners[corner];
            Vector3 goal = new(x, y, z);
            float waited = 0f;

            // Every couple of metres on the way: is anybody looking at it from close by?
            bool Clear()
            {
                Vector3 from = sim.Player.Position;
                for (float share = 0f; share <= 1f; share += 2f / MathF.Max(2f, Vector3.Distance(from, goal)))
                {
                    if (Watched(sim, Vector3.Lerp(from, goal, share), 16f))
                    {
                        return false;
                    }
                }

                return true;
            }

            foreach ((int at, string who, float way, float past) in LetHimGoBy)
            {
                if (at != corner)
                {
                    continue;
                }

                FigureState him = sim.Figures.States[sim.Guards.All.Single(guard => guard.Id == who).Figure];
                float was = him.Position.Z;
                TowerTests.Run(sim, 60f, () =>
                {
                    bool gone = MathF.Abs(him.Position.X - 8f) < 5f && (him.Position.Z - was) * way > 0.001f && (him.Position.Z - past) * way > 0f && (him.Position.Z - past) * way < 1f;
                    was = him.Position.Z;
                    return gone || Trouble(corner) is not null;
                });
            }

            while (!Clear() && waited < 45f && Trouble(corner) is null)
            {
                sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Crouch }, RaidRun.Step);
                waited += RaidRun.Step;
            }

            for (int part = 0; part < 60 && !bot.WalkTo(x, z, CommandButtons.Crouch, seconds: 0.5f); part++)
            {
                if (Trouble(corner) is string bad)
                {
                    return bad;
                }
            }

            if (Trouble(corner) is string seen)
            {
                return seen;
            }

            if (Vector2.Distance(new Vector2(sim.Player.Position.X, sim.Player.Position.Z), new Vector2(x, z)) > 1f)
            {
                return $"stuck before corner {corner} at {sim.Player.Position:0.0}";
            }

            note?.Invoke($"  corner {corner} at {sim.Seconds:0} s, waited {waited:0} s, now {sim.Player.Position:0.0}");
        }

        new TowerTests.Player(sim).UseAt(14.06f, 4f, Raid.WormSeconds + 2f, () => sim.Devices.Status[TowerTests.Device(sim.Level, Raid.Controller)].Opened);
        TowerTests.Run(sim, 0.2f);
        return sim.Mission.StateOf("undetected") == ObjectiveState.Done ? null : Trouble(Corners.Length) ?? $"stuck at {sim.Player.Position:0.0}";
    }

    [Fact]
    public void TheWayToLiftControl_CanBeSneaked_OnCovert_WithNoCallEvenBegun()
    {
        Level level = RaidRun.Build();
        const int runs = 12, atLeast = 8;
        string?[] ends = new string?[runs];
        List<string> first = [];
        Parallel.For(0, runs, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i => ends[i] = Sneak(level, (uint)i + 1u, i == 0 ? first.Add : null));
        first.ForEach(output.WriteLine);
        for (int i = 0; i < runs; i++)
        {
            output.WriteLine($"#{i + 1}: {ends[i] ?? "unseen"}");
        }

        Assert.True(ends.Count(end => end is null) >= atLeast, string.Join("; ", ends.Where(end => end is not null)));
    }
}