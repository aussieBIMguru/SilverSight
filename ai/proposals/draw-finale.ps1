# Draws very basic layout options for LAIR (13) and COUNTDOWN (14), three candidates for a bonus mission,
# and where extra missions could go in the story. Output folder is the first argument.
# The drawing helpers are the ones at the head of draw-archive.ps1.
param([string]$Out)
$head = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'draw-archive.ps1'))
$head = $head.Substring($head.IndexOf('Add-Type'), $head.IndexOf('function Add-Legend') - $head.IndexOf('Add-Type'))
. ([scriptblock]::Create($head))
function Save-Map([string]$name) { $script:g.Dispose(); $script:bmp.Save((Join-Path $Out $name), [Drawing.Imaging.ImageFormat]::Png); $script:bmp.Dispose(); "wrote $name" }

# A key: letters and what they mean, then what a red arrow is.
function Add-Key([int]$x, [int]$y, [object[]]$items, [string]$red) {
  $i = 0
  foreach ($item in $items) { Add-Tag ($x + 12) ($y + 12 + $i * 28) $item[0]; $script:g.DrawString($item[1], $small, $brush, ($x + 32), ($y + 3 + $i * 28)); $i++ }
  if ($red) {
    $p = New-Object Drawing.Pen([Drawing.Color]::FromArgb(190, 40, 30), 2.6); $script:g.DrawLine($p, $x, ($y + 12 + $i * 28), ($x + 26), ($y + 12 + $i * 28)); $p.Dispose()
    $script:g.DrawString($red, $small, $brush, ($x + 32), ($y + 3 + $i * 28))
  }
}

# ══ LAIR (mission 13) ════════════════════════════════════════════════════════════════════════════════════
$lairKey = @(@('1', 'blue card, on a man in that stretch'), @('2', 'amber card'), @('3', 'red card'), @('D', 'blast door: wants that card'), @('T', 'launch technicians (Secret)'), @('X', 'a charge goes here (Covert)'), @('P', 'a party comes for you'), @('!', 'evidence (optional)'))

# ── A: the line ──────────────────────────────────────────────────────────────────────────────────────────
Start-Map 1500 880 'LAIR, OPTION A: THE LINE' 'One way in through the mountain beside the monorail: lava tubes, the works, the living quarters. A card and a blast door end each stretch. Recommended.'
Add-Box 40 430 200 120 "THE BACK DOOR`nSTART. Through the hole`nCAVES left in it" 'Start'
Add-Box 260 430 300 120 "LAVA TUBES`na ledge beside the rail,`nthe glow underneath,`nside tubes to fight from" 'Dark'
Add-Box 580 430 360 120 "THE WORKS`npump hall, pipe galleries,`nthe technicians' cage" 'White'
Add-Box 960 430 360 120 "LIVING QUARTERS`nbunk rooms, a mess, a cinema,`nthe guards' armoury" 'White'
Add-Box 1340 430 120 120 "LIFT`ndown to`nthe silo`n(mission 14)" 'Snow' -Open
Add-Box 260 320 1060 80 "THE MONORAIL: one works car runs tubes, works, quarters and back, every 40 seconds. Cover while it stands at a platform; get off the rail when it comes." 'Dark' -Open
Add-Box 580 170 360 120 "REACTOR PUMPS`nfour, in a pit under the works" 'Dark'
Add-Box 960 170 360 120 "VARRICK'S DINING ROOM`nlaid for twelve. Corvane." 'Goal'
Add-Tag 420 445 '1'; Add-Tag 570 490 'D'; Add-Tag 760 445 '2'; Add-Tag 950 490 'D'; Add-Tag 1130 445 '3'; Add-Tag 1140 410 'D'
Add-Tag 920 535 'T'; Add-Tag 600 185 'X'; Add-Tag 920 185 'X'; Add-Tag 600 275 'X'; Add-Tag 920 275 'X'; Add-Tag 280 535 'P'; Add-Tag 600 535 'P'; Add-Tag 980 535 'P'; Add-Tag 1300 185 '!'
Add-Arrow 240 490 258 490; Add-Arrow 760 430 760 292; Add-Arrow 1320 490 1338 490
Add-Arrow 1140 430 1140 292 -Loud
Add-Note 40 590 "FLOW: three stretches, each a different place, each ended by a blast door that wants a card carried by someone in that stretch (SUMMIT's rule, indoors). The monorail car comes through on a clock: it is moving cover, and the rail is no place to stand. Parties come down the line at you. Red opens Varrick's dining room: Corvane makes his offer across the table, then the fight is the room and the two galleries over it. Beaten, he drops the gun; lower yours or do not. Then the lift. Why: it is your mission as written, in the order written, and nothing can be skipped. Why not: three card gates is SUMMIT's shape again." 1010
Add-Key 1100 580 $lairKey 'the way to Corvane, with the red card'
Save-Map 'lair_option_a_line.png'

