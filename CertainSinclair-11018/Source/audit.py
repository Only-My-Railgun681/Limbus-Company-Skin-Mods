"""Resolve release registrations from C# syntax and metadata. Never load a plugin or run the player."""
import json,re,struct
from collections import Counter
from common import GAME,HERE,PINS,VERSION,gate,baseline,load,require,digest,read,save,inputs
from compiler import pwsh,RELEASE,ROSLYN
from codegen import METHODS,native_modules

# Use the same source set, defined symbols, language and references as the DLLs.
# No Emit: inspect the syntax and resolve typeof() arguments including aliases.
SITES=ROSLYN.split('$stream=')[0]+r"""
$rows=foreach($tree in $cc.SyntaxTrees){
    if(!$tree.FilePath){continue}
    $model=[Microsoft.CodeAnalysis.Compilation].GetMethod('GetSemanticModel',[type[]]@([Microsoft.CodeAnalysis.SyntaxTree],[bool])).Invoke($cc,@($tree,$true))
    $root=[Microsoft.CodeAnalysis.SyntaxTree].GetMethod('GetRoot',[type[]]@([Threading.CancellationToken])).Invoke($tree,@([Threading.CancellationToken]::None))
    if($root.ContainsDiagnostics){throw "Syntax diagnostics $($tree.FilePath)"}
    foreach($node in $root.DescendantNodes()){
        $op=$null
        if($node -is [Microsoft.CodeAnalysis.CSharp.Syntax.AttributeSyntax]){
            $op=$node.Name.ToString()
            if($op -notmatch 'HarmonyPatch'){continue}
        }elseif($node -is [Microsoft.CodeAnalysis.CSharp.Syntax.InvocationExpressionSyntax]){
            $op=$node.Expression.ToString()
            if($op -notmatch '^(Hook|Exact|Add|AccessTools[.]\w+)$|[.](Patch|PatchAll|CreateAndPatchAll|PatchAllUncategorized)$'){continue}
        }else{continue}
        if($op -ceq 'Add' -and $tree.FilePath -cne 'ui/Coins.cs'){continue}
        $context=$node
        if($op -ceq 'AccessTools.GetDeclaredMethods'){$context=$node.Parent.Parent}
        if($op -ceq 'Hook' -and $node.ArgumentList.Arguments[1].ToString() -ceq 'm'){$context=$node.Parent.Parent}
        $locals=@()
        if($op -ceq 'Exact' -and $node.ArgumentList.Arguments[0].ToString() -in 'aim','slot','detail'){
            $aliasName=$node.ArgumentList.Arguments[0].ToString()
            $locals=@(foreach($d in $root.DescendantNodes()){
                if($d -is [Microsoft.CodeAnalysis.CSharp.Syntax.VariableDeclaratorSyntax] -and
                   $d.Identifier.Text -ceq $aliasName -and $d.Initializer.Value -is [Microsoft.CodeAnalysis.CSharp.Syntax.TypeOfExpressionSyntax]){
                    $d.Initializer.Value
                }
            })
            if($locals.Count -ne 1){throw "Unknown alias $aliasName"}
        }
        $types=@(foreach($v in ($locals+@($context.DescendantNodes()))){
            if($v -is [Microsoft.CodeAnalysis.CSharp.Syntax.TypeOfExpressionSyntax]){
                $t=[Microsoft.CodeAnalysis.CSharp.CSharpExtensions]::GetTypeInfo($model,$v.Type,[Threading.CancellationToken]::None).Type
                if(!$t -or $t.TypeKind.ToString() -eq 'Error'){throw "Unresolved type $v in $context"}
                [string]$t
            }
        })
        $argsList=@(foreach($a in $node.ArgumentList.Arguments){$a.ToString()})
        [ordered]@{file=$tree.FilePath;op=$op;args=$argsList;types=$types;code=$context.ToString()}
    }
}
ConvertTo-Json -Depth 6 -InputObject @($rows) -Compress
"""

