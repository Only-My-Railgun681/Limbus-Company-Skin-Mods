"""Embed local portraits in the pinned v2.26 bundle. No game/cache or shared atlas access."""
from pathlib import Path
import sys
from PIL import Image

HERE = Path(__file__).resolve().parent
sys.dont_write_bytecode = True
sys.path[:0] = [str(HERE.parent), str(HERE.parents[1] / 'lib')]
import UnityPy
from common import CARRIER, digest, gate, local, require

UnityPy.config.FALLBACK_UNITY_VERSION = "6000.3.12f1"
SOURCE = HERE / '11018_226.data'
TARGET = HERE / '11018_228.data'
ART = HERE / 'art'

# Texture2D -> (native name, Sprite, local file, dimensions)
PORTRAITS = {
    1361553876208911742: ('11018_gacksung', -991444040262744706, 'War2_full.png', (1920,1080)),
    6795365377725955982: ('11018_normal', -6639061373967204466, 'War1_full.png', (1920,1080)),
    -1479296598889310296: ('11018_gacksung_info', 7817491038417803176, 'War2_info.png', (537,827)),
    -6762920861755514275: ('11018_normal_info', 6420475338214072925, 'War1_info.png', (537,827)),
    -927865641499105508: ('11018_gacksung_profile', -1386833064234391780, 'War2_profile.png', (256,256)),
    -6602938665531179666: ('11018_normal_profile', -8952559378843468434, 'War1_profile.png', (256,256)),
    -9130499353207091985: ('11018_gacksung_profile_support_personality', -1676763776621064977, 'War2_support.png', (197,982)),
    -8938776791901981321: ('11018_normal_profile_support_personality', 1616871405321074039, 'War1_support.png', (197,982)),
}
PREFAB = 8965493808810686031
PIVOT = 544540390473070159
PIVOT_TRANSFORM = -1851520081159850417
ANIMATOR = -5572771903689591217
DIRECTOR = 4091420872011740751
TIMELINE = -3850302773322880933
TRACKS = (352390482575321179, -7483851548483557285)
BG = 2561518984801809999
BG_RECT = -67493363590498737
BG_IMAGE = 5374694830972925519
FXMASK = -1755243792525035953
FX = 8225966685027235407
# In hierarchy order. The skeleton also owns an animation component, left intact.
HIDDEN = {
    6338004177796724303: -2603211665051421105,
    764661242950579791: -8289653306680609201,
    7953372932138858063: -1491629132063050161,
    840638456273106511: -631172940690622897,
    4521992529866389071: -7249246168136747441,
    7308919749110986319: -7131709130977839537,
    208968930325296719: -5184292049146153393,
}

def pid(i):
    return -8100000000000000000-i

def ptr(i):
    return dict(m_FileID=0, m_PathID=i)

def embed(objects):
    require({p.name for p in ART.iterdir()} == {v[2] for v in PORTRAITS.values()}, 'portrait input set')
    for tid,(name,sid,file,size) in PORTRAITS.items():
        texture = objects[tid].read_typetree()
        sprite = objects[sid].read_typetree()
        require(objects[tid].type.name == 'Texture2D' and objects[sid].type.name == 'Sprite' and
                texture['m_Name'] == sprite['m_Name'] == name and sprite['m_RD']['texture'] == ptr(tid) and
                (texture['m_Width'],texture['m_Height']) == size and texture['m_MipCount'] == 1 and
                texture['m_StreamData']['size'] and not texture['image data'], name)
        with Image.open(ART / file) as image:
            require(image.format == 'PNG' and image.mode == 'RGBA' and image.size == size, file)
            # Unity's level zero starts at the bottom. Keep every RGBA byte, including
            # color under transparent pixels. No resampling, compression or premultiplication.
            pixels = image.transpose(Image.Transpose.FLIP_TOP_BOTTOM).tobytes()
        texture.update(m_TextureFormat=4, m_IsAlphaChannelOptional=False,
                       m_CompleteImageSize=len(pixels), m_StreamData=dict(offset=0,size=0,path=''))
        texture['image data'] = pixels
        objects[tid].save_typetree(texture)

def static_illustration(objects):
    def read(i):
        return objects[i].read_typetree()
    def update(i, **fields):
        objects[i].save_typetree(dict(read(i), **fields))

    # The stock Image already uses the full-size sprite at unit local scale.
    # Preserve native Pivot localScale=0.8 so the container matches normal portrait size 1:1.
    bg,rect = read(BG_IMAGE),read(BG_RECT)
    require(bg['m_Sprite'] == ptr(-991444040262744706) and bg['m_Color']['a'] == 1 and
            rect['m_SizeDelta'] == dict(x=1920,y=1080) and rect['m_Pivot'] == dict(x=.5,y=.5), 'BG framing')
    require(all(abs(read(PIVOT_TRANSFORM)['m_LocalScale'][k] - 0.8) < 1e-6 for k in 'xyz'), 'native Pivot scale 0.8')

    # Three stale scene bindings belong to two other timelines. Follow only
    # m_PlayableAsset. The director remains usable if native code calls Play().
    require(read(DIRECTOR)['m_PlayableAsset'] == ptr(TIMELINE) and
            read(TIMELINE)['m_Tracks'] == list(map(ptr,TRACKS)), 'illustration track ownership')
    update(DIRECTOR, m_InitialState=0)
    for tid in TRACKS:
        require(read(tid)['m_Parent'] == ptr(TIMELINE) and not read(tid)['m_Children'], tid)
        update(tid, m_Muted=1)
    for go,graphic in HIDDEN.items():
        require(not read(go)['m_IsActive'] and read(graphic)['m_GameObject'] == ptr(go), go)
        update(graphic, m_Color=dict(read(graphic)['m_Color'], a=0.))
    # Also hide the nested group in case the mask is reparented or reactivated.
    for go in (FXMASK, FX):
        update(go, m_IsActive=False)

def generate():
    require(digest(SOURCE) == CARRIER, 'wrong v2.26 carrier')
    env = UnityPy.load(str(SOURCE))
    objects = next(iter(env.assets)).objects
    embed(objects)
    static_illustration(objects)
    return env.file.save(packer='original')

def materialize():
    gate()
    dest = local(TARGET)
    blob = generate()
    if dest.exists():
        require(dest.read_bytes() == blob, 'unexpected existing v2.28 carrier')
    else:
        with dest.open('xb') as f:
            f.write(blob)
    return digest(dest)

if __name__ == '__main__':
    print(TARGET.name, materialize())
