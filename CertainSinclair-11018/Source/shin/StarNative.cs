// Local presentation adapter v2.28. No scene director or character prefab is spawned.
// Build against the user's existing IL2CPP Unity and BepInEx public assemblies.
using System;
using System.Collections.Generic;
using SD;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Timeline;
using UnityEngine.Rendering;
using Limtochess;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using Il2CppInterop.Runtime;
using Obj = UnityEngine.Object;

[assembly:System.Reflection.AssemblyVersion("2.28.0.0")]
[assembly:System.Reflection.AssemblyFileVersion("2.28.0.0")]

namespace CertainSinclair.Native
{
 [BepInPlugin("local.certainsinclair.star.native.211","Certain Sinclair - Story FX","2.28")]
 [BepInProcess("LimbusCompany.exe")]
 public sealed class Plugin:BasePlugin
 {
    Harmony h;
    Cleanup pulse;
    public override void Load()
    {
        Fx.Log = s=>Log.LogInfo(s);
        Fx.Warn = s=>Log.LogWarning(s);
        try
        {
            if((int)MOTION_DETAIL.S8!=14) throw new NotSupportedException("S8 layout");
            h=new Harmony("local.certainsinclair.star.native.211");
            pulse=AddComponent<Cleanup>();
            h.PatchAll(typeof(Plugin).Assembly);
            Log.LogInfo("Story FX ready. Schemacraft S7, S8 and 11018 awake Shin. Local cache only.");
        }
        catch(Exception e){h?.UnpatchSelf();if(pulse!=null)Obj.Destroy(pulse);Log.LogError("Story FX off: "+e.Message);}
    }
    public override bool Unload(){h?.UnpatchSelf();if(pulse!=null)Obj.Destroy(pulse);Shin.Clear();Fx.Reset();return true;}
 }

 [HarmonyPatch(typeof(CharacterAppearance),nameof(CharacterAppearance.BindTimelineTracks),
     new Type[]{typeof(TimelineAsset),typeof(bool),typeof(MOTION_DETAIL),typeof(int)})]
 static class Motion
 {
    [HarmonyPostfix] static void Postfix(CharacterAppearance __instance,TimelineAsset __0,MOTION_DETAIL __2)
    {Fx.Bound(__instance,__0,__2);}
 }
 [HarmonyPatch(typeof(CharacterAppearance),nameof(CharacterAppearance.Update),new Type[]{})]
 static class Frame
 {
    [HarmonyPostfix] static void Postfix(CharacterAppearance __instance){Fx.Tick(__instance);Shin.Tick(__instance);}
 }
 [HarmonyPatch(typeof(StageController),nameof(StageController.StartStage),new Type[]{})]
 static class NewBattle { [HarmonyPrefix] static void Prefix()=>Fx.Boundary(); }
 [HarmonyPatch(typeof(StageController),nameof(StageController.EndStage),new Type[]{})]
 static class LeaveBattle { [HarmonyPrefix] static void Prefix()=>Fx.Boundary(); }

 // IdleDrift stores the original gradient and scales it separately from renderers.
 // Exclude only the two systems on an owned Shin, never the unit or its movement.
 [HarmonyPatch(typeof(LimtoFeature_IdleDrift),nameof(LimtoFeature_IdleDrift.ApplyParticleAlpha),
     new Type[]{typeof(LimtoFeature_IdleDrift.ParticleSlot),typeof(float)})]
 static class KeepGold {
    [HarmonyPrefix] static bool Prefix(LimtoFeature_IdleDrift.ParticleSlot __0){
        try{return Shin.AllowFade(__0);}catch(Exception){return true;}
    }
 }
 // Observe pooled actors without detouring a disable method.
 public sealed class Cleanup:MonoBehaviour
 {
    public Cleanup(IntPtr ptr):base(ptr){}
    bool warned;
    public void OnDisable()=>Fx.Reset();
    public void LateUpdate()
    {
        try{Fx.Sweep();Shin.Sweep();}
        catch(Exception e){
            if(!warned){warned=true;Fx.Warn("Appearance cleanup: "+e.Message);}
        }
    }
 }
 [HarmonyPatch(typeof(CharacterAppearance),nameof(CharacterAppearance.OnSkillEnd),new Type[]{})]
 static class ClearSkill
 {
    [HarmonyPrefix] static void Prefix(CharacterAppearance __instance){Fx.End(__instance);}
 }

 // 11018 appearance only. Use the game's Shin visual without creating a gameplay buff.
 internal static class Shin
 {
    const string Label="Shin";
    const string Leaf="Fx_BaseFx_Buff_Sin";
    const string Host="Fx_PC_Sinclair_NightDrifter_Buff_DrunkAwakening";
    const string Tag="[Transform,Fixed]ScaleAndPositionPivot/[Transform]PivotForAnim/[Transform]DefaultEffectPivot/Word_Last_1 (4)/Particles/S8_Future_211";
    const string Flame="Pivot/Move_Shaodw1", Dust="Pivot/Particle";
    const BUFF_UNIQUE_KEYWORD Awake=BUFF_UNIQUE_KEYWORD.DrunkAwakeningAlly;
    static readonly Dictionary<int,State> actors=new Dictionary<int,State>();
    static readonly Dictionary<int,CharacterAppearance> ignored=new Dictionary<int,CharacterAppearance>();
    static readonly List<int> stale=new List<int>();
    static readonly HashSet<IntPtr> gold=new();
    internal static bool AllowFade(LimtoFeature_IdleDrift.ParticleSlot slot){
        if(gold.Count==0||slot==null)return true;
        var ps=slot.System;
        return !ps||!gold.Contains(ps.Pointer);
    }
    internal static void Sweep()
    {
        stale.Clear();
        foreach(var pair in actors)
            if(pair.Value.Stale())stale.Add(pair.Key);
        foreach(int id in stale)if(actors.Remove(id,out var s))s.Clear();
        if(Time.frameCount%60!=0)return;
        stale.Clear();
        foreach(var pair in ignored)
            stale.Add(pair.Key);
        foreach(int id in stale)ignored.Remove(id);
    }
    static bool warned;
    static void Note(string s){Fx.Log("11018 | Shin: "+s);}
    static void Problem(string s){Fx.Warn("11018 | Shin: "+s);}

