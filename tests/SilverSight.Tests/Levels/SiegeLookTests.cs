using System.Numerics;
using SilverSight.Engine.Rendering;
using SilverSight.Game;
using SilverSight.Game.Audio;
using SilverSight.Game.Rendering;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;

namespace SilverSight.Tests.Levels;

/// <summary>What SIEGE's house is like to be in (R41): its fire, storm, torch and light, what is said over the radio, and the two things nobody points out.</summary>
public sealed class SiegeLookTests
{
    private static GameSim At(float x, float y, float z, Difficulty? difficulty = null)
    {
        GameSim sim = Bays.NewSimAt(SiegeRun.Build(), Siege.Bay, difficulty ?? Difficulty.SecretAgent, new Vector3(x, y, z), 0f);
        TowerTests.SendGuardsAway(sim);
        return sim;
    }

    private static void Wait(GameSim sim, float seconds)
    {
        for (int i = 0; i < seconds * 60f; i++)
        {
            sim.Step(PlayerCommand.Idle, WalkerBot.Step);
        }
    }

    /// <summary>Under a roof the storm is muffled and a bit quieter, and never gone: SHIPYARD's work is done under its thunder (Gavin, R61).</summary>
    [Fact]
    public void Thunder_IsMuffledUnderARoof_AndStillHeard()
    {
        Assert.Equal((1f, false), SoundDirector.StormFrom(1f));
        (float doorway, bool doorwayMuffled) = SoundDirector.StormFrom(0.4f);
        (float inside, bool insideMuffled) = SoundDirector.StormFrom(0f);
        Assert.True(doorwayMuffled && insideMuffled);
        Assert.True(doorway < 1f && inside < doorway && inside >= 0.5f);
    }

    [Fact]
    public void TheTypingPoolsFire_BurnsFromTheStart_HurtsWhoeverStandsInIt_AndNobodyBesideIt()
    {
        float x = (Siege.PoolFire[0] + Siege.PoolFire[2]) / 2f, z = (Siege.PoolFire[1] + Siege.PoolFire[3]) / 2f;
        GameSim inIt = At(x, Archive.FirstY, z);
        Wait(inIt, 1f);
        Assert.False(inIt.DestructRunning);
        Assert.InRange(inIt.FireBites, 3, 5);
        float rate = Assert.Single(inIt.Level.Def.Mission!.Fires).DamagePerSecond;
        Assert.Equal(100f - inIt.FireBites * rate * GameSim.FireBiteSeconds, inIt.Vitals.Health, 0.5f);

        GameSim beside = At(Siege.PoolFire[2] + 1f, Archive.FirstY, z);
        Wait(beside, 1f);
        Assert.Equal(0, beside.FireBites);
        Assert.Equal(100f, beside.Vitals.Health);
    }

    [Fact]
    public void TheWayThroughTheFirstFloor_IsClearOfTheFire()
    {
        GameSim sim = At(5f, Archive.FirstY, 12.5f);
        new TowerTests.Player(sim).Walk(SiegeRun.FirstToBack);
        Assert.Equal(0, sim.FireBites);
        Assert.Equal(100f, sim.Vitals.Health);
    }

    [Theory]
    [InlineData(Archive.Typing, 5f, Archive.FirstY, 8f, true)]
    [InlineData(Archive.Index, 13.4f, Archive.SecondY, 5f, true)]
    [InlineData(Archive.Watch, 5f, Archive.BelowY, 15f, false)]
    [InlineData(Archive.Cage, 14.5f, Archive.StacksY, 9f, false)]
    public void Lightning_ComesInByARealWindow_AndNotWhereThereIsNone(string room, float x, float y, float z, bool comesIn)
    {
        Level level = SiegeRun.Build();
        int index = level.RoomIndex(room);
        Vector3 eye = new(x, y + 1.6f, z);
        Vector3? window = GamePresenter.WindowNear(level, index, eye);
        Assert.Equal(comesIn, window is not null);
        if (window is Vector3 at)
        {
            // It is set off just inside the glass, so it is this room that it lights.
            DynamicLights lights = new();
            lights.AddFlash(level, new LevelState(level), at, GamePresenter.WindowFlashRadius);
            Assert.InRange(at.Z, 0f, 1f);
            Assert.True(lights.Gather(level, 0.0, index, new ShaderLight[4]) > 0, "The flash did not reach the room.");
        }
    }

    [Fact]
    public void TheStormIsOnlyWeather_TheTorchIsOnFromTheStart_AndThePowerIsOnlyCutAboveGround()
    {
        GameSim sim = SiegeRun.NewSim();
        LevelDef def = sim.Level.Def;
        Assert.True(def.Storm is { Rain: true, TellsOfShots: false });
        Wait(sim, 0.1f);
        Assert.True(sim.TorchOn);

        Vector3 Light(string id) => def.Rooms.Single(room => room.Id == id).Ambient;
        static float Bright(Vector3 colour) => (colour.X + colour.Y + colour.Z) / 3f;
        Assert.Equal(Light(Archive.Typing), Light(Archive.Hall));
        Assert.True(Light(Archive.Typing).Z > Light(Archive.Typing).X, "Above ground the dark should be blue.");
        Assert.True(Light(Archive.Watch).X >= Light(Archive.Watch).Z, "Below stairs the lamps are on.");

        // The first grey light: the street is lighter than anywhere the player has been.
        Assert.All(def.Rooms.Where(room => room.Id != Archive.Street && room.Id.StartsWith("roof", StringComparison.Ordinal)), room => Assert.True(Bright(Light(room.Id)) < Bright(Light(Archive.Street))));

        // And every room above ground that is played in has something in it to see by, besides the torch.
        foreach (string room in (string[])[Siege.SecondWest, Archive.Reading, Archive.Index, Siege.SecondEast, Siege.FirstWest, Archive.Typing, Siege.FirstEast, Archive.Post, Archive.Hall, Archive.Counter])
        {
            Assert.Contains(def.Lamps, lamp => lamp.Room == room);
        }
    }

