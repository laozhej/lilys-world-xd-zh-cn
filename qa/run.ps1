param([string]$Mode='poc',[int]$Timeout=150,[switch]$Windowed)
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
    $source=Join-Path $root 'out'
    $faces=Join-Path $root 'faces'
    $faceNames='LilyCN-Pixel.ttf','LilyCN-Ink.ttf','LilyCN-Pop.ttf','Font-Licenses.txt'
    if($Mode -eq 'proofPrevious2'){
        # Dedicated image comparison only. These older files never count as
        # passing release checks and are never copied to a Steam installation.
        $source=Join-Path $root 'release\LilyCN-1.2.0\payload'
        $faces=$source
        if((Get-FileHash -LiteralPath "$source\LilyCN.dll").Hash -ne '49BB0B7069755606E0063BC20E91F68DD5DCDD7E4C2ADCE018069EE58E958CE7' -or
           (Get-FileHash -LiteralPath "$source\zh-CN.json").Hash -ne 'A355707E81615D236B0BFF8D59C9D5B25E549F77FA578D8017F118DBDFF8A90E'){
            throw 'Expected the previously released 1.2.0 reference'
        }
    }
    Copy-Item -LiteralPath "$source\LilyCN.dll","$source\zh-CN.json" -Destination $dir -Force
    foreach($font in $faceNames){Copy-Item -LiteralPath "$faces\$font" -Destination $dir -Force}
    $payload=[ordered]@{}
    foreach($file in 'LilyCN.dll','zh-CN.json','LilyCN-Pixel.ttf','LilyCN-Ink.ttf','LilyCN-Pop.ttf','Font-Licenses.txt'){
        $payload[$file]=(Get-FileHash -LiteralPath "$dir\$file" -Algorithm SHA256).Hash.ToLowerInvariant()
    }
    $payload | ConvertTo-Json | Set-Content -LiteralPath "$checks\$Mode-payload.json" -Encoding utf8
}
Copy-Item -LiteralPath "$root\out\LilyProbe.dll" -Destination "$test\BepInEx\plugins" -Force
Copy-Item -LiteralPath "$root\out\audit.json" -Destination $checks -Force
if($Mode.StartsWith('feedback')){
    Copy-Item -LiteralPath "$root\qa\feedback2.txt","$root\qa\feedback4.txt" -Destination $checks -Force
}
if($Mode.StartsWith('assist')){
    Copy-Item -LiteralPath "$root\qa\clues2.txt","$root\qa\clues4.txt" -Destination $checks -Force
}
if($Mode.StartsWith('layoutpages')){
    Copy-Item -LiteralPath "$root\qa\pages2.txt","$root\qa\pages4.txt" -Destination $checks -Force
}
Set-Content -LiteralPath "$checks\mode.txt" -Value $Mode -Encoding ascii
# -Windowed is only for real keyboard checks (qa/keys.ps1): batch mode has no window to receive keys.
$batch=if($Windowed){''}else{'-batchmode '}
$style=if($Windowed){'Normal'}else{'Hidden'}
$p=Start-Process -FilePath "$test\lily's world XD.exe" -WorkingDirectory $test -WindowStyle $style -ArgumentList "$batch-screen-fullscreen 0 -screen-width 1280 -screen-height 720 -silent-crashes -logFile checks\$Mode-player.log" -PassThru
"Test PID $($p.Id) $Mode"
if (!$p.WaitForExit($Timeout*1000)){ throw 'Timeout. Check player log.' }
"Exit $($p.ExitCode)"
Copy-Item -LiteralPath "$test\BepInEx\LogOutput.log" -Destination "$checks\$Mode-bep.log" -Force
if($Mode -eq 'proofPrevious2'){
    Copy-Item -LiteralPath "$root\out\LilyCN.dll","$root\out\zh-CN.json" -Destination $dir -Force
    foreach($font in $faceNames){Copy-Item -LiteralPath "$root\faces\$font" -Destination $dir -Force}
}
Get-Content -LiteralPath "$checks\$Mode-bep.log" | Where-Object {$_ -match 'Lily CN|PROBE END|Error  :|Exception|BepInEx 5|\] (boot|en|cn) lang|PASS|FAIL'} | Select-Object -First 70
