# Vertical shorts: white canvas, hook title on top, game footage in the middle, caption below.
param([string]$Build = "$env:TEMP\shardbreak_build")
$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
$cfg = Get-Content (Join-Path $PSScriptRoot "shorts.json") -Raw -Encoding UTF8 | ConvertFrom-Json
$utf8 = New-Object Text.UTF8Encoding($false)
$inv = [Globalization.CultureInfo]::InvariantCulture
function N([double]$v) { $v.ToString("0.###", $inv) }

& powershell -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot "render.ps1") -Spec (Join-Path $PSScriptRoot "shorts.json") -Build $Build
if ($LASTEXITCODE -ne 0) { throw "base render failed" }
$base = Join-Path $root ("out\" + $cfg.name + ".mp4")

New-Item -ItemType Directory -Force "$Build\t" | Out-Null
[IO.File]::WriteAllText("$Build\t\hook1.txt", $cfg.hook1, $utf8)
[IO.File]::WriteAllText("$Build\t\hook2.txt", $cfg.hook2, $utf8)
[IO.File]::WriteAllText("$Build\t\footer.txt", $cfg.footer, $utf8)

$f = @()
$f += "color=c=white:s=1080x1920:r=60[bg]"
$f += "[0:v]crop=1600:900:160:90,scale=1080:608,setsar=1[g]"
$f += "[bg][g]overlay=0:620:shortest=1[v0]"
$chain = "[v0]drawtext=fontfile=bold.ttf:textfile=t/hook1.txt:fontsize=74:fontcolor=black:x=(w-text_w)/2:y=300,"
$chain += "drawtext=fontfile=bold.ttf:textfile=t/hook2.txt:fontsize=110:fontcolor=0xE53935:x=(w-text_w)/2:y=400,"
$chain += "drawtext=fontfile=reg.ttf:textfile=t/footer.txt:fontsize=38:fontcolor=0x8A8F98:x=(w-text_w)/2:y=1700"

$t = 0.0; $k = 0; $prev = $null; $start = 0.0
$caps = @()
foreach ($seg in $cfg.segs) {
    $speed = if ($seg.PSObject.Properties["speed"]) { [double]$seg.speed } else { 1.0 }
    $d = ([double]$seg.b - [double]$seg.a) / $speed
    if ($seg.cap -ne $prev) {
        if ($prev) { $caps += ,@($prev, $start, $t) }
        $prev = $seg.cap; $start = $t
    }
    $t += $d
}
if ($prev) { $caps += ,@($prev, $start, $t) }
foreach ($c in $caps) {
    $k++
    [IO.File]::WriteAllText("$Build\t\cap$k.txt", $c[0], $utf8)
    $chain += ",drawtext=fontfile=bold.ttf:textfile=t/cap$k.txt:fontsize=64:fontcolor=black:box=1:boxcolor=0xFFE14D:boxborderw=18:x=(w-text_w)/2:y=1330:enable='between(t,$(N $c[1]),$(N ($c[2] - 0.02)))'"
}
$chain += ",format=yuv420p[v]"
$f += $chain
[IO.File]::WriteAllText("$Build\f\shorts.txt", ($f -join ";`n"), $utf8)

$out = Join-Path $root "out\ShardBreak_shorts_1080x1920.mp4"
Push-Location $Build
try {
    & ffmpeg -v error -y -i $base -/filter_complex "f/shorts.txt" -map "[v]" -map 0:a -c:v libx264 -preset medium -crf 18 -r 60 -c:a aac -b:a 192k -movflags +faststart $out
    if ($LASTEXITCODE -ne 0) { throw "compose failed" }
} finally { Pop-Location }
Remove-Item $base -ErrorAction SilentlyContinue
Write-Host "OUT $out  $(N $t)s"
