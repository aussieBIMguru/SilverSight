# R33: FREIGHTER

*Started 25 Dec 2026 · Milestone M11 (mission 13, new) · Unattended · Status: Building*

## Goal

Build FREIGHTER, a new mission Gavin chose to fill the join after TOWER: board the front company's supply ship at sea in a storm, fight from the bow to the bridge, and take her boat to the island. A base level, playable by `--bay freighter`.

The layout, names and set pieces are our own. Nothing here copies any other game's level.

## Settled questions

All in [`proposals/FINALE_SETTLED.md`](../proposals/FINALE_SETTLED.md), section FREIGHTER, with the rules for all four builds at its foot.

| Question | Answer | By |
|---|---|---|
| Aboard, and the end | Over the bow, up the anchor chain, at night in a storm; one way aft: foredeck, the holds, the deck cargo, the superstructure, the bridge. Thunder to shoot under. Lower her boat and leave her adrift; CAVES starts as it lands | Gavin |
| Whose ship | Calder & Voss's (TOWER's company), crewed by Varrick's people in oilskins | Claude |
| The stages | Each ends at something done there: a hatch that is opened from the hold beneath it, a gangway lowered, a card on the bosun, the bridge's door | Claude |
| The sea | The ship stands still and the sea goes by (TRAIN's rule), with a roll if it can be had cheaply; SHIPYARD's storm: lightning, then thunder that covers a shot | Claude |

Objectives (Claude's, for Gavin to check): Agent: reach the bridge; stop her engines; lower the boat and go. Secret adds: photograph the cargo in the second hold. Covert adds: bring down the radio mast before you reach the bridge.

Story, for the merge and for Gavin to check: the Barnacle planted in SHIPYARD (mission 7) is how the ship was found; TOWER ends with "an island" and this is how you get there. Propose its turn, its evidence and where the Meridian's symbol is, in this file. The radio is Hask's.

SHIPYARD's ship (`Shipyard.Ship.cs`) is a moored freighter seen from a quay: look at it, and make this one a different ship seen from her own deck, not the same boxes.

## In scope

The level, its people and mission; the storm and the sea; the boat; its theme, radio lines, textures, outfits; tests; stills.

## Out of scope

The desk's row, the story folder's page, renumbering: the merge. CAVES's start is unchanged.

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | The ship: bow to bridge, the gates between stages, walked end to end | A walker goes from the anchor chain to the boat; a test shows no stage can be skipped | |
| P1 | The storm and the sea | Thunder covers a shot; the sea goes by; rain | |
| P2 | People, parties, objectives at each clearance, the engines, the boat | A scripted player finishes it on all three | |
| P3 | The look: textures, light, theme, five stills | Each still reads as a cargo ship at sea at night in a storm | |

## Done when

- [ ] Every phase is done
- [ ] 0 warnings, all tests pass, `.\dev.ps1 check` green
- [ ] Five stills looked at; what was not seen is listed
- [ ] Decisions, text written, shared files touched and "what the merge must wire" are in this file

## Progress log

## Feedback

## Result
