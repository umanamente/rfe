<#
Films the promotional film and joins it with the logo and the music. Everything runs on this computer.

  Tests\Scenarios\Promo\Assembly\film.ps1 -Music D:\music.mp3 -Out D:\film

It needs the same as the scenario itself, and also ffmpeg, Node.js, Python and Chrome or Edge.
An NVIDIA card encodes the video. Without one, or with -Software, the processor does it, which takes longer.
-Run joins the frames of an earlier run again. The frames take about 40 GB. -DeleteFrames removes them after a successful film.
#>
param(
    [Parameter(Mandatory)][string]$Music,
    [Parameter(Mandatory)][string]$Out,
    [string]$Run,
    [int]$Crf = 17,
    [switch]$Software,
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

# Starts one program for each list of arguments, at most the given number at a time, and waits for all of them.
# NVIDIA cards allow at least eight encoders at once.
function Invoke-All([string]$Program, [object[]]$Jobs, [int]$Limit = 8) {
    $open = [Collections.Generic.List[object]]::new()
    $n = 0
    while ($n -lt $Jobs.Count -or $open.Count) {
        while ($n -lt $Jobs.Count -and $open.Count -lt $Limit) {
            $line = ($Jobs[$n] | ForEach-Object { if ("$_" -match '[\s;]') { '"' + $_ + '"' } else { "$_" } }) -join ' '
            $log = "$work\job$($n++).log"
            $p = Start-Process $Program $line -WorkingDirectory $work -WindowStyle Hidden -PassThru -RedirectStandardError $log
            [void]$p.Handle   # Keeps the exit code available.
            $open.Add(@{ Process = $p; Log = $log })
        }
        foreach ($s in $open.ToArray()) {
            if (-not $s.Process.HasExited) { continue }
            $s.Process.WaitForExit()
            if ($s.Process.ExitCode -ne 0) { throw "$Program failed: $(Get-Content $s.Log -Raw)" }
            [void]$open.Remove($s)
        }
        Start-Sleep -Milliseconds 30
    }
}
function Get-FrameCount([string]$File) { [int](ffprobe -v error -select_streams v -count_packets -show_entries stream=nb_read_packets -of csv=p=0 $File) }

# The encoder of the graphics card is much faster. A short trial shows whether it works.
$card = $false
if (-not $Software) {
    $ErrorActionPreference = 'Continue'
    & ffmpeg -v error -f lavfi -i color=black:s=1920x1080:r=60 -frames:v 5 -c:v h264_nvenc -preset p5 -f null - 2>$null
    $card = $LASTEXITCODE -eq 0
    $ErrorActionPreference = 'Stop'
}
if ($card) {
    $draft = '-c:v', 'h264_nvenc', '-preset', 'p4', '-rc', 'constqp', '-qp', 10
    $final = '-c:v', 'h264_nvenc', '-preset', 'p5', '-tune', 'hq', '-profile:v', 'high', '-rc', 'vbr', '-cq', ($Crf + 5), '-b:v', 0, '-maxrate', '120M', '-bufsize', '240M',
        '-spatial-aq', 1, '-temporal-aq', 1, '-rc-lookahead', 32, '-bf', 3, '-b_ref_mode', 'middle'
}
else {
    $draft = '-c:v', 'libx264', '-preset', 'veryfast', '-crf', 10
    $final = '-c:v', 'libx264', '-preset', 'medium', '-crf', $Crf
}

# 1. The game films the frames.
if (-not $Run) {
    Say 'Filming. The game runs for about five minutes'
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
$logo = 6228   # The logo starts shortly before its first letter at 104 seconds.
$parts = @(); $ends = @(); $list = @(); $tail = @(); $a = 0
for ($i = 1; $i -le $count; $i++) {
    if ($i -lt $count -and $blur.Contains($i) -eq $blur.Contains($a) -and $i - $a -lt 300 -and $i -ne $logo) { continue }
    $in = '-v', 'error', '-y', '-framerate', 60, '-start_number', $a, '-i', "$frames\frame%06d.png"
    $graph = '[0]format=gbrp,setsar=1[mid];'
    if ($blur.Contains($a)) {
        foreach ($e in 1..3) { $in += '-c:v', 'png', '-framerate', 60, '-start_number', $a, '-i', "$frames\frame%06d-$e.jpg" }
        $graph = '[0]format=gbrp,setsar=1[a];[1]format=gbrp,setsar=1[b];[2]format=gbrp,setsar=1[c];[3]format=gbrp,setsar=1[d];[a][b][c][d]mix=inputs=4[mid];'
    }
    $name = 'part{0:d3}.mp4' -f ($parts.Count + $ends.Count)
    if ($a -lt $logo) { $list += "file '$name'" } else { $tail += "file '$name'" }
    $part = $in + @('-filter_complex', ($graph + '[mid]scale=out_color_matrix=bt709:out_range=tv,format=yuv420p[v]'), '-map', '[v]', '-frames:v', ($i - $a),
        '-map_metadata', -1) + $draft + $color + $name
    if ($a -lt $logo) { $parts += , $part } else { $ends += , $part }
    $a = $i
}
$rest = $count - $logo
New-Item -Force -ItemType Directory "$work\f" | Out-Null
Invoke-All ffmpeg $ends
[IO.File]::WriteAllLines("$work\tail.txt", $tail)
Invoke-All ffmpeg @(, ('-v', 'error', '-y', '-f', 'concat', '-i', 'tail.txt', '-vf', 'scale=in_color_matrix=bt709:in_range=tv,format=rgb24', '-start_number', 0, 'f\f%06d.png'))
Invoke-All python @(, ("$here\overlay.py", "$work\grid.ass", 0, 60))

# 3. The logo appears over the last pictures. It is drawn while the other pictures are joined.
$pen = Start-Process node "`"$here\logo.cjs`" `"$work\f`" $(($logo / 60).ToString($inv)) $rest 60 `"$work\g`"" -WorkingDirectory $work -WindowStyle Hidden -PassThru -RedirectStandardError "$work\logo.log"
[void]$pen.Handle
Invoke-All ffmpeg $parts
Say 'Waiting for the logo'
$pen.WaitForExit()
if ($pen.ExitCode -ne 0) { throw "The logo failed: $(Get-Content "$work\logo.log" -Raw)" }
$drawn = [IO.Directory]::GetFiles("$work\g", '*.png').Count
if ($drawn -ne $rest) { throw "$drawn of $rest pictures with the logo" }
Invoke-All ffmpeg @(, (@('-v', 'error', '-y', '-framerate', 60, '-i', 'g\g%06d.png', '-vf', 'scale=out_color_matrix=bt709:out_range=tv,format=yuv420p,setsar=1') + $draft + $color + 'logo.mp4'))
[IO.File]::WriteAllLines("$work\list.txt", [string[]]($list + "file 'logo.mp4'"))
Invoke-All ffmpeg @(, ('-v', 'error', '-y', '-f', 'concat', '-i', 'list.txt', '-c', 'copy', 'film.mp4'))
if ((Get-FrameCount "$work\film.mp4") -ne $count) { throw 'Joined film has a wrong length' }

# 4. The music starts at 3.029 seconds, so the beats of a WAV without encoder delay stay on the cuts. One film is clean, the other shows scene numbers, map sectors and seconds.
#    The text is drawn by one thread, so several programs draw one stretch of the film each.
Say "Encoding both films with the music on the $(if ($card) { 'graphics card' } else { 'processor' })"
$sound = '-filter_complex', '[1:a]adelay=3029:all=1,apad[s]', '-map', '0:v', '-map', '[s]', '-t', ($count / 60).ToString($inv), '-c:a', 'aac', '-b:a', '320k', '-movflags', '+faststart'
$picture = @('-pix_fmt', 'yuv420p', '-r', 60) + $final + $color
# The last ascent changes the whole picture. A slight blur of the moving part makes it easier for the video decoders of phones.
$soft = "split[sharp][s];[s]gblur=sigma=1.3:enable='between(t,99.5,107)',format=yuva420p,fade=t=in:st=99.5:d=1:alpha=1,fade=t=out:st=106:d=1:alpha=1[soft];[sharp][soft]overlay=format=yuv420:enable='between(t,99.5,107)'"
$stretches = 6
$size = [int][Math]::Ceiling($count / $stretches)
$jobs = @(, (@('-v', 'error', '-y', '-i', 'film.mp4', '-i', $Music) + $sound + $picture + @('-vf', $soft) + "$Out\film.mp4"))
for ($k = 0; $k -lt $stretches; $k++) {
    $from = ($k * $size / 60).ToString($inv)
    $jobs += , (@('-v', 'error', '-y', '-ss', ([Math]::Max(0, $k * $size - .5) / 60).ToString($inv), '-i', 'film.mp4', '-vf', "setpts=N/60/TB+$from/TB,$soft,ass=grid.ass,setpts=N/60/TB",
        '-frames:v', ([Math]::Min($size, $count - $k * $size))) + $picture + "grid$k.mp4")
}
Invoke-All ffmpeg $jobs
[IO.File]::WriteAllLines("$work\grid.txt", [string[]](0..($stretches - 1) | ForEach-Object { "file 'grid$_.mp4'" }))
Invoke-All ffmpeg @(, (@('-v', 'error', '-y', '-f', 'concat', '-i', 'grid.txt', '-i', $Music) + $sound + @('-c:v', 'copy', '-bsf:v', 'setts=pts=round(PTS*TB*60)/60/TB:dts=round(DTS*TB*60)/60/TB', "$Out\film-with-grid.mp4")))
foreach ($f in 'film.mp4', 'film-with-grid.mp4') {
    $n = Get-FrameCount "$Out\$f"
    if ($n -ne $count) { throw "$f has $n of $count frames" }
    Say ('{0}, {1:N0} MB, {2} frames' -f "$Out\$f", ((Get-Item "$Out\$f").Length / 1MB), $n)
}
Remove-Item -Recurse -Force $work
if ($DeleteFrames) { Remove-Item -Recurse -Force $frames }
Say 'Done'
