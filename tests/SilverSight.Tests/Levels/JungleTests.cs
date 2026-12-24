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
/// JUNGLE (R24): the level is sound and is what was settled with Gavin: three gullies up a river, a
/// camp behind a palisade with a drain and a wicket at its back, a gate only a charge opens, six
/// commandos who come through it, and an end that is staged.
/// </summary>
public sealed class JungleTests(ITestOutputHelper output)
{
    internal const float Step = 1f / 60f;

    internal static Level Build() => Bays.BuildRig(Jungle.Bay, RigTime.Night, -1, []);

    /// <summary>A sim in which nobody senses or walks: for trying the place itself.</summary>
    internal static GameSim Quiet(Level level, string difficulty = "agent", Vector3? at = null, float yaw = 0f)
    {
        GameSim sim = at is Vector3 where
            ? Bays.NewSimAt(level, Jungle.Bay, Difficulty.Find(difficulty), where, yaw)
            : Bays.NewSim(level, Jungle.Bay, Difficulty.Find(difficulty));
        sim.Guards.Frozen = true;
        sim.Devices.Paused = true;
        return sim;
    }

    internal static void Run(GameSim sim, float seconds, Func<bool>? until = null, CommandButtons buttons = CommandButtons.None)
    {
        for (int i = 0; i < seconds * 60f && until?.Invoke() != true; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = buttons }, Step);
        }
    }

    [Fact]
    public void TheLevel_Builds_WithNoTrouble_AndPassesTheChecker()
    {
        LevelDef def = Jungle.Build(out IReadOnlyList<string> problems);
        foreach (string problem in problems)
        {
            output.WriteLine(problem);
        }

        Assert.Empty(problems);
        Level level = Level.Build(def);
        foreach (string problem in level.Problems)
        {
            output.WriteLine(problem);
        }

        Assert.Empty(level.Problems);
        List<CheckProblem> found = LevelCheck.Problems(def);
        foreach (CheckProblem problem in found)
        {
            output.WriteLine($"{problem.Severity}: {problem.Text}");
        }

        Assert.DoesNotContain(found, problem => problem.Severity == CheckSeverity.Error);
        IReadOnlyList<string> locks = [.. SilverSight.Sim.Gear.LockCheck.Problems(level, Jungle.StartPad).Select(problem => problem.ToString() ?? string.Empty)];
        foreach (string problem in locks)
        {
            output.WriteLine(problem);
        }

        Assert.Empty(locks);
        GameSim sim = Bays.NewSim(level, Jungle.Bay, Difficulty.CovertAgent);
        Assert.Empty(sim.Mission.Problems);
        output.WriteLine($"{def.Rooms.Count} rooms, {def.Portals.Count} portals, {def.Props.Count} props, {def.Figures.Count} figures.");
    }

    [Fact]
    public void EverySoldier_WalksHisWholeRound_AndNobodySeesThePlayerOnTheLanding()
    {
        // Live, for four minutes, with the player stood where the mission starts.
        Level level = Build();
        GameSim sim = Bays.NewSim(level, Jungle.Bay, Difficulty.SecretAgent);
        IReadOnlyList<GuardState> guards = sim.Guards.All;
        Dictionary<(int Guard, int Post), float> nearest = [];
        for (int step = 0; step < 240 * 60; step++)
        {
            sim.Step(PlayerCommand.Idle, Step);
            for (int g = 0; g < guards.Count && step % 6 == 0; g++)
            {
                string[] route = guards[g].Def.Route ?? [];
                for (int post = 0; post < route.Length; post++)
                {
                    Vector3 at = level.FindPad(route[post])!.Position;
                    float distance = Vector3.Distance(at, sim.Figures.States[guards[g].Figure].Position);
                    nearest[(g, post)] = MathF.Min(distance, nearest.GetValueOrDefault((g, post), float.MaxValue));
                }
            }
        }

        foreach (((int guard, int post), float distance) in nearest)
        {
            Assert.True(distance < 1.6f, $"'{guards[guard].Id}' never came within {distance:0.0} m of his post '{guards[guard].Def.Route![post]}'.");
        }

        Assert.False(sim.Mission.Stats.Seen);
        Assert.False(sim.Guards.AlarmOn);
        Assert.Equal(100f, sim.Vitals.Health);
    }

    [Fact]
    public void TheMist_ShortensSight_TheChiefHasTheRadio_AndTheLevelHasItsOwnTheme()
    {
        Level level = Build();
        GameSim sim = Bays.NewSim(level, Jungle.Bay, Difficulty.SecretAgent);
        Assert.Equal(Jungle.MistSightMetres, sim.Guards.Tuning.SightMetres);
        Assert.Equal(SilverSight.Game.Audio.Voices.ChiefRadio, level.Def.Mission!.RadioVoice);
        Assert.Equal((SilverSight.Game.Audio.Music.JungleCalm, SilverSight.Game.Audio.Music.JungleTense), SilverSight.Game.Audio.Music.ThemeOf(Jungle.Bay));

        // Every line the radio says here, and the last one, has a clip in her voice.
        IReadOnlyList<SilverSight.Game.Audio.VoiceLine> clips = SilverSight.Game.Audio.Voices.AllLines();
        foreach (string line in level.Def.Mission.Objectives.Select(objective => objective.Radio).Append(level.Def.Mission.Finale!.Line).OfType<string>())
        {
            Assert.Contains(clips, clip => clip.Voice == SilverSight.Game.Audio.Voices.ChiefRadio && clip.Text == line);
        }

        // Six commandos, three scientists, four charges, and what the story's page is found by.
        Assert.Equal(6, level.Def.Figures.Count(figure => figure.Role == FigureRole.Ally));
        Assert.Equal(3, level.Def.Figures.Count(figure => figure.Role == FigureRole.Hostage));
        Assert.Equal(Jungle.ChargesIssued, sim.Devices.Charges);
        Assert.Contains(level.Def.Items, item => item.Id == SilverSight.Sim.Story.StoryBook.EvidenceItem(8) && item.Kind == ItemKind.Quest);
        Assert.DoesNotContain(BadgeKind.NeverSeen, Badges.OnOffer(level.Def));
    }

    [Fact]
    public void TheGenerator_PowersTheTowerLights_AndABlastOrTheBreakerPutsThemOut()
    {
        Level level = Build();
        int[] lights = [.. Jungle.TowerLights.Select(id => Enumerable.Range(0, level.MovingLights.Count).First(i => level.MovingLights[i].Def.Id == id))];
        GameSim sim = Quiet(level, at: new Vector3(131f, Jungle.CampY, 50f));
        Run(sim, 0.5f);
        Assert.All(lights, light => Assert.False(sim.State.MovingLightOff[light]));
        sim.Explode(new Vector3(119f, Jungle.CampY + 0.9f, 46.6f), 4f, 200f);
        Run(sim, 0.5f);
        Assert.All(lights, light => Assert.True(sim.State.MovingLightOff[light]));
    }

    [Fact]
    public void APartyComesDownTheRiver_WhenThePlayerIsWellUpTheLowerGully_AndClosesOnThem()
    {
        // Live. Nobody of the party is anywhere until the player is in the lower gully.
        Level level = Build();
        int[] party = [.. Enumerable.Range(0, level.Figures.Count).Where(i => level.Figures[i].Def.Guard?.Wave == Jungle.PartyRiver)];
        Assert.Equal(3, party.Length);
        GameSim sim = Bays.NewSim(level, Jungle.Bay, Difficulty.Agent);
        Run(sim, 2f);
        Assert.Equal(0, sim.PartiesOut);
        Assert.All(party, figure => Assert.True(sim.Figures.States[figure].Absent));

        // Between the first two spurs, in the south channel: the second spur is between you and where they come from.
        GameSim there = Bays.NewSimAt(level, Jungle.Bay, Difficulty.Agent, new Vector3(66f, 0f, 75f), -MathF.PI / 2f);
        Run(there, 0.1f);
        Assert.Equal(1, there.PartiesOut);
        Assert.Contains("A PATROL IS COMING DOWN THE RIVER", there.Messages);
        Assert.All(party, figure => Assert.False(there.Figures.States[figure].Absent));
        float before = party.Min(figure => Vector3.Distance(there.Figures.States[figure].Position, there.Player.Position));
        Assert.True(before > 15f, $"They appear {before:0} m off, which is on top of you.");
        Run(there, 12f, () => there.PlayerDead);
        float after = party.Min(figure => Vector3.Distance(there.Figures.States[figure].Position, there.Player.Position));
        Assert.True(after < before - 6f, $"They have not come on: {before:0} m, then {after:0} m.");
    }

    [Fact]
    public void AScientistFreedBeforeTheGateIsDown_WaitsInTheCage_AndGoesWhenItIs()
    {
        Level level = Build();
        GameSim sim = Bays.NewSimAt(level, Jungle.Bay, Difficulty.SecretAgent, new Vector3(150.6f, Jungle.CampY, 49.4f), 0f);
        JunglePlayTests.SendSoldiersAway(sim);
        JunglePlayTests.Player player = new(sim);
        int figure = JunglePlayTests.Figure(level, Jungle.Scientists[0]);
        Person scientist = sim.People.PersonOf(figure)!;
        Vector3 held = sim.Figures.States[figure].Position;
        player.UseAt(150f, 50f, 5f, () => scientist.State != PersonState.Held);
        Assert.Contains("HOSTAGE FREED: THEY WILL WAIT UNTIL THE WAY OUT IS OPEN", sim.Messages);
        player.Wait(8f);
        Assert.True(Vector3.Distance(held, sim.Figures.States[figure].Position) < 1.5f, "A freed scientist set off for a gate that is still shut.");
        Assert.Equal(0, sim.People.HostagesSafe);

        // The gate goes, a long way from them, and they are off.
        sim.Explode(new Vector3(Jungle.CampWest + Jungle.Stake + 0.1f, Jungle.CampY + 1.2f, 31f), 6f, 220f);
        player.Wait(1f);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("gate"));
        Assert.True(sim.Figures.States[figure].IsAlive);
        player.Wait(120f, () => sim.People.HostagesSafe == 1);
        Assert.True(sim.People.HostagesSafe == 1, $"Not safe two minutes on: {scientist.State} at {sim.Figures.States[figure].Position}, alive {sim.Figures.States[figure].IsAlive}.");
    }

    /// <summary>Whether one room can be walked to from another by the level's openings, with some rooms shut off.</summary>
    private static bool Reaches(Level level, int from, int to, Func<Room, bool> shut)
    {
        HashSet<int> seen = [from];
        Queue<int> next = new([from]);
        while (next.Count > 0)
        {
            int room = next.Dequeue();
            if (room == to)
            {
                return true;
            }

            foreach (int index in level.Rooms[room].Portals)
            {
                Portal portal = level.Portals[index];
                int other = portal.Other(room);
                // An opening whose sill is far above the floor is looked through and not climbed: a tower's top.
                bool climbed = portal.Sill - level.Rooms[room].FloorAt((portal.A + portal.B) * 0.5f) > 1.2f;
                if (!portal.Def.Fence && !climbed && other >= 0 && !shut(level.Rooms[other]) && seen.Add(other))
                {
                    next.Enqueue(other);
                }
            }
        }

        return false;
    }

    [Fact]
    public void ThereIsOneRoad_NothingGetsRoundTheFalls_TheNorthWall_OrTheGate_AndTheCampIsTakenInTwoHalves()
    {
        // Gavin, 24 Dec 2026: "its a bit weird being able to get to the other side of the door pre letting in
        // the commandos"; "the levels tend to feel a bit too broad/open so you can bypass a lot of them".
        // Each of these is a cut in the one way through: shut it, and what lies beyond cannot be reached.
        Level level = Build();
        int Place(float x, float y, float z) => level.FindRoom(new Vector3(x, y + 0.5f, z));
        int start = Place(Jungle.Start.X, 0f, Jungle.Start.Y), hill = Place(167f, Jungle.CampY, 50f), outside = Place(105f, Jungle.CampY, 31f);
        int west = Place(120f, Jungle.CampY, 24f), east = Place(150f, Jungle.CampY, 22f);
        Assert.All(new[] { start, hill, outside, west, east }, room => Assert.True(room >= 0));

        static bool In(Room room, float x0, float z0, float x1, float z1) =>
            MathF.Min(room.BoundsMax.X, x1) - MathF.Max(room.BoundsMin.X, x0) > 0.05f && MathF.Min(room.BoundsMax.Y, z1) - MathF.Max(room.BoundsMin.Y, z0) > 0.05f;
        (string Name, int To, Func<Room, bool> Is)[] cuts =
        [
            ("the falls", hill, room => In(room, 96f, Jungle.GullyNorth, 101f, Jungle.GullySouth)),
            ("the hill and the camp's east side", outside, room => In(room, Jungle.CampEast + 1f, 36f, Jungle.LandX, 44f)),
            ("the north wall's road", outside, room => In(room, 125f, 0f, 130f, Jungle.CampNorth)),
            ("the gateway", west, room => In(room, Jungle.CampWest + 0.01f, Jungle.GateNorth, Jungle.CampWest + Jungle.Stake - 0.01f, Jungle.GateSouth)),
            ("the gap in the inner wall", east, room => In(room, Jungle.InnerWall + 0.01f, Jungle.InnerGapNorth, Jungle.InnerWall + Jungle.Stake - 0.01f, Jungle.InnerGapSouth)),
        ];
        foreach ((string name, int to, Func<Room, bool> isCut) in cuts)
        {
            Assert.True(Reaches(level, start, to, _ => false), $"There is no way to what lies beyond {name} at all.");
            Assert.Contains(level.Rooms, room => isCut(room));
            Assert.False(isCut(level.Rooms[start]) || isCut(level.Rooms[to]), $"The cut at {name} takes in an end of the road.");
            Assert.False(Reaches(level, start, to, isCut), $"There is a way round {name}.");
        }

        // The old ways in are gone: no gap up to the track, no drain, no wicket.
        Assert.Equal(-1, level.FindRoom(new Vector3(48f, 0.5f, 59f)));
        Assert.Equal(-1, level.FindRoom(new Vector3(131f, Jungle.CampY + 0.5f, 58f)));
        Assert.Equal(-1, level.FindRoom(new Vector3(Jungle.CampEast + 0.2f, Jungle.CampY + 0.5f, 31f)));
        Assert.Equal(-1, level.FindRoom(new Vector3(60f, 0.5f, 31f)));
    }

    /// <summary>A sim with only the men in the towers live.</summary>
    private static GameSim MarksmenOnly(Level level, Vector3 at)
    {
        GameSim sim = Bays.NewSimAt(level, Jungle.Bay, Difficulty.Agent, at, 0f);
        sim.Devices.Paused = true;
        foreach (GuardState guard in sim.Guards.All)
        {
            if (guard.Def.Nest is null)
            {
                sim.Figures.States[guard.Figure].Absent = true;
            }
        }

        return sim;
    }

    [Fact]
    public void TheTowersMarksmen_StandInTheirCabs_FireAtWhoeverStandsInTheOpenBeforeTheGate_AndCannotSeeUnderTheWall()
    {
        // Gavin: "possibly even some snipers ... to change it up". In the open, twelve metres from the south tower.
        Level level = Build();
        int south = JunglePlayTests.Figure(level, Jungle.Marksmen[1]);
        GameSim open = MarksmenOnly(level, new Vector3(104.5f, Jungle.CampY, 33f));
        bool aimed = false;
        for (int i = 0; i < 5 * 60 && open.Vitals.Health >= 100f; i++)
        {
            open.Step(PlayerCommand.Idle, Step);
            aimed |= open.NestSights.Any(sight => sight.Figure == south);
        }

        Assert.Equal(Jungle.CampY + Jungle.WallTop, open.Figures.States[south].Position.Y, 0.05f);
        Assert.True(aimed, "The south tower's man never took aim at someone stood before the gate.");
        Assert.True(open.Vitals.Health < 100f, "He aimed and never fired.");
        Assert.Contains("SNIPER", open.Messages);

        // Close under the palisade he has no line: the wall he stands behind is in his way.
        GameSim under = MarksmenOnly(level, new Vector3(111.2f, Jungle.CampY, 36f));
        int seen = 0;
        for (int i = 0; i < 5 * 60; i++)
        {
            under.Step(PlayerCommand.Idle, Step);
            seen += under.NestSights.Count;
        }

        Assert.Equal(0, seen);
        Assert.Equal(100f, under.Vitals.Health);
    }

    [Fact]
    public void TheFallsAndTheRapids_KickUpMist_TheSameForTheSameClock_AndNeverFarFromTheWater()
    {
        // Gavin, 25 Dec 2026: "the river rapids would ideally look mistier, like water kicking up vs a
        // texture for the breakers".
        LevelDef def = Jungle.Build();
        Assert.True(def.Mists.Count >= 10, $"Only {def.Mists.Count} places of mist.");
        Assert.Contains(def.Mists, mist => Vector3.Distance(mist.Position, new Vector3(Jungle.FallsWest, 0f, 70f)) < 2f);
        Assert.Equal(Jungle.Spurs.Count, def.Mists.Count(mist => Jungle.Spurs.Any(spur => MathF.Abs(mist.Position.X - (spur.X0 - 0.8f)) < 0.01f)));
        foreach (MistDef mist in def.Mists)
        {
            HashSet<int> ages = [];
            for (int i = 0; i < mist.Puffs; i++)
            {
                for (double seconds = 0.0; seconds < 20.0; seconds += 0.37)
                {
                    float gone = mist.PuffAt(i, seconds, out Vector3 at, out float size);
                    Assert.Equal(gone, mist.PuffAt(i, seconds, out Vector3 again, out float sizeAgain));
                    Assert.Equal(at, again);
                    Assert.Equal(size, sizeAgain);
                    Assert.InRange(gone, 0f, 1f);
                    Assert.InRange(size, mist.Wide * 0.3f, mist.Wide * 1.2f);
                    Assert.InRange(at.Y - mist.Position.Y, 0f, mist.Rise + mist.Wide * 0.3f);
                    Assert.True(Vector2.Distance(new Vector2(at.X, at.Z), new Vector2(mist.Position.X, mist.Position.Z)) <= mist.Wide * 0.5f + mist.Drift.Length() + 0.01f);
                }

                ages.Add((int)(mist.PuffAt(i, 3.0, out _, out _) * 100f));
            }

            Assert.True(ages.Count == mist.Puffs, "Two puffs of one place are the same age: they would rise as one.");
        }
    }

    [Fact]
    public void ItIsSunset_AndAPartyComesRoundTheNorthWall_WhenThePlayerIsHalfWayAlongIt()
    {
        // Gavin, 25 Dec 2026: "maybe jungle is at sunset instead of daytime, helps obscure details a bit".
        Level level = Build();
        Assert.Contains("Last light", level.Def.Mission!.When);
        Assert.True(level.Def.Sky.Horizon.X > level.Def.Sky.Zenith.X * 4f && level.Def.Sky.Zenith.Z > level.Def.Sky.Zenith.X * 2f, "The sky is not a sunset's.");
        Assert.Equal(Jungle.Sunset, level.Rooms[level.FindRoom(new Vector3(8f, 0.5f, 72f))].Def.Ambient);

        int[] party = [.. Enumerable.Range(0, level.Figures.Count).Where(i => level.Figures[i].Def.Guard?.Wave == Jungle.PartyTrack)];
        Assert.Equal(3, party.Length);
        GameSim sim = Bays.NewSimAt(level, Jungle.Bay, Difficulty.Agent, new Vector3(140f, Jungle.CampY, 4.3f), MathF.PI / 2f);
        Run(sim, 9f, () => sim.Messages.Contains("A PATROL IS COMING ROUND THE WALL"));
        Assert.Contains("A PATROL IS COMING ROUND THE WALL", sim.Messages);
        Assert.All(party, figure => Assert.False(sim.Figures.States[figure].Absent));
    }

    [Fact]
    public void TheDetonator_IsCarried_SaysSoWithNothingSet_AndNeverRunsOut()
    {
        Level level = Build();
        GameSim sim = Quiet(level);
        JunglePlayTests.Player player = new(sim);
        player.Detonate();
        Assert.Contains("NO CHARGE IS SET", sim.Messages);
        Assert.Equal(0, sim.Explosions);
        Assert.Equal(0, sim.Devices.ChargesWaiting);
        sim.Messages.Clear();
        player.Wait(1.2f);
        player.Press(CommandButtons.Fire);
        Assert.Contains("NO CHARGE IS SET", sim.Messages);
    }
}