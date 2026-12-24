# Draws the layout options for ARCHIVE (mission 6) as PNGs, in the manner of the earlier maps.
# Output folder is the first argument.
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
    'Start' { [Drawing.Color]::FromArgb(214, 236, 214) } 'Dark' { [Drawing.Color]::FromArgb(226, 226, 232) } 'Laser' { [Drawing.Color]::FromArgb(250, 222, 226) } default { [Drawing.Color]::White } }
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
function Add-Legend([int]$x, [int]$y) {
  $items = @(@('G', 'a night guard''s round'), @('K', 'keycard'), @('T', 'terminal'), @('M', 'microphone: no running, no talking'), @('L', 'laser grid'), @('C', 'camera'), @('!', 'evidence (optional)'))
  $i = 0
  foreach ($item in $items) { Add-Tag ($x + 12) ($y + 12 + $i * 28) $item[0]; $script:g.DrawString($item[1], $small, $brush, ($x + 32), ($y + 3 + $i * 28)); $i++ }
  $p = New-Object Drawing.Pen([Drawing.Color]::FromArgb(190, 40, 30), 2.6); $script:g.DrawLine($p, $x, ($y + 12 + $i * 28), ($x + 26), ($y + 12 + $i * 28)); $p.Dispose()
  $script:g.DrawString('the way out once the file is read', $small, $brush, ($x + 32), ($y + 3 + $i * 28))
}
function Save-Map([string]$name) { $script:g.Dispose(); $script:bmp.Save((Join-Path $Out $name), [Drawing.Imaging.ImageFormat]::Png); $script:bmp.Dispose(); "wrote $name" }

# ── Option A: the house, top to bottom ───────────────────────────────────────────────────────────────────
Start-Map 1500 900 'ARCHIVE, OPTION A: THE HOUSE, TOP TO BOTTOM' 'The Registry at night: a dull records office on four floors with the real thing underneath. Recommended.'
Add-Note 40 92 'ROOF' 80;       Add-Box 130 80 300 70 "SKYLIGHT`nover the reading room" 'Dark' -Open
Add-Box 450 80 300 70 "LIFT MOTOR ROOM`nthe book lift's shaft" 'Dark'
Add-Box 770 80 300 70 "FIRE ESCAPE`ndown the back, past lit windows" 'Dark' -Open
Add-Note 40 182 'SECOND' 80;    Add-Box 130 170 300 90 "READING ROOM`ngreen lamps, long tables" 'White'
Add-Box 450 170 300 90 "CARD INDEX`nten thousand drawers:`nwhere the file really is" 'Key'
Add-Box 770 170 300 90 "THE CHIEF'S OFFICE`nlocked. Her safe, her diary" 'Key'
Add-Note 40 292 'FIRST' 80;     Add-Box 130 280 300 90 "TYPING POOL`nthirty desks, covers on" 'White'
Add-Box 450 280 300 90 "MARSH'S DESK`nlamp left on, a note for you,`nthe duty log" 'Key'
Add-Box 770 280 300 90 "HASK'S OFFICE`nhis coat still on the hook" 'White'
Add-Note 40 402 'GROUND' 80;    Add-Box 130 390 300 90 "PUBLIC COUNTER`nSTART. Brass grilles,`nforms in triplicate" 'Start'
Add-Box 450 390 300 90 "NIGHT DESK AND HALL`nthe signing-in book,`na kettle, the main stair" 'White'
Add-Box 770 390 300 90 "POST ROOM`nsacks, pneumatic tubes,`nthe book lift" 'White'
Add-Note 40 512 'BELOW' 80;     Add-Box 130 500 300 90 "BOILER AND STORES`npipes, the fuse board" 'Dark'
Add-Box 450 500 300 90 "THE LONG CORRIDOR`nthe laser grid" 'Laser'
Add-Box 770 500 300 90 "THE VAULT`nthe WARDEN file.`nAnd the folder behind it" 'Goal'
Add-Box 1100 170 110 420 "BOOK`nLIFT`n`nevery`nfloor,`ncrawl`nsize" 'Dark' -Open
Add-Box 1230 170 110 420 "BACK`nSTAIR`n`nstaff`nonly,`ncard`ndoors" 'White'
Add-Tag 480 405 'G'; Add-Tag 160 295 'G'; Add-Tag 160 185 'G'; Add-Tag 480 515 'L'; Add-Tag 720 515 'L'; Add-Tag 730 405 'M'; Add-Tag 400 185 'M'
Add-Tag 730 295 'K'; Add-Tag 1040 185 'K'; Add-Tag 1040 295 'T'; Add-Tag 730 185 'T'; Add-Tag 160 515 'T'; Add-Tag 800 515 'C'; Add-Tag 480 295 '!'; Add-Tag 1040 405 'C'
Add-Arrow 280 390 280 372; Add-Arrow 600 280 600 262; Add-Arrow 1070 435 1098 435; Add-Arrow 1100 545 1072 545; Add-Arrow 430 545 448 545; Add-Arrow 750 545 768 545
Add-Arrow 920 500 920 482 -Loud; Add-Arrow 770 435 752 435 -Loud; Add-Arrow 450 435 432 435 -Loud
Add-Note 40 620 "FLOW: you walk in at the front with your own pass, late, as staff do. Upstairs is plausible; below stairs is not. The file's shelf mark is in the card index (second floor), the vault card is in the Chief's office or Marsh's drawer (first), and the grid can be watched and walked, or put out for a few seconds from the fuse board or a terminal. Read the file in the vault, then get out past guards who are your own colleagues: nobody may be killed, and on Covert nobody may be touched." 1000
Add-Note 40 720 "Why: it is the building the whole story has been written from, and every desk in it belongs to someone the player has read notes from. Five short floors with three ways between them (main stair, back stair, book lift) suit the engine. Why not: a lot of small rooms to dress, and an office at night can be dull unless the guards have habits worth learning." 1000
Add-Legend 1100 620
Save-Map 'archive_option_a_house.png'

