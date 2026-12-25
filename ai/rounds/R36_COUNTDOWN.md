# R36: COUNTDOWN (stream B)

*25 Dec 2026 · Mission 16 · Unattended · Branch `r36-countdown` · Status: building*

## Where it stands (kept current: another session can finish from this)

Taken over from a session that was stopped part-way; everything it had was committed as it stood (`cbb2d92`).

| # | Point | State |
|---|---|---|
| 1 | Boards tell the truth | Written: `ClockBoardDef`, `GameSim.BoardShows`, `SetPieceView`, `Countdown.WholeOf`, `ClockWords`. Tests and stills to do |
| 2 | The clock is a threat | Numbers put in (`Countdown.People.cs`), a cap (`ClockDef.MostSeconds`). To be checked against the bot |
| 3 | Nobody behind a rising door | Written: `UnlockDef.WaveWhenUp`, `PartyDef.DoorUp`. Test to do |
| 4 | The escape | Written: `DestructDef`, the trench at 96 m, `Countdown.Escape.cs`, `ViewShake`, the destruct alarm. Bot's route, tests, clips, stills to do |
| 5 | Varrick's end | Written: `TurretDef`, `ReckoningDef`, `Countdown.VarrickEnd`. Tests and stills to do |

Left: build; refit the old tests; new tests; level files; clips; stills; `check`.
