using System;
using System.Collections.Generic;
using System.Linq;
using Limtochess;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using BattleUI.Information;
using BattleUI;
using BattleUI.Operation;
using BattleUI.BattleUnit;
using Combat=BattleUI.BattleUnit.SkillInfoUI.SkillAndCoinUI;
using Icon=BattleUI.BattleUnit.SkillIconUI;
using Owner=CertainSinclair.UI220.Live;
using Box=UnitInformationSkillListData.SkillBoxData;
using Table=Il2CppSystem.Collections.Generic.List<AttributeSkillTierDictionaryData>;

[assembly:System.Reflection.AssemblyVersion("2.28.0.0")]
namespace CertainSinclair.UI220.Frames {
    internal static class Plan {
        internal static float HdrGain(float src,float target)=>src<=0||target<=.0001f?1:src/target;
        internal static ATTRIBUTE_TYPE Native(int id){
            var db=StaticDataManager._instance;
            return db!=null?db._skillList?.GetData(id)?.GetAttributeType(4)??ATTRIBUTE_TYPE.NONE:ATTRIBUTE_TYPE.NONE;
        }
        internal static int Tier(int id,out ATTRIBUTE_TYPE kind){
            kind=id switch{
                1101801=>ATTRIBUTE_TYPE.INDIGO,
                1101802=>ATTRIBUTE_TYPE.CRIMSON,
                _ when Rules.Green(id)=>ATTRIBUTE_TYPE.SHAMROCK,
                Rules.Third=>ATTRIBUTE_TYPE.VIOLET,
                _=>ATTRIBUTE_TYPE.NONE};
            return Rules.Tier(id);
        }
    }
    public sealed class FrameTick:MonoBehaviour {
        public FrameTick(IntPtr p):base(p){}
        public void LateUpdate()=>Frames.Poll();
        public void OnDisable()=>Frames.SuspendStatuses();
    }
    [BepInPlugin("local.certainsinclair.frames.11018","Certain Sinclair - Native Skills","2.28")]
    public sealed partial class Frames:BasePlugin {
        sealed class StatusRow:IStatusRow<Sprite> {
            readonly BuffStaticData row;
            internal StatusRow(BuffStaticData row){this.row=row;}
            public IntPtr Address=>row.Pointer;
            public string Key=>row.id;
            public string Icon {get=>row.iconId;set=>row.iconId=value;}
            public Sprite Sprite {
                get=>row._sprite;
                set{
                    if(value&&value.name=="FS222/"+row.iconId)Images.Publish(row.iconId);
                    row._sprite=value;
                }
            }
        }
        static readonly StatusRows<Sprite> statuses=new(
            (a,b)=>(a?.Pointer??IntPtr.Zero)==(b?.Pointer??IntPtr.Zero),
            Art.ReleaseStatuses,InvalidateStatusText,Error);
        static bool statusEnabled;
        static int pendingInit;
        static float nextStatus;
        static void InvalidateStatusText(){
            UI.Utility.TMProStringMatcher.ClearRegexMatch();
            info?.Invoke($"11018 static icons changed, active rows {statuses.Count}");
        }
        // Init may run before the table is installed. Do not resolve a singleton
        // or touch a Unity object from this notification.
        static void BuffReady(BuffStaticDataList __instance){
            if(__instance!=null)System.Threading.Interlocked.Exchange(ref pendingInit,1);
        }
        internal static void SuspendStatuses(){
            statusEnabled=false;
            nextStatus=0;
            try{statuses.Stop();}catch(Exception e){Error(e);}
        }
        static void PollStatuses(){
            if(!Rules.Chinese(ProjectMoon.CustomLocalization.CustomLocalizeManager.GetLastSelected())){
                if(statusEnabled||statuses.Count>0)SuspendStatuses();
                return;
            }
            bool init=System.Threading.Interlocked.Exchange(ref pendingInit,0)!=0;
            float now=Time.realtimeSinceStartup;
            if(statusEnabled&&!init&&now<nextStatus)return;
            statusEnabled=true;
            nextStatus=now+0.75f;
            var table=StaticDataManager._instance?._buffList;
            var list=table?.list;
            IStatusRow<Sprite> Find(string key){
                var row=table.GetData(key);
                return row!=null&&row.id==key?new StatusRow(row):null;
            }
            statuses.Sync(table?.Pointer??IntPtr.Zero,list?.Pointer??IntPtr.Zero,init,Find,Images.FileArt);
        }
        static readonly Dictionary<IntPtr,Generation> bindings=new();
        static readonly Dictionary<IntPtr,int> depth=new();
        static readonly Dictionary<IntPtr,Stack<List<Behaviour>>> transactions=new();
        static readonly HashSet<IntPtr> dirty=new();
        static bool syncing,rendering;
        static Canvas.WillRenderCanvases beforeCanvas;
        static bool Busy(Behaviour host)=>!host||depth.ContainsKey(host.Pointer);
        internal static bool Available(Behaviour host)=>running&&!Busy(host);
        internal static bool Dirty(Behaviour host)=>!rendering||host&&dirty.Contains(host.Pointer);
        internal static void CoinOpening(Behaviour host){if(Available(host))RestoreOwned(host);}
        internal static Generation Binding(Behaviour host){
            if(!host)return null;
            if(!bindings.TryGetValue(host.Pointer,out var g)||!g.current)
                bindings[host.Pointer]=g=new Generation(Owner.Identity(host,null,null,null));
            return g;
        }
        static bool Changed(Behaviour host,Fingerprint value)=>
            host&&bindings.TryGetValue(host.Pointer,out var g)&&g.identity!=value;
        static Generation Rebase(Behaviour host,Fingerprint value){
            if(!host||Busy(host))return null;
            if(bindings.TryGetValue(host.Pointer,out var g)&&g.identity==value&&g.current)return g;
            EndGeneration(g);
            return bindings[host.Pointer]=new Generation(value);
        }
        static void Mark(Behaviour host){if(running&&host&&!rendering)dirty.Add(host.Pointer);}
        static void MarkActions(){
            if(rendering)return;
            foreach(var pair in liveHosts)Mark(pair.Value);
            foreach(var strip in strips.Values)if(strip.sin!=null)Mark(strip.owner);
            foreach(var p in previews.Values)Mark(p.icon);
            Overhead.MarkAll();
        }
        static void EndGeneration(Generation old){
            if(old?.current!=true)return;
            // Rebase can run outside BeginBind (e.g. during a battle view refresh).
            // Drain only this generation, including overhead images, before invalidation.
            try{
                Layer.Drain(old);
                Art.Detach(old);
                Overhead.Detach(old);
            }finally{old.Retire(StarSmoke.Release);}
        }
        static void ReleaseBinding(Behaviour host,bool restore){
            if(!host)return;
            var key=host.Pointer;
            bindings.Remove(key,out var old);
            try{
                if(painted.Remove(key,out var p))p.Clear();
                if(strips.Remove(key,out var s))s.Clear();
                if(!restore)EndGeneration(old);
                previews.Remove(key);detailIds.Remove(key);
                if(power.Remove(key,out var powerLayer))powerLayer.Restore();
                liveIds.Remove(key);
                if(host is Combat ui){
                    liveHosts.Remove(key);
                    if(restore)Owner.BannerModel(ui,null);
                }
                Titles.Release(key);Art.Release(key);Coins.Release(key);
                Overhead.Release(key);SkillTabs.Release(key);
                foreach(var item in numbers.Where(x=>x.Value.owner==key).ToArray()){
                    numbers.Remove(item.Key);item.Value.Clear();
                }
            }finally{EndGeneration(old);}
        }
        static void RestoreOwned(Behaviour host)=>ReleaseBinding(host,true);
        static void Retire(Behaviour host)=>ReleaseBinding(host,false);
        // Each host and its children enter the same outer bind. Native setters
        // can call Release, SetIcon or another SetData before returning.
        static void BeginBind(Behaviour __instance){
            if(!running||!__instance)return;
            try{
                var key=__instance.Pointer;
                if(!transactions.TryGetValue(key,out var stack))transactions[key]=stack=new();
                var nodes=new List<Behaviour>();stack.Push(nodes);
                void Add(Behaviour host){
                    if(!host||nodes.Contains(host))return;
                    nodes.Add(host);
                    int n=depth.GetValueOrDefault(host.Pointer);
                    depth[host.Pointer]=n+1;
                    if(n==0)RestoreOwned(host);
                }
                Add(__instance);
                switch(__instance){
                    case Combat c:Add(c._skillIconUI);Add(c._coinUI);break;
                    case AnimatedSkillIcon animated:
                        var banner=animated._skillAndCoinUI;
                        if(banner&&banner._skillIconUI==animated){Add(banner);Add(banner._coinUI);}
                        break;
                    case UnitInformationSkillSlot slot:Add(slot._skillIcon?._skillIconUI);break;
                    case UnitInformationSkillContent content:Add(content._skillIcon?._skillIconUI);break;
                    case SkillIconUIWithText display:Add(display._skillIconUI);break;
                    case UnitInformationUpdatedSkillBox box:Add(box._skillIconUI);break;
                    case TargettingSkillInfo_Base aim:Add(aim._skillIconUI);break;
                    case TargettingDetail detail:Add(detail._skillDetail);Add(detail._skillIconUI);break;
                    case PersonalityChoiceSelectedSkillUI choice:Add(choice._skillInfo);Add(choice._coinSlotListUI);break;
                    case SkillIconUIButton button:Add(button._skillIcon);break;
                    case Dungeon.Shop.MirrorDungeonShopChangeSkillSelectionButton shop:
                        Add(shop._beforeSkillIconUI);Add(shop._afterSkillIconUI);break;
                }
            }catch(Exception e){Error(e);}
        }
        static bool FinishBind(Behaviour host){
            if(!running||!host)return false;
            if(transactions.TryGetValue(host.Pointer,out var stack)&&stack.Count!=0){
                foreach(var node in stack.Pop()){
                    var key=node.Pointer;
                    if(depth[key]>1){depth[key]--;continue;}
                    depth.Remove(key);Mark(node);
                }
                if(stack.Count==0)transactions.Remove(host.Pointer);
            }
            return !Busy(host);
        }
        static void PreparePlan(){
            if(!syncing&&!rendering&&Owner.CommandPhase)Owner.Prepare();
        }
        static readonly Dictionary<IntPtr,(IntPtr previous,IntPtr skill)> reverting=new();
        static void Freeze(StageController __instance){
            try{if(running&&StageController._instance?.Pointer==__instance.Pointer){Owner.Prepare(true);MarkActions();}}
            catch(Exception e){Error(e);}
        }
        static void Committed(StageController __instance){
            try{if(running&&StageController._instance?.Pointer==__instance.Pointer){Owner.Confirm();MarkActions();}}
            catch(Exception e){Error(e);}
        }
        static void Cancelling(BattleActionModel __instance){
            try{if(running&&__instance._model?.GetOriginUnitID()==Rules.Identity){Owner.Invalidate(__instance,false);MarkActions();}}
            catch(Exception e){Error(e);}
        }
        static void Cancelled(BattleActionModel __instance)=>Cancelling(__instance);
        static void Returning(BattleActionModel __instance){
            try{if(running&&__instance._model?.GetOriginUnitID()==Rules.Identity)
                reverting[__instance.Pointer]=(__instance._previousSkillBeforeChanged?.Pointer??IntPtr.Zero,__instance._skill?.Pointer??IntPtr.Zero);}
            catch(Exception e){Error(e);}
        }
        static void Returned(BattleActionModel __instance){
            try{
                if(!running||!reverting.Remove(__instance.Pointer,out var prior))return;
                if(Rules.Reverted(prior.previous,prior.skill,__instance._previousSkillBeforeChanged?.Pointer??IntPtr.Zero,
                   __instance._skill?.Pointer??IntPtr.Zero)){Owner.Invalidate(__instance,true);MarkActions();}
            }catch(Exception e){Error(e);}
        }
        // Preserve the game's selected frame family, including the attack badge and glow.
        static Sprite Match(Table table,Sprite source,ATTRIBUTE_TYPE kind,int tier){
            if(table==null||!source)return null;
            bool found=false;
            Sprite target=null;
            for(int i=0;i<table.Count;i++){
                var row=table[i];
                if(row==null)continue;
                var list=row.spriteList;
                if(list==null)continue;
                for(int j=0;j<list.Count;j++){
                    var cell=list[j];
                    if(cell==null)continue;
                    if(row.type==kind && cell.id==tier)target=cell.sp;
                    if(cell.sp==source)found=true;
                }
                if(found&&target)return target;
            }
            return null;
        }
        static Sprite Lookup(UISpriteDataManager m,Sprite before,ATTRIBUTE_TYPE kind,int tier){
            if(!before)return null;
            return Match(m._attributeFrameWithAtkTypeFrameSpriteList,before,kind,tier)
                ?? Match(m._attributeFrameSpriteList,before,kind,tier)
                ?? Match(m._attributeReverseFrameWithAtkTypeFrameSpriteList,before,kind,tier)
                ?? Match(m._attributeReverseFrameSpriteList,before,kind,tier)
                ?? Match(m._attributeFrameGlowWithAtkTypeFrameSpriteList,before,kind,tier)
                ?? Match(m._attributeFrameGlowSpriteList,before,kind,tier);
        }
        // A composite sprite already paints the dark inset, rim and warm glyph.
        static Sprite Badge(UISpriteDataManager m,Sprite source,ATTRIBUTE_TYPE kind,bool split,out bool composite){
            var rows=m._attributeAttackResistIcons;
            if(rows!=null)for(int i=0;i<rows.Count;i++){
                var attacks=rows[i]?.attackIcons;
                if(attacks==null)continue;
                for(int j=0;j<attacks.Count;j++){
                    var attack=attacks[j];
                    var variants=attack?.resistIcons;
                    if(variants==null)continue;
                    for(int k=0;k<variants.Count;k++){
                        var variant=variants[k];
                        if(variant==null||variant.sp!=source)continue;
                        composite=true;
                        return m.GetATKResistSprite(kind,attack.attack,variant.resist);
                    }
                }
            }
            composite=false;
            return Rules.SplitBadge(split,composite)?m.GetAtkTypeSprite(ATK_BEHAVIOUR.SLASH):null;
        }
        // Retain the role of each native Image, even when the first binding precedes
        // sprite assignment. Re-resolve the table only after a source/override change.
        sealed class Layer {
            enum Role { Tint, Title, Bonus, Frame, Glow, Badge, Overhead }
            static readonly Dictionary<IntPtr,Layer> claims=new();
            internal static void Stop()=>claims.Clear();
            internal static void Drain(Generation g){
                foreach(var pair in claims.Where(x=>x.Value.generation==g).ToArray()){
                    try{pair.Value.Clear();}catch(Exception e){Error(e);}
                    if(claims.GetValueOrDefault(pair.Key)==pair.Value)claims.Remove(pair.Key);
                }
            }
            bool Current=>image&&generation?.current==true&&claims.GetValueOrDefault(image.Pointer)==this;
            Role role;
            ATTRIBUTE_TYPE kind;
            int tier;
            Image image;
            Sprite source,prior,ours;
            Color before,tinted,activeColor,defaultColor;
            bool colored,ready,canTint,split;
            internal Strip chain;
            internal Generation generation;
            Material material;
            internal Layer(Generation binding=null){generation=binding;}
            internal void Clear(){
                if(Current){
                    bool same=source==image.sprite&&material==image.material;
                    if(generation.Owns(claims[image.Pointer].generation,same,colored&&Same(image.color,tinted)&&image.m_OverrideSprite==(ours?ours:prior))){
                        before.a=image.color.a;
                        image.color=before;
                    }
                    if(Current){
                        var change=generation.ReleaseOverride(claims[image.Pointer].generation,source==image.sprite,
                            material==image.material,ours&&image.m_OverrideSprite==ours);
                        if(change!=OverrideChange.Keep)
                            image.overrideSprite=change==OverrideChange.Restore&&prior?prior:null;
                    }
                }
                ready=colored=canTint=false;
                ours=source=prior=null;
            }
            void Track(Image img,Role value,ATTRIBUTE_TYPE color,int level=0){
                image=img;role=value;kind=color;tier=level;
                if(image&&generation?.current==true){
                    if(claims.TryGetValue(image.Pointer,out var priorLayer)&&priorLayer!=this)priorLayer.Clear();
                    claims[image.Pointer]=this;
                }
                Refresh();
            }
            internal void SetBonus(Image img,ATTRIBUTE_TYPE color)=>Track(img,Role.Bonus,color);
            internal void Tint(Image img,ATTRIBUTE_TYPE color)=>Track(img,Role.Tint,color);
            internal void SetBadge(Image img,ATTRIBUTE_TYPE color,bool separate=false){
                split=separate;Track(img,Role.Badge,color);
            }
            internal void Title(Image img,ATTRIBUTE_TYPE color,bool battle)=>
                Track(img,Rules.BrightTitle(true,battle)?Role.Title:Role.Tint,color);
            internal void Set(Image img,ATTRIBUTE_TYPE color,int level,bool glow=false)=>
                Track(img,glow?Role.Glow:Role.Frame,color,level);
            internal void Head(Image img,ATTRIBUTE_TYPE color,int level)=>Track(img,Role.Overhead,color,level);
            void RefreshColor(){
                if(!canTint||!Current)return;
                if(chain!=null&&(chain.disabled||role==Role.Glow&&chain.gold&&!chain.ended))return;
                var current=image.color;
                bool owns=colored&&Same(current,tinted);
                // Capture a native colour change as the new baseline. Never restore
                // the previous bright colour over a state change such as EndAction.
                bool normal=owns||Near(current,defaultColor)||Near(current,Color.white)||Near(current,activeColor);
                if(!owns)before=current;
                var tone=Rules.Tone(before.r,before.g,before.b,normal,chain?.dimmed??false,chain?.shaderMuted??false,chain!=null);
                tinted=tone switch {
                    FrameTone.Active=>activeColor,
                    FrameTone.Dim=>chain.dimColor,
                    _=>before};
                tinted.a=current.a;
                colored=tone!=FrameTone.Native&&!Same(tinted,before);
                if(!Same(current,tinted))image.color=tinted;
            }
            internal void Refresh(){
                if(!Current)return;
                if(chain!=null&&(chain.disabled||role==Role.Glow&&chain.gold&&!chain.ended))return;
                if(!image.isActiveAndEnabled){if(ready)Clear();return;}
                if(ready&&source==image.sprite&&material==image.material&&image.m_OverrideSprite==(ours?ours:prior)){
                    RefreshColor();
                    return;
                }
                // Respect an override installed by another writer after our paint.
                if(ready&&ours&&image.m_OverrideSprite&&image.m_OverrideSprite!=ours&&image.m_OverrideSprite!=source)return;
                Clear();
                if(!Current)return;
                var palette=UIColorManager._instance;
                var m=UISpriteDataManager._instance;
                if(!m||!palette)return;
                source=image.sprite;material=image.material;prior=image.m_OverrideSprite;
                var src=prior?prior:source;
                if(!src&&role!=Role.Tint&&role!=Role.Title)return;
                ready=true;
                if(role==Role.Tint||role==Role.Title||role==Role.Bonus){
                    if(chain==null&&prior&&prior!=source)return;
                }else{
                    bool composite=false;
                    var next=role==Role.Badge?Badge(m,src,kind,split,out composite):Lookup(m,src,kind,tier);
                    if(role==Role.Badge&&!next)return;
                    if(!next&&chain==null){
                        if(prior&&prior!=source)return;
                        if(role==Role.Overhead)next=m.GetAttributeFrameSprite(kind,tier);
                        else if(role!=Role.Glow||src.name!="Icon_skillFrame_Invert_14")return;
                    }
                    if(next&&next!=src){ours=next;image.overrideSprite=next;}
                    if(composite)return;
                }
                defaultColor=before=image.color;
                activeColor=role==Role.Badge?Color.white:
                    role==Role.Title?palette.GetAttributeTypeColor(kind):
                    role==Role.Glow?palette.GetAttributeTypeGlowColor(kind):palette.GetAttributeTypeFrameColor(kind);
                canTint=true;
                RefreshColor();
            }
        }
        sealed class Panel {
            internal Icon icon;
            internal int skill;
            internal Combat banner;
            internal Image bonusImage,titleImage;
            internal bool battle;
            internal readonly Layer frame,glow,attackGlow,bonus,badge,title;
            internal readonly Generation generation;
            internal Panel(Generation g){
                generation=g;
                frame=new(g);glow=new(g);attackGlow=new(g);bonus=new(g);badge=new(g);title=new(g);
            }
            internal void Clear(){frame.Clear();glow.Clear();attackGlow.Clear();bonus.Clear();badge.Clear();title.Clear();}
            internal void Refresh(){
                frame.Refresh();glow.Refresh();attackGlow.Refresh();
                bonus.Refresh();badge.Refresh();title.Refresh();
            }
        }
        static readonly Dictionary<IntPtr,Panel> painted=new();
        static Action<string> info,warn;
        static bool reported;
        static void Error(Exception e){
            if(!reported){reported=true;warn("Kept original frame: "+e.GetBaseException().Message);}
        }
        static bool Concealed(Icon icon)=>icon.cg_hiddenUI&&icon.cg_hiddenUI.alpha>.99f&&icon.cg_hiddenUI.gameObject.activeInHierarchy;
        static void Bind(Icon icon,int id,Image bonus=null,Image title=null,bool battle=false,Combat banner=null,SkillModel model=null){
            if(!running||Busy(icon))return;
            if(!bindings.ContainsKey(icon.Pointer))Rebase(icon,Owner.Identity(icon,icon.img_skillIcon,null,null,null,id));
            Mark(icon);
            if(Concealed(icon))id=0;
            var key=icon.Pointer;
            if(painted.Remove(key,out var old))old.Clear();
            Art.Bind(icon.img_skillIcon,id,icon,banner,model);
            int tier=Plan.Tier(id,out var kind);
            if(tier==0)return;
            var panel=new Panel(Binding(icon)){icon=icon,skill=id,banner=banner,bonusImage=bonus,titleImage=title,battle=battle};
            try{
                panel.frame.Set(icon.img_skillIconFrame,kind,tier);
                // A pooled button may bind the icon before the frame arrives.
                painted[key]=panel;
                panel.glow.Set(icon.img_skillIconGlowFrame,kind,tier,true);
                panel.attackGlow.Set(icon.img_attackGlowFrame,kind,tier,true);
                if(battle)panel.bonus.Tint(bonus,kind);else panel.bonus.SetBonus(bonus,kind);
                panel.badge.SetBadge(icon._attackTypeIcon,kind);
                panel.title.Title(title,kind,battle);
            }catch{panel.Clear();painted.Remove(key);throw;}
        }
        static void StaticBinding(Behaviour host,Icon icon,SkillModel model,int id){
            Rebase(host,Owner.Identity(host,icon,null,null,model,id));
            if(icon)Rebase(icon,Owner.Identity(icon,icon.img_skillIcon,null,null,model,id));
        }
        static int Id(Box box)=>box?.skillModel?.GetID()??box?.skillUIData?._id??0;
        static void Slot(UnitInformationSkillSlot __instance,Box __0){
            if(!FinishBind(__instance))return;
            try{StaticBinding(__instance,__instance._skillIcon?._skillIconUI,__0?.skillModel,Id(__0));}catch(Exception e){Error(e);return;}
            Coins.Slot(__instance,__0);
            try{var ui=__instance._skillIcon;Bind(ui?._skillIconUI,Id(__0),ui?.img_bonusCoinPanel,model:__0?.skillModel);}catch(Exception e){Error(e);}
        }
        static void Content(UnitInformationSkillContent __instance,Box __0){
            if(!FinishBind(__instance))return;
            try{StaticBinding(__instance,__instance._skillIcon?._skillIconUI,__0?.skillModel,Id(__0));}catch(Exception e){Error(e);return;}
            Coins.Content(__instance,__0);
            try{
                int id=Id(__0);
                if(Rules.Skill(id))SkillTabs.Pending=true;
                var ui=__instance._skillIcon;
                Titles.Bind(__instance._skillNameUI?.tmp_skillName,id,ui?._skillIconUI);
                Bind(ui?._skillIconUI,id,ui?.img_bonusCoinPanel,__instance._skillNameUI?.img_skillNamePanel,model:__0?.skillModel);
            }catch(Exception e){Error(e);}
        }
        // SelectButton updates selection before the existing content callbacks. Wait until
        // LateUpdate so a pooled manager has finished setting both its data and its visuals.
        static class SkillTabs {
            internal static bool Pending;
            static readonly List<UnitInformationTabManager> managers=new();
            static readonly Dictionary<IntPtr,Tint> active=new();
            static readonly List<IntPtr> retired=new();
            sealed class Tint {
                internal Image image;
                internal Generation generation;
                internal Sprite sprite;
                internal Material material;
                internal Color original,applied;
                internal int lastSeen;
                internal void Undo(){
                    if(!image||!generation.current||image.sprite!=sprite||image.material!=material||!Near(image.color,applied))return;
                    original.a=image.color.a;
                    image.color=original;
                }
            }
            internal static void Release(IntPtr key){
                retired.Clear();
                foreach(var item in active)if(item.Value.generation.identity.host==key)retired.Add(item.Key);
                foreach(var k in retired)if(active.Remove(k,out var tint))tint.Undo();
            }
            static void Paint(Generation g,Image image,Color native,Color target){
                if(!image||image.m_OverrideSprite||g==null)return;
                var current=image.color;
                if(active.TryGetValue(image.Pointer,out var old)){
                    if(old.generation==g&&old.image==image&&image.sprite==old.sprite&&image.material==old.material&&Near(current,old.applied) && Near(target,old.applied)){
                        old.lastSeen=Time.frameCount;
                        return;
                    }
                    old.Undo();active.Remove(image.Pointer);
                    current=image.color;
                }
                if(!Near(current,native)||Near(current,target))return;
                target.a=current.a;
                active[image.Pointer]=new Tint{generation=g,sprite=image.sprite,material=image.material,image=image,original=current,applied=target,lastSeen=Time.frameCount};
                image.color=target;
            }
            static bool Update(UnitInformationTabManager manager){
                if(!manager||!manager.isActiveAndEnabled ||
                   manager._currentTabType!=UnitInformation.Tab.TAB_TYPE.SKILL_PERSONALITY ||
                   manager._dataManager?.GetUnitId()!=Rules.Identity)return false;
                var bar=manager._skillTypeButtonManager;
                if(!bar||!bar.isActiveAndEnabled||!bar._isActive)return false;
                var list=bar._skillTypeButtonList;
                var palette=UIColorManager._instance;
                if(list==null||!palette)return true;
                int count=Math.Min(3,Math.Min(bar._usingButtonCount,list.Count));
                for(int i=0;i<count;i++){
                    var button=list[i];
                    if(!button||Busy(button))continue;
                    var g=Rebase(button,Owner.Identity(button,button.img_overlayFoucused,null,null,null,Rules.TabSkill(button._buttonIdx),button._isUseEgoType));
                    if(button._buttonIdx!=i||button._isUseEgoType||!button.isActiveAndEnabled)continue;
                    Plan.Tier(Rules.TabSkill(i),out var kind);
                    // Native SetSelectedState and SetHighlight both read _InputColor.
                    var color=palette.GetAttributeTypeColor(kind);
                    Paint(g,button.img_overlayFoucused,button._InputColor,color);
                    Paint(g,button.img_overlayHOver,button._InputColor,color);
                }
                return true;
            }
            internal static void Refresh(){
                try{
                    if(Pending){
                        Stop();
                        managers.AddRange(Images.Visible<UnitInformationTabManager>());
                    }
                    for(int i=managers.Count-1;i>=0;i--)
                        if(!Update(managers[i]))managers.RemoveAt(i);
                    retired.Clear();
                    foreach(var pair in active)if(pair.Value.lastSeen!=Time.frameCount)retired.Add(pair.Key);
                    foreach(var key in retired)if(active.Remove(key,out var item))item.Undo();
                }catch(Exception e){Stop();Error(e);}
            }
            internal static void Stop(){
                foreach(var item in active.Values)try{item.Undo();}catch(Exception e){Error(e);}
                active.Clear();managers.Clear();Pending=false;
            }
        }
        static void TabBound(UnitInformationPersonalitySkillTypeButton __instance){
            if(FinishBind(__instance))SkillTabs.Pending=true;
        }
        static void Display(SkillIconUIWithText __instance,Box __0){
            if(!FinishBind(__instance))return;
            try{Bind(__instance._skillIconUI,Id(__0),__instance.img_bonusCoinPanel,model:__0?.skillModel);}catch(Exception e){Error(e);}
        }
        static void TextSkill(SkillIconUIWithText __instance,SkillModel __0){
            if(!FinishBind(__instance))return;
            try{Bind(__instance._skillIconUI,__0?.GetID()??0,__instance.img_bonusCoinPanel,model:__0);}catch(Exception e){Error(e);}
        }
        static void Upgrade(UnitInformationUpdatedSkillBox __instance,Box __0){
            if(!FinishBind(__instance))return;
            try{StaticBinding(__instance,__instance._skillIconUI,__0?.skillModel,Id(__0));}catch(Exception e){Error(e);return;}
            Coins.UpdateBox(__instance,__0);
            try{
                int id=Id(__0);
                Titles.Bind(__instance.tmp_skillName,id,__instance._skillIconUI);
                Bind(__instance._skillIconUI,id,__instance.img_bonusCoinPanel,__instance.img_skillNamePanel,model:__0?.skillModel);
            }catch(Exception e){Error(e);}
        }
        static void UpgradeModel(UnitInformationUpdatedSkillBox __instance,SkillModel __0){
            if(!FinishBind(__instance))return;
            try{StaticBinding(__instance,__instance._skillIconUI,__0,__0?.GetID()??0);}catch(Exception e){Error(e);return;}
            Coins.Updated(__instance,__0);
            try{
                int id=__0?.GetID()??0;
                Titles.Bind(__instance.tmp_skillName,id,__instance._skillIconUI);
                Bind(__instance._skillIconUI,id,__instance.img_bonusCoinPanel,__instance.img_skillNamePanel,model:__0);
            }catch(Exception e){Error(e);}
        }
        static void Reset(Icon __instance){
            if(!FinishBind(__instance))return;
            try{previews.Remove(__instance.Pointer);Bind(__instance,0);}catch(Exception e){Error(e);}
        }
        // The live banner is pooled. An extra attack can switch skills between two
        // reveals on the same object. Bind to the skill being presented, never its slot.
        static int LiveId(Combat ui)=>Owner.Shown(ui);
        static void Live(Combat ui,int id){
            if(!running||Busy(ui))return;
            if(!LiveOwner(ui,id))id=0;
            var stamp=Owner.BannerIdentity(ui);
            if(Changed(ui,stamp)){
                // An action can change without InitData. Drop all prior ownership.
                EndGeneration(bindings[ui.Pointer]);
                if(ui._skillIconUI)Retire(ui._skillIconUI);
                if(ui._coinUI)Retire(ui._coinUI);
                Titles.Release(ui.Pointer);PowerClear(ui);
            }
            Rebase(ui,stamp);
            if(ui._skillIconUI){
                var icon=ui._skillIconUI;
                Rebase(icon,stamp with {host=icon.Pointer,image=icon.img_skillIcon?icon.img_skillIcon.Pointer:IntPtr.Zero});
            }
            liveHosts[ui.Pointer]=ui;Mark(ui);
            bool refreshPower=!liveIds.TryGetValue(ui.Pointer,out int previous)||previous!=id;
            if(refreshPower)PowerClear(ui);
            if(Rules.Skill(id))liveIds[ui.Pointer]=id;else liveIds.Remove(ui.Pointer);
            Titles.CommandBanner(ui,id);
            if(ui._coinUI){
                Rebase(ui._coinUI,stamp with {host=ui._coinUI.Pointer,image=ui._coinUI.Pointer});
                Coins.Sync(ui._coinUI,id);
            }
            Bind(ui._skillIconUI,id,ui._coinScaleTxtPair?._icon,ui.img_skillNameField,true,ui,Owner.BannerEvade(ui));
            if(refreshPower&&id!=0)PowerApply(ui,true);
        }
        static void StartLive(Combat __instance){
            try{if(FinishBind(__instance)){PreparePlan();LiveRefresh(__instance);}}catch(Exception e){Error(e);}
        }
        static void LiveText(Combat __instance,int __0)=>LiveRefresh(__instance);
        static void LiveModel(AnimatedSkillIcon __instance,SkillModel __1){
            try{
                var ui=__instance._skillAndCoinUI;
                bool linked=ui&&ui._skillIconUI==__instance;
                if(linked)Owner.BannerModel(ui,__1);
                if(!FinishBind(__instance))return;
                if(linked){PreparePlan();LiveRefresh(ui);}
                else Bind(__instance,__1?.GetID()??0,null,null,true,model:__1);
            }catch(Exception e){Error(e);}
        }
        static void LiveRefresh(Combat __instance){
            try{
                if(!running||rendering||Busy(__instance))return;
                Owner.Sample();
                Live(__instance,LiveId(__instance));
            }catch(Exception e){Error(e);}
        }
        static void Flip(AnimatedSkillIcon __instance){
            try{
                var ui=__instance._skillAndCoinUI;
                if(ui&&ui._skillIconUI==__instance)LiveRefresh(ui);
                else if(painted.TryGetValue(__instance.Pointer,out var p)){
                    int id=Observed(__instance);
                    Bind(__instance,id>0?id:p.skill,null,null,true);
                }
            }catch(Exception e){Error(e);}
        }
        static void LiveEnd(Combat __instance){
            if(!FinishBind(__instance))return;
            try{Owner.BannerModel(__instance,null);Owner.Extra(__instance,0);}catch(Exception e){Error(e);}
        }
        // These hosts do not retain the source action after SetData. Keep the
        // attacking side only, scoped to this icon until release or rebinding.
        sealed class Preview {
            internal TargettingSkillInfo_Base aim;
            internal TargettingDetail detail;
            internal Icon icon;
            internal BattleActionModel bound;
            internal UnitSinModel sin;
            internal int skill;
            internal BattleActionModel Action=>Owner.Action(bound,sin);
            internal Owner.Hand hand;
            internal int Read(){
                sin=hand.Current(sin);
                var action=Action;
                return EvadeArt.Matches(sin,action)?EvadeArt.Id:Owner.BoundId(0,action,sin);
            }
            internal Fingerprint Stamp=>Owner.Identity(icon,icon.img_skillIcon,sin,Action);
            internal void RebaseHosts(){
                if(icon)Rebase(icon,Stamp);
                var host=aim?(Behaviour)aim:detail?detail._skillDetail:null;
                if(host)Rebase(host,Owner.Identity(host,icon,sin,Action));
            }
            internal void Paint(int id){
                skill=id;
                if(aim)Target(aim,id,Action?._skill);
                else if(detail){
                    DetailPaint(detail._skillDetail,id,icon);
                    Bind(icon,id,null,null,true,model:Action?._skill);
                }
            }
            internal void Sync(){
                if(aim)Coins.SyncPreview(aim,skill,aim._coinImageList);
                else if(detail&&detail._skillDetail)
                    Coins.SyncPreview(detail._skillDetail,skill,detail._skillDetail._coinImgSlotList);
            }
        }
        static readonly Dictionary<IntPtr,Preview> previews=new();
        static void Watch(Preview p){
            PreparePlan();
            if(p.aim)Owner.BindDetail(p.aim,p.sin,p.bound);
            if(p.detail){
                Owner.BindDetail(p.detail,p.sin,p.bound);
                Owner.BindDetail(p.detail._skillDetail,p.sin,p.bound);
            }
            p.hand=new Owner.Hand(p.sin);
            int id=p.Read();
            p.RebaseHosts();
            if(p.icon){
                if(Rules.ThirdFamily(id))previews[p.icon.Pointer]=p;
                else previews.Remove(p.icon.Pointer);
            }
            p.Paint(id);
            p.Sync();
        }
        static int Observed(Icon icon){
            int cached=icon._currentSetSkillId;
            if((cached<=0||Rules.ThirdFamily(cached))&&previews.TryGetValue(icon.Pointer,out var p))return p.skill;
            return cached;
        }
        static void RefreshPreviews(){
            prune.Clear();
            foreach(var pair in previews){
                if(rendering&&!dirty.Contains(pair.Key))continue;
                var p=pair.Value;
                if(!p.icon||(!p.aim&&!p.detail)||(p.aim&&p.aim._skillIconUI!=p.icon)||
                   (p.detail&&p.detail._skillIconUI!=p.icon)){prune.Add(pair.Key);continue;}
                if(p.aim?!p.aim.isActiveAndEnabled:!p.detail.isActiveAndEnabled)continue;
                int cached=p.icon._currentSetSkillId;
                if(cached>0&&!Rules.ThirdFamily(cached)){prune.Add(pair.Key);continue;}
                int id=p.Read();
                if(Changed(p.icon,p.Stamp)){
                    p.RebaseHosts();p.Paint(id);
                }
                if(id!=p.skill||(!Concealed(p.icon)&&
                   (!painted.TryGetValue(pair.Key,out var panel)||panel.skill!=id)))p.Paint(id);
                p.Sync();
                if(!Rules.ThirdFamily(id))prune.Add(pair.Key);
            }
            foreach(var key in prune)previews.Remove(key);
        }
        static void Forecast(TargettingSkillInfo_Base __instance,BattleActionModel __0){
            if(!FinishBind(__instance))return;
            try{Watch(new Preview{aim=__instance,icon=__instance._skillIconUI,bound=__0,sin=__0?._sin});}catch(Exception e){Error(e);}
        }
        static void Aim(TargettingSkillInfo_Base __instance,SkillModel __1){
            try{Target(__instance,__1?.GetID()??0,__1);}catch(Exception e){Error(e);}
        }
        static void AimIcon(TargettingDetail __instance,SkillModel __1){
            try{Bind(__instance._skillIconUI,__1?.GetID()??0,null,null,true,model:__1);}catch(Exception e){Error(e);}
        }
        static void CheckChoice(PersonalityChoiceSelectedSkillUI __instance,SkillModel __0){
            if(!FinishBind(__instance))return;
            try{StaticBinding(__instance,__instance._skillInfo,__0,__0?.GetID()??0);}catch(Exception e){Error(e);return;}
            Coins.Choice(__instance,__0);
            try{
                int id=__0?.GetID()??0;
                Titles.Bind(__instance._skillNameText,id,__instance._skillInfo);
                Bind(__instance._skillInfo,id,__instance._skillCoinScaleBGImage,__instance._skillNameBGImage,true,model:__0);
            }catch(Exception e){Error(e);}
        }
        static void Button(SkillIconUIButton __instance,SkillModel __1){
            if(!FinishBind(__instance))return;
            try{Bind(__instance._skillIcon,__1?.GetID()??0,__instance.img_coinScalePanel,null,true,model:__1);}catch(Exception e){Error(e);}
        }
        // Small panels without a SkillIconUI: remember only images changed by this plugin.
        sealed class Strip {
            internal Generation generation;
            internal bool gold,disabled;
            internal NewOperationSinSlot card;
            internal NewOperationBattleViewSinSlot battleSlot;
            internal bool SameCard(OperationSkillSlot slot){
                if(card&&card._skillSlot==slot&&card._unitSin!=null&&card._unitSin.Pointer!=sin?.Pointer)return false;
                if(battleSlot&&battleSlot._skillSlot==slot&&battleSlot._sinAction?.currentSelectSin is {} current&&
                   current.Pointer!=sin?.Pointer)return false;
                return true;
            }
            internal Owner.Hand hand;
            internal void Follow(UnitSinModel source){
                sin=source;hand=new Owner.Hand(source);
            }
            internal Behaviour owner;
            internal UnitSinModel sin;
            internal int skill;
            internal bool ended,dimmed,shaderMuted;
            internal Color dimColor;
            internal void InitChain(OperationSkillSlot slot,bool used){
                ended=used;
                card=slot.GetComponentInParent(Il2CppInterop.Runtime.Il2CppType.Of<NewOperationSinSlot>())?.TryCast<NewOperationSinSlot>();
                if(!card)battleSlot=slot.GetComponentInParent(Il2CppInterop.Runtime.Il2CppType.Of<NewOperationBattleViewSinSlot>())?.TryCast<NewOperationBattleViewSinSlot>();
                ReadState(slot);
            }
            void ReadState(OperationSkillSlot slot){
                // This Image is never tinted by the plugin. The native setter
                // writes 0.5 RGB to _changedColorList and may also drive HSV.
                var art=slot.img_skillIcon;
                var color=art?art.color:Color.white;
                bool shaded=Rules.Shaded(color.r,color.g,color.b);
                dimmed=ended||shaded;
                dimColor=shaded?color:Color.gray;
                var hsv=slot._hsvModifier;
                shaderMuted=hsv&&hsv.isActiveAndEnabled&&(hsv.saturation<.98f||hsv.valueBrightness<.98f);
            }
            internal readonly List<Layer> layers=new();
            internal Layer Add(){
                var l=new Layer(generation){chain=owner is OperationSkillSlot?this:null};
                layers.Add(l);return l;
            }
            internal void Clear(){foreach(var layer in layers)layer.Clear();}
            internal void Refresh(){
                if(owner is OperationSkillSlot slot)ReadState(slot);
                foreach(var layer in layers)layer.Refresh();
            }
        }
        static readonly Dictionary<IntPtr,Strip> strips=new();
        static Strip Prepare(Behaviour owner,int id,out ATTRIBUTE_TYPE kind,out int tier){
            tier=Plan.Tier(id,out kind);
            if(!running||Busy(owner))return null;
            if(strips.Remove(owner.Pointer,out var old))old.Clear();
            if(tier==0)return null;
            Mark(owner);return strips[owner.Pointer]=new Strip{owner=owner,skill=id,generation=Binding(owner)};
        }
        static void Fields(Behaviour owner,int id,params Image[] images){
            var strip=Prepare(owner,id,out var kind,out _);
            if(strip==null)return;
            foreach(var image in images)if(image)strip.Add().Tint(image,kind);
        }
        static void Quick(UnitInformationSkillSummaryPanel __instance,Box __0){
            if(!FinishBind(__instance))return;
            try{
                int id=Id(__0);
                Titles.Bind(__instance.tmp_skillName,id,__instance._skillContent?._skillIcon?._skillIconUI);
                var strip=Prepare(__instance,id,out var kind,out _);
                if(strip==null)return;
                var list=__instance._AttributeColorApplyTarget;
                if(list!=null)for(int j=0;j<list.Count;j++)strip.Add().Tint(list[j],kind);
            }catch(Exception e){Error(e);}
        }
        static void DetailPaint(TargettingSkillDetail ui,int id,Icon icon){
            if(!ui)return;
            Titles.Bind(ui.tmp_name,id,icon);
            if(Plan.Tier(id,out _)==0)detailIds.Remove(ui.Pointer);else detailIds[ui.Pointer]=id;
            Number(ui,ui.tmp_minPower,id);Number(ui,ui.tmp_maxPower,id);
            Fields(ui,id,ui.img_nameFrame,ui.img_coinScaleField,
                   ui.img_coinTitleFrame,ui.img_KeywordTitleFrame);
        }
        static void DetailAction(TargettingDetail __instance,BattleActionModel __0){
            if(!FinishBind(__instance))return;
            try{Watch(new Preview{detail=__instance,icon=__instance._skillIconUI,bound=__0,sin=__0?._sin});}catch(Exception e){Error(e);}
        }
        static void DetailSin(TargettingDetail __instance,UnitSinModel __0){
            if(!FinishBind(__instance))return;
            try{Watch(new Preview{detail=__instance,icon=__instance._skillIconUI,sin=__0});}catch(Exception e){Error(e);}
        }
        static void CoinTitle(SkillInfo_CoinDetail __instance,UnitSinModel __0){
            if(!FinishBind(__instance))return;
            try{SinTitle(__instance,__0,__instance._titleFrameImage,null);}catch(Exception e){Error(e);}
        }
        static void KeywordTitle(SkillInfo_KeywordDetail __instance,UnitSinModel __0){
            if(!FinishBind(__instance))return;
            try{SinTitle(__instance,__0,__instance._titleFrameImage,__instance._nameText);}catch(Exception e){Error(e);}
        }
        static void SinTitle(Behaviour owner,UnitSinModel sin,Image frame,TMPro.TextMeshProUGUI label){
            Owner.BindDetail(owner,sin);
            Rebase(owner,Owner.Identity(owner,null,sin,Owner.Action(null,sin)));
            int id=Owner.BoundId(0,Owner.Action(null,sin),sin);
            Titles.Bind(label,id,null,owner);
            Fields(owner,id,frame);
            if(Rules.ThirdFamily(id)&&strips.TryGetValue(owner.Pointer,out var strip))strip.Follow(sin);
        }
        static void Upper(SkillUpperDataUI __instance,SkillModel __2){
            if(!FinishBind(__instance))return;
            try{
                var strip=Prepare(__instance,__2?.GetID()??0,out var kind,out _);
                if(strip==null)return;
                strip.Add().SetBadge(__instance.img_atkTypeIcon,kind,true);
                strip.Add().Tint(__instance.img_atkTypeBg,kind);
                var list=__instance._attrColorTargets;
                if(list!=null)for(int i=0;i<list.Length;++i){
                    var img=list[i];
                    if(img && img!=__instance.img_attrTypeIcon && img!=__instance.img_attrResistValue &&
                       img!=__instance.img_atkResistValue && img!=__instance.img_atkTypeIcon &&
                       img!=__instance.img_atkTypeBg)strip.Add().Tint(img,kind);
                }
            }catch(Exception e){Error(e);}
        }
        static int ChainId(OperationSkillSlot slot,UnitSinModel sin){
            if(sin==null||Rules.Tier(sin._skillId)==0)return 0;
            var image=slot.img_skillIcon;
            if(image&&image.sprite&&Rules.GuardArt(image.sprite.name))return 0;
            var action=Owner.Action(null,sin);
            if(!Owner.Eligible(sin,action))return 0;
            int cached=slot._skill?.GetID()??0;
            if(cached>0&&cached!=sin._skillId&&!(Rules.ThirdFamily(cached)&&Rules.ThirdFamily(sin._skillId)))return 0;
            return Owner.BoundId(cached,action,sin);
        }
        static Fingerprint ChainStamp(OperationSkillSlot slot,UnitSinModel sin,bool ego=false)=>
            Owner.Identity(slot,slot.img_skillIcon,sin,Owner.Action(null,sin),slot._skill,0,ego);
        static void Defense(OperationSkillSlot slot,UnitSinModel sin,bool ego=false){
            Retire(slot);
            if(ego||sin?._skillId!=EvadeArt.Id)return;
            var action=Owner.Action(null,sin);
            if(!EvadeArt.Matches(sin,action,slot._skill))return;
            Rebase(slot,ChainStamp(slot,sin));
            Art.Bind(slot.img_skillIcon,EvadeArt.Id,slot,model:slot._skill??action?._skill,defense:sin);
        }
        static void ClearChain(OperationSkillSlot __instance)=>FinishBind(__instance);
        static void ChainSkill(OperationSkillSlot __instance,UnitSinModel __0,bool __1){
            if(!FinishBind(__instance))return;
            try{
                if(__1||ChainId(__instance,__0)==0){Defense(__instance,__0,__1);return;}
                Rebase(__instance,ChainStamp(__instance,__0,__1));
                PreparePlan();
                PaintChain(__instance,__0,false,false,false);
            }catch(Exception e){Error(e);}
        }
        static void Chain(OperationSkillSlot __instance)=>UpdateChain(__instance,null);
        static void ChainStart(OperationSkillSlot __instance)=>UpdateChain(__instance,UI_SKILLSLOT_BATTLESTATE.STARTACTION);
        static void ChainEnd(OperationSkillSlot __instance)=>UpdateChain(__instance,UI_SKILLSLOT_BATTLESTATE.ENDACTION);
        static void ChainBattle(OperationSkillSlot __instance,UI_SKILLSLOT_BATTLESTATE __0)=>UpdateChain(__instance,__0);
        static void BattleState(NewOperationBattleViewSinSlot __instance,UI_SKILLSLOT_BATTLESTATE __0){
            try{
                var slot=__instance._skillSlot;
                if(!slot)return;
                if(strips.TryGetValue(slot.Pointer,out var strip)&&__instance._sinAction?.currentSelectSin is {} sin&&
                   sin.Pointer!=strip.sin?.Pointer){Defense(slot,sin);return;}
                UpdateChain(slot,__0);
            }catch(Exception e){Error(e);}
        }
        static void UpdateChain(OperationSkillSlot slot,UI_SKILLSLOT_BATTLESTATE? state){
            try{
                if(!running||!slot)return;
                Mark(slot);
                if(Busy(slot)||!strips.TryGetValue(slot.Pointer,out var old)||old.owner!=slot)return;
                var sin=old.hand.Current(old.sin);
                old.sin=sin;
                if(sin==null||!old.SameCard(slot)){Retire(slot);return;}
                if(ChainId(slot,sin)==0){Defense(slot,sin);return;}
                bool ended=state.HasValue?state==UI_SKILLSLOT_BATTLESTATE.ENDACTION:old.ended;
                bool disabled=state.HasValue?state is UI_SKILLSLOT_BATTLESTATE.DEAD or UI_SKILLSLOT_BATTLESTATE.BREAK or
                    UI_SKILLSLOT_BATTLESTATE.ERODE:old.disabled;
                bool gold=state.HasValue?state==UI_SKILLSLOT_BATTLESTATE.STARTACTION:old.gold;
                var fingerprint=ChainStamp(slot,sin);
                if(Changed(slot,fingerprint)){
                    Retire(slot);Rebase(slot,fingerprint);
                    if(!state.HasValue)ended=disabled=gold=false;
                }
                if(ended)Owner.End(Owner.Action(null,sin));
                PaintChain(slot,sin,ended,gold,disabled);
            }catch(Exception e){Error(e);}
        }
        static void PaintChain(OperationSkillSlot __instance,UnitSinModel sin,bool used,bool gold,bool disabled){
            int id=ChainId(__instance,sin);
            if(Rules.Tier(id)==0){Defense(__instance,sin);return;}
            if(id!=Rules.S8||disabled)StarSmoke.Release(__instance.Pointer);
            var strip=Prepare(__instance,id,out var kind,out int tier);
            if(strip==null)return;
            strip.Follow(sin);
            var glow=__instance._glowFrameImage;
            strip.gold=gold||!used&&glow&&Rules.Gold(glow.color.r,glow.color.g,glow.color.b);
            strip.disabled=disabled;
            strip.InitChain(__instance,used);
            if(!strip.SameCard(__instance)){Retire(__instance);return;}
            Art.Bind(__instance.img_skillIcon,disabled?0:id,__instance);
            strip.Add().Set(__instance.img_skillFrame,kind,tier);
            strip.Add().Set(glow,kind,tier,true);
            strip.Add().Tint(__instance.img_atkTypeIconBg,kind);
            strip.Add().SetBadge(__instance.img_atkTypeicon,kind,true);
        }
        static void Roster(MainUI.PersonalitySlotSkillInfoItem __instance,SkillStaticData __0,int __1){
            if(!FinishBind(__instance))return;
            try{int id=__0?.id??0;Fields(__instance,id,__instance.img_back);Art.Bind(__instance.img_skillIcon,id,__instance,sync:__1);}catch(Exception e){Error(e);}
        }
        static void RosterReset(MainUI.PersonalitySlotSkillInfoItem __instance){
            if(!FinishBind(__instance))return;
            try{Fields(__instance,0);Art.Bind(__instance.img_skillIcon,0,__instance);}catch(Exception e){Error(e);}
        }

