using System;
using System.Collections.Generic;
using System.Reflection;
using System.Linq;
using HarmonyLib;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using UnityEngine;
using UnityEngine.UI;
using BattleUI;
using BattleUI.BattleUnit.SkillInfoUI;
using BattleUI.Information;
using SlotList = Il2CppSystem.Collections.Generic.List<UnityEngine.UI.Image>;
using Box = UnitInformationSkillListData.SkillBoxData;

namespace CertainSinclair.UI220.Frames {
internal static class Coins {
    static int Palette(int id)=>Rules.Green(id)?(int)COIN_COLOR_TYPE.GREEN:0;
    static Sprite[,] sprites;
    static readonly Dictionary<IntPtr,Panel> panels=new();
    static readonly HashSet<int> reported=new();
    static Action<string> info, warn;
    static bool warned;
    static void Error(Exception e){if(!warned){warned=true;warn(e.Message);}}
    static int nextSearch;
    static bool Ready(){
        if(sprites!=null && sprites[(int)COIN_COLOR_TYPE.GREEN,0])return true;
        if(Time.frameCount<nextSearch)return false;
        nextSearch=Time.frameCount+30;
        var mgr=UISpriteDataManager._instance;
        if(mgr){
            var temp=new Sprite[4,6];
            bool ok=true;
            for(int p=0;p<4;p++)for(int s=0;s<(p==0?3:6);s++){
                temp[p,s]=mgr.GetCoinSprite((COIN_COLOR_TYPE)p,(COIN_UI_STATE)s);
                if(p==(int)COIN_COLOR_TYPE.GREEN && !temp[p,s])ok=false;
            }
            if(ok){sprites=temp;info("native GREEN palette ready");return true;}
        }
        return false;
    }
    static int State(Sprite s,SkillCoinSlotUI slot){
        if(!s)return -1;
        for(int p=0;p<4;p++)for(int i=0;i<6;i++)if(s==sprites[p,i])return i;
        if(!slot)return -1;
        var c=slot._config;
        if(c!=null){
            if(s==c._coinNotUse)return 0;
            if(s==c._coinBack)return 1;
            if(s==c._coinFront)return 2;
            if(s==c._coinBackBreak)return 4;
            if(s==c._coinFrontBreak)return 5;
        }
        return -1;
    }
    class Coin {
        internal Generation generation;
        internal Image im;
        internal Sprite before,applied,sourceAtReveal,baseImage;
        int state;
        internal void Clear(){
            if(im&&applied&&im.m_OverrideSprite==applied)
                im.overrideSprite=generation.current&&before&&baseImage==im.sprite?before:null;
            state=-1;
            im=null;before=applied=sourceAtReveal=baseImage=null;
        }
        internal void Paint(Image image,SkillCoinSlotUI slot,int color,int face){
            face=Rules.CoinFace(face);
            if(image!=im||!generation.current)Clear();
            if(!generation.current)return;
            if(!image||!image.isActiveAndEnabled){Clear();return;}
            im=image;
            var now=im.m_OverrideSprite;
            bool own=applied && now==applied;
            if(!own){if(baseImage!=im.sprite||now!=before)sourceAtReveal=null;before=now;applied=null;baseImage=im.sprite;}
            else if(baseImage!=im.sprite){before=null;baseImage=im.sprite;sourceAtReveal=null;}
            var src=before ? before : im.sprite;
            if(!src){Clear();return;}
            if(before && State(before,slot)<0){Clear();return;}
            if(face>=0){state=face;sourceAtReveal=src;}
            else if(sourceAtReveal==src)face=state;
            else {sourceAtReveal=null;face=State(src,slot);}
            if(face<0 && !slot && !before && src.name.IndexOf("coin",StringComparison.OrdinalIgnoreCase)>=0)face=0;
            if(face<0||face>5){Clear();return;}
            var target=sprites[color,face];
            if(!target||now==target||(!own&&target==src))return;
            im.overrideSprite=target;applied=target;
        }
    }
    class Panel {
        internal Generation generation;
        internal Behaviour ui;
        internal CoinUI combat;
        internal CoinWithEffectSlotListUI choice;
        internal SlotList icons;
        internal int skill;
        internal List<Coin> coins=new();
        internal void Restore(){foreach(var c in coins)c.Clear();}
        internal void Paint(int index=-1,int state=-1){
            if(!generation.current||!ui||!ui.isActiveAndEnabled){Restore();return;}
            if(!Ready()){Restore();return;}
            var slots=combat?combat._coinSlots:choice?choice._slots:null;
            int n=(combat||choice)?(slots?.Count??0):(icons?.Count??0);
            if(n<0||n>32)n=0;
            while(coins.Count<n)coins.Add(new Coin{generation=generation});
            for(int i=n;i<coins.Count;i++)coins[i].Clear();
            int visible=0;
            for(int i=0;i<n;i++){
                var slot=(combat||choice)?slots[i]:null;
                var image=(combat||choice)?slot?.img_coinImage:icons[i];
                if(!image||!image.isActiveAndEnabled){coins[i].Clear();continue;}
                if(!choice&&!combat&&!Rules.PreviewCoin(skill,visible)){coins[i].Clear();continue;}
                visible++;
                coins[i].Paint(image,slot,Palette(skill),i==index?state:choice?(int)choice.GetCoinState(i):-1);
            }
            if(visible>0&&reported.Add(skill))info($"Skill {skill}, palette {Palette(skill)}, {visible} visible coins");
        }
    }
    static int Id(CoinUI ui){
        var owner=ui?ui._skillAndCoinUI:null;
        return Live.Shown(owner);
    }
    static void Bind(Behaviour ui,int skill,SlotList icons=null,CoinUI combat=null,int ix=-1,int state=-1,CoinWithEffectSlotListUI choice=null){
        if(!ui||!Frames.Available(ui))return;
        var key=ui.Pointer;
        var g=Frames.Binding(ui);
        if(panels.TryGetValue(key,out var panel)&&(panel.skill!=skill||panel.generation!=g)){panel.Restore();panels.Remove(key);panel=null;}
        if(Palette(skill)==0)return;
        if(panel==null)panels[key]=panel=new Panel{generation=g,ui=ui,skill=skill,combat=combat};
        panel.icons=icons;panel.choice=choice;
        panel.Paint(ix,state);
    }
    static readonly List<IntPtr> expired=new();
    internal static void Release(IntPtr key){
        if(panels.Remove(key,out var panel))panel.Restore();
    }
    static void Opening(CoinUI __instance){
        try{Frames.CoinOpening(__instance);}catch(Exception e){Error(e);}
    }
    internal static void Sync(CoinUI ui,int skill){
        if(ui&&(panels.TryGetValue(ui.Pointer,out var panel)?panel.skill!=skill||!panel.generation.current:Rules.Green(skill)))
            Bind(ui,skill,null,ui);
    }
    internal static void SyncPreview(Behaviour ui,int skill,SlotList icons){
        if(!ui)return;
        if(panels.TryGetValue(ui.Pointer,out var panel)){
            if(panel.generation.current&&panel.skill==skill){panel.icons=icons;return;}
        }else if(!Rules.Green(skill))return;
        // Bind restores our previous override first, including every normal
        // yellow coin face, even when no second SetData was sent.
        Bind(ui,skill,icons);
    }
    internal static void Refresh(){
        if(panels.Count==0)return;
        expired.Clear();
        foreach(var pair in panels){
            var p=pair.Value;
            if(!Frames.Dirty(p.ui)&&(!p.combat||!Frames.Dirty(p.combat._skillAndCoinUI)))continue;
            try{
                if(!p.generation.current||!p.ui||(p.choice&&!p.choice.isActiveAndEnabled)||(p.combat&&Id(p.combat)!=p.skill)){expired.Add(pair.Key);p.Restore();}
                else p.Paint();
            }catch(Exception e){Error(e);}
        }
        foreach(var key in expired)panels.Remove(key);
    }
    static void Open(CoinUI __instance){
        try{Bind(__instance,0);Bind(__instance,Id(__instance),null,__instance);}catch(Exception e){Error(e);}
    }
    static void Reveal(CoinUI __instance,int __0,COIN_UI_STATE __1){
        try{Bind(__instance,Id(__instance),null,__instance,__0,(int)__1);}catch(Exception e){Error(e);}
    }
    static void Close(CoinUI __instance){try{Bind(__instance,0);}catch(Exception e){Error(e);}}
    static void Roll(SkillCoinSlotUI __instance){
        try{foreach(var p in panels.Values)if(p.combat)foreach(var c in p.coins)if(c.im==__instance.img_coinImage)c.sourceAtReveal=null;}catch(Exception e){Error(e);}
    }
    internal static void Slot(UnitInformationSkillSlot __instance,Box __0){
        try{Bind(__instance,__0?.skillModel?.GetID()??__0?.skillUIData?._id??0,__instance._coinUIList);}catch(Exception e){Error(e);}
    }
    internal static void Content(UnitInformationSkillContent __instance,Box __0){
        try{Bind(__instance,__0?.skillModel?.GetID()??__0?.skillUIData?._id??0,__instance._coinUIList);}catch(Exception e){Error(e);}
    }
    internal static void UpdateBox(UnitInformationUpdatedSkillBox __instance,Box __0){
        try{Bind(__instance,__0?.skillModel?.GetID()??__0?.skillUIData?._id??0,__instance._coinImgList);}catch(Exception e){Error(e);}
    }
    internal static void Updated(UnitInformationUpdatedSkillBox __instance,SkillModel __0){
        try{Bind(__instance,__0?.GetID()??0,__instance._coinImgList);}catch(Exception e){Error(e);}
    }
    internal static void Stop(){
        foreach(var p in panels.Values)try{p.Restore();}catch(Exception e){Error(e);}
        panels.Clear();sprites=null;reported.Clear();
    }
    internal static void Choice(PersonalityChoiceSelectedSkillUI __instance,SkillModel __0){
        try{var s=__instance._coinSlotListUI;if(s)Bind(s,__0?.GetID()??0,null,null,-1,-1,s);}
        catch(Exception e){Error(e);}
    }
    internal static void Start(Harmony h,Action<string> log,Action<string> warning){
        info=log;warn=warning;
        int installed=0;
        void Add(Type type,string name,int argc,string fn){
            try{
                var target=AccessTools.GetDeclaredMethods(type).Single(m=>m.Name==name&&m.GetParameters().Length==argc);
                h.Patch(target,prefix:fn==nameof(Open)?new HarmonyMethod(typeof(Coins),nameof(Opening)):null,
                    postfix:new HarmonyMethod(typeof(Coins),fn));installed++;
            }catch(Exception e){warn(type.Name+"."+name+" "+e.Message);}
        }
        Add(typeof(CoinUI),"SetAllCoinData",1,nameof(Open));
        Add(typeof(CoinUI),"UpdateCoinSlotResult",6,nameof(Reveal));
        Add(typeof(CoinUI),"CloseCoinSlots",0,nameof(Close));
        Add(typeof(SkillCoinSlotUI),"StartRolling",0,nameof(Roll));
        Add(typeof(SkillCoinSlotUI),"StartRolling",1,nameof(Roll));
        info($"11018 native green coins: {installed}/5 callbacks");
    }
}
}
