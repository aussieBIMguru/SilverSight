# Draws the layout options for TRAIN (mission 2) and VIENNA (mission 3) as PNGs, in the manner of the
# Barracks maps. Output folder is the first argument.
param([string]$Out)
Add-Type -AssemblyName System.Drawing
$script:g = $null
$ink = [Drawing.Color]::FromArgb(30, 30, 34)
$pen = New-Object Drawing.Pen($ink, 2.2)
$thin = New-Object Drawing.Pen($ink, 1.4)
$dash = New-Object Drawing.Pen([Drawing.Color]::FromArgb(110, 110, 120), 1.6); $dash.DashStyle = 'Dash'
$font = New-Object Drawing.Font('Segoe UI', 10.5)
$small = New-Object Drawing.Font('Segoe UI', 9)
$bold = New-Object Drawing.Font('Segoe UI Semibold', 11)
$big = New-Object Drawing.Font('Segoe UI Semibold', 17)
$brush = New-Object Drawing.SolidBrush($ink)
$centre = New-Object Drawing.StringFormat; $centre.Alignment = 'Center'; $centre.LineAlignment = 'Center'

function Start-Map([int]$w, [int]$h, [string]$title, [string]$sub) {
  $script:bmp = New-Object Drawing.Bitmap($w, $h)
  $script:g = [Drawing.Graphics]::FromImage($script:bmp)
  $script:g.SmoothingMode = 'AntiAlias'; $script:g.TextRenderingHint = 'AntiAlias'
  $script:g.Clear([Drawing.Color]::White)
  $script:g.DrawString($title, $big, $brush, 24, 14)
  $script:g.DrawString($sub, $font, $brush, 26, 48)
}
function Add-Box([int]$x, [int]$y, [int]$w, [int]$h, [string]$text, [string]$fill = 'White', [switch]$Open) {
  $r = 14; $path = New-Object Drawing.Drawing2D.GraphicsPath
  $path.AddArc($x, $y, $r, $r, 180, 90); $path.AddArc($x + $w - $r, $y, $r, $r, 270, 90)
  $path.AddArc($x + $w - $r, $y + $h - $r, $r, $r, 0, 90); $path.AddArc($x, $y + $h - $r, $r, $r, 90, 90); $path.CloseFigure()
  $c = switch ($fill) { 'Snow' { [Drawing.Color]::FromArgb(236, 242, 248) } 'Key' { [Drawing.Color]::FromArgb(255, 240, 200) } 'Goal' { [Drawing.Color]::FromArgb(255, 216, 210) }
    'Start' { [Drawing.Color]::FromArgb(214, 236, 214) } 'Dark' { [Drawing.Color]::FromArgb(226, 226, 232) } 'Water' { [Drawing.Color]::FromArgb(206, 226, 240) } default { [Drawing.Color]::White } }
  $b = New-Object Drawing.SolidBrush($c); $script:g.FillPath($b, $path); $b.Dispose()
  if ($Open) { $script:g.DrawPath($dash, $path) } else { $script:g.DrawPath($pen, $path) }
  $rect = New-Object Drawing.RectangleF(($x + 6), ($y + 4), ($w - 12), ($h - 8))
  $script:g.DrawString($text, $font, $brush, $rect, $centre)
}
function Add-Arrow([int]$x1, [int]$y1, [int]$x2, [int]$y2, [switch]$Loud) {
  $p = if ($Loud) { New-Object Drawing.Pen([Drawing.Color]::FromArgb(190, 40, 30), 2.6) } else { New-Object Drawing.Pen($ink, 1.8) }
  $cap = New-Object Drawing.Drawing2D.AdjustableArrowCap(4.5, 5.5); $p.CustomEndCap = $cap
  $script:g.DrawLine($p, $x1, $y1, $x2, $y2); $p.Dispose()
}
function Add-Tag([int]$x, [int]$y, [string]$letter) {
  $script:g.FillEllipse([Drawing.Brushes]::White, $x - 12, $y - 12, 24, 24); $script:g.DrawEllipse($thin, $x - 12, $y - 12, 24, 24)
  $script:g.DrawString($letter, $bold, $brush, (New-Object Drawing.RectangleF(($x - 12), ($y - 12), 24, 24)), $centre)
}
function Add-Note([int]$x, [int]$y, [string]$text, [int]$w = 300) {
  $script:g.DrawString($text, $small, $brush, (New-Object Drawing.RectangleF($x, $y, $w, 220)))
}
function Add-Legend([int]$x, [int]$y, [object[]]$items) {
  $i = 0
  foreach ($item in $items) { Add-Tag ($x + 12) ($y + 12 + $i * 28) $item[0]; $script:g.DrawString($item[1], $small, $brush, ($x + 32), ($y + 3 + $i * 28)); $i++ }
  $p = New-Object Drawing.Pen([Drawing.Color]::FromArgb(190, 40, 30), 2.6); $script:g.DrawLine($p, $x, ($y + 12 + $i * 28), ($x + 26), ($y + 12 + $i * 28)); $p.Dispose()
  $script:g.DrawString('the loud way, or the chase', $small, $brush, ($x + 32), ($y + 3 + $i * 28))
}
function Save-Map([string]$name) { $script:g.Dispose(); $script:bmp.Save((Join-Path $Out $name), [Drawing.Imaging.ImageFormat]::Png); $script:bmp.Dispose(); "wrote $name" }

