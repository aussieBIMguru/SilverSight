# R61: Release 2.0.0

*Started 31 Dec 2026 · Unattended · Status: Closed, 31 Dec 2026*

## Goal

Act Two goes out. A tested installer for 2.0.0 lies on disk, and every open item is either done or put off on purpose. Pushing and publishing are Gavin's.

## Settled questions

All by Gavin, 31 Dec 2026, asked in four batches.

| Question | Answer |
|---|---|
| UNDERWORKS, AIRPORT, RETREAT, FORTRESS and HAVEN were changed after he last played them | Accepted as they are |
| Act Two's ending and credits | Passed |
| RESCUE | "that plays very well"; its time to beat goes from 7:00 to 6:00 |
| Act One's times to beat | Keep the guesses |
| Gameplay faults to fix | A stray shot that jams a reader for good; whose blast it was |
| Gameplay faults to leave | Fights across water; guards in crowded rooms |
| Sound and screen faults to fix | Babbling clips; thunder indoors; subtitles and messages; the folder's layout |
| The gamepad | As it is, untested, and the README says so |
| Changing keys | The screen is put off |
| The United Nations | Renamed: the World Council |
| Names | A sweep of names, text and levels. No search for the game's own name |
| Laptops | The README says what it was tested on |
| The start-up that hangs | Look into it |
| Unbuilt ideas | None in 2.0.0, Act Three included |
| Stroud's scene in HAVEN | Can be skipped once it has been seen |
| Signing | Unsigned again |
| Old branches and work folders | "Assuming they are merged/commited after we can get rid of all of them" |
| README | Full refresh, no twists |
| When Act Two opens | Once COUNTDOWN is closed, as now |
| The licence | PolyForm Noncommercial 1.0.0 from 2.0.0 on; what was published before stays MIT |

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | The fixes | Each has a test | Done; see the table |
| P1 | The World Council, and the sweep of names | The council renamed; a list for Gavin | Done; the list is below |
| P2 | The hang | Explained, or closed with what was tried | Closed, not reproduced |
| P3 | The backlog cut down, old branches gone | What is left is short and marked "later" | Done but for one branch |
| P4 | README and pictures, Act Two on, version 2.0.0 | Read through; pictures looked at | Done |
| P5 | The installer | Built, and the published game run from outside the repository | Done; the installer itself not run |

## Done when

- [x] Every phase is done
- [x] 0 warnings, all tests pass (5,479)
- [x] Seen on screen, or listed in the handover as not seen
- [x] HANDOVER, DECISIONS and BACKLOG are current

## Progress log

**P0, the fixes**

| Fault | What was done |
|---|---|
| A stray shot jams a reader for good | Every reader and lock with a door in the campaign is steel, or opens when shot. A test goes through every level |
| Whose blast it was | Already right in the code: the backlog's note was out of date. It has a test now |
| Babbling clips | The voice maker tries several takes and keeps one about as long as its words. Three shouts were given a few more words (D-615) |
| Thunder indoors | Muffled and quieter under a roof (D-616) |
| Subtitles | A dark band behind them. That they cleared MISSION FAILED was already done in R51 |
| The folder's layout | Words keep clear of the small photograph; the last objective goes over to the page that used to be empty |
| Stroud's scene | Asked twice, it goes on to its last words, once it has been sat through (D-614). Tested in the sim, not seen as a moving picture |
| RESCUE's time | 6:00 |

**P1, the names.** The World Council in briefings, news, captions and story folder, and the newsreader's line said again. A sweep of names, text, levels and the notes for the music, from memory and with no web search, found no copied dialogue, no tune it knew, and nobody else's character or place.

**P2, the hang.** 41 starts in a row, of six kinds, all clean, the slowest 14.7 s. At one in ten, a run like that would come up about once in 75 tries. Closed; how to look if it comes back is in the handover.

**P3.** 63 work folders and 62 branches went, each checked to be in `develop` first. The backlog went from 447 lines to about 110.

**P4.** Four new pictures: STREETS, SURFACE, MANSION and AIRPORT.

**P5.** `SilverSight-Setup-2.0.0.exe`, 113.7 MB. The published game was started from another folder: title, both desks, BARRACKS, SURFACE and the news. 1.0.0's installer is kept in `artifacts\release-1.0.0`.

## Feedback

**31 Dec 2026,** before 2.0.0 went out: "a bug in A1M15 Lair, the charges have a huge counter 166666:40, we havent shipped v2.0.0 yet so can integrate the fix"

