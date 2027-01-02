namespace SilverSight.Game.Audio;

// The score as a list: every mission's theme with what it needs to be rendered, measured and told apart
// from the rest. The tests go through this, so a theme added here is held to the same bars as the others:
// as loud as PLATFORM, a drum on most beats, a riff nobody else has, loops of exactly their length.
public static partial class Music
{
    /// <summary>One mission's theme.</summary>
    /// <param name="Level">The mission's code name, lower case: what its level's id starts with.</param>
    /// <param name="Calm">The name its calm loop is played by.</param>
    /// <param name="Tense">The name of the loop played once the alarm is up.</param>
    /// <param name="Tempo">Beats a minute, as a foot would tap them.</param>
    /// <param name="Beats">Beats in the loop, calm or tense.</param>
    /// <param name="StealthCalm">Whether the mission is played by stealth, so its calm loop is kept under the others.</param>
    /// <param name="Finale">Whether it is one of the last two, which are made the biggest.</param>
    /// <param name="Riff">Its riff as notes in the order they are played: no two themes have the same, in any key.</param>
    /// <param name="Melody">Its tune as notes in the order they are played. The riff <see cref="Whose"/> names is somewhere in it.</param>
    /// <param name="Perform">Renders it: whether tense, and the sample rate.</param>
    public sealed record ScoreTheme(
        string Level, string Calm, string Tense, float Tempo, int Beats, bool StealthCalm, bool Finale, IReadOnlyList<int> Riff, IReadOnlyList<int> Melody,
        Func<bool, int, ScoreTake> Perform)
    {
        /// <summary>Whose riff its tune carries. The first act's are all Sparrow's.</summary>
        public RiffOwner Whose { get; init; } = RiffOwner.Sparrow;

        /// <summary>The loudness its loop is made to, calm or tense: the root mean square of its samples.</summary>
        public float LevelOf(bool tense) => (tense ? ScoreTenseLevel : StealthCalm ? ScoreStealthLevel : ScoreCalmLevel) * (Finale ? ScoreFinaleBoost : 1f);

        /// <summary>Samples in its loop at a sample rate.</summary>
        public int Samples(int sampleRate) => (int)MathF.Round(Beats * 60f / Tempo * sampleRate);
    }

    /// <summary>Every mission's theme, in the order the campaign plays them. The oil rig's bonus mission has none of its own and plays PLATFORM's.</summary>
    public static IReadOnlyList<ScoreTheme> Score => ScoreList.Value;

    /// <summary>
    /// Renders every theme's two loops, each under the name it is played by, in the score's order. The
    /// loops are rendered side by side on as many threads as there are, since each is its own work and
    /// together they are the longest wait at start-up; the result is the same whatever the order they finish in.
    /// </summary>
    public static IReadOnlyList<(string Name, short[] Loop)> RenderScore(int sampleRate = SilverSight.Engine.Audio.Synth.DefaultSampleRate)
    {
        List<(string Name, short[] Loop)> loops = [];
        foreach ((ScoreTheme theme, ScoreTake calm, ScoreTake tense) in PerformScore(sampleRate))
        {
            loops.Add((theme.Calm, calm.Loop));
            loops.Add((theme.Tense, tense.Loop));
        }

        return loops;
    }

    /// <summary>Every theme with its two takes, measured as they were made: what <see cref="RenderScore"/> renders, kept whole for the tests.</summary>
    public static IReadOnlyList<(ScoreTheme Theme, ScoreTake Calm, ScoreTake Tense)> PerformScore(int sampleRate = SilverSight.Engine.Audio.Synth.DefaultSampleRate)
    {
        IReadOnlyList<ScoreTheme> themes = Score;
        ScoreTake[] takes = new ScoreTake[themes.Count * 2];
        Parallel.For(0, takes.Length, i => takes[i] = themes[i / 2].Perform(i % 2 == 1, sampleRate));
        return [.. themes.Select((theme, i) => (theme, takes[i * 2], takes[i * 2 + 1]))];
    }

    /// <summary>The motif's notes, and after them a theme's own answer to it: the tune of a theme that plays the motif as written.</summary>
    private static IReadOnlyList<int> AfterMotif(IEnumerable<int> answer) => [.. Motif.Select(note => note.Note), .. answer];

