// Certain Sinclair 11018, optional v2.28.1 appearance module.
// Select one complete S7 timeline and match the ring count on the actor's visual component.
// No shared asset edits. Both presentation fields are restored after the skill ends.
// No game RNG, model writes, hit callbacks, file I/O, networking, or combat model changes.
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using SD;
using BattleUI;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.U2D;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using Il2CppInterop.Runtime;
using Obj = UnityEngine.Object;
using UnityEngine.Timeline;
#if !OFFLINE_TEST
using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
[assembly: System.Reflection.AssemblyVersion("2.28.1.0")]
[assembly: System.Reflection.AssemblyFileVersion("2.28.1.0")]
#endif

namespace CertainSinclair
{
    // Only a confirmed, playing S7 consumes the first-use opportunity.
    internal static class First
    {
        internal const string Name="Sinclair_11018_First_943_A";
        const string Scene="a1c9p3_r1";
        const string Key="Produce/ProduceObject_a1c9p3_r1";
        const string Disciple="Produce_Animation/RingDisciple";
        const string Body="1336_RingFinger_Disciple_CastoffAppearance/[Transform,Fixed]ScaleAndPositionPivot";
        static bool spent,closing,closingStar,checking,ready,unavailable,noted;
        internal static bool IsSpent=>spent;
        // UI callers must never start or wait on an Addressables operation.
        // Unknown, checking and preloading all keep the first-cast preview.
        internal static bool CanPreview
        {
            get{
                if(unavailable)return false;
                // Never look up a manager or request assets from the UI.
                try{return manager==null||Selection.Available(manager);}
                catch{return false;}
            }
        }
        static AsyncOperationHandle<long> cache;
        static double warmAfter;
        static readonly HashSet<int> otherActors=new HashSet<int>();
        static BattleProduceManager manager;
        static Run current;
        static BattleSkillViewer lastStar;
        static int lastStarVersion;
        static CharacterAppearance lastStarActor;
        static void Log(string s){if(closingStar||current?.star!=null)NoteStar(s);else Shows.Info("1101805 | 943-A | "+s);}
        static void Warn(string s){if(closingStar||current?.star!=null)WarnStar(s);else Shows.Warn("1101805 | 943-A | "+s);}
        static void Drain()
        {
            if(!checking)return;
            checking=false;
            try{if(cache.IsValid())Addressables.Release<long>(cache);}catch(Exception){}
            cache=default;
        }
        internal static void Reset()
        {
            Finish("stage reset");TransitionController.Clear();NativePlayback.Clear();Drain();manager=null;lastStar=null;lastStarActor=null;otherActors.Clear();
            preloaded=ready=spent=unavailable=noted=false;warmAfter=0;
            Shows.ClearPlans();
        }
        internal static void CloseFor(CharacterAppearance a)
        {
            if(current!=null && current.actor==a)Finish("skill ended");
            if(a!=null&&lastStarActor==a){lastStar=null;lastStarActor=null;}
        }
        internal static void Bound(CharacterAppearance a,TimelineAsset asset,MOTION_DETAIL motion)
        {
            Shows.FieldBound(a,asset,motion);
            var v=current;
            if(!closing&&motion==MOTION_DETAIL.S7&&asset!=null&&
               (asset.name.StartsWith(Name,StringComparison.Ordinal)||
                asset.name.StartsWith(Shows.ComboName,StringComparison.Ordinal)||
                asset.name.StartsWith(Shows.DashName,StringComparison.Ordinal)))
                Shows.Info("1101805 | bound "+asset.name+" story="+(v!=null&&v.star==null));
            if(v!=null&&v.star!=null&&v.actor==a&&!closing){
                if(motion!=MOTION_DETAIL.S8||!v.star.Bind(asset,v.dir)){
                    bool completed=v.star.coin==3&&v.star.checks>0&&v.max*60>=1820;
                    Finish(completed?"skill ended":"different motion or skipped coin");
                }
                return;
            }
            if(v==null||v.actor!=a||closing)return;
            if(v.bound&&(motion!=MOTION_DETAIL.S7||asset==null||(asset.name!=Name&&asset.name!=Name+"(Clone)"))){
                Finish("carrier replaced");return;
            }
            if(motion!=MOTION_DETAIL.S7||asset==null||
               (asset.name!=Name&&asset.name!=Name+"(Clone)"))return;
            v.bound=true;v.carrier=asset;
        }
        static TimelineAsset Carrier(CharacterAppearance a)
        {
            var list=a.motionList;
            if(list==null)return null;
            for(int i=0;i<list.Count;i++){
                var m=list[i];if(m==null||(int)m._motiondetail!=34)continue;
                var clips=m.timelineAssets;
                if(clips==null||clips.Count!=1)return null;
                var t=clips[0];return t!=null&&(t.name==Name||t.name==Name+"(Clone)")?t:null;
            }
            return null;
        }
        static BattleProduceManager Manager()
        {
            if(manager==null){
                var obj=Obj.FindObjectOfType(Il2CppType.Of<BattleProduceManager>());
                if(obj!=null)manager=obj.TryCast<BattleProduceManager>();
            }
            return manager;
        }
        static bool Cached()
        {
            if(ready)return true;
            if(unavailable)return false;
            if(!checking){
                cache=Addressables.GetDownloadSizeAsync(Key);checking=true;
            }
            if(!cache.IsValid()){Drain();return false;}
            if(!cache.IsDone)return false;
            try{
                // Retry a transient lookup failure from Warm. A positive size
                // confirms that the local-only presentation cannot be loaded.
                if(cache.Status!=AsyncOperationStatus.Succeeded)return false;
                long bytes=cache.Result;
                ready=bytes==0;unavailable=bytes>0;
                if(unavailable)Warn("chapter not cached, keep S7 pair");
                return ready;
            }finally{Drain();}
        }
        static bool preloaded;
        internal static void Warm(CharacterAppearance actor)
        {
            if(spent||closing||current!=null||preloaded||unavailable||actor==null||Time.unscaledTimeAsDouble<warmAfter)return;
            try{
                int id=actor.GetInstanceID();
                if(otherActors.Contains(id))return;
                if(Carrier(actor)==null){otherActors.Add(id);return;}
                if(!Battle225.Normal || !Battle225.Original(actor,actor.GetView()))return;
                warmAfter=Time.unscaledTimeAsDouble+1.0;
                if(!Cached()){
                    if(checking)warmAfter=Time.unscaledTimeAsDouble+.05;
                    return;
                }
                var m=Manager();
                if(Selection.Available(m)&&m.PreloadProduceObj(Scene)){
                    preloaded=true;Log("local scene ready");
                }
            }catch(Exception e){if(!noted){Warn("preload: "+e.Message);noted=true;}}
        }
        // S8 uses the same 9-43 prefab but a separate segment and opportunity.
        // The skill viewer owns the coin sequence. No calls to attack/coin logic.
        static void NoteStar(string msg)=>Shows.Info("1101806 | 943-B | "+msg);
        static void WarnStar(string msg)=>Shows.Warn("1101806 | 943-B | "+msg);
        sealed class Star
        {
            internal const string NameB="Sinclair_11018_943_B_";
            const string Legacy="Sinclair_Future_Produce_943_Coin_";
            internal const string Father="Produce_Animation/RingFather";
            internal const string Victim="1331_RingFinger_FatherAppearance/[Transform,Fixed]ScaleAndPositionPivot";
            internal const string WhitePath="Produce_Camera_Pivot/RotatePivotX/RotatePivotMinus/Produce_Camera/camPivot/BlackWhite_Screen_Filter/White";
            static readonly int[] Start={968,1140,1331,1978};
            const int FirstHit=1089;
            readonly TimelineAsset[] original=new TimelineAsset[3],carrier=new TimelineAsset[3];
            CharacterMotion slot;
            internal int coin;
            bool held,black,blocked;
            PlayableDirector story;
            PlayableAsset storyAsset;
            PlayableHandle root;
            double saved,written,waitAt=-1,stopAt=-1,minimum=1,lastFrame=-1,lastSample=-1,lastLocal=-1;
            double stoppedMs;
            internal int checks;
            internal bool Third(TimelineAsset t)=>coin==3&&Named(t,NameB+"3");
            internal bool Held=>held;
            internal SpriteRenderer white;
            internal Transform anchor;
            internal readonly List<Sprite> opening=new List<Sprite>();
            internal readonly List<LayerTarget> layered=new List<LayerTarget>();
            internal double changed;
            static bool Named(TimelineAsset x,string key)=>x!=null&&(x.name==key||x.name==key+"(Clone)");
            internal bool Read(CharacterAppearance actor)
            {
                CharacterMotion bank=null;
                var list=actor.motionList;
                if(list==null)return false;
                for(int i=0;i<list.Count;i++){
                    var m=list[i];if(m==null)continue;
                    if(m._motiondetail==MOTION_DETAIL.S8){if(slot!=null)return false;slot=m;}
                    if((int)m._motiondetail==33){if(bank!=null)return false;bank=m;}
                }
                if(slot==null||bank==null||slot.timelineAssets==null||bank.timelineAssets==null||
                   slot.timelineAssets.Count!=3||bank.timelineAssets.Count!=3)return false;
                for(int i=0;i<3;i++){
                    original[i]=slot.timelineAssets[i];carrier[i]=bank.timelineAssets[i];
                    if(!Named(original[i],Legacy+(i+1))||!Named(carrier[i],NameB+(i+1)))return false;
                }
                return true;
            }
            internal void Swap()
            {
                for(int i=0;i<3;i++)slot.timelineAssets[i]=carrier[i];
                changed=Time.unscaledTimeAsDouble;
            }
            internal void Restore()
            {
                var a=slot.timelineAssets;
                if(a==null||a.Count!=3)return;
                for(int i=0;i<3;i++)if(a[i]==carrier[i])a[i]=original[i];
            }
            // Only this director generation, its one root and our last write
            // constitute a lease. A foreign speed is never a new baseline mid-coin.
            bool Own(PlayableDirector d)
            {
                if(story==null||d!=story||storyAsset==null||story.playableAsset!=storyAsset||!root.IsValid())return false;
                var graph=d.playableGraph;
                return graph.IsValid()&&graph.GetRootPlayableCount()==1&&
                    graph.GetRootPlayable(0).GetHandle().Equals(root)&&Math.Abs(root.GetSpeed()-written)<1e-6;
            }
            bool Acquire(PlayableDirector d)
            {
                if(blocked)return false;
                if(story!=null){
                    if(Own(d))return true;
                    blocked=true;story=null;held=false;
                    WarnStar("story graph or speed replaced, pacing released");
                    return false;
                }
                var g=d.playableGraph;
                if(!g.IsValid()||g.GetRootPlayableCount()!=1||d.state!=PlayState.Playing)return false;
                var h=g.GetRootPlayable(0).GetHandle();
                if(!h.IsValid())return false;
                double s=h.GetSpeed();
                if(!(s>0&&s<=8))return false;
                story=d;storyAsset=d.playableAsset;root=h;saved=written=s;
                return true;
            }
            internal void ReleaseHold(PlayableDirector d)
            {
                if(!held)return;
                if(Own(d)&&d.state==PlayState.Paused)d.Resume();
                held=false;
                if(stopAt>=0)stoppedMs+=Math.Max(0,Time.unscaledTimeAsDouble-stopAt)*1000;
                stopAt=-1;
            }
            internal void Release(PlayableDirector d)
            {
                try{ReleaseHold(d);}
                finally{
                    if(Own(d)&&Math.Abs(written-saved)>1e-6)root.SetSpeed(saved);
                    story=null;lastFrame=lastSample=-1;
                }
            }
            internal void Suspend(PlayableDirector d,double dt)
            {
                if(waitAt>=0)waitAt+=dt;
                changed+=dt;
                Release(d);
            }
            int Index(TimelineAsset t)
            {
                for(int i=0;i<3;i++)if(Named(t,NameB+(i+1)))return i+1;
                return 0;
            }
            internal bool Bind(TimelineAsset t,PlayableDirector dir)
            {
                int n=Index(t);
                if(n==0)return false;
                if(n==coin)return true;
                if(n!=coin+1)return false;
                ReleaseHold(dir);
                double f=dir.time*60;
                NoteStar($"bind coin={n} story={f:F2} expected={Start[n-1]} priorCarrier={lastLocal:F2} minRate={minimum:F3} hardMs={stoppedMs:F1}");
                coin=n;changed=Time.unscaledTimeAsDouble;
                waitAt=stopAt=lastLocal=-1;minimum=1;stoppedMs=0;blocked=false;checks=0;
                return true;
            }
            static bool Attack(double a,double b)=>
                a<=1095&&b>=1092||a<=1133&&b>=1130||a<=1184&&b>=1180;
            void Pace(PlayableDirector d,double f,double now,double local)
            {
                // Use the last real advance as well as a wall-clock estimate.
                // A stalled carrier cannot keep re-arming the prompt timeout.
                double dt=lastSample<0?1.0/60:Math.Max(0,now-lastSample);
                double advance=lastFrame<0?0:Math.Max(0,f-lastFrame);
                double before=lastFrame<0?f:lastFrame;
                lastFrame=f;lastSample=now;lastLocal=local;
                double left=Start[coin]-f;
                if(coin<3&&left<=6&&waitAt<0){
                    waitAt=now;
                    NoteStar($"boundary={Start[coin]} story={f:F2} carrier={local:F2} lead={f-Start[coin-1]-local:F2}");
                }
                if(held){
                    if(Own(d)&&d.state==PlayState.Paused)return;
                    held=false;
                }
                bool pacing=coin==1&&f>=1000||coin==2&&f>=1190;
                if(story==null&&!pacing)return;
                if(!Acquire(d))return;
                if(d.state!=PlayState.Playing){Release(d);return;}
                double ratio=written/saved;
                double step=Math.Max(advance/ratio,dt*60*Time.timeScale*saved);
                // When a frame was skipped across an onset, defer this write too.
                if(!Attack(before,f)){
                    double target=1;
                    if(pacing){
                        double lead=local<0?0:f-Start[coin-1]-local;
                        if(lead>0){
                            target=Math.Clamp(1-lead/Math.Max(left,12),.84,1.0);
                            if(left<8)target=.30+(target-.30)*Ease((left-1)/7);
                        }
                    }
                    double limit=Math.Min(.35,Math.Max(.015,step*.21));
                    // Ease out of the final brake until Bind. A jump straight back
                    // to full speed here can consume the last sub-frame of slack.
                    if(pacing&&left<8&&ratio<.84&&target>ratio)limit=Math.Min(limit,step*.04);
                    double next=ratio+Math.Clamp(target-ratio,-limit,limit);
                    if(Math.Abs(next-ratio)>1e-6){
                        root.SetSpeed(saved*next);written=saved*next;
                        minimum=Math.Min(minimum,next);
                    }
                    ratio=next;
                    if(!pacing&&Math.Abs(ratio-1)<1e-6){Release(d);return;}
                }
                if(coin<3&&left<=step*ratio+1e-6&&!Attack(f,f)&&Own(d)){
                    d.Pause();held=true;stopAt=now;
                    if(waitAt<0)waitAt=now;
                    NoteStar($"hard guard={Start[coin]} story={f:F2} carrier={local:F2} rate={ratio:F3}");
                }
            }
            internal string Sync(Run r,double now)
            {
                var dir=r.dir;
                double frame=dir.time*60;
                if(frame<964||frame+3<r.max*60)return "director left segment";
                if(frame+.00001>=Start[3])return coin==3?"segment end":"early segment exit";
                var ad=r.actor._playableDirector;
                bool valid=ad!=null && ad!=dir && ad.playableAsset!=null && r.actor.IsRunningTimeline &&
                           r.actor.CurrentMotionDetail==MOTION_DETAIL.S8;
                var clip=valid?ad.playableAsset.TryCast<TimelineAsset>():null;
                int observed=Index(clip);
                if(observed==coin+1&&!Bind(clip,dir))return "invalid coin";
                if(coin==0)return frame>1013||now-changed>1.5?"carrier not bound":null;
                if(waitAt>=0&&now-waitAt>=3)return "coin wait timeout";
                if(frame>r.max*60+.01){r.last=now;r.max=frame/60;}
                if(now-r.last>3)return "director stalled";
                Pace(dir,frame,now,observed==coin?ad.time*60:-1);
                if(coin==3){
                    try{
                        bool third=Third(clip);
                        r.tail.Observe(r.actor,dir,third?clip:null,frame,true);
                        // Close only the owned production. The actor's own graph
                        // must continue through both HitCheakers and OnSkillViewEnd.
                        if(third&&frame>=TransitionController.PeakB+TransitionController.SpanB&&
                           r.tail.CanReturn(ad)&&TransitionController.Covered(r)){
                            NoteStar($"early return story={frame:F2} carrier={ad.time*60:F2} speed=1");
                            return "segment end";
                        }
                    }
                    catch(Exception e){WarnStar("cruise skipped "+e.Message);Attempt("restore speed",r.tail.Restore);}
                }
                return null;
            }
            internal void Draw(double t,List<SpriteRenderer> pics,List<Pose> poses)
            {
                double f=t*60;
                if(!black&&f>=1519&&(white==null||
                    (white.enabled&&white.gameObject.activeInHierarchy&&white.color.a>=.97f))){
                    black=true;NoteStar("target silhouette at "+(int)f);
                }
                // The original RingFather hierarchy supplies all travel, including
                // the pushback at 1238..1250. Only select the live target pose.
                foreach(var group in layered)group.Update(f>=FirstHit,black);
                for(int i=0;i<pics.Count;i++){
                    var p=pics[i];if(p==null)continue;
                    var sp=f>=FirstHit&&poses[i].damaged!=null?poses[i].damaged:opening[i];
                    if(p.sprite!=sp)p.sprite=sp;
                    if(black)p.color=Color.black;
                }
            }
        }
        // Some appearances leave the main sprite empty. Rebuild just the
        // visible pieces of their own idle/damage poses, without unit scripts.
        // The target starts on the right of both story sets. Sprite assets
        // may have a mirrored parent as well as a flipX on the renderer.
        internal static float Facing(BattleUnitView unit,Transform art,float fallback)
        {
            if(unit==null||art==null)return fallback;
            var direction=unit.UnitDirection;
            var axis=art.TransformVector(new Vector3(1,0,0)).x;
            if(Math.Abs(axis)<.0001f)return fallback;
            if(direction==DIRECTION.LEFT)return Math.Sign(axis);
            if(direction==DIRECTION.RIGHT)return -Math.Sign(axis);
            return fallback;
        }
        // The battle unit is planted at its root. A Sprite's bounds begin at
        // the edge of the canvas, which can be far below the visible feet.
        // Transfer the live renderer's signed height above its unit once, at
        // the copy's final scale. A foot pivot stays at Y=0 even on RingFather
        // (parent 0.5, copy 2x). Child pieces already include their own offsets.
        static float GroundedPivot(BattleUnitView view,Transform art,Transform copy)
        {
            if(view==null||art==null||view.transform==null)return 0;
            var feet=view.transform;
            if(art==feet||!art.IsChildOf(feet))return 0;
            float unit=Math.Abs(art.lossyScale.y);
            if(!float.IsFinite(unit)||unit<.001f)return 0;
            float height=art.position.y-feet.position.y;
            float y=height*(copy.localScale.y/unit);
            return float.IsFinite(y)?y:0;
        }
        // The original victim has its own sprite pivot. Inspect it relative
        // to the authored ground without copying its canvas or reading pixels.
        static void TraceAnchor(Transform ground,SpriteRenderer reference)
        {
            var sprite=reference.sprite;
            var pivot=ground.InverseTransformPoint(reference.transform.position);
            Log("target ground="+ground.name+" native pivotY="+pivot.y.ToString("F3")+
                (sprite==null?" empty": " sprite pivot/height="+sprite.pivot.y.ToString("F1")+
                 "/"+sprite.rect.height.ToString("F1")));
        }
        // Use the presentation clock. A simulated future death or HP=0 alone
        // cannot turn a living (or temporarily downed) target into a corpse.
        internal static bool DeadNow(BattleUnitView v)
        {
            try{
                if(v==null)return false;
                var state=v.BattleCharacterState;
                if(state==null||!state.IsDead||state.IsFakeDead())return false;
                var model=v.unitModel;
                if(model!=null&&model.IsFakeDead())return false;
                return state.IsThisAttackDead||v.CalledOnDieInView||(model!=null&&model.IsDead());
            }catch(Exception){return false;}
        }
        static float Ease(double x){float u=Unit(x);return u*u*(3-2*u);}
        internal static float Unit(double x)=>(float)Math.Max(0,Math.Min(1,x));
        // In the authored RingDisciple space +X is away from Sinclair.
        // A mirrored story root mirrors that vector automatically.
        internal static Vector3 Impact(Vector3 ground,double frame,int index,bool big,float sign)
        {
            double delay=Math.Min(1.5,index*.45);
            float t=Unit((frame-Pose.Fall-delay)/(11-delay))*11;
            float dx=t<2 ? .115f*t : t<5 ? .23f+.03f*(t-2) : t<8 ? .32f-.02f*(t-5)/3 : .30f;
            float w=big ? .65f : 1;
            ground.x+=sign*w*dx;
            return ground;
        }
        static float Away(Transform origin,Transform actor)
        {
            if(origin!=null&&actor!=null){
                float x=origin.InverseTransformPoint(actor.position).x;
                if(Math.Abs(x)>.01f)return x<0?1:-1;
            }
            return 1;
        }
        // Measure the copies in story units, before RingFather's mirrored 0.5
        // parent. One factor for all parts and poses prevents a size pop on hit.
        // Keep native size up to 1.6 human frames. Very large silhouettes can
        // fill almost 2.1 frames; move the near edge away from Sinclair a little
        // instead of shrinking the entire body to fit a single outlying limb.
        struct Framing
        {
            float width,height,left,right;
            internal void Include(float l,float r,float b,float t,float sx,float sy)
            {
                if(!(l<r&&b<t))return;
                float w=(r-l)*Math.Abs(sx),h=(t-b)*Math.Abs(sy);
                if(!float.IsFinite(w)||!float.IsFinite(h))throw new InvalidOperationException("invalid target bounds");
                float lo=Math.Min(l*sx,r*sx),hi=Math.Max(l*sx,r*sx);
                if(!float.IsFinite(lo)||!float.IsFinite(hi))throw new InvalidOperationException("invalid target pivot");
                left=width==0?lo:Math.Min(left,lo);
                right=width==0?hi:Math.Max(right,hi);
                width=Math.Max(width,w);height=Math.Max(height,h);
            }
            internal void Include(Sprite sprite,float sx,float sy)
            {
                if(sprite==null)return;
                var b=sprite.bounds;
                Include(b.min.x,b.max.x,b.min.y,b.max.y,sx,sy);
            }
            float Extent=>Math.Max(width/3.4f,height/2.45f);
            internal bool Big=>Extent>1.001f;
            internal float Factor {
                get {
                    float size=Extent;
                    if(size<=1.6f)return 1;
                    float excess=size-1.6f;
                    return (1.6f+.5f*excess/(.5f+excess))/size;
                }
            }
            internal float Offset(int index,float away)
            {
                float factor=Factor;
                float space=Math.Clamp(width*.5f*factor-2.15f,0,.85f);
                // A far-off pivot is a placement error, not extra body width.
                float center=(left*.5f+right*.5f)*factor;
                float correction=Math.Clamp(center,-.75f,.75f)-center;
                if(index==0)return correction+away*space;
                return correction+(index%2==0?-1:1)*(((index+1)/2)*1.65f+space);
            }
        }
        sealed class LayerTarget
        {
            readonly List<SpriteRenderer> idle=new List<SpriteRenderer>(),hurt=new List<SpriteRenderer>();
            readonly Transform root;
            Vector3 offset;
            bool hit,ink,landed,oversize;
            readonly List<SpriteRenderer> down=new List<SpriteRenderer>();
            // Bounds of the entire pose are for framing only, never footing.
            static void Measure(List<SpriteRenderer> pose,out float left,out float right,out float bottom,out float top)
            {
                left=bottom=float.PositiveInfinity;right=top=float.NegativeInfinity;
                foreach(var p in pose){
                    if(p==null||p.sprite==null)continue;
                    var t=p.transform;var b=p.sprite.bounds;
                    var q=t.localPosition;var scale=t.localScale;var rotation=t.localRotation;
                    if(p.flipX)scale.x=-scale.x;
                    if(p.flipY)scale.y=-scale.y;
                    for(int i=0;i<4;i++){
                        var v=rotation*new Vector3(((i&1)==0?b.min.x:b.max.x)*scale.x,
                                                   ((i&2)==0?b.min.y:b.max.y)*scale.y,0);
                        left=Math.Min(left,q.x+v.x);right=Math.Max(right,q.x+v.x);
                        bottom=Math.Min(bottom,q.y+v.y);top=Math.Max(top,q.y+v.y);
                    }
                }
            }
            BattleUnitView owner;
            int slot;
            float sign=1;
            bool Independent()
            {
                if(down.Count==0)return false;
                foreach(var p in down){
                    if(p==null||p.sprite==null)continue;
                    bool reused=false;
                    foreach(var old in idle)if(old!=null&&p.sprite==old.sprite){reused=true;break;}
                    if(!reused)return true;
                }
                return false;
            }
            internal void FallAt(double time)
            {
                if(time<Pose.Fall/60.0||root==null)return;
                bool dead=DeadNow(owner)&&Independent();
                if(dead!=landed){
                    foreach(var p in idle)if(p!=null)p.enabled=!dead;
                    foreach(var p in down)if(p!=null)p.enabled=dead;
                    landed=dead;
                }
                root.localPosition=Impact(offset,time*60,slot,oversize,sign);
            }
            internal LayerTarget(Transform t,Vector3 at){root=t;offset=at;}
            static void Include(ref Framing frame,List<SpriteRenderer> pose,Vector3 size)
            {
                Measure(pose,out var l,out var r,out var b,out var t);
                frame.Include(l,r,b,t,size.x,size.y);
            }
            // The dimmest ground light in Fx_Tornado sorts at -5, wind at
            // 2 and 4, lightning at 10. Rebase copies as a group, preserving
            // their internal order. No changes to live enemy renderers.
            void BehindStorm(List<SpriteRenderer> parts,int ceiling)
            {
                int top=int.MinValue;
                foreach(var p in parts)top=Math.Max(top,p.sortingOrder);
                foreach(var p in parts)p.sortingOrder=ceiling+(p.sortingOrder-top);
            }
            void FrameStar(int order,Vector3 size,int index,float away)
            {
                var frame=new Framing();
                Include(ref frame,idle,size);
                Include(ref frame,hurt,size);
                float fit=frame.Factor;
                offset.x=-2*frame.Offset(index,away);
                // Keep the internal paint order but place every piece behind
                // both the native words and Sinclair, including outlying limbs.
                int highest=int.MinValue;
                foreach(var p in idle)highest=Math.Max(highest,p.sortingOrder);
                foreach(var p in hurt)highest=Math.Max(highest,p.sortingOrder);
                foreach(var p in idle)p.sortingOrder=order+(p.sortingOrder-highest);
                foreach(var p in hurt)p.sortingOrder=order+(p.sortingOrder-highest);
                var full=root.localScale;
                root.localScale=new Vector3(full.x*fit,full.y*fit,full.z);
                NoteStar("strike target factor="+fit.ToString("F3")+" topOrder="+order);
            }
            internal void Update(bool damaged,bool silhouette)
            {
                if(root==null)return;
                if(!hit&&damaged&&hurt.Count>0){
                    hit=true;
                    foreach(var p in idle)if(p!=null)p.enabled=false;
                    foreach(var p in hurt)if(p!=null)p.enabled=true;
                }
                if(!ink&&silhouette){
                    ink=true;
                    foreach(var p in idle)if(p!=null)p.color=Color.black;
                    foreach(var p in hurt)if(p!=null)p.color=Color.black;
                }
            }
            static Transform Select(List<SpriteRenderer> pieces,string name,string key)
            {
                Transform best=null;int score=-1;
                foreach(var p in pieces){
                    var frame=p.transform.parent;
                    if(frame==null||frame.name!=name||frame.parent==null)continue;
                    int value=frame.parent.name.IndexOf(key,StringComparison.OrdinalIgnoreCase)>=0?2:0;
                    if(frame.gameObject.activeInHierarchy)value++;
                    if(value>score){score=value;best=frame;}
                }
                return best;
            }
            void CopyPose(Transform frame,List<SpriteRenderer> pieces,SpriteRenderer reference,
                          Transform origin,int index,bool isHit,bool isDown=false)
            {
                if(frame==null)return;
                var output=isDown?down:isHit?hurt:idle;
                foreach(var s in pieces){
                    if(s.transform.parent!=frame)continue;
                    var go=new GameObject("FS part "+s.name);
                    go.layer=reference.gameObject.layer;
                    var tr=go.transform;tr.SetParent(root,false);
                    tr.localPosition=origin.InverseTransformPoint(s.transform.position);
                    tr.localRotation=Quaternion.Inverse(origin.rotation)*s.transform.rotation;
                    var size=s.transform.lossyScale;var unit=origin.lossyScale;
                    tr.localScale=new Vector3(size.x/unit.x,size.y/unit.y,1);
                    var p=go.AddComponent(Il2CppType.Of<SpriteRenderer>()).Cast<SpriteRenderer>();
                    p.enabled=!isHit&&!isDown;p.sprite=s.sprite;p.sharedMaterial=s.sharedMaterial;
                    p.flipX=s.flipX;p.flipY=s.flipY;p.color=s.color;
                    p.sortingLayerID=reference.sortingLayerID;
                    p.sortingOrder=reference.sortingOrder+s.sortingOrder-32*index;
                    output.Add(p);
                }
            }
            internal static bool Add(Star star,Transform parent,List<LayerTarget> intro,
                                     CharacterAppearance a,SpriteRenderer main,
                                     SpriteRenderer reference,List<GameObject> copies)
            {
                if(a==null||main==null)return false;
                var all=a._sprenderer_charactermotion_Parts;
                if(all==null||all.Count==0)return false;
                var origin=main.transform;
                var pieces=new List<SpriteRenderer>();
                var seen=new HashSet<int>();
                for(int j=0;j<all.Count;j++){
                    var p=all[j];
                    if(p==null||!p.enabled||!p.gameObject.activeSelf||p.sprite==null||
                       !p.transform.IsChildOf(origin)||!seen.Add(p.GetInstanceID()))continue;
                    pieces.Add(p);
                }
                var idle=Select(pieces,"idle_f1","_idle");
                var hurt=Select(pieces,"dmg_f1","_dmg");
                if(idle==null&&hurt==null)return false;
                var size=origin.lossyScale;
                var view=a.GetView();
                float face=Facing(view,origin,1);
                if(Math.Abs(size.x)<.001f||Math.Abs(size.y)<.001f)return false;
                size.x=face*Math.Abs(size.x);
                int index=copies.Count;
                var go=new GameObject("FS layered target "+index);
                copies.Add(go);go.layer=reference.gameObject.layer;
                go.transform.SetParent(star==null?parent:star.anchor,false);
                float away=Away(parent,parent.parent?.Find("Sinclair"));
                if(star==null){
                    // RingDisciple is unmirrored. The layered pieces already include their facing.
                    var group=new LayerTarget(go.transform,new Vector3(0,0,index*.22f)){
                        owner=view,slot=index,sign=away};
                    group.CopyPose(hurt??idle,pieces,reference,origin,index,false);
                    var dead=Select(pieces,"dead_f1","_dead")??Select(pieces,"die_f1","_die");
                    group.CopyPose(dead,pieces,reference,origin,index,false,true);
                    var frame=new Framing();
                    Include(ref frame,group.idle,size);
                    float fit=frame.Factor;
                    group.oversize=frame.Big;
                    group.offset.x=frame.Offset(index,away);
                    go.transform.localScale=new Vector3(face*Math.Abs(size.x)*fit,Math.Abs(size.y)*fit,1);
                    group.offset.y=GroundedPivot(view,origin,go.transform);
                    go.transform.localPosition=group.offset;
                    int ceiling=Math.Min(reference.sortingOrder-6,-6)-32*index;
                    group.BehindStorm(group.idle,ceiling);
                    group.BehindStorm(group.down,ceiling);
                    Log("storm target "+index+" scale="+fit.ToString("F3")+" top="+ceiling+
                        " pivotY="+group.offset.y.ToString("F3"));
                    intro.Add(group);
                    Log("layered target "+index+" parts="+all.Count+" pose="+(hurt!=null?"hurt":"idle")+
                        " visible="+group.idle.Count+" down="+group.down.Count);
                    return true;
                }
                var pos=new Vector3(0,0,index*.44f);
                go.transform.localScale=new Vector3(-2*face*Math.Abs(size.x),2*Math.Abs(size.y),2);
                var target=new LayerTarget(go.transform,pos);
                target.CopyPose(idle??hurt,pieces,reference,origin,index,false);
                if(idle!=null)target.CopyPose(hurt,pieces,reference,origin,index,true);
                target.FrameStar(Math.Min(-4,reference.sortingOrder-4)-32*index,size,index,away);
                target.offset.y=GroundedPivot(view,origin,go.transform);
                go.transform.localPosition=target.offset;
                star.layered.Add(target);
                NoteStar("layered target "+index+" parts="+all.Count+" opening="+target.idle.Count+
                    " hurt="+target.hurt.Count+" pivotY="+target.offset.y.ToString("F3"));
                return true;
            }
        }
        // An idle producer can still have a boss transition selected. Never
        // replace a foreign selection, even between two segments of a story.
        sealed class Selection
        {
            readonly BattleProduceManager m;
            readonly string path;
            readonly ProduceBase previous;
            readonly bool wasSet,mainCam;
            readonly ulong playback,presentation;
            ProduceBase source;
            bool entered,released;

