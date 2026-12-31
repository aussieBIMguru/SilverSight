using System.Numerics;
using SilverSight.Engine.Audio;
using SilverSight.Game;
using SilverSight.Game.Audio;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using Plane = SilverSight.Sim.Levels.Plane;

namespace SilverSight.Tests.Missions;

/// <summary>What PLANE (R52) needed changed that other missions share: who counts as having seen you, two doorways between the same rooms, and what is heard.</summary>
public sealed class PlaneRulesTests
{
    private const float Step = 1f / 60f;

    private static readonly Level Built = Bays.BuildRig(Plane.Bay, RigTime.Day, -1, []);

    private static GameSim NewSim(string clearance = "secret") => Bays.NewSim(Built, Plane.Bay, Difficulty.Find(clearance), seed: 3u);

    /// <summary>The man at the head of the stair sees whoever comes up it a step before they are out of the hold. That is not being seen in the hold.</summary>
    [Theory]
    [InlineData("landing.1", ObjectiveState.Open)]
    [InlineData("fore.2", ObjectiveState.Failed)]
    public void OnlyTheMenInTheHold_CountAsHavingSeenYouInIt(string who, ObjectiveState after)
    {
        GameSim sim = NewSim();
        int figure = Enumerable.Range(0, Built.Figures.Count).Single(i => Built.Figures[i].Def.Id == who);
        GuardState guard = sim.Guards.All.Single(one => one.Figure == figure);
        Vector3 him = sim.Figures.States[figure].Position;
        float yaw = sim.Figures.States[figure].Yaw;
        for (int i = 0; i < 1200 && !guard.HasSpotted; i++)
        {
            // In front of his face, and never out from under his feet.
            sim.Vitals.Heal(100f);
            yaw = sim.Figures.States[figure].Yaw;
            him = sim.Figures.States[figure].Position;
            Vector3 ahead = new(-MathF.Sin(yaw) * 2f, 0f, -MathF.Cos(yaw) * 2f);
            sim.Player.Place(sim.Level, him + ahead, yaw + MathF.PI);
            ObjectiveState up = sim.Mission.StateOf("up");
            Assert.NotEqual(ObjectiveState.Done, up);
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.True(guard.HasSpotted, $"{who} never saw somebody two metres in front of him.");
        sim.Step(PlayerCommand.Idle, Step);
        Assert.Equal(after, sim.Mission.StateOf("unseen"));
    }

    /// <summary>A second doorway between the same two rooms used to be dropped without a word: two aisles, and one way through.</summary>
    [Fact]
    public void TwoAisles_AreTwoWaysThrough_BetweenEveryBay()
    {
        foreach ((string aft, string fore) in ((string, string)[])[(Plane.Landing, Plane.BayOne), (Plane.BayOne, Plane.Galley), (Plane.Galley, Plane.BayTwo), (Plane.BayTwo, Plane.Service), (Plane.Service, Plane.BayThree)])
        {
            int a = Room(aft), b = Room(fore);
            float[] at = [.. Through(a, b).Select(portal => (portal.A.Y + portal.B.Y) / 2f).Order()];
            Assert.True(at.Length == 2 && at[0] < -1.5f && at[1] > 1.5f, $"{aft} to {fore}: {string.Join(", ", at)}");
        }

        static int Room(string id) => Enumerable.Range(0, Built.Rooms.Count).Single(i => Built.Rooms[i].Def.Id == id);

        // Either straight from one to the other, or by the thickness of the wall between them.
        static IEnumerable<Portal> Through(int a, int b) => Built.Portals.Where(portal =>
            (portal.RoomA == a || portal.RoomB == a) && (Other(portal, a) == b || Built.Portals.Any(next => next != portal && (next.RoomA == b || next.RoomB == b) && Other(next, b) == Other(portal, a))));

        static int Other(Portal portal, int room) => portal.RoomA == room ? portal.RoomB : portal.RoomA;
    }

    /// <summary>Gavin: "radio cuts in and out". No word is lost whole, it is as long as it was, and it is only this mission's lines.</summary>
    [Fact]
    public void TheRadioBreaksUp_ButOnlyAboard()
    {
        const int rate = Voices.ClipRate;
        short[] tone = new short[rate * 4];
        for (int i = 0; i < tone.Length; i++)
        {
            tone[i] = (short)(9000 * Math.Sin(Math.Tau * 300 * i / rate));
        }

        short[] broken = VoiceEffects.BreakingUp(tone, rate);
        Assert.Equal(tone.Length, broken.Length);
        Assert.Equal(broken, VoiceEffects.BreakingUp(tone, rate));

        // Windows of a twentieth of a second: some are nearly gone, never four in a row, and most come through.
        int window = rate / 20;
        double[] loud = [.. Enumerable.Range(0, broken.Length / window).Select(n => Math.Sqrt(broken[(n * window)..((n + 1) * window)].Average(sample => (double)sample * sample)))];
        double usual = loud.Order().ElementAt(loud.Length / 2);
        bool[] gone = [.. loud.Select(level => level < usual * 0.6)];
        Assert.InRange(gone.Count(one => one), 2, gone.Length / 3);
        Assert.DoesNotContain(Enumerable.Range(0, gone.Length - 3), n => gone[n] && gone[n + 1] && gone[n + 2] && gone[n + 3]);

        string aboard = Voices.Name(Voices.QuillRadio, Plane.BrokenLines[1]), elsewhere = Voices.Name(Voices.QuillRadio, "Something said in another mission.");
        Assert.NotEqual(VoiceEffects.For(aboard, tone, rate), VoiceEffects.For(elsewhere, tone, rate));
    }

    /// <summary>The engines are heard all the way, more below than above, and in no other mission; and the capture's music waits for the capture.</summary>
    [Fact]
    public void TheEngines_AreHeardAboard_AndTheLastMusicWaitsForTheEnd()
    {
        GameSim sim = NewSim();
        float below = SoundDirector.InFlight(sim);
        sim.Player.Place(sim.Level, new Vector3(64f, Plane.UpperY, -2.1f), 0f);
        float above = SoundDirector.InFlight(sim);
        Assert.True(below > above && above > 0f, $"{below} below and {above} above.");
        Assert.False(SoundDirector.TakenMusic(sim));
        Assert.Equal(0f, SoundDirector.WindFrom(sim));

        GameSim streets = Bays.NewSim(Bays.BuildRig(Streets.Bay, RigTime.Day, -1, []), Streets.Bay, Difficulty.Agent);
        Assert.Equal(0f, SoundDirector.InFlight(streets));
        Assert.False(SoundDirector.TakenMusic(streets));
    }
}
