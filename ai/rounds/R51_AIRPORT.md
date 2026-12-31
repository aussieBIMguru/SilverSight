# R51: AIRPORT

*Started 29 Dec 2026 · Milestone M16, Act Two mission 10 ◆ · Unattended · Status: Built and played; his three points are in, not yet played · After R50*

## Goal

`--bay airport` is playable: through customs as a passenger, three couriers found in a crowd with a radar and a scanner, and then a chase through the back of the airport and up the ramp of a plane that is already moving.

## Gavin's brief, 29 Dec 2026, in his words

*Two names he used as shorthand, another game's mission and a real aircraft, are left out: this repository is public.*

- "this will be a combiation of two phases, and our loadout is different; we now have a suitcase gun and mobile scanner/tagger only, but can pick our crimson 8 up from a back of house suitcase partway in as well alternatively"
- "Phase 1 involves us entering the airport as a passenger in disguise, there's security that we cant harm for the airport on guard but they generally wont suspect us for anything unless we pull a weapon out (suitcase is fine, just not suitcase gun)"
- "We begin with introduction from our handler and Quill letting us know we need to get our suitcase through customs at a specific time. We place our suitcase/scanner into a tray like a regular passenger would, get ushered through a scanner and Quill notes that he's tampering with the AV of the scanning systems to let the suitcase through for us. We pick up our suitcase and a staff member wishes us a pleasant flight. There are civilians out and abot that flee and mass panic if we pull out or use weapons, and we fails shortly therafter if we do anyway [...] Objective is always go undetected in public areas and harm no civilians/staff"
- "Phase 2 is out in the main departures terminal and lounges, we have a radar that beeps depending how far we are from high concentrations of metal that indicate someone with a gun/knife on them, guards obviously form false positives on that basis. We need to find and scan the faces of 3 key peoplethat get flagged down to be taken away covertly by customs. Line 1: 'Sir, can you come with us please...', 'I guess...'. Line 2: 'We're going to need to check your bags out the back, madam', 'If you insist...'. The third one has guards come to him, but he pulls a pistol and shoots the guards and runs, civilian/crowd mass panic and run towards the entrance, you have to begin chase, he heads into the back of house areas which he tends to be near, and if you hit him he keeps running anyway, hes generallyinvulnerable. Your no guns/detection wears off at this point"
- "You now go through a stair down and into baggage processing, where theres a mixture of staff putting hands up, running and Meridian agents breaking cover trying to slow you down, the other guard continues to run a room at a time away from you"
- "The finale ends with you on the runway pursuing a plane slowly taxiing to take off, with the cargo ramp down. 'That doesn't appear to be a commercial airline Eaglet, I guess we foiled their plans for now... board that plane!'. The runner gets on and you have to keep running to get on as well, if you miss the plane mission is failed. Otherwise you board and the mission finishes with you turning and watching the ground/airport fade from view as the cargo ramp retracts upwards. The plane is a large one"

He doesn't want a level about shooting a crowd: drawing a weapon in public ends it.

## Settled questions

| Question | Answer | By |
|---|---|---|
| Extra objectives | Secret: find and tag the couriers' three marked bags in baggage processing. Covert: also tag nobody by mistake | Gavin, 29 Dec 2026 |
| A wrong scan | Raises suspicion. No count of scans; too many wrong gets you caught | Gavin, 29 Dec 2026 |
| Customs | A window that comes round, counted down on screen. Too early or late: you are stopped with a remark, and it comes round again | Gavin, 29 Dec 2026 |
| How is it run? | Unattended to the end, with a hostile review | Gavin, 29 Dec 2026 |
| The plane | A large four-engined cargo plane, so PLANE is set aboard that, not a hijacked airliner | Gavin's brief, 29 Dec 2026 |

## Defaults unless Gavin says otherwise ◇

- **Before sunrise:** dark blue sky, runway lights, everything lit from inside.
- **Airport security are staff, not guards.** They never shoot and nothing about them can be fought. A weapon out where anybody can see it, or a shot, and the crowd runs and the mission ends a few seconds later, saying why.
- **The radar works with the scanner in hand.** It beeps faster as metal gets nearer, and higher when you face it. A bar shows the same thing for anybody playing without sound.
- **The three may be scanned in any order.** The one who runs is only approached once the other two are taken, so nobody is left behind in the hall.
- **Suspicion fades slowly.** Caught at the fourth wrong scan close together on Agent, the third on Secret, the second on Covert.
- **The runner wears plates under his coat,** which is why shooting him does nothing. Hask says so the first time he is hit.
- **The Crimson 8** is in an open case in lost property, on the way.
- **One vest,** in baggage. No checkpoint.
- Hidden evidence and the Meridian's mark, as in every mission.