        sealed class PowerLayer {
            internal TextMeshProMaterialSetter setter;
            internal Material instance;
            internal Color before, hdr, paint, high;
            internal Generation generation;
            internal bool changedNormal,changedHdr;
            internal void Restore(){
                if(!generation.current||!setter || !instance || setter._fontMaterialInstance!=instance)return;
                bool changed=false;
                if(changedNormal&&Same(setter.underlayColor,paint)){setter.underlayColor=before;changed=true;}
                if(changedHdr && Same(setter.underlayHdrColor,high)){setter.underlayHdrColor=hdr;changed=true;}
                if(changed)setter.WriteMaterialProperty();
            }
        }
        static bool Same(Color a,Color b)=>Math.Abs(a.r-b.r)<.001f && Math.Abs(a.g-b.g)<.001f && Math.Abs(a.b-b.b)<.001f;
        static bool Near(Color x,Color y)=>Math.Abs(x.r-y.r)<.006f && Math.Abs(x.g-y.g)<.006f && Math.Abs(x.b-y.b)<.006f;
        static bool SameHue(Color x,Color y)=>x.maxColorComponent>0 && y.maxColorComponent>0 &&
            Near(x*(1f/x.maxColorComponent),y*(1f/y.maxColorComponent));
        static readonly Dictionary<IntPtr,PowerLayer> power=new();
        static readonly Dictionary<IntPtr,int> liveIds=new();
        static readonly Dictionary<IntPtr,Combat> liveHosts=new();
        static readonly Dictionary<IntPtr,int> detailIds=new();
        static bool powerLogged;
        static void PowerClear(Combat ui){
            if(ui && power.Remove(ui.Pointer,out var p))p.Restore();
        }
        static void PowerInit(Combat __instance)=>PowerApply(__instance,true);
        static void PowerColor(Combat __instance,COIN_UI_STATE __1)=>PowerApply(__instance,__1==COIN_UI_STATE.FRONT);
        static void PowerSide(Combat __instance,bool __0)=>PowerApply(__instance,__0);
        static void PowerApply(Combat ui,bool normal){
            try{
                if(!running||Busy(ui))return;
                if(Changed(ui,Owner.BannerIdentity(ui))){Mark(ui);return;}
                var s=ui._skillPowerResultMaterialSetter;
                int id=LiveId(ui);
                if(!normal||!LiveOwner(ui,id)){PowerClear(ui);return;}
                if(Plan.Tier(id,out var kind)==0){PowerClear(ui);return;}
                var pal=UIColorManager._instance;
                if(!s || !pal || !s._fontMaterialInstance || s._fontMaterialInstance==s._fontMaterialReference ||
                   s._fontMaterialInstance==s.originMat)return;
                var p=new PowerLayer{generation=Binding(ui),setter=s,instance=s._fontMaterialInstance,before=s.underlayColor,
                    hdr=s.underlayHdrColor,changedHdr=s.underlayHdrColorOn};
                if(power.TryGetValue(ui.Pointer,out var old)&&old.generation==p.generation&&old.setter==s && old.instance==p.instance){
                    if(old.changedNormal&&Same(p.before,old.paint))p.before=old.before;
                    if(old.changedHdr && Same(p.hdr,old.high))p.hdr=old.hdr;
                }
                // Duel, final and reverse-side paints must survive even if they use FRONT.
                // Match the source palette before replacing an underlay; never touch the glyph.
                if(Plan.Native(id)==ATTRIBUTE_TYPE.NONE)return;
                var native=pal.GetAttributeDamageOutlineColor(Plan.Native(id));
                p.changedNormal=Near(p.before,native);
                p.changedHdr=p.changedHdr&&SameHue(p.hdr,native);
                if(!p.changedNormal&&!p.changedHdr){
                    PowerClear(ui);return;
                }
                p.paint=pal.GetAttributeDamageOutlineColor(kind);
                p.paint.a=p.before.a;
                power[ui.Pointer]=p;
                if(p.changedNormal)s.underlayColor=p.paint;
                if(p.changedHdr){
                    float gain=Plan.HdrGain(p.hdr.maxColorComponent,p.paint.maxColorComponent);
                    p.high=p.paint*gain;p.high.a=p.hdr.a;
                    s.underlayHdrColor=p.high;
                }
                s.WriteMaterialProperty();
                if(!powerLogged){
                    powerLogged=true;
                    info($"[SinclairFrames] Power skill={id} underlay={s.underlayOn} hdr={s.underlayHdrColorOn} glow={s.glowPower:F2} palette={kind}");
                }
            }catch(Exception e){Error(e);}
        }
        // Targetting min/max labels have separate TMP materials. Only replace exact native
        // palette channels on a private copy. Other colours include advantage/disadvantage.
        sealed class NumberPaint {
            internal TMPro.TextMeshProUGUI text;
            internal Material original,local;
            internal Generation generation;
            internal IntPtr owner;
            internal void Clear(){
                if(text && local && text.fontSharedMaterial==local)text.fontSharedMaterial=generation.current?original:text.font?.material;
                if(local)UnityEngine.Object.Destroy(local);
            }
        }
        static readonly Dictionary<IntPtr,NumberPaint> numbers=new();
        static readonly string[] channels={"_UnderlayColor","_OutlineColor"};
        static void Number(Behaviour host,TMPro.TextMeshProUGUI label,int id){
            if(!label||Busy(host))return;
            if(numbers.Remove(label.Pointer,out var prev))prev.Clear();
            if(Plan.Tier(id,out var target)==0)return;
            var palette=UIColorManager._instance;
            var mat=label.fontSharedMaterial;
            if(!mat || !palette)return;
            var src=Plan.Native(id);
            if(src==ATTRIBUTE_TYPE.NONE)return;
            NumberPaint paint=null;
            foreach(var prop in channels){
                if(!mat.HasProperty(prop))continue;
                var color=mat.GetColor(prop);
                Color replacement;
                if(Near(color,palette.GetAttributeDamageOutlineColor(src)))replacement=palette.GetAttributeDamageOutlineColor(target);
                else if(Near(color,palette.GetAttributeTypeFrameColor(src)))replacement=palette.GetAttributeTypeFrameColor(target);
                else continue;
                if(paint==null){
                    paint=new NumberPaint{owner=host.Pointer,generation=Binding(host),text=label,original=mat,local=new Material(mat){hideFlags=HideFlags.HideAndDontSave}};
                    numbers[label.Pointer]=paint;
                }
                replacement.a=color.a;paint.local.SetColor(prop,replacement);
            }
            if(paint!=null)label.fontSharedMaterial=paint.local;
            if(numbers.Count>32)foreach(var key in numbers.Where(x=>!x.Value.text).Select(x=>x.Key).ToArray()){
                numbers[key].Clear();numbers.Remove(key);
            }
        }
        static void Target(TargettingSkillInfo_Base ui,int id,SkillModel model=null){
            Titles.Bind(ui._tmp_skillName,id,ui._skillIconUI);
            Bind(ui._skillIconUI,id,ui._img_coinScaleField,ui._image_skillNameFrame,true,model:model);
            Number(ui,ui._tmp_minPower,id);Number(ui,ui._tmp_maxPower,id);
        }
        static void AimAgain(TargettingSkillInfo_Base __instance){
            try{
                var icon=__instance._skillIconUI;
                if(icon && painted.TryGetValue(icon.Pointer,out var p))
                    Target(__instance,p.skill);
            }catch(Exception e){Error(e);}
        }
        static void AimName(TargettingSkillInfo_Base __instance,TextData_Skill __0){
            try{
                int.TryParse(__0?.id,out int id);
                Target(__instance,id);
            }catch(Exception e){Error(e);}
        }
        static void DetailAgain(TargettingSkillDetail __instance){
            try{
                if(strips.TryGetValue(__instance.Pointer,out var item) && item.owner==__instance && detailIds.TryGetValue(__instance.Pointer,out int id)){
                    Number(__instance,__instance.tmp_minPower,id);Number(__instance,__instance.tmp_maxPower,id);
                    Fields(__instance,id,__instance.img_nameFrame,__instance.img_coinScaleField,
                           __instance.img_coinTitleFrame,__instance.img_KeywordTitleFrame);
                }
            }catch(Exception e){Error(e);}
        }
        static void Shop(Dungeon.Shop.MirrorDungeonShopChangeSkillSelectionButton __instance,
                         Dungeon.Shop.MirrorDungeonShopChangeSkillSelectionUIData __0){
            if(!FinishBind(__instance))return;
            try{
                Bind(__instance._beforeSkillIconUI,Id(__0?.beforeSkillBoxData),null,__instance._beforeSkillNameUI?.img_skillNamePanel,model:__0?.beforeSkillBoxData?.skillModel);
                Bind(__instance._afterSkillIconUI,Id(__0?.afterSkillBoxData),null,__instance._afterSkillNameUI?.img_skillNamePanel,model:__0?.afterSkillBoxData?.skillModel);
            }catch(Exception e){Error(e);}
        }