# ── B: the ride ──────────────────────────────────────────────────────────────────────────────────────────
Start-Map 1500 880 'LAIR, OPTION B: THE RIDE' 'You take the monorail. Two rides with a fight on the car, and a station between them where you must get off to go on.'
Add-Box 40 300 220 150 "STATION ONE`nSTART. The back door`nopens onto its platform.`nBlue card: the car's key" 'Start'
Add-Box 280 300 300 150 "RIDE ONE`nthrough the lava tubes:`nmen on gantries overhead,`nin side tubes, on a car behind" 'Dark' -Open
Add-Box 600 300 300 150 "STATION TWO: THE WORKS`nthe points are set against you.`nGet off, cross the pump hall,`nthrow them from the signal cabin" 'Key'
Add-Box 920 300 300 150 "RIDE TWO`nout across the crater,`nopen to the sky; Corvane's`nown car comes alongside" 'Dark' -Open
Add-Box 1240 300 220 150 "STATION THREE`nthe quarters, and`nVarrick's dining room.`nCorvane." 'Goal'
Add-Box 600 480 300 100 "REACTOR PUMPS`nunder the works" 'Dark'
Add-Box 600 170 300 100 "TECHNICIANS' CAGE`nbeside the signal cabin" 'White'
Add-Tag 60 315 '1'; Add-Tag 620 315 '2'; Add-Tag 1260 315 '3'; Add-Tag 880 315 'D'; Add-Tag 1440 315 'D'; Add-Tag 620 185 'T'; Add-Tag 620 495 'X'; Add-Tag 880 495 'X'; Add-Tag 300 435 'P'; Add-Tag 940 435 'P'; Add-Tag 1440 435 '!'
Add-Arrow 260 375 278 375; Add-Arrow 580 375 598 375; Add-Arrow 900 375 918 375; Add-Arrow 750 300 750 272; Add-Arrow 750 450 750 478
Add-Arrow 1220 375 1238 375 -Loud
Add-Note 40 610 "FLOW: the car stands still and the mountain goes by, as TRAIN's carriages do. On a ride you fight from the car: they shoot from gantries and side tubes and try to board. At the works you leave it, fight across the pump hall and set the points. The second ride is in the open, and Corvane rides beside you and talks. Why: a set piece no other level has, and it is 'monorail' taken at its word. Why not: you see the lava tubes and the quarters from a window more than you walk them; a fight on a small moving floor is hard to make fair; the most new work of the three." 1010
Add-Key 1100 600 $lairKey 'the last ride, with the red card'
Save-Map 'lair_option_b_ride.png'