- **Bug, fixed.** The pumps' charges are not meant to go off in LAIR, so their fuse is ten million seconds, and the screen counted it down like any other. Such a fuse has a name now (`DeviceDef.NotThisMission`) and is never counted. Covert Agent only, as the pumps are. No other level has a fuse like it. The scripted player on Covert Agent checks it at each pump; that failed before the fix.

**31 Dec 2026,** also before 2.0.0 went out: "is there evidence to be found in missions 4, 5 and 6 of act 1", then "yes, be sure act 2 has evidence in each mission too"

- **Bug, fixed.** SAFEHOUSE, EMBASSY and ARCHIVE never had their evidence (left over from R22), so Act One's scene for all sixteen could not be earned. They have it now (D-629): the visitors' book on the table in the caretaker's front room, the guest list beside the visitors' book in the embassy's hall, and the carbon on the middle desk of the typing pool. Looked at on screen.
- **Act Two** has all sixteen already. A test now goes through every mission of both acts; another walks up to each of the three and takes it.
- **The installer in `artifacts\release` is from before this,** and must be built again. (It was, after the next two.)

**31 Dec 2026,** "can you make sure all guns look right as pickups, i think some smgs looked like sniper rifles. Not sure if worth reviewing which items could look less like files"

- **Bug, fixed.** A dropped gun was drawn as a few boxes, the same few for most long guns, and one pistol was not drawn at all. Each is its own full model now and lies still (D-630).
- **Quest items** are drawn as what they are: letters, books, cards, rolled plans, tickets and so on (D-631). Looked at, all of them, in the new `--bay pickups` and with `--drop`.

**31 Dec 2026,** "other small ones", five of them, done with Gavin away:

- **FREIGHTER, bug, fixed.** The two after the gangway stood on the open gallery, in plain view of the winch, and a party only waits eight seconds to be out of sight. They start behind the house's shut door and come out of it (D-632). A test looks at the house all the while.
- **COUNTDOWN.** The fuel on gantry two (D-633). The plane's chain of blasts does for any place now (`FuelDef`, `GameSim.PlaneLost.cs`). The scripted players have learnt not to fire towards it: before that, a stray round of their own ended some of their runs, as it will some of a careless player's.
- **Act One's ending.** The pause, the new line with a new clip, and Pemberton still (D-634).
- **HAVEN's launch.** The flat flames are gone: fire and smoke are thrown off the missile all the way up. **The two stutters** were the light in the rooms being worked out again, once as the lamps went and once as the red ones came on. The well alone takes 234 ms and was done in one frame. It is done on other threads now (`BakeQueue`), and only putting it on the card is left to the picture. Every power cut in the game gains by it.
- **HAVEN's way out.** Quill first, then the alarm, then a piece at a time (D-635, `SpreadDef`, `GameSim.Spread.cs`).

Seen in stills: the outro, the plume, the smoke after it, the fuel's end, fires caught and a heap come down. **Not seen:** a heap as it falls, and the two men coming out of the door. **Nothing was seen moving or heard,** the stutter included: its cause was measured and taken away, but only playing it will say that it is gone.

**31 Dec 2026,** "should we copyright or protect our ideas and concepts here, and note no intended likenesses"

- Two notes, on fiction and on the name, in the README and the notices, and a line in both acts' credits (D-636). Looked at in both, wide and 4:3. The installer was built again after it.

**31 Dec 2026,** "a general texture mapping review on signs in the game, things like exit signs, pictures in frames, carpets etc." (unattended)

