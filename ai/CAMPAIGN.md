# SilverSight: Campaign

*Version 0.5 · 25 Dec 2026 · Objectives, difficulty, unlocking and level kits. Sixteen missions. **Spoilers.***

**◆** marks Gavin's own missions. Everything else is a suggestion and can change. All names are placeholders.

> **This file is Act One.** Act Two's missions and objectives are in [`ACT2.md`](ACT2.md) §2. Difficulty and unlocking below hold for both, except that Act Two has a ladder of its own.

## Story

The plot, cast, dossier writing, clues, choices and ending are in [`STORY.md`](STORY.md). This file holds what each mission asks of the player.

| # | Mission | Place |
|---|---|---|
| 1 | **Barracks ◆** | Night, snow. In quietly, a disguise, the dossier, out loudly. |
| 2 | **Night Train** | A sleeper train, one long line of carriages |
| 3 | **Vienna ◆** | Dusk, a canal quay and streets. A running fight to the safe house. |
| 4 | **Safe House** | An apartment block at dawn, held in waves |
| 5 | **Embassy** | A black-tie party, weapons away |
| 6 | **The Archive** | Your own headquarters at night. Nobody may be killed. |
| 7 | **Shipyard** | Rain, cranes and containers. Sniper work. |
| 8 | **Jungle ◆** | River gullies, then storm the gates with commandos |
| 9 | **Prison** (was Black Site) | A prison with no name. A break-out: a fight from the cell to the loading bay. |
| 10 | **Workshop** | Quill's workshop under a railway arch, at night in rain. A siege held with his half-built gadgets. |
| 11 | **Summit** (was Observatory) | An observatory on a mountain top in a blizzard. A run up one road. |
| 12 | **Tower** | A city office tower at night. Roof down to the street: quiet at the top, loud at the bottom. |
| 13 | **Freighter** | A supply ship at sea in a storm. Over the bow, one way aft to the bridge, and away in her boat. |
| 14 | **Caves** | A beach at night, then caverns under the volcano. A fight by torchlight to the base's back door. |
| 15 | **Volcano: The Lair ◆** | Lava tubes, monorail, living quarters; a ride across the crater. Corvane. |
| 16 | **Volcano: Countdown ◆** | Control room and silo, against the clock. Varrick. |

Missions 15 and 16 split Gavin's single volcano mission, so each boss gets a finale. Workshop and Freighter were added with Gavin on 25 Dec 2026 to fill two joins in the story (`proposals/FINALE_SETTLED.md`); the campaign is sixteen.

## Difficulty

**Agent**, **Secret Agent**, **Covert Agent**. Harder levels add objectives, sharpen the guards and take supplies away.

| | Agent | Secret Agent | Covert Agent |
|---|---|---|---|
| **Meant for** | Anyone. Most players finish on the first or second try. | A real challenge, but manageable. A few tries. | The best players only. Learn the level, then execute it. |
| **Objectives** | The story only | Adds one or two | Adds the hardest one |
| **Guard reaction** | 1.2 s | 0.7 s | 0.35 s |
| **Guard accuracy** | × 0.6 | × 1 | × 1.2 |
| **Damage to you** | × 0.6 | × 1 | × 1.3 |
| **Guard health** | × 0.8 | × 1 | × 1.25 |
| **Head shot on a guard who knows he is under attack** ◆ | Kills | Half the time staggers him, then kills | Staggers him, then kills |
| **Hearing and sight** | Short | Normal | Long |
| **Guards** | Fewer | Normal | A few more, better placed |
| **Body armour** | Two vests | One | None |
| **Alarm waves** | Small | Normal | Bigger and faster |

All first guesses. *Covert Agent's accuracy and damage came down from × 1.4 and × 1.6 in R6: at those, nothing won the ambush set piece, not even a near-perfect bot (D-100).* The test bot plays each level at three skills, and a mission passes when an average bot usually wins on Agent, a good bot wins some of the time on Secret Agent, and only a near-perfect bot wins on Covert Agent. Gavin's play-tests have the final say.

