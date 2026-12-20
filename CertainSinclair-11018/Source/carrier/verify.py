"""Read the v2.28 carrier back against its immutable v2.26 source."""
import math
import struct
import zlib
from PIL import Image
from common import require, digest, CARRIER, sha
from . import build_carrier as gen
from .cloth import extract, pose

SPECIAL = 5830128619510484138
BODY = 3505098321659350186
SOUND = 3355951586404715690
ACTIVATE = 6767138472218315946
MATERIAL = -4624632884884373247
FIELD = -8260000000000000000
ADDRESS = 'assets/futuresinclair/sinclair_future_s7_943a_field.playable'
FIELD_SOUND = {0:'scenetrans_long',71:'gaksinc_2_3-1',93:'gaksinc_seq_1',203:'gaksinc_seq_2',
         240:'scenetrans_mid',309:'scenetrans_short',360:'scenetrans_short',368:'gaksinc_seq_3-1',
         408:'scenetrans_short',487:'gaksinc_4_6-2',522:'gaksinc_seq_3',618:'gaksinc_seq_4'}
P=lambda n:-8100000000000000000-n
ID=lambda p:p['m_PathID']
ref=lambda i:dict(m_FileID=0,m_PathID=i)
def near(a,b):
    return math.isclose(a,b,rel_tol=1e-6,abs_tol=1e-5)

def pointers(t):
    if isinstance(t,dict):
        if 'm_PathID' in t and 'm_FileID' in t:
            yield t['m_FileID'],ID(t)
        else:
            for child in t.values():
                yield from pointers(child)
    elif isinstance(t,(list,tuple)):
        # Serialized arrays are homogeneous. Map entries are key/value tuples.
        if isinstance(t,list) and t and not isinstance(t[0],(dict,tuple,list)):
            return
        for child in t:
            yield from pointers(child)

def timeline_objects(objects,root):
    """Track graph owned by one Timeline, excluding shared animation and scene assets."""
    result={root}
    todo=list(objects[root].read_typetree()['m_Tracks'])
    while todo:
        i=ID(todo.pop())
        require(i not in result,'track cycle')
        result.add(i)
        tr=objects[i].read_typetree()
        result.update(ID(c['m_Asset']) for c in tr['m_Clips'])
        result.update(map(ID,tr['m_Markers']['m_Objects']))
        todo.extend(tr['m_Children'])
    return result

def sprite_keys(anim):
    """Read the single discrete SpriteRenderer curve from the shipped streamed clip."""
    binding=anim['m_ClipBindingConstant']
    curves=binding['genericBindings']
    sprite,=[b for b in curves if b['isPPtrCurve']]
    stream=anim['m_MuscleClip']['m_Clip']['data']['m_StreamedClip']
    require(sprite['typeID']==212 and curves[-1]==sprite and stream['discreteCurveCount']==1
            and anim['m_SampleRate']==60 and not anim['m_MuscleClip']['m_LoopTime'],'sprite binding')
    def number(x):return struct.unpack('<f',struct.pack('<I',x))[0]
    w=stream['data']
    at=0
    keys=[]
    while at<len(w):
        time,count=w[at:at+2]
        at+=2
        for _ in range(count):
            if w[at]==stream['curveCount']:
                index=number(w[at+4])
                require(index.is_integer() and index>=0,'sprite key index')
                keys.append((number(time),ID(binding['pptrCurveMapping'][int(index)])))
            at+=5
    require(at==len(w) and keys==sorted(keys) and keys[0][0]<=0,'sprite key order')
    return keys

def third_poses(slot,group,clips,read):
    pole=slot=='PoleSweep'
    cut=24 if pole else 14
    source=P(((1919,1915) if pole else (1557,1552))[group])
    keys=sprite_keys(read(source))
    samples=[]
    require(len(clips)==2,'wind-up and native strike')
    for c,(start,end) in zip(clips,((0,cut),(cut,37))):
        asset=read(ID(c['m_Asset']))
        require(asset['m_Clip']==ref(source) and asset['m_Loop']==2 and near(60*c['m_Start'],start)
                and near(60*c['m_Duration'],end-start) and c['m_TimeScale']>0
                and c['m_PreExtrapolationMode']==c['m_PostExtrapolationMode']==0,'attack segment')
        for f in range(start,end):
            at=c['m_ClipIn']+(f/60-c['m_Start'])*c['m_TimeScale']
            sprite=next(i for t,i in reversed(keys) if t<=at)
            if not samples or samples[-1][1]!=sprite:
                samples.append((f,sprite))
    # Both stances, including the exact sprite IDs in the approved frame comparison.
    ids=((1304,1344,1346),(1271,1367,1378)) if pole else ((1263,1307,1313),(1308,1383,1284))
    frames=(0,24,32) if pole else (0,14,24)
    require(samples==list(zip(frames,map(P,ids[group]))),(slot,group,samples))
    return [(f,read(i)['m_Name']) for f,i in samples]

