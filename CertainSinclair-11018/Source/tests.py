"""Approved offline suite, one pass per simulation. No Unity player or FMOD rendering."""
from pathlib import Path
import os
import re
import subprocess
from common import (HERE, ROOT, VERSION, PINS, CACHES, CARRIER, CARRIER_CASES, SHIN, RUNTIME, TEMPLATE,
                    require, gate, load, read, inputs, digest, save, tree)
from compiler import compile_local, SIM, RELEASE
from coin.contracts import static_contract

def check_carrier():
    from carrier.verify import verify
    receipt=verify()
    require(receipt['passed']==len(receipt['cases'])==CARRIER_CASES and receipt['frozenObjects']==7315
            and receipt['source']==CARRIER and receipt['added']==0 and len(receipt['changed'])==20
            and receipt['prefab']['particles']==6 and len(receipt['prefab']['muted'])==2
            and len(receipt['portraits'])==8 and set(receipt['portraits'])==set(tree(HERE/'carrier/art'))
            and receipt['sha256']==digest(CACHES[0][0]) and receipt['brokenLocalReferences']==0 and receipt['motions']==20
            and receipt['unchangedMotionRows']==20 and receipt['regenerated'],'v2.28 carrier gates')
    for key,detail in [('PoleSweep',8),('QuickSlash',11)]:
        attack=receipt['attacks'][key]
        require(receipt['routes'][detail][2].endswith('_'+key) and attack['ratio']==1.
                and attack['damageFrame']==24 and attack['hit']==35 and attack['afterDelay']==.16
                and not attack['voice'] and attack['voiceTracks']==attack['endCheakers']==0
                and len(attack['poses'])==2,key+' third coin')
    return receipt

