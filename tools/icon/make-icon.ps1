# Draws the SilverSight icon: a figure in a hat and long coat, caught in a silver surveillance lens at night.
# Writes the multi-size .ico (16 to 256; the exe's, the window's and the installer's) and the installer's artwork.
#
#   powershell -ExecutionPolicy Bypass -File tools\icon\make-icon.ps1 [-Preview file.png]
param([string] $Preview = '')

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$iconFile = Join-Path $root 'src\SilverSight\Assets\SilverSight.ico'
$installer = Join-Path $root 'installer'

function New-Colour([string] $hex, [int] $alpha = 255) {
    $v = [Convert]::ToInt32($hex.TrimStart('#'), 16)
    [System.Drawing.Color]::FromArgb($alpha, ($v -shr 16) -band 255, ($v -shr 8) -band 255, $v -band 255)
}

function Add-Shape($g, [string] $hex, [double[]] $xy) {
    # A filled polygon, from x, y pairs.
    $points = New-Object 'System.Drawing.PointF[]' ($xy.Count / 2)
    for ($i = 0; $i -lt $points.Count; $i++) { $points[$i] = New-Object System.Drawing.PointF ([float]$xy[2 * $i]), ([float]$xy[2 * $i + 1]) }
    $brush = New-Object System.Drawing.SolidBrush (New-Colour $hex)
    $g.FillPolygon($brush, $points)
    $brush.Dispose()
}

function Add-Lens($g) {
    # The lens and the figure in it, on a 256 by 256 drawing centred on 128, 128.
    $disc = New-Object System.Drawing.Drawing2D.GraphicsPath
    $disc.AddEllipse(34, 34, 188, 188)
    $light = New-Object System.Drawing.Drawing2D.PathGradientBrush $disc
    $light.CenterPoint = New-Object System.Drawing.PointF 128, 100
    $light.CenterColor = New-Colour '#A9BFD6'
    $light.SurroundColors = @((New-Colour '#2A3B55'))
    $g.FillPath($light, $disc)

    # Snow on the ground, then the figure: hat, head, collar, coat and legs, in mid stride.
    $g.SetClip($disc)
    Add-Shape $g '#DCE6F0' @(20, 190, 236, 190, 236, 236, 20, 236)
    $ink = '#0A0E18'
    Add-Shape $g $ink @(98, 80, 158, 80, 158, 87, 98, 87)
    Add-Shape $g $ink @(110, 62, 146, 62, 150, 81, 106, 81)
    Add-Shape $g $ink @(114, 86, 143, 86, 141, 106, 117, 106)
    Add-Shape $g $ink @(106, 103, 150, 103, 160, 122, 164, 178, 94, 178, 97, 122)
    Add-Shape $g $ink @(100, 176, 124, 176, 112, 208, 90, 208)
    Add-Shape $g $ink @(134, 176, 158, 176, 170, 208, 148, 208)
    $g.ResetClip()

    # The ring, and the four marks of the sight.
    $rim = New-Object System.Drawing.Pen (New-Colour '#5E6B7E'), 20
    $g.DrawEllipse($rim, 34, 34, 188, 188)
    $silver = New-Object System.Drawing.Pen (New-Colour '#DDE4EE'), 11
    $g.DrawEllipse($silver, 34, 34, 188, 188)
    $mark = New-Object System.Drawing.Pen (New-Colour '#DDE4EE'), 9
    $g.DrawLine($mark, 128, 12, 128, 50); $g.DrawLine($mark, 128, 206, 128, 244)
    $g.DrawLine($mark, 12, 128, 60, 128); $g.DrawLine($mark, 196, 128, 244, 128)
    foreach ($thing in $disc, $light, $rim, $silver, $mark) { $thing.Dispose() }
}

function New-Icon([int] $size) {
    # Drawn at the size it is for, so the small ones stay as sharp as they can be.
    $picture = New-Object System.Drawing.Bitmap $size, $size
    $g = [System.Drawing.Graphics]::FromImage($picture)
    $g.SmoothingMode = 'AntiAlias'
    $g.PixelOffsetMode = 'HighQuality'
    $g.ScaleTransform($size / 256.0, $size / 256.0)
    $tile = New-Object System.Drawing.Drawing2D.GraphicsPath
    $tile.AddArc(2, 2, 48, 48, 180, 90); $tile.AddArc(206, 2, 48, 48, 270, 90)
    $tile.AddArc(206, 206, 48, 48, 0, 90); $tile.AddArc(2, 206, 48, 48, 90, 90); $tile.CloseFigure()
    $night = New-Object System.Drawing.SolidBrush (New-Colour '#0C111C')
    $g.FillPath($night, $tile)
    Add-Lens $g
    $night.Dispose(); $tile.Dispose(); $g.Dispose()
    $picture
}

