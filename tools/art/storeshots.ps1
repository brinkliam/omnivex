# Puts the store screenshots together: a real picture of the game in a frame, a few words above it, rays in the colours of the world behind it.
# 1. bash tools/photo.sh, then  size 1920 1080 0.72  and  dev off  and  shot store_1 ... store_8
# 2. powershell -NoProfile -ExecutionPolicy Bypass -File tools/art/storeshots.ps1
# Ends up in docs/store/phone_1.jpg ... (1920 x 1080). -Only 3 makes a single one.
param([int]$Only = 0)
Add-Type -AssemblyName System.Drawing
$root = Resolve-Path (Join-Path (Split-Path -Parent $MyInvocation.MyCommand.Path) '..\..')
$shots = Join-Path $root 'Logs\look'; $out = Join-Path $root 'docs\store'
$fonts = New-Object System.Drawing.Text.PrivateFontCollection
$fonts.AddFontFile((Join-Path $root 'Assets\Omnivex\Resources\UI\Fonts\Bangers.ttf')); $family = $fonts.Families[0]
function Get-Tone([string]$hex, [int]$alpha = 255) { [System.Drawing.Color]::FromArgb($alpha, [System.Drawing.ColorTranslator]::FromHtml($hex)) }
$ink = Get-Tone '#17163A'
$jpg = [System.Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object { $_.MimeType -eq 'image/jpeg' }
$fine = New-Object System.Drawing.Imaging.EncoderParameters 1; $fine.Param[0] = New-Object System.Drawing.Imaging.EncoderParameter ([System.Drawing.Imaging.Encoder]::Quality), ([long]93)

# number, words, middle of the rays, edge of the picture, light rays
$cards = @(
  @(1, 'START AS NOTHING',       '#35E0D0', '#1463C8', '#FFFFFF'),
  @(2, 'EAT THE WHOLE TOWN',     '#FFD84A', '#F0642E', '#FFFFFF'),
  @(3, 'PICK CRAZY POWERS',      '#C98BFF', '#6A2BE0', '#FFFFFF'),
  @(4, 'BEAT GIANT BOSSES',      '#FF7AD0', '#C0207A', '#FFFFFF'),
  @(5, 'SWALLOW THE PLANET',     '#8CF07A', '#1E9C6A', '#FFFFFF'),
  @(6, 'EAT THE STARS',          '#FF8AE6', '#4A1FA8', '#FFFFFF'),
  @(7, 'HATS. SKINS. SILLINESS.','#FFC93A', '#E8508A', '#FFFFFF'),
  @(8, 'COLLECT WHAT YOU EAT',   '#6AD0FF', '#2A55D8', '#FFFFFF')
)

function Add-RoundRect($path, [single]$x, [single]$y, [single]$w, [single]$h, [single]$r) {
  $d = 2 * $r; $path.AddArc($x, $y, $d, $d, 180, 90); $path.AddArc($x + $w - $d, $y, $d, $d, 270, 90); $path.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90); $path.AddArc($x, $y + $h - $d, $d, $d, 90, 90); $path.CloseFigure()
}

foreach ($c in $cards) {
  $n = $c[0]; if ($Only -and $n -ne $Only) { continue }
  $file = Join-Path $shots "store_$n.jpg"; if (-not (Test-Path $file)) { "no picture yet: store_$n"; continue }
  $W = 1920; $H = 1080; $bmp = New-Object System.Drawing.Bitmap $W, $H, ([System.Drawing.Imaging.PixelFormat]::Format24bppRgb)
  $g = [System.Drawing.Graphics]::FromImage($bmp); $g.SmoothingMode = 'AntiAlias'; $g.InterpolationMode = 'HighQualityBicubic'; $g.PixelOffsetMode = 'HighQuality'

  # the glow in the middle and the rays
  $g.Clear((Get-Tone $c[3])); $cx = $W / 2; $cy = $H * 0.52
  $disc = New-Object System.Drawing.Drawing2D.GraphicsPath; $disc.AddEllipse([single]($cx - 1300), [single]($cy - 1300), [single]2600, [single]2600)
  $glow = New-Object System.Drawing.Drawing2D.PathGradientBrush $disc; $glow.CenterColor = Get-Tone $c[2]; $glow.SurroundColors = @((Get-Tone $c[3])); $g.FillPath($glow, $disc)
  $ray = New-Object System.Drawing.SolidBrush (Get-Tone $c[4] 34)
  for ($i = 0; $i -lt 18; $i++) { $a = $i * [Math]::PI / 9; $s = [Math]::PI / 36; $far = 1600
    $g.FillPolygon($ray, @((New-Object System.Drawing.PointF ([single]$cx), ([single]$cy)), (New-Object System.Drawing.PointF ([single]($cx + $far * [Math]::Cos($a - $s))), ([single]($cy + $far * [Math]::Sin($a - $s)))), (New-Object System.Drawing.PointF ([single]($cx + $far * [Math]::Cos($a + $s))), ([single]($cy + $far * [Math]::Sin($a + $s)))))) }

  # the picture in its frame
  $img = [System.Drawing.Image]::FromFile($file); $pw = 1560; $ph = $pw * $img.Height / $img.Width; $px = ($W - $pw) / 2; $py = $H - $ph + 34
  $shade = New-Object System.Drawing.Drawing2D.GraphicsPath; Add-RoundRect $shade ($px - 16) ($py - 6) ($pw + 32) ($ph + 80) 54; $g.FillPath((New-Object System.Drawing.SolidBrush (Get-Tone '#17163A' 90)), $shade)
  $frame = New-Object System.Drawing.Drawing2D.GraphicsPath; Add-RoundRect $frame ($px - 14) ($py - 14) ($pw + 28) ($ph + 60) 52; $g.FillPath((New-Object System.Drawing.SolidBrush $ink), $frame)
  $hole = New-Object System.Drawing.Drawing2D.GraphicsPath; Add-RoundRect $hole $px $py $pw ($ph + 60) 40; $g.SetClip($hole); $g.DrawImage($img, [single]$px, [single]$py, [single]$pw, [single]$ph); $g.ResetClip(); $img.Dispose()

  # the words
  $em = 150; $path = New-Object System.Drawing.Drawing2D.GraphicsPath
  $path.AddString($c[1], $family, 0, [single]$em, (New-Object System.Drawing.PointF 0, 0), [System.Drawing.StringFormat]::GenericTypographic); $b = $path.GetBounds()
  $fit = [Math]::Min(1, 1640 / $b.Width); $m = New-Object System.Drawing.Drawing2D.Matrix; $m.Translate([single]($W / 2), [single](($py - 14) / 2 + 2)); $m.Rotate(-1.6); $m.Scale([single]$fit, [single]$fit); $m.Translate([single](-$b.X - $b.Width / 2), [single](-$b.Y - $b.Height / 2)); $path.Transform($m)
  $drop = $path.Clone(); $dm = New-Object System.Drawing.Drawing2D.Matrix; $dm.Translate(0, 9); $drop.Transform($dm)
  $pen = New-Object System.Drawing.Pen $ink, ([single]30); $pen.LineJoin = 'Round'; $g.DrawPath($pen, $drop); $g.DrawPath($pen, $path)
  $box = $path.GetBounds(); $fill = New-Object System.Drawing.Drawing2D.LinearGradientBrush $box, (Get-Tone '#FFFFFF'), (Get-Tone '#FFE27A'), ([single]90); $g.FillPath($fill, $path)

  $g.Dispose(); $bmp.Save((Join-Path $out "phone_$n.jpg"), $jpg, $fine); $bmp.Dispose(); "phone_$n.jpg"
}
