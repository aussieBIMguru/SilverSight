# The level designer: one page

*Written at the end of R11, 23 Dec 2026. Everything here was built without its author being able to hold a mouse; see "Not yet tried by a hand" at the bottom.*

## Start it

**From the game** (R14): run it (`.\dev.ps1 run`), press a key or two to the file drawer, and choose **Level designer**. Pick a new level, one of yours, or the rig to look at. File, Close the designer comes back to the drawer.

Or straight in from the command line, which is quicker when you are going back and forth:

```powershell
.\dev.ps1 edit example     # the worked example: a yard, a guardroom, a corridor, a locked vault
.\dev.ps1 edit cellar      # opens assets/levels/custom/cellar.json, or starts it if there is none
.\dev.ps1 edit             # opens the rig to look at; Save as gives you a copy of your own
.\dev.ps1 run -- --level cellar    # plays a saved level as the game
```

## The one idea

**Rooms are the spaces. Walls are the gaps between them.**

- Two rooms that **touch** are open to each other along the whole edge they share. You don't make the opening; it is there because they touch, and it follows them when they move.
- To put a **wall** between two rooms, leave a wall's thickness between them (30 cm unless you change it in the Snap menu). The pointer snaps to exactly that distance off any wall: the status line says "a wall's thickness off".
- A **doorway** is cut through such a wall with the Doorway tool: click the wall. It can have a door, or be an open arch, or with a sill be a window.
- A room can be any shape you can click round. One that isn't convex is cut into convex pieces that touch, so it is still one space to walk in.

## The window

| Where | What |
|---|---|
| Left | The tools, and the settings of the tool in hand |
| Middle | The plan: north up, one grid square per snap step, heavier lines every metre and every five |
| Top right | The game's own picture of the level, rebuilt as you change it. **Tab** swaps it with the plan |
| Right | Properties of whatever is picked: numbers to type. Under it, the list of problems; click one to go to it |
| Bottom | The level's name (a star means unsaved), where the pointer is and what it snapped to, and the last thing that happened or was refused |

## Mouse and keys

| Do | How |
|---|---|
| Pan the plan | Drag with the middle or right button |
| Zoom the plan | Wheel; it zooms about the pointer. **F** fits the whole level |
| Fly in the 3D view | Hold the right button over it; mouse looks, W A S D moves, Space and Left Ctrl go up and down, Shift goes slowly |
| Pick | Select tool (**V**), click. Things first, then corners, then walls, then the room's floor |
| Move | Select tool, drag: a corner, a wall (square to itself), a room by its floor (with everything in it), or a thing |
| Call off a drag | **Esc** while dragging |
| Delete what is picked | **Del** |
| Undo, redo | **Ctrl+Z**, **Ctrl+Y**: every step, back to when the level was opened |
| Save | **Ctrl+S**. The save before is kept as `.bak`; File has "Go back to the save before last" |
| Play | **F5** plays from where the pointer is on the plan (or from the start pad). **Esc** comes back. Nothing that happens while playing changes the level |

Each tool has a letter, shown beside it. A number in Properties takes effect when you press Enter or Tab or click away; its plus and minus take effect at once.

## A level in ten minutes

1. **Room** (R): drag from corner to corner. Drag a second one starting just outside the first's wall; it snaps a wall's thickness off.
2. **Doorway** (D): click the wall between them. Tick "locked" first if you want it locked.
3. **Pad** (P): click in the first room. The first pad in a level is named `start`.
4. **Item** (I), kind Card: click somewhere. **Device** (E), kind CardReader: click beside the locked door. It finds the door itself.
5. **Guard** (G): click. Two more **Pads**. Pick the guard (V, click him), then **Patrol** (W) and click each pad in turn.
6. **Lamp** (L): one in each room. A room open to the sky (tick it in Properties) is lit by the day.
7. Look at **Problems**. When it says "Nothing wrong", press **F5**.

## What the checker tells you

Rooms that overlap on one floor; a thing outside its room; a reader or a lock with no door; a lock whose key is nowhere; a guard sent to a pad that is gone, or along a patrol he can't walk; no start pad; a card or key that can only be reached through the door it opens (an error); a room nobody can reach (a warning). Errors stop F5. Warnings don't.

## People and a mission (added in R12)

- **Pick a figure** and Properties has **wears** (any outfit: guards, crew, white coats, the evening dress) and, if they aren't a guard, a **role**: a posed figure, a civilian, or a hostage. A hostage can be **held by** one of the level's guards, and either follows you once freed or makes for the way out alone.
- **Pick nothing** and Properties shows the level's **mission**: its title, the time to beat, the briefing, and the objectives. Each objective has what it says, what it asks for, its targets (typed as names, with commas between), the difficulty it starts on, an objective it waits for, and for a rule what it forbids and until when.
- Hostages are safe in a room an **Escape** objective names. The checker tells you if there is nowhere.
- F5 plays it with the objectives live; Esc inside a play-test still comes back to the designer, so the wrist computer can't be opened there. Use `--level <name>` to play it properly.

## What it can't do yet

- Click things in the plan to make them an objective's targets: names are typed.
- Paint a texture on one wall: a room's walls all wear one texture.
- Copy and paste, or pick several things at once.
- Rotate a room, or a crate (crates sit square to the grid).
- Open the rig's own file for saving: it stays the builder's. Save as makes your copy.

## Not yet tried by a hand

Clicks and drags in the plan were tried with a pretend pointer and looked at in stills, and every decision a click makes has a test. These have **never been tried by anyone**: typing in a box, the keyboard shortcuts, the menus, the wheel, panning, flying the 3D view, and how any of it feels. If a panel ever stops the program with a grey "Assertion failed" box, that is Dear ImGui refusing something the panel asked for: note what you clicked and tell Claude.