            internal static bool Available(BattleProduceManager m)
            {
                if(m==null||!m.isActiveAndEnabled||m.GetIsProducing()||m.isProducing||
                   m.IsPresentationActive||m._storyProduceBase!=null)return false;
                var script=m._curProduceBase;
                if(ReferenceEquals(script,null))
                    return !m.isSetProduce&&string.IsNullOrEmpty(m._curObjPath)&&
                           string.IsNullOrEmpty(m.CurrentProduceId)&&m.GetProduceScript()==null;
                return script!=null&&m.IsCurrentProduce(Scene)&&m.GetProduceScript()==script;
            }
            internal Selection(BattleProduceManager m)
            {
                this.m=m;
                path=m._curObjPath;previous=m._curProduceBase;
                wasSet=m.isSetProduce;mainCam=m.isMainCam;
                playback=m.PlaybackVersion;presentation=m.PresentationVersion;
            }
            internal bool SameSession()=>m!=null&&m.PlaybackVersion==playback&&
                m.PresentationVersion==presentation&&!m.IsPresentationActive&&m._storyProduceBase==null;
            internal bool Enter(bool select)
            {
                // Recheck after preload and camera callbacks, before the first write.
                if(!Available(m)||!SameSession()||m._curProduceBase!=previous||m._curObjPath!=path)return false;
                if(ReferenceEquals(previous,null)&&!select)return false;
                entered=true;
                try{
                    if(ReferenceEquals(previous,null))m.SetProduceObj(Scene,false,false);
                }finally{source=m._curProduceBase;}
                return SameSession()&&source!=null&&m.IsCurrentProduce(Scene)&&
                       m.GetProduceScript()==source&&!m.GetIsProducing()&&!m.isProducing;
            }
            internal void Release()
            {
                if(!entered||released)return;
                released=true;
                // Never undo another owner's selection, even a new play of 9-43.
                if(!SameSession()||m.isProducing||m.GetIsProducing()||m._curProduceBase!=source)return;
                // SetProduceObj can fault after publishing the ID but before
                // acquiring a director. IsCurrentProduce may still be false.
                if(m._curObjPath!=Scene&&!m.IsCurrentProduce(Scene))return;
                if(!ReferenceEquals(previous,null)&&previous!=source)return;
                // EndProduce stops playback only. Return the exact empty selection
                // (including null vs empty path) without releasing any cached objects.
                m.isSetProduce=wasSet;
                m.isMainCam=mainCam;
                if(ReferenceEquals(previous,null)){
                    m._curProduceBase=null;
                    m._curObjPath=path;
                }
            }
        }
        internal static void StarStart(CharacterAppearance actor,int index)
        {
            if(actor==null||closing||current!=null||index>0)return;
            Run r=null;
            Selection selection=null;
            try{
                var unit=actor.GetView();if(unit==null||unit.Appearance!=actor)return;
                if(!Battle225.Normal || !Battle225.Original(actor,unit))return;
                var v=unit.SkillPresentationViewer??unit.GetCurrentSkillViewer()??unit.GetTimelineSkillViewer();
                if(v==null||(v==lastStar&&unit.SkillPresentationVersion==lastStarVersion)||
                   v.GetSkillID()!=1101806||v.GetSkillActor()!=unit||v.IsCancel||v.IsEnd)return;
                var b=new Star();
                if(!b.Read(actor)){NoteStar("legacy timelines retained: no carrier bank");return;}
                if(!Cached()){NoteStar("not cached, legacy S8");return;}
                var m=Manager();
                if(!Selection.Available(m)||!m.PreloadProduceObj(Scene)){
                    NoteStar("scene busy or unavailable, legacy S8");return;
                }
                var native=BeforeSelection();
                selection=new Selection(m);
                if(!selection.Enter(true))return;
                var src=m.GetProduceScript();
                if(src==null||!src.HasTimelineIndex(1))return;
                var d=src.GetDirector();
                if(d==null||d.playableAsset==null||!d.playableAsset.name.StartsWith("ProduceObject_a1c9p3_r1",StringComparison.Ordinal))return;
                r=new Run{selection=selection,play=native,actor=actor,viewer=v,mgr=m,src=src,dir=d,star=b,last=Time.unscaledTimeAsDouble};
                current=r;
                r.Stage();
                r.play.Play(r,1);
                b.Swap();TransitionController.Begin(r);lastStarActor=actor;lastStar=v;lastStarVersion=unit.SkillPresentationVersion;
                NoteStar("segment 1 pending at "+(int)Math.Round(d.time*60)+" targets="+r.copies.Count);
            }catch(Exception ex){
                if(r!=null&&current==r)Finish("start rejected");
                WarnStar("legacy S8: "+ex.Message);
            }finally{
                if(selection!=null&&r==null)Attempt("S8 selection rollback",selection.Release);
            }
        }
        // The ring and motion callbacks share this readiness gate. A local scene
        // selected by the game can still be used while the cache query is in flight.
        // No stage/camera mutation or empty carrier assignment in the ring prefix.
        internal static TimelineAsset ReadyIntro(CharacterAppearance actor, BattleSkillViewer viewer,
            out BattleProduceManager m, out bool select)
        {
            m=null;select=false;
            if(spent||closing||current!=null||actor==null||viewer==null)return null;
            try{
                var clip=Carrier(actor);
                if(clip==null)return null;
                var unit=actor.GetView();
                if(!Battle225.Normal || !Battle225.Original(actor,unit)||viewer.GetSkillID()!=1101805||
                   viewer.GetSkillActor()!=unit||viewer.IsCancel||viewer.IsEnd||
                   (unit.SkillPresentationViewer??unit.GetCurrentSkillViewer()??unit.GetTimelineSkillViewer())!=viewer)
                    return null;
                bool local=Cached();
                if(!CanPreview)return null;
                m=Manager();
                bool idle=Selection.Available(m);
                select=idle&&local&&m.PreloadProduceObj(Scene);
                if(!idle||!Selection.Available(m)||(!select&&(!m.IsCurrentProduce(Scene)||m.GetProduceScript()==null)))return null;
                return clip;
            }catch(Exception e){Warn("intro readiness: "+e.Message);return null;}
        }