CECIL=r"""
Add-Type -LiteralPath "$env:SDK223/BepInEx/core/Mono.Cecil.dll"
$assemblies=@{}
$tokens=@{}
$rows=foreach($spec in ([Console]::In.ReadToEnd()|ConvertFrom-Json)){
    $name=$spec.module
    if(!$assemblies[$name]){
        $path=switch -CaseSensitive ($name) {
            'Assembly-CSharp.dll' { $env:ASSEMBLY227 }
            'FMODUnity.dll' { "$env:INTEROP223/FMODUnity.dll" }
            default { throw "Unexpected interop assembly $name" }
        }
        $assemblies[$name]=[Mono.Cecil.ModuleDefinition]::ReadModule($path)
    }
    $t=$assemblies[$name].GetType($spec.type)
    if(!$t){throw "Missing type $($spec.type)"}
    $match=@(foreach($m in $t.Methods){
        if($m.Name -cne $spec.name){continue}
        $p=$m.Parameters
        if($null -ne $spec.arity -and $p.Count -ne $spec.arity){continue}
        if($spec.first -and $p[0].ParameterType.FullName -cne $spec.first){continue}
        if($null -ne $spec.full -and $m.FullName -cne $spec.full){continue}
        if($null -ne $spec.signature){
            $sig=@(foreach($x in $p){$x.ParameterType.FullName}) -join ','
            if($sig -cne $spec.signature){continue}
        }
        if($null -ne $spec.short){
            if($m.HasGenericParameters){continue}
            $names=@(foreach($x in $p){$x.ParameterType.Name}) -join ','
            if($names -cne $spec.short){continue}
        }
        $m
    })
    if($match.Count -ne 1 -or $match[0].HasGenericParameters){throw "Overload $($spec|ConvertTo-Json -Compress) matches=$($match.Count)"}
    $m=$match[0]
    $member=@($m.Body.Instructions|Where-Object {
        $_.OpCode.Name -eq 'ldsfld' -and $_.Operand.Name.StartsWith('NativeMethodInfoPtr_')
    }|ForEach-Object {$_.Operand.Name}|Select-Object -Unique)
    if($member.Count -ne 1){throw "Native metadata $($m.FullName)"}
    if(!$tokens[$t.FullName]){
        $tokens[$t.FullName]=@{}
        $ctor=$t.Methods|Where-Object Name -eq '.cctor'
        foreach($i in $ctor.Body.Instructions){
            if($i.OpCode.Name -ne 'stsfld' -or $i.Previous.Operand.Name -ne 'GetIl2CppMethodByToken'){continue}
            $tokens[$t.FullName].Add($i.Operand.Name,[int]$i.Previous.Previous.Operand)
        }
    }
    $token=$tokens[$t.FullName][$member[0]]
    if(($token -shr 24) -ne 6){throw "No native token $($m.FullName)"}
    [ordered]@{module=$name;signature=$m.FullName;rid=($token -band 0xffffff);static=$m.IsStatic}
}
ConvertTo-Json -InputObject @($rows) -Compress
"""

def typename(value):
    primitive={'bool':'System.Boolean','int':'System.Int32','string':'System.String','float':'System.Single'}
    if '<' in value:
        outer,inner=value[:-1].split('<',1)
        return outer+'`1<'+typename(inner)+'>'
    return primitive.get(value,value.replace('LimtoFeature_IdleDrift.ParticleSlot','LimtoFeature_IdleDrift/ParticleSlot')
                                )

