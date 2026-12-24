// Offline doubles adapted from recover60/Sim.cs. Compile as a separate
// syntax tree alongside the CURRENT CoinShowcase.cs with OFFLINE_TEST.
using System;
using System.Collections.Generic;
using SD;
using BattleUI;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.Timeline;
using UnityEngine.Rendering.Universal;
using CertainSinclair;
using Obj=UnityEngine.Object;

// Test-only RNG seam. T29 scripts draws so a legitimate run of equal
// 50/50 results cannot hide a stale cast or randomly fail the test.
namespace CertainSinclair {
    internal static class RandomNumberGenerator {
        internal static Queue<int> draws;
        internal static int GetInt32(int max){
            if(max!=2)throw new Exception("unexpected branch range");
            return draws==null?System.Security.Cryptography.RandomNumberGenerator.GetInt32(max):draws.Dequeue();
        }
    }
}

namespace UnityEngine.Rendering.Universal {
 public enum CameraOverrideOption{Off,On,UsePipelineSettings}
 public class UniversalAdditionalCameraData:Component {
    public int m_RendererIndex=4;
    public bool renderPostProcessing,m_RequiresDepthTexture;
    public CameraOverrideOption m_RequiresDepthTextureOption;
    public void SetRenderer(int i){m_RendererIndex=i;}
 }
}
public static class LayerTest {public static List<SpriteRenderer> all=new List<SpriteRenderer>();}
namespace Il2CppInterop.Runtime {public static class Il2CppType{public static Type Of<T>()=>typeof(T);}}
namespace UnityEngine.ResourceManagement.AsyncOperations{
 public enum AsyncOperationStatus{Succeeded,Failed}
 public struct AsyncOperationHandle<T> {
    public bool IsValid()=>true;
    public bool IsDone=>Addressables.Done;
    public T Result;
    public AsyncOperationStatus Status=>Addressables.Fail?AsyncOperationStatus.Failed:AsyncOperationStatus.Succeeded;
 }
}
namespace UnityEngine.AddressableAssets{
 public static class Addressables{
    public static bool Done=true,Fail;
    public static int Calls,Releases;
    public static long Bytes;
    public static void Release<T>(AsyncOperationHandle<T> v){Releases++;}
    public static AsyncOperationHandle<long> GetDownloadSizeAsync(string k){
        Calls++;return new AsyncOperationHandle<long>{Result=Bytes};
    }
 }
}
namespace UnityEngine.SceneManagement{
 public sealed class Scene{public bool isLoaded=true;}
 public static class SceneManager{
    public static Scene active=new Scene();
    public static Scene GetActiveScene()=>active;
 }
}
namespace UnityEngine.Playables{
 public class PlayableAsset:Obj {}
 public sealed class Clock {public double speed=1,time;public bool valid=true;}
 public struct PlayableHandle {
    public Clock clock;
    public bool IsValid()=>clock!=null&&clock.valid;
    public double GetSpeed()=>clock.speed;
    public double GetTime()=>clock.time;
    public void SetSpeed(double s){if(!IsValid())throw new Exception("stale handle");clock.speed=s;}
 }
 public struct Playable{
    public Clock clock;
    public PlayableHandle GetHandle()=>new PlayableHandle{clock=clock};
 }
 public struct PlayableGraph{
    public Clock clock;
    public bool IsValid()=>clock!=null&&clock.valid;
    public int GetRootPlayableCount()=>1;
    public Playable GetRootPlayable(int index)=>index==0?new Playable{clock=clock}:throw new Exception("bad index");
 }
 public enum PlayState{Playing,Paused} public class PlayableDirector{public PlayableGraph playableGraph=new PlayableGraph{clock=new Clock()};public PlayState state=PlayState.Playing;public int stops;
 public Dictionary<int,Obj> bindings=new Dictionary<int,Obj>();
 public Obj GetReferenceValue(PropertyName key,out bool valid){Obj o;valid=bindings.TryGetValue(key.id,out o);return o;}public bool held;public void Pause(){held=true;state=PlayState.Paused;}public void Resume(){held=false;state=PlayState.Playing;}public double time; public TimelineAsset playableAsset=new TimelineAsset("ProduceObject_a1c9p3_r1");
 public bool failStop;
 public Action afterStop;
 public void Stop(){stops++;if(failStop)throw new Exception("injected Stop");time=0;held=false;state=PlayState.Paused;afterStop?.Invoke();}}
}
namespace UnityEngine{
 public struct PropertyName{
 public int id;public PropertyName(string k){id=int.Parse(k);} public static explicit operator PropertyName(int x)=>new PropertyName{id=x};
}
public class Component:Object{public Transform transform=new Transform();}
public class Camera:Component{
 public UniversalAdditionalCameraData urp;
 public Object GetComponent(Type type)=>urp;
 public float nearClipPlane=.3f,farClipPlane=1000;public Camera projectionMatrix=>this;public float m11=1;
 public float fieldOfView=60,aspect=1.7777778f;
 public float shift;
 public Vector3 WorldToViewportPoint(Vector3 p)=>new Vector3(p.x/p.z+.5f,p.y/p.z+.5f+shift,p.z);
 public Vector3 ViewportToWorldPoint(Vector3 p)=>new Vector3((p.x-.5f)*p.z,(p.y-.5f-shift)*p.z,p.z);public bool isActiveAndEnabled=true;public int cullingMask=530497;}
public class Object{
  public static void Destroy(MonoBehaviour beh){} public static void Destroy(Material m){m.freed=true;}
  public T Cast<T>()where T:class=>this as T;public T TryCast<T>()where T:class=>this as T;
  public static Object FindObjectOfType(Type t)=>t==typeof(BattleCamManager)?BattleProduceManager.live.src._camManager:BattleProduceManager.live;
  public static void Destroy(GameObject go,float delay=0){go.destroyed=true;}
  public static void Destroy(Texture2D t){t.freed=true;} public static void Destroy(Sprite g){g.freed=true;} public static void Destroy(CanvasGroup g){if(!g.destroyed)CanvasGroup.count--;g.destroyed=true;}
  public int GetInstanceID()=>GetHashCode();
 }
 public static class Time{public static double unscaledTimeAsDouble=1;public static float timeScale=1;}
 public static class Mathf{public static float Clamp(float v,float a,float b)=>Math.Clamp(v,a,b);public static float Min(float x,float y)=>Math.Min(x,y);}
 public struct Vector2{public float x,y;public Vector2(float a,float b){x=a;y=b;}}
 public class RectTransform:Transform {
   public RectTransform(GameObject go):base(go){}
   public Vector2 anchorMin,anchorMax,offsetMin,offsetMax;
 }
 public struct Vector3{public float x,y,z;public Vector3(float a,float b,float c){x=a;y=b;z=c;}}
 public class Transform:Object{
 public Vector3 localEulerAngles=>new Vector3(0,0,localRotation.z);
 public Vector3 eulerAngles=>localEulerAngles;public Transform parent;public string name;
  public Quaternion rotation;public Vector3 position;
  public Vector3 InverseTransformPoint(Vector3 x)=>new Vector3((x.x-position.x)/lossyScale.x,(x.y-position.y)/lossyScale.y,(x.z-position.z)/lossyScale.z);
 public Vector3 InverseTransformVector(Vector3 x)=>x;
 public Vector3 TransformPoint(Vector3 x)=>new Vector3(position.x+x.x,position.y+.39f*x.x,position.z+.04f*x.x);
  public Quaternion localRotation;
  GameObject owner;
  public GameObject gameObject=>owner??=new GameObject("dummy");
  public Transform(GameObject g=null){owner=g;}
  public int sibling;
  public int GetSiblingIndex()=>sibling;
  public void SetSiblingIndex(int i){sibling=i;}
  public Vector3 localPosition,localScale,lossyScale=new Vector3(1,1,1);
  public List<Object> all=new List<Object>();
  public void SetParent(Transform t,bool b){parent=t;}
  public bool missing;
  public Transform candidate;
  public Dictionary<string,Transform> links=new Dictionary<string,Transform>();
  public ParticleSystem sys;
  public Vector3 TransformVector(Vector3 p)=>new Vector3(lossyScale.x*p.x,p.y,p.z);
  public Transform Find(string n)=>links.ContainsKey(n)?links[n]:missing?null:(candidate!=null&&n==candidate.name?candidate:this);
  public Renderer renderer;
  public Object GetComponent(Type t){
     if(t==typeof(ParticleSystem))return sys;
     if(t==typeof(CanvasGroup))return null;
     if(t==typeof(BattleEncounterDamageTypoController))return BattleUIRoot.control;
     if(renderer!=null&&t.IsInstanceOfType(renderer))return renderer;
     return t==typeof(SpriteRenderer)?new SpriteRenderer():null;
  }
  public Object[] GetComponentsInChildren(Type t,bool hidden)=>all.FindAll(v=>t.IsInstanceOfType(v)).ToArray();
  public bool IsChildOf(Transform t)=>parent==t||(parent!=null&&parent.IsChildOf(t));
 }
 public class GameObject:Object{public int layer=1;public bool destroyed;public bool activeSelf=true,activeInHierarchy=true;
  public string name;public GameObject(string n){name=n;transform=new Transform(this);}
  public Transform transform;
  public static SpriteRenderer target,probe;
  public static GameObject overlay;
  public static Image img,mist;
  public static Canvas canvas;
  public Object[] GetComponents(Type t)=>new Object[]{transform.renderer};
  public Object AddComponent(Type t){
    if(t==typeof(RectTransform)){
       if(name=="SinclairTransitionCanvas")overlay=this;transform=new RectTransform(this);return transform;
    }
    if(t==typeof(SpriteRenderer)){
       var sr=new SpriteRenderer(){transform=transform};
       if(name.StartsWith("FS part "))LayerTest.all.Add(sr);else if(name.StartsWith("FS219 Target"))target=sr;
       else probe=sr;
       return sr;
    }
    if(t==typeof(CanvasGroup))return new CanvasGroup();
    if(t==typeof(Canvas))return canvas=new Canvas();
    if(t==typeof(Image)){if(name=="SinclairMist")return mist=new Image();return img=new Image();}
    throw new Exception("unexpected type");
  }public void SetActive(bool a){activeSelf=activeInHierarchy=a;}}
 public class MonoBehaviour:Object{public bool enabled=true;}
 public class Material:Object{
    public int renderQueue=3000;public bool freed;public bool isSupported=true;public Material shader=>this;
    public static List<Material> clones=new List<Material>();
    public Material(){}
    public float z=4,write=1;
    public Material(Material other){renderQueue=other.renderQueue;z=other.z;write=other.write;clones.Add(this);}
    public bool HasProperty(string k)=>k=="_ZTest"||k=="_ZWrite";
    public void SetFloat(string k,float v){if(k=="_ZTest")z=v;else write=v;}
    public float GetFloat(string k)=>k=="_ZTest"?z:write;
 }
 public class ParticleSystemRenderer:Renderer{
    public ParticleSystemRenderer(){sharedMaterial=new Material();}
    public Material[] sharedMaterials=>new[]{sharedMaterial};
    public Sprite bounds=new Sprite{min=new Vector3(-.1f,-.1f,1),max=new Vector3(.1f,.1f,2)};
 }
 public class ParticleSystem:Object{public int particleCount;}
 public class Renderer:Object{public int sortingOrder,sortingLayerID;public Material sharedMaterial;public string name="piece";public bool forceRenderingOff=false,enabled=true;public Transform transform=new Transform();public GameObject gameObject=new GameObject("sprite");}
 public struct Quaternion{
 public static Quaternion identity=>new Quaternion();
 public static float Angle(Quaternion a,Quaternion b)=>Math.Abs(a.z-b.z);public static Vector3 operator*(Quaternion a,Vector3 b)=>b;public static Quaternion Inverse(Quaternion a)=>a;public static Quaternion operator*(Quaternion a,Quaternion b)=>a;public float z;public static Quaternion Euler(float x,float y,float z)=>new Quaternion{z=z};}
 public class CanvasGroup:Object{
   public static int count;public CanvasGroup(){count++;}
   public bool destroyed;public float alpha;public bool interactable,blocksRaycasts;public Transform transform=new Transform();
 }
 public class Color{
 public Color(){}
 public Color(float r,float g,float b,float a){this.a=a;this.r=r;this.g=g;this.b=b;}
 public float r,g,b,a=1;public static Color black=new Color();}
 public enum RenderMode{ScreenSpaceOverlay}
 public class Canvas:Object{public int sortingLayerID;public bool overrideSorting;public int sortingOrder;public RenderMode renderMode;}
 public class AnimationClip{public string name;public Sprite sprite;public float length=1;
    public void SampleAnimation(GameObject g,float t){GameObject.probe.sprite=sprite;}}
 public class Animator{public Animator runtimeAnimatorController=>this;public AnimationClip[] animationClips=Array.Empty<AnimationClip>();}
 public enum TextureFormat{RGBA32}
 public enum TextureWrapMode{Clamp}
 public enum SpriteMeshType{FullRect}
 public struct Rect{public Rect(int x,int y,int w,int h){}}
 public struct Color32{public byte a;public Color32(byte r,byte g,byte b,byte a){this.a=a;}}
 public class Texture2D:Obj{
    public bool freed;public Color32[] pixels;public TextureWrapMode wrapMode;
    public Texture2D(int w,int h,TextureFormat format,bool mip){}
    public void SetPixels32(Color32[] data){pixels=data;}
    public void Apply(bool mip,bool release){}
 }
 public class Sprite:Obj{
    public Texture2D texture;
    public static Sprite Create(Texture2D t,Rect r,Vector2 pivot,float p,uint border,SpriteMeshType mesh)=>new Sprite{texture=t};
    public bool freed;public string name="idle";
    public Vector3 center=new Vector3(0,.5f,0),extents=new Vector3(.5f,.5f,0),min=new Vector3(),max=new Vector3(1,1,0);
    public Sprite bounds=>this;public Vector3 size=>new Vector3(max.x-min.x,max.y-min.y,1);
    public Vector2 pivot=>new Vector2(-min.x*100,-min.y*100);
    public (float width,float height) rect=>(size.x*100,size.y*100);
    // Fixture-only sole coordinate, deliberately independent of the canvas.
    public float visibleBottom;
 }
 public class SpriteRenderer:Renderer{public Color color=new Color();public Sprite sprite=new Sprite();public bool flipX=false,flipY=false;}
}
namespace UnityEngine.U2D{
 public class SpriteAtlas:Obj{
   public string name="fixture";public Sprite valid;
   public List<Sprite> made=new List<Sprite>();
   public bool CanBindTo(Sprite sp)=>sp==valid;
   public Sprite GetSprite(string key){
     if(key!="dmg"&&key!="dead")return null;
     var clone=new Sprite{name=key};made.Add(clone);return clone;
   }
 }
}
namespace UnityEngine{
 public static class Resources{
    public static Obj[] atlases=Array.Empty<Obj>();
    public static Obj[] FindObjectsOfTypeAll(Type t)=>atlases;
 }
}
namespace UnityEngine.UI{
 public class Image:Obj{public Sprite sprite;public bool enabled=true;public bool raycastTarget;public Color color;public static int fades;
 public void CrossFadeAlpha(float v,float t,bool unscaled){if(!raycastTarget&&unscaled&&v==0)fades++;}}
}
namespace BattleUI{
 public class BattleUIRoot:Obj{
    public static BattleUIRoot Instance=new BattleUIRoot();
    public static BattleEncounterDamageTypoController control=new BattleEncounterDamageTypoController();
    public Transform transform=new Transform();
    public bool isActiveAndEnabled=true,menu=false;
    public bool IsRunningWaveStart,IsRunningEndWaveTypoUI,IsRunningStageStartTypoUI,IsRunningFadeEffect;
    public bool IsActiveOptionPanel()=>menu;
    public bool IsActiveInformationPanel()=>false;
    public bool IsActiveBuffPopup()=>false;
 }
 public class BattleEncounterDamageTypoController:Obj{
   public BattleTotalDamageTypoSlot EnemyDamagedSlot=new BattleTotalDamageTypoSlot();
 }
 public class BattleTotalDamageTypoSlot:Obj{
    public int value;
    public int GetTotalDamage()=>value;public int pulses;public void StartTakeDamageAnim(){pulses++;}
    public GameObject gameObject=new GameObject("slot");
    public BattleTotalDamageTypoSlot tmp_damage=>this;
    public string text="0";
 }
}
public class BattleObjectManager{public static BattleObjectManager Instance=new BattleObjectManager();public Transform transform_unitParent=new Transform();}
public class StageController{public static StageController Instance=new StageController(); public bool paused;public bool GetIsPause()=>paused;}
public class BattleCamManager:Obj{
 public bool _isZoomActorAloneV2DuelReturnActive;
 public Camera MainCam=new Camera();public Transform CamPivot_Shake=new Transform();
 public bool _isProduceCameraHeldUntilRoundStart,_isStageEndPreview,IsPresentationBusy,_isProduceCameraHeld,_isProduce;
 public int returns;
 public void SetProduceCameraHold(bool value){_isProduceCameraHeld=value;}
 public void RestoreBattleViewAfterProduce(){returns++;_isProduce=false;}
}
public class ProduceBase{public Action afterPlay;public bool IsWaitingForStoryMarker;
 public BattleCamManager _camManager=new BattleCamManager();
 public Camera _mainCam;public bool _hasAspectRatioProjection;
 public void ResetCameraAspectRatio(){_hasAspectRatioProjection=false;}public Camera ProduceCam;public Transform transform=new Transform();public PlayableDirector director=new PlayableDirector();
 public PlayableDirector GetDirector()=>director;public bool HasTimelineIndex(int i)=>true;public static int starts;public static bool fail=false;
 public void PlayProduceOverride(int i,bool b,object o){if(fail)throw new Exception("injected");if(i!=0&&i!=1)throw new Exception();var mm=BattleProduceManager.live;if(b||o!=null||!mm.busy)throw new Exception("override");mm.segment=i;starts++;director.time=mm.badStart?5:(i==0?0:16.13330078125);director.state=mm.refuse?PlayState.Paused:PlayState.Playing;afterPlay?.Invoke();}}