- **The cause was one thing:** a picture was repeated by the metre, so a panel of any other size cut it off or began it again. Now each is shown whole, in every level (D-637). It covers signs, notices, paintings, posters, maps, rugs, flags, clocks, shop fronts, crates and cupboards.
- **Doors** had it too: a leaf 1.2 m wide wore the left half of its picture, with no handle, and one with a window began the picture again round it.
- **Two signs had no words on them,** only the top edge of their plate: REGISTRY and HARBOUR OFFICE, both painted again. SUMMIT's station had the top of a house number; it says CABLE STATION.
- **SUMMIT's two tunnel signs** were inside their lintels, and are on them.
- **Three exit signs pointed away from the way out** (PRISON's loading bay, SAFEHOUSE's ground landing, TOWER's top east stair): there is a left-hand one now.
- ARCHIVE's corridor runners repeat every 2 m, not 6, and a few very wide exit signs are narrower.
- Proven in `PictureFitTests`, over every level. All the pictures were looked at laid flat, and a sample of them in the game.

**31 Dec 2026,** "the doors that swing should ideally texture towards the handle not the hinge", "in safehouse there's some massive stretched textures outside on the buildings", "on the roof of agency and siege the ways in aren't solid from outside"

- **Doors:** the picture runs from the hinge on both sides, so the handle is at the edge that opens (D-638). One side had it at the hinge.
- **SAFEHOUSE:** the houses over the street and the yard had one window stretched up their whole height. They have one to a storey (`RoomDef.RailMetres`).
- **Ways in on a roof** were walls seen only from inside. RAID's stair, and TOWER's and SAFEHOUSE's, which were built the same, have outsides and a lid (`RoofHeads`). ARCHIVE's lift door stood alone at the roof's edge: it has a housing, and SIEGE's roof has it too, with the welded door full height.
- ARCHIVE's and SIEGE's chimneys had house windows on them: plain render now.

**1 Jan 2027,** after playing the campaign through: "i got through the campaign pretty cleanly", and some small ones

- **HAVEN, a dead man on the loudspeakers:** what Stroud says in the three corridors was held over if you ran past it on the way down, and said on the way up. Each line now lapses once that floor's dose is in.
- **HAVEN, killed mid lecture** ◆: his voice and his words on the screen stop at once, and half a second later Sparrow says "Well, that's one way to shut him up." (D-639). A new clip.
- **MANSION had no photograph** in its dossier. It has one: the front of the house at night. The test only looked at Act One; it covers both acts and RESCUE now.
- **Bullet holes left hanging in the air** when what was shot moved, shut or broke: a mark belongs to the thing it is on, moves with it, and goes when it does (D-640).
- **The pause menu's long objectives** were coloured on their first row only. Every row is, now.
- **Doors that guards and bullets pass through while open:** asked, and put to him (D-641, `BACKLOG.md`).
- **HELIOS** stays the job's name, and the weapon is the Eye of Ra (D-642, `ACT3.md`). Nothing in the game changes.

**1 Jan 2027, later:** "leave doors as is", "the floating bulletholes are the only issue that persist", and two ideas

- **Doors** stay as they are ◆ (D-643).
- **Bullet holes again.** Every shut door in every level was shot at from both sides, over 1,000 rounds, and each hole is the door's. Three ways were left for one to hang in the air, and are mended: half over an edge, in a room that isn't being drawn, and on HAVEN's plane, whose solid parts stay behind when it goes (D-643).
- **What flies off when a round lands** ◆: small bits and a puff by material, and a splash for water, with a sound of its own (D-644).
- **On people** ◆: a faint dark wisp, gone in a quarter of a second (D-644).

**1 Jan 2027, small things before shipping** ◆ (D-645, D-646)

- **Guards have more to say:** nine lines for seeing you where there were three, and one to three more for most other moments. Each level starts at a different one, and none comes round again until all have been said.
- **Last words,** now and then, in place of the cry: called out just after the shot, from their knees, head shots too (D-647). Fifteen of them, some harder (D-648). The first try was at talking level and would have been lost under the gun.
- **Eight death cries** where there were four, and they no longer share their turns with the grunts.
- **Body armour zips up** as it goes on.
- **From Claude's list, picked by Gavin:** empty cases out of your gun, a heartbeat when badly hurt, and the last three rounds in a magazine heard to be so.

## Result: for Gavin to decide

**Answered the same day (D-619):** 1 stays; 4 is the KLT-VARGA 74 now; 2 and 3 stay, as homage; 6 is deleted; 7 is mended. 5 was left as it is. The README has action from Act Two in place of the train carriage, the jungle and the freighter's deck: SURFACE's helicopter, QUARRY's ropes, a train through SUBWAY and a rope in UNDERWORKS' caverns. The installer was built again after this. **Gavin is playing both acts through on Secret Agent.**

1. **CRIMSON 8.** These notes say in public that its look came from another game's pistol (`ACT2.md`, D-220). A name that isn't a colour and a number, and two notes reworded, would settle it.
2. **The health and armour dials.** Orange on the left and blue on the right, as in the game they pay homage to. Two other colours would make them ours.
3. **"Agent" and "Secret Agent"** match the same game's first two difficulties, in order.
4. **KOLT-VARGA 74.** "Kolt" sounds like a real gun maker's name. VARGA 74 would do.
5. **The notes in `ai/`** name or hint at other works in a few places outside the homage: "007-style" (R37, D-209's neighbours, `KICKOFF.md`), a request about the soundtrack (R15), and a line in R51 saying that AIRPORT's brief used another game's mission as shorthand.

And two that aren't about names:

6. **`review-embassy-2`** holds 921 lines of throwaway tests, never committed. Can it go?
7. **`CLAUDE.md`** still says "and an in-engine level designer" on its first line.