def projection():
    proof=load('audit.json')
    require(proof['inputs']==inputs() and proof['baseline']==digest('baseline.json') and proof['version']==VERSION,'stale audit')
    require(proof['registrations']==sum(proof['perPlugin'].values())==len(proof['targets']) and len(proof['perPlugin'])==7
            and proof['unverified']==proof['collisions']==proof['forbidden']==0,'audit coverage')
    for path,h in PINS.items():require(digest(path)==proof['binaries'][path.name]==h,path)
    def contains(file,*markers):
        body=read(file)
        for token in markers:require(token in body,(file,token))
    contains('Battle225.cs','LimtoScenarioBattleBridge.IsScenarioBattle','TryCast<RealtimeStageControlModule>',
             'realtime.UseJit','realtime.UseUnitTurns','Il2CppType.Of<LimtoAppearanceGhost>','m.IsSkinUnit()')
    cards=read('ui/CertainSinclairCards.cs')
    contains('ui/CertainSinclairCards.cs','__1.GetUnitOrSkinID()','CardRules.NativeCut(source.name)',
        'new Vector4(-0.02f,0.21f,0f,0f),0.96f','mat.GetTexture(Picture)','CardRules.SkinPreview',
        'skin._skinSDImage==image','_skinSdArea','SkinListViewItem','item._skinImage==image',
        'FormationPersonalityUI','team.img_skin==image','FormationSwitchableSupporterPersonalityUIScrollViewItem',
        'friend._skinImage==image','SkinCraftPurchasePopup','SkinCraftPurchaseConfirmPopup','confirm._skinItem._skinImage',
        'LimtoFeature_Skill3View.GetCutscene3Skill','nameof(CutReady)','nameof(CaptureCut)','nameof(ReleaseCut)')
    card_source=cards+read('ui/CardRules.cs')
    require(all(x not in card_source for x in (
        'War1_', 'War2_', 'SetTexture(', 'RawImage', 'FindObjects', 'Images.Visible', 'DirtyGraphics',
        'SpineInstance', 'LimtoUIPersonalityCard', 'GachaGetNewCG','UserInfoCard','MainLobbyPersonalityCard',
        'UnitInformationLeftSideIllust', 'PersonalityStoryPersonalityUI','BattleResultUIPanel')), 'Cards scope')
    require(cards.count('Images.FileArt(')==1 and 'Images.FileArt' not in cards.split('static Behaviour Owner')[0]
            and 'Rules' not in RELEASE['ui/CertainSinclairCards'].split(),'Cards dependencies')
    for hook in ('CutReady','CaptureCut','ReleaseCut'):
        body=cards.split('static void '+hook+'(',1)[1].split('static void ',1)[0]
        require('cut.Restore();' in body,hook+' restore')
    def rebrand_from_v2271(text):
        return (text.replace('2.27.1.0','2.28.0.0').replace('2.27.1','2.28')
                    .replace('FutureSinclair','CertainSinclair')
                    .replace('Future Sinclair','Certain Sinclair')
                    .replace('local.futuresinclair.','local.certainsinclair.'))
    for plugin in RELEASE:
        old_rel=plugin.replace('CertainSinclair','FutureSinclair')+'.cs'
        require(read(plugin+'.cs')==rebrand_from_v2271(read('../v2271/'+old_rel)),plugin+' rename/version-only drift')
    contains('ui/CertainSinclairSkillFrames.cs','1101801=>ATTRIBUTE_TYPE.INDIGO',
        '1101802=>ATTRIBUTE_TYPE.CRIMSON','Rules.Green(id)=>ATTRIBUTE_TYPE.SHAMROCK',
        'Rules.Third=>ATTRIBUTE_TYPE.VIOLET','"SetStart",5','"Clear",0,nameof(BandReset)')
    contains('ui/Images.cs','new Vector2(.52191943f,.10018051f)','LoadImage_Injected','GCHandleType.Pinned')
    contains('ui/LimtoFrames.cs','__1.GetID()','slot.ShownSkillId','BandReset','QueueIcon','QueueFrames',
             'RowBound','GridBound','Rules.FieldBound','slot.ShownLocked')
    contains('ui/Bridge.cs','if(Battle225.Limto)return actual','!Battle225.Limto&&StageController')
    contains('ui/CertainSinclairText.cs','LimtoDisplayNames','LimtoSync','LimtoStart','LimtoResult')
    contains('voice/VoiceTimeline.cs','SkinPlayed(int __1,bool __result)','Rules.StoryAllowed','Rules.QuietStar',
             'VoiceRouter.Busy','VoiceCaptions.HideBubble();Finish()')
    contains('voice/VoiceRouter.cs','GetUnitOrSkinVoiceID','VoiceGenerator.LimtoVoiceVolume','fieldGate.Reset()',
             'fieldGate.Pause','StagePaused','RefreshField','Silence();rules=new RoundRules()')
    contains('shin/StarNative.cs','AllowFade','native.transform.parent!=view.SkinPivot','Battle225.Ghost(actor)',
             's.Projected','StageController.EndStage','StageController.StartStage','StopEmittingAndClear','S8_Future_211')
    contains('coin/CoinShowcase.cs','class LimtoFirst','Shows.FieldBound(a,asset,motion)',
             'a._playableDirector.playableAsset!=c.BoundField','!a.IsRunningTimeline','c.Viewer.GetSkillActor()==v',
             'c.Slot.timelineAssets[0]!=c.Pick','dir.SetGenericBinding(track,anim)','ClearGenericBinding(cast.Animation)')
    contains('ui/Bridge.cs','Battle225.Original(v.Appearance,v)','return PlannedBranch(v.Appearance.GetInstanceID())')
    contains('ui/LimtoFrames.cs','Live.FieldForm(id)')
    field=read('shin/StarNative.cs').split('sealed class FieldPass',1)[1].split('// Only the child effect',1)[0]
    for token in ('GetDownloadSizeAsync(Key)','check.Result!=0','Addressables.Release<long>',
                  'Addressables.Release<GameObject>','finally{Release();}','DarkCurtain','WhiteFlash',
                  'FieldRules.Curtain','FieldRules.Flash','FieldRules.Slash','Raise(Owner);Raise(target)',
                  'Fx_MSing_ScreenSlash','Fx_Hit_Screen/pivot','Fx_Tornado/Pivot','Fx_Hit (2)/pivot',
                  'real.CalledOnDieInView','player.IsCancel','Hide();return true','Obj.Destroy(root)',
                  'GetComponentInParent(Il2CppType.Of<Canvas>())','bottom=Math.Max(bottom','ps.Simulate('):
        require(token in field,token)
    require(field.index('check.Result!=0')<field.index('Addressables.LoadAssetAsync') and
            not any(token in field for token in ('PlayProduce','DownloadDependencies','Of<Camera>()',
              'camera.transform.position=','camera.cullingMask=','camera.orthographicSize=','AddComponent(Il2CppType.Of<Canvas>')),
            'field cache / camera / HUD')
    contains('shin/StarNative.cs','if(!field.Tick())CloseField()','CloseField();','old?.Dispose();',
             'finally{Reset();blocked=false;version=0;}','Fx.End(__instance)')
    contains('shin/StarHud.cs','if (Battle225.Limto) { Clear(); return; }','Battle225.Original(actor,view)',
             'StageController.StartStage','StageController.EndStage','PresentationCheck:MonoBehaviour')
    require('Unexpected battle HUD hierarchy' not in read('shin/StarHud.cs'),'HUD layout dependency')
    require('SetEffect_Label' not in read('shin/StarNative.cs'),'native label ownership')
    require('ref string __result' not in ''.join(read(x) for x in HERE.glob('*/*.cs')),'string result')
    contains('ui/LimtoFrames.cs','._charge','._readyFlash','._resonanceCount','._ringInner','._ringOuter',
             '._atkTypeBg','._fades','fade.Fallback=WithRgb','fade.Back=WithRgb','slot._grayMaterial',
             'EvadeArt.Draw','GetSkillIconID()','GetGaksungLevel()','slot.ShownSkillId!=0','target.SetColor(next)')
    require(all(key not in read('ui/LimtoFrames.cs') for key in
        ('._attrShown','._ringAttr','._chargeAttr','._atkTypeBg.sprite','SetActive(','PlannedBranch','Command.')),'native layers')
    contains('ui/Icons.cs','EvadeArt.Matches','EvadeArt.Draw','Visible(slot._guardIcon)','Visible(slot._breakIcon)',
             'Visible(slot._emptyIcon)','if(!evade&&tier==0)return;')
    canvas=read('ui/Icons.cs').split('static void BeforeCanvas()',1)[1].split('internal static void Poll()',1)[0]
    require(canvas.index('SyncBands();')<canvas.index('dirty.Count==0'),'dynamic band timing')
    contains('ui/CertainSinclairSkillFrames.cs','Retire(slot);','EvadeArt.Matches','sync:__1','nameof(Roster)',
             'Owner.BannerEvade','model:Action?._skill','model:__0?.skillModel','model:__1')
    require('Canvas.add_preWillRenderCanvases' in cards and 'Canvas.remove_preWillRenderCanvases' in cards
            and 'src.name!="11018"' in cards and 'CollectPreviews()' in cards,'skin scheduling')
    contains('voice/VoiceRules.cs','bool CanAdmit(','void Commit(','if (!play()) return false;','state.Commit(slot, now);')
    contains('voice/VoiceRouter.cs','TryRoute(rules','Field && VoiceTimeline.Quiet','if (!played) return false;')
    contains('voice/Sim.cs','FS_V228_TEST_GATE','VoiceRouter.TryRoute','retry starts')
    contains('Battle225.cs','enum Mode { Unknown, Normal, Limto }','catch { return Mode.Unknown; }')
    require(read('coin/CoinShowcase.cs').count('Battle225.Normal')==5,'three-state launch checks')
    contains('voice/VoiceLobby.cs','il2cpp_object_unbox','Marshal.ReadInt32','GC.KeepAlive(pair)')
    require('_currentSelectedPersonality?.Item1' not in read('voice/VoiceLobby.cs'),'forbidden ValueTuple Item1')
    for file in ('VoiceConfig.cs','VoiceText.cs'):
        require(read('voice/'+file)==read('../v2241/voice/'+file).replace('namespace FutureSinclair.Voice221','namespace CertainSinclair.Voice221'),'lobby drift '+file)
    return {k:v for k,v in proof.items() if k!='inputs'}

