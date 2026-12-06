# Builds art\out\gr-review.png: cGrapher size ramp on both surfaces plus the family comparison.
$ErrorActionPreference = 'Stop'
$work = $PSScriptRoot
$fam = '../../../design-convention/masters'
$apps = @(
    @('dc', 'cDiskChart'), @('ev', 'cEverything'), @('gd', 'cGitDiff'), @('md', 'cMdViewer'),
    @('mi', 'cMinfo'), @('sc', 'cScratch'), @('gr', 'cGrapher')
)
$ramp = 256, 128, 96, 64, 48, 40, 36, 32, 30, 24, 20, 16
$W = 1920

function Get-Src($slug, $n) {
    $small = $n -le 36
    if ($slug -eq 'gr') { if ($small) { return '../gr-small.svg' } else { return '../gr.svg' } }
    if ($small) { return "$fam/$slug-small.svg" } else { return "$fam/$slug.svg" }
}

function New-Ramp($top, $bg, $fg, $muted, $title) {
    $h = "<div class=`"panel`" style=`"top:${top}px;height:380px;background:$bg;color:$fg`"><div class=`"cap`" style=`"color:$muted`">$title</div>`n"
    $x = 40; $mid = 210
    foreach ($n in $ramp) {
        if ($n -eq 36) {
            $h += "<div class=`"rule`" style=`"left:$($x - 14)px;top:70px;height:290px;background:$muted`"></div>"
            $h += "<div class=`"grp`" style=`"left:${x}px;top:46px;color:$muted`">Small master (gr-small.svg)</div>"
        }
        if ($n -eq 256) { $h += "<div class=`"grp`" style=`"left:${x}px;top:46px;color:$muted`">Full master (gr.svg)</div>" }
        $y = $mid - [Math]::Floor($n / 2)
        $h += "<img src=`"../out/gr-$n.png`" width=`"$n`" height=`"$n`" style=`"left:${x}px;top:${y}px`">"
        $h += "<div class=`"lbl`" style=`"left:${x}px;width:$([Math]::Max($n, 24))px;top:350px;color:$muted`">$n</div>`n"
        $x += $n + [Math]::Max(28, [Math]::Floor($n / 4))
    }
    return $h + "</div>`n"
}

function New-Family($top, $bg, $fg, $muted, $title) {
    $h = "<div class=`"panel`" style=`"top:${top}px;height:360px;background:$bg;color:$fg`"><div class=`"cap`" style=`"color:$muted`">$title</div>`n"
    $x = 40
    foreach ($a in $apps) {
        $h += "<img src=`"$(Get-Src $a[0] 256)`" width=`"256`" height=`"256`" style=`"left:${x}px;top:52px`">"
        $weight = if ($a[0] -eq 'gr') { 'font-weight:700;' } else { '' }
        $h += "<div class=`"name`" style=`"left:${x}px;top:318px;$weight`">$($a[1])</div>`n"
        $x += 264
    }
    return $h + "</div>`n"
}

function New-Context($top, $bg, $fg, $muted, $title) {
    $h = "<div class=`"panel`" style=`"top:${top}px;height:150px;background:$bg;color:$fg`"><div class=`"cap`" style=`"color:$muted`">$title</div>`n"
    $x = 40
    foreach ($a in $apps) {
        $cx = $x
        foreach ($n in 48, 32, 24, 16) {
            $y = 80 - [Math]::Floor($n / 2)
            $h += "<img src=`"$(Get-Src $a[0] $n)`" width=`"$n`" height=`"$n`" style=`"left:${cx}px;top:${y}px`">"
            $cx += $n + 12
        }
        $weight = if ($a[0] -eq 'gr') { 'font-weight:700;' } else { '' }
        $h += "<div class=`"name`" style=`"left:${x}px;top:116px;width:170px;text-align:left;$weight`">$($a[1])</div>`n"
        $x += 264
    }
    return $h + "</div>`n"
}

$css = @'
html,body{margin:0;padding:0;background:#FFFFFF;font-family:'Segoe UI Variable Text','Segoe UI',sans-serif}
.panel{position:absolute;left:0;width:1920px}
img{position:absolute;display:block}
.cap{position:absolute;left:40px;top:16px;font-size:13px}
.grp{position:absolute;font-size:12px}
.lbl{position:absolute;font-size:12px;text-align:center}
.rule{position:absolute;width:1px;opacity:0.5}
.name{position:absolute;width:256px;text-align:center;font-size:15px}
.hdr{position:absolute;left:40px;top:22px;font-size:26px;font-weight:600;color:#1B1B1B}
.sub{position:absolute;left:40px;top:62px;font-size:13px;color:#5F5F5F}
'@
$light = '#F3F3F3'; $dark = '#202020'
$html = "<!DOCTYPE html><html><head><meta charset=`"utf-8`"><style>$css</style></head><body>`n"
$html += "<div class=`"hdr`">cGrapher &mdash; app icon review</div>"
$html += "<div class=`"sub`">Slug gr &middot; hue green #5CD67E &rarr; #138A45 &middot; tint #CFF3D8 &middot; metaphor: green flowchart nodes wired together on a dotted canvas</div>`n"
$html += New-Ramp 100 $light '#1B1B1B' '#6B6B6B' 'Size ramp on #F3F3F3 &middot; exported PNGs (gr-N.png) &middot; full master 256&ndash;40, small master 36&ndash;16'
$html += New-Ramp 480 $dark '#FFFFFF' '#A8A8A8' 'Size ramp on #202020 &middot; exported PNGs (gr-N.png) &middot; full master 256&ndash;40, small master 36&ndash;16'
$html += New-Family 860 $light '#1B1B1B' '#6B6B6B' 'Family &middot; full masters at 256 px on #F3F3F3'
$html += New-Family 1220 $dark '#FFFFFF' '#A8A8A8' 'Family &middot; full masters at 256 px on #202020'
$html += New-Context 1580 $light '#1B1B1B' '#6B6B6B' 'Family at desktop 48 (full) &middot; Start 32 &middot; taskbar 24 &middot; title bar 16 (small) on #F3F3F3'
$html += New-Context 1730 $dark '#FFFFFF' '#A8A8A8' 'Family at desktop 48 (full) &middot; Start 32 &middot; taskbar 24 &middot; title bar 16 (small) on #202020'
$html += "</body></html>`n"
$page = Join-Path $work 'review.html'
[IO.File]::WriteAllText($page, $html, (New-Object Text.UTF8Encoding $false))
& (Join-Path $work 'render.ps1') -Html $page -Png (Join-Path (Split-Path $work -Parent) 'out\gr-review.png') -Width $W -Height 1880 3>$null