$trainLegend = @(@('B', 'soldiers board here'), @('P', 'passengers: harm none'), @('K', 'key (guard''s, steward''s)'), @('U', 'coupling release'), @('T', 'Travelling Kettle helps'), @('!', 'evidence (optional)'))
$viennaLegend = @(@('M', 'the meeting; the shot'), @('P', 'police arrive here'), @('C', 'civilians: harm none'), @('K', 'the contact''s key'), @('L', 'street lamp to break'), @('!', 'evidence (optional)'))

# ── TRAIN, option A: the whole train ─────────────────────────────────────────────────────────────────────
Start-Map 1500 770 'TRAIN, OPTION A: THE WHOLE TRAIN' 'Nine carriages in one line, moving, at night. Three lanes: corridor, compartments, roof. Recommended.'
$cars = @(@('ENGINE', 'Dark'), @('TENDER', 'Dark'), @("MAIL VAN`nsacks, a cage", 'White'), @("DINING CAR`nsteward, tables", 'White'), @("SLEEPER 1`nofficers'", 'White'), @("SLEEPER 2`nSTART:`nyour berth", 'Start'), @("SLEEPER 3`nfamilies", 'White'), @("DAY COACH`nopen seats", 'White'), @("GUARD'S VAN`nthe telegram", 'Key'))
for ($i = 0; $i -lt $cars.Count; $i++) { Add-Box (40 + $i * 160) 300 150 130 $cars[$i][0] $cars[$i][1] }
Add-Box 360 200 1110 70 'THE ROOF: wind, low signal gantries to duck, tunnels that put the lights out. The quiet way past a full corridor.' 'Snow' -Open
Add-Box 360 460 1110 60 'THE OUTSIDE STEP (one side only): hand over hand along the footboards, past lit windows.' 'Dark' -Open
Add-Tag 440 315 'B'; Add-Tag 1420 315 'B'; Add-Tag 760 415 'P'; Add-Tag 1080 415 'P'; Add-Tag 1240 415 'P'; Add-Tag 600 415 'K'; Add-Tag 1310 365 'U'; Add-Tag 990 315 'T'; Add-Tag 1440 415 '!'
Add-Arrow 900 300 900 272; Add-Arrow 900 430 900 458; Add-Arrow 990 365 1150 365; Add-Arrow 1150 365 1300 365
Add-Arrow 1300 300 1000 240 -Loud; Add-Arrow 1000 240 440 240 -Loud; Add-Arrow 440 272 300 300 -Loud
Add-Note 40 540 "FLOW: wake in your berth as the train halts and soldiers board at both ends, asking for you by name. Rearward first (the guard's van: the telegram, and the release that drops the rear coaches and the men in them), then forward over the roof or through the dining car to the engine. Leave by slowing the train at the bridge, or jump at the water tower." 760
Add-Legend 860 540 $trainLegend
Add-Note 1150 540 "Why: it is what the campaign says (one long line), every carriage is the same kit of parts, and three lanes make a corridor a choice. Why not: it is narrow; a fight in it is a queue." 320
Save-Map 'train_option_a_whole_train.png'