    // The mask owns only renderers that it hid. Leave already hidden ones untouched.
    sealed class Mask
    {
        readonly List<ParticleSystemRenderer> held=new List<ParticleSystemRenderer>();
        internal void Apply(Transform tr,bool hide)
        {
            if(!hide || tr==null){Restore();return;}
            foreach(var r in held)if(r!=null && !r.forceRenderingOff)r.forceRenderingOff=true;
            if(held.Count!=0)return;
            var all=tr.GetComponentsInChildren(Il2CppType.Of<ParticleSystemRenderer>(),true);
            for(int j=0;j<all.Length;++j){
                var r=all[j]?.Cast<ParticleSystemRenderer>();
                if(r==null||!r.enabled||r.forceRenderingOff)continue;
                held.Add(r);r.forceRenderingOff=true;
            }
        }
        internal void Restore()
        {
            foreach(var r in held)try{if(r!=null)r.forceRenderingOff=false;}catch(Exception){}
            held.Clear();
        }
    }

    static bool Ready(GameObject go)
    {
        return go!=null && go.name.StartsWith(Leaf,StringComparison.Ordinal)
            &&go.transform.Find(Flame)!=null &&go.transform.Find(Dust)!=null;
    }
    static GameObject FromList(BattleEffectList bank)
    {
        if(bank==null)return null;
        var entries=bank.Effects_Label;
        if(entries==null)return null;
        for(int i=0;i<entries.Count;i++){
            var e=entries[i];
            if(e!=null&&e.label==Label&&Ready(e.effectObj))return e.effectObj;
        }
        return null;
    }
    static GameObject Registered()
    {
        var mgr=BattleEffectManager.Instance;
        if(mgr==null)return null;
        var src=FromList(mgr.battleEffectList);
        var additional=mgr.battleEffectLists_next;
        if(additional!=null)
            for(int i=0;src==null && i<additional.Count;++i)src=FromList(additional[i]);
        return src;
    }
    static GameObject HostFor(BattleUnitView view)
    {
        var dict=view._effects_ability;
        if(dict!=null && dict.TryGetValue(Awake,out var entry) && entry!=null){
            var obj=entry.effectObj;
            if(obj!=null&&obj.activeInHierarchy&&obj.transform.Find(Leaf)!=null)return obj;
        }
        // Also cover clients that pool the effect by source, instead of by keyword.
        var back=view.ViewEffectRootBack;
        if(back!=null){
            for(int i=0;i<back.childCount;i++){
                var t=back.GetChild(i);
                if(t!=null&&t.gameObject.activeInHierarchy&&t.name.StartsWith(Host,StringComparison.Ordinal)
                   &&t.Find(Leaf)!=null)return t.gameObject;
            }
        }
        return null;
    }

    internal static void Tick(CharacterAppearance actor)
    {
        if(actor==null)return;
        int id=actor.GetInstanceID();
        if(ignored.TryGetValue(id,out var skip)){
            if(skip!=null&&skip==actor)return;
            ignored.Remove(id);
        }
        try{
            if(actors.TryGetValue(id,out var s)&&(s.owner==null||s.owner!=actor)){
                actors.Remove(id);s.Clear();s=null;
            }
            var view=actor.GetView();
            if(view==null||FlameRules.Inactive(actor)||view.Appearance!=actor||view.unitModel==null){s?.Clear();return;}
            var model=view.unitModel;
            if(model.GetOriginUnitID()!=Battle225.Id && model.GetUnitOrSkinID()!=Battle225.Id){
                if(s==null)ignored[id]=actor;
                s?.Clear();return;
            }
            if(Battle225.Ghost(actor)){s?.Clear();return;}
            if(s==null)actors[id]=s=new State{owner=actor};
            if(model.IsSkinUnit()){
                // The packaged backup can still be spawned by the original unit script.
                s.Projected(model.GetOriginUnitID()==Battle225.Id ? HostFor(view) : null);
                return;
            }
            if(s.projected)s.Clear();
            if(!s.Matches(actor)){s.Clear();return;}
            if(FlameRules.Departed(view.unitModel)){
                s.Clear();return;
            }
            s.Step(actor,view);
        }catch(Exception e){
            Forget(actor);
            ignored[id]=actor;
            if(!warned){warned=true;Problem("keeping local visual. "+e.GetType().Name+" "+e.Message);}
        }
    }
    internal static void Forget(CharacterAppearance actor)
    {
        if(ReferenceEquals(actor,null))return;
        try{
            int id=actor.GetInstanceID();ignored.Remove(id);
            if(actors.TryGetValue(id,out var s)){actors.Remove(id);s.Clear();}
        }catch(Exception e){Problem("cleanup: "+e.Message);}
    }
    internal static void Clear()
    {
        foreach(var s in actors.Values)s.Clear();
        actors.Clear();ignored.Clear();gold.Clear();
    }

    sealed class State
    {
        internal CharacterAppearance owner;
        GameObject host,native;
        readonly FlameRules routeState=new FlameRules();
        Transform backup;
        ParticleSystem fire,dust;
        bool cloned,verified,failed,star;
        double probe;
        float running;
        readonly Mask oldMask=new Mask(), nativeMask=new Mask();
        string route;
        internal bool projected;
        IntPtr fireId,dustId;
        Transform tag;
        internal bool Matches(CharacterAppearance actor){
            if(!tag)tag=actor.transform.Find(Tag);
            return tag!=null;
        }
        internal bool Stale(){
            if(FlameRules.Inactive(owner))return true;
            var view=owner.GetView();
            return view==null||view.Appearance!=owner;
        }
        internal void Projected(GameObject obj){
            if(!projected||obj!=host){
                Clear();projected=true;host=obj;
                backup=obj?obj.transform.Find(Leaf):null;
            }
            oldMask.Apply(backup,true);
        }

        void Detach()
        {
            gold.Remove(fireId);gold.Remove(dustId);fireId=dustId=IntPtr.Zero;
            try{
                if(native!=null && cloned){
                    if(fire!=null)fire.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                    if(dust!=null)dust.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                    native.SetActive(false);
                    Obj.Destroy(native);
                }
            }catch(Exception e){Problem("detach "+e.Message);}
            nativeMask.Restore();native=null;cloned=false;
            fire=null;dust=null;verified=false;running=0;
        }
        internal void Clear()
        {
            bool active=backup!=null;
            Detach();oldMask.Restore();
            projected=false;host=null;backup=null;routeState.Reset();star=false;failed=false;probe=0;
            if(active)Note("status or appearance ended, released");
        }

        void Begin(BattleUnitView view)
        {
            // No chapter load or network request. The exact particle graph is
            // bundled in the DrunkAwakening visual of this installation.
            try{
                var src=Registered();
                if(src!=null){Attach(view,src,true);return;}
            }catch(Exception e){Detach();Problem("label unavailable, using package: "+e.Message);}
            Attach(view,backup.gameObject,false);
        }

