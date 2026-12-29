using System.Numerics;
using SilverSight.Engine.Audio;
using SilverSight.Game;
using SilverSight.Game.Audio;
using SilverSight.Game.Rendering;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using SilverSight.Tests.Levels;
using SilverSight.Tests.Support;
using Plane = SilverSight.Sim.Levels.Plane;

namespace SilverSight.Tests.Missions;

/// <summary>What RETREAT (R53) is heard and seen by: the wireless, the falls, whose voice is whose, and helicopters with nobody firing out of them.</summary>
public sealed class RetreatRulesTests
{
    private const float Step = 1f / 60f;

    private static readonly LevelDef Built = Retreat.Build();

    private static GameSim NewSim() => Bays.NewSim(Bays.BuildRig(Retreat.Bay, RigTime.Day, -1, []), Retreat.Bay, Difficulty.Agent, seed: 3u);

    /// <summary>Seconds a line's clip lasts, from its file.</summary>
    private static float ClipSeconds(string voice, string text)
    {
        byte[] wav = File.ReadAllBytes(Path.Combine(RepoPaths.Root, "assets", "voices", Voices.Name(voice, text) + ".wav"));
        return (wav.Length - 44f) / BitConverter.ToInt32(wav, 28);
    }

    /// <summary>The wireless is the music from when it is switched on until somebody breaks in on it, and no longer.</summary>
    [Fact]
    public void TheWirelessPlays_UntilTheCall_AndTheScoreIsAtTheFullAfterIt()
    {
        GameSim sim = NewSim();
        Assert.False(SoundDirector.WirelessPlaying(sim));
        Assert.True(sim.WorkForPicture("wireless"));
        sim.Step(PlayerCommand.Idle, Step);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("wireless"));
        Assert.True(SoundDirector.WirelessPlaying(sim));
        Assert.False(SoundDirector.WideOpen(sim));

