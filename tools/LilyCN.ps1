[CmdletBinding()]
param(
 [Parameter(Position=0)][ValidateSet('Install','Uninstall','Verify','Update','UndoUpdate')][string]$Action='Verify',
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
function Write-LilySnapshot([string]$backup){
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
    Write-LilySnapshot $backup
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
    }elseif($Action -ne 'Uninstall'){throw "缺少 $path"}
}
if($Action -eq 'Verify'){Write-Host "已核验安装文件。备份 $backup";return}

# Update changes only the six managed plugin files and the local receipt.
# Keep the initial backup and its receipt immutable. Persist both snapshots.
$initial=$backup
if($info.PSObject.Properties.Name -contains 'previousBackup' -and $info.previousBackup){
    $reference=$info.previousBackup
    # Further upgrades retain the first snapshot. Undo always needs the preceding one.
    if($Action -ne 'UndoUpdate' -and $info.PSObject.Properties.Name -contains 'initialBackup' -and $info.initialBackup){
        $reference=$info.initialBackup
    }
    $initial=[IO.Path]::GetFullPath($reference)
    if([IO.Path]::GetDirectoryName($initial) -ne $BackupRoot -or $initial -eq $backup){throw '原安装记录路径不正确'}
}
if($Action -in @('Update','UndoUpdate')){
    $undo=$Action -eq 'UndoUpdate'
    $names=@('LilyCN.dll','zh-CN.json','LilyCN-Pixel.ttf','LilyCN-Ink.ttf','LilyCN-Pop.ttf','Font-Licenses.txt')
    $current=@($info.files | Where-Object {$_.rel -like "$dest\*"})
    if($current.Count -ne $names.Count){throw '旧版文件清单不兼容。请按说明卸载旧版后安装。'}
    if($undo){
        if($initial -eq $backup){throw '没有可撤销的就地升级'}
        $receipt=Resolve-LilyFile "$backup\game" "$dest\install.json"
        if((Get-LilyHash $receipt) -ne (Get-LilyHash "$initial\install.json")){throw '原版安装记录不匹配'}
        $old=Get-Content -LiteralPath $receipt -Encoding UTF8 -Raw | ConvertFrom-Json
        if($old.root -ne $root -or $old.backup -ne $initial){throw '原安装路径不匹配'}
    }else{
        $supported=@(
            '50828311EA1FC5322AC8FA55EDBDBD9F7E50AC106411AC2B560B85A01062607D' # 0.1.1 (original label 1.1.0)
            '49BB0B7069755606E0063BC20E91F68DD5DCDD7E4C2ADCE018069EE58E958CE7' # 0.2.0 (original label 1.2.0)
            '7BCB91B2186E62327B848B1435566D6F4C938C1AEFFB135545C5E395932A7F91' # 1.2.1
            'E9F2EBF5ACDCA6902599F0EBDC72AF9BD01E29BBD40A7D4330BD10CB80FF3B05' # 1.2.2
            '824F7F2C8619E926BD5E850F51C041E9FA7F58AC3631F523244262BFD11BCCF0' # 0.2.1
            '8E5F63EBECD9A5E748D96D38EA8BD67FAB7EDBAD49D718155BF7D897D3D30EEC' # 0.2.2
            '49BDC4CAF287C373441B4BA93ABBCAF483EF537DA02F596BD1E2E67E35FB293C' # 0.3.0
            '5B173E9D755A61C224CF6F49A8067147984FFA9D116EA7F9ED7B1A448E6B0CC2' # 0.3.1
        )
        if((Get-LilyHash "$root\$dest\LilyCN.dll") -notin $supported){
            throw '仅支持从未改动的 0.1.1（原标 1.1.0）、0.2.0（原标 1.2.0）、0.2.1、0.2.2、0.3.0、0.3.1 或内测版 1.2.1、1.2.2 更新到 0.4.0。请检查安装版本。'
        }
        $bundle=Get-Content -LiteralPath "$pkg\hashes.json" -Encoding UTF8 -Raw | ConvertFrom-Json
    }
    $changes=@()
    foreach($name in $names){
        $relative="$dest\$name"
        $record=@($current | Where-Object {$_.rel -eq $relative})
        if($record.Count -ne 1){throw "安装记录异常 $name"}
        if($undo){
            $source=Resolve-LilyFile "$backup\game" $relative
            $hash=($old.files | Where-Object {$_.rel -eq $relative}).sha
        }else{
            $source=Join-Path $pkg $name
            $hash=$bundle.$name
        }
        if((Get-LilyHash $source) -ne $hash){throw "升级文件校验失败 $name"}
        $changes+=[pscustomobject]@{path=(Resolve-LilyFile $root $relative);src=$source;sha=$hash;before=$record[0].sha}
        $record[0].sha=$hash
    }
    if(!$undo){
        $snap=Join-Path $BackupRoot ((Get-Date -Format 'yyyyMMdd-HHmmss-')+[Guid]::NewGuid().ToString('N').Substring(0,8)+'-before-0.4.0')
        Write-Host "正在备份并核验当前游戏、补丁、存档及偏好到 $snap"
        [void][IO.Directory]::CreateDirectory($snap)
        Write-LilySnapshot $snap
        if((Get-LilyHash "$snap\game\$dest\install.json") -ne (Get-LilyHash $marker)){throw '旧版安装记录备份校验失败'}
        if($initial -ne $backup){
            $info | Add-Member -NotePropertyName initialBackup -NotePropertyValue $initial -Force
        }
        $info | Add-Member -NotePropertyName previousBackup -NotePropertyValue $backup -Force
        $info.backup=$snap
        $receipt=Join-Path $snap 'install.json'
        $info | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $receipt -Encoding UTF8
    }
    $changes+=[pscustomobject]@{path=$marker;src=$receipt;sha=(Get-LilyHash $receipt);before=(Get-LilyHash "$backup\install.json")}
    $tag=[guid]::NewGuid().ToString('N')
    $done=@()
    $staged=@()
    try{
        foreach($c in $changes){
            $tmp=$c.path+".$tag.new"
            Write-LilyCopy $c.src $tmp
            $staged+=$tmp
            if((Get-LilyHash $tmp) -ne $c.sha){throw '暂存文件校验失败'}
        }
        if(Get-Process -Name $gameName -ErrorAction SilentlyContinue){throw '游戏已启动，取消更新'}
        foreach($c in $changes){
            if((Get-LilyHash $c.path) -ne $c.before){throw '发现并发修改，停止更新'}
            [IO.File]::Replace($c.path+".$tag.new",$c.path,$c.path+".$tag.old")
            $done+=$c
            if((Get-LilyHash $c.path) -ne $c.sha){throw "写入校验失败 $($c.path)"}
        }
    }catch{
        $problem=$_
        foreach($c in $done){
            $undoPath=$c.path+".$tag.old"
            if((Get-LilyHash $undoPath) -eq $c.before){[IO.File]::Copy($undoPath,$c.path,$true)}
        }
        throw $problem
    }finally{
        foreach($tmp in $staged){if(Test-Path -LiteralPath $tmp){Remove-Item -LiteralPath $tmp}}
    }
    foreach($c in $done){
        $f=$c.path+".$tag.old"
        if((Get-LilyHash $f) -eq $c.before){Remove-Item -LiteralPath $f}
    }
    if($undo){Write-Host "已撤销升级，恢复旧版补丁。备份仍保留在 $backup"}
    else{Write-Host "已更新至 0.4.0。原安装备份保留，升级前快照为 $snap"}
    return
}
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
        $original=Resolve-LilyFile "$initial\game" $runtimeFile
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

