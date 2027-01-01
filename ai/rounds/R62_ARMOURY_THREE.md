# R62: Act Three's armoury

*Started 1 Jan 2027 · Act Three · Unattended · Status: Play-test · Then R63, then R64*

## Goal

In one test bay, `--bay proving`, Gavin can try every new weapon of Act Three on guards who wear helmets and carry swords, and see what the new people look like. No missions.

## Settled questions

| Question | Answer | By |
|---|---|---|
| Which weapons, and how do they work? | `ACT3.md` §3 | Gavin (D-651) |
| Who gets the katana? | Both agents | Gavin |
| Are the assassins' fights built? | No, only their looks | Gavin |
| How many rounds? | R62 weapons and enemies; R63 stealth, favours, drone tank, grapples; R64 swimming, last | Gavin |
| Is 2.0.0 out? | Yes, so Act Three's code goes straight onto `develop` | Gavin |

## In scope

Numbers are first guesses.

- **Dart pistol, harpoon gun, belt-fed gun:** guns, in `Arsenal.ActThree.cs`.
- **Katana and throwing stars:** the slash, the held cut, the block; stars are thrown and picked up.
- **Pulse disc:** a burst that stops electronics for 10 s. Drone tanks join it in R63.
- **Helmets:** the first hit to the top of the head rings, knocks it off and staggers; the next kills. The Longacre and the Opus Magnum go through. New looks only.
- **Guards with swords:** fire until about 6 m, then a shout, a run, a wind-up of 0.6 s that can be shot, blocked or stepped out of, and a heavy hit.
- **Fights across open gaps:** checked, and mended if they are broken (`BACKLOG.md`).
- **Looks:** Yin, Yang, Haoran, BlitzKrieg, Ice Queen, Kurayami.

## Out of scope

Everything in R63 and R64. The assassins' fights, and any mission. The radio spoofer and the distance microphone go with the stealth rules in R63.

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | The suite in parallel parts; the baseline | Green | Done |
| P1 | The bay, the dart pistol, the harpoon gun, the belt-fed gun | Each tested, and fired in the bay | Done; fired by tests, and seen in the hand |
| P2 | Katana, throwing stars, pulse disc | Each tested | Done |
| P3 | Helmets and swords on guards | A test for each rule | Done |
| P4 | Fights across gaps | A test that fails if either side can't hit | Done: nothing was broken |
| P5 | Models, sounds, the six new looks | Stills looked at | Done; sounds not heard |

## Done when

- [x] Every phase is done
- [x] 0 warnings, all tests pass; Acts One and Two's levels and loadouts unchanged
- [x] Seen on screen, or listed in the handover as not seen
- [x] HANDOVER, DECISIONS and BACKLOG are current

## Progress log

- **1 Jan 2027, P0.** `dev.ps1 test` runs the suite in three parts at once, from a copy in `artifacts/tests/bin`, so building can go on meanwhile. Before any of Act Three: 5,639 passed of 5,640, one skipped by design, in about 6 minutes.
- **P1.** Dart pistol, harpoon gun and belt-fed gun (`Arsenal.ActThree.cs`, `GameSim.ActThree.cs`). Whole suite passed with them: 5,646 of 5,647.
- **P2.** Katana, stars, pulse disc (`PlayerWeapons.Sword.cs`).
- **P3.** Helmets (`Outfit.Helmet`, `Figures.HelmetCovers`) and swords (`Guards.Sword.cs`). A guard's definition has a new field, so `assets/levels/halcyon.json` was written again; nothing else in it changed.
- **P4.** Fights across gaps were never broken: guards see and hit across them and so does the player, at five heights and depths of gap and across COUNTDOWN's silo on all three gantries (`GapFightTests`). Nothing to mend.
- **P5.** `--bay proving`, models, sounds, the pulse's ring, and the six looks. Stills were looked at. The helmets were olive at first, like Act Two's, and couldn't be told from them; they are bright steel now.

## Feedback

**First play, 1 Jan 2027.** Gavin's words, and what was done.

| Said | Kind | Done |
|---|---|---|
| "ice queens nose looks weird" | Bug | Noses and hands were painted in the ordinary skin whatever the face. Ice Queen, the twins, Haoran and BlitzKrieg have skin of their own colour now |
| "blitzkriegs brief will change a bit: an old school, large burly and heavily armored mammoth of a man, he solves problems with his fists and heavy weaponry, espionage is overrated type etc. If half the building is gone, you know he (was) in your building" | Design | `ACT3.md` §2 rewritten (D-679). In the gallery: a build of his own (`BodyBuild.Giant`), half as broad again, in scarred plate with mustard straps, a greying beard and a hard mouth. No taller yet: every pose shares its joints' heights |
| "strong attack w sword shows your arms over your face, ideally the main attack has a few different swing types" | Bug, design | The heavy cut raised the hilt, which swung the forearms into the view. It is drawn back low by the right side now. A tap has three strokes, in turn: across, back, and down. Damage and timing unchanged |
| "shuriken should be held outward as a weapon and tossed forward from there, should have more range and speed, and is a stealth weapon" | Tuning | Held flat ahead of the hand and flicked from there. Speed 30 → 48 m/s, drop 0.5 → 0.12 of a knife's, on somebody unaware 120 → 200, heard when thrown 2 → 0 m, when it lands 6 → 2.5 m (D-680) |
| "eventually we will also want some enemies that only have swords or swords and shurikens" | New idea | `BACKLOG.md` |
| "hush dart and harpoon gun [felt great], ideally they do a pose of going groggy when hit by a stun dart before collapsing" | Design | They sway, a hand to the head, then sag, for the 1.5 s the dart takes. They don't fight, call out or run meanwhile (D-681) |
| "Thresher, pulse disk ... felt about right" | Passed | |

Stills looked at: all three strokes and the heavy cut at three or four moments each, the star held and tossed, the sway, the gallery. Not seen moving.

## Result

Built 1 Jan 2027. The whole suite: 5,754 passed of 5,756, one skipped by design, in 347 s. The one failure was a list of pictures that the twelve new ones were not on; they are on it now, and that test and the other 2,069 to do with textures pass.

**To try it:** `.\dev.ps1 run -- --bay proving`. Keys 1 to 8: Lullaby, Narwhal, Thresher, katana, stars, pulse disc, and two older guns to compare. West, the six looks; east, the men with swords; north, the gap with helmets on the far side, then the room for the pulse disc.

**Worth checking by feel:** whether 0.6 s is enough warning of a sword; whether the held cut is worth the wait; the harpoon's range on land; whether two hits to a helmet is a nuisance or a pleasure.

**Left out:** BlitzKrieg's two guns, and a remark from Quill on helmets (`BACKLOG.md`).