        static ParticleSystem Validate(Transform branch)
        {
            if(branch==null)throw new InvalidOperationException("Shin branch missing");
            var ps=branch.GetComponent<ParticleSystem>();
            var rr=branch.GetComponent<ParticleSystemRenderer>();
            if(ps==null || rr==null || !rr.enabled || rr.sharedMaterial==null || rr.sharedMaterial.shader==null
               || !rr.sharedMaterial.shader.isSupported)throw new InvalidOperationException("Shin renderer unavailable");
            return ps;
        }

        void Attach(BattleUnitView view,GameObject src,bool registered)
        {
            // No global effect list is modified. Only use the game's label API if
            // its registry already resolves Shin to this exact stock prefab.
            if(!Ready(src))throw new InvalidOperationException("bad Shin source");
            Validate(src.transform.Find(Flame));Validate(src.transform.Find(Dust));
            var labels=view._effectsByLabel;
            Effect_Label prior=null;
            if(labels!=null)labels.TryGetValue(Label,out prior);
            if(prior!=null && prior.effectObj!=null && prior.effectObj.activeInHierarchy){
                if(!Ready(prior.effectObj))throw new InvalidOperationException("unrecognized live label");
                native=prior.effectObj;
                route="existing Shin";
            }
            if(native==null){
                // The original is a self-contained, script-free effect. Always clone a
                // self-owned visual on the skin layer so _effectsByLabel is never polluted
                // and losing DrunkAwakeningAlly reliably stops and destroys our flame.
                var skin=view.SkinPivot;
                if(skin==null)throw new InvalidOperationException("missing skin pivot");
                native=Obj.Instantiate((Obj)src,skin,false).Cast<GameObject>();
                cloned=true;
                native.name="CertainSinclair 2231 Shin";
                route=registered?"registered Shin prefab (SKIN)":"packaged Shin (SKIN)";
                var renderers=native.GetComponentsInChildren(Il2CppType.Of<ParticleSystemRenderer>(),true);
                for(int n=0;n<renderers.Length;n++){
                    var rr=renderers[n]?.Cast<ParticleSystemRenderer>();
                    if(rr!=null && rr.enabled)rr.forceRenderingOff=false;
                }
                if(!native.activeSelf)native.SetActive(true);
            }
            fire=Validate(native.transform.Find(Flame));dust=Validate(native.transform.Find(Dust));
            if(!native.activeInHierarchy)throw new InvalidOperationException("inactive Shin");
            if(cloned){
                if(Battle225.Limto){
                    gold.Add(fireId=fire.Pointer);
                    gold.Add(dustId=dust.Pointer);
                }
                if(!fire.isPlaying)fire.Play(false);
                if(!dust.isPlaying)dust.Play(false);
            }
            Note("native visual attached from "+route);
        }

        void UpdateStar(CharacterAppearance who,BattleUnitView view,double now)
        {
            bool active=routeState.Hide(who,view,now);
            if(star!=active)Note(active?"story owns flame":"story finished, awake flame resumed");
            star=active;
        }

        internal void Step(CharacterAppearance who,BattleUnitView view)
        {
            double now=Time.unscaledTimeAsDouble;
            // TransformViewSync may replace SkinPivot without destroying the view.
            if(cloned&&(native==null||native.transform.parent!=view.SkinPivot))Clear();
            if(host==null && now<probe)return;
            var go=HostFor(view);
            if(go==null || go!=host || backup==null){
                Clear();
                if(go==null){probe=now+.06;return;}
                host=go;backup=go.transform.Find(Leaf);
                if(backup==null)return;
                Note("DrunkAwakeningAlly visual entered");
            }
            UpdateStar(who,view,now);
            if(!failed){
                try{
                    if(!verified && fire==null)Begin(view);
                    if(fire!=null || verified){
                        if(native==null || fire==null || dust==null || !native.activeInHierarchy)
                            throw new InvalidOperationException("native effect stopped");
                        if(!verified){
                            if(fire.particleCount>0 && dust.particleCount>0){
                                verified=true;
                                Note("Shin alive: flame="+fire.particleCount+" dust="+dust.particleCount+"; local flame masked");
                            }else{
                                if(!star && Time.timeScale>0)running+=Time.unscaledDeltaTime;
                                if(running>2.5f)throw new InvalidOperationException("no active native flame/dust");
                            }
                        }
                    }
                }catch(Exception ex){
                    Detach();failed=true;
                    Problem("using packaged awake flame: "+ex.GetType().Name+" "+ex.Message);
                }
            }
            // Hide the new emitter during warm-up; hand over both renderers together.
            // The story branch is independent and stays in control between S8 coins.
            nativeMask.Apply(native==null||!cloned?null:native.transform,star||!verified);
            oldMask.Apply(backup,star||verified||(native!=null&&!cloned));
        }
    }
 }

