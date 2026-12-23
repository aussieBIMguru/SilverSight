# Draws the three Barracks layout options as PNGs: boxes, arrows and lettered tags, in the manner of
# Gavin's own rig map. Output folder is the first argument.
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
    'Start' { [Drawing.Color]::FromArgb(214, 236, 214) } 'Dark' { [Drawing.Color]::FromArgb(226, 226, 232) } default { [Drawing.Color]::White } }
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
  $script:g.DrawString($text, $small, $brush, (New-Object Drawing.RectangleF($x, $y, $w, 200)))
}
function Add-Legend([int]$x, [int]$y) {
  $items = @(@('A', 'alarm box'), @('S', 'spotlight'), @('D', 'dead drop'), @('C', 'camera'), @('K', 'key or keys'), @('U', 'the uniform'), @('!', 'evidence (optional)'))
  $i = 0
  foreach ($item in $items) { Add-Tag ($x + 12) ($y + 12 + $i * 28) $item[0]; $script:g.DrawString($item[1], $small, $brush, ($x + 32), ($y + 3 + $i * 28)); $i++ }
  $p = New-Object Drawing.Pen([Drawing.Color]::FromArgb(190, 40, 30), 2.6); $script:g.DrawLine($p, $x, ($y + 12 + $i * 28), ($x + 26), ($y + 12 + $i * 28)); $p.Dispose()
  $script:g.DrawString('the way out, loud', $small, $brush, ($x + 32), ($y + 3 + $i * 28))
}
function Save-Map([string]$name) { $script:g.Dispose(); $script:bmp.Save((Join-Path $Out $name), [Drawing.Imaging.ImageFormat]::Png); $script:bmp.Dispose(); "wrote $name" }

# ── Option A: the compound ───────────────────────────────────────────────────────────────────────────────
Start-Map 1400 860 'BARRACKS, OPTION A: THE COMPOUND' 'A fenced camp round a parade ground. Night, snow. North is up. Recommended.'
Add-Box 150 110 1010 640 '' 'Snow' -Open
Add-Note 160 116 'perimeter fence (wire). Snow banks hide a crawl along it.' 380
Add-Box 440 330 400 220 "PARADE GROUND`nopen, lit, crossed by two spotlights.`nThe hub: everything faces it." 'White'
Add-Box 190 170 240 130 "BARRACKS HUT A`nbunks, sleeping men" 'Dark'
Add-Box 190 320 240 110 "WASH HOUSE AND LAUNDRY`nthe uniform; a locker key" 'Key'
Add-Box 190 450 240 130 "MOTOR POOL`ntwo lorries, fuel drums.`nA place to hide, or to blow." 'White'
Add-Box 470 150 330 130 "MESS HALL AND KITCHEN`ncook, off-duty men.`nDisguise is tested here." 'White'
Add-Box 850 150 270 130 "RADIO HUT`nclerk, one terminal:`nthe radio codes (Secret)" 'Key'
Add-Box 880 310 250 250 "HEADQUARTERS`nground: duty room, stairs`nupper: commandant's office,`nTHE SAFE AND THE DOSSIER" 'Goal'
Add-Box 880 590 250 120 "GENERATOR SHED`ncuts the spotlights (Secret)" 'Key'
Add-Box 520 620 240 100 "GATEHOUSE AND GATE`ntwo sentries, barrier" 'White'
Add-Box 60 640 200 130 "START`ntree line, snow.`nA culvert under the wire." 'Start'
Add-Box 1190 330 170 120 "WATCHTOWER`nsniper post over`nthe whole yard" 'Dark'
Add-Tag 258 700 'D'; Add-Tag 208 338 'U'; Add-Tag 412 338 'K'; Add-Tag 640 345 'S'; Add-Tag 640 535 'S'; Add-Tag 1275 345 'S'
Add-Tag 1100 325 'A'; Add-Tag 640 635 'A'; Add-Tag 480 165 'A'; Add-Tag 900 420 'C'; Add-Tag 1095 540 '!'; Add-Tag 1105 165 'K'
Add-Arrow 255 660 300 585; Add-Arrow 310 450 310 432; Add-Arrow 430 375 470 400; Add-Arrow 640 330 640 282; Add-Arrow 800 215 848 215
Add-Arrow 840 440 878 440; Add-Arrow 1000 588 1000 562; Add-Arrow 430 240 468 230
Add-Arrow 880 520 780 560 -Loud; Add-Arrow 700 552 650 618 -Loud; Add-Arrow 640 722 640 800 -Loud
Add-Note 560 800 'OUT: through the gate on foot, or back to the culvert, with the camp awake.' 520
Add-Legend 1190 500
Add-Note 1190 110 "Why this one: the yard is a real choice every time you cross it (round the huts in the dark, or straight across in uniform). Every building is one job. Three ways in to the HQ: the door in uniform, a rear window from the motor pool roof, the generator's dark." 190
Save-Map 'barracks_option_a_compound.png'

