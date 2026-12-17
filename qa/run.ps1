param([string]$Mode='poc')
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$test=Join-Path $root '.private\test\game'
if((Get-Content -LiteralPath (Join-Path $test "lily's world XD_Data\app.info"))[0] -ne 'LilyCN_Test_02'){throw 'Refusing unisolated launch'}
if(Get-Process -Name "lily's world XD" -ErrorAction SilentlyContinue){throw 'Game is already running'}
$sandboxSaves=Join-Path ([Environment]::GetFolderPath('UserProfile')) "AppData\LocalLow\LilyCN_Test_02\lily's world XD\Saves"
if(Test-Path -LiteralPath $sandboxSaves){
    $folder=Get-Item -LiteralPath $sandboxSaves
    $parent=$folder.Parent
    if($folder.FullName -ne $sandboxSaves -or $parent.Parent.Name -ne 'LilyCN_Test_02' -or $folder.LinkType -or $parent.LinkType -or $parent.Parent.LinkType){throw 'Invalid QA save directory'}
    $archive=Join-Path $parent.FullName ('QA-Archive-'+[Guid]::NewGuid().ToString('N'))
    if([IO.Path]::GetDirectoryName($archive) -ne $parent.FullName){throw 'Unsafe QA archive path'}
    Move-Item -LiteralPath $folder.FullName -Destination $archive
}
$dir=Join-Path $test 'BepInEx\plugins\LilyCN'
$checks=Join-Path $test 'checks'
[void][IO.Directory]::CreateDirectory($dir)
[void][IO.Directory]::CreateDirectory($checks)
if($Mode.StartsWith('stock')){
    foreach($n in 'LilyCN.dll','zh-CN.json'){
        if(Test-Path -LiteralPath "$dir\$n"){Move-Item -LiteralPath "$dir\$n" -Destination (Join-Path $checks ($Mode+'-inactive-'+$n+'.bak'))}
    }
}else{
    Copy-Item -LiteralPath "$root\out\LilyCN.dll","$root\out\zh-CN.json" -Destination $dir -Force
    Copy-Item -LiteralPath "$root\faces\LilyCN-Pixel.ttf","$root\faces\LilyCN-Ink.ttf","$root\faces\LilyCN-Pop.ttf","$root\faces\Font-Licenses.txt" -Destination $dir -Force
}
Copy-Item -LiteralPath "$root\out\LilyProbe.dll" -Destination "$test\BepInEx\plugins" -Force
Copy-Item -LiteralPath "$root\out\audit.json" -Destination $checks -Force
if($Mode.StartsWith('layoutpages')){
    Copy-Item -LiteralPath "$root\qa\pages2.txt","$root\qa\pages4.txt" -Destination $checks -Force
}
Set-Content -LiteralPath "$checks\mode.txt" -Value $Mode -Encoding ascii
$p=Start-Process -FilePath "$test\lily's world XD.exe" -WorkingDirectory $test -WindowStyle Hidden -ArgumentList "-batchmode -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -silent-crashes -logFile checks\$Mode-player.log" -PassThru
"Test PID $($p.Id) $Mode"
if (!$p.WaitForExit(150000)){ throw 'Timeout. Check player log.' }
"Exit $($p.ExitCode)"
Copy-Item -LiteralPath "$test\BepInEx\LogOutput.log" -Destination "$checks\$Mode-bep.log" -Force
Get-Content -LiteralPath "$checks\$Mode-bep.log" | Where-Object {$_ -match 'Lily CN|PROBE END|Error  :|Exception|BepInEx 5|\] (boot|en|cn) lang|PASS|FAIL'} | Select-Object -First 70
