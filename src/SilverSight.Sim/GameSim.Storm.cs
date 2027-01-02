using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// A storm over the level: lightning on a rhythm, thunder after each flash, and a shot fired under the
// thunder heard by nobody (SHIPYARD; Gavin, 24 Dec 2026: "time to thunder rolls after lightning strikes,
// predictable timing that way, fun mechanic"). And what your handler says over the radio as you go.
public sealed partial class GameSim
{
    private double _stormSeenTo = -1.0;
    private bool[]? _cueSaid;
    private double[]? _cueDue;

    /// <summary>The cue said last and when it began, for whoever breaks in on it (<see cref="RadioCueDef.IntoLineBefore"/>).</summary>
    private int _cueLast = -1;
    private double _cueLastAt;

    /// <summary>True while thunder is rolling: a shot fired now is lost in it.</summary>
    public bool Thunder => Level.Def.Storm is StormDef storm && storm.ThunderAt(Seconds);

    /// <summary>True while a flash of lightning lights the sky.</summary>
    public bool LightningNow => Level.Def.Storm is StormDef storm && storm.FlashAt(Seconds);

    /// <summary>
    /// Seconds until the thunder of the last flash begins; 0 while it rolls or when none is on its way.
    /// What a player counts in their head, for a test or a bot to read.
    /// </summary>
    public float ThunderIn
    {
        get
        {
            if (Level.Def.Storm is not StormDef storm || storm.LastFlash(Seconds) is not (>= 0.0 and double flash))
            {
                return 0f;
            }

            double wait = flash + storm.ThunderDelaySeconds - Seconds;
            return wait > 0.0 ? (float)wait : 0f;
        }
    }

    /// <summary>How many of the player's shots somebody set against them has heard.</summary>
    public int ShotsHeard { get; private set; }

    /// <summary>Seconds left in which the flash and crack of an unhidden shot give the player's place away to a nest.</summary>
    public float ShotGiveAwayLeft { get; private set; }

    /// <summary>How long an unhidden shot gives the player's place away to a nest that can see it, in seconds. A first guess.</summary>
    public const float ShotGiveAwaySeconds = 4f;

    /// <summary>What the player is told when a shot of theirs is heard under a storm.</summary>
    public const string ShotHeardMessage = "YOUR SHOT WAS HEARD";

    /// <summary>A shot louder than this, unhidden, is one a nest notices, in metres. A silenced one is not.</summary>
    public const float GiveAwayAboveMetres = 15f;

    /// <summary>Reports each flash and each roll as it starts, for the view and the ear.</summary>
    private void StepStorm()
    {
        if (Level.Def.Storm is not StormDef storm)
        {
            return;
        }

        double flash = storm.LastFlash(Seconds);
        if (flash >= 0.0 && flash > _stormSeenTo)
        {
            _stormSeenTo = flash;
            _thunderDue = flash + storm.ThunderDelaySeconds;
            Events.Add(new SimEvent(SimEventKind.Lightning, -1, Player.Position, storm.FlashSeconds));
        }

        if (_thunderDue >= 0.0 && Seconds >= _thunderDue)
        {
            _thunderDue = -1.0;
            Events.Add(new SimEvent(SimEventKind.Thunder, -1, Player.Position, storm.ThunderSeconds));
        }
    }

    private double _thunderDue = -1.0;
    private double _cueQuietUntil;

    /// <summary>Seconds left clear after one radio cue before the next may be said. A first guess.</summary>
    public const float CueGapSeconds = 4f;

    /// <summary>How far a shot of the player's is heard just now: all the way, or as far as the thunder lets it.</summary>
    private float ShotNoiseNow(float metres)
    {
        if (Level.Def.Storm is not StormDef storm)
        {
            return metres;
        }

        if (storm.ThunderAt(Seconds))
        {
            return MathF.Min(metres, storm.MaskedNoiseMetres);
        }

        // In the open a loud one carries the length of the yard; a silenced one stays as quiet as it is.
        return metres > GiveAwayAboveMetres ? MathF.Max(metres, storm.LoudShotMetres) : metres;
    }

    /// <summary>
    /// A shot of the player's has made a noise. If anyone set against them is near enough to hear it, it
    /// is counted (<see cref="AvoidRule.Heard"/>); and a loud one gives their place away to the nests.
    /// </summary>
    private void NoteShotHeard(Vector3 at, float metres)
    {
        _shotCarried = MathF.Max(_shotCarried, metres);
        if (metres > GiveAwayAboveMetres)
        {
            ShotGiveAwayLeft = ShotGiveAwaySeconds;
            NoteLoudShot();
        }

        IReadOnlyList<GuardState> guards = Guards.All;
        for (int i = 0; i < guards.Count; i++)
        {
            FigureState body = Figures.States[guards[i].Figure];
            if (!body.IsDown && !body.Absent && Vector3.DistanceSquared(body.Position, at) <= metres * metres)
            {
                ShotsHeard++;
                if (Level.Def.Storm is { TellsOfShots: true })
                {
                    Messages.Add(ShotHeardMessage);
                }

                return;
            }
        }
    }