        Harmony patches;
        public override bool Unload(){
            running=false;
            if(beforeCanvas!=null)try{Canvas.remove_preWillRenderCanvases(beforeCanvas);}catch(Exception e){Error(e);}
            beforeCanvas=null;
            patches?.UnpatchSelf();
            statusEnabled=false;
            StarSmoke.Stop();SkillTabs.Stop();Coins.Stop();Overhead.Stop();Titles.Stop();Art.Stop();
            SuspendStatuses();
            liveHosts.Clear();skillViews.Clear();effects.Clear();previews.Clear();Owner.Reset();
            foreach(var p in power.Values)try{p.Restore();}catch(Exception e){Error(e);}
            foreach(var p in painted.Values)try{p.Clear();}catch(Exception e){Error(e);}
            foreach(var p in strips.Values)try{p.Clear();}catch(Exception e){Error(e);}
            foreach(var x in numbers.Values)try{x.Clear();}catch(Exception e){Error(e);}
            foreach(var g in bindings.Values)EndGeneration(g);
            bindings.Clear();depth.Clear();transactions.Clear();reverting.Clear();dirty.Clear();
            FieldStop();Layer.Stop();Images.Shutdown();
            numbers.Clear();power.Clear();liveIds.Clear();painted.Clear();strips.Clear();detailIds.Clear();return true;
        }
        public override void Load(){
            info=s=>Log.LogInfo(s);warn=s=>Log.LogWarning(s);
            var h=patches=new Harmony("local.certainsinclair.frames.11018");
            int count=0,total=0;
            void Hook(Type t,string method,int args,string cb,string before=null){
                total++;
                try{
                    var target=AccessTools.GetDeclaredMethods(t).Single(m=>m.Name==method && m.GetParameters().Length==args);
                    var pre=before==null?null:new HarmonyMethod(typeof(Frames),before){priority=Priority.First};
                    h.Patch(target,prefix:pre,postfix:new HarmonyMethod(typeof(Frames),cb){priority=Priority.Last});
                    count++;
                }catch(Exception e){warn(t.Name+"."+method+" "+e.GetBaseException().Message);}
            }
            void Exact(Type t,string name,string method,params Type[] sig){
                total++;
                try{
                    var target=AccessTools.DeclaredMethod(t,name,sig);
                    if(target==null)throw new MissingMethodException(t.Name,name);
                    bool bind=method is nameof(Shop) or nameof(DetailAction) or nameof(DetailSin);
                    h.Patch(target,prefix:bind?new HarmonyMethod(typeof(Frames),nameof(BeginBind)){priority=Priority.First}:null,
                        postfix:new HarmonyMethod(typeof(Frames),method){priority=Priority.Last});
                    count++;
                }catch(Exception e){warn(t.Name+"."+name+" "+e.GetBaseException().Message);}
            }
            Exact(typeof(BuffStaticDataList),"Init",nameof(BuffReady),typeof(LimbusCompany.StaticDataLibs.IStaticDataJson));
            Hook(typeof(StageController),"CompleteCommand",0,nameof(Committed),nameof(Freeze));
            Hook(typeof(BattleActionModel),"OnCancelAction",0,nameof(Cancelled),nameof(Cancelling));
            Hook(typeof(BattleActionModel),"ReturnPreviousSkill",0,nameof(Returned),nameof(Returning));
            Exact(typeof(NewOperationBattleViewSinSlot),"SetSlotState",nameof(BattleState),typeof(UI_SKILLSLOT_BATTLESTATE));
            Hook(typeof(UnitActionSlotUI),"SetData",1,nameof(HeadBound),nameof(BeginBind));
            Hook(typeof(UnitInformationPersonalitySkillTypeButton),"SetData",2,nameof(TabBound),nameof(BeginBind));
            Exact(typeof(Combat),"StopRollSkillIcon",nameof(LiveRefresh),typeof(COIN_UI_STATE),typeof(OPERATOR_TYPE));
            Exact(typeof(Combat),"SetSkillPowerTextMat",nameof(PowerInit));
            Exact(typeof(Combat),"UpdateSkillPowerTextColor",nameof(PowerColor),typeof(int),typeof(COIN_UI_STATE),typeof(bool),typeof(bool));
            Exact(typeof(Combat),"UpdateSkillPowerTextBySide",nameof(PowerSide),typeof(bool),typeof(bool));
            var aim=typeof(TargettingSkillInfo_Base);
            var detail=typeof(TargettingSkillDetail);
            Exact(aim,"SetCoinScaleData",nameof(AimAgain),typeof(string),typeof(OPERATOR_TYPE),typeof(ATTRIBUTE_TYPE));
            Exact(aim,"SetSkillName",nameof(AimName),typeof(TextData_Skill),typeof(int));
            Exact(aim,"SetMinMaxTextMaterial",nameof(AimAgain),typeof(Material),typeof(Material));
            Exact(aim,"SetMinMaxTextColor",nameof(AimAgain),typeof(Color),typeof(Color));
            Exact(aim,"SetMinMaxTextOutlineColor",nameof(AimAgain),typeof(Color),typeof(Color));
            Exact(detail,"SetCoinScaleData",nameof(DetailAgain),typeof(int),typeof(OPERATOR_TYPE),typeof(ATTRIBUTE_TYPE));
            Exact(detail,"SetMinMaxTextMaterial",nameof(DetailAgain),typeof(Material),typeof(Material));
            Exact(detail,"SetMinMaxTextColor",nameof(DetailAgain),typeof(Color),typeof(Color));
            var slot=typeof(OperationSkillSlot);
            Exact(slot,"SetSkillDataState",nameof(Chain),typeof(UI_SKILL_CHARACTERSTATE),typeof(int));
            Exact(slot,"SetSkillDataState_Battle",nameof(Chain),typeof(UI_SKILL_CHARACTERSTATE));
            Exact(slot,"SetSkillPowerState",nameof(Chain),typeof(UI_SKILL_POWERSCALE_STATE));
            Exact(slot,"SetSkillSlotStateNormal",nameof(Chain),typeof(UI_SKILLSLOT_COMMANDSTATE_NORMAL));
            Exact(slot,"SetSkillSlotStateAb",nameof(Chain),typeof(UI_SKILLSLOT_COMMANDSTATE_ABNORMALITY));
            Exact(typeof(Dungeon.Shop.MirrorDungeonShopChangeSkillSelectionButton),"SetData",nameof(Shop),
                typeof(Dungeon.Shop.MirrorDungeonShopChangeSkillSelectionUIData),typeof(Dungeon.Shop.DUNGEON_SHOP_PRODUCE_TYPE));
            Hook(typeof(UnitInformationSkillSlot),"SetData",1,nameof(Slot),nameof(BeginBind));
            Hook(typeof(UnitInformationSkillContent),"SetSkillContentData",1,nameof(Content),nameof(BeginBind));
            Hook(typeof(SkillIconUIWithText),"SetDisplay",1,nameof(Display),nameof(BeginBind));
            Hook(typeof(SkillIconUIWithText),"SetData",2,nameof(TextSkill),nameof(BeginBind));
            Hook(typeof(UnitInformationUpdatedSkillBox),"SetDisplay",1,nameof(Upgrade),nameof(BeginBind));
            Hook(typeof(UnitInformationUpdatedSkillBox),"UpdateSkillContentData",1,nameof(Upgrade),nameof(BeginBind));
            Hook(typeof(UnitInformationUpdatedSkillBox),"SetData",3,nameof(UpgradeModel),nameof(BeginBind));
            Hook(typeof(Icon),"Release",0,nameof(Reset),nameof(BeginBind));
            Hook(typeof(UnitInformationSkillContent),"SetData",2,nameof(Content),nameof(BeginBind));
            Hook(typeof(UnitInformationSkillSummaryPanel),"OpenAndSetData",6,nameof(Quick),nameof(BeginBind));
            Hook(typeof(Combat),"InitData",1,nameof(StartLive),nameof(BeginBind));
            Hook(typeof(Combat),"SetCoinText",6,nameof(LiveText));
            Hook(typeof(Combat),"SetSkillNameUI",0,nameof(LiveRefresh));
            Hook(typeof(Combat),"SetCoinScale",1,nameof(LiveRefresh));
            Hook(typeof(Combat),"UpdateAttrUIColor",1,nameof(LiveRefresh));
            Hook(typeof(Combat),"Close",0,nameof(LiveEnd),nameof(BeginBind));
            Hook(typeof(AnimatedSkillIcon),"SetIcon",2,nameof(LiveModel),nameof(BeginBind));
            Hook(typeof(AnimatedSkillIcon),"SetSkillUI",3,nameof(LiveModel),nameof(BeginBind));
            Hook(typeof(AnimatedSkillIcon),"UpdateSkillIconFrame",2,nameof(Flip));
            Hook(typeof(AnimatedSkillIcon),"SetFront",0,nameof(Flip));
            Hook(typeof(AnimatedSkillIcon),"SetBack",0,nameof(Flip));
            Hook(typeof(TargettingSkillInfo_Base),"SetData",3,nameof(Forecast),nameof(BeginBind));
            Hook(typeof(TargettingSkillInfo_Base),"SetSkillIcon",3,nameof(Aim));
            Hook(typeof(TargettingDetail),"SetSkillIcon",3,nameof(AimIcon));
            Exact(typeof(TargettingDetail),"SetData",nameof(DetailAction),typeof(BattleActionModel),typeof(SinActionModel),typeof(bool));
            Exact(typeof(TargettingDetail),"SetData",nameof(DetailSin),typeof(UnitSinModel),typeof(SinActionModel),typeof(bool));
            Hook(typeof(SkillInfo_CoinDetail),"SetSkillCoinInfoDetail",3,nameof(CoinTitle),nameof(BeginBind));
            Hook(typeof(SkillInfo_KeywordDetail),"SetData",3,nameof(KeywordTitle),nameof(BeginBind));
            Hook(typeof(SkillUpperDataUI),"SetData",4,nameof(Upper),nameof(BeginBind));
            Hook(typeof(PersonalityChoiceSelectedSkillUI),"SetData",2,nameof(CheckChoice),nameof(BeginBind));
            Hook(typeof(SkillIconUIButton),"SetSkillData",2,nameof(Button),nameof(BeginBind));
            Hook(typeof(OperationSkillSlot),"SetSkill",2,nameof(ChainSkill),nameof(BeginBind));
            Hook(typeof(OperationSkillSlot),"SetStartActionSkillIcon",0,nameof(ChainStart));
            Hook(typeof(OperationSkillSlot),"SetEndActionSkillIcon",0,nameof(ChainEnd));
            Hook(typeof(OperationSkillSlot),"SetSkillSlotStateForBattle",1,nameof(ChainBattle));
            Hook(typeof(OperationSkillSlot),"SetAttackTypeInfo",0,nameof(Chain));
            Hook(typeof(MainUI.PersonalitySlotSkillInfoItem),"SetSkill",2,nameof(Roster),nameof(BeginBind));
            Hook(typeof(MainUI.PersonalitySlotSkillInfoItem),"SetDefSkill",2,nameof(Roster),nameof(BeginBind));
            Hook(typeof(MainUI.PersonalitySlotSkillInfoItem),"Clear",0,nameof(RosterReset),nameof(BeginBind));
            Exact(typeof(Icon),"SetHiddenIconActive",nameof(Hidden),typeof(bool));
            try{var goal=AccessTools.GetDeclaredMethods(typeof(BufIconSlot)).Single(x=>x.Name=="SetIcon"&&x.GetParameters().Length==3&&x.GetParameters()[0].ParameterType==typeof(BuffInfo));
                h.Patch(goal,prefix:new HarmonyMethod(typeof(Frames),nameof(BeginBind)),postfix:new HarmonyMethod(typeof(Frames),nameof(StatusSlot)));}catch(Exception e){warn(e.Message);}
            try{var goal=AccessTools.GetDeclaredMethods(typeof(BufIconSlot)).Single(x=>x.Name=="SetIcon"&&x.GetParameters().Length==3&&x.GetParameters()[0].ParameterType==typeof(SubBattleLog_BuffInfo));
                h.Patch(goal,prefix:new HarmonyMethod(typeof(Frames),nameof(BeginBind)),postfix:new HarmonyMethod(typeof(Frames),nameof(StatusLog)));}catch(Exception e){warn(e.Message);}
            // Keep the native detail fallbacks until live data binding has been observed.
            Hook(typeof(UnitInformationBuffIconUI),"SetData",2,nameof(StatusInfo),nameof(BeginBind));
            Hook(typeof(UnitInformationBuffDetailBox),"SetData",2,nameof(StatusDetail),nameof(BeginBind));
            Hook(typeof(BufKeywordUI),"SetData",2,nameof(StatusHint),nameof(BeginBind));
            Hook(typeof(OperationSkillSlot),"Init",1,nameof(ClearChain),nameof(BeginBind));
            // Art rows and grid methods can rebind to an EGO or another personality.
            Hook(typeof(LimtoSkillArtRow),"ShowSkill",3,nameof(RowBound));
            Hook(typeof(LimtoSkillArtRow),"Fill",5,nameof(RowReset));
            Hook(typeof(LimtoSkillIconGrid),"Show",1,nameof(GridBound),nameof(GridReset));
            Hook(typeof(LimtoSkillIconGrid),"ShowIcons",2,nameof(GridBound),nameof(GridReset));
            Hook(typeof(LimtoUIIdentityCard),"SetStart",5,nameof(IdentityGrid));
            Hook(typeof(LimtoUIIdentityCard),"SetSyncTarget",5,nameof(SyncGrid));
            // LimtoSkillIconListUI and personality cards both bind the same concrete slots.
            Hook(typeof(LimtoUIIdentityBandSkill),"Set",4,nameof(BandBound),nameof(BandReset));
            Hook(typeof(LimtoUIIdentityBandSkill),"Clear",0,nameof(BandReset));
            Exact(typeof(LimtoFeature_QueueHud),"GetIcon",nameof(QueueIcon),typeof(SkillModel));
            Hook(typeof(LimtoFeature_QueueHud),"BuildAllyCards",2,nameof(QueueFrames));
            Images.Warn=warn;
            running=true;Coins.Start(h,info,warn);
            AddComponent<FrameTick>();
            try{
                beforeCanvas=(Action)BeforeCanvas;
                Canvas.add_preWillRenderCanvases(beforeCanvas);
            }catch(Exception e){beforeCanvas=null;Error(e);}
            info($"11018 frames, names, battle and follow-ups: {count}/{total} UI callbacks");
        }
    }
}