        internal static TimelineAsset Open(CharacterAppearance actor,BattleSkillViewer viewer)
        {
            Run r=null;
            Selection selection=null;
            try{
                var clip=ReadyIntro(actor,viewer,out var m,out var select);
                if(clip==null)return null;
                var native=BeforeSelection();
                selection=new Selection(m);
                if(!selection.Enter(select))return null;
                var src=m.GetProduceScript();
                if(src==null||!src.HasTimelineIndex(0)||!src.HasTimelineIndex(1))return null;
                var d=src.GetDirector();
                if(d==null||d.playableAsset==null||!d.playableAsset.name.StartsWith("ProduceObject_a1c9p3_r1",StringComparison.Ordinal))
                    throw new InvalidOperationException("unexpected scene director");
                r=new Run {selection=selection,play=native,carrier=clip,actor=actor,viewer=viewer,mgr=m,src=src,dir=d,last=Time.unscaledTimeAsDouble};
                current=r;
                r.Stage();
                r.play.Play(r,0);
                TransitionController.Begin(r);
                Log("segment 0 pending; targets="+r.copies.Count);
                return clip;
            }catch(Exception e){
                if(r!=null&&current==r)Finish("start rejected");
                Warn("falling back to S4/S5: "+e.GetType().Name+" "+e.Message);
                return null;
            }finally{
                if(selection!=null&&r==null)Attempt("S7 selection rollback",selection.Release);
            }
        }
        static NativePlayback BeforeSelection()
        {
            TransitionController.Clear();
            var playback=new NativePlayback();
            Attempt("camera preflight",()=>playback.CaptureCamera(
                Obj.FindObjectOfType(Il2CppType.Of<BattleCamManager>())?.TryCast<BattleCamManager>()));
            return playback;
        }
        static bool StagePaused()=>Time.timeScale<=0||StageController.Instance!=null&&StageController.Instance.GetIsPause();
        internal static void Watch()
        {
            var r=current;
            if(r==null||closing||!r.owns)return;
            try{
                double now=Time.unscaledTimeAsDouble;
                string reason=r.ExitReason(now);
                if(reason!=null){Finish(reason);return;}
                double t=r.dir.time;
                if(!double.IsFinite(t)){Finish("invalid director time");return;}
                double dt=r.seen?Math.Max(0,now-r.clock):0;
                r.seen=true;r.clock=now;r.missed=false;
                if(StagePaused()||r.dir.state==PlayState.Paused&&r.star?.Held!=true&&t*60<(r.star==null?TransitionController.PeakA:1978)){
                    r.Pause(now,dt);return;
                }
                if(r.paused){
                    r.tail.Suspend(dt);
                    if(r.star!=null)r.star.Suspend(r.dir,dt);
                    dt=0;r.paused=false;r.last=now;
                }
                if(!r.advanced){
                    if(!(t>r.max+.0001)){
                        if(dt>0){r.firstWait+=Math.Min(.1,dt);r.firstSamples++;}
                        if(r.firstSamples>=3&&r.firstWait>=1.2-1e-6){
                            Warn("no first frame, state="+r.dir.state+" time="+t+" waiting="+r.src.IsWaitingForStoryMarker);
                            Finish("start timeout");
                        }
                        return;
                    }
                    if(t*60>=(r.star==null?960:1978)){Finish("start outside segment");return;}
                    r.Reveal(t,now);
                }
                TransitionController.Frame(r,t*60);
                if(r.star!=null){
                    r.hud.Tick(now);
                    string end=r.star.Sync(r,now);
                    if(end!=null){Finish(end);return;}
                    r.Refresh(r.dir.time,now);
                    return;
                }
                // Boundaries stay inside the existing one-coin and three-coin
                // skill lifetimes. The next story must never start by itself.
                if(t>=960.0/60.0 || t+.04<r.max){
                    Finish("director left segment");return;
                }
                r.hud.Tick(now);
                if(t>r.max+.0001){r.max=t;r.last=now;}
                if(!r.bound&&r.actor.IsRunningTimeline&&r.actor.CurrentMotionDetail==MOTION_DETAIL.S7){
                    var ad=r.actor._playableDirector;
                    if(ad!=null && ad.playableAsset!=null && ad.playableAsset==r.carrier)r.bound=true;
                }
                if(r.bound&&!spent&&t>.02){
                    spent=true;Log("first cast confirmed, subsequent S7 = 50/50");
                }
                if(!r.bound&&t>.75){Finish("carrier not bound");return;}
                if(now-r.last>2.5){Finish("director stalled");return;}
                r.Refresh(t,now);
                if(r.bound){
                    try{r.tail.Observe(r.actor,r.dir,r.carrier,t*60);}
                    catch(Exception e){Warn("cruise skipped "+e.Message);Attempt("restore speed",r.tail.Restore);}
                    if(r.tail.Close(t*60,now))Finish(r.tail.notified?"segment end":"carrier timeout");
                }
            }catch(Exception e){Finish("interrupted: "+e.Message);}
        }
        static void Finish(string why)
        {
            var r=current;
            if(r==null||closing)return;
            closingStar=r.star!=null;closing=true;current=null;
            r.leavingStage=why=="stage reset"||why=="battlefield changed";
            if(r.leavingStage){manager=null;preloaded=false;otherActors.Clear();Shows.ClearPlans();}
            try{
                Attempt("exit status",()=>{
                    bool normal=why=="segment end"||why=="skill ended"||why=="native segment completed"||why=="carrier timeout";
                    double f=Math.Max(r.max,r.dir==null?0:r.dir.time)*60;
                    r.fade=normal&&r.advanced&&r.viewer!=null&&!r.viewer.IsCancel&&r.field.Valid()&&
                        r.actor!=null&&r.mgr!=null&&r.mgr.isActiveAndEnabled&&r.play.Own(r,!r.mgr.GetIsProducing())&&
                        (r.star==null||r.star.coin==3)&&f>=TransitionController.StartFrame(r);
                    if(r.fade)TransitionController.CloseAt(r,f);
                });
                r.Dispose();
            }
            catch(Exception e){Warn("cleanup: "+e.Message);}
            finally{
                Attempt("return produce selection",r.selection.Release);
                if(r.star==null){
                    try{Shows.ReturnIntro(r.actor);}catch(Exception ex){Warn("intro slot "+ex.Message);}
                }
                closing=false;closingStar=false;
                if(r.star!=null)NoteStar(why+" after frame "+(int)(r.max*60)+" coin "+r.star.coin+" restored");
                else Log(why+" at frame "+(int)(r.max*60));
            }
        }
        // Only replace the TMP label. Never reopen a damage slot, edit its total,
        // advance combat events, or synthesize additional hit notifications.
        internal sealed class StoryTotal
        {
            const string Path="[Canvas]BattleRetterBoxUI/[Script]BattleEncounterDamageTypoController";
            BattleTotalDamageTypoSlot slot;
            int prior,amount,lastStep=-1,lastShown=-1,pulses;
            bool animationUnavailable;
            void Pulse(int number)
            {
                // The opening hit has already played its UI animation. Subsequent
                // visible increases get just the native slot animation, never Open().
                int before=lastShown;
                lastShown=number;
                if(before<0||number<=before||animationUnavailable||slot==null||
                   !slot.gameObject.activeInHierarchy)return;
                try{slot.StartTakeDamageAnim();pulses++;}
                catch(Exception e){animationUnavailable=true;Warn("TOTAL animation skipped: "+e.Message);}
            }
            string original,written;
            int digitAt;
            static int Digits(string text,string expected)
            {
                if(string.IsNullOrEmpty(text))return -1;
                bool tag=false;
                int index=-1;
                for(int i=0;i<text.Length;i++){
                    if(text[i]=='<'){tag=true;continue;}
                    if(text[i]=='>'){tag=false;continue;}
                    if(tag || !char.IsDigit(text[i]))continue;
                    if(index>=0||i+expected.Length>text.Length||
                        string.CompareOrdinal(text,i,expected,0,expected.Length)!=0)return -1;
                    index=i;i+=expected.Length-1;
                }
                return index;
            }
            bool closed;
            // Sinclair_NightDrifter_S7_Timeline_1: 501 = .5789,
            // 508 = .4211 over ten hits. Borrow the fractions for the label.
            // Schedule by 943-A director frame, with one settlement at 522.
            // Fx_Hit (2) pulses every 6 frames from 510: take alternate pulses.
            // Fall and gaksinc_seq_4 at 618. Wind_F begins at 502 and emits
            // every 9 frames. Finish on its last joint burst with wind_1 (1).
            const int Count=10;
            static readonly int[] Cues={534,546,558,570,582,594,618,637,655,664};
            internal static int StepAt(int frame){
                int n=0;
                while(n<Count&&frame>=Cues[n])n++;
                return n;
            }
            internal static int Shown(int delta,int step)
            {
                // Round cumulative fractions, not each small increment.
                // This preserves the exact sum for small hits and full Int32 totals.
                long weight=57890L+4211L*Math.Min(Count,Math.Max(0,step));
                return (int)((delta*weight+50000L)/100000L);
            }
            internal void Tick(double time)
            {
                if(closed)return;
                try{
                    int frame=(int)(time*60+.00001);
                    if(frame>=Cues[Count-1]){
                        Release(true,frame);return;
                    }
                    if(slot==null){
                        if(amount!=0){Release();return;}
                        var ui=BattleUIRoot.Instance;
                        if(ui==null)return;
                        var tr=ui.transform.Find(Path);
                        if(tr==null)return;
                        var ctrl=tr.GetComponent(Il2CppType.Of<BattleEncounterDamageTypoController>())?.TryCast<BattleEncounterDamageTypoController>();
                        if(ctrl==null)return;
                        slot=ctrl.EnemyDamagedSlot;
                        if(slot==null)return;
                    }
                    int actual=slot.GetTotalDamage();
                    if(frame<455){
                        prior=slot.gameObject.activeInHierarchy?Math.Max(0,actual):0;return;
                    }
                    if(!slot.gameObject.activeInHierarchy||actual<=0){
                        if(amount>0)Release();else prior=0;
                        return;
                    }
                    if(actual<prior)prior=0;
                    if(actual==prior)return;
                    var label=slot.tmp_damage;
                    if(label==null)return;
                    string real=actual.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    string now=label.text;
                    if(amount!=actual-prior){
                        if(amount!=0 && actual<prior+amount){Release();return;}
                        amount=actual-prior;lastStep=-1;original=null;
                    }
                    if(now!=written || original==null){
                        // Wait for the actual native text and retain any rich text tags.
                        digitAt=Digits(now,real);
                        if(digitAt<0)return;
                        original=now;
                    }
                    int step=StepAt(frame);
                    if(step<lastStep)return;
                    int n=prior+Shown(amount,step);
                    if(lastStep==step&&now==written)return;
                    string next=original.Substring(0,digitAt)+n.ToString(System.Globalization.CultureInfo.InvariantCulture)
                        +original.Substring(digitAt+real.Length);
                    if(now!=next)label.text=next;
                    written=next;
                    if(step!=lastStep){
                        if(lastStep>=0)Pulse(n);else lastShown=n;
                        Log("TOTAL "+step+"/"+Count+" = "+n+" at "+frame+" native pulses="+pulses);
                    }
                    lastStep=step;
                }catch(Exception e){Release();Warn("native TOTAL fallback: "+e.Message);}
            }
            internal void Release(bool complete=false,int frame=-1)
            {
                if(closed)return;
                closed=true;
                try{
                    if(slot!=null&&written!=null&&slot.tmp_damage!=null&&slot.tmp_damage.text==written){
                        int actual=slot.GetTotalDamage();
                        slot.tmp_damage.text=actual==prior+amount&&original!=null?original:
                            actual.ToString(System.Globalization.CultureInfo.InvariantCulture);
                        if(complete && actual==prior+amount){
                            Pulse(actual);
                            Log("TOTAL "+Count+"/"+Count+" = "+actual+" at "+frame+" native pulses="+pulses);
                        }
                    }
                }catch(Exception e){Warn("TOTAL restore: "+e.Message);}
            }
        }
        sealed class CleanHud
        {
            // Both supported scenes have no existing CanvasGroup at these points.
            // As with Star, leave the native damage slot, black/gold corners,
            // perimeter effects, fade controller, input blockers and menus alone.
            static readonly string[] panels={
                "[Canvas]BattleRetterBoxUI/[Script]OutterEffectContoller/canvas",
                "[Canvas]BattleRetterBoxUI/DialogHolder",
                "[Canvas]BattleRetterBoxUI/DialogHolder_Mid",
                "[Canvas]BattleRetterBoxUI/DialogHolder_Upper",
                "[Canvas]PerspectiveUI/SafeArea",
                "[Canvas,Script]BattleUIController/SafeArea/[Script]AnnouncerUIController",
                "[Canvas,Script]BattleUIController/SafeArea/[Script]NewOperationController/[Rect]ActiveControl",
                "[Canvas]BattleFrontUI/[Rect]SubtitleRoot",
                "[Canvas]BattleFrontUI/[Script]ActTypoController",
                "[Script]BattleSkillViewUIController/[Canvas]Canvas",
                "BattleCutSceneUI/Rect_3Skill",
                "[Canvas]TutorialUIManager/[Rect]SettingUI"
            };
            readonly List<CanvasGroup> masks=new List<CanvasGroup>();
            readonly List<Renderer> sparks=new List<Renderer>();
            readonly HashSet<int> units=new HashSet<int>();
            internal int generation;
            BattleUIRoot owner;
            bool failed;
            double scan;
            internal static bool CanCover(BattleUIRoot ui)
            {
                return ui!=null && ui.isActiveAndEnabled && Time.timeScale>0 && !ui.IsRunningFadeEffect && !Menu(ui);
            }
            internal static bool Menu(BattleUIRoot ui)=>ui!=null&&
                (ui.IsActiveOptionPanel()||ui.IsActiveInformationPanel()||ui.IsActiveBuffPopup());
            void Mask(Transform tr)
            {
                if(tr==null || tr.GetComponent(Il2CppType.Of<CanvasGroup>())!=null)return;
                var g=tr.gameObject.AddComponent(Il2CppType.Of<CanvasGroup>()).Cast<CanvasGroup>();
                masks.Add(g);
                g.alpha=0;g.blocksRaycasts=false;g.interactable=false;
            }
            internal void MaskDamage(BattleUnitView view)
            {
                if(failed||owner==null||view==null)return;
                try{
                    var pivot=view.ZPivot;
                    if(pivot!=null&&units.Add(pivot.GetInstanceID())){
                        Mask(pivot.Find("[Canvas]UIByDirection"));
                        Mask(pivot.Find("[Canvas]UpperUI/[Layout]UpperUI"));
                        Mask(pivot.Find("[Canvas]UpperUI/[Script]BufTypo"));
                        Mask(pivot.Find("[Canvas]BottomUI"));
                    }
                }catch(Exception e){Warn("unit mask skipped: "+e.Message);}
            }
            internal void Tick(double now)
            {
                if(failed)return;
                try{
                    var ui=BattleUIRoot.Instance;
                    if(owner!=ui || !CanCover(ui)){
                        if(masks.Count!=0 || owner!=null)Release();
                        if(!CanCover(ui))return;
                    }
                    if(owner==null){
                        owner=ui;
                        generation++;
                        foreach(var path in panels)Mask(ui.transform.Find(path));
                        Log("story HUD masks="+masks.Count+" | retain native TOTAL, corners and rim");
                        scan=0;
                    }
                    if(now<scan)return;
                    scan=now+.20;
                    foreach(var g in masks){
                        if(g==null)continue;
                        var rr=g.transform.GetComponentsInChildren(Il2CppType.Of<Renderer>(),false);
                        for(int j=0;j<rr.Length;j++){
                            var q=rr[j]?.TryCast<Renderer>();
                            if(q==null||q.forceRenderingOff)continue;
                            if(!sparks.Contains(q))sparks.Add(q);
                            q.forceRenderingOff=true;
                        }
                    }
                }catch(Exception e){failed=true;Release();Warn("HUD skipped: "+e.Message);}
            }
            internal void Fade(float exposure)
            {
                float opacity=(float)Math.Pow(1-Unit(exposure),1.6);
                foreach(var g in masks)if(g!=null)g.alpha=opacity;
            }
            internal void Release()
            {
                owner=null;
                units.Clear();
                foreach(var q in sparks)try{if(q!=null)q.forceRenderingOff=false;}catch(Exception){}
                sparks.Clear();
                foreach(var g in masks)try{
                    if(g==null)continue;
                    g.alpha=1;g.blocksRaycasts=true;g.interactable=true;
                    Obj.Destroy(g);
                }catch(Exception){}
                masks.Clear();
            }
        }

