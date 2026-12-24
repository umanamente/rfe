# Joins the frames of the take "finale" into two 60 fps films. Frames with extra exposures become their average, which blurs fast camera moves.
# The exposures are named .jpg so that the count of *.png stays the count of frames. Their content is PNG.
param([string]$Run,[string]$Out='.',[int]$Crf=13)
$f = "$Run\colony\finale"
$last = (Get-ChildItem "$f\*.png").Count - 1
$blur = @(Get-ChildItem "$f\*-1.jpg" | ForEach-Object { [int]$_.Name.Substring(5,6) } | Sort-Object)
function Join-Part([int]$From,[int]$To,[string]$Name) {
    $fast = @($blur | Where-Object { $_ -ge $From -and $_ -le $To })
    $a = $fast[0]; $b = $fast[-1]
    if ($fast.Count -ne $b - $a + 1) { throw "Exposures of $Name are not contiguous" }
    $in = @(); $graph = ''; $n = 0; $parts = ''
    foreach ($r in @(@($From,($a - 1)),@(($b + 1),$To))) {
        if ($r[1] -lt $r[0]) { continue }
        $in += '-framerate','60','-start_number',$r[0],'-t',(($r[1] - $r[0] + 1) / 60),'-i',"$f\frame%06d.png"
    }
    $still = ($in | Where-Object { $_ -eq '-i' }).Count
    $in += '-framerate','60','-start_number',$a,'-t',(($b - $a + 1) / 60),'-i',"$f\frame%06d.png"
    foreach ($e in 1..3) { $in += '-c:v','png','-framerate','60','-start_number',$a,'-t',(($b - $a + 1) / 60),'-i',"$f\frame%06d-$e.jpg" }
    $mix = (0..3 | ForEach-Object { $k = $still + $_; $graph += "[$k]format=gbrp,setsar=1[m$_];"; "[m$_]" }) -join ''
    $graph += "$mix" + "mix=inputs=4[mid];"
    0..($still - 1) | ForEach-Object { $graph += "[$_]format=gbrp,setsar=1[s$_];" }
    $order = if ($a -gt $From) { if ($still -gt 1) { '[s0][mid][s1]' } else { '[s0][mid]' } } else { '[mid][s0]' }
    $graph += "$order" + "concat=n=$($still + 1),scale=out_color_matrix=bt709:out_range=tv,format=yuv420p[v]"
    ffmpeg -v error -y @in -filter_complex $graph -map '[v]' -c:v libx264 -preset veryfast -crf $Crf -colorspace bt709 -color_primaries bt709 -color_trc bt709 -color_range tv "$Out\$Name.mp4"
    "$Name $((Get-Item "$Out\$Name.mp4").Length / 1MB) MB, $(ffprobe -v error -count_packets -show_entries stream=nb_read_packets -of csv=p=0 "$Out\$Name.mp4") of $($To - $From + 1) frames"
}
Join-Part 180 $last finale
Join-Part 0 179 sample
