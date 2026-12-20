# Run with pwsh after Chud Select > Test ARAM lane. Only reads captures.
param([string]$Project='Library/AramReview')
$ErrorActionPreference='Stop'
$dir=Join-Path $Project 'Library'
$report=Get-Item "$dir/Aram.result"
$line=Get-Content $report.FullName -Raw
if($line -notmatch 'RiverImpact.*MixPeak=.*PASS'){throw "Incomplete Play review $line"}
Add-Type -AssemblyName System.Drawing
$names=('Wares Doctor Scoreboard Damage Opening Shop Catalogue Sets Recipe Draft Spawn pickle burger rat kaiser Stun Danger Sunbreak Moonstone Hollow Belfry NatureCore NatureTower ParishCore ParishTower Ford Splash Wake River Chuddle Knights Scuttle Vanguard Forest Woods Wild Centre City Street Village Alley Skyline Cottages Chapel').Split(' ')
$names+=0..15|ForEach-Object {'Walk{0:D2}' -f $_}
$names+='SloanPause','SloanHit','StoneBurst','StoneScar','Leafburst','LeafWarning','LeafExplosion'
$names+='Trialpickle','Covepickle','Trialburger','Trialkaiser','Trialcrab','Trialrat'
$rows=foreach($name in $names) {
    $file=Get-Item "$dir/Aram$name.png"
    if(($report.LastWriteTime-$file.LastWriteTime).TotalSeconds -gt 200){throw "Stale $name"}
    $image=[Drawing.Bitmap]::new($file.FullName)
    try {
        $thumb=[Drawing.Bitmap]::new($image,160,90)
        $pink=0;$low=0;$bright=0;$flat=0;$sum=0.0;$sq=0.0
        for($y=0;$y -lt 90;$y++) {
            $previous=-1
            for($x=0;$x -lt 160;$x++) {
                $c=$thumb.GetPixel($x,$y)
                $l=.2126*$c.R+.7152*$c.G+.0722*$c.B
                $sum+=$l;$sq+=$l*$l
                if($c.R -gt 225 -and $c.B -gt 225 -and $c.G -lt 55){$pink++}
                if($l -lt 4){$low++}
                if($l -gt 250){$bright++}
                if($y -gt 46 -and $previous -eq $c.ToArgb()){$flat++}
                $previous=$c.ToArgb()
            }
        }
        $thumb.Dispose()
        $sigma=[math]::Sqrt([math]::Max(0.0,$sq/14400-($sum/14400)*($sum/14400)))
        $flag=$pink -gt 4 -or $sigma -lt 9 -or $low -gt 11520 -or $bright -gt 2880 -or ($flat -gt 2200 -and $name -notin @("Shop","Recipe","Sets","Draft","Opening","Catalogue","Scoreboard"))
        [pscustomobject]@{Frame=$name; Inspect=$flag; Pink=$pink; Dark=$low; White=$bright; Flat=$flat; Contrast=[math]::Round($sigma,1)}
    } finally {$image.Dispose()}
}
$rows|Export-Csv "$dir/AramScan.csv"
$rows|Where-Object Inspect|Format-Table
"Scanned $($rows.Count) frames. Inspect flags and camera sheets visually. Pixel thresholds cannot validate art or audio quality."
$line