# ── TRAIN, option B: the halt ────────────────────────────────────────────────────────────────────────────
Start-Map 1500 760 'TRAIN, OPTION B: THE HALT' 'The train is held at a border halt in the snow. Half train, half station.'
for ($i = 0; $i -lt 3; $i++) { Add-Box (60 + $i * 170) 330 160 110 @("GUARD'S VAN`nthe telegram", "SLEEPER 3", "SLEEPER 2`nSTART")[$i] @('Key', 'White', 'Start')[$i] }
for ($i = 0; $i -lt 3; $i++) { Add-Box (930 + $i * 170) 330 160 110 @("DINING CAR", "MAIL VAN", "ENGINE`nleave by it")[$i] @('White', 'White', 'Goal')[$i] }
Add-Box 590 330 320 110 "THE GAP`nthe train is split for inspection:`nfloodlit ballast, a searchlight" 'Snow' -Open
Add-Box 60 480 1380 70 'PLATFORM: lamps, a porter''s trolley, soldiers in pairs, passengers turned out in their coats' 'White'
Add-Box 240 580 280 120 "WAITING ROOM`npassengers held;`nan officer with a list" 'White'
Add-Box 560 580 280 120 "STATIONMASTER'S OFFICE`ntelegraph: who sold your route`n(Secret)" 'Key'
Add-Box 880 580 280 120 "SIGNAL BOX`nthe lever that lets`nthe train go" 'Key'
Add-Box 60 150 1380 110 "THE FAR SIDE OF THE TRAIN: a goods siding in the dark, wagons, a water tower. No lamps. The way round everything." 'Dark' -Open
Add-Tag 80 345 '!'; Add-Tag 210 425 'U'; Add-Tag 360 495 'B'; Add-Tag 1100 495 'B'; Add-Tag 380 595 'P'; Add-Tag 700 595 'K'; Add-Tag 750 345 'T'
Add-Arrow 480 330 480 262; Add-Arrow 480 440 480 478; Add-Arrow 700 550 700 578; Add-Arrow 1020 550 1020 578; Add-Arrow 900 205 1180 328
Add-Arrow 1020 580 1180 442 -Loud; Add-Arrow 1260 385 1420 385 -Loud
Add-Legend 1200 570 $trainLegend
Add-Note 60 705 "FLOW: get off on the dark side or walk the platform as a passenger, reach the signal box and the engine, and go. Why: room to move and to fight, and passengers to protect in one place. Why not: it is less a train than a station with a train in it, and the story's line is 'carry it west'." 1100
Save-Map 'train_option_b_halt.png'

# ── TRAIN, option C: two trains ──────────────────────────────────────────────────────────────────────────
Start-Map 1500 640 'TRAIN, OPTION C: TWO TRAINS' 'Your express and a troop train run side by side for the length of a valley. Cross between them.'
for ($i = 0; $i -lt 7; $i++) { Add-Box (90 + $i * 190) 150 180 100 @("GUARD'S VAN`n(telegram)", "DAY COACH", "SLEEPER`nSTART", "SLEEPER", "DINING CAR", "MAIL VAN", "ENGINE")[$i] @('Key', 'White', 'Start', 'White', 'White', 'White', 'Dark')[$i] }
for ($i = 0; $i -lt 7; $i++) { Add-Box (90 + $i * 190) 360 180 100 @("FLAT WAGON`na field gun", "TROOP COACH`nfull", "TROOP COACH`nfull", "OFFICERS' COACH`nthe list (Secret)", "FLAT WAGON`ncrates", "BRAKE VAN`nleave by it", "ENGINE")[$i] @('White', 'Dark', 'Dark', 'Key', 'White', 'Goal', 'Dark')[$i] }
Add-Note 90 272 'the express (yours): passengers, soldiers searching it from both ends' 700
Add-Note 90 468 'the troop train: where they came from. Slower, so it falls behind a coach at a time.' 700
Add-Tag 110 165 '!'; Add-Tag 250 235 'U'; Add-Tag 540 235 'P'; Add-Tag 730 235 'P'; Add-Tag 480 165 'B'; Add-Tag 860 375 'K'; Add-Tag 920 235 'T'
Add-Arrow 370 250 370 358; Add-Arrow 940 250 940 358; Add-Arrow 1130 358 1130 252
Add-Arrow 940 410 1100 410 -Loud; Add-Arrow 1100 410 1270 410 -Loud
Add-Legend 1220 480 $trainLegend
Add-Note 90 510 "FLOW: the search drives you out of your own train; the only way past it is across to theirs at the three places the tracks close up, through the officers' coach, and back. Why: the best set piece of the three. Why not: two moving things that drift apart is the most new engine work, and a missed jump is a death with nothing to learn from." 1050
Save-Map 'train_option_c_two_trains.png'