    // Made when first asked for: the themes' own riffs are in other files, and must be there before this is.
    // A theme written in quavers is listed in the beats a foot taps: two or three quavers to each.
    private static readonly Lazy<IReadOnlyList<ScoreTheme>> ScoreList = new(() =>
    [
        new("platform", LevelCalm, LevelTense, LevelTempo, LevelBeats, false, false, LevelRiff, AfterMotif(LevelRiff), (tense, rate) => RenderLevel(tense ? LevelTense : LevelCalm, tense, rate)),
        new("train", TrainCalm, TrainTense, TrainTempo, TrainBeats, true, false, TrainRiff, TrainMelody,(tense, rate) => RenderTrain(tense ? TrainTense : TrainCalm, tense, rate)),
        new("barracks", BarracksCalm, BarracksTense, BarracksTempo, BarracksBeats, false, false, BarracksRiff, AfterMotif(BarracksRiff), (tense, rate) => RenderBarracks(tense ? BarracksTense : BarracksCalm, tense, rate)),
        new("vienna", ViennaCalm, ViennaTense, ViennaTempo, ViennaBeats, false, false, ViennaRiff, AfterMotif([]), (tense, rate) => RenderVienna(tense ? ViennaTense : ViennaCalm, tense, rate)),
        new("safehouse", SafehouseCalm, SafehouseTense, SafehouseTempo, SafehouseBeats, false, false, SafehouseRiff, AfterMotif(SafehouseRiff), (tense, rate) => RenderSafehouse(tense ? SafehouseTense : SafehouseCalm, tense, rate)),
        new("embassy", EmbassyCalm, EmbassyTense, EmbassyTempo, EmbassyBeats, true, false, EmbassyRiff, EmbassyMelody, PerformEmbassy),
        new("archive", ArchiveCalm, ArchiveTense, ArchiveTempo, ArchiveBeats, true, false, ArchiveRiff, ArchiveMelody, PerformArchive),
        new("shipyard", ShipyardCalm, ShipyardTense, ShipyardTempo, ShipyardBeats, false, false, ShipyardRiff, ShipyardMelody, PerformShipyard),
        new("jungle", JungleCalm, JungleTense, JungleTempo, JungleBeats, false, false, JungleRiff, JungleMelody, PerformJungle),
        new("prison", PrisonCalm, PrisonTense, PrisonTempo, PrisonBeats, true, false, PrisonRiff, PrisonMelody, PerformPrison),
        new("workshop", WorkshopCalm, WorkshopTense, WorkshopTempo / 2f, WorkshopBeats / 2, false, false, WorkshopRiff, WorkshopMelody, PerformWorkshop),
        new("summit", SummitCalm, SummitTense, SummitTempo / 2f, SummitBeats / 2, false, false, SummitRiff, SummitMelody, PerformSummit),
        new("tower", TowerCalm, TowerTense, TowerTempo, TowerBeats, true, false, TowerRiff, TowerMelody, PerformTower),
        new("freighter", FreighterCalm, FreighterTense, FreighterTempo / 3f, FreighterQuavers / 3, false, false, FreighterRiff, FreighterMelody, PerformFreighter),
        new("caves", CavesCalm, CavesTense, CavesTempo / 3f, CavesBeats / 3, true, false, CavesRiff, CavesMelody, PerformCaves),
        new("lair", LairCalm, LairTense, LairTempo, LairBeats, false, true, LairRiff, LairMelody, PerformLair),
        new("countdown", CountdownCalm, CountdownTense, CountdownTempo, CountdownBeats, false, true, CountdownRiff, CountdownMelody, PerformCountdown),

        // Act Two.
        new("siege", SiegeCalm, SiegeTense, EagletTempo, SiegeBeats, false, false, SiegeRiff, SiegeMelody, PerformSiege) { Whose = RiffOwner.Eaglet },
        new("streets", StreetsCalm, StreetsTense, StreetsTempo, StreetsBeats, false, false, StreetsRiff, StreetsMelody, PerformStreets) { Whose = RiffOwner.Eaglet },
        new("raid", RaidCalm, RaidTense, RaidTempo, RaidBeats, false, false, RaidRiff, RaidMelody, PerformRaid) { Whose = RiffOwner.Eaglet },
        new("chambers", ChambersCalm, ChambersTense, ChambersTempo, ChambersBeats, true, false, ChambersRiff, ChambersMelody, PerformChambers) { Whose = RiffOwner.Eaglet },
        new("subway", SubwayCalm, SubwayTense, SubwayTempo, SubwayBeats, false, false, SubwayRiff, SubwayMelody, PerformSubway) { Whose = RiffOwner.Eaglet },
        new("trial", TrialCalm, TrialTense, TrialTempo, TrialBeats, false, false, TrialRiff, TrialMelody, PerformTrial) { Whose = RiffOwner.Eaglet },
        new("quarry", QuarryCalm, QuarryTense, QuarryTempo, QuarryBeats, false, false, QuarryRiff, QuarryMelody, PerformQuarry) { Whose = RiffOwner.Eaglet },
        new("mansion", MansionCalm, MansionTense, MansionTempo, MansionBeats, true, false, MansionRiff, MansionMelody, PerformMansion) { Whose = RiffOwner.Eaglet },
        new("underworks", UnderworksCalm, UnderworksTense, UnderworksTempo, UnderworksBeats, false, false, UnderworksRiff, UnderworksMelody, PerformUnderworks) { Whose = RiffOwner.Both },
        new(SparrowDuelName, SparrowDuelCalm, SparrowDuelTense, SparrowDuelTempo, SparrowDuelBeats, false, false, SparrowDuelRiff, SparrowDuelMelody, PerformSparrowDuel) { Whose = RiffOwner.Both },
        new("airport", AirportCalm, AirportTense, AirportTempo, AirportBeats, false, false, AirportRiff, AirportMelody, PerformAirport) { Whose = RiffOwner.Eaglet },
        new("plane", PlaneCalm, PlaneTense, PlaneTempo, PlaneBeats, false, false, PlaneRiff, PlaneMelody, PerformPlane) { Whose = RiffOwner.Eaglet },
        new("retreat", RetreatCalm, RetreatTense, RetreatTempo, RetreatBeats, false, false, RetreatRiff, RetreatMelody, PerformRetreat) { Whose = RiffOwner.Sparrow },
        new("escape", EscapeCalm, EscapeTense, EscapeTempo, EscapeBeats, false, false, EscapeRiff, EscapeMelody, PerformEscape) { Whose = RiffOwner.Both },
        new("fortress", FortressCalm, FortressTense, FortressTempo, FortressBeats, false, false, FortressRiff, FortressMelody, PerformFortress) { Whose = RiffOwner.Eaglet },
        new("surface", SurfaceCalm, SurfaceTense, SurfaceTempo, SurfaceBeats, false, false, SurfaceRiff, SurfaceMelody, PerformSurface) { Whose = RiffOwner.Eaglet },
        new("haven", HavenCalm, HavenTense, HavenTempo, HavenBeats, false, false, HavenRiff, HavenMelody, PerformHaven) { Whose = RiffOwner.Eaglet },
        new(HavenLastName, HavenLastCalm, HavenLastTense, HavenLastTempo, HavenLastBeats, true, false, HavenLastRiff, HavenLastMelody, PerformHavenLast) { Whose = RiffOwner.Both },
        new(HavenClimbName, HavenClimbCalm, HavenClimbTense, HavenClimbTempo, HavenClimbBeats, false, true, HavenClimbRiff, HavenClimbMelody, PerformHavenClimb) { Whose = RiffOwner.Both },
        new("rescue", RescueCalm, RescueTense, RescueTempo, RescueBeats, true, false, RescueRiff, RescueMelody, PerformRescue) { Whose = RiffOwner.Both },

        // Act Three.
        new("carrier", CarrierCalm, CarrierTense, CarrierTempo, CarrierBeats, true, false, CarrierRiff, CarrierMelody, PerformCarrier) { Whose = RiffOwner.Sparrow },
        new("factory", FactoryCalm, FactoryTense, FactoryTempo, FactoryBeats, true, false, FactoryRiff, FactoryMelody, PerformFactory) { Whose = RiffOwner.Sparrow },
        new("command", CommandCalm, CommandTense, CommandTempo, CommandBeats, true, false, CommandRiff, CommandMelody, PerformCommand) { Whose = RiffOwner.Eaglet },
        new(YinName, YinCalm, YinTense, YinTempo, YinBeats, true, false, YinRiff, YinMelody, PerformYin) { Whose = RiffOwner.Sparrow },
        new(YangName, YangCalm, YangTense, YangTempo, YangBeats, true, false, YangRiff, YangMelody, PerformYang) { Whose = RiffOwner.Sparrow },
    ]);
}
