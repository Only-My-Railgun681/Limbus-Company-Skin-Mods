using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using BattleUI.Information;
using HarmonyLib;
using Il2CppInterop.Runtime;
using UnityEngine;
using UnityEngine.UI;
using Limtochess;

[assembly:System.Reflection.AssemblyVersion("2.28.0.0")]
namespace CertainSinclair.UI220.Cards {
    public sealed class CardTick:MonoBehaviour {
        public CardTick(IntPtr p):base(p){}
        public void LateUpdate()=>Portraits.BeforeCanvas();
    }
    [BepInPlugin(Id,"Certain Sinclair - Cut-in and skin preview","2.28")]
    public sealed class Portraits:BasePlugin {
        const string Id="local.certainsinclair.cards.11018";
        static Harmony patches;
        static readonly CutSwap<Vector4> cut=new();
        static readonly Dictionary<IntPtr,Preview> tracked=new();
        static readonly List<IntPtr> expired=new();
        static readonly HashSet<string> reported=new();
        static Action<string> info,warning;
        static Canvas.WillRenderCanvases beforeCanvas;
        static bool running,refreshing;
        static void Problem(Exception e){
            string s=e.GetBaseException().Message;
            if(reported.Add(s))warning?.Invoke(s);
        }
        static void Hit(string key){
            if(reported.Add(key))info?.Invoke("11018 framing applied to "+key);
        }

        sealed class CutMaterial:ICutMaterial<Vector4> {
            readonly Material mat;
            const string Picture="Tex_Charator",Position="CharatorTexOffset",Zoom="_Illust_CloseUp";
            internal CutMaterial(Material material){mat=material;}
            public bool Ready=>mat&&mat.HasProperty(Picture)&&mat.HasProperty(Position)&&mat.HasProperty(Zoom);
            internal Texture Texture=>mat.GetTexture(Picture);
            public Vector4 Offset {
                get=>mat.GetVector(Position);
                set=>mat.SetVector(Position,value);
            }
            public float CloseUp {
                get=>mat.GetFloat(Zoom);
                set=>mat.SetFloat(Zoom,value);
            }
        }

        static void CutReady(BattleCutSceneController __instance,BattleUnitModel __1,bool __result){
            if(!running)return;
            try{
                // Only consult the previous lease here. Foreign/failed calls never
                // access the new controller's scene or its material.
                cut.Restore();
                if(!__result||!__instance||__1==null||
                   !CardRules.Eligible(__result,__1.Faction==UNIT_FACTION.PLAYER,__1.GetUnitOrSkinID()))return;
                ApplyCut(__instance._cutSceneRect_3Skill);
            }catch(Exception e){Problem(e);}
        }
        static void ApplyCut(BattleCutSceneBase scene){
            if(!scene)return;
            var target=new CutMaterial(scene.cutSceneMaterial);
            if(!target.Ready)return;
            var source=target.Texture;
            if(!source||!CardRules.NativeCut(source.name))return;
            if(cut.Apply(target,new Vector4(-0.02f,0.21f,0f,0f),0.96f))Hit("3Skill / "+source.name);
        }

        // OnSkillViewStart captures the actual material for each viewer. Apply
        // before Capture, never fight Matches/ApplyTo from RestoreCutsceneMaterial.
        // OnFixedUpdate only reapplies the presentation options.
        static void CaptureCut(BattleSkillViewer __0){
            try{
                if(!running||!Battle225.Limto)return;
                cut.Restore();
                if(__0==null||__0.IsEnd||__0.IsCancel)return;
                var view=__0.GetSkillActor();
                var m=view?.unitModel;
                if(m==null||!CardRules.Eligible(true,m.Faction==UNIT_FACTION.PLAYER,m.GetUnitOrSkinID()))return;
                var scene=LimtoFeature_Skill3View.GetCutscene3Skill();
                if(scene&&LimtoFeature_Skill3View.IsCutsceneReady(scene))ApplyCut(scene);
            }catch(Exception e){Problem(e);}
        }
        static void ReleaseCut(){
            try{cut.Restore();}catch(Exception e){Problem(e);}
        }
        static void HookCut(){
            var method=AccessTools.DeclaredMethod(typeof(BattleCutSceneController),"SetCutScene_3Skill_Init",
                new[]{typeof(BattleSkillViewer),typeof(BattleUnitModel),typeof(CUTSCENE_TYPE)});
            if(method==null||method.IsStatic||method.IsVirtual||method.ReturnType!=typeof(bool))
                throw new MissingMethodException("SetCutScene_3Skill_Init");
            patches=new Harmony(Id);
            patches.Patch(method,postfix:new HarmonyMethod(typeof(Portraits),nameof(CutReady)){
                after=new[]{"local.certainsinclair.showcase.11018"}
            });
            patches.Patch(AccessTools.DeclaredMethod(typeof(LimtoFeature_Skill3View),"OnSkillViewStart",
                new[]{typeof(BattleSkillViewer)}),prefix:new HarmonyMethod(typeof(Portraits),nameof(CaptureCut)));
            patches.Patch(AccessTools.DeclaredMethod(typeof(StageController),"EndStage",Type.EmptyTypes),
                prefix:new HarmonyMethod(typeof(Portraits),nameof(ReleaseCut)));
            info("11018 3Skill material Postfix ready");
        }

        // SkinPreview10 is shared. Inspect only queued SD sprites and follow
        // their own parent widgets. Never enumerate the scene or price icons.
        static T Parent<T>(Image image) where T:Behaviour =>
            image.GetComponentInParent(Il2CppType.Of<T>())?.TryCast<T>();

