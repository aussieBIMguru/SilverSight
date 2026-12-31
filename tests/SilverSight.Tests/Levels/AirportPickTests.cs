using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;

namespace SilverSight.Tests.Levels;

/// <summary>Who and what is wanted in AIRPORT, which Gavin asked to be different each time he plays it (29 Dec 2026).</summary>
public sealed class AirportPickTests
{
    private const float Step = 1f / 60f;
    private const uint Seeds = 80;

    private static readonly HuntDef Hunt = AirportWholeRun.Built.Def.Mission!.Hunt!;

    private static GameSim Begun(uint seed, string clearance = "secret")
    {
        GameSim sim = Bays.NewSim(AirportWholeRun.Built, Airport.Bay, Difficulty.Find(clearance), seed);
        sim.Guards.Frozen = true;
        sim.Step(PlayerCommand.Idle, Step);
        return sim;
    }

    private static string Picks(GameSim sim) => string.Join(",", new[] { sim.WantedFigure(0), sim.WantedFigure(1), sim.WantedBag(Airport.Bags[0]), sim.WantedBag(Airport.Bags[1]), sim.WantedBag(Airport.Bags[2]) });

    [Fact]
    public void EverybodyAndEveryBagItCouldBe_IsPickedByOneSeedOrAnother_AndTheSameByTheSame()
    {
        HashSet<int>[] seen = [[], [], [], [], []];
        HashSet<string> whole = [];
        for (uint seed = 1; seed <= Seeds; seed++)
        {
            GameSim sim = Begun(seed);
            Assert.Equal(Picks(sim), Picks(Begun(seed)));
            whole.Add(Picks(sim));
            seen[0].Add(sim.WantedFigure(0));
            seen[1].Add(sim.WantedFigure(1));
            for (int bag = 0; bag < 3; bag++)
            {
                seen[2 + bag].Add(sim.WantedBag(Airport.Bags[bag]));
            }

            Assert.NotEqual(sim.Figures.States[sim.WantedFigure(0)].Room, sim.Figures.States[sim.WantedFigure(1)].Room);
        }

        Assert.Equal([Hunt.Wanted[0].Among.Length, Hunt.Wanted[1].Among.Length, .. Hunt.Bags.Select(bag => bag.Among.Length)], seen.Select(each => each.Count));
        Assert.True(whole.Count > Seeds * 9 / 10, $"only {whole.Count} different mornings in {Seeds}");
    }

    /// <summary>The game itself starts it with a new seed each time: always the same one, and nothing above would ever be seen.</summary>
    [Fact]
    public void TheGameStartsItAfreshEachTime_AndNoOtherLevel()
    {
        HashSet<uint> seeds = [.. Enumerable.Range(0, 20).Select(_ => Bays.SeedFor(AirportWholeRun.Built, repeatable: false))];
        Assert.True(seeds.Count > 15);
        Assert.Equal(1u, Bays.SeedFor(AirportWholeRun.Built, repeatable: true));
        Assert.Equal(1u, Bays.SeedFor(Bays.BuildRig("train", RigTime.Day, -1, []), repeatable: false));
    }

    /// <summary>"Sir" is said to the first and "madam" to the second, whoever they are.</summary>
    [Fact]
    public void TheyAreWhatTheyAreCalled_AndDoNotAllLookAlike()
    {
        Outfit[] Of(int which) => [.. Hunt.Wanted[which].Candidates.Select(id => Outfit.Find(AirportWholeRun.Built.Def.Figures.Single(figure => figure.Id == id).Outfit))];
        Assert.DoesNotContain(Of(0), outfit => outfit.Build == BodyBuild.Woman);
        Assert.All(Of(1), outfit => Assert.Equal(BodyBuild.Woman, outfit.Build));
        Assert.DoesNotContain(Of(2), outfit => outfit.Build == BodyBuild.Woman);
        Assert.True(Of(0).Distinct().Count() >= 3);
        Assert.True(Of(1).Distinct().Count() >= 2);
        Assert.Equal(4, Of(2).Distinct().Count());
    }