# ── C: the crater ────────────────────────────────────────────────────────────────────────────────────────
Start-Map 1500 880 'LAIR, OPTION C: THE CRATER' 'The lair is built round the inside of the crater in three rings, one over another, with the lava lake in the middle.'
Add-Box 520 250 460 220 "THE CRATER`n`nthe lava lake below,`nthe monorail on a bridge across,`nthe sky above" 'Dark' -Open
Add-Box 40 480 1420 90 "LOWER RING (blue): lava tubes, the works, the reactor pumps. START at its west end, from the back door." 'Start'
Add-Box 40 250 460 220 "MIDDLE RING, WEST`n(amber)`nbunk rooms, the mess,`nthe technicians' cage" 'White'
Add-Box 1000 250 460 220 "MIDDLE RING, EAST`n(amber)`narmoury, cinema,`nthe monorail's station" 'White'
Add-Box 40 130 1420 90 "TOP RING (red): Varrick's rooms, and the dining terrace open to the crater. Corvane." 'Goal'
Add-Tag 300 495 '1'; Add-Tag 60 465 'D'; Add-Tag 1440 465 'D'; Add-Tag 480 265 '2'; Add-Tag 1020 265 '3'; Add-Tag 60 235 'D'; Add-Tag 1440 235 'D'; Add-Tag 60 265 'T'; Add-Tag 700 495 'X'; Add-Tag 900 495 'X'; Add-Tag 480 455 'P'; Add-Tag 1020 455 'P'; Add-Tag 1440 145 '!'
Add-Arrow 80 480 80 472; Add-Arrow 1420 480 1420 472; Add-Arrow 500 360 518 360; Add-Arrow 1000 360 982 360
Add-Arrow 80 250 80 222 -Loud; Add-Arrow 1420 250 1420 222 -Loud
Add-Note 40 600 "FLOW: up the inside of the mountain a ring at a time, by a stair at either end; each ring's doors want the card below. Every gallery looks across the crater at every other. Corvane is on the terrace at the top, under the sky. Why: it looks most like a lair, and the glow from below lights everything. Why not: rings that see each other are broad, and two stairs to each ring is two ways round: the thing you asked to stop. The widest views of any level, so the dearest to draw." 1010
Add-Key 1100 590 $lairKey 'up to Corvane, with the red card'
Save-Map 'lair_option_c_crater.png'

# ══ COUNTDOWN (mission 14) ═══════════════════════════════════════════════════════════════════════════════
$countKey = @(@('L', 'a launch terminal: stop it here'), @('W', 'launch computers to wipe (Secret)'), @('P', 'a party comes for you'), @('V', 'Varrick'), @('E', 'Ellery''s code adds two minutes, if she lives'), @('H', 'a door standing open, and a hat, if Corvane does'), @('!', 'evidence (optional)'))

# ── A: down the silo ─────────────────────────────────────────────────────────────────────────────────────
Start-Map 1500 950 'COUNTDOWN, OPTION A: DOWN THE SILO' 'The clock starts as the lift doors open. From the control room down round the missile, a terminal on each gantry, to Varrick at the bottom. Recommended.'
Add-Note 40 142 'TOP' 80;    Add-Box 130 120 510 100 "CONTROL ROOM`nSTART, from the lift. Varrick on the screens,`nand the clock on every wall" 'Start'
Add-Note 40 262 '3' 80;      Add-Box 130 240 510 100 "GANTRY THREE: GUIDANCE`na ring of walkway round the nose" 'White'
Add-Note 40 382 '2' 80;      Add-Box 130 360 510 100 "GANTRY TWO: FUEL`nhoses, tanks that must not be shot" 'White'
Add-Note 40 502 '1' 80;      Add-Box 130 480 510 100 "GANTRY ONE: THE CLAMPS`nthe last terminal: this one stops it" 'Key'
Add-Box 880 120 480 100 "COMPUTER HALL`ntape drives in rows, off the control room" 'White'
Add-Box 880 240 480 100 "SERVICE STAIR, EAST`nthree to two" 'Dark' -Open
Add-Box 880 360 480 100 "SERVICE STAIR, WEST`ntwo to one. A blast door across it" 'Dark' -Open
Add-Box 880 480 480 100 "THE BLAST PIT`nVarrick's booth behind glass,`nand a telephone" 'Goal'
Add-Box 880 620 480 80 "THE FLAME TRENCH: out to the sea, and the boat" 'Snow' -Open
Add-Tag 620 255 'L'; Add-Tag 620 375 'L'; Add-Tag 620 495 'L'; Add-Tag 900 135 'W'; Add-Tag 150 135 'E'; Add-Tag 900 375 'H'; Add-Tag 900 495 'V'; Add-Tag 1340 495 '!'; Add-Tag 150 255 'P'; Add-Tag 150 375 'P'; Add-Tag 150 495 'P'
Add-Arrow 640 170 878 170; Add-Arrow 385 220 385 238; Add-Arrow 640 290 878 290; Add-Arrow 880 310 640 400; Add-Arrow 640 410 878 410; Add-Arrow 880 430 640 520; Add-Arrow 640 540 878 540
Add-Arrow 1120 580 1120 618 -Loud