# ── VIENNA, option A: the quay and the old town ──────────────────────────────────────────────────────────
Start-Map 1500 860 'VIENNA, OPTION A: THE QUAY AND THE OLD TOWN' 'Dusk. A meeting on the quay goes wrong; three ways through the old town to the safe house. Recommended.'
Add-Box 40 620 1420 70 'THE CANAL' 'Water'
Add-Box 40 520 520 90 "THE QUAY`nSTART. The contact at the rail. The shot. The hat." 'Start'
Add-Box 600 520 400 90 "TOWPATH AND ARCHES`nunder two bridges, lamps, a barge tied up" 'White'
Add-Box 1040 520 420 90 "LANDING STAGE`nsteps up into the old town" 'White'
Add-Box 40 330 300 160 "MARKET ARCADE`nshuttered stalls, late shoppers,`na tram stop" 'White'
Add-Box 370 330 300 160 "COURTYARDS`nthree, locked one to the next.`nWashing lines, cellar doors" 'Key'
Add-Box 700 330 300 160 "CHURCH SQUARE`nopen, lit, a fountain.`nPolice vans draw up here" 'Snow' -Open
Add-Box 1030 330 430 160 "TENEMENT STAIRS AND ROOFS`nup five floors, over the tiles,`ndown a fire ladder" 'Dark'
Add-Box 370 130 300 160 "BACK LANE`ndark, bins, one lamp" 'Dark'
Add-Box 700 130 300 160 "THE STREET OF THE SAFE HOUSE`na cafe, a parked van,`na man reading a paper" 'White'
Add-Box 1030 130 430 160 "THE SAFE HOUSE`nnumber 14. The door only opens`nif nobody is behind you (Covert)" 'Goal'
Add-Tag 300 535 'M'; Add-Tag 520 535 '!'; Add-Tag 200 595 'K'; Add-Tag 840 345 'P'; Add-Tag 60 345 'P'; Add-Tag 180 475 'C'; Add-Tag 880 475 'C'; Add-Tag 820 145 'C'
Add-Tag 640 535 'L'; Add-Tag 390 145 'L'; Add-Tag 980 345 'L'; Add-Tag 650 345 'K'
Add-Arrow 190 520 190 492 -Loud; Add-Arrow 340 410 368 410 -Loud; Add-Arrow 520 330 520 292 -Loud; Add-Arrow 670 210 698 210 -Loud; Add-Arrow 1000 210 1028 210 -Loud
Add-Arrow 560 565 598 565; Add-Arrow 1000 565 1038 565; Add-Arrow 1250 520 1250 492; Add-Arrow 1250 330 1250 292
Add-Arrow 670 410 698 410; Add-Arrow 850 330 850 292
Add-Legend 40 110 $viennaLegend
Add-Note 40 710 "FLOW: meet the contact; the shot comes from across the water and Corvane tips his hat; take the key from the body or leave it (Secret); police arrive at the arcade and the square within the minute. Then it is yours: the towpath in the dark, the courtyards if you have the key, the roofs if you can climb, or straight up the lit streets fighting. Why: it is a chase with real choices, and 'nobody following' means something when there are three ways to lose them. Why not: the most streets to build, and streets want angles the yard can't cut yet." 1400
Save-Map 'vienna_option_a_old_town.png'

