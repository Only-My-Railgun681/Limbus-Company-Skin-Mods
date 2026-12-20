"""Pinned Roslyn options and Mono.Cecil guards inherited from v2.22.5 and v2.22.1."""
import json, os, struct, subprocess
from pathlib import Path
from common import HERE, INTEROP, TEMPLATE, gate, load, local, require
SDK = TEMPLATE / "前置"
# The pinned Assembly-CSharp path is a file authorization, not permission to
# enumerate its siblings. Resolve ancillary dependencies from a separate root.
AUX_INTEROP = Path(os.getenv("FS_V228_AUX_INTEROP", HERE / "refs/BepInEx/interop"))

def pwsh(code, folder=HERE, **variables):
    gate()
    exe = os.environ.get("FS_PWSH")
    require(exe and Path(exe).is_file(), "Set FS_PWSH to PowerShell 7 with Roslyn")
    stdin = variables.pop("CATALOG223", "")
    env = dict(os.environ, ASSEMBLY227=str(INTEROP / "Assembly-CSharp.dll"),
               INTEROP223=str(AUX_INTEROP), SDK223=str(SDK), **variables)
    script = "$ErrorActionPreference='Stop'\n[Console]::OutputEncoding=[Text.Encoding]::UTF8\n" + code
    return subprocess.run([exe, "-NoProfile", "-NonInteractive", "-Command", script], check=True,
                          cwd=folder, env=env, input=stdin, stdout=subprocess.PIPE, encoding="utf-8").stdout


def catalog():
    # Generated in memory only. FMOD GUIDs remain available without any runtime JSON file.
    m = load(HERE/"voice/manifest.json")
    fmt = lambda value: json.dumps(value, ensure_ascii=True, separators=(",", ":"))
    lines = ["namespace CertainSinclair.Voice221 { internal static class Catalog {",
             "internal const string Files = " + fmt(fmt(m["files"])) + ";",
             "internal static readonly System.Collections.Generic.Dictionary<(int,int,int,int),string> Events = new() {"]
    for key, e in sorted(m["events"].items()):
        words = struct.unpack("<iiii", bytes.fromhex(e["guid"]))
        lines.append("{" + str(words) + "," + fmt(key) + "},")
    return "\n".join(lines + ["}; }}"])


ROSLYN = r"""
Add-Type -Path "$PSHOME/Microsoft.CodeAnalysis.dll"
Add-Type -Path "$PSHOME/Microsoft.CodeAnalysis.CSharp.dll"
$sim=$env:MODE223 -eq 'Sim'
$kind=[Microsoft.CodeAnalysis.OutputKind]::DynamicallyLinkedLibrary
$refs=[Collections.Generic.List[Microsoft.CodeAnalysis.MetadataReference]]::new()
$paths=@(Get-ChildItem -LiteralPath "$env:SDK223/dotnet" -Filter '*.dll')
if($sim){
    $kind=[Microsoft.CodeAnalysis.OutputKind]::ConsoleApplication
}else{
    $paths+=@(Get-ChildItem -LiteralPath "$env:SDK223/BepInEx/core" -Filter '*.dll')
    $paths+=@(Get-Item -LiteralPath $env:ASSEMBLY227)
    $paths+=@(Get-ChildItem -LiteralPath $env:INTEROP223 -Filter '*.dll' | Where-Object {
        $_.Name -match '^(Assembly-CSharp-firstpass|FMODUnity|DOTween|InterfacesLibraryAssembly|ProjectMoon\.DelegateCollection|UnityEngine(\.[a-zA-Z0-9]+)?|Unity\.TextMeshPro|Unity\.Timeline|Unity\.RenderPipelines\.(Core|Universal)\.Runtime(\.Shared)?|Unity\.Addressables|Unity\.ResourceManager|Il2Cppmscorlib|Il2CppSystem(\.(Core|Runtime))?)\.dll$'
    })
}
foreach($file in $paths){
    try{$null=[Reflection.AssemblyName]::GetAssemblyName($file.FullName)}catch{continue}
    $refs.Add([Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile($file.FullName))
}
$trees=[Collections.Generic.List[Microsoft.CodeAnalysis.SyntaxTree]]::new()
foreach($name in $env:SOURCES223.Split(',')){
    $content=[IO.File]::ReadAllText((Join-Path $PWD $name))
    if($env:MODE223 -eq 'CertainSinclairCards'){$content="#define CARDS" + [Environment]::NewLine + $content}
    if($sim){$content="#define SIM
#define OFFLINE_TEST" + [Environment]::NewLine + $content
        if($env:PART225 -eq 'coin'){$content="#define COINSIM" + [Environment]::NewLine + $content}
    }
    $trees.Add([Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText($content).WithFilePath($name))
}
$trees.Add([Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText([Console]::In.ReadToEnd()))
$opt=[Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions]::new($kind).WithOptimizationLevel([Microsoft.CodeAnalysis.OptimizationLevel]::Release).WithDeterministic($true)
$cc=[Microsoft.CodeAnalysis.CSharp.CSharpCompilation]::Create($env:MODE223,$trees.ToArray(),$refs,$opt)
$stream=[IO.MemoryStream]::new()
try {
    $result=$cc.Emit($stream)
    $errors=@($result.Diagnostics | Where-Object {$_.Severity -in 'Warning','Error'})
    foreach($err in $errors){[Console]::Error.WriteLine($err.ToString())}
    if(!$result.Success -or $errors.Count){throw 'Roslyn diagnostics'}
    [IO.File]::WriteAllBytes($env:OUTPUT223,$stream.ToArray())
}finally{$stream.Dispose()}
"""