        sealed class Pose
        {
            // Both Recorded clips bind the victim sprite. Clip 2 starts at frame
            // 510 with clip-in 457. Its "dead" key is 565, hence 510+565-457.
            internal const int Fall=618;
            internal Sprite damaged,down;
            internal bool FromSheet(Sprite current,List<Sprite> borrowed,List<SpriteAtlas> sheets)
            {
                if(current==null||(damaged!=null&&down!=null))return false;
                // The lookup must bind to THIS target's original sprite. Many
                // unrelated atlases have identically named dmg/dead entries.
                SpriteAtlas match=null;
                foreach(var sheet in sheets){
                    if(sheet==null||!sheet.CanBindTo(current))continue;
                    if(match!=null&&match!=sheet)return false;
                    match=sheet;
                }
                if(match==null)return false;
                Sprite Pick(params string[] names){
                    foreach(string name in names){
                        var clone=match.GetSprite(name);
                        if(clone==null)continue;
                        borrowed.Add(clone);
                        return clone;
                    }
                    return null;
                }
                if(damaged==null)damaged=Pick("dmg2","dmg","Damaged","damaged","damage","Dmg");
                if(down==null)down=Pick("dead","Dead","dead_1","die","Die");
                Log("target atlas "+match.name+" | hurt="+(damaged!=null)+" dead="+(down!=null));
                return true;
            }
            internal BattleUnitView owner;
            internal int slot;
            internal bool big;
            internal float sign=1;
            internal Vector3 ground;
            Sprite initial;
            static bool Is(string n,string suffix)=>n.Equals(suffix,StringComparison.OrdinalIgnoreCase)||
                n.EndsWith("_"+suffix,StringComparison.OrdinalIgnoreCase);
            static Sprite Listed(CharacterAppearance a,MOTION_DETAIL key)
            {
                var list=a.motionList;
                if(list==null)return null;
                for(int i=0;i<list.Count;i++){
                    var m=list[i];if(m==null||m._motiondetail!=key)continue;
                    var frames=m.motionSpriteList;
                    if(frames!=null && frames.Count>0)return frames[frames.Count-1]?.sprites;
                }
                return null;
            }
            // Sample only a blank, detached sprite hierarchy, never a unit or
            // the shared animation controller. No Animator or gameplay scripts.
            internal void Read(CharacterAppearance a)
            {
                GameObject probe=null;
                try{
                    damaged=Listed(a,MOTION_DETAIL.Damaged_2)??Listed(a,MOTION_DETAIL.Damaged);
                    down=Listed(a,MOTION_DETAIL.Dead);
                    var animator=a._anim;
                    var ctl=animator==null?null:animator.runtimeAnimatorController;
                    if(ctl==null)return;
                    var clips=ctl.animationClips;
                    AnimationClip hurt=null,hurt2=null,dead=null;
                    for(int n=0;n<clips.Length;n++){
                        var clip=clips[n];if(clip==null)continue;
                        var key=clip.name;
                        if(Is(key,"Damaged_2")||Is(key,"Damaged2"))hurt2=clip;
                        else if(Is(key,"Damaged"))hurt=clip;
                        else if(Is(key,"Dead"))dead=clip;
                    }
                    if(hurt2==null&&hurt==null&&dead==null)return;
                    probe=new GameObject("FS219 pose sampler");
                    var tr=probe.transform;
                    foreach(var n in new[]{"[Transform,Fixed]ScaleAndPositionPivot","[Transform]PivotForAnim","[SpRenderer]"}){
                        var child=new GameObject(n);
                        child.transform.SetParent(tr,false);tr=child.transform;
                    }
                    var sr=tr.gameObject.AddComponent(Il2CppType.Of<SpriteRenderer>()).Cast<SpriteRenderer>();
                    sr.forceRenderingOff=true;
                    Sprite Sample(AnimationClip clip){
                        if(clip==null)return null;
                        sr.sprite=null;
                        clip.SampleAnimation(probe,clip.length*.95f);
                        return sr.sprite;
                    }
                    damaged=Sample(hurt2)??damaged??Sample(hurt);
                    down=down??Sample(dead);
                }catch(Exception e){Warn("pose lookup skipped: "+e.Message);}
                finally{if(probe!=null){probe.SetActive(false);Obj.Destroy(probe);}}
            }
            internal void Apply(SpriteRenderer pic,SpriteRenderer live,double t)
            {
                if(pic==null)return;
                if(initial==null)initial=pic.sprite;
                if(t>=522.0/60 && live!=null&&live.enabled&&live.sprite!=null){
                    var sprite=live.sprite;
                    if(down==null&&(Is(sprite.name,"dead")||Is(sprite.name,"die")))down=sprite;
                    if(damaged==null&&(Is(sprite.name,"dmg")||Is(sprite.name,"dmg2")||Is(sprite.name,"damaged")))
                        damaged=sprite;
                }
                bool dead=t>=Fall/60.0 && down!=null && down!=damaged && down!=initial &&
                    !Is(down.name,"dmg")&&!Is(down.name,"dmg2")&&!Is(down.name,"damaged")&&DeadNow(owner);
                var next=dead?down:damaged??initial;
                if(next==null)return;
                if(pic.sprite!=next)pic.sprite=next;
                pic.transform.localPosition=Impact(ground,t*60,slot,big,sign);
            }
        }
        const string LensPath="Produce_Camera_Pivot/RotatePivotX/RotatePivotMinus/Produce_Camera";
        static void Attempt(string what,Action action)
        {
            try{action();}catch(Exception e){Warn(what+" "+e.Message);}
        }