    /// <summary>There is somewhere to stand in front of every one of them, and beside every bag.</summary>
    [Fact]
    public void AnyOfThemCanBeWalkedUpTo()
    {
        GameSim sim = Begun(1u);
        Vector3 past = new(52.4f, 0f, 26f), below = new(150f, Airport.FieldY, 48f);
        List<string> cut = [];
        foreach (string id in Hunt.Wanted.SelectMany(wanted => wanted.Candidates))
        {
            if (AirportFinder.StandBefore(sim, LairRun.Figure(sim.Level, id), past, sim.Level.RoomIndex(Airport.HallWest)) is null)
            {
                cut.Add(id);
            }
        }

        foreach (string id in Hunt.Bags.SelectMany(bag => bag.Candidates))
        {
            int prop = Enumerable.Range(0, sim.Level.Props.Count).Single(i => sim.Level.Props[i].Def.Id == id);
            if (AirportFinder.StandByBag(sim, prop, below, sim.Level.RoomIndex(Airport.BagsWest)) is null)
            {
                cut.Add(id);
            }
        }

        Assert.True(cut.Count == 0, "nowhere to stand by: " + string.Join(", ", cut));
    }

    /// <summary>Whoever is picked, all three can be found and scanned by somebody walking, and the last of them runs.</summary>
    [Fact]
    public void WhoeverItIs_TheyAreFoundAndArrested()
    {
        const int runs = 24;
        string[] ends = new string[runs];
        HashSet<string> met = [];
        Parallel.For(0, runs, new ParallelOptions { MaxDegreeOfParallelism = 4 }, n =>
        {
            AirportWholeRun run = new("covert", "near-perfect", (uint)n + 1u, frozen: true);
            bool done = run.Arrests();
            string[] who = [.. Enumerable.Range(0, 3).Select(run.Sim.WantedFigure).Where(figure => figure >= 0).Select(figure => run.Sim.Level.Figures[figure].Def.Id)];
            lock (met)
            {
                met.UnionWith(who);
            }

            ends[n] = done && run.Sim.WrongFaces == 0 ? string.Empty : $"{string.Join(", ", who)}: at {run.Sim.Player.Position:0.0}, prompt '{run.Sim.ScanPrompt.Text}', wrong {run.Sim.WrongFaces}, tagged {run.Sim.WantedKnown}";
        });
        Assert.True(ends.All(end => end.Length == 0), string.Join("\n", ends.Where(end => end.Length > 0)));
        Assert.True(met.Count >= 14, $"only met {string.Join(", ", met)}");
    }

    /// <summary>The mark is on the three and no others; every other bag that might have been one has an airline's plain tag.</summary>
    [Fact]
    public void OnlyTheThreeHaveTheMark()
    {
        for (uint seed = 1; seed <= 12; seed++)
        {
            GameSim sim = Begun(seed);
            bool Shown(string id) => !sim.State.PropGone[Enumerable.Range(0, sim.Level.Props.Count).Single(i => sim.Level.Props[i].Def.Id == id)];
            foreach (WantedBagDef bag in Hunt.Bags)
            {
                string theirs = sim.Level.Props[sim.WantedBag(bag.Id)].Def.Id;
                foreach (string id in bag.Candidates)
                {
                    foreach (string part in (string[])[".top", ".sides"])
                    {
                        Assert.Equal(id == theirs, Shown(id + WantedBagDef.Mark + part));
                        Assert.Equal(id != theirs, Shown(id + WantedBagDef.Plain + part));
                    }
                }
            }
        }
    }

