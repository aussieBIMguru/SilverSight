# SilverSight: Kickoff

*22 Dec 2026. The order of the rounds, and how to start each one. Claude Code runs in PowerShell in the repo folder on Gavin's PC.*

## Starting a round

```powershell
claude --model fable --permission-mode auto -n r5 "Read ai/KICKOFF.md and start R5."
```

Change the number, the name and the model to match the table. If a limit stops it, `claude --resume r5` and say "carry on".

## The rounds

**Gavin has since played every mission, and the game is complete.** "Waiting for Gavin" in a row below is what was true when that round was built.

| Round | What | Model | Before it starts |
|---|---|---|---|
| R1 to R4 | Skeleton, rooms, light, guns and HUD | | Done |
| **[R5](rounds/R5_GUARDS_NOTICE.md)** | Guards that notice, react and give up; the night rig | Fable | Closed 23 Dec; played, "ok for now" |
| **[R6](rounds/R6_GUARDS_FIGHT.md)** | Guards that fight | Fable | Closed 23 Dec; played, "ok for now" |
| **[R7](rounds/R7_DEVICES_DOORS.md)** | Doors, keys, glass, cameras, spotlights | Fable | Closed 23 Dec; played, "ok for now" |
| **[R8](rounds/R8_DEVICES_GADGETS.md)** | Terminals, safes, planting, explosions, lasers | Fable | Closed 23 Dec; played, "ok for now" |
| **[R9](rounds/R9_ARSENAL.md)** | Knife, shotgun, grenades, pickups, gamepad | Fable | Closed 23 Dec; played, "ok for now" |
| **[R10](rounds/R10_ENGINE_PROOF.md)** | Review, the `all` bay, speed, sign-off | Fable | Built 23 Dec; **waiting for Gavin to play it and sign off the engine** |
| **[R11](rounds/R11_DESIGNER.md)** | Level designer | Fable | Built 23 Dec without the sign-off, this once (D-120); never used, and taken out in R60 |
| **[R12](rounds/R12_MISSION_LOOP.md)** | Mission loop: objectives, wrist computer, results, hostages (M7); more looks and types of people, planned from the campaign ([`LOOKS.md`](LOOKS.md)) | Fable | Built 23 Dec without the sign-off, this once (D-120); **waiting for Gavin to play it** |
| **[R13](rounds/R13_BARRACKS.md)** | Mission 1: BARRACKS (M8). Option A, built after eight staged questions | Fable | Built 23 Dec 2026; **waiting for Gavin to play it** |
| **[R14](rounds/R14_FRONT_END.md)** | Front end: credits, the spy, title, files, clearance, cases, dossier, death, report (the screens of M9) | Fable | **Building**, started 23 Dec on Gavin's word (D-124); P0 first, then stop to show him a page |
| [R15](rounds/R15_PLATFORM.md) | Halcyon Platform rebuilt to Gavin's map: a real level outside the twelve | | Built 23 Dec 2026; play-test |
| **[R16](rounds/R16_TRAIN.md)** | Mission 2: TRAIN (M10). Option A, fourteen carriages, built after eight staged questions | Fable | Built 24 Dec 2026; **waiting for Gavin to play it** |
| **[R17](rounds/R17_VIENNA.md)** | Mission 3: VIENNA (M10 ◆). Layout A, as a base level, in one night with R18 and R19 (D-144) | Fable | Built 24 Dec 2026, reviewed twice; **waiting for Gavin to play it** |
| **[R18](rounds/R18_SAFEHOUSE.md)** | Mission 4: SAFEHOUSE (M10). Two alternating stairwells, bars, charges, three waves. Built by a parallel session | Fable | Built 24 Dec 2026, reviewed; **waiting for Gavin to play it** |
| **[R19](rounds/R19_EMBASSY.md)** | Mission 5: EMBASSY (M10). The residence, a guest's cover, three ways up. Built by a parallel session | Fable | Built 24 Dec 2026, reviewed; **waiting for Gavin to play it** |
| **[R20](rounds/R20_BADGES.md)** | Mission badges; dossier pages that turn; notes that fit (from Gavin's play of 24 Dec) | Fable | Built 24 Dec 2026; **waiting for Gavin to look** |
| **[R21](rounds/R21_ARCHIVE.md)** | Mission 6: ARCHIVE (M11). The Registry's house over its stacks; colleagues who catch, not shoot | Fable | Built 24 Dec 2026 as a base level; **waiting for Gavin to play it** |
| **[R22](rounds/R22_STORY.md)** | THE STORY: a dossier on the desk that grows with play | Fable | Built 24 Dec 2026; **waiting for Gavin to read it** |
| **[R23](rounds/R23_SHIPYARD.md)** | Mission 7: SHIPYARD (M11). The long quay, nests, thunder | Fable | Built 24 Dec 2026 as a base level; **waiting for Gavin to play it** |
| **[R24](rounds/R24_JUNGLE.md)** | Mission 8: JUNGLE (M11 ◆). The river, the gate, the commandos | Fable | Built 24 Dec 2026 as a base level; **waiting for Gavin to play it** |
| **[R25](rounds/R25_PRISON.md)** | Mission 9: PRISON. A break-out up three floors | Fable | Played by Gavin 25 Dec 2026; his notes done (a quiet way to the gear), waiting for him to play again |
| **[R26](rounds/R26_SUMMIT.md)** | Mission 10: SUMMIT. One road up a mountain in a blizzard, to Ellery | Fable | Played by Gavin 25 Dec 2026; his notes done (fewer men, pairs, a rifle left), waiting for him to play again |
| **[R27](rounds/R27_TOWER.md)** | Mission 11: TOWER (new). Roof down to the street; the campaign becomes fourteen | Fable | Played by Gavin 25 Dec 2026; his notes done (more men, beams and a camera on the strongroom), waiting for him to play again |
| **[R28](rounds/R28_CAVES.md)** | Mission 12: CAVES (new). Beach, sea cave, caverns, the base's back door | Fable | Played by Gavin 25 Dec 2026; his notes done (the garrison eased), waiting for him to play again |
| **[R29](rounds/R29_REVIEW.md)** | Hostile review of SHIPYARD, JUNGLE, PRISON, SUMMIT, TOWER and CAVES: one general pass, then each level | Fable | Done 25 Dec 2026. Gavin played PRISON, TOWER, SUMMIT, JUNGLE and CAVES the same day and his notes are done (each level's round file, "Feedback"; D-173 to D-179); **waiting for him to play them again** |
| **[R30](rounds/R30_LAIR.md)** | Mission 15: LAIR ◆. Beside the monorail to Corvane | Fable | Built 25 Dec 2026 as a base level and merged; reviewed and fixed in [R34](rounds/R34_LAIR.md); unplayed |
| **[R31](rounds/R31_COUNTDOWN.md)** | Mission 16: COUNTDOWN ◆. Down the silo against the clock; Varrick | Fable | Built 25 Dec 2026 as a base level and merged; reviewed and fixed in [R34](rounds/R34_COUNTDOWN.md); unplayed |
| **[R32](rounds/R32_WORKSHOP.md)** | Mission 10: WORKSHOP (new). A siege held with Quill's gadgets | Fable | Built 25 Dec 2026 as a base level and merged; reviewed and fixed in [R34](rounds/R34_WORKSHOP.md); unplayed |
| **[R33](rounds/R33_FREIGHTER.md)** | Mission 13: FREIGHTER (new). A ship in a storm, bow to bridge; the campaign becomes sixteen | Fable | Built 25 Dec 2026 as a base level and merged; reviewed and fixed in [R34](rounds/R34_FREIGHTER.md); unplayed |
| **R34** | Merge and wire the four (done: sixteen cases, fixed save ids, the story's choices saved); a hostile review and fix pass of each (`rounds/R34_<LEVEL>.md`) | Fable | Done 25 Dec 2026: all four reviewed, fixed and merged. Unplayed; nothing seen moving or heard; waiting for Gavin to play |
| **[R35](rounds/R35_ARMOURY.md)** | Guns (Krieg SMG, Opus Magnum), pickups that look like what they are, the score, dossier pictures and briefings, the pause menu | Fable | Built and merged 25 Dec 2026; nothing heard; waiting for Gavin to play |
| **[R36](rounds/R36_FINALE.md)** | LAIR's ride and duel, COUNTDOWN's clock and escape, the ending, PLATFORM as a bonus | Fable, then Opus | Built and merged 26 Dec 2026; waiting for Gavin to play |
| **[R37](rounds/R37_CREDITS.md)** | The closing credits: a 007-style reel cut to its own music | Opus | Built 26 Dec 2026; Gavin has watched it and loved it |
| **[R38](rounds/R38_RELEASE.md)** | The public release: README, licences, installer, icon | Opus | Built 26 Dec 2026 |
| **[R39](rounds/R39_GUARD_SENSE.md)** | How guards react (alertness, head shots, bodies), from Gavin's notes and answers | Opus | Built 27 Dec 2026; Gavin: "that worked perfectly". Before Act Two's levels, so they are balanced once |

### Act Two

Planned 27 Dec 2026 ([`ACT2.md`](ACT2.md), [`ACT2_STORY.md`](ACT2_STORY.md)). Read both before any of these. Gavin settled the open questions for R40 to R44 the same day, so they can run unattended.

| Round | What | Model | Before it starts |
|---|---|---|---|
| **[R40](rounds/R40_ARMOURY_TWO.md)** | The Crimson 8, the suitcase gun, the Special button, trip bombs, flashbang, stun, smoke; the window ambush; Eaglet's riff | Opus (Gavin, 27 Dec 2026) | Done 27 Dec 2026; played by Gavin. The riff in use (*surge*) was written from his notes and he hasn't heard it yet |
| **[R41](rounds/R41_SIEGE.md)** | Act Two 1: SIEGE ◆. The Registry, roof to stacks and out | Opus (Gavin, 27 Dec 2026) | Done 27 Dec 2026; played and passed by Gavin |
| **[R42](rounds/R42_STREETS.md)** | Act Two 2: STREETS ◆. A run through the city to a helicopter | Opus | Done 28 Dec 2026; played and passed by Gavin |
| **[R43](rounds/R43_RAID.md)** | Act Two 3: RAID ◆. Loading dock, lift control, the lift, vault, roof | Opus | Done 28 Dec 2026; played by Gavin, his five points dealt with |
| **[R44](rounds/R44_CHAMBERS.md)** | Act Two 4: CHAMBERS ◆. The council, in the dark | Fable | Done 28 Dec 2026; played and passed by Gavin |
| **[R45](rounds/R45_ACT_TWO_DESK.md)** | Act Two on the desk behind a switch (**done for the first four**); the first four reviewed together | Opus | The review is still to do; Gavin went on to SUBWAY first (D-350) |
| **[R46](rounds/R46_SUBWAY.md)** | Act Two 5: SUBWAY ◆. Between the trains to Quill's door | Opus | Built 28 Dec 2026, reviewed twice; played and passed by Gavin |
| **[R47](rounds/R47_TRIAL.md)** | Act Two 6: TRIAL ◆. Quill's three tests, then a rescue back through them | Opus | Built 28 Dec 2026 to Gavin's own brief, reviewed twice; played and passed by Gavin |
| **[R48](rounds/R48_QUARRY.md)** | Act Two 7: QUARRY ◆. Down unseen, the relay, and back up under helicopters | Opus | Built 28 Dec 2026, reviewed three times; played, changed to his feedback and passed by Gavin |
| **[R49](rounds/R49_MANSION.md)** | Act Two 8: MANSION ◆. Snipers, gardens, down through the house | Opus | Built, reviewed, reworked to three lots of his feedback, and passed by Gavin (29 Dec 2026) |
| **[R50](rounds/R50_UNDERWORKS.md)** | Act Two 9: UNDERWORKS ◆. Caves, a shelter, and Sparrow | Opus | Built 29 Dec 2026 to Gavin's own brief, reviewed, and played twice ("awesome"); the timed copy he then asked for is in, not yet played |
| **[R51](rounds/R51_AIRPORT.md)** | Act Two 10: AIRPORT ◆. Customs, a crowd, and a plane that won't wait | Opus | Built 29 Dec 2026 to Gavin's own brief, reviewed twice and played ("near perfect"); his three points are in, not yet played |
| **[R52](rounds/R52_PLANE.md)** | Act Two 11: PLANE ◆. Through the hold unseen, three bays of seats, a side door, and nobody flying it | Opus | Built 29 Dec 2026 to Gavin's own brief, reviewed twice, and passed by him ("great yes thats done") |
| **[R53](rounds/R53_RETREAT.md)** | Act Two 12: RETREAT ◆. A holiday as Sparrow, cut short, and a handshake | Opus | Built 29 Dec 2026 to Gavin's own brief, unattended, and reviewed twice; played by him, his nine points done, those not yet played |
| **[R54](rounds/R54_ESCAPE.md)** | Act Two 13: ESCAPE ◆ (planned as CELLS). A cell, a voice, a castle in the snow, a snowmobile | Opus | Built 30 Dec 2026 to Gavin's own brief, unattended, and reviewed twice; played by him ("generally amazing") |
| **[R55](rounds/R55_FORTRESS.md)** | Act Two 14: FORTRESS ◆ (planned as BASE). Terraces and drone guns, a villa in the dark, a laboratory, and back to the boat | Opus | Built 30 Dec 2026 to Gavin's own brief, unattended, and reviewed twice; played by him once ("generally decent"), and his eleven points dealt with since |
| **[R56](rounds/R56_SURFACE.md)** | Act Two 15: SURFACE ◆. A snowfield, three outposts in any order, helicopters through the ice, and the bunker's doors | Opus | Closed 30 Dec 2026: built to Gavin's own brief, reviewed, and passed by Gavin |
| **[R57](rounds/R57_HAVEN.md)** | Act Two 16, the last: HAVEN ◆. Down to three missiles, Stroud, and out before one comes back | Opus | Built 30 Dec 2026 to Gavin's own brief, unattended, and reviewed twice; played by him ("otherwise, perfect"), and his five points dealt with since |
| **[R58](rounds/R58_RESCUE.md)** | Act Two's bonus: RESCUE ◆ (planned as FLEDGLING). ESCAPE through Sparrow's eyes | Opus | Built 31 Dec 2026 to Gavin's own brief, unattended, and reviewed twice; played and passed by him ("that plays very well") |
| **[R59](rounds/R59_EPILOGUE.md)** | Act Two's ending ◆ (the news, the workshop, the promotion, the table) and the second credits ◆ | Opus | Built 31 Dec 2026 to Gavin's own brief, unattended; passed by him |
| **[R60](rounds/R60_DESIGNER.md)** | The level designer comes out | Opus | Closed 31 Dec 2026, unattended. A player's own levels are still read |
| **[R61](rounds/R61_RELEASE.md)** | Release 2.0.0: last fixes, a new licence, the README and the installer | Opus | Closed 31 Dec 2026, unattended. Pushing and publishing are Gavin's |
| **[R62](rounds/R62_ARMOURY_THREE.md)** | Act Three's armoury: six weapons, helmets that stop a round, guards with swords, six new looks, in `--bay proving` | Opus | Built 1 Jan 2027, unattended; Gavin is to play it |
| **[R63](rounds/R63_STEALTH_THREE.md)** | Stealth and favours: what guards newly notice, dragging bodies (all three acts), favours called in, the drone tank, grapples, the radio spoofer and the distance microphone | Opus | Built 1 Jan 2027, unattended; Gavin is to play it |
| **[R64](rounds/R64_SWIMMING.md)** | Swimming, last of the three | Opus | Built 1 Jan 2027, unattended; Gavin is to play it |
| **[R65](rounds/R65_ACT_THREE_DESK.md)** | Act Three's dossier: the third tab, loose papers and then the cockpit, orders as notes between the two, its story folder and wanted pages | Opus | Built 1 Jan 2027; Gavin is to look at it |
| **[R66](rounds/R66_CARRIER.md)** | CARRIER, Act Three's first mission | Opus | Built and reviewed 1 Jan 2027; played twice ("pretty perfect"), and what Gavin said acted on |
| **[R67](rounds/R67_FACTORY.md)** | FACTORY, Act Three's second mission | Opus | Built and reviewed 2 Jan 2027, unattended; played by Gavin the same day ("BRILLIANT"), feedback done |
| **[R68](rounds/R68_ACHIEVEMENTS.md)** | Achievements: Gavin's list, an icon for each, a slip that comes up when one is earned, and a page to read them on | Opus | Started 2 Jan 2027, unattended |
| **[R69](rounds/R69_COMMAND.md)** | COMMAND, Act Three's third mission | Opus | Done 2 Jan 2027, to Gavin's own brief, unattended. Played: "FAN.TAS.TIC!" |
| **[R70](rounds/R70_HOTEL.md)** | HOTEL, Act Three's fourth mission | Opus | Building, from 2 Jan 2027, unattended; the twins are shown to Gavin first |
| R71 on | Act Three's other missions, VILLAGE first, each to Gavin's own brief: [`ACT3.md`](ACT3.md) | | |

The model is a suggestion: Fable for design-heavy rounds, Opus for the rest. Either can do any of them.

Every level has a one-word code name (D-134). Before starting any round, check `ai/` for files another session has added (`workflows/ROUND_START.md`, step 0).

## Rules for every round

- **First, commit any documents waiting in the working tree** as their own commit.
- Follow `ai/workflows/ROUND_START.md`, then the round file, then `ROUND_END.md`. If the round is already partly done, resume from its progress log.
- After every phase: `.\dev.ps1 check` passes, you've opened the pictures and looked at them, the progress log is current, and the work is committed on `develop`. Never push.
- Unattended means don't wait for answers: take the default, log it in `ai/DECISIONS.md`, carry on.
- If a tool or command is refused, don't work around it. Do what you can without it and say so in the handover.
- If the same problem beats you twice, stub it with `TODO(R<n>)`, log it, move on.
- Smoke runs are approved, including ones that take focus. Don't send real key presses.
- **Stop when the round is closed.** Don't start the next one unless Gavin's prompt names it.
- No missions, story or menus before R10 is signed off.