        static Behaviour Owner(Image image){
            var confirm=Parent<MainUI.SkinCraftPurchaseConfirmPopup>(image);
            if(!confirm){
                var purchase=Parent<MainUI.SkinCraftPurchasePopup>(image);
                if(purchase)confirm=purchase._confirmPopup;
            }
            if(confirm)return confirm._skinItem&&confirm._skinItem._skinImage==image?confirm:null;
            var skin=Parent<MainUI.FormationSwitchableSkinView>(image);
            if(skin&&skin._skinSDImage==image)return skin;
            var item=Parent<MainUI.SkinListViewItem>(image);
            if(item&&item._skinImage==image)return item;
            var team=Parent<MainUI.FormationPersonalityUI>(image);
            if(team&&team.img_skin==image)return team;
            var friend=Parent<MainUI.FormationSwitchableSupporterPersonalityUIScrollViewItem>(image);
            return friend&&friend._skinImage==image?friend:null;
        }
        sealed class Preview {
            internal readonly Image image;
            internal readonly Behaviour host;
            internal readonly SkinSwap swap;
            internal Preview(Image view,Behaviour owner){
                image=view;host=owner;swap=new SkinSwap(view);
            }
            int Selected(){
                if(host is MainUI.FormationSwitchableSkinView skin&&skin._skinSDImage==image&&
                   skin._skinSdArea&&skin._skinSdArea.activeInHierarchy&&
                   image.transform.IsChildOf(skin._skinSdArea.transform))
                    return skin._currentSelectSkin?.SkinId??0;
                if(host is MainUI.SkinListViewItem item&&item._skinImage==image)
                    return item._skinData?.SkinId??0;
                if(host is MainUI.FormationPersonalityUI team&&team.img_skin==image&&team.HasSkin)
                    return team.FriendSupport?.GetSkinId()??team.Info?.GetSkinId()??0;
                if(host is MainUI.FormationSwitchableSupporterPersonalityUIScrollViewItem friend&&
                   friend._skinImage==image&&friend.HasSkin)
                    return friend.Data?.GetSkinId()??0;
                if(host is MainUI.SkinCraftPurchaseConfirmPopup confirm&&confirm._skinItem&&
                   confirm._skinItem._skinImage==image)
                    return confirm._skinData?.SkinId??0;
                return 0;
            }
            internal bool Refresh(){
                if(!image||!image.isActiveAndEnabled||!host||!host.isActiveAndEnabled||
                   !image.gameObject.scene.isLoaded||!image.transform.IsChildOf(host.transform))return false;
                var src=image.sprite;
                if(!src||src.name!="11018")return false;
                var key=CardRules.SkinPreview(src.name,Selected(),true);
                if(key==null){
                    // The sprite may precede the skin data in a pooled row.
                    swap.Undo();
                    return true;
                }
                return swap.Apply(Images.FileArt(key));
            }
        }
        static void CollectPreviews(){
            var queue=CanvasUpdateRegistry.s_Instance?.m_GraphicRebuildQueue;
            var items=queue?.m_List;
            if(items==null)return;
            int count=Math.Min(queue.m_EnabledObjectCount,items.Count);
            for(int i=0;i<count;i++){
                var img=items[i]?.TryCast<Image>();
                if(!img)continue;
                var src=img.sprite;
                if(!src||src.name!="11018")continue;
                var owner=Owner(img);
                if(tracked.TryGetValue(img.Pointer,out var old)){
                    if(old.image==img&&old.host==owner)continue;
                    tracked.Remove(img.Pointer);
                    old.swap.Undo();
                }
                if(owner)tracked[img.Pointer]=new Preview(img,owner);
            }
        }
        internal static void BeforeCanvas(){
            if(!running||refreshing)return;
            refreshing=true;
            try{
                var registry=CanvasUpdateRegistry.s_Instance;
                if(registry==null||registry.m_PerformingGraphicUpdate||registry.m_PerformingLayoutUpdate)return;
                try{CollectPreviews();}catch(Exception e){Problem(e);}
                expired.Clear();
                foreach(var pair in tracked){
                    try{if(pair.Value.Refresh())continue;}catch(Exception e){Problem(e);}
                    expired.Add(pair.Key);
                }
                foreach(var id in expired)if(tracked.Remove(id,out var item))
                    try{item.swap.Undo();}catch(Exception e){Problem(e);}
            }catch(Exception e){Problem(e);}
            finally{refreshing=false;}
        }
        public override void Load(){
            info=s=>Log.LogInfo(s);warning=s=>Log.LogWarning(s);Images.Warn=warning;
            running=true;
            try{
                beforeCanvas=(Action)BeforeCanvas;
                Canvas.add_preWillRenderCanvases(beforeCanvas);
            }catch(Exception e){beforeCanvas=null;Problem(e);AddComponent<CardTick>();}
            try{HookCut();}catch(Exception e){Problem(e);}
            info("11018 native cut-in framing and SD skin previews");
        }
        public override bool Unload(){
            running=false;
            try{patches?.UnpatchSelf();}catch(Exception e){Problem(e);}
            patches=null;
            try{cut.Restore();}catch(Exception e){Problem(e);}
            if(beforeCanvas!=null)try{Canvas.remove_preWillRenderCanvases(beforeCanvas);}catch(Exception e){Problem(e);}
            beforeCanvas=null;
            foreach(var view in tracked.Values)try{view.swap.Undo();}catch(Exception e){Problem(e);}
            tracked.Clear();expired.Clear();reported.Clear();Images.Shutdown();
            return true;
        }
    }
}
