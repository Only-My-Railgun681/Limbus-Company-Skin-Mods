#requires -Version 5.1
[CmdletBinding()]
param(
    [ValidateSet('check','install','uninstall')][string]$Action='check',
    [string]$GameDir,
    [string]$CacheDir
)
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
$utf8=[Text.UTF8Encoding]::new($false)
$manifestHash='A3B311AFC254E94908864B8BC25AE2A9CF07DF7608A200C6603B02C5A3EB085D'
$runtimeHash='eef843cd292fa98e38bcc1b405831264513c35e1dfd66ecec66a9bb254201477'

function ClosedGame {
    if(Get-Process -Name LimbusCompany -ErrorAction SilentlyContinue){throw '请先正常退出游戏。'}
}
function AssertSafePath([string]$path){
    $path=[IO.Path]::GetFullPath($path)
    if($path -notmatch '^[A-Za-z]:\\' -or $path.Substring(2).Contains(':')){throw "需要本地磁盘路径 $path"}
    while($path){
        try{
            $attrs=[IO.File]::GetAttributes($path)
            if(($attrs -band [IO.FileAttributes]::ReparsePoint) -ne 0){throw "拒绝链接或重解析点 $path"}
        }catch [IO.FileNotFoundException]{}catch [IO.DirectoryNotFoundException]{}
        $path=[IO.Path]::GetDirectoryName($path)
    }
}
function JoinSafe([string]$base,[string]$rel){
    if(!$rel -or $rel -match '[:/]|(^|\\)\.{1,2}(\\|$)|^\\'){throw "无效相对路径 $rel"}
    $file=[IO.Path]::GetFullPath([IO.Path]::Combine($base,$rel))
    if(!$file.StartsWith($base.TrimEnd('\')+'\',[StringComparison]::OrdinalIgnoreCase)){throw "路径越界 $file"}
    AssertSafePath $file
    return $file
}
function CheckFile([string]$path,[string]$hash){
    AssertSafePath $path
    if(![IO.File]::Exists($path) -or (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -ne $hash){
        throw "文件缺失、已修改或版本不符，停止操作 $path"
    }
}
function ReadPinned([string]$file,[string]$hash){
    CheckFile $file $hash
    return ([IO.File]::ReadAllText($file,$utf8)|ConvertFrom-Json)
}
function FindGame {
    if($GameDir){return $GameDir}
    $client=Get-ItemProperty -Path 'HKCU:\Software\Valve\Steam' -Name SteamPath -ErrorAction SilentlyContinue
    if($client){
        $vdf=Join-Path $client.SteamPath 'steamapps\libraryfolders.vdf'
        if([IO.File]::Exists($vdf)){
            foreach($m in [regex]::Matches([IO.File]::ReadAllText($vdf),'"path"\s+"([^"]+)"')){
                $candidate=Join-Path ($m.Groups[1].Value.Replace('\\','\')) 'steamapps\common\Limbus Company'
                if([IO.File]::Exists("$candidate\LimbusCompany.exe")){return $candidate}
            }
        }
    }
    return (Read-Host '输入 Limbus Company 游戏目录').Trim('"')
}
function ResolveIniPath([string]$value){
    $value=$value.Trim().Trim('"')
    if(!$value){return $null}
    if([IO.Path]::IsPathRooted($value)){
        AssertSafePath $value
        return $value
    }
    return (JoinSafe $root ($value -replace '/','\'))
}
function CheckDoorstopConfig {
    $ini=JoinSafe $root 'doorstop_config.ini'
    if(![IO.File]::Exists($ini)){throw '缺少 doorstop_config.ini，现有加载器无法启动。'}
    $section=''
    $general=@{}
    $il2cpp=@{}
    foreach($line in [IO.File]::ReadAllLines($ini,$utf8)){
        $s=$line.Trim()
        if(!$s -or $s.StartsWith('#') -or $s.StartsWith(';')){continue}
        if($s -match '^\[([^\]]+)\]$'){$section=$Matches[1].Trim().ToLowerInvariant();continue}
        $eq=$s.IndexOf('=')
        if($eq -lt 1){continue}
        $k=$s.Substring(0,$eq).Trim().ToLowerInvariant()
        $v=$s.Substring($eq+1).Trim()
        if($section -eq 'general'){$general[$k]=$v}
        elseif($section -eq 'il2cpp'){$il2cpp[$k]=$v}
    }
    $enabled=$general['enabled']
    if(!$enabled -or $enabled.Trim().ToLowerInvariant() -ne 'true'){
        throw '现有加载器未启用（doorstop_config.ini 中 [General] enabled 不是 true），模组不会加载。'
    }
    $targetAsm=$general['target_assembly']
    $targetPath=ResolveIniPath $targetAsm
    if(!$targetPath -or ![IO.File]::Exists($targetPath)){
        throw 'doorstop_config.ini 中的 target_assembly 无效或文件缺失，现有加载器无法启动。'
    }
    if($il2cpp.ContainsKey('coreclr_path') -and $il2cpp['coreclr_path'].Trim()){
        $clrPath=ResolveIniPath $il2cpp['coreclr_path']
        if(!$clrPath -or ![IO.File]::Exists($clrPath)){
            throw 'doorstop_config.ini 中的 coreclr_path 缺失，现有加载器无法启动。'
        }
    }
}
function CheckRuntime {
    $entry=JoinSafe $root 'winhttp.dll'
    if(Test-Path -LiteralPath $entry){
        foreach($item in $runtime){
            if($item.critical){CheckFile (JoinSafe $root $item.rel) $item.hash}
        }
        CheckDoorstopConfig
        Write-Host '已核对现有加载器关键组件与启用状态，完整保留加载器与配置。'
        return $false
    }
    foreach($name in 'BepInEx','dotnet','.doorstop_version','doorstop_config.ini','MelonLoader','Bari10414.Backup\installed.json','FutureSinclair.Backup\installed.json'){
        if(Test-Path -LiteralPath (JoinSafe $root $name)){throw "检测到其他或残缺加载器，未覆盖 $name"}
    }
    if($installed){throw '已安装记录与加载器状态不符。'}
    foreach($item in $runtime){CheckFile (JoinSafe $loader $item.rel) $item.hash}
    Write-Host '检测到裸游戏，安装时会加入配套加载器。'
    return $true
}
function GetPluginFiles([string]$folder){
    AssertSafePath $folder
    foreach($entry in (Get-ChildItem -LiteralPath $folder -Force)){
        if(($entry.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0){throw "插件目录含重解析点 $($entry.FullName)"}
        if($entry.PSIsContainer){GetPluginFiles $entry.FullName}
        elseif($entry.Extension -eq '.dll'){$entry}
    }
}
function InspectPlugins {
    $legacy='v220','v2201','v222_ui','v2221_ui','v221','v2211','v2212','v222_voice','v2221_voice','v2222_voice','v2223_voice','v2224_voice','v2225_voice'
    foreach($name in $legacy){
        foreach($base in $plug,$plugins){
            if(Test-Path -LiteralPath (JoinSafe $base $name)){throw "检测到旧版分装 $name，请先使用对应版本卸载器。"}
        }
    }
    if(Test-Path -LiteralPath (JoinSafe $root 'FutureSinclair.Backup\installed.json')){throw '检测到旧版 FutureSinclair 安装记录，请先使用旧版卸载器卸载。'}
    if(Test-Path -LiteralPath (JoinSafe $plugins 'FutureSinclair')){throw '检测到旧版 FutureSinclair 插件目录，请先使用旧版卸载器卸载。'}
    if(![IO.Directory]::Exists($plugins)){return}
    $cecil=JoinSafe $loader 'BepInEx\core\Mono.Cecil.dll'
    CheckFile $cecil '769A59793D4B8885BBBFBC5AEE8F57A0D4E34D275C56C60C03994309B87F67E9'
    Add-Type -LiteralPath $cecil
    $names=@($manifest.plugins | Where-Object {$_.file.EndsWith('.dll')} | ForEach-Object {[IO.Path]::GetFileNameWithoutExtension($_.file)})
    foreach($file in (GetPluginFiles $plugins)){
        if($installed -and $file.DirectoryName -eq $plug -and $file.BaseName -in $names){continue}
        if($file.BaseName -in $names -or $file.BaseName -like 'CertainSinclair*' -or $file.BaseName -like 'FutureSinclair*'){throw "旧散装或重复插件，请先卸载 $($file.FullName)"}
        $asm=$null
        try{
            try{$asm=[Mono.Cecil.AssemblyDefinition]::ReadAssembly($file.FullName)}
            catch [BadImageFormatException]{Write-Warning "非托管文件，未加载 $($file.FullName)";continue}
            if($asm.Name.Name -in $names){throw "程序集名称冲突 $($file.FullName)"}
            foreach($type in $asm.MainModule.GetTypes()){
                foreach($attr in $type.CustomAttributes){
                    if($attr.AttributeType.FullName -ne 'BepInEx.BepInPlugin'){continue}
                    $guid=[string]$attr.ConstructorArguments[0].Value
                    if($guid -like 'local.certainsinclair.*' -or $guid -like 'local.futuresinclair.*'){throw "插件标识冲突 $guid $($file.FullName)"}
                }
            }
            # Known peers may share UI and voice entry points. Real duplicates still block.
            $peer=$file.FullName.Substring($plugins.Length+1).Split('\')[0]
            if($peer -in 'Bari10414','PurpleTear_10415','PurpleTear10415'){continue}
            if($asm.Name.Name -match '11018|Sinclair'){Write-Warning "请核对外观兼容性 $($file.FullName)"}
        }finally{if($null -ne $asm){$asm.Dispose()}}
    }
}
function CheckState {
    foreach($a in $manifest.assets){
        $file=JoinSafe $cache $a.rel
        if($installed){
            CheckFile $file $a.new
            CheckFile (JoinSafe $backup $a.file) $a.old
        }else{CheckFile $file $a.old}
        if($Action -ne 'uninstall'){CheckFile (JoinSafe $data $a.file) $a.new}
    }
    foreach($item in $manifest.plugins){
        $path=JoinSafe $plug $item.file
        if($installed){
            if($Action -eq 'uninstall' -and $item.file -ceq 'Voice\mapping.json' -and [IO.File]::Exists($path)){
                AssertSafePath $path
            }else{CheckFile $path $item.hash}
        }
        elseif(Test-Path -LiteralPath $path){throw "插件文件已存在 $path"}
        if($Action -ne 'uninstall'){CheckFile (JoinSafe $data $item.file) $item.hash}
    }
}

# Each published path is either a same-volume rename or File.Replace.
# Keep undo files beside their cache entries until the installation record commits.
function MakeFolder([string]$dir){
    AssertSafePath $dir
    if([IO.Directory]::Exists($dir)){return}
    [void][IO.Directory]::CreateDirectory($dir)
    [void]$createdDirs.Add($dir)
}
function StageCopy([string]$src,[string]$dst,[string]$sha){
    CheckFile $src $sha
    AssertSafePath $dst
    MakeFolder ([IO.Path]::GetDirectoryName($dst))
    [IO.File]::Copy($src,$dst,$false)
    [void]$temps.Add($dst)
    CheckFile $dst $sha
}
function MoveEntry([string]$src,[string]$dst){
    AssertSafePath $src
    AssertSafePath $dst
    if(Test-Path -LiteralPath $dst){throw "目标已存在 $dst"}
    if([IO.Directory]::Exists($src)){[IO.Directory]::Move($src,$dst)}
    else{[IO.File]::Move($src,$dst)}
}
function PublishEntry([string]$src,[string]$dst){
    ClosedGame
    MakeFolder ([IO.Path]::GetDirectoryName($dst))
    MoveEntry $src $dst
    [void]$journal.Add([pscustomobject]@{kind='move';src=$src;dst=$dst})
}
function SwapCache($entry){
    ClosedGame
    CheckFile $entry.file $entry.before
    CheckFile $entry.temp $entry.after
    AssertSafePath $entry.undo
    if(Test-Path -LiteralPath $entry.undo){throw "回滚文件已存在 $($entry.undo)"}
    [IO.File]::Replace($entry.temp,$entry.file,$entry.undo)
    [void]$journal.Add($entry)
    [void]$temps.Add($entry.undo)
    CheckFile $entry.undo $entry.before
    CheckFile $entry.file $entry.after
}
function UndoChanges {
    $complete=$true
    for($i=$journal.Count-1;$i -ge 0;--$i){
        $op=$journal[$i]
        try{
            if($op.kind -eq 'move'){MoveEntry $op.dst $op.src}
            else{
                CheckFile $op.file $op.after
                CheckFile $op.undo $op.before
                [IO.File]::Replace($op.undo,$op.file,$op.temp)
                CheckFile $op.file $op.before
            }
        }catch{
            $complete=$false
            Write-Warning "需要人工处理，已保留回滚文件。$_"
        }
    }
    return $complete
}
function CleanEmpty([string]$folder){
    try{
        AssertSafePath $folder
        if([IO.Directory]::Exists($folder) -and [IO.Directory]::GetFileSystemEntries($folder).Length -eq 0){
            [IO.Directory]::Delete($folder,$false)
        }
    }catch{Write-Warning "保留目录 $folder"}
}
function ClearStage {
    foreach($file in $temps){
        try{
            AssertSafePath $file
            if([IO.File]::Exists($file)){[IO.File]::Delete($file)}
        }catch{Write-Warning "暂存文件未清理 $file"}
    }
    # Never recursively delete a plugin, backup or runtime directory.
    $folders=@($createdDirs)
    foreach($item in $createdDirs){
        $parent=[IO.Path]::GetDirectoryName($item)
        while($parent -and $parent.StartsWith($stage+'\',[StringComparison]::OrdinalIgnoreCase)){
            $folders+=$parent
            $parent=[IO.Path]::GetDirectoryName($parent)
        }
    }
    foreach($dir in ($folders|Sort-Object -Unique -Descending)){
        if($dir -eq $stage -or $dir.StartsWith($stage+'\',[StringComparison]::OrdinalIgnoreCase)){CleanEmpty $dir}
    }
}
function PrepareCaches {
    foreach($a in $manifest.assets){
        $dst=JoinSafe $cache $a.rel
        $original=JoinSafe $backup $a.file
        if($installing){
            StageCopy $dst (JoinSafe $stage "original\$($a.file)") $a.old
            $source=JoinSafe $data $a.file
            $before=$a.old
            $after=$a.new
        }else{
            $source=$original
            $before=$a.new
            $after=$a.old
        }
        $op=[pscustomobject]@{kind='cache';file=$dst;temp="$dst.$tx.tmp";undo="$dst.$tx.undo";before=$before;after=$after}
        StageCopy $source $op.temp $after
        [void]$swaps.Add($op)
    }
}
function InstallPackage {
    if($fresh){
        foreach($item in $runtime){
            StageCopy (JoinSafe $loader $item.rel) (JoinSafe $stage "runtime\$($item.rel)") $item.hash
        }
        $cfgDir=JoinSafe $stage 'runtime\BepInEx\config'
        MakeFolder $cfgDir
        $cfgFile=JoinSafe $cfgDir 'BepInEx.cfg'
        [IO.File]::WriteAllText($cfgFile,"[Logging.Console]`r`nEnabled = false`r`n",[Text.UTF8Encoding]::new($false))
        [void]$temps.Add($cfgFile)
        $target=JoinSafe $stage 'runtime\BepInEx\plugins\CertainSinclair'
    }else{$target=JoinSafe $stage 'plugin'}
    foreach($item in $manifest.plugins){
        StageCopy (JoinSafe $data $item.file) (JoinSafe $target $item.file) $item.hash
    }
    $record=JoinSafe $stage 'installed.json'
    $content=[ordered]@{token=$token;manifest=$manifestHash;version='2.28.1';cache=$cache}
    [IO.File]::WriteAllText($record,($content|ConvertTo-Json -Compress),$utf8)
    [void]$temps.Add($record)
    CheckState
    if($fresh -ne (CheckRuntime)){throw '加载器已变化。'}
    PublishEntry "$stage\original" $backup
    if($fresh){
        foreach($top in 'dotnet','BepInEx','.doorstop_version','doorstop_config.ini'){
            PublishEntry (JoinSafe $stage "runtime\$top") (JoinSafe $root $top)
        }
    }else{
        if([IO.Directory]::Exists($plug)){
            if([IO.Directory]::GetFileSystemEntries($plug).Length){throw '插件目录已被占用。'}
            PublishEntry $plug "$stage\empty"
            [void]$createdDirs.Add("$stage\empty")
        }
        PublishEntry $target $plug
    }
    foreach($op in $swaps){SwapCache $op}
    if($fresh){PublishEntry "$stage\runtime\winhttp.dll" "$root\winhttp.dll"}
    foreach($item in $manifest.plugins){CheckFile (JoinSafe $plug $item.file) $item.hash}
    foreach($a in $manifest.assets){CheckFile (JoinSafe $backup $a.file) $a.old}
    PublishEntry $record $marker
}
function UninstallPackage {
    CheckState
    foreach($op in $swaps){SwapCache $op}
    foreach($item in $manifest.plugins){
        $src=JoinSafe $plug $item.file
        $dst=JoinSafe $stage "retired\$($item.file)"
        if($item.file -ceq 'Voice\mapping.json' -and (Get-FileHash -LiteralPath $src -Algorithm SHA256).Hash -ne $item.hash){
            AssertSafePath $src
            $userStage=JoinSafe $stage "mapping.user-$tx.json"
            $userBak=JoinSafe $backup "mapping.user-$tx.json"
            [IO.File]::Copy($src,$userStage,$false)
            [void]$temps.Add($userStage)
            PublishEntry $userStage $userBak
            $script:savedMapping=$userBak
            PublishEntry $src $dst
            [void]$temps.Add($dst)
            continue
        }
        CheckFile $src $item.hash
        PublishEntry $src $dst
        [void]$temps.Add($dst)
    }
    CheckFile $marker $markerHash
    PublishEntry $marker "$stage\retired.json"
    [void]$temps.Add("$stage\retired.json")
}
try{
    ClosedGame
    AssertSafePath $PSScriptRoot
    if($CacheDir -and !$GameDir){throw '自定义缓存必须同时指定游戏目录。'}
    if(!$CacheDir){$CacheDir=Join-Path $env:USERPROFILE 'AppData\LocalLow\Unity\ProjectMoon_LimbusCompany'}
    $root=[IO.Path]::GetFullPath((FindGame)).TrimEnd('\')
    $cache=[IO.Path]::GetFullPath($CacheDir).TrimEnd('\')
    AssertSafePath $root
    AssertSafePath $cache
    if(![IO.File]::Exists((JoinSafe $root 'LimbusCompany.exe'))){throw '无法定位 LimbusCompany.exe。'}
    $loader=JoinSafe $PSScriptRoot '前置'
    $data=JoinSafe $PSScriptRoot 'data'
    if(![IO.File]::Exists((JoinSafe $PSScriptRoot 'changes.json'))){throw '缺少 changes.json：您下载的可能是 GitHub 源码仓库，请前往 Releases 下载完整整合包。'}
    $manifest=ReadPinned (JoinSafe $PSScriptRoot 'changes.json') $manifestHash
    if($manifest.version -ne '2.28.1' -or @($manifest.assets).Count -ne 2 -or @($manifest.plugins).Count -ne 60){
        throw 'v2.28.1 文件清单不完整。'
    }
    $artFiles=@($manifest.plugins | Where-Object { $_.file -match '^Art\\[^\\]+\.png$' })
    $waves=@($manifest.plugins | Where-Object { $_.file -match '^Voice\\wav\\[^\\]+\.wav$' })
    if($manifest.assets[0].file -cne '11018_228.data' -or $manifest.assets[1].file -cne 'Shin216.data' -or
       $artFiles.Count -ne 11 -or $waves.Count -ne 40){
        throw 'v2.28.1 缓存或媒体清单不完整。'
    }
    $runtime=ReadPinned (JoinSafe $PSScriptRoot 'runtime.json') $runtimeHash
    $plugins=JoinSafe $root 'BepInEx\plugins'
    $plug=JoinSafe $plugins 'CertainSinclair'
    $vault=JoinSafe $root 'CertainSinclair.Backup'
    $marker=JoinSafe $vault 'installed.json'
    $installed=[IO.File]::Exists($marker)
    if($installed){
        $markerHash=(Get-FileHash -LiteralPath $marker -Algorithm SHA256).Hash
        $state=ReadPinned $marker $markerHash
        if($state.version -ne '2.28.1' -or $state.manifest -ne $manifestHash -or $state.cache -ne $cache -or
           $state.token -cnotmatch '^[a-f0-9]{32}$'){throw '安装记录或缓存路径不匹配，停止操作。'}
        $token=$state.token
    }else{$token=[Guid]::NewGuid().ToString('N')}
    $backup=JoinSafe $vault $token
    $installing=$Action -eq 'install'
    if($Action -eq 'uninstall'){
        if(!$installed){throw '未找到本包安装记录，未修改任何文件。'}
    }else{
        InspectPlugins
        if(!$installed -and [IO.Directory]::Exists($plug) -and [IO.Directory]::GetFileSystemEntries($plug).Length){
            throw "存在旧版分装或未知文件，请先清理 $plug"
        }
        $fresh=CheckRuntime
    }
    CheckState
    if($Action -eq 'check' -or ($installing -and $installed)){
        if($installed){Write-Host 'v2.28.1 已安装，文件与备份检查通过。'}
        else{Write-Host '兼容性检查通过，尚未安装。'}
        exit 0
    }
    $tx=[Guid]::NewGuid().ToString('N')
    $stage=JoinSafe $root ".CertainSinclair-$tx"
    if(Test-Path -LiteralPath $stage){throw '暂存路径被占用。'}
    $temps=New-Object Collections.ArrayList
    $journal=New-Object Collections.ArrayList
    $swaps=New-Object Collections.ArrayList
    $createdDirs=New-Object Collections.ArrayList
    $savedMapping=$null
    $clean=$true
    try{
        ClosedGame
        MakeFolder $stage
        PrepareCaches
        if($installing){InstallPackage}else{UninstallPackage}
    }catch{
        $failure=$_
        $clean=UndoChanges
        if($clean){Write-Host '操作失败，已撤销本次变更。'}
        else{Write-Warning "回滚未完成，请保留暂存和备份 $stage $backup"}
        throw $failure
    }finally{
        if($clean){ClearStage}
    }
    if($installing){Write-Host "安装完成。原始缓存备份保存在 $backup"}
    else{
        foreach($rel in 'Voice\wav','Voice','Art'){CleanEmpty (JoinSafe $plug $rel)}
        CleanEmpty $plug
        if($savedMapping){Write-Host "已自动备份自定义语音配置到 $savedMapping"}
        Write-Host "卸载完成。两份缓存已还原，共享加载器和备份已保留 $backup"
    }
    exit 0
}catch{
    [Console]::Error.WriteLine($_.Exception.Message)
    exit 1
}