**Covert must be fair:** no surprise deaths, no guards appearing behind you, nothing left to luck that skill can't beat.

### Objectives

Each column adds to the ones before it.

| # | Mission | Agent | + Secret Agent | + Covert Agent |
|---|---|---|---|---|
| 1 | Barracks | Get a disguise; crack the safe for the dossier; escape | Copy the radio codes from a terminal; put out the spotlights | No alarm before the safe |
| 2 | Night Train | Keep the dossier; uncouple the rear; leave the train | Find who sold your route | Harm no passengers |
| 3 | Vienna | Collect the dead drop; sit beside the agent in the church for the word; meet the contact and give him the word; reach the safe house | Harm no civilians; recover the contact's key | Arrive with nobody following |
| 4 | Safe House | Burn the papers; hold out; escape | Save the caretaker | Lose none of the three floors |
| 5 | Embassy | Photograph the ledger; leave | Bug the ambassador's phone | Never be challenged |
| 6 | The Archive | Read the WARDEN file; leave; kill nobody | Copy the duty log | Leave no trace: nobody knocked out, no alarms |
| 7 | Shipyard | Plant the tracker; escape | Photograph the cargo; disable the cameras | Drop the spotters unheard |
| 8 | Jungle | Blow the gate; find the plans | Free the scientists; plant a charge on the radio mast | Destroy the anti-air guns |
| 9 | Prison | Recover your gear; escape | Wipe your file | Get the other prisoner out alive |
| 10 | Workshop | Hold the arch until Quill has packed; see Quill to the car in the lane | Fetch Marsh's envelope from the signal cabin | Lose no ground |
| 11 | Summit | Break the uplink; confront Ellery | Copy the guidance data | Take Ellery alive |
| 12 | Tower | Find where the money goes; reach the street | Copy the partners' ledger | Leave the cleaners unharmed and ring no alarm before you have it |
| 13 | Freighter | Reach the bridge; stop her engines; lower the boat and go | Photograph the cargo in the second hold | Bring down the radio mast before you reach the bridge |
| 14 | Caves | Reach the back door; blow it | Photograph the landing stage's manifest | Bring down the signal lamp before it is lit |
| 15 | The Lair | Find a red card; beat Corvane | Free the launch technicians | Plant charges on the reactor pumps |
| 16 | Countdown | Stop the launch; beat Varrick | Wipe the launch computers | Escape before the lair blows |

Workshop's and Freighter's objectives are Claude's, for Gavin to check.

- **Knocking out is never killing.** Mission 6's "kill nobody" and Mission 9's "kill nobody before you're armed" both allow the strike and sleeper darts, though a sleeper who is found raises the alarm.
- **Choices don't block completion.** On Agent and Secret Agent, "confront Ellery" and "beat Corvane" count whether they live or die.
- The help earned by sparing them (`STORY.md`, Mission 16) is never needed to win, and the balance ignores it.

On Agent, the clock in Mission 16 is generous enough to never be the reason you lose. It is not one long clock: each launch terminal worked buys the time to reach the next (Gavin, 25 Dec 2026).

### What each mission shows off

Each mission teaches or stretches one or two devices, so they never all arrive at once.

