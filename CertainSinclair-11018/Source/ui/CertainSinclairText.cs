using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using ProjectMoon.CustomLocalization;
using BattleUI;
using BattleUI.Information;
using BattleUI.Passive;
using UnityEngine;
using TMPro;
using Limtochess;

[assembly:System.Reflection.AssemblyVersion("2.28.0.0")]
namespace CertainSinclair.UI220.Text {
    public sealed class TextTick:MonoBehaviour {
        public TextTick(IntPtr ptr):base(ptr){}
        public void LateUpdate()=>Chinese.Tick();
    }
    [BepInPlugin(Id,"Certain Sinclair - Chinese UI","2.28")]
    public sealed class Chinese:BasePlugin {
        const string Id="local.certainsinclair.text.11018";
        static readonly List<Action> restore=new();
        static readonly Dictionary<IntPtr,Caption> captions=new();
        static long generation;
        static bool ambiguousLogged,inlineLogged;
        static readonly List<IntPtr> expired=new();
        static Action<string> info,warn;
        static TextDataSet current;
        static bool enabled,running,applying;
        static float next,until;
        static string language;
        static Harmony hooks;
        static string lastError,reported;
        static void Error(Exception e){
            var m=e.GetBaseException().Message;
            if(m!=lastError){lastError=m;warn?.Invoke(m);}
        }
        sealed class Caption {
            internal TMP_Text text;
            internal string before,applied;
            internal long stamp;
            internal void Clear(){
                if(text&&Lease.Restore(stamp,generation,text.text,applied))text.text=before;
            }
        }
        static void Clear(TextMeshProUGUI label){
            if(label&&captions.Remove(label.Pointer,out var p))p.Clear();
        }
        static void Set(TMP_Text label,string value){
            if(!label||value==null||value==label.text)return;
            string original=label.text;
            if(captions.Remove(label.Pointer,out var prev)&&prev.text==label&&
               Lease.Restore(prev.stamp,generation,original,prev.applied))original=prev.before;
            captions[label.Pointer]=new Caption{text=label,before=original,applied=value,stamp=generation};
            label.text=value;
        }
        static void Undo(){
            for(int i=restore.Count-1;i>=0;i--)try{restore[i]();}catch(Exception e){Error(e);}
            restore.Clear();
            foreach(var line in captions.Values)try{line.Clear();}catch(Exception e){Error(e);}
            captions.Clear();generation++;Live.Reset();
        }
        static void Edit(Func<string> get,Action<string> put,string expected,string value){
            if(value==null||expected==value||get()!=expected)return;
            restore.Add(()=>{if(Lease.Own(get(),value))put(expected);});
            put(value);
        }
        static void Apply(TextDataSet d){
            if(!enabled||d==null||applying)return;
            applying=true;
            try{
                var unit=d._personalityList?.GetData("11018",false);
                if(unit!=null&&unit.id=="11018"&&unit.name==Rules.Name)
                    Edit(()=>unit.title,s=>unit.title=s,"醉手夜客",Rules.Title);
                foreach(var suffix in new[]{"normal","gacksung"}){
                    string id="11018_getCondition_"+suffix;
                    var row=d._illustGetConditionText?.GetData(id,false);
                    if(row==null||row.id!=id)continue;
                    var tail=suffix=="normal"?" 获得时":" 3阶段同步完成";
                    Edit(()=>row.content,s=>row.content=s,"醉手夜客 辛克莱"+tail,Rules.Full+tail);
                }
                for(int i=0;i<6;i++){
                    int id=1101801+i;
                    var x=d._skillList?.GetData(id.ToString(),false);
                    if(x==null||x.id!=id.ToString()||x.levelList==null)continue;
                    for(int j=0;j<x.levelList.Count;j++){
                        var row=x.levelList[j];
                        if(row==null|| (row.name!=Rules.Before[i]&&row.name!=Rules.After[i]))continue;
                        Edit(()=>row.name,s=>row.name=s,Rules.Before[i],Rules.After[i]);
                        Edit(()=>row.desc,s=>row.desc=s,row.desc,Rules.Description(id,row.desc));
                    }
                }
                foreach(var item in Rules.Passives){
                    string key=item.id.ToString();
                    var p=d._passiveList?.GetData(key,false);
                    if(p==null||p.id!=key||(p.name!=item.oldName&&p.name!=item.next))continue;
                    Edit(()=>p.name,s=>p.name=s,item.oldName,item.next);
                    Edit(()=>p.desc,s=>p.desc=s,p.desc,Rules.Passive(item.id,p.desc));
                }
                // Only 11018-exclusive statuses live in TextDataSet; shared SamjaeGeombeop stays UI-scoped, Paju untouched.
                foreach(var key in new[]{"DrunkAwakeningAlly","SipOfAlcoholAlly","Hoegwangbanjo"}){
                    var entry=Rules.Status[key];
                    var b=d._bufList?.GetData(key,false);
                    if(b!=null&&b.id==key){
                        Edit(()=>b.name,s=>b.name=s,entry.oldName,entry.next);
                        if(key=="Hoegwangbanjo")Edit(()=>b.desc,s=>b.desc=s,b.desc,Rules.StatusText(Rules.Identity,key,b.desc,true));
                    }
                    var k=d._keywordList?.GetData(key,false);
                    if(k!=null&&k.id==key){
                        Edit(()=>k.name,s=>k.name=s,entry.oldName,entry.next);
                        if(key=="Hoegwangbanjo")Edit(()=>k.desc,s=>k.desc=s,k.desc,Rules.StatusText(Rules.Identity,key,k.desc,true));
                    }
                }
                string tag=restore.Count>0?"applied:"+restore.Count:"waiting";
                if(reported!=tag){reported=tag;info?.Invoke("LLC_zh-CN | 11018 text localization ("+restore.Count+" edits)");}
            }finally{applying=false;}
        }
        static void LoadData(TextDataSet __instance){
            try{
                if(current!=null&&current.Pointer!=__instance.Pointer){Undo();reported=null;}
                current=__instance;next=0;until=Time.realtimeSinceStartup+45;
                Poll();
            }catch(Exception e){Error(e);}
        }
        static void Poll(){
            if(applying)return;
            var selected=CustomLocalizeManager.GetLastSelected();
            if(language!=selected){
                Undo();language=selected;reported=null;next=0;
                enabled=Rules.Chinese(selected);
            }
            float now=Time.realtimeSinceStartup;
            if(now<next)return;
            next=now+(now<until ? .4f:2f);
            if(enabled)Apply(current);
        }
        static void Buff(int owner,string key,TextMeshProUGUI title,TextMeshProUGUI desc){
            Clear(title);Clear(desc);
            if(!enabled||owner!=Rules.Identity||key==null)return;
            if(title)Set(title,Rules.StatusText(owner,key,title.text));
            if(desc)Set(desc,Rewrite(Rules.StatusText(owner,key,desc.text,true),owner));
        }
        static void Detail(UnitInformationBuffDetailBox __instance,BuffInfo __0){
            try{Buff(__0==null?0:Live.Owner(__0.GetOwnerInstanceID()),__0?.GetLocalizeID(),__instance.tmp_buffName,__instance.tmp_buffDescription);}catch(Exception e){Error(e);}
        }
        static void Icon(UnitInformationBuffIconUI __instance,BuffInfo __0){
            try{Buff(__0==null?0:Live.Owner(__0.GetOwnerInstanceID()),__0?.GetLocalizeID(),__instance.tmp_name,__instance.tmp_desc);}catch(Exception e){Error(e);}
        }
        static void Tooltip(BufKeywordUI __instance,BuffKeywordUIData __0){
            try{
                string key=Rules.StatusKey(__0?.name,__instance.tmp_bufName?.text);
                Buff(Live.TooltipOwner(__instance,__0,key),key,__instance.tmp_bufName,__instance.tmp_bufDesc);
            }catch(Exception e){Error(e);}
        }
        static string Rewrite(string source,int owner){
            var text=Rules.Inline(source,owner,out bool ambiguous);
            if(ambiguous&&!ambiguousLogged){ambiguousLogged=true;info("11018 inline SipOfAlcoholJin without ally context, kept native");}
            if(source!=text&&!inlineLogged){inlineLogged=true;info("11018 inline native TMP sprite names applied");}
            return text;
        }
        static void Body(TextMeshProUGUI tmp,int owner,int skill=0){
            if(!tmp||!running)return;
            if(!enabled||owner!=Rules.Identity){Clear(tmp);return;}
            string source=tmp.text;
            if(captions.TryGetValue(tmp.Pointer,out var old)){
                if(old.text==tmp&&Lease.Restore(old.stamp,generation,source,old.applied))source=old.before;
                else captions.Remove(tmp.Pointer);
            }
            string next=Rewrite(Rules.Description(skill,source),owner);
            if(next==source)Clear(tmp);
            else Set(tmp,next);
        }
        // End each old TMP lease while the previous binding is still current.
        // A second binding may emit exactly the same string in a different host.
        static void ReleaseLabels(Behaviour __instance){
            try{
                switch(__instance){
                    case UnitInformationPassiveTabContent tab:
                        var entries=tab._passiveBoxList;
                        if(entries!=null)for(int i=0;i<entries.Count;i++)Clear(entries[i]?.tmp_passiveInfo);
                        break;
                    case PassiveDetailUI passive:Clear(passive._description);break;
                    case PassiveUIManager manager:Clear(manager._passiveUITooltip?._descText);break;
                    case UnitInformationSkillContent content:Clear(content.tmp_skillDesc);break;
                    case SkillInfoCoinTextSlot line:Clear(line.tmp_content);break;
                    case Targetting_CoinInfo coin:Clear(coin._infoText);break;
                    case TargettingDetail target:
                        var detail=target._skillDetail;
                        Clear(detail?._tmp_NormalInfoText);
                        var boxes=detail?._coinInfoTmpBoxes;
                        if(boxes!=null)for(int i=0;i<boxes.Count;i++)Clear(boxes[i]?.tmp_content);
                        break;
                    case SkillInfo_CoinDetail list:
                        Clear(list._skillInfo_Normal?._infoText);
                        var rows=list._skillCoinInfoList;
                        if(rows!=null)for(int i=0;i<rows.Count;i++)Clear(rows[i]?._infoText);
                        break;
                    case UnitInformationBuffDetailBox box:Clear(box.tmp_buffName);Clear(box.tmp_buffDescription);break;
                    case UnitInformationBuffIconUI icon:Clear(icon.tmp_name);Clear(icon.tmp_desc);break;
                    case BufKeywordUI tip:Clear(tip.tmp_bufName);Clear(tip.tmp_bufDesc);break;
                }
            }catch(Exception e){Error(e);}
        }
        static void PassiveBody(TextMeshProUGUI tmp,int id){
            if(!Rules.PassiveId(id))return;
            // Passive IDs overlap skill IDs. Only rewrite sprite names in rendered text.
            Body(tmp,Rules.Identity);
        }
        static void PassiveTab(UnitInformationPassiveTabContent __instance){
            try{
                if(!running||!enabled||!__instance._isPersonalityPassive)return;
                var manager=__instance._getDataManager?.Invoke();
                if(manager?.GetUnitId()!=Rules.Identity)return;
                var data=manager._skillListData;
                var boxes=__instance._passiveBoxList;
                if(data==null||boxes==null)return;
                // Support and ordinary lists can share indices. Match the visible
                // name against this unit's actual non-EGO models, never by index alone.
                var ids=new HashSet<int>();
                void Collect(Il2CppSystem.Collections.Generic.List<UnitInformationSkillListData.PassiveBoxData> rows){
                    if(rows==null)return;
                    for(int i=0;i<rows.Count;i++){
                        var row=rows[i];
                        if(row==null||row.isEgoPassive)continue;
                        int id=row.passiveData?._classInfo?.id??0;
                        if(Rules.PassiveId(id))ids.Add(id);
                    }
                }
                Collect(data._passiveDataList);Collect(data._supporterPassive);
                for(int i=0;i<boxes.Count;i++){
                    var box=boxes[i];
                    if(!box||box._isEgoPassive||!box._isPersonalityPassive)continue;
                    var name=box._passiveNameUI?.tmp_skillName?.text;
                    foreach(int id in ids)if(Rules.PassiveTitle(id,name)){
                        PassiveBody(box.tmp_passiveInfo,id);
                        break;
                    }
                }
            }catch(Exception e){Error(e);}
        }
        static void PassiveDetail(PassiveDetailUI __instance,PassiveUIData __0){
            try{
                int id=__0?._passiveModel?._classInfo?.id??__0?._supportPassiveModel?._classInfo?.id??0;
                PassiveBody(__instance._description,id);
            }catch(Exception e){Error(e);}
        }
        static void PassiveTip(PassiveUIManager __instance,PassiveModel __0){
            try{PassiveBody(__instance._passiveUITooltip?._descText,__0?._classInfo?.id??0);}catch(Exception e){Error(e);}
        }
        static void SupportTip(PassiveUIManager __instance,SupporterPassiveModel __0){
            try{PassiveBody(__instance._passiveUITooltip?._descText,__0?._classInfo?.id??0);}catch(Exception e){Error(e);}
        }
        static void SkillDetail(UnitInformationSkillContent __instance,SkillModel __0){
            try{
                int id=__0?.GetID()??0;
                Body(__instance.tmp_skillDesc,Rules.Skill(id)?Rules.Identity:-1,id);
            }catch(Exception e){Error(e);}
        }
        static void Coin(Targetting_CoinInfo __instance){
            try{Body(__instance._infoText,Live.DetailOwner(__instance));}catch(Exception e){Error(e);}
        }
        static void CoinSlot(SkillInfoCoinTextSlot __instance){
            try{Body(__instance.tmp_content,Live.DetailOwner(__instance));}catch(Exception e){Error(e);}
        }
        static int Host(UnitSinModel sin,BattleActionModel action=null){
            var model=action?._model??sin?._model;
            return Rules.DetailBinding(model?.GetOriginUnitID()??0,action?._skill?.GetID()??sin?._skillId??0,true,false);
        }
        static void Target(TargettingDetail ui,UnitSinModel sin,BattleActionModel action=null){
            try{
                Live.BindDetail(ui,sin,action);
                var detail=ui._skillDetail;
                if(!detail)return;
                int owner=Host(sin,action);
                Body(detail._tmp_NormalInfoText,owner);
                var list=detail._coinInfoTmpBoxes;
                if(list!=null)for(int i=0;i<list.Count;i++)Body(list[i]?.tmp_content,owner);
            }catch(Exception e){Error(e);}
        }
        static void TargetAction(TargettingDetail __instance,BattleActionModel __0)=>Target(__instance,__0?._sin,__0);
        static void TargetSin(TargettingDetail __instance,UnitSinModel __0)=>Target(__instance,__0);
        static void Details(SkillInfo_CoinDetail __instance,UnitSinModel __0){
            try{
                Live.BindDetail(__instance,__0);
                int owner=Host(__0);
                Body(__instance._skillInfo_Normal?._infoText,owner);
                var list=__instance._skillCoinInfoList;
                if(list!=null)for(int i=0;i<list.Count;i++)Body(list[i]?._infoText,owner);
            }catch(Exception e){Error(e);}
        }
        // LimtoDisplayNames.Personality and PersonalityTitle read the normal
        // text dataset, but catalog fallback strings can predate localization.
        // Observe only the specific labels after binding, never a string result.
        static void Display(TMP_Text label,int id){
            if(!label)return;
            if(!enabled||id!=Rules.Identity){
                if(captions.Remove(label.Pointer,out var old))old.Clear();
                return;
            }
            Set(label,Rules.Display225(id,label.text));
        }
        static void LimtoCard(LimtoUIPersonalityCard __instance){
            try{Display(__instance._nameText,__instance.Data.personalityId);}catch(Exception e){Error(e);}
        }
        static void LimtoStart(LimtoUIStartPersonalityRow __instance){
            try{Display(__instance._nameText,__instance._personalityId);}catch(Exception e){Error(e);}
        }
        static void LimtoIdentity(LimtoUIIdentityCard __instance,LimtoBriefingUnit __0){
            try{Display(__instance._nameText,__0?.Slot?.personalityId??0);}catch(Exception e){Error(e);}
        }
        static void LimtoSync(LimtoUIIdentityCard __instance,LimtoScenarioSinner __0){
            try{Display(__instance._identityText,__0?.personalityId??0);}catch(Exception e){Error(e);}
        }
        static void LimtoResult(LimtoUIResultIdentityCard __instance,LimtoScenarioSinner __0){
            try{Display(__instance._identityText,__0?.personalityId??0);}catch(Exception e){Error(e);}
        }
        internal static void Tick(){
            if(!running)return;
            try{
                Poll();
                if(!enabled)return;
                Live.PruneDetails();
                expired.Clear();
                foreach(var p in captions)if(!p.Value.text)expired.Add(p.Key);
                foreach(var k in expired)captions.Remove(k);
            }catch(Exception e){Error(e);}
        }
        public override void Load(){
            info=s=>Log.LogInfo(s);
            warn=s=>Log.LogWarning(s);
            hooks=new Harmony(Id);running=true;
            try{Poll();}catch(Exception e){Error(e);}
            void Hook(Type type,string method,string callback,params Type[] signature){
                try{
                    var m=AccessTools.DeclaredMethod(type,method,signature.Length==0?null:signature)??throw new MissingMethodException(type.Name,method);
                    var pre=type==typeof(TextDataSet)||type.Namespace=="Limtochess"?null:new HarmonyMethod(typeof(Chinese),nameof(ReleaseLabels)){priority=Priority.First};
                    hooks.Patch(m,prefix:pre,postfix:new HarmonyMethod(typeof(Chinese),callback){priority=Priority.Last});
                }catch(Exception e){Error(e);}
            }
            foreach(var m in new[]{"LoadLocal","LoadRemote","ReturnLoaded"})Hook(typeof(TextDataSet),m,nameof(LoadData));
            Hook(typeof(Targetting_CoinInfo),"SetData",nameof(Coin));
            Hook(typeof(SkillInfoCoinTextSlot),"SetText",nameof(CoinSlot));
            Hook(typeof(TargettingDetail),"SetData",nameof(TargetAction),typeof(BattleActionModel),typeof(SinActionModel),typeof(bool));
            Hook(typeof(TargettingDetail),"SetData",nameof(TargetSin),typeof(UnitSinModel),typeof(SinActionModel),typeof(bool));
            Hook(typeof(SkillInfo_CoinDetail),"SetSkillCoinInfoDetail",nameof(Details));
            Hook(typeof(UnitInformationBuffDetailBox),"SetData",nameof(Detail));
            Hook(typeof(UnitInformationBuffIconUI),"SetData",nameof(Icon));
            Hook(typeof(BufKeywordUI),"SetData",nameof(Tooltip));
            Hook(typeof(UnitInformationSkillContent),"SetSkillDescription",nameof(SkillDetail));
            Hook(typeof(UnitInformationPassiveTabContent),"SetData",nameof(PassiveTab),typeof(UnitInformation.Tab.TAB_TYPE),typeof(bool));
            Hook(typeof(PassiveDetailUI),"SetDetailData",nameof(PassiveDetail),typeof(PassiveUIData));
            Hook(typeof(PassiveUIManager),"SetTooltip",nameof(PassiveTip),typeof(PassiveModel),typeof(int));
            Hook(typeof(PassiveUIManager),"SetTooltip",nameof(SupportTip),typeof(SupporterPassiveModel),typeof(int));
            Hook(typeof(LimtoUIPersonalityCard),"ApplyVisualState",nameof(LimtoCard));
            Hook(typeof(LimtoUIStartPersonalityRow),"Finish",nameof(LimtoStart),typeof(bool),typeof(bool));
            Hook(typeof(LimtoUIIdentityCard),"Set",nameof(LimtoIdentity),typeof(LimtoBriefingUnit),typeof(bool));
            Hook(typeof(LimtoUIIdentityCard),"SetSyncTarget",nameof(LimtoSync),typeof(LimtoScenarioSinner),typeof(string),typeof(string),typeof(bool),typeof(bool));
            Hook(typeof(LimtoUIResultIdentityCard),"Set",nameof(LimtoResult),typeof(LimtoScenarioSinner),typeof(int),typeof(bool),typeof(int),typeof(int));
            AddComponent<TextTick>();
        }
        public override bool Unload(){
            running=false;enabled=false;language=null;
            try{hooks?.UnpatchSelf();}finally{Undo();current=null;}
            return true;
        }
    }
}