def assets():
    for _,_,old,backup in CACHES:
        require(digest(ROOT/'outputs'/backup)==old,backup)
    require(digest('shin/Shin216.data')==SHIN==digest('../v2241/shin/Shin216.data'),'shin data')
    require(digest('carrier/11018_226.data')==CARRIER==digest(HERE.parent/'v226/carrier/11018_226.data'),'carrier drift')
    require([Path(n).name for n,*_ in CACHES]==['11018_228.data','Shin216.data'],'two caches only')
    require(digest('pack/runtime.json')==RUNTIME==digest(TEMPLATE/'runtime.json'),'loader manifest')
    require((HERE/'pack/CertainSinclair.ps1').read_bytes().startswith(b'\xef\xbb\xbf'),'PowerShell 5.1 UTF-8 BOM')
    from sd import plugin_art
    art=plugin_art()
    wav=tree(HERE/'voice/wav')
    from sd import extract,verify_evade
    pins=verify_evade()
    from PIL import Image
    default,layout=extract()
    with Image.open(HERE/'ui/Art/Default.png') as actual:
        require(actual.mode=='RGBA' and actual.size==default.size and actual.tobytes()==default.tobytes(),'Default.png')
    evade_dir = os.environ.get('CS_EVADE_PREVIEW_DIR')
    if evade_dir:
        for file,pin in pins.items():
            require(digest(Path(evade_dir)/('B_'+file))==pin,file)
    require(max(map(abs,layout['anchorErrorPx']))<=.5,'SD alignment')
    portraits=tree(HERE/'carrier/art')
    require(len(art)==11 and len(portraits)==8 and not set(art)&set(portraits) and
            {**art,**portraits}==tree(HERE.parent/'v226/ui/Art'),'portrait migration')
    manifest=load('voice/manifest.json')
    require(len(wav)==40 and wav==tree(HERE.parent/'v2225_voice/wav')==
            {k+'.wav':v['sha256'] for k,v in manifest['files'].items()},'WAV')
    title='首次 S7「真-真镇终斩」/ 943-A（12.40s 预算）'
    old=(HERE.parent/'v2225_voice/mapping.json').read_bytes()
    require((HERE/'voice/mapping.json').read_bytes()==old.replace('真-真终斩'.encode(),'真-真镇终斩'.encode())
            and title in read('voice/mapping.json'),'mapping delta')
    expected=load('../v2225_voice/manifest.json')
    expected['mapping']=digest('voice/mapping.json')
    require(manifest==expected,'manifest delta')
    return dict(layout=layout,evade=pins,art=len(art),portraits=portraits,wav=len(wav),mapping=expected['mapping'])