public class BattleProduceManager:Obj{public Camera cam;public Camera GetProduceCamera()=>cam;
 public static BattleProduceManager live=new BattleProduceManager();public bool isActiveAndEnabled=true,busy=false;
 public ProduceBase src=new ProduceBase();public bool GetIsProducing()=>busy;
 public bool preloading,isSetProduce,isMainCam,IsPresentationActive;
 public bool isProducing=>busy;
 public ulong PlaybackVersion=3,PresentationVersion=7;
 public string _curObjPath;
 public string CurrentProduceId=>_curObjPath;
 public ProduceBase _curProduceBase,_storyProduceBase;
 public readonly ProduceBase boss=new ProduceBase();
 public int writes,preloads;
 public Action onSelect,onPreload;
 public bool selected{get=>IsCurrentProduce("a1c9p3_r1");set{
   _curObjPath=value?"a1c9p3_r1":null;_curProduceBase=value?src:null;isSetProduce=value;}}
 public void Boss(){_curObjPath="boss";_curProduceBase=boss;isSetProduce=true;}
 public bool PreloadProduceObj(string id){preloads++;onPreload?.Invoke();return !preloading&&id=="a1c9p3_r1";}
 public void SetProduceObj(string a,bool b,bool c){writes++;selected=a=="a1c9p3_r1";isMainCam=false;onSelect?.Invoke();}
 public int segment,ends;
 public bool badStart,refuse,failClose,ignoreClose;public int fallback;
 public void PlayProduce(int n,bool autoEnd,object cb,bool main){
   if(!autoEnd||cb!=null||main||busy)throw new Exception("unexpected manager options");
   segment=n;busy=true;src.PlayProduceOverride(n,autoEnd,cb);
   if(badStart)src.director.time=5;
 }
 public int GetCurrentTimelineIndex()=>segment;public bool IsCurrentProduce(string s)=>_curObjPath==s;public ProduceBase GetProduceScript()=>_curProduceBase;
 public void SetProduce(){busy=true;}public void EndProduce(bool b,bool c){ends++;if(ignoreClose)return;busy=false;src.director.held=false;if(failClose)throw new NullReferenceException();}public void EndProduceAledyActive(bool c){fallback++;busy=false;}
}




public enum MOTION_DETAIL{ Dead=1,Damaged=4,Damaged_2=39, S3=9, S6=12, S7=13, S8=14 }
namespace UnityEngine.Timeline
{
    public class TimelineAsset:PlayableAsset { public string name; public TimelineAsset(string value) { name=value; } }
}
namespace SD
{
    public class MotionData{public Sprite sprites;}
    public class CharacterMotion
    { public List<MotionData> motionSpriteList=new List<MotionData>();
        public MOTION_DETAIL _motiondetail;
        public List<TimelineAsset> timelineAssets = new List<TimelineAsset>();
        public CharacterMotion(MOTION_DETAIL id,params string[] names){
            _motiondetail=id;
            foreach(var n in names)timelineAssets.Add(new TimelineAsset(n));
        }
    }
    public class BattleSkillViewer {
        public int Id=1101805;public bool IsCancel=false,IsEnd=false; public BattleUnitView unit;public BattleUnitView GetSkillActor()=>unit;public List<BattleUnitView> targets=new List<BattleUnitView>();public List<BattleUnitView> GetCurrentTargets()=>targets;public List<BattleUnitView> GetTargets()=>targets;
        public int GetSkillID() => Id;
    }
    public enum DIRECTION{NONE,LEFT,RIGHT}
    public class BattleUnitViewState{
   public bool IsDead,IsThisAttackDead,fake;
   public bool IsFakeDead()=>fake;
 }
 public class BattleUnitModel{
   public bool dead,fake,skin,ghost; public int origin=11018,appearance=11018;
   public bool IsDead()=>dead;
   public bool IsFakeDead()=>fake;
 }
 public class BattleUnitView:Obj {
   public BattleUnitViewState BattleCharacterState=new BattleUnitViewState();
   public BattleUnitModel unitModel=new BattleUnitModel();
   public bool CalledOnDieInView;public DIRECTION UnitDirection;public Transform ZPivot=new Transform();
        public BattleSkillViewer SkillPresentationViewer = new BattleSkillViewer();
        public CharacterAppearance Appearance;public Transform transform=new Transform(); public int SkillPresentationVersion;
        public BattleSkillViewer Fallback;
        public BattleSkillViewer GetCurrentSkillViewer()=>Fallback;
        public BattleSkillViewer GetTimelineSkillViewer()=>null;
    }
    public class CharacterAppearance {public List<SpriteRenderer> _sprenderer_charactermotion_Parts=new List<SpriteRenderer>();public Animator _anim=new Animator();
        public readonly BattleUnitView view = new BattleUnitView();
        public readonly int actor;
        public List<CharacterMotion> motionList = new List<CharacterMotion> {
            new CharacterMotion(MOTION_DETAIL.S3,"a","b","c"),
            new CharacterMotion(MOTION_DETAIL.S6,"g","h","Sinclair_Future_S4_Timeline_1"),
            new CharacterMotion(MOTION_DETAIL.S7,"Sinclair_Future_S5_Timeline_1"),
            new CharacterMotion(MOTION_DETAIL.S8,"Sinclair_Future_Produce_943_Coin_1","Sinclair_Future_Produce_943_Coin_2","Sinclair_Future_Produce_943_Coin_3")
        };
        public Transform transform=>view.transform;public bool IsRunningTimeline=false;public MOTION_DETAIL CurrentMotionDetail=MOTION_DETAIL.S7;public PlayableDirector _playableDirector=new PlayableDirector();public SpriteRenderer sprenderer_charactermotion=new SpriteRenderer(); public CharacterAppearance(int id){actor=id;view.Appearance=this;view.SkillPresentationViewer.unit=view;}
        public BattleUnitView GetView()=>view;
        public int GetInstanceID()=>actor;
        public TimelineAsset Current=>motionList[2].timelineAssets[0];
    }
}
public class CharacterAppearanceMangController{
    public CharacterAppearance Appearance;
    public class SkillInfo{ int count;
        public readonly List<int> writes=new List<int>();
        public int activeMangCount {get=>count;set{writes.Add(value);count=value;}}
        public string skillID; }
    public List<SkillInfo> skillInfos = new List<SkillInfo>{
        new SkillInfo{skillID="1101803",activeMangCount=1},
        new SkillInfo{skillID="1101805",activeMangCount=2},
        new SkillInfo{skillID="1101806",activeMangCount=2}};
}

