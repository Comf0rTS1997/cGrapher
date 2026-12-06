# Renders the cGrapher PNG set and .ico from the art masters with headless Edge (convention section 10).
$ErrorActionPreference = 'Stop'
$art = Split-Path $PSScriptRoot -Parent
$out = Join-Path $art 'out'
New-Item -ItemType Directory -Force $out | Out-Null

# Tile origins sit on multiples of 256 px; N <= 36 uses the small master.
$tiles = @(
    @(512, 0, 0), @(300, 512, 0), @(256, 1024, 0), @(150, 1280, 0), @(128, 1536, 0), @(96, 1792, 0),
    @(80, 0, 512), @(72, 256, 512), @(64, 512, 512), @(60, 768, 512), @(48, 1024, 512), @(40, 1280, 512), @(36, 1536, 512), @(32, 1792, 512),
    @(30, 0, 768), @(24, 256, 768), @(20, 512, 768), @(16, 768, 768)
)
$smallMax = 36

$html = "<!DOCTYPE html><html><head><meta charset=`"utf-8`"><style>html,body{margin:0;padding:0;background:transparent}img{position:absolute;display:block}</style></head><body>`n"
foreach ($t in $tiles) {
    $src = if ($t[0] -le $smallMax) { '../gr-small.svg' } else { '../gr.svg' }
    $html += "<img src=`"$src`" width=`"$($t[0])`" height=`"$($t[0])`" style=`"left:$($t[1])px;top:$($t[2])px`">`n"
}
$html += "</body></html>`n"
$sheetHtml = Join-Path $out 'sheet.html'
$sheetPng = Join-Path $out 'sheet.png'
[IO.File]::WriteAllText($sheetHtml, $html)
& (Join-Path $PSScriptRoot 'render.ps1') -Html $sheetHtml -Png $sheetPng -Width 2048 -Height 1024

foreach ($t in $tiles) {
    $n = $t[0]
    magick $sheetPng -crop "${n}x${n}+$($t[1])+$($t[2])" +repage "PNG32:$(Join-Path $out "gr-$n.png")"
}

$icoFrames = 16, 20, 24, 32, 40, 48, 64, 256
$ico = Join-Path $out 'gr.ico'
magick @($icoFrames | ForEach-Object { Join-Path $out "gr-$_.png" }) $ico