# ── VIENNA, option B: one long street ────────────────────────────────────────────────────────────────────
Start-Map 1500 640 'VIENNA, OPTION B: ONE LONG STREET' 'The quay, then a tram street that climbs to the safe house. A run in a straight line with side doors.'
Add-Box 40 250 240 150 "THE QUAY`nSTART. The meeting,`nthe shot, the hat." 'Start'
Add-Box 310 250 1150 150 '' 'White'
Add-Note 330 262 'TRAM STREET, 250 m: lamps down both sides, parked cars, a tram that comes through twice, shop doorways to stand in' 800
Add-Box 360 120 200 100 "ARCADE`ncuts a corner" 'White'
Add-Box 620 120 200 100 "COURTYARD`nlocked: the key" 'Key'
Add-Box 880 120 200 100 "CINEMA FOYER`ncrowd coming out" 'White'
Add-Box 1140 120 320 100 "THE SAFE HOUSE`nat the top of the street" 'Goal'
Add-Box 360 430 200 100 "CELLAR BAR`nin one door, out another" 'Dark'
Add-Box 620 430 200 100 "BUILDING SITE`nscaffold, dark" 'Dark'
Add-Box 880 430 200 100 "POLICE BOX`nvans arrive" 'White'
Add-Tag 200 265 'M'; Add-Tag 60 385 '!'; Add-Tag 240 385 'K'; Add-Tag 980 445 'P'; Add-Tag 400 340 'P'; Add-Tag 980 135 'C'; Add-Tag 700 340 'C'; Add-Tag 560 300 'L'; Add-Tag 860 300 'L'; Add-Tag 1160 300 'L'; Add-Tag 640 135 'K'
Add-Arrow 280 325 400 370 -Loud; Add-Arrow 400 370 1280 370 -Loud; Add-Arrow 1300 250 1300 222 -Loud
Add-Arrow 460 250 460 222; Add-Arrow 460 400 460 428; Add-Arrow 720 400 720 428; Add-Arrow 720 250 720 222
Add-Legend 40 430 $viennaLegend
Add-Note 330 545 "Why: 'a running fight to the safe house' said plainly; easy to pace, and a street is cheap once one block is built. Why not: little to learn on a second play, and 'arrive with nobody following' comes down to killing everyone on the one road." 1100
Save-Map 'vienna_option_b_long_street.png'

# ── VIENNA, option C: the canal ──────────────────────────────────────────────────────────────────────────
Start-Map 1500 780 'VIENNA, OPTION C: BOTH BANKS' 'The canal runs through the middle. The safe house is on the far bank, and there are three ways over.'
Add-Box 40 330 1420 110 'THE CANAL: barges, a lock, ice at the edges' 'Water'
Add-Box 40 470 400 120 "THE QUAY (near bank)`nSTART. The meeting, the shot." 'Start'
Add-Box 470 470 300 120 "WAREHOUSE ROW`ncranes, bales, night watchmen" 'Dark'
Add-Box 800 470 300 120 "FISH MARKET`nstalls, ice, late porters" 'White'
Add-Box 1130 470 330 120 "TRAM DEPOT`npolice set up here" 'White'
Add-Box 40 180 300 120 "FAR QUAY`nwhere the shot came from.`nCorvane's cartridge case" 'Key'
Add-Box 370 180 300 120 "ARCHES AND STEPS`ndark, a drunk asleep" 'Dark'
Add-Box 700 180 300 120 "EMBANKMENT STREET`nlamps, a cafe, a patrol" 'White'
Add-Box 1030 180 430 120 "THE SAFE HOUSE`nby the lock-keeper's cottage" 'Goal'
Add-Box 250 315 110 140 "IRON`nFOOTBRIDGE`nlit, watched" 'White'
Add-Box 660 315 110 140 "BARGES`nstep across`nthree decks" 'Dark'
Add-Box 1180 315 110 140 "LOCK GATES`nnarrow,`nin the open" 'White'
Add-Tag 200 485 'M'; Add-Tag 420 485 'K'; Add-Tag 60 195 '!'; Add-Tag 1240 485 'P'; Add-Tag 300 330 'P'; Add-Tag 880 485 'C'; Add-Tag 800 195 'C'; Add-Tag 270 440 'L'; Add-Tag 1200 440 'L'; Add-Tag 720 195 'L'
Add-Arrow 300 470 300 458 -Loud; Add-Arrow 300 315 300 302 -Loud; Add-Arrow 340 240 368 240 -Loud; Add-Arrow 670 240 698 240 -Loud; Add-Arrow 1000 240 1028 240 -Loud
Add-Arrow 440 530 468 530; Add-Arrow 715 470 715 458; Add-Arrow 715 315 715 302; Add-Arrow 1100 530 1128 530; Add-Arrow 1235 470 1235 458; Add-Arrow 1235 315 1235 302
Add-Legend 40 610 $viennaLegend
Add-Note 330 610 "FLOW: the shot comes from the far quay, so the way to the safe house is also the way towards whoever fired it. Each crossing is a different risk: the bridge is quick and lit, the barges are dark and slow, the lock is narrow with nowhere to go. Why: the water makes the place its own, and the sea the engine already draws does most of it. Why not: three crossings is three chokepoints, and a chase through chokepoints can turn into waiting." 1100
Save-Map 'vienna_option_c_both_banks.png'