    /// <summary>Says each of the mission's radio cues once: on coming somewhere, or when someone goes down.</summary>
    private void StepRadioCues()
    {
        RadioCueDef[] cues = Level.Def.Mission?.Cues ?? [];
        if (cues.Length == 0 || PlayerDead)
        {
            return;
        }

        _cueSaid ??= new bool[cues.Length];
        string room = Player.Room >= 0 ? Level.Rooms[Player.Room].Def.Id : string.Empty;
        for (int i = 0; i < cues.Length; i++)
        {
            if (_cueSaid[i])
            {
                continue;
            }

            RadioCueDef cue = cues[i];
            if (cue.AfterSeconds > 0f && (cue.WhenDone ?? cue.OnlyAfter) is string waitsOn)
            {
                // Counted from the step its objective was first seen done, whoever else is on the air.
                _cueDue ??= new double[cues.Length];
                _cueDue[i] = _cueDue[i] == 0.0 && HasReached(waitsOn, cue.WhenDone is null ? 0 : cue.DoneCount) ? Seconds + cue.AfterSeconds : _cueDue[i];
                if (_cueDue[i] == 0.0 || Seconds < _cueDue[i])
                {
                    continue;
                }
            }

            bool inScene = cue.InScene is not null && Scene?.Id == cue.InScene && SceneSeconds >= cue.AfterSeconds;
            if (cue.InScene is not null && !inScene)
            {
                continue;
            }

            // Once a clock has run out with last words of its own, nothing else is said.
            bool lastWord = cue.WhenClockOut is string ranOut && ClockPhaseOf(ranOut) == ClockPhase.RanOut;
            if (lastWord ? cue.AfterSeconds > 0f && !ClockOutFor(cue.WhenClockOut!, cue.AfterSeconds) : cue.WhenClockOut is not null || LastWordsBeingSaid)
            {
                continue;
            }

            if (cue.IntoLineBefore > 0f && (i == 0 || i - 1 != _cueLast || Seconds < _cueLastAt + cue.IntoLineBefore))
            {
                continue;
            }

            int rank = Mission.RankOf(Difficulty.Name);
            if (rank < Mission.RankOf(cue.From) || (cue.Upto is string hardest && rank > Mission.RankOf(hardest)))
            {
                continue;
            }

            if (cue.InTime is bool wanted && wanted != (Mission.Stats.Seconds <= Level.Def.Mission!.TargetSeconds))
            {
                continue;
            }

            if ((cue.OnlyAfter is string first && Mission.StateOf(first) != ObjectiveState.Done) || (cue.AfterAsk is string favour && !AskSettled(favour)) || (cue.IfCutInOn is string on && !CutInOn(on)) || (cue.UnlessCutInOn is string off && CutInOn(off)) || (cue.WhenOnlyTheEndIsLeft && !Mission.OnlyLeft(ObjectiveKind.Taken)))
            {
                continue;
            }

            if (Seconds < _overhearsUntil && !lastWord && !inScene && !cue.CutsIn)
            {
                // The player is listening to something through the microphone: it can wait.
                continue;
            }

            // A loudspeaker doesn't wait for everything there is to be said, but it does let whoever is speaking finish.
            if ((lastWord && !LastWordsMayBeSaid()) || (cue.Loudspeaker ? SomebodyIsSpeaking(cues) : Seconds < _cueQuietUntil && !cue.CutsIn && !cue.Follows && !inScene && !lastWord))
            {
                continue;
            }

            bool inBox = cue.Box.Length == 4 && Player.Position.X >= cue.Box[0] && Player.Position.Z >= cue.Box[1] && Player.Position.X <= cue.Box[2] && Player.Position.Z <= cue.Box[3];
            bool now = lastWord || inScene || (cue.WhenClockLeft is string counting ? ClockPhaseOf(counting) == ClockPhase.Running && ClockLeft(counting) <= cue.ClockSeconds : cue.Follows ? i > 0 && _cueSaid[i - 1] : cue.WhenHelicopterDown is string fell ? HelicopterIndex(fell) is >= 0 and int down && HelicopterDoing(down) is HelicopterStage.Sinking or HelicopterStage.Down : cue.WhenPlaneRolls ? PlaneRolling : cue.WhenFallen ? FellBefore(cue.AfterSeconds) : cue.WhenHelicopterFights is string fights ? HelicopterIndex(fights) is >= 0 and int fighting && HelicopterDoing(fighting) == HelicopterStage.Attacking : cue.WhenHelicopter is string craft ? HelicopterIndex(craft) is >= 0 and int flight && HelicopterDoing(flight) != HelicopterStage.Waiting : cue.WhileHelicopter ? HelicopterWorthARocket : cue.WhenTaken is string picked ? IsTaken(picked) : cue.WhenRefusedAt.Length > 0 ? RefusedAt(cue.WhenRefusedAt) : cue.WhenHarmed ? Mission.Stats.CiviliansHarmed > 0 : cue.WhenDone is string finished ? HasReached(finished, cue.DoneCount) :cue.WhenDown is string who ? IsDown(who) : inBox || Array.IndexOf(cue.Rooms, room) >= 0);
            if (!now || Seconds < cue.NotBefore || (!cue.Seen && !Mission.RadioUp && cue.Voice is null))
            {
                continue;
            }

            _cueSaid[i] = true;
            if (lastWord)
            {
                // However late they began, it is not lost before they have been heard out.
                _failsAt = Math.Max(_failsAt, Seconds + AirSeconds(cue.Line.Length) + LastWordsBreathSeconds);
            }

            if (cue.LosesRadio)
            {
                Mission.LoseTheRadio();
            }

            if ((cue.Unless is string dealtWith && IsDown(dealtWith)) || NoLongerWanted(cue) || (cue.UnlessTaken is string taken && IsTaken(taken)) || (cue.UnlessPartyOut is int wave && IsPartyOut(wave)) || (cue.WhileQuiet && PursuitLoose))
            {
                continue;
            }

            for (int figure = 0; cue.Hides is string gone && figure < Level.Figures.Count; figure++)
            {
                if (Level.Figures[figure].Def.Id == gone)
                {
                    Figures.States[figure].Absent = true;
                }
            }

            if (cue.Line.Length == 0)
            {
                continue;
            }

            // Something noticed is put on screen as it stands; anything else is said over the radio.
            // (Behind nothing at all is in front of everybody.)
            _goesAfter = cue.Follows ? cues[i - 1].Line : cue.AtOnce ? string.Empty : null;
            _cutInAt = cue.AtOnce ? Seconds : _cutInAt;
            _cutsIn = cue.CutsIn ?Mission.RadioPrefix + cue.Line.ToUpperInvariant() : _cutsIn;
            Messages.Add(cue.Seen ? cue.Line.ToUpperInvariant() : (cue.Loudspeaker ? Mission.SpeakerPrefix : Mission.RadioPrefix) + cue.Line.ToUpperInvariant());

            _cueLast = i;
            _cueLastAt = Seconds;

            // One at a time, with a breath between: two said together would talk over each other.
            _cueQuietUntil = Seconds + (cue.Seen ? CueGapSeconds : MathF.Max(CueGapSeconds, ReadingSeconds(cue.Line.Length)));
            return;
        }
    }

