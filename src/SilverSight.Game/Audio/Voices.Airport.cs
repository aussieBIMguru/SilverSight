using SilverSight.Sim.Actors;
using SilverSight.Sim.World;

namespace SilverSight.Game.Audio;

// Who says what at customs and in a hunt through a crowd (AIRPORT, R51).
public static partial class Voices
{
    /// <summary>
    /// What is said to a player held at gunpoint (<see cref="CaptureDef"/>), by whoever runs from them afterwards (<see cref="FugitiveDef"/>), by whoever
    /// fights beside them (<see cref="PartnerDef"/>) and on the run to a plane (<see cref="RampDef"/>): each in the voice of the figure who says it.
    /// </summary>
    private static void AddCaptureAndPartner(List<VoiceLine> lines, LevelDef level)
    {
        void Add(string? who, IEnumerable<string> said)
        {
            int figure = level.Figures.ToList().FindIndex(one => one.Id == who);
            string voice = figure < 0 ? RadioOf(level.Mission) : OfFigure(level.Figures[figure].Id, level.Figures[figure].Outfit, SpeakerIn(level, figure));
            foreach (string text in said)
            {
                if (text.Length > 0 && !lines.Exists(line => line.Voice == voice && KeyOf(line.Text) == KeyOf(text)))
                {
                    lines.Add(new VoiceLine(voice, text, false));
                }
            }
        }

        MissionDef? mission = level.Mission;
        TakenLine[] scenes = [.. mission?.Capture?.Lines ?? [], .. (mission?.Fugitive?.Runs ?? []).SelectMany(run => run.Lines), .. mission?.Ramp?.RunLines ?? []];
        foreach (TakenLine line in scenes.Where(line => !line.Seen))
        {
            Add(line.InEar ? null : line.Who, [line.Text]);
        }

        if (mission?.Partner is PartnerDef partner)
        {
            Add(partner.Who, partner.Jobs.SelectMany(job => job.Stopped.Append(job.Call)).Append(partner.End?.Line ?? string.Empty).Append(partner.End?.CutShort ?? string.Empty));
        }
    }

    /// <summary>The number a figure's lines are spoken under: a guard's place among the guards, or below zero for anybody else.</summary>
    private static int SpeakerIn(LevelDef level, int figure) =>
        level.Figures[figure].Guard is null ? People.SpeakerOf(figure) : level.Figures.Take(figure).Count(one => one.Guard is not null);

    /// <summary>
    /// What is said at customs (<see cref="ScreeningDef"/>) and to and by whoever is wanted (<see cref="HuntDef"/>), each in that
    /// figure's own voice. Any of security may be the one who catches the player, so every one of them has that line.
    /// </summary>
    private static void AddCustomsAndHunt(List<VoiceLine> lines, LevelDef level)
    {
        void Add(string who, bool shout, params string[] said)
        {
            int figure = level.Figures.ToList().FindIndex(one => one.Id == who);
            if (figure < 0)
            {
                return;
            }

            string voice = OfFigure(who, level.Figures[figure].Outfit, People.SpeakerOf(figure));
            foreach (string text in said)
            {
                if (text.Length > 0 && !lines.Exists(line => line.Voice == voice && KeyOf(line.Text) == KeyOf(text)))
                {
                    lines.Add(new VoiceLine(voice, text, shout));
                }
            }
        }

        if (level.Mission?.Screening is ScreeningDef customs)
        {
            Add(customs.Officer, false, [customs.ThroughLine, .. customs.StopLines]);
            Add(customs.Greeter, false, customs.GreetLine);
        }

        if (level.Mission?.Hunt is HuntDef hunt)
        {
            foreach (WantedDef wanted in hunt.Wanted)
            {
                Add(wanted.Officers.Length > 0 ? wanted.Officers[0] : string.Empty, false, wanted.Line);
                foreach (string who in wanted.Candidates)
                {
                    Add(who, false, wanted.Reply);
                }
            }

            foreach (string who in hunt.Wanted[^1].Candidates)
            {
                Add(who, true, hunt.Runner?.Shout ?? string.Empty);
            }

            foreach (string guard in hunt.Security)
            {
                Add(guard, false, hunt.CaughtLine);
            }
        }
    }
}