        // Keep the original VFX transform, activation track and simulation.
        // Resolve once before PlayProduceOverride moves camPivot to MainCam.
        internal sealed class NativeSlashGuard
        {
            const string Cut="Fx_MSing_ScreenSlash/";
            const string Blade=Cut+"Fx_Slash_Sword Variant/Pivot/Slash";
            const string Tail="Fx_Hit_Screen/pivot/";
            internal static readonly string[] Paths={
                Blade,Blade+"/slash_In",Blade+"/spark",Cut+"spark",Tail+"Pierce",Tail+"Pierce (1)"
            };
            static readonly int[] Checks={491,497,531};
            readonly List<Leaf> nodes=new List<Leaf>();
            Renderer square;
            int next;
            bool closed,prepared;
            internal void Capture(Transform scene)
            {
                var lens=scene.Find(LensPath);
                if(lens==null)return;
                square=lens.Find("Square")?.GetComponent(Il2CppType.Of<Renderer>())?.TryCast<Renderer>();
                var pivot=lens.Find("camPivot");
                if(pivot==null)return;
                foreach(var path in Paths){
                    var t=pivot.Find(path);
                    if(t==null||t.name!=path.Substring(path.LastIndexOf('/')+1)||!t.IsChildOf(pivot))continue;
                    var p=t.GetComponent(Il2CppType.Of<ParticleSystemRenderer>())?.TryCast<ParticleSystemRenderer>();
                    var fx=t.GetComponent(Il2CppType.Of<ParticleSystem>())?.TryCast<ParticleSystem>();
                    if(p!=null&&fx!=null)nodes.Add(new Leaf{r=p,ps=fx,tag=path==Cut+"spark"?"sparkRoot":t.name});
                }
            }
            // A conservative viewport intersection of the world AABB. GPU
            // occlusion, shader discard and blending still require video.
            static bool Visible(Camera cam,ParticleSystemRenderer r)
            {
                var b=r.bounds;
                var lo=b.min;var hi=b.max;
                float x=1e20f,y=1e20f,z=1e20f,X=-1e20f,Y=-1e20f,Z=-1e20f;
                for(int i=0;i<8;i++){
                    var a=cam.WorldToViewportPoint(new Vector3((i&1)==0?lo.x:hi.x,(i&2)==0?lo.y:hi.y,(i&4)==0?lo.z:hi.z));
                    x=Math.Min(x,a.x);X=Math.Max(X,a.x);y=Math.Min(y,a.y);Y=Math.Max(Y,a.y);z=Math.Min(z,a.z);Z=Math.Max(Z,a.z);
                }
                return X>=0&&x<=1&&Y>=0&&y<=1&&Z>=cam.nearClipPlane&&z<=cam.farClipPlane;
            }
            sealed class Leaf
            {
                internal string tag;
                internal ParticleSystemRenderer r;
                internal ParticleSystem ps;
                Material source,copy;
                int oldLayer,toLayer=-1,oldOrder,writtenOrder,fix;
                bool freed,off,ordered,initialized,disabled;
                internal void Begin(int lift,int queueLift)
                {
                    oldLayer=r.gameObject.layer;oldOrder=r.sortingOrder;
                    writtenOrder=Math.Min(32767,oldOrder+lift);
                    initialized=true;
                    var materials=r.sharedMaterials;
                    if(materials==null||materials.Length!=1||materials[0]==null)return;
                    source=materials[0];
                    bool z=source.HasProperty("_ZTest")&&source.GetFloat("_ZTest")!=8;
                    bool write=source.HasProperty("_ZWrite")&&source.GetFloat("_ZWrite")!=0;
                    int target=Math.Min(5000,Math.Max(0,source.renderQueue)+queueLift);
                    if(!z&&!write&&target==source.renderQueue)return;
                    copy=new Material(source);
                    if(target!=source.renderQueue){copy.renderQueue=target;fix|=4;}
                    if(z)copy.SetFloat("_ZTest",8);
                    if(write)copy.SetFloat("_ZWrite",0);
                    if(z||write)fix|=8;
                }
                internal void Correct(int mask)
                {
                    if(!initialized||disabled||r==null||!r.enabled||!r.gameObject.activeInHierarchy)return;
                    if(r.forceRenderingOff){off=true;fix|=1;r.forceRenderingOff=false;}
                    var go=r.gameObject;
                    if(toLayer>=0&&go.layer==toLayer&&(mask&(1<<oldLayer))!=0){go.layer=oldLayer;toLayer=-1;}
                    if(go.layer==oldLayer&&(mask&(1<<oldLayer))==0){
                        // Change only the emitter's own GameObject. No child
                        // recursion and no rewriting the global camera mask.
                        // Default (0) also belongs to the known battle transparent
                        // passes. Layer 12 is available only on some skill renderers.
                        int candidate=(mask&(1<<11))!=0?11:(mask&1)!=0?0:(mask&(1<<12))!=0?12:-1;
                        if(candidate>=0&&go.GetComponents(Il2CppType.Of<Renderer>()).Length==1){
                            toLayer=candidate;fix|=2;go.layer=candidate;
                        }
                    }
                    if(writtenOrder>oldOrder&&r.sortingOrder==oldOrder){
                        ordered=true;fix|=4;r.sortingOrder=writtenOrder;
                    }
                    if(copy!=null&&r.sharedMaterial==source)r.sharedMaterial=copy;
                }
                internal string Describe(Camera cam)
                {
                    if(r==null)return tag+" missing";
                    var m=r.sharedMaterial;int layer=r.gameObject.layer;
                    return tag+" en="+(r.enabled&&r.gameObject.activeInHierarchy?1:0)+" off="+(off?"1>":"")+(r.forceRenderingOff?1:0)+
                        " layer="+oldLayer+">"+layer+" mask="+((cam.cullingMask&(1<<layer))!=0?1:0)+
                        " order="+oldOrder+">"+r.sortingOrder+" q="+(m==null?-1:m.renderQueue)+
                        " inFrustum="+(Visible(cam,r)?1:0)+" fix="+fix+" particles="+(ps==null?-1:ps.particleCount);
                }
                internal void Release()
                {
                    disabled=true;
                    if(!initialized||freed)return;
                    Attempt("slash off",()=>{if(r!=null&&off&&!r.forceRenderingOff)r.forceRenderingOff=true;off=false;});
                    Attempt("slash layer",()=>{if(r!=null&&toLayer>=0&&r.gameObject.layer==toLayer)r.gameObject.layer=oldLayer;toLayer=-1;});
                    Attempt("slash order",()=>{if(r!=null&&ordered&&r.sortingOrder==writtenOrder)r.sortingOrder=oldOrder;ordered=false;});
                    Attempt("slash material",()=>{
                        if(copy!=null){
                            if(r!=null&&r.sharedMaterial==copy)r.sharedMaterial=source;
                            Obj.Destroy(copy);copy=null;
                        }
                    });
                    freed=copy==null&&!off&&!ordered&&toLayer<0;
                }
            }
            internal void Tick(double f,Camera cam)
            {
                if(closed||f<484)return;
                if(f>=650){Release();return;}
                if(cam==null)return;
                if(!prepared){
                    prepared=true;
                    int lowest=32767,firstQueue=5000;
                    foreach(var n in nodes){
                        if(n.r==null)continue;
                        lowest=Math.Min(lowest,n.r.sortingOrder);
                        var mat=n.r.sharedMaterial;
                        if(mat!=null)firstQueue=Math.Min(firstQueue,Math.Max(0,mat.renderQueue));
                    }
                    int lift=square==null?0:Math.Max(0,square.sortingOrder+1-lowest);
                    int queue=Math.Min(5000,Math.Max(3050,(square?.sharedMaterial?.renderQueue??3000)+1));
                    foreach(var n in nodes)try{if(n.r!=null)n.Begin(lift,Math.Max(0,queue-firstQueue));}
                    catch(Exception e){n.Release();Warn("guard skipped "+n.tag+" "+e.Message);}
                }
                foreach(var n in nodes)try{n.Correct(cam.cullingMask);}
                catch(Exception e){n.Release();Warn("guard release "+n.tag+" "+e.Message);}
                while(next<Checks.Length&&f+.00001>=Checks[next]){
                    int point=Checks[next++];
                    var line="SlashGuard f="+point+" actual="+f.ToString("F1")+" square="+
                        (square!=null&&square.enabled&&square.gameObject.activeInHierarchy&&!square.forceRenderingOff?1:0)+
                        " mask=0x"+cam.cullingMask.ToString("X")+" found="+nodes.Count+"/"+Paths.Length;
                    foreach(var n in nodes)try{line+=" | "+n.Describe(cam);}catch(Exception){line+=" | "+n.tag+" unavailable";}
                    Log(line);
                }
            }
            internal void Release(){closed=true;foreach(var n in nodes)n.Release();}
        }
        internal sealed class Cruise
        {
            const int ReturnB=585,TargetB=590;
            PlayableDirector director;
            TimelineAsset asset;
            PlayableHandle root;
            double saved,written,previous=-1,peakStart=-1;
            bool active,done;
            internal bool notified;
            internal bool Owns(PlayableDirector ad)
            {
                if(ad==null||ad!=director||ad.playableAsset!=asset||!root.IsValid())return false;
                var graph=ad.playableGraph;
                return graph.IsValid()&&graph.GetRootPlayableCount()==1&&graph.GetRootPlayable(0).GetHandle().Equals(root);
            }
            internal void Restore()
            {
                done=true;
                if(!active)return;
                // A destroyed graph needs no restoration. Never touch another
                // generation or an externally changed pause/speed.
                if(Owns(director)&&Math.Abs(root.GetSpeed()-written)<.000001){
                    root.SetSpeed(saved);
                    Log("carrier released at "+(director.time*60).ToString("F1")+" speed="+saved);
                }
                active=false;
            }
            internal void Pause(){
                if(active){Restore();done=false;}
                previous=-1;
            }
            internal bool CanReturn(PlayableDirector ad)
            {
                if(active||ad==null||ad.state!=PlayState.Playing||!(ad.time*60>=ReturnB))return false;
                if(director!=null&&!Owns(ad))return false;
                var graph=ad.playableGraph;
                if(!graph.IsValid()||graph.GetRootPlayableCount()!=1)return false;
                var h=graph.GetRootPlayable(0).GetHandle();
                return h.IsValid()&&h.GetTime()*60>=ReturnB&&Math.Abs(h.GetSpeed()-1)<1e-6;
            }
            internal void Observe(CharacterAppearance a,PlayableDirector story,TimelineAsset expected,double f,bool third=false)
            {
                if(done||Time.timeScale<=0)return;
                var ad=a._playableDirector;
                string title=third?Star.NameB+"3":Name;
                int start=third?489:670,brake=third?ReturnB:948;
                if(ad==null||ad==story||expected==null||ad.playableAsset!=expected||
                   (expected.name!=title&&expected.name!=title+"(Clone)")||
                   a.CurrentMotionDetail!=(third?MOTION_DETAIL.S8:MOTION_DETAIL.S7)||!a.IsRunningTimeline){
                    if(active)Restore();
                    return;
                }
                if(active&&(!Owns(ad)||Math.Abs(root.GetSpeed()-written)>.000001)){Restore();return;}
                if(ad.state!=PlayState.Playing){if(active)Restore();return;}
                // Director and graph clocks can briefly diverge during a
                // pause or a speed change. Brake using the leading clock.
                double local=ad.time*60;
                if(active)local=Math.Max(local,root.GetTime()*60);
                if(!double.IsFinite(local)){Restore();return;}
                double step=previous<0?0:local-previous;
                previous=local;
                if(step<-.01){Restore();return;}
                if(local>=brake){Restore();return;}
                if(f<(third?1820:670)||local<start)return;
                if(step<=0){if(active)Restore();return;}
                if(!active){
                    var graph=ad.playableGraph;
                    if(!graph.IsValid()||graph.GetRootPlayableCount()!=1)return;
                    var handle=graph.GetRootPlayable(0).GetHandle();
                    if(!handle.IsValid())return;
                    double rootFrame=handle.GetTime()*60;
                    if(!double.IsFinite(rootFrame)||rootFrame<start)return;
                    local=Math.Max(local,rootFrame);
                    double s=handle.GetSpeed();
                    if(!(s>0&&s<=8))return;
                    director=ad;asset=expected;root=handle;saved=s;
                }
                double ratio=third?7.0:4.5;
                if(third){
                    // 1820/489 leaves 60 story frames but only 101 carrier frames.
                    // Spend the extra 41 frames at up to 7x. Taper quadratically
                    // over the last four full-speed steps of that surplus, so the
                    // story reaches peak white with the actor still near F590.
                    double prior=active?written/saved:1;
                    double horizon=Math.Max(8*saved,2*step/prior);
                    double slack=TargetB-local-saved*Math.Max(0,TransitionController.PeakB+TransitionController.SpanB-f);
                    double ramp=Math.Clamp(slack/(4*ratio),0,1);
                    // Guard the next *interval*, including a missed update. Do
                    // not wait until an accelerated tick has crossed F600.
                    ratio=Math.Min(1+(ratio-1)*ramp*ramp,Math.Min((599-local)/horizon,1+(slack+8)/horizon));
                    if(local>=brake||ratio<=1){Restore();return;}
                    if(active&&ratio>=prior-1e-6)return;
                }else{
                    double margin=Math.Max(1,(active?step:step*ratio)*1.25);
                    if(local+margin>=brake){Restore();return;}
                    if(active)return;
                }
                bool starting=!active;
                root.SetSpeed(saved*ratio);
                written=saved*ratio;active=true;
                if(starting)Log("cruise story="+f.ToString("F1")+" carrier="+local.ToString("F1")+" speed="+saved+">"+written);
            }
            internal bool Close(double f,double now)
            {
                if(f<TransitionController.PeakA)return false;
                if(peakStart<0)peakStart=now;
                // An early carrier notification cannot cut a slowed native flash short.
                if(notified&&f>=TransitionController.PeakA+TransitionController.SpanA)return true;
                if(f<786&&now-peakStart<.7)return false;
                Warn("carrier or story timeout, use bounded camera return");
                return true;
            }
            internal void Suspend(double dt){if(peakStart>=0)peakStart+=Math.Max(0,dt);}
        }
        // An observation only. The original call and its downstream Skill_EndCheck
        // always run, even if this optional listener is unavailable.
        internal static void CompleteObserved(CharacterAppearance a)
        {
            var r=current;
            if(r==null||closing||r.actor!=a||r.star==null||!r.owns||r.viewer.IsCancel)return;
            var ad=a._playableDirector;
            if(ad==null||ad==r.dir||a.CurrentMotionDetail!=MOTION_DETAIL.S8||
               !r.star.Third(ad.playableAsset?.TryCast<TimelineAsset>()))return;
            NoteStar($"native B3 HitCheaker #{++r.star.checks} carrier={ad.time*60:F2} story={r.dir.time*60:F2}");
        }
        internal static void EndObserved(CharacterAppearance a)
        {
            var r=current;
            if(r!=null&&r.star!=null&&r.actor==a&&!closing){
                NoteStar($"native end observed coin={r.star.coin} story={r.dir.time*60:F2}");
                return;
            }
            if(r==null||closing||r.actor!=a||r.star!=null||!r.bound||!r.owns||r.viewer.IsCancel)return;
            var ad=a._playableDirector;
            if(ad==null||ad==r.dir||ad.playableAsset!=r.carrier||a.CurrentMotionDetail!=MOTION_DETAIL.S7||
               r.dir.time*60<670)return;
            if(!r.tail.notified)Log("native EndCheaker observed carrier="+(ad.time*60).ToString("F1"));
            r.tail.notified=true;
        }
        // Owned by the stage, not by the director. Only the current ticket
        // can draw, hand off a HUD or clear a fade from a previous run.
        static class TransitionController
        {
            enum Phase { Idle, Entry, Condense, Covered, Returning, Reveal }
            static Phase phase;
            static long serial,ticket;
            static bool star,detached,quick;
            static float fromAlpha,fromMist;
            static BattleUIRoot ui;
            static Battlefield field;
            static BattleProduceManager producer;
            static GameObject cover;
            static Image image,mist;
            static Sprite radial;
            static Texture2D texture;
            static CleanHud carry;
            static BattleSkillViewer sourceViewer;
            static BattleUnitView sourceView;
            static int sourceVersion,stable;
            static NativePlayback camera;
            static Vector3 position,shake;
            static Quaternion rotation;
            static float fov;
            static double ink,elapsed,last,deadline,returnAt,inkClock,inkFrame;
            internal const int PeakA=744,SpanA=12,PeakB=1870,SpanB=10;
            static int Span=>star?SpanB:SpanA;
            internal static int StartFrame(Run r)=>r.star==null?PeakA:PeakB;
            internal static bool Covered(Run r)=>ticket!=0&&ticket==r.ticket&&!detached&&
                phase==Phase.Covered&&Allowed()&&image.enabled&&image.color.a==1;

            internal static void Clear()
            {
                ticket=0;detached=quick=false;fromAlpha=fromMist=0;
                phase=Phase.Idle;stable=0;ink=elapsed=0;inkFrame=-1;
                var old=carry;carry=null;sourceViewer=null;sourceView=null;field=null;producer=null;camera=null;
                var go=cover;var img=image;var fog=mist;cover=null;image=mist=null;ui=null;
                var sp=radial;var tex=texture;radial=null;texture=null;
                if(img!=null)Attempt("ink off",()=>img.enabled=false);
                if(fog!=null)Attempt("mist off",()=>fog.enabled=false);
                if(go!=null)Attempt("fade off",()=>go.SetActive(false));
                if(go!=null)Attempt("fade destroy",()=>Obj.Destroy(go));
                if(sp!=null)Attempt("mist sprite",()=>Obj.Destroy(sp));
                if(tex!=null)Attempt("mist map",()=>Obj.Destroy(tex));
                if(old!=null)Attempt("fade HUD",old.Release);
            }
            static bool Allowed()=>field!=null&&field.Valid()&&producer!=null&&producer.isActiveAndEnabled&&CleanHud.CanCover(ui)
                &&cover!=null&&image!=null&&mist!=null&&cover.activeInHierarchy;
            static RectTransform Stretch(GameObject go,Transform parent)
            {
                go.layer=parent.gameObject.layer;
                var rect=go.AddComponent(Il2CppType.Of<RectTransform>()).Cast<RectTransform>();
                rect.SetParent(parent,false);
                rect.anchorMin=new Vector2(0,0);rect.anchorMax=new Vector2(1,1);
                rect.offsetMin=rect.offsetMax=new Vector2(0,0);
                return rect;
            }
            static void BuildMist(RectTransform parent)
            {
                const int n=48;
                var pixels=new Color32[n*n];
                for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                    double dx=2.0*x/(n-1)-1,dy=2.0*y/(n-1)-1;
                    pixels[y*n+x]=new Color32(255,255,255,(byte)(255*Ease(1-(dx*dx+dy*dy)/1.32)));
                }
                texture=new Texture2D(n,n,TextureFormat.RGBA32,false);
                texture.wrapMode=TextureWrapMode.Clamp;
                texture.SetPixels32(pixels);
                texture.Apply(false,true);
                radial=Sprite.Create(texture,new Rect(0,0,n,n),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
                if(radial==null)throw new InvalidOperationException("missing mist sprite");
                var layer=new GameObject("SinclairMist");
                try{Stretch(layer,parent);}
                catch{Obj.Destroy(layer);throw;}
                mist=layer.AddComponent(Il2CppType.Of<Image>()).Cast<Image>();
                mist.raycastTarget=false;mist.sprite=radial;
            }
            internal static void Begin(Run r,bool exitOnly=false)
            {
                Clear();
                try{
                    var owner=r.field.ui;
                    if(!r.field.Valid()||!CleanHud.CanCover(owner)||StagePaused())return;
                    var tr=owner.transform.Find("[Canvas]BattleRetterBoxUI");
                    if(tr==null)return;
                    ticket=++serial;r.ticket=ticket;ui=owner;star=r.star!=null;
                    field=r.field;producer=r.mgr;camera=r.play;
                    sourceViewer=r.viewer;sourceView=r.actor.GetView();sourceVersion=sourceView.SkillPresentationVersion;
                    cover=new GameObject("SinclairTransitionCanvas");
                    var rect=Stretch(cover,tr);rect.SetSiblingIndex(0);
                    var canvas=cover.AddComponent(Il2CppType.Of<Canvas>()).Cast<Canvas>();
                    canvas.overrideSorting=true;canvas.sortingLayerID=0;canvas.sortingOrder=-1;
                    image=cover.AddComponent(Il2CppType.Of<Image>()).Cast<Image>();
                    image.raycastTarget=false;
                    BuildMist(rect);
                    last=Time.unscaledTimeAsDouble;deadline=r.deadline;
                    phase=star&&!exitOnly?Phase.Entry:Phase.Idle;
                    Entry(phase==Phase.Entry?0:1);
                }catch(Exception e){Clear();Warn("transition disabled "+e.Message);}
            }
            static void Entry(double progress)
            {
                float k=1-Ease(progress);
                if(k==0){phase=Phase.Idle;Paint(0);return;}
                image.color=new Color(.025f,.095f,.11f,.34f*k);
                image.enabled=true;
                mist.color=new Color(.09f,.24f,.25f,.035f*k);
                mist.enabled=true;
            }
            // The opaque base covers the corners independently of the radial mist.
            // Only alpha changes on exit, including the handoff to the stage.
            static void Paint(float opacity,float? mistOpacity=null)
            {
                image.color=new Color(245/255f,242/255f,235/255f,opacity);
                image.enabled=opacity>0;
                float fog=mistOpacity??((.035f+1.38f*(1-opacity))*opacity);
                mist.color=new Color(1f,253/255f,247/255f,fog);
                mist.enabled=fog>0;
                if(phase==Phase.Reveal)carry?.Fade(opacity);
            }
            static void Condense(double progress)
            {
                ink=Math.Clamp(progress,ink,Span);
                Paint(Ease(ink/Span));
                phase=ink<Span?Phase.Condense:detached?Phase.Returning:Phase.Covered;
            }
            internal static void Frame(Run r,double f)
            {
                if(current!=r||detached)return;
                if(ticket==0&&f>=(r.star==null?734:1752))Begin(r,true);
                if(ticket==0||ticket!=r.ticket)return;
                try{
                    if(!Allowed()){Clear();return;}
                    if(f>=StartFrame(r))CloseAt(r,f);
                    else if(phase==Phase.Entry)Entry((f-968)/33);
                }catch(Exception e){Clear();Warn("transition frame "+e.Message);}
            }
            internal static void CloseAt(Run r,double f)
            {
                if(ticket==0||ticket!=r.ticket||detached||f<StartFrame(r)||phase==Phase.Covered)return;
                // A may be frozen at the white peak while its independent
                // carrier finishes. Continue closing locally, without seeking.
                double now=Time.unscaledTimeAsDouble;
                double progress=f-StartFrame(r);
                if(!star&&inkFrame>=PeakA&&f<=inkFrame+.0001)
                    progress=ink+Math.Max(0,now-inkClock)*60*Time.timeScale;
                inkFrame=f;inkClock=now;
                Condense(progress);
            }
            internal static bool Handoff(long id,CleanHud hud,bool success)
            {
                if(id==0||ticket!=id)return false;
                if(!success||!Allowed()||producer.GetIsProducing()||StagePaused()||
                   (phase!=Phase.Condense&&phase!=Phase.Covered)){Clear();return false;}
                // Preserve the current alpha even when the native end is early.
                last=returnAt=Time.unscaledTimeAsDouble;deadline=last+3.25;
                detached=true;carry=hud;
                if(ink>=Span)phase=Phase.Returning;
                return true;
            }
            internal static void Cancel(long id){if(id!=0&&ticket==id)Clear();}
            internal static void Interrupt(CharacterAppearance a)
            {
                if(!detached||quick||a==null)return;
                NextAction(a.GetView());
            }
            static void NextAction(BattleUnitView v)
            {
                if(v==null)return;
                var next=v.SkillPresentationViewer;
                if(next==null||next.IsEnd||next.IsCancel||
                   (next==sourceViewer&&v.SkillPresentationVersion==sourceVersion))return;
                // Capture both displayed layers, even mid-condense or mid-reveal.
                // A second motion during the same release must not reset its clock.
                if(image==null||mist==null){Clear();return;}
                fromAlpha=image.color.a;fromMist=mist.color.a;
                quick=true;phase=Phase.Reveal;elapsed=0;last=Time.unscaledTimeAsDouble;
            }
            static bool Near(Vector3 a,Vector3 b)
            {
                double dx=a.x-b.x,dy=a.y-b.y,dz=a.z-b.z;
                return dx*dx+dy*dy+dz*dz<.0025;
            }
            static bool Settled(double now)
            {
                var c=camera.CameraNow;
                if(!camera.Returned||c==null||!c.isActiveAndEnabled){stable=0;return false;}
                var p=c.transform.position;var q=c.transform.rotation;
                var vibration=camera.ShakeOffset;
                bool quiet=stable>0&&Near(position,p)&&Near(vibration,shake)&&Quaternion.Angle(q,rotation)<.45f&&
                    Math.Abs(c.fieldOfView-fov)<.25f;
                stable=quiet?stable+1:1;
                position=p;rotation=q;fov=c.fieldOfView;shake=vibration;
                return stable>=2&&now-returnAt>=.10-1e-9;
            }
            internal static void Pump()
            {
                if(ticket==0)return;
                try{
                    double now=Time.unscaledTimeAsDouble;
                    if(!Allowed()||StagePaused()||!double.IsFinite(now)||now>=deadline||now<last){Clear();return;}
                    // StagePulse may see the new source version before ChangeMotion.
                    if(detached&&!quick)NextAction(sourceView);
                    if(!quick&&(sourceView==null||sourceViewer==null||sourceViewer.IsCancel||
                       sourceView.SkillPresentationVersion!=sourceVersion||detached&&producer.GetIsProducing())){Clear();return;}
                    if(!detached){
                        if(current==null||current.ticket!=ticket||current.viewer==null||current.viewer.IsCancel)Clear();
                        return;
                    }
                    if(now<=last)return;
                    double step=(now-last)*60;last=now;
                    if(phase==Phase.Condense){
                        Condense(ink+step*Time.timeScale);
                        return;
                    }
                    if(phase==Phase.Returning){
                        bool ready=Settled(now);
                        double limit=star?.20:.22;
                        if(!ready&&now-returnAt<limit-1e-9)return;
                        string line=$"camera return stable={ready} samples={stable} waitMs={(now-returnAt)*1000:F0}";
                        if(star)NoteStar(line);else Log(line);
                        phase=Phase.Reveal;elapsed=0;fromAlpha=1;
                        // Charge a late frame only for time beyond the deadline.
                        step=Math.Max(0,now-returnAt-limit)*60;
                    }
                    elapsed+=step;
                    float remaining=1-Ease(elapsed/(quick?6:12));
                    Paint(fromAlpha*remaining,quick?fromMist*remaining:null);
                    if(remaining<=0)Clear();
                }catch(Exception e){Clear();Warn("transition release "+e.Message);}
            }
        }
        // StagePulse survives the producer being disabled, destroyed or no
        // longer receiving LateUpdate during a scene transition. Never step the
        // story twice. Only validate and unwind an abandoned run here.
        internal static void Pump()
        {
            var r=current;
            try{
                if(r!=null&&!closing&&r.owns){
                    double now=Time.unscaledTimeAsDouble;
                    if(!r.seen||now!=r.clock){
                        string reason=r.ExitReason(now);
                        if(reason!=null)Finish(reason);
                        // LateUpdate order is unspecified. Give the manager
                        // its own callback this frame even after a load spike.
                        else if(r.missed&&now-r.clock>=.75)Finish("producer heartbeat lost");
                        else r.missed=true;
                    }
                }
                Shows.CheckPlanScene();
                NativePlayback.Observe();
            }catch(Exception e){if(r!=null&&current==r)Finish("stage pulse: "+e.Message);}
            finally{TransitionController.Pump();}
        }
        internal static void Interrupt(CharacterAppearance a)=>TransitionController.Interrupt(a);
        // Inspect the authored timeline bindings without changing their parents,
        // renderer flags, particle clocks or materials. Counts are diagnostic only.
        sealed class NativeTrace
        {
            sealed class Probe
            {
                internal int frame,id;
                internal string key;
                internal Transform saved;
                internal Probe(int frame,int id,string key){this.frame=frame;this.id=id;this.key=key;}
                internal Transform Resolve(PlayableDirector d)
                {
                    for(int j=0;j<2;j++){
                        var name=default(PropertyName);
                        if(j==0)name.id=id;
                        else name=new PropertyName(id.ToString(System.Globalization.CultureInfo.InvariantCulture));
                        bool valid;
                        var obj=d.GetReferenceValue(name,out valid);
                        if(!valid||obj==null)continue;
                        var part=obj.TryCast<Component>();
                        var tr=part==null?obj.TryCast<GameObject>()?.transform:part.transform;
                        if(tr!=null)return tr;
                    }
                    return saved;
                }
                internal string Count(PlayableDirector d)
                {
                    var node=Resolve(d);
                    if(node==null)return key+" missing";
                    var list=node.GetComponentsInChildren(Il2CppType.Of<ParticleSystem>(),true);
                    int total=0;
                    for(int i=0;i<list.Length;i++){
                        var ps=list[i]?.TryCast<ParticleSystem>();
                        if(ps!=null)total+=ps.particleCount;
                    }
                    return key+" active="+node.gameObject.activeInHierarchy+" particles="+total;
                }
            }
            Probe[] list;
            int next;
            const string Cam="Produce_Camera_Pivot/RotatePivotX/RotatePivotMinus/Produce_Camera/camPivot/";
            internal void Prepare(Transform root,bool star)
            {
                list=star?new[]{
                    new Probe(1095,-1529344017,"Word_Main1"),new Probe(1095,1657443580,"Word_Main1 (3)"),
                    new Probe(1133,-2130611201,"Word_Main1"),new Probe(1133,-1008188396,"Word_Main1 (4)"),
                    new Probe(1184,-587115702,"Word_Main1"),new Probe(1184,1679355460,"Word_Main1 (5)"),
                    new Probe(1591,1766338891,"Word_Last_1"),new Probe(1607,-120054921,"Word_Last_1 (1)"),
                    new Probe(1625,146622668,"Word_Last_1 (2)"),new Probe(1644,1475135791,"Word_Last_1 (3)"),
                    new Probe(1683,-434311965,"Word_Last_1 (4)"),
                    new Probe(1752,-553968293,"Fx_Hit_Screen_1"),new Probe(1752,1194099132,"Fx_Hit_Screen_2")
                }:new[]{
                    new Probe(491,-1805768774,"Fx_MSing_ScreenSlash"),
                    new Probe(497,-1373561610,"Fx_Hit_Screen"),
                    new Probe(520,371096150,"Fx_Tornado"),
                    new Probe(531,-1373561610,"Fx_Hit_Screen")
                };
                foreach(var item in list)try{
                    item.saved=root.Find((star||item.key=="Fx_Tornado"?"Produce_Animation/Effect/":Cam)+item.key);
                }catch(Exception){}
            }
            internal void Sample(PlayableDirector d,double frame)
            {
                while(list!=null&&next<list.Length&&frame>=list[next].frame){
                    var item=list[next++];
                    try{Log("native probe f="+(int)frame+" "+item.Count(d));}
                    catch(Exception ex){Warn("probe skipped "+item.key+" "+ex.Message);}
                }
            }
        }

