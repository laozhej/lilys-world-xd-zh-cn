# Compile the portable Mono plugin using the matching Windows 2.0 managed API.
# Swift, lipo and codesign still run on macOS. Never distribute the reference DLLs.
param(
    [Parameter(Mandatory)][string]$Managed,
    [Parameter(Mandatory)][string]$LoaderZip,
    # Also build the private QA probe. It never ships.
    [switch]$TestProbe
)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$out=Join-Path $root 'out/mac'
$managedDir=(Get-Item -LiteralPath $Managed).FullName
if((Get-FileHash -LiteralPath "$managedDir/Assembly-CSharp.dll").Hash -ne 'D38DA087E123EC5F636F12F1F8B5039828C7D0386DAB69ECAC72E6BA5DA19657'){
    throw 'Expected the verified Windows Mono 2.0 API'
}
if((Get-FileHash -LiteralPath $LoaderZip).Hash -ne 'FC30E035972C71E0DB569098C6A34A6FE61DA146A887F94FBFAF4EB6C106150F'){
    throw 'Expected the BepInEx 793 Mono macOS archive'
}
$loader=Join-Path $out 'loader-793'
Expand-Archive -LiteralPath $LoaderZip -DestinationPath $loader -Force
$refs=foreach($name in 'BepInEx.Core','BepInEx.Unity.Mono','0Harmony'){"$loader/BepInEx/core/$name.dll"}
$refs+=foreach($name in 'mscorlib','netstandard','System','System.Core','Assembly-CSharp','UnityEngine','Unity.TextMeshPro','YarnSpinner','YarnSpinner.Unity','UnityEngine.UI','Newtonsoft.Json','Unity.InputSystem'){"$managedDir/$name.dll"}
$refs+=(Get-ChildItem -LiteralPath $managedDir -Filter 'UnityEngine.*Module.dll' | Sort-Object Name).FullName
$sdk=dotnet --version
$compiler=Join-Path (Split-Path -Parent (Get-Command dotnet.exe).Source) "sdk/$sdk/Roslyn/bincore/csc.dll"
$flags=@('/noconfig','/nostdlib+','/target:library','/langversion:latest','/nologo','/optimize+','/deterministic+','/utf8output','/codepage:65001','/warn:4','/define:LILY_MAC',"/pathmap:$root=/src")
foreach($file in $refs){$flags+="/reference:$file"}
$source=(Get-ChildItem -LiteralPath "$root/src","$root/macos/src" -Filter '*.cs').FullName
& dotnet $compiler @flags "/out:$out/LilyCN.dll" $source
if($LASTEXITCODE){throw 'Mac Mono plugin build failed'}
if($TestProbe){
    $probe=(Get-ChildItem -LiteralPath "$root/qa" -Filter '*.cs').FullName+"$root/macos/tests/MacProbe.cs"
    & dotnet $compiler @flags "/reference:$out/LilyCN.dll" "/out:$out/LilyProbe.dll" $probe
    if($LASTEXITCODE){throw 'Mac QA probe build failed'}
}
Get-FileHash -LiteralPath "$out/LilyCN.dll" | Select-Object Hash
