# R65: Act Three's dossier

*Started 1 Jan 2027 · Act Three · Attended · Status: Play-test · Before [R66](R66_CARRIER.md), CARRIER*

**◆** is Gavin's. **◇** is a default he can overrule.

## Goal

Act Three has a place to hang its missions: a third tab on the desk, its sixteen cases and its bonus, a story folder of its own, and orders written the way this act's are. A mission then only has to be built and added.

## Settled questions ◆ (1 Jan 2027)

| Question | Answer |
|---|---|
| What does it look like? | Loose papers, carried on the run. Once CARRIER is closed it is the stolen jet's cockpit, with a map and a fuel gauge |
| Who writes the orders? | Eagle and Sparrow, in notes to each other. "quill and hask lend support, eagler and sparrows notes for each other is cool" |
| How are the contract killers kept? | A wanted page each: an outline at first, filled in once met |
| What shows, and when? | The tab comes with HAVEN closed. CARRIER first, the rest sealed, in three parts; ERRAND is the bonus, sealed until HELIOS is closed |
| Who sees it? | Development copies only, until the act is finished, as Act Two was. `--act-three` shows it in any copy |
| What does its story folder know? | Only what the two of them know at the start. Nothing later is in it |

## Defaults ◇

- **The killers' pages are locked tabs until CARRIER is closed,** because its third piece of intel, the contract on both agents, is how anybody learns there are three of them. Then three outlines, and each is filled in by the mission that meets them: VILLAGE, CASINO, TEMPLE.
- **The map marks only cases that are open or closed,** and only where the plan already says where a case is. The rest read NO FIX until their briefs.
- **The fuel gauge is only for show:** what would be left after flying to the case picked. It stops nobody.
- **CARRIER's folder can be read now,** from its brief, though there is nothing to play. Its words are a draft for Gavin.
- **Favours** are shown as the other agent's on every case, and Quill's on ERRAND, until a brief says otherwise.

## Out of scope

CARRIER itself (R66). CARRIER's pages in the story folder, which need its evidence. Act Three's ending and credits, and the last line of Act Two's.

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | A third act: cases, tab, ladder, hidden in a release | Keys go to it and back; a copy without it says nothing | Done |
| P1 | The story folder and the wanted pages | It opens knowing only the start; tests hold it to that | Done |
| P2 | Orders as notes between the two, and CARRIER's folder | It reads from the desk, and can't be started | Done |
| P3 | The look: loose papers, then the cockpit | Seen in stills at both widths | Done |
| P4 | Documents, whole suite, smoke | Committed | Done |

## Done when

- [x] Every phase is done
- [x] 0 warnings, all tests pass
- [x] Seen on screen, or listed in the handover as not seen
- [x] HANDOVER, DECISIONS and BACKLOG are current
- [ ] Gavin has looked at it

## Progress log

**P0 to P3, 1 Jan 2027**, built and committed together.

- **The act:** `Cases.ActThree.cs`, with who goes in, who gives favours and the part each case is in. `ScreenFlow.ActsOf` replaces the two-act checks. The third tab was wider than the other two and cut its own name short, so tabs are now as wide as their names.
- **Cards and passes** count three acts as "16, 16, 3": there is no room for the totals.
- **The story folder** is `StoryBook.ActThree.cs`. At the start it has a cover, how things are, both agents, sixteen locked cases, three locked subjects, Hask, Marsh and Quill. A test lists what must not be in it, from the weapon to the killers' names.
- **Orders by hand:** `MissionDef.OrdersFrom`. Eagle's in blue ballpoint on a page torn from a notebook, Sparrow's answer in black under the photograph, Hask's pencil below.
- **Found on the way:** asking for the ending of an act that has none would have opened an empty screen, or played Act One's.
- **Looked at:** 30 stills, at 16:9 and 4:3. Corrected from them: the tab, CARRIER's place running off its sheet, a stamp over the photograph, one line of Hask's alone on a page, and the killers' pages running to two.

**P4, 1 Jan 2027.** 0 warnings; 5,884 of 5,885 tests pass, one skipped by design, in 405 s. Smoke picture looked at.

## To look at

`.\dev.ps1 run -- --screen act3.cases` opens it whatever your file has closed (Enter on CARRIER to read its folder). `act3.cases@1` is the cockpit, `act3.cases@7` the same further on, `act3.story16@10` two of the wanted pages.

## Feedback

**1 Jan 2027, Gavin: "great".** FACTORY and COMMAND to go somewhere not covered yet, "maybe south america", and the undersea base in an ocean. Done: the desert in Chile, and the Indian Ocean (D-690). Then COMPLEX and LAUNCH to major parts of China, since the Chinese are helping: Shenzhen and the Gobi (D-691). Only HELIOS reads NO FIX, and always will.

## Result
