# SilverSight: Engine design

*Version 0.13 · 23 Dec 2026. The design from the top down: the whole first, then each system, then how each is proven. `BRIEF.md` says what the game is; this says how the engine is put together. Numbers are first guesses.*

*0.13 adds missions, people who aren't guards, and the second body, as built in R12 (§11).*

*0.12 added the level designer as built in R11 (§10). It was taken out in R60 (D-603), and §10 now says what is left.*

*0.11 records what R10's review and proof settled: a look that leaves the level sees nothing (§3), one rule for what breaks a device (§8), each round reporting its own flight (§5), levels as files, and how speed is measured (§9).*

*0.7 adds what R4 settled while building §5 and §6: precision aim, what a kick does, hit zones, the HUD canvas and dials, and how sound is made and placed.*

*0.6 records what R2 and R3 found by building §3 and §4: what vertex light can't show, how a cone's edge is shaped, mipmaps, cut-outs, and how characters are drawn and lit.*

*0.5 is the sceptical review before R2 (DECISIONS D-49 to D-58). What changed: a world model section (§3), light sampling moved into the sim, moving lights done in the shader, faces split on a world grid, open areas spelled out, textures as PNG files, and the systems table put in an order that can be built.*

**Rule for this stage:** no missions, story or menus until every system here works on the test level (Halcyon Platform).

## 1. The whole

```
 input ──> SIM (60 Hz, no MonoGame) ──> state + events ──> VIEW (redraw rate)
           player, weapons, guards,                        renderer, weapon view,
           rooms, doors, lights, damage                    HUD, audio, effects
```

- **The sim decides; the view shows.** The view never changes the sim.
- **State:** what exists now (positions, poses, ammo, health, door and lamp states). Anything that moves keeps its last two steps, and the view blends them. There is no whole-world snapshot copy: it would cost an allocation every step to give the same result.
- **Events:** things that happened once (shot fired, door opened, lamp broken, guard shouted). Each becomes sound, a decal, a flash, a rebuilt room mesh or a HUD message. The sim adds them to a queue; the view empties it every frame.
- **Inputs are plain data** (`PlayerCommand`: move, look, fire, reload...), so a test, the bot, a replay or a gamepad can all drive the same game.

### One frame

1. Read devices into a `PlayerCommand`. Mouse look goes straight to the camera, so aiming never lags.
2. Run 0 to 5 sim steps.
3. Turn the new events into sounds and effects.
4. Redraw the 3D scene if it's due: sky, rooms, props, characters, effects, then the weapon on its own depth range.
5. Draw the HUD every frame, scale up, present.

## 2. Systems

| System | Lives in | Owns | Needs |
|---|---|---|---|
| **World** | Sim | Rooms, portals, door movement, lamps and moving lights, ray casts, light at a point, what can be seen from where, sound spread, routes | Nothing |
| **Player** | Sim | Movement, small jump, stance, ladders, health, armour, view angles | World |
| **Bodies** | Sim | Skeleton, poses, clips, animation timing; hit zones from R4 | Nothing |
| **Weapons** | Sim | Fire, reload, switch, spread, ray hits, noise | World, Bodies |
| **Devices** | Sim | Locks, terminals, safes, cameras, spotlight controls, planted items, links between them | World |
| **Guards** | Sim | Senses, decisions, movement, shooting | World, Bodies, Weapons, Devices |
| **Renderer** | Engine | Meshes, textures, the world shader, fog, low-res target, lines for debug overlays | Nothing |
| **Level view** | Game | Room meshes built from the world, baked light, sky, doors, characters | Renderer, World |
| **Weapon view** | Game | The gun and hands on screen: sway, kick, reload dip | Renderer |
| **HUD** | Game | Dials, ammo, crosshair, messages | Renderer |
| **Audio** | Engine | Synth, voices, position, reverb | Nothing |

"Needs" only ever points up the table within the sim, so systems can be built and tested in this order.

**Who owns a door:** the World moves it and knows whether it blocks walking, sight and sound. Devices decide who may open it (locks, cards, links). A plain door needs no device.

**Why light is in the World:** guards see you more easily when you're lit, and a broken lamp must make a room darker for them as well as for the picture. So "how much light reaches this point" is one pure function in the sim. The view bakes room meshes with it; guards will ask it about the player.

## 3. The world model

One structure for drawing, collision, navigation, sight, hearing and light (BRIEF §7). The details that the brief leaves open:

- **A room is convex.** Its floor outline is a convex polygon, with a floor height (flat or one slope), and a ceiling height or open sky. An L-shaped or large space is several rooms joined by **open portals** along their shared edges. Convex rooms make "inside", "straight line across" and "which wall is next" trivial and exact.
- **Edges** are wall (full height), rail (blocks walking, not sight) or carry portals. A portal is a span of an edge with a sill and a head height, so one type covers doorways, windows, vents, ledges you can drop off, and fully open joins.
- **Walls have thickness** because a doorway is its own small room filling the gap between two rooms. A door sits in the portal in the middle of it.
- **Rooms stack.** Finding a room uses the outline and the height range, so a pump room can sit under a mess hall.
- **Stairs** are a run of thin rooms, each a step higher. **Ramps** are sloped rooms. **Ladders** are a strip on a wall under a raised portal.
- **Props** are boxes owned by one room: they block, can be stood on, and stop rays.
- **Pads** are named points with a facing. Test bays start at one.

### Open areas

