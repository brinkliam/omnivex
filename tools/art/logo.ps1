# Draws the letters of the logo with the game's own title font (Bangers, OFL) as raw pictures for storeart.py.
# powershell -NoProfile -ExecutionPolicy Bypass -File logo.ps1
param([int]$Size = 420)
Add-Type -AssemblyName System.Drawing
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$out = Join-Path $here '.cache\letters'; New-Item -ItemType Directory -Force $out | Out-Null
$fonts = New-Object System.Drawing.Text.PrivateFontCollection
$fonts.AddFontFile((Join-Path $here '..\..\Assets\Omnivex\Resources\UI\Fonts\Bangers.ttf'))
$family = $fonts.Families[0]
function Save-Glyphs([string]$text, [string]$name, [string]$top, [string]$bottom, [double]$em, [double]$edge) {
  $path = New-Object System.Drawing.Drawing2D.GraphicsPath
  $path.AddString($text, $family, 0, [single]$em, (New-Object System.Drawing.PointF 0, 0), [System.Drawing.StringFormat]::GenericTypographic)
  $b = $path.GetBounds(); $pad = [int]($edge + 6); $w = [int]($b.Width + 2 * $pad); $h = [int]($b.Height + 2 * $pad)
  $m = New-Object System.Drawing.Drawing2D.Matrix; $m.Translate($pad - $b.X, $pad - $b.Y); $path.Transform($m)
  $bmp = New-Object System.Drawing.Bitmap $w, $h, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
  $g = [System.Drawing.Graphics]::FromImage($bmp); $g.SmoothingMode = 'AntiAlias'; $g.PixelOffsetMode = 'HighQuality'
  $pen = New-Object System.Drawing.Pen ([System.Drawing.ColorTranslator]::FromHtml('#17163A')), ([single](2 * $edge)); $pen.LineJoin = 'Round'
  $g.DrawPath($pen, $path)
  $rect = New-Object System.Drawing.RectangleF 0, 0, $w, $h
  $fill = New-Object System.Drawing.Drawing2D.LinearGradientBrush $rect, ([System.Drawing.ColorTranslator]::FromHtml($top)), ([System.Drawing.ColorTranslator]::FromHtml($bottom)), ([single]90)
  $g.FillPath($fill, $path); $g.Dispose()
  $data = $bmp.LockBits((New-Object System.Drawing.Rectangle 0, 0, $w, $h), 'ReadOnly', 'Format32bppArgb')
  $bytes = New-Object byte[] ($data.Stride * $h); [System.Runtime.InteropServices.Marshal]::Copy($data.Scan0, $bytes, 0, $bytes.Length); $bmp.UnlockBits($data)
  [System.IO.File]::WriteAllBytes((Join-Path $out "$name.bgra"), $bytes); "$name $w $h"
}
$list = @()
$tops = '#FFD45A', '#FF9A7E', '#FF86D2', '#CE94FF', '#86D0FF', '#7CF0D0'; $lows = '#FF8E1E', '#FF4B3C', '#F0329C', '#8A3CF0', '#2E8CF6', '#12B79A'
$i = 0; foreach ($c in 'M', 'N', 'I', 'V', 'E', 'X') { $list += Save-Glyphs $c "l$i" $tops[$i] $lows[$i] $Size ($Size * 0.075); $i++ }
$list += Save-Glyphs 'START AS NOTHING. EAT EVERYTHING.' 'tag' '#FFFFFF' '#FFF0B0' ($Size * 0.30) ($Size * 0.030)
$list | Set-Content -Encoding ascii (Join-Path $out 'sizes.txt'); $list
