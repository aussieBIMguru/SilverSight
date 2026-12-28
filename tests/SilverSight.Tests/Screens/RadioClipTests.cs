using SilverSight.Game.Audio;
using SilverSight.Game.Screens;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Screens;

/// <summary>
/// Whatever is said over a radio is heard, and not only read. Gavin, of SUBWAY (28 Dec 2026): "i couldnt
/// hear a few of the lines near the end from the good guys just subtitles". Quill's clips were there, but
/// his voice was not one of those looked through on somebody else's mission.
/// </summary>
public sealed class RadioClipTests
{
    [Fact]
    public void EveryRadioLine_OfEveryMission_FindsItsClip()
    {
        string folder = Voices.FindFolder()!;
        bool OnDisk(string clip) => File.Exists(Path.Combine(folder, clip + ".wav"));
        List<string> silent = [];
        int heard = 0;
        Assert.True(Cases.ActTwo.Select(entry => Cases.MissionOf(entry, null)?.Course?.Lines.Count() ?? 0).Max() >= 20, "TRIAL's lines are not being looked at.");
        foreach (CaseEntry entry in Cases.Campaign.Concat(Cases.ActTwo))
        {
            if (Cases.MissionOf(entry, null) is not MissionDef mission)
            {
                continue;
            }

            IEnumerable<(string Line, string? Voice)> cues = mission.Cues.Where(cue => !cue.Seen && cue.Line.Length > 0).Select(cue => (cue.Line, cue.Voice));
            IEnumerable<(string Line, string? Voice)> done = mission.Objectives.Where(objective => !string.IsNullOrEmpty(objective.Radio)).Select(objective => (objective.Radio!, (string?)null));
            IEnumerable<(string Line, string? Voice)> course = (mission.Course?.Lines ?? []).Select(line => (line, (string?)null));
            foreach ((string line, string? voice) in cues.Concat(done).Concat(course))
            {
                string clip = Voices.RadioClip(mission, line.ToUpperInvariant(), OnDisk);
                bool right = OnDisk(clip) && (voice is null || clip == Voices.Name(voice, line));
                heard += right ? 1 : 0;
                if (!right)
                {
                    silent.Add($"{entry.Title}: {line} ({clip})");
                }
            }
        }

        Assert.True(silent.Count == 0, string.Join(Environment.NewLine, silent));
        Assert.True(heard > 100, $"Only {heard} lines were looked at.");
    }
}