 internal static class Fx
 {
    const string Key="Produce/ProduceObject_a1c9p3_r1";
    const string Timeline="Sinclair_Future_Produce_943_Coin_";
    const string Battle="[Transform,Fixed]ScaleAndPositionPivot/[Transform]PivotForAnim/";
    const string D=Battle+"[Transform]DefaultEffectPivot/";
    const string A=Battle+"[Transform,Fixed]EffectsRoot/";
    const string Story="Produce_Animation/";
    const string G=Story+"Effect/";
    const string S=Story+"Sinclair/400013_Sinclair_FutureAppearance/"+A;
    const string Enemy=Story+"RingFather/1331_RingFinger_FatherAppearance/";
    internal static Action<string> Log=s=>{};
    internal static Action<string> Warn=s=>{};
    static FieldPass field;
    static CharacterAppearance actor;
    static int version,coin;
    static double started;
    static int load;
    static bool blocked,staging;
    static AsyncOperationHandle<long> size;
    static AsyncOperationHandle<GameObject> asset;
    static readonly List<Mount> items=new List<Mount>();
    static bool Named(TimelineAsset t,int n)
    {
        if(t==null)return false;
        var want=Timeline+n;return t.name==want||t.name==want+"(Clone)";
    }
    static void Drain()
    {
        int stage=load;load=0;
        try{
            if(stage==1&&size.IsValid()) Addressables.Release<long>(size);
            if(stage==2&&asset.IsValid()) Addressables.Release<GameObject>(asset);
        }catch(Exception e){Warn("Handle release: "+e.Message);}
        size=default;asset=default;
    }
    static void CloseField()
    {
        var old=field;field=null;
        old?.Dispose();
    }
    internal static void Reset()
    {
        CloseField();
        actor=null;
        for(int i=items.Count-1;i>=0;--i)items[i].Undo();
        items.Clear();coin=0;staging=false;Drain();
    }
    internal static void Sweep()
    {
        if(field!=null){
            try{if(!field.Tick())CloseField();}
            catch(Exception e){CloseField();Warn("Field FX released: "+e.Message);}
        }
        if(!ReferenceEquals(actor,null)&&(actor==null||!actor.isActiveAndEnabled))Reset();
    }
    internal static void Boundary(){
        try{Shin.Clear();}finally{Reset();blocked=false;version=0;}
    }
    internal static void End(CharacterAppearance who)
    {
        if(field!=null&&(field.Owner==null||field.Owner==who))CloseField();
        if(ReferenceEquals(actor,null))return;
        try{if(actor==null||actor==who)Reset();}catch(Exception e){Fail(e);}
    }
    static void Fail(Exception e)
    {
        Reset();
        if(!blocked)Warn("Using packaged effects. "+e.GetType().Name+": "+e.Message);
        blocked=true;
    }
    internal static void Bound(CharacterAppearance who,TimelineAsset t,MOTION_DETAIL motion)
    {
        if(field!=null&&field.Owner==who)CloseField();
        if(motion==MOTION_DETAIL.S7){
            End(who);
            if(who==null||t==null||!Battle225.Limto)return;
            try{
                var v=who.GetView();
                if(!Battle225.Original(who,v))return;
                var skill=v.SkillPresentationViewer??v.GetCurrentSkillViewer()??v.GetTimelineSkillViewer();
                if(skill==null||skill.IsEnd||skill.IsCancel||skill.GetSkillActor()!=v||
                   !FieldRules.Match(t.name,(int)motion,skill.GetSkillID(),true,true))return;
                CloseField();
                field=new FieldPass(who,t,v.SkillPresentationVersion,skill.Pointer);
                field.Load();
            }catch(Exception e){CloseField();Warn("Field FX skipped: "+e.Message);}
            return;
        }
        if(blocked)return;
        if(motion!=MOTION_DETAIL.S8){End(who);return;}
        try{
            int c=Named(t,1)?1:Named(t,2)?2:Named(t,3)?3:0;
            if(c==0||who==null){End(who);return;}
            var view=who.GetView();
            if(!Battle225.Original(who,view)){End(who);return;}
            var viewer=view.SkillPresentationViewer??view.GetCurrentSkillViewer()??view.GetTimelineSkillViewer();
            if(viewer==null||viewer.IsCancel||viewer.IsEnd||viewer.GetSkillID()!=1101806||
                viewer.GetSkillActor()!=view){End(who);return;}
            if(actor!=null && actor!=who)return;
            if(actor==who && version==view.SkillPresentationVersion){coin=c;return;}
            Reset();
            // Only the private v2.11 appearance has this inactive capability marker.
            if(!who.transform.Find(D+"Word_Last_1 (4)/Particles/S8_Future_211"))return;
            started=Time.unscaledTimeAsDouble;
            actor=who;version=view.SkillPresentationVersion;coin=c;
            size=Addressables.GetDownloadSizeAsync(Key);
            load=1;
            Log("1101806: checking cached story FX.");
        }catch(Exception e){Fail(e);}
    }
    internal static void Tick(CharacterAppearance who)
    {
        if(ReferenceEquals(actor,null))return;
        try{
            if(actor==null||Time.unscaledTimeAsDouble-started>45){Reset();return;}
            if(who!=actor||staging)return;
            if(!Battle225.Original(who,who.GetView())){Reset();return;}
            if(load==1){
                if(!size.IsValid())throw new InvalidOperationException("No cache handle");
                if(!size.IsDone)return;
                if(size.Status!=AsyncOperationStatus.Succeeded||size.Result!=0)
                    throw new InvalidOperationException("Local dependency set unavailable");
                Drain();
                asset=Addressables.LoadAssetAsync<GameObject>((Il2CppSystem.Object)Key);load=2;
            }
            if(load!=2)return;
            if(items.Count==0){
                if(!asset.IsValid())throw new InvalidOperationException("No asset handle");
                if(!asset.IsDone)return;
                if(asset.Status!=AsyncOperationStatus.Succeeded||asset.Result==null)
                    throw new InvalidOperationException("No cached story prefab");
                staging=true;
                try{Attach(asset.Result.transform,who.transform);}finally{staging=false;}
            }
            for(int i=0;i<items.Count;i++)items[i].Check();
        }catch(Exception e){Fail(e);}
    }

    // A field cast never takes the producer, changes a camera, or touches a Canvas.
    // Only the child particle trees are borrowed. Render them against the character
    // director, including when the presentation skips frames at double speed.
    sealed class FieldPass
    {
        const string Lens="Produce_Camera_Pivot/RotatePivotX/RotatePivotMinus/Produce_Camera/camPivot/";
        const string Cut=Lens+"Fx_MSing_ScreenSlash/";
        internal readonly CharacterAppearance Owner;
        readonly TimelineAsset timeline;
        readonly int generation;
        readonly IntPtr viewer;
        readonly FieldRules clock=new();
        readonly double start=Time.unscaledTimeAsDouble;
        readonly FieldRules.Leases restore=new();
        readonly List<Emitter> particles=new();
        readonly List<Material> privateMaterials=new();
        AsyncOperationHandle<long> check;
        AsyncOperationHandle<GameObject> story;
        int phase;
        bool mounted,raised;
        CharacterAppearance target;
        Camera camera;
        GameObject root;
        Sprite square;
        SpriteRenderer curtain,flash;
        int layer,sorting;
        float bottom=.24f;
        internal FieldPass(CharacterAppearance owner,TimelineAsset asset,int version,IntPtr pointer)
        {Owner=owner;timeline=asset;generation=version;viewer=pointer;}

        internal void Load()
        {
            check=Addressables.GetDownloadSizeAsync(Key);phase=1;
            Log("1101805 | 943A field | checking local FX");
        }
        void Release()
        {
            var pending=phase;phase=0;
            try{
                if(pending==1&&check.IsValid())Addressables.Release<long>(check);
                if(pending==2&&story.IsValid())Addressables.Release<GameObject>(story);
            }catch(Exception e){Warn("Field handle: "+e.Message);}
            check=default;story=default;
        }
        void Fetch()
        {
            if(phase==1){
                if(!check.IsValid()){Release();return;}
                if(!check.IsDone)return;
                if(check.Status!=AsyncOperationStatus.Succeeded||check.Result!=0){
                    Release();Warn("943A field using local carrier only");return;
                }
                Release();
                story=Addressables.LoadAssetAsync<GameObject>((Il2CppSystem.Object)Key);phase=2;
            }
            if(phase!=2||mounted)return;
            if(!story.IsValid()){Release();return;}
            if(!story.IsDone)return;
            if(story.Status!=AsyncOperationStatus.Succeeded||!story.Result||
               !story.Result.name.StartsWith("ProduceObject_a1c9p3_r1",StringComparison.Ordinal)){
                Release();return;
            }
            mounted=true;
            AttachField(story.Result.transform);
        }

