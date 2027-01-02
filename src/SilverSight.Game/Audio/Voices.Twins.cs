using SilverSight.Sim.World;

namespace SilverSight.Game.Audio;

// What the twins have to say (HOTEL, R70), and what Eagle says of the lights.
public static partial class Voices
{
    /// <summary>Everything in a mission's fight with the twins that is said aloud, each line in the voice of whoever says it.</summary>
    private static void AddTwins(List<VoiceLine> lines, TwinsDef twins)
    {
        TwinLine[] said =
        [
            .. twins.Greeting, .. twins.Between, .. twins.Beaten, .. twins.Farewell,
            .. twins.YinQuips.Concat(twins.YinCharges).Select(text => new TwinLine(false, text)),
            .. twins.YangQuips.Concat(twins.YangCharges).Select(text => new TwinLine(true, text)),
        ];
        foreach ((string voice, string text) in said.Select(line => (line.Yang ? YangVoice : YinVoice, line.Text))
            .Concat(((string[])[twins.DarkRadio, twins.LightsRadio]).Where(text => text.Length > 0).Select(text => (EagleRadio, text))))
        {
            if (!lines.Exists(line => line.Voice == voice && KeyOf(line.Text) == KeyOf(text)))
            {
                lines.Add(new VoiceLine(voice, text, false));
            }
        }
    }
}
