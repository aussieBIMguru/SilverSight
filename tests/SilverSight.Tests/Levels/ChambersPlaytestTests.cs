using System.Numerics;
using SilverSight.Game;
using SilverSight.Game.Hud;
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

/// <summary>What Gavin asked for after playing CHAMBERS (R44, 28 Dec 2026).</summary>
public sealed class ChambersPlaytestTests(ITestOutputHelper output)
{
    private readonly record struct Said(double At, string Line, bool Radio)
    {
        public double Until => At + GameSim.AirSeconds(Line.Length);
    }

    /// <summary>Runs the sim and writes down everything of the story that is said, and when.</summary>
    private List<Said> Listen(GameSim sim, float seconds)
    {
        List<Said> said = [];
        for (int i = 0; i < seconds * 60f; i++)
        {
            sim.Messages.Clear();
            sim.Guards.Spoken.Clear();
            sim.Vitals.Heal(100f);
            sim.Step(PlayerCommand.Idle, ChambersRun.Step);
            said.AddRange(sim.Guards.Spoken.Where(line => line.Story).Select(line => new Said(sim.Seconds, line.Text, false)));
            said.AddRange(sim.Messages.Where(line => line.StartsWith(Mission.RadioPrefix, StringComparison.Ordinal)).Select(line => new Said(sim.Seconds, line[Mission.RadioPrefix.Length..], true)));
        }

        foreach (Said line in said)
        {
            output.WriteLine($"{line.At,6:0.0}  {(line.Radio ? "radio" : "Dray ")}  {line.Line}");
        }

        return said;
    }

    [Fact]
    public void TheRadio_HearsHimOut()
    {
        GameSim sim = Bays.NewSimAt(ChambersRun.Build(), Chambers.Bay, Difficulty.Find("agent"), new Vector3(-13f, Chambers.BaseY, 14f), MathF.PI);
        ChambersRun.Clear(sim, id => id == Chambers.Leader || Chambers.StageMen.Contains(id) || Chambers.Snipers.Contains(id) || Chambers.RowMen.Contains(id));
        string first = Chambers.Build().Mission!.Tannoy!.Sets[0].Lines[0];
        for (int i = 0; i < 40 * 60 && sim.TannoyLast != first; i++)
        {
            sim.Step(PlayerCommand.Idle, ChambersRun.Step);
        }

        // An objective done while he is talking, with a line of its own from the radio.
        Assert.Equal(first, sim.TannoyLast);
        double began = sim.Seconds;
        sim.WorkForPicture(Chambers.Panel);
        List<Said> said = Listen(sim, 20f);
        Said radio = said.First(line => line.Radio);
        Assert.StartsWith("YOU'RE IN", radio.Line, StringComparison.Ordinal);
        Assert.True(radio.At >= began + GameSim.AirSeconds(first.Length) - 0.1, $"he began at {began:0.0}, and the radio at {radio.At:0.0}");
    }

    [Fact]
    public void WithTheWingsClear_TheRadioIsBrokenInOn_AndChangesItsChannel()
    {
        GameSim sim = Bays.NewSimAt(ChambersRun.Build(), Chambers.Bay, Difficulty.Find("agent"), new Vector3(-13f, Chambers.BaseY, 14f), 0f);
        ChambersRun.Clear(sim, id => id == Chambers.Leader || Chambers.StageMen.Contains(id) || Chambers.Snipers.Contains(id) || Chambers.RowMen.Contains(id));
        sim.WorkForPicture(Chambers.Breaker);
        Listen(sim, 30f);
        ChambersRun.Drop(sim, [.. Chambers.Snipers]);
        List<Said> all = Listen(sim, 60f), radio = [.. all.Where(line => line.Radio)];
        int ours = radio.FindIndex(line => line.Line.StartsWith("THE GALLERIES ARE OURS", StringComparison.Ordinal));
        Assert.True(ours >= 0 && radio.Count >= ours + 4);

        // He cuts the first short, and nobody cuts him.
        Assert.StartsWith("'YOU AND I'", radio[ours + 1].Line, StringComparison.Ordinal);
        Assert.InRange(radio[ours + 1].At, radio[ours].At + 3.0, radio[ours].Until - 0.5);
        Assert.StartsWith("ENOUGH FOOLING", radio[ours + 2].Line, StringComparison.Ordinal);
        Assert.True(radio[ours + 2].At >= radio[ours + 1].Until - 0.1);
        Assert.StartsWith("OFF THIS CHANNEL", radio[ours + 3].Line, StringComparison.Ordinal);
        Assert.True(radio[ours + 3].At >= radio[ours + 2].Until - 0.1);

        // Nor does the man on the loudspeakers talk across it, though he has more to say after.
        Assert.DoesNotContain(all, line => !line.Radio && line.At > radio[ours].At && line.At < radio[ours + 3].Until - 0.1);
        Assert.Contains(all, line => !line.Radio && line.At >= radio[ours + 3].Until - 0.1);

        MissionDef mission = Chambers.Build().Mission!;
        Assert.StartsWith("VOICE: ", HudDirector.Captioned(mission, Mission.RadioPrefix + radio[ours + 1].Line), StringComparison.Ordinal);
        Assert.StartsWith("RADIO: ", HudDirector.Captioned(mission, Mission.RadioPrefix + radio[ours].Line), StringComparison.Ordinal);
    }

    [Fact]
    public void OnceItIsLost_HeHasNothingMoreToSay()
    {
        GameSim sim = ChambersRun.InTheHall("agent", z: 10.4f);
        for (int i = 0; i < 20 * 60 && sim.Standoff != StandoffStage.Lost; i++)
        {
            sim.Step(PlayerCommand.Idle, ChambersRun.Step);
        }

        Assert.Equal(StandoffStage.Lost, sim.Standoff);
        sim.WorkForPicture(Chambers.Breaker);
        int before = sim.TannoyLines;
        Listen(sim, 6f);
        Assert.Equal(before, sim.TannoyLines);
    }

    [Theory]
    [InlineData("agent")]
    [InlineData("secret")]
    [InlineData("covert")]
    public void NobodyIsInSight_WhereThePlayerBegins(string clearance)
    {
        GameSim sim = ChambersRun.NewSim(clearance);
        for (int i = 0; i < 60 * 60; i++)
        {
            sim.Step(PlayerCommand.Idle, ChambersRun.Step);
            if (i % 15 != 0)
            {
                continue;
            }

            foreach (GuardState guard in sim.Guards.All)
            {
                FigureState body = sim.Figures.States[guard.Figure];
                bool near = !body.Absent && Vector3.Distance(body.Position, sim.Player.Position) < 40f;
                Assert.False(near && sim.Level.HasLineOfSight(sim.State, sim.Player.Eye, body.Position + new Vector3(0f, 1.5f, 0f)), $"{guard.Id} at {i / 60f:0.0} s");
            }
        }
    }
}
