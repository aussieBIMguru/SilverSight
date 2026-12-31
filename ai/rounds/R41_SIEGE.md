# R41: SIEGE

*Written 27 Dec 2026 · Milestone M15, Act Two mission 1 ◆ · Unattended · Status: Closed · After R40*

## Goal

`--bay siege` is playable: the Registry held by Meridian shadow operatives, taken back from the roof to the stacks, then out by the book lift and the front door.

## Settled questions

| Question | Answer | By |
|---|---|---|
| Where? | ARCHIVE's building, now under attack | Gavin |
| Which way? | Roof to the very bottom, one way. Other ways to the front are blocked until the bottom | Gavin |
| The side shaft | Blocked everywhere but the ground floor and the lowest basement. It is the way back up | Gavin |
| Who? | Meridian shadow ops in balaclavas, with hostages in rooms as you go down | Gavin |
| Side objectives | Wipe the agency's files; restart the surveillance; take out the elite team in the vault room | Gavin |
| Start | The Krieg, a grenade and a pistol, none silenced. Three trip bombs | Gavin |
| End | Out of the front door | Gavin |
| Hask, once freed? | Goes to the roof and is your radio for the rest | Gavin |
| Does restarting the surveillance matter? | Yes: restarted, you surprise the men on the ground floor; if not, they are waiting for you | Gavin |
| Ordinary hostages lost | Two on Agent, one on Secret, none on Covert | Gavin |
| How do they surprise you? | Men on ropes crash in through the windows, in groups (`ACT2.md` §3) | Gavin |
| Who trips a trip bomb? | Enemies, and you unless you jump. Not freed hostages | Gavin |
| What time is it? | Night, in a storm: full dark, rain on the roof, lightning through the windows. The first grey light only as you walk out of the front door, which hands over to STREETS | Gavin, 27 Dec 2026 |
| Is the power on? | Cut above ground: red emergency lamps, moonlight, a small fire, and you have a torch. On below stairs | Gavin, 27 Dec 2026 |
| How hard? | Like late Act One (TOWER, FREIGHTER) on each clearance; below LAIR and COUNTDOWN | Gavin, 27 Dec 2026 |
| Which riff? | The blend of *hammer* and *leap* written from his R40 feedback. Go ahead before he has heard it; change it after if he doesn't like it | Gavin, 27 Dec 2026 |
| Which clearance has what? | [`ACT2.md`](../ACT2.md) §2 | Claude, default |
| What is "the vault room"? | The cage in the stacks. The Registry has no other | Claude, default |

## The way through

ARCHIVE as built, by its own room names. **One route; every other door is jammed, barred or blown.**

| Stage | Where | What is there | How the short cuts are shut |
|---|---|---|---|
| 0 | **Roof** | Put down by helicopter at night, in the storm. Two operatives by the motor house | The lift's roof door is welded |
| 1 | **Second floor:** Chief's office, card index, reading room | Hask, held in his own office. Freed, he takes the radio and is your voice from here on. Two readers in the reading room. The corridor is blocked half way by fallen cabinets, so you go through the card index: **window ambush, three men**, as you reach its middle | Back stair door barred; the Chief's hatch welded |
| 2 | **First floor:** typing pool, Marsh's room, Hask's old office | Marsh and two typists. **Wipe the files** at the terminal in Marsh's room. **Window ambush, four men,** in the typing pool, once its typists have gone up | The main stair down has fallen in at the landing; Hask's hatch welded |
| 3 | **Back stair** | Its first-floor door is blown off. Down past the ground floor, whose door is jammed: you hear them behind it | |
| 4 | **Below stairs:** surveillance, boiler, dead files, duty room | Quill and a clerk in the duty room. **Restart the surveillance** in `b.watch`: the monitors come up and show the hall you will end in | Cellar stair full of rubble; the duty room's hatch welded |
| 5 | **The stacks,** three tiers down to the cage | The big fight. The **elite team**, five, holds the cage. What they came for is on the table: take it. The lift's brake is released from the cage | The lift hatch on the top tier won't open until then |
| 6 | **Book lift** | Up its ladders, past the welded hatches | |
| 7 | **Ground floor:** post room, hall, counter | Six men. **Surveillance restarted:** they face the front door and you come out behind them. **Not restarted:** they have the monitors below to themselves, know where you are, and are set round the post room's door | |
| 8 | **Street** | The front door. Mission ends | |