// These cases exercise production decisions with synthetic clocks. They
// cannot certify Unity event delivery, FMOD tails or what the GPU draws.
public static class Cases
{
    const string Lens="Produce_Camera_Pivot/RotatePivotX/RotatePivotMinus/Produce_Camera";
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    static bool Near(double a,double b)=>Math.Abs(a-b)<.0001;
    sealed class Stage
    {
        public readonly CharacterAppearance a=new CharacterAppearance(7),target=new CharacterAppearance(8);
        public readonly BattleProduceManager m=new BattleProduceManager();
        public readonly TimelineAsset intro=new TimelineAsset(First.Name);
        public readonly Sprite damaged=new Sprite{name="dmg"},dead=new Sprite{name="dead",min=new Vector3(0,-.3f,0)};
        public readonly SpriteRenderer white=new SpriteRenderer{enabled=false};
        public readonly TimelineAsset dash;
        public BattleSkillViewer Viewer=>a.view.SkillPresentationViewer;
        public PlayableDirector ad=>a._playableDirector;
        public Clock clock=>ad.playableGraph.clock;
        public Camera cam=>m.src._camManager.MainCam;
        public Stage(){
            First.Reset();Shows.Clear();
            Addressables.Calls=Addressables.Releases=0;Addressables.Bytes=0;
            Addressables.Done=true;Addressables.Fail=false;
            BattleProduceManager.live=m;
            SceneManager.active=new Scene();
            BattleUIRoot.Instance=new BattleUIRoot();
            BattleUIRoot.control=new BattleEncounterDamageTypoController();
            BattleObjectManager.Instance=new BattleObjectManager();
            BattleObjectManager.Instance.transform_unitParent.all.Add(target.view);
            target.sprenderer_charactermotion.transform.parent=target.view.transform;
            Time.timeScale=1;Time.unscaledTimeAsDouble=1;StageController.Instance.paused=false;
            m.src.transform.links[Lens+"/camPivot/BlackWhite_Screen_Filter/White"]=new Transform{renderer=white};
            Viewer.targets.Add(target.view);
            a.motionList.Add(new CharacterMotion((MOTION_DETAIL)34));
            a.motionList[4].timelineAssets.Add(intro);
            a.motionList.Add(new CharacterMotion((MOTION_DETAIL)33,"Sinclair_11018_943_B_1","Sinclair_11018_943_B_2","Sinclair_11018_943_B_3"));
            target._anim.animationClips=new[]{
                new AnimationClip{name="Damaged",sprite=damaged},
                new AnimationClip{name="Dead",sprite=dead}};
            dash=a.Current;
        }
        public void Start(){
            Shows.OnMotion(a,MOTION_DETAIL.S7);
            Check(a.Current==intro&&m.busy,"S7 did not start");
            a.IsRunningTimeline=true;ad.playableAsset=intro;
            First.Bound(a,intro,MOTION_DETAIL.S7);
        }
        public void Step(double story,double actor,double dt=.016){
            m.src.director.time=m.src.director.playableGraph.clock.time=story/60;ad.time=clock.time=actor/60;
            Time.unscaledTimeAsDouble+=dt;First.Watch();First.Pump();
        }
        public void Fast(){
            Start();Step(1,1);Step(522,522);Step(664,664);Step(669,669);Step(670,670);
            Check(Near(clock.speed,4.5),"no local cruise");
        }
        public void Star(){
            Viewer.Id=1101806;a.CurrentMotionDetail=MOTION_DETAIL.S8;a.IsRunningTimeline=true;
            First.StarStart(a,0);
        }
        public void Coin(int n){
            ad.playableAsset=a.motionList[3].timelineAssets[n-1];
            First.Bound(a,ad.playableAsset,MOTION_DETAIL.S8);
        }
        public void Stop(){
            Shows.End(a);First.Reset();Shows.Clear();
            Check(CanvasGroup.count==0,"HUD leak");
        }
    }
    static void T31(){
        Battle225.Limto=true;
        try{
            for(int retry=0;retry<3;retry++){
                var s=new Stage();
                First.Warm(s.a);
                var plan=Shows.PlannedBranch(s.a.actor);
                Check(plan==Shows.LimtoFirst.Name,"first field branch");
                Shows.OnMotion(s.a,MOTION_DETAIL.S7);
                Check(s.a.Current.name==plan&&!s.m.busy&&!First.IsSpent,"Limto S7");
                Shows.End(s.a);
                s.Viewer.Id=1101806;
                for(int i=0;i<3;i++){
                    First.StarStart(s.a,i);
                    Check(s.a.motionList[3].timelineAssets[i].name=="Sinclair_Future_Produce_943_Coin_"+(i+1),
                          "legacy S8 asset");
                }
                Check(Addressables.Calls==0&&!s.m.busy&&s.a.Current==s.dash,"no scene preload or borrowed slot");
                First.Reset();Shows.Clear();
            }
        }finally{Battle225.Limto=false;}
        var restored=new Stage();restored.Start();restored.Stop();
    }
    static void T32(){
        foreach(bool mode in new[]{false,true}){
            Battle225.Limto=mode;
            foreach(int kind in new[]{0,1,2}){
                var s=new Stage();var m=s.a.view.unitModel;
                m.skin=kind!=2;m.ghost=kind==2;
                if(kind==0)m.origin=11001;
                if(kind==1)m.appearance=11001;
                First.Warm(s.a);
                Shows.OnMotion(s.a,MOTION_DETAIL.S7);
                s.Viewer.Id=1101806;
                First.StarStart(s.a,0);
                Check(!s.m.busy&&Addressables.Calls==0&&s.a.Current==s.dash,"projected or ghost");
                Check(Battle225.Wrapped(13)==9&&Battle225.Wrapped(14)==9&&Battle225.Coin(14,8)==2&&
                      Battle225.Wrapped(20)==0&&Battle225.Wrapped(10)==7,"wrapped mapping");
            }
        }
        Battle225.Limto=false;
        var regular=new Stage();regular.Start();regular.Stop();
    }
    static void T33(){
        Check(Battle225.Classify(false,false,false,false,false)==Battle225.Mode.Unknown,"unready");
        Check(Battle225.Classify(true,true,false,false,false)==Battle225.Mode.Unknown,"partial");
        Check(Battle225.Classify(true,true,true,true,false)==Battle225.Mode.Limto,"scenario");
        Check(Battle225.Classify(true,false,false,false,false)==Battle225.Mode.Normal,"regular");
        try{
            foreach(var mode in new[]{Battle225.Mode.Limto,Battle225.Mode.Unknown}){
                Battle225.Current=mode;
                var s=new Stage();First.Warm(s.a);
                Check(!Battle225.Normal&&Shows.PlannedBranch(s.a.actor)!=First.Name,"no intro preview");
                Shows.OnMotion(s.a,MOTION_DETAIL.S7);
                Check(!s.m.busy&&!First.IsSpent&&s.a.Current!=s.intro,"no A");
                Shows.End(s.a);s.Star();
                Check(!s.m.busy&&Addressables.Calls==0,"no B");
                s.Stop();
            }
            Battle225.Current=Battle225.Mode.Normal;
            var active=new Stage();active.Start();
            Battle225.Current=Battle225.Mode.Unknown;
            active.Stop();
            Check(!active.m.busy&&active.a.Current==active.dash,"cleanup on mode loss");
        }finally{Battle225.Current=Battle225.Mode.Normal;}
    }
    static void T34(){
        Battle225.Limto=true;
        try{
            var s=new Stage();
            string Plan()=>Shows.PlannedBranch(s.a.actor);
            for(int i=0;i<4;i++)Check(Plan()==Shows.LimtoFirst.Name&&!Shows.LimtoFirst.Spent,"preview");
            s.a.view.unitModel.skin=true;
            Shows.OnMotion(s.a,MOTION_DETAIL.S7);
            Check(s.a.Current==s.dash&&!Shows.LimtoFirst.Spent,"projection");
            s.a.view.unitModel.skin=false;
            var rings=new CharacterAppearanceMangController{Appearance=s.a};
            Shows.OnRing(rings);
            Check(rings.skillInfos[1].activeMangCount==2&&!Shows.LimtoFirst.Spent,"R1 ring reservation");
            Shows.OnMotion(s.a,MOTION_DETAIL.S7);
            Check(rings.skillInfos[1].activeMangCount==2,"two MangEffect children");
            s.ad.playableAsset=s.a.Current;
            First.Bound(s.a,s.a.Current,MOTION_DETAIL.S7);
            Check(!Shows.LimtoFirst.Spent,"bound before play");
            s.Viewer.IsCancel=true;s.a.IsRunningTimeline=true;Shows.CheckPlanScene();
            Check(!Shows.LimtoFirst.Spent&&s.a.Current==s.dash,"cancel");
            s.Viewer.IsCancel=false;
            Shows.OnMotion(s.a,MOTION_DETAIL.S7);
            s.ad.playableAsset=s.a.Current;
            Shows.CheckPlanScene();
            Check(!Shows.LimtoFirst.Spent,"running without bind");
            s.a.CurrentMotionDetail=MOTION_DETAIL.S8;
            First.Bound(s.a,s.a.Current,MOTION_DETAIL.S7);
            Check(!Shows.LimtoFirst.Spent,"wrong motion");
            s.a.view.SkillPresentationVersion++;Shows.CheckPlanScene();
            Check(!Shows.LimtoFirst.Spent&&s.a.Current==s.dash,"slot switch");
            s.a.CurrentMotionDetail=MOTION_DETAIL.S7;
            Shows.OnMotion(s.a,MOTION_DETAIL.S7);
            s.ad.playableAsset=s.dash;
            First.Bound(s.a,s.a.Current,MOTION_DETAIL.S7);
            Check(!Shows.LimtoFirst.Spent,"stale director");
            var clone=new TimelineAsset(Shows.LimtoFirst.Name+"(Clone)");
            First.Bound(s.a,clone,MOTION_DETAIL.S7);
            s.ad.playableAsset=s.a.Current;Shows.CheckPlanScene();
            Check(!Shows.LimtoFirst.Spent,"director must own the bound clone");
            s.ad.playableAsset=clone;Shows.CheckPlanScene();
            Check(Shows.LimtoFirst.Spent&&!First.IsSpent&&Plan()==Shows.LimtoFirst.Name,"confirmed field");
            Shows.End(s.a);
            for(int n=0;n<8;n++){
                var pick=Plan();
                Check((pick==Shows.ComboName||pick==Shows.DashName)&&pick==Plan(),"reuse pre-roll");
                Shows.OnMotion(s.a,MOTION_DETAIL.S7);
                Check(s.a.Current.name==pick,"field pair");
                Shows.End(s.a);
            }
            Check(Addressables.Calls==0&&!s.m.busy,"no producer");
            s.Stop();
            Check(!Shows.LimtoFirst.Spent&&Plan()==Shows.LimtoFirst.Name,"stage reset");
        }finally{Battle225.Limto=false;Shows.Clear();}
        var normal=new Stage();normal.Start();normal.Stop();
    }
    static void T01(){
        var s=new Stage();s.Start();
        s.Step(10,10);s.Step(521,521);
        var slot=BattleUIRoot.control.EnemyDamagedSlot;
        slot.value=10000;slot.text="10000";
        s.Step(522,522);
        Check(slot.text=="5789"&&slot.value==10000,"presentation only");
        foreach(int f in new[]{534,546,558,570,582,594,618,637,655,664})s.Step(f,f);
        Check(slot.text=="10000"&&slot.pulses==10&&s.ad.stops==0,"TOTAL and carrier");
        s.Stop();
    }
    static void Rate(int fps,int scale){
        var s=new Stage();s.Start();Time.timeScale=scale;
        double local=660,f=660,dt=60.0*scale/fps;
        bool cruise=false,restored=false;int receipts=0;
        for(int i=0;i<600&&s.m.busy;i++){
            double before=local;local+=dt*s.clock.speed;f+=dt;
            s.ad.time=local/60;s.m.src.director.time=f/60;
            if(before<960&&local>=960){
                Check(restored&&Near(s.clock.speed,1),"marker approached too fast");
                First.EndObserved(s.a);receipts++;
            }
            s.Step(f,local,1.0/fps);
            if(s.clock.speed>1){Check(local>=670&&f>=670,"early speed");cruise=true;}
            else if(cruise&&!restored){Check(local<=948.001,"late brake");restored=true;}
        }
        Check(cruise&&restored&&receipts==1&&s.m.ends==1&&s.ad.stops==0,"end sequence");
        s.Stop();
    }
    static void T02(){foreach(int fps in new[]{30,60,120,144})Rate(fps,1);}
    static void T03(){foreach(int fps in new[]{24,30,60})Rate(fps,2);}
    static void T04(){
        var s=new Stage();s.Start();s.Step(420,420);s.Viewer.IsCancel=true;s.Step(425,425);
        Check(!s.m.busy&&Near(s.clock.speed,1)&&s.ad.stops==0&&s.a.Current==s.dash,"early cancel");
        s.Stop();
    }
    static void T05(){
        var s=new Stage();s.Fast();s.Viewer.IsCancel=true;s.Step(680,715);
        Check(!s.m.busy&&Near(s.clock.speed,1),"cancel speed");
        s.Stop();
        s=new Stage();s.Fast();
        s.a.view.BattleCharacterState.IsDead=true;s.a.view.CalledOnDieInView=true;s.Step(680,715);
        Check(!s.m.busy&&Near(s.clock.speed,1),"actor death");s.Stop();
        s=new Stage();s.Fast();First.Reset();Check(Near(s.clock.speed,1),"stage reset speed");s.Stop();
        s=new Stage();s.clock.speed=1.25;s.Start();s.Step(669,669);s.Step(670,670.25);
        Check(Near(s.clock.speed,1.25*4.5),"relative speed");s.Stop();
        Check(Near(s.clock.speed,1.25),"saved non-unit speed");
    }
    static void T06(){
        var s=new Stage();s.Fast();s.clock.valid=false;
        s.ad.playableGraph=new PlayableGraph{clock=new Clock{speed=1.75}};
        s.Step(675,693);s.Stop();Check(Near(s.clock.speed,1.75),"rewrote new graph");
        s=new Stage();s.Fast();s.clock.speed=.3;s.Stop();Check(Near(s.clock.speed,.3),"external speed lost");
    }
    static void PumpFrames(int count){
        for(int i=0;i<count;i++){Time.unscaledTimeAsDouble+=1.0/60;First.Pump();}
    }
    static void T07(){
        foreach(bool wall in new[]{false,true}){
            var s=new Stage();s.Fast();s.Step(734,933);s.Step(744,949);
            Check(s.m.busy&&!GameObject.img.enabled&&Near(GameObject.img.color.a,0),"native peak covered");
            s.Step(wall?745:786,961,wall ? .71 : .05);
            Check(!s.m.busy&&s.ad.stops==0&&Near(s.clock.speed,1),"timed out carrier");
            Check(!GameObject.overlay.destroyed&&Near(GameObject.img.color.a,wall?Smooth(1.0/12):1),"handoff lost progress");
            PumpFrames(50);
            Check(GameObject.overlay.destroyed&&CanvasGroup.count==0,"peak stuck");s.Stop();
        }
        var slow=new Stage();slow.Fast();slow.Step(744,950);First.EndObserved(slow.a);
        slow.Step(747,960,.24);
        Check(slow.m.busy&&Near(GameObject.img.color.a,Smooth(.25)),"early EndCheaker or wall cut");
        slow.Step(756,960);
        Check(!slow.m.busy&&Near(GameObject.img.color.a,1),"late notified close");slow.Stop();
    }
    static void T08(){
        var type=typeof(Shows);
        const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.NonPublic|
            System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Static;
        var api=type.GetMethod("PlannedBranch",flags,null,new[]{typeof(int)},null);
        Check(api!=null&&api.ReturnType==typeof(string),"missing preview contract");
        var preview=api.CreateDelegate<Func<int,string>>();
        var plans=(Dictionary<int,bool>)type.GetField("nextCombo",flags).GetValue(null);
        var cast=type.GetNestedType("Cast",System.Reflection.BindingFlags.NonPublic);
        var active=(System.Collections.IDictionary)type.GetField("active",
            System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static).GetValue(null);
        var s=new Stage();
        int id=s.a.GetInstanceID();
        void Stable(string expected){
            for(int i=0;i<100;i++)Check(preview(id)==expected,"preview changed on poll "+i);
        }
        void Read(bool started,bool intro){
            var item=active[s.a.GetInstanceID()];
            Check(item!=null&&item.GetType()==cast&&(bool)cast.GetField("Started").GetValue(item)==started&&
                (int)cast.GetField("Version").GetValue(item)==s.a.view.SkillPresentationVersion&&
                (bool)cast.GetField("Intro").GetValue(item)==intro&&
                (TimelineAsset)cast.GetField("Pick").GetValue(item)==s.a.Current,"S7 bridge");
        }
        Stable(First.Name);
        Check(Addressables.Calls==0&&active.Count==0&&plans.Count==0&&s.a.Current==s.dash,"UI initiated work");
        Addressables.Done=false;First.Warm(s.a);Stable(First.Name);
        Check(Addressables.Calls==1&&Addressables.Releases==0&&First.CanPreview,"pending query");
        Addressables.Done=true;s.m.preloading=true;Time.unscaledTimeAsDouble+=.1;
        First.Warm(s.a);Stable(First.Name);
        Check(Addressables.Calls==1&&Addressables.Releases==1&&plans.Count==0,"preload jitter");
        s.m.preloading=false;Time.unscaledTimeAsDouble+=1.1;First.Warm(s.a);
        var ring=new CharacterAppearanceMangController{Appearance=s.a};
        Shows.OnRing(ring);Read(false,false);Stable(First.Name);
        bool saved=plans[id];
        s.a.view.SkillPresentationVersion++;
        s.Fast();Read(true,true);Stable(First.Name);
        Check(First.IsSpent&&plans[id]==saved,"intro consumed the pair");
        s.Step(735,949);s.Step(744,959);Shows.End(s.a);
        Check(active.Count==0,"old first Cast");
        Check(Near(s.clock.speed,1)&&s.a.Current==s.dash,"initial return");
        string reserved=saved?Shows.ComboName:Shows.DashName;
        Stable(reserved);
        int other=s.target.GetInstanceID();
        string independent=preview(other);
        Check(plans.Count==2&&plans.ContainsKey(other),"shared actor plan");
        Shows.OnRing(ring);Read(false,false);
        Check(s.a.Current.name==reserved&&plans[id]==saved,"ring consumed plan");
        Shows.End(s.a);Stable(reserved);
        s.Viewer.IsCancel=true;Shows.OnMotion(s.a,MOTION_DETAIL.S7);s.Viewer.IsCancel=false;
        Check(!active.Contains(id)&&plans[id]==saved&&s.a.Current==s.dash,"cancel consumed plan");
        for(int i=0;i<8;i++){
            string predicted=preview(id);
            if(i==0)Check(predicted==reserved,"redraw after cancel");
            Check(plans.ContainsKey(id)&&predicted==(plans[id]?Shows.ComboName:Shows.DashName),"wrong preview");
            Stable(predicted);
            if(i%2==0){Shows.OnRing(ring);Read(false,false);Stable(predicted);}
            s.a.view.SkillPresentationVersion++;Shows.OnMotion(s.a,MOTION_DETAIL.S7);
            Read(true,false);Stable(predicted);
            Check(s.a.Current.name==predicted&&!plans.ContainsKey(id)&&preview(other)==independent,
                "actual cast or consumption did not match");
            Check(!s.m.busy&&(s.a.Current.name==Shows.ComboName||s.a.Current.name==Shows.DashName)
                &&Near(s.clock.speed,1),"followup isolation");
            Shows.End(s.a);
            Check(!plans.ContainsKey(id)&&plans.Count==1,"early redraw");
        }
        // Exercise both choices deterministically as well as the real RNG above.
        foreach(bool combo in new[]{true,false}){
            plans[id]=combo;
            var name=combo?Shows.ComboName:Shows.DashName;
            Stable(name);s.a.view.SkillPresentationVersion++;Shows.OnMotion(s.a,MOTION_DETAIL.S7);
            Check(s.a.Current.name==name&&!plans.ContainsKey(id),"forced choice mismatch");
            Shows.End(s.a);
        }
        s.Stop();Check(plans.Count==0,"stage retained choices");
        s=new Stage();Addressables.Fail=true;First.Warm(s.a);Stable(First.Name);
        Addressables.Fail=false;Addressables.Done=false;Time.unscaledTimeAsDouble+=1.1;
        First.Warm(s.a);s.m.selected=true;Stable(First.Name);
        s.Start();s.Step(3,3);Stable(First.Name);
        Check(First.IsSpent&&Addressables.Calls==2,"already loaded scene ignored");
        s.Stop();
        foreach(bool combo in new[]{false,true})
        foreach(int outcome in new[]{0,1,2,3,4}){
            s=new Stage();Addressables.Done=false;First.Warm(s.a);
            RandomNumberGenerator.draws=new Queue<int>(new[]{combo?0:1});
            try{Shows.OnMotion(s.a,MOTION_DETAIL.S7);}finally{RandomNumberGenerator.draws=null;}
            Read(true,false);
            var actual=combo?Shows.ComboName:Shows.DashName;
            Check(!s.m.busy&&s.a.Current.name==actual&&!plans.ContainsKey(id),"empty first motion");
            s.a.IsRunningTimeline=true;s.ad.playableAsset=s.a.Current;
            First.Bound(s.a,s.a.Current,MOTION_DETAIL.S7);
            s.Step(0,1);First.Warm(s.a);Stable(actual);
            if(outcome==1)s.Viewer.IsCancel=true;
            if(outcome==2)s.a.view.SkillPresentationVersion++;
            if(outcome==3)Time.unscaledTimeAsDouble+=.25;
            if(outcome==4)SceneManager.active=new Scene();
            Addressables.Done=true;s.m.preloading=true;First.Warm(s.a);
            s.m.preloading=false;Time.unscaledTimeAsDouble+=1.1;First.Warm(s.a);
            Check(!s.m.busy&&!First.IsSpent&&s.ad.stops==0&&s.ad.playableAsset.name==actual,
                "late scene took over "+outcome);
            if(outcome==0){Shows.End(s.a);s.Start();s.Step(3,3);Check(First.IsSpent,"first opportunity lost");}
            s.Stop();
        }
        foreach(bool combo in new[]{true,false})
        foreach(int mode in new[]{0,1,2,3,4,5,6}){
            s=new Stage();
            ring=new CharacterAppearanceMangController{Appearance=s.a};
            var row=ring.skillInfos[1];
            row.activeMangCount=mode==0?1:2;row.writes.Clear();
            if(mode==1)s.m.busy=true;
            if(mode==2||mode==3)s.m.preloading=true;
            if(mode==4){Addressables.Done=false;s.m.selected=true;}
            if(mode==5)Addressables.Done=false;
            bool offer=mode==0||mode==4||mode==6;
            RandomNumberGenerator.draws=new Queue<int>(new[]{combo?0:1});
            try{Shows.OnRing(ring);Shows.OnRing(ring);}finally{RandomNumberGenerator.draws=null;}
            Check(row.activeMangCount==(offer||combo?1:2)&&(!offer||!row.writes.Contains(2)),
                "OnSkillStart ring mismatch "+mode);
            if(mode==3)s.m.preloading=false; // late readiness cannot replace the selected attack
            if(mode==6)s.m.busy=true;       // ownership disappeared after the ring prefix
            s.a.view.SkillPresentationVersion++;
            Shows.OnMotion(s.a,MOTION_DETAIL.S7);
            bool intro=offer&&mode!=6;
            Read(true,intro);
            Check(s.a.Current.name==(intro?First.Name:combo?Shows.ComboName:Shows.DashName)&&
                row.activeMangCount==(intro||combo?1:2)&&plans.ContainsKey(id)==intro,"ring vs motion "+mode);
            if(intro)Check(!row.writes.Contains(2)&&row.writes.Count<=1,"transient two-ring write");
            else{
                Check(!First.IsSpent&&s.m.ends==0&&!s.m.selected&&s.ad.stops==0,"foreign scene changed");
                s.m.busy=false;Addressables.Done=true;First.Warm(s.a);
                Check(!s.m.busy&&!First.IsSpent,"late presentation started");
            }
            s.Stop();
        }
        s=new Stage();Addressables.Bytes=1024;First.Warm(s.a);
        string fallback=preview(id);Stable(fallback);
        Check(!First.IsSpent&&!First.CanPreview&&plans.Count==1&&
            (fallback==Shows.ComboName||fallback==Shows.DashName),"missing chapter");
        Shows.OnMotion(s.a,MOTION_DETAIL.S7);Read(true,false);Stable(fallback);
        Check(s.a.Current.name==fallback&&!s.m.busy&&plans.Count==0,"missing chapter cast");
        s.Stop();
    }
    static void T09(){
        var s=new Stage();s.Start();s.Step(610,610);
        var pic=GameObject.target;var tr=pic.transform;float x=tr.localPosition.x;
        s.Step(623,623);Check(Near(tr.localPosition.x-x,.32)&&Near(tr.localRotation.z,0),"peak kick");
        s.Step(629,629);s.Step(631,631);
        Check(Near(tr.localPosition.x-x,.30)&&Near(tr.localPosition.y,0)&&pic.sprite==s.damaged,"settling");
        s.Stop();
        s=new Stage();LayerTest.all.Clear();
        var art=s.target.sprenderer_charactermotion;art.sprite=null;
        art.transform.position=new Vector3(0,.15f,0);
        Bounds(s.damaged,1,2,-.8f);
        s.damaged.visibleBottom=s.dead.visibleBottom=-.15f;
        void Part(string key,string anchor,Sprite sprite){
            var frame=new Transform{parent=new Transform{parent=art.transform,name=anchor},name=key};
            var piece=new SpriteRenderer{sprite=sprite};piece.transform.parent=frame;
            piece.transform.position=new Vector3(0,.15f,0);
            s.target._sprenderer_charactermotion_Parts.Add(piece);
        }
        Part("dmg_f1","_dmg",s.damaged);Part("dead_f1","_dead",s.dead);
        s.Start();s.Step(620,620);var all=LayerTest.all;
        Check(all.Count==2&&all[0].enabled&&!all[1].enabled,"layered living");
        Check(Near(all[0].transform.parent.localPosition.y+s.damaged.visibleBottom,0),"layered hit lifted feet");
        s.target.view.BattleCharacterState.IsDead=true;s.target.view.CalledOnDieInView=true;
        s.Step(625,625);
        var root=all[0].transform.parent;
        Check(!all[0].enabled&&all[1].enabled&&Near(root.localRotation.z,0)&&Near(root.localPosition.y,.15)&&
            Near(root.localPosition.y+s.dead.visibleBottom,0),"layered death");
        s.Stop();
    }
    static void T10(){
        var s=new Stage();var v=s.target.view;v.unitModel.dead=true;
        s.target.sprenderer_charactermotion.transform.position=new Vector3(0,.3f,0);
        Bounds(s.damaged,1,2,-.9f);
        s.damaged.visibleBottom=s.dead.visibleBottom=-.3f;
        s.Start();s.Step(618,618);var pic=GameObject.target;
        Check(pic.sprite==s.damaged&&Near(pic.transform.localPosition.y+pic.sprite.visibleBottom,0),"model alone");
        v.BattleCharacterState.IsDead=true;v.BattleCharacterState.fake=true;s.Step(620,620);
        Check(pic.sprite==s.damaged,"fake");
        v.BattleCharacterState.fake=false;s.Step(623,623);
        Check(pic.sprite==s.dead&&Near(pic.transform.localPosition.y,.3),"late dead floor");
        v.BattleCharacterState.IsDead=false;s.Step(630,630);
        Check(pic.sprite==s.damaged&&Near(pic.transform.localPosition.y+pic.sprite.visibleBottom,0),"revival");s.Stop();
        s=new Stage();s.target._anim.animationClips=new[]{new AnimationClip{name="Damaged",sprite=s.damaged}};
        s.target.view.CalledOnDieInView=true;s.target.view.BattleCharacterState.IsDead=true;
        s.Start();s.Step(630,630);Check(GameObject.target.sprite==s.damaged,"no Dead");s.Stop();
    }
    sealed class FX
    {
        public readonly Stage s=new Stage();
        public readonly Transform lens=new Transform(),pivot=new Transform();
        public readonly List<ParticleSystemRenderer> lights=new List<ParticleSystemRenderer>();
        public readonly ParticleSystemRenderer distortion;
        public readonly List<Material> original=new List<Material>();
        public FX(){
            s.m.src.transform.links[Lens]=lens;
            pivot.parent=lens;lens.links["camPivot"]=pivot;
            lens.links["Square"]=new Transform{renderer=new SpriteRenderer{sharedMaterial=new Material{renderQueue=3100}}};
            ParticleSystemRenderer Leaf(string path){
                var go=new GameObject("leaf"){layer=11};
                var t=go.transform;t.name=path.Substring(path.LastIndexOf('/')+1);t.parent=pivot;
                t.sys=new ParticleSystem{particleCount=10};
                var p=new ParticleSystemRenderer{transform=t,gameObject=go,forceRenderingOff=true,sortingOrder=1};
                t.renderer=p;pivot.links[path]=t;return p;
            }
            foreach(var path in First.NativeSlashGuard.Paths){
                var p=Leaf(path);lights.Add(p);original.Add(p.sharedMaterial);
            }
            distortion=Leaf("Fx_Hit_Screen/pivot/Distortion");
            s.cam.cullingMask=1<<12;
        }
        public void CheckClean(){
            for(int i=0;i<lights.Count;i++){
                var p=lights[i];
                Check(p.forceRenderingOff&&p.gameObject.layer==11&&p.sharedMaterial==original[i]
                  &&p.sortingOrder==1&&Near(original[i].z,4)&&original[i].renderQueue==3000,"guard restore");
            }
        }
    }
    static void T11(){
        var x=new FX();var s=x.s;int traces=0;
        Shows.Info=line=>{if(line.Contains("SlashGuard f="))traces++;};
        s.Start();s.Step(483,483);x.CheckClean();
        s.Step(493,493);s.Step(500,500);s.Step(532,532);
        foreach(var p in x.lights)Check(!p.forceRenderingOff&&p.gameObject.layer==12&&
            p.sharedMaterial.renderQueue>3100&&Near(p.sharedMaterial.z,8)&&Near(p.sharedMaterial.write,0),"visible leaf");
        Check(traces==3&&x.distortion.forceRenderingOff&&x.distortion.gameObject.layer==11&&
           x.distortion.sharedMaterial.renderQueue==3000,"FX scope");
        s.Stop();Shows.Info=_=>{};
        x=new FX();x.s.Star();x.s.Coin(1);x.s.Step(970,2);x.CheckClean();x.s.Stop();
    }
    static void T12(){
        foreach(bool interrupt in new[]{false,true}){
            var x=new FX();var s=x.s;Material.clones.Clear();
            s.Start();s.Step(491,491);int n=Material.clones.Count;s.Step(514,514);
            Check(n==x.lights.Count&&n==Material.clones.Count,"cached isolated materials");
            if(interrupt)s.Viewer.IsCancel=true;
            s.Step(interrupt?519:650,650);x.CheckClean();s.Stop();x.CheckClean();
            foreach(var m in Material.clones)Check(m.freed,"material leak");
        }
    }
    static void T13(){
        var x=new FX();var s=x.s;
        var u=s.cam.urp=new UniversalAdditionalCameraData{transform=s.cam.transform};
        x.pivot.sibling=3;
        s.m.src.afterPlay=()=>{
            x.pivot.parent=s.cam.transform;x.pivot.sibling=0;
            u.SetRenderer(13);u.renderPostProcessing=true;u.m_RequiresDepthTexture=true;
        };
        s.Start();s.Step(491,491);s.m.failClose=true;s.m.src._hasAspectRatioProjection=true;
        s.cam.transform.localRotation=Quaternion.Euler(0,0,4);
        s.Viewer.IsCancel=true;s.Step(497,497);
        Check(s.m.fallback==1&&s.m.src._camManager.returns==1&&!s.m.src._hasAspectRatioProjection,"end NRE");
        Check(x.pivot.parent==x.lens&&x.pivot.sibling==3&&u.m_RendererIndex==4&&!u.renderPostProcessing&&!u.m_RequiresDepthTexture
           &&Near(s.cam.transform.localRotation.z,4),"pivot / renderer / shake");
        x.CheckClean();s.Stop();
        s=new Stage();s.Start();s.Step(0,0,4);s.Step(0,0,2);
        Check(s.m.busy,"first load spike");
        Time.timeScale=0;s.Step(0,0,10);Check(s.m.busy,"pause counts");
        Time.timeScale=1;for(int i=0;i<14;i++)s.Step(0,0,.1);
        Check(!s.m.busy,"first frame timeout");s.Stop();
    }
    static void T14(){
        foreach(int reason in new[]{0,1,2,3,4,5}){
            var s=new Stage();s.Star();
            Check(Near(GameObject.img.color.a,.34)&&!GameObject.img.raycastTarget&&!GameObject.mist.raycastTarget&&
                GameObject.canvas.overrideSorting&&GameObject.canvas.sortingOrder==-1,"star entrance");
            s.Coin(1);s.Step(970,2);s.Step(987,19);Check(GameObject.img.enabled&&GameObject.img.color.a<.2f,"soft entrance");s.Step(1002,34);Check(!GameObject.img.enabled,"entry duration");
            s.Coin(2);s.Step(1140,0);s.Coin(3);s.Step(1331,0);
            s.white.enabled=true;s.white.color.a=.5f;s.Step(1973,584);
            Check(Near(GameObject.img.color.a,1)&&Paper(),"independent cover");
            s.Step(1978,647);var overlay=GameObject.overlay;
            Check(!s.m.busy&&!overlay.destroyed&&CanvasGroup.count>0,"handoff");
            switch(reason){
                case 0:Time.timeScale=0;break;
                case 1:BattleUIRoot.Instance=null;break;
                case 2:First.Reset();break;
                case 3:Time.unscaledTimeAsDouble+=3.5;break;
                case 4:BattleUIRoot.Instance.menu=true;break;
                case 5:
                    PumpFrames(16);
                    Check(GameObject.img.color.a>0&&GameObject.img.color.a<1&&!overlay.destroyed,"fade outside Run");
                    Time.unscaledTimeAsDouble+=.4;break;
            }
            First.Pump();Check(overlay.destroyed&&CanvasGroup.count==0,"clear "+reason);s.Stop();
        }
        var fail=new Stage();fail.m.refuse=true;fail.Star();
        Check(!fail.m.busy&&GameObject.overlay.destroyed,"rejected star");fail.Stop();
    }
    static void T15(){
        var s=new Stage();s.Fast();s.Step(744,952);Shows.End(s.a);
        var old=GameObject.overlay;Check(!old.destroyed,"fade absent");
        s.Star();var fresh=GameObject.overlay;
        Check(old.destroyed&&fresh!=old&&!fresh.destroyed,"stale transition");
        s.Coin(1);s.Step(971,3);Check(!fresh.destroyed&&s.m.busy,"new session lost");
        s.m.segment=0;s.Step(972,4);
        Check(s.m.busy&&fresh.destroyed,"foreign segment touched");s.m.busy=false;s.Stop();
    }
    static void T16(){
        var s=new Stage();s.Viewer.Id=1041405;
        Shows.OnMotion(s.a,MOTION_DETAIL.S7);First.StarStart(s.a,0);
        Check(!s.m.busy&&s.a.Current==s.dash&&Near(s.clock.speed,1)&&CanvasGroup.count==0,"foreign identity");
        s.Stop();
    }
    static void T17(){
        var plans=(Dictionary<int,bool>)typeof(Shows).GetField("nextCombo",
            System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static).GetValue(null);
        foreach(int exit in new[]{0,1,2,3}){
            var stage=new Stage();Addressables.Bytes=1024;First.Warm(stage.a);
            Shows.PlannedBranch(stage.a.GetInstanceID());
            Check(plans.Count==1&&!stage.m.busy,"no command plan");
            if(exit==0)First.Reset();
            if(exit==1)Shows.Clear();
            if(exit==2){SceneManager.active=new Scene();First.Pump();}
            if(exit==3){
                Shows.OnRing(new CharacterAppearanceMangController{Appearance=stage.a});
                SceneManager.active.isLoaded=false;First.Pump();
            }
            Check(plans.Count==0&&stage.a.Current==stage.dash,"command exit "+exit);
            stage.Stop();
        }
        // Only StagePulse ticks after the producer disappears.
        for(int change=0;change<10;change++){
            var s=new Stage();
            var live=s.target.sprenderer_charactermotion;
            s.target.view.transform.all.Add(live);
            s.Fast();s.Step(750,680);
            var cover=GameObject.overlay;
            var copy=GameObject.target.transform.gameObject;
            Check(GameObject.img.enabled&&live.forceRenderingOff&&Near(s.clock.speed,4.5),"peak fixture");
            Time.unscaledTimeAsDouble+=.02;
            switch(change){
                case 0: SceneManager.active.isLoaded=false;break;
                case 1: SceneManager.active=new Scene();break;
                case 2: BattleObjectManager.Instance=new BattleObjectManager();break;
                case 3: BattleUIRoot.Instance=new BattleUIRoot();break;
                case 4: BattleUIRoot.Instance.IsRunningWaveStart=true;break;
                case 5: BattleUIRoot.Instance.IsRunningEndWaveTypoUI=true;break;
                case 6: s.m.isActiveAndEnabled=false;break;
                case 7: s.a.view.SkillPresentationVersion++;break;
                case 8: Time.unscaledTimeAsDouble+=.8;break;
                case 9: Time.unscaledTimeAsDouble=0;break;
            }
            First.Pump();First.Pump();
            if(change<=5)Check(plans.Count==0,"battlefield retained plan");
            Check(cover.destroyed&&!cover.activeSelf&&!GameObject.img.enabled&&CanvasGroup.count==0&&
                copy.destroyed&&!live.forceRenderingOff&&s.a.Current==s.dash&&Near(s.clock.speed,1)&&
                !s.m.busy&&s.m.ends==1&&s.ad.stops==0,"abandoned run "+change);
            s.Stop();
        }
        var p=new Stage();p.Fast();p.Step(744,730);p.Step(744,731,.21);
        Check(!GameObject.overlay.destroyed&&p.m.busy&&Paper()&&Near(GameObject.img.color.a,1),"stalled white peak");
        p.Step(746,732,.51);PumpFrames(50);Check(!p.m.busy&&CanvasGroup.count==0,"peak cleanup");p.Stop();
        p=new Stage();p.Fast();p.Step(744,952);Shows.End(p.a);
        Check(!GameObject.overlay.destroyed,"normal return");
        SceneManager.active=new Scene();First.Pump();
        Check(GameObject.overlay.destroyed&&CanvasGroup.count==0,"detached scene change");p.Stop();
        p=new Stage();p.Fast();Time.timeScale=0;p.Step(671,675);
        Check(GameObject.overlay.destroyed&&CanvasGroup.count==0&&Near(p.clock.speed,1),"paused release");
        p.Step(671,675,12.1);
        Check(!p.m.busy&&Time.timeScale==0,"zero clock watchdog");p.Stop();
        p=new Stage();p.Start();p.Step(1,1);p.Step(2,2,61);
        Check(!p.m.busy&&GameObject.overlay.destroyed,"absolute deadline");p.Stop();
    }
    static void T18(){
        var s=new Stage();var original=s.a.motionList[3].timelineAssets.ToArray();
        s.Star();s.Coin(1);s.Step(970,2);s.Step(1140,172);
        Check(s.m.src.director.held,"missing boundary hold");
        s.m.src.director.failStop=true;s.m.ignoreClose=true;s.Step(1140,172,3.1);
        Check(!s.m.busy&&!s.m.src.director.held&&s.m.fallback==1&&s.ad.stops==0&&
            GameObject.overlay.destroyed&&CanvasGroup.count==0,"S8 stalled close");
        for(int i=0;i<3;i++)Check(s.a.motionList[3].timelineAssets[i]==original[i],"S8 slot leak");
        s.Stop();
        foreach(bool external in new[]{false,true}){
            var x=new FX();s=x.s;
            var rig=s.m.src._camManager;
            rig._isProduceCameraHeld=external;
            s.m.src.afterPlay=()=>{
                x.pivot.parent=s.cam.transform;
                rig._isProduceCameraHeld=rig._isProduce=rig.IsPresentationBusy=true;
            };
            s.Start();s.Step(744,950);
            s.m.src.director.afterStop=()=>{s.m.segment=-1;s.m.src.director.playableAsset=null;};
            s.Step(786,962);PumpFrames(100);
            Check(!s.m.busy&&x.pivot.parent==x.lens&&rig._isProduceCameraHeld==external&&
                rig.returns==(external?0:1)&&GameObject.overlay.destroyed,"camera ownership");
            s.Stop();
        }
        foreach(bool onStop in new[]{false,true}){
            s=new Stage();s.Fast();var dir=s.m.src.director;
            void Replace(){dir.playableAsset=new TimelineAsset("foreign");}
            if(onStop){dir.afterStop=Replace;s.Viewer.IsCancel=true;}else Replace();
            s.Step(680,701);
            Check(s.m.busy&&s.m.ends==0&&s.m.fallback==0&&dir.stops==(onStop?1:0)&&
                GameObject.overlay.destroyed&&Near(s.clock.speed,1),"foreign timeline stopped");
            s.m.busy=false;s.Stop();
        }
    }
    static void Bounds(Sprite sp,float w,float h,float bottom){
        sp.min=new Vector3(-w/2,bottom,0);sp.max=new Vector3(w/2,bottom+h,0);
    }
    static Transform StoryGround(Stage s,bool star){
        var root=s.m.src.transform;
        var host=new Transform{parent=root,name=star?"RingFather":"RingDisciple"};
        root.links["Produce_Animation/"+host.name]=host;
        var body=new Transform{parent=host};
        host.links[(star?"1331_RingFinger_FatherAppearance":"1336_RingFinger_Disciple_CastoffAppearance")+
            "/[Transform,Fixed]ScaleAndPositionPivot"]=body;
        var anim=new Transform{parent=body,name="[Transform]PivotForAnim"};
        body.links[anim.name]=anim;
        var mark=new Transform{parent=anim,position=new Vector3(0,6.75f,0)};
        mark.renderer=new SpriteRenderer{transform=mark};
        Bounds(((SpriteRenderer)mark.renderer).sprite,2,4,-1.75f);
        body.links[anim.name+"/[SpRenderer]"]=mark;
        var ground=star?anim:host;
        ground.position=new Vector3(0,5,0);
        ground.lossyScale=star?new Vector3(-.5f,.5f,.5f):new Vector3(1,1,1);
        return ground;
    }
    static void Planted(Transform ground,Transform copy,float sole,string where){
        double y=ground.position.y+ground.lossyScale.y*(copy.localPosition.y+sole*copy.localScale.y);
        Check(copy.parent==ground&&Near(y,ground.position.y),where+" foot="+y+" ground="+ground.position.y);
    }
    static void T19(){
        foreach(bool star in new[]{false,true})foreach(int kind in new[]{0,1,2,3,4,5}){
            var s=new Stage();var live=s.target.sprenderer_charactermotion;
            var ground=StoryGround(s,star);
            var tr=live.transform;
            float w=kind==1?6.3f:1.3f,h=kind==1?3.71f:kind==2?3.172f:kind==3?40:1.2f;
            float sx=kind==1?1:1.4f,sy=kind==1?1:2.5f;
            bool lei=kind==4||kind==5;
            if(lei){sx=sy=1/1.4f;h=5.83f;}
            tr.lossyScale=tr.localScale=new Vector3(-sx,sy,1);
            tr.localPosition=new Vector3(12,9,2);
            float height=kind==4?0:kind==5?.6f:.2f;
            s.target.view.transform.position=new Vector3(8,-3,0);
            tr.position=new Vector3(8,-3+height*sy,0);
            Bounds(live.sprite,w,h,lei?-2.45f:-.35f);
            Bounds(s.damaged,w,h,lei?-2.9f:-.5f);
            live.sprite.visibleBottom=s.damaged.visibleBottom=-height;
            if(star){s.Star();s.Coin(1);}else s.Start();
            var copy=GameObject.target.transform;
            Planted(ground,copy,GameObject.target.sprite.visibleBottom,"initial "+kind);
            if(star)s.Step(970,2);else s.Step(600,600);
            float factor=copy.localScale.y/(sy*(star?2:1));
            Check(Near(Math.Abs(copy.localScale.x)/(sx*(star?2:1)),factor)&&factor<=1.0001,"distortion");
            if(kind==0)Check(Near(factor,1),"native nonuniform scale");
            if(kind==1)Check(factor>.93,"3.71 high target shrunk");
            if(kind==2)Check(factor>.60&&factor<.70,"giant target");
            if(kind==3)Check(h*sy*factor>4.8&&h*sy*factor<5.15,"pathological bounds");
            if(lei)Check(Math.Abs(factor-.990)<.001&&Math.Abs(copy.localScale.y*ground.lossyScale.y-.707)<.001,
                "Lei Heng height changed");
            if(kind==4)Check(Near(copy.localPosition.y,0),"foot pivot lifted");
            // The original unit can move during the story. Its world height
            // must never be sampled again after the initial capture.
            tr.position=new Vector3(8,30,0);
            if(star){
                s.Step(1090,122);
                Planted(ground,copy,GameObject.target.sprite.visibleBottom,"hurt switch");
                s.Coin(2);ground.position=new Vector3(0,4,0);s.Step(1250,110);
                s.Coin(3);s.Step(1520,189);
            }else{
                foreach(int f in new[]{618,620,623,626,629}){
                    s.Step(f,f);Planted(ground,copy,GameObject.target.sprite.visibleBottom,"impact "+f);
                }
            }
            Check(GameObject.target.sprite==s.damaged&&Near(copy.localScale.y,sy*factor*(star?2:1)),"hurt pop");
            Planted(ground,copy,GameObject.target.sprite.visibleBottom,"settled "+kind);
            s.Stop();
            Check(copy.gameObject.destroyed&&Near(tr.localPosition.x,12)&&Near(tr.localPosition.y,9)&&
                Near(tr.localScale.x,-sx)&&Near(tr.localScale.y,sy),"live target modified");
        }
    }
    static void T20(){
        foreach(bool star in new[]{false,true})foreach(float pivotHeight in new[]{0f,.25f}){
            var s=new Stage();LayerTest.all.Clear();
            var ground=StoryGround(s,star);
            var live=s.target.sprenderer_charactermotion;live.sprite=null;
            var origin=live.transform;
            origin.localPosition=new Vector3(3,4,5);origin.localScale=origin.lossyScale;
            s.target.view.transform.position=new Vector3(0,6,0);
            origin.position=new Vector3(0,6+pivotHeight,0);
            void Pose(string key,float height){
                var frame=new Transform{name=key+"_f1",parent=new Transform{name="_"+key,parent=origin}};
                for(int i=0;i<2;i++){
                    var part=new SpriteRenderer{sortingOrder=i+1};
                    part.transform.parent=frame;
                    float local=key=="idle"?.125f:.375f;
                    part.transform.position=new Vector3(i==0?-2:2,origin.position.y+local,0);
                    Bounds(part.sprite,4,height,key=="idle"?-1.5f:-3.4f);
                    part.sprite.visibleBottom=-pivotHeight-local;
                    s.target._sprenderer_charactermotion_Parts.Add(part);
                }
            }
            Pose("idle",7);Pose("dmg",7.93f);
            s.Viewer.targets.Add(s.target.view);
            s.Viewer.targets.Add(new CharacterAppearance(9).view);
            if(star){s.Star();s.Coin(1);}else s.Start();
            var parts=LayerTest.all;var root=parts[0].transform.parent;
            void CheckPart(int i){
                var p=parts[i];
                Check(p.enabled,"unexpected pose");
                Planted(ground,root,p.transform.localPosition.y+p.transform.localScale.y*p.sprite.visibleBottom,
                    "multipart "+i);
            }
            CheckPart(0);
            if(star)s.Step(970,2);else s.Step(600,600);
            float factor=root.localScale.y/(star?2:1);
            Check(parts.Count==(star?4:2)&&factor>.60&&factor<.70&&
                Near(Math.Abs(root.localScale.x),root.localScale.y),"multipart giant fit");
            Check(parts[1].sortingOrder==(star?-4:-6)&&parts[0].sortingOrder==parts[1].sortingOrder-1,"storm sorting");
            float x=root.localPosition.x/(star?-2:1);
            Check(x>0&&x<=.85f&&Near(root.localPosition.y,pivotHeight*root.localScale.y),"giant composition");
            Planted(ground,GameObject.target.transform,0,"secondary unit");
            Check(Near(Math.Abs(GameObject.target.transform.localPosition.x),star?3.3:1.65),"second target");
            if(star){
                s.Step(1090,122);
                Check(!parts[0].enabled&&parts[2].enabled&&Near(root.localScale.y,2*factor),"multipart hurt");
                CheckPart(2);
            }else{
                s.Step(620,620);CheckPart(0);
                s.Step(623,623);Check(Near(root.localPosition.x-x,.32*.65),"giant impact");
                s.Step(629,629);CheckPart(0);
            }
            s.Stop();
            Check(root.gameObject.destroyed&&Near(origin.localPosition.y,4)&&Near(origin.localScale.y,1)&&
                s.target._sprenderer_charactermotion_Parts[0].sortingOrder==1,"live multipart changed");
        }
    }
    static Stage Star(int count){
        var s=new Stage();s.Star();
        for(int i=1;i<=count;i++)s.Coin(i);
        return s;
    }
    // Advance the two clocks independently until the real carrier would bind.
    // Include the fractional leads observed on the two cuts in addition to 10..14.
    static void Lead(int fps,int coin,double initial){
        var s=Star(coin);var dir=s.m.src.director;var root=dir.playableGraph.clock;
        int start=coin==1?968:1140,boundary=coin==1?1140:1331,window=coin==1?1000:1190;
        double dt=60.0/fps,story=start+initial,local=0,last=story;
        string label=$"coin {coin} {fps}fps lead={initial}";
        bool corrected=false,reported=false;int hardCalls=0;
        var previous=Shows.Info;
        Shows.Info=line=>{
            if(line.Contains("hard guard="))hardCalls++;
            if(line.Contains($"bind coin={coin+1} "))reported=line.EndsWith("hardMs="+0.0.ToString("F1"));
        };
        try{
            while(local<boundary-start){
                double prior=root.speed;
                s.Step(story,local,1.0/fps);
                Check(s.m.busy&&Near(s.clock.speed,1)&&!dir.held,"unexpected hold "+label+" at "+story);
                if(story<window)Check(Near(root.speed,1),"early pacing "+label);
                else if(!corrected){
                    Check(Near(root.speed,1-initial/(boundary-story)),"initial correction "+label);
                    corrected=true;
                }
                if(last<=1095&&story>=1092||last<=1133&&story>=1130||last<=1184&&story>=1180)
                    Check(prior==root.speed,"onset at "+story);
                if(story<=boundary-8)Check(root.speed>=.84-1e-6&&root.speed<=1,"micro rate "+label);
                last=story;story+=dt*root.speed;local+=dt;
                Check(story<=boundary+.0001,"unbound crossing "+label);
            }
            Check(corrected&&boundary-story<3,"lead not absorbed "+label+" at "+story);
            dir.time=story/60;s.Coin(coin+1);
            Check(hardCalls==0&&reported,"hardMs != 0 "+label);
        }finally{Shows.Info=previous;s.Stop();}
        Check(Near(root.speed,1),"missing speed restore "+label);
    }
    static void T21(){
        foreach(int fps in new[]{30,60,120})foreach(int boundary in new[]{1140,1331}){
            int coin=boundary==1140?1:2;
            foreach(double lead in new[]{9.39,10,11,12,13,13.78,14})Lead(fps,coin,lead);
            // A late jump gives the leading story too little distance to catch up.
            // Check the hard guard separately, without faking a normal bind.
            var s=Star(coin);
            var dir=s.m.src.director;var root=dir.playableGraph.clock;
            double dt=60.0/fps,f=boundary-22,local=(coin==1?172:191)-36,min=1;
            int stops=0;
            for(int i=0;i<240;i++){
                s.Step(f,local,1.0/fps);
                Check(s.m.busy&&Near(s.clock.speed,1),"carrier modified");
                if(f<=boundary-8)Check(root.speed>=.84-1e-6,"noncritical speed");
                min=Math.Min(root.speed,min);
                if(dir.held){
                    Check(f+dt*root.speed>=boundary-.0001,"early hard pause");
                    if(++stops>fps/5)break;
                }else f+=dt*root.speed;
                Check(f<boundary+.000001,"crossed without bind");
                local+=dt;
            }
            Check(min>=.25&&min<=.35&&stops>0,"missing slow window "+min);
            s.Coin(coin+1);Check(!dir.held&&Near(root.speed,min),"abrupt bind");
            for(int i=0;i<16;i++){
                double prior=root.speed;f+=dt*prior;
                s.Step(f,i*dt,1.0/fps);
                Check(root.speed>=prior&&root.speed-prior<=.35001,"ramp");
            }
            Check(Near(root.speed,1)&&s.m.busy,"no recovery");s.Stop();
        }
    }
    static void T22(){
        var s=Star(1);var d=s.m.src.director;var clock=d.playableGraph.clock;
        for(int f=1088;f<=1134;f++){
            double before=clock.speed;
            s.Step(f,f-971);
            if(f>=1092&&f<=1095||f>=1130&&f<=1133)Check(Near(before,clock.speed),"onset "+f);
            if(f==1127)Check(Near(clock.speed,.84),"leading carrier correction");
        }
        s.Coin(2);
        for(int f=1179;f<=1185;f++){
            double before=clock.speed;s.Step(f,f-1140);
            if(f>=1180&&f<=1184)Check(Near(before,clock.speed),"third onset");
        }
        s.Stop();
        foreach(int onset in new[]{1092,1130,1180}){
            int coin=onset==1180?2:1;
            var x=Star(coin);var root=x.m.src.director.playableGraph.clock;
            int local=onset-1-(coin==1?968:1140);
            x.Step(onset-1,local);double rate=root.speed;
            x.Step(onset+(coin==1?4:10),local);
            Check(Near(root.speed,rate)&&!x.m.src.director.held,"skipped onset "+onset);
            x.Stop();
        }
        s=Star(1);d=s.m.src.director;
        s.Step(1120,152);s.Step(1130,162,10.0/60);
        Check(!d.held&&Near(d.playableGraph.clock.speed,1),"prediction paused inside onset");s.Stop();
        s=Star(1);d=s.m.src.director;
        s.Step(1124,158);s.Step(1126,160);
        Check(Near(d.playableGraph.clock.speed,1),"story behind should coast");
        s.Step(1134,168);
        Check(Near(d.playableGraph.clock.speed,1),"braking with no lead");s.Stop();
        s=Star(1);d=s.m.src.director;
        s.Step(1134,162);s.Step(1135,163,.4);s.Step(1135.1,163,2.5);
        Check(s.m.busy,"early timeout");
        s.Step(1135.2,163,.11);
        Check(!s.m.busy&&Near(d.playableGraph.clock.speed,1)&&!d.held,"slow progress reset independent timer");s.Stop();
    }
    static void T23(){
        foreach(int why in new[]{0,1,2,3,4,5}){
            var s=Star(2);var d=s.m.src.director;var root=d.playableGraph.clock;
            root.speed=1.25;s.Step(1324,180);s.Step(1326,183);
            Check(root.speed<1.25&&s.m.busy,"no relative story correction");
            switch(why){
                case 0:s.Viewer.IsCancel=true;break;
                case 1:root.valid=false;d.playableGraph=new PlayableGraph{clock=new Clock{speed=.8}};break;
                case 2:root.speed=.7;break;
                case 3:StageController.Instance.paused=true;break;
                case 4:SceneManager.active=new Scene();break;
                case 5:d.state=PlayState.Paused;break;
            }
            s.Step(1327,184);
            Check(Near(d.playableGraph.clock.speed,why==1?.8:why==2?.7:1.25),"lease ownership "+why);
            if(why==3||why==5){
                Check(s.m.busy&&GameObject.overlay.destroyed,"pause release");
                if(why==3)s.Step(1327,184,4);
                StageController.Instance.paused=false;d.state=PlayState.Playing;
                s.Step(1328,185);
                Check(s.m.busy&&root.speed<1.25,"paused wait budget");
            }
            s.Stop();
            Check(Near(d.playableGraph.clock.speed,why==1?.8:why==2?.7:1.25),"final restore");
        }
    }
    // Advance using the speed written on the previous tick. Check the interval
    // BEFORE Watch runs, so restoring on the tick that crossed F600 cannot pass.
    static int Tail(int fps,bool skip,int spike=-1){
        var s=new Stage();
        var live=s.a.sprenderer_charactermotion;
        s.a.transform.all.Add(live);
        var original=s.a.motionList[3].timelineAssets.ToArray();
        s.Star();s.Coin(1);s.Coin(2);s.Coin(3);
        var asset=s.ad.playableAsset;var graph=s.clock;var rig=s.m.src._camManager;
        double f=1732,local=401,brake=-1,exit=-1,clear=-1;
        bool taper=false;int damage=0,hits=0,returns=0,fastTicks=0;
        string label=$"B3 {fps}fps periodic={skip} spike={spike}";
        var prior=Shows.Info;var warning=Shows.Warn;
        var warnings=new List<string>();
        Shows.Info=line=>{if(line.Contains("early return story="))returns++;};
        Shows.Warn=warnings.Add;
        try{
            for(int i=0;i<600&&local<647;i++){
                double dt=(skip&&i%13==0?2.0:1.0)/fps,old=local,speed=s.clock.speed;
                if(speed>1&&fastTicks++==spike)dt=8.0/60;
                local+=60*dt*speed;
                Check(speed==1||local<600,label+" accelerated past brake "+local);
                if(old<415&&local>=415){Check(speed==1&&s.m.busy&&live.forceRenderingOff,label+" damage speed");damage++;}
                if(s.m.busy){
                    f+=60*dt;
                    s.Step(f,local,dt);
                    if(!s.m.busy){
                        exit=local;
                        Check(f>=1880&&exit>=585&&exit<600&&s.clock.speed==1&&returns==1&&
                            !s.Viewer.IsEnd&&s.m.ends==1&&rig.returns==1&&s.m.src.director.stops==1&&
                            !live.forceRenderingOff&&Paper()&&GameObject.img.color.a==1&&!GameObject.overlay.destroyed,
                            label+" exit story="+f+" carrier="+exit);
                        if(spike<0&&!skip)Check(exit<=590,label+" exit window "+exit);
                        for(int n=0;n<3;n++)Check(s.a.motionList[3].timelineAssets[n]==original[n],label+" slot leak");
                        // Force worst-case camera drift through the entire wait.
                        rig._isZoomActorAloneV2DuelReturnActive=true;
                        First.Bound(s.a,asset,MOTION_DETAIL.S8);
                        First.StarStart(s.a,0);
                    }else{
                        Check(Near(s.m.src.director.time*60,f)&&live.forceRenderingOff,label+" unexpected story change");
                        Check(f<1880||local<585||s.clock.speed!=1,label+" missed early return");
                    }
                }else{
                    s.ad.time=s.clock.time=local/60;
                    Time.unscaledTimeAsDouble+=dt;First.Watch();First.Pump();
                    if(clear<0&&GameObject.overlay.destroyed)clear=local;
                }
                foreach(int mark in new[]{630,644})if(old<mark&&local>=mark){
                    Check(brake>0&&speed==1&&clear>0&&clear<630&&!s.m.busy&&!live.forceRenderingOff&&
                        CanvasGroup.count==0&&!s.Viewer.IsEnd,label+" late handoff "+local);
                    First.CompleteObserved(s.a);hits++;
                }
                Check(Near(s.clock.time*60,local)&&Near(s.ad.time*60,local)&&
                    s.ad.playableAsset==asset&&s.clock==graph&&!s.ad.held&&s.ad.stops==0&&
                    s.ad.state==PlayState.Playing&&s.a.IsRunningTimeline,label+" carrier interrupted");
                if(s.clock.speed>1){
                    Check(f>=1820&&local>=489&&s.clock.speed<=7&&brake<0,label+" gates");
                    if(speed==1)Check(s.clock.speed==7,label+" missing 7x");
                    else Check(s.clock.speed<=speed,label+" reaccelerated");
                    if(s.clock.speed<7)taper=true;
                }else if(fastTicks>0&&brake<0){
                    brake=local;
                    Check(brake<600&&s.clock.speed==1,label+" brake "+brake);
                    if(spike<0&&!skip)Check(brake>=585&&brake<=590,label+" brake window "+brake);
                }
            }
            Check(fastTicks>0&&brake>0&&(spike<0?taper:fastTicks>spike)&&hits==2&&damage==1&&
                exit>=585&&clear>exit&&clear<=exit+24+60.0/fps*2+.001&&local>=647,label+" event sequence "+f);
            s.Viewer.IsEnd=true;Shows.End(s.a);First.Pump();
            Check(!s.m.busy&&s.m.ends==1&&returns==1&&rig.returns==1&&s.ad.stops==0&&s.clock.speed==1&&
                s.ad.playableAsset==asset&&warnings.Count==0,label+" stale cleanup "+string.Join(", ",warnings));
            if(spike<0)Console.WriteLine($"{label} brake={brake:F2} exit={exit:F2} story={f:F2} clear={clear:F2}");
            return fastTicks;
        }finally{Shows.Info=prior;Shows.Warn=warning;s.Stop();}
    }
    static void T24(){
        foreach(int fps in new[]{30,60,120}){
            int ticks=Tail(fps,false);
            Tail(fps,true);
            // Sweep an isolated 133 ms stall across every accelerated update.
            for(int i=0;i<ticks;i++)Tail(fps,false,i);
            Console.WriteLine($"B3 {fps}fps 7x, 1x at 415/630/644, periodic drops + {ticks} spike positions");
        }
        var x=Star(3);x.Step(1817,489);x.Step(1819,490);Check(Near(x.clock.speed,1),"story gate");x.Stop();
        x=Star(3);x.Step(1820,487);x.Step(1821,488);Check(Near(x.clock.speed,1),"actor gate");x.Stop();
        x=Star(3);x.Step(1879,585);Check(x.m.busy,"early story handoff");
        x.Step(1880,585);Check(!x.m.busy&&x.ad.stops==0,"inclusive handoff");x.Stop();
        x=Star(3);x.Step(1880,584);Check(x.m.busy,"early carrier handoff");
        x.clock.speed=.85;x.Step(1881,585);Check(x.m.busy&&Near(x.clock.speed,.85),"foreign speed handoff");
        x.clock.speed=1;x.Step(1882,586);Check(!x.m.busy,"late carrier handoff");x.Stop();
    }
    static void T25(){
        foreach(int why in new[]{0,1,2,3,4}){
            var s=Star(3);s.clock.speed=1.2;
            s.Step(1819,488);s.Step(1820,489);
            Check(s.clock.speed>1.2&&s.clock.speed<=8.4,"B3 saved rate");
            if(why==0)Time.timeScale=0;
            if(why==1)s.Viewer.IsCancel=true;
            if(why==2)s.clock.speed=.85;
            if(why==3)s.ad.playableGraph=new PlayableGraph{clock=new Clock{speed=2}};
            if(why==4)s.a.view.SkillPresentationVersion++;
            s.Step(1821,494);
            Check(Near(s.clock.speed,why==2?.85:why==3?2:1.2),"B3 restore owner");
            if(why==0){
                Check(GameObject.overlay.destroyed,"paused ink");Time.timeScale=1;
                s.Step(1822,495);s.Step(1823,496);
                Check(!GameObject.overlay.destroyed&&!GameObject.img.enabled&&Near(GameObject.img.color.a,0)&&
                    s.clock.speed>1.2&&s.clock.speed<=8.4,"resume ink and cruise");
            }
            s.Stop();Check(s.ad.stops==0,"carrier stopped");
        }
    }
    static double Smooth(double x)=>x*x*(3-2*x);
    static bool Paper(){
        var c=GameObject.img.color;var m=GameObject.mist.color;
        return Near(c.r,245/255.0)&&Near(c.g,242/255.0)&&Near(c.b,235/255.0)&&
            Near(m.r,1)&&Near(m.g,253/255.0)&&Near(m.b,247/255.0);
    }
    static void T26(){
        foreach(bool b in new[]{false,true}){
            var s=b?Star(3):new Stage();if(!b)s.Start();
            int start=b?1870:744,span=b?10:12,end=start+span;
            var radial=GameObject.mist.sprite;var pixels=radial.texture.pixels;
            Check(pixels.Length==48*48&&pixels[0].a==0&&pixels[24*48+24].a>250&&
                GameObject.img.sprite==null&&!GameObject.img.raycastTarget&&!GameObject.mist.raycastTarget,"two layers");
            float alpha=0;
            for(int f=b?1752:734;f<=(b?1880:760);f++){
                float native=b?(float)Math.Clamp((f-1820)/60.0,0,1):1;
                s.white.enabled=true;s.white.color.a=native;
                s.Step(f,b?f-1331:f+200);
                Check(Paper()&&s.white.enabled&&s.white.color.a==native,"color or native white "+f);
                if(f<=start){
                    Check(!GameObject.img.enabled&&!GameObject.mist.enabled&&GameObject.img.color.a==0&&
                        GameObject.mist.color.a==0,"native flash clipped "+f);
                    continue;
                }
                var color=GameObject.img.color;
                double expected=f>=end?1:Smooth((double)(f-start)/span);
                Check(GameObject.img.enabled&&GameObject.mist.enabled&&color.a>=alpha&&Near(color.a,expected),
                    "warm fade progress "+f);
                Check(f<end?color.a<1:color.a==1,"wrong peak "+f);
                alpha=color.a;
            }
            if(!b)First.EndObserved(s.a);
            Shows.End(s.a);
            Check(Paper()&&GameObject.img.color.a==1&&!GameObject.overlay.destroyed,"handoff relight");
            PumpFrames(45);
            Check(GameObject.overlay.destroyed&&radial.freed&&radial.texture.freed&&CanvasGroup.count==0,"leaked transition");
            s.Stop();
            // Stop part way through. The HUD takeover must continue the
            // current ramp even if the old director has reset to time zero.
            s=b?Star(3):new Stage();if(!b)s.Start();
            s.Step(start-1,b?472:939);s.Step(start+span/2,b?479:945);
            Check(Paper()&&Near(GameObject.img.color.a,.5),"skipped frames");
            Shows.End(s.a);First.Pump();
            Check(Near(GameObject.img.color.a,.5)&&!GameObject.overlay.destroyed,"handoff restarted fade");
            for(int i=span/2+1;i<=span;i++){
                PumpFrames(1);
                Check(Paper()&&Near(GameObject.img.color.a,Smooth((double)i/span)),"partial return "+i);
            }
            PumpFrames(45);Check(GameObject.overlay.destroyed,"partial leak");s.Stop();
            s=b?Star(3):new Stage();if(!b)s.Start();
            s.Step(start-1,b?472:939);Shows.End(s.a);
            Check(GameObject.overlay.destroyed&&CanvasGroup.count==0,"premature exit curtain");s.Stop();
        }
    }
    static void T27(){
        foreach(bool b in new[]{false,true}){
            var s=b?Star(3):new Stage();if(!b)s.Start();
            s.Step(b?1880:756,b?630:960);Shows.End(s.a);
            var rig=s.m.src._camManager;
            Check(rig.returns==1,"missing native return");
            for(int i=0;i<6;i++){
                if(i<3)s.cam.transform.position=new Vector3(i,0,0);
                else if(i<5)s.cam.transform.rotation=Quaternion.Euler(0,0,i);
                else s.cam.fieldOfView=i+50;
                PumpFrames(1);Check(Near(GameObject.img.color.a,1),"unstable reveal");
            }
            rig._isZoomActorAloneV2DuelReturnActive=true;PumpFrames(2);
            rig._isZoomActorAloneV2DuelReturnActive=false;PumpFrames(1);
            Check(Near(GameObject.img.color.a,1),"busy return");
            rig.CamPivot_Shake.localPosition=new Vector3(.04f,0,0);
            s.cam.transform.position=new Vector3(2.04f,0,0);
            s.cam.transform.rotation=Quaternion.Euler(0,0,4.4f);
            s.cam.fieldOfView=55.20f;
            PumpFrames(1);
            int frames=12;float last=1;
            for(int i=1;i<frames;i++){
                PumpFrames(1);float alpha=GameObject.img.color.a;
                Check(Paper()&&alpha>0&&alpha<last&&Near(alpha,1-Smooth((double)i/frames)),"reveal duration "+i);last=alpha;
            }
            PumpFrames(1);Check(GameObject.overlay.destroyed,"reveal stuck");s.Stop();
            foreach(bool drifting in new[]{true,false}){
                var x=b?Star(3):new Stage();if(!b)x.Start();
                x.Step(b?1880:756,b?630:960);Shows.End(x.a);
                double start=Time.unscaledTimeAsDouble,limit=drifting?(b?.20:.22):.10;
                var pivot=x.m.src._camManager.CamPivot_Shake;
                pivot.localPosition=new Vector3(.08f,0,0);
                void Sample(double t){
                    if(drifting)x.cam.transform.position=new Vector3((float)t*1000,0,0);
                    Time.unscaledTimeAsDouble=start+t;First.Pump();
                }
                Sample(.04);Sample(.08);Sample(limit-.002);Sample(limit-.001);
                Check(GameObject.img.color.a==1,"premature reveal "+limit);
                Sample(limit);Sample(limit+1.0/60);
                Check(Near(GameObject.img.color.a,1-Smooth(1.0/frames))&&Near(pivot.localPosition.x,.08),
                    "return deadline or native shake "+limit);
                PumpFrames(frames);
                Check(GameObject.overlay.destroyed&&CanvasGroup.count==0&&Near(pivot.localPosition.x,.08),"shake limit");x.Stop();
            }
        }
    }
    static void T28(){
        const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.NonPublic|
            System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Instance;
        var current=typeof(First).GetField("current",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
        foreach(bool b in new[]{false,true}){
            var s=b?Star(1):new Stage();if(!b)s.Start();
            var r=current.GetValue(null);
            object Read(string name)=>r.GetType().GetField(name,flags).GetValue(r);
            Check(Read("mgr")==s.m&&Read("dir")==s.m.src.director&&Read("actor")==s.a&&(Read("star")!=null)==b,"voice reflection");
            s.Stop();Check(current.GetValue(null)==null,"stale voice run");
        }
    }
    static void T29(){
        const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static;
        var active=(System.Collections.IDictionary)typeof(Shows).GetField("active",flags).GetValue(null);
        var plans=(Dictionary<int,bool>)typeof(Shows).GetField("nextCombo",flags).GetValue(null);
        var s=new Stage();int id=s.a.GetInstanceID();
        var ring=new CharacterAppearanceMangController{Appearance=s.a};
        var row=ring.skillInfos[1];
        // Spend the introduction through the normal watcher, never calling Shows.End.
        s.Start();s.Step(20,20);s.Viewer.IsEnd=true;s.Step(21,21);
        Check(First.IsSpent&&!s.m.busy&&!active.Contains(id)&&s.a.Current==s.dash,"intro cleanup");
        int rings=0,marks=0;
        var prior=Shows.Info;
        Shows.Info=line=>{
            if(line.Contains("ring configuration "))rings++;
            if(line.Contains("presentation 0 | S"))marks++;
        };
        var draws=RandomNumberGenerator.draws=new Queue<int>();
        void Fresh(){s.a.view.SkillPresentationViewer=new BattleSkillViewer{unit=s.a.view};}
        void Restored(int original){
            Check(!active.Contains(id)&&s.a.Current==s.dash&&row.activeMangCount==original,"missing automatic restore");
        }
        object Launch(bool combo,int count){
            string name=combo?Shows.ComboName:Shows.DashName;
            Shows.OnRing(ring);
            var c=active[id];var t=c.GetType();
            object Field(string key)=>t.GetField(key,System.Reflection.BindingFlags.Public|
                System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(c);
            Check(s.a.view.SkillPresentationVersion==0&&Field("Viewer")==s.Viewer&&Field("Actor")==s.a&&
                !(bool)Field("Started")&&Field("Ring")==row&&plans[id]==combo,"viewer or pending pick "+count);
            Check(s.a.Current.name==name&&row.activeMangCount==(combo?1:2),"slot or ring "+count);
            Shows.OnMotion(s.a,MOTION_DETAIL.S7);
            Shows.OnRing(ring);Shows.OnMotion(s.a,MOTION_DETAIL.S7);First.Pump();
            Check(active[id]==c&&(bool)Field("Started")&&(int)Field("Version")==0&&!plans.ContainsKey(id)&&
                Shows.PlannedBranch(id)==name&&rings==count&&marks==count&&draws.Count==0,"duplicate or absent mark "+count);
            return c;
        }
        try{
            // Consume the draw reserved before the intro, then test both preview
            // and StagePulse cleanup when the next S7 also has version zero.
            Fresh();Launch(plans[id],1);
            for(int i=0;i<8;i++){
                s.Viewer.IsEnd=true;
                int original=i==0?2:i%2==1?1:2;
                if(i%2==1){First.Pump();Restored(original);}
                bool combo=i%2==1;
                draws.Enqueue(combo?0:1);
                string preview=Shows.PlannedBranch(id);
                Restored(original);
                Check(draws.Count==0&&plans[id]==combo&&preview==(combo?Shows.ComboName:Shows.DashName)&&
                    Shows.PlannedBranch(id)==preview,"preview was not redrawn exactly once "+i);
                row.activeMangCount=combo?2:1;
                Fresh();Launch(combo,i+2);
            }
            // Select must restore a previous combo itself if no preview or pulse
            // occurred, even if the old viewer did not yet flag IsEnd.
            var old=active[id];Fresh();draws.Enqueue(1);
            var dash=Launch(false,10);Check(old!=dash,"viewer replacement ignored");
            s.Viewer.IsEnd=true;Fresh();draws.Enqueue(0);
            var comboCast=Launch(true,11);Check(dash!=comboCast,"ended viewer reused");
            s.Viewer.IsCancel=true;First.Pump();Restored(2);
            foreach(string field in new[]{"Viewer","Actor"}){
                Fresh();draws.Enqueue(0);var c=Launch(true,marks+1);
                c.GetType().GetField(field,System.Reflection.BindingFlags.Instance|
                    System.Reflection.BindingFlags.NonPublic).SetValue(c,null);
                First.Pump();Restored(2);
            }
            Check(rings==13&&marks==13&&!plans.ContainsKey(id),"S7 lifecycle counts");
        }finally{RandomNumberGenerator.draws=null;Shows.Info=prior;First.Reset();Shows.Clear();}
    }
    static void T30(){
        foreach(bool b in new[]{false,true}){
            // Ignore the source, null, cancelled and ended presentations.
            var x=b?Star(3):new Stage();if(!b)x.Start();
            x.Step(b?1880:756,b?580:960);
            First.Interrupt(x.target);Shows.End(x.a);
            var v=x.target.view;
            First.Interrupt(null);First.Interrupt(x.a);
            v.SkillPresentationViewer=null;First.Interrupt(x.target);
            v.SkillPresentationViewer=new BattleSkillViewer{unit=v,IsCancel=true};First.Interrupt(x.target);
            v.SkillPresentationViewer=new BattleSkillViewer{unit=v,IsEnd=true};First.Interrupt(x.target);
            v.SkillPresentationViewer=x.Viewer;First.Interrupt(x.target);
            PumpFrames(6);
            Check(GameObject.img.color.a==1&&!GameObject.overlay.destroyed,"spurious interrupt");
            PumpFrames(1);Check(Near(GameObject.img.color.a,1-Smooth(1.0/12)),"normal reveal replaced");
            x.Stop();

            foreach(string phase in new[]{"condensing","returning","revealing"})
            foreach(string role in new[]{"enemy","ally","source","version","pulse"}){
                string label=$"interrupt B={b} {phase} {role}";
                var s=b?Star(3):new Stage();if(!b)s.Start();
                int peak=b?1880:756;
                bool partial=phase=="condensing";
                s.Step(partial?peak-(b?5:6):peak,b?586:960);
                if(!b||partial)Shows.End(s.a);
                if(phase=="revealing")PumpFrames(10);
                var go=GameObject.overlay;var radial=GameObject.mist.sprite;
                float alpha=GameObject.img.color.a,fog=GameObject.mist.color.a;
                Check(!s.m.busy&&!go.destroyed&&Near(alpha,partial?.5:phase=="returning"?1:1-Smooth(4.0/12)),
                    label+" start alpha="+alpha);
                var actor=role=="enemy"?s.target:role=="ally"?new CharacterAppearance(9):s.a;
                if(role=="enemy")actor.view.UnitDirection=DIRECTION.LEFT;
                if(role=="ally"){
                    actor.view.UnitDirection=DIRECTION.RIGHT;
                    // The presentation may be associated with another unit.
                    actor.view.SkillPresentationViewer.unit=s.target.view;
                }
                if(role=="source")actor.view.SkillPresentationViewer=new BattleSkillViewer{unit=actor.view};
                if(role=="version"||role=="pulse")actor.view.SkillPresentationVersion++;
                Time.timeScale=role=="enemy"?.5f:role=="ally"?2:1;
                if(role!="pulse")First.Interrupt(actor);
                First.Pump();
                Check(!go.destroyed&&GameObject.img.color.a==alpha&&GameObject.mist.color.a==fog,label+" flash");
                for(int i=1;i<6;i++){
                    First.Interrupt(actor);PumpFrames(1);
                    double remaining=1-Smooth(i/6.0);
                    Check(!go.destroyed&&Paper()&&Near(GameObject.img.color.a,alpha*remaining)&&
                        Near(GameObject.mist.color.a,fog*remaining),label+" frame "+i);
                }
                PumpFrames(1);
                Check(go.destroyed&&!go.activeSelf&&!GameObject.img.enabled&&!GameObject.mist.enabled&&
                    GameObject.img.color.a==0&&GameObject.mist.color.a==0&&radial.freed&&radial.texture.freed&&
                    CanvasGroup.count==0&&s.ad.stops==0,label+" final cleanup");
                s.Stop();
            }
        }
    }
    static void Cast943(Stage s,bool star){
        if(star)s.Star();else Shows.OnMotion(s.a,MOTION_DETAIL.S7);
    }
    static void BossTransitions(Stage s){
        var m=s.m;
        for(int n=0;n<2;n++){
            Check(m.isSetProduce&&m.CurrentProduceId=="boss"&&m.GetProduceScript()==m.boss&&!m.busy,
                  "lost boss segment "+n);
            m.SetProduce();
            m.GetProduceScript().PlayProduceOverride(n,false,null);
            Check(m.busy&&m.segment==n&&m.GetProduceScript()==m.boss,"wrong phase "+n);
            m.EndProduce(false,false);
        }
    }
    static void T35(){
        foreach(bool star in new[]{false,true})
        foreach(int timing in new[]{0,1,2}){
            var s=new Stage();var m=s.m;
            if(timing==0)m.Boss();
            if(timing==1)m.onPreload=m.Boss;
            First.Warm(s.a);
            if(!star)Shows.OnRing(new CharacterAppearanceMangController{Appearance=s.a});
            if(timing==2)m.Boss();
            Cast943(s,star);
            Check(m.writes==0&&m.ends==0&&!First.IsSpent&&s.a.Current!=s.intro,"borrowed idle boss");
            if(!star)Check(Shows.PlannedBranch(s.a.actor)==s.a.Current.name,"fallback preview mismatch");
            if(timing==0)Check(m.preloads==0,"preload when reserved");
            BossTransitions(s);s.Stop();
        }
    }
    static void T36(){
        foreach(bool star in new[]{false,true})
        foreach(int mode in new[]{0,1,2,3,4,5,6,7,8}){
            var s=new Stage();var m=s.m;
            string empty=mode%2==0?null:"";m._curObjPath=empty;m.isMainCam=true;
            if(mode==3)m.src.director.playableAsset=new TimelineAsset("wrong");
            if(mode==4)m.onSelect=()=>throw new Exception("failure after selection");
            if(mode==5)m.refuse=true;
            if(mode==8)m.onSelect=()=>{m._curProduceBase=null;throw new Exception("partial selection");};
            Cast943(s,star);
            Check(m.writes==1,"scene not selected");
            if(mode<3||mode==6||mode==7){
                Check(m.busy&&m.selected,"ordinary story disabled");
                if(mode==0)Shows.End(s.a);
                if(mode==1){s.Viewer.IsCancel=true;First.Watch();}
                if(mode==2)First.Reset();
                if(mode==6){m.busy=false;First.Watch();}
                if(mode==7){s.Viewer.IsEnd=true;First.Watch();}
            }
            Check(!m.busy&&!m.isSetProduce&&m.GetProduceScript()==null&&m._curObjPath==empty&&m.isMainCam,
                  "selection leaked "+star+" mode "+mode);
            m.Boss();BossTransitions(s);s.Stop();
        }
    }
    static void T37(){
        foreach(bool star in new[]{false,true})
        foreach(int mode in new[]{0,1,2,3}){
            var s=new Stage();var m=s.m;
            Cast943(s,star);Check(m.busy,"takeover setup");
            if(mode==0){m.Boss();m.busy=false;}
            if(mode==1)m.src.director.afterStop=()=>{m.Boss();m.busy=false;};
            if(mode==2){m.PlaybackVersion++;m.busy=false;}
            if(mode==3)m.PresentationVersion++;
            Shows.End(s.a);
            Check(m.ends==0&&m.fallback==0&&m.isSetProduce,"ended new owner");
            if(mode<2)BossTransitions(s);
            else Check(m.selected&&m.busy==(mode==3)&&m.src.director.stops==0&&s.cam!=null&&
                       m.src._camManager.returns==0,"same ID takeover");
            s.Stop();
        }
    }
    static void T38(){
        foreach(bool star in new[]{false,true}){
            var s=new Stage();s.m.selected=true;
            Cast943(s,star);Check(s.m.busy,"preselected 943 unavailable");
            Shows.End(s.a);
            Check(s.m.selected&&s.m.isSetProduce&&s.m.writes==0&&s.m.GetProduceScript()==s.m.src,"preselection lost");
            s.Stop();
            foreach(int mode in new[]{0,1,2,3,4}){
                s=new Stage();var m=s.m;
                if(mode==0)m._curObjPath="pending";
                if(mode==1)m._curProduceBase=m.boss;
                if(mode==2)m.IsPresentationActive=true;
                if(mode==3)m._storyProduceBase=m.boss;
                if(mode==4)m.onPreload=m.Boss;
                Cast943(s,star);
                Check(m.writes==0&&!m.busy&&!First.IsSpent,"partial or active selection");
                if(mode==4)BossTransitions(s);
                s.Stop();
            }
        }
    }
    public static int Main(string[] args){
        Action[] tests={T01,T02,T03,T04,T05,T06,T07,T08,T09,T10,T11,T12,T13,T14,T15,T16,T17,T18,T19,T20,T21,T22,T23,T24,T25,T26,T27,T28,T29,T30,T31,T32,T33,T34,T35,T36,T37,T38};
        for(int i=0;i<tests.Length;i++){
            string id="T"+(i+1).ToString("00");
            if(args.Length>0&&Array.IndexOf(args,id)<0)continue;
            try{tests[i]();Console.WriteLine("PASS "+id);}
            catch(Exception e){Console.Error.WriteLine("FAIL "+id+" "+e);return 1;}
        }
        return 0;
    }
}
