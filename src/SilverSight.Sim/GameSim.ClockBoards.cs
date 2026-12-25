using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Boards on the walls that show a clock (ClockBoardDef, R36). Nothing is stepped: what a board reads is
// worked out from the clocks themselves when it is asked for, so it cannot fall out of step with them.
public sealed partial class GameSim
{
    /// <summary>What one of the mission's boards reads at this step.</summary>
    /// <param name="board">Its place in <see cref="MissionDef.Boards"/>.</param>
    public BoardReading BoardShows(int board)
    {
        ClockBoardDef[] boards = Level.Def.Mission?.Boards ?? [];
        ClockDef[] clocks = Level.Def.Mission?.Clocks ?? [];
        if (board < 0 || board >= boards.Length)
        {
            return new BoardReading(0, -1, false);
        }

        // The running one with least left, as the top of the screen has it; or the last that has stopped.
        int shown = -1, settled = -1, first = -1;
        for (int i = 0; i < clocks.Length; i++)
        {
            if (Array.IndexOf(boards[board].Clocks, clocks[i].Id) < 0)
            {
                continue;
            }

            first = first < 0 ? i : first;
            ClockPhase phase = _clockPhase is null ? ClockPhase.Waiting : _clockPhase[i];
            if (phase == ClockPhase.Running && (shown < 0 || _clockLeft![i] < _clockLeft[shown]))
            {
                shown = i;
            }
            else if (phase is ClockPhase.Stopped or ClockPhase.RanOut)
            {
                settled = i;
            }
        }

        if (shown >= 0)
        {
            return new BoardReading(Countdown.WholeOf(_clockLeft![shown]), shown, true);
        }

        if (settled >= 0)
        {
            return new BoardReading(Countdown.WholeOf(_clockLeft![settled]), settled, false);
        }

        // Nothing started yet: what the first of its clocks will start with.
        return first < 0 ? new BoardReading(0, -1, false) : new BoardReading(Countdown.WholeOf(clocks[first].StartFor(Mission.Rank)), -1, false);
    }
}
