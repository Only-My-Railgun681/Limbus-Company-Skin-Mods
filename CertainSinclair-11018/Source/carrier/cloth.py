"""Offline extraction and choreography in the supplied atlas's 100 px/unit space."""
import math
from dataclasses import dataclass
from PIL import Image, ImageDraw, ImageChops, ImageOps

@dataclass
class Piece:
    name: str
    image: Image.Image
    center: tuple
    hinge: tuple

def exclusive_piece(wrapped, blade, polygon, seed, overlap, name, hinge):
    # Test the alpha only within a hand-traced silhouette. Over the silver blade
    # both alphas are opaque, so admit only the marked strip of genuinely dark cloth.
    roi = Image.new('1', wrapped.size)
    ImageDraw.Draw(roi).polygon(polygon, fill=1)
    inside = Image.new('1', wrapped.size)
    ImageDraw.Draw(inside).polygon(overlap, fill=1)
    pix, other = wrapped.load(), blade.load()
    mask, cover = roi.load(), inside.load()
    candidates = set()
    l,t,r,b = roi.getbbox()
    exclusive = set()
    for y in range(t,b):
        for x in range(l,r):
            rgb = pix[x,y][:3]
            if not mask[x,y] or pix[x,y][3] < 12:
                continue
            if name == 'ClothWrap' and max(rgb)>49:
                continue
            if other[x,y][3] < 32:
                exclusive.add((x,y))
            elif not cover[x,y]:
                continue
            candidates.add((x,y))
    # Retain precisely one 8-connected component rooted in the exclusive region.
    if seed not in exclusive:
        raise ValueError(name+' has lost the alpha-exclusive seed')
    todo = [seed]
    keep = set()
    while todo:
        x,y = todo.pop()
        if (x,y) in candidates:
            candidates.remove((x,y))
            keep.add((x,y))
            todo.extend((x+dx,y+dy) for dx in (-1,0,1) for dy in (-1,0,1))
    if len(keep & exclusive) < 400 or len(keep)<650:
        raise ValueError('Unclean separation: '+name)
    out = Image.new('RGBA', wrapped.size)
    for xy in keep:
        out.putpixel(xy,pix[xy])
    l,t,r,b = out.getbbox()
    cut = ImageOps.expand(out.crop((l,t,r,b)),border=2)
    return Piece(name,cut,((l+r)/2,(t+b)/2),hinge)

def extract(objects, folder=None):
    raw, sword = [objects[-8100000000000000000-i] for i in (1243,1259)]
    def coords(obj, size):
        d = obj.read_typetree()
        rect, pv = d['m_Rect'], d['m_Pivot']
        if ((rect['width'],rect['height'])!=size or rect['x'] or rect['y']
                or d['m_PixelsToUnits']!=100):
            raise ValueError('Unexpected atlas scale or crop')
        return (pv['x']*size[0],(1-pv['y'])*size[1])
    origin = coords(raw,(397,473))
    p = coords(sword,(328,473))
    if math.dist(origin,p)>0.54:
        raise ValueError('Default poses no longer registered')
    a = raw.read().image.convert('RGBA')
    b = sword.read().image.convert('RGBA')
    # Map wrap-canvas coordinates to the Sword source at the exact pivot offset.
    aligned = b.transform(a.size, Image.Transform.AFFINE,
                          (1,0,p[0]-origin[0],0,1,p[1]-origin[1]),Image.Resampling.BILINEAR)
    pieces = [
        exclusive_piece(a,aligned,
            [(52,450),(61,417),(82,368),(94,371),(93,384),(96,388),(93,402),
             (95,413),(87,431),(79,456),(55,456)],(62,445),
            [(57,450),(72,408),(91,376),(95,389),(93,408),(85,424),(69,451)],
            'ClothWrap',(90,386)),
        exclusive_piece(a,aligned,
            [(245,175),(251,168),(320,173),(398,187),(398,250),(322,239),
             (275,230),(263,202),(251,198)],(355,207),
            [(245,175),(260,175),(260,199),(251,193)],'RibbonHigh',(249,184)),
        exclusive_piece(a,aligned,
            [(242,225),(254,225),(279,234),(306,232),(317,282),(278,289),
             (262,254),(245,244)],(287,248),
            [(242,225),(264,226),(270,254),(245,244)],'RibbonLow',(244,236))]
    # The original additive flare is luminance on black. Convert that luminance to
    # coverage so the prefab's local straight-alpha sprite shader can draw it.
    flare = objects[-8100000000000000149].read().image.convert('L')
    light = Image.new('RGBA',flare.size,(184,227,255,0))
    light.putalpha(flare.point(lambda v: round(255*(v/255)**.72)))
    pieces.append(Piece('BladeGlint',light,(94,388),(94,388)))
    if folder:
        folder.mkdir(exist_ok=True)
        a.save(folder/'Default.png')
        b.save(folder/'Default_Sword.png')
        aligned.save(folder/'aligned_sword.png')
        def matte(im):
            return Image.alpha_composite(Image.new('RGBA',a.size,(138,138,138,255)),im).convert('RGB')
        ImageChops.difference(matte(a),matte(aligned)).save(folder/'diff_raw.png')
        pieces[0].image.save(folder/'cloth_wrap.png')
        strips=Image.new('RGBA',a.size)
        for s in pieces[1:3]:
            strips.alpha_composite(s.image,tuple(int(v-w/2) for v,w in zip(s.center,s.image.size)))
        ImageOps.expand(strips.crop(strips.getbbox()),border=3).save(folder/'ribbon_strips.png')
        for f in (32,46,55,70,85):
            preview(folder,aligned,origin,pieces,f)
    return pieces,origin

