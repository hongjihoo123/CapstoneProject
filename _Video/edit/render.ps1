# Renders a video from a JSON edit list. ASCII-only script; Korean text lives in the JSON (UTF-8).
# usage: powershell -ExecutionPolicy Bypass -File render.ps1 -Spec gameplay.json [-Build <dir>] [-Only 3]
param([string]$Spec, [string]$Build = "$env:TEMP\shardbreak_build", [int]$Only = -1)
$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
$raw = Join-Path $root "raw\auto"
$out = Join-Path $root "out"
$specPath = if ([IO.Path]::IsPathRooted($Spec)) { $Spec } else { Join-Path $PSScriptRoot $Spec }
$cfg = Get-Content $specPath -Raw -Encoding UTF8 | ConvertFrom-Json
New-Item -ItemType Directory -Force $Build, "$Build\t", "$Build\f", "$Build\s", $out | Out-Null
if (-not (Test-Path "$Build\bold.ttf")) { Copy-Item C:\Windows\Fonts\malgunbd.ttf "$Build\bold.ttf"; Copy-Item C:\Windows\Fonts\malgun.ttf "$Build\reg.ttf" }
$utf8 = New-Object Text.UTF8Encoding($false)
$inv = [Globalization.CultureInfo]::InvariantCulture
function N([double]$v) { $v.ToString("0.###", $inv) }
function Get-Or($o, $name, $def) { if ($o.PSObject.Properties[$name] -and $null -ne $o.$name) { $o.$name } else { $def } }

function Alpha($st, $en, $fin, $fout) {
    $a = N $st; $b = N $en; $ai = N ($st + 0.25); $bo = N ($en - 0.25)
    $inPart = if ($fin) { "if(lt(t,$ai),(t-$a)/0.25," } else { "if(0,0," }
    $outPart = if ($fout) { "if(lt(t,$bo),1,(${b}-t)/0.25)" } else { "1" }
    "'if(lt(t,$a),0,if(gt(t,$b),0,$inPart$outPart)))'"
}

function Text-Filters($caps, $tag) {
    $list = @(); $k = 0
    foreach ($c in $caps) {
        $k++
        $kind = Get-Or $c "kind" "cap"; $st = [double]$c.st; $en = $st + [double]$c.d
        $al = Alpha $st $en ([bool](Get-Or $c "fin" $true)) ([bool](Get-Or $c "fout" $true))
        $tf = "t/${tag}_${k}a.txt"; [IO.File]::WriteAllText("$Build\$tf", $c.t, $utf8)
        $sub = Get-Or $c "s" ""
        $sf = "t/${tag}_${k}b.txt"; if ($sub) { [IO.File]::WriteAllText("$Build\$sf", $sub, $utf8) }
        switch ($kind) {
            "cap" {
                $list += "drawtext=fontfile=bold.ttf:textfile=${tf}:fontsize=60:fontcolor=white:x=90:y=h*0.10:box=1:boxcolor=0x0b0f14@0.62:boxborderw=22:shadowcolor=black@0.6:shadowx=2:shadowy=2:alpha=$al"
                if ($sub) { $list += "drawtext=fontfile=reg.ttf:textfile=${sf}:fontsize=32:fontcolor=0xF2D48A:x=92:y=h*0.10+104:box=1:boxcolor=0x0b0f14@0.55:boxborderw=14:alpha=$al" }
            }
            "bar" {
                $list += "drawtext=fontfile=bold.ttf:textfile=${tf}:fontsize=50:fontcolor=white:x=(w-text_w)/2:y=h-215:box=1:boxcolor=0x0b0f14@0.75:boxborderw=20:alpha=$al"
                if ($sub) { $list += "drawtext=fontfile=reg.ttf:textfile=${sf}:fontsize=30:fontcolor=0xF2D48A:x=(w-text_w)/2:y=h-128:box=1:boxcolor=0x0b0f14@0.7:boxborderw=12:alpha=$al" }
            }
            "center" {
                $list += "drawtext=fontfile=bold.ttf:textfile=${tf}:fontsize=78:fontcolor=white:x=(w-text_w)/2:y=h*0.30:borderw=5:bordercolor=black@0.75:shadowcolor=black@0.5:shadowx=3:shadowy=3:alpha=$al"
                if ($sub) { $list += "drawtext=fontfile=reg.ttf:textfile=${sf}:fontsize=36:fontcolor=0xF2D48A:x=(w-text_w)/2:y=h*0.30+110:borderw=3:bordercolor=black@0.7:alpha=$al" }
            }
            "title" {
                $list += "drawtext=fontfile=bold.ttf:textfile=${tf}:fontsize=150:fontcolor=white:x=(w-text_w)/2:y=(h-text_h)/2-40:borderw=4:bordercolor=0x1b2a3a:shadowcolor=0x6fd3ff@0.55:shadowx=0:shadowy=0:alpha=$al"
                if ($sub) { $list += "drawtext=fontfile=reg.ttf:textfile=${sf}:fontsize=40:fontcolor=0xF2D48A:x=(w-text_w)/2:y=(h)/2+90:alpha=$al" }
            }
        }
    }
    $list
}