# ── Option B: the pass ───────────────────────────────────────────────────────────────────────────────────
Start-Map 1400 760 'BARRACKS, OPTION B: THE PASS' 'A mountain road in three steps. Linear: easy to pace, fewer choices.'
Add-Box 60 560 210 130 "START`nthe road below,`na stone bridge" 'Start'
Add-Box 320 540 250 150 "CHECKPOINT`nbarrier, hut, two sentries`nin greatcoats, one spotlight" 'White'
Add-Box 620 400 330 150 "THE LOWER TERRACE`nbarracks huts, wash house`n(the uniform), mess" 'Key'
Add-Box 620 580 330 110 "MOTOR YARD`nlorries, fuel, generator" 'White'
Add-Box 1000 230 330 170 "THE UPPER TERRACE`nradio room (terminal),`nduty room, stairs" 'Key'
Add-Box 1000 90 330 120 "THE LODGE`ncommandant's office:`nTHE SAFE AND THE DOSSIER" 'Goal'
Add-Box 620 230 330 130 "ROCK STEPS AND CABLE HOIST`nthe quiet way up, in the dark,`nunder a sweeping light" 'Dark'
Add-Tag 165 575 'D'; Add-Tag 445 555 'A'; Add-Tag 545 555 'S'; Add-Tag 690 415 'U'; Add-Tag 930 415 'A'; Add-Tag 785 245 'S'
Add-Tag 1020 245 'C'; Add-Tag 1310 245 'A'; Add-Tag 1310 105 '!'; Add-Tag 930 595 'K'
Add-Arrow 270 625 318 620; Add-Arrow 570 600 618 510; Add-Arrow 785 400 785 362; Add-Arrow 950 300 998 300; Add-Arrow 950 470 1040 402; Add-Arrow 1165 230 1165 212
Add-Arrow 1100 400 960 520 -Loud; Add-Arrow 700 552 580 640 -Loud; Add-Arrow 320 660 200 700 -Loud
Add-Note 60 700 'OUT: back down the road you came up, every man awake behind you. Or the hoist, cut loose.' 560
Add-Legend 60 110
Add-Note 300 110 "Why you might want it: it is one line, so the first mission can teach one thing at a time, and the fight out is a run downhill with the camp above you. Why not: disguise wants places to wander and be seen, and a road gives few." 290
Save-Map 'barracks_option_b_pass.png'

# ── Option C: the block ──────────────────────────────────────────────────────────────────────────────────
Start-Map 1400 820 'BARRACKS, OPTION C: THE BLOCK' 'One big U-shaped building round a yard, on two floors. Mostly indoors.'
Add-Note 60 86 'GROUND FLOOR' 200
Add-Box 60 110 250 120 "BOILER ROOM`nSTART: down the coal chute" 'Start'
Add-Box 60 250 250 120 "LAUNDRY AND STORES`nthe uniform" 'Key'
Add-Box 60 390 250 120 "KITCHEN AND MESS`ncook, men eating" 'White'
Add-Box 340 110 300 120 "GUARD ROOM`nkeys, the arms rack" 'Key'
Add-Box 340 250 300 260 "THE YARD`nflagpole, two spotlights,`na lorry. Open to the sky." 'Snow' -Open
Add-Box 340 530 300 100 "GATE ARCH`nsentries, barrier" 'White'
Add-Box 60 530 250 100 "STAIR A`nup to the upper floor" 'Dark'
Add-Note 740 86 'UPPER FLOOR' 200
Add-Box 740 110 250 120 "DORMITORY`nsleeping men: walk, don't run" 'Dark'
Add-Box 740 250 250 120 "RADIO ROOM`nclerk, terminal (Secret)" 'Key'
Add-Box 740 390 250 120 "ADMIN CORRIDOR`ncamera, duty officer" 'White'
Add-Box 1020 250 320 260 "COMMANDANT'S OFFICE`nTHE SAFE AND THE DOSSIER`nA balcony over the yard." 'Goal'
Add-Box 1020 110 320 120 "ATTIC AND ROOF`nfuse board for the lights (Secret);`nthe quiet way to the balcony" 'Key'
Add-Box 740 530 250 100 "STAIR A`nfrom the ground floor" 'Dark'
Add-Tag 80 125 'D'; Add-Tag 290 265 'U'; Add-Tag 620 125 'K'; Add-Tag 360 125 'A'; Add-Tag 490 270 'S'; Add-Tag 490 490 'S'
Add-Tag 360 545 'A'; Add-Tag 760 405 'C'; Add-Tag 970 405 'A'; Add-Tag 1320 265 '!'; Add-Tag 1040 125 'K'
Add-Arrow 185 230 185 248; Add-Arrow 185 370 185 388; Add-Arrow 185 510 185 528; Add-Arrow 865 530 865 512
Add-Arrow 865 390 865 372; Add-Arrow 990 450 1018 420; Add-Arrow 990 170 1018 170; Add-Arrow 1180 230 1180 248
Add-Arrow 1020 480 660 470 -Loud; Add-Arrow 490 512 490 528 -Loud; Add-Arrow 490 632 490 720 -Loud
Add-Note 330 730 'OUT: over the balcony into the yard and through the arch, or down the stair with the block awake.' 560
Add-Legend 1130 560
Add-Note 60 660 "Why you might want it: cheapest to build (corridors and rooms the engine already does well), and a uniform matters most indoors. Why not: it is the rig again with snow outside, and there is little night and weather in it." 250
Save-Map 'barracks_option_c_block.png'