def smooth(t):
    u = min(1,max(0,t))
    return u*u*(3-2*u)

def pose(piece,origin,f):
    # f is absolute timeline time in frames. Rotate around the last knot,
    # then let the detached end catch up and settle under gravity.
    x,y = piece.center
    ax,ay = piece.hinge
    sx=sy=1.
    if piece.name=='BladeGlint':
        t=min(1,max(0,(f-46)/12))
        alpha=min(1,1.12*math.sin(math.pi*t)) if 46<f<58 else 0
        x,y=92-24*t,395+44*t
        sx,sy=.25+.20*alpha,.35+.38*alpha
        angle=-29+15*t
    elif piece.name=='ClothWrap':
        u,v=smooth((f-32)/15),smooth((f-43)/39)
        ax-=12*u+74*v
        ay+=7*u-48*v+25*v*v
        angle=-18*u-69*v
        sx,sy=1-.43*u+.23*v,1+.12*u-.26*v
        alpha=1-smooth((f-53)/26)
    elif piece.name=='RibbonHigh':
        u,v=smooth((f-33)/20),smooth((f-46)/39)
        ax+=16*u+106*v
        ay-=16*u+89*v-49*v*v
        angle=13*u+24*v+6*math.sin(2*math.pi*v)
        sx,sy=1-.08*u-.20*v,1-.28*u+.15*v
        alpha=1-smooth((f-59)/26)
    else:
        u,v=smooth((f-37)/18),smooth((f-50)/33)
        ax+=36*u+71*v
        ay+=7*u+39*v*v-18*v
        angle=-19*u+67*v
        sx,sy=1+.11*u-.24*v,1-.15*u-.19*v
        alpha=1-smooth((f-56)/27)
    if piece.name!='BladeGlint':
        c,s=math.cos(math.radians(angle)),math.sin(math.radians(angle))
        dx,dy=(x-piece.hinge[0])*sx,(y-piece.hinge[1])*sy
        x,y=ax+dx*c+dy*s,ay-dx*s+dy*c
    return ((x-origin[0])/100,(origin[1]-y)/100,0, 0,0,angle, sx,sy,1, alpha)

def preview(folder,blade,origin,pieces,f):
    # Same transforms as the baked AnimationClip, with a margin for drift.
    canvas=Image.new('RGBA',(586,513),(112,134,145,255))
    canvas.alpha_composite(blade,(102,20))
    if f<85:
        for p in pieces:
            x,y,_,_,_,angle,sx,sy,_,alpha=pose(p,origin,f)
            if alpha<=0: continue
            im=p.image
            if sx!=1 or sy!=1:
                im=im.resize((round(im.width*sx),round(im.height*sy)),Image.Resampling.LANCZOS)
            if angle:
                im=im.rotate(angle,Image.Resampling.BICUBIC,expand=True)
            else:
                im=im.copy()
            im.putalpha(im.getchannel('A').point(lambda v:round(v*alpha)))
            canvas.alpha_composite(im,(102+round(origin[0]+100*x-im.width/2),
                                       20+round(origin[1]-100*y-im.height/2)))
    canvas.save(folder/('overlay_f%d.png'%f))