        // Start a native segment explicitly without story auto-end. The two
        // in-battle skill slots still have separate lifetimes and coin gates.
        sealed class NativePlayback
        {
            internal readonly NativeTrace trace=new NativeTrace();
            BattleCamManager rig;
            Camera battle;
            internal Camera CameraNow=>rig==null?null:rig.MainCam;
            bool requested;
            internal bool Returned=>requested&&rig!=null&&rig.MainCam==battle&&!rig._isProduce&&
                !rig._isProduceCameraHeld&&!rig.IsPresentationBusy&&!rig._isStageEndPreview&&
                !rig._isProduceCameraHeldUntilRoundStart&&!rig._isZoomActorAloneV2DuelReturnActive;
            internal Vector3 ShakeOffset=>rig.CamPivot_Shake==null?default:rig.CamPivot_Shake.localPosition;
            int segment;
            bool accepted;
            static string Lens(Camera c)=>c==null?"none":c.transform.name+" enabled="+c.isActiveAndEnabled;
            internal void Play(Run r,int index)
            {
                Clear();segment=index;
                trace.Prepare(r.src.transform,index==1);
                try{
                    var candidate=r.src._camManager;
                    if(candidate!=null)rig=candidate;
                    if(rig==null)rig=Obj.FindObjectOfType(Il2CppType.Of<BattleCamManager>())?.TryCast<BattleCamManager>();
                    if(rig!=null){CaptureCamera(rig);Log("battle entry "+Pose(battle));}
                }catch(Exception ex){Warn("view query "+ex.Message);}
                Attempt("pivot snapshot",()=>CapturePivot(r));
                if(index==0)Attempt("slash snapshot",()=>r.guard.Capture(r.src.transform));
                if(current!=r||r.dir==r.actor._playableDirector||!r.selection.SameSession()||
                   r.mgr.GetIsProducing()||r.mgr.GetProduceScript()!=r.src||!r.mgr.IsCurrentProduce(Scene))
                    throw new InvalidOperationException("invalid story owner");
                r.storyAsset=r.dir.playableAsset;
                r.owns=true;
                try{
                    r.mgr.SetProduce();
                    if(current!=r||!r.selection.SameSession()||r.mgr.GetProduceScript()!=r.src||!r.mgr.IsCurrentProduce(Scene))
                        throw new InvalidOperationException("producer interrupted");
                    r.src.PlayProduceOverride(index,false,null);
                }finally{Attempt("active camera",CaptureApplied);}
                if(current!=r)throw new InvalidOperationException("playback interrupted");
                if(r.mgr.GetProduceScript()!=r.src||!r.mgr.IsCurrentProduce(Scene)){
                    r.owns=false;
                    throw new InvalidOperationException("produce owner changed");
                }
                if(r.src.GetDirector()!=r.dir||!r.mgr.GetIsProducing())
                    throw new InvalidOperationException("manager did not start requested director");
                double f=r.dir.time*60;
                if(!(index==0 ? f>=-.6&&f<=27 : f>=965&&f<=983))
                    throw new InvalidOperationException("wrong native start "+f);
                if(r.dir.state!=PlayState.Playing)
                    throw new InvalidOperationException("director not playing: "+r.dir.state);
                accepted=true;
                r.clock=r.last=Time.unscaledTimeAsDouble;
                r.deadline=r.clock+60;
                r.max=r.dir.time;
                try{
                    Log("PlayProduceOverride requested segment="+index+" f="+(int)Math.Round(f)+
                        " pose="+Lens(r.src.ProduceCam)+" output="+Lens(r.mgr.GetProduceCamera())+
                        " battle="+Lens(battle));
                }catch(Exception){}
            }
            static Camera follow;
            static double observeAt;
            static bool wasStar;
            internal static void Clear(){follow=null;}
            static string Pose(Camera cam)
            {
                if(cam==null)return "none";
                var e=cam.transform.eulerAngles;
                return "rotation="+e.x.ToString("F2")+","+e.y.ToString("F2")+","+e.z.ToString("F2")+
                       " fov="+cam.fieldOfView.ToString("F2")+" aspect="+cam.aspect.ToString("F3")+
                       " projectionY="+cam.projectionMatrix.m11.ToString("F3");
            }
            internal static void Observe()
            {
                if(follow==null||Time.unscaledTimeAsDouble<observeAt)return;
                var c=follow;follow=null;
                try{
                    var line="post-return +0.45s "+Pose(c);
                    if(wasStar)NoteStar(line);else Log(line);
                }catch(Exception){}
            }
            Transform pivot,home;
            int sibling;
            Vector3 pos,scale;
            Quaternion rotation;
            UniversalAdditionalCameraData data;
            int initialRenderer,liveRenderer;
            CameraOverrideOption depth,liveDepth;
            bool post,livePost,depthFlag,liveDepthFlag,snapshot,applied;
            bool cameraCaptured,wasHeld,wasProducing,ownedHold,ownedProduce;
            internal void CaptureCamera(BattleCamManager cam)
            {
                if(cam==null||cam.MainCam==null||battle==cam.MainCam&&cameraCaptured)return;
                rig=cam;battle=cam.MainCam;
                wasHeld=rig._isProduceCameraHeld;
                wasProducing=rig._isProduce;
                cameraCaptured=true;
                snapshot=false;
                data=battle.GetComponent(Il2CppType.Of<UniversalAdditionalCameraData>())?.TryCast<UniversalAdditionalCameraData>();
                if(data==null)return;
                initialRenderer=data.m_RendererIndex;depth=data.m_RequiresDepthTextureOption;
                depthFlag=data.m_RequiresDepthTexture;
                post=data.renderPostProcessing;snapshot=true;
            }
            void CaptureApplied()
            {
                if(cameraCaptured&&rig!=null&&rig.MainCam==battle){
                    ownedHold=!wasHeld&&rig._isProduceCameraHeld;
                    ownedProduce=!wasProducing&&rig._isProduce;
                }
                if(!snapshot||data==null)return;
                liveRenderer=data.m_RendererIndex;liveDepth=data.m_RequiresDepthTextureOption;
                liveDepthFlag=data.m_RequiresDepthTexture;
                livePost=data.renderPostProcessing;applied=true;
            }
            void CapturePivot(Run r)
            {
                var lens=r.src.transform.Find(LensPath);
                if(lens==null)return;
                var p=lens.Find("camPivot");
                if(p==null||p.parent!=lens)return;
                home=lens;sibling=p.GetSiblingIndex();
                pos=p.localPosition;rotation=p.localRotation;scale=p.localScale;
                pivot=p;
            }
            internal bool Own(Run r,bool stopped=false)
            {
                var m=r.mgr;
                if(!r.owns||!r.selection.SameSession()||r.src==null||m.GetProduceScript()!=r.src||!m.IsCurrentProduce(Scene))return false;
                if(accepted){
                    int index=m.GetCurrentTimelineIndex();
                    if(index!=segment&&!(stopped&&index<0))return false;
                }
                var director=r.src.GetDirector();
                if(director==null)return stopped||r.dir==null;
                return director==r.dir&&(director.playableAsset==r.storyAsset||stopped&&director.playableAsset==null);
            }
            void NativeEnd(Run r)
            {
                var m=r.mgr;
                if(!Own(r)||!m.GetIsProducing()&&r.star?.Held!=true)return;
                try{if(r.dir!=null)r.dir.Stop();}
                catch(Exception e){
                    Warn("stop "+e.Message);
                    if(r.star!=null&&Own(r))Attempt("coin hold",()=>r.star.ReleaseHold(r.dir));
                }
                if(!Own(r,true)||!m.GetIsProducing())return;
                bool failed=false;
                try{m.EndProduce(false,false);}
                catch(Exception e){failed=true;Warn("native end "+e.Message);}
                // EndProduce can also return without clearing the wait. Recheck
                // ownership after each native call, including Stop callbacks.
                if(m!=null&&r.src!=null&&m.GetProduceScript()==r.src&&
                   (m.GetIsProducing()?Own(r,true):failed)){
                    r.fade=false;
                    Attempt("end fallback",()=>m.EndProduceAledyActive(false));
                }
            }
            void RecoverView(Run r)
            {
                var m=r.mgr;
                if(!r.owns||battle==null||current!=null||!r.selection.SameSession())return;
                var owner=m==null?null:m.GetProduceScript();
                if(owner!=null&&owner==r.src&&m.GetIsProducing()&&!Own(r))return;
                // This exact pivot contains BlackWhite_Screen_Filter/White.
                // It can survive the producer on MainCam. Remove it even when
                // the camera is busy, before considering global view changes.
                Attempt("pivot",()=>{
                    if(pivot==null||pivot.parent!=battle.transform)return;
                    if(home==null){pivot.gameObject.SetActive(false);return;}
                    pivot.SetParent(home,false);pivot.SetSiblingIndex(sibling);
                    pivot.localPosition=pos;pivot.localRotation=rotation;pivot.localScale=scale;
                });
                if(rig==null||rig.MainCam!=battle||owner!=null&&owner!=r.src||
                   m!=null&&m.GetIsProducing()&&!Own(r))return;
                if(rig._isStageEndPreview||rig._isProduceCameraHeldUntilRoundStart)return;
                if(ownedHold&&rig._isProduceCameraHeld)
                    Attempt("camera hold",()=>rig.SetProduceCameraHold(false));
                if(rig._isProduceCameraHeld||rig.IsPresentationBusy&&!(ownedProduce&&rig._isProduce))return;
                if(applied&&data!=null&&data.transform==battle.transform){
                    Attempt("renderer",()=>{if(initialRenderer!=liveRenderer&&data.m_RendererIndex==liveRenderer)data.SetRenderer(initialRenderer);});
                    Attempt("depth",()=>{if(depth!=liveDepth&&data.m_RequiresDepthTextureOption==liveDepth)data.m_RequiresDepthTextureOption=depth;});
                    Attempt("depth flag",()=>{if(depthFlag!=liveDepthFlag&&data.m_RequiresDepthTexture==liveDepthFlag)data.m_RequiresDepthTexture=depthFlag;});
                    Attempt("post",()=>{if(post!=livePost&&data.renderPostProcessing==livePost)data.renderPostProcessing=post;});
                }
                Attempt("aspect",()=>{if(r.src!=null&&r.src._hasAspectRatioProjection)r.src.ResetCameraAspectRatio();});
                if(r.leavingStage||m==null||m.GetIsProducing())return;
                rig.RestoreBattleViewAfterProduce();requested=true;
                follow=battle;observeAt=Time.unscaledTimeAsDouble+.45;wasStar=segment==1;
                Log("native return segment="+segment+" "+Pose(battle));
            }
            internal void End(Run r)
            {
                try{NativeEnd(r);}
                finally{
                    try{r.ReleaseLocal();}
                    finally{Attempt("view cleanup",()=>RecoverView(r));}
                }
            }
        }
        // A scene can change while all of the persistent Unity singletons are
        // still alive. Conversely, a restart can replace only the unit parent.
        sealed class Battlefield
        {
            readonly UnityEngine.SceneManagement.Scene scene=SceneManager.GetActiveScene();
            internal readonly BattleUIRoot ui=BattleUIRoot.Instance;
            internal readonly Transform units=BattleObjectManager.Instance?.transform_unitParent;
            internal bool Valid()
            {
                if(scene!=SceneManager.GetActiveScene()||!scene.isLoaded||units==null)return false;
                var bm=BattleObjectManager.Instance;
                if(bm==null||bm.transform_unitParent!=units||BattleUIRoot.Instance!=ui)return false;
                if(ReferenceEquals(ui,null))return true;
                return ui!=null&&ui.isActiveAndEnabled&&!ui.IsRunningWaveStart&&
                    !ui.IsRunningEndWaveTypoUI&&!ui.IsRunningStageStartTypoUI;
            }
        }
        sealed class Run
        {
            internal Selection selection;
            internal NativePlayback play;
            internal readonly NativeSlashGuard guard=new NativeSlashGuard();
            internal readonly Cruise tail=new Cruise();
            internal long ticket;
            internal SpriteRenderer white;
            internal TimelineAsset carrier;
            internal bool fade,seen,paused,missed;
            internal double clock,firstWait,deadline;
            double pausedAt;
            internal PlayableAsset storyAsset;
            int version;
            internal int firstSamples;
            internal bool leavingStage;
            internal Star star;
            internal CharacterAppearance actor;
            internal BattleSkillViewer viewer;
            internal BattleProduceManager mgr;
            internal ProduceBase src;
            internal PlayableDirector dir;
            internal double max,last;
            internal bool owns,bound;
            readonly List<Renderer> hidden=new List<Renderer>();
            readonly HashSet<int> ids=new HashSet<int>();
            readonly List<LayerTarget> introLayers=new List<LayerTarget>();
            internal readonly List<GameObject> copies=new List<GameObject>();
            readonly List<SpriteRenderer> models=new List<SpriteRenderer>();
            readonly List<SpriteRenderer> live=new List<SpriteRenderer>();
            readonly List<Pose> poses=new List<Pose>();
            readonly List<Sprite> borrowed=new List<Sprite>();
            List<SpriteAtlas> sheets;
            void FillPoses(Pose pose,Sprite sp)
            {
                if(pose.damaged!=null&&(star!=null||pose.down!=null))return;
                try{
                    if(sheets==null){
                        sheets=new List<SpriteAtlas>();
                        var loaded=Resources.FindObjectsOfTypeAll(Il2CppType.Of<SpriteAtlas>());
                        for(int i=0;i<loaded.Length;i++){
                            var sheet=loaded[i]?.TryCast<SpriteAtlas>();
                            if(sheet!=null)sheets.Add(sheet);
                        }
                    }
                    pose.FromSheet(sp,borrowed,sheets);
                }catch(Exception e){Warn("target atlas unavailable: "+e.Message);}
            }
            internal readonly CleanHud hud=new CleanHud();
            readonly StoryTotal total=new StoryTotal();
            internal Battlefield field;
            internal string ExitReason(double now)
            {
                if(!field.Valid())return "battlefield changed";
                if(mgr==null||!mgr.isActiveAndEnabled||src==null||dir==null)return "producer unavailable";
                if(!play.Own(this,!mgr.GetIsProducing()))return "scene or timeline changed";
                if(actor==null||viewer==null||viewer.IsCancel)return "cancel or change";
                var view=actor.GetView();
                if(view==null||view.Appearance!=actor||DeadNow(view))return "actor lost";
                if(view.SkillPresentationVersion!=version)return "presentation changed";
                var owner=view.SkillPresentationViewer??view.GetCurrentSkillViewer()??view.GetTimelineSkillViewer();
                if(owner!=null&&owner!=viewer)return "new skill";
                if(viewer.IsEnd)return "skill ended";
                if(!mgr.GetIsProducing())return "native segment completed";
                if(!double.IsFinite(now)||now<clock||now>=deadline)return "presentation deadline";
                return null;
            }
            internal void Pause(double now,double dt)
            {
                if(!paused){
                    paused=true;pausedAt=now;
                    TransitionController.Cancel(ticket);
                    hud.Release();
                    Attempt("paused carrier",tail.Pause);
                }
                last=now;tail.Suspend(dt);
                if(star!=null)Attempt("paused story",()=>star.Suspend(dir,dt));
                // Respect an explicit user pause. An unexplained zero scale
                // must not keep the producer busy forever.
                if(CleanHud.Menu(field.ui)||StageController.Instance!=null&&StageController.Instance.GetIsPause()){pausedAt=now;deadline+=dt;}
                else if(now-pausedAt>=12)Finish("stalled time scale");
            }
            int unitMaskGeneration;
            double next;
            bool released;
            void Hide(Transform t)
            {
                if(t==null)return;
                var rr=t.GetComponentsInChildren(Il2CppType.Of<Renderer>(),true);
                for(int i=0;i<rr.Length;i++){
                    var q=rr[i]?.TryCast<Renderer>();
                    if(q==null||q.forceRenderingOff||!ids.Add(q.GetInstanceID()))continue;
                    hidden.Add(q);q.forceRenderingOff=true;
                }
            }
            void Units()
            {
                if(field.units==null)return;
                unitMaskGeneration=hud.generation;
                var all=field.units.GetComponentsInChildren(Il2CppType.Of<BattleUnitView>(),true);
                for(int j=0;j<all.Length;j++){
                    var v=all[j]?.TryCast<BattleUnitView>();
                    if(v==null||v.transform.IsChildOf(src.transform))continue;
                    hud.MaskDamage(v);
                    Hide(v.transform);
                }
            }
            internal void Stage()
            {
                field=new Battlefield();
                if(!field.Valid())throw new InvalidOperationException("battlefield unavailable");
                version=actor.GetView().SkillPresentationVersion;
                var root=src.transform;
                var parent=root.Find(star==null?Disciple:Star.Father);
                var body=parent==null?null:parent.Find(star==null?Body:Star.Victim);
                var mark=body==null?null:body.Find("[Transform]PivotForAnim/[SpRenderer]");
                var baseRenderer=mark==null?null:mark.GetComponent(Il2CppType.Of<SpriteRenderer>())?.TryCast<SpriteRenderer>();
                if(baseRenderer==null||root.Find("Produce_Animation/Sinclair")==null)
                    throw new InvalidOperationException("missing 943 victim pose");
                white=root.Find(Star.WhitePath)?.GetComponent(Il2CppType.Of<SpriteRenderer>())?.TryCast<SpriteRenderer>();
                if(star!=null){
                    star.anchor=body.Find("[Transform]PivotForAnim");
                    if(star.anchor==null)throw new InvalidOperationException("missing RingFather pivot");
                    star.white=white;
                    Hide(mark);Hide(star.anchor.Find("[SpinePivot]"));
                    Hide(parent.Find("[ShadowSprite]"));Hide(root.Find(Disciple));
                }
                // S7 copies sit on RingDisciple. S8 copies inherit motion and
                // the half-scale from RingFather's authored animation pivot.
                var ground=star==null?parent:star.anchor;
                Attempt("target anchor",()=>TraceAnchor(ground,baseRenderer));
                var targets=viewer.GetCurrentTargets();
                if(targets==null||targets.Count==0)targets=viewer.GetTargets();
                if(targets==null||targets.Count==0)throw new InvalidOperationException("no target views");
                var seen=new HashSet<int>();
                for(int j=0;j<targets.Count;j++){
                    var v=targets[j];
                    if(v==null||v==viewer.GetSkillActor()||!seen.Add(v.GetInstanceID()))continue;
                    var a=v.Appearance;
                    var sp=a==null?null:a.sprenderer_charactermotion;
                    if(sp==null||sp.sprite==null){
                        if(LayerTarget.Add(star,parent,introLayers,a,sp,baseRenderer,copies))continue;
                        Log("missing target "+j+" appearance="+(a!=null)+" main="+(sp!=null)+
                            " parts="+(a==null?-1:a._sprenderer_charactermotion_Parts?.Count??0));
                        if(j==0)throw new InvalidOperationException("unsupported primary target");
                        continue;
                    }
                    int k=copies.Count;
                    var go=new GameObject("FS219 Target "+k);
                    copies.Add(go);go.layer=baseRenderer.gameObject.layer;
                    go.transform.SetParent(ground,false);
                    var pic=go.AddComponent(Il2CppType.Of<SpriteRenderer>()).Cast<SpriteRenderer>();
                    var pose=new Pose();
                    pose.Read(a);
                    FillPoses(pose,sp.sprite);
                    pic.sprite=star==null?pose.damaged??sp.sprite:sp.sprite;
                    pic.sharedMaterial=sp.sharedMaterial;
                    pic.sortingLayerID=baseRenderer.sortingLayerID;pic.sortingOrder=star==null?Math.Min(-6,baseRenderer.sortingOrder-6)-32*k:Math.Min(-4,baseRenderer.sortingOrder-4)-k;
                    pic.flipX=sp.flipX;pic.flipY=sp.flipY;
                    float face=Facing(v,sp.transform,-1);
                    var size=sp.transform.lossyScale;
                    float sx=Math.Abs(size.x),sy=Math.Abs(size.y);
                    if(!(sx>.001f&&sy>.001f))throw new InvalidOperationException("invalid target scale");
                    var frame=new Framing();
                    float signedX=face*(pic.flipX?-sx:sx);
                    frame.Include(sp.sprite,signedX,sy);frame.Include(pose.damaged,signedX,sy);
                    float fit=frame.Factor;
                    sx*=fit;sy*=fit;
                    pose.sign=Away(parent,root.Find("Produce_Animation/Sinclair"));
                    float x=frame.Offset(k,pose.sign);
                    if(star==null){
                        go.transform.localScale=new Vector3(face*sx,sy,1);
                        pose.owner=v;pose.slot=k;pose.big=frame.Big;
                    }else{
                        // RingFather already mirrors X and applies 0.5 at its pivot.
                        go.transform.localScale=new Vector3(-face*2*sx,2*sy,2);
                        star.opening.Add(sp.sprite);
                    }
                    float y=GroundedPivot(v,sp.transform,go.transform);
                    pose.ground=star==null?new Vector3(x,y,k*.22f):new Vector3(-2*x,y,k*.44f);
                    go.transform.localPosition=pose.ground;
                    Log("target fit h="+pic.sprite.bounds.size.y.ToString("F2")+" scale="+sy.ToString("F3")+
                        " factor="+fit.ToString("F3")+" facing="+face+" dir="+v.UnitDirection+
                        " pivotY="+y.ToString("F3"));
                    models.Add(pic);live.Add(sp);poses.Add(pose);
                    Log("target "+k+" | hurt="+(pose.damaged!=null)+" dead="+(pose.down!=null));
                }
                if(copies.Count==0)throw new InvalidOperationException("empty cast");
                if(star==null){
                    Hide(body);Hide(root.Find(Star.Father));
                }
                if(star==null)total.Tick(0);
            }
            internal bool advanced;
            internal void Reveal(double t,double now)
            {
                advanced=true;
                hud.Tick(now);Units();Hide(actor.transform);next=now+.32;
                Log("director advancing "+(max*60).ToString("F2")+" -> "+(t*60).ToString("F2"));
            }
            internal void Refresh(double t,double now)
            {
                if(star==null)total.Tick(t);
                if(now>=next||unitMaskGeneration!=hud.generation){next=now+.32;Units();}
                foreach(var q in hidden)if(q!=null&&!q.forceRenderingOff)q.forceRenderingOff=true;
                play.trace.Sample(dir,t*60);
                if(star!=null){star.Draw(t,models,poses);return;}
                try{guard.Tick(t*60,play.CameraNow);}
                catch(Exception e){guard.Release();Warn("slash guard "+e.Message);}
                foreach(var group in introLayers)group.FallAt(t);
                for(int i=0;i<models.Count;i++){
                    var pic=models[i];if(pic==null)continue;
                    poses[i].Apply(pic,live[i],t);
                }
            }
            internal void Dispose()
            {
                if(released)return;released=true;
                if(!fade)TransitionController.Cancel(ticket);
                if(star!=null)Attempt("story speed before stop",()=>star.Release(dir));
                Attempt("speed before stop",tail.Restore);
                Attempt("FX before stop",guard.Release);
                play.End(this);
            }
            internal void ReleaseLocal()
            {
                Attempt("speed",tail.Restore);
                Attempt("FX",guard.Release);
                if(star!=null)Attempt("S8 slots",star.Restore);
                else Attempt("TOTAL",()=>total.Release());
                bool moved=false;
                try{moved=TransitionController.Handoff(ticket,hud,fade);}
                catch(Exception e){Warn("fade handoff "+e.Message);}
                finally{
                    if(!moved){TransitionController.Cancel(ticket);Attempt("HUD",hud.Release);}
                }
                foreach(var g in copies)try{if(g!=null){g.SetActive(false);Obj.Destroy(g);}}catch(Exception){}
                foreach(var sp in borrowed)try{if(sp!=null)Obj.Destroy(sp);}catch(Exception){}
                borrowed.Clear();sheets=null;
                foreach(var q in hidden)try{if(q!=null)q.forceRenderingOff=false;}catch(Exception){}
            }
        }
    }

#if !OFFLINE_TEST
    public sealed class StagePulse : MonoBehaviour
    {
        public StagePulse(IntPtr ptr):base(ptr){}
        public void LateUpdate(){First.Pump();}
        public void OnDisable(){First.Reset();Shows.Clear();}
    }
    [HarmonyPatch(typeof(CharacterAppearance),nameof(CharacterAppearance.OnSkillCompleteCheckInTimeline),
        new Type[]{typeof(CharacterAppearanceMarker_HitCheaker),typeof(Il2CppSystem.Collections.Generic.List<CharacterAppearance>)})]
    static class ObserveComplete
    {
        [HarmonyPrefix] static void Prefix(CharacterAppearance __instance)
        {try{First.CompleteObserved(__instance);}catch(Exception e){Shows.Diagnostic(e.Message);}}
    }
    [HarmonyPatch(typeof(CharacterAppearance),nameof(CharacterAppearance.OnSkillEndCheckInTimeline),
        new Type[]{typeof(CharacterAppearanceMarker_EndCheaker)})]
    static class ObserveEnd
    {
        [HarmonyPrefix] static void Prefix(CharacterAppearance __instance)
        {try{First.EndObserved(__instance);}catch(Exception e){Shows.Diagnostic(e.Message);}}
    }
    [HarmonyPatch(typeof(StageController),nameof(StageController.StartStage),new Type[]{})]
    static class StageStarts
    {
        [HarmonyPrefix] static void Prefix(){First.Reset();Shows.Clear();}
    }
    [HarmonyPatch(typeof(StageController),nameof(StageController.EndStage),new Type[]{})]
    static class StageEnds
    {
        [HarmonyPrefix] static void Prefix(){First.Reset();Shows.Clear();}
    }
    [HarmonyPatch(typeof(CharacterAppearance),nameof(CharacterAppearance.BindTimelineTracks),
        new Type[]{typeof(TimelineAsset),typeof(bool),typeof(MOTION_DETAIL),typeof(int)})]
    static class BindFirst
    {
        [HarmonyPostfix] static void Postfix(CharacterAppearance __instance,TimelineAsset __0,MOTION_DETAIL __2)
        {try{First.Bound(__instance,__0,__2);}catch(Exception e){Shows.Diagnostic(e.Message);}}
    }
    [HarmonyPatch(typeof(CharacterAppearance),nameof(CharacterAppearance.Update),new Type[]{})]
    static class PrepareFirst
    {
        [HarmonyPostfix] static void Postfix(CharacterAppearance __instance){First.Warm(__instance);}
    }
    [HarmonyPatch(typeof(BattleProduceManager),nameof(BattleProduceManager.LateUpdate),new Type[]{})]
    static class WatchFirst
    {
        [HarmonyPostfix] static void Postfix(){First.Watch();}
    }
#endif

