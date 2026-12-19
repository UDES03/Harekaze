# Compare repeated, paired gameplay runs using per-frame intervals in milliseconds.
# Run separately from Harekaze. No capture, game hooks or administrator access.
[CmdletBinding()]
param(
 [Parameter(Mandatory=$true)][string]$Folder,
 [string]$Column='MsBetweenPresents',
 [string]$Application,
 [ValidateRange(1,600)][int]$Seconds=60,
 [ValidateRange(0,600)][int]$Warmup=10
)
$ErrorActionPreference='Stop'
$culture=[Globalization.CultureInfo]::InvariantCulture
function Get-MedianValue([double[]]$values){
 [Array]::Sort($values)
 $k=[int][Math]::Floor($values.Length/2)
 if($values.Length%2){return $values[$k]}
 return ($values[$k-1]+$values[$k])/2
}
function Measure-FrameRun([string]$path){
 $samples=New-Object 'System.Collections.Generic.List[double]'
 $elapsed=0.0
 $stop=1000.0*($Warmup+$Seconds)
 $stream=$null
 foreach($row in (Import-Csv -LiteralPath $path)){
  if($Application -and $row.Application -ne $Application){continue}
  $id="$($row.Application)|$($row.ProcessID)|$($row.SwapChainAddress)"
  if($null -eq $stream){$stream=$id}
  if($stream -ne $id){throw "Multiple frame streams in $path. Export one application and swap chain per file."}
  $ms=0.0
  if(![double]::TryParse($row.$Column,[Globalization.NumberStyles]::Float,$culture,[ref]$ms) -or [double]::IsNaN($ms) -or [double]::IsInfinity($ms) -or $ms -lt 0){
   throw "Expected numeric $Column in $path"
  }
  if($ms -eq 0 -and $elapsed -eq 0){continue}
  if($ms -le 0){throw "Non-positive interval in $path"}
  $elapsed+=$ms
  if($elapsed -le $Warmup*1000){continue}
  $samples.Add($ms)
  if($elapsed -ge $stop){break}
 }
 if($elapsed -lt $stop -or $samples.Count -lt 100){throw "Too few frames or insufficient duration in $path"}
 $samples.Sort()
 $avg=($samples|Measure-Object -Average).Average
 [pscustomobject]@{FPS=1000.0/$avg;P99=$samples[[int][Math]::Ceiling($samples.Count*0.99)-1];App=$stream.Split('|')[0]}
}
$files=@(Get-ChildItem -LiteralPath $Folder -File -Filter 'off-*.csv'|Sort-Object Name)
if($files.Count -lt 3){throw 'Supply at least three off-N.csv and on-N.csv pairs.'}
if(@(Get-ChildItem -LiteralPath $Folder -File -Filter 'on-*.csv').Count -ne $files.Count){throw 'Mismatched run counts'}
$game=$null
$results=foreach($file in $files){
 $pair=$file.BaseName.Substring(4)
 $off=Measure-FrameRun $file.FullName
 $on=Measure-FrameRun (Join-Path $file.DirectoryName "on-$pair.csv")
 if($null -eq $game){$game=$off.App}
 if($game -ne $on.App -or $game -ne $off.App){throw 'Mixed application names across runs'}
 [pscustomobject]@{Run=$pair;OffFPS=$off.FPS;OnFPS=$on.FPS;FPSChangePct=100*($on.FPS/$off.FPS-1);OffP99ms=$off.P99;OnP99ms=$on.P99;P99ChangeMs=$on.P99-$off.P99}
}
$results
$summary=[ordered]@{Run='Median'}
foreach($key in 'OffFPS','OnFPS','FPSChangePct','OffP99ms','OnP99ms','P99ChangeMs'){
 $summary[$key]=Get-MedianValue $results.$key
}
[pscustomobject]$summary