def check_il(path=HERE / "voice/CertainSinclairVoice.dll"):
    return json.loads(pwsh(r"""
Add-Type -Path "$env:SDK223/BepInEx/core/Mono.Cecil.dll"
$m=[Mono.Cecil.ModuleDefinition]::ReadModule($env:OUTPUT223)
if($m.Assembly.Name.Version.ToString() -cne '2.28.0.0'){throw 'Assembly version'}
foreach($ref in $m.GetTypeReferences()){
    if($ref.FullName -in 'UnityEngine.UI.Image','UnityEngine.UI.RawImage'){throw 'Unexpected image component'}
}
$voices=0
$volumeReads=0
$callbacks=0
$bad=10400+14
$id='local.certainsinclair.voice.11018'
$constructors=0
$methods=0
$blocked=@('set_sprite','set_texture','OnEnable','OnDisable','InkBacking')
foreach($t in $m.GetTypes()){
    foreach($f in $t.Fields){
        if($f.HasConstant -and ([string]$f.Constant).Contains([string]$bad)){throw $f.FullName}
    }
    foreach($method in $t.Methods){
        $methods++
        foreach($param in $method.Parameters){
            if($param.Name -match '^__(instance|[0-9]+|result|runOriginal)$'){
                $callbacks++
                $type=$param.ParameterType.GetElementType()
                if($type.FullName -match 'ValueTuple|AWAKEN_TYPE|EventInstance'){throw $method.FullName}
                if($type.IsValueType -and $type.FullName -notin 'System.Int32','System.Boolean','MOTION_DETAIL','SD.MOTION_DETAIL'){
                    throw $param.ParameterType.FullName
                }
            }
            if($param.Name -ceq '__result' -and $param.ParameterType.FullName -eq 'System.String&'){throw $method.FullName}
        }
        if(!$method.HasBody){continue}
        foreach($i in $method.Body.Instructions){
            if($i.Operand -is [Mono.Cecil.MemberReference] -and
               $i.Operand.Name -match '(^|_)(tmpro_dialog|tmp_dialogAutoScroll|cg_dialog(Static|AutoScroll)?|_dialogPanel|_dialogAutoScroll)$'){
                throw "Lobby UI access in $($method.FullName)"
            }
            if($i.Operand -is [Mono.Cecil.MethodReference] -and
               $i.Operand.Name -match '^(PlayLoginVoice|PlayVoice|loadBankFile|loadBankMemory|LoadBank)$'){throw $method.FullName}
            if($i.OpCode.Name -eq 'ldstr' -and $i.Operand -match 'login_11001_|StartTitleSound|InkBacking'){throw $method.FullName}
            if($method.Name -in 'Load','InstallEarly' -and $null -ne $i.Operand -and
               $i.Operand.ToString() -match 'VoiceGenerator|InstallDeferred'){throw 'Unsafe initialization'}
            if($method.Name -eq 'InstallDeferred' -and $i.OpCode.Name -eq 'ldtoken' -and
               $i.Operand.Name -eq 'VoiceGenerator'){$voices++}
            if($i.Operand -is [Mono.Cecil.MethodReference]){
                if($i.Operand.Name -eq 'get_Volume_Voice'){$volumeReads++}
                if($i.Operand.Name -in 'get_fontMaterial','set_fontMaterial','Instantiate','DestroyImmediate' -or
                   ($i.OpCode.Name -eq 'newobj' -and $i.Operand.DeclaringType.FullName -in 'UnityEngine.Material','TMPro.TMP_FontAsset')){
                    throw $method.FullName
                }
                if($t.Name -eq 'VoiceCaptions' -and $i.Operand.Name -eq 'Destroy' -and
                  ($i.Previous.OpCode.Name -ne 'ldsfld' -or $i.Previous.Operand.Name -ne 'node' -or
                   $i.Previous.Operand.FieldType.FullName -ne 'UnityEngine.GameObject')){throw 'Unexpected Destroy'}
            }
            if($i.OpCode.Name -eq 'newobj' -and $i.Operand.DeclaringType.FullName -eq 'HarmonyLib.Harmony'){
                if($i.Previous.OpCode.Name -ne 'ldstr' -or $i.Previous.Operand -cne $id){throw 'Incorrect Harmony ID'}
                $constructors++
            }
            if($i.OpCode.Name -eq 'ldstr' -and $i.Operand -in $blocked){throw $method.FullName}
            if($i.Operand -is [Mono.Cecil.MethodReference] -and $i.Operand.Name -in $blocked -and
               $i.Operand.DeclaringType.FullName -in 'UnityEngine.UI.Image','UnityEngine.UI.RawImage'){throw $method.FullName}
            if(($i.OpCode.Name -eq 'ldstr' -and $i.Operand.Contains([string]$bad)) -or
               ($i.OpCode.Name -in 'ldc.i4','ldc.i8' -and $i.Operand -eq $bad)){throw $method.FullName}
        }
    }
}
if($constructors -ne 1){throw "Harmony constructors: $constructors"}
if($voices -ne 22 -or $volumeReads -ne 1 -or !$callbacks){throw "Deferred hooks $voices, volume reads $volumeReads, parameters $callbacks"}
[ordered]@{version='2.28.0.0';harmonyId=$id;constructors=$constructors;methods=$methods;forbiddenLiterals=0;
    stringResultRefs=0;unsafeUI=0;unsafeTMP=0;lobbyUiAccesses=0;captionImages=0;voiceGeneratorEarly=0;voiceGeneratorDeferred=$voices;
    callbackParameters=$callbacks;structBindings=0;volumeReads=$volumeReads} | ConvertTo-Json -Compress
""", OUTPUT223=str(local(path))))


