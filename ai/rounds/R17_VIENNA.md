# R17: VIENNA

*Started 24 Dec 2026 · Milestone: M10, mission 3 of twelve (CAMPAIGN 3 ◆, Gavin's own) · Unattended after four staged questions, as one of three base levels built in one sitting · Status: Base level built, waiting for Gavin to play*

## Goal

Mission 3 as a base level: a canal quay and old streets at dusk, a meeting that goes wrong, and a way to the safe house with the police out looking. "Base" means walkable end to end, objectives that complete, people placed, its own theme, tests. Not balanced.

## Settled questions (24 Dec 2026)

| Question | Gavin's answer |
|---|---|
| Layout | A: the quay and the old town |
| Police | "MINIMIZE CASUALTIES. Ideally they search for you vs know where you are so you get chances to evade/knock out etc. Maybe places to hide like low bushes you can duck behind or dark alleys or nooks you can hide in as they go past" |
| Start and the meeting | Holstered silenced pistol; the contact dies; the man across the water cannot be reached |
| Covert's "nobody following" | The door opens when nobody has you in sight or is searching |
| Music | "Vienna tense stealth" |

## What was built

**The level** (`Vienna.cs`, `Vienna.People.cs`; bay and id `vienna`): 160 by 120 m, 57 rooms.

- **The canal** along the north edge behind a low rail, the far bank's houses beyond it, two bridges overhead.
- **The quay**: lit at its west end where you start and meet; dark east of that under the bridges (the towpath).
- **The town**: nine blocks with streets between. Three blocks and the church stand at an angle, so no two streets line up.
- **Four ways to number 14**, which is in the south-east corner:
  1. *Lit:* the arcade street south from the quay, the church square, the east road.
  2. *Dark:* along the towpath to the east road, or down the alley and the lanes.
  3. *The courtyards:* three walled yards in a row, locked from the street at both ends. The dead man's key opens them.
  4. *The roofs:* a fire ladder up from the alley onto the first block on the east side, down into the lane, up the next block and down into number 14's street. Chimney stacks to keep behind. Nobody in uniform climbs.
- **Dressed** (second pass, after Gavin's "does this look convincing... sparse/underdetailed/underpopulated"): lit shop windows with awnings on the lit streets, front doors, a café with tables on the quay, six benches, a kiosk, the fountain's shaft, tram lines and wire down the east road, four boats on the canal, a door and lit windows on the church, a furnished safe house, and 27 civilians where there were 12.
- **Hiding places** off the lit line every twenty metres or so: bushes in planters, handcarts, barrels, bins, a boat, two parked vans. A crouching man behind one is out of sight.
- **Nobody is against you until the shot.** Then ten police come out in three lots (7, 40 and 80 seconds after it), each from a different side, and walk beats through the streets. There is no alarm to raise: a policeman who sees you deals with you himself.
- **A watcher** in a long coat has been outside number 14 from the start.

**Mission:** meet the contact; reach the safe house; kill no more than 5, 3 or 0 police. Secret adds: harm no civilians; recover the contact's key. Covert adds: arrive with nobody following.

**Engine rules it needed**

| Rule | Where | Numbers (first guesses) |
|---|---|---|
| **A staged shot.** Come near one figure and another shoots them dead; the shooter leaves; men are called out in turns. Not your kill. | `AmbushDef`, `GameSim.Ambush.cs` | trigger 3.5 m, shooter leaves at 4.5 s |
| **Called out, not alarmed.** Reserves appear and walk their routes, wary, without knowing where you are. | `Guards.CallOut` | waves 3, 4, 5 |
| **A limit on guards killed by you**, by clearance. Knocking out is not killing. | `AvoidRule.GuardDeaths` | 5, 3, 0 |
| **Not followed.** While anyone sees you or is looking, standing at the way out does not end the mission. It cannot be failed, only waited out or dealt with. | `AvoidRule.Followed`, `Guards.Hunting`, `Mission.Leave` | |
| **A fence of any height** on yard ground. | `Yard.FenceHeight` | rail 1.1 m |
| **Locked doors have a latch on the side without the lock** (Gavin's note the same night: a guard opens a locked room, you kill him inside, you are shut in). | `Devices.LatchOnThisSide` | |

**Also:** `cobbles` and `facade_town` textures; police and plain-clothes outfits; VIENNA's theme (92 a minute: a heartbeat, a clock, a two-note bass, the motif trembled on a plucked string; when seen, the clock doubles and a snare, a sawing bass and horns come in); one radio line voiced; case 3 on the desk.

## Done when

- [x] The level builds with no trouble and the checker finds nothing wrong
- [x] Nobody is hostile before the meeting, and the safe house does not end it early
- [x] Coming up to the contact gets him shot from across the water; it is not your kill; his key and note are on him
- [x] The police come out in three lots with no alarm, and each walks his beat
- [x] The streets, the towpath, the alley, the square and the south road all join up, and the courtyards are shut without the key
- [x] The police limit is 5, 3 and 0, and a knock-out is not counted
- [x] Inside number 14 ends it; on Covert only once nobody is after you
- [x] It is case 3 on the desk
- [ ] Played by anyone

## Not seen, not played, not heard

**Seen as stills:** the start of the quay, the contact at the rail under a lamp, the arcade street, the square with the church, the dark towpath, a courtyard, the lane to number 14, inside number 14.

**Not seen:** the shot, the man across the water, police arriving or walking, anyone hiding behind anything, the alley, the south road, the west lane, the dossier pages.

**Not played by anyone.** In particular: whether ten police in 19,000 square metres is a search or an empty town; whether a bush really hides you from a man walking past it; whether the watcher makes Covert impossible.

**Not heard:** the theme, either half.

**Short of what was asked or agreed:**
- **The roofs are two blocks, not a run of them:** you come down to cross one lane between them.
- **The first build had three blocks' walls and upper floors at different angles** (asked for 6, -8 and 4 degrees; the ground cuts only 10 to 80 and clamped without saying). Found while adding the roofs, fixed, and the generator now reports it.
- **The canal is brim-full.** The water is a sheet level with the quay; there is no drop to it and no lower towpath.
- **The man across the water does not tip his hat.** He stands, and after four and a half seconds he is gone.
- **Civilians cower; they do not run.**
- **The church is a grey box with a tower,** now with a door and lit windows drawn on it.
- **Police are soldiers in a grey tunic and cap.** No colour of their own.
- **No tram, no cellar bar, no arcade as such** (the "arcade street" is a street).
- **The courtyard walls show windows** because they share the street front's texture.

## Feedback

## Result