**Building work ARCHIVE needs** (read in the code, 27 Dec 2026):

- **There is no stair to the roof.** The lift's top is the only way up. Add a third flight to the main stair, from `f2.landing` up to a stair-head on the roof. The roof is one room over the whole house, so it has to be cut round the stair-head.
- **The lift opens on the top tier of the stacks**, not on the floor with the cage, a few steps from where you come in. Hence the brake in the cage: without it the whole of stage 5 could be skipped.
- **The front rooms have no real windows.** The typing pool and the card index need breach windows onto the street side (R40), three and four of them. Coming down the outside, the men come from the roof you started on.
- Hatches from the lift are one-way doors already. Lock them; don't delete the rooms.
- The grid, cameras, microphones and escort rule are off. ARCHIVE itself must not change: share its builder behind a parameter, or split the shell into a file both use, and prove ARCHIVE's level file is byte for byte the same.

## People

First guesses, on Secret Agent: 23 on duty (roof 2, second 4, first 4, back stair 2, below 4, stacks 7 with 5 of them elite), ground floor 6, seven through the windows (two and three on Agent). Two parties of two: down the back stair behind you after stage 2, and into the stacks when you take the file. A third fewer on Agent.

- **Hostages:** eight with Hask, Marsh and Quill, each group with a captor and Act One's captor's clock. Freed, they go up to the roof once that floor is clear. **They never follow you down.**
- **Losing them:** `ObjectiveKind.Rescue` or an `Avoid` with `Allowed` 2, 1, 0 over the five ordinary hostages, whoever kills them. Losing Hask, Marsh or Quill fails at every clearance. Either way the screen says who.
- Operatives carry the Krieg; the elite add a visor, plates and half as much health again.

## Mission

Loadout: `krieg`, `crimson8` with its silencer not issued, `grenade` ×1, `trip_bomb` ×3. No order on file: a half-burnt sheet.

**Where trip bombs earn their keep:** the second-floor corridor (2.4 m wide), the back stair's landings, the lobby before the stacks, and under the typing pool's windows for anyone who has learnt what is coming. A cue says so once, on the second floor.

## Looks and sound

The Registry hurt: emergency red lamps on the stairs, plaster dust, scorch, papers over every floor, windows out on the street side, one small fire in the typing pool. Rain and lightning on the roof and at the windows; first light only through the front door at the end. **Theme:** the first with Eaglet's riff at full tilt: driven guitar, about 165 beats a minute, the full band from the roof down. ARCHIVE is still in there, broken: its key, and its organ held on one chord. Sparrow's motif is not.

New: the balaclava head part, shadow operative and elite outfits, `door_barred`, `rubble`, `scorch`, burnt-paper textures.

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | The shell shared with ARCHIVE; roof stair; blocks and welds | ARCHIVE's file unchanged; the route walks end to end; a test shuts each stage | Done |
| P1 | Hostage groups, freed upwards | Each group freed and gone; captor's clock tested | Done |
| P2 | Operatives, elite, parties, the brake, the mission | A scripted player finishes on each clearance | Done |
| P3 | Damage, light, theme, radio lines, dossier sheet | Five stills that say "our own building, under attack" | Done |

## Done when

