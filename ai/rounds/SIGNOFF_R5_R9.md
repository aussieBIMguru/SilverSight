# Combined sign-off: R5 to R9

*Written 23 Dec 2026, after five rounds built unattended in one run (D-91, D-99). Gavin plays them together; his notes go under Feedback here, and fixes follow `ai/workflows/PLAYTEST.md`.*

Each round has its own full sheet. This page is the order to play them in and the questions that matter most. About an hour.

Run with `.\dev.ps1 run -- <arguments>`. N switches day and night, F9 shows what guards are thinking, any key restarts after dying.

## The order

| # | Launch | What it shows | The question | Full sheet |
|---|---|---|---|---|
| 1 | `--bay dummy` | One guard walking a loop, who sees and hears nothing. Shoot him in different places; hit him with F. | Do the reactions and falls look like a person? | [R5](R5_GUARDS_NOTICE.md) |
| 2 | `--bay guards` | The garrison by day. Sneak; be seen; be heard; hide; hold one up. Then `--night`. | Is being noticed fair: can you tell why, and how close you can get? | [R5](R5_GUARDS_NOTICE.md) |
| 3 | `--bay ambush` | Five on the deck who shoot. Die a few times. Then `--difficulty agent` and `covert`. | **Did you want another go?** | [R6](R6_GUARDS_FIGHT.md) |
| 4 | `--bay guards`, make noise | Alarm, two waves from the barracks. | Is the alarm a turning point or just more of the same? | [R6](R6_GUARDS_FIGHT.md) |
| 5 | `--bay devices` | The wing: camera, card readers, key, decoder, jammer, glass, spotlight. Find three ways past the camera. | Does the one prompt always tell you what will happen? | [R7](R7_DEVICES_DOORS.md) |
| 6 | `--bay devices`, carry on | Pick up the kit by the start. Terminal, copier, bug, charge on the generator, laser corridor, safe. | Is the safe tense or fiddly? Is the corridor fun the third time? | [R8](R8_DEVICES_GADGETS.md) |
| 7 | `--bay range` | Keys 5, 6, 7: shotgun, knife, grenades. | Which do you never use, and why? | [R9](R9_ARSENAL.md) |
| 8 | `--bay ambush` again | Hide behind a crate until someone shouts "Grenade out!". Throw yours back at them. | Does a guard's grenade move you, with fair warning? | [R9](R9_ARSENAL.md) |
| 9 | Any bay, **with a gamepad** | Everything above on the pad. | Could you play a whole mission on it? | [R9](R9_ARSENAL.md) |
| 10 | Anywhere, eyes shut for a moment | Footsteps, echo, wind and sea on deck, the generator's hum. | Do places sound like places? Is anything annoying? | [R9](R9_ARSENAL.md) |

## Numbers a bot changed

Gavin set these; a fighting bot showed they made every difficulty trivial, so they were changed without him (D-100). Say if any should go back.

| What | Was | Now |
|---|---|---|
| A guard's rifle round | 7 | 14 |
| Seconds you can't be hit again after a hit | 0.5 | 0.15 |
| Covert Agent: guards' accuracy and damage | ×1.4, ×1.6 | ×1.2, ×1.3 |

The table those were tuned against (how often a bot of each skill survives the ambush on each difficulty) is in R6's file. Seven of its nine cells are met; the other two are explained there.

## What nobody has seen or heard

Claude can only look at stills and measure sounds. So, for all five rounds:

- **Nothing has been seen moving.** Guards walking, reacting, falling, fighting, scattering; doors; cameras sweeping; lasers; the safe's dial; explosions; anything thrown.
- **Nothing has been heard.** Around thirty sounds made since R4 have only been measured: voices, the alarm, explosions, the safe's ticks and clicks, the shotgun, footsteps, echoes, the loops.
- **No gamepad has been connected.**
- **Whether any of it is fun** is the one thing no test here can say.

Expect rough edges in exactly those places. Each round's known shortcuts are listed in `ai/BACKLOG.md` under "left rough in R5", R8 and R9.

## Feedback