def portrait_checks(old,new,passed):
    pixels={}
    def read(i):
        return new[i].read_typetree()
    def original(i):
        return old[i].read_typetree()
    for tid,(name,sid,file,(w,h)) in gen.PORTRAITS.items():
        row=read(tid)
        prior=original(tid)
        payload=row.pop('image data')
        prior.pop('image data')
        require(row==dict(prior,m_TextureFormat=4,m_IsAlphaChannelOptional=False,
                          m_CompleteImageSize=w*h*4,m_StreamData={'path':'','size':0,'offset':0})
                and len(payload)==4*w*h and row['m_MipCount']==1 and row['m_Name']==name, file+' encoding')
        sprite=read(sid)
        require(sprite==original(sid) and sprite['m_Name']==name and sprite['m_RD']['texture']==ref(tid)
                and sprite['m_SpriteAtlas']==ref(0) and sprite['m_Rect']==dict(x=0,y=0,width=w,height=h)
                and sprite['m_Pivot']==dict(x=.5,y=.5), file+' sprite')
        # Derive the source independently from the native name, including support crops.
        prefix='War2' if name.startswith('11018_gacksung') else 'War1'
        shape={(1920,1080):'full',(537,827):'info',(256,256):'profile',(197,982):'support'}[w,h]
        require(file==prefix+'_'+shape+'.png',file+' variant')
        with Image.open(gen.ART/file) as png:
            expected=png.convert('RGBA').tobytes()
        actual=new[tid].read().image.convert('RGBA')
        require(actual.size==(w,h) and actual.tobytes()==expected,file+' pixel drift')
        pixels[file]=dict(texture=tid,sprite=sid,rgba=sha(expected),size=[w,h],bytes=len(payload))
        passed(file+' RGBA32, inline data, sprite and RGBA readback')

    def components(go):
        parts=[p['component'] for p in read(go)['m_Component']]
        require(parts==[p['component'] for p in original(go)['m_Component']] and
                all(p==ref(ID(p)) and read(ID(p))['m_GameObject']==ref(go) for p in parts),('components',go))
        return list(map(ID,parts))
    def children(go):
        parent=components(go)[0]
        result=[]
        for p in read(parent)['m_Children']:
            tr=read(ID(p))
            child=ID(tr['m_GameObject'])
            require(tr['m_Father']==ref(parent) and p==ref(components(child)[0]),('parent',child))
            result.append(child)
        return result

    require(read(gen.PREFAB)['m_Name']=='11018_gacksung' and children(gen.PREFAB)==[gen.PIVOT,gen.FXMASK]
            and children(gen.PIVOT)==[gen.BG,*gen.HIDDEN] and
            components(gen.PIVOT)==[gen.PIVOT_TRANSFORM,gen.ANIMATOR,gen.DIRECTOR] and
            components(gen.BG)==[gen.BG_RECT,2770236754037962319,gen.BG_IMAGE] and
            all(read(go)['m_IsActive'] for go in (gen.PREFAB,gen.PIVOT,gen.BG)), 'BG hierarchy')
    pivot,rect,image=map(read,(gen.PIVOT_TRANSFORM,gen.BG_RECT,gen.BG_IMAGE))
    unit=dict(x=1,y=1,z=1)
    require(pivot==original(gen.PIVOT_TRANSFORM) and all(abs(pivot['m_LocalScale'][k]-0.8)<1e-6 for k in 'xyz') and
            rect['m_LocalScale']==unit and rect['m_AnchoredPosition']==dict(x=0,y=0) and
            rect['m_SizeDelta']==dict(x=1920,y=1080) and rect['m_Pivot']==dict(x=.5,y=.5)
            and image['m_Enabled'] and not image['m_RaycastTarget'] and image['m_Color']==dict(r=1,g=1,b=1,a=1)
            and image['m_Sprite']==ref(-991444040262744706) and
            read(-991444040262744706)['m_RD']['texture']==ref(1361553876208911742),'BG War2')
    passed('native BG, centered 1920x1080, native 0.8 Pivot scale and alpha')

    names=['SkeletonGraphic (night_drifter_sinclair)',*[f'T_Front_{i}' for i in range(1,7)]]
    require([read(i)['m_Name'] for i in gen.HIDDEN]==names,'hidden nodes')
    for go,graphic in gen.HIDDEN.items():
        row=original(graphic)
        row['m_Color']['a']=0.
        require(not read(go)['m_IsActive'] and graphic in components(go) and read(graphic)==row,go)
    director=read(gen.DIRECTOR)
    require(director==dict(original(gen.DIRECTOR),m_InitialState=0) and
            director['m_PlayableAsset']==ref(gen.TIMELINE) and read(gen.ANIMATOR)['m_Controller']==ref(0)
            and read(gen.TIMELINE)['m_Tracks']==list(map(ref,gen.TRACKS)) and
            len(director['m_SceneBindings'])==5,'Pivot director and animator')
    bindings={ID(e['key']):ID(e['value']) for e in director['m_SceneBindings']}
    require([bindings[i] for i in gen.TRACKS]==[0,gen.ANIMATOR],'illustration bindings')
    for i in gen.TRACKS:
        row=read(i)
        require(row==dict(original(i),m_Muted=1) and not row['m_Children'] and
                row['m_Parent']==ref(gen.TIMELINE),'track muting')
    passed('Spine and six overlays inactive and transparent, only live timeline tracks muted')

    require(children(gen.FXMASK)==[gen.FX] and read(gen.FX)['m_Name']=='Fx_Illust_Sinclair_NightDrifter'
            and all(read(i)==dict(original(i),m_IsActive=False) for i in (gen.FXMASK,gen.FX)), 'FX roots')
    particles=children(gen.FX)
    require([read(i)['m_Name'] for i in particles]==
            ['Spark (3)','Slash','wind_1 (1)','Pierce','Move_Smoke1','Move_Smoke1 (1)'],'particle hierarchy')
    for i in particles:
        types=[new[c].type.name for c in components(i)]
        require(types.count('ParticleSystem')==types.count('ParticleSystemRenderer')==1,i)
    passed('FXMASK hidden, six particle systems and renderers retained')
    return pixels