        static void Safe(Action f)
        {
            try{f();}catch(Exception e){Warn("Field cleanup: "+e.Message);}
        }
        void Lower()
        {
            restore.Clear(e=>Warn("Field order restore: "+e.Message));
            raised=false;
        }
        void Hide()
        {
            if(root)root.SetActive(false);
            foreach(var p in particles)p.Hide();
            Lower();
        }
        internal void Dispose()
        {
            try{
                if(root)Safe(()=>root.SetActive(false));
                foreach(var p in particles)Safe(p.Hide);
                Lower();
                if(root)Safe(()=>Obj.Destroy(root));
                if(square)Safe(()=>Obj.Destroy(square));
                foreach(var mat in privateMaterials)if(mat)Safe(()=>Obj.Destroy(mat));
                particles.Clear();privateMaterials.Clear();
            }finally{Release();}
        }
        // Save both the layer and order. Respect later changes made by the game.
        void Raise(CharacterAppearance body)
        {
            var list=body.GetComponentsInChildren(Il2CppType.Of<Renderer>(),true);
            for(int j=0;j<list.Length;j++){
                var r=list[j]?.TryCast<Renderer>();
                if(!r||r.GetComponentInParent(Il2CppType.Of<Canvas>())!=null)continue;
                int l=r.sortingLayerID,o=r.sortingOrder;
                int n=FieldRules.Subjects+Math.Clamp(o,-200,200);
                restore.Add(()=>{
                    if(!r)return;
                    if(r.sortingOrder==n)r.sortingOrder=o;
                    if(r.sortingLayerID==sorting)r.sortingLayerID=l;
                });
                r.sortingLayerID=sorting;r.sortingOrder=n;
            }
            var pivot=body.GetView()?.SkinPivot;
            var scope=pivot&&body.transform.IsChildOf(pivot)?pivot:body.transform;
            var groups=scope.GetComponentsInChildren(Il2CppType.Of<SortingGroup>(),true);
            for(int j=0;j<groups.Length;j++){
                var g=groups[j]?.TryCast<SortingGroup>();
                if(!g||g.GetComponentInParent(Il2CppType.Of<Canvas>())!=null)continue;
                int l=g.sortingLayerID,o=g.sortingOrder,n=FieldRules.Subjects+Math.Clamp(o,-200,200);
                restore.Add(()=>{
                    if(!g)return;
                    if(g.sortingOrder==n)g.sortingOrder=o;
                    if(g.sortingLayerID==sorting)g.sortingLayerID=l;
                });
                g.sortingLayerID=sorting;g.sortingOrder=n;
            }
        }
        SpriteRenderer Plane(string label,int order)
        {
            var go=new GameObject(label);
            go.transform.SetParent(root.transform,false);go.layer=layer;
            var r=go.AddComponent(Il2CppType.Of<SpriteRenderer>()).Cast<SpriteRenderer>();
            r.enabled=false;r.sprite=square;r.sortingLayerID=sorting;r.sortingOrder=order;
            return r;
        }
        void Prepare()
        {
            camera=Obj.FindObjectOfType(Il2CppType.Of<BattleCamManager>())?.TryCast<BattleCamManager>()?.MainCam;
            if(!camera||!camera.isActiveAndEnabled)camera=Camera.main;
            var main=Owner.sprenderer_charactermotion;
            if(!camera||!main)throw new InvalidOperationException("No active field view");
            layer=main.gameObject.layer;sorting=main.sortingLayerID;
            if((camera.cullingMask&(1<<layer))==0)throw new InvalidOperationException("Hidden world layer");
            root=new GameObject("CertainSinclair 943A Field");
            root.layer=layer;
            var tex=Texture2D.whiteTexture;
            square=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),new Vector2(.5f,.5f),
                                 tex.width,0,SpriteMeshType.FullRect);
            curtain=Plane("DarkCurtain",FieldRules.Curtain);
            flash=Plane("WhiteFlash",FieldRules.Flash);
            // Read the top of the real band when available. Keep both planes
            // out of the action strip even if an overlay uses the world camera.
            var bands=Obj.FindObjectsOfType(Il2CppType.Of<LimtoUIIdentityBandSkill>());
            for(int i=0;i<bands.Length;i++){
                var band=bands[i]?.TryCast<LimtoUIIdentityBandSkill>();
                var rt=band?.transform?.TryCast<RectTransform>();
                var canvas=band?.GetComponentInParent(Il2CppType.Of<Canvas>())?.TryCast<Canvas>();
                if(!rt||!canvas)continue;
                var pt=rt.TransformPoint(new Vector3(rt.rect.center.x,rt.rect.yMax,0));
                var eye=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
                float top=RectTransformUtility.WorldToScreenPoint(eye,pt).y/Math.Max(1,Screen.height);
                if(top>0&&top<.55f)bottom=Math.Max(bottom,top+.01f);
            }
        }
        void DrawPlanes(double f,float depth)
        {
            float black=FieldRules.Dark(f),white=FieldRules.White(f);
            curtain.enabled=black>0;flash.enabled=white>0;
            if(black<=0&&white<=0){
                if(raised)Lower();
                return;
            }
            if(!raised){Raise(Owner);Raise(target);raised=true;}
            var low=camera.ViewportToWorldPoint(new Vector3(0,bottom,depth));
            var high=camera.ViewportToWorldPoint(new Vector3(0,1,depth));
            var right=camera.ViewportToWorldPoint(new Vector3(1,bottom,depth));
            var r=black>0?curtain:flash;
            r.transform.position=(high+right)*.5f;
            r.transform.rotation=camera.transform.rotation;
            r.transform.localScale=new Vector3((right-low).magnitude,(high-low).magnitude,1);
            r.color=black>0?new Color(0,0,0,black):new Color(1,1,1,white);
        }

