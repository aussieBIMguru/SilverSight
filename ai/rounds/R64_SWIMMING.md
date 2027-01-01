# R64: Swimming

*Started 1 Jan 2027 · Act Three · Unattended · Status: Play-test · Then the missions, each to Gavin's brief*

## Goal

In `--bay proving`, Gavin can dive into a pool, swim down a flooded corridor, breathe in an air pocket, come up in a part of the building there is no other way into, and use the harpoon gun from the water. No missions.

## Settled questions

| Question | Answer | By |
|---|---|---|
| Is there swimming? | Yes, in short stretches: full up-and-down movement, about 40 s of air, air pockets | Gavin (D-654) |
| What works underwater? | The harpoon gun, and nothing else | Gavin (D-651) |
| How is water described? | It belongs to a room: `RoomDef.WaterY`, the height of its surface. A flooded corridor is a room whose surface is above its ceiling; an air pocket, one whose surface is lower than its neighbours' | Claude ◇: rooms stay the one structure |
| How do you go up and down? | Look where you want to go and push forward; Jump rises, Crouch sinks | Claude ◇ |
| How do you get out? | Jump at the surface to leap onto an edge, a ladder, or wherever it gets shallow | Claude ◇ |
| What is a gun for in the water? | The harpoon gun comes to hand by itself on going in, if it is carried; anything else is put away. What was in the hand comes back on getting out | Claude ◇: no wrong gun to be caught with |
| Can guards see you under the water? | No, nor shoot you. A dive from a height is heard | Claude ◇ |

## In scope

Numbers are first guesses.

- **The body in the water:** swimming, floating, leaping out, ladders, wading where it is shallow. Water breaks a fall.
- **Air:** 40 s, a bar on the HUD, a warning at 10 s, then harm until you breathe. It comes back in about 2 s.
- **Hands:** as above. Bodies and grapples are let go of.
- **Rounds:** a bullet goes no further than the surface. A harpoon does.
- **The picture:** the surface from above and below, and thick blue-green fog with the eye under it.
- **Sounds:** going in, coming up for air, the low hush below, the warning.
- **The bay:** a dock, a pool, two flooded corridors with a pocket between, a landing with a guard.

## Out of scope

Enemies who swim. Currents, and water that rises (CAVES' tide stays as it is). Any mission. Acts One and Two: no room of theirs has this water, and a test holds them to it.

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P1 | The body in the water | Each rule tested, and older levels move exactly as before | Done |
| P2 | Air, hands, guards and rounds | Each tested | Done |
| P3 | The picture, the HUD and the sounds | Stills looked at | Done |
| P4 | The bay | A bot swims there and back on one breath a stretch | Done |

## Done when

- [x] Every phase is done
- [x] 0 warnings, all tests pass; no room of Acts One and Two has swimming water
- [x] Seen on screen, or listed in the handover as not seen
- [x] HANDOVER, DECISIONS and BACKLOG are current

## Progress log

- **1 Jan 2027, P1.** `PlayerBody.Swim.cs`: no weight in water over 1.3 m deep; you go where you look, rise with Jump, sink with Crouch, and the surface holds you with your eyes just out. Looking a little down while afloat is not a dive. A fresh press of Jump at the surface is the leap out; held from below it only brings you up.
- **P2.** `GameSim.Water.cs`. Under water nobody sees you and no round reaches you. A splash carries by how hard you go in: about 9 m for a step off a dock, 28 m for a high dive, and nothing at all down a ladder, which is the quiet way in. The water reaches no further than rooms that have it: a doorway between two flooded rooms is flooded by the builder.
- **P3.** The surface is the tide's sheet, standing still and seen from both sides. Under it everything is seen through one thick blue-green fog, 15 m deep. The bar says AIR at the top of the screen, only while the breath isn't full, and turns red for its last ten seconds.
- **P4.** South of the lobby: dock, pool with a ladder, a shelf to wade out on, 18 m of flooded passage, a pocket of air, 22 m more, and a landing with a guard. A bot swims there and back; no stretch takes more than half a breath. Stills looked at: the pool from the dock, its surface from below, the passage, the pocket, the guard seen from the water.

## Feedback

**First play, 1 Jan 2027.** "swimming felt great as did hush dart and harpoon gun". Passed; nothing to change.

## Result

Built 1 Jan 2027, unattended; Gavin is to play it with R62 and R63, in `--bay proving`. 0 warnings. The whole suite passed but for one COUNTDOWN test, which called a private method by reflection with its old arguments; mended, and that class run again: 5,835 pass and one is skipped by design. What nobody has seen move or heard is in the handover. Judgement calls are D-671 to D-675.
