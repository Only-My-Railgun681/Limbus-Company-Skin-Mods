using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Il2CppInterop.Runtime;
using SD;
using BattleUI;
using UnityEngine;
using BattleUI.Information;
using Combat=BattleUI.BattleUnit.SkillInfoUI.SkillAndCoinUI;

namespace CertainSinclair.UI220 {
    // The cast owner stays in CoinShowcase. Never pick, mark, consume or replay a skill here.
    internal static class Live {
        const BindingFlags All=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance;
        static FieldInfo active,started,version,pick,intro;
        static Func<int,string> planned;
        static float next;
        static BattleUnitView fighter;
        static int lookupFrame=-1,sampleFrame=-1;
        static BattleActionModel playing;
        static int viewerId,duelId;
        static Visual duel,viewerRecord;
        internal static void Reset(){
            fighter=null;playing=null;lookupFrame=sampleFrame=-1;
            Command.Clear();bannerSkills.Clear();evadeModels.Clear();extra.Clear();detailHosts.Clear();
        }
        static void ResolveShows(){
            if(active!=null||Time.realtimeSinceStartup<next)return;
            next=Time.realtimeSinceStartup+.5f;
            foreach(var asm in AppDomain.CurrentDomain.GetAssemblies()){
                if(asm.IsDynamic||asm.GetName().Name!="CoinShowcase")continue;
                var type=asm.GetType("CertainSinclair.Shows",false);
                var entry=type?.GetNestedType("Cast",All);
                if(entry==null)continue;
                started=entry.GetField("Started",All);
                version=entry.GetField("Version",All);
                pick=entry.GetField("Pick",All);
                intro=entry.GetField("Intro",All);
                if(started==null||version==null||pick==null||intro==null)continue;
                active=type.GetField("active",All);
                if(active==null)continue;
                planned=null;
                try{
                    var method=type.GetMethod("PlannedBranch",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic,
                        null,new[]{typeof(int)},null);
                    if(method?.ReturnType==typeof(string))planned=method.CreateDelegate<Func<int,string>>();
                }catch{} // Older versions still supply the live cast.
                break;
            }
        }
        static Form PlannedBranch(int actor){
            try{ResolveShows();return Rules.Planned(Rules.S7,actor,planned);}
            catch{return Form.Unknown;}
        }
        internal static Form FieldForm(int skill){
            if(skill!=Rules.S7||!Battle225.Limto)return Form.Unknown;
            var v=Fighter;
            if(!v||!v.Appearance||!Battle225.Original(v.Appearance,v))return Form.Unknown;
            return PlannedBranch(v.Appearance.GetInstanceID());
        }
        static object Cast(int actor){
            try{
                ResolveShows();
                return (active?.GetValue(null) as IDictionary)?[actor];
            }catch{active=null;next=Time.realtimeSinceStartup+.5f;return null;}
        }
        internal static int Owner(int instance){
            try{
                var m=BattleObjectManager._instance;
                var unit=m?m.GetView(instance):null;
                if(unit&&unit.InstanceID==instance&&unit.unitModel!=null)
                    return unit.unitModel.GetOriginUnitID();
            }catch{}
            return 0;
        }
        // Never instantiate a battle manager from a menu. A view pointer is only
        // useful while the active manager still resolves this identity.
        internal static BattleUnitView Fighter{
            get{
                int frame=Time.frameCount;
                if(frame==lookupFrame)return fighter;
                lookupFrame=frame;
                try{
                    var manager=BattleObjectManager._instance;
                    var view=manager&&manager.gameObject.activeInHierarchy?manager.GetViewByUnitID(Rules.Identity):null;
                    if(!view||view.unitModel?.GetOriginUnitID()!=Rules.Identity)view=null;
                    if(view&&fighter&&fighter!=view)Command.Clear();
                    fighter=view;
                }catch{fighter=null;}
                return fighter;
            }
        }
        internal static Combat Banner{
            get{
                var view=Fighter;
                var manager=view?view._uiManager:null;
                var group=manager?manager._unitSkillInfoUI:null;
                return group&&group._isOpen?group._skillParryingUI:null;
            }
        }
        static readonly Dictionary<IntPtr,(Combat ui,int instance)> extra=new();
        internal static void Extra(Combat ui,int instance){
            if(ui)extra[ui.Pointer]=(ui,instance);
        }
        internal static bool IsOurs(Combat ui){
            if(!ui||ui._personalityId>0&&ui._personalityId!=Rules.Identity)return false;
            var view=Fighter;
            if(!view)return false;
            if(ui._ownerUnitId>0&&ui._ownerUnitId!=Rules.Identity&&ui._ownerUnitId!=view.InstanceID)return false;
            if(extra.TryGetValue(ui.Pointer,out var alt)&&alt.ui==ui&&alt.instance>0)return alt.instance==view.InstanceID;
            return ui._personalityId==Rules.Identity||ui._ownerUnitId==Rules.Identity||view.InstanceID==ui._ownerUnitId||Banner==ui;
        }
        internal static bool Eligible(UnitSinModel sin,BattleActionModel action,bool isEgo=false){
            var owner=sin?._model??action?._model;
            if(owner==null||owner.GetOriginUnitID()!=Rules.Identity)return false;
            int id=action?._skill?.GetID()??sin?._skillId??0;
            var slot=action?._sinAction;
            if(slot!=null&&slot._unitModel?.Pointer!=owner.Pointer)return false;
            if(action!=null&&sin!=null&&id!=sin._skillId&&!(Rules.ThirdFamily(id)&&Rules.ThirdFamily(sin._skillId)))return false;
            return Rules.Drawable(id,isEgo,sin==null||sin._sinoption==SIN_OPTION.Normal,sin?._egomodel!=null,
                action!=null&&(action._model?.Pointer!=owner.Pointer||sin!=null&&action._sin?.Pointer!=sin.Pointer)||
                sin!=null&&Rules.Tier(sin._skillId)==0);
        }
        internal static Fingerprint Identity(Behaviour host,Component image,UnitSinModel sin,BattleActionModel action,
                                             SkillModel model=null,int skill=0,bool isEgo=false){
            model??=action?._skill;
            return new Fingerprint(host?host.Pointer:IntPtr.Zero,image?image.Pointer:IntPtr.Zero,
                (sin?._model??action?._model)?.InstanceID??0,sin?.Pointer??IntPtr.Zero,(int)(sin?._sinoption??SIN_OPTION.Normal),
                sin?._egomodel?.Pointer??IntPtr.Zero,action?.Pointer??IntPtr.Zero,action?.ActionInstanceID??0,
                action?._sinAction?.InstanceID??0,model?.Pointer??IntPtr.Zero,model?.GetID()??sin?._skillId??skill,isEgo);
        }
        // Read only the already-bound model. GetSkillID on BattleActionModel
        // can construct a missing SkillModel during a handoff.
        internal static BattleActionModel Action(BattleActionModel bound,UnitSinModel sin){
            var source=sin??bound?._sin;
            var action=bound??source?._currentAction;
            if(source!=null&&action?._sin?.Pointer!=source.Pointer)action=source._currentAction;
            var current=action?._sinAction?._currentBattleAction;
            if(current!=null&&source!=null&&current._sin?.Pointer==source.Pointer)return current;
            if(source==null)return action;
            if(Rules.ThirdFamily(source._skillId)&&action?._sinAction==null){
                var slots=source._model?._actionSlotDetail?._sinActionList;
                if(slots!=null)for(int i=0;i<slots.Count;i++){
                    var slot=slots[i];
                    if(slot?.currentSelectSin?.Pointer==source.Pointer&&slot._currentBattleAction?._sin?.Pointer==source.Pointer)
                        return slot._currentBattleAction;
                }
            }
            return action?._sin?.Pointer==source.Pointer?action:null;
        }
        static bool Selecting=>!Battle225.Limto&&StageController._instance is {} stage&&Rules.Selecting((int)stage._phase);
        internal static bool CommandPhase=>Selecting||Command.Committing;
        static ActionKey Key(BattleActionModel a)=>new(a.Pointer,a.ActionInstanceID,a._sin?.Pointer??IntPtr.Zero,
            a._sinAction?.Pointer??IntPtr.Zero,a._sinAction?.InstanceID??0);
        // CheckTransform can replace a UnitSinModel in currentSinList with
        // a new object. Follow that exact card position until the next bind.
        internal readonly struct Hand {
            readonly SinActionModel slot;
            readonly int index;
            internal Hand(UnitSinModel sin){
                slot=null;index=-1;
                if(sin==null||!Rules.ThirdFamily(sin._skillId))return;
                var origin=sin._currentAction?._sinAction;
                var cards=origin?.currentSinList;
                if(cards!=null)for(int i=0;i<cards.Count;i++)if(cards[i]?.Pointer==sin.Pointer){
                    slot=origin;index=i;break;
                }
                if(slot!=null)return;
                var list=sin._model?._actionSlotDetail?._sinActionList;
                if(list==null)return;
                for(int i=0;i<list.Count;i++){
                    cards=list[i]?.currentSinList;
                    if(cards!=null)for(int j=0;j<cards.Count;j++)if(cards[j]?.Pointer==sin.Pointer){
                        slot=list[i];index=j;return;
                    }
                }
            }
            internal UnitSinModel Current(UnitSinModel sin){
                if(slot==null||sin==null||!CommandPhase)return sin;
                var cards=slot.currentSinList;
                var next=cards!=null&&index<cards.Count?cards[index]:null;
                if(next==null||next.Pointer==sin.Pointer||!Rules.ThirdFamily(next._skillId)||
                   next._model?.Pointer!=sin._model?.Pointer)return sin;
                // A deck reorder is not a replacement.
                for(int i=0;i<cards.Count;i++)if(cards[i]?.Pointer==sin.Pointer)return sin;
                return next;
            }
        }
        // Build one read-only ranking per owner per UI frame. Each action can
        // own several widgets, so allocating from the widget list would count
        // the same cast more than once and depend on callback order.
        static class Command {
            static readonly List<Rules.CommandSlot> ordered=new();
            static readonly Dictionary<IntPtr,int> projected=new();
            static readonly Dictionary<IntPtr,Rules.CommandSlot> linked=new();
            static readonly HashSet<IntPtr> queued=new();
            static readonly Dictionary<IntPtr,BattleActionModel> candidates=new();
            internal static readonly Dictionary<int,(Visual visual,BattleActionModel action)> records=new();
            static readonly HashSet<int> invalid=new();
            static readonly Dictionary<(int actor,int round,int action),Form> plans=new();
            internal static RoundKey context;
            static int frame=-1,phase,prev,logCount;
            static IntPtr history;
            static bool starReady;
            internal static bool Committing {get;private set;}
            internal static void Clear(){
                frame=-1;context=default;Committing=false;ordered.Clear();projected.Clear();linked.Clear();queued.Clear();
                records.Clear();invalid.Clear();plans.Clear();candidates.Clear();history=IntPtr.Zero;logCount=0;
                starReady=true;duel=viewerRecord=null;duelId=viewerId=0;playing=null;sampleFrame=-1;
            }
            internal static bool Context(BattleUnitModel owner){
                var stage=StageController._instance;
                if(stage==null||owner==null||owner.GetOriginUnitID()!=Rules.Identity)return false;
                if(Battle225.Limto){if(context!=default)Clear();return false;}
                var now=new RoundKey(stage.Pointer,BattleObjectManager._instance?.Pointer??IntPtr.Zero,owner.Pointer,
                    owner.InstanceID,stage._waveCount,stage.GetCurrentRound());
                phase=(int)stage._phase;prev=(int)stage._prevPhaseBeforeWaiting;
                if(context!=now){Clear();context=now;}
                return true;
            }
            internal static bool Active=>Committing||Rules.Transition(phase,prev)||phase==14;
            internal static bool Invalid(BattleActionModel action)=>action!=null&&invalid.Contains(action.ActionInstanceID);
            internal static void Invalidate(BattleActionModel action,bool rollback){
                if(action==null||!Context(action._model))return;
                int id=action.ActionInstanceID;
                invalid.Add(id);projected.Remove(action.Pointer);frame=-1;sampleFrame=-1;
                if(records.TryGetValue(id,out var item))item.visual.Cancel(rollback);
            }
            internal static Visual Find(BattleActionModel a){
                if(a==null||!records.TryGetValue(a.ActionInstanceID,out var item))return null;
                var v=item.visual;
                return v.Matches(context,Key(a))&&v.Allows(phase,prev,Committing)&&a._model?.Pointer==context.owner?v:null;
            }
            internal static void Prepare(bool commit){
                var view=Fighter;
                if(!view||!Context(view.unitModel)||!Selecting||Committing)return;
                var owner=view.unitModel;
                // CompleteCommand may re-enter SetSkill while still in phase 11.
                // Freeze the last valid sample before the first native mutation.
                if(records.Count==0||!commit&&frame!=Time.frameCount)Rank(owner);
                if(commit){
                    // Ignore earlier rounds even when the run log reuses its list.
                    var logs=StageController._instance?._battleRunLogManager?._battleActionLogList;
                    history=logs?.Pointer??IntPtr.Zero;logCount=logs?.Count??0;
                }
                var appearance=view.Appearance;
                int actor=appearance?appearance.GetInstanceID():0;
                foreach(var pair in records.Values){
                    var v=pair.visual;
                    var action=pair.action;
                    if(v.Invalid||!v.Matches(context,Key(action))||!SelectedCard(action))continue;
                    var key=(actor,context.round,v.key.actionId);
                    if(plans.TryGetValue(key,out var saved))v.Remember(actor,saved);
                    v.Reserve(actor,actor!=0&&view._currentDuelViewer==null,PlannedBranch);
                    if(actor!=0&&v.actor==actor&&v.form!=Form.Unknown)plans[key]=v.form;
                    if(commit)v.Commit();
                }
                if(commit){Committing=true;sampleFrame=-1;}
            }
            internal static void Confirm(){
                Committing=false;sampleFrame=-1;
                var stage=StageController._instance;
                if(stage==null)return;
                phase=(int)stage._phase;prev=(int)stage._prevPhaseBeforeWaiting;
                if(Rules.Selecting(phase)){
                    records.Clear();frame=-1;
                }
            }
            static bool SelectedCard(BattleActionModel a){
                var slot=a?._sinAction;
                return slot!=null&&!slot._isHidden&&!slot._isReserveCancel&&slot.currentSelectSin!=null&&
                    slot.currentSelectSin.Pointer==a._sin?.Pointer&&(slot._currentBattleAction??a._sin._currentAction)?.Pointer==a.Pointer;
            }
            static int Quota(BattleUnitModel owner,SkillModel skill){
                var abilities=skill?._skillAbilityList;
                if(abilities==null)return -1;
                for(int i=0;i<abilities.Count;i++){
                    var ability=abilities[i];
                    if(ability==null||ability._limitedActivateCount<0)continue;
                    // Match the replacement ability, never the visual marker
                    // or an unrelated passive on this multi-ability skill.
                    if((ability._jsonValue!=Rules.S7||ability.TryCast<SkillAbility_ChangeSkillOnBeforeTurnViaBuffCheck>()==null)&&
                       ability.TryCast<SkillAbility_SkillChangeSpecialTo>()?._SPECIAL_SKILL_ID!=Rules.S7)continue;
                    var counts=owner._activatedAbilityDic;
                    if(counts==null)return -1;
                    int used=0;
                    if(counts.Count>0){
                        if(ability._skillModel==null)return -1;
                        var key=ability.GetStringKey();
                        if(string.IsNullOrEmpty(key))return -1;
                        counts.TryGetValue(key,out used);
                    }
                    return Rules.Remaining(ability._limitedActivateCount,used);
                }
                return -1;
            }
            // AddDuel writes max(origin speed) into both sin actions. SortActions
            // additionally handles a duel-capable defense pointing back at this
            // exact slot. A hovered target or an old aggro target is insufficient.
            static int Speed(BattleActionModel action,BattleActionModel paired,bool focused){
                var slot=action?._sinAction;
                if(slot?._unitModel==null)return -1;
                int current=slot.GetCurrentSpeed();
                if(current<0)return current;
                if(paired?._model!=null)
                    return Rules.DuelSpeed(current,paired._model.GetOriginSpeedForCompare(),true,false,false,false);
                if(action._targetDataDetail==null||(!focused&&slot._unitModel.IsFaction(UNIT_FACTION.PLAYER)))return current;
                var target=action.GetMainTargetSinAction();
                var other=target?._currentBattleAction;
                if(other?._skill==null||target._unitModel==null||other._targetDataDetail==null||
                   other.GetMainTargetSinAction()?.Pointer!=slot.Pointer)return current;
                return Rules.DuelSpeed(current,target._unitModel.GetOriginSpeedForCompare(),false,true,other.IsCanDuelDefense(),true);
            }
            static void Rank(BattleUnitModel owner){
                if(Committing||!Selecting)return;
                frame=Time.frameCount;
                ordered.Clear();projected.Clear();linked.Clear();queued.Clear();candidates.Clear();records.Clear();
                var buffs=owner._buffDetail;
                starReady=true;
                if(buffs==null)return;
                int awakening=buffs.GetActivatedBuffStack(BUFF_UNIQUE_KEYWORD.DrunkAwakeningAlly,false);
                int mark=buffs.GetActivatedBuffStack(BUFF_UNIQUE_KEYWORD.Hoegwangbanjo,false);
                starReady=awakening>=1&&mark>=1;
                bool dealtStar=false;
                var slots=owner._actionSlotDetail?._sinActionList;
                if(slots==null)return;
                int quota=-1;
                for(int i=0;i<slots.Count;i++){
                    var slot=slots[i];
                    if(slot==null||slot._unitModel?.Pointer!=owner.Pointer)continue;
                    if(starReady&&!dealtStar){
                        dealtStar=slot._replacedSinByDefenseSkill?._skillId==Rules.S8;
                        var cards=slot.currentSinList;
                        if(cards!=null)for(int j=0;!dealtStar&&j<cards.Count;j++)
                            dealtStar=cards[j]?._skillId==Rules.S8;
                    }
                    if(slot._isHidden||slot._isReserveCancel)continue;
                    var sin=slot.currentSelectSin;
                    if(sin==null)continue;
                    var action=slot._currentBattleAction??sin._currentAction;
                    if(action==null||action._sin?.Pointer!=sin.Pointer||action._sinAction?.Pointer!=slot.Pointer||
                       action._model?.Pointer!=owner.Pointer||action._isDone||action._isDoneWithAction)continue;
                    int id=action._skill?.GetID()??sin._skillId;
                    if(!Rules.ThirdFamily(id)||Invalid(action)||!Eligible(sin,action))continue;
                    bool dealt=id==Rules.S8||sin._skillId==Rules.S8;
                    if(dealt)dealtStar=true;
                    bool marked=action._systemAbilityDetail?._activatedAbilityList!=null;
                    bool star=marked&&action.HasSystemAbility(BATTLE_ACTION_SYSTEM_KEYWORD.BAS_DrunkenNightDrifter);
                    bool common=!dealt&&(id==Rules.S7||marked&&action.HasSystemAbility(BATTLE_ACTION_SYSTEM_KEYWORD.BAS_CommonSkillSlotEffect));
                    if(!Rules.Candidate(dealt?Rules.S8:id,true,common||star))continue;
                    if(common&&quota<0)try{quota=Quota(owner,action._skill);}catch{quota=-1;}
                    linked[action.Pointer]=new Rules.CommandSlot(action.Pointer,slot.GetCurrentSpeed(),common,star,dealt);
                    candidates[action.Pointer]=action;
                }
                if(linked.Count==0)return;
                // Sort the manager's complete queue, not the unit's separate
                // descending-index _sortedActionList. Either side can start a duel.
                var manager=BattleActionModelManager._instance;
                var queue=manager?._actionList;
                bool focused=StageController._instance?.IsAbnormalityBattle()==true;
                if(queue!=null)for(int i=0;i<queue.Count;i++){
                    var action=queue[i];
                    if(action==null)continue;
                    var paired=manager._duelList!=null?manager.GetDuelOpponentAction(action):null;
                    int speed=Speed(action,paired,focused);
                    if(speed>=0&&(linked.TryGetValue(action.Pointer,out var card)||
                       paired!=null&&linked.TryGetValue(paired.Pointer,out card))){
                        queued.Add(card.action);
                        ordered.Add(new Rules.CommandSlot(card.action,speed,card.common,card.star,card.dealt));
                    }else ordered.Add(new Rules.CommandSlot(IntPtr.Zero,speed));
                }
                // Selection and AddAction can straddle a UI callback. Append the
                // selection using AddAction semantics until the next LateUpdate.
                foreach(var card in linked.Values)
                    if(card.speed>=0&&!queued.Contains(card.action))ordered.Add(card);
                starReady=Rules.Project(ordered,projected,quota<0?Rules.Remaining(-1,0):quota,dealtStar,awakening,mark);
                foreach(var pair in candidates){
                    var a=pair.Value;
                    if(!projected.TryGetValue(pair.Key,out int id))continue;
                    var v=new Visual(context,Key(a),a._skill?.Pointer??IntPtr.Zero,id);
                    var actor=Fighter?Fighter.Appearance:null;
                    if(actor&&plans.TryGetValue((actor.GetInstanceID(),context.round,a.ActionInstanceID),out var form))
                        v.Remember(actor.GetInstanceID(),form);
                    records[a.ActionInstanceID]=(v,a);
                }
            }
            internal static int Selected(BattleUnitModel owner,BattleActionModel action,out bool ready){
                ready=true;
                if(!Context(owner)||!Selecting||Committing)return 0;
                if(frame!=Time.frameCount)Rank(owner);
                ready=starReady;
                var match=Find(action);
                return match!=null&&SelectedCard(action)?match.predicted:0;
            }
            internal static Visual Before(BattleActionLog log,BattleUnitView view,out int skill,bool presenting){
                skill=0;
                if(log==null||!view||view.InstanceID!=context.instance||view.unitModel?.Pointer!=context.owner)return null;
                var b=log.GetLogBeforeAction(view.InstanceID);
                if(b==null||!b._hasBehaviour||b._instanceID!=view.InstanceID||b._sinOption!=SIN_OPTION.Normal||
                   !Rules.ThirdFamily(b._skillID)||invalid.Contains(b._actionModelInstanceID))return null;
                if(!records.TryGetValue(b._actionModelInstanceID,out var item)){
                    if(!presenting)return null;
                    var slots=view.unitModel._actionSlotDetail?._sinActionList;
                    if(slots!=null)for(int i=0;i<slots.Count;i++){
                        var a=slots[i]?._currentBattleAction;
                        if(a==null||a.ActionInstanceID!=b._actionModelInstanceID||a._sinAction?.InstanceID!=b._sinActionModelInstanceID||
                           !Eligible(a._sin,a))continue;
                        var v=new Visual(context,Key(a),a._skill?.Pointer??IntPtr.Zero,b._skillID);
                        v.Commit();records[a.ActionInstanceID]=item=(v,a);break;
                    }
                }
                var visual=item.visual;
                if(visual==null||visual.Invalid||!visual.Committed||visual.round!=context||
                   visual.key.slotId!=b._sinActionModelInstanceID||visual.key.actionId!=b._actionModelInstanceID)return null;
                skill=b._skillID;visual.Resolve(skill,presenting);
                return visual;
            }
            internal static void History(BattleUnitView view){
                if(records.Count==0||Selecting||Committing||!Active)return;
                Before(view._currentActionLog,view,out _,false);
                var logs=StageController._instance?._battleRunLogManager?._battleActionLogList;
                if(logs==null)return;
                if(history!=logs.Pointer||logs.Count<logCount){history=logs.Pointer;logCount=0;}
                // The tail may have been allocated before writing its Before row.
                int count=logs.Count;
                for(int i=Math.Max(0,logCount-1);i<count;i++)Before(logs[i],view,out _,false);
                logCount=count;
            }
        }
        internal static void Prepare(bool commit=false){if(!Battle225.Limto)Command.Prepare(commit);}
        internal static void Confirm()=>Command.Confirm();
        internal static void Invalidate(BattleActionModel action,bool rollback)=>Command.Invalidate(action,rollback);
        internal static void End(BattleActionModel action)=>Command.Find(action)?.End();
        internal static bool Invalid(BattleActionModel action)=>Command.Invalid(action);
        static bool Spent(BattleActionModel action)=>action?._usedBuffStackAndTurnDic!=null&&
            action.GetUsedBuffStack(BUFF_UNIQUE_KEYWORD.DrunkAwakeningAlly)>0;
        static bool Awake(BattleUnitModel model)=>model?._buffDetail==null||
            model._buffDetail.GetActivatedBuffStack(BUFF_UNIQUE_KEYWORD.DrunkAwakeningAlly,false)>0;
        internal static int BoundId(int cached,BattleActionModel action,UnitSinModel sin){
            if(!Eligible(sin,action))return 0;
            var model=action?._model??sin?._model;
            int skill=action?._skill?.GetID()??0,baseId=sin?._skillId??0;
            int actual=skill>0?skill:baseId>0?baseId:cached;
            if(Battle225.Limto)return actual;
            if(!Rules.ThirdFamily(actual))return Rules.BoundSkill(cached,skill,baseId,false,0);
            if(!Command.Context(model))return actual;
            if(Command.Invalid(action))return Rules.Third;
            bool command=Selecting&&!Command.Committing;
            bool ready=true;
            int selected=command?Command.Selected(model,action,out ready):0;
            var visual=Command.Find(action);
            if(visual!=null&&visual.Committed){
                // A native rebind may allocate another ordinary SkillModel before
                // OnBeforeTurn. Only the exact viewer or Before log settles a commit.
                return visual.Choose(visual==duel?duelId:0,visual==viewerRecord?viewerId:0,actual);
            }
            int id=Rules.BoundSkill(cached,skill,baseId,command,selected,ready);
            if(command||id!=Rules.S8)return id;
            return Rules.Actual(id,Awake(model),Spent(action),action!=null&&playing?.Pointer==action.Pointer&&viewerId==Rules.S8);
        }
        // SkillUIData has no action field. The existing AnimatedSkillIcon
        // callback supplies the exact SkillModel reference without struct binding.
        static readonly Dictionary<IntPtr,IntPtr> bannerSkills=new();
        static readonly Dictionary<IntPtr,SkillModel> evadeModels=new();
        internal static SkillModel BannerEvade(Combat ui)=>evadeModels.GetValueOrDefault(ui.Pointer);
        internal static void BannerModel(Combat ui,SkillModel skill){
            if(!ui)return;
            bannerSkills.Remove(ui.Pointer);
            evadeModels.Remove(ui.Pointer);
            if(skill?.GetID()==1101804)evadeModels[ui.Pointer]=skill;
            if(skill!=null&&Rules.ThirdFamily(skill.GetID()))
                bannerSkills[ui.Pointer]=skill.Pointer;
        }
        static BattleActionModel BannerAction(Combat ui){
            if(!bannerSkills.TryGetValue(ui.Pointer,out var skill))return null;
            var view=Fighter;
            if(!view||!Command.Context(view.unitModel))return null;
            BattleActionModel found=null;
            foreach(var pair in Command.records.Values){
                var a=pair.action;
                if(pair.visual.original!=skill&&a._skill?.Pointer!=skill)continue;
                if(pair.visual.key!=Key(a)||a._model?.Pointer!=view.unitModel.Pointer)continue;
                if(found!=null&&found.Pointer!=a.Pointer)return null;
                found=a;
            }
            if(found!=null)return found;
            var slots=view.unitModel?._actionSlotDetail?._sinActionList;
            if(slots==null)return null;
            for(int i=0;i<slots.Count;i++){
                var slot=slots[i];
                var action=slot?._currentBattleAction;
                if(action?._skill?.Pointer!=skill||slot._isHidden||slot._isReserveCancel||
                   action._model?.Pointer!=view.unitModel.Pointer||action._sinAction?.Pointer!=slot.Pointer||
                   slot.currentSelectSin==null||action._sin?.Pointer!=slot.currentSelectSin.Pointer)continue;
                if(found!=null)return null;
                found=action;
            }
            return found;
        }
        internal static BattleActionModel Source(Combat ui){
            var bound=BannerAction(ui);
            if(duel!=null&&!duel.Invalid&&Command.records.TryGetValue(duel.key.actionId,out var item)&&
               (bound==null||bound.ActionInstanceID==duel.key.actionId||ui==Banner))return item.action;
            if(bound!=null)return bound;
            return playing;
        }
        internal static Fingerprint BannerIdentity(Combat ui){
            int row=ui._skillUIData?._id??0;
            var a=Rules.ThirdFamily(row)&&IsOurs(ui)?Source(ui):null;
            var key=Identity(ui,ui._skillIconUI,a?._sin,a,null,row);
            return key with {owner=Fighter?Fighter.InstanceID:0,model=BannerEvade(ui)?.Pointer??bannerSkills.GetValueOrDefault(ui.Pointer,key.model)};
        }
        internal static int Shown(Combat ui){
            if(!IsOurs(ui))return 0;
            int data=ui._skillUIData?._id??0,icon=ui._skillIconUI?._currentSetSkillId??0;
            int row=data>0?data:icon;
            if(!Rules.ThirdFamily(row))return row;
            if(icon>0&&!Rules.ThirdFamily(icon))return 0;
            if(Battle225.Limto)return row;
            Current();
            var source=Source(ui);
            if(source!=null){
                if(Command.Invalid(source))return Rules.Third;
                if(duel!=null&&duel.key.action==source.Pointer&&duel.key.actionId==source.ActionInstanceID&&
                   duel.round==Command.context&&duel.Committed){
                    // A consumed action may already have released the slot. A different
                    // live slot or an explicit EGO/defense binding is a conflict.
                    if(source._sin is {} sin&&(sin.Pointer!=duel.key.sin||sin._sinoption!=SIN_OPTION.Normal||sin._egomodel!=null)||
                       source._sinAction is {} slot&&slot.InstanceID!=duel.key.slotId)return 0;
                    return duelId;
                }
                if(!Eligible(source._sin,source))return 0;
                return BoundId(row,source,source._sin);
            }
            if(Selecting&&!Command.Committing&&row==Rules.S8){
                Command.Selected(Fighter.unitModel,null,out bool ready);
                return ready&&Awake(Fighter.unitModel)?Rules.S8:Rules.Third;
            }
            return Rules.Presented(data,icon,0,0);
        }
        internal static Form Read(Combat ui)=>Shown(ui)!=Rules.S7?Form.Unknown:
            Battle225.Limto?FieldForm(Rules.S7):ForAction(Source(ui));
        internal static Form ForAction(BattleActionModel action){
            if(Battle225.Limto){
                if(action!=null&&action._model?.GetOriginUnitID()!=Rules.Identity)return Form.Unknown;
                return FieldForm(Rules.S7);
            }
            if(action==null||Command.Invalid(action))return Form.Unknown;
            Current();
            var v=duel!=null&&duel.key.action==action.Pointer&&duel.key.actionId==action.ActionInstanceID?
                duel:Command.Find(action);
            if(v==null||!Fighter||!Fighter.Appearance||v.actor!=Fighter.Appearance.GetInstanceID())return Form.Unknown;
            return v.form;
        }
        static bool Capture(BattleSkillViewer viewer,BattleUnitView view){
            if(viewer==null||viewer.IsCancel||viewer.IsEnd||viewer.GetSkillActor()!=view)return false;
            var log=view._currentActionLog;
            if(log!=null&&viewer._actionLog?.Pointer!=log.Pointer)return false;
            var a=viewer.CurrentActionModel;
            if(a==null||a._model?.Pointer!=view.unitModel.Pointer||Command.Invalid(a)||!Eligible(a._sin,a))return false;
            int shown=viewer.GetSkillID();
            if(!Rules.ThirdFamily(shown)||a._skill?.GetID()!=shown)return false;
            var before=viewer._actionLog?.GetLogBeforeAction(view.InstanceID);
            if(before!=null&&(!before._hasBehaviour||before._sinOption!=SIN_OPTION.Normal||before._instanceID!=view.InstanceID||
               before._actionModelInstanceID!=a.ActionInstanceID||before._sinActionModelInstanceID!=a._sinAction?.InstanceID))return false;
            var record=Command.Find(a);
            if(record==null){
                if(a._sinAction==null||Command.records.ContainsKey(a.ActionInstanceID))return false;
                record=new Visual(Command.context,Key(a),a._skill.Pointer,shown);
                record.Commit();Command.records[a.ActionInstanceID]=(record,a);
            }
            playing=a;viewerId=shown;viewerRecord=record;
            if(record!=duel)record.Resolve(record.resolved!=0?record.resolved:shown,true);
            return true;
        }
        static void Current(){if(sampleFrame!=Time.frameCount)Sample();}
        internal static void Sample(){
            playing=null;viewerRecord=duel=null;viewerId=duelId=0;
            var view=Fighter;
            if(!view||!Command.Context(view.unitModel))return;
            sampleFrame=Time.frameCount;
            if(Selecting||Command.Committing||!Command.Active)return;
            Command.History(view);
            var clash=view._currentDuelViewer;
            if(clash){
                var first=clash.DuelView1;
                var second=clash.DuelView2;
                bool Match(BattleDuelViewer.DuelActionInfo side)=>side!=null&&side.view==view&&side.instanceID==view.InstanceID;
                var matched=Match(first)?first:Match(second)?second:null;
                if(matched!=null){
                    duel=Command.Before(clash._actionLog,view,out duelId,true);
                    if(duel==null)duel=Command.Before(matched.actionlog,view,out duelId,true);
                    if(duel==null&&view._currentActionLog!=null&&
                       (view._currentActionLog.Pointer==matched.actionlog?.Pointer||view._currentActionLog.Pointer==clash._actionLog?.Pointer||
                        matched.actionlog==null&&clash._actionLog==null))
                        duel=Command.Before(view._currentActionLog,view,out duelId,true);
                }
            }
            if(view._currentActionLog!=null)try{Capture(view.GetCurrentLogSkillViewer(),view);}catch{}
            if(playing==null)try{Capture(view.SkillPresentationViewer,view);}catch{}
            if(playing==null)try{Capture(view.GetCurrentSkillViewer(),view);}catch{}
            if(playing==null)try{Capture(view.GetTimelineSkillViewer(),view);}catch{}
            if(viewerId!=Rules.S7||viewerRecord==null||!view.Appearance)return;
            int actor=view.Appearance.GetInstanceID();
            var c=Cast(actor);
            if(c==null||!(bool)started.GetValue(c)||(int)version.GetValue(c)!=view.SkillPresentationVersion)return;
            var clip=pick.GetValue(c) as UnityEngine.Timeline.TimelineAsset;
            viewerRecord.Remember(actor,Rules.Branch((bool)intro.GetValue(c)?"Sinclair_11018_First_943_A":clip?.name,true,true,true));
        }
        // The skill popup has no UnitInformationController. Its existing SetData
        // callbacks identify each side independently, even for pooled children.
        static readonly Dictionary<IntPtr,(Behaviour host,int owner,int skill)> detailHosts=new();
        internal static void BindDetail(Behaviour host,UnitSinModel sin,BattleActionModel action=null){
            if(!host)return;
            var unit=sin?._model??action?._model;
            int owner=unit?.GetOriginUnitID()??0;
            int skill=action?._skill?.GetID()??sin?._skillId??0;
            var key=host.transform.Pointer;
            detailHosts[key]=(host,owner,skill);
        }
        static readonly List<IntPtr> deadHosts=new();
        internal static void PruneDetails(){
            deadHosts.Clear();
            foreach(var pair in detailHosts)if(!pair.Value.host)deadHosts.Add(pair.Key);
            foreach(var key in deadHosts)detailHosts.Remove(key);
        }
        internal static int DetailOwner(Component widget){
            if(!widget)return 0;
            int result=0;
            if(detailHosts.Count!=0)for(var t=widget.transform;t;t=t.parent){
                if(!detailHosts.TryGetValue(t.Pointer,out var binding))continue;
                var parent=binding.host;
                if(!parent||!parent.isActiveAndEnabled||parent.transform!=t)return -1;
                var icon=parent is TargettingDetail detail?detail._skillIconUI:
                    parent is TargettingSkillInfo_Base aim?aim._skillIconUI:null;
                bool concealed=icon&&(icon._currentSetSkillId>0&&!Rules.Skill(icon._currentSetSkillId)||
                    icon.cg_hiddenUI&&icon.cg_hiddenUI.alpha>.99f&&icon.cg_hiddenUI.gameObject.activeInHierarchy);
                if(parent is SkillInfo_KeywordDetail keyword&&keyword._canvasGroup&&keyword._canvasGroup.alpha<=0f)return -1;
                if(parent is SkillInfo_CoinDetail coin&&coin._canvasGroup&&coin._canvasGroup.alpha<=0f)return -1;
                if(parent is TargettingDetail target&&target.cg_content&&target.cg_content.alpha<=0f)return -1;
                result=Rules.DetailBinding(binding.owner,binding.skill,widget.gameObject.activeInHierarchy,concealed);
                if(result!=Rules.Identity)return -1;
            }
            if(result!=0)return result;
            var chosen=widget.GetComponentInParent(Il2CppType.Of<TargettingDetail>())?.TryCast<TargettingDetail>();
            if(chosen){
                var sin=chosen._chosenUnitSinModel;
                return Rules.DetailBinding(sin?._model?.GetOriginUnitID()??0,sin?._skillId??0,
                    chosen.isActiveAndEnabled&&widget.gameObject.activeInHierarchy,chosen.cg_content&&chosen.cg_content.alpha<=0f);
            }
            var host=widget.GetComponentInParent(Il2CppType.Of<UnitInformationController>())?.TryCast<UnitInformationController>();
            return host&&host.isActiveAndEnabled?host._infoDataManager?.GetUnitId()??0:0;
        }
        internal static bool InBar(string key,BuffKeywordUIData data=null){
            if(key==null)return false;
            var view=Fighter;
            var manager=view?view._uiManager:null;
            if(!manager)return false;
            bool Match(Il2CppSystem.Collections.Generic.List<BufIconSlot> slots){
                if(slots==null)return false;
                for(int i=0;i<slots.Count;i++){
                    var slot=slots[i];
                    if(!slot||!slot.isActiveAndEnabled||!slot._isActive)continue;
                    var row=slot._bufData;
                    if(data!=null&&row?.Pointer!=data.Pointer)continue;
                    // Both SetIcon overloads replace _bufData. SubBattleLog
                    // can leave _bufInfo pointing at an older binding.
                    string shown=Rules.StatusKey(row?.name);
                    if(data!=null){
                        return Rules.BarOwns(view.unitModel.GetOriginUnitID(),key,shown,
                            row?.Pointer??IntPtr.Zero,data.Pointer);
                    }
                    if(shown!=key)continue;
                    if(slot._isPointing)return true;
                }
                return false;
            }
            var basic=manager._bufViewUI_Basic;
            var ab=manager._bufViewUI_Ab;
            return (basic&&Match(basic._showBufIconList))||(ab&&Match(ab._showBufIconList));
        }
        internal static int TooltipOwner(BufKeywordUI ui,BuffKeywordUIData data,string key){
            if(key==null||data==null)return 0;
            int owner=DetailOwner(ui);
            if(owner!=0)return owner;
            // OnPointerEnter passes the same _bufData to ShowBufData before
            // setting _isPointing. isPlayer means playerImportanceLevel > 0.
            return InBar(key,data)?Rules.Identity:0;
        }
    }
}