# Drawn over the arrows: every way from one side to the other goes round behind it.
Add-Box 660 120 200 500 "THE`nMISSILE`n`nin its silo,`nfuelling.`n`nEvery`ngantry`nlooks`nat it" 'Dark'
Add-Note 40 720 "FLOW: one way down. Each gantry has a terminal that must be worked, with its floor's men on you and a party coming up; the third stops the count. Then the pit: Varrick has guards, glass and a great deal to say. With him beaten, the telephone, and the floor goes. Out by the trench. Why: the missile is in view the whole way, the clock is on every wall, and the level gets narrower and hotter as it goes. It ends at the sea, where the last scene starts. Why not: going down to the villain is the wrong way up for some; the control room is where you begin, not where it ends." 1000
Add-Key 1090 705 $countKey 'the way out as the lair goes (Covert: before it does)'
Save-Map 'countdown_option_a_down.png'

# ── B: up the silo ───────────────────────────────────────────────────────────────────────────────────────
Start-Map 1500 950 'COUNTDOWN, OPTION B: UP THE SILO' 'The lift goes to the bottom. Climb round the missile as it fuels, a terminal on each gantry, to the control room and Varrick at the top.'
Add-Note 40 142 'TOP' 80;    Add-Box 130 120 510 100 "CONTROL ROOM`nVarrick, his screens, a window`nonto the silo, a telephone" 'Goal'
Add-Note 40 262 '3' 80;      Add-Box 130 240 510 100 "GANTRY THREE: GUIDANCE`nthe last terminal: this one stops it" 'Key'
Add-Note 40 382 '2' 80;      Add-Box 130 360 510 100 "GANTRY TWO: FUEL" 'White'
Add-Note 40 502 '1' 80;      Add-Box 130 480 510 100 "GANTRY ONE: THE CLAMPS" 'White'
Add-Note 40 622 'PIT' 80;    Add-Box 130 600 510 80 "THE BLAST PIT. START, from the lift" 'Start'
Add-Box 880 120 480 100 "COMPUTER HALL`nbehind the control room" 'White'
Add-Box 880 240 480 100 "THE CRATER RIM`na helicopter pad, the dawn" 'Snow' -Open
Add-Box 880 360 480 100 "SERVICE STAIR, EAST`ntwo to three. A blast door across it" 'Dark' -Open
Add-Box 880 480 480 100 "SERVICE STAIR, WEST`none to two" 'Dark' -Open
Add-Tag 620 255 'L'; Add-Tag 620 375 'L'; Add-Tag 620 495 'L'; Add-Tag 900 135 'W'; Add-Tag 150 615 'E'; Add-Tag 900 375 'H'; Add-Tag 150 135 'V'; Add-Tag 620 135 '!'; Add-Tag 150 255 'P'; Add-Tag 150 375 'P'; Add-Tag 150 495 'P'
Add-Arrow 385 600 385 582; Add-Arrow 640 530 878 530; Add-Arrow 880 510 640 420; Add-Arrow 640 410 878 410; Add-Arrow 880 390 640 300; Add-Arrow 385 240 385 222; Add-Arrow 640 170 878 170
Add-Arrow 1120 220 1120 238 -Loud
Add-Box 660 120 200 500 "THE`nMISSILE`n`nyou start`nunder its`nengines`nand end`nlevel with`nits nose" 'Dark'
Add-Note 40 720 "FLOW: the same silo climbed, not descended. The men come down at you from above. The last terminal is just under the control room; then up to Varrick, who is behind his own blast shutters with the window onto the silo at his back. Beaten, the telephone; then the room goes into the silo and he with it. Out over the rim to a helicopter. Why: you climb to the villain and finish under the sky at dawn, which is how these things usually end. Why not: STORY has a boat and 'the silo floor goes'; both would change (small changes). Climbing with men above you is harder than the reverse." 1000
Add-Key 1090 705 $countKey 'the way out as the lair goes (Covert: before it does)'
Save-Map 'countdown_option_b_up.png'