function Save-Art([string] $name, [int] $width, [int] $height, [double] $lens, [bool] $cracks) {
    # A picture for the installer: the lens on a night ground, with the title's cracks running from it.
    $picture = New-Object System.Drawing.Bitmap $width, $height, ([System.Drawing.Imaging.PixelFormat]::Format24bppRgb)
    $g = [System.Drawing.Graphics]::FromImage($picture)
    $g.SmoothingMode = 'AntiAlias'
    $g.Clear((New-Colour '#0C111C'))
    $x = $width / 2.0; $y = if ($cracks) { $height * 0.36 } else { $height / 2.0 }
    if ($cracks) {
        $line = New-Object System.Drawing.Pen (New-Colour '#5E6B7E'), ([float]($width / 160.0))
        foreach ($degrees in 12, 58, 101, 140, 197, 236, 283, 331) {
            $a = $degrees * [math]::PI / 180; $far = $height
            $bendX = $x + [math]::Cos($a) * $width * 0.6; $bendY = $y + [math]::Sin($a) * $width * 0.6
            $g.DrawLine($line, [float]$x, [float]$y, [float]$bendX, [float]$bendY)
            $g.DrawLine($line, [float]$bendX, [float]$bendY, [float]($bendX + [math]::Cos($a + 0.14) * $far), [float]($bendY + [math]::Sin($a + 0.14) * $far))
        }
        $line.Dispose()
    }
    $g.TranslateTransform([float]($x - 128 * $lens), [float]($y - 128 * $lens))
    $g.ScaleTransform([float]$lens, [float]$lens)
    Add-Lens $g
    $g.Dispose()
    $picture.Save((Join-Path $installer $name), [System.Drawing.Imaging.ImageFormat]::Bmp)
    $picture.Dispose()
}

New-Item -ItemType Directory -Force (Split-Path -Parent $iconFile), $installer | Out-Null

# The .ico: a header, an entry for each size, then the pictures themselves as PNG.
$sizes = 16, 24, 32, 48, 64, 128, 256
$pictures = foreach ($size in $sizes) {
    $picture = New-Icon $size
    $bytes = New-Object System.IO.MemoryStream
    $picture.Save($bytes, [System.Drawing.Imaging.ImageFormat]::Png)
    $picture.Dispose()
    , $bytes.ToArray()
}
$out = New-Object System.IO.MemoryStream
$w = New-Object System.IO.BinaryWriter $out
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $side = if ($sizes[$i] -ge 256) { 0 } else { $sizes[$i] }
    $w.Write([byte]$side); $w.Write([byte]$side); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$pictures[$i].Length); $w.Write([uint32]$offset)
    $offset += $pictures[$i].Length
}
foreach ($picture in $pictures) { $w.Write([byte[]]$picture) }
[System.IO.File]::WriteAllBytes($iconFile, $out.ToArray())

# Inno Setup picks the size that suits the screen's scaling.
Save-Art 'WizardImage.bmp' 164 314 0.56 $true
Save-Art 'WizardImage@2x.bmp' 328 628 1.12 $true
Save-Art 'WizardSmallImage.bmp' 55 55 0.21 $false
Save-Art 'WizardSmallImage@2x.bmp' 110 110 0.42 $false

if ($Preview) {
    $sheet = New-Object System.Drawing.Bitmap 1000, 640
    $g = [System.Drawing.Graphics]::FromImage($sheet)
    $g.Clear((New-Colour '#C8C8C8'))
    $x = 10
    foreach ($size in 256, 128, 64, 48, 32, 24, 16) { $picture = New-Icon $size; $g.DrawImage($picture, $x, 10, $size, $size); $x += $size + 10; $picture.Dispose() }
    $art = [System.Drawing.Image]::FromFile((Join-Path $installer 'WizardImage.bmp')); $g.DrawImage($art, 10, 290, 164, 314); $art.Dispose()
    $art = [System.Drawing.Image]::FromFile((Join-Path $installer 'WizardSmallImage@2x.bmp')); $g.DrawImage($art, 200, 290, 110, 110); $art.Dispose()
    $g.Dispose(); $sheet.Save($Preview); $sheet.Dispose()
}
Write-Host "wrote $iconFile and the installer's artwork"
