<#
Films the promotional film and joins it with the logo and the music. Everything runs on this computer.

  Tests\Scenarios\Promo\Assembly\film.ps1 -Music D:\music.mp3 -Out D:\film

It needs the same as the scenario itself, and also ffmpeg, Node.js, Python and Chrome or Edge.
-Run joins the frames of an earlier run again. The frames take about 40 GB. -DeleteFrames removes them after a successful film.
#>
param(
    [Parameter(Mandatory)][string]$Music,
    [Parameter(Mandatory)][string]$Out,
    [string]$Run,
    [int]$Crf = 17,
    [switch]$DeleteFrames
)
$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
$repo = (Resolve-Path "$here\..\..\..\..").Path
$Music = (Resolve-Path $Music).Path
$Out = (New-Item -Force -ItemType Directory $Out).FullName
$inv = [Globalization.CultureInfo]::InvariantCulture
$clock = [Diagnostics.Stopwatch]::StartNew()
function Say([string]$Text) { '{0:mm\:ss}  {1}' -f $clock.Elapsed, $Text }
foreach ($tool in 'ffmpeg', 'ffprobe', 'node', 'python') { if (-not (Get-Command $tool -ErrorAction SilentlyContinue)) { throw "$tool is not installed" } }

# Starts one program for each list of arguments and waits for all of them.
function Invoke-All([string]$Program, [object[]]$Jobs) {
    $n = 0
    $started = foreach ($job in $Jobs) {
        $line = ($job | ForEach-Object { if ("$_" -match '[\s;]') { '"' + $_ + '"' } else { "$_" } }) -join ' '
        $log = "$work\job$($n++).log"
        $p = Start-Process $Program $line -WorkingDirectory $work -WindowStyle Hidden -PassThru -RedirectStandardError $log
        [void]$p.Handle   # Keeps the exit code available.
        @{ Process = $p; Log = $log }
    }
    foreach ($s in $started) {
        $s.Process.WaitForExit()
        if ($s.Process.ExitCode -ne 0) { throw "$Program failed: $(Get-Content $s.Log -Raw)" }
    }
}
function Get-FrameCount([string]$File) { [int](ffprobe -v error -select_streams v -count_packets -show_entries stream=nb_read_packets -of csv=p=0 $File) }

# 1. The game films the frames.
if (-not $Run) {
    Say 'Filming. The game runs for about 15 minutes'
    Push-Location $repo
    $ErrorActionPreference = 'Continue'
    & dotnet run --project Tests/Runner -c Release -- --promo --shot film --timeout 2400 *> "$Out\run.log"
    $code = $LASTEXITCODE
    $ErrorActionPreference = 'Stop'
    Pop-Location
    $line = Select-String -Path "$Out\run.log" -Pattern '^Run: (.+)$' | Select-Object -First 1
    if (-not $line) { throw "The game did not start, see $Out\run.log" }
    $Run = $line.Matches[0].Groups[1].Value.Trim()
    if ($code -ne 0) { Write-Warning "The run reported an error, see $Run\summary.md" }
}
$frames = "$((Resolve-Path $Run).Path)\colony\film"
$count = [IO.Directory]::GetFiles($frames, '*.png').Count
$length = 6697
if ($count -ne $length) { throw "$count of $length frames in $frames" }
$work = (New-Item -Force -ItemType Directory "$Out\work").FullName
Get-ChildItem $work | Remove-Item -Recurse -Force

