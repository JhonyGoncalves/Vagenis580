param([string]$Out)
# The LM mark of lmscenova.studio (its --mask-lm polygons, viewBox 80 20 360 440), as an icon:
# isometric faces in three tones of the site's palette on its dark paper.
Add-Type -AssemblyName System.Drawing
$C = { param($hex) [System.Drawing.ColorTranslator]::FromHtml($hex) }
$top = & $C '#C4F7EC'; $left = & $C '#3CE0BD'; $right = & $C '#1E9E83'; $paper = & $C '#0B101C'; $rule = & $C '#24324D'
$polys = @(
    @($top,   '422.19,345.41 188.01,210.21 93.58,264.72 327.76,399.93'),
    @($right, '422.19,389.02 422.19,345.41 327.76,399.93 327.76,443.54'),
    @($left,  '93.58,308.34 327.76,443.54 327.76,399.93 93.58,264.72'),
    @($right, '176.68,260.36 176.68,51.02 131.35,77.18 131.35,286.53'),
    @($top,   '176.68,51.02 138.91,29.21 93.58,55.38 131.35,77.18'),
    @($left,  '93.58,264.72 131.35,286.53 131.35,77.18 93.58,55.38'),
    @($right, '284.32,272.36 284.32,176.41 220.11,213.48 220.11,309.43'),
    @($top,   '335.32,245.10 359.87,220.02 295.66,257.09 271.11,282.17'),
    @($top,   '286.21,94.63 242.78,69.55 178.57,106.62 222.00,131.70'),
    @($top,   '322.10,182.95 286.21,94.63 222.00,131.70 257.89,220.02'),
    @($right, '401.41,339.96 401.41,161.14 337.20,198.21 337.20,377.03'),
    @($top,   '401.41,161.14 357.98,136.06 293.77,173.13 337.20,198.21'),
    @($left,  '178.57,285.44 220.11,309.43 220.11,213.48 244.67,266.90 271.11,282.17 295.66,257.09 295.66,353.04 337.20,377.03 337.20,198.21 293.77,173.13 257.89,220.02 222.00,131.70 178.57,106.62')
)
$sizes = 16, 24, 32, 48, 64, 256
$pngs = @()
foreach ($s in $sizes) {
    $bmp = New-Object System.Drawing.Bitmap $s, $s
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.Clear([System.Drawing.Color]::Transparent)
    $r = [single]($s * 0.22); $w = [single]($s - 1)
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $path.AddArc(0, 0, $r * 2, $r * 2, 180, 90)
    $path.AddArc($w - $r * 2, 0, $r * 2, $r * 2, 270, 90)
    $path.AddArc($w - $r * 2, $w - $r * 2, $r * 2, $r * 2, 0, 90)
    $path.AddArc(0, $w - $r * 2, $r * 2, $r * 2, 90, 90)
    $path.CloseFigure()
    $g.FillPath((New-Object System.Drawing.SolidBrush $paper), $path)
    if ($s -ge 48) { $g.DrawPath((New-Object System.Drawing.Pen $rule, ([single]($s / 64))), $path) }
    # The mark's box (360 x 440) in 80% of the icon's height (a little more at small sizes).
    $fill = if ($s -le 24) { 0.9 } else { 0.8 }
    $k = $s * $fill / 440.0
    $ox = ($s - 360 * $k) / 2 - 80 * $k
    $oy = ($s - 440 * $k) / 2 - 20 * $k
    foreach ($poly in $polys) {
        $pts = $poly[1].Split(' ') | ForEach-Object {
            $xy = $_.Split(','); New-Object System.Drawing.PointF ([single]([double]$xy[0] * $k + $ox)), ([single]([double]$xy[1] * $k + $oy))
        }
        $brush = New-Object System.Drawing.SolidBrush $poly[0]
        $pen = New-Object System.Drawing.Pen $poly[0], ([single][Math]::Max(0.6, 3 * $k))
        $pen.LineJoin = 'Round'
        $g.FillPolygon($brush, [System.Drawing.PointF[]]$pts)
        $g.DrawPolygon($pen, [System.Drawing.PointF[]]$pts)
    }
    $g.Dispose()
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $pngs += , $ms.ToArray()
    $bmp.Dispose()
}
$fs = [System.IO.File]::Create($Out)
$bw = New-Object System.IO.BinaryWriter $fs
$bw.Write([uint16]0); $bw.Write([uint16]1); $bw.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $s = $sizes[$i]; $b = if ($s -ge 256) { 0 } else { $s }
    $bw.Write([byte]$b); $bw.Write([byte]$b); $bw.Write([byte]0); $bw.Write([byte]0)
    $bw.Write([uint16]1); $bw.Write([uint16]32)
    $bw.Write([uint32]$pngs[$i].Length); $bw.Write([uint32]$offset)
    $offset += $pngs[$i].Length
}
foreach ($p in $pngs) { $bw.Write($p) }
$bw.Close()
[System.IO.File]::WriteAllBytes(($Out -replace '\.ico$', '-256.png'), $pngs[-1])
[System.IO.File]::WriteAllBytes(($Out -replace '\.ico$', '-32.png'), $pngs[2])
