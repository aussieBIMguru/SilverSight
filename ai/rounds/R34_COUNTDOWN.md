# R34: COUNTDOWN, hostile review and fixes

*25 Dec 2026 · Mission 16 ◆ · Unattended · Branch `r34-countdown` · Status: in progress*

## Goal

Find what is wrong with COUNTDOWN ([`R31_COUNTDOWN.md`](R31_COUNTDOWN.md)) as a stranger would, and fix it, worst first. Gavin's bars: "ensure levels end up feeling/looking like their theme and somewhat decent"; "the levels tend to feel a bit too broad/open so you can bypass a lot of them"; on Agent the clock "should never be the reason anyone loses" but should still be felt; and this is the game's ending, so it should be the hardest fight and take a good player several minutes, not one.

The settled answers stand ([`proposals/FINALE_SETTLED.md`](../proposals/FINALE_SETTLED.md), COUNTDOWN).

## The review

Done before anything was changed, on the build as R31 left it (`9d1fa41`).

**Stills** (nineteen, guards frozen, in `artifacts/`, not committed): `b01-lift`, `b02-window`, `b03-stair`, `b04-hall`, `b05-g3w`, `b06-g3down`, `b07-g3gate`, `b08-g2`, `b09-g2s`, `b10-g1`, `b11-pump`, `b12-g1clamp`, `b13-pit`, `b14-pitup`, `b15-booth`, `b16-trench`, `b17-trench3`, `b18-jettyback`, `b19-pitstair`.

What they show. The silo itself reads: from the lift you see the launch desks and the red nose through the glass; from a gantry the grated deck, the yellow rail, the white missile with its black roll marks, the striped lips of the decks above; from the pit the launch table and the missile going up out of sight. A stranger would say "a missile silo". The computer hall (tape drives) and the fuel tanks read. What does not: looking down the shaft from a rail there is only wall and striped lips, no other deck and nobody on one (`b06`); the stairs are bare concrete wells (`b03`); the pump room is one engine block and a crate on a grating (`b11`); the flame trench is a brown corridor with one block in it (`b16`); from the jetty the volcano is one flat dark wall (`b18`); Varrick is a small still figure at a desk (`b15`). Nothing is black and nothing is burnt white.

**A bot against the live garrison** (new: `CountdownBot`, `CountdownFightTests`; the level had never been fought). Three goes each by the average and the good bot at each clearance, as R31 left it:

| Clearance | Average bot | Good bot |
|---|---|---|
| Agent | Dead on gantry three all three times, 61 to 68 s in, five or six killed | Finished twice in **163 and 166 s** with all 32 dead; died once in the pit. The count was stopped 76 to 90 s in with **510 to 524 s left**; the least it ever showed was 3:32 |
| Secret | Dead in the control room or on gantry three, 9 to 50 s | Dead on gantry three or two, 46 to 66 s |
| Covert | Dead in the lift's doorway in 3 to 6 s | Dead by gantry two, 43 to 66 s |

**Bypass**, tried: no gantry can be skipped (R31's tests hold), and the rail cannot be hopped. But all four junction boxes are in plain sight from the pit's doorway, so the pit is four shots from the door, a wait on the stair and a dash to the trench; and Varrick can be shot.

## The fault list, worst first

1. **It is over in under three minutes, and the fight is the wrong shape.** A regular player's bot is on the boat in 165 s. The game's last level is its shortest. The fight is hardest in its first half minute (seven men converge on the first gantry, with no armour to find before the second) and easiest at the end: the pit, which should be the hardest fight in the game, is six men and four boxes.
2. **The clock is not felt at all.** On Agent it never shows less than three and a half minutes, and it is stopped with over eight minutes on it. It is told only at 60, 30 and 10 seconds, which nobody will reach. It cannot be why anyone loses, and it cannot be noticed either.
3. **The pit can be skipped.** All four boxes can be shot from the doorway you come in by. Nothing arrives as they break: "break them under fire" is break them at leisure.
4. **Varrick can be shot**, which ends his scene before it starts: no telephone, no line going dead, which is the whole of the story's last beat. And he never moves: he is at the same angle talking, telephoning and (not) falling; he and his floor are gone between two frames.
5. **The missile does not go.** Out of time, it is deleted with a bang. The one thing the whole game has been heading off is not shown.
6. **Nothing happens in the flame trench.** "As the roof comes in" is a plain run past two men. On Covert the ninety seconds are a count over a corridor.
7. **Nothing is spoken.** Thirty-odd lines of radio and of Varrick, who "is never quiet", are subtitles in silence; and he would speak in a guard's voice if he spoke.
8. **You cannot see the silo's other decks.** Down the shaft is blank wall. (The men on them cannot be shown: the engine has no opening through a floor.)
9. **The dull places**: the trench, the pump room, the stairs, the jetty's view back. The Meridian's symbol is nowhere.
10. **No way of telling how the count stands without looking up**: it is the HUD's number and a picture on a wall that never changes. Small.
11. **Outfits**: the garrison wear CAVES' grey. Settled as Varrick's own people in grey boiler suits and hard hats with a house guard; LAIR is making those in another branch. For the merge, not for here.

## What was done

*(filled in as each is fixed)*