# ── C: three keys ────────────────────────────────────────────────────────────────────────────────────────
Start-Map 1500 850 'COUNTDOWN, OPTION C: THE THREE WINGS' 'The control room is a hub. Fuel, guidance and power are each down a wing of their own, in any order; then the silo.'
Add-Box 560 260 380 180 "CONTROL ROOM`nSTART. The clock,`nthe three boards,`nVarrick on every screen" 'Start'
Add-Box 40 260 480 180 "FUEL WING`npump rooms, tank farm,`na terminal at its end" 'White'
Add-Box 980 260 480 180 "GUIDANCE WING`ncomputer hall, clean rooms,`na terminal at its end" 'White'
Add-Box 560 110 380 120 "POWER WING`nthe reactor's switch room,`na terminal" 'White'
Add-Box 560 470 380 120 "THE SILO`nopens when all three are off.`nVarrick, at its foot" 'Goal'
Add-Tag 60 275 'L'; Add-Tag 1440 275 'L'; Add-Tag 580 125 'L'; Add-Tag 1000 275 'W'; Add-Tag 580 275 'E'; Add-Tag 920 125 'H'; Add-Tag 580 485 'V'; Add-Tag 920 575 '!'; Add-Tag 500 425 'P'; Add-Tag 1000 425 'P'; Add-Tag 920 215 'P'
Add-Arrow 560 350 522 350; Add-Arrow 940 350 978 350; Add-Arrow 750 260 750 232
Add-Arrow 750 440 750 468 -Loud
Add-Note 40 620 "FLOW: three errands out and back from the middle, in whatever order, each wing with its own men; the silo's door lets go when the third board is dark. Why: a choice of order, and a room you come back to that changes each time. Why not: out-and-back is the same corridor twice, three times over, on a clock; a hub is broad; and the missile, which is the point, is seen last and least. Not recommended." 1000
Add-Key 1090 600 $countKey 'into the silo, with all three off'
Save-Map 'countdown_option_c_wings.png'

# ══ A BONUS MISSION ══════════════════════════════════════════════════════════════════════════════════════
# ── 1: nine years ago ────────────────────────────────────────────────────────────────────────────────────
$bridgeKey = @(@('G', 'the border guard'), @('C', 'Corvane, on your side, a rifle'), @('M', 'the man you are bringing across'), @('S', 'searchlight'), @('!', 'where it goes wrong'))
Start-Map 1500 700 'BONUS 1: BRIDGE (nine years ago)' 'The job in the week that is missing from your file. A night exchange on a frontier bridge. Corvane is your partner. It cannot be won. Recommended.'
Add-Box 40 300 240 130 "WEST BANK`nSTART. A customs shed,`nHask's car, fog" 'Start'
Add-Box 300 300 280 130 "THE APPROACH`na lorry queue, a barrier,`nlamps in the fog" 'White'
Add-Box 600 300 380 130 "THE BRIDGE`niron, a tram line down the middle,`nthe river a long way under" 'Dark' -Open
Add-Box 1000 300 240 130 "EAST GATEHOUSE`ntheir side" 'Key'
Add-Box 1260 300 200 130 "THE FAR YARD`na helicopter" 'Goal'
Add-Box 300 170 280 100 "SIGNAL TOWER`nCorvane's perch" 'Dark'
Add-Box 600 170 380 100 "THE GIRDERS`nunder the roadway: the quiet way over" 'Dark' -Open
Add-Tag 320 185 'C'; Add-Tag 780 315 'M'; Add-Tag 1020 315 'G'; Add-Tag 960 315 'S'; Add-Tag 620 315 'S'; Add-Tag 1280 315 '!'; Add-Tag 320 415 'G'; Add-Tag 1220 415 'G'
Add-Arrow 280 365 298 365; Add-Arrow 580 365 598 365; Add-Arrow 980 365 998 365; Add-Arrow 580 220 598 220; Add-Arrow 440 300 440 272; Add-Arrow 980 240 1060 298
Add-Arrow 1240 365 1258 365 -Loud
Add-Note 40 470 "WHAT IT IS: a short mission with older kit and a younger Hask on the radio. You go over by the girders to fetch a man across; Corvane covers you from the signal tower and is very good. It goes wrong on the far side, you fight back across the bridge beside him, and half-way over you are hit. The screen goes. A voice you know: 'They have a helicopter. I can get one favour.' WHY: it is the one scene the whole story hangs on and nobody sees it; it shows Hask's two pupils as partners before the Lair asks you to shoot one; allies and a staged end already exist. WHY NOT: it adds to the plot (yours to approve), and a mission you cannot win needs to be short and to say so." 1010
Add-Key 1100 470 $bridgeKey 'the way it ends'
Save-Map 'bonus_option_1_bridge.png'