| # | Mission | Devices |
|---|---|---|
| 1 | Barracks | Safe, spotlights, keys, alarm boxes, one simple terminal |
| 2 | Night Train | Keys, a hidden bug to find, coupling releases |
| 3 | Vienna | Locked courtyards, breakable street lamps |
| 4 | Safe House | Doors you can bar, papers to burn, trip charges |
| 5 | Embassy | Bugs, cameras, a safe with a findable code |
| 6 | The Archive | The laser grid, keycards, terminals, microphones, data copier |
| 7 | Shipyard | Tracker, spotlights, camera network |
| 8 | Jungle | Charges, generator and power lines, gun towers |
| 9 | Black Site | Cell doors, stolen cards, camera room, no gadgets |
| 10 | Workshop | Quill's gadgets as traps you set; doors you can bar |
| 11 | Summit | Terminals, uplink, power cuts in a blizzard |
| 12 | Tower | Lifts that lock, glass, a safe, beams and a camera, terminals |
| 13 | Freighter | Hatches and a gangway worked from the stage before; thunder; the ship's telegraph |
| 14 | Caves | A torch, a rising tide, charges and the detonator |
| 15 | The Lair | All three card levels, blast doors, charges, the Tie Clip, a works car on the rail |
| 16 | Countdown | Launch terminals that buy time; shutters worked by junction boxes |

### Set piece: the laser grid (Mission 6)

A long, dark vault corridor filled with red beams, in three stretches. The music drops to a heartbeat bass and the hum of the emitters.

1. **Still beams.** Learn to duck and weave. None at foot level (Gavin, 28 Dec 2026).
2. **Sweeping beams.** Walls of light move up and down the corridor on a steady beat. Read the rhythm, use the alcoves.
3. **The changing grid.** The pattern switches every few seconds, with a click and a flicker as warning.

Then you take the file, and **the grid comes back in a new pattern for the way out**.

- **Touching a beam** sets off the alarm. It never hurts you: these are your own people's defences.
- **Other ways:** the guardroom terminal switches off one stretch for 20 seconds. Cutting the power drops the whole grid, but the backup starts 10 seconds later and brings a guard.
- **Agent:** wide gaps, slow sweeps, one free touch per stretch. **Secret Agent:** as designed. **Covert Agent:** tighter and faster, and using the terminal or the power leaves a trace, which fails that objective.
- **It's about timing and reading, not precise jumping.** Every gap can be passed by walking, crouching or stepping over at knee height.

## The dossier: stage select and briefings

The menu is a **case file on a desk**, and it's how the story is told.

- **Stage select:** a stack of folders, one per mission. Finished ones are stamped and hold your best time for each difficulty. The next one is open. The rest are sealed, with only a case number showing.
- **Opening a folder** gives the mission's pages: situation, objectives, site photo and plan, people, equipment.
- **Clearance comes first** (R14, D-124): Agent, Secret Agent or Covert Agent is chosen before the cases are shown, and everything on the desk is then for that clearance.
- **Black bars:** objectives above your clearance are printed but blacked out. The bars for your own clearance are already lifted when the folder opens.
- **Who writes in it, and how it changes** as the story turns: `STORY.md` §3.

### Unlocking

- Barracks is open from the start, on all three difficulties.
- Finishing a mission opens the next one **on that difficulty and any easier one**. To reach Mission 5 on Covert Agent, you must have beaten Mission 4 on it.
- Finishing on a harder difficulty counts for the easier ones.
- Any opened mission can be replayed at any time.
- Beating a target time unlocks a cheat option. Finishing the last mission, on any difficulty, opens the oil rig as a bonus mission and the custom difficulty sliders.
- Progress saves by itself after each mission.

## Building twelve without building twelve

Twelve missions is about three times the work of four, so locations share parts:

| Kit | Used in |
|---|---|
| Military concrete and snow | Barracks, Black Site, Observatory |
| Old city | Vienna, Safe House, Embassy |
| Office and corridor | Archive, Embassy upstairs, Observatory |
| Industrial steel | Oil rig, Shipyard, Volcano (both) |
| Outdoor rock and foliage | Jungle, volcano approach |
| Train carriages | Night Train only |

**Built an act at a time,** each act playable from start to finish before the next begins. Sizes vary on purpose: Night Train, Safe House and Embassy are small; Vienna, Jungle and the Volcano pair are large.

**If time runs short,** cut Shipyard and Observatory first. The story survives with small changes to the dossier pages.
