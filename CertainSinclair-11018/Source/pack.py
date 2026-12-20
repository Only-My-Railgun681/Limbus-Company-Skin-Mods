"""Stage locally for a sandbox run, then publish only the exact verified payload."""
from pathlib import Path
import argparse
import os
import shutil
import tempfile
import zipfile
from common import (HERE, NAME, VERSION, OUT, ZIP, ROOT, TEMPLATE, RUNTIME, CACHES, DLLS, SHIN,
                    gate, require, digest, tree, sha, load, save, read, check_tests, inputs, local)

def approved_files():
    from sd import plugin_art
    plugin_art()
    build=load('build.json')
    require(build['tests']==check_tests() and build['version']==VERSION and
            build['dlls']=={n:digest(n) for n in DLLS} and not build['warnings'] and not build['errors'],'build gate')
    require(digest('shin/Shin216.data')==SHIN,'fixed assets')
    require(digest('pack/runtime.json')==digest(TEMPLATE/'runtime.json')==RUNTIME,'runtime pin')
    return build

def runtime_files():
    expected={Path(x['rel']).as_posix():x['hash'].upper() for x in load('pack/runtime.json')}
    require(len(expected)==len(load('pack/runtime.json')) and expected==tree(TEMPLATE/'前置'),'loader files')
    require({n.split('/')[0] for n in expected}=={'BepInEx','dotnet','winhttp.dll','.doorstop_version','doorstop_config.ini'},
            'unexpected runtime layout')
    return expected

def put(src,dst):
    local(dst)
    dst.parent.mkdir(parents=True,exist_ok=True)
    require(not dst.exists(),dst)
    shutil.copyfile(src,dst)
    require(digest(src)==digest(dst),dst)

def stage():
    approved_files()
    files=runtime_files()
    target=Path(tempfile.mkdtemp(prefix='stage-',dir=HERE))
    for n in files:
        put(TEMPLATE/'前置'/n,target/'前置'/n)
    require(files==tree(target/'前置'),'staged runtime')
    for n in ('安装.cmd','卸载.cmd','检查兼容性.cmd','runtime.json','使用说明.txt'):
        put(HERE/'pack'/n,target/n)
    for n in inputs():
        if n.endswith(('.py','.ps1','.cs')) and not n.startswith('pack/'):
            put(HERE/n,target/'Source'/n)
    for n in ('audit.json','tests.json','build.json'):
        put(HERE/n,target/'Source'/n)
    # Source template retains the manifest placeholder for a repeatable build.
    for src in (HERE/'pack').iterdir():
        if src.is_file():
            put(src,target/'Source/pack'/src.name)
    assets=[]
    for n,rel,old,backup in CACHES:
        require(digest(ROOT/'outputs'/backup)==old,'original '+n)
        put(HERE/n,target/'data'/Path(n).name)
        assets.append(dict(file=Path(n).name,rel=rel,old=old,new=digest(n)))
    plugins=[]
    def plugin(n,dest):
        put(HERE/n,target/'data'/dest)
        plugins.append(dict(file=str(Path(dest)),hash=digest(n)))
    for n in DLLS:
        plugin(n,Path(n).name)
    art=sorted(Path('ui/Art').glob('*.png'))
    wav=sorted(Path('voice/wav').glob('*.wav'))
    require(len(art)==11 and len(wav)==40,'media count')
    for n in art:
        plugin(n,'Art/'+n.name)
    for n in ['mapping.json','manifest.json']:
        plugin('voice/'+n,'Voice/'+n)
    for n in wav:
        plugin(n,'Voice/wav/'+n.name)
    from sd import plugin_art
    require(plugin_art(target/'data/Art')==plugin_art(),'staged Art')
    require([a['file'] for a in assets]==['11018_228.data','Shin216.data'] and
            len({a['rel'] for a in assets})==2,'cache manifest')
    require(len(plugins)==60 and len(tree(target/'data'))==62,'runtime payload')
    save(target/'changes.json',dict(version=VERSION,assets=assets,plugins=plugins))
    script=Path('pack/CertainSinclair.ps1').read_bytes()
    require(script.startswith(b'\xef\xbb\xbf') and script.count(b'__CHANGES_SHA256__')==1
            and b'&&' not in script and b'||' not in script,'PS5.1 template')
    (target/'CertainSinclair.ps1').write_bytes(script.replace(b'__CHANGES_SHA256__',digest(target/'changes.json').encode()))
    installed_script=(target/'CertainSinclair.ps1').read_bytes()
    require(installed_script.startswith(b'\xef\xbb\xbf') and b'__CHANGES_SHA256__' not in installed_script and
            installed_script.count(digest(target/'changes.json').encode())==1,'installer hash substitution')
    receipt=dict(directory=target.name,build=digest('build.json'),files=tree(target))
    save('stage.json',receipt)
    print('Staged',target,len(receipt['files']),'files')

