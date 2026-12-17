param(
 [string]$Game="F:\Steam\steamapps\common\lily's world XD",
 [string]$Loader,
 [switch]$TestProbe
)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
if (!$Loader) {$Loader=Join-Path $root '.private\deps\5.4.23.6'}
$libs=Join-Path $Game "lily's world XD_Data\Managed"
$core=Join-Path $Loader 'BepInEx\core'
$out=Join-Path $root 'out'
[void][IO.Directory]::CreateDirectory($out)
$sdk=dotnet --version
$csc=Join-Path (Split-Path -Parent (Get-Command dotnet.exe).Source) "sdk\$sdk\Roslyn\bincore\csc.dll"
$refs=@('BepInEx.dll','0Harmony.dll') | ForEach-Object { Join-Path $core $_ }
$refs+=@('mscorlib','netstandard','System','System.Core','Assembly-CSharp','UnityEngine','Unity.TextMeshPro','YarnSpinner','YarnSpinner.Unity','UnityEngine.UI','Newtonsoft.Json','Unity.InputSystem') | ForEach-Object { Join-Path $libs "$_.dll" }
$refs+=(Get-ChildItem -LiteralPath $libs -Filter 'UnityEngine.*Module.dll').FullName
$argsCsc=@('/noconfig','/nostdlib+','/target:library','/langversion:latest','/nologo','/optimize+','/deterministic+','/utf8output','/codepage:65001','/warn:4')
foreach($lib in $refs) {
 if(!(Test-Path -LiteralPath $lib)){ throw "Missing reference $lib" }
 $argsCsc+="/reference:$lib"
}
$src=(Get-ChildItem -LiteralPath (Join-Path $root 'src') -Filter '*.cs').FullName
& dotnet $csc @argsCsc "/out:$out\LilyCN.dll" $src
if($LASTEXITCODE){throw 'Plugin build failed'}
if ($TestProbe) {
 $probe=(Get-ChildItem -LiteralPath (Join-Path $root 'qa') -Filter '*.cs').FullName
 & dotnet $csc @argsCsc "/reference:$out\LilyCN.dll" "/out:$out\LilyProbe.dll" $probe
 if($LASTEXITCODE){throw 'QA build failed'}
}
Get-FileHash -LiteralPath "$out\LilyCN.dll" | Select-Object Hash

