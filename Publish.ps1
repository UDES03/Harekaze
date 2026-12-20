param([switch]$DryRun)
$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
function Invoke-Checked([string]$Program,[string[]]$Parameters) {
    & $Program @Parameters
    if ($LASTEXITCODE -ne 0){throw "$Program failed ($LASTEXITCODE)."}
}
$git=(Get-Command git.exe -ErrorAction Stop).Source
$repo='UDES03/Harekaze'
if(!(Test-Path .git)){throw 'Run from the Harekaze Git checkout.'}
if((Invoke-Checked $git @('branch','--show-current')) -ne 'master'){throw 'Expected master.'}
if(Invoke-Checked $git @('status','--porcelain')){throw 'Uncommitted changes detected. Commit and tag the release first.'}
$origin=@(Invoke-Checked $git @('remote','get-url','--push','--all','origin'))
if($origin.Count -ne 1 -or $origin[0] -cne "https://github.com/$repo.git"){throw 'Unexpected push destination.'}
$head=Invoke-Checked $git @('rev-parse','HEAD')
$tags=@(Invoke-Checked $git @('tag','--points-at','HEAD') | Where-Object {$_ -match '^v\d+\.\d+(\.\d+)?(-(?:rc|beta)\.\d+)?$'})
if($tags.Count -ne 1){throw 'Expected one version tag at HEAD.'}
$tag=$tags[0]
$version=$tag.Substring(1)
$zip="Harekaze-$version-win-x64-portable.zip"
$stage=Join-Path $PSScriptRoot (".release\"+[guid]::NewGuid().ToString('N').Substring(0,10))
$null=New-Item -ItemType Directory -Path $stage
Write-Host "Preparing $tag from $head"
$src=Join-Path $stage 'source.zip'
$folder=Join-Path $stage 'package'
Invoke-Checked $git @('archive','--format=zip',"--output=$src",$head)
Expand-Archive -LiteralPath $src -DestinationPath $folder
$notes=(Get-Content -LiteralPath "$folder\CHANGELOG.md" -Encoding UTF8 -Raw) -split '(?m)^## ' | Where-Object {$_ -match ('^'+[regex]::Escape($tag)+'\s')}
if(!$notes){throw "No release notes for $tag."}
$body=($notes -replace '^[^\n]*\n','').Trim()
if(!$body){throw 'Empty release notes.'}
$notesPath=Join-Path $stage 'notes.md'
[IO.File]::WriteAllText($notesPath,$body,[Text.UTF8Encoding]::new($false))
Push-Location $folder
try {
    $builder=Join-Path $PSScriptRoot "build.ps1"
    if((Get-FileHash $builder).Hash -ne (Get-FileHash .\build.ps1).Hash){
        if((Get-Content $builder -Raw).Replace([string][char]13,"") -cne (Get-Content .\build.ps1 -Raw).Replace([string][char]13,"")){throw "Build script differs from tagged source."}
    }
    & $builder
    if(!(Test-Path Harekaze.exe)){throw 'Build did not create Harekaze.exe.'}
    $artifact=Join-Path $stage $zip
    $installer=Join-Path $stage "Harekaze-$version-win-x64-setup.exe"
    Copy-Item HarekazeSetup.exe $installer
    $checksums=Join-Path $stage 'SHA256SUMS.txt'
    $files=@('Harekaze.exe','GUIDE.md','CHANGELOG.md','Harekaze-Translations.csv','Compare-FrameTimes.ps1')
    Compress-Archive -LiteralPath $files -DestinationPath $artifact
    $verify=Join-Path $stage 'verify'
    Expand-Archive -LiteralPath $artifact -DestinationPath $verify
    foreach($file in $files){
        if((Get-FileHash $file).Hash -ne (Get-FileHash (Join-Path $verify $file)).Hash){throw "Invalid portable file $file"}
    }
    Copy-Item $installer "$verify\HarekazeSetup.exe"
    Get-FileHash -Algorithm SHA256 -LiteralPath @($artifact,$installer) | ForEach-Object {
        $_.Hash.ToLowerInvariant()+'  '+[IO.Path]::GetFileName($_.Path)
    } | Set-Content -LiteralPath $checksums -Encoding ASCII
    $setup=Start-Process -FilePath "$verify\HarekazeSetup.exe" -ArgumentList '--test' -WorkingDirectory $verify -PassThru -WindowStyle Hidden
    if(!$setup.WaitForExit(30000) -or $setup.ExitCode -ne 0){throw "Installer test failed"}
    $test=Start-Process -FilePath "$verify\Harekaze.exe" -ArgumentList '--test' -WorkingDirectory $verify -PassThru -WindowStyle Hidden
    if(!$test.WaitForExit(120000)){throw 'Tests timed out.'}
    $test.Refresh()
    $report=Get-Content "$verify\test-report.txt" -Raw
    if($test.ExitCode -ne 0 -or $report -notmatch '^PASS'){throw "Tests failed. $report"}
    Write-Host $report
    # Rebuild separately so the installer checks above use the shipped binaries.
    $rebuild=Join-Path $verify 'rebuild'
    Expand-Archive -LiteralPath $src -DestinationPath $rebuild
    Push-Location $rebuild
    try {
        & $builder
        if(!(Test-Path Harekaze.exe) -or !(Test-Path HarekazeSetup.exe)){throw 'Package rebuild failed.'}
    } finally {Pop-Location}
    Write-Host 'Package rebuild passed.'
    $expected=[IO.Path]::GetFullPath((Join-Path $stage "verify"))
    if((Resolve-Path -LiteralPath $verify).Path -eq $expected -and $expected.StartsWith([IO.Path]::GetFullPath((Join-Path $PSScriptRoot ".release\")),[StringComparison]::OrdinalIgnoreCase)){
        Remove-Item -LiteralPath $expected -Recurse -Force
    }
} finally {Pop-Location}
Write-Host "Portable $artifact"
Write-Host "Installer $installer"
Write-Host $body
if($DryRun){Write-Host 'Dry run complete. Nothing pushed.';return}
$gh=(Get-Command gh.exe -ErrorAction Stop).Source
$metadata=Invoke-Checked $gh @('api',"repos/$repo",'--hostname','github.com') | ConvertFrom-Json
if($metadata.full_name -cne $repo -or $metadata.id -ne 1498719333 -or $metadata.visibility -cne 'public'){
    throw 'Expected the public UDES03/Harekaze repository (ID 1498719333).'
}
if($metadata.permissions.push -ne $true){throw 'GitHub CLI needs write access to UDES03/Harekaze. Check gh auth status.'}
$existing=@(Invoke-Checked $gh @('api',"repos/$repo/releases?per_page=100",'--hostname','github.com','--paginate','--jq','.[].tag_name'))
if($existing -contains $tag){Write-Host "$tag already has a release. Nothing changed.";return}
if((Invoke-Checked $git @('rev-parse',"refs/tags/$tag^{}")) -ne $head){throw 'Tag changed during build.'}
Invoke-Checked $git @('push','--atomic','origin',"$head`:refs/heads/master","refs/tags/$tag`:refs/tags/$tag")
$releaseArgs=@('release','create',$tag,$artifact,$installer,$checksums,'--repo',"github.com/$repo",'--verify-tag','--title',"Harekaze $tag",'--notes-file',$notesPath)
if($tag -match '-(?:rc|beta)\.\d+$'){$releaseArgs+='--prerelease'}
Invoke-Checked $gh $releaseArgs
Write-Host "Published https://github.com/$repo/releases/tag/$tag"
