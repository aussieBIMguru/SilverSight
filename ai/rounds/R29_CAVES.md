# R29: CAVES, hostile review and fixes

*25 Dec 2026 · Unattended · Part of R29 (the review of six levels) · Status: fixed, not played*

## Goal

Take CAVES's fault list from the general pass (`R29_REVIEW.md`, section CAVES) and its own "short of what was asked" (`R28_CAVES.md`), and fix them worst first, looking at a still after each. Gavin's bar for the pass: "ensure levels end up feeling/looking like their theme and somewhat decent".

## The proof: five stills along the route

All with the light a player has there (the moon on the beach, the torch on under the rock). In `artifacts/` in this worktree:

| Still | What it shows |
|---|---|
| `r29-caves-1-beach.png` | The first screen: surf and foam on the left hand, black sand, the cliff with a broken skyline and the mountain behind it, the cave's mouth shored with timber, the watch by their fire |
| `r29-caves-2-seacave.png` | The sea cave by torch: water, a fold of rock near the eye, the post behind sandbags under its lamp, stone hanging from a vaulted roof |
| `r29-caves-3-chasm.png` | The chasm: the red glow coming up both drops, the roped span, the island's posts, stone hanging over it |
| `r29-caves-4-crystal.png` | The crystal chamber: two masses of crystal giving their own light, the garrison's post between them |
| `r29-caves-5-door.png` | The back door: concrete let into the rock, warning stripes, lamps; a fold of rock on the left |