    [Fact]
    public void WithTheTorchOutTheDarkHidesYou_AndLitItDoesNot_AndYouAreToldSo()
    {
        GameSim sim = At(16f, Archive.FirstY, 6f);
        sim.Step(PlayerCommand.Idle, WalkerBot.Step);
        Assert.Contains(GameSim.TorchSeenHint, sim.Messages);
        Wait(sim, 0.5f);
        Assert.Equal(0f, sim.Guards.PlayerDarkness);

        sim.Step(new PlayerCommand { Buttons = CommandButtons.Gadget }, WalkerBot.Step);
        Wait(sim, 0.5f);
        Assert.False(sim.TorchOn);
        Assert.True(sim.Guards.PlayerDarkness > 0.7f, $"Marsh's room with the torch out hides you only {sim.Guards.PlayerDarkness:0.00}.");
    }

    [Fact]
    public void ThePlanIsThereToBeTaken_AndTheSymbolIsInTheLift_WhereItIsPassedOnTheWayUp()
    {
        GameSim sim = At(13.6f, Archive.BelowY, 10.05f);
        Assert.DoesNotContain(Siege.Plan, sim.Devices.Quest);
        new WalkerBot(sim).WalkTo(13.1f, 10.05f, seconds: 2f);
        Wait(sim, 0.5f);
        Assert.Contains(Siege.Plan, sim.Devices.Quest);

        PropDef scratched = sim.Level.Def.Props.Single(prop => prop.Id == Siege.Scratched);
        Assert.Equal("lift.1", scratched.Room);
        Assert.Equal("symbol_scratched", scratched.Texture);
        Assert.InRange((scratched.Min.Y + scratched.Max.Y) / 2f - Archive.BelowY, 1.2f, 2f);
    }

    [Fact]
    public void EverythingSaidHasItsClip_FitsTheScreen_AndTheTwoLinesPickedUpAreNotHasks()
    {
        MissionDef mission = Siege.Build().Mission!;
        IReadOnlyList<VoiceLine> clips = Voices.AllLines();
        string[] his = [.. mission.Objectives.Select(objective => objective.Radio).OfType<string>(), .. mission.Cues.Where(cue => !cue.Seen && cue.Voice is null).Select(cue => cue.Line), mission.Reception!.UnwarnedRadio, mission.Reception.ReadyRadio];
        string[] theirs = [.. mission.Cues.Where(cue => cue.Voice is not null).Select(cue => cue.Line)];
        Assert.Equal(2, theirs.Length);
        Assert.All(his, line => Assert.Contains(clips, clip => clip.Voice == Voices.Radio && clip.Text == line));
        Assert.All(theirs, line => Assert.Contains(clips, clip => clip.Voice == Voices.StroudRadio && clip.Text == line));
        Assert.All(theirs, line => Assert.DoesNotContain(clips, clip => clip.Voice == Voices.Radio && clip.Text == line));
        Assert.Equal(Voices.StroudRadio, Siege.StroudVoice);
        Assert.All(his.Concat(theirs), line => Assert.True(line.Length <= 90, $"Too long for the radio: '{line}'."));

        string folder = Path.Combine(RepoPaths.Root, "assets", "voices");
        IEnumerable<string> names = his.Select(line => Voices.Name(Voices.Radio, line)).Concat(theirs.Select(line => Voices.Name(Voices.StroudRadio, line)));
        Assert.All(names, name => Assert.True(File.Exists(Path.Combine(folder, name + ".wav")), $"No clip: {name}."));

        // What is said before anyone has a radio is a thought, short enough for its place on the screen.
        Assert.All(mission.Cues.Where(cue => cue.Seen), cue => Assert.True(cue.Line.Length <= RadioCueDef.SeenLetters));
    }

    [Fact]
    public void HaskSaysTheFileIsSparrows_AndNeverThatHeDoesNotKnowWhereTheyAre()
    {
        // ACT2_STORY: he may be evasive, never false. This is the line that ought to be remembered later.
        MissionDef mission = Siege.Build().Mission!;
        Assert.Contains(mission.Cues, cue => cue.Rooms.Contains(Archive.MarshRoom) && cue.Line.Contains("Sparrow", StringComparison.Ordinal));
        Assert.DoesNotContain(mission.Cues, cue => cue.Line.Contains("don't know where", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void ItHasItsOwnTheme_AndADossierWithNoOrderInIt()
    {
        MissionDef mission = Siege.Build().Mission!;
        Assert.Equal((Music.SiegeCalm, Music.SiegeTense), Music.ThemeOf(Siege.Bay));
        Assert.True(mission.NoOrder);
        Assert.NotEmpty(mission.Briefing);
        Assert.True(mission.TargetSeconds > 0f);
    }
}
