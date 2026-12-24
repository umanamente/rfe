# Joins the frames of the take "film" into one 60 fps film. Frames with extra exposures become their average, which blurs fast camera moves.
# The exposures are named .jpg so that the count of *.png stays the count of frames. Their content is PNG.
param([string]$Run,[string]$Out='.',[int]$Crf=13)
$f = "$Run\colony\film"
$last = [IO.Directory]::GetFiles($f,'*.png').Count - 1
$blur = [Collections.Generic.HashSet[int]]::new()
foreach ($e in [IO.Directory]::GetFiles($f,'*-1.jpg')) { [void]$blur.Add([int][IO.Path]::GetFileName($e).Substring(5,6)) }
$parts = @(); $a = 0
for ($i = 1; $i -le $last + 1; $i++) {
    if ($i -gt $last -or $blur.Contains($i) -ne $blur.Contains($a)) { $parts += ,@($a,($i - 1),$blur.Contains($a)); $a = $i }
}
New-Item -Force -ItemType Directory "$Out\parts" | Out-Null
Remove-Item "$Out\parts\*"
$color = '-colorspace','bt709','-color_primaries','bt709','-color_trc','bt709','-color_range','tv'
$n = 0
foreach ($p in $parts) {
    $count = $p[1] - $p[0] + 1
    $in = '-framerate','60','-start_number',$p[0],'-i',"$f\frame%06d.png"
    $graph = '[0]format=gbrp,setsar=1[mid];'
    if ($p[2]) {
        foreach ($e in 1..3) { $in += '-c:v','png','-framerate','60','-start_number',$p[0],'-i',"$f\frame%06d-$e.jpg" }
        $graph = '[0]format=gbrp,setsar=1[a];[1]format=gbrp,setsar=1[b];[2]format=gbrp,setsar=1[c];[3]format=gbrp,setsar=1[d];[a][b][c][d]mix=inputs=4[mid];'
    }
    $graph += '[mid]scale=out_color_matrix=bt709:out_range=tv,format=yuv420p[v]'
    $name = '{0:d3}.mp4' -f $n++
    ffmpeg -v error -y @in -filter_complex $graph -map '[v]' -frames:v $count -c:v libx264 -preset veryfast -crf $Crf @color "$Out\parts\$name"
    "file 'parts/$name'" | Out-File -Append -Encoding ascii "$Out\parts\list.txt"
}
(Get-Content "$Out\parts\list.txt") -replace 'parts/','' | Set-Content -Encoding ascii "$Out\parts\list.txt"
ffmpeg -v error -y -f concat -i "$Out\parts\list.txt" -c copy "$Out\film.mp4"
"film $([int]((Get-Item "$Out\film.mp4").Length / 1MB)) MB, $($parts.Count) parts, $(ffprobe -v error -count_packets -show_entries stream=nb_read_packets -of csv=p=0 "$Out\film.mp4") of $($last + 1) frames"
