[CmdletBinding()]
param(
 [Parameter(Position=0)][ValidateSet('Install','Uninstall','Verify')][string]$Action='Verify',
 [Parameter(Position=1)][string]$GameDir,
 [string]$BackupRoot=(Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'LilyCN\Backups')
)
# PowerShell 5.1 / 7. No elevation, network access or changes to the execution policy.
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$gameName="lily's world XD"
if(!$GameDir){
    if(Test-Path -LiteralPath (Join-Path $PSScriptRoot "$gameName.exe")){$GameDir=$PSScriptRoot}
    else {$GameDir=Read-Host "请输入游戏目录（含 $gameName.exe）"}
}
$GameDir=$GameDir.Trim().Trim('"')
if(!$GameDir){throw '游戏路径为空'}
$root=(Get-Item -LiteralPath $GameDir).FullName.TrimEnd('\')
$BackupRoot=[IO.Path]::GetFullPath($BackupRoot).TrimEnd('\')
if(($BackupRoot+'\').StartsWith(($root+'\'),[StringComparison]::OrdinalIgnoreCase)){throw '备份目录须位于游戏目录之外'}
if(Get-Process -Name $gameName -ErrorAction SilentlyContinue){throw '游戏正在运行，请退出后再操作'}
function Resolve-LilyFile([string]$base,[string]$name){
    if(!$name -or [IO.Path]::IsPathRooted($name) -or $name -match '[:*?]|(^|[\\/])\.\.?([\\/]|$)'){throw "非法相对路径 $name"}
    $file=[IO.Path]::GetFullPath((Join-Path $base $name))
    if(!$file.StartsWith(($base+'\'),[StringComparison]::OrdinalIgnoreCase)){throw "路径越界 $name"}
    for($p=$file;$p.Length -gt $base.Length;$p=[IO.Path]::GetDirectoryName($p)){
        if((Test-Path -LiteralPath $p) -and ((Get-Item -Force -LiteralPath $p).Attributes -band [IO.FileAttributes]::ReparsePoint)){throw "不跟随链接 $p"}
    }
    return $file
}
function Get-LilyHash([string]$file){(Get-FileHash -Algorithm SHA256 -LiteralPath $file).Hash}
function Write-LilyCopy([string]$from,[string]$to){
    [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($to))
    [IO.File]::Copy($from,$to,$false)
}
function Move-LilyFile([string]$from,[string]$to){
    [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($to))
    Move-Item -LiteralPath $from -Destination $to -ErrorAction Stop
}
function Get-LilyFiles([string]$dir){
    foreach($e in Get-ChildItem -LiteralPath $dir -Force){
        if($e.Attributes -band [IO.FileAttributes]::ReparsePoint){throw "请先检查目录链接 $($e.FullName)"}
        if($e.PSIsContainer){Get-LilyFiles $e.FullName}else{$e}
    }
}
$exe=Resolve-LilyFile $root "$gameName.exe"
$assembly=Resolve-LilyFile $root "$($gameName)_Data\Managed\Assembly-CSharp.dll"
$dest='BepInEx\plugins\LilyCN'
$marker=Resolve-LilyFile $root "$dest\install.json"
$pkg=Join-Path $PSScriptRoot 'payload'
$loader='BepInEx_win_x64_5.4.23.6.zip'
$approved='6C57A714A892EFB4E9E1FEF63D608A3391F30EC984031C465404E4EE381A0755'
if(!(Test-Path -LiteralPath $exe -PathType Leaf)){throw "找不到 $exe"}
if($Action -ne 'Uninstall' -and ((Get-LilyHash $assembly) -ne 'D38DA087E123EC5F636F12F1F8B5039828C7D0386DAB69ECAC72E6BA5DA19657' -or (Get-LilyHash $exe) -ne '8FFABC052B5927237F99E51917335C614CCC4380CA6F7495907DBAD1989D1941')){
    throw '游戏版本与已测试的 Windows Mono 2.0 不一致，未写入补丁'
}
$pref='I2 Language_h3293684300'
$company=(Get-Content -LiteralPath (Resolve-LilyFile $root "$($gameName)_Data\app.info") -Encoding UTF8 -TotalCount 1)
if($company -notin @('SonderingEmily','LilyCN_Test_02')){throw '未识别的 Unity 公司名，拒绝读取存档'}
$reg="Software\$company\$gameName"
$subkey=[Microsoft.Win32.Registry]::CurrentUser.OpenSubKey($reg)
$oldPref=$null
if($subkey){
    if($subkey.GetValueNames() -contains $pref){
        if($subkey.GetValueKind($pref) -ne [Microsoft.Win32.RegistryValueKind]::Binary){throw '语言设置的存储格式不符合预期'}
        $oldPref=[Convert]::ToBase64String($subkey.GetValue($pref))
    }
    $subkey.Close()
}
if($Action -eq 'Install'){
    if(Test-Path -LiteralPath $marker){throw '已有本补丁的安装记录，请先卸载旧版'}
    if(Test-Path -LiteralPath (Join-Path $root $dest)){
        if(@(Get-ChildItem -LiteralPath (Join-Path $root $dest) -Force | Where-Object {$_.Name -ne 'plain-fonts.txt'}).Count){throw 'LilyCN 目录非空，不覆盖已有文件'}
    }
    $cores=Resolve-LilyFile $root 'BepInEx\core\BepInEx.dll'
    $newLoader=!(Test-Path -LiteralPath $cores)
    $archive=Join-Path $pkg $loader
    if($newLoader){
        foreach($file in 'winhttp.dll','doorstop_config.ini','.doorstop_version','BepInEx\core'){
            $f=Resolve-LilyFile $root $file
            if((Test-Path -LiteralPath $f -PathType Leaf) -or ((Test-Path -LiteralPath $f -PathType Container) -and @(Get-ChildItem -LiteralPath $f -Force).Count)){throw "已有加载器文件 $file，拒绝覆盖"}
        }
        if((Get-LilyHash $archive) -ne $approved){throw 'BepInEx 压缩包校验失败'}
    }else{
        $version=[Reflection.AssemblyName]::GetAssemblyName($cores).Version
        if($version.Major -ne 5 -or $version.Minor -ne 4 -or !(Test-Path -LiteralPath (Resolve-LilyFile $root 'BepInEx\core\0Harmony.dll'))){throw "现有加载器版本不兼容 $version"}
        Write-Host "沿用原有 BepInEx $version"
    }
    $bundle=Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $pkg 'hashes.json') | ConvertFrom-Json
    $files=@()
    foreach($file in 'LilyCN.dll','zh-CN.json','LilyCN-Pixel.ttf','LilyCN-Ink.ttf','LilyCN-Pop.ttf','Font-Licenses.txt'){
        $src=Join-Path $pkg $file
        if((Get-LilyHash $src) -ne $bundle.$file){throw "补丁文件校验失败 $file"}
        $files+=@([pscustomobject]@{from=$src; rel="$dest\$file";sha=$bundle.$file})
    }
    $backup=Join-Path $BackupRoot ((Get-Date -Format 'yyyyMMdd-HHmmss-')+[Guid]::NewGuid().ToString('N').Substring(0,8))
    Write-Host "备份并校验游戏目录、存档和偏好到 $backup"
    [void][IO.Directory]::CreateDirectory($backup)
    if($newLoader){
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        [IO.Compression.ZipFile]::ExtractToDirectory($archive,"$backup\loader")
        foreach($entry in Get-LilyFiles "$backup\loader"){
            $rel=$entry.FullName.Substring("$backup\loader".Length+1)
            if($rel -eq 'changelog.txt'){continue}
            if($rel -notmatch '^(winhttp\.dll|doorstop_config\.ini|\.doorstop_version|BepInEx\\core\\[^\\]+)$'){throw "未识别的加载器文件 $rel"}
            $files+=@([pscustomobject]@{from=$entry.FullName;rel=$rel;sha=(Get-LilyHash $entry.FullName)})
        }
    }
    foreach($file in $files){if(Test-Path -LiteralPath (Resolve-LilyFile $root $file.rel)){throw "目标已存在 $($file.rel)"}}
    $baseline=foreach($f in Get-LilyFiles $root){
        $rel=$f.FullName.Substring($root.Length+1)
        $to=Join-Path "$backup\game" $rel
        Write-LilyCopy $f.FullName $to
        $hash=Get-LilyHash $f.FullName
        if($hash -ne (Get-LilyHash $to)){throw "备份校验失败 $rel"}
        [pscustomobject]@{name=$rel;sha=$hash}
    }
    $baseline | Export-Csv -Encoding UTF8 -NoTypeInformation -LiteralPath "$backup\baseline.csv"
    $saves=Join-Path ([Environment]::GetFolderPath('UserProfile')) "AppData\LocalLow\$company\$gameName"
    if(Test-Path -LiteralPath $saves){
        foreach($f in Get-LilyFiles $saves){
            $to=Join-Path "$backup\save" $f.FullName.Substring($saves.Length+1)
            Write-LilyCopy $f.FullName $to
            if((Get-LilyHash $f.FullName) -ne (Get-LilyHash $to)){throw '存档备份校验失败'}
        }
    }
    if(Test-Path -LiteralPath "HKCU:\$reg"){
        & reg.exe export "HKCU\$reg" "$backup\preferences.reg" | Out-Null
        if($LASTEXITCODE){throw '注册表备份失败'}
    }
    $info=[pscustomobject]@{schema=1;root=$root;backup=$backup;newLoader=$newLoader;language=$oldPref;files=@($files|Select-Object rel,sha)}
    $info | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath "$backup\install.json" -Encoding UTF8
    $added=@()
    try{
        foreach($file in $files){
            $path=Resolve-LilyFile $root $file.rel
            Write-LilyCopy $file.from $path
            $added+=$file
            if((Get-LilyHash $path) -ne $file.sha){throw "写入校验失败 $path"}
        }
        Write-LilyCopy "$backup\install.json" $marker
    }catch{
        foreach($file in $added){
            $path=Resolve-LilyFile $root $file.rel
            if(Test-Path -LiteralPath $path){Move-LilyFile $path (Join-Path "$backup\incomplete" $file.rel)}
        }
        throw
    }
    Write-Host '已完成文件安装。请从 Steam 启动并检查语言按钮。'
    return
}
if(!(Test-Path -LiteralPath $marker)){throw '未发现本安装器的安装记录，未修改文件'}
$info=Get-Content -LiteralPath $marker -Encoding UTF8 -Raw | ConvertFrom-Json
if($info.schema -ne 1 -or $info.root -ne $root){throw '安装记录和当前目录不匹配'}
if(!(Test-Path -LiteralPath $info.backup -PathType Container)){throw '备份目录缺失，保留现有安装，请按说明手动回滚'}
$backup=[IO.Path]::GetFullPath($info.backup)
if(!$backup.StartsWith(($BackupRoot+'\'),[StringComparison]::OrdinalIgnoreCase) -or (Get-LilyHash $marker) -ne (Get-LilyHash "$backup\install.json")){throw '请检查备份位置和安装记录'}
foreach($file in $info.files){
    if($file.rel -notmatch '^(BepInEx\\plugins\\LilyCN\\(LilyCN\.dll|zh-CN\.json|LilyCN-(Pixel|Ink|Pop)\.ttf|Font-Licenses\.txt)|winhttp\.dll|doorstop_config\.ini|\.doorstop_version|BepInEx\\core\\[^\\]+)$'){throw '非预期安装路径'}
    $path=Resolve-LilyFile $root $file.rel
    if(Test-Path -LiteralPath $path){
        if((Get-LilyHash $path) -ne $file.sha){throw "发现手动更改的补丁文件，先移走该文件或恢复对应版本 $path"}
    }elseif($Action -eq 'Verify'){throw "缺少 $path"}
}
if($Action -eq 'Verify'){Write-Host "已核验安装文件。备份 $backup";return}
$keepLoader=$false
if($info.newLoader){
    foreach($d in 'plugins','patchers'){
        $from=Resolve-LilyFile $root "BepInEx\$d"
        if(Test-Path -LiteralPath $from){
            foreach($file in Get-LilyFiles $from){
                if($file.Extension -eq '.dll' -and $file.FullName -ne "$root\$dest\LilyCN.dll"){$keepLoader=$true}
            }
        }
    }
}
$removed="$backup\removed"
if($info.newLoader -and !$keepLoader){
    foreach($runtimeFile in 'BepInEx\LogOutput.log','BepInEx\config\BepInEx.cfg','BepInEx\cache\chainloader_typeloader.dat','BepInEx\cache\harmony_interop_cache.dat'){
        $runtimePath=Resolve-LilyFile $root $runtimeFile
        $original=Resolve-LilyFile "$backup\game" $runtimeFile
        if((Test-Path -LiteralPath $runtimePath -PathType Leaf) -and !(Test-Path -LiteralPath $original)){
            Move-LilyFile $runtimePath (Resolve-LilyFile $removed $runtimeFile)
        }
    }
}
foreach($file in $info.files){
    if($keepLoader -and $file.rel -notlike "$dest\*"){continue}
    $path=Resolve-LilyFile $root $file.rel
    if(Test-Path -LiteralPath $path){Move-LilyFile $path (Resolve-LilyFile $removed $file.rel)}
}
if($info.language -ne $oldPref -and $oldPref -and [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($oldPref)).TrimEnd([char]0) -in @('Chinese (Simplified)','English (United States)')){
    $key=[Microsoft.Win32.Registry]::CurrentUser.OpenSubKey($reg,$true)
    if($key){
        try{
            if($info.language){$key.SetValue($pref,[Convert]::FromBase64String($info.language),[Microsoft.Win32.RegistryValueKind]::Binary)}
            else{$key.DeleteValue($pref,$false)}
        }finally{$key.Close()}
    }
}
Move-LilyFile $marker "$removed\install.json"
if($keepLoader){Write-Host '检测到其他插件，已保留加载器'}
Write-Host "已卸载。存档未回退，已移出的文件保存在 $removed"

