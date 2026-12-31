# R52: PLANE

*Started 29 Dec 2026 · Milestone M16, Act Two mission 11 ◆ · Unattended · Status: Closed · After R51*

## Goal

`--bay plane` is playable: quietly through the hold of the Meridian's plane in flight, up into the cabin, forward through three bays of men who fight from behind the seats, and on to a flight deck with nobody in it.

## Gavin's brief, 29 Dec 2026, in his words

- "Generally your goal is to get to the cockpit and take the plane overall"
- "making our way initially through a cargo hold and tampering with electronics in a few small rooms, we also camera/identify one of the cannisters to allude to what is to come, but only subtley"
- "we then escape up into the passenger zone of the plane where we fight our way to the front through three core zones, with body armor only given once bwteen zones 1 and 2. Balaclavan henchmen fight between the seats and aisles, using seats for cover and dukcing above/beside them to suit. No grenades are even thrown by them [...] Bullets are fine as its a bullet proof plane on the outside etc., doesnt need to be affirmed as a plot point though"
- "radio cuts in and out, we dont get much for this mission generally"
- "at the finale at the end of the third bay theres a series of henchmen laying down heavy fire, so we hack an electronics object bnetween bay 2 and 3 so that it will release the side door and pull them out the side when it does before closing, we give Quill access to control those mechanisms"
- "Secret agent we also need to stealth our way through the cargo holdundetected, should be possible to does"
- "Covert we need to download files from the rear of the upper level of the plane in an office, which triggers a minute of assault as guards come in both a left and right entry door whilst we're holed up in there. Leaving the room resets that countdown and Quill saying he needs us to stay close to the computer. It's like a general's cabin, adorned more lavishly, belongs to the right hand, evidence in there as well"
- "At the end of the mission we enter the cockpit to find noone in there, and then the hands where i can see them, the beauty of autopilot. You're going somewhere the agency will never find you, little bird. Mission ends with you MIA on the outcome"

Said while it was being built:

- "maybe for a laugh, make it that you can throw grenades but they blow up the plane and you fail the mission"
- "if theres a guard around they say something like, 'what the hell are you doing, youll kill us all'"
- "maybe have the pistol drop in airport also give you just one grenade. If you finished airport without using it, you still have it in plane, if not you dont"
- "a fairly upbeat, action like theme throughout, doubled notes to drive it and a tense theme at the end when youre mia and taken hostage?"

## Settled questions

| Question | Answer | By |
|---|---|---|
| How is it run? | Unattended to the end, with a hostile review | Gavin, 29 Dec 2026 |
| What does the side door do to you? | A short warning and a strong pull. Behind the bulkhead or in between seats you hold on; out in the open aisle of the third bay you go out with them and the mission fails, saying why | Gavin, 29 Dec 2026 |
| What do you carry? | The suitcase gun and the Crimson 8, whose silencer makes the quiet hold possible, and a camera. Better guns are taken from men upstairs | Gavin, 29 Dec 2026 |
| Grenades | One at most: AIRPORT's, if it wasn't thrown there. Thrown here it loses the plane | Gavin, 29 Dec 2026 |

## Defaults unless Gavin says otherwise ◇

- **What the tampering is for:** the hold's three junction boxes let Quill into the plane. The last of them opens the stair.
- **The office is at the tail of the upper deck,** by the head of the stair, with a door to port and one to starboard. It is there to be looked round on every clearance; the download is Covert's.
- **The side door can't be skipped.** Quill's way in at the panel is also what unlocks the flight deck, so killing everybody in the third bay the hard way still needs the panel.
- **The controls are taken from you at the end** and nobody is seen: a voice behind you, as the plot has it.
- **It counts as completed:** the stamp says MISSING IN ACTION, and the next mission opens.
- **Just before dawn,** as AIRPORT left it: dark blue outside the windows, and the first light by the flight deck.
- One vest, in the galley between the first bay and the second. Nobody aboard is a bystander.
- Hidden evidence, in the office, and the Meridian's mark.

## Layout

Nose to the east. Lower deck: ramp → rear hold (with its relay room) → forward hold with the cold cases (with its relay room) → stairwell and avionics.
Upper deck: bunks at the tail → **office**, with a passage each side → landing → crew passage → **bay 1**, eight rows of eleven seats → galley (vest) → **bay 2**, armchairs → service bay (panel) → **bay 3**, half stripped for freight, side door → vestibule → **flight deck**.

## Out of scope

RETREAT and CELLS. Flying the plane. Shots through the hull (they do nothing, and nobody says so). Any checkpoint.

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | **The unknowns first:** men who fight from behind seats; the side door and its pull; staying with a download; a grenade in a plane; being taken; the grenade kept from AIRPORT | Each has a test | Done |
| P1 | The ground, walkable from the ramp to the flight deck | A walk; inside the drawing budget | Done, but over the shapes budget (D-451) |
| P2 | People, objectives, radio | Bots finish at each clearance; every objective met | Done |
| P3 | Dressing, light, both themes, voices, the desk | Stills looked at | Done; nothing heard |
| P4 | Hostile review, fixes, write-up | Findings dealt with | Done |

## Risks

- **Seat cover.** Guards have only ever fought in the open. A man who ducks and never comes up is dull; one who is always up may as well have no seat.
- **The pull.** It has to be fair: warned of, seen, and safe from where the panel is.
- **A long thin level.** Three bays of seats could be one bay three times. Each needs its own furniture and its own fight.
- **Losing the controls at the end** has to feel like being caught, not like a fault.

## Done when

