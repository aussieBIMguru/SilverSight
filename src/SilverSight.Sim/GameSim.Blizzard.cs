using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// A blizzard over the level (BlizzardDef; SUMMIT): on its rhythm the wind rises, then for a few seconds
// nobody out of doors sees past a few metres. The sim reports each as it starts, and holds the guards'
// and the marksmen's sight down for as long as it lasts.
public sealed partial class GameSim
{
    private double _warnedFor = -1.0, _whiteFor = -1.0;
    private bool _warnedInWords;

    /// <summary>What the screen says the first time the wind is heard rising.</summary>
    public const string WhiteoutComing = "THE WIND IS RISING: A WHITEOUT IS COMING";

    /// <summary>True while a whiteout is at its full: nobody out of doors sees far.</summary>
    public bool Whiteout => Level.Def.Blizzard is BlizzardDef blizzard && blizzard.WhiteAt(Seconds);

    /// <summary>How thick the view is just now, 0 to 1: for the picture and the ear.</summary>
    public float WhiteoutStrength => Level.Def.Blizzard is BlizzardDef blizzard ? blizzard.Strength(Seconds) : 0f;

    /// <summary>Seconds until the next whiteout begins; 0 while one is on, or where there is no blizzard.</summary>
    public float WhiteoutIn => Level.Def.Blizzard is BlizzardDef blizzard && !blizzard.WhiteAt(Seconds)
        ? (float)Math.Max(0.0, blizzard.NextStart(Seconds) - Seconds)
        : 0f;

    /// <summary>How far a guard sees at best with no whiteout on: as far as the level's haze allows.</summary>
    private float ClearAirSight => Level.Def.HazeMetres > 0f ? Level.Def.HazeMetres : float.MaxValue;

    /// <summary>Reports the wind rising and each whiteout as it closes in, and holds everyone's sight down while one lasts.</summary>
    private void StepBlizzard()
    {
        if (Level.Def.Blizzard is not BlizzardDef blizzard)
        {
            return;
        }

        bool white = blizzard.WhiteAt(Seconds);
        Guards.SightCapMetres = white ? blizzard.SightMetres : ClearAirSight;
        if (white)
        {
            double start = blizzard.LastStart(Seconds);
            if (start > _whiteFor)
            {
                _whiteFor = start;
                Events.Add(new SimEvent(SimEventKind.WhiteoutBegan, -1, Player.Position, blizzard.WhiteSeconds));
            }

            return;
        }

        double next = blizzard.NextStart(Seconds);
        if (next - Seconds <= blizzard.WarnSeconds && next > _warnedFor)
        {
            // Said once in words, the first time it matters to somebody out in it; after that the wind says it.
            if (!_warnedInWords && (blizzard.WarnsIndoors || Player.Room >= 0 && Level.Rooms[Player.Room].Def.OpenSky))
            {
                _warnedInWords = true;
                Messages.Add(WhiteoutComing);
            }

            _warnedFor = next;
            Events.Add(new SimEvent(SimEventKind.WhiteoutWarned, -1, Player.Position, (float)(next - Seconds)));
        }
    }
}