    /// <summary>Nobody who might be the third is in the level until the first two are known; then one is, and never where the player is looking.</summary>
    [Theory]
    [InlineData(1u)]
    [InlineData(2u)]
    [InlineData(3u)]
    [InlineData(4u)]
    [InlineData(5u)]
    [InlineData(6u)]
    public void TheThirdComesOnlyWhenTheFirstTwoAreKnown_AndOutOfSight(uint seed)
    {
        AirportWholeRun run = new("agent", "near-perfect", seed, frozen: true);
        GameSim sim = run.Sim;
        int[] late = [.. Hunt.Wanted[2].Candidates.Select(id => LairRun.Figure(sim.Level, id))];
        int cameAt = -1;
        bool early = false, seen = false;
        run.EachStep = () =>
        {
            int here = late.Count(figure => !sim.Figures.States[figure].Absent);
            early |= here > 0 && !(sim.IsTagged(Airport.Couriers[0]) && sim.IsTagged(Airport.Couriers[1]));
            if (here > 0 && cameAt < 0)
            {
                cameAt = sim.WantedFigure(2);
                Vector3 chest = sim.Figures.States[cameAt].Position + Vector3.UnitY * 1.3f, to = Vector3.Normalize(chest - sim.Player.Eye);
                seen = Vector3.Dot(to, new Vector3(-MathF.Sin(sim.Player.Yaw), 0f, -MathF.Cos(sim.Player.Yaw))) > 0.5f && sim.Level.HasLineOfSight(sim.State, sim.Player.Eye, chest, sim.Player.Room);
            }
        };
        Assert.True(run.Arrests());
        Assert.False(early);
        Assert.False(seen);
        Assert.Contains(cameAt, late);
        Assert.Equal(sim.Runner, cameAt);
        Assert.Single(late, figure => !sim.Figures.States[figure].Absent);
        Assert.Contains(run.Shown, line => line.Contains("THE THIRD, LATE AS EVER", StringComparison.Ordinal));
    }

    /// <summary>Somebody else's bag costs nothing, and does not count.</summary>
    [Fact]
    public void AWrongBagIsOnlyAWrongBag()
    {
        AirportWholeRun run = new("covert", "near-perfect", 1u, frozen: true);
        Assert.True(run.Arrests());
        GameSim sim = run.Sim;
        for (int i = 0; i < 60 * 8; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        sim.Step(PlayerCommand.Idle with { SelectWeapon = sim.Weapons.SlotOf("scanner") + 1 }, Step);
        int theirs = sim.WantedBag(Airport.Bags[2]);
        int other = Enumerable.Range(0, sim.Level.Props.Count).First(i => i != theirs && Hunt.Bags[2].Among.Contains(sim.Level.Props[i].Def.Id));
        PropDef bag = sim.Level.Props[other].Def;
        sim.Player.Place(sim.Level, AirportFinder.StandByBag(sim, other, new Vector3(150f, Airport.FieldY, 48f), sim.Level.RoomIndex(Airport.BagsWest))!.Value, 0f);
        for (int i = 0; i < 400; i++)
        {
            Vector3 to = Vector3.Normalize(((bag.Min + bag.Max) / 2f) with { Y = bag.Max.Y } - sim.ViewEye);
            sim.Player.TurnTowards(MathF.Atan2(-to.X, -to.Z), MathF.Asin(to.Y), 10f);
            sim.Step(i > 130 ? PlayerCommand.Idle with { Buttons = CommandButtons.Fire } : PlayerCommand.Idle, Step);
        }

        Assert.Contains("NOT ONE OF THEIRS", sim.Messages);
        Assert.False(sim.IsTagged(Airport.Bags[2]));
        Assert.Equal(0, sim.WrongFaces);
    }

    /// <summary>Gavin asked for a word from Quill about the case, and about not opening it among the public.</summary>
    [Fact]
    public void QuillSaysWhatTheCaseIsFor_AndWhenNotTo()
    {
        AirportWholeRun run = new("agent", "near-perfect", 2u, frozen: true) { LooksRoundSeconds = 40f };
        Assert.True(run.Arrests());
        List<string> said = run.Shown;
        int scanner = said.FindIndex(line => line.Contains("THE SCANNER HEARS METAL", StringComparison.Ordinal)), quip = said.FindIndex(line => line.Contains("CIVILIAN MODE", StringComparison.Ordinal));
        Assert.True(scanner >= 0 && quip > scanner, string.Join("\n", said));
    }
}