        enum Anchor { Screen, Enemy, Impact, Actor }
        sealed class Emitter
        {
            internal GameObject node;
            internal ParticleSystem ps;
            internal Anchor anchor;
            internal double from,to,previous=-1;
            internal float width=1;
            internal Transform fallback;
            readonly List<Renderer> hidden=new();
            internal void Hide()
            {
                if(node&&node.activeSelf)node.SetActive(false);
                foreach(var r in hidden)if(r)Safe(()=>r.forceRenderingOff=false);
                hidden.Clear();previous=-1;
            }
            internal void Draw(double f,FieldPass pass,float depth,float height)
            {
                if(f<from||f>=to){if(previous>=0)Hide();return;}
                var tr=node.transform;
                if(anchor==Anchor.Screen){
                    var cam=pass.camera;
                    tr.position=cam.ViewportToWorldPoint(new Vector3(.5f,.5f,depth));
                    tr.rotation=cam.transform.rotation;
                    tr.localScale=new Vector3(width*height/10,height/10,height/10);
                }else if(anchor==Anchor.Actor){
                    // The fallback may be parked while its own effect is
                    // inactive. The field actor's FX root is the stable pivot.
                    var pivot=fallback.parent;
                    tr.position=pivot.position;tr.rotation=pivot.rotation;
                    tr.localScale=pivot.lossyScale*width;
                }else{
                    tr.position=pass.target.transform.position+Vector3.up*(anchor==Anchor.Impact ? .84f:0);
                    tr.localScale=Vector3.one*(anchor==Anchor.Impact ? .5f:1);
                }
                if(previous<0){
                    node.SetActive(true);
                    if(fallback){
                        var rs=fallback.GetComponentsInChildren(Il2CppType.Of<Renderer>(),true);
                        for(int i=0;i<rs.Length;i++){
                            var r=rs[i]?.TryCast<Renderer>();
                            if(r&&r.enabled&&!r.forceRenderingOff){hidden.Add(r);r.forceRenderingOff=true;}
                        }
                    }
                }
                if(previous!=f){
                    bool restart=previous<0||previous>f;
                    ps.Simulate((float)((f-(restart?from:previous))/60),true,restart,false);
                    previous=f;
                }
            }
        }