# 2. Frames with extra exposures become their average, which blurs fast camera moves.
#    The exposures are named .jpg so that the count of *.png stays the count of frames. Their content is PNG.
Say "Joining $count frames"
$blur = [Collections.Generic.HashSet[int]]::new()
foreach ($e in [IO.Directory]::GetFiles($frames, '*-1.jpg')) { [void]$blur.Add([int][IO.Path]::GetFileName($e).Substring(5, 6)) }
$color = '-colorspace', 'bt709', '-color_primaries', 'bt709', '-color_trc', 'bt709', '-color_range', 'tv'
$parts = @(); $list = @(); $a = 0
for ($i = 1; $i -le $count; $i++) {
    if ($i -lt $count -and $blur.Contains($i) -eq $blur.Contains($a) -and $i - $a -lt 600) { continue }
    $in = '-v', 'error', '-y', '-framerate', 60, '-start_number', $a, '-i', "$frames\frame%06d.png"
    $graph = '[0]format=gbrp,setsar=1[mid];'
    if ($blur.Contains($a)) {
        foreach ($e in 1..3) { $in += '-c:v', 'png', '-framerate', 60, '-start_number', $a, '-i', "$frames\frame%06d-$e.jpg" }
        $graph = '[0]format=gbrp,setsar=1[a];[1]format=gbrp,setsar=1[b];[2]format=gbrp,setsar=1[c];[3]format=gbrp,setsar=1[d];[a][b][c][d]mix=inputs=4[mid];'
    }
    $name = 'part{0:d3}.mp4' -f $parts.Count
    $list += "file '$name'"
    $parts += , ($in + @('-filter_complex', ($graph + '[mid]scale=out_color_matrix=bt709:out_range=tv,format=yuv420p[v]'), '-map', '[v]', '-frames:v', ($i - $a),
        '-c:v', 'libx264', '-preset', 'veryfast', '-crf', 10) + $color + $name)
    $a = $i
}
for ($i = 0; $i -lt $parts.Count; $i += 6) { Invoke-All ffmpeg $parts[$i..([Math]::Min($i + 5, $parts.Count - 1))] }
[IO.File]::WriteAllLines("$work\list.txt", $list)
Invoke-All ffmpeg @(, ('-v', 'error', '-y', '-f', 'concat', '-i', 'list.txt', '-c', 'copy', 'film.mp4'))
if ((Get-FrameCount "$work\film.mp4") -ne $count) { throw 'Joined film has a wrong length' }

# 3. The logo starts shortly before its first letter at 104 seconds.
Say 'Drawing the logo and the grid'
$logo = 6228
$rest = $count - $logo
New-Item -Force -ItemType Directory "$work\f" | Out-Null
$seek = (($logo - .5) / 60).ToString($inv)
Invoke-All ffmpeg @(, ('-v', 'error', '-y', '-ss', $seek, '-i', 'film.mp4', '-vf', 'scale=in_color_matrix=bt709:in_range=tv,format=rgb24', '-start_number', 0, 'f\f%06d.png'))
Invoke-All python @(, ("$here\overlay.py", "$work\grid.ass", 0, 60))
Invoke-All node @(, ("$here\logo.cjs", "$work\f", ($logo / 60).ToString($inv), $rest, 60, "$work\g"))
$drawn = [IO.Directory]::GetFiles("$work\g", '*.png').Count
if ($drawn -ne $rest) { throw "$drawn of $rest pictures with the logo" }

# 4. The music starts after three seconds. One film is clean, the other shows scene numbers, map sectors and seconds.
Say 'Encoding both films with the music'
$graph = "[2:a]adelay=3000:all=1,apad[s];[1:v]scale=out_color_matrix=bt709:out_range=tv,format=yuv420p,setsar=1[l];[0:v]trim=end_frame=$logo,setsar=1[m];[m][l]concat=n=2[v];"
$jobs = foreach ($f in @(@('null', 'film.mp4'), @('ass=grid.ass', 'film-with-grid.mp4'))) {
    , (@('-v', 'error', '-y', '-i', 'film.mp4', '-framerate', 60, '-i', 'g\g%06d.png', '-i', $Music, '-filter_complex', "$graph[v]$($f[0])[w]", '-map', '[w]', '-map', '[s]',
        '-t', ($count / 60).ToString($inv), '-c:v', 'libx264', '-preset', 'medium', '-crf', $Crf, '-pix_fmt', 'yuv420p', '-r', 60) + $color +
        @('-c:a', 'aac', '-b:a', '256k', '-movflags', '+faststart', "$Out\$($f[1])"))
}
Invoke-All ffmpeg $jobs
foreach ($f in 'film.mp4', 'film-with-grid.mp4') {
    $n = Get-FrameCount "$Out\$f"
    if ($n -ne $count) { throw "$f has $n of $count frames" }
    Say ('{0}, {1:N0} MB, {2} frames' -f "$Out\$f", ((Get-Item "$Out\$f").Length / 1MB), $n)
}
Remove-Item -Recurse -Force $work
if ($DeleteFrames) { Remove-Item -Recurse -Force $frames }
Say 'Done'
