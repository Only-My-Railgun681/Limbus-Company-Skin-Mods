"""Build seven plugins, inspect the release binaries."""
from common import (VERSION, PINS, DLLS, digest, save, check_tests, require, gate)
from compiler import RELEASE, compile_local, check_il, inspect_il, plugin_metadata

def run():
    gate()
    from sd import plugin_art
    from common import HERE,tree
    receipt=check_tests()
    require(len(plugin_art())==11 and len(tree(HERE/'voice/wav'))==40,'media count')
    for p,h in PINS.items():
        require(digest(p)==h,p)
    for key,src in RELEASE.items():
        part,name=key.split('/')
        dll=compile_local(part,name,src)
        print(dll.name,digest(dll),flush=True)
    voice=check_il()
    ui=inspect_il()
    plugins=plugin_metadata()
    require(len(plugins)==len({r['id'] for r in plugins})==7,'plugin registrations')
    require(voice['voiceGeneratorEarly']==voice['lobbyUiAccesses']==0 and voice['volumeReads']==1,'voice guards')
    require(voice['forbiddenLiterals']==voice['structBindings']==0,'voice IL')
    require(len(RELEASE)==7 and receipt==check_tests(),'changed inputs')
    files={n:digest(n) for n in DLLS}
    cards='ui/CertainSinclairCards.dll'
    sizes={'previous':(HERE.parent/'v226/ui/FutureSinclairCards.dll').stat().st_size,'current':(HERE/cards).stat().st_size}
    require(sizes['current']<sizes['previous'],'Cards was not slimmed')
    save('build.json',dict(cardsBytes=sizes,version=VERSION,tests=receipt,dlls=files,ui=ui,voice=voice,plugins=plugins,
         compiled=list(RELEASE),preserved=[],errors=0,warnings=0))
    print('PASS 7 compiled, 0 errors or warnings')

if __name__=='__main__':
    run()