def staged():
    approved_files()
    receipt=load('stage.json')
    root=local(receipt['directory'])
    require(root.parent==HERE and root.name.startswith('stage-') and root.is_dir(),'invalid stage path')
    require(receipt['build']==digest('build.json') and receipt['files']==tree(root),'stage changed')
    return root

def publish():
    require(OUT.parent.resolve()==ROOT/'outputs' and not os.path.lexists(OUT) and not os.path.lexists(ZIP),
            'Refusing to overwrite any previous package')
    source=staged()
    proof=load('sandbox.json')
    require(proof['stage']==digest('stage.json') and proof['passed'] and len(proof['cases'])==23 and proof['installer']==digest(source/'CertainSinclair.ps1') and proof['restored']==2,'sandbox gate')
    root=Path(tempfile.mkdtemp(prefix='final-',dir=HERE))
    for n in load('stage.json')['files']:
        put(source/n,root/n)
    put(HERE/'sandbox.json',root/'Source/sandbox.json')
    files=tree(root)
    (root/'Release.sha256').write_text(''.join(f'{v}  {k}\n' for k,v in files.items()),encoding='utf8',newline='\n')
    require({line[66:]:line[:64] for line in read(root/'Release.sha256').splitlines()}==files,'release list')
    inventory=tree(root)
    archive=root.with_suffix('.zip')
    with zipfile.ZipFile(archive,'x',zipfile.ZIP_DEFLATED,compresslevel=6) as z:
        for n in inventory:
            z.write(root/n,NAME+'/'+n)
    with zipfile.ZipFile(archive) as z:
        require(z.testzip() is None,'ZIP CRC')
        require(z.namelist()==[NAME+'/'+n for n in inventory],'ZIP paths or order')
        for n,value in inventory.items():
            require(sha(z.read(NAME+'/'+n))==value,n)
    require(tree(root)==inventory and tree(root/'前置')==runtime_files(),'final tree')
    ziphash=digest(archive)
    from common import baseline
    require(digest('baseline.json')==load('tests.json')['baseline'],'baseline receipt')
    protected=baseline()
    require(not os.path.lexists(OUT) and not os.path.lexists(ZIP),'publication paths occupied')
    root.rename(OUT)
    try:
        archive.rename(ZIP)
    except BaseException:
        if tree(OUT)==inventory and not root.exists():
            OUT.rename(root)
        raise
    require(tree(OUT)==inventory and digest(ZIP)==ziphash,'published content changed')
    tree_hash=sha(__import__('json').dumps(inventory,sort_keys=True,separators=(',',':')).encode())
    save('release.json',dict(package=NAME,baseline=protected,treeSha256=tree_hash,files=inventory,zipSha256=ziphash,bytes=ZIP.stat().st_size,crc=True))
    hashes={n:digest(n) for n in ['baseline.json','baseline-final.json','audit.json','tests.json','build.json','stage.json','sandbox.json','release.json',*DLLS,*(a[0] for a in CACHES)]}
    hashes['../../outputs/'+ZIP.name]=ziphash
    hashes.update({'../../outputs/'+NAME+'/'+file:h for file,h in inventory.items()})
    local('SHA256-v228.txt').write_text(''.join(f'{value}  {path}\n' for path,value in hashes.items()),encoding='utf8',newline='\n')
    print('PASS',OUT,len(inventory),'files',ZIP,ziphash)

if __name__=='__main__':
    gate()
    parser=argparse.ArgumentParser()
    parser.add_argument('action',nargs='?',choices=('stage','publish'))
    parser.add_argument('--stage',action='store_true',help='stage only under work/v228')
    args=parser.parse_args()
    require(not (args.stage and args.action=='publish'),'conflicting actions')
    stage() if args.stage or args.action=='stage' else publish()
