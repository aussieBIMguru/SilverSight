# R50: UNDERWORKS

*Started 29 Dec 2026 · Milestone M16, Act Two mission 9 ◆ · Unattended · Status: Play-test · After R49*

## Goal

`--bay underworks` is playable: a loud run through caves and an unfinished shelter under the mansion, men on ropes over ravines, three prisoners, the server with the airport plans, and Sparrow.

## Gavin's brief, 29 Dec 2026, in his words

- "It's a hybrid of a cavern network as well as bunker system, which indicates during the mission that Meridian is financing and devleoping shelter systems as a plot point"
- "We fight our way through various networks, rooms and caverns - the mission is generally action based from almost the get go as the Straus announces our presence to the forces there once we get in, and to 'give our special guest the reception they deserve'."
- "At the finale, we discover the plans for the airport attack where they plan to hijack and steal a commercial airliner mid flight, obtained via hacking a sever, Quill remarks on what was found with a mixture of horror and disgust, 'Eaglet, this is bad. Very bad. Their next target is an airport.', mix in subtle Quillisms."
- "In larger cavern spaces we have special ops balaclavan clad enemies rapel down, and sometimes rapel partway down hovering over over drops and shooting at us on the rapel vs leaving it. When we kill them, they instead fall from the rapels, screaming the full way down until they fade out. The first time after a few seconds, Quill remarks 'Well that was rather dramatic. Surely they could just rapel over solid ground.'"
- "At the end, a warped voice comes over our radios, warning us we shall proceed no further, and in the next room we're met with an arena type environment with pieces of cover and a ravine between. From the shadows, Sparrow steps forward, and a riff plays that suits his own theme as well as ours for the boss battle. Our handler remarks on the phone 'Wait... that's... Sparrow! Why would he be...'. He's cut off by Strauss, '... working for Meridia? You really should pay your agents better these days, it wasn't even a challenge to show your best the light. Sparrow, dispatch of this nuisance.' A warped voice, Sparrow, 'Sorry kid, it's just business.'.The riff/themek icks in at high action/octane, Sparrow jumps to cover and the battle begins"
- "Sparrow comes out of cover and moves between varous pieces, shooting at you once or twice. He very rarely atually hits you and seems to be pulling his shots, but there are various other ads that spawn and rapel down on his side that do try to hit you during the fight in waves when you get a shot on Sparrow, and he goes between cover."
- "He goes three rounds or so before a secret door opens to the right, that takes you up a corridor to light at the end of the tunnel from abiove with a ladder. Sparrow remarks when it opens 'Stop him, he's getting away!'. Quill remarks by radio 'Erm... I didn't do that, nor did Pemberton, he assures me. Something odd is going on here...'. The handler via radio remarks 'Eaglet get out of there, we need you in he field now more than ever if Sparrow's one of them.'. The door has slid open by now."
- "As we're going down the corridor, we get the dropping your shoulder when you shoot line from Sparrow."
- "It should feel a bit longer than previous missions, and fairly linear. It's similar in nature to Lair."
- "Secret bonus objectives: Disable communication relays, disrupts Meridian somewhat"
- "Covert bonus objectives: Rescue all prisoners. Throughout the mission there are three prisoners, two are hostages the third is in a torture lab and appears notably shaken, he has a bag over his head before you rescue him and then it comes off ater. They run back towards the house entry of the level to escape"

## Settled questions

| Question | Answer | By |
|---|---|---|
| Name | UNDERWORKS | Gavin, 29 Dec 2026 |
| The plan on the server, and missions 10 and 11 | The couriers tagged in AIRPORT are the hijackers, carrying the cold cases aboard; PLANE is the airliner they take | Gavin, 29 Dec 2026 |
| Layout | Caves and finished shelter alternate, one way through, about a third longer than MANSION | Gavin, 29 Dec 2026 |
| Dying at Sparrow | "replay but you get a vest and some ammo before the fight. It's meant to be a bit hard of a level, no checkpoints as per usual" | Gavin, 29 Dec 2026 |
| How is it run? | Unattended to the end, with a hostile review | Gavin, 29 Dec 2026 |

## Defaults unless Gavin says otherwise ◇