    /// <summary>The least a line of the story stays up, the seconds before reading starts, the letters read in a second, and the most it stays. First guesses.</summary>
    public const float ReadLeastSeconds = 3.5f, ReadLeadSeconds = 1.5f, ReadLettersPerSecond = 14f, ReadMostSeconds = 12f;

    /// <summary>Seconds a line of the story takes to read: how long it stays on the screen, and how long before another may take its place.</summary>
    public static float ReadingSeconds(int letters) => Math.Clamp(ReadLeadSeconds + letters / ReadLettersPerSecond, ReadLeastSeconds, ReadMostSeconds);

    private double _clockOutAt;

    /// <summary>Whether a clock ran out at least so many seconds ago: counted from when it was first asked about after it had.</summary>
    private bool ClockOutFor(string clock, float seconds)
    {
        _clockOutAt = _clockOutAt == 0.0 && ClockPhaseOf(clock) == ClockPhase.RanOut ? Seconds : _clockOutAt;
        return _clockOutAt > 0.0 && Seconds - _clockOutAt >= seconds;
    }

    /// <summary>Whether an item, by id, is no longer lying where the level put it: taken, or lost.</summary>
    private bool IsTaken(string id)
    {
        for (int i = 0; i < Level.Def.Items.Count; i++)
        {
            if (Level.Def.Items[i].Id == id)
            {
                return Devices.ItemTaken[i];
            }
        }

        return false;
    }

    /// <summary>Whether a figure, by id, is down or not there at all.</summary>
    private bool IsDown(string id)
    {
        for (int i = 0; i < Level.Figures.Count; i++)
        {
            if (Level.Figures[i].Def.Id == id)
            {
                return Figures.States[i].IsDown;
            }
        }

        return true;
    }
}