def registrations():
    files={'Battle225.cs':''}
    for plugin,sources in RELEASE.items():
        for source in sources.split():
            fn=plugin.split('/')[0]+'/'+source+'.cs'
            files[fn]=plugin
    raw=json.loads(pwsh(SITES,MODE223='Inspect',SOURCES223=','.join(files)))
    result=[]
    patches=Counter()
    access=Counter()
    def v2251_text(f):
        return read('../v2251/'+f.replace('CertainSinclair','FutureSinclair'))
    def norm_code(c):
        return c.replace('local.certainsinclair.','local.futuresinclair.')
    for site in raw:
        file,op,args=site['file'],site['op'],site['args']
        code=site['code'].replace('\r\n','\n')
        types=list(map(typename,site['types']))
        if op.endswith(('.Patch','.PatchAll')):
            patches[file]+=1
            require(norm_code(code) in v2251_text(file),'Unreviewed patch site '+code)
            continue
        if op.startswith('AccessTools.'):
            access[file]+=1
            require(norm_code(code) in v2251_text(file),'Unreviewed method selector '+code)
            if args[0] in ('t','type'):continue  # helper, expanded at every call site below
        require(types and norm_code(code) in v2251_text(file),('unreviewed registration',file,code))
        target=types[0]
        spec=dict(plugin=files[file],file=file,style=op,type=target,
                  module='FMODUnity.dll' if target.startswith('FMODUnity.') else 'Assembly-CSharp.dll')
        method=args[1] if len(args)>1 else ''
        if op=='HarmonyPatch':
            name=re.fullmatch(r'nameof\([\w.]+\.(\w+)\)',method)
            require(name,code)
            method='"'+name[1]+'"'
            if len(args)>2:spec.update(signature=','.join(types[1:]))
        elif op=='AccessTools.GetDeclaredMethods':
            require(len(types)==2 and 'x.Name=="SetIcon"&&x.GetParameters().Length==3' in code,code)
            method='"SetIcon"'
            spec.update(arity=3,first=types[1])
        elif op in ('AccessTools.DeclaredMethod','Exact'):
            spec.update(signature=','.join(types[1:]))
        elif op=='Hook' and file=='voice/CertainSinclairVoice.cs':
            spec.update(short=json.loads(args[2]),rva=int(args[3],16))
        elif op=='Hook' and file=='ui/CertainSinclairText.cs':
            if len(types)>1:spec.update(signature=','.join(types[1:]))
            if method=='m':
                names=re.findall(r'"(\w+)"',code)
                require(len(names)==3,code)
                result.extend(dict(spec,name=name) for name in names)
                continue
        elif op in ('Hook','Add'):
            spec.update(arity=int(args[2]))
        else:raise RuntimeError(('unknown registration',site))
        spec['name']=json.loads(method)
        require(spec['name'] not in ('set_sprite','set_texture','OnEnable','OnDisable','GetPlaybackMotion','RefreshPositions'),spec)
        result.append(spec)
    require(patches=={'coin/CoinShowcase.cs':1,'shin/StarHud.cs':1,'shin/StarNative.cs':1,
            'ui/CertainSinclairCards.cs':3,'ui/CertainSinclairSkillFrames.cs':4,'ui/CertainSinclairText.cs':1,
            'ui/Coins.cs':1,'voice/CertainSinclairVoice.cs':1},patches)
    require(access=={'ui/Coins.cs':1,'ui/CertainSinclairCards.cs':3,'ui/CertainSinclairText.cs':1,
                     'ui/CertainSinclairSkillFrames.cs':4,'voice/CertainSinclairVoice.cs':1},access)
    counts=Counter(x['plugin'] for x in result)
    require(set(counts)==set(RELEASE) and counts['voice/CertainSinclairVoice']==51,counts)
    return result

def native_order():
    d=(GAME/'GameAssembly.dll').read_bytes()
    pe=struct.unpack_from('<I',d,60)[0]
    start=pe+24+struct.unpack_from('<H',d,pe+20)[0]
    sections=[struct.unpack_from('<III',d,start+40*i+12) for i in range(struct.unpack_from('<H',d,pe+6)[0])]
    result={}
    for key,site,dest in [
        ('fixedUpdateToOptions',0x3a2bde2,0x3a2e470),
        ('viewerCapture',0x3a2c253,0x3a2f080),
        ('cameraToRestore',0x3a2d205,0x3a2c300),
        ('matches',0x3a2c89e,0x3a2f2e0),
        ('applyTo',0x3a2c8b1,0x3a2f630),
        ('slotListToCard',0x320f72c,0x31ae5d0),
        ('cardToSet',0x31ae7de,0x3181230),
        ('queueToGetIcon',0x39f698b,0x39f7790),
        ('drawToAlly',0x39f3bf0,0x39f4670),
        ('drawToUnit',0x39f3d1f,0x39f87f0),
        ('skinCooldown',0x1380306,0x1b545c0),
        ('resolvedVoice',0x1380387,0x1b54270)]:
        off=next(p+site-r for r,s,p in sections if 0<=site-r<s)
        require(d[off] in (0xe8,0xe9) and site+5+struct.unpack_from('<i',d,off+1)[0]==dest,key)
        result[key]=[hex(site),hex(dest)]
    return result