# ── 2: the proving ground ────────────────────────────────────────────────────────────────────────────────
$rangeKey = @(@('Q', 'Quill, behind glass, with a clipboard'), @('1', 'a gadget''s own room'), @('T', 'the time to beat'), @('!', 'Pemberton'))
Start-Map 1500 700 'BONUS 2: RANGE (Quill''s proving ground)' 'Under the Registry. Every gadget and every device in the game, one room each, against the clock. Played for laughs and for times.'
Add-Box 40 300 200 130 "THE LIFT`nSTART. Sign here,`nand here" 'Start'
$rooms = @("KETTLE`na carriage`nfull of steam", "BEAMS`nthe grid,`nall three kinds", "SAFE`nby ear,`nwith a band`nplaying", "CHARGES`nstand further`nback", "TORCH`nand the tide,`nin a tank", "RIFLES`nthunder on`na tape")
for ($i = 0; $i -lt 6; $i++) { Add-Box (260 + $i * 170) 300 160 130 $rooms[$i] 'White'; Add-Tag (280 + $i * 170) 315 '1'; Add-Arrow (240 + $i * 170) 365 (258 + $i * 170) 365 }
Add-Box 1280 300 180 130 "THE BELL`nand the board`nof times" 'Goal'
Add-Box 260 170 1010 100 "THE GALLERY: Quill behind glass the whole way along, saying what happened to Pemberton in each room" 'Dark' -Open
Add-Tag 280 185 'Q'; Add-Tag 1250 185 '!'; Add-Tag 1300 315 'T'
Add-Arrow 1260 365 1278 365 -Loud
Add-Note 40 470 "WHAT IT IS: an obstacle course with a medal time, built from rooms the engine already proves each system in. No story weight; all jokes. Pemberton is finally seen, at the far end, holding the bell. WHY: nearly free (the old rig's test bays are these rooms already), a home for the target times and silly cheats, and something to hand a friend who has five minutes. WHY NOT: it is a test rig with a clipboard; it adds nothing to the story, and Pemberton's one-armed wave in the last office scene is spent early." 1010
Add-Key 1100 470 $rangeKey 'the last sprint'
Save-Map 'bonus_option_2_range.png'

# ── 3: the long table ────────────────────────────────────────────────────────────────────────────────────
$houseKey = @(@('G', 'private security, in dinner jackets'), @('S', 'a servant: nobody''s enemy'), @('F', 'the file marked SPARROW'), @('!', 'the grey-haired man'))
Start-Map 1500 700 'BONUS 3: MERIDIAN (after the end)' 'Opens only with every piece of evidence. A country house on a lake, the night of a dinner. In by the boathouse, up to the room with the long table.'
Add-Box 40 300 220 130 "THE LAKE`nSTART. A punt,`nreeds, the boathouse" 'Start'
Add-Box 280 300 260 130 "THE GARDENS`nyew walks, a maze,`ndogs" 'Snow' -Open
Add-Box 560 300 260 130 "BELOW STAIRS`nkitchens at full tilt,`nthe wine cellar" 'White'
Add-Box 840 300 260 130 "THE HOUSE`nhall, library,`na gallery of portraits" 'White'
Add-Box 1120 300 340 130 "THE LONG ROOM`nthe table, the files,`ntwelve chairs" 'Goal'
Add-Box 560 170 540 100 "THE ROOFS: leads, chimneys, a skylight over the long room" 'Dark' -Open
Add-Tag 300 315 'G'; Add-Tag 580 315 'S'; Add-Tag 860 315 'G'; Add-Tag 1080 315 'G'; Add-Tag 1140 315 'F'; Add-Tag 1440 315 '!'; Add-Tag 800 415 'S'
Add-Arrow 260 365 278 365; Add-Arrow 540 365 558 365; Add-Arrow 820 365 838 365; Add-Arrow 1100 365 1118 365; Add-Arrow 700 300 700 272; Add-Arrow 1100 220 1180 298
Add-Note 40 470 "WHAT IT IS: the room from the last scene, visited. Quiet, weapons out only if it goes wrong, like EMBASSY with nobody on your side. You take the file with your name on it and leave a card on the table. Nobody is caught: it ends with the grey-haired man reading the card. WHY: a reward worth collecting fourteen pieces of evidence for, and it opens the door to a second story without promising one. WHY NOT: it shows the Meridian, whom the story is careful never to show; a whole new house for the few who find everything; and you have said the broad, quiet levels are the weaker ones." 1010
Add-Key 1100 470 $houseKey ''
Save-Map 'bonus_option_3_meridian.png'