def inspect_il():
    return json.loads(pwsh(r"""
Add-Type -Path "$env:SDK223/BepInEx/core/Mono.Cecil.dll"
$ids=[ordered]@{CertainSinclairText='text';CertainSinclairSkillFrames='frames';CertainSinclairCards='cards'}
$rows=foreach($name in $ids.Keys){
    $m=[Mono.Cecil.ModuleDefinition]::ReadModule((Join-Path $PWD "$name.dll"))
    if($m.Assembly.Name.Name -cne $name -or $m.Assembly.Name.Version.ToString() -cne '2.28.0.0'){throw $name}
    $id="local.certainsinclair.$($ids[$name]).11018"
    $cards=$ids[$name] -eq 'cards'
    $plugins=0
    $constructors=0
    $patches=0
    $callbacks=0
    $strings=[Collections.Generic.HashSet[string]]::new()
    $calls=[Collections.Generic.HashSet[string]]::new()
    foreach($type in $m.GetTypes()){
        foreach($attr in $type.CustomAttributes){
            if($attr.AttributeType.FullName -cne 'BepInEx.BepInPlugin'){continue}
            if($attr.ConstructorArguments[0].Value -cne $id -or $attr.ConstructorArguments[2].Value -cne '2.28'){throw $id}
            $plugins++
        }
        foreach($method in $type.Methods){
            foreach($param in $method.Parameters){
                if($param.Name -ceq '__result' -and $param.ParameterType.FullName -ceq 'System.String&'){throw $method.FullName}
            }
            if($cards -and $method.Name -ceq 'CutReady'){
                $params=@($method.Parameters | ForEach-Object {$_.ParameterType.FullName+' '+$_.Name}) -join ','
                if(!$method.IsStatic -or $method.ReturnType.FullName -cne 'System.Void' -or
                    $params -cne 'BattleCutSceneController __instance,BattleUnitModel __1,System.Boolean __result'){throw $params}
                $callbacks++
            }
            if(!$method.HasBody){continue}
            foreach($i in $method.Body.Instructions){
                if($i.OpCode.Name -eq 'ldstr'){
                    if($i.Operand -in 'set_sprite','set_texture','OnEnable','OnDisable' -or $i.Operand.Contains('10414')){throw $method.FullName}
                    $null=$strings.Add($i.Operand)
                }
                if($i.OpCode.Name -in 'ldc.i4','ldc.i8' -and $i.Operand -eq 10414){throw $method.FullName}
                if($i.Operand -isnot [Mono.Cecil.MethodReference]){continue}
                $target=$i.Operand
                $null=$calls.Add($target.Name)
                if($target.DeclaringType.FullName -eq 'HarmonyLib.Harmony'){
                    if($target.Name -eq '.ctor'){
                        if($i.Previous.OpCode.Name -ne 'ldstr' -or $i.Previous.Operand -cne $id){throw 'Harmony ID'}
                        $constructors++
                    }
                    if($target.Name -eq 'Patch'){$patches++}
                }
                if($target.DeclaringType.FullName -eq 'UnityEngine.ImageConversion' -and $target.Name -eq 'LoadImage'){throw $target.FullName}
                if($cards -and $target.Name -in 'get__cgItemEGO','get__egoSpineInstance','get__img_EGO','SetActive','SetParent'){throw $target.FullName}
            }
        }
    }
    if($plugins -ne 1 -or $constructors -ne 1 -or $patches -lt 1){throw "Registration $name $plugins $constructors $patches"}
    if($cards){
        if($callbacks -ne 1 -or $patches -ne 3){throw 'Unexpected Cards Hook'}
        foreach($call in 'SetTexture','set_texture','FindObjectsByType','FindObjectsOfType','FindObjectsOfTypeAll',
                         'get_img_cg','get__backgroundPersonalityCGImage','get_img_illust','get__img_Personality','get__cgItemPersnality'){
            if($calls.Contains($call)){throw "Forbidden Cards call $call"}
        }
        foreach($s in $strings){if($s -match 'War[12]_'){throw "Unexpected portrait PNG $s"}}
        foreach($s in 'SetCutScene_3Skill_Init','local.certainsinclair.showcase.11018','CutReady','CaptureCut','ReleaseCut','Art','FS222/','Default',
                       'Tex_Charator','CharatorTexOffset','_Illust_CloseUp','11018_normal','11018_gacksung'){
            if(!$strings.Contains($s)){throw "Missing literal $s"}
        }
        foreach($call in 'get__cutSceneRect_3Skill','get_cutSceneMaterial','GetUnitOrSkinID','get_Faction','HasProperty',
                         'GetVector','GetFloat','GetTexture','SetVector','SetFloat','Restore','UnpatchSelf',
                         'get__skinSDImage','get__skinImage','get_img_skin','get__skinItem','get__confirmPopup','FileArt'){
            if(!$calls.Contains($call)){throw "Missing IL call $call"}
        }
    }
    [ordered]@{assembly=$name;version=$m.Assembly.Name.Version.ToString();id=$id;patchSites=$patches;cutReady=$callbacks}
    $m.Dispose()
}
ConvertTo-Json -InputObject @($rows) -Compress
""", folder=HERE/"ui"))



