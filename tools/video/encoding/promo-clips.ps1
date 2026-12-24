param([Parameter(Mandatory)][string]$Takes,[Parameter(Mandatory)][string]$Run)
# Joins the frames of each take into a silent clip and draws the pointer where the scenario moved it.
$d=$PSScriptRoot; $inv=[Globalization.CultureInfo]::InvariantCulture
$r=(Resolve-Path $Run).Path
md "$d\clips" -Force | Out-Null; Set-Location $d
$j=gc "$r\colony\colony.json" -Raw | ConvertFrom-Json
foreach($t in $Takes.Split(',')){
  $x=@('-c:v','libx264','-preset','medium','-crf','14','-pix_fmt','yuv420p','-colorspace','bt709','-color_primaries','bt709','-color_trc','bt709','-movflags','+faststart')
  $in=@('-v','error','-y','-framerate','30','-i',"$r\colony\$t\frame%06d.png")
  $p=@($j.Pointer | ? { $_.Shot -eq $t } | sort Number)
  $csp='scale=out_color_matrix=bt709:out_range=tv'
  if($t -like 'ui-*' -and $p.Count){
    $sb=[Text.StringBuilder]::new(); $last=-99
    foreach($q in $p){ $s=[math]::Max(0,($q.Number-0.5)/30).ToString('0.0000',$inv)
      if($q.Down){$last=$q.Number}
      $cx=[int]$q.X-3; $cy=[int]$q.Y-2; $on=($q.Number-$last) -le 5; $rx=if($on){[int]$q.X-36}else{-300}; $ry=[int]$q.Y-36
      [void]$sb.Append("$s overlay@ring x $rx, overlay@ring y $ry, overlay@arrow x $cx, overlay@arrow y $cy;`n") }
    [IO.File]::WriteAllText("$d\cmd-$t.txt",$sb.ToString())
    $f="[0]sendcmd=f=cmd-$t.txt[a];[a][1]overlay@ring=x=-300:y=0:eval=frame[b];[b][2]overlay@arrow=x=0:y=0:eval=frame,$csp[v]"
    & ffmpeg @in -i click.png -i cursor.png -filter_complex $f -map '[v]' @x "$d\clips\$t.mp4"
  } else { & ffmpeg @in -vf $csp @x "$d\clips\$t.mp4" }
  $o=gi "$d\clips\$t.mp4"; "$t {0:N1} MB, $((ffprobe -v error -show_entries format=duration -of csv=p=0 $o.FullName)) s" -f ($o.Length/1MB)
}
