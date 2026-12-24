param([string]$Out = (Join-Path $PSScriptRoot 'larp-rx580.ico'))
# O ícone do Vagenis580: o V da marca (Trebuchet Bold) e 580 embaixo, no grafite da janela.
# Nos tamanhos pequenos, em que 580 não se lê, fica só o V.
Add-Type -AssemblyName PresentationCore, WindowsBase
$v = [Windows.Media.Geometry]::Parse('M51.87 56.63H47.38L30.17 10.00H39.15L49.80 41.09L61.04 10.00H69.83Z')
$n = [Windows.Media.Geometry]::Parse('M26.80 82.56 28.13 79.78Q30.19 81.39 31.67 81.39Q34.94 81.39 34.94 77.37Q34.94 75.44 34.20 74.55Q33.46 73.66 31.72 73.66Q30.15 73.66 28.66 75.21L27.33 74.34V64.92H37.56V67.79H30.57V71.19Q31.43 70.80 32.62 70.80Q35.42 70.80 36.93 72.42Q38.44 74.04 38.44 77.01Q38.44 84.26 31.68 84.26Q28.88 84.26 26.80 82.56ZM46.78 73.60Q45.75 72.90 45.08 71.74Q44.42 70.59 44.42 69.44Q44.42 67.24 45.97 65.95Q47.52 64.66 49.95 64.66Q52.55 64.66 54.02 65.95Q55.49 67.24 55.49 69.45Q55.49 70.60 54.67 71.89Q53.85 73.18 52.88 73.70Q54.11 74.27 55.16 75.76Q56.20 77.26 56.20 78.57Q56.20 81.26 54.50 82.76Q52.80 84.26 49.88 84.26Q46.94 84.26 45.34 82.79Q43.74 81.33 43.74 78.57Q43.74 77.14 44.59 75.76Q45.43 74.39 46.78 73.60ZM50.26 72.30Q50.99 71.96 51.54 71.05Q52.10 70.14 52.10 69.40Q52.10 68.54 51.51 68.03Q50.92 67.53 49.95 67.53Q47.80 67.53 47.80 69.41Q47.80 70.24 48.59 71.10Q49.38 71.96 50.26 72.30ZM49.58 74.96Q47.11 76.36 47.11 78.57Q47.11 79.78 47.88 80.59Q48.65 81.39 49.88 81.39Q51.18 81.39 52.00 80.69Q52.83 79.98 52.83 78.83Q52.83 76.85 49.58 74.96ZM60.75 73.92Q60.75 70.03 62.65 67.35Q64.55 64.66 67.73 64.66Q74.36 64.66 74.36 74.34Q74.36 78.86 72.57 81.56Q70.78 84.26 67.55 84.26Q64.07 84.26 62.41 81.77Q60.75 79.28 60.75 73.92ZM64.26 74.16Q64.26 77.96 65.00 79.75Q65.73 81.54 67.45 81.54Q69.30 81.54 70.08 79.92Q70.86 78.31 70.86 74.17Q70.86 70.32 70.11 68.85Q69.37 67.39 67.67 67.39Q64.26 67.39 64.26 74.16Z')
$cor = { param($hex) New-Object Windows.Media.SolidColorBrush ([Windows.Media.ColorConverter]::ConvertFromString($hex)) }
$pngs = @(); $sizes = 16, 24, 32, 48, 64, 256
foreach ($s in $sizes) {
    $d = New-Object Windows.Media.DrawingVisual; $c = $d.RenderOpen()
    $c.PushTransform((New-Object Windows.Media.ScaleTransform ($s / 100), ($s / 100)))
    $c.DrawRoundedRectangle((& $cor '#26262B'), $null, (New-Object Windows.Rect 0, 0, 100, 100), 22, 22)
    if ($s -ge 32) { $c.DrawGeometry((& $cor '#FFFFFF'), $null, $v); $c.DrawGeometry((& $cor '#FFC933'), $null, $n) }
    else {
        $b = $v.Bounds; $k = 66 / $b.Height
        $c.PushTransform((New-Object Windows.Media.MatrixTransform $k, 0, 0, $k, (50 - ($b.X + $b.Width / 2) * $k), (50 - ($b.Y + $b.Height / 2) * $k)))
        $c.DrawGeometry((& $cor '#FFC933'), $null, $v)
    }
    $c.Close()
    $r = New-Object Windows.Media.Imaging.RenderTargetBitmap $s, $s, 96, 96, ([Windows.Media.PixelFormats]::Pbgra32); $r.Render($d)
    $e = New-Object Windows.Media.Imaging.PngBitmapEncoder; $e.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($r))
    $m = New-Object IO.MemoryStream; $e.Save($m); $pngs += , $m.ToArray()
}
$f = [IO.File]::Create($Out); $w = New-Object IO.BinaryWriter $f
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$sizes.Count); $at = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $w.Write([byte]($sizes[$i] % 256)); $w.Write([byte]($sizes[$i] % 256)); $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]32)
    $w.Write([uint32]$pngs[$i].Length); $w.Write([uint32]$at); $at += $pngs[$i].Length
}
foreach ($p in $pngs) { $w.Write([byte[]]$p) }
$w.Close()