# ── Option B: the stacks ─────────────────────────────────────────────────────────────────────────────────
Start-Map 1500 800 'ARCHIVE, OPTION B: THE STACKS' 'One great hall of shelving on three iron tiers, with the vault in a cage at the middle.'
Add-Box 40 100 220 440 "FRONT`nOFFICES`n`nSTART.`nNight desk,`ncounter,`nstair up" 'Start'
Add-Box 290 100 900 130 "TOP TIER: open iron gallery all the way round. You can see the whole hall, and it can see you." 'Snow' -Open
Add-Box 290 250 900 130 '' 'White'
Add-Note 310 262 'MIDDLE TIER: twelve aisles of shelving, rolling ladders, a guard with a torch walking them in turn' 300
Add-Box 290 400 900 140 '' 'Dark'
Add-Note 310 412 'FLOOR: trolleys, the sorting tables, the pneumatic tube station, dark except for the desk lamps' 300
Add-Box 620 300 240 200 "THE CAGE`nmesh on four sides,`nlaser grid inside,`nthe WARDEN file" 'Goal'
Add-Box 1220 100 240 200 "BINDERY`nglue, presses,`na way up to the`ntop tier" 'White'
Add-Box 1220 320 240 220 "DUTY ROOM`nthe guards' kettle,`nthe duty log,`nthe grid's switch" 'Key'
Add-Tag 320 355 'G'; Add-Tag 1160 355 'G'; Add-Tag 320 515 'G'; Add-Tag 640 315 'L'; Add-Tag 840 315 'C'; Add-Tag 1240 335 'T'; Add-Tag 1240 515 '!'; Add-Tag 1440 115 'K'; Add-Tag 560 515 'M'; Add-Tag 940 245 'M'
Add-Arrow 260 320 288 320; Add-Arrow 1190 165 1218 165; Add-Arrow 1220 430 1192 430; Add-Arrow 560 320 618 360
Add-Arrow 620 480 290 480 -Loud; Add-Arrow 290 480 262 480 -Loud
Add-Note 40 570 "FLOW: one big room. The cage is visible from the moment you come in; the game is learning the torches and choosing a tier. Shelving breaks sight lines at floor level, the gallery sees over it. Why: a single strong picture, patrols you can read from above, quick to build because it is one kit of shelves. Why not: it is a warehouse with books in, and the story's rooms (Marsh's desk, the Chief's office) are not in it." 1000
Add-Legend 1100 570
Save-Map 'archive_option_b_stacks.png'

