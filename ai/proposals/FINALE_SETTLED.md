# LAIR, COUNTDOWN, WORKSHOP and FREIGHTER: what was settled

*25 Dec 2026. Gavin's answers to four sets of staged questions on `FINALE_OPTIONS.md`. Where this differs from that file, this wins. The campaign is now sixteen missions.*

## The order now

| # | Code name | Round | |
|---|---|---|---|
| 9 | PRISON | R25 | built |
| **10** | **WORKSHOP** | **R32** | **new** |
| 11 | SUMMIT | R26 | built (was 10) |
| 12 | TOWER | R27 | built (was 11) |
| **13** | **FREIGHTER** | **R33** | **new** |
| 14 | CAVES | R28 | built (was 12) |
| **15** | **LAIR ◆** | **R30** | new (was 13) |
| **16** | **COUNTDOWN ◆** | **R31** | new (was 14) |

No further bonus mission for now ("None for now"); the oil rig stays as the bonus `STORY.md` §9 already has. BORDER, OPERA and LODGINGS were not chosen and are in the backlog.

Build: all four at once, by four sessions in git worktrees, unattended, as base levels; then a hostile review of each, as the last eight had.

## LAIR (mission 15 ◆, R30)

| Question | Answer |
|---|---|
| Layout | "A, with a ride at the end": the line (lava tubes, the works, the living quarters, walked beside the monorail, a card and a blast door ending each stretch), then a short monorail ride across the open crater to Varrick's dining room |
| Corvane | "Talk on the ride, duel in the room": his car runs alongside yours across the crater and he makes his offer from it; nobody shoots unless you do. Then a duel in the dining room and the two galleries over it: about three times a guard's health, always moving, never in the open, no helpers |
| Who holds it | Varrick's own people: staff in grey boiler suits and hard hats in the tubes and works; stewards and a house guard in the quarters |
| The works car and the Tie Clip | A works car runs the line every 40 s: cover while it stands at a platform, death on the rail when it comes. The Tie Clip blows one blast door without its card, once, blue or amber; never the red |
| Technicians (Secret) | "Scattered, one a stretch": one in the tubes, two in the works, one in the quarters, each locked in a side room |

Taken as defaults, not asked again: the offer can be missed by shooting first; lowering your gun after the fight spares him and nothing on screen says so; either way "beat Corvane" counts. The red card opens the platform the ride leaves from. It starts behind CAVES's back door and ends at the lift to the silo.

Objectives (CAMPAIGN): Agent: find a red card; beat Corvane. Secret adds: free the launch technicians. Covert adds: plant charges on the reactor pumps.

## COUNTDOWN (mission 16 ◆, R31)

| Question | Answer |
|---|---|
| Layout | A, down the silo: from the control room down round the missile, a terminal on each of three gantries, to Varrick in the blast pit; out by the flame trench to the sea and the boat |
| The clock | "Each terminal buys time": a short clock to the first terminal; working each one adds the time to reach the next; the third stops the count. Run out and the missile goes and the mission fails |
| Varrick | "Behind glass; break his shutters": he does not fight. An armoured booth, a microphone, never quiet; his last guards do the shooting. Four junction boxes round the pit work the shutters: break them under fire and the booth opens. Then the telephone, and the floor goes |
| The escape | Everyone runs the flame trench to the boat as the roof comes in. On Covert Agent a second clock of 90 seconds runs; on Agent and Secret Agent the same run has no clock |
| Gifts and the wipe | As drafted. Ellery alive: her code adds two minutes. Corvane spared: the blast door across the west service stair stands open with a hat beside it. The wipe (Secret) is 20 s at a terminal in the computer hall off the control room, while the clock runs |

Claude's first guesses for the clock, to be played: Agent 4:00 to the first terminal and +3:00 for each; Secret Agent 3:00 and +2:30; Covert Agent 2:30 and +2:00. On Agent it should never be the reason anyone loses (CAMPAIGN).

Objectives (CAMPAIGN): Agent: stop the launch; beat Varrick. Secret adds: wipe the launch computers. Covert adds: escape before the lair blows.

## WORKSHOP (mission 10, R32, new)

Gavin chose it to fill the join after PRISON: mission 11's folder is an exercise book with Quill and Marsh writing in it, and nothing showed them joining you, nor who says Ellery is on the mountain.

