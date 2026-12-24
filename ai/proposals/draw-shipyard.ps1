# Draws three very basic layout options for SHIPYARD (mission 7). Output folder is the first argument.
# The drawing helpers are the ones at the head of draw-archive.ps1.
param([string]$Out)
$head = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'draw-archive.ps1'))
$head = $head.Substring($head.IndexOf('Add-Type'), $head.IndexOf('function Add-Legend') - $head.IndexOf('Add-Type'))
. ([scriptblock]::Create($head))
function Save-Map([string]$name) { $script:g.Dispose(); $script:bmp.Save((Join-Path $Out $name), [Drawing.Imaging.ImageFormat]::Png); $script:bmp.Dispose(); "wrote $name" }
function Add-Legend([int]$x, [int]$y) {
  $items = @(@('N', 'a nest: a sniper or spotter, up high'), @('G', 'a patrol on the ground'), @('S', 'spotlight that sweeps'), @('C', 'camera'), @('T', 'where the tracker goes'), @('!', 'evidence (optional)'))
  $i = 0
  foreach ($item in $items) { Add-Tag ($x + 12) ($y + 12 + $i * 28) $item[0]; $script:g.DrawString($item[1], $small, $brush, ($x + 32), ($y + 3 + $i * 28)); $i++ }
  $p = New-Object Drawing.Pen([Drawing.Color]::FromArgb(190, 40, 30), 2.6); $script:g.DrawLine($p, $x, ($y + 12 + $i * 28), ($x + 26), ($y + 12 + $i * 28)); $p.Dispose()
  $script:g.DrawString('a nest''s line of fire', $small, $brush, ($x + 32), ($y + 3 + $i * 28))
}

# ── A: the long quay ─────────────────────────────────────────────────────────────────────────────────────
Start-Map 1500 760 'SHIPYARD, OPTION A: THE LONG QUAY' 'Night, rain. One quay 300 m long, the freighter at the far end. Nest by nest, west to east. Recommended.'
Add-Box 40 520 1420 60 'THE WATER: black, rain on it. A rowing boat tied under the quay at each end.' 'Dark' -Open
Add-Box 40 300 200 200 "WAREHOUSE ROOF`nSTART.`nYour rifle,`nthe whole quay`nin view" 'Start'
Add-Box 260 400 300 100 "CONTAINER ROWS 1`nlanes between stacks" 'White'
Add-Box 580 400 300 100 "THE RAIL YARD`nflat wagons, open ground" 'Snow' -Open
Add-Box 900 400 300 100 "CONTAINER ROWS 2`nthe crate with the stencil" 'Key'
Add-Box 1220 300 240 200 "THE FREIGHTER`nholds, deck cargo,`nthe bridge" 'Goal'
Add-Box 260 180 300 90 "CRANE 1`ncab 20 m up, a ladder" 'Dark'
Add-Box 580 180 300 90 "GANTRY WALK`nalong the crane rail,`nabove the lamps" 'Dark' -Open
Add-Box 900 180 300 90 "CRANE 2`ncab, and the jib`nout over the ship" 'Dark'
Add-Box 580 290 300 90 "HARBOUR OFFICE`ncamera room, the lights' switch" 'Key'
Add-Tag 280 195 'N'; Add-Tag 920 195 'N'; Add-Tag 1240 315 'N'; Add-Tag 860 305 'N'; Add-Tag 420 415 'G'; Add-Tag 740 415 'G'; Add-Tag 1060 415 'G'; Add-Tag 1440 485 'G'
Add-Tag 600 415 'S'; Add-Tag 1180 415 'S'; Add-Tag 600 305 'C'; Add-Tag 540 415 'C'; Add-Tag 1440 315 'T'; Add-Tag 920 485 '!'
Add-Arrow 300 270 400 398 -Loud; Add-Arrow 940 270 780 398 -Loud; Add-Arrow 1240 340 1100 400 -Loud; Add-Arrow 240 400 258 440; Add-Arrow 560 450 578 450; Add-Arrow 880 450 898 450; Add-Arrow 1200 450 1218 450; Add-Arrow 560 225 578 225; Add-Arrow 880 225 898 225
Add-Note 40 600 "FLOW: from the roof you can see every nest but not reach every one. Take the near crane's man from where you lie; then go down and work east, each nest opening the ground the next one covered. Low road between the containers (patrols, cameras, spotlights), high road along the gantry (only the nests can see you there), or the boat under the quay. Plant the tracker on the freighter, leave by either boat. Why: a sniping level wants long clean lines, and a quay gives them. Easy to read, easy to pace. Why not: it is a corridor, however wide." 1000
Add-Legend 1100 590
Save-Map 'shipyard_option_a_quay.png'