FORBIDDEN={0x1af39d0,0x1680240,0x897160,0x9577c0,0x8a11b0,0x8c1840,0x8f1240,0x1b5bec0}

def audit():
    for path,h in PINS.items():require(digest(path)==h,path)
    prior=load('../v2251/tests.json')['hooks']
    pinned={row['signature']:(row['rid'],int(row['rva'],16)) for part in ('coin','ui','voice','targets')
            for row in prior[part] if row.get('hook',True)}
    specs=registrations()
    support=[dict(type=s.split()[1].split('::')[0],name=s.split('::')[1].split('(')[0],
                  module='Assembly-CSharp.dll',full=s) for s,(_,_,hook) in METHODS.items() if not hook]
    rows=json.loads(pwsh(CECIL,CATALOG223=json.dumps(specs+support)))
    require(len(rows)==len(specs)+len(support),'incomplete resolution')
    mods,base,freq=native_modules()
    unique={}
    for spec,row in zip(specs+support,rows):
        rid,sig=row['rid'],row['signature']
        table=mods[row['module']]
        require(0<rid<=len(table) and table[rid-1],row)
        addr=table[rid-1]-base
        require(0<addr<0x10000000 and addr not in FORBIDDEN and freq[addr]==1,(sig,hex(addr),freq[addr]))
        require(spec.get('rva',addr)==addr,(spec,hex(addr)))
        if sig in pinned:require((rid,addr)==pinned[sig],sig)
        if sig in METHODS:require((rid,addr)==METHODS[sig][:2],sig)
        hook='plugin' in spec
        row.update(rva=hex(addr),occurrences=freq[addr],hook=hook)
        if hook:
            require(sig not in METHODS or METHODS[sig][2],sig)
            require(unique.setdefault(addr,sig)==sig,'different signatures share an RVA')
            row.update(plugin=spec['plugin'],source=spec['file'],style=spec['style'])
    actual=rows[:len(specs)]
    missing={s for s,(_,_,hook) in METHODS.items() if hook}-set(unique.values())
    require(not missing,('missing pinned targets',missing))
    require('if (!sm || !sm._haveMasterBanksLoaded || !RuntimeManager.IsInitialized) return;' in read('voice/CertainSinclairVoice.cs'),'deferred')
    excluded={}
    for rid in (191992,191993,71155):
        addr=mods['Assembly-CSharp.dll'][rid-1]-base
        require(freq[addr]>1 and addr not in unique,'folded method')
        excluded[rid]=dict(rva=hex(addr),occurrences=freq[addr])
    return dict(version=VERSION,binaries={p.name:h for p,h in PINS.items()},modules=len(mods),
        slots=sum(map(len,mods.values())),nonzero=sum(freq.values()),registrations=len(actual),unique=len(unique),
        perPlugin=dict(Counter(s['plugin'] for s in actual)),targets=actual,support=rows[len(actual):],
        excluded=excluded,order=native_order(),forbidden=0,collisions=0,unverified=0)

if __name__=='__main__':
    gate()
    initial=baseline(start=True)
    before=inputs()
    proof=audit()
    require(before==inputs(),'audit inputs changed')
    save('audit.json',dict(proof,inputs=before,baseline=initial))
    print('PASS',proof['registrations'],'registrations,',proof['unique'],'unique RVAs',proof['perPlugin'])
