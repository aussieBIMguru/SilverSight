# R43: RAID

*Written 27 Dec 2026 · Milestone M15, Act Two mission 3 ◆ · Unattended · Status: Planned · After R42*

## Goal

`--bay raid` is playable: into a Meridian operations base by its loading dock, up six floors to a vault, and out by the roof with their plans.

## Settled questions

| Question | Answer | By |
|---|---|---|
| Assets | Like TOWER's | Gavin |
| Way | In by the loading dock, up six floors to the vault, out by the roof | Gavin |
| What for | Their plans to attack the United Nations | Gavin |
| Side objectives | Extra intel files in some dead-end rooms; sabotage the network servers | Gavin |
| Gadget | A smoke bomb that fills one room | Gavin |
| Route? | As drafted: the dock, then six floors above it | Gavin |
| How do you leave? | A parachute, off the roof's edge | Gavin |
| How is it not TOWER upside down? | A working base behind an office front: plain floors, concrete, cable trays, maps, no city glass until the top | Claude, default |
| Loud or quiet? | Your choice as far as the third floor; the vault trips the building, as TOWER's safe did | Claude, default |

## The way through

Agreed with Gavin in words, 27 Dec 2026. TOWER's rule turned over: two stairs that take turns, so every floor is crossed end to end.

| Floor | Place | What is there | Dead end (Covert's files) |
|---|---|---|---|
| Dock | **Loading dock** | Lorries, crates, a shutter half up, four men unloading. In under the shutter | |
| 1 | **Stores and motor pool office** | Shelving, a cage of uniforms | File 1: the dispatcher's office |
| 2 | **Barrack floor** | Bunks, lockers, showers, a card game. Most of them, and off guard | |
| 3 | **Server floor** | Rows of cabinets, cold blue light. **Sabotage the servers:** three racks, hold Use at each; the floor's lights and cameras die with them | File 2: the cable room |
| 4 | **Operations room** | Wall maps, a pit of desks, a gallery round it. The level's best room for the smoke bomb | File 3: the projection booth |
| 5 | **Armoury and range** | Flashbangs, the first in the game; armour; Krieg rounds | File 4: behind the range's targets |
| 6 | **Directors' floor and vault** | Carpet, glass at last, and the city at night. The vault: two keys turned, or a door blown. **Take the plans**, then the **window ambush** on the way out, below | |
| Roof | **Roof** | A held door, then a run to the edge: a gap in the parapet with a painted arrow on the plant beside it. Go over and the mission ends | |

- **The vault trips the building.** Two parties of two come up both stairs. Then, between the vault and the roof stair, the length of the directors' glass goes in at once: **a window ambush, four men** (three on Agent), the biggest in Part 1.
- **The smoke bomb is one use.** It has to be tempting on 4 and useful again on 6. A second is in the armoury on Agent.
- **Silencer:** the Crimson 8's is issued here, with a line from Quill. This is where the Special button is taught in a mission.

## Rules it needs

**The jump.** Beyond the gap is a room of air that is the way out (an Escape room), so going over completes the mission when everything else is done. Before that the gap is railed and the screen says what is left: nobody may fall by accident. Then a skippable scene of about 6 s in the ending's scripted camera: the drop, the canopy, the lit streets coming up. The pack is on your back from the start, and Quill's slip says so.

Nothing else new beyond R40, whose breach windows are the directors' floor's whole street side. Reuses TOWER's alternating stairs, lockdown and parties; ARCHIVE's `Recorder` (hold Use) for the server racks; for the vault, `DeviceKind.KeyLock` twice, or a planted charge.

## People

First guesses, Secret Agent: 34 on duty (dock 4, then 5, 7, 4, 6, 4, 4), four in parties and four through the glass. Meridian agents in grey suits on 1 and 6; operatives without balaclavas on 2 and 5; technicians, unarmed, on 3 and 4. Technicians are civilians and hands-up works on them.

## Mission

Loadout: `crimson8` with its silencer, `krieg`, `smoke_bomb` ×1, `stun_grenade` ×1. Objectives in [`ACT2.md`](../ACT2.md) §2. **Hidden evidence:** the seating plan with a ringed chair, under the glass of the operations table.

**The turn is in the vault:** the plans are for tonight. Hask, on the roof: "Tonight? They might have had the manners to give us a week."

## Looks and sound

Outside: a dull insurance office. Inside: somebody's war room. New: server cabinets, wall maps with lamps, bunks, a vault door, the Meridian's mark used openly for the first time, on the wall of 6. **Theme:** a machine pulse with Eaglet's riff palm-muted over it, holding back; when the vault trips the building the pulse doubles and the guitars open up, all the way to the edge of the roof.

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | Dock, six floors, two stairs, roof | One way up proved, floor by floor | |
| P1 | Servers, files, vault, trip, parties | A scripted player finishes on each clearance | |
| P2 | The jump and its scene; people and what they are doing when you arrive | Barrack floor asleep or at cards, operations at work | |
| P3 | Dressing, theme, lines, dossier | Five stills that aren't mistaken for TOWER | |

## Done when

- [ ] Every phase is done; 0 warnings; all tests pass
- [ ] The first three floors can be crossed unseen by a bot
- [ ] Each file is in a room nothing else needs you to enter, and each can be found without a guide
- [ ] The edge can't be gone over before the plans are taken
- [ ] Seen on screen, or listed as not seen

## Progress log

## Feedback

## Result