## Layout

Forecourt → check-in hall → **customs** (tray, arch) → **departures**: the hall, two shops, a café, two lounges → staff doors → back corridors, canteen, **lost property** (Crimson 8) → stair down → **baggage hall** and sorting room → loading bay → apron → **runway** and the plane.

Departures is upstairs, so its windows look down on the airfield the chase ends on.

## Out of scope

PLANE itself. Any checkpoint. Flying the plane.

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | **The unknowns first:** the tray and its window; radar, scan and suspicion; a weapon seen in public; the arrests; the runner; the plane, boarding and the ramp | Each has a test | Done |
| P1 | The ground, walkable from the forecourt to the runway | A walk; inside the drawing budget | Done; over the shapes budget (D-428) |
| P2 | People, objectives, radio | Bots finish at each clearance; every objective met | Done |
| P3 | Dressing, light, themes, voices, the desk | Stills looked at | Done; nothing seen moving, nothing heard |
| P4 | Hostile review, fixes, write-up | Findings dealt with | Done |

## Risks

- **A crowd that is only in the way.** The search has to be readable: the radar must lead to a person, not to a room.
- **Staging that can stick.** Officers, couriers and the runner walk real routes past real people. Every staged step needs a time after which it happens anyway.
- **The plane.** Rooms can't move, so the plane is a picture that moves, and boarding is a scene that begins at the foot of its ramp.
- **Missing the plane costs the whole level.** It must be hard to miss by accident, and say why.

## Done when

- [x] Every phase is done; 0 warnings; all tests pass (4,588, and one measurement skipped by design)
- [x] It can be done from start to end on each clearance (by bots)
- [x] No stage can be skipped, and none can stick
- [x] Every line has a clip that is found
- [x] Seen on screen, or listed as not seen

## Progress log

- **P0, 29 Dec 2026.** Done, each with a test (`AirportSystemsTests`): customs and its window (`ScreeningDef`), the radar and scanner, suspicion, a weapon seen in public, the arrests, the runner (`HuntDef`), and the plane, its ramp and the scene aboard (`BoardingDef`).
- **P1 to P3, 29 Dec 2026.** The level from the kerb to the runway, its people, radio, objectives, furniture, a theme (calm on a muted string, the guitars from the chase), 28 voice clips, the scanner's model and sounds, a bar that shows what it beeps, the desk entry, story pages and photograph.
  - **How it was balanced:** bots play the whole level in one life: 21 of 24 on Agent with average aim, 11 of 24 on Secret with good aim, 8 of 12 on Covert with near-perfect aim.
  - **Found by the bots:** passengers fled through the staff door into the canteen's line of fire, because the handlers' hiding places were open to everybody. They now keep to their floor and all 54 reach the entrance in 37 s. A bot that wasted the case's eighty rounds had nothing left, so there are three spare guns that come back.
  - **Found by looking:** the first dressing was brown and dim, and read as a ministry. Pale panels, a speckled floor, more light and a dusk sky made it an airport. The hat shop had a street front on its inside wall.
  - **Drawing:** every view holds its frame time (worst p99 2.3 ms against 16.7). Five views are over the shapes budget of 5,000: departures 10,216 and 7,528, the lounge 8,272, baggage 5,988, check-in 5,092. Flat triangles are inside theirs. Kept: D-428. People behind the camera used to be drawn if their room was in view, on every level; they no longer are (`FigureView.InSight`), which took the worst view down from 12,156.
  - **Tests:** 4,540 pass and one measurement is skipped by design; the culling came after that run, and all 77 rendering tests pass with it.
  - **Not seen:** an arrest, the crowd running, the chase, boarding and the ramp closing, the suitcase gun being fired. **Not heard:** any of it: theme, voices, beeps, engines.

- **P4, 29 Dec 2026.** Two hostile reviews, one of the place and one of the rules. What they found:

| Found | Done |
|---|---|
| The plane was out of reach long before its count ended; on Covert nobody who stopped to shoot ever caught it | One speed, and the count is the last moment (D-434). Of 72 bots that stop to fight first, none misses it |
| Its clock and its line began before it had been seen | Starts when looked at, or after 8 s (D-435). Green lamps lead to it, and its engines are heard before that |
| Opening the case as the courier drew failed the mission | The rules lift when he draws (D-436) |
| Sprinting outran the barred door, and the whole ending played over the untagged bags | He slams it as he passes; the plane waits (D-437) |
| Quill said the door would open when it was waiting for the bags | A line for each case |
| A courier who had glimpsed the case could never be scanned; the back of a head was a match; scanning in check-in spoiled Covert | D-438. Two of the three now face the room |
| Agent was offered bags nobody had asked for | Only where the objective has them |
| The last view of the airport had no airport in it | The buildings have an outside (`Airport.Outside.cs`) |
| Customs was a small grey door, and its count read like a deadline | An arch, trays, a mark on the floor; the count in white and green (D-439) |
| Nothing said how to open the case, or that the last courier was by the staff door | A line on screen, and one from Hask |
| Signs pointed the wrong way; flight boards were cut in half; Quill's joke notices hung on the airport's walls; the café had bookshelves | All repainted or rehung |
| The road, halls, lounges and offices were bare or alike | Taxis, a road under the building, banners, a stall, trolleys, gates, a bar, stools, bags |
| Captions covered the reason for failing | They sit higher while anything is written there, on every level |
| The briefing, the ending and the story file disagreed about the plane | D-440 |

  - **Kept on purpose:** two HAVEN posters, as UNDERWORKS' shelter would advertise here; standing in the plane's road and being taken aboard from there (backlog).
  - **Bots now:** 21 of 24, 11 of 24 and 9 of 12 in one life; stopping to fight on the field, 20, 12 and 13 of 24.
  - **Seen:** stills of every changed room, the customs count at WAIT, the scanner refusing before customs, and the airport from the runway at five distances. **Not seen:** PUT IT IN NOW in green, and still nothing moving: the arrests, the crowd running, the chase, boarding, the ramp closing, the suitcase gun being fired. **Not heard:** any of it.
  - **Drawing:** worst p99 2.5 ms; the same five views over the shapes budget (D-428).

## Feedback

**Gavin's first play, 29 Dec 2026:** "fantastic, near perfect", and "otherwise perfect" but for these:

| He said | Kind | What was done |
|---|---|---|
| "Can we somewhat randomize the two scan targets [...] like theyre in random lcations each time vs same ones, samne appearances etc." | Design | Each is one of six people standing about in the halls, shops and lounges, picked afresh at every start, never two in one room (D-441) |
| "the third only appears once youve got the first 2" | Design | One of four men, at one of four places, comes in where the player isn't looking once two are scanned. Hask says he is in (D-442) |
| "can we also somewhat randomize the three baggage items to scan and not have them so obviously meridian, maybe a subtle logo on them or a tag on thembut not the whole bag" | Design | One of six ordinary bags in each of three rooms. All of them have a white airline tag; theirs has a small red ring on it (D-443) |
| "maybe a quip from quill that you can alternate your syuitcase into agun as well if needed, but doing so in civilian mode would be rather stupid" | New idea, asked for now | "That case opens into a gun, if need be. In civilian mode that would be rather stupid. You'd be grounded for life." Said in the second hall, a shop or a lounge |

- **Found on the way:** the game started every level with the same random seed each time, so none of this would have shown. AIRPORT now gets a new one (D-444). The man at the information desk could not be got in front of, so he is not one of the six.
- **Tests:** `AirportPickTests`. In 80 seeds every one of the twelve people and eighteen bags is picked, and the same seed picks the same; 24 bots with different couriers find and scan all three with no wrong face.
- **Bots now:** 20 of 24, 12 of 24 and 6 of 12 in one life (21, 11 and 9 before); stopping to fight on the field, 19, 9 and 9 of 24 (20, 12 and 13). Secret and Covert may be a little harder, as the bags take more looking for. The guards' aim is as he played it.
- **Seen:** stills of seventeen of the eighteen bags, two of the marked ones among them, and of the four passengers who were moved or turned. **Not seen:** the third courier coming in, or him at any of his new places. **Not heard:** the ten new clips.

## Result

Built, reviewed and played. His three points are in and waiting for him to play them.

**Changed in R52:** one grenade lies beside the Crimson 8 in lost property. If it isn't thrown, it is still in the pocket in PLANE (D-445).