def run():
    gate()
    from common import baseline
    initial=baseline(start=True)
    before=inputs()
    carrier=check_carrier()
    media=assets()
    hooks=projection()
    static_contract([f'T{i:02d}' for i in range(1,31)])
    counts={}
    sims={}
    for part,count in [('coin',34),('ui',20),('shin',5),('voice',25)]:
        exe=compile_local(part,'Sim',SIM[part])
        ids=[f'T{i:02d}' for i in range(1,count+1)]
        args=['mapping.json'] if part=='voice' else []
        proc=subprocess.run(['dotnet',str(exe),*args,*ids],cwd=exe.parent,
                            stdout=subprocess.PIPE,text=True,encoding='utf8')
        print(part,proc.stdout,flush=True)
        proc.check_returncode()
        require(re.findall(r'^PASS (T\d\d)$',proc.stdout,re.M)==ids,part)
        counts[part]=count
        sims[part]=dict(sha256=digest(exe),report=proc.stdout.splitlines())
    require(before==inputs(),'inputs changed')
    save('tests.json',dict(version=VERSION,audit=digest("audit.json"),baseline=initial,inputs=before,passed=counts,simulations=sims,
         assets=media,carrier=carrier,hooks=hooks,scope='Managed offline simulations, no NRT or game launch. Pinned interop + native slot audit, separate build IL gate.'))
    print('PASS',counts)

if __name__=='__main__':
    run()
