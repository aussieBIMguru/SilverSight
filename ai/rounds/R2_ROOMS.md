# R2: Rooms and movement

*Started 22 Dec 2026 · Milestone M1 · Unattended · Status: Building*

## Goal

Walk, crouch, jump and climb round the first eight rooms of the Halcyon rig, indoors and out on the deck, through doors that open, with the world drawn through its portals.

## Settled questions

Unattended (KICKOFF Stage B), so each is a default Gavin can overrule.

| Question | Answer | By |
|---|---|---|
| Room shape, open areas, wall thickness, where light lives? | As the ENGINE 0.5 review: D-50 to D-58 | Claude, default |
| Is the level stored as JSON yet? | No. C# builders first, as BRIEF §7 says; the records are the format. JSON waits until it settles (backlog). | Claude, default |
| Which textures? | R1's five code textures plus a few plain ones. The PNG set and generator are R3 (D-49). | Gavin |
| How do swing doors collide? | Every door blocks until it is nearly open, then doesn't; the moving leaf itself pushes nobody. | Claude, default |
| Does a fall hurt? | Not yet: health arrives in R4. The landing speed is in the event for later. | Claude, default |

## In scope

The room and portal format, queries on it (which room, ray cast, what is visible), the player body (walk, run, crouch, jump, steps, ramps, ladders, props), doors and Use, drawing through portals, sky and sea, the rig's first eight rooms with bays `move` and `deck`, debug overlays, and `--bay`.

## Out of scope

Shadows, light through doorways, PNG textures and characters (R3). Weapons, health, sound (R4). Routes for guards (M4). Locks and keys (M5). JSON.

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | World format and queries | Rooms, portals, props, pads and ladders as records with a builder that links rooms and makes doorways. Find-room and ray cast walk through portals. Problems in a level are listed, not thrown. Tests. | |
| P1 | Player body | Walk, run, crouch, small jump, wall sliding, steps up and down, ramps, ladders, standing on props, low openings need a crouch. All numbers in `PlayerTuning`. Tests for each. | |
| P2 | Doors and events | Sliding and swinging doors open on Use, hold, and close unless someone is in the way. Shut doors block bodies and rays. The sim raises events. Tests. | |
| P3 | Drawing the world | Room meshes built from the format on the world grid, drawn by portal flood, each room with its own fog; doors move; sky and sea when outdoors. The rig's indoor rooms replace R1's hard-coded scene. `--bay`. | |
| P4 | The rig | Eight rooms, one outdoors, one below another; bays `move` and `deck` complete. A test walks a scripted player round the whole rig. Pictures of each. | |
| P5 | Debug tools and wrap-up | Room and portal overlay, player read-out, free camera toggle. Handover, backlog, decisions. | |

### Watch for

- A body's circle straddles up to four rooms in a doorway; gather walls from all of them.
- The eye must never get close enough to a wall to see through it: radius 0.3 m against a 0.05 m near plane.
- Portal flood when the eye is in or beside a portal: don't shrink the window.
- Rooms above each other: finding a room must use height.

## Done when

- [ ] Every phase is done
- [ ] 0 warnings, all tests pass
- [ ] Seen on screen, or listed in the handover as not seen
- [ ] HANDOVER, DECISIONS and BACKLOG are current

## Progress log

**22 Dec 2026, before P0:** found that `.gitignore` (the stock Visual Studio one) ignores every `Debug/` folder, so R1's `Game/Debug` sources and their tests were never committed. Fixed and committed. ENGINE reviewed and rewritten as 0.5; D-49 to D-58 logged; BRIEF 0.9 matches.

**22 Dec 2026, P0:** world format and queries, all in `Sim/World`.
- `LevelDef.cs`: the format as plain records (rooms, portals, doors, props, pads, ladders, lamps).
- `Level.cs`: the built level. Works out each edge's inward normal whichever way the outline turns, puts portals on edges, and lists problems in plain words instead of throwing (duplicate ids, rooms that aren't convex, portals off an edge, props sticking out, lost pads). `LevelState` holds what changes: door positions and lamps.
- `LevelQueries.cs`: `FindRoom` (uses height, so rooms can stack; tries the hint and its neighbours first) and `RayCast`, which walks room to room through portals and stops at walls, lintels, sills, shut doors, floors (sloped too), ceilings and props. Rails and open sky let a ray out.
- `LevelBuilder.cs`: `Box`, `Link` (portal wherever two rooms share an edge; sill at the higher floor), `Doorway` (fills the wall's thickness with a small room, two halves round a door) and `Steps`.
- Build setting: CS1573 (some parameters documented, others not) is now off beside CS1591.
- 77 tests pass.

**22 Dec 2026, P1 and P2:** the player body, doors and events, built and tested together.
- `World/BodyCollider.cs`: gathers what is solid near a body from every room its circle reaches (walls, jambs, rails, shut doors, steps too high, openings too low, props) and pushes the circle out. `CanPass` is the one rule for whether a body fits through a portal. Guards will use the same class.
- `Player/PlayerBody.cs` and `PlayerTuning.cs` (every number named, all first guesses): run 5.5, walk 2.2, crouch 1.8 m/s; jump 0.62 m; step 0.4 m; radius 0.3 m. Steps and ramps keep the feet on the ground and the eye catches up smoothly. Ladders: push in to climb, pull back to climb down, jump to let go; walking off the top catches the ladder.
- Found by test: touching a crate in mid-jump took away all forward speed, so a jump from close up never got over the edge. In the air the body now keeps its speed when it touches something.
- `World/Doors.cs`: open on Use, hold, close; a door re-opens rather than shut on a body. Doors block bodies below 80% open and rays below 20% (`DoorRules`, first guesses).
- `Core/SimEvent.cs` and `GameSim.cs`: the sim in one object, with an event list the view empties.
- A seeded test wanders for 6,000 steps with random input and checks the body never leaves the level or enters a wall.
- 104 tests pass.

## Feedback

## Result