# ══ WHERE MORE MISSIONS COULD GO ═════════════════════════════════════════════════════════════════════════
Start-Map 1500 760 'THE STORY, AND FIVE PLACES A MISSION COULD GO' 'The fourteen in order, with what is missing between them. Yellow: the two recommended.'
$names = @('BARRACKS', 'TRAIN', 'VIENNA', "SAFE-`nHOUSE", 'EMBASSY', 'ARCHIVE', "SHIP-`nYARD", 'JUNGLE', 'PRISON', 'SUMMIT', 'TOWER', 'CAVES', 'LAIR', "COUNT-`nDOWN")
for ($i = 0; $i -lt 14; $i++) {
  $fill = if ($i -ge 12) { 'Goal' } else { 'White' }
  Add-Box (36 + $i * 102) 330 92 90 ("{0}`n{1}" -f ($i + 1), $names[$i]) $fill
}
$script:g.DrawString('ACT 1: THE DOSSIER', $bold, $brush, 36, 428); $script:g.DrawString('ACT 2: THE MOLE', $bold, $brush, 444, 428); $script:g.DrawString('ACT 3: COUNTDOWN', $bold, $brush, 852, 428)
# name, box x, the gap's x, fill, text
$slots = @(
  @('a', 250, 439, 'White', "BORDER`nhome across a frontier`nwith the photographs"),
  @('b', 455, 541, 'White', "OPERA`nCorvane asks`nto talk"),
  @('c', 650, 643, 'White', "LODGINGS`nHask's rooms,`nthe night he goes"),
  @('d', 855, 949, 'Key', "WORKSHOP`nthey come for Quill:`nhold the arch"),
  @('e', 1060, 1153, 'Key', "FREIGHTER`nthe supply ship,`nbow to stern, at sea")
)
foreach ($slot in $slots) {
  Add-Box $slot[1] 170 190 110 $slot[4] $slot[3]
  Add-Tag ($slot[1] + 18) 186 $slot[0]
  Add-Arrow ($slot[1] + 95) 280 $slot[2] 328
}
Add-Note 40 470 "a  BORDER, after 4. The safe house has fallen and you are a long way from home with a roll of film. A frontier town in fog: a lorry queue, a checkpoint, a footbridge. Quiet to the barrier, a run over the bridge. Fills: how you got home, and why you still take Ellery's orders (she is the one who gets you through)." 700
Add-Note 40 540 "b  OPERA, after 5. A note in a tidy hand: a box at the opera, Vienna. Corvane wants to tell you something about Hask, and someone does not want it said. Boxes, flies, under the stage. Fills: Corvane is seen once in mission 3 and not again until you fight him in 13." 700
Add-Note 40 610 "c  LODGINGS, after 6. Hask is gone and the Registry's own searchers are in his rooms over a tobacconist's. Get in and out before they finish; nobody may be hurt. Small. Fills: why you go to the shipyard, and what Hask knew." 700
Add-Note 780 470 "d  WORKSHOP, after 9. Out of the prison with nothing. Quill's workshop in a railway arch is the only place left, and the contractors come for him while he packs. Hold it, with whatever is half-built on his benches. Fills: how Quill and Marsh come to be writing in the exercise book in mission 10, and who tells you Ellery has gone up the mountain." 680
Add-Note 780 560 "e  FREIGHTER, after 11. The Barnacle you put on a hull in SHIPYARD is still talking. Board Calder & Voss's supply ship at night in a storm, fight from the bow to the bridge, and take her boat to the black beach. Fills: how you reach the island, and pays off mission 7. One way through, run and gun, thunder to shoot under." 680
Save-Map 'story_gaps.png'