    internal static class Shows
    {
        internal const string ComboName = "Sinclair_Future_S4_Timeline_1";
        internal const string DashName = "Sinclair_Future_S5_Timeline_1";
        const string StoryName = "Sinclair_Future_Produce_943_Coin_";
        const int Skill = 1101805;

        sealed class Cast
        {
            public int Version;
            public bool Started,Intro;
            internal bool Field;
            internal TimelineAsset BoundField;
#if !OFFLINE_TEST
            internal TrackAsset Animation;
            internal PlayableDirector Director;
#endif
            internal bool? OfferIntro;
            internal UnityEngine.SceneManagement.Scene Scene;
            public CharacterAppearanceMangController.SkillInfo Ring;
            public int OldRing, AssignedRing;
            public CharacterMotion Slot;
            public TimelineAsset Original;
            public TimelineAsset Pick;
            internal BattleSkillViewer Viewer;
            internal CharacterAppearance Actor;
        }

        internal static class LimtoFirst
        {
            internal const string Name="Sinclair_Future_S7_943A_Field";
            internal static bool Spent {get;private set;}
            internal static void Reset()=>Spent=false;
            internal static void Confirm()=>Spent=true;
#if !OFFLINE_TEST
            const string Address="assets/futuresinclair/sinclair_future_s7_943a_field.playable";
            internal static TimelineAsset Resolve()
            {
                // The appearance preload includes the field graph. If Unity lazily
                // skipped it, resolve its address from the already loaded carrier.
                var type=Il2CppType.Of<TimelineAsset>();
                var loaded=Resources.FindObjectsOfTypeAll(type);
                for(int i=0;i<loaded.Length;i++)
                    if(loaded[i]!=null&&loaded[i].name==Name)return loaded[i].TryCast<TimelineAsset>();
                var bundles=Resources.FindObjectsOfTypeAll(Il2CppType.Of<AssetBundle>());
                for(int i=0;i<bundles.Length;i++){
                    var b=bundles[i]?.TryCast<AssetBundle>();
                    if(b==null||!b.Contains(Address))continue;
                    var asset=b.LoadAsset(Address,type)?.TryCast<TimelineAsset>();
                    if(Named(asset,Name))return asset;
                }
                return null;
            }
#else
            internal static TimelineAsset Resolve()=>new TimelineAsset(Name);
#endif
        }
        static bool OfferField(Cast c)
        {
            if(!Battle225.Limto||LimtoFirst.Spent||!c.Scene.isLoaded||c.Scene!=SceneManager.GetActiveScene()||
               c.Viewer.GetSkillActor()!=c.Actor.GetView()||!Battle225.Original(c.Actor,c.Actor.GetView()))return false;
            var asset=LimtoFirst.Resolve();
            if(asset==null)return false;
#if !OFFLINE_TEST
            var dir=c.Actor._playableDirector;
            var anim=c.Actor._anim;
            if(!dir||!anim||asset.outputTrackCount<1)return false;
            var track=asset.GetOutputTrack(0);
            if(!track||track.name!="Animation Track 943A Field")return false;
            c.Director=dir;c.Animation=track;
            dir.SetGenericBinding(track,anim);
#endif
            c.Pick=asset;c.Field=true;
            c.Slot.timelineAssets[0]=asset;
            return true;
        }
        static bool OwnsField(Cast c)
        {
            if(!c.Started||!c.Field||Expired(c)||!Battle225.Limto||!c.Scene.isLoaded||
               c.Scene!=SceneManager.GetActiveScene()||c.Slot?.timelineAssets==null||
               c.Slot.timelineAssets.Count!=1||c.Slot.timelineAssets[0]!=c.Pick)return false;
            var v=c.Actor.GetView();
            return Battle225.Original(c.Actor,v)&&v.SkillPresentationVersion==c.Version&&
                c.Viewer.GetSkillID()==Skill&&c.Viewer.GetSkillActor()==v&&
                (v.SkillPresentationViewer??v.GetCurrentSkillViewer()??v.GetTimelineSkillViewer())==c.Viewer;
        }
        internal static void FieldBound(CharacterAppearance actor,TimelineAsset asset,MOTION_DETAIL motion)
        {
            if(actor==null||active.Count==0||!active.TryGetValue(actor.GetInstanceID(),out var c)||!c.Field)return;
            c.BoundField=motion==MOTION_DETAIL.S7&&Named(asset,LimtoFirst.Name)&&
                (asset==c.Pick||asset.name==LimtoFirst.Name+"(Clone)")&&OwnsField(c)?asset:null;
            ConfirmField(c);
        }
        static void ConfirmField(Cast c)
        {
            if(LimtoFirst.Spent||c.BoundField==null||!OwnsField(c))return;
            var a=c.Actor;
            if(!a.IsRunningTimeline||a.CurrentMotionDetail!=MOTION_DETAIL.S7||
               a._playableDirector==null||a._playableDirector.playableAsset!=c.BoundField)return;
            LimtoFirst.Confirm();
            Info("1101805 | Schemacraft field S7 confirmed, subsequent casts S4/S5");
        }