# ── B: the basin ─────────────────────────────────────────────────────────────────────────────────────────
Start-Map 1500 800 'SHIPYARD, OPTION B: THE BASIN' 'A horseshoe of docks round a black basin. Every nest can see every other across the water.'
Add-Box 420 250 660 280 "THE BASIN`n`nthe freighter lies in the middle,`nmoored to both arms by gangways" 'Dark' -Open
Add-Box 620 330 260 120 "THE FREIGHTER" 'Goal'
Add-Box 40 250 360 280 "WEST ARM`nSTART at its tip.`nSheds, a slipway,`ncontainer stacks" 'Start'
Add-Box 1100 250 360 280 "EAST ARM`nfuel tanks, the crane,`nthe harbour office" 'White'
Add-Box 40 100 1420 130 "THE HEAD OF THE BASIN: the gate, the rail yard, the big shed with the crate in it" 'Key'
Add-Tag 60 265 'N'; Add-Tag 380 515 'N'; Add-Tag 1120 265 'N'; Add-Tag 1440 515 'N'; Add-Tag 740 115 'N'; Add-Tag 640 345 'N'
Add-Tag 200 515 'G'; Add-Tag 1280 515 'G'; Add-Tag 400 215 'G'; Add-Tag 1080 215 'G'; Add-Tag 860 345 'T'; Add-Tag 1440 115 '!'; Add-Tag 1120 515 'C'; Add-Tag 60 115 'C'; Add-Tag 420 265 'S'; Add-Tag 1060 265 'S'
Add-Arrow 80 290 1100 290 -Loud; Add-Arrow 1420 500 400 500 -Loud; Add-Arrow 740 140 740 328 -Loud
Add-Arrow 220 250 220 232; Add-Arrow 1280 232 1280 250; Add-Arrow 400 400 618 400; Add-Arrow 1100 400 882 400
Add-Note 40 560 "FLOW: you start on the west arm and can shoot across the water at nests on the east, and they at you. Go round by the head of the basin or across the ship. Each nest you clear opens a stretch of the far side. Why: a duel across water is the purest sniping there is, and the horseshoe gives two ways round. Why not: everything sees everything, so one loud shot wakes the whole yard; hard to make stealth fair, and the open water is a lot of nothing to draw." 1000
Add-Legend 1100 560
Save-Map 'shipyard_option_b_basin.png'

# ── C: the stacks and the ship ───────────────────────────────────────────────────────────────────────────
Start-Map 1500 800 'SHIPYARD, OPTION C: THE CONTAINER YARD' 'A square yard of container stacks with a light tower at each corner and the crane across the middle.'
Add-Box 240 120 1020 70 "THE FREIGHTER, alongside the north quay" 'Goal'
Add-Box 240 210 1020 330 '' 'White'
Add-Note 262 222 'THE YARD: a grid of stacks two and three high, lanes between, tops you can climb to and jump across' 520
Add-Box 600 300 300 150 "THE TRAVELLING CRANE`nspans the yard;`nits cab moves" 'Dark'
Add-Box 40 120 180 110 "LIGHT TOWER`nNW" 'Dark'; Add-Box 1280 120 180 110 "LIGHT TOWER`nNE" 'Dark'
Add-Box 40 430 180 110 "LIGHT TOWER`nSW" 'Dark'; Add-Box 1280 430 180 110 "LIGHT TOWER`nSE" 'Dark'
Add-Box 40 250 180 160 "GATEHOUSE`nSTART.`nOver the wall" 'Start'
Add-Box 1280 250 180 160 "HARBOUR`nOFFICE`ncameras, lights" 'Key'
Add-Tag 60 135 'N'; Add-Tag 1300 135 'N'; Add-Tag 60 445 'N'; Add-Tag 1300 445 'N'; Add-Tag 620 315 'N'
Add-Tag 300 515 'G'; Add-Tag 700 515 'G'; Add-Tag 1100 515 'G'; Add-Tag 400 295 'G'; Add-Tag 1100 295 'G'; Add-Tag 1240 135 'T'; Add-Tag 1000 515 '!'; Add-Tag 1300 265 'C'; Add-Tag 200 135 'S'; Add-Tag 1280 525 'S'
Add-Arrow 200 200 500 300 -Loud; Add-Arrow 1300 200 1000 300 -Loud; Add-Arrow 200 450 500 420 -Loud; Add-Arrow 1300 450 1000 420 -Loud
Add-Arrow 220 330 260 330; Add-Arrow 750 210 750 192
Add-Note 40 570 "FLOW: four towers look down the lanes, the crane looks down on everything. On the ground you are in a maze the towers can see into; on the container tops you are above the patrols and in front of the snipers. Take a tower and you own a quarter of the yard and its rifle rest. Why: 'clear the nests' said most plainly, a tower at a time in any order. Why not: a container maze is easy to get lost in and all looks the same; the ship is an afterthought on the edge." 1000
Add-Legend 1100 570
Save-Map 'shipyard_option_c_yard.png'

