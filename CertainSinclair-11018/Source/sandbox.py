"""Only disposable paths in work/v228. No actual game execution or process manipulation."""
from pathlib import Path
import os
import base64
import shutil
import subprocess
import tempfile
from common import HERE, ROOT, TEMPLATE, CACHES, gate, load, save, digest, tree, local, require
from pack import stage, staged, runtime_files
from sd import plugin_art

def run():
    gate()
    stage()
    package=staged()
    art=plugin_art(package/'data/Art')
    require(len(tree(package/'data'))==62,'payload size')
    stagehash=digest('stage.json')
    runtime=runtime_files()
    changes=load(package/'changes.json')
    require(changes['version']=='2.28' and len(changes['plugins'])==60 and
            [(a['file'],a['rel'],a['old'],a['new']) for a in changes['assets']]==
            [(Path(n).name,rel,h,digest(n)) for n,rel,h,_ in CACHES],'two approved caches')
    require(len(list(package.rglob('*.png')))==11,'only runtime artwork in package')
    shell=Path(os.environ['SystemRoot'])/'System32/WindowsPowerShell/v1.0/powershell.exe'
    work=Path(tempfile.mkdtemp(prefix='lab-',dir=HERE))
    results=[]
    # A process double in a private PowerShell runspace. Exercise both
    # branches of the unmodified installer's ClosedGame on dummy paths.
    script=r"""
$ErrorActionPreference='Stop'
if([IO.File]::ReadAllText((Join-Path $env:FS_LAB_GAME 'LimbusCompany.exe')) -cne 'Not an executable'){throw 'Dummy only'}
if($env:FS_LAB_RUNNING -eq '1'){
    function Get-Process([string]$Name,[string]$ErrorAction) {
        if($Name -cne 'LimbusCompany'){throw 'unexpected process'}
        [pscustomobject]@{ProcessName=$Name}
    }
}else{
    function Get-Process([string]$Name,[string]$ErrorAction) {
        if($Name -cne 'LimbusCompany'){throw 'unexpected process'}
    }
}
& $env:FS_LAB_INSTALLER -Action $env:FS_LAB_ACTION -GameDir $env:FS_LAB_GAME -CacheDir $env:FS_LAB_CACHE
exit $LASTEXITCODE
"""
    encoded=base64.b64encode(script.encode('utf-16le')).decode('ascii')
    def exercise(fresh):
        base=local(work/('裸 游戏' if fresh else '共享 加载器'))
        game=base/'game'
        cache=base/'cache'
        plugins=game/'BepInEx/plugins'
        own=plugins/'CertainSinclair'
        marker=game/'CertainSinclair.Backup/installed.json'
        game.mkdir(parents=True)
        (game/'LimbusCompany.exe').write_bytes(b'Not an executable')
        originals=[]
        for _,rel,h,source in CACHES:
            dst=cache/rel
            dst.parent.mkdir(parents=True)
            origin=ROOT/'outputs'/source
            require(digest(origin)==h,source)
            shutil.copyfile(origin,dst)
            originals.append((dst,origin))
        if not fresh:
            shutil.copytree(package/'前置',game,dirs_exist_ok=True)
            (game/'doorstop_config.ini').write_bytes(
                b'[General]\r\nenabled = true\r\ntarget_assembly = BepInEx\\core\\BepInEx.Unity.IL2CPP.dll\r\n'
                b'[Il2Cpp]\r\ncoreclr_path = dotnet\\coreclr.dll\r\n# custom settings\r\n')
            config=game/'BepInEx/config/BepInEx.cfg'
            config.parent.mkdir(parents=True)
            config.write_bytes(b'[untouched]\r\n')
            for name in ('Bari10414','PurpleTear_10415'):
                peer=plugins/name
                peer.mkdir(parents=True)
                source=(TEMPLATE/'data/BariCoinArt.dll' if name=='Bari10414'
                        else package/'前置/BepInEx/core/Mono.Cecil.dll')
                shutil.copyfile(source,peer/source.name)
        before=tree(base)
        def call(action,label,ok=True,readonly=False,running=False):
            require(game.resolve().is_relative_to(work) and cache.resolve().is_relative_to(work),'lab paths')
            prior=tree(base) if readonly else None
            require(game.resolve()==game and cache.resolve()==cache and work.parent==HERE and
                    (game/'LimbusCompany.exe').read_bytes()==b'Not an executable','fake game only')
            env=dict(os.environ,FS_LAB_GAME=str(game),FS_LAB_CACHE=str(cache),FS_LAB_ACTION=action,
                     FS_LAB_INSTALLER=str(package/'CertainSinclair.ps1'),FS_LAB_RUNNING=str(int(running)))
            proc=subprocess.run([str(shell),'-NoProfile','-NonInteractive','-ExecutionPolicy','Bypass',
                    '-EncodedCommand',encoded],env=env,cwd=base,capture_output=True,timeout=150)
            print(base.name,label,proc.returncode,flush=True)
            if proc.returncode!=(0 if ok else 1):
                print(proc.stdout.decode('mbcs','replace'),proc.stderr.decode('mbcs','replace'))
                raise RuntimeError(label)
            if readonly:
                require(tree(base)==prior,'unexpected changes '+label)
            results.append(dict(fresh=fresh,case=label,action=action,exit=proc.returncode))
            return proc
        call('install','running process denied',False,True,True)
        call('check','preflight',readonly=True)
        if not fresh:
            old=own/'v2225_voice'
            old.mkdir(parents=True)
            call('install','legacy split blocked',False,True)
            old.rmdir()
            own.rmdir()
            dup=plugins/'renamed.dll'
            shutil.copyfile(package/'data/CertainSinclairVoice.dll',dup)
            call('check','renamed duplicate assembly blocked',False,True)
            dup.unlink()
            legacy_dir=plugins/'FutureSinclair'
            legacy_dir.mkdir(parents=True)
            call('check','legacy FutureSinclair folder blocked',False,True)
            legacy_dir.rmdir()
            legacy_dll=plugins/'legacy_renamed.dll'
            shutil.copyfile(HERE.parent/'v2271/voice/FutureSinclairVoice.dll',legacy_dll)
            call('check','legacy FutureSinclair GUID blocked',False,True)
            legacy_dll.unlink()
            loader=game/'winhttp.dll'
            original=loader.read_bytes()
            loader.write_bytes(b'different')
            call('install','incompatible loader blocked',False,True)
            loader.write_bytes(original)
            ds=game/'doorstop_config.ini'
            ds_orig=ds.read_bytes()
            ds.write_bytes(ds_orig.replace(b'enabled = true',b'enabled = false'))
            call('check','disabled doorstop blocked',False,True)
            ds.write_bytes(ds_orig)
        else:
            broken=game/'BepInEx'
            broken.mkdir()
            call('install','partial loader blocked',False,True)
            broken.rmdir()
            # A normal Windows open handle allows the preflight read but denies
            # FILE_SHARE_DELETE. The second atomic cache replacement must roll back.
            with originals[1][0].open('rb'):
                call('install','second cache locked, full rollback',False,True)
            require(tree(base)==before and not marker.exists(),'bare rollback')
        call('install','install')
        require(marker.is_file(),'receipt')
        backup=marker.parent/load(marker)['token']
        for a,(dst,origin) in zip(changes['assets'],originals):
            require(digest(dst)==a['new'] and (backup/a['file']).read_bytes()==origin.read_bytes(),'cache and backup')
        require(tree(own)=={Path(row['file']).as_posix():row['hash'] for row in changes['plugins']},'plugin files')
        require(len(tree(own))==60 and len(tree(own/'Art'))==11 and len(tree(own/'Voice/wav'))==40,'installed totals')
        require(plugin_art(own/'Art')==art,'installed Art')
        def shared():
            return {n:h for n,h in tree(game).items()
                    if not n.startswith(('CertainSinclair.Backup/','BepInEx/plugins/CertainSinclair/'))}
        if fresh:
            cfg=game/'BepInEx/config/BepInEx.cfg'
            require(cfg.read_bytes()==b'[Logging.Console]\r\nEnabled = false\r\n','fresh console disabled cfg')
            wanted={**runtime,'BepInEx/config/BepInEx.cfg':digest(cfg),'LimbusCompany.exe':digest(game/'LimbusCompany.exe')}
        else:
            require((game/'BepInEx/config/BepInEx.cfg').read_bytes()==b'[untouched]\r\n','existing cfg untouched')
            wanted={n[5:]:h for n,h in before.items() if n.startswith('game/')}
        require(shared()==wanted,'shared loader retention')
        call('check','installed state',readonly=True)
        call('install','idempotent install',readonly=True)
        foreign=own/'Voice/user-note.txt'
        foreign.write_bytes(b'keep')
        custom_mapping=None
        if not fresh:
            modified=own/'Voice/manifest.json'
            original=modified.read_bytes()
            modified.write_bytes(original+b' ')
            call('uninstall','modified file retained',False,True)
            modified.write_bytes(original)
            user_map=own/'Voice/mapping.json'
            custom_mapping=user_map.read_bytes()+b' '
            user_map.write_bytes(custom_mapping)
        call('uninstall','uninstall')
        require(not marker.exists() and tree(own)=={'Voice/user-note.txt':digest(foreign)} and
                foreign.read_bytes()==b'keep' and shared()==wanted,'selective removal')
        if not fresh:
            saved=list(backup.glob('mapping.user-*.json'))
            require(len(saved)==1 and saved[0].read_bytes()==custom_mapping,'custom mapping backup')
        for dst,origin in originals:
            require(dst.read_bytes()==origin.read_bytes(),'byte restore '+str(dst))
        require(len(tree(cache))==2,'no temporary cache files')
        foreign.unlink()
        (own/'Voice').rmdir()
        call('check','post-uninstall retained loader',readonly=True)
    exercise(True)
    exercise(False)
    require(digest('stage.json')==stagehash and staged()==package,'installer changed source package')
    require(len(results)==23,'sandbox coverage')
    save('sandbox.json',dict(processQuery='mocked running/closed, installer unchanged',installer=digest(package/'CertainSinclair.ps1'),stage=stagehash,passed=True,restored=2,cases=results,
         scope='Windows PowerShell 5.1, disposable cache and game roots only, two original assets per run'))
    print('PASS',len(results),'checks, sandbox preserved at',work)

if __name__=='__main__':
    run()