| Question | Answer |
|---|---|
| Who, and how it plays | "Contractors; a siege with traps": Ellery's contractors in black, the night after the break-out. Hold Quill's workshop in a railway arch in waves while he packs, as SAFEHOUSE was held, with his half-built gadgets on the benches as traps you set. Marsh arrives with the car and says where Ellery has gone |

Objectives (Claude's, for Gavin to check): Agent: hold the arch until Quill has packed; get out to the car. Secret adds: fetch Marsh's envelope from the signal cabin across the yard, between waves. Covert adds: lose no ground (nobody of theirs gets inside the arch).

## FREIGHTER (mission 13, R33, new)

Gavin chose it to fill the join after TOWER: TOWER ends with "an island" and CAVES begins on its beach. The Barnacle planted in SHIPYARD is what finds the ship.

| Question | Answer |
|---|---|
| Aboard, and the end | "Over the bow; take her boat": up the anchor chain at night in a storm, then one way aft: foredeck, the holds, the deck cargo, the superstructure, the bridge. Thunder to shoot under. Lower her boat and leave her adrift; CAVES starts as it lands |

Taken as a default: Calder & Voss's ship, crewed by Varrick's people in oilskins.

Objectives (Claude's, for Gavin to check): Agent: reach the bridge; stop her engines; lower the boat and go. Secret adds: photograph the cargo in the second hold. Covert adds: bring down the radio mast before you reach the bridge.

## For all four builds

Each session builds one level in its own worktree and branch, and reads its round file, this file, `CLAUDE.md`, `ai/HANDOVER.md`, the round files of the levels it borrows rules from, and every "Feedback" section written on 25 Dec 2026.

- **A base level, playable by `--bay <name>` only.** Do not touch `Cases.Campaign`, `StoryBook`, `CaseLadder`, `STORY.md`, `CAMPAIGN.md`, `HANDOVER.md`, `KICKOFF.md`, `DECISIONS.md` or `BACKLOG.md`: the merge does those. Put decisions, text written, and "what the merge must wire" in the round file, as `R28_CAVES.md` did.
- **One way through.** Each stage ends at something that must be done in that stage; a test shuts each stage in turn and shows what is beyond cannot be reached. Gavin: "the levels tend to feel a bit too broad/open so you can bypass a lot of them".
- **It must read as its theme.** Its own textures, light and shapes; five stills along the route that a stranger would name without being told. Look at each still. Gavin: "ensure levels end up feeling/looking like their theme and somewhat decent".
- **What his play of 25 Dec said about numbers** (he plays on Agent): about forty on duty is plenty for a long level and fifty was too many; parties in pairs, not threes; a fight wants cover every few paces; a reader on a gate a fight happens at is `Armoured`; anything that fails the mission must say why; a rule that fails on any alarm anywhere is hard to keep.
- **Rules that exist:** parties (`PartyDef`, `NeedsNotice`), unlocks on an objective (`UnlockDef`), a siege (`SiegeDef`), allies and a staged end (`AlliesDef`, `FinaleDef`), handovers (story lines are subtitles now), nests, whiteouts, a storm with thunder that hides a shot (`StormDef`), a tide, a torch, steam, rooms left behind and passing land (TRAIN), lasers, cameras, terminals, charges and the detonator, `Waiting` (a count shown at the top of the screen). Add a general rule to the engine only where the level needs one, small, with a test, and list it.
- **Shared files:** append, never reorder; touch as few lines as will do; list every shared file touched. Regenerate `assets/levels` with `.\dev.ps1 levels`.
- **Its own theme**, a true variant of the shared motif and unlike the others (D-133, D-140). Radio lines fit in 90 characters. Voice clips with `tools/voicegen` if it runs; if not, list the lines.
- **No third-party IP**, in names, layouts, music or anything else.
- **Tests:** the level builds and passes the checker; nothing floats and no way is plugged; a scripted player finishes it at each clearance; one test for each rule of its own. `.\dev.ps1 check` green, `artifacts/smoke.png` looked at. Commit on the worktree's branch. Never push, never merge.
- **Unattended:** do not stop to ask. Take the default, log it in the round file, and go on. If something fights for too long, stub it with `TODO(R<n>)`, note it, and move on.
