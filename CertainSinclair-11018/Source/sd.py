"""Check Default layout and the approved evade PNGs without writing art."""
from common import CARRIER,HERE,digest,require,tree
from PIL import Image

PLUGIN_ART = {
    'Default.png', 'FutureEvade.png', 'FutureEvade_4.png',
    'LimitedAwakenSinclair.png', 'StudySignSinclair.png', 'WillAwakenSinclair.png',
    *(f'4000130{i}.png' for i in range(1,6))
}

def plugin_art(folder=HERE/'ui/Art'):
    art=tree(folder)
    require(set(art)==PLUGIN_ART and len(art)==11,'unexpected plugin art')
    verify_evade(folder)
    return art

def extract():
    from carrier.build_carrier import UnityPy,pid
    src=HERE/'carrier/11018_226.data'
    require(digest(src)==CARRIER,'SD source')
    env=UnityPy.load(str(src))
    data=next(iter(env.assets)).objects
    default=data[pid(1243)]
    target=data[1140587751162546706]
    def layout(o):
        t=o.read_typetree()
        r,p=t['m_Rect'],t['m_Pivot']
        require(t['m_PixelsToUnits']==100 and not r['x'] and not r['y'],'rect/PPU')
        w,h=int(r['width']),int(r['height'])
        return (w,h),(p['x']*w,p['y']*h)
    (w,h),(x,y)=layout(target)
    (sw,sh),(sx,sy)=layout(default)
    require(target.peek_name()=='11018' and (w,h)==(422,554) and (sw,sh)==(397,473),'SD metadata')
    dx,dy=round(x-sx),round(y-sy)
    require(0<=dx<=w-sw and 0<=dy<=h-sh,'clipping')
    out=Image.new('RGBA',(w,h))
    out.paste(default.read().image,(dx,h-sh-dy))
    return out,dict(width=w,height=h,pivot=[x/w,y/h],ppu=100,offset=[dx,dy],default=default.path_id,
                    native=target.path_id,anchorErrorPx=[x-sx-dx,y-sy-dy])

# Round 42, B · 纯粹剪影 v3. Treat these PNGs as immutable inputs.
EVADE = {
    'FutureEvade.png':(35585,'004490A2E7D44987D92E1C8A1420C7CE3DB7050304410AC794E56080EF2A3995'),
    'FutureEvade_4.png':(35170,'F4DE7CCC9D707BE01719E00A61FC6C51C6DAE5809DCD7E4A294D12B0BED07485'),
}

def verify_evade(folder=HERE/'ui/Art'):
    result={}
    for file,(size,pin) in EVADE.items():
        path=folder/file
        require(path.stat().st_size==size and digest(path)==pin,path)
        with Image.open(path) as icon:
            require(icon.format=='PNG' and icon.mode=='RGBA' and icon.size==(256,256)
                    and icon.getchannel('A').getextrema()==(255,255),file)
        result[file]=pin
    return result

if __name__=='__main__':
    from common import gate
    gate()
    print(verify_evade())
