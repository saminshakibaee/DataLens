[CmdletBinding()]
param([Parameter(Mandatory)][string]$Path)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$bitmap = New-Object System.Drawing.Bitmap 128,128
$graphics = [Drawing.Graphics]::FromImage($bitmap)
$background = New-Object Drawing.SolidBrush ([Drawing.ColorTranslator]::FromHtml('#102536'))
$pen = New-Object Drawing.Pen ([Drawing.ColorTranslator]::FromHtml('#53e5c4')),8
$png = New-Object IO.MemoryStream
try {
    $graphics.SmoothingMode = [Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $graphics.FillEllipse($background, 1, 1, 126, 126)
    $pen.StartCap = $pen.EndCap = [Drawing.Drawing2D.LineCap]::Round
    $graphics.DrawEllipse($pen, 25, 24, 64, 64)
    $graphics.DrawLine($pen, 81, 80, 100, 99)
    $graphics.DrawLine($pen, 43, 60, 43, 55)
    $graphics.DrawLine($pen, 57, 67, 57, 41)
    $graphics.DrawLine($pen, 71, 61, 71, 49)
    $bitmap.Save($png, [Drawing.Imaging.ImageFormat]::Png)

    # One 128 x 128 PNG image follows the 22-byte ICO directory.
    $writer = New-Object IO.BinaryWriter ([IO.File]::Create($Path))
    try {
        $writer.Write([byte[]](0,0,1,0,1,0,128,128,0,0,1,0,32,0))
        $writer.Write([int]$png.Length)
        $writer.Write([int]22)
        $writer.Write($png.ToArray())
    } finally {
        $writer.Dispose()
    }
} finally {
    $png.Dispose()
    $pen.Dispose()
    $background.Dispose()
    $graphics.Dispose()
    $bitmap.Dispose()
}