Rooms and portals suit buildings; outdoors needs care (BRIEF §14's biggest risk).

- An open area is a **grid of open-sky rooms**, roughly 8 to 12 m across, joined by open portals. Portal drawing then still cuts out what is behind the camera or a building, and collision and rays still only look at nearby rooms.
- **Height outdoors** (a helipad, a ledge, a ramp) is more rooms with different floor heights. A drop is a portal whose sill is the higher floor: you can walk off it, see over it, and not walk back up.
- **The edge of the world** is a rail or a wall, never an open edge. A ray that leaves over a rail hits nothing.
- **Sky and sea** are drawn first, whenever any open-sky room is on screen. The outdoor fog colour is the horizon colour, so the far edge fades into it.
- **Fog belongs to the surface, not the camera.** Each room's surfaces fade to that room's fog, so looking out of a dark doorway shows a bright hazy deck, and nothing pops when you step through.
- **Cost:** the flood visits each room once however many ways lead to it (it tracks the screen area per room and only revisits when that grows), so a 3×3 grid costs 9 visits, not every path through it.
- **Not solved yet:** uneven ground (jungle) and foliage. Sloped rooms cover gentle terrain; a height field per room is the likely answer, decided before Mission 8.

### Questions the world answers

| Question | Used by |
|---|---|
| Which room is this point in? | Everything |
| What does this ray hit first? (walks room to room through portals; closed doors stop it) | Sight, bullets, shadows, use |
| What blocks this body here? (walls, jambs, rails, shut doors, props, steps too high) | Player, guards |
| Which rooms can be seen from here? (portal flood) | Drawing; later, which guards are awake |
| How much light reaches this point? | Baking, characters, guard sight |

**What can't be drawn can't be seen (R10).** The picture is drawn through portals, so sight is judged through portals too. A line of sight that leaves the rooms on its way (over a rail and across open water, above the top of a yard's wall, from a point in no room) is "not seen", for guards, cameras and the player's reach alike. A bullet on the same line is different: it flies out of the level and hits nothing. A level that wants two places to see each other across a gap must join them with open-sky rooms, which is also what makes one drawn from the other.

**A ray trusts nobody about where it starts.** The caller's room is used only if the origin is really in it; otherwise the room is looked up. A muzzle, a hand or a leaning head may have crossed into the next room without its body.

**Glass and light.** A look passes a pane and a shut door's vision panel. A bullet passes the panel, and breaks the pane on its way through (D-112). Light passes a pane, whole or broken, and never a shut door (D-56).

## 4. Lighting and graphics

| Layer | What it does |
|---|---|
| **Baked light** | Each room's lamps are spread over wall, floor and prop vertices at load, with a shadow ray to each lamp. Stored as vertex colour. |
| **Power cut** | `PowerCutDef` (R44): every lamp in the rooms it names goes out, but for those on a supply of their own, and the rooms' own light drops to a share of itself (`LevelState.AmbientShare`). `GameSim.SetPower` is the one call; a breaker or an objective makes it. Only the rooms whose own share changed, or that a lamp which changed can reach, are baked again (`LightChanges`, R66), on other threads that give way to the game's (`BakeQueue`, `LevelView.Baking.cs`), those in view first and all together, the rest eight at a time; only putting them on the card is done between frames. (HAVEN's well takes 234 ms by itself.) A lamp shot out is still baked there and then. Guards then see 6 m, unless there is light on you |
| **Night vision** | `GogglesDef`: done in the world shader, from the same surface and light, so it shows what the dark hides. Bodies get light of their own. Zero leaves every pixel as it was |
| **Live screens** | `LiveFeedDef`: the level drawn a second time, small (144 pixels across, or what it asks for), from a television camera, once in four redraws, and only while a screen of it is in view. It is kept on one figure, or cuts between scenes (`FeedCutDef`, R55), each filmed in a room with no way in: things that go along, people who go down, and gas, all started afresh each time (`GameSim.Film.cs`) |
| **Portal spill** | The shadow ray walks through portals, so a bright corridor leaks into a dark room through an open doorway. A portal that holds a door passes no baked light: a shut door with light under it would look wrong, and re-baking as it swings would pop. |
| **Lamps can break** | The sim marks the lamp dead and raises an event; the view re-bakes that room and the rooms its light reached. Darker rooms help you hide. |
| **Character light** | One colour and one direction sampled from the same function at the chest, eased as they move. |
| **Dynamic light** | Muzzle flash, explosion: a short-lived point light. |
| **Moving light** | Searchlights and alarm beacons: a cone that sweeps on the sim clock. Standing in one makes you easier to see. |
| **Surface** | 32 to 64 pixel PNG textures (below), three-point filter, texture × vertex colour. |
| **Air** | Smooth fog per room. |
| **Finish** | 426×240 target, 15-bit dither, slight softness on scale-up. |

Render order: sky → rooms near to far → props → characters → decals → glass and smoke back to front → weapon.

### Splitting faces for baked light

Vertex light needs vertices, so big faces are split. Three traps, and the answers:

- **Cracks.** If each face is split from its own corner, neighbouring faces get vertices in different places, and single-pixel gaps sparkle along the join. So everything is split on **one world grid**: floors and ceilings along the grid lines, walls where the grid lines cross them and at fixed heights. Faces that meet share their vertices.
- **Texture seams.** Texture coordinates also come from world position, so a floor tiles straight across the join between two rooms.
- **Triangle count.** A 1 m grid makes a plain room about 600 triangles and would make the deck thousands. The cell size is set per room: 1 m indoors, 2 m or more outdoors where light is flat.

**What it can't show:** a shadow much smaller than the cell. A 0.5 m pillar on a 1 m grid casts nothing you can see; a 1 m block in a room split at 0.5 m casts a clear one. Where a shadow matters to the look or to play, make the caster big or split the room finer. A lamp's strength may go above 1, which is how light is made to reach through a doorway and still read.

### Moving and dynamic lights

Baked vertex light can't move, and re-baking 60 times a second is out of the question. So these are done **in the world shader, per pixel**: up to 4 lights for each room drawn, each a point or a cone, added to the baked colour. The facing comes from the surface itself (screen-space derivatives), so meshes need no normals.

- The sim owns the light's position and aim; it steps on the sim clock, so a sweep is the same in a replay.
- A light is applied only to its own room and the rooms the world says it reaches through open portals. That stops a searchlight shining through a wall into the room behind. Inside those rooms it has no shadows; props don't block it. Accepted for now.
- "Am I lit?" for guard sight is answered in the sim with a real ray, so standing behind a crate does hide you even though the picture shows no shadow.
- A cone is full strength in its middle and fades over the outer third of its width. A fixed-width soft edge made narrow beams vanish.
- A beam that grazes a surface barely lights it. A searchlight needs height and a steep aim (the rig's is 7.6 m up at 30°), and on a daylit deck a strength well above 1.
- A flash (a muzzle flash, later an explosion) is a point light that lasts about a tenth of a second. It reaches its own room and the rooms beside it through open portals and doors that aren't shut.

### Characters

- A character is 16 rigid parts on a skeleton: pelvis, torso, head, three parts to each limb, and a hat. The skeleton, the poses and the blending between them are in the sim (`Bodies`), so hit zones will sit exactly where the body is drawn.
- Each part has a block (for hit zones) and a drawn shape inside it: tapered towards one end, with its corners cut to give eight sides. That is what stops a figure looking like a stack of boxes (D-72). The hat is its own part so it can be shot off.
- A pose is a turn for each joint plus a hip offset. A clip is a few poses at set times, sampled as a pure function of sim time.
- Each part is drawn on its own with the world shader. A face wraps the front of the head and a uniform the front of the chest; the rest is hair, cloth, skin and boot.
- Light: one colour and one direction from the sim's light function at the chest, eased as it changes. The shader shades each face by how squarely it meets that direction, so a figure has a lit side. Moving lights and flashes fall on figures like anything else.

### Textures

Textures are **PNG files**, 32 to 64 pixels a side, with small palettes (D-49).

- `tools/SilverSight.TextureGen` draws the starter set in code and writes `assets/textures/generated/`. It also checks that each one tiles and saves a contact sheet.
- The game loads every PNG at startup. A file of the same name in `assets/textures/custom/` **always wins**, and the generator never writes there, so a repaint is safe.
- A level names its textures. A missing name draws as an obvious checker and is logged; it never stops the game.
- Fully transparent texels are cut out (gratings, rails, ladders). There is no blending except for glass. On load, each hole takes the colour of the solid texels beside it, or the filter would draw a dark fringe.
- **Mipmaps.** Each solid texture gets smaller copies, and the shader picks one per pixel by distance, still three-point filtered. Without them a tread-plate deck shimmers. Cut-outs get none, or their bars would average away at range.
- **Tiling is checked, not assumed.** The tool compares each texture's wrap with its inside, stepping over a joint drawn on purpose at the edge. Noise must wrap at the tile size, and a feature that spans the whole tile (one long wave crest) shows as a ruled line when repeated.
- A texture that goes on a box should be square: boxes map one repeat to equal metres each way. One that does not repeat (a sign, a painting, a door) is shown whole instead, a whole number of times over each broad face (`WholePictures`, D-637); a new one goes in that list, and a test says so.

### Budget

60 frames a second on a laptop's built-in graphics.

- **Things with a silhouette** (props, characters, weapons, effects): 5,000 triangles a frame. This is the number that keeps the period look.
- **Flat world surfaces** are split only to carry light, which changes nothing about their shape, so they are counted apart: 20,000 a frame as a first limit. Measured in the `all` bay at M5.
- Draw calls: one per texture per visible room, plus one per body part. Fine at this scale; batch body parts if guards ever cost more than the world.

## 5. Weapons: display, fire, reload

One state machine for every gun. The sim owns it; the weapon view only animates it.

```
Raising ──> Ready ──trigger──> Firing ──cooldown──> Ready
              │                   └──magazine empty──> Reloading
              ├──reload──> Reloading ──> Ready
              └──switch──> Lowering ──> (next gun) Raising
```

- **Fire modes:** single, automatic, bolt. A press during the last moment of cooldown is remembered.
- **Reload:** the gun drops out of view, the magazine clicks, the gun comes back. Unused rounds stay in the pool, so nothing is lost by reloading early. Ammo moves at the **click**, so switching away before it loses nothing and gains nothing. Runs by itself when empty, if there's ammo.
- **Shots** leave the camera, not the barrel. The tracer and flash come from the barrel.
- **Spread** grows with sustained fire and movement and shrinks when still or aiming.
- **On screen:** each gun has a rest position, sway, walk bob, kick and recovery, and a muzzle flash that also lights the room. It draws on its own depth range, so it never pokes through a wall.
- **Everything is data** in `WeaponDefinition`: damage, rate, magazine, reload time and click time, spread, range falloff, noise, view offsets.

| First guesses | Rounds | Shots a second | Damage | Reload (s) |
|---|---:|---:|---:|---:|
| Wren 9 (PPK type) | 7 | 5 | 25 | 1.4 |
| Halden S (silenced) | 16 | 5 | 22 | 1.6 |
| Klt-Varga 74 (AK-47 type) | 30 | 10 | 20 | 2.0 |
| Longacre (tactical sniper) | 5 | 0.8 | 100 | 2.6 |

A normal guard has 100 health, so a pistol needs four body shots or one to the head. Knife, shotgun, grenades and remote charges follow the core four, through the same state machine.

### As built (R4)

- **A shot** is one ray from the eye through the crosshair, tilted by a random point inside the spread cone from the sim's own seeded generator. It is cast against the world and against every figure near its line; the nearest hit wins.
- **Hit zones** are the bones' blocks, placed by the pose that draws them: torso and pelvis ×1, limbs ×0.5. A single bullet in the head kills, at any range; a shotgun pellet there does ×4 (D-116). Since R39 there is one exception: a guard who knows he is under attack may be staggered instead (§7). The hat is a zone of its own that takes no damage and comes off.
- **Precision aim:** hold to zoom and slow to 40% speed. Look moves a crosshair over the middle 62% of the screen; pushing past that turns the view. The view applies look the sim hasn't taken in yet to the crosshair, so it never lags. The wheel changes zoom on a gun with two.
- **Look is slowed by the zoom** (D-82), by the ratio of what the two views take in. Without that, one count of the mouse moves a scoped picture several low-res pixels and aiming feels locked to a grid. A scoped gun has no free crosshair: look turns the view.
- **The strike** (D-81) is one more state of the same machine: any gun, 0.5 s, connecting at 0.16 s. It knocks out whoever is within 1.5 m and roughly ahead with nothing between: down for good, alive. From M4 that applies to a guard who is unaware or has surrendered; one who is fighting is only hurt.
- **Kick is only seen.** A shot knocks the gun back and tips the camera up for a moment, but the sim's aim doesn't move: where you point is where the next shot goes, widened by spread. Real recoil can be added to the sim later if the guns feel too tame.
- **Noise** is a distance in metres. Each shot of a burst is 10% louder than the last, up to the gun's limit. How well it is heard somewhere is worked out along the least-lossy route through portals: 1.5 m lost at each opening, 16 m at a shut door.
- **A bullet that lands on a lamp's fitting breaks it.**
- **The gun on screen** is boxes in view space, drawn after the scene on a cleared depth buffer with its own 50° field of view, lit by the light where the player stands.
- **Marks:** 32 for each kind of surface in fixed pools, lit like the surface; up to 8 red marks on a figure, fixed to the part struck. A mark goes with the door or prop it is on, is wholly on it, and is hidden while its room is (D-640, D-643).
- **Impacts:** a strike carries the texture it landed on; `ImpactLooks` turns that into what flies off, and `EffectsView.Impacts.cs` throws it: bits from a pool of 128 of their own, and one puff from the smoke's (D-644). Water has no mark.

### As built (R9): the rest of the arsenal

| First guesses | Carried | Rate | Damage | Notes |
|---|---:|---:|---:|---|
| Harrow 12 (pump shotgun) | 5 + 20 | 1.15 a second | 9 × 16 | 3.4° cone; full damage to 7 m, a fifth of it by 26 m |
| Knife | 1 (up to 3) | 1.6 a second | kills unaware, else 55 | Reach 1.25 m. Thrown while aiming: 24 m/s |
| Grenade | 3 (up to 6) | | 200 at the centre, 5.5 m | 3.5 s from the pin. To you, any blast is × 0.3, 0.45 or 0.7 by difficulty (D-116) |

- **Kinds** (D-109): `WeaponDefinition.Kind` decides what the trigger does. Knife and grenade add no new machine, only the `Cooking` phase and three signals.
- **Shots** are in `GameSim.Weapons`: a shot is `Pellets` rays; a round may pass glass and wooden doors, weaker (D-112); hits on one figure are gathered so he reacts once.
- **Thrown things** are in `GameSim.Thrown`: a small body under gravity, moved by a ray each step. A knife stops where it strikes and waits to be picked up; a grenade bounces, rests, and becomes one of R8's blasts.
- **Guards** (`Guards.Arsenal`, D-111): knifed, running from a grenade (nothing else is thought of meanwhile), and shouting then lobbing one of their own.
- **Auto-aim** (D-113) bends a hip shot onto the nearest chest within a few degrees and in plain sight. It is a number on the sim that the host sets from the device in use; precision aim is never helped.
- **Pickups:** a fallen guard's gun is taken up if you have none like it, or gives its magazine if you have.

### As built (R35): later guns, kinds of ammunition, pickups

| First guesses | Carried | Rate | Damage | Notes |
|---|---:|---:|---:|---|
| Krieg SMG | 30 + 120 | 12 a second | 20 | Full to 20 m, four tenths by 55 m; heard 36 m. What is usually issued in place of the rifle |
| Krieg SMG, silenced | 30 + 120 | 12 a second | 15 | Heard 7 m, no flash |
| Opus Magnum | 6 + 24 | 1.8 a second | 62 | 4.5° of kick; heard 50 m |

- **Ammunition is by kind** (`AmmoKind`: pistol, machine-gun, magnum, rifle, shell). `PlayerWeapons` keeps one store for each kind and every gun of that kind loads from it (`WeaponSlot.Reserve` is that store), so a guard's rifle feeds the Krieg. Knives, grenades and tools keep their own count.
- **Later guns are found by id** (`Arsenal.Later`, `Arsenal.Find`); `Arsenal.Everything` is still the first seven. A test bay with no mission starts with `Arsenal.All`.
- **What a guard carries** is the level's (`LevelDef.SoldierGun`, `OfficerGun`, set with `Armed(...)`) unless he has his own (`GuardDef.Gun`). His kind still says how he fights: a soldier in bursts, an officer a shot at a time. The gun is what he is seen with, heard with (`SoundDirector` reads it off the figure) and drops; only a magnum changes his numbers (`GuardTuning.MagnumDamageScale`, `MagnumPauseScale`), and never a duellist's.
- **Things to pick up are drawn by `PickupView`**, each as what it is: a weapon as its own model without the hand (`GunModels.BuildLoose`); a gun the player already carries as its kind of ammunition (`PickupView.ShownAsAmmo`); a vest; a shape for each gadget. They turn and bob. A level still leaves ammunition as a weapon "dead drop".
- **Reach** (`Devices.CanTake`): 1.1 m on the floor, 1.7 m for a thing more than 0.2 m above the feet, and past the old 0.8 m only with a clear line from the hand to it.

### As built (R40): Act Two's armoury

Numbers are in `Arsenal.ActTwo.cs` and at the top of the files named; all are first guesses. `--bay armoury` has every one of them.

- **Two forms, one slot** (`WeaponDefinition.OtherForm`, `PlayerWeapons.Forms.cs`): the Special button changes the slot's definition and keeps its magazine. 0.9 s, out of sight as it turns. A press while the hand is busy is remembered.
- **Trip bombs** (`GameSim.TripBombs.cs`): the beam is measured each step, so an opening door lengthens it. It goes off where it is broken.
- **Flash, stun, smoke** (`GameSim.Bursts.cs`, `Guards.Blind.cs`): one burst with a clear line to whoever it reaches. Smoke is seconds left for a room (`LevelState.Smoke`), and `Level.HasClearSight` is the sight that it stops. Guards, people and cameras ask that one. It is 10 seconds and thins over the last 5; for the last 2 it hides nobody (`LevelState.SmokeHides`). A guard inside it is *lost* (`Guards.Smoke.cs`): he stops, wanders a step or two away from the others, and searches from where he stands when it clears.
- **Smoke in the picture:** `PortalView.VeilOver(room)` is the smoke looked *through* to see a room, carried along by the same flood that finds what is drawn: the thinnest way in, the thickest smoke along it. `LevelView` fogs the room and everybody in it by the greater of that and its own.
- **The window ambush** (`BreachDef`, `GameSim.Breach.cs`, `Guards.Breach.cs`): §11.

### As built (R63): stealth, favours and the drone tank

Numbers are first guesses, named at the top of each file. `--bay proving` has every one of them.

- **Bodies** (`GameSim.Carry.cs`, all acts): hold Use, once Use has found nothing else to do. One that is carried is `Stowed`, as in a locker, until it is put down. Lockers are known by name or look. Darkness hides only a body that was carried there.
- **Light is what makes stealth possible:** the player is fully lit from 0.45 (`GuardTuning.LitAbove`) and hidden below 0.2. A room whose ambient alone passes 0.45 has no dark in it, and no lamp worth breaking.
- **Guards who notice more** (`SensesDef.Vigilant`, `Guards.Vigilant.cs`, Act Three only): open doors, empty posts, dead lamps, once each. Men with no round go back to where they stood.
- **Favours** (`FavoursDef`, `GameSim.Favours.cs`): a level lists what can be asked, how many by clearance, and who may never be touched. What each would act on is settled when the wheel opens, and the view is held still while it is up. `FavoursDef.Until` ends them at an objective. Jammed radios, silenced alarms and turned heads (R66) are in `Guards.Jammed.cs`.
- **Radio spoofer** (`Guards.Radio.cs`) and **distance microphone** (`ListenDef`, `GameSim.Listening.cs`, `ObjectiveKind.Listen`).
- **Drone tank** (`DroneGunDef.Round`, `GameSim.DroneTanks.cs`): a drone gun whose pivot and room move. Everything that asks where a drone gun is must ask `DroneGunPivot` and `DroneGunRoom`, never the definition. Guards don't walk round it.
- **Grapples** (`GrappleDef`, `GameSim.Grapples.cs`): a hook and a landing place, one way. A level with one needs a test that it strands nobody.

### As built (R64): swimming

- **Water is a room's** (`RoomDef.WaterY`). Above the ceiling, the room is flooded; lower than the next room's, it holds a pocket of air. `LevelBuilder.Doorway` floods the way between two such rooms. Not the tide (`TideDef`).
- **The body** (`PlayerBody.Swim.cs`) swims where the water over the ground is deeper than `SwimDepth`, and is as tall as somebody crouched. **Breath, hands, splashes and hiding** are `GameSim.Water.cs`.
- **Drawn** by `WaterView` (both sides of the surface) and `LevelView.UnderWater` (one fog for everything, with the eye below).
- Guards never step down into a pool with sheer sides, but would walk down a slope into one: keep slopes off their rounds. Thrown things and blasts take no notice of water.
- A level with a flooded stretch needs a bot that swims it there and back on the air it has.

### As built (R66): the jet

`--bay jet` has a whole flight deck for it. Every number is a first guess, in `JetDef` or at the top of `GameSim.Jet.cs`.

- **One machine of stages** (`JetStage`): parked, climbed into, started, rolling, then away or in the sea. Once the player is in, `StepJet` reads the raw command, and nothing else answers to it. It ends the mission as any `ObjectiveKind.Board` does.
- **It flies out of the level.** `PlayerBody.Ride` goes on where there is no room, and the player still counts as in the last one; `GamePresenter.PlayerCamera` does the same for the eye, so the fog and sky stay as they were.
- **The view is the jet's attitude with the player's look on top,** so banking rolls it (`ViewRoll`). `GameSim.JetEye` is where the eyes are, and `JetView`'s model is built round it: move one and a test on the other fails.
- **The runway must be long enough.** A level with a jet needs the tests in `JetTests`: away at every clearance, and still away after one early pull.

### As built (R66): CARRIER's rules

- **Something plugged in** (`PlugDef`, `GameSim.Plug.cs`): it runs while the player is near and unseen, a wave comes through meanwhile, and being found pulls it out without losing what is done.
- **A truce** (`TruceDef`, `GameSim.Truce.cs`): from one objective on, the crew forget the player and fight whoever has come aboard.
- **Nobody armed to the teeth but them:** `GuardDef.Unarmed` runs for an alarm, keeps down once it rings, and otherwise stays where he is.
- **A ladder can be slower and held on to** (`LadderDef.Speed`, `.Holds`), and somebody behind a searchlight sees only what it is on (`GuardDef.Dazzled`).
- **A late wave is taken for men storming a house,** who step over bodies. For a patrol that only comes late, set `GuardDef.OnRounds`.
- **A railed edge with a doorway in it is a wall as high as its room,** under the sky too: keep such a room's ceiling down to what stands behind it.
- **A seated guard is placed on the floor,** not at the height of the seat; one in a bunk is placed at the height of the bunk.

### As built (R67): FACTORY's rules

- **A line of belts** (`BeltsDef`, `GameSim.Belts.cs`, `.BeltBodies.cs`): belts and machines run off one clock, carry the player and bodies, and jam or ring when a machine is met. `LookFrom` names where whoever comes looks from, for a line through a tunnel.
- **What people keep off** (`PropDef.KeepOff`): everybody but the player walks round it, and no route goes through an opening it fills.
- **A ride in hiding** (`StowDef`), **somebody who leaves and is met again** (`WalkOffDef`: never in two places, and never gone while looked at), and **a strip with no edge** (`JetDef.OpenGround`).
- **A talk between people** (`ListenDef.Said`): as long as its lines take to say. It waits for the radio, and the radio waits for it. Anything that follows a talk can rely on its last line having been said.
- **A hunt** (`TruceDef.Hunted`): those who work there run for the pads in `MissionDef.FleeTo`, are fired on, and are counted.
- **A radio cue's order is not the order it is written in.** Two that could be said at the same moment need different `NotBefore` times, or `Follows`.

### As built (R69): COMMAND's rules

- **Favours asked of the player** (`AskedDef`, `GameSim.Asked.cs`): a call, one panel that wakes (`PanelCall`), and so many seconds. One at a time, never across somebody speaking, only while the player stands on its ground (`Box`), and not before `After` and `AfterSeconds`. The work done at its panel is kept. So many may be missed; one more fails the objective, and nothing more is asked. `Until` calls off whatever is out. A door (`UnlockDef.AfterAsk`) or a line (`RadioCueDef.AfterAsk`) can wait for one to be dealt with: give every favour that can't be gone back to such a door.
- **A crawl** (`CrawlDef`): down whether the key is held or not, no hand for a gun, and what was held comes back after. A body put down anywhere the ceiling is too low to stand starts crouched (`PlayerBody.HeightAt`).
- **A lecture** (`LectureDef`): lines round and round off the mission's clock, so what the player breaks in on can be known. Its clips are in a voice of their own (`Voices.OfLine`), played so that the radio is heard over them and they can be stopped (`SoundPlayer.PlayTalk`). A line isn't begun while the radio is speaking; the clock goes on.
- **A line said at once** (`RadioCueDef.AtOnce`): with `CutsIn`, it stops whoever is speaking dead. `IfCutInOn` and `UnlessCutInOn` choose it by the line of the lecture the player broke in on.
- **Alarms cut for good** (`AlarmsCutDef`), until something that isn't on that wire rings them.
- **Green recruits:** `GuardDef.Aim` under 1, `YieldsAfter` so many of the others are down, and `StartledSeconds` before the first shot, once.
- **Squads who run off** (`WalkOffDef.Runs`), and **a copy held under fire** (`PlugDef.UnderFire`).

### As built (R70): the twins

- **Two fights in one room** (`TwinsDef`, `GameSim.Twins.cs`): what is said, who comes down, when it is dark, the climb back and the goodbye, as one line of stages (`TwinsStage`). An objective of kind `Duel` is done when they have gone.
- **What each does** is hers alone (`Guards.Twins.cs`, `Guards.TwinCharge.cs`, `TwinState`): none of the ordinary guard's mind runs for either, and nothing puts one down. Every round, blow and blade that reaches one goes through `TwinTakes`, which answers struck, missed or turned. Health only brings on the charge; a phase is lost only to a hit while she is open.
- **How they get about:** running; for Yin a run of handsprings (`TwinAct.Tumbling`) along any clear straight line of 3 m or more, in which she can be hit; and short jumps for heights only. Their lines carry their clips' lengths (`TwinLine.Seconds`), so one sister picks up as the other stops.
- **The ballroom** (`Ballroom.Add`) is put into any level at any place, pads, lamps and all. `TwinsBay` has it alone.
- **Her music** is `SoundDirector.ThemeOfTheTwins`, at the full while either fights.

### As built (R70): HOTEL's other rules, tried in `--bay wiring`

- **The Overloader** (`OverloaderDef`, `GameSim.Overloader.cs`): one box on the Gadget button. Pressed by a wall it is set there, pressed again it goes off from wherever the player is, and Use takes it back. Only going off spends one of its three shocks. It knocks out, and never kills.
- **Switchboards** (`SwitchboardDef`, `Favour.Switchboard`): the one in the player's room, once each. A board is two props, the second (`.blown`) hidden until then.
- **Sightings** (`AvoidRule.Sightings`, `Mission.Sightings.cs`): a guard sure of the player counts once, and not again until nobody has seen them for 10 s. `Allowed` forgives so many by clearance. `CallDef.LostSeconds` lets a caller give up when the player is gone.
- **The cradle** (`CradleDef`, `GameSim.Cradle.cs`): built twice, alike, at the top and where it stops; the lower one is drawn on its way down with the player in it. Whoever is above half way is left behind, and is no longer in the level.
- **Cover put down and taken up** (`CoverGapDef`): a guest until one objective, an intruder until another, and then a guest again to everybody.

## 6. HUD

- Drawn on a fixed low-res canvas over the scene, at full frame rate.
- **Health and armour dials:** left and right of the view, segmented, appear when hit, fade after 2 seconds.
- **Ammo:** magazine and reserve, bottom right, with an icon for the round. The magazine number counts back up at the reload click.
- **Crosshair:** only while aiming. **Messages:** one line, lower left. **Hit direction:** red edge flash.
- The HUD reads the state and events only. A picture test feeds it made-up state, with no game running.

### As built (R4)

- The HUD has **its own low-res picture**, the same size as the scene's, redrawn every frame and scaled up over it. So it stays smooth when the scene is redrawn at 20 or 30 Hz, and its pixels match the scene's.
- It is drawn from `HudState`, plain values. `HudDirector` works those out from the sim and its events and owns timing that is only the HUD's: dials stay 2 s after a hit, a message 3 s, the magazine number counts up at 30 a second after the reload click.
- **Each dial is one continuous curved band** with thin slices through it, ten segments draining from the top (D-74). Health is amber, red at 30% and below; armour is blue.
- The crosshair's gap opens with the gun's spread. A scoped gun hides itself and the HUD masks the view to a circle.
- `--hud-demo` draws everything at once from made-up state.

### Speech and failure (25 Dec 2026)

- **A line of the story is a subtitle.** What the radio or a loudspeaker says (a message with `Mission.RadioPrefix` or `SpeakerPrefix`) and what someone says as they hand something over (`SpokenLine.Story`) goes to the subtitle, not the message line. It is wrapped at spaces to the canvas (`HudRenderer.WrapEnd`), stacked upwards from where one row would sit, held for `HudDirector.StorySeconds` (1.5 s and 14 letters a second, 3.5 to 12 s), and nothing a guard says replaces it. A guard's own talk is as before: one row, 2.8 s, heard only if it carries to the player.
- **Why a mission failed stays up.** `Mission.FailedBecause` is the first objective to fail and what failed it; `HudState.MissionFailedWhy` draws it over "MISSION FAILED" for as long as the player goes on.

## 6a. Sound

- **Made in code.** The synth is PolyGunner's: layered oscillators with envelopes. Added: a room tail (four damped echoes), which is what makes a gunshot sound like it happened in a place; and a muffled copy of every sound.
- Rendered once at start-up at 22,050 Hz. The low rate is part of the period sound.
- **The sim never plays a sound.** It raises events; `SoundDirector` plays the player's own gun straight and places the rest: volume by the route through the rooms, pan by the opening it came through, the muffled copy if that route passed a shut door.
- **No falling tones in a gunshot** (D-83). A pitched layer that drops fast is a zap, and the first set sounded "pew pew" for exactly that reason. Weight comes from a low thump that holds its pitch, a layer of low filtered noise, and driving the mix into the soft clip.
- A gun is a click, a body and a tail. The four are built to differ: the rifle brightest, the pocket pistol next, the silenced pistol dull and dry with no tail, the sniper rifle deepest and longest with the bolt after it.
- **Checked by numbers, not by ear.** Tests measure length, level and brightness, and that the guns keep that order. Whether they sound good is Gavin's to judge; `--dump-sounds` writes them as WAV files.
- **Places** (R9, D-114): `RoomSound` in the sim says how much a room rings and what its floor is. Your footfalls are sim events; other people's are worked out from how far each figure moved. A room's echo is the shot replayed twice, later, duller and quieter. Wind, sea and hum are loops (`LoopSynth`) whose levels follow the room your head is in.
- **The score** (R35): every level has a calm and an alarm loop of one tempo and length, listed in `Music.Score` and rendered in parallel at start-up (`Music.RenderScore`). All are played by one band (`Music.Band.cs`: kit, driven bass, rhythm and lead guitar) and mastered to named levels (`Music.Master`: calm, alarm, a quieter calm for stealth missions, a step up for the last two). The synth gained `SynthVoice.Highpass`, `Drive`, `Glide` and `VibratoDelay`, and `Synth.MixLoop`, which wraps a loop's tail round to its start; a voice that asks for none of them renders exactly as before. Tests hold loudness against PLATFORM's, drums on a share of beats, a band in every alarm loop, no two riffs alike, and a clean seam. **Nothing is tuned by ear.**
- **Two riffs** (R40, `Music.Eaglet.cs`): `Music.Motif` is Sparrow's and `Music.EagletMotif` Eaglet's, picked from five by `Music.EagletPick`. `ScoreTheme.Whose` says which a theme carries, and a test finds it (`Music.Carries`). `--dump-riffs` writes the candidates as WAVs.
- **The player's levels:** sounds whose names begin `music_` are levelled by the music setting, everything else by the sound setting (`SoundPlayer.MusicPrefix`).

## 7. Enemies

Built in layers, each usable before the next exists:

1. **Body:** jointed blocks with a head, torso, limbs and hit zones that follow the pose.
2. **Reactions:** flinch, clutch, stagger, fall, by zone. Tested on a dummy that never fights back.
3. **Movement:** routes through portals, opening doors, not getting stuck on each other.
4. **Senses:** sight and hearing.
5. **Decisions:** patrol, investigate, search, run for the alarm, surrender to a gun up close, fight. In a fight: stand, kneel, sidestep, roll, advance. No cover points or flanking; a group closes in and holds (R39).
6. **Shooting back:** more accurate the closer you are, using the same weapons and rules as you.

Layers 1 to 5 except fighting are round R5; fighting and shooting back are R6. Their files hold the numbers.

First-guess chance to hit, each shot, on Secret Agent:

| Distance | 3 m | 8 m | 15 m | 30 m |
|---|---:|---:|---:|---:|
| Chance | 70% | 45% | 25% | 8% |

### As built (R5): layers 1 to 5, without fighting

- **A guard is a figure with a `GuardDef`** (D-92). `Sim/Actors/Figures` owns every body: where it is, its pose, hit zones, health, hat. `Sim/Actors/Guards` owns what a guard does, split by concern: `.Move`, `.React`, `.Sense`, `.Think` (calm) and `.Alert` (everything else). `GuardState` is fixed storage; a step allocates nothing. `GuardTuning` names every number.
- **Each step, in this order:** the light on the player (every tenth step); then for each guard: his reaction if one is playing, else senses, decisions, movement. A fixed order, and his own random stream, so a run repeats exactly.
- **Animation** (D-93): one clip at a time, blended from however he was held, with an arms pose laid over it. Gait clips run at the rate of the ground covered. Reactions and falls are short clips of hand-made poses in `Bodies/ReactionClips`. A body that has finished falling is `Settled`: never posed again, light kept.
- **Routes** (`World/Routes`): the shortest chain of portals this body fits through (tall enough, a step up at most, no real drop), then corners of props inside each room. Doors are opened from 1.7 m and waited for. Feet rest on the highest floor under the body within a step, or a flight of steps can never be started.
- **Not jamming:** guards give way to each other by halves with a push to the right; one who gets nowhere for 1.2 s plans again and ignores people for 1.5 s. The player always gives way to anyone standing.
- **Sight** (D-94): a notice meter from the round's table. One ray a step, round head, chest and legs. Light on the player's chest, moving lights included, scales range and time smoothly.
- **Hearing** uses `SoundPaths`, the same routes as the player's ears. Footsteps four times a second; a burst is one noise. Of those who hear a shot or a shout, the nearest three go to it (how, and what the others do: R39 below).
- **Decisions:** post, patrol, chat, curious, investigate, search, spotted, check a body, run for the alarm, hands up, fetch the gun, down. `GuardMindTests` has a test for each arrow and one that every state leads back to his post.
- **What he says** is text (`GuardLines`) with a wordless synth murmur for a voice; the HUD shows a line only if it would carry to the player's ears.
- **The alarm** is a flag in `LevelState`, so beacons (`MovingLightDef.OnAlarm`) and anything later can read it.
- **Debug:** F9 adds each guard's cone, notice bar, path and interest to the room lines, coloured by what he is doing. `--freeze-guards`, `--guards n`, `--clips a,b --clip-at 0.5`.

### As built (R39): guards as a group

Every number is in `GuardTuning.Group.cs`, and all are first guesses.

- **Under fire** (`GuardState.UnderFire`, 20 s from the last cause): he heard a shot, he or a man he can see or within 5 m was hit, or a round passed or landed within 1.5 m of his head. The last two work with a silenced gun. A round that goes into a lit lamp doesn't count, and nor does a strike or a knife.
- **Every cause goes through one dispatcher** (`Guards.Dispatch`, in `.Hear`). The nearest three (`MaxResponders`) go; the rest **hold** (`GuardMind.Cover`): stopped, gun up, facing it. Once it has been quiet, a man with a round searches two places and one with a post goes back to it.
- **Closing in** (`Guards.CloseIn`): the man in front waits for the others (3 m apart at most, 8 s at most), they stop about 6 m short with the place in sight, aim for 2.5 s, then the first walks up to it and the others search rooms nobody else is in.
- **The next few** come 8 s after the last of those who went is down. This is the number that most changes how hard a level is.
- **Bodies:** the first man to find one kneels and shouts, once for each body. Anyone who comes on it later, or on any body in the next 60 s, or while under fire, searches round about instead. The shout sends men to the body.
- **Head shots** (`Guards.HeadShotStaggers`, `Difficulty.HeadStaggerChance` 0, 0.5, 1): a guard who has spotted you, or has been under fire for 0.3 s, is staggered for 1.1 s by the first: body-shot damage, and he does nothing meanwhile, the alarm and a captor's count included. The next kills. `WeaponDefinition.HeadAlwaysKills` (Klt-Varga, Longacre, Opus Magnum) skips all this, and so do guards' and allies' own rounds.
- **Left out:** men of a siege or a party, who come straight for you; the duellist; colleagues who catch and don't shoot.

### As built (R6): fighting and shooting back

- **The dice choose, then a real shot is fired** (`Guards.Fight`). His chance comes from the table above times what you and he are doing; a hit is aimed at the part of you he can see, a miss up to a metre to one side. The sim traces it like any shot (`GameSim.Fight`): the nearest of wall, prop, door, another guard or you stops it. So cover works without any notion of cover, and accidents happen and count.
- **You are an upright cylinder plus a head.** Leaning moves only the eye and head; guards' rays go to where the head really is.
- **Turns:** a counter of guards firing, three at most; a turn is one burst. A friend within half a metre of the line to you means no burst.
- **Moves** are picked every second or two by weight: distance, what he did last, and whether there is floor to step or roll onto. A roll is played like a reaction, with the mover carrying him sideways.
- **Difficulty** (`Core/Difficulty`) is laid over `GuardTuning` when the sim is made: reaction, accuracy, damage, guard health, notice time, sense range, wave size and gap.
- **Alarm waves** are guards placed in the level from the start, held in reserve (`GuardDef.Wave`), sensing nothing until released. Nothing spawns.
- **Death** is a flag on the sim: input stops, guards stand down, the view and HUD do the rest. The host rebuilds the sim on a key.
- **Fairness** is measured, not argued: `FairnessTests` runs a bot at three skills through the ambush 100 times on each difficulty and holds the shares won to the round's table (D-100 records what that changed).

## 8. Devices: doors, keys, terminals and gadgets

One system covers everything you can use, plant, crack, hack or break. A new device is mostly new data, not new code.

### The shape

Every device has a **state**, an optional **need** (a key item or gadget), a **use time**, a **noise**, and **links** to other devices.

```
 keycard ──> card reader ──opens──> door
 terminal ──switches──> cameras, doors, lights, alarm
 breaker box ──powers──> spotlights, cameras, electric fence
 charge ──destroys──> generator ──powers──> everything on that circuit
```

- **Links are data**, checked by `LevelCheck` (§10).
- **Using something happens in real time.** The world never pauses. Let go, move away or get hit and it stops; long jobs keep their progress.
- **Guards notice.** They see you doing it, hear it, and find what you left: an open safe, a dead camera, a dark spotlight. Each has a small chance to be checked, so quiet methods matter.
- **There's usually a second way:** the card, or the decoder, or a charge, or the vent. Loud ways are quicker.

### The devices

| Device | How you use it | Notes |
|---|---|---|
| **Doors** | Use | Plain, locked, one-way, blast. Guards open doors they have the right to. |
| **Key items** | Pick up, or take from a guard | Metal keys for old locks; **keycards** in three levels (blue, amber, red), where a higher card opens lower readers. |
| **Card reader** | Use with the right card | Decoder works too: slower, and it beeps. Shooting it jams the door shut. |
| **Remote terminal** | Use, then pick from a short menu on its screen | Watch a camera, unlock a door, cut lights, stop an alarm, copy files. You can't see behind you while you're on it. |
| **Data copier** | Plant on a terminal and wait | You can walk off, but must collect it. 20 s; a spot with its own `DeviceDef.CopySeconds` is counted down on screen. |
| **Safe** | Hold and turn the dial, stop on the clicks | Three numbers, about 10 seconds with a steady hand. A code found elsewhere opens it at once. A charge opens it loudly. |
| **Bug** | Plant on a phone, lamp or desk | Must be out of sight of everyone. |
| **Tracker** | Plant on a vehicle or crate | As above. |
| **Camera** | Jam (30 s), shoot, or switch off | Shooting is loud unless silenced, and a dead camera brings a guard. Jamming brings nobody. |
| **Microphones** | Move slowly, or cut the wire | They hear footsteps and gunshots. |
| **Laser beam** | Duck, time it, or cut power. No level has one at foot level (D-323) | Always visible, brighter through dust. One beam, or a **grid**: a group of beams that hold still, sweep, or switch between patterns. Patterns are data, run on the sim clock, and give a warning before they change. Touching one fires its link, usually an alarm. |
| **Spotlight** | Shoot the lamp, cut power, or take out the operator | Being caught in one alerts every guard who can see you. |
| **Charge** | Plant on a marked spot | Timer or remote. Planted ones can be found and disarmed on Covert Agent. |
| **Alarm button, alarm box** | Use to stop, shoot to break | A broken box can't be used by them either. |
| **Quest items** | Pick up | Dossier, ledger, plans, tape reels. Listed in the wrist computer, never lost, never dropped. |

### Rules that keep it fair

- **Nothing can lock you out.** If you destroy something an objective needs, that objective fails at once and says so. The way out of a level never depends on something breakable.
- The one prompt on screen says what will happen: "Crack safe", "Needs amber card".
- The validator and the bot both check that every key can be reached before its door.

### As built (R7): doors, keys, glass and watching eyes

- **`Sim/Gear/Devices`** holds what you carry and every device's state (D-102). Each step: pick up what you walk over; run the cameras, microphones and spotlights; find the device Use would work (nearest in reach, roughly ahead, in sight); work it while Use is held. It tells the sim whether it took Use, so one press never also opens the door beside a reader.
- **State that others must read is in `LevelState`:** `DoorLocked`, `PropGone` (broken glass), `MovingLightOff` (a lamp shot out or unpowered), `AlarmOn`. Rays, bodies, light on the player, guards and the view all read those.
- **`RayCast(..., sight)`** is the one place glass and vision panels are decided (D-103). `HasLineOfSight` is a sight ray.
- **Cameras** see as guards do, one ray a step round three heights, with their own 0.9 s meter. **Microphones** use `SoundPaths`. **Spotlights** use `MovingLights.Strength`. None of them is a new way of seeing or hearing.
- **Traces** live with the guards (`Guards.Traces`): devices report what was left; guards consider each once.
- **`LockCheck`** is the validator's first rule: from a pad with empty pockets, every room and item must be reachable without the decoder.
- **Drawing** (`Game/Rendering/GearView`): boxes in telling colours, drawn each frame; glass added over the scene after the solid world, writing no depth.

### As built (R8): terminals, safes, planting, explosions, lasers

- **Screens** (`Devices.Screens`, D-104, D-105): `Devices.Mode` says a terminal or a safe has the controls. `GameSim` then gives raw input to `StepScreen` and an idle command to the body. The HUD draws the panel from `HudState` (`HudRenderer.Screens`); the sim knows nothing of how it looks.
- **Planting** (`Devices.Plant`): a `PlantSpot` device names the one gadget it takes. Fuses and the copier run in `StepPlanted`; the Gadget button is the detonator for charges with no fuse. Differs from the table above: a bug or tracker may be planted in sight, and being seen gives you away (D-108); disarming on Covert Agent is not built.
- **Explosions** (`GameSim.Blast`, D-106): devices queue a `Blast`; the sim deals with it, since only the sim knows everything a blast can reach. One rule for charges, drums and (R9) grenades. A destroyed generator switches its links off for good; `Needed` devices raise `NeededThingDestroyed`.
- **Lasers** (`Devices.Lasers`, D-107): `BeamAt(def, seconds)` is pure, so the sim, the drawing, the tests and a bot agree on where a beam is. `Touches` is the one rule for stepping over and ducking under.
- **Inventory**: `Devices.ListInventory` fills a list the HUD shows while the Inventory button is held. Quest items are ids in `Devices.Quest`.

### As settled in R10's review

- **Who gets a press of Use.** A device answers one of three ways: it can be worked now; it would work if you had what it asks for (it takes the press, to refuse it); or it has nothing to do (a spent reader, a camera you can't jam). The last may still say a word, but leaves the press for the door or button beside it, and never hides a device further off that has something to say.
- **One hold, one job.** When a job is done, Use must be let go before another starts: a breaker held does not flip back.
- **One rule for breaking** (`Devices.Break`). A bullet breaks the small electrics: readers, locks, cameras, microphones, breaker boxes, terminals. A blast breaks those and generators. Nothing breaks a safe or a plant spot. Whatever broke it, a reader or lock jams its door, a generator's circuit dies, anyone sitting at it is thrown out, and a thing a mission needs says so.
- **A blast reaches a fixed thing** (a device, a pane, a drum) only if no wall, floor or shut door is between them. Props in the way don't shield it: the thing may itself be a prop, or bolted to one.
- **Getting up from a screen,** whatever was held counts for nothing until it has been let go: the trigger held to copy files does not fire the gun when a hit throws you out.
- **A round reports its own flight** (`Tracer`): where from, which way, and how far before something stopped it. The view draws the streak from that and never has to pair a shot with whichever strike came next.

## 9. How each system is proven

Every system gets three kinds of proof before the next one starts:

1. **Tests** on the sim, headless.
2. **A test bay** on the Halcyon rig, opened directly with `--bay <name>`.
3. **A picture** from a smoke run in that bay, looked at by Claude, then a play-test by Gavin.

| Bay | Shows |
|---|---|
| `move` | Jumps, stairs, ramps, ladders, tight corners, doors |
| `light` | A searchlight, an alarm beacon, bright, dark and coloured rooms side by side, a doorway spilling light, breakable lamps, fog |
| `range` | Targets at 3, 8, 15 and 30 m, every gun, every surface for decals |
| `hud` | Buttons to hurt, heal, armour up and swap guns |
| `dummy` | Guards that react but don't fight |
| `devices` | One of everything above, wired together: cards, terminal, safe, camera, spotlight, charges, a short laser grid |
| `guards` | Quiet patrols, an alarm, an ambush |
| `deck` | Open air, long sight lines, fog, height |
| `all` | Everything at once: the engine's final exam. From the boat landing to the helipad, with the garrison, the barracks' waves and the wing's guards all on the rig (R10) |

### The whole rig, played by a bot (R10)

`tests/Support/RigBot.cs` plays the `all` bay with the commands a person has: look, move, Use, fire. It finds its way by rooms and portals, does every job on the route (kit, camera, three locked doors, terminal, safe, charge) and reaches the helipad, loud or quiet. It is the proof that the systems work together through the front door, not by a test reaching in. Tests ask for well under what it was measured to do, so they fail on a broken route and not on a small shift in balance. What it can't say is whether any of it is fair or fun.

### Levels as files (R10)

`LevelJson` writes a `LevelDef` as JSON and reads it back with nothing lost: every field, kinds as words, a point on one line, the format's number first. The C# builders are the source; `assets/levels/halcyon.json` is written from them by `.\dev.ps1 levels`, and a test fails if the two differ. A second test plays the same seeded bot run on the level from the builder and the level from the file and asks for the same result to the last digit. A file that can't be read is reported with a reason and never thrown.

### Measuring speed (R10)

`.\dev.ps1 bench` runs a Release build with the frame rate unlimited, puts a free camera at each of the rig's widest views in turn with everyone on the rig, and writes `artifacts/bench.txt`: frame time (mean, p50, p95, p99, worst), the update and draw shares, triangles against the two budgets in §4, draw calls, and bytes allocated a frame. It says HELD or NOT HELD against a sixtieth of a second, and IN or OVER BUDGET. `--bay carrier --bench --bench-lights` (R66) puts the lights out and on again at two of CARRIER's views instead, at the screen's own rate, and counts the frames that came late and when: with the rate unlimited, that stutter never showed. Two tests cover the sim's side: a steady step of the whole rig allocates nothing, and half an hour of it leaves nobody stuck and nothing growing.

## 10. Checking a level, and levels of the player's own (R11, R60)

There was a level designer here, from R11 to R60. It is gone (D-603); git has it at `d194140`. Two of its parts are still used.

- **`LevelCheck` (`Sim/Design/`)** says everything wrong with a `LevelDef` in plain words, pinned to the thing at fault: rooms that overlap on one storey, things outside their rooms, devices that name what isn't there, patrols that can't be walked, keys behind their own doors, props across doorways, missions that can't be finished; `MachineCheck` does the machines. It never throws and never changes the level. The game doesn't call it. **The missions' tests do**, and a new level should be held to it.
- **`LevelFiles` (`Game/Design/`)** reads `assets/levels/custom/<name>.json`, and writes nothing. Version 1.0.0 went out with the designer in it, so somebody may have a level of their own: one with a mission is a folder on Act One's desk marked "Local", and any can be played with `--level name`. Names are letters, digits, hyphens and underscores. The installer puts nothing in that folder and never writes over it. **So `LevelJson`'s format is still a promise:** a change that old files can't be read with raises `Format`.

### The desk's acts (R45, R65)

Each act is a list in `Cases` (`CasesOf`), a story entry and a bonus; `ScreenFlow.ActsOf` says how many a file has a tab for, each one coming with the last case of the one before. Act Three's desk follows the same rules and is drawn by `PaperScreens.ActThree.cs`: loose papers until its first case is closed (`ScreenFlow.InTheCockpit`), then displays with a map and a fuel gauge, whose sums are `FlightPlan`'s. A case may have its folder before its level (`Cases.Drafts`): it can be read and not started. `MissionDef.OrdersFrom` makes the order a note in one agent's hand, and the other's `DossierNote` the answer to it. `ActThreeDeskTests` holds all of it, and that the story folder gives nothing away.

### Achievements (R68)

- **`AchievementBook`** (`Sim/Achievements/`) is the list, an act to a file: an id (`<level>.<word>`, kept in save files and never changed), a name, what it is for, and how much of it may be shown early (`Reveal`).
- **`AchievementWatch`** (`GameSim.Feats`) is what earns them. It is the last thing in a step, reads the step's events and the sim's state, and changes nothing. Its rules are written with a few helpers (`When`, `AtTheEnd`, `Lasting`, `OnDown`, `OnDone`). A rule that names a thing the level hasn't got puts it in `Missing`, which a test holds empty for every mission.
- **`Harm`** says what put somebody down. Whatever the player does sets `Figures.Doing` while it does it (`GameSim.Blame`), and `Figures.DownBy` keeps it. Anything new that can put a person down must do the same, or it counts as nobody's.
- **Outside a mission:** `PersonnelFile.Feats` keeps them; `ScreenFlow.NoteFeats` is told each frame and saves at once; `DeskFeats` works out those that are read off the file; `FeatToasts` is the slip; `AchievementIcons` holds the pictures as letters, one a dot.
- **For a new mission:** lines in the book, a method in the watch, a picture each, and rows in `AchievementRuleTests` or `AchievementStateRuleTests` (a test fails until there is one).

## 11. Missions and people (R12)

### A mission is data in the level

`LevelDef.Mission` holds a title, a briefing and a list of objectives (`Sim/World/MissionDef.cs`). An objective is a kind, the ids of what it is about, the easiest difficulty it applies on, and optionally an objective it waits **after**, or for a rule an objective it lasts **until**, and a radio line. One level file is one mission.

`Sim/Missions/Mission.cs` is stepped last in the sim's step. It **watches and never acts**: each open objective is judged from the sim's own state (which room the player is in, what is carried, each device's state, who is alive), and nothing it does changes the world. A level with no mission still has a `Mission`, with no objectives, so the counting is always on.

| Kind | Done when | Fails when |
|---|---|---|
| Reach | The player is in a target room | |
| Collect | Every target is carried | |
| Use, Open | Every target device has been planted on, or opened (once done, stays done) | A target is destroyed first |
| Disable | Every target is out of action at once: off or broken, not merely jammed | |
| Destroy | Every target device is broken, or prop gone | |
| Rescue | Enough hostages are safe | Too many are dead for that |
| Protect | (kept) the mission ends | A target dies |
| Avoid | (kept) its until-objective is done, or the mission ends | Its rule is broken: alarm, seen, kill, harm a civilian, touch anybody |
| Eliminate | Every target is dead | |
| Capture | Every target is knocked out or has his hands up | A target is killed |
| Escape | The player is in a target room with everything else done. It ends the mission. | |

- Things to do are judged before rules, so a rule lifts in the step its until-objective is done.
- A failed objective doesn't end the mission. At the way out the player is told what is left, or that it has failed.
- **Whose kill:** the mission compares every figure's health with the step before. A guard's round striking a figure is noted that step, so it isn't the player's. A blast is always counted as the player's (blasts have no owner yet). Practice targets and dummies count for nothing.
- `MissionStats` counts time, shots (one a pull), hits by zone, kills and knock-outs apart, alarms, civilians harmed, hostages out and lost.
- It allocates nothing in steady play; lines for the HUD are made only when something happens.

### Rules a mission can ask for (R24 to 25 Dec 2026)

- **Parties** (`MissionDef.Parties`, `GameSim.Parties.cs`): men of a wave who appear out of sight and come for the player, when the player stands in a box, an objective is done, or so long after something is planted (`AfterPlanting`: UNDERWORKS' copier). `PartyDef.NeedsNotice` makes a box count only while somebody is after the player or the alarm rings, so a level can be crept past it (PRISON).
- **A window ambush** (`MissionDef.Breaches`, R40): the reverse of a party. The men of a wave come through windows *when* the player is looking that way: a trigger, a pane and a landing for each, `Difficulty.BreachWarnSeconds` of ropes first. Behind the player it waits 4 s for the turn, then is called off to the next trigger with the same wave. `LevelBuilder.BreachWindow` makes a window that can be come through and not climbed out of. A man on his way in is on a fixed path (rope, swing, flight, roll, up) and is hit where he is drawn throughout.
- **A steel-cased device** (`DeviceDef.Armoured`): neither a bullet nor a blast breaks it. For the reader on a gate that a fight happens in front of; every other reader still jams its door when shot, and fails what it seals.
- **A staged end** (`MissionDef.Finale`, `GameSim.Finale.cs`): quiet, the guards give up, the controls go dead, a line, the end. With `FinaleDef.AlliesClose` the allies first walk up to the player, the clock waits for one to arrive in plain sight, and the player is turned to face him (`PlayerBody.TurnTowards`).
- **A mission's own senses** (`MissionDef.Senses`): how far and wide its guards see, how loud a footstep is, where dark begins, and `NoticeTimeScale`, which stretches the seconds they take to notice anyone.

- **Added for SIEGE** (R41): **hostages held in groups** (`HeldDef`, `People.Held.cs`: one captor, one clock, a line on being freed, then they wait for their floor to clear and walk to `MissionDef.SafeRooms`); `ObjectiveDef.Allowed`, how many a rescue may lose at each clearance; **a reception** (`ReceptionDef`): the men at the end posted one of two ways by whether a machine was worked; `BreachDef.Patient`; `GuardDef.From`, `.Health` and `.NeverYields`; `RadioAfter`, no radio until an objective is done; `RadioCueDef.Voice`, a line in somebody else's voice; `Fires`, floor that burns from the start; `SceneChangeDef.WhenWorked`; `StormDef.TellsOfShots`. A storm's flash comes in by the nearest real window (`GamePresenter.WindowNear`).
- **Added for STREETS** (R42): **a pursuit** (`MissionDef.Pursuit`, `PursuitDef`, `GameSim.Pursuit.cs`, `Guards.Pursuit.cs`): tails who follow at a walk until it breaks loose, then pairs by stage, from ahead and behind in turn, only ever placed out of the player's sight, and used again once fallen and hidden; **a crowd** (`CrowdDef`, `People.Crowd.cs`) that runs from a shot or blast to the nearest way off not past the shooting; `RadioCueDef.WhenHarmed`; `SceneChangeDef.Loses`, a thing lost with what is blown up; `MissionDef.SignedBy`; `GuardDef.AnswersWithin`, a man told to hold a building and not be drawn off by a shot further away; `RoomDef.SceneryCell`, how coarsely a room's scenery is cut for light.
- **Added for RAID** (R43): **a lift** (`LiftDef`, `GameSim.Lift.cs`): cars that never move, all alike and one over another in plan, and the player carried between them with every door shut; a stop may hold them behind a gate for a set time while waves come. **A call** (`CallDef`): a guard who knows the player in the rooms named takes about 3 s to report it, can be heard at it and is stopped by being put down or stunned; `LiftWave.OnlyIfWarned` and `AvoidRule.CalledIn` ask whether it got out. **Beams held off** (`BeamsDef`): off for whoever is on the radio, with a warning, then on for good. **A jump** (`JumpDef`, `GameSim.Jump.cs`): over an edge, played in the level with the controls gone; it can be cut short and nothing can hurt the player in it. `UnlockDef.WhenOnlyLeavingIsLeft`, a way out that waits for everything else. `MissionDef.FullMusicFrom`, the objective that sets the theme going at the full (`SoundDirector.WideOpen`). From its hostile review: `MissionDef.RadioTakesTurns` (one line at a time on the radio), `RadioCueDef.LosesRadio`, `.UnlessTaken` and `.WhileQuiet`, `MissionDef.AlarmSeconds` (an alarm with no switch), `Blast.ByGuard` (whose doing a blast is), `AvoidRule.CiviliansHurt`, `SceneChangeDef.Ruins`, and `LiftStop.Gate` (where men come to look in), and `BreachDef.RopesFrom` (the roof's edge that ropes are fixed under). What lies in a lift's car, and the marks on its walls, go up with the player (`SimEventKind.LiftCarried`).
- **Added for CHAMBERS** (R44): **a stand-off** (`MissionDef.Standoff`, `StandoffDef`, `GameSim.Standoff.cs`): a hall that may not be entered, seen into or fired near until the men over it are down; then a warning, a count and one shot at a screen; then hostages who run, one of them seized. Every loss gives its reason (`StandoffLostBy`), and until the shot the guards' own fire spares the stage. **A power cut** (`GameSim.Power.cs`): a building's lamps and own light go together, guards see 6 m, night vision turns it round. **Men on show** (`GuardDef.Performs`): they see nothing but their show until it ends. **Live screens** (`GamePresenter.Feed.cs`). **Panels** (`PanelDef`): leaning and round faces that are drawn and never collided with. Bodies far off in a crowd are drawn plainer, by how large they look through a sight. `DeviceDef.Wants`, a thing that must be held before a device works; `RadioCueDef.UnlessDone`, `.WhenDone`, `.CutsIn` (somebody breaking in on the line before) and `.Caption`; where the radio takes turns it also waits for the loudspeakers; `ObjectiveDef.DownWillDo`, knocked out will do.
- **Added for SUBWAY** (R46): **trains** (`TrainDef`, `GameSim.Trains.cs`): several cars on a line of their own, wherever the clock says they are and nowhere else, so that the sim, the picture, the guards and a test all agree. One kills whoever it reaches and hides what is behind it as it passes. It gives warning by sound, grit and headlamps, and by a lamp at each nook where a level has signals (`SignalsFrom`). Guards step into the nearest of `Refuges` when one is due (`Guards.Trains.cs`). **A live rail** (`LiveRailDef`): hurts, once a second, and never kills. **Men down ropes from overhead** (`DropDef`, `GameSim.Drops.cs`, `Guards.Drop.cs`): from a vent, a shaft or anything that moves; QUARRY's helicopters are to use it. `UnlockDef.Label`, a count on screen for a door being opened from the far side; `RadioCueDef.AfterSeconds`; `DeviceDef.Bare`, a device the level draws for itself. Indoors, a figure past the end of the fog isn't drawn. Headlamps white out goggles (`GameSim.Glare.cs`); `WireDef`, tins that rattle and are heard; `UnlockDef.WhenIn` and `.ShutsBehind`, doors that wait for the player and then shut on whoever follows (barred, since guards open locked doors); `FigureDef.Steady`, somebody no gun frightens; `ObjectiveDef.Except`. Loose scenery in a `_glow` texture shows at its own brightness.
- **Added for TRIAL** (R47): **a course** (`MissionDef.Course`, `CourseDef`, `GameSim.Course.cs`): tests that start, fail, start again and pass, each holding the door to the next, judged by `ObjectiveKind.Station`; `StrictFrom`, the clearance at which one mistake ends it; hosts who may not be hurt at any. While it lasts beams and cameras ring no alarm. **Boards** (`RangeDef`, `GameSim.Boards.cs`): scenery the sim swings about its foot (`LevelState.PropTilt`, `PropHingeY`, `PropDef.Swung`) with a ray test of its own. **A watcher** (`GuardDef.Watcher`): he sees and hears as any guard and only tells. **The rescue** (`CourseRescueDef`): who goes and who comes, beams that let the player by and put down whoever else they touch. **Guns worked by looking** (`GunneryDef`, `GameSim.Gunnery.cs`) through **one-way glass** (`PropDef.OneWay`: glass to the player, a wall to a guard's eye and to a round). `LevelBuilder.Hatch`, an opening to look and shoot through with nothing drawn across it; `RadioCueDef.OnlyAfter`.
- **Added for QUARRY** (R48): **helicopters that bring men** (`HelicopterDef`, `GameSim.Helicopters.cs`): called by an objective, the alarm or a place, they fly in, hang there until the men on their ropes (`DropDef.Helicopter`) are down, and leave; `ObjectiveKind.Destroy` may name them. **A launcher** (`Arsenal.Launcher`, `GameSim.Rockets.cs`): a slow rocket among the thrown things. Held on a helicopter through its sight for `LockSeconds` it locks on, and the next rocket turns after it (`StepLock`, `ThrownThing.Homes`). **A helicopter that fights** (`HelicopterDef.Gunners`, `GameSim.HelicopterFight.cs`): its men down, it circles the player side on with a gun in its door; its hull stops bullets, its pilot and gunner don't; with nobody left for the gun it goes, unless a mission still needs one brought down. `HelicopterView` draws it; the level holds one box for each. **Mouths** (`MouthDef`, `GameSim.Mouths.cs`): men who come out of a tunnel one at a time while the alarm is on, the player is near and the mouth is out of their sight. **Rooms under rooms:** a wall may have openings one over another, and a sloping floor's open side is a bank cut to the slope. `DeviceDef.ChargeOnly`, what only a planted charge breaks. **Switches by radio** (`HackDef`, `GameSim.Hack.cs`): steps with taps and a line, a wrong one costing seconds; it raises the alarm and sends the nearest men (`Guards.SendNearest`). `LevelDef.HazeMetres`, the furthest any guard sees; `RadioCueDef.WhenTaken`, `.WhenHelicopter`, `.WhileHelicopter`. Proven by `HelicopterTests`, `QuarryTests`, `QuarryQuietTests` and `QuarryFightTests`.
- **Added for MANSION** (R49): **dogs** (`DogDef`, `GameSim.Dogs.cs`): they scout ahead of a handler, run the player down by scent and bark for help; water loses them, one biscuit takes one dog out of it (`GameSim.Biscuits.cs`), nothing can hurt one, and one whose handler is down calls the men outdoors to him, and then runs off. **People asleep who wake** (`SleepersDef`, `GameSim.Sleepers.cs`): to feet that aren't crouched, or a shot, in their room. They get up and run (`People.Wake.cs`), and raise the alarm once they are out of it. **Wired floors** (`PressureDef`): rooms that ring until an objective is done, with lamps and bells that die with it. **A marksman who notices** (`NestDef.WokenSeconds`): a round past his ear sets him looking. `SensesDef`, a level's own numbers for sight and for what counts as dark. **Cameras** are broken by a round that flies through them (`Devices.OnBulletPassed`), not only by one that lands beside them. `HackDef.OnlyInItsRoom`, for a line that must wait for the room it is about. `RadioCueDef.IntoLineBefore`, somebody who breaks in on one particular line. `RoomDef.SceneryInside`, fittings drawn only with their room: without it everything listed as scenery is drawn whenever the sky is in view. Proven by `DogTests`, `MansionTests`, `MansionHouseTests`, `MansionReviewTests` and `MansionBotTests`.
- **Added for AIRPORT** (R51): **customs** (`ScreeningDef`, `GameSim.Screening.cs`): everything carried goes in a tray, and the arch opens only if it went in while the scanner was blind; a stopped tray is always handed back. **People to find in a crowd** (`HuntDef`, `GameSim.Hunt.cs`): a radar that feels metal and a scanner held on a face or a bag (`GameSim.Radar.cs`); suspicion for a wrong one; staff who walk up, speak and lead people off; a weapon seen or heard in public ends the mission shortly after. **Somebody who runs** (`RunnerDef`, `GameSim.Runner.cs`) a room ahead of the player, can't be stopped, opens doors that were locked and bars one behind him. **A plane that leaves** (`BoardingDef`, `GameSim.Boarding.cs`): rooms can't move, so it is staged props under one offset, and boarding is a scene that begins at the foot of its ramp. **People told where to go** (`People.Told.cs`), which wins over fear. `CrowdDef.KeepsToItsFloor`; `SensesDef.HardestAimScale`. Every staged step has a time after which it happens anyway. After the reviews: a face is scanned from the front, and none before `HuntDef.After` is done; whoever is wanted takes no fright; the public rules lift when the runner draws; he slams a door as he passes it, and says over the radio what it waits for (`RunnerStopDef.ShutRadio`, `ShutUntilRadio`); the plane taxis at one speed, starts once it has been seen, waits for anything his doors wait for, and its count is the last moment it can be caught (`BoardingDef.GoneSeconds`); a count can be to a chance and not only to an end (`Countdown.Chance`, green when open). A level seen from outside needs its own outside: `Airport.Outside.cs` is scenery of the open field, and its rooms' things are drawn only with their rooms (`RoomDef.SceneryInside`). After Gavin's play: **who is wanted is drawn from the sim's seed** (`GameSim.Pick.cs`): `WantedDef.Among` and `WantedBagDef.Among` list the figures and props it may be, `HuntDef.LastComesLast` keeps the last out of the level until the rest are known, and the mark on a bag is a pair of staged props shown on the chosen one only. The host gives such a level a new seed at each start (`Bays.SeedFor`). Proven by `AirportSystemsTests`, `AirportTests`, `AirportWayTests`, `AirportWholeTests`, `AirportReviewTests` and `AirportPickTests`.
- **Fuel that takes the place with it** (R61, COUNTDOWN): `MissionDef.Fuel`, `FuelDef`. Only the player's own rounds and blasts set it off; the chain of blasts that follows is the plane's (`GameSim.PlaneLost.cs`, `LosingThePlace`). A place going up by itself marks its blasts `Blast.ByPlace`. Proven by `CountdownFuelTests`.
- **Added for PLANE** (R52), all in `CabinDef` and `GameSim.Cabin.cs`: **men who fight from behind something** (`CoverPostDef`, `Guards.Cover.cs`, `CoverClips.cs`): a guard takes a post near him, ducks, and comes up over it or beside it to fire. **A side door that pulls people out** (`BlowoutDef`): warned, open, shut; bodies and men in its room go out of it, and so does a player standing on its open floor. **A download that has to be stayed with** (`StayDef`): out of the room for longer than a grace and it begins again. **A blast that loses the mission** (`CabinDef.LostToBlast`, `GameSim.PlaneLost.cs`): it sets off a chain that closes in on the player, and only the last kills; a guard near enough shouts at a pulled pin. **Being taken** (`TakenDef`): the controls go as the player comes in, they are walked to a spot and turned to the front, the door shuts behind them, somebody never seen speaks, and the objective is done when they have finished; `MissionDef.EndStamp` is what the wipe and the report then say. `ObjectiveDef.Except` also names who doesn't count for `AvoidRule.Seen`. Parties that follow a copy to be stayed with come by how far it has run, and wait while the player is away (D-453). `DeviceDef.From` leaves a gadget's spot out below a clearance; `RadioCueDef.WhenOnlyTheEndIsLeft` holds the last line back. A loadout's count is what is given (D-446, D-452), and one mission's leftover can be in the next one's loadout (`StoryChoices.GrenadeKept`, `Plane.GrenadeBay`). Whether a level can be crossed unseen is shown by `UnseenWalker` (tests), which plays the sim forward to know where everybody will look and then walks it with a player's commands. Proven by `PlaneSystemsTests`, `PlaneRulesTests`, `PlaneReviewTests`, `PlaneTests` and `PlaneWholeTests`.
- **Added for RETREAT** (R53): **an offer at gunpoint** (`TakenDef.Cast`, `OfferDef`, `GameSim.Offer.cs`), which is being taken with people in it: a cast who are nowhere until it begins, walk to their marks and keep their guns on the player; lines by any of them, in the player's ear (`TakenLine.InEar`) or only shown (`TakenLine.Seen`); a hand held out until Use has been held for it, and the player's own arm as staged props that come up to meet it. Everybody else still on their feet is gone when it begins. **A wireless that is the mission's music** (`WirelessDef`) between two objectives; the score is silent under it. Falling water is heard wherever a level has spray (`MistDef`). **Every helicopter is drawn as one:** without a gunner it used to be the grey box that stands for it. **A speedboat** (`SpeedboatDef`, `GameSim.SpeedboatAt`, `SpeedboatView`) is one box in the sim, which may be moved and blown up, and the game's model in its place, pointing the way it goes. A mover can wait (`MoverDef.AfterSeconds`) and keep one speed (`Steady`). **A thin cut-out set at an angle** (a palm's fronds) is drawn as two faces and no edges (`TurnedBoxes.Sheet`). A grenade in another shell is another entry in the armoury (`coconut`). Hask, the ropes, the helicopters, the chair, the charges and the held staff are systems other missions had. Proven by `RetreatSystemsTests`, `RetreatRulesTests`, `RetreatTests` and `RetreatWholeTests`.
- **Added for ESCAPE** (R54): **every cell at once** (`JailbreakDef`, `GameSim.Jailbreak.cs`), which opens on an objective and a wait, rings an alarm that never stops, sets named prisoners on named jailers, and lets the rest run; the score is silent until then and full from then on (`SoundDirector.BeforeTheBreakout`). **A friend's rifle** (`OverwatchDef`, `GameSim.Overwatch.cs`): one man at a time is marked by a light as the player comes near, named on the radio, and shot; none of it is on the player's record. **Riding out** (`RideOutDef`, `GameSim.RideOut.cs`): refused with what is left to do, then a scene from the seat which nothing can hurt and which ends the mission. **A snowmobile** (`SnowmobileDef`, `SnowmobileView`), one box in the sim and a model in its place, whole or wrecked, as the speedboat is. A mover may start at a time and bring devices with it (`MoverDef.AtSeconds`, `BringsDevices`). A guard may have an aim of his own (`GuardDef.Aim`). A blizzard has its own thickness and wind, is seen through a window from indoors, and lies between the eye and a lit room seen from outside (`LevelView.WhiteTo`). `--worked` with the name of something explosive blows it up, for a picture. Proven by `EscapeSystemsTests`, `EscapeTests` and `EscapeWholeTests`.
- **Added for FORTRESS** (R55): **drone guns as enemies** (`DroneGunDef`, `GameSim.DroneGuns.cs`, `DroneGunView`): hidden behind a panel, out when the player comes near enough to be seen, half a second to spin up, a burst, a second to reload; a few shots break one; on an objective those left change sides. **Tanks that must not be hit** (`TanksDef`, `GameSim.Tanks.cs`): only the player's shots and blasts break one, the gas follows the player from room to room, and the mission is lost by the clock; shields end it. **Men who keep coming** (`ReinforcementsDef`): at intervals, while the player is in some rooms, never in sight and never past a number at once. **Doors blown in by a team** (`StormDoorsDef`). **A lift that comes back** (`LiftDef.ReturnsAfter`). **Emergency lighting** (`EmergencyDef`). **An alarm nobody presses** (`BellDef`). **Guards with night vision** (`GuardDef.NightEyes`). **A gate that holds guards as well as the player** (`UnlockDef.HoldsGuards`, `RoutePlanner.Shut`). **A screen that cuts between filmed scenes** (`LiveFeedDef.Cuts`, §4). After Gavin's play and the reviews: **a door that shuts on the player** for a time and is let go (`DoorHoldDef`, `MissionDef.DoorHolds`, `GameSim.DoorHolds.cs`); a door the mission holds shut can't be forced by guards (`_heldShut`, `GameSim.Unlocks.cs`). **A door nothing gives away** (`DoorDef.Secret`). A lift's doors are barred while it is away, and it says what is left to do below. Each power cut has its own emergency lights, and those **drown goggles** (`GogglesDef.TooBrightIn`, `GameSim.Glare.cs`). `RadioCueDef.UnlessPartyOut` holds a line back once men are out. **A railed edge with an opening in it is drawn and walked into as a wall:** give the gap an outline edge of its own, as `Fortress.cs` does. Proven by `FortressSystemsTests`, `DroneGunTests`, `FortressScriptTests`, `FortressPictureTests` and `FortressWholeTests`.
- **Added for SURFACE** (R56): **a start on a rope** (`RopeInDef`, `GameSim.RopeIn.cs`): the player rides in on a helicopter and slides down, and can neither do nor suffer anything until then. **A helicopter as a boss** (`HelicopterDef.TankHealth`, `PilotMark`, `FightsFrom`, `GunScale`, `Skin`): two tanks that share what they can take, and a pilot who is a tighter shot. **Ice it goes through** (`IceSiteDef`, `GameSim.Ice.cs`): it makes for a hole away from the player, sinks, blows up below and throws up a geyser. **Snowmobiles with men on them** (`SledDef`, `GameSim.Sleds.cs`, `.SledWay.cs`, `.SledHunt.cs`, `Guards.Ride.cs`): in by a way of their own, then after the player over the ground of `SledDef.Hunts` (empty: round and round), passing close and coming about. They steer by a grid of what is clear, never through anything. With the driver shot one goes straight on until it hits something; with the gunner shot it leaves. **Going by count:** helicopters, machines, men, objectives, lines and scene changes may wait for so many of an objective's devices (`AfterCount`, `DoneCount`), whichever they are, and the last of a set has words of its own (`DeviceDef.LastSays`). An objective after one that isn't given on a clearance waits for the one before that (`Mission.OfferedBefore`). **Lines** may follow straight on from the one before (`RadioCueDef.Follows`), come over the loudspeakers (`.Loudspeaker`), begin at a clearance (`.From`) or wait for a helicopter to be down (`.WhenHelicopterDown`). `SceneChangeDef.Rumble`, a shudder felt everywhere. **Props drawn as something else** (`PropDef.Model`, `PropModels`, `ModelView`, `PropShapes`): a box in the sim, and a lofted plane or missile in its place. `SkyDef.Aurora`; `LevelDef.WaysRoundSolidFirst` (D-524). Proven by `SurfaceRulesTests`, `SurfaceTalkTests`, `SurfaceTests` and `SurfaceWholeTests`.
- **Added for HAVEN** (R57): **somebody beside you** (`PartnerDef`, `GameSim.Partner.cs`): follows the player's own way a few paces behind, is brought up unseen if left behind, shoots, and works at panels in turn (`Jobs`) while men come; being fired on or crowded holds a job up but loses none of it; can be hurt from a clearance (`HurtFrom`), and sees to somebody the player won't (`End`). Their bar is `HudRenderer.Partner.cs`. **Taken in the middle of a mission and freed** (`CaptureDef`, `GameSim.Capture.cs`): the cast, lines, looks, doors and shots of a scene, each at its time. **Somebody who keeps ahead** (`FugitiveDef`), out of harm until the last place. **A ramp held** (`RampDef`, `GameSim.Ramp.cs`): a run that is a scene, a stand, the plane rolling, and what the clock was counting to landing behind it; the plane is drawn from props built out of sight above (`BuiltAbove`). `BlastView` is part of the sky, so land stands in front of it. **Counts:** two in one mission, one of them over an objective's end, and last words said over one that has run out (`RadioCueDef.WhenClockOut`, `ClockDef.EndsAfterSeconds`). Drone guns that wake by objective, scene changes that gather speed (`SceneChangeDef.Quickens`), snow only in some rooms (`BlizzardDef.SnowsIn`). **A ray leaving a room by a wall of several edges** now takes the edge it goes through, not the first on that line (`LevelQueries`). **Scene lines are timed by their clips:** a test reads the clips' lengths and fails if anybody is talked over. **Lights that fail by themselves:** a power cut or a scene change can wait some seconds after its objective, or happen when a clock runs out (`PowerCutDef.AfterSeconds`, `.WhenClockOut`, `SceneChangeDef.WhenClockOut`); the failure screen is held while last words are said. Also `RampDef.LeastHealth`, `CaptureDef.DoorShutsAt` and `ObjectiveDef.NotInFolder` (a stage the mission needs and the dossier doesn't list). A radio cue can be given as a clock passes a time (`RadioCueDef.WhenClockLeft`, `ClockSeconds`); a place that is coming apart can go a piece at a time (`DestructDef.Spreads`, `SpreadDef`, `GameSim.Spread.cs`): fires that catch and roof that falls as the player comes near, or by the clock, never on anybody; whoever is with the player leaves a ramp's hold by a sliding door (`RampDef.Through`, `Door`, `DoorSlides`); and a shot of the story's is fired only once whoever fires it has turned to it. Proven by `PartnerTests`, `CaptureAndRampTests`, `HavenPlaytestTests`, `HavenTests`, `HavenScriptTests`, `HavenWreckTests` and `HavenWholeTests`.
- **Added for the epilogue** (R59): **an ending to an act.** `EndingScene` holds both acts' scenes, `Ending.ScenesOf(act)` lists an act's, and `EndingScript` can now fade in and out or cut through static (`Statics`), write a heading on the picture (`Captions`), and show, hide and pose figures as well as props. **A set can have a feed with no mission round it** (`LevelDef.Film`; `LevelDef.Feed` is whichever there is), and a feed can start late (`CutsFrom`), be shown once and stay on its last scene (`Once`), give each scene its own length (`FeedCutDef.Seconds`) and have people in it who carry guns and fire them, seen and not heard (`FeedGunDef`). **A credits reel to an act:** `CreditsReel.ActOne` and `.ActTwo` (`Of(act)`), each with its own tempo; the picture (`ReelPainter`, `.Ice.cs`, `.Fire.cs`) and the music (`Music.RenderCreditsOf(act)`) both read it and nothing else. Proven by `EndingTests`, `EndingActTwoTests`, `EndingFlowTests` and `CreditsReelTests`.
- **Added for RESCUE** (R58): **a scene from the player's own eyes** (`SceneDef`, `GameSim.Scenes.cs`): it starts with the mission or on an objective, moves the eye along keys that may turn the view over (`GameSim.ViewRoll`), locks a door behind it, says cues at their own seconds (`RadioCueDef.InScene`), and may be skipped by asking twice (`SkipsTo`). Inside one, **a push at the right moment** (`PushDef`): seen by a guard's boots, it loses the mission. **Shooting for somebody who runs by himself** (`WallRunDef`, `GameSim.WallRun.cs`): stretches of wall, each with its men, who reach him and hold him for a time by clearance; he runs on when a stretch is clear. **Witnesses** (`WitnessDef`): a door that stays locked while anybody who has recognised the player since the cells opened is on their feet. A device may want objectives done first (`DeviceDef.WantsDone`, `WantsPrompt`). A loadout may be empty at a clearance. **A whisper** (`VoiceEffects.Hushed`): sixteen bands of noise that follow the voice's own. Two levels share rooms by calling the same builders (`Rescue.cs` uses `Escape`'s). Proven by `RescueTests`, `RescueScriptTests`, `RescueWholeTests` and `VoiceEffectsTests`.
- **A level cut from another's** (`LevelCuts`, `Siege.Shell.cs`): SIEGE starts from ARCHIVE's finished level and changes a copy. A test holds that ARCHIVE's own file stays the same.

### People who aren't guards

A figure with a `Role` of civilian or hostage belongs to `Sim/Actors/People.cs`. They use the guards' rooms, portals, route planner and collider; they are stepped after devices and before guards.

- **Hostage:** Held → (Use held 1.5 s) → Following or Leaving → Safe in an exit room; Cowering and back when a shot goes off within 14 m; Dead.
- **The captor's clock:** a hostage may name a guard. When he has seen the player for certain, or the alarm rings, he is flagged `TurnedOnHostage`: the guards' step then makes him stand and face the hostage and do nothing else, and `People` counts 4 s (6 s on the easiest difficulty), once. Down, knocked out or hands up cancels it.
- **A follower gives way:** `FigureState.GivesWay` lets the player walk through her. She is still solid to guards and doors.
- **Safe** is being in a room an Escape objective names. At the way out a follower doesn't hang back, and once safe she walks clear of the way in.
- **Civilian:** Calm → Cowering at a gun pointed their way in plain sight within 8 m, or a shot.
- Auto-aim skips them; rays don't.

### Bodies and looks

`Skeleton.For(build, skirt)` gives one of six shared skeletons: man or woman, each with no skirt, a knee-length one or a long one. **Every build has its joints at the same heights**, so every pose and clip fits every build; only widths differ. `BodyPart.Skirt` hangs from the pelvis; on a build without one its block is empty and it is neither drawn nor hit. It turns half-way with the mean of the two thighs. An `Outfit` names its build and skirt, and may bare or recolour arms and legs, give the hat its own shell, and add long hair as a shaped piece on the head. What is planned for the twelve missions is `LOOKS.md`.

### How it is proven

Each kind of objective is completed, and failed where it can be, on a two-room level, at each difficulty. Every change of a hostage's state has a test, and the captor's count is timed at each difficulty. `RigBot` plays the rig's mission end to end, freeing the crew and waiting for them; the table of skills against difficulties is in R12's round file. The wrist computer's pages and the results are built from a sim and compared as text.
