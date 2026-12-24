"""Rebuild the v2.28.1 showcase alone with an extracted v2.28 release as baseline.

python hotfix.py <v2.28 package root> <BepInEx/interop> <scratch directory>
Requires FS_PWSH (PowerShell 7 with Roslyn) and the .NET 6 runtime.
"""
import hashlib
import json
import os
from pathlib import Path
import subprocess
import sys

sys.dont_write_bytecode = True
src = Path(__file__).resolve().parent
sys.path.insert(0, str(src.parent))
from common import require
from compiler import ROSLYN
from contracts import static_contract


def run(package, interop, out):
    baseline = package / 'Source/coin/CoinShowcase.cs'
    digest = lambda p: hashlib.sha256(p.read_bytes()).hexdigest()
    require(digest(baseline) == '4194129301dd7d0fcd0767eeb17f7f091e5b174e6391bd0124283a07e9943b2f',
            'Expected the original v2.28 source')
    require((interop / 'Assembly-CSharp.dll').is_file(), 'Missing interop')
    require(not out.is_relative_to(package) and not out.is_relative_to(interop), 'Use a separate scratch directory')
    out.mkdir(parents=True, exist_ok=True)
    ids = ['T%02d' % i for i in range(1, 39)]
    static_contract(ids, baseline)
    env = dict(os.environ, INTEROP223=str(interop), ASSEMBLY227=str(interop / 'Assembly-CSharp.dll'),
               SDK223=str(package / '前置'), PART225='coin')
    for target in ('Sim', 'CoinShowcase'):
        files = '../Battle225.cs,CoinShowcase.cs' + (',Sim.cs' if target == 'Sim' else '')
        exe = out / (target + '.dll')
        env.update(MODE223=target, SOURCES223=files, OUTPUT223=str(exe))
        subprocess.run([env['FS_PWSH'], '-NonInteractive', '-NoProfile', '-Command',
                        "$ErrorActionPreference='Stop'\n" + ROSLYN], cwd=src, env=env,
                       stdin=subprocess.DEVNULL, check=True)
        if target == 'Sim':
            cfg = {'runtimeOptions': {'tfm': 'net6.0', 'framework': {'name': 'Microsoft.NETCore.App', 'version': '6.0.0'}}}
            exe.with_suffix('.runtimeconfig.json').write_text(json.dumps(cfg), encoding='ascii')
            report = subprocess.check_output(['dotnet', str(exe), *ids], cwd=out, text=True)
            require([s for s in report.splitlines() if s.startswith('PASS ')] ==
                    ['PASS ' + case for case in ids], 'Incomplete simulations')
            print(report, end='', flush=True)
    print(exe.name, digest(exe), 'interop', digest(interop / 'Assembly-CSharp.dll'))


if __name__ == '__main__':
    if len(sys.argv) != 4:
        sys.exit(__doc__)
    run(*(Path(p).resolve() for p in sys.argv[1:]))