SIM = {
    'coin':'CoinShowcase Sim',
    'ui':'Rules StatusRows CardRules Images LimtoFrames UiDoubles Sim',
    'shin':'FlameRules Sim',
    'voice':'Sim VoiceConfig VoiceRules VoiceGuard VoiceLobby VoiceText LobbySim',
}
RELEASE = {
    'coin/CoinShowcase':'CoinShowcase',
    'ui/CertainSinclairText':'Rules Bridge CertainSinclairText',
    'ui/CertainSinclairSkillFrames':'Rules Bridge Images StatusRows CertainSinclairSkillFrames Icons Coins LimtoFrames',
    'ui/CertainSinclairCards':'Images CardRules CertainSinclairCards',
    'voice/CertainSinclairVoice':'CertainSinclairVoice VoiceGuard VoiceRouter VoicePlayback VoiceTimeline VoiceCaptions VoiceConfig VoiceRules VoiceLobby VoiceText',
    'shin/StarNative':'StarNative FlameRules',
    'shin/StarHud':'StarHud'
}

def compile_local(part,name,sources):
    gate()
    folder=HERE/part
    target=local(folder/(name+'.dll'))
    pwsh(ROSLYN,folder=folder,PART225=part,MODE223=name,SOURCES223=','.join(x+'.cs' for x in ('../Battle225 '+sources).split()),
         OUTPUT223=str(target),CATALOG223=catalog() if part=='voice' else '')
    if name=='Sim':
        cfg={'runtimeOptions':{'tfm':'net6.0','framework':{'name':'Microsoft.NETCore.App','version':'6.0.0'}}}
        local(folder/'Sim.runtimeconfig.json').write_text(json.dumps(cfg),encoding='ascii')
    return target