- [x] Every phase is done; 0 warnings; all tests pass
- [x] No way to the front door but the lift, and none to the lift but the cage, each held by a test
- [x] Every stage has somewhere to lay a trip bomb that somebody will walk into
- [x] Neither window ambush can be walked past, comes from behind, or lands on a hostage
- [x] The ground floor fight is tested both ways, and can be won on Covert without the surveillance
- [x] Seen on screen, or listed as not seen

## Progress log

- **P0, 27 Dec 2026.** `Siege` starts from ARCHIVE's finished level and cuts it (`LevelCuts`), so ARCHIVE's own code only had constants opened up and its level is the same as before (tested). Added: the third flight and stair-head, the roof in four pieces, barred doors, welded hatches, falls of masonry, the braked hatch, seven breach windows. A fallen rank of cabinets sends you up the card index's first aisle and round under the windows. Twelve textures, two outfits. Tests: the whole route is walked, each of eight choke points shuts the way when closed, and the hatch stays shut until the brake is off. Twelve stills looked at: everything is where it should be, but above ground is **much too dark**; to be put right in P3 with the torch.
- **P1, 27 Dec 2026.** Eight people held in four places, each with a name and a captor. Freed, they wait for their floor to clear and walk to the roof themselves (12 to 14 s from the first floor up); left a floor behind they count as safe. New rules, usable by any level: `HeldDef`, named deaths, one captor one clock, radio only after a named objective, `Rescue` that allows losses by clearance.
- **P2, 27 Dec 2026.** 23 on duty on Secret Agent and up, 15 on Agent; seven by the windows (five on Agent); two parties; six on the ground floor in one of two ways. New rules: `Reception`, patient ambushes, a guard's own health, nerve and clearance, props that change when a machine is worked. Tested: the whole mission on each clearance; both ambushes on the way through, in view, and never on a hostage; the ground floor both ways; a trip bomb walked into on all seven stages. **Fought by a bot with no cover, bombs or grenades:** average on Agent out 7 times in 8; good on Secret Agent 2 in 8; near-perfect on Covert 5 in 6, with or without the surveillance. About three minutes a run, so a person should take ten or more. The first vest moved from Marsh's room up to Hask's: without it the good player died in the typing pool eight times in eight.

- **P3, 27 Dec 2026.** Light: red battery lamps, blue dark, moonlight at the windows, the torch, ARCHIVE's lamps below, grey light in the street. A storm that is only weather. Papers, scorch and plaster on every floor; the typing pool's stationery cupboard on fire. An operatives' plan of the house to find in the dead files, and a circle cut by a line scratched in the book lift. Ten radio cues, two of them in a voice nobody names. A dossier with no order in it. A theme with Eaglet's riff in ARCHIVE's key, its organ stuck on one chord. With the torch out the dark hides you; lit, it does not (D-270, D-271). A test found the fire burning inside the cupboard; it is now in front of it. Thirty-odd stills looked at; the five: the roof, the second-floor corridor, the typing pool, the hall, the cage.

## Feedback

- **Gavin, 27 Dec 2026, having played it:** "that was amazing. Poetry in motion, a perfect level". Nothing asked for.

## Result

**`--bay siege` plays from the roof to the street on all three clearances**, by bots. Gavin has since played it and passed it.

| Bot (no cover, bombs or grenades) | Out |
|---|---|
| Average, Agent | 47 in 48 |
| Good, Secret Agent | 14 in 48 |
| Near-perfect, Covert | 25 in 48; the same with the surveillance left off |

So the surveillance makes no difference a bot can show on Covert. Whether it feels worth restarting is for Gavin to say.

**Not seen on screen:** lightning lighting a room from its window (tested; the sky behind the glass was seen), the ambushes and the freed hostages in motion, the dossier. **Not heard:** the theme, the new clips, the storm.

**Words Claude wrote,** for Gavin to go through: `Siege.Mission.cs` (cues, objectives' radio, briefing, notes) and `Siege.People.cs` (what the freed say).

**First guesses:** every light, the storm's gaps, the torch, the fire's harm, the target time (11 minutes), who is on duty where.