Earlier stills kept for comparison: `r29a-*` (first try: still black on the beach), `r29b-*`, `r29c-*`, `r29d-*` (inside the sea cave, the crystal chamber, the island, the door's chamber).

## Faults taken, and what was done

| # | Fault | What was done |
|---|---|---|
| 1 | The first screen is black; the torch starts off | The beach is moonlit (ambient, haze and sky lifted), and the start now faces up the beach with the surf on the left, not at the cliff. The torch needs no key: it lights itself under the rock and is out under the sky (`TorchDef.OutUnderSky`). Every stage bay opens lit |
| 2 | Nothing reads as a cave: flat walls at right angles | New file `Caves.Rock.cs` grows rock over the rectangles by rule: folds standing out of the walls at their own angles, floor to roof; spikes of stone in three steps in the chambers and boulders in the low places (cover); stone hanging from the roofs in two steps; a faint lichen light along the walls. High roofs are now vaults: they come down towards the walls (`Caves.Roofed`). Post lamps reach 45% further, so a chamber's shape and roof show |
| 3 | Near things burn white under the torch; off is nothing | The torch is softer and wider (1.3 not 2.5, 36° not 24°, 34 m) and throws a little light all round its holder (`TorchDef.SpillShare`, `SpillMetres`), so what is beside you is dim, not black |
| 4 | The beach is sand to a line and then sea | Two lines of foam and a band of wet sand along the water's edge, rocks in the shallows, a wreck with its ribs standing, nets, driftwood, a skiff, the cave's mouth shored and lit. The four rocks that were columns nine metres high are heaps of boulders. The cliff's top is broken rock, each mass its own height, and the mountain stands behind it in the haze |
| 5 | The chasm cannot be fallen into | Each span has a rope on its north side and none on its south, with the broken rope hanging. Step off and it is sixteen metres: it kills. The drops are deeper (to −13), their floors glow, the glow is stronger and comes up the walls, and ledges stand out of the sides |
| 6 | The back door does not look like the base's | A concrete face round it, warning stripes up both sides and over the top, a danger notice, pipes, a grating |
| R28 | The torch is on the Gadget key | No key. On while you stand under rock, out while you crouch (`TorchDef.DousedCrouching`), out under the sky. Said once on screen: "TORCH ON: THEY SEE IT TOO. CROUCH TO DOUSE IT" |

## What was left, and why

- **Walls are still laid on rectangles.** The folds break every long wall and corner, but a room's outline is square under them. Cutting the ground itself at angles (`Yard.Angled`) leaves pockets and was not risked across 60 pieces of ground in one pass.
- **Floors do not slope or step inside a stage.** The climbs between stages are as they were.
- **The dark as a way past everyone was not tried with a bot.** What stands against it now: crouching is the only way to be dark and is slow, the tide does not wait above Agent, the post lamps reach further, and the garrison see 28 m (7 m in the dark; was 6). Whether a patient player can still creep the whole way on Agent is not known.
- **The garrison still neither wade nor drown**, and men beyond the rockfall who hear shooting still walk to it and wait.
- **Folds stop bodies but not bullets** past their core: a fold is scenery (a solid prop may not leave its room, and a fold is half in the wall) with a one-metre solid core.
- **The hold at the door** was not changed. It is now counted on screen by the general pass.
- **No moon is drawn.** The beach is lit as if by one.
- **Grey garrison**, as before.

## Seen and not seen

Seen in stills: everything in the table above, and the inside of the sea cave (`r29d-cave-in.png`: vault, hanging stone, lamps, soldiers), the crystal chamber (`r29d-crystal-in.png`), the island (`r29d-chasm-island.png`) and the door's chamber (`r29d-door-in.png`).

Not seen: the gallery after the changes, the side caves, the wreck and skiff close to, the fall into the chasm, the torch going out as you crouch, anything moving. Nothing was played or heard.

## Tests

- `TheTorch_IsOnWhileYouStand_OutWhileYouCrouch_AndWhoeverCarriesItIsSeenFromFarOff` (was the Gadget-key test).
- `TheFirstStepUnderTheRock_IsLit_TheTorchIsOnWithNothingPressed`: out on the beach, on one step into the cave.
- `TheSpans_HaveARopeOnOneSideOnly_AndSteppingOffTheOtherIsTheWholeDrop`: the rope holds, the open side kills.
- The linear test now allows one way into each south drop (from its span) and none out.
- The whole-mission runs pass unchanged along `Caves.Way`, which the rock is kept clear of.
- `.\dev.ps1 check`: 0 warnings, 2170 passed, 1 skipped, smoke OK.

## Decisions to log

| Area | Question | Decision | Why |
|---|---|---|---|
| CAVES | How is the torch worked without a key? | It is on under rock while you stand, out while you crouch, out under the sky | Gavin called a key for the detonator silly; a torch must work with a gun up, so it cannot be an item in the hand. Hiding becomes one act |
| CAVES | How are square rooms made caves without relaying the ground? | Rock grown over the plan by rule (`Caves.Rock.cs`), kept clear of posts, lamps, cover and the trodden way (`Caves.Way`) | The ground is some 60 rectangles that the tide, the parties and the tests all lean on |
| CAVES | Which side of a span is open? | The south; the north keeps its rope | One rope to steady by, one side to fall from; guards cross in the middle |
| CAVES | Is the beach dark? | No: moonlit, so the watch see further on it than in the caves | The first screen has to read as a beach. The torch is out there, so standing by the boat is still unseen (tested) |
| Engine | `TorchDef` gains `DousedCrouching`, `OutUnderSky`, `SpillShare`, `SpillMetres` | General; a torch with a switch still works as before | |

## Text for Gavin to check

- On screen, once: "TORCH ON: THEY SEE IT TOO. CROUCH TO DOUSE IT".
- Quill's note, changed: "One torch, clipped to your collar so both hands are free. It lights itself when you go in under the rock, and it is out while you crouch. They will see it as far as you see by it. Two charges. ..." (the rest as it was).
- The order's time: "0210 hours. A low moon" (was "No moon").

## Shared files touched

- `src/SilverSight.Sim/World/TideDef.cs` (`TorchDef`: four properties added).
- `src/SilverSight.Sim/GameSim.Torch.cs`.
- `src/SilverSight.Game/Rendering/DynamicLights.cs` (the torch's spill: one property and five lines).
- `src/SilverSight.Game/Rendering/GamePresenter.cs` (one line setting it).
- `assets/levels/halcyon.json`, `assets/levels/custom/example.json` (regenerated).

No textures were added or changed.

## Second go (25 Dec 2026)

Sent back on two of the five stills: the crystals were "two huge flat rectangular slabs ... teal walls, not crystal", and the cliff was "a flat patterned wall".

| Place | What was done | Still |
|---|---|---|
| The crystal chamber | The three slabs from floor to roof are gone. Nine clusters of prisms stand in the chamber and its bays (`Caves.Crystal.cs`, `Caves.CrystalClusters`): each prism 0.3 to 1.2 m through and taller than wide, leaning its own way (three lengths, each stood further over), with a point; shards round each cluster's foot; prisms hanging from the roof over it; two glow lamps to a cluster. The `crystal` texture is repainted as upright faces with bright edges and a cut across each, not diagonal stripes, and is lighter | `r29-caves-4-crystal-second.png`, and from inside the chamber `r29-caves-4-crystal-second-b.png` |
| The beach | Rock stands out of the cliff in two tiers, each piece its own depth (to 4.5 m), width, height and angle, in two tones, some rising over the cliff's edge; the same, shallower, on the rock to north and south; a talus of stones along the foot; an overhang and two shoulders at the cave's mouth; a second, taller line of rock behind the skyline; a moon low in the north, in the first view, with glints on the water. The cliff's own pattern is drawn larger | `r29-caves-1-beach-second.png` (the first screen), and the cliff and mouth closer to in `r29-caves-1-beach-second-cliff.png` |

What I saw: the crystal stills read as glowing crystal in a cave. The first screen reads as a shore under a cliff at night with a moon; it is still dark, the moon is pale because the haze takes half of it, and the cliff's far end is still mostly its pattern. The glints on the water are faint.

Not changed: everything else. Prisms and cliff faces are scenery: they stop a body and not a bullet. `.\dev.ps1 check`: 0 warnings, 2297 passed, 1 skipped, smoke OK.

Shared files touched in this go: `tools/SilverSight.TextureGen/CavePainters.cs` (CAVES's own painters: `Crystal` repainted), `assets/textures/generated/crystal.png` and the contact sheet, the two regenerated level files. No new texture; `TextureCatalog.cs` untouched.
