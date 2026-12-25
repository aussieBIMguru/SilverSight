namespace SilverSight.Sim.World;

/// <summary>
/// A count of seconds as a voice would say it (R36): "two minutes", "ninety seconds", "ten seconds".
/// What a clock's announcements are made from (<see cref="ClockDef.StartSay"/>), so that the words are
/// the clock's own number and nobody has to keep a written line in step with it.
/// </summary>
public static class ClockWords
{
    private static readonly string[] Small =
    [
        "no", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven", "twelve", "thirteen", "fourteen", "fifteen",
        "sixteen", "seventeen", "eighteen", "nineteen",
    ];

    private static readonly string[] Tens = ["", "", "twenty", "thirty", "forty", "fifty", "sixty", "seventy", "eighty", "ninety"];

    /// <summary>A whole number from 0 to 999 in words.</summary>
    public static string Number(int value)
    {
        value = Math.Clamp(value, 0, 999);
        if (value >= 100)
        {
            return Small[value / 100] + " hundred" + (value % 100 > 0 ? " and " + Number(value % 100) : string.Empty);
        }

        return value < 20 ? Small[value] : Tens[value / 10] + (value % 10 > 0 ? " " + Small[value % 10] : string.Empty);
    }

    /// <summary>
    /// Seconds as they are said: whole minutes as minutes ("two minutes"), anything under two minutes
    /// as seconds ("ninety seconds"), and the rest as both ("two minutes thirty seconds"). The number is
    /// the one every display shows for it (<see cref="Countdown.WholeOf"/>).
    /// </summary>
    public static string Of(float seconds)
    {
        int whole = Countdown.WholeOf(seconds), minutes = whole / 60, rest = whole % 60;
        if (minutes >= 1 && rest == 0)
        {
            return Number(minutes) + (minutes == 1 ? " minute" : " minutes");
        }

        return whole < 120 ? Number(whole) + (whole == 1 ? " second" : " seconds") : $"{Number(minutes)} minutes {Number(rest)} seconds";
    }

    /// <summary>The seconds a phrase made by <see cref="Of"/> stands for, or −1 if it is not one: for checking what was said against what was shown.</summary>
    public static int SecondsIn(string phrase)
    {
        for (int whole = 0; whole <= 999; whole++)
        {
            if (string.Equals(Of(whole), phrase, StringComparison.OrdinalIgnoreCase))
            {
                return whole;
            }
        }

        return -1;
    }
}
