# From idle Edit in the isolated worker. See Docs/Tools/README.md.
param([Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9_-]+$')][string]$Take)
$ErrorActionPreference='Stop'
$c=Join-Path $PSScriptRoot Chud.ps1
if((& $c status).phase -ne 'edit'){throw 'Start in Edit mode'}
$d=New-Item -ItemType Directory (Join-Path $PSScriptRoot "../../Library/$Take")
function Save-LightingRow([int]$row,[int]$tick){
    foreach($id in 0..3){
        $s=& $c frame look -Id $id
        if($s.frame -ne $tick){throw "Unexpected tick $($s.frame)"}
        Copy-Item -LiteralPath $s.result -Destination (Join-Path $d.FullName ('{0:D2}.png' -f ($row*4+$id+1)))
    }
}
foreach($hero in 'rat','aram-rat','titan-rat'){
    & $c play -Hero $hero|Out-Null
    try {
        if($hero -eq 'titan-rat'){
            & $c run idle -Ticks 600|Out-Null
            & $c run idle -Ticks 510|Out-Null
            Save-LightingRow 2 1110
            & $c run idle -Ticks 90|Out-Null
            Save-LightingRow 3 1200
            & $c run idle -Ticks 410|Out-Null
            Save-LightingRow 4 1610
        }else{
            & $c run forward -Yaw 0 -Pitch 14 -Ticks 48|Out-Null
            Save-LightingRow ([int]($hero -eq 'aram-rat')) 48
        }
    }finally{& $c stop|Out-Null}
}
$d.FullName
