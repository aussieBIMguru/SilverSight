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
using SilverSight.Sim.Weapons;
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

        // It comes by the way in, not through the rock: hardly there in the long room, where it ran under everything that was said.
        sim.Player.Place(sim.Level, new Vector3(Retreat.Stand.X, Retreat.ValleyY, Retreat.Stand.Y), 0f);
        Assert.InRange(SoundDirector.WaterfallNear(sim), 0f, 0.1f);

        // And JUNGLE's rapids, which have spray and are finished, are as quiet as they were.
        GameSim jungle = Bays.NewSim(Bays.BuildRig(Jungle.Bay, RigTime.Day, -1, []), Jungle.Bay, Difficulty.Agent);
        jungle.Player.Place(jungle.Level, jungle.Level.Def.Mists[0].Position + Vector3.UnitY, 0f);
        Assert.Equal(0f, SoundDirector.WaterfallNear(jungle));
    }

    /// <summary>Sat down before the wireless was on, the call came all the same, and there was no holiday.</summary>
    [Fact]
    public void SittingDownFirst_WaitsForTheMusic()
    {
        GameSim sim = NewSim();
        sim.Player.Place(sim.Level, new Vector3(Retreat.Chair.X + 1f, Retreat.SandY, Retreat.Chair.Y), MathF.PI / 2f);
        PlayerCommand use = PlayerCommand.Idle with { Buttons = CommandButtons.Use };
        sim.Step(PlayerCommand.Idle, Step);
        sim.Step(use, Step);
        Assert.True(sim.PlayerSeated);
        void Sit(float seconds)
        {
            for (int i = 0; i < seconds * 60f; i++)
            {
                sim.Step(PlayerCommand.Idle, Step);
            }
        }

        Sit(40f);
        Assert.NotEqual(ObjectiveState.Done, sim.Mission.StateOf("sit"));
        Assert.True(sim.WorkForPicture("wireless"));
        Sit(5f);
        Assert.True(sim.PlayerSeated && SoundDirector.WirelessPlaying(sim));
        Assert.NotEqual(ObjectiveState.Done, sim.Mission.StateOf("sit"));
        Sit(30f);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("sit"));
    }

    /// <summary>
    /// The chase: with the first man down thirteen seconds after the call, whoever got up when told was home before anybody saw them.
    /// The order is the second thing said; whoever hears it out and runs is shot at on the way, and lives. (They used to be seen if they left two seconds into it. Since
    /// 29 Dec 2026 nobody comes until Hask is most of the way through it, so leaving sooner gets them home first, and that is what it is worth.)
    /// </summary>
    [Theory]
    [InlineData("agent")]
    [InlineData("covert")]
    public void WhoeverRunsWhenTold_IsChased_AndGetsHome(string clearance)
    {
        GameSim sim = Bays.NewSim(RetreatWholeRun.Built, Retreat.Bay, Difficulty.Find(clearance), seed: 3u);
        sim.Player.Place(sim.Level, new Vector3(Retreat.Chair.X + 1.3f, Retreat.SandY, Retreat.Chair.Y), MathF.PI / 2f);
        Assert.True(sim.WorkForPicture("wireless") && sim.WorkForPicture("sit"));
        double told = -1.0;
        bool seen = false;
        float order = ClipSeconds(Voices.Radio, Retreat.CallTwo);
        (float X, float Z)[] home = [(18f, 40f), (28f, 34f), (36f, 30f), (44f, 34f), (51f, 38f), (58f, 40f), (62.6f, 44f)];
        int leg = 0;
        for (int i = 0; i < 60 * 40 && leg < home.Length && !sim.PlayerDead; i++)
        {
            Vector2 to = new(home[leg].X - sim.Player.Position.X, home[leg].Z - sim.Player.Position.Z);
            if (to.Length() < 0.5f)
            {
                leg++;
                continue;
            }

            // Up and off as the order ends.
            float off = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Y) - sim.Player.Yaw, MathF.Tau);
            bool runs = told >= 0.0 && sim.Seconds > told + order;
            sim.Step(runs ? PlayerCommand.Idle with { Move = MathF.Abs(off) < 0.5f ? Vector2.UnitY : Vector2.Zero, LookYaw = Math.Clamp(off, -0.2f, 0.2f) } : PlayerCommand.Idle, Step);
            told = told < 0.0 && sim.Messages.Any(message => message.EndsWith(Retreat.CallTwo, StringComparison.OrdinalIgnoreCase)) ? sim.Seconds : told;
            seen |= sim.Guards.All.Any(guard => guard.HasSpotted);
            sim.Messages.Clear();
        }

        Assert.InRange(told, 0.0, 8.0);
        Assert.True(seen, "nobody saw them go");
        Assert.True(leg == home.Length && !sim.PlayerDead, $"leg {leg}, {sim.CauseOfDeath}");
    }

    /// <summary>The three who are let go take turns, and Hask waits for them: they used to say it all at once.</summary>
    [Fact]
    public void WhoIsLetGo_SpeaksInTurn_AndHaskAfterThem()
    {
        List<(double At, string Text)> said = [];
        RetreatWholeRun run = new("agent", "near-perfect", 1u, frozen: true);
        run.Watch = () =>
        {
            said.AddRange(run.Sim.Guards.Spoken.Where(line => line.Story).Select(line => (run.Sim.Seconds, line.Text)));
            said.AddRange(run.Sim.Messages.Where(message => message.Contains("ALL THREE?", StringComparison.OrdinalIgnoreCase)).Select(message => (run.Sim.Seconds, message)));
        };
        Assert.True(run.ToTheLastDoor(), "did not get there");
        for (int i = 0; i < 60 * 25; i++)
        {
            run.Sim.Step(PlayerCommand.Idle, Step);
            run.Watch();
            run.Sim.Messages.Clear();
            run.Sim.Guards.Spoken.Clear();
        }

        Assert.Equal(Retreat.Staff.Count + 1, said.Count);
        Assert.Contains("clean shoes", said[^2].Text, StringComparison.Ordinal);
        Assert.StartsWith("RADIO", said[^1].Text, StringComparison.Ordinal);
        Assert.All(said.Zip(said.Skip(1)), pair => Assert.True(pair.Second.At - pair.First.At > 3.5, $"{pair.First.Text} / {pair.Second.Text}"));
    }

    /// <summary>The cabin's thatch covers all of the block its rooms are cut in: plank stood up through the middle of it.</summary>
    [Fact]
    public void TheCabinsRoof_CoversIt()
    {
        PropDef[] thatch = [.. Built.Props.Where(prop => prop.Id.StartsWith("cabin.roof.", StringComparison.Ordinal)).OrderBy(prop => prop.Min.Y)];
        Assert.True(thatch[^1].Max.Y > Retreat.ShelfY + Retreat.WallHigh);
        Assert.All(thatch.Where(tier => tier.Min.Y < Retreat.ShelfY + Retreat.WallHigh - 0.01f), tier => Assert.True(tier.Min.X < 63.7f && tier.Min.Z < 37.7f && tier.Max.X > 76.3f && tier.Max.Z > 50.3f, tier.Id));
        Assert.All(thatch.Zip(thatch.Skip(1)), pair => Assert.True(pair.Second.Min.Y <= pair.First.Max.Y + 0.001f, pair.Second.Id));
    }

    /// <summary>The boats that pass the chair go round the point. They used to burst there, as WORKSHOP's crate does.</summary>
    [Fact]
    public void TheBoatsThatPass_GoOutOfSight_AndNothingMore()
    {
        GameSim sim = NewSim();
        Assert.True(sim.WorkForPicture("wireless") && sim.WorkForPicture("sit"));
        sim.Guards.Frozen = true;
        for (int i = 0; i < 60 * 35; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.Equal(0, sim.Explosions);
        Assert.All(Enumerable.Range(0, Built.Props.Count).Where(i => Built.Props[i].Id.StartsWith("sea.boat.", StringComparison.Ordinal)), prop => Assert.True(sim.State.PropGone[prop]));
    }

    /// <summary>
    /// Gavin, 29 Dec 2026: "can they be more like speed boats", and "a slight delay with meridian arriving vs hask announcing theyre incoming". The box that
    /// stands for one is never drawn; it goes the way it points, at a speedboat's speed; is heard while it does; and nothing comes until Hask has begun to say so.
    /// </summary>
    [Fact]
    public void TheSpeedboats_ComeAfterTheWarning_BowFirst_AndFast()
    {
        Assert.Equal(4, Built.Speedboats.Count);
        Assert.All(Built.Speedboats, boat => Assert.True(SpeedboatDef.Hides(Built, boat.Hull) && Built.Props.Any(prop => prop.Id == boat.Hull), boat.Hull));

        GameSim sim = NewSim();
        sim.Player.Place(sim.Level, new Vector3(Retreat.Chair.X + 1.3f, Retreat.SandY, Retreat.Chair.Y), MathF.PI / 2f);
        Assert.True(sim.WorkForPicture("wireless") && sim.WorkForPicture("sit"));
        double told = -1.0, boats = -1.0, flight = -1.0;
        float fastest = 0f, loudest = 0f;
        int passing = Built.Speedboats.ToList().FindIndex(boat => boat.Hull.StartsWith("sea.", StringComparison.Ordinal));
        Vector3 last = default;
        for (int i = 0; i < 60 * 30; i++)
        {
            sim.Vitals.Heal(100f);
            sim.Step(PlayerCommand.Idle, Step);
            told = told < 0.0 && sim.Messages.Any(message => message.EndsWith(Retreat.CallTwo, StringComparison.OrdinalIgnoreCase)) ? sim.Seconds : told;
            flight = flight < 0.0 && sim.HelicopterDoing(0) != HelicopterStage.Waiting ? sim.Seconds : flight;
            sim.Messages.Clear();
            if (sim.SpeedboatAt(passing, out Vector3 at, out float yaw, out bool underWay) && underWay)
            {
                boats = boats < 0.0 ? sim.Seconds : boats;
                Vector3 moved = at - last;
                if (last != default && moved.Length() > 0.01f)
                {
                    fastest = MathF.Max(fastest, moved.Length() / Step);
                    Assert.True(Vector3.Dot(Vector3.Normalize(moved), new Vector3(-MathF.Sin(yaw), 0f, -MathF.Cos(yaw))) > 0.99f, "it is not going the way it points");
                }

                last = at;
                loudest = MathF.Max(loudest, SoundDirector.OutboardsNear(sim));
            }
        }

        Assert.True(told > 0.0 && flight > told + 3.0 && boats > told + 2.0, $"told at {told:0.0}, the helicopter at {flight:0.0}, the boats at {boats:0.0}");
        Assert.InRange(fastest, 14f, 25f);
        Assert.True(loudest > 0.2f, $"{loudest}");
        Assert.False(sim.SpeedboatAt(passing, out _, out _, out _));
        Assert.Equal(0f, SoundDirector.OutboardsNear(sim));
    }

    /// <summary>Coming in with the pin out: it is put away, and not let go of among them as the controls are taken.</summary>
    [Fact]
    public void APinAlreadyPulled_IsNotLetGoOf_InTheLongRoom()
    {
        GameSim sim = RetreatWholeRun.AtTheLastDoor().Sim;
        PlayerCommand fire = PlayerCommand.Idle with { Buttons = CommandButtons.Fire };
        for (int i = 0; i < 90; i++)
        {
            sim.Step(PlayerCommand.Idle with { SelectWeapon = sim.Weapons.SlotOf("coconut") + 1 }, Step);
        }

        for (int i = 0; i < 6; i++)
        {
            sim.Step(fire, Step);
        }

        Assert.Equal(WeaponPhase.Cooking, sim.Weapons.Phase);
        sim.Player.Place(sim.Level, new Vector3(Retreat.HallDoor.X + 1.6f, Retreat.ValleyY, Retreat.HallDoor.Y), -MathF.PI / 2f);
        sim.Events.Clear();
        for (int i = 0; i < 60 * 5; i++)
        {
            sim.Step(fire, Step);
        }

        Assert.True(sim.TakenBegun);
        Assert.Equal(WeaponPhase.Holstered, sim.Weapons.Phase);
        Assert.Empty(sim.Thrown);
        Assert.DoesNotContain(sim.Events, one => one.Kind is SimEventKind.Flash or SimEventKind.Explosion);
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
                float over = lines[i].At + ClipSeconds(VoiceOf(lines[i]), lines[i].Text) + (lines[i].InEar ? VoiceEffects.StaticInSeconds + VoiceEffects.StaticOutSeconds : 0f), next = i + 1 < lines.Length ? lines[i + 1].At : end;
                Assert.True(over <= next + 0.05f, $"'{lines[i].Text}' is over at {over:0.0}, and the next is at {next:0.0}");
                Assert.True(next - over < 2.5f, $"{next - over:0.0} seconds of nothing after '{lines[i].Text}'");
            }
        }

        // What is only seen takes up no air.
        InTurn([.. taken.Lines.Where(line => !line.Seen)], offer.AskAt);
        InTurn([.. offer.Then.Where(line => !line.Seen)], offer.EndSeconds);
    }

    /// <summary>The one clue is only seen: nobody says it, and it is on the screen after he has spoken, and once he is standing where it can be seen.</summary>
    [Fact]
    public void TheCufflink_IsSeenAndNotSaid()
    {
        TakenDef scene = Built.Mission!.Taken!;
        TakenLine clue = Assert.Single(scene.Lines, line => line.Seen);
        Assert.True(clue.At > scene.Lines.Single(line => line.Who == Retreat.Behind).At);
        Assert.True(scene.Lines.Where(line => line.At > clue.At).Min(line => line.At) - clue.At >= 2f, "there is no quiet to read it in");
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
            foreach (SpokenLine line in sim.Guards.Spoken.Where(line => line.Story))
            {
                // By the way the game itself finds a voice, from the number the line was spoken under.
                Assert.Equal(line.Text == "Good evening." ? Voices.GoodEveningVoice : Voices.StroudVoice, Voices.OfSpeaker(sim.Level, sim.Guards.All, line.Guard));
            }

            shown.AddRange(sim.Messages);
            sim.Guards.Spoken.Clear();
            sim.Messages.Clear();
        }

        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);
        Assert.Contains("Good evening.", said);
        Assert.Contains(clue.Text, shown);
        Assert.DoesNotContain(clue.Text, said);
    }

    /// <summary>The two papers there are to find say what they are as they are picked up, and not before.</summary>
    [Theory]
    [InlineData(Retreat.HouseLog, "THE HOUSE LOG")]
    [InlineData(Retreat.LandingOrder, "AN ORDER TO LAND")]
    public void APaper_SaysWhatItIs_AsItIsTaken(string paper, string says)
    {
        GameSim sim = NewSim();
        List<string> shown = [];
        void Run(float seconds)
        {
            for (int i = 0; i < seconds * 60f; i++)
            {
                sim.Step(PlayerCommand.Idle, Step);
                shown.AddRange(sim.Messages);
                sim.Messages.Clear();
            }
        }

        Run(3f);
        Assert.DoesNotContain(shown, line => line.StartsWith(says, StringComparison.Ordinal));
        ItemDef there = Built.Items.Single(item => item.Id == paper);
        sim.Guards.Frozen = true;
        sim.Player.Place(sim.Level, there.Position with { Y = there.Position.Y - 0.84f } + new Vector3(0f, 0f, there.Position.Z < 30f ? 1.1f : -1.1f), 0f);
        Run(12f);
        Assert.Single(shown, line => line.StartsWith(says, StringComparison.Ordinal));
    }

    /// <summary>A helicopter that only brings men was drawn as the grey box that stands for it in the sim. That the model is there instead was seen in stills.</summary>
    [Fact]
    public void TheBoxThatStandsForAHelicopter_IsNeverDrawn_GunnersOrNot()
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