# ══ JUNGLE (mission 8) ═══════════════════════════════════════════════════════════════════════════════════
function Add-Legend([int]$x, [int]$y) {
  $items = @(@('G', 'camp soldiers'), @('W', 'gun tower'), @('A', 'anti-air gun (Covert)'), @('M', 'the radio mast (Secret)'), @('X', 'a charge goes here'), @('F', 'commandos wait here'), @('!', 'the plans'))
  $i = 0
  foreach ($item in $items) { Add-Tag ($x + 12) ($y + 12 + $i * 28) $item[0]; $script:g.DrawString($item[1], $small, $brush, ($x + 32), ($y + 3 + $i * 28)); $i++ }
  $p = New-Object Drawing.Pen([Drawing.Color]::FromArgb(190, 40, 30), 2.6); $script:g.DrawLine($p, $x, ($y + 12 + $i * 28), ($x + 26), ($y + 12 + $i * 28)); $p.Dispose()
  $script:g.DrawString('the assault, once the gate is blown', $small, $brush, ($x + 32), ($y + 3 + $i * 28))
}

# ── A: up the river, round the camp ──────────────────────────────────────────────────────────────────────
Start-Map 1500 800 'JUNGLE, OPTION A: UP THE RIVER, THEN THE GATE' 'Dawn mist. Half one: alone up the gullies to the back of the camp. Half two: the gate goes and you fight through beside the commandos. Recommended.'
Add-Box 40 470 300 110 "THE LANDING`nSTART. A dugout,`nthe river mouth" 'Start'
Add-Box 360 470 300 110 "LOWER GULLY`nshallow water, roots,`na log bridge overhead" 'Dark'
Add-Box 680 470 300 110 "THE FALLS`nclimb beside them,`nor the cave behind" 'Dark'
Add-Box 1000 470 300 110 "UPPER GULLY`nthe camp's water pipe,`na drain grating" 'Dark'
Add-Box 360 330 300 110 "THE TRACK`npatrols, a lorry, a checkpoint" 'White'
Add-Box 40 330 300 110 "TREE LINE`nthe commandos lie up here`nuntil the gate goes" 'Snow' -Open
Add-Box 680 100 620 340 '' 'White'
Add-Note 700 110 'THE CAMP: palisade, huts on stilts, parade ground' 400
Add-Box 700 300 160 120 "MAIN GATE`ntwo towers" 'Key'
Add-Box 880 300 190 120 "GENERATOR`npower lines to`nthe towers and mast" 'Key'
Add-Box 1090 300 190 120 "CAGES`nthe scientists" 'White'
Add-Box 700 150 240 120 "COMMAND HUT`nthe plans" 'Goal'
Add-Box 960 150 320 120 "GUN PITS`ntwo anti-air guns" 'White'
Add-Box 1320 100 140 480 "THE HILL`n`nthe radio`nmast,`na path`nup from`nthe upper`ngully" 'Dark' -Open
Add-Tag 720 315 'X'; Add-Tag 840 315 'W'; Add-Tag 900 315 'X'; Add-Tag 720 165 '!'; Add-Tag 980 165 'A'; Add-Tag 1260 165 'A'; Add-Tag 1340 115 'M'; Add-Tag 60 345 'F'; Add-Tag 500 345 'G'; Add-Tag 500 485 'G'; Add-Tag 1140 485 'G'; Add-Tag 1000 125 'G'; Add-Tag 1260 315 'G'
Add-Arrow 340 525 358 525; Add-Arrow 660 525 678 525; Add-Arrow 980 525 998 525; Add-Arrow 1150 470 1150 442; Add-Arrow 1300 525 1318 525; Add-Arrow 500 470 500 442
Add-Arrow 340 385 698 370 -Loud; Add-Arrow 780 300 800 272 -Loud; Add-Arrow 940 210 958 210 -Loud
Add-Note 40 610 "FLOW: quiet up the river gullies under the track, in by the drain or the hill path, set a charge on the gate from inside (and on the generator, the mast, the guns if you want them). Blow it: the commandos come out of the trees and the second half is a fight through the camp beside them to the command hut and the cages. Then the shooting stops. Why: it is the mission as written, two halves with a hard cut between, and the gullies give stealth a shape. Why not: two kinds of level in one is two levels' worth of tuning." 1000
Add-Legend 1100 600
Save-Map 'jungle_option_a_river.png'

