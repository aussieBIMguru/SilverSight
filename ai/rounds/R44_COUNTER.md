# R44: COUNTER

*Written 27 Dec 2026 · Milestone M15, Act Two mission 4 ◆ · Unattended · Status: Planned · After R43*

## Goal

`--bay counter` is playable: a decoy in a delegate's chair when the council is seized, then a building taken back in the dark, ending above the council chamber and face to face with a man holding the Secretary-General.

## Settled questions

| Question | Answer | By |
|---|---|---|
| Where? | Inside a UN headquarters only, at night | Gavin |
| Start | As a decoy representative before the council; it is taken hostage; you slip out of the back of the room | Gavin |
| Kit | A dead drop in a supply room: night vision goggles and a silenced Longacre | Gavin |
| Style | Stealth | Gavin |
| The chamber | Their guards taken from above, one at a time, to rescue the council | Gavin |
| End | A tense stand-off: rescue the head of the UN | Gavin |
| Side objectives | Cut the power; collect the dead drop; rescue hostages | Gavin |
| Route? | As drafted | Gavin |
| Is the grey-haired man among the council? | Yes, and nothing points him out | Gavin |
| If a guard is seen to fall? | A fight on a clock on Agent and Secret; failure at once on Covert | Gavin |
| How is the stand-off won? | Lights out, then shoot: emergency lights come back for it, and you put out the lamp over him | Gavin |
| Is the power Secret's job, when the goggles need the dark? | On Agent it goes out by itself as you reach the gallery stair. On Secret and Covert you do it | Claude, default |
| The emblem | Our own, not the UN's | Claude, default |

## The way through

Agreed with Gavin in words, 27 Dec 2026. You leave the chamber at the bottom and come back to it at the top.

| Stage | Place | What happens | What ends it |
|---|---|---|---|
| 1 | **The council chamber** | Seated, a name card in front of you. A speech. About 20 s, skippable on a replay. The doors open; shots into the ceiling; lights stay on | You are at the back. Crouch, and out behind the interpreters' curtain |
| 2 | **Interpreters' corridor** | Unarmed. Two men to avoid or strike | The supply room |
| 3 | **Supply room** | **The dead drop**, in a floor polisher: goggles, `longacre_s`, `crimson8` | |
| 4 | **Delegates' floor** | Lounge, press room, offices. **Staff hostages** in two groups. Quiet work, lights on | A pass, from the man in the press room |
| 5 | **Plant level** | **The power.** Down among pipes to the switch room. From here the building is dark and yours | The goods lift shaft's ladder, up |
| 6 | **Records and gallery stair** | Somebody has been in the records room and gone (the turn) | |
| 7 | **The gallery** | A ring above the chamber. Eight guards below among the council. One at a time | All eight down |
| 8 | **The chamber floor** | Emergency lights thud back on. The last man stands under one with the Secretary-General in front of him | Put out the lamp, goggles on, one shot. Then out through the great doors |

## Rules it needs

| Rule | What |
|---|---|
| **Night vision** | Gadget key puts them on and off, 0.5 s. A shader mode: green, grain, dark lifted, bright lamps and muzzle flashes bloom. A flashbang or a restored light whites it out for 2 s. No battery |
| **Lights out, for a building** | One breaker drops every lamp it names. Make the switch a call in the sim that a breaker, an objective, a script or a radio call can each make, and that can put the lights back after a time: Act Three wants it (`BACKLOG.md`). **In P0, prove the baked light falls and rises in one frame's budget across 40 rooms.** Guards without a torch then see 6 m, and only what moves; a few carry torches |
| **A watched room** | Each chamber guard glances at one other every 6 to 10 s, and the pattern can be learnt from the gallery. A man seen to fall, or found, starts a clock before they turn on the council: 7 s on Agent, 4 s on Secret. Until it runs out it is a fight you can win. **On Covert being seen fails the mission at once** |
| **The stand-off** | The captor holds the hostage as a shield under one emergency lamp, talking. **Lit, he follows you round and there is no clean shot.** Shoot the lamp out: he is blind, swings the wrong way, and his head is clear for about 3 s (Covert 1.5). You are blind too without the goggles. Miss that and he fires at the next sound. Wait longer than 40 s with the lamp lit and he fires. A hit on the hostage fails the mission. Hask says once, quietly: "He can see you. Do something about that." |

Killing nobody isn't required. Stunning or striking in stages 2 to 6 is quieter.

## Mission

Loadout: nothing; the drop. Objectives in [`ACT2.md`](../ACT2.md) §2. "Collect the dead drop" and "free the council" are on every clearance, because the mission can't be finished without them.

**The man who isn't frightened** (`ACT2_STORY.md` §1): grey hair, end of the second row. Freed with the rest, he says "Good evening" as he passes. No subtitle marks him out. His cufflink is the symbol.

## Looks and sound

Before: warm wood, pale carpet, a horseshoe of desks under a great pale disc, flags of our own invention. After: black, green, and a red exit sign. New: the chamber, desks with lamps and headsets, interpreters' boxes, the gallery. **Theme:** a stealth mission's: almost nothing while calm. A held string note, a pulse that quickens as the guards go down, and Eaglet's riff a few notes at a time on one muted guitar string. Seen, the full band. It stops dead for the stand-off, and the riff comes back whole on the shot.

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | The dark and the goggles, in a test bay | Seen in stills with and without; the frame is held | |
| P1 | The building, its hostages, the drop, the power | A scripted player reaches the gallery on each clearance | |
| P2 | The gallery and the stand-off | Each can be won, and lost for a reason the screen gives | |
| P3 | The opening scene; dressing, theme, lines, dossier | Five stills that say "a council chamber", lit and dark | |

## Done when

- [ ] Every phase is done; 0 warnings; all tests pass
- [ ] A bot clears the gallery without a hostage hurt on Agent and Secret
- [ ] The dark is dark without the goggles and readable with them, at the default brightness
- [ ] Act One's levels look exactly as they did: stills compared
- [ ] The stand-off can't be won with the lamp lit, and always can within its time once it is out
- [ ] Seen on screen, or listed as not seen

## Progress log

## Feedback

## Result