# ── Option C: two houses ─────────────────────────────────────────────────────────────────────────────────
Start-Map 1500 800 'ARCHIVE, OPTION C: THE FRONT AND THE BACK' 'The records office on the street, the real service across a yard behind it, and a tunnel between.'
Add-Box 40 110 520 110 "RECORDS OFFICE, UPSTAIRS`ntyping pool, Marsh's desk, the Chief's office" 'Key'
Add-Box 40 240 520 110 "RECORDS OFFICE, GROUND`nSTART. Counter, night desk, post room" 'Start'
Add-Box 40 370 520 110 "RECORDS OFFICE, CELLAR`ndead files, the tunnel door" 'Dark'
Add-Box 590 240 300 110 "THE YARD`ncobbles, two cars, a lamp,`na guard with a dog-end" 'Snow' -Open
Add-Box 590 370 300 110 "THE TUNNEL`nthe laser grid" 'Laser'
Add-Box 920 110 540 110 "THE ANNEXE, UPSTAIRS`nsignals room, terminals, the duty log" 'Key'
Add-Box 920 240 540 110 "THE ANNEXE, GROUND`nguard room, armoury (locked), stair" 'White'
Add-Box 920 370 540 110 "THE ANNEXE, VAULT`nthe WARDEN file" 'Goal'
Add-Tag 60 125 'K'; Add-Tag 540 125 'T'; Add-Tag 300 255 'G'; Add-Tag 740 255 'G'; Add-Tag 610 385 'L'; Add-Tag 870 385 'L'; Add-Tag 940 125 '!'; Add-Tag 1440 125 'T'; Add-Tag 1200 255 'G'; Add-Tag 940 385 'C'; Add-Tag 610 255 'C'; Add-Tag 1440 255 'M'
Add-Arrow 300 240 300 222; Add-Arrow 300 350 300 368; Add-Arrow 560 425 588 425; Add-Arrow 890 425 918 425; Add-Arrow 560 295 588 295; Add-Arrow 890 295 918 295; Add-Arrow 1200 350 1200 368
Add-Arrow 1200 240 1200 222 -Loud; Add-Arrow 920 165 800 240 -Loud; Add-Arrow 590 295 562 295 -Loud
Add-Note 40 510 "FLOW: the front house is yours to walk about in; the annexe is not. Cross by the yard (open, lit, watched) or the tunnel (the grid). The vault is under the annexe; the way out is back the way you did not come. Why: a clear line between 'where you belong' and 'where you do not', and the grid is a route rather than a lock. Why not: two half-buildings, neither with room for the story's detail, and the yard is a second BARRACKS gate." 1000
Add-Legend 1100 510
Save-Map 'archive_option_c_two_houses.png'