- [x] Every phase is done; 0 warnings; all tests pass (4,754, one skipped by design)
- [x] It can be done from start to end on each clearance (by bots)
- [x] The hold can be crossed unseen (by a planner; not yet by a person)
- [x] No stage can be skipped, and none can stick (tests, and a reviewer told to try)
- [x] Every line has a clip that is found
- [x] Seen on screen, or listed as not seen

## Progress log

- **P0 to P2, 29 Dec 2026.** The systems (`CabinDef`, `GameSim.Cabin.cs`, `Guards.Cover.cs`), the ground, the people, the objectives and the radio.
  - **Bots that never take cover** finish it in one life 22 of 24 times (average, Agent), 12 of 24 (good, Secret) and 11 of 16 (near-perfect, Covert).
  - **The hold unseen:** a planner that sees a few seconds ahead, using only what a player can press, crosses it 7 of 8 times on Secret and 8 of 8 on Covert. That shows it can be done; not how hard it is.
  - **Faults that found:** both men at the back of the hold faced the ramp at both ends of their rounds; a body at the foot of the stair could be seen through an open doorway; men upstairs could fail "Cross the hold unseen" (D-447); a bot could get upstairs with nothing to shoot with (guns now lie about, and come back).
- **P3, 29 Dec 2026.** Dressing, light, two themes, 20 voice clips (1.9 to 7 s; the first line ran to 8.4 and was cut), the desk, the case photograph.
  - **Seen, as stills:** every room, men behind the seats of all three bays, the side door shut, open and shut again with men in the air, the flight deck, all three last lines, MISSING IN ACTION on the results and on the report.
  - **Changed for it:** the hold was so dark that its men could not be made out against the freight; bottles now stand where the evidence hint says they do.
  - **Drawing:** worst p99 1.13 ms. The three bays are over the shapes budget (D-451).
- **P4, 29 Dec 2026.** Two hostile reviews, one of the rules and one of the level as played: 22 findings, two of them the same fault. No soft lock and no crash. Each fix has a test in `PlaneReviewTests` unless it is only to be looked at.

| Found | Done |
|---|---|
| Walk out of the cabin and the assault is used up; the second minute is empty (both reviews) | Each lot comes by how far the copy has run, and none while you are away (D-453). All four already spent still means a quiet minute: backlog |
| The panel could be worked before the heavy fire was met | They open up from the service bay on (D-454); Covert's aim eased for it (D-457) |
| Quill and the notice sent somebody safe at the panel into the aisle | Both say to stay behind the wall |
| The computer took a copier on Agent and Secret, for nothing | Only on Covert (D-456) |
| Hask's line about the files was usually lost on Covert | Waits for you to be up |
| Hask's last line, and the end of the radio, came with work still to do | Waits until only the flight deck is left |
| He asked for the photograph after the cold cases were behind you | Asked in the forward hold |
| A man disarmed behind a seat later ducked in the open | Out of cover as soon as he does anything else |
| A gun asked for just before the voice came up again | Forgotten. AIRPORT's boarding uses the same, so it is fixed there too |
| Whoever shouted about the pin then wondered who was there | He has seen you |
| LAIR and SUMMIT listed four grenades and gave three; SIEGE's note said one | What is listed is given, everywhere (D-452) |
| Quill's private notices hung in the plane | "Private, no entry" |
| The case file put the mark on the lids, and called an open case sealed | Both put right |
| The photograph's marker hid the mark on the bottle | Beside it |
| The flight deck's window was a flat pink panel | Cloud close below, going by, and a horizon |
| Freight gave no hold when the door went | Tight in behind it does (D-455) |
| Upper bunks flickered; the globe floated; six comments were wrong | Put right |
| The capture's music goes on under the report | Kept: every level's theme does |

  - **Bots after it:** 22 of 24 (average, Agent), 13 of 24 (good, Secret), 19 of 32 (near-perfect, Covert). The hold unseen 7 of 8 and 8 of 8.
  - **Seen, as stills:** the new window, the men going out over the cloud, the notices, the marker, the bunks.
  - **Not seen by Claude:** anything moving: men ducking and coming up, the pull, the copy counting down with men at both doors, the wipe with its stamp.
  - **Not heard:** any of it: both themes, 20 voice clips, the broken-up radio, the engines, the side door.

## Feedback

**First play, 29 Dec 2026: "almost perfect".**

| He said | Kind | Done |
|---|---|---|
| "force perspective to the front when you come in cockpit, person needs to be behind us" | Design | From the moment you are in, the controls are gone: you are walked to between the seats and turned to the window, and stay so (`TakenDef.Stand`, `LooksAt`). The voice is always from behind (D-458) |
| "make cockpit controls look a bit cleaner/neater" | Design | One busy picture was on everything. Now plain grey, with a six-dial panel for each pilot, the engines' dials between them, four levers and a block of switches overhead, all in line. The control columns are lower, clear of the dials |
| "when the grenade goes off, it needs to cause a chain reaction blast first then we die. Death cause is Plane explosion" | Design | Seven more blasts fore and aft, closing in, quicker and quicker; the last is where you stand, 2.2 s after the first. Nothing else can kill you meanwhile. The form says PLANE EXPLOSION (D-459, `GameSim.PlaneLost.cs`) |

Seen as stills: the flight deck from five places, and the chain at nine moments. Not seen moving, and not heard: the turn to the front, and the chain's sound. The form with its new cause was not looked at.

## Result

Built, reviewed, played, and passed by Gavin once his three points were in ("great yes thats done", 29 Dec 2026). `--bay plane`, or the desk in a Debug build. `--bay plane.grenade` has AIRPORT's grenade aboard.
