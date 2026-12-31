using System.Numerics;
using SilverSight.Game;
using SilverSight.Game.Audio;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>
/// Small talk at the reception (play-test: "guests randomly say lines to you if youre near them, like the
/// cloakroom guy"): said to a guest who stops near, one voice at a time, not twice running, and never
/// once anything is wrong.
/// </summary>
public sealed class EmbassyTalkTests(ITestOutputHelper output)
{
    private const float Step = 1f / 60f;

    private static readonly Vector3 ByTheAttendant = new(13.9f, 0f, 2f);
    private static readonly Vector3 AmongGuests = new(10.4f, 0f, 19.1f);

    private static Level Build() => Bays.BuildRig(Embassy.Bay, RigTime.Night, -1, []);

    private static GameSim At(Level level, Vector3 where)
    {
        GameSim sim = Bays.NewSimAt(level, Embassy.Bay, Difficulty.Find("agent"), where, 0f);
        sim.Devices.Paused = true;
        return sim;
    }

    private static void Run(GameSim sim, float seconds, CommandButtons buttons = CommandButtons.None)
    {
        for (int i = 0; i < seconds * 60f; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = buttons }, Step);
        }
    }

    private static SpokenLine[] Talk(GameSim sim) => [.. sim.Guards.Spoken.Where(line => line.Guard < 0)];

    private static string IdOf(GameSim sim, SpokenLine line) => sim.Level.Figures[-1 - line.Guard].Def.Id;

    [Fact]
    public void TheCloakroomMan_SaysSomethingToAGuestWhoStops_AndNotAgainForAWhile_NorTheSameThingTwice()
    {
        Level level = Build();
        GameSim sim = At(level, ByTheAttendant);
        Run(sim, 0.3f);
        Assert.Empty(Talk(sim));

        // A moment's standing there, and he speaks: one of his own lines, from where he stands.
        Run(sim, People.SmallTalkLingerSeconds + 0.2f - 0.3f);
        SpokenLine first = Assert.Single(Talk(sim));
        Assert.Equal("attendant", IdOf(sim, first));
        SmallTalkDef his = level.Def.Mission!.SmallTalk.Single(talk => talk.Who.Contains("attendant"));
        Assert.Contains(first.Text, his.Lines);
        Assert.False(first.Shout);
        Assert.True(Vector3.Distance(first.Position, sim.Player.Eye) < People.SmallTalkMetres + 1f);

        // Nothing more until his wait is out; then another line, and not the one he has just said.
        Assert.Single(Talk(sim));
        string last = first.Text;
        for (int again = 0; again < 6; again++)
        {
            // Not before his wait is out, and as soon as it is.
            int steps = 0;
            while (Talk(sim).Length == again + 1 && steps < 60 * 60)
            {
                sim.Step(PlayerCommand.Idle, Step);
                steps++;
            }

            SpokenLine[] said = Talk(sim);
            Assert.Equal(again + 2, said.Length);
            Assert.InRange(steps * Step, People.SmallTalkAgainSeconds - 0.5f, People.SmallTalkAgainSeconds + 0.1f);
            Assert.NotEqual(last, said[^1].Text);
            last = said[^1].Text;
        }

        Assert.Equal(sim.People.SmallTalkSaid, Talk(sim).Length);
    }

    /// <summary>The man of the Meridian (STORY, mission 5), whose two words CHAMBERS and RETREAT say again: he was not in the level until 31 Dec 2026.</summary>
    [Fact]
    public void TheGreyHairedMan_WishesAGuestGoodEvening_InsideTheFrontDoor_InTheVoiceHeHasEverAfter()
    {
        Level level = Build();
        GameSim sim = At(level, new Vector3(22f, 0f, 1.6f));
        Run(sim, People.SmallTalkLingerSeconds + 0.5f);
        SpokenLine said = Assert.Single(Talk(sim));
        Assert.Equal((Embassy.GreyMan, "Good evening."), (IdOf(sim, said), said.Text));
        Assert.Equal(Voices.CouncillorVoice, Voices.OfSpeaker(level, sim.Guards.All, said.Guard));

        // The same look as he has at the table in the ending, and in CHAMBERS.
        FigureDef him = level.Def.Figures.Single(figure => figure.Id == Embassy.GreyMan);
        Assert.Contains(Chambers.Build().Figures, figure => figure.Outfit == him.Outfit && figure.Held?.Says == said.Text);
    }

    [Fact]
    public void AmongAGroup_OneSpeaksAtATime_WithAGapBetween()
    {
        GameSim sim = At(Build(), AmongGuests);
        Run(sim, People.SmallTalkGapSeconds - 2f);
        SpokenLine first = Assert.Single(Talk(sim));

        // The next is somebody else, and not before the gap is out.
        Run(sim, 4f);
        SpokenLine[] said = Talk(sim);
        output.WriteLine(string.Join(" / ", said.Select(line => $"{IdOf(sim, line)}: {line.Text}")));
        Assert.Equal(2, said.Length);
        Assert.NotEqual(first.Guard, said[1].Guard);
        Assert.NotEqual(first.Text, said[1].Text);
    }

    [Fact]
    public void NobodyChats_ToSomeoneRunningPast_OrCrouched_OrOnceTheAlarmHasRung_OrAfterAShot()
    {
        Level level = Build();

        // Crouched among the guests: odd, and nobody speaks to it.
        GameSim crouched = At(level, AmongGuests);
        Run(crouched, 6f, CommandButtons.Crouch);
        Assert.Empty(Talk(crouched));

        // The alarm ringing: nobody has small talk.
        GameSim alarmed = At(level, ByTheAttendant);
        alarmed.Guards.RaiseAlarm(0, alarmed.Events);
        Run(alarmed, 6f);
        Assert.Empty(Talk(alarmed));

        // A shot anywhere, however far off: that is the end of it for the evening.
        GameSim shot = At(level, ByTheAttendant);
        shot.People.OnGunshot(new Vector3(500f, 0f, 500f));
        Run(shot, 6f);
        Assert.Empty(Talk(shot));

        // Somewhere a guest may not be, the cover is in doubt and the cook has nothing to say to him.
        GameSim trespasser = At(level, new Vector3(37.2f, 0f, 17.4f));
        trespasser.Guards.Frozen = true;
        Run(trespasser, 6f);
        Assert.Empty(Talk(trespasser));

        // Walking by without stopping is not standing near: a line needs a moment.
        GameSim passing = At(level, ByTheAttendant);
        Run(passing, People.SmallTalkLingerSeconds - 0.2f);
        Assert.Empty(Talk(passing));
    }

    [Fact]
    public void TheSameSeed_SaysTheSameThings_AndEveryManWhoSpeaksHasAClipNamedForHim()
    {
        Level level = Build();
        string[] Evening(uint seed)
        {
            GameSim sim = Bays.NewSim(level, Embassy.Bay, Difficulty.Find("agent"), seed);
            sim.Devices.Paused = true;
            WalkerBot bot = new(sim);
            Assert.True(bot.WalkTo(22f, -3f) && bot.WalkTo(22f, 1.6f) && bot.WalkTo(17.4f, 3f) && bot.WalkTo(14.2f, 2.4f), $"Stopped at {sim.Player.Position}.");
            Run(sim, People.SmallTalkAgainSeconds * 3f);
            return [.. Talk(sim).Select(line => $"{IdOf(sim, line)}: {line.Text}")];
        }

        string[] once = Evening(7), twice = Evening(7);
        output.WriteLine(string.Join(" / ", once));
        Assert.True(once.Length >= 3);
        Assert.Equal(once, twice);

        // Clips: each man's lines in the voice his number gives him; a woman's are left to the murmur.
        IReadOnlyList<VoiceLine> clips = Voices.AllLines();
        MissionDef mission = level.Def.Mission!;
        int attendant = Enumerable.Range(0, level.Figures.Count).First(i => level.Figures[i].Def.Id == "attendant");
        string voice = Voices.OfGuard(People.SpeakerOf(attendant));
        Assert.All(mission.SmallTalk.Single(talk => talk.Who.Contains("attendant")).Lines, text => Assert.Contains(clips, clip => clip.Voice == voice && clip.Text == text));
        string[] womens = mission.SmallTalk.Single(talk => talk.Who.Contains("guest.b2")).Lines;
        Assert.All(womens, text => Assert.Contains(clips, clip => clip.Voice == Voices.Woman && clip.Text == text));

        // Everyone named has lines, is a civilian, and is in the level; no line is so long two share a clip's name.
        Assert.All(mission.SmallTalk.SelectMany(talk => talk.Who), id => Assert.Contains(level.Def.Figures, figure => figure.Id == id && figure.Role == FigureRole.Civilian));
        string[] all = [.. mission.SmallTalk.SelectMany(talk => talk.Lines)];
        Assert.True(all.Length >= 24, $"Only {all.Length} lines.");
        Assert.Equal(all.Length, all.Select(Voices.KeyOf).Distinct().Count());
    }
}