        void AttachField(Transform source)
        {
            void Add(string path,double from,double to,Anchor anchor,int order,string fallback=null,
                     float width=1,string pivot=null)
            {
                var src=source.Find(path);
                var old=fallback==null?null:Owner.transform.Find(fallback);
                if(!src||fallback!=null&&!old)return;
                var holder=new GameObject("Field "+path.Substring(path.LastIndexOf('/')+1));
                holder.SetActive(false);
                holder.transform.SetParent(root.transform,false);
                try{
                    var go=Obj.Instantiate((Obj)src.gameObject,holder.transform,false).Cast<GameObject>();
                    if(anchor==Anchor.Enemy)go.transform.localPosition=Vector3.zero;
                    var origin=pivot==null?go.transform:go.transform.Find(pivot);
                    var ps=origin?.GetComponent(Il2CppType.Of<ParticleSystem>())?.TryCast<ParticleSystem>();
                    if(!ps)throw new InvalidOperationException("missing particle pivot");
                    var renderers=go.GetComponentsInChildren(Il2CppType.Of<ParticleSystemRenderer>(),true);
                    int count=0;
                    for(int i=0;i<renderers.Length;i++){
                        var r=renderers[i].Cast<ParticleSystemRenderer>();
                        r.gameObject.layer=layer;
                        r.sortingLayerID=sorting;r.sortingOrder=order+Math.Clamp(r.sortingOrder,-100,150);
                        if(!r.enabled||!r.sharedMaterial)continue;
                        r.forceRenderingOff=false;
                        // Isolate the screen pass from Square, depth writes and
                        // story-camera queues. Never change a shared material.
                        if(anchor==Anchor.Screen){
                            var mat=new Material(r.sharedMaterial);
                            privateMaterials.Add(mat);
                            mat.renderQueue=3000;
                            if(mat.HasProperty("_ZTest"))mat.SetFloat("_ZTest",8);
                            if(mat.HasProperty("_ZWrite"))mat.SetFloat("_ZWrite",0);
                            r.sharedMaterial=mat;
                        }
                        count++;
                    }
                    if(count==0)throw new InvalidOperationException("missing material");
                    particles.Add(new Emitter{node=holder,anchor=anchor,from=from,to=to,ps=ps,width=width,fallback=old});
                }catch(Exception e){Obj.Destroy(holder);Warn("Using packaged "+path+" "+e.Message);}
            }
            Add(Lens+"Fx_Vinette/Face_Light",136,212,Anchor.Screen,FieldRules.Wind);
            Add(Lens+"Fx_Vinette (1)/Face_Light",295,444,Anchor.Screen,FieldRules.Wind);
            Add(S+"Fx_Sin_Produce/Pivot",109,202,Anchor.Actor,FieldRules.Wind,A+"Fx_Sin_Star_Heart_1",2);
            Add(S+"Fx_Sin_Produce/Pivot",468.18875778093934,652,Anchor.Actor,FieldRules.Wind,A+"Fx_Sin_Star_Heart_2",2);
            Add(S+"Fx_Charge_Produce/Front",136,218,Anchor.Actor,FieldRules.Wind,A+"Fx_Charge S8");
            Add(S+"Fx_Dash_Start_Produce/pivot",202,262,Anchor.Actor,FieldRules.Wind,A+"Fx_Dash_Start");
            Add(S+"Fx_Dash_Long/pivot",490,550,Anchor.Actor,FieldRules.Wind,A+"Fx_Dash_Long");
            Add(Cut+"Fx_Slash_Sword Variant",487,580,Anchor.Screen,FieldRules.Slash,A+"Fx_Slash_Sword (4)",1,"Pivot");
            Add(Cut+"spark",487,580,Anchor.Screen,FieldRules.Slash);
            Add(Lens+"Fx_Hit_Screen/pivot",490,610,Anchor.Screen,FieldRules.Slash+160,D+"Fx_Hit_Screen_1",-1);
            Add(G+"Fx_Hit (2)/pivot",510,610,Anchor.Impact,FieldRules.Wind,A+"Fx_Hit_Big");
            // Pivot contains Wind_F and wind_1 (1). Its 55 native bursts
            // already include F664.48. Do not add a second emitter at F664.
            Add(G+"Fx_Tornado/Pivot",FieldRules.Tornado,744,Anchor.Enemy,FieldRules.Wind,A+"Fx_Slash_Wave");
            Log("1101805 | 943A field | local particle branches "+particles.Count);
        }
        internal bool Tick()
        {
            if(!Owner||!Owner.isActiveAndEnabled||!Battle225.Limto)return false;
            var view=Owner.GetView();
            if(!Battle225.Original(Owner,view)||view.SkillPresentationVersion!=generation||
               view.CalledOnDieInView)return false;
            var player=view.SkillPresentationViewer??view.GetCurrentSkillViewer()??view.GetTimelineSkillViewer();
            var d=Owner._playableDirector;
            if(!d||player==null||player.Pointer!=viewer||player.GetSkillActor()!=view||
               player.GetSkillID()!=1101805||player.IsCancel||player.IsEnd)return false;
            bool paused=Time.timeScale<=0||StageController._instance!=null&&StageController._instance.GetIsPause();
            bool playing=d.playableAsset==timeline&&Owner.IsRunningTimeline&&Owner.CurrentMotionDetail==MOTION_DETAIL.S7;
            double frame=playing?d.time*60:0;
            var state=clock.Step(!clock.Running||d.playableAsset==timeline,playing,paused,frame);
            if(state==FieldRules.State.End)return false;
            if(state==FieldRules.State.Paused){Hide();return true;}
            if(state==FieldRules.State.Waiting)return Time.unscaledTimeAsDouble-start<5;
            if(!root){
                var list=player.GetCurrentTargets();
                if(list==null||list.Count==0)list=player.GetTargets();
                if(list==null||list.Count==0)return frame<109;
                for(int i=0;i<list.Count;i++){
                    var unit=list[i];
                    if(unit&&unit!=view&&unit.Appearance){target=unit.Appearance;break;}
                }
                if(!target)return false;
                Prepare();
            }
            if(!target||!target.isActiveAndEnabled||!camera||!camera.isActiveAndEnabled)return false;
            var real=target.GetView();
            if(!real||real.Appearance!=target||real.CalledOnDieInView)return false;
            if(!root.activeSelf)root.SetActive(true);
            Fetch();
            float depth=camera.WorldToViewportPoint(target.transform.position).z;
            if(depth<=camera.nearClipPlane||depth>=camera.farClipPlane)return false;
            float height=(camera.ViewportToWorldPoint(new Vector3(0,1,depth))-
                          camera.ViewportToWorldPoint(new Vector3(0,0,depth))).magnitude;
            DrawPlanes(frame,depth);
            foreach(var p in particles)p.Draw(frame,this,depth,height);
            return true;
        }
    }

    // Only the child effect is instantiated. The source prefab and all of
    // its directors, animation controllers, cameras and actors stay untouched.
    sealed class Mount
    {
        internal Transform Target,Native;
        internal string Label;
        internal float HeightScale;
        internal bool Word,Reported;
        internal ParticleSystem Part,Flash;
        internal double First=-1;
        internal readonly List<Renderer> Hidden=new List<Renderer>();

        internal void Undo()
        {
            if(Native!=null){
                try{Native.gameObject.SetActive(false);Obj.Destroy(Native.gameObject);}
                catch(Exception e){Warn(Label+" cleanup "+e.Message);}
            }
            Native=null;
            for(int j=0;j<Hidden.Count;j++){
                try{if(Hidden[j]!=null)Hidden[j].forceRenderingOff=false;}catch(Exception){}
            }
            Hidden.Clear();
        }
        internal void Fit()
        {
            // Use the battle placer's position but not its per-word stretch.
            var p=Target.lossyScale;
            float x=Math.Abs(p.x),y=Math.Abs(p.y),z=Math.Abs(p.z);
            if(x<.025f||y<.025f||z<.001f)return;
            Native.localScale=new Vector3(HeightScale/x,HeightScale/y,HeightScale/z);
        }
        internal void Check()
        {
            if(Native==null||!Word||!Native.gameObject.activeInHierarchy)return;
            Fit();
            if(Reported)return;
            double now=Time.unscaledTimeAsDouble;
            if(First<0)First=now;
            if(Part!=null&&Part.particleCount>0){
                if(Flash==null || Flash.particleCount>0){
                    Reported=true;
                    Log("Active "+Label+" glyph="+Part.particleCount+
                       (Flash!=null?" native bolts="+Flash.particleCount:""));
                }
            }
            if(!Reported&&now-First>.48&&Time.timeScale>.1f){
                if(Part==null||Part.particleCount==0){
                   Warn(Label+": no active native glyph. Resuming local renderer.");
                   Undo();
                }else{
                   Log(Label+": native glyph alive, no bolt observed in sample window.");
                }
                Reported=true;
            }
        }
    }

    static void MountOne(Transform src, Transform dst,string label, float worldScale=0, bool pivot=false,bool align=false)
    {
        if(src==null||dst==null)throw new InvalidOperationException("Missing "+label);
        if(dst.gameObject.activeInHierarchy)throw new InvalidOperationException("Late "+label);
        var m=new Mount{Target=dst,Word=worldScale>0,Label=label,HeightScale=worldScale};
        var parent=pivot?dst.parent:dst;
        if(parent==null || parent.gameObject.activeInHierarchy)throw new InvalidOperationException("No idle parent for "+label);
        var old=dst.GetComponentsInChildren(Il2CppType.Of<ParticleSystemRenderer>(),true);
        if(old==null||old.Length==0)throw new InvalidOperationException("No local fallback for "+label);
        try{
            var go=Obj.Instantiate((Obj)src.gameObject,parent,false).Cast<GameObject>();
            m.Native=go.transform;
            go.name="Star211 "+label;
            // Do not allow scripts from story objects to schedule their own playback.
            var scripts=go.GetComponentsInChildren(Il2CppType.Of<MonoBehaviour>(),true);
            for(int i=0;i<scripts.Length;i++)scripts[i].Cast<MonoBehaviour>().enabled=false;
            if(m.Word){
                m.Native.localPosition=Vector3.zero;
                m.Native.localRotation=Quaternion.identity;
                m.Fit();
                m.Part=go.GetComponent(Il2CppType.Of<ParticleSystem>())?.Cast<ParticleSystem>();
                if(m.Part==null)throw new InvalidOperationException("Word lacks particles");
                if(label.StartsWith("Word_Last_1",StringComparison.Ordinal)){
                    var bolt=m.Native.Find("Lightning_Enemy_R (1)");
                    if(bolt==null||m.Native.Find("shock")==null||m.Native.Find("Lightning_Arm_Torus")==null||
                       m.Native.Find("Lightning_Arm_Torus (1)")==null)
                       throw new InvalidOperationException("Unrecognized word effects");
                    m.Flash=bolt.GetComponent(Il2CppType.Of<ParticleSystem>())?.Cast<ParticleSystem>();
                    if(m.Flash==null)throw new InvalidOperationException("Unrecognized bolt particles");
                }
            }else if(align){
                // Enemy-bound hits use the live target pivot, never the story enemy position.
                m.Native.localPosition=dst.localPosition;
                m.Native.localRotation=dst.localRotation;
                m.Native.localScale=dst.localScale;
            }
            bool ink=label.StartsWith("Fx_Hit_Big_Last_",StringComparison.Ordinal);
            // Preserve the local front-facing line. The story version of this
            // particular particle looks edge-on with the battle camera.
            if(ink){
                var line=m.Native.Find("Hit (1)");
                if(line==null||dst.Find("Hit (1)")==null)throw new InvalidOperationException("No ink stroke");
                line.gameObject.SetActive(false);
            }
            var fresh=go.GetComponentsInChildren(Il2CppType.Of<ParticleSystemRenderer>(),true);
            int visible=0;
            for(int j=0;j<fresh.Length;j++){
                var r=fresh[j].Cast<ParticleSystemRenderer>();
                if(!r.enabled)continue;
                if(r.sharedMaterial!=null)visible++;
            }
            if(visible==0)throw new InvalidOperationException("No material on "+label);
            go.SetActive(true);
            for(int i=0;i<old.Length;i++){
                var r=old[i].Cast<Renderer>();
                if(ink&&r.transform.name=="Hit (1)")continue;
                if(r.enabled&&!r.forceRenderingOff){m.Hidden.Add(r);r.forceRenderingOff=true;}
            }
            if(m.Hidden.Count==0)throw new InvalidOperationException("Inactive fallback "+label);
            items.Add(m);
        }catch{m.Undo();throw;}
    }
    static void Group(string name,Action action)
    {
        int n=items.Count;
        try{action();}
        catch(Exception e){
            for(int j=items.Count-1;j>=n;j--){items[j].Undo();items.RemoveAt(j);}
            Warn(name+" kept local: "+e.Message);
        }
    }
    static string Suffix(int i)=>i==0?"":" ("+i+")";
    static void Attach(Transform source,Transform who)
    {
        if(source==null || !source.name.StartsWith("ProduceObject_a1c9p3_r1",StringComparison.Ordinal))
            throw new InvalidOperationException("Wrong source");
        Transform Root(string path)=>source.Find(path);
        Transform Target(string path)=>who.Find(path);
        void Branch(string from,string to,bool align=false)
        {
            var src=Root(from);var dst=Target(to);
            if(src==null||dst==null)throw new InvalidOperationException("Missing "+to);
            MountOne(src,dst,src.parent.name,0,true,align);
        }
        void Slash(string from,string to){
            if(from!="Fx_Slash_Sword_Produce"){Branch(S+from+"/pivot",A+to+"/Pivot");return;}
            // The story has TWO equal path names. Only the opening sword
            // arc includes Slash/Lightning_1.
            var owner=Root(S.TrimEnd('/'));Transform found=null;
            bool pass=to=="Fx_Slash_Sword (5)";
            for(int j=0;j<owner.childCount;j++){
                var child=owner.GetChild(j);
                if(child.name!=from)continue;
                var pv=child.Find("pivot");
                if(pv==null||pv.Find("Slash")==null)continue;
                if((pv.Find("Slash/Lightning_1")==null)!=pass)continue;
                if(found!=null) throw new InvalidOperationException("Ambiguous blade path");
                found=pv;
            }
            MountOne(found,Target(A+to+"/Pivot"),from,0,true,false);
        }
        var effects=Root(G.TrimEnd('/'));
        if(effects==null)throw new InvalidOperationException("No story effect root");
        Group("five glyphs",()=>{
            for(int i=0;i<5;i++){
                var word="Word_Last_1"+Suffix(i);
                MountOne(Root(G+word),Target(D+word+"/Particles"),word,.59f);
            }
        });
        int glyphs=items.Count;
        Group("gold crossing",()=>{
            Branch(G+"Fx_Hit_Screen_1/pivot",D+"Fx_Hit_Screen_1/pivot",true);
            Branch(G+"Fx_Hit_Screen_2/pivot",D+"Fx_Hit_Screen_1 (1)/pivot",true);
        });
        Group("ink impact",()=>{
            Branch(G+"Fx_Hit_Big_Last_1/pivot",A+"Fx_Hit_Big_Last_1 S8/pivot",true);
            Branch(G+"Fx_Hit_Big_Last_2/pivot",A+"Fx_Hit_Big_Last_2 S8/pivot",true);
        });
        for(int j=1;j<=4;j++){
            int segment=j;
            Group("heart "+j,()=>Branch(S+"Fx_Sin_Produce/Pivot",A+"Fx_Sin_Star_Heart_"+segment+"/Pivot",true));
        }
        Group("charge",()=>Branch(S+"Fx_Charge_Produce (1)/Front",A+"Fx_Charge S8/Front"));
        Group("dash",()=>{
            Branch(S+"Fx_Dash_Start_Produce/pivot",A+"Fx_Dash_Start/pivot");
            Branch(S+"Fx_Dash_Long/pivot",A+"Fx_Dash_Long/pivot");
        });
        Group("passing blades",()=>{
            Slash("Fx_Slash_Axe_Produce","Fx_Slash_Axe (6)");
            Slash("Fx_Slash_Sword_Produce","Fx_Slash_Sword (5)");
        });
        if(coin==1){
            Group("opening words",()=>{
                for(int i=0;i<4;i++)
                    MountOne(Root(G+"Word_Main1"+Suffix(i==0?0:i+2)),
                          Target(D+"Word_Main1"+Suffix(i)+"/Particles"),"Word_Main1"+Suffix(i),.51f);
            });
            Group("axe cuts",()=>{
                Slash("Fx_Slash_Axe (7)_Produce","Fx_Slash_Axe (4) S8");
                Slash("Fx_Slash_Axe (1)_Produce","Fx_Slash_Axe (1)");
            });
            Group("sword cuts",()=>{
                Slash("Fx_Slash_Sword_Produce","Fx_Slash_Sword (1) S8");
                Slash("Fx_Slash_Sword (7)_Produce","Fx_Slash_Sword (4) S8");
            });
            Group("contact",()=>{
                Branch(Enemy+"Fx_Hit_Big (1)/pivot",A+"Fx_Hit_Big/pivot",true);
                Branch(Enemy+"Fx_Hit_Big (1)/pivot",A+"Fx_Hit_Big (1)/pivot",true);
            });
        }
        if(items.Count==0)throw new InvalidOperationException("No native groups matched");
        Log("1101806: attached "+items.Count+" roots, final glyphs "+glyphs+"/5. Source "+Key);
    }
 }
}