# ── B: the valley ────────────────────────────────────────────────────────────────────────────────────────
Start-Map 1500 760 'JUNGLE, OPTION B: THE VALLEY' 'One wide valley with the camp at its head. Any way in you like: river, ridge or road.'
Add-Box 40 420 1000 90 "THE RIVER: gullies along the valley floor, the quiet way" 'Dark'
Add-Box 40 300 1000 90 "THE ROAD: checkpoints, lorries, the commandos' way in later" 'White'
Add-Box 40 180 1000 90 "THE RIDGE: ruins, a lookout post, a rope bridge; the mast at its end" 'Snow' -Open
Add-Box 1060 180 400 330 "THE CAMP`n`ngate on the road,`ngenerator by the river,`ncages and command hut inside,`nguns on the ridge side" 'Goal'
Add-Box 40 540 300 70 "START: the valley mouth" 'Start'
Add-Tag 1080 315 'X'; Add-Tag 1080 495 'X'; Add-Tag 1020 195 'M'; Add-Tag 1440 195 'A'; Add-Tag 1440 495 '!'; Add-Tag 1080 195 'W'; Add-Tag 400 315 'G'; Add-Tag 700 315 'G'; Add-Tag 500 195 'G'; Add-Tag 600 435 'G'; Add-Tag 60 315 'F'
Add-Arrow 190 540 190 512; Add-Arrow 190 420 190 392; Add-Arrow 190 300 190 272; Add-Arrow 1040 465 1058 465; Add-Arrow 1040 225 1058 225
Add-Arrow 80 345 1058 345 -Loud
Add-Note 40 630 "FLOW: three lanes up one valley, crossing where gullies cut the road. Choose your way to the camp, then the same blow-the-gate assault. Why: freedom, and it replays well. Why not: a wide open valley is the hardest thing for rooms and portals to draw, and three long lanes is three times the dressing." 1000
Add-Legend 1100 540
Save-Map 'jungle_option_b_valley.png'

# ── C: the temple camp ───────────────────────────────────────────────────────────────────────────────────
Start-Map 1500 760 'JUNGLE, OPTION C: THE RUINS' 'The camp is built into an old stepped ruin. A short river approach, then terraces going up.'
Add-Box 40 520 420 90 "THE RIVER`nSTART. One gully, short" 'Start'
Add-Box 480 520 980 90 "LOWER TERRACE: the gate, the lorry park, the generator in a roofless hall" 'Key'
Add-Box 580 400 780 90 "MIDDLE TERRACE: barracks under tarpaulins, the cages in a colonnade" 'White'
Add-Box 680 280 580 90 "UPPER TERRACE: gun pits either side of the great stair" 'White'
Add-Box 780 160 380 90 "THE SANCTUARY: command post, the plans; the mast on its roof" 'Goal'
Add-Box 40 400 420 90 "ROOT TUNNELS`nunder the terraces, up through fallen floors" 'Dark' -Open
Add-Tag 500 535 'X'; Add-Tag 1440 535 'X'; Add-Tag 700 295 'A'; Add-Tag 1240 295 'A'; Add-Tag 1140 175 'M'; Add-Tag 800 175 '!'; Add-Tag 600 415 'G'; Add-Tag 1340 415 'G'; Add-Tag 900 535 'W'; Add-Tag 60 535 'F'; Add-Tag 1000 295 'G'
Add-Arrow 460 565 478 565; Add-Arrow 250 520 250 492; Add-Arrow 460 445 578 445
Add-Arrow 970 520 970 492 -Loud; Add-Arrow 970 400 970 372 -Loud; Add-Arrow 970 280 970 252 -Loud
Add-Note 40 630 "FLOW: a short quiet approach, tunnels under the ruin to set the charges, then the assault is straight up the great stair, terrace by terrace. Why: a strong shape, and stepped terraces suit rooms and stairs far better than open jungle. Why not: less 'river gullies' than you asked for, and ruins are a new kit of parts." 1000
Add-Legend 1100 440
Save-Map 'jungle_option_c_ruins.png'
