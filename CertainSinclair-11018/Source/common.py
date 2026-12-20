"""Offline build inputs. All writable paths are under this version unless publishing."""
import hashlib
import json
import os
from pathlib import Path
import sys
sys.dont_write_bytecode = True

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
VERSION = "2.28"
NAME = "某个辛克莱_BepInEx_v2.28"
OUT = ROOT / 'outputs' / NAME
ZIP = OUT.with_name(NAME + '.zip')
TEMPLATE = ROOT / 'outputs/巴里10414-白月见心2.4-含加载器-文本插件版'
RUNTIME = "EEF843CD292FA98E38BCC1B405831264513C35E1DFD66ECEC66A9BB254201477"
GAME = Path(os.environ.get('FS_V228_REF_ROOT', HERE / 'refs'))
INTEROP = GAME / 'BepInEx/interop'
PINS = {
    INTEROP / 'Assembly-CSharp.dll': '8E2E98B652AB5C7FBCA9EA7E5454398721276E083C9B5DD10923CE554A5549C6',
    GAME / 'GameAssembly.dll': '0338C182550141A9030127545F20225DF53F195E541839CF1FC6EAABB43AC236',
}
CARRIER = 'C1263B30FEE0D0D1AB58AA7AF6577E54B8EAC9FB40E556642BBDA671D0CCDE8B'
CACHES = [
    ('carrier/11018_228.data', r'b61432f19be5d5f4d0b5e1cb7c24a73b\b9384d231a7df1916688a05fc699beb7\__data',
     'A438AD05A39715870C28F0840507088BA20B920191921CB6FCE0C68369EF35E5',
     'FutureSinclair_11018_v2/Backup/11018-original.data'),
    ('shin/Shin216.data', r'35c854dad2d70b12f3e17dca5002b1c3\9f0e7c30e5ed1a58ba58a0aa5a5934f0\__data',
     '716BE289A1312293D3BE974F1ACAA67FADE50F91A18C4C51F8EB5A57C82E5BAF',
     'FutureSinclair_Shin_v2.1/Backup/DrunkAwakening-original.data'),
]
SHIN = "576F10C56AF05344A09B56988A3C5016A8BBEEE4FEB2794A2C08E1574C873D82"
DLLS = ('coin/CoinShowcase.dll','shin/StarNative.dll','shin/StarHud.dll',
        'ui/CertainSinclairText.dll','ui/CertainSinclairSkillFrames.dll','ui/CertainSinclairCards.dll',
        'voice/CertainSinclairVoice.dll')
PARTS = ('coin','shin','ui','voice')
CARRIER_CASES = 29

def require(ok, why):
    if not ok:
        raise RuntimeError(str(why))

def local(path):
    p = HERE / path
    require(p.resolve() == p and p.is_relative_to(HERE) and not p.is_symlink(), f'Unsafe output {p}')
    require(not p.is_file() or p.stat().st_nlink == 1, f'Hardlink {p}')
    return p

def gate():
    require(os.getenv("FS_V228_TEST_GATE") == "approved", "Pending Overseer approval")
    require(HERE == Path.cwd().resolve() and HERE.name == 'v228' and HERE.parent.name == 'work',
            "Run only in work/v228")
    tmp=local('tmp')
    tmp.mkdir(exist_ok=True)
    os.environ.update(TEMP=str(tmp), TMP=str(tmp), DOTNET_CLI_HOME=str(tmp),
                      DOTNET_NOLOGO='1', DOTNET_CLI_TELEMETRY_OPTOUT='1', PYTHONDONTWRITEBYTECODE='1')

def sha(data):
    return hashlib.sha256(data).hexdigest().upper()

def digest(path):
    h = hashlib.sha256()
    with Path(path).open('rb') as f:
        for block in iter(lambda:f.read(1024*1024), b''):
            h.update(block)
    return h.hexdigest().upper()

def read(path):
    return Path(path).read_text(encoding='utf-8-sig')

def load(path):
    return json.loads(read(path))

def save(path, value):
    local(path).write_text(json.dumps(value, ensure_ascii=False, indent=2)+'\n', encoding='utf8', newline='\n')

def tree(folder):
    return {p.relative_to(folder).as_posix():digest(p) for p in sorted(folder.rglob('*')) if p.is_file()}

def inputs():
    require(digest(HERE/'carrier/11018_226.data')==CARRIER, 'Unexpected v2.26 carrier')
    paths = [*HERE.glob('*.py'), *HERE.glob('*.ps1'), *HERE.glob('carrier/*.py'),
             *HERE.glob('coin/*.py'), *HERE.glob('pack/*.*'), *HERE.glob('voice/*.py'),
             *HERE.glob('ui/*.py'), *HERE.glob('voice/mapping.json'), *HERE.glob('voice/manifest.json'),
             *HERE.glob('carrier/art/*.png'), *HERE.glob('ui/Art/*.png'), *HERE.glob('voice/wav/*.wav'),
             *HERE.glob('*.cs'), HERE/'carrier/11018_226.data', HERE/CACHES[1][0]]
    for part in PARTS:
        paths.extend((HERE/part).glob('*.cs'))
    return {p.relative_to(HERE).as_posix():digest(p) for p in sorted(paths) if p.is_file()}

def check_tests():
    r = load('tests.json')
    require(r['audit']==digest('audit.json') and r['version']==VERSION and r['inputs']==inputs() and r['passed']==dict(coin=34,ui=20,shin=5,voice=25)
            and r['carrier']['passed']==len(r['carrier']['cases'])==CARRIER_CASES and r['carrier']['sha256']==digest(local(CACHES[0][0])),
            'Stale or missing test receipt')
    return digest('tests.json')

def baseline(start=False):
    if not start: gate()
    require(HERE.name=='v228' and HERE==Path.cwd().resolve(),'snapshot path')
    first=local('baseline.json')
    if start and first.exists():
        return digest(first)
    work='recover60 bari shin39 hud36 v21915 v21916 v21917 v21918 v21919 v220 v2201 v221_preview v221 v2211 v2212 v222_preview v222_ui v2221_ui v222_voice v2221_voice v2222_voice v2223_voice v2224_voice v2225_voice v223 v2231 v224 v2241 v225 v2251 v2252 v226 v227 v2271'
    roots=[HERE.parent/name for name in work.split()]
    roots.append(ROOT/'outputs')
    ext_map = os.environ.get('CS_EXT_MAPPING')
    if ext_map: roots.append(Path(ext_map))
    if (ROOT/'Bari10414').exists(): roots.append(ROOT/'Bari10414')
    evade_dir = os.environ.get('CS_EVADE_PREVIEW_DIR')
    if evade_dir:
        roots.extend(Path(evade_dir)/('B_'+name)
                     for name in ('FutureEvade.png','FutureEvade_4.png'))
    snapshot={}
    for base in roots:
        require(base.exists(),base)
        for p in sorted(base.rglob('*')) if base.is_dir() else [base]:
            if p==OUT or p==ZIP or OUT in p.parents:continue
            key=p.relative_to(ROOT).as_posix() if p.is_relative_to(ROOT) else p.as_posix()
            snapshot[key]=digest(p) if p.is_file() else 'dir'
    count=sum(v!='dir' for v in snapshot.values())
    if start:
        save(first,snapshot)
    else:
        old=load(first)
        changes=[k for k in old.keys()|snapshot.keys() if old.get(k)!=snapshot.get(k)]
        require(not changes,('Protected changes', changes[:10]))
        save('baseline-final.json',snapshot)
    print('Protected baseline',len(roots),'roots,',count,'files',digest(first),flush=True)
    return digest(first)
