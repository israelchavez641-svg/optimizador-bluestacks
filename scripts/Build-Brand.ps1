$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$root = Split-Path -Parent $PSScriptRoot
$assets = Join-Path $root 'Assets'
[IO.Directory]::CreateDirectory($assets) | Out-Null
function New-BrandImage([int] $Size) {
    $bitmap = [Drawing.Bitmap]::new($Size, $Size)
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    $graphics.SmoothingMode = [Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $graphics.ScaleTransform($Size / 256.0, $Size / 256.0)
    $path = [Drawing.Drawing2D.GraphicsPath]::new()
    $path.AddArc(8, 8, 56, 56, 180, 90)
    $path.AddArc(192, 8, 56, 56, 270, 90)
    $path.AddArc(192, 192, 56, 56, 0, 90)
    $path.AddArc(8, 192, 56, 56, 90, 90)
    $path.CloseFigure()
    $brush = [Drawing.Drawing2D.LinearGradientBrush]::new(
        [Drawing.Rectangle]::new(8, 8, 240, 240),
        [Drawing.Color]::FromArgb(28, 44, 69),
        [Drawing.Color]::FromArgb(13, 23, 40), 45)
    $graphics.FillPath($brush, $path)
    $ring = [Drawing.Pen]::new([Drawing.Color]::FromArgb(52, 211, 195), 13)
    $ring.StartCap = $ring.EndCap = [Drawing.Drawing2D.LineCap]::Round
    $graphics.DrawArc($ring, 48, 55, 160, 160, 145, 250)
    $needle = [Drawing.Pen]::new([Drawing.Color]::FromArgb(238, 246, 255), 13)
    $needle.StartCap = $needle.EndCap = [Drawing.Drawing2D.LineCap]::Round
    $graphics.DrawLine($needle, 128, 137, 170, 91)
    $dot = [Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(52, 211, 195))
    $graphics.FillEllipse($dot, 116, 125, 24, 24)
    $memory = [IO.MemoryStream]::new()
    $bitmap.Save($memory, [Drawing.Imaging.ImageFormat]::Png)
    $bytes = $memory.ToArray()
    $memory.Dispose(); $dot.Dispose(); $needle.Dispose(); $ring.Dispose()
    $brush.Dispose(); $path.Dispose(); $graphics.Dispose(); $bitmap.Dispose()
    return ,$bytes
}
$sizes = @(16, 32, 48, 256)
$images = @{}
foreach ($size in $sizes) { $images[$size] = New-BrandImage $size }
[IO.File]::WriteAllBytes((Join-Path $assets 'brand.png'), $images[256])
$stream = [IO.File]::Create((Join-Path $assets 'brand.ico'))
$writer = [IO.BinaryWriter]::new($stream)
try {
    $writer.Write([uint16]0); $writer.Write([uint16]1); $writer.Write([uint16]$sizes.Count)
    $offset = 6 + 16 * $sizes.Count
    foreach ($size in $sizes) {
        $dimension = if ($size -eq 256) { 0 } else { $size }
        $writer.Write([byte]$dimension); $writer.Write([byte]$dimension)
        $writer.Write([byte]0); $writer.Write([byte]0)
        $writer.Write([uint16]1); $writer.Write([uint16]32)
        $writer.Write([uint32]$images[$size].Length); $writer.Write([uint32]$offset)
        $offset += $images[$size].Length
    }
    foreach ($size in $sizes) { $writer.Write([byte[]]$images[$size]) }
} finally { $writer.Dispose(); $stream.Dispose() }