        static readonly Dictionary<int, Cast> active = new Dictionary<int, Cast>();
        static readonly Dictionary<int, bool> nextCombo = new Dictionary<int, bool>();
        static UnityEngine.SceneManagement.Scene planScene;

        // UI queries and both presentation callbacks run on Unity's main
        // thread. OnSkillStart can reserve a pick before ChangeMotion commits it.
        static bool ReserveCombo(int actor)
        {
            if (nextCombo.TryGetValue(actor, out bool useCombo)) return useCombo;
            if (nextCombo.Count == 0 && active.Count == 0) planScene = SceneManager.GetActiveScene();
            useCombo = RandomNumberGenerator.GetInt32(2) == 0;
            nextCombo[actor] = useCombo;
            return useCombo;
        }

        // Some S7 viewers end without OnSkillViewEnd or a version change.
        // Keep the pending ring reservation until ChangeMotion commits it.
        static bool Expired(Cast c) => c.Started &&
            (c.Actor == null || c.Viewer == null || c.Viewer.IsEnd || c.Viewer.IsCancel);

        static void Retire(int actor, Cast c)
        {
            active.Remove(actor);
            try { Restore(c); }
            catch (Exception e) { Diagnostic("Appearance already released: " + e.GetType().Name); }
        }

        internal static string PlannedBranch(int actor)
        {
            if (active.TryGetValue(actor, out var c) && c != null && c.Started)
            {
                if (!Expired(c)&&(!c.Field||OwnsField(c))) return c.Intro ? First.Name : c.Pick?.name;
                Retire(actor, c);
            }
            if (Battle225.Limto && !LimtoFirst.Spent) return LimtoFirst.Name;
            if (Battle225.Normal && !First.IsSpent && First.CanPreview) return First.Name;
            return ReserveCombo(actor) ? ComboName : DashName;
        }

        internal static void ClearPlans() => nextCombo.Clear();

        // Command previews can exist with no 943 Run to observe a scene exit.
        internal static void CheckPlanScene()
        {
            if (active.Count == 0 && nextCombo.Count == 0 && !LimtoFirst.Spent) return;
            if (planScene != SceneManager.GetActiveScene() || !planScene.isLoaded) { Clear(); return; }
            // No allocations on a normal frame. Restore outside the enumeration.
            List<int> ended = null;
            foreach (var entry in active)
            {
                var c=entry.Value;
                if (Expired(c) || c.Field&&!OwnsField(c)) (ended ??= new List<int>()).Add(entry.Key);
                else if(c.Field)ConfirmField(c);
            }
            if (ended == null) return;
            foreach (int actor in ended)
                if (active.TryGetValue(actor, out var c)) Retire(actor, c);
        }

        internal static Action<string> Info = _ => { };
        internal static Action<string> Warn = _ => { };
        static bool warned;
        internal static void Diagnostic(string s)
        {
            if (warned) return;
            warned = true;
            Warn(s);
        }

        static bool Named(TimelineAsset t, string expected)
        {
            if (t == null) return false;
            var name = t.name;
            return name == expected || name == expected + "(Clone)";
        }

        static void Restore(Cast cast)
        {
            try
            {
#if !OFFLINE_TEST
                if(cast.Director&&cast.Animation&&cast.Actor&&
                   cast.Director.GetGenericBinding(cast.Animation)==cast.Actor._anim)
                    cast.Director.ClearGenericBinding(cast.Animation);
#endif
                if (cast.Ring != null && cast.Ring.activeMangCount == cast.AssignedRing &&
                    cast.OldRing != cast.AssignedRing)
                    cast.Ring.activeMangCount = cast.OldRing;
            }
            finally
            {
                var clips = cast.Slot == null ? null : cast.Slot.timelineAssets;
                if (clips != null && clips.Count == 1 && clips[0] == cast.Pick
                    && cast.Pick != cast.Original && cast.Original != null)
                    clips[0] = cast.Original;
            }
        }

        internal static void ReturnIntro(CharacterAppearance appearance)
        {
            if(appearance==null)return;
            var id=appearance.GetInstanceID();
            if(!active.TryGetValue(id,out var cast)||!cast.Intro)return;
            active.Remove(id);
            Restore(cast);
            var clips=cast.Slot==null?null:cast.Slot.timelineAssets;
            if(clips!=null&&clips.Count==1&&clips[0]==cast.Original)
                Info("1101805 | first carrier released at scene exit");
            else Warn("1101805 | slot changed externally, retained");
        }
        internal static void End(CharacterAppearance appearance)
        {
            First.CloseFor(appearance);
            if (active.Count == 0 || appearance == null) return;
            int actor = appearance.GetInstanceID();
            if (!active.TryGetValue(actor, out Cast cast)) return;
            active.Remove(actor);
            Restore(cast);
        }

        internal static void Clear()
        {
            foreach (var c in active.Values)
            {
                try { Restore(c); }
                catch (Exception e) { Diagnostic("Appearance already released: " + e.GetType().Name); }
            }
            active.Clear();
            LimtoFirst.Reset();
            ClearPlans();
        }

        static bool FindSlots(CharacterAppearance appearance, out CharacterMotion slot, out TimelineAsset combo)
        {
            slot = null;
            combo = null;
            var all = appearance.motionList;
            if (all == null) return false;
            CharacterMotion spare = null, story = null;
            for (int i = 0; i < all.Count; i++)
            {
                var m = all[i];
                if (m == null) continue;
                switch (m._motiondetail)
                {
                    case MOTION_DETAIL.S6: if (spare != null) return false; spare = m; break;
                    case MOTION_DETAIL.S7: if (slot != null) return false; slot = m; break;
                    case MOTION_DETAIL.S8: if (story != null) return false; story = m; break;
                }
            }
            if (spare == null || slot == null || story == null) return false;
            var six = spare.timelineAssets;
            var seven = slot.timelineAssets;
            var eight = story.timelineAssets;
            if (six == null || six.Count != 3 || seven == null || seven.Count != 1
                || eight == null || eight.Count != 3) return false;
            for (int i = 0; i < 3; i++)
                if (!Named(eight[i], StoryName + (i+1))) return false;
            combo = six[2];
            return Named(combo, ComboName) && Named(seven[0], DashName);
        }

        internal static void OnMotion(CharacterAppearance appearance, MOTION_DETAIL requested)
        {
            if (requested == MOTION_DETAIL.S7) Select(appearance, null);
            else if(appearance!=null&&active.TryGetValue(appearance.GetInstanceID(),out var c)&&c.Field)End(appearance);
        }

        internal static void OnRing(CharacterAppearanceMangController controller)
        {
            if (controller != null) Select(controller.Appearance, controller);
        }

        // Once a full branch is selected it owns this cast, including late cache
        // completions. Only an already offered intro may degrade if ownership is lost.
        // R1 Recorded (9) enables MangEffect_0 and _1, while the SD
        // clip controls the active windows of their Mang_0 parent.
        static int RingCount(Cast cast) =>
            cast.Field || (!cast.Started && Battle225.Limto && !LimtoFirst.Spent) ? 2 :
            cast.Intro || (!cast.Started && cast.OfferIntro==true) || cast.Pick!=cast.Original ? 1 : 2;

        static void ApplyRing(Cast cast, CharacterAppearanceMangController controller)
        {
            if (controller == null || cast.Ring != null) return;
            var rows = controller.skillInfos;
            if (rows == null) return;
            CharacterAppearanceMangController.SkillInfo row = null;
            for (int i = 0; i < rows.Count; i++)
            {
                var entry = rows[i];
                if (entry == null || entry.skillID != "1101805") continue;
                if (row != null) return;
                row = entry;
            }
            if (row == null || (row.activeMangCount != 1 && row.activeMangCount != 2)) return;
            if(!cast.Started && !cast.OfferIntro.HasValue)
                cast.OfferIntro=First.ReadyIntro(cast.Actor,cast.Viewer,out _,out _)!=null;
            cast.OldRing = row.activeMangCount;
            cast.AssignedRing = RingCount(cast);
            cast.Ring = row;
            if (cast.OldRing != cast.AssignedRing) row.activeMangCount = cast.AssignedRing;
            Info("1101805 | ring configuration " + cast.AssignedRing);
        }

        static void Mark(Cast cast, int version, CharacterAppearance appearance)
        {
            if (cast.Started) return;
            var intro=cast.OfferIntro!=false && cast.Scene.isLoaded && cast.Scene==SceneManager.GetActiveScene()
                ? First.Open(appearance,cast.Viewer) : null;
            if(intro!=null){
                cast.Intro=true;cast.Pick=intro;
                cast.Slot.timelineAssets[0]=intro;
            }
            else if(Battle225.Limto&&!LimtoFirst.Spent&&!OfferField(cast))
                Diagnostic("Field timeline unavailable, retaining battle pair");
            cast.Version = version;
            cast.Started = true;
            if (!cast.Intro && !cast.Field) nextCombo.Remove(appearance.GetInstanceID());
            int count=RingCount(cast);
            if(cast.Ring!=null && count!=cast.AssignedRing && cast.Ring.activeMangCount==cast.AssignedRing)
                cast.Ring.activeMangCount=cast.AssignedRing=count;
            Info("1101805 | presentation " + version + " | " +
                 (cast.Field?"943-A field":intro!=null?"943-A first":cast.Pick == cast.Original ? "S5 dash" : "S4 combo"));
        }

        static void Select(CharacterAppearance appearance, CharacterAppearanceMangController controller)
        {
            if (appearance == null) return;
            var view = appearance.GetView();
            if (view == null) return;
            if (!Battle225.Original(appearance,view)) { End(appearance); return; }
            var viewer = view.SkillPresentationViewer ?? view.GetCurrentSkillViewer() ?? view.GetTimelineSkillViewer();
            int actor = appearance.GetInstanceID();
            int version = view.SkillPresentationVersion;
            bool valid = viewer != null && viewer.GetSkillID() == Skill && !viewer.IsCancel && !viewer.IsEnd;
            if (active.TryGetValue(actor, out Cast last))
            {
                // The visual ring callback can precede the version increment for ChangeMotion.
                if (last.Viewer == viewer && last.Viewer != null && !last.Viewer.IsEnd && !last.Viewer.IsCancel &&
                    (last.Version == version || !last.Started) && last.Actor == appearance)
                {
                    if (!valid) return;
                    if (controller == null) Mark(last, version, appearance);
                    else ApplyRing(last, controller);
                    return;
                }
                End(appearance);
            }
            if (!valid) return;
            if (!FindSlots(appearance, out var slot, out var combo))
            {
                Diagnostic("1101805: appearance is not the expected v2.2 layout. Leaving its motion unchanged.");
                return;
            }
            var clips = slot.timelineAssets;
            var original = clips[0];
            if(active.Count==0&&nextCombo.Count==0)planScene=SceneManager.GetActiveScene();
            // Reserve the normal random fallback on a real selection only.
            bool useCombo = ReserveCombo(actor);
            var pick = useCombo ? combo : original;
            var choice = new Cast { Version = version, Slot = slot, Original = original, Pick = pick,
                                    Viewer = viewer, Actor = appearance, OfferIntro=Battle225.Normal ? null : false, Scene=SceneManager.GetActiveScene() };
            active[actor] = choice;
            try
            {
                if (useCombo) clips[0] = pick;
                if (controller != null) ApplyRing(choice, controller);
                else Mark(choice, version, appearance);
            }
            catch { End(appearance); throw; }
        }
    }

#if !OFFLINE_TEST
    [BepInPlugin(ID, "Certain Sinclair - S7 Showcase", "2.28.1")]
    [BepInProcess("LimbusCompany.exe")]
    public sealed class CoinShowcase : BasePlugin
    {
        internal const string ID = "local.certainsinclair.showcase.11018";
        Harmony lifecycle;
        StagePulse pulse;

        public override void Load()
        {
            Shows.Info = s => Log.LogInfo(s);
            Shows.Warn = s => Log.LogWarning(s);
            lifecycle = new Harmony(ID);
            try
            {
                var interop = typeof(Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase).Assembly.GetName().Version;
                if (interop == null || interop.Major != 1 || interop.Minor != 6
                    || (int)MOTION_DETAIL.S7 != 13) throw new NotSupportedException("Unexpected runtime or appearance API");
                pulse=AddComponent<StagePulse>();
                lifecycle.PatchAll(typeof(CoinShowcase).Assembly);
                Log.LogInfo("v2.28.1 ready | stage cutscene guard | 943-B F1870-1880, 7x tail, 6-frame next action reveal | 1101805 planned 943-A then S4/S5 | 1101806 segment 1, three coins.");
            }
            catch (Exception ex)
            {
                Log.LogError("S7 Showcase unavailable: " + ex.Message);
                lifecycle.UnpatchSelf();
                if(pulse!=null)Obj.Destroy(pulse);
            }
        }

        public override bool Unload()
        {
            lifecycle?.UnpatchSelf();
            if(pulse!=null)Obj.Destroy(pulse);
            First.Reset();
            Shows.Clear();
            return true;
        }
    }

    [HarmonyPatch(typeof(CharacterAppearanceMangController), nameof(CharacterAppearanceMangController.OnSkillStart))]
    static class AppearanceRing
    {
        [HarmonyPrefix]
        static void Prefix(CharacterAppearanceMangController __instance)
        {
            try { Shows.OnRing(__instance); }
            catch (Exception e) { Shows.Diagnostic("Ring configuration unavailable: " + e.Message); }
        }
    }

    // Skin mappings may point to a sword or a story-only slot. Select a wrapped
    // motion on this invocation only. Keep the game's hit, sound and end callbacks.
    [HarmonyPatch(typeof(CharacterAppearance), nameof(CharacterAppearance.ChangeMotion),
        new Type[] { typeof(MOTION_DETAIL), typeof(bool), typeof(int), typeof(bool), typeof(Il2CppSystem.Action), typeof(bool) })]
    static class AppearanceMotion
    {
        [HarmonyPrefix]
        static void Prefix(CharacterAppearance __instance, ref MOTION_DETAIL __0,ref int __2)
        {
            try {
                First.Interrupt(__instance);
                int requested=(int)__0;
                if(Battle225.Wrapped(requested)!=requested && Battle225.Projected(__instance)){
                    Shows.End(__instance);
                    __2=Battle225.Coin(requested,__2);
                    __0=(MOTION_DETAIL)Battle225.Wrapped(requested);
                    return;
                }
                if(__0==MOTION_DETAIL.S8)First.StarStart(__instance,__2);
                else Shows.OnMotion(__instance, __0);
            }
            catch (Exception e) { Shows.Diagnostic("Unexpected visual API: " + e.Message); }
        }
    }

    [HarmonyPatch(typeof(CharacterAppearance), nameof(CharacterAppearance.OnSkillViewEnd))]
    static class AppearanceEnd
    {
        [HarmonyPrefix]
        internal static void Prefix(CharacterAppearance __instance)
        {
            try { Shows.End(__instance); }
            catch (Exception e) { Shows.Diagnostic("Could not restore the original visual: " + e.Message); }
        }
    }

    [HarmonyPatch(typeof(CharacterAppearance), nameof(CharacterAppearance.OnDestroy))]
    static class AppearanceCleanup
    {
        [HarmonyPrefix]
        static void Prefix(CharacterAppearance __instance) => AppearanceEnd.Prefix(__instance);
    }
#endif
}