def verify():
    cases=[]
    def passed(label):
        cases.append(label)
        print(f'PASS C{len(cases):02d} {label}',flush=True)
    pin=gen.materialize()
    before,after=[gen.UnityPy.load(str(f)) for f in (gen.SOURCE,gen.TARGET)]
    require(before.file.files.keys()==after.file.files.keys(),'bundle file set')
    for name in before.file.files:
        if name.endswith(('.resS','.resource')):
            require(before.file.files[name].bytes==after.file.files[name].bytes,name)
    src,dst=next(iter(before.assets)),next(iter(after.assets))
    old,new=src.objects,dst.objects
    orig=lambda i:old[i].read_typetree()
    read=lambda i:new[i if isinstance(i,int) else ID(i)].read_typetree()
    deref=lambda p:read(ID(p))
    require(len(old)==7335 and old.keys()==new.keys() and
            [x.path for x in src.externals]==[x.path for x in dst.externals],'object or external dependency drift')
    allowed={*gen.PORTRAITS,gen.DIRECTOR,*gen.TRACKS,*gen.HIDDEN.values(),gen.FXMASK,gen.FX}
    changed=set()
    for i,obj in old.items():
        require(i==new[i].path_id and obj.type_id==new[i].type_id,('object type',i))
        if obj.get_raw_data()!=new[i].get_raw_data():
            changed.add(i)
    require(len(allowed)==20 and changed==allowed,('unexpected object delta',changed^allowed))
    passed('pinned v2.26 carrier, byte-identical .resS, index and all 7315 non-target objects')
    pixels=portrait_checks(old,new,passed)

    bundle=read(1)
    table=bundle['m_PreloadTable']
    prefab,=[v for k,v in bundle['m_Container'] if k.endswith('/11018_gacksung.prefab')]
    require(prefab['asset']==ref(gen.PREFAB),'prefab entry')
    n=prefab['preloadIndex']
    preload=table[n:n+prefab['preloadSize']]
    require(ref(-991444040262744706) in preload and ref(1361553876208911742) in preload,'BG preload')
    # The index and all non-target objects are byte-identical. Check the exact
    # PPtrs of each edited object instead of rediscovering assets by name.
    for i in changed:
        refs=list(pointers(read(i)))
        require(refs==list(pointers(orig(i))) and
                all(0<=f<=len(dst.externals) and (f or not j or j in new) for f,j in refs),('reference drift',i))
    passed('unchanged PPtrs in every changed object and intact BG preload')

    base=orig(P(1547))
    app=read(P(1547))
    rows={r['_motiondetail']:r['timelineAssets'] for r in app['motionList']}
    require(len(app['motionList'])==len(rows)==20,'motion count')
    label='Sinclair_Future_S2_Timeline_3_'
    route={d:[deref(p)['m_Name'] for p in rows[d]] for d in rows}
    s1=['Sinclair_Future_S1_Timeline_1 1','Sinclair_Future_S1_Timeline_2 1']
    s2=['Sinclair_Future_S2_Timeline_1','Sinclair_Future_S2_Timeline_2']
    s3=[f'Sinclair_Future_S3_Timeline_{n}' for n in (1,2,3)]
    expected={
        7:s1,8:s2+[label+'PoleSweep',label+'NormalFinish'],9:s3,10:[s1[0],'Sinclair_Future_S4_Timeline_2_Dispel'],
        11:s2+['Sinclair_Future_S5_Timeline_3_QuickSlash',label+'AwakeFinish'],12:s3[:2]+['Sinclair_Future_S4_Timeline_1'],
        13:['Sinclair_Future_S5_Timeline_1'],14:[f'Sinclair_Future_Produce_943_Coin_{n}' for n in (1,2,3)],
        20:['Sinclair_NightDrifter_Special_Timeline 1'],33:[f'Sinclair_11018_943_B_{n}' for n in (1,2,3)],
        34:['Sinclair_11018_First_943_A']}
    require({d:route[d] for d in expected}==expected,route)
    require(rows[8][2]!=rows[11][2] and rows[20]==[ref(SPECIAL)],'distinct third motions and Special')
    require(base==app,'Appearance drift')
    passed('exact S1-S8, NightDrifter Special, 943-A/B and all 20 motion rows')
    ub=read(P(1514))
    require(ub==orig(P(1514)) and ub['MASK_NAME']=='_Sword' and ub['isGroupActive']==1
            and [(b['buffKeywordName'],b['buffCount']) for b in ub['_buffInfo']]==
            [('DrunkAwakeningAlly',0),('DrunkAwakeningAlly',1)],'ChangeSD')
    require(read(P(1548))['m_Name']=='Sinclair_Future_S6_Timeline_11'
            and read(P(2114))['m_Name']=='Sinclair_Future_S2_Timeline_3','cloned originals')
    passed('ChangeSD and both original attack graphs preserved')

    director=read(P(1537))
    refs=dict(director['m_ExposedReferences']['m_References'])
    def inspect(root):
        t=read(root)
        tracks=[]; clips=[]; markers=[]
        seen=set()
        def walk(parent,p):
            tid=ID(p)
            tr=deref(p)
            require(tid not in seen and tr['m_Parent']==ref(parent),'track parent or cycle')
            seen.add(tid)
            tracks.append(tr)
            for c in tr['m_Clips']:
                require(c['m_ParentTrack']==ref(tid) and c['m_Duration']>0,'clip owner')
                clips.append(c)
            markers.extend(deref(v) for v in tr['m_Markers']['m_Objects'])
            for child in tr['m_Children']:
                walk(tid,child)
        for p in t['m_Tracks']:
            walk(root,p)
        return t,tracks,clips,markers
    def label_of(c):return c['m_DisplayName']
    def frame(c):return round(c['m_Start']*60,4)
    def duration(c):return round(c['m_Duration']*60,4)
    def playable(c):return deref(c['m_Asset'])
    def event(c,i):
        require(playable(c)['EventReference']==orig(P(i))['EventReference'],label_of(c))
    attacks={}
    for slot,d,index,hit in [('Dispel',10,1,92),('PoleSweep',8,2,35),('QuickSlash',11,2,35),
                             ('NormalFinish',8,3,46),('AwakeFinish',11,3,54)]:
        third=index==2
        poses={}
        root=ID(rows[d][index])
        t,tracks,clips,markers=inspect(root)
        require(root in old and t['m_DurationMode']==1 and near(t['m_FixedDuration']*60,hit+2),slot)
        require(all(frame(c)+duration(c)<=hit+2.001 for c in clips),'tail')
        forbidden=['End Cheaker','EndCheaker','Duel Move_Motion_Target','On Win Effect None Knockback']
        content=str((tracks,markers,[playable(c) for c in clips]))
        require(all(x not in content for x in forbidden),slot+' forbidden marker')
        hits=[m for m in markers if 'hitCheakerInfo' in m]
        dmg=[m for m in markers if 'ratios' in m]
        require(len(hits)==len(dmg)==1 and hits[0]['hitCheakerInfo']['isCanNextMotion']==1
                and near(60*hits[0]['m_Time'],hit) and dmg[0]['ratios']==1.
                and 'Give Damage' in dmg[0]['m_Name'] and dmg[0]['m_Time']<hits[0]['m_Time'],slot+' damage')
        for n in (0,1):
            group,=[tr for tr in tracks if tr['m_Name']==str(n)]
            child,=group['m_Children']
            anim=deref(child)
            require(group['m_Muted']==0 and anim['m_Muted']==n,slot+' dual stance')
            animation={'Dispel':'S2','PoleSweep':'S3','QuickSlash':'S2'}.get(slot,'S1')
            motion='Sinclair_Future_'+animation+('_S' if n else '')
            ac=sorted(anim['m_Clips'],key=frame)
            require(ac and all(label_of(c)==motion==deref(playable(c)['m_Clip'])['m_Name'] for c in ac),motion)
            if slot=='Dispel':
                require(len(ac)==2 and frame(ac[0])==0 and frame(ac[1])==35 and duration(ac[0])==13
                        and near(ac[0]['m_ClipIn']*60,132) and near(ac[1]['m_ClipIn']*60,145)
                        and abs(duration(ac[1])-47.69)<.01 and ac[0]['m_PostExtrapolationMode']==1
                        and near(ac[0]['m_PostExtrapolationTime']*60,22),'dispel pose')
            elif third:
                poses[str(n)]=third_poses(slot,n,ac,read)
            else:
                require(len(ac)==1 and near(ac[0]['m_ClipIn']*60,78) and duration(ac[0])==hit+2
                        and ac[0]['m_TimeScale']==1
                        and playable(ac[0])['m_Loop']==2,'axe hold')
        voices=[c for c in clips if '9SV-' in label_of(c)]
        require(all(not tr['m_Muted'] for tr in tracks if tr['m_Clips'] and 'Animation Track' not in tr['m_Name']),slot+' muted')
        if slot=='Dispel':
            require([(label_of(c),frame(c),duration(c)) for c in voices]==[('9SV-BAT12-BR4-2-01',42,38)],'dispel voice')
            event(voices[0],1578)
            starts={label_of(c):frame(c) for c in clips}
            for k,v in [('Fx_Charge (1)',7),('gaksinc_5_1-2',7),('gaksinc_4_6-2',39),
                        ('Fx_Slash_Sword (1)',47),('Fx_Hit',47),('Fx_Slash_Wave',49)]:
                require(starts[k]==v,k)
            for c in clips:
                if 'exposedReference' in playable(c):
                    obj=deref(refs[playable(c)['exposedReference']['exposedName']])
                    if label_of(c)=='Fx_Slash_Wave':
                        require(deref(obj['m_GameObject'])['m_Name']=='Fx_Slash_Wave'
                                and playable(c)['template']['effectActiveInfo']['isOnceEffect']==1,'wave')
            for kind,count,end in [('Rotate',3,84),('Zoom',4,87)]:
                camera=[c for c in clips if label_of(c)=='OnBattleCam'+kind+'Clip']
                require(len(camera)==count and max(frame(c)+duration(c) for c in camera)==end,kind)
            require(near(dmg[0]['m_Time']*60,51) and near(dmg[0]['info']['afterDelay'],.1),'S4 delay')
        else:
            shake,=[m for m in markers if 'strength' in m]
            if third:
                # Compare marker scripts too, so renaming or muting an extra marker cannot hide it.
                scripts=[orig(P(i))['m_Script'] for i in (2169,2168,2161,2160,2159,2158)]
                require(t['m_MarkerTrack']==ref(0) and [m['m_Script'] for m in markers]==scripts,
                        slot+' unexpected marker or EndCheaker')
                require(near(60*dmg[0]['m_Time'],24) and .15<=dmg[0]['info']['afterDelay']<=.18
                        and dmg[0]['info']['multiHit']==1 and not dmg[0]['info']['isNonDamageMotion']
                        and near(60*shake['m_Time'],24) and shake['strength']<=.22
                        and shake['duration']<=.13 and shake['fadeOut']==1,slot+' light hit')
                info=hits[0]['hitCheakerInfo']
                require(info['isNextMotionCoinDelay']==0 and info['nextEffectSpeed']==1,slot+' handoff')
                require(not voices and not any('voice' in tr['m_Name'].lower() for tr in tracks)
                        and not any(s in content for s in ('BR1-2-03','BR2-3-01','BR3-','9SV-')),
                        slot+' voice track or cry')
                sound,=[c for c in clips if 'EventReference' in playable(c)]
                pole=slot=='PoleSweep'
                require(label_of(sound)==('gaksinc_3_2' if pole else 'gaksinc_1_2')
                        and frame(sound)==24 and sum('FMOD' in tr['m_Name'] for tr in tracks)==1,'weapon audio')
                event(sound,2096 if pole else 2225)
                fx=[c for c in clips if 'exposedReference' in playable(c)]
                require([label_of(c) for c in fx]==[('Fx_Slash_Axe' if pole else 'Fx_Slash_Sword (1)'),'Fx_Hit'],
                        slot+' effect set')
                for c,i in zip(fx,((2172,2149) if pole else (2210,2206))):
                    obj=playable(c)
                    effect=deref(refs[obj['exposedReference']['exposedName']])
                    require(frame(c)==24 and obj==orig(P(i)) and obj['template']['effectActiveInfo']['isOnceEffect']==1
                            and deref(effect['m_GameObject'])['m_Name']==label_of(c),slot+' exposed effect')
            else:
                require([(label_of(c),frame(c)) for c in voices]==[('9SV-BAT12-BR2-3-01',23)]
                        and shake['strength']>.5 and near(dmg[0]['m_Time']*60,30),'heavy cry or hit')
                event(voices[0],2134)
                if slot=='AwakeFinish':
                    final,=[c for c in clips if label_of(c)=='OnBattleCamZoomClip' and frame(c)==27]
                    zoom=playable(final)['template']['zoomInfo']
                    require(zoom['size']==0 and zoom['easeCurve']['m_Curve'][-1]['inSlope']==0
                            and .35<dmg[0]['info']['afterDelay']<.4,'calm exit')
        attacks[slot]=dict(hit=hit,damageFrame=round(dmg[0]['m_Time']*60,3),ratio=dmg[0]['ratios'],
                           afterDelay=round(dmg[0]['info']['afterDelay'],3),voice=[label_of(c) for c in voices])
        if third:
            attacks[slot].update(poses=poses,voiceTracks=0,endCheakers=0,sfx=label_of(sound),
                                 fx=[label_of(c) for c in fx],handoff=info,shake=round(shake['strength'],3))
        passed(slot+' timing, groups, markers, ratio, FX and voices')

    t,tracks,clips,markers=inspect(SPECIAL)
    require(t['m_Tracks']==orig(SPECIAL)['m_Tracks'] and t['m_DurationMode']==1
            and near(t['m_FixedDuration']*60,100),'Special length or zoom')
    require(len(markers)==1 and 'hitCheakerInfo' in markers[0] and abs(markers[0]['m_Time']*60-99.87)<.01,'native hit')
    require(all(bad not in str((tracks,markers,[playable(c) for c in clips]))
                for bad in ('seoldrink_2_2-1','Drunken1_Short','Sinclair_NightDrifter_S2')),'legacy Special')
    body=read(BODY)
    require(not body['m_Muted'] and [(label_of(c),frame(c),duration(c),ID(playable(c)['m_Clip']))
            for c in body['m_Clips']]==[('Sinclair_Future_Default',0,32,P(1535)),
            ('Sinclair_Future_Default_Sword',32,68,P(1521))],'idle cut')
    audio=read(SOUND)
    require(not audio['m_Muted'] and [(label_of(c),frame(c),duration(c)) for c in audio['m_Clips']]==
            [('human_cloth',18,14),('human_cloth',46,9),('gaksinc_5_1-2',50,8)],'Special audio')
    for c,i in zip(audio['m_Clips'],(1836,1836,1585)):event(c,i)
    passed('Special poses, timing, native camera and FMOD event GUIDs')

    effect=read(ACTIVATE)
    c,=effect['m_Clips']
    require(effect['m_Name']=='Effect Activate Timeline Track' and not effect['m_Muted']
            and (label_of(c),frame(c),duration(c))==('UnwrapCloth',32,53),'activation window')
    info=playable(c)['template']['effectActiveInfo']
    require(not info['isDisable'] and not info['isOnceEffect'] and near(info['activeTime'],53/60),'effect lifetime')
    target=refs[playable(c)['exposedReference']['exposedName']]
    fx=deref(target)
    go=deref(fx['m_GameObject'])
    require(go['m_Name']=='UnwrapCloth' and not go['m_IsActive'] and near(fx['disabletime'],53/60)
            and not fx['isNotDisable'] and fx['m_Script']==orig(P(136))['m_Script'],'effect default')
    transform,behaviour=[e['component'] for e in go['m_Component']]
    parent=read(P(18))
    require(behaviour==target and deref(transform)['m_Father']==ref(P(18))
            and parent['m_Children']==orig(P(18))['m_Children'] and transform in parent['m_Children'],'attached host')
    require(director==orig(P(1537)) and director['m_SceneBindings'][-1]==dict(key=ref(BODY),value=ref(P(1516))),
            'animator binding')
    passed('inactive prefab, exposed effect binding and finite activation')

    pieces,origin=extract(old)
    require(len(deref(transform)['m_Children'])==len(pieces)==4,'piece count')
    material=read(MATERIAL)
    shader=material['m_Shader']
    props=dict(material['m_SavedProperties']['m_Floats'])
    require(not shader['m_FileID'] and new[ID(shader)].type.name=='Shader'
            and (props['_MySrcMode'],props['_MyDstMode'])==(5,10),'local alpha shader')
    sprite_hashes={}
    paths=[]
    for p,piece in zip(deref(transform)['m_Children'],pieces):
        tr=deref(p)
        child=deref(tr['m_GameObject'])
        require(child['m_IsActive'] and tr['m_Father']==transform and child['m_Name']==piece.name,'piece hierarchy')
        rend=deref(child['m_Component'][1]['component'])
        require(rend['m_Materials']==[ref(MATERIAL)] and rend['m_SortingLayerID']==orig(P(1242))['m_SortingLayerID']
                and rend['m_SortingOrder']==orig(P(1242))['m_SortingOrder']+1 and rend['m_Color']['a']==0,'overlay sorting')
        sprite=new[ID(rend['m_Sprite'])]
        im=sprite.read().image
        require(sprite.read_typetree()['m_PixelsToUnits']==100 and im.size==piece.image.size
                and im.tobytes()==piece.image.tobytes(),piece.name+' pixels')
        sprite_hashes[piece.name]=sha(im.tobytes())
        names=[]
        while ID(p)!=P(12):
            tr=deref(p)
            names.insert(0,deref(tr['m_GameObject'])['m_Name'])
            p=tr['m_Father']
        paths.append(zlib.crc32('/'.join(names).encode()))
    passed('atlas alignment, RGBA readback, local material, shader and draw order')

    layer,=body['m_Children']
    tr=deref(layer)
    c,=tr['m_Clips']
    require(not tr['m_Muted'] and (frame(c),duration(c))==(32,53) and
            c['m_PreExtrapolationMode']==c['m_PostExtrapolationMode']==0,'animation layer')
    anim=deref(playable(c)['m_Clip'])
    require(anim['m_Name']==label_of(c)=='Sinclair_Future_UnwrapCloth','unwrap animation')
    bindings=anim['m_ClipBindingConstant']['genericBindings']
    require([(b['path'],b['typeID'],b['attribute']) for b in bindings]==
            [(p,typ,att) for p in paths for typ,att in [(4,1),(4,4),(4,3),(212,zlib.crc32(b'm_Color.a'))]],'binding targets')
    muscle=anim['m_MuscleClip']
    stream=muscle['m_Clip']['data']['m_StreamedClip']
    words=stream['data']
    require(stream['curveCount']==40 and not stream['discreteCurveCount'] and near(muscle['m_StopTime']*60,53)
            and not muscle['m_LoopTime'] and anim['m_MuscleClipSize']==2528+len(words)*4+40*8,'stream header')
    def number(x):return struct.unpack('<f',struct.pack('<I',x))[0]
    at=0
    for f in range(31,86):
        time,count=words[at:at+2]
        require(count==40 and (time==0xff7fffff if f==31 else near(number(time)*60,f-32)),f)
        at+=2
        wanted=[v for p in pieces for v in pose(p,origin,max(f,32))]
        values=[]
        for index,v in enumerate(wanted):
            require(words[at]==index and near(number(words[at+4]),v),'sample '+str(f))
            values.append(number(words[at+4]))
            at+=5
        if f==32:require(values[9::10]==[1,1,1,0],'start opacities')
        if f<=46 or f>=58:require(values[-1]==0,'glint bounds')
        if f==52:require(values[-1]>.8,'no glint')
        if f==85:require(not any(values[9::10]),'fade out')
    require(words[at:]==[0x7f800000,0],'stream terminator')
    passed('54 sampled frames, 40 channels, animation paths, glint and fade')

    root=read(FIELD)
    field_objects=timeline_objects(new,FIELD)
    require(len(field_objects)==47,'field asset count')
    app,=[v for name,v in bundle['m_Container'] if name==ADDRESS]
    require(app['asset']==ref(FIELD),'field entry')
    start=app['preloadIndex']
    section={(p['m_FileID'],ID(p)) for p in table[start:start+app['preloadSize']]}
    require(all((0,i) in section for i in field_objects),'field preload')
    passed('943A field standalone address, tracks, markers and preload')
    require(root['m_Name']=='Sinclair_Future_S7_943A_Field' and root['m_DurationMode']==1 and
            near(root['m_FixedDuration']*60,745) and root['m_EditorSettings']['m_Framerate']==60,'field duration')
    tracks=[read(p) for p in root['m_Tracks']]
    require(len(tracks)==15 and all(t['m_Parent']==ref(FIELD) and not t['m_Muted'] and
            not t['m_Children'] and all(c['m_ParentTrack']==p and c['m_Start']+c['m_Duration']<=745/60
                for c in t['m_Clips']) for p,t in zip(root['m_Tracks'],tracks)),'track graph')
    marks=[read(p) for t in tracks for p in t['m_Markers']['m_Objects']]
    damage,=[m for m in marks if 'ratios' in m]
    finish,=[m for m in marks if 'End Cheaker' in m['m_Name']]
    require(len(marks)==4 and near(damage['m_Time']*60,522) and damage['ratios']==1 and
            damage['info']['multiHit']==1 and damage['info']['isLastAttack']==1 and
            near(finish['m_Time']*60,744),'one coin / natural exit')
    require([(round(m['m_Time']*60),m['moveInfo_wide']['arriveRadius_Vector']['x'])
             for m in marks if 'moveInfo_wide' in m]==[(398,5.124555587768555),(514,-11.)],'relative crossing')
    passed('target steps F398/514, single F522 damage, EndCheaker F744')
    sd_clips=tracks[0]['m_Clips']
    require(len(sd_clips)==4,'SD clips')
    for c,(frame,at,length,key) in zip(sd_clips,[(0,0,17,1671),(71,18.007106,26,1919),
              (203,178,82,1671),(513.883505,259,27,1919)]):
        asset=read(c['m_Asset'])
        require(asset['m_Clip']==ref(P(key)) and near(c['m_Start']*60,frame) and near(c['m_ClipIn']*60,at)
                and near(c['m_Duration']*60,length) and c['m_PostExtrapolationMode']==1 and asset['m_Loop']==2,'Mang / SD')
    bindings=dict(read(P(1537))['m_ExposedReferences']['m_References'])
    fx=[]
    for t in tracks[4:]:
        c,=t['m_Clips']
        key=read(c['m_Asset'])['exposedReference']['exposedName']
        require(key in bindings and ID(bindings[key]) in old and (0,ID(bindings[key])) in section,'native exposed binding')
        obj=read(read(bindings[key])['m_GameObject'])['m_Name']
        fx.append((round(c['m_Start']*60),c['m_DisplayName'],obj))
    require(fx==[(109,'Fx_Sin_Produce','Fx_Sin_Star_Heart_1'),(136,'Fx_Charge_Produce','Fx_Charge S8'),
        (202,'Fx_Dash_Start_Produce','Fx_Dash_Start'),(468,'Fx_Sin_Produce','Fx_Sin_Star_Heart_2'),
        (487,'Fx_MSing_ScreenSlash','Fx_Slash_Sword (4)'),(490,'Fx_Hit_Screen','Fx_Hit_Screen_1'),
        (490,'Fx_Dash_Long','Fx_Dash_Long'),(502,'Fx_Tornado/Wind_F','Fx_Slash_Wave'),
        (510,'Fx_Hit (2)','Fx_Hit_Big'),(618,'Fall','Fx_Hit_Big (1)'),(664,'Wind_F last burst','Fx_Slash_Wave')],
        'FX beats and exposed destinations')
    passed('SD & Mang clips, slash, hit, tornado, Fall 618 and last wind 664')
    sound=tracks[3]['m_Clips']
    require(len(sound)==12 and {round(c['m_Start']*60):c['m_DisplayName'] for c in sound}==FIELD_SOUND and
            all('Voice' not in t['m_Name'] and 'Produce' not in t['m_Name'] and 'Cam' not in t['m_Name']
                for t in tracks),'story / camera leakage')
    require([read(c['m_Asset'])['EventReference']['Guid']['Data1'] for c in sound]==
            [246729072,-1728399027,959014961,-1022142415,2002112939,1281965530,1281965530,
             -325906417,1281965530,-1647072759,976602150,-1991172958],'audio event IDs')
    passed('R1 SFX allowlist only, no story voice / captions / camera tracks')
    require(gen.generate()==gen.TARGET.read_bytes(),'v2.28 determinism')
    passed('v2.28 byte-identical regeneration from v2.26 and eight local PNGs')
    return dict(passed=len(cases),cases=cases,objects=len(new),added=0,changed=sorted(changed),
                frozenObjects=len(new)-len(changed),motions=len(rows),routes=route,attacks=attacks,
                brokenLocalReferences=0,containers=len(bundle['m_Container']),preload=len(table),
                spriteRGBA=sprite_hashes,portraits=pixels,prefab=dict(root=gen.PREFAB,bg=gen.BG,
                muted=gen.TRACKS,particles=6,overlays=7),sha256=pin,source=CARRIER,unchangedMotionRows=20,
                regenerated=True,field=dict(name=root['m_Name'],damage=522,fall=618,wind=664,end=744,sfx=FIELD_SOUND))