$parts = @(); $i = 0
foreach ($seg in $cfg.segs) {
    $i++
    $seg_out = "s/{0}_{1:D2}.mp4" -f $cfg.name, $i
    $parts += $seg_out
    if ($Only -ge 0 -and $Only -ne $i) { continue }
    $speed = [double](Get-Or $seg "speed" 1.0)
    $fi = [double](Get-Or $seg "fi" 0.0); $fo = [double](Get-Or $seg "fo" 0.0)
    $vf = @()
    if ($seg.src -eq "black") {
        $dur = [double]$seg.d
        $inputs = @("-f", "lavfi", "-i", "color=c=0x05070a:s=1920x1080:r=60:d=$(N $dur)", "-f", "lavfi", "-t", (N $dur), "-i", "anullsrc=r=48000:cl=stereo")
    } else {
        $a = [double]$seg.a; $b = [double]$seg.b; $dur = ($b - $a) / $speed
        $inputs = @("-ss", (N $a), "-t", (N ($b - $a)), "-i", (Join-Path $raw ($seg.src + ".mp4")))
        if ($speed -ne 1.0) { $vf += "setpts=(PTS-STARTPTS)/$(N $speed)" }
        if ([bool](Get-Or $seg "dim" $false)) { $vf += "boxblur=24:2"; $vf += "eq=brightness=-0.28:saturation=0.75" }
    }
    $vf += "fps=60"
    if ($fi -gt 0) { $vf += "fade=t=in:st=0:d=$(N $fi)" }
    if ($fo -gt 0) { $vf += "fade=t=out:st=$(N ($dur - $fo)):d=$(N $fo)" }
    $caps = Get-Or $seg "caps" @()
    if ($caps) { $vf += Text-Filters $caps ("{0}_{1:D2}" -f $cfg.name, $i) }
    $vf += "format=yuv420p"
    $vfFile = "f/{0}_{1:D2}.txt" -f $cfg.name, $i
    [IO.File]::WriteAllText("$Build\$vfFile", ($vf -join ",`n"), $utf8)

    $af = @()
    if ($speed -ne 1.0) { $af += "atempo=$(N $speed)" }
    $af += "aresample=48000"
    if ($fi -gt 0) { $af += "afade=t=in:st=0:d=$(N $fi)" }
    if ($fo -gt 0) { $af += "afade=t=out:st=$(N ($dur - $fo)):d=$(N $fo)" }
    $af += "apad"

    Push-Location $Build
    try {
        $args = @("-v", "error", "-y") + $inputs + @("-/filter:v", $vfFile, "-af", ($af -join ","), "-t", (N $dur),
            "-c:v", "libx264", "-preset", "medium", "-crf", "17", "-r", "60", "-c:a", "aac", "-b:a", "192k", "-ar", "48000", "-ac", "2", $seg_out)
        & ffmpeg @args
        if ($LASTEXITCODE -ne 0) { throw "segment $i failed" }
    } finally { Pop-Location }
    Write-Host ("seg {0,2}  {1,-9} {2,6:0.00}s" -f $i, $seg.src, $dur)
}

if ($Only -ge 0) { exit 0 }
$list = ($parts | ForEach-Object { "file '$_'" }) -join "`n"
[IO.File]::WriteAllText("$Build\list_$($cfg.name).txt", $list, $utf8)
Push-Location $Build
try {
    $final = Join-Path $out ($cfg.name + ".mp4")
    & ffmpeg -v error -y -f concat -safe 0 -i "list_$($cfg.name).txt" -c copy -movflags +faststart $final
    if ($LASTEXITCODE -ne 0) { throw "concat failed" }
} finally { Pop-Location }
$d = & ffprobe -v error -show_entries format=duration -of csv=p=0 $final
Write-Host "OUT $final  ${d}s"