def plugin_metadata():
    return json.loads(pwsh(r"""
Add-Type -LiteralPath "$env:SDK223/BepInEx/core/Mono.Cecil.dll"
$rows=foreach($entry in 'coin/CoinShowcase','shin/StarNative','shin/StarHud','ui/CertainSinclairText',
                     'ui/CertainSinclairSkillFrames','ui/CertainSinclairCards','voice/CertainSinclairVoice'){
    $m=[Mono.Cecil.ModuleDefinition]::ReadModule((Join-Path $PWD "$entry.dll"))
    try{
        $calls=[Collections.Generic.HashSet[string]]::new()
        $instructions=0
        $plugin=@(foreach($t in $m.GetTypes()){
            foreach($f in $t.Fields){
                if($f.HasConstant -and ([string]$f.Constant).Contains('10414')){throw $f.FullName}
            }
            foreach($attr in $t.CustomAttributes){
                if($attr.AttributeType.FullName -eq 'BepInEx.BepInPlugin'){$attr}
                if($attr.AttributeType.FullName -eq 'HarmonyLib.HarmonyPatch' -and $attr.ConstructorArguments.Count -ge 2){
                    $type=$attr.ConstructorArguments[0].Value.FullName
                    $method=$attr.ConstructorArguments[1].Value
                    if($method -in 'set_sprite','set_texture','OnEnable','OnDisable'){
                        throw "$type.$method"
                    }
                }
            }
            foreach($method in $t.Methods){
                if($method.HasBody){
                    foreach($ins in $method.Body.Instructions){
                        $instructions++
                        if(($ins.OpCode.Name -in 'ldc.i4','ldc.i8' -and $ins.Operand -eq 10414) -or
                           ($ins.OpCode.Name -eq 'ldstr' -and ($ins.Operand.Contains('10414') -or
                              $ins.Operand -in 'set_sprite','set_texture','OnEnable','OnDisable','GetPlaybackMotion','RefreshPositions'))){
                            throw "Prohibited literal in $($method.FullName)"
                        }
                        if($ins.Operand -is [Mono.Cecil.MethodReference]){
                            $target=$ins.Operand
                            $null=$calls.Add($target.Name)
                            if(($target.DeclaringType.FullName -eq 'UnityEngine.ImageConversion' -and $target.Name -eq 'LoadImage') -or
                               ($target.Name -match '^(Instantiate|Destroy|DestroyImmediate)$' -and $target.FullName -match 'TMP_FontAsset') -or
                               ($target.DeclaringType.FullName -eq 'UnityEngine.AddressableAssets.Addressables' -and $entry.StartsWith('ui/'))){
                                throw $target.FullName
                            }
                            if($target.Name -eq 'get_Item1' -and
                               $target.DeclaringType.FullName -match 'Il2CppSystem\.ValueTuple'){
                                throw "Forbidden ValueTuple.get_Item1 in $($method.FullName)"
                            }
                        }
                        if($ins.Operand -is [Mono.Cecil.MethodReference] -and $ins.Operand.Name -eq 'SetEffect_Label' -and
                           $ins.Previous.OpCode.Name -eq 'ldstr' -and $ins.Previous.Operand -ceq 'Shin'){
                            throw "Forbidden Shin label in $($method.FullName)"
                        }
                    }
                }
                foreach($p in $method.Parameters){
                    if($p.Name -eq '__result' -and $p.ParameterType.FullName -eq 'System.String&'){throw $method.FullName}
                    if($p.Name -match '^__(instance|[0-9]+|result)$' -and $p.ParameterType.GetElementType().IsValueType -and
                       $p.ParameterType.GetElementType().FullName -notmatch '^(System\.(Int32|Single|Boolean)|MOTION_DETAIL|COIN_UI_STATE|BattleUI\.Operation\.UI_SKILLSLOT_BATTLESTATE)$'){
                        throw "Review callback $($method.FullName) $($p.ParameterType.FullName)"
                    }
                }
            }
        })
        if($plugin.Count -ne 1){throw "$entry plugin count"}
        $attr=$plugin[0]
        $ver=$attr.ConstructorArguments[2].Value
        $id=$attr.ConstructorArguments[0].Value
        if($ver -ne '2.28' -or $m.Assembly.Name.Version.ToString() -ne '2.28.0.0'){throw $entry}
        if($entry -eq 'shin/StarNative' -and $id -ne 'local.certainsinclair.star.native.211'){throw $id}
        if($entry -eq 'ui/CertainSinclairCards' -or $entry -eq 'ui/CertainSinclairSkillFrames'){
            foreach($call in 'LoadImage_Injected','Alloc','AddrOfPinnedObject','Free'){
                if(!$calls.Contains($call)){throw "$entry missing $call"}
            }
        }
        if($entry -eq 'voice/CertainSinclairVoice'){
            foreach($call in 'LimtoVoiceVolume','GetUnitOrSkinVoiceID','QuietStar','StoryAllowed','il2cpp_object_unbox','ReadInt32'){
                if(!$calls.Contains($call)){throw "$entry missing $call"}
            }
        }
        [ordered]@{file="$entry.dll";id=$id;pluginVersion=$ver;assembly=$m.Assembly.Name.Version.ToString();
                   instructions=$instructions;unsafeHooks=0;structBindings=0;stringResultRefs=0;forbiddenLiterals=0}
    }finally{$m.Dispose()}
}
ConvertTo-Json -InputObject @($rows) -Compress
"""))