        Assert.True(sim.WorkForPicture("sit"));
        sim.Step(PlayerCommand.Idle, Step);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("sit"));
        Assert.False(SoundDirector.WirelessPlaying(sim));
        Assert.True(SoundDirector.WideOpen(sim));

        // It is heard from the set, beside the chair.
        Assert.InRange(Vector3.Distance(Retreat.WirelessAt, Built.Devices.Single(device => device.Id == Retreat.Wireless).Position), 0f, 0.6f);
    }

    /// <summary>Falling water is heard by the falls, and not from the beach.</summary>
    [Fact]
    public void TheFalls_AreHeardBesideThem()
    {
        GameSim sim = NewSim();
        Assert.Equal(0f, SoundDirector.WaterfallNear(sim));
        sim.Player.Place(sim.Level, new Vector3(340f, Retreat.ValleyY, 44f), 0f);
        Assert.True(SoundDirector.WaterfallNear(sim) > 0.4f, $"{SoundDirector.WaterfallNear(sim)}");
    }

    /// <summary>He who talks has the voice from PLANE's flight deck, and he who doesn't has the voice of a man held at the United Nations. Nothing else says so.</summary>
    [Fact]
    public void TheTwoInSuits_AreHeardToBeWhoTheyAre()
    {
        Assert.Equal(Voices.OfFigure(Plane.VoiceBehind, string.Empty, 0), Voices.OfFigure(Retreat.Talker, "suit_masked", 0));
        LevelDef council = Chambers.Build();
        int polite = council.Figures.ToList().FindIndex(figure => figure.Held?.Says == "Good evening.");
        Assert.Equal(Voices.OfFigure(council.Figures[polite].Id, council.Figures[polite].Outfit, People.SpeakerOf(polite)), Voices.OfFigure(Retreat.Behind, "suit_masked_grey", 0));
    }

    /// <summary>Every line in the long room has a clip, and is over before the next begins and before the hand comes out.</summary>
    [Fact]
    public void NobodyInTheLongRoom_TalksOverAnybodyElse()
    {
        TakenDef taken = Built.Mission!.Taken!;
        OfferDef offer = taken.Offer!;
        string VoiceOf(TakenLine line) => line.InEar ? Voices.Radio : Voices.OfFigure(line.Who ?? taken.Speaker, string.Empty, 0);
        void InTurn(TakenLine[] lines, float end)
        {
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Seen)
                {
                    continue;
                }

                float over = lines[i].At + ClipSeconds(VoiceOf(lines[i]), lines[i].Text) + (lines[i].InEar ? VoiceEffects.StaticInSeconds + VoiceEffects.StaticOutSeconds : 0f), next = i + 1 < lines.Length ? lines[i + 1].At : end;
                Assert.True(over <= next + 0.05f, $"'{lines[i].Text}' is over at {over:0.0}, and the next is at {next:0.0}");
                Assert.True(next - over < 2.5f, $"{next - over:0.0} seconds of nothing after '{lines[i].Text}'");
            }
        }

        InTurn(taken.Lines, offer.AskAt);
        InTurn(offer.Then, offer.EndSeconds);
    }

    /// <summary>The one clue is only seen: nobody says it, and it is on the screen after he has spoken.</summary>
    [Fact]
    public void TheCufflink_IsSeenAndNotSaid()
    {
        TakenLine clue = Assert.Single(Built.Mission!.Taken!.Offer!.Then, line => line.Seen);
        Assert.Contains("CUFFLINK", clue.Text, StringComparison.Ordinal);
        Assert.DoesNotContain(Voices.AllLines(), line => line.Text == clue.Text);

        GameSim sim = RetreatWholeRun.AtTheLastDoor().Sim;
        sim.Player.Place(sim.Level, new Vector3(Retreat.HallDoor.X + 1.6f, Retreat.ValleyY, Retreat.HallDoor.Y), -MathF.PI / 2f);
        List<string> said = [], shown = [];
        PlayerCommand shake = PlayerCommand.Idle with { Buttons = CommandButtons.Use };
        for (int i = 0; i < 60 * 100 && sim.Mission.Outcome == MissionOutcome.Playing; i++)
        {
            sim.Step(sim.HandOffered && i % 300 > 5 ? shake : PlayerCommand.Idle, Step);
            said.AddRange(sim.Guards.Spoken.Select(line => line.Text));
            shown.AddRange(sim.Messages);
            sim.Guards.Spoken.Clear();
            sim.Messages.Clear();
        }

        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);
        Assert.Contains("Good evening.", said);
        Assert.Contains(clue.Text, shown);
        Assert.DoesNotContain(clue.Text, said);
    }

    /// <summary>A helicopter that only brings men was drawn as the grey box that stands for it in the sim.</summary>
    [Fact]
    public void AHelicopter_IsDrawnAsOne_WhetherOrNotAnybodyFiresOutOfIt()
    {
        Assert.Equal(3, Built.Helicopters.Count);
        Assert.All(Built.Helicopters, helicopter => Assert.Equal(0, helicopter.Gunners));
        Assert.All(Built.Helicopters, helicopter => Assert.True(HelicopterView.Hides(Built, helicopter.Body), helicopter.Body));
    }

    /// <summary>What plays as you are taken is Sparrow's here, and Eaglet's in PLANE.</summary>
    [Fact]
    public void EachIsTaken_ToTheirOwnMusic()
    {
        Assert.Equal(Music.RetreatTaken, SoundDirector.TakenThemeOf(NewSim()));
        Assert.Equal(Music.PlaneTaken, SoundDirector.TakenThemeOf(Bays.NewSim(Bays.BuildRig(Plane.Bay, RigTime.Day, -1, []), Plane.Bay, Difficulty.Agent)));
        Assert.True(Music.RenderRetreatTaken().Length == (int)MathF.Round(Music.RetreatTakenBeats * 60f / Music.RetreatTakenTempo * Synth.DefaultSampleRate));
    }
}