- **"Straus"** is Aurel Stroud, in the voice he has had since CHAMBERS.
- **Sparrow is written without he or she** (Act One lets the player be either), so Hask says "Why would Sparrow be...". Sparrow never dies and is never unmasked.
- **The secret door:** nobody says who opened it. The fair clues are the missing shots and the shoulder line.
- **Prisoners** (Covert only): freed, they run back to the way in on their own and are safe there. The third is in the lab with a bag over the head. Shaken; nothing worse is shown.
- **Relays** (Secret and up): shot or smashed, one in each half of the level.
- **Hidden evidence** and the Meridian's mark, as in every mission.
- **Music:** both riffs. Sparrow's slow and bent from the first cave; in the fight a theme of its own, fast, the two trading bars.

## Layout

House stair → **entry post** (Stroud's welcome) → first cavern, ropes → **shelter rooms**: bunks, stores, a growing room → ravine and bridge, men hanging on ropes → **cells and the lab** → pump and generator caves → the great cavern → **server room** → ready room (guns) → Sparrow's arena → hidden corridor → ladder to the light.

## Out of scope

AIRPORT and PLANE themselves. Any checkpoint. Unmasking Sparrow.

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | **The unknowns first:** men who hang over a drop, fire, and fall screaming when hit; Sparrow's fight (pulled shots, helpers on ropes, no yielding); the bag that comes off | Each has a test | Done |
| P1 | The ground, walkable from the stair to the ladder | A walk; inside the drawing budget | Done |
| P2 | People, objectives, radio | Bots do every stretch at each clearance; every objective met | Done |
| P3 | Dressing, light, themes, voices, the desk | Stills looked at | Done |
| P4 | Hostile review, fixes, write-up | Findings dealt with | Done |

## Risks

- **Sparrow must feel dangerous while missing.** The helpers carry the threat.
- **Men over a drop** stand on nothing: nothing that walks, searches or answers an alarm may ever move them.
- **Length.** One death near the end costs the whole level; ammunition and armour must be fair on the way.

## Done when

- [x] Every phase is done; 0 warnings; all tests pass
- [x] It can be done from start to end on each clearance
- [x] Sparrow can't be killed by anything, and the fight can't stall
- [x] Every line has a clip that is found
- [x] Seen on screen, or listed as not seen

## Progress log

- **P0, 29 Dec 2026.** Done, and each with a test: men who stop part way down a rope and fire, one to a rope, who fall screaming when killed (`Guards.Hang`, `HangTests`); a radio line for the first of them (`RadioCueDef.WhenFallen`); Sparrow's duel (`Guards.DuelPull`, `DuelPullTests`): a scene first in which nothing counts, shots at where you were 0.45 s ago, helpers down ropes, withdrawing after three rounds; a bag over the head that comes off with the ropes (`HeldDef.UntilFreedWears`); Sparrow's mask and coat; a warped voice, in a room and on the radio (`VoiceEffects.Warped`). A bug found on the way: any duel won would have told the ending that Corvane was spared; now only one whose loser can be. The Act Two documents say the couriers are the hijackers. 4,329 pass. **Not seen:** the pose on the rope, the fall, the mask, the bag. **Not heard:** the scream, the voice.
- **P1 to P3, 29 Dec 2026.** The level from the stair to the wood, its people, radio, objectives, furniture, two themes, 30 voice clips, the desk entry, story pages, photograph, and Sparrow's page stamped DEFECTED once it is closed.
  - **How it was balanced:** bots fight each of five stretches and the duel on every clearance, and must win the share the tests ask for. No bot has fought the whole level in one go, so nothing measures how hard that is.
  - **Music:** the caves have both riffs, Sparrow's at half pace on a bent string. The fight has a theme of its own (`Music.DuelThemeOf`): calm while they talk, at the full from its first note when the shooting starts.
  - **Found by looking:** the first act's cave rock is nearly black, so no lamp could light it and neither Sparrow nor the men on ropes could be seen. The caves now have a pale limestone of their own.
  - **Found on the way:** Quill's line about the airport would have been said in Hask's voice, as the objective had no voice of its own (`Voices.SpokenBy`). One man for the ropes stood outside his room and was silently left out; `UnderworksTests` now looks at the built level's problems too.
  - 4,387 pass, 1 not run by design. Drawing: worst view 3,276 shape and 7,738 flat triangles, inside the budget.
  - **Seen, in stills:** most rooms, the scene, Sparrow's mask, a man on a rope, one falling, the way out, the wood. **Not seen:** the bag coming off, the secret door opening, the level in motion. **Not heard:** any of it, music, voices and scream alike; only measured.
- **P4, 29 Dec 2026: the first hostile review (rules, bots and fairness).** Seven faults, all fixed, each with a test that fails on the code before it (`UnderworksReviewTests`):

  | Found | Fixed |
  |---|---|
  | The officer with the only card could be knocked down the chasm, and the mission with him | Nobody is shoved over a drop; what a guard carried lies where he last stood on safe ground |
  | Sparrow's helpers saw nobody who stood back from the edge | They land at the edge; one in the second round on Agent, two in the third |
  | In one life the level was close to unwinnable (8 in 48 on Agent, 3 in 48 on Secret) | Fewer people, rope men aim worse, a vest at the entry post in place of the lobby's |
  | Going straight in after the copy put the scene's last line in the middle of the fight | The scene has the air to itself, and the door waits 8 s |
  | Sparrow could be watched standing "gone" in an alcove | A wall of rock across each |
  | Ropes came down while you were still on the open bridge | They wait for the rock |
  | You could run dry on Sparrow, with no way to win or lose | Two guns on your side, which come back |

  Tried since, and sound: grenades, a knife and blows on Sparrow from the scene on; leaving the arena in the scene or the fight; a grenade at the relays, the reader and the server; a prisoner killed. **Now seen, in stills:** the bag on and off, the secret door shut and open, a spare gun.

  The whole level in one life is now a test (`UnderworksWholeTests`): last measured at 8 in 16 on Agent (average), 4 in 16 on Secret (good), 10 in 12 on Covert (near-perfect).

- **P4, 29 Dec 2026: the second hostile review (place, story, radio, look and sound).** Fifteen findings, and one of five suspicions borne out. The radio is now tested by the real length of each clip, for somebody who runs all the way (`UnderworksRadioTests`; its first five fail on the code before):

  | Found | Done |
  |---|---|
  | Straight from the server to Sparrow, lines ran late, out of order and into the fight | The arena's door opens 17.5 s after the copy, so that the plans and the warped voice are heard first; the scene's clock starts when its first line does. Hask's "Then that has to reach me" is gone: it said nothing the objective doesn't |
  | "Sparrow, dispatch this nuisance" was always cut off | Each line of the scene begins as the one before ends; it is shorter for it (18.6 s, from 21) |
  | After the fight Hask was cut or lost, and the shoulder line came on the ladder | Quill, Hask and Sparrow follow each other, and the door in the rock takes 11 s to be wide enough: the shoulder line falls in the corridor |
  | "Give our special guest the reception they deserve", and the line on the Meridian's money, were lost at a run | They may be said in the next rooms too |
  | The secret door had a dark outline | Framed in rock, with lips of stone about it like those along the wall |
  | The work lamps and floodlights looked switched off | Their heads glow |
  | The way on from the great cavern was dark | A small lamp by it |
  | The rack "with all the lights on" had none | It has |
  | The briefing had the stair under MANSION's table; the dossier had a mark in every room; a poster was behind lockers; two comments were untrue | Put right |
  | A guard left alive could bring the fight's music in over the scene (only suspected; true) | Not while people talk |
  | The plank bridge is a wall of rock with planks on it | Left: a room's floor goes all the way down in this engine. In the backlog |

- **Gavin, 29 Dec 2026, from a first look:** "the caverns are quite bright in some areas. i don't mind it not being a dark level but somewhat moody lighting at least". The caves have half the light of their own that they had, the lamps stand in pools, and the arena is a cold floodlit stage. The guards see as well as before: at first the gloom hid the player from a man 11 m off (`SensesDef`, D-415).

- **P4, 29 Dec 2026: are the rooms too bare?** (Gavin asked for a reviewer to consider it.) A third reviewer looked at every room: most have enough; the lobby, the second relay's room, the cell block, the servers' back room and the plain rock passages were bare, and the caverns said nothing of building work. Added: a chair, screen, carpet and luggage in the lobby; tape machines, a map and pipes by the relay; pipes, a bench and a clock along the cells; props and pipes in the tunnel; spoil, delivered cases, timber and wall panels in the caves. Put right: a man for the servers' party stood inside a crate (`NobodyIsPutInsideAThing`), a map behind lockers, a board that was a piece of another room's wall, a line in the air over the plant, ivy cut off square. The arena was left as it was, on the reviewer's advice.

## Feedback

**Gavin's first play, 29 Dec 2026** (the build before the dressing above):

| He said | Kind | What was done |
|---|---|---|
| "Still quite bright vs moody in what i played" | Tuning | The caves' own light 0.21 → 0.155, the chasms' 0.20 → 0.11, the finished rooms' 0.30 → 0.16; work lamps reach 12.5 → 10.5 m and strips, floodlights and passages are lower. Guards still see as if it were lit (`TheGloomHidesNobody`) |
| "Some larger rooms a bit sparse, e.g. the torture room" | Design | `Underworks.BigRooms.cs`: the lab has a second couch behind a screen, a trolley, a drip, tape machines, a watcher's desk and a dark window; the planning room has desks and an airliner's cabin marked out in tape and chairs; more in the pumps, generators, ravine and ready room |
| "Agent felt quite light on enemies, secret about right" | Tuning | Four of Secret's men are on Agent too |
| "Sometimes rapel ropes drop but noone goes down them" | Bug | Every rope on the list came down however few men there were: four for two men in the great cavern on Agent. Now one for each man at most, in every level (`NoRopeComesDownThatNobodyIsComingDown`, seen to fail first) |
| "May be worth having gaps/black areas in ceiling where rapels can come down from" | Design | A black hole with a broken rock edge over each of the 15 ropes |
| "The scream sound is a bit too loud but about right otherwise" | Tuning | Volume 0.9 → 0.55 |
| "Too much body armor [...] leave the one about halfway, lose the rest for this level" | Design | Five vests → one, in the guards' room by the cells; the one before Sparrow went too (D-416). The guards' aim is × 0.43 on Agent and Secret to make up for it (D-417) |
| "Its night when you leave not day" | Design | The wood has MANSION's night sky, and the moon comes down the shaft |

**The balance, by 48 whole runs each, before and after:** Secret 16 → 19, Agent 21 → 16; Covert 10 → 12 of 12. Sixteen runs were too few to go by, so the test now does 48. **Not heard:** the scream at its new volume. **Not seen:** any of it moving.

**Gavin's second play, 29 Dec 2026:** "ok that was awesome", and one idea:

| He said | Kind | What was done |
|---|---|---|
| "maybe make the data copier timed and theres a wave of 2 from the prior room and a wave of 2 from the side room at 10/20 seconds of the 30 second countdown maybe? the rooms a bit dull otherwise" | Design | A 30 s copy, counted down at the top of the screen; two men from the planning room at 10 s and two from behind the racks at 20 s (three on Covert), instead of the men who came as you walked up (D-418, `WhileThePlansAreCopied_TwoComeFromEachSide`) |
| (found by the bots while testing it) | Bug | A guard who rolled to the edge of a drop could be left with only his heels on it, and walk off into it with his next step. The officer with the amber card did; the card stayed on the ledge. Guards who roll or are knocked now stop at the edge, in every level (`NobodyIsKnockedOverTheEdge`, seen to fail first) |

**The balance after it, same 48 seeds:** Secret 19 → 19, Agent 16 → 10, Covert 12 → 10 of 12. Agent is now exactly at the least the test allows. The bots stand in the open by the server for the whole copy. **Not seen on screen:** the countdown and the two waves.

The two men from the planning room are declared after the prisoners in `Underworks.People.cs`: a voice goes by a person's number, and putting them earlier left all three prisoners without their clips. 4,415 tests pass after this.

## Result

Built unattended and reviewed three times (rules and bots; place, story and sound; dressing). `--bay underworks`, or the desk in a Debug build. Then played once by Gavin, and changed as he asked. 4,414 tests pass and one measurement is not run, by design; inside the drawing budget (worst views 2,772 shape and 8,186 flat triangles). Bots that never take cover finish it in one life 16 times in 48 (average, Agent), 19 in 48 (good, Secret) and 12 in 12 (near-perfect, Covert).

- **Seen, in stills:** every room; the scene; Sparrow; a man on a rope and one falling; the bag on and off; the door in the rock shut and open.
- **Not seen on screen:** anything moving.
- **Not heard by Claude:** both themes, the 29 clips, the warped voice, the scream. Gavin has heard the scream.