# ── The plan as settled: A in front, B underneath ────────────────────────────────────────────────────────
Start-Map 1500 1060 'ARCHIVE, AS SETTLED: THE HOUSE ABOVE, THE STACKS BELOW' 'Gavin, 24 Dec 2026: option A as the front end, option B as the back end, the stacks under the house.'
Add-Note 40 92 'ROOF' 80;       Add-Box 130 80 300 70 "SKYLIGHT`nover the reading room" 'Dark' -Open
Add-Box 450 80 300 70 "LIFT MOTOR ROOM`nthe book lift's shaft" 'Dark'
Add-Box 770 80 300 70 "FIRE ESCAPE`ndown the back, past lit windows" 'Dark' -Open
Add-Note 40 182 'SECOND' 80;    Add-Box 130 170 300 90 "READING ROOM`ngreen lamps, long tables" 'Dark'
Add-Box 450 170 300 90 "CARD INDEX`nthe file's shelf mark" 'Key'
Add-Box 770 170 300 90 "THE CHIEF'S OFFICE`nlocked. The cage card" 'Key'
Add-Note 40 292 'FIRST' 80;     Add-Box 130 280 300 90 "TYPING POOL`nthirty desks, covers on" 'White'
Add-Box 450 280 300 90 "MARSH'S DESK`nMarsh, working late.`nThe duty log" 'Key'
Add-Box 770 280 300 90 "HASK'S OFFICE`nhis coat still on the hook" 'White'
Add-Note 40 402 'GROUND' 80;    Add-Box 130 390 300 90 "PUBLIC COUNTER`nSTART and END.`nYour own pass" 'Start'
Add-Box 450 390 300 90 "NIGHT DESK AND HALL`nthe signing-in book.`nWhere you are walked back to" 'White'
Add-Box 770 390 300 90 "POST ROOM`nsacks, tubes, the book lift" 'White'
Add-Note 40 512 'BELOW' 80;     Add-Box 130 500 300 90 "BOILER AND STORES`nthe fuse board" 'Dark'
Add-Box 450 500 300 90 "DEAD FILES`nthe guarded stair down" 'Dark'
Add-Box 770 500 300 90 "DUTY ROOM`nthe guards' kettle,`nthe grid's switch" 'Key'
Add-Box 1100 170 110 640 "BOOK`nLIFT`n`nevery`nfloor,`ncrawl`nsize.`n`nOpens`nfrom`ninside`nfor the`nway`nback" 'Dark' -Open
Add-Box 1230 170 110 420 "BACK`nSTAIR`n`nstaff`nonly,`ncard`ndoors" 'White'
Add-Note 40 632 'THE' 80; Add-Note 40 648 'STACKS' 80
Add-Box 130 620 680 60 'TOP TIER: open iron gallery all the way round. It sees over the shelves, and is seen.' 'Snow' -Open
Add-Box 130 690 680 60 'MIDDLE TIER: twelve aisles, rolling ladders, a guard with a torch walking them in turn' 'White'
Add-Box 130 760 680 60 'FLOOR: trolleys, sorting tables, the tube station; dark but for desk lamps' 'Dark'
Add-Box 830 620 240 200 "THE CAGE`nmesh on four sides,`nthe laser grid inside,`nthe WARDEN file.`nAnd the folder behind it" 'Goal'
Add-Tag 480 405 'G'; Add-Tag 160 295 'G'; Add-Tag 160 185 'G'; Add-Tag 480 515 'G'; Add-Tag 160 705 'G'; Add-Tag 780 775 'G'; Add-Tag 160 635 'G'
Add-Tag 850 635 'L'; Add-Tag 1050 635 'C'; Add-Tag 730 405 'M'; Add-Tag 400 185 'M'; Add-Tag 780 705 'M'
Add-Tag 730 185 'T'; Add-Tag 1040 185 'K'; Add-Tag 1040 515 'T'; Add-Tag 160 515 'T'; Add-Tag 480 295 '!'; Add-Tag 1040 405 'C'
Add-Arrow 280 390 280 372; Add-Arrow 600 280 600 262; Add-Arrow 600 480 600 498; Add-Arrow 600 590 600 618; Add-Arrow 1070 435 1098 435; Add-Arrow 1100 790 1072 790
Add-Arrow 1100 760 1100 440 -Loud; Add-Arrow 770 435 752 435 -Loud; Add-Arrow 450 435 432 435 -Loud
Add-Note 40 850 "FLOW: in at the front with your own pass. Ground and first floor are yours as staff working late; the Chief's floor, the roof, below stairs and the stacks are not. Up for the shelf mark (card index) and the cage card (the Chief's office), then down: the guarded stair from the dead files, or the book lift's shaft. In the stacks, read the torches from a tier, put the grid out from the duty room or the fuse board or walk its pattern, read the file. Back up (the lift and back stair now open from inside) and sign out at the night desk." 1000
Add-Note 40 950 "RULES: no gun; hands, the data copier and one gadget. Nobody may be killed. On Agent the first colleague to catch you walks you back to the night desk; a second time or any alarm fails it. Secret and Covert fail at once. Marsh is at her desk and covers for you once if a guard follows you to the first floor." 1000
Add-Legend 1100 830
Save-Map 'archive_plan_settled.png'
