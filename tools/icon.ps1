# Draws src\app.ico: the two bars and the pace marker. Every size is drawn separately, to stay sharp.
#   powershell -ExecutionPolicy Bypass -File tools\icon.ps1
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

function Get-RoundRect([single]$x, [single]$y, [single]$w, [single]$h, [single]$r) {
    $p = New-Object Drawing.Drawing2D.GraphicsPath
    $d = [Math]::Max(0.1, 2 * $r)
    $p.AddArc($x, $y, $d, $d, 180, 90); $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90); $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $p.CloseFigure(); $p
}

function Get-IconImage([int]$s) {
    $b = New-Object Drawing.Bitmap $s, $s
    $g = [Drawing.Graphics]::FromImage($b); $g.SmoothingMode = 'AntiAlias'; $g.PixelOffsetMode = 'Half'
    $u = $s / 16.0
    $rect = New-Object Drawing.RectangleF 0, 0, $s, $s
    $bg = New-Object Drawing.Drawing2D.LinearGradientBrush $rect, ([Drawing.Color]::FromArgb(72, 72, 78)), ([Drawing.Color]::FromArgb(28, 28, 30)), 90
    $g.FillPath($bg, (Get-RoundRect 0 0 $s $s (3.6 * $u)))

    $h = [Math]::Max(2, [Math]::Round(2.6 * $u)); $left = [Math]::Round(2 * $u); $width = $s - 2 * $left
    $rows = @(
        @{ Y = [Math]::Round(4 * $u); Fill = 0.45; Color = @(219, 52, 242) },
        @{ Y = [Math]::Round(9.4 * $u); Fill = 0.8; Color = @(0, 145, 255) })
    foreach ($row in $rows) {
        $track = New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(56, 255, 255, 255))
        $g.FillPath($track, (Get-RoundRect $left $row.Y $width $h ($h / 2)))
        $c = $row.Color; $w = [Math]::Round($width * $row.Fill)
        $fill = New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb($c[0], $c[1], $c[2]))
        $g.FillPath($fill, (Get-RoundRect $left $row.Y $w $h ($h / 2)))
    }
    $mw = [Math]::Max(1, [Math]::Round(1.1 * $u)); $over = [Math]::Max(1, [Math]::Round(0.9 * $u))
    $mx = $left + [Math]::Round($width * 0.62)
    $g.FillPath([Drawing.Brushes]::White, (Get-RoundRect $mx ($rows[0].Y - $over) $mw ($h + 2 * $over) ($mw / 3)))

    $g.Dispose()
    # Only 256 is a PNG; small sizes stay classic BMP, the only format every program can read.
    $bytes = if ($s -ge 256) { $m = New-Object IO.MemoryStream; $b.Save($m, [Drawing.Imaging.ImageFormat]::Png); $m.ToArray() } else { Get-IconBmp $b }
    $b.Dispose()
    , $bytes
}

function Get-IconBmp([Drawing.Bitmap]$b) {
    $s = $b.Width; $m = New-Object IO.MemoryStream; $w = New-Object IO.BinaryWriter $m
    $w.Write([int]40); $w.Write([int]$s); $w.Write([int](2 * $s)); $w.Write([int16]1); $w.Write([int16]32)
    foreach ($zero in 1..6) { $w.Write([int]0) }
    for ($y = $s - 1; $y -ge 0; $y--) { for ($x = 0; $x -lt $s; $x++) { $w.Write([int]$b.GetPixel($x, $y).ToArgb()) } }
    $w.Write((New-Object byte[] ([int][Math]::Ceiling($s / 32.0) * 4 * $s))) # legacy mask, left empty: transparency comes from alpha
    , $m.ToArray()
}

$sizes = 16, 20, 24, 32, 40, 48, 64, 256
$images = foreach ($s in $sizes) { , (Get-IconImage $s) }
$out = New-Object IO.MemoryStream; $w = New-Object IO.BinaryWriter $out
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $dim = [byte]($sizes[$i] % 256) # 256 is written as 0
    $w.Write($dim); $w.Write($dim); $w.Write([byte]0); $w.Write([byte]0); $w.Write([uint16]1); $w.Write([uint16]32)
    $w.Write([uint32]$images[$i].Length); $w.Write([uint32]$offset); $offset += $images[$i].Length
}
foreach ($image in $images) { $w.Write([byte[]]$image) }
[IO.File]::WriteAllBytes((Join-Path $PSScriptRoot '..\src\app.ico'), $out.ToArray())
'Done: src\app.ico'
