# R68: Achievements

*Started 2 Jan 2027 · Act Three · Unattended · Status: Play-test*

## Goal

Gavin's list of achievements, "some serious some not", is in the game: each has a picture, a slip comes up when one is earned, and a folder on each act's desk says what there is, without giving the story away.

## Gavin's brief

The list is Gavin's own workbook (`artifacts/achievements`, not in the repository): 16 for any mission, 55 for Act One, 52 for Act Two and 7 so far for Act Three. What was said of it on 2 Jan 2027:

- "ideally each has a basic icon tied to it that suits thenature of the achievement, can be a simple pixel art sort of thing, with a toast popup when you unlock it."
- "Can you assume for me which ones should be completely hidden, which should be name and mission identifiable without description, and which should show all before unlocking. Some are spoilers of sorts if we see descriptions too early. That or descriptios unlock once we beat a missionn at least once."
- "also update the excel after too when youre done with achievements so it lines up with the ingame names/requirement descriptions etc."
- "HOT STrt SHOULD BE FIRST 4 SECONDS OF THE MISSION, GIVEN YOU GET DROPPED IN FRONT OF THAT MANY".
- "sure, rename the ones that are controversial."

## Settled questions

| Question | Answer | By |
|---|---|---|
| When is one earned? | There and then, and saved there and then, whether the mission is won, lost or given up (D-744) | Claude ◇ |
| What does the page show of one not earned? | As much as it gives away: all of it, its name and mission, or nothing. All of it once its mission is closed at any clearance (D-743) | Gavin ◆, Claude ◇ for which is which |
| Where are they read? | A folder under The Story, one to an act (D-745) | Claude ◇ |
| Which names changed? | Fourteen, for being somebody else's or for a clash (D-742) | Gavin ◆, Claude ◇ for the words |
| HOT START | Four guards in the first four seconds of the mission's own clock; it can be done at every clearance from where the mission starts (D-746) | Gavin ◆ |

## In scope

The list, what earns each one, the file, the pictures, the slip, the folder, and Gavin's workbook brought into line.

## Out of scope

- RESCUE's, and those of missions not built: Gavin's to name.
- Any reward for having them.

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | What the sim has to remember: what put each person down, what the last shot did, how a helicopter ended | Tested for every way of doing it | Done |
| P1 | The book of 130 and the watch that gives them | Nothing it asks a level for is missing; rules tested both ways | Done |
| P2 | Pictures, file, desk, slip and folder | Seen on screen, at both widths | Done |
| P3 | Gavin's workbook | Names and words the same as the game's; the one Gavin wrote kept | Done |

## Done when

- [x] Every phase is done
- [x] 0 warnings, all tests pass
- [x] Seen on screen, or listed in the handover as not seen
- [x] HANDOVER, DECISIONS and BACKLOG are current

## Progress log

**P0 and P1.** `AchievementBook` is the list, `AchievementWatch` the rules, an act to a file. It looks at each step after everything in it has happened, changes nothing and draws no chance, so a mission plays the same with it. `Harm` is noted by whatever puts somebody down; anything that doesn't say is nobody's.

The test that asks every mission for whatever the rules name caught two that could never have been earned: RAID's plans come out of a safe and are never picked up, and CARRIER's lookout has another id than the one written. Every rule is tried: `AchievementRuleTests` has those for one thing happening, `AchievementStateRuleTests` those that hang on where a scene has got to, and a test holds that none is left out. Nearly all are shown what earns them and what nearly does. In most the scene is put where it would be and not played to, so what is proven is the rule; that the scene gets there is proven where its own system is.

**HOT START** (`HotStartTests`): a scripted hand with the Krieg that is issued, waiting a second for the picture to come up and turning no faster than a person can, kills four within the four seconds at all three clearances.

**P2.** 130 pictures of 16 by 16 dots, kept as letters in the code. Act by act at the desk (`DeskFeats`): every badge, the last case, the bonus at Covert, the act's own, and the lot. An old file is given what it has already done when it is opened; more than four at once is told of in one slip.

## Feedback

2 Jan 2027, before playing it:

| Said | Kind | Done |
|---|---|---|
| "can we add ones to all 3 acts for getting all evidence as well. CLUE FINDER, EVIDENTLY, PUZZLER" | Addition ◆ | Read off the file, so an old one is given what it has done. PUZZLER can't be had until Act Three is whole |
| FACTORY: UNEXPECTED ITEM, "Trigger the belt mechanisms"; DON'T SHOOT, I'M UNARMED, "Finish the mission without knocking anyone out that isn't holding a weapon"; LISTENING IN, "Hear both conversations without breaking connection" | Addition ◆ | All three (D-747). The scripted run of the whole mission earns the last two at every clearance, with nobody awake to it until it is loud |

## Result

What to play-test: whether the slip is in the way, its stamp's loudness, whether any is earned that shouldn't be, and which of the hidden ones should not be.
