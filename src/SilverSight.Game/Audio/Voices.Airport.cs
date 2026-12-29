using SilverSight.Sim.Actors;
using SilverSight.Sim.World;

namespace SilverSight.Game.Audio;

// Who says what at customs and in a hunt through a crowd (AIRPORT, R51).
public static partial class Voices
{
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
