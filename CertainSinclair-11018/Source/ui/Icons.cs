using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ProjectMoon.CustomLocalization;
using BattleUI.BattleUnit.SkillInfoUI;
using BattleUI;
using BattleUI.Information;
using BattleUI.Operation;
using BattleUI.BattleUnit;
using Il2CppInterop.Runtime;
using SmokeParticles=Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<UnityEngine.ParticleSystem.Particle>;
using Icon=BattleUI.BattleUnit.SkillIconUI;
using Combat=BattleUI.BattleUnit.SkillInfoUI.SkillAndCoinUI;
using Owner=CertainSinclair.UI220.Live;

namespace CertainSinclair.UI220.Frames {
    public sealed partial class Frames {
        static bool running;
        internal static bool LiveOwner(Combat ui,int id)=>Rules.Skill(id)&&Owner.IsOurs(ui);
        static void Hidden(Icon __instance,bool __0){
            try{
                if(__0)Bind(__instance,0);
                else if(Rules.Skill(__instance._currentSetSkillId))Bind(__instance,__instance._currentSetSkillId);
            }catch(Exception e){Error(e);}
        }
        static Form Branch(Behaviour owner){
            if(Battle225.Limto)return Owner.FieldForm(Rules.S7);
            if(!owner)return Form.Unknown;
            if(previews.TryGetValue(owner.Pointer,out var p))return Owner.ForAction(p.Action);
            if(strips.TryGetValue(owner.Pointer,out var strip)&&strip.sin!=null)
                return Owner.ForAction(Owner.Action(null,strip.sin));
            return Form.Unknown;
        }
        static void StatusSlot(BufIconSlot __instance,BuffInfo __0){
            if(!FinishBind(__instance))return;
            try{Art.Status(__instance.img_icon,__instance,__0);}catch(Exception e){Error(e);}
        }
        static void StatusLog(BufIconSlot __instance,SubBattleLog_BuffInfo __0){
            if(!FinishBind(__instance))return;
            try{
                string key=Rules.StatusKey(__0?.uniqueKeyword.ToString(),__0?.bufID);
                Art.Status(__instance.img_icon,__instance,__0==null?0:Owner.Owner(__0.ownerInstanceID),key);
            }catch(Exception e){Error(e);}
        }
        static void StatusInfo(UnitInformationBuffIconUI __instance,BuffInfo __0){
            if(!FinishBind(__instance))return;
            try{Art.Status(__instance.img_icon,__instance,__0);}catch(Exception e){Error(e);}
        }
        static void StatusDetail(UnitInformationBuffDetailBox __instance,BuffInfo __0){
            if(!FinishBind(__instance))return;
            try{Art.Status(__instance.img_buffIcon,__instance,__0);}catch(Exception e){Error(e);}
        }
        static void StatusHint(BufKeywordUI __instance,BuffKeywordUIData __0){
            if(!FinishBind(__instance))return;
            try{Art.Hint(__instance,__0);}catch(Exception e){Error(e);}
        }
        // These detail/forecast widgets already supply the concrete skill id in
        // frame callbacks. Keep title and icon on the same per-frame cast sample.
        static class Titles {
            sealed class Caption {
                internal TextMeshProUGUI label;
                internal Icon icon;
                internal int skill;
                internal Behaviour source;
                internal Combat banner;
                internal Generation generation;
                internal bool compact;
                internal Form branch;
                internal bool restorable=true;
                internal string before,paint;
                internal void Clear(){
                    if(label&&paint!=null&&label.text==paint){
                        if(generation.current&&restorable)label.text=before;
                        else retiredText[label.Pointer]=paint;
                    }
                    before=paint=null;
                }
                internal void Show(string wanted){
                    var current=label.text;
                    if(current!=paint){
                        restorable=!retiredText.Remove(label.Pointer,out var prior)||current!=prior;
                        before=current;paint=null;
                    }
                    var next=Rules.TitleText(current,wanted,banner||source||icon&&previews.ContainsKey(icon.Pointer));
                    if(current!=next){
                        label.text=paint=next;
                        if(banner&&!compact)banner.UpdateSkillNameSize();
                    }
                }
            }
            static readonly Dictionary<IntPtr,Caption> names=new();
            static readonly Dictionary<IntPtr,string> retiredText=new();
            static readonly List<IntPtr> expired=new();
            static readonly List<OnlySkillNameUI> compactNames=new();
            static BattleUnitView lastView;
            static int scan;
            internal static void Release(IntPtr host){
                expired.Clear();
                foreach(var pair in names)if(pair.Value.generation.identity.host==host)expired.Add(pair.Key);
                foreach(var k in expired)if(names.Remove(k,out var p))p.Clear();
            }
            static void BannerLabel(TextMeshProUGUI label,Combat ui,int id,bool compact){
                if(!label)return;
                var g=Binding(ui);
                if(!Rules.ThirdFamily(id)||g==null){
                    if(names.Remove(label.Pointer,out var prev))prev.Clear();
                    return;
                }
                if(names.TryGetValue(label.Pointer,out var old)){
                    if(old.banner==ui&&old.generation==g&&old.label==label){old.skill=id;return;}
                    if(old.paint!=null)retiredText[label.Pointer]=old.paint;
                    names.Remove(label.Pointer);
                }
                names[label.Pointer]=new Caption{label=label,skill=id,banner=ui,generation=g,compact=compact};
            }
            internal static void CommandBanner(Combat ui,int id)=>BannerLabel(ui.tmp_skillName,ui,id,false);
            static void Compact(){
                var view=Owner.Fighter;
                if(!view||view!=lastView){compactNames.Clear();lastView=view;scan=0;}
                if(!view||!view._uiManager)return;
                if(Time.frameCount>=scan){
                    scan=Time.frameCount+15;compactNames.Clear();
                    foreach(var item in view._uiManager.GetComponentsInChildren(Il2CppType.Of<OnlySkillNameUI>(),true)){
                        var widget=item?.TryCast<OnlySkillNameUI>();
                        if(widget)compactNames.Add(widget);
                    }
                }
                var banner=Owner.Banner;
                int id=banner?Owner.Shown(banner):0;
                if(!Rules.ThirdFamily(id)){
                    foreach(var host in liveHosts.Values)if(host&&host.isActiveAndEnabled&&Rules.ThirdFamily(Owner.Shown(host))){
                        banner=host;id=Owner.Shown(host);break;
                    }
                }
                foreach(var widget in compactNames)if(widget&&widget.text_skillName)
                    BannerLabel(widget.text_skillName,banner,id,true);
            }
            internal static void Bind(TextMeshProUGUI label,int id,Icon icon=null,Behaviour source=null){
                if(!label||Busy(source??icon))return;
                if(names.Remove(label.Pointer,out var old))old.Clear();
                if(Rules.ThirdFamily(id))names[label.Pointer]=new Caption{label=label,icon=icon,skill=id,source=source,
                    generation=Binding(source??icon)};
            }
            internal static void Refresh(){
                if(!rendering)Compact();
                if(names.Count==0)return;
                bool use=Rules.Chinese(CustomLocalizeManager.GetLastSelected());
                expired.Clear();
                foreach(var pair in names){
                    var p=pair.Value;
                    if(rendering&&!dirty.Contains(p.generation.identity.host))continue;
                    if(!p.generation.current||!p.label||p.icon is not null&&!p.icon||p.banner is not null&&
                       (!p.banner||!liveHosts.ContainsKey(p.banner.Pointer)))expired.Add(pair.Key);
                    else if(!use||!p.label.isActiveAndEnabled||p.icon&&Concealed(p.icon))p.Clear();
                    else{
                        int id=p.banner?Owner.Shown(p.banner):p.icon?Observed(p.icon):p.skill;
                        if(id<=0&&!p.banner)id=p.skill;
                        if(!Rules.ThirdFamily(id)){p.Clear();continue;}
                        p.skill=id;
                        var form=id!=Rules.S7?Form.Unknown:p.banner?Owner.Read(p.banner):Branch(p.source??p.icon);
                        if(form!=Form.Unknown)p.branch=form;
                        p.Show(Rules.Label(id,id==Rules.S7?p.branch:Form.Unknown));
                    }
                }
                foreach(var k in expired)if(names.Remove(k,out var p))p.Clear();
            }
            internal static void Stop(){
                foreach(var item in names.Values)item.Clear();
                names.Clear();retiredText.Clear();compactNames.Clear();lastView=null;
            }
        }
        static class Art {
            sealed class Item {
                internal Behaviour owner;
                internal Image image;
                internal int skill;
                internal Combat banner;
                internal SkillModel model;
                internal int sync;
                internal UnitSinModel defense;
                internal string status,buff;
                internal BuffKeywordUIData hintData;
                internal int seen;
                internal readonly Swap overlay=new();
                internal bool Draw(){
                    if(!owner||!image||!overlay.generation.current)return false;
                    if(banner && Owner.Shown(banner)!=skill)return false;
                    if(owner is OperationSkillSlot slot){
                        if(skill==EvadeArt.Id){
                            if(!EvadeArt.Matches(defense,Owner.Action(null,defense),slot._skill))return false;
                            model=slot._skill??model;
                        }else if(!strips.TryGetValue(slot.Pointer,out var strip)||strip.skill!=skill)return false;
                    }
                    if(owner is Icon icon && (Concealed(icon)||(!banner&&!Rules.SameSkill(skill,Observed(icon)))))return false;
                    if(!image.isActiveAndEnabled){overlay.Undo();return true;}
                    if(skill==EvadeArt.Id){
                        EvadeArt.Draw(overlay,image,model,sync);
                        return true;
                    }
                    if(skill!=0 && image.sprite && Rules.GuardArt(image.sprite.name)){overlay.Undo();return true;}
                    if(status!=null){
                        if(!statusEnabled)return false;
                        if(owner is SkillInfoKeywordTextSlot word&&(seen!=Time.frameCount||
                           Keyword(word)!=buff||Owner.DetailOwner(word)!=Rules.Identity))return false;
                        if(owner is BufKeywordUI hint&&(Owner.TooltipOwner(hint,hintData,buff)!=Rules.Identity||
                           Rules.StatusKey(hintData?.name,hint.tmp_bufName?.text)!=buff))return false;
                        if(owner is BuffKeywordToolTipUI tip&&(!tip.IsActive()||TipKey(tip)!=buff||
                           !OwnTip(tip,buff)))return false;
                        if(owner is UnitSkillInfoBufNameSlot line&&(seen!=Time.frameCount||
                           Rules.StatusKey(line.tmp_name?.text)!=buff))return false;
                    }
                    var form=skill!=Rules.S7?Form.Unknown:banner?Owner.Read(banner):Branch(owner);
                    string key=status??Rules.Icon(skill,form).ToString();
                    var next=Images.Resolve(key);
                    if(next){
                        bool applied=overlay.Apply(image,next);
                        if(applied&&banner&&form!=Form.Unknown&&loggedForms.Add(form))
                            info($"11018 S7 SkillAndCoinUI icon {form} / {key}");
                        if(applied&&owner is OperationSkillSlot&&Rules.Green(skill)&&Owner.CommandPhase&&
                           loggedPlans.Add((skill,form)))
                            info($"11018 command OperationSkillSlot {skill} / {Rules.Label(skill,form)} / {key}");
                        if(applied&&status!=null){
                            string message=owner.GetType().Name+" / "+buff+" -> "+key;
                            if(logged.Add(message))info("11018 status "+message);
                        }
                    }else overlay.Undo();
                    return true;
                }
            }
            static readonly Dictionary<IntPtr,Item> rows=new();
            static readonly Dictionary<IntPtr,(BufKeywordUI ui,BuffKeywordUIData data)> hints=new();
            static readonly List<IntPtr> expired=new();
            static readonly HashSet<string> logged=new();
            static readonly HashSet<Form> loggedForms=new();
            static readonly HashSet<(int,Form)> loggedPlans=new();
            static void Put(Image img,Item item){
                if(!img)return;
                if(rows.Remove(img.Pointer,out var prev))prev.overlay.Undo();
                if(item==null)return;
                item.overlay.generation=Binding(item.owner);
                item.image=img;rows[img.Pointer]=item;
                item.Draw();
            }
            internal static void Release(IntPtr host){
                expired.Clear();
                foreach(var pair in rows)if(pair.Value.overlay.generation.identity.host==host)expired.Add(pair.Key);
                foreach(var key in expired)if(rows.Remove(key,out var item))item.overlay.Undo();
            }
            internal static void Detach(Generation g){
                expired.Clear();
                foreach(var pair in rows)if(pair.Value.overlay.generation==g)expired.Add(pair.Key);
                foreach(var key in expired)if(rows.Remove(key,out var item))item.overlay.Undo();
            }
            internal static void Bind(Image img,int id,Behaviour owner,Combat banner=null,
                                      SkillModel model=null,int sync=0,UnitSinModel defense=null){
                if(id==EvadeArt.Id){
                    Put(img,new Item{owner=owner,skill=id,banner=banner,model=model,sync=sync,defense=defense});
                    return;
                }
                Put(img,Rules.Icon(id)==0?null:new Item{owner=owner,skill=id,banner=banner});
            }
            internal static void Status(Image img,Behaviour ui,BuffInfo b){
                var key=Rules.StatusKey(b?.GetKeyword().ToString(),b?.GetLocalizeID());
                Status(img,ui,b==null?0:Owner.Owner(b.GetOwnerInstanceID()),key);
            }
            internal static void Status(Image img,Behaviour ui,int owner,string key,BuffKeywordUIData data=null){
                var art=statusEnabled?Rules.StatusIcon(owner,key):null;
                if(img&&rows.TryGetValue(img.Pointer,out var prior)&&prior.owner==ui&&prior.status==art&&art!=null){
                    prior.hintData=data;prior.seen=Time.frameCount;return;
                }
                Put(img,art==null?null:new Item{owner=ui,status=art,buff=key,hintData=data,seen=Time.frameCount});
            }
            static string TipKey(BuffKeywordToolTipUI tip)=>
                Rules.StatusKey(tip._buffKeyword.ToString(),tip._keywordNameText?.text);
            static bool OwnTip(BuffKeywordToolTipUI tip,string key){
                int owner=Owner.DetailOwner(tip);
                return owner!=0?owner==Rules.Identity:Owner.InBar(key);
            }
            internal static void Hint(BufKeywordUI ui,BuffKeywordUIData data){
                if(!ui)return;
                hints.Remove(ui.Pointer);
                string key=Rules.StatusKey(data?.name,ui.tmp_bufName?.text);
                if(data!=null&&Rules.StatusIcon(Rules.Identity,key)!=null)hints[ui.Pointer]=(ui,data);
                Status(ui.img_bufIcon,ui,Owner.TooltipOwner(ui,data,key),key,data);
            }
            static string Keyword(SkillInfoKeywordTextSlot line)=>line._skillKeywrd switch {
                SKILL_KEYWORD.DrunkAwakeningAlly=>"DrunkAwakeningAlly",
                SKILL_KEYWORD.SipOfAlcoholAlly=>"SipOfAlcoholAlly",
                SKILL_KEYWORD.Hoegwangbanjo=>"Hoegwangbanjo",
                _=>null};
            static void Keywords(Il2CppSystem.Collections.Generic.List<SkillInfoKeywordTextSlot> list){
                if(list==null)return;
                for(int i=0;i<list.Count;i++){
                    var line=list[i];
                    if(!line||!line.isActiveAndEnabled||!line._keywordIconImage)continue;
                    var key=Keyword(line);
                    if(key!=null&&Owner.DetailOwner(line)==Rules.Identity)
                        Status(line._keywordIconImage,line,Rules.Identity,key);
                }
            }
            static void Popup(){
                Owner.PruneDetails();
                foreach(var strip in strips.Values){
                    if(!strip.owner||!strip.owner.isActiveAndEnabled)continue;
                    if(strip.owner is SkillInfo_KeywordDetail keyword)Keywords(keyword._showKeywordInfoSlotList);
                    if(strip.owner is TargettingSkillDetail detail)Keywords(detail._showSkillInfoKeywordSlot);
                }
                // Retry after the bar has finished binding. Recheck the exact
                // data on every draw because BufKeywordListUI pools its children.
                expired.Clear();
                foreach(var pair in hints){
                    var (hint,data)=pair.Value;
                    if(!hint){expired.Add(pair.Key);continue;}
                    if(!hint.isActiveAndEnabled)continue;
                    var key=Rules.StatusKey(data.name,hint.tmp_bufName?.text);
                    if(Owner.TooltipOwner(hint,data,key)==Rules.Identity)
                        Status(hint.img_bufIcon,hint,Rules.Identity,key,data);
                }
                foreach(var k in expired)hints.Remove(k);
                // Standalone keyword popups and the in-action red title strip
                // have their own Images and never inherit BufIconSlot overrides.
                if(BuffKeywordToolTipUI._instances?.Count>0){
                    var tip=BuffKeywordToolTipUI.GetInstance();
                    if(tip&&tip.isActiveAndEnabled&&tip.IsActive()){
                        var key=TipKey(tip);
                        if(Rules.StatusIcon(Rules.Identity,key)!=null&&OwnTip(tip,key))
                            Status(tip._keywordIconImage,tip,Rules.Identity,key);
                    }
                }
                var ui=Owner.Banner;
                if(!ui||!ui.isActiveAndEnabled||!Owner.IsOurs(ui))return;
                void Name(UnitSkillInfoBufNameSlot line){
                    if(!line||!line.isActiveAndEnabled)return;
                    var key=Rules.StatusKey(line.tmp_name?.text);
                    if(Rules.StatusIcon(Rules.Identity,key)!=null)
                        Status(line.img_buficon,line,Rules.Identity,key);
                }
                var list=ui._bufSlotList;
                if(list!=null)for(int i=0;i<list.Count;i++)Name(list[i]?.nameSlot);
                var names=ui.bufAbilityNameSlots;
                if(names!=null)for(int i=0;i<names.Count;i++)Name(names[i]);
            }
            internal static void Refresh(){
                if(statusEnabled&&!rendering)try{Popup();}catch(Exception e){Error(e);}
                expired.Clear();
                foreach(var kv in rows){
                    if(rendering&&(kv.Value.status!=null||!dirty.Contains(kv.Value.overlay.generation.identity.host)))continue;
                    try{if(!kv.Value.Draw())expired.Add(kv.Key);}
                    catch(Exception e){expired.Add(kv.Key);Error(e);}
                }
                foreach(var k in expired)if(rows.Remove(k,out var item))item.overlay.Undo();
            }
            internal static void ReleaseStatuses(){
                expired.Clear();
                foreach(var pair in rows)if(pair.Value.status!=null)expired.Add(pair.Key);
                foreach(var key in expired)if(rows.Remove(key,out var item))
                    try{item.overlay.Undo();}catch(Exception e){Error(e);}
                hints.Clear();
            }
            internal static void Stop(){
                foreach(var r in rows.Values)try{r.overlay.Undo();}catch(Exception e){Error(e);}
                rows.Clear();hints.Clear();logged.Clear();loggedForms.Clear();loggedPlans.Clear();
            }
        }
        static void HeadBound(UnitActionSlotUI __instance){
            try{if(FinishBind(__instance)){PreparePlan();Overhead.Track(__instance);}}catch(Exception e){Error(e);}
        }
        static class Overhead {
            sealed class Entry {
                internal UnitActionSlotUI slot;
                internal Image image,frame,outline;
                internal readonly Layer rim,edge;
                internal Entry(Generation g){rim=new(g);edge=new(g);swap.generation=g;}
                internal readonly Swap swap=new();
                internal int skill,seen;
                internal void Clear(){rim.Clear();edge.Clear();swap.Undo();}
                internal void Draw(BattleActionModel action){
                    seen=Time.frameCount;
                    if(skill==EvadeArt.Id){
                        if(image&&image.isActiveAndEnabled)EvadeArt.Draw(swap,image,action?._skill);
                        else swap.Undo();
                        return;
                    }
                    rim.Refresh();edge.Refresh();
                    var next=Images.Resolve(Rules.Icon(skill,skill==Rules.S7?Owner.ForAction(action):Form.Unknown).ToString());
                    if(next&&image&&image.isActiveAndEnabled&&(!image.sprite||!Rules.GuardArt(image.sprite.name)))
                        swap.Apply(image,next);
                    else swap.Undo();
                }
            }
            static readonly Dictionary<IntPtr,Entry> rows=new();
            static readonly List<IntPtr> expired=new();
            static readonly HashSet<int> logged=new();
            static readonly Dictionary<IntPtr,UnitActionSlotUI> bound=new();
            internal static void Detach(Generation g){
                var key=g.identity.host;
                if(rows.TryGetValue(key,out var old)&&old.swap.generation==g){rows.Remove(key);old.Clear();}
            }
            internal static void MarkAll(){foreach(var slot in bound.Values)Mark(slot);}
            internal static void Track(UnitActionSlotUI slot){bound[slot.Pointer]=slot;Mark(slot);}
            internal static void Release(IntPtr key){
                if(rows.Remove(key,out var entry))entry.Clear();
                bound.Remove(key);
            }
            static bool Visible(GameObject go)=>go&&go.activeInHierarchy;
            static void Update(UnitActionSlotUI slot){
                if(Busy(slot)||!slot.isActiveAndEnabled)return;
                var sin=slot._sinAction;
                var selected=sin?.currentSelectSin;
                var action=Owner.Action(sin?._currentBattleAction,selected);
                var stamp=Owner.Identity(slot,slot.img_icon,selected,action) with {slotId=sin?.InstanceID??0};
                var g=Rebase(slot,stamp);
                if(sin==null||sin._isHidden||slot._isBreak||Visible(slot._guardIcon)||
                   Visible(slot._emptyIcon)||Visible(slot._breakIcon))return;
                if(selected==null||action!=null&&action._sinAction?.Pointer!=sin.Pointer)return;
                bool shown=slot._isFilled||Visible(slot._skillIconField)||action!=null;
                int owner=sin.UnitModel?.GetOriginUnitID()??0;
                bool evade=shown&&owner==Rules.Identity&&EvadeArt.Matches(selected,action);
                int id=evade?EvadeArt.Id:Rules.SlotSkill(owner,shown,Owner.BoundId(0,action,selected),0);
                int tier=Plan.Tier(id,out var kind);
                if(!evade&&tier==0)return;
                if(!rows.TryGetValue(slot.Pointer,out var p)||p.swap.generation!=g||p.skill!=id||p.slot!=slot||
                   p.image!=slot.img_icon||p.frame!=slot.img_iconFrame||p.outline!=slot.img_outlineFrame){
                    p?.Clear();
                    rows[slot.Pointer]=p=new Entry(g){slot=slot,skill=id,image=slot.img_icon,
                        frame=slot.img_iconFrame,outline=slot.img_outlineFrame};
                    if(!evade){
                        p.rim.Head(p.frame,kind,tier);
                        p.edge.Tint(p.outline,kind);
                    }
                }
                p.Draw(action);
                if(p.swap.Owns&&logged.Add(id))info($"11018 UnitActionSlotUI {id} / {kind} / {p.swap.ours.name}");
            }
            internal static void Refresh(){
                if(rendering){
                    foreach(var pair in bound)if(dirty.Contains(pair.Key)){
                        if(rows.TryGetValue(pair.Key,out var prior))prior.seen=-1;
                        Update(pair.Value);
                        if(prior!=null&&prior.seen<0&&rows.GetValueOrDefault(pair.Key)==prior){prior.Clear();rows.Remove(pair.Key);}
                    }
                    return;
                }
                var view=Owner.Fighter;
                var manager=view?view._uiManager:null;
                var row=manager?manager._unitActionUI:null;
                var slots=row&&row.isActiveAndEnabled?row._actionSlotUIList:null;
                if(slots!=null)for(int i=0;i<slots.Count;i++)
                    try{if(slots[i])bound[slots[i].Pointer]=slots[i];Update(slots[i]);}catch(Exception e){Error(e);}
                expired.Clear();
                foreach(var pair in rows)if(pair.Value.seen!=Time.frameCount)expired.Add(pair.Key);
                foreach(var k in expired)if(rows.Remove(k,out var p))p.Clear();
            }
            internal static void Stop(){
                foreach(var entry in rows.Values)entry.Clear();
                rows.Clear();logged.Clear();bound.Clear();
            }
        }
        // The table holds prefabs. Only the manager's per-slot dictionary holds
        // live instances. NIGHT_DRIFTER has one constant-colour emitter under
        // Pivot. Its lifetime gradient, trail settings and materials stay native.
        static class StarSmoke {
            const OPERATION_SKILL_EFFECT_TYPE Effect=OPERATION_SKILL_EFFECT_TYPE.NIGHT_DRIFTER;
            static readonly Dictionary<IntPtr,Entry> active=new();
            static readonly List<IntPtr> expired=new();
            static SmokeParticles buffer;
            static bool logged,warned;
            static void Failure(Exception e){
                if(warned)return;
                warned=true;
                warn("11018 NIGHT_DRIFTER smoke: "+e.GetBaseException().Message);
            }
            // Run only at acquisition and release. Preserve live particle
            // count, lifetime, motion and any foreign colour or alpha.
            static void Existing(ParticleSystem ps,Color32 from,Color32 to){
                try{
                    int n=ps.particleCount;
                    if(n<=0||n>1000)return;
                    if(buffer==null||buffer.Length<n)buffer=new SmokeParticles(Math.Max(n,16));
                    int count=ps.GetParticles(buffer,n);
                    bool changed=false;
                    for(int i=0;i<count;i++){
                        var particle=buffer[i];
                        var c=particle.m_StartColor;
                        if(!Rules.SmokeParticle(c.r,c.g,c.b,from.r,from.g,from.b))continue;
                        c.a=Rules.ParticleAlpha(c.a,from.a,to.a);
                        c.r=to.r;c.g=to.g;c.b=to.b;
                        particle.m_StartColor=c;
                        buffer[i]=particle;changed=true;
                    }
                    if(changed)ps.SetParticles(buffer,count);
                }catch(Exception e){Failure(e);}
            }
            sealed class Entry {
                internal Generation generation;
                internal IntPtr effect;
                internal NewOperationSinSlot parent;
                internal ParticleSystem ps;
                internal ParticleSystemRenderer hidden;
                internal Color before,paint;
                internal int seen;
                internal bool Owns(Color c)=>Rules.SmokeOwns(c.r,c.g,c.b,paint.r,paint.g,paint.b);
                internal void Restore(){
                    if(hidden is not null){
                        if(hidden&&hidden.forceRenderingOff)hidden.forceRenderingOff=false;
                        return;
                    }
                    if(!ps||!generation.current||!parent||!parent._effectManager)return;
                    var list=parent._effectManager._skillEffectList;
                    if(list==null||!list.TryGetValue(Effect,out var instance)||!instance||instance.Pointer!=effect||
                       !ps.transform.IsChildOf(instance.transform))return;
                    var main=ps.main;
                    var start=main.startColorBlittable;
                    var current=start.m_ColorMax;
                    if(start.m_Mode==ParticleSystemGradientMode.Color&&Owns(current)){
                        var original=before;
                        original.a=Rules.RestoreAlpha(current.a,paint.a,before.a);
                        start.m_ColorMax=original;
                        main.startColorBlittable=start;
                    }
                    Existing(ps,paint,before);
                }
            }
            internal static void Release(IntPtr key){
                if(active.Remove(key,out var entry))try{entry.Restore();}catch(Exception e){Failure(e);}
            }
            static void Update(OperationSkillSlot slot,Strip strip){
                if(strip.disabled||!strip.generation.current||!slot||!slot.isActiveAndEnabled||slot.cg&&slot.cg.alpha<=0f||strip.sin==null)return;
                var key=slot.Pointer;
                active.TryGetValue(key,out var prev);
                var host=prev?.parent;
                if(!host||host._skillSlot!=slot)
                    host=slot.GetComponentInParent(Il2CppType.Of<NewOperationSinSlot>())?.TryCast<NewOperationSinSlot>();
                if(!host||!host.isActiveAndEnabled||host._skillSlot!=slot||!slot.transform.IsChildOf(host.transform))return;
                var sin=host._unitSin;
                if(sin==null||sin.Pointer!=strip.sin.Pointer)return;
                var action=Owner.Action(null,sin);
                bool marked=action?._systemAbilityDetail?._activatedAbilityList!=null&&
                    action.HasSystemAbility(BATTLE_ACTION_SYSTEM_KEYWORD.BAS_DrunkenNightDrifter);
                int shown=Owner.BoundId(0,action,sin);
                bool hide=shown==Rules.Third&&(sin._skillId==Rules.S8||marked)&&
                    sin._model?.GetOriginUnitID()==Rules.Identity;
                if(!hide&&!Rules.SmokeScope(sin._model?.GetOriginUnitID()??0,shown,(int)Effect,
                    slot.gameObject.activeInHierarchy,action?._sin?.Pointer==sin.Pointer,marked))return;
                var manager=host._effectManager;
                var instances=manager?manager._skillEffectList:null;
                if(instances==null||!instances.TryGetValue(Effect,out var fx)||!fx||!fx.gameObject.activeInHierarchy||
                   !manager._mainRect||!fx.transform.IsChildOf(manager._mainRect))return;
                var systems=fx._overClockEffectParticleSystem;
                if(systems==null||systems.Count!=1)return;
                var ps=systems[0];
                if(!ps||!ps.gameObject.activeInHierarchy||ps.name!="smoke"||!fx._overClockEffectTransform||
                   ps.transform.parent!=fx._overClockEffectTransform||!ps.transform.IsChildOf(fx.transform))return;
                if(prev!=null&&(prev.generation!=strip.generation||prev.effect!=fx.Pointer||prev.ps!=ps)){
                    if(prev.ps!=ps||prev.hidden is not null)Release(key);
                    else active.Remove(key);
                    prev=null;
                }
                if(hide){
                    // Restore the emitter first. Suppress only its own renderer
                    // so a pending native #9 cannot show blue on a purple card.
                    if(prev!=null&&prev.ps==ps&&prev.hidden&&prev.hidden.forceRenderingOff){
                        prev.seen=Time.frameCount;return;
                    }
                    Release(key);
                    var renderer=ps.GetComponent(Il2CppType.Of<ParticleSystemRenderer>())?.TryCast<ParticleSystemRenderer>();
                    if(!renderer||renderer.forceRenderingOff)return;
                    active[key]=new Entry{generation=strip.generation,effect=fx.Pointer,parent=host,ps=ps,hidden=renderer,seen=Time.frameCount};
                    renderer.forceRenderingOff=true;
                    return;
                }
                if(prev?.hidden is not null){Release(key);prev=null;}
                var main=ps.main;
                var start=main.startColorBlittable;
                if(start.m_Mode!=ParticleSystemGradientMode.Color)return;
                var source=start.m_ColorMax;
                if(prev!=null&&prev.ps==ps&&prev.Owns(source)){prev.seen=Time.frameCount;return;}
                Release(key);
                var palette=UIColorManager._instance;
                if(!palette||!Rules.SmokeBlue(source.r,source.g,source.b))return;
                var green=palette.GetAttributeTypeFrameColor(ATTRIBUTE_TYPE.SHAMROCK);
                if(green.g<=green.r||green.g<=green.b)return;
                var tint=Rules.SmokeTint(source.maxColorComponent,source.a,green.r,green.g,green.b);
                var paint=new Color(tint.r,tint.g,tint.b,tint.a);
                var entry=new Entry{generation=strip.generation,effect=fx.Pointer,parent=host,ps=ps,before=source,paint=paint,seen=Time.frameCount};
                active[key]=entry;
                start.m_ColorMax=paint;
                main.startColorBlittable=start;
                if(!entry.Owns(main.startColorBlittable.m_ColorMax)){Release(key);return;}
                Existing(ps,source,paint);
                if(!logged){
                    logged=true;
                    info("11018 S8 NIGHT_DRIFTER #9 Pivot/smoke -> SHAMROCK, alpha x0.55");
                }
            }
            internal static void Refresh(){
                foreach(var pair in strips){
                    var strip=pair.Value;
                    if(rendering&&!dirty.Contains(pair.Key))continue;
                    if((strip.skill!=Rules.S8&&strip.skill!=Rules.Third)||strip.owner is not OperationSkillSlot slot)continue;
                    try{Update(slot,strip);}catch(Exception e){Release(pair.Key);Failure(e);}
                }
                expired.Clear();
                foreach(var pair in active)if((!rendering||dirty.Contains(pair.Key))&&pair.Value.seen!=Time.frameCount)expired.Add(pair.Key);
                foreach(var key in expired)Release(key);
            }
            internal static void Stop(){
                foreach(var entry in active.Values)try{entry.Restore();}catch(Exception e){Failure(e);}
                active.Clear();expired.Clear();buffer=null;logged=warned=false;
            }
        }
        static readonly List<IntPtr> prune=new();
        static readonly List<OperationSkillSlot> changed=new();
        static readonly List<Strip> titleChanges=new();
        static readonly List<(Panel panel,int id)> rebound=new();
        static readonly List<BattleSkillViewUIInfo> skillViews=new();
        static readonly List<OutterGradiantEffectController> effects=new();
        static int nextDiscovery;
        static void Discover(){
            var view=Owner.Fighter;
            if(!view)return;
            var banner=Owner.Banner;
            if(banner&&!Busy(banner))liveHosts[banner.Pointer]=banner;
            if(Time.frameCount>=nextDiscovery){
                nextDiscovery=Time.frameCount+24;
                skillViews.Clear();effects.Clear();
                skillViews.AddRange(Images.Visible<BattleSkillViewUIInfo>());
                effects.AddRange(Images.Visible<OutterGradiantEffectController>());
            }
            void Add(Combat ui,int instance){
                if(!ui||Busy(ui))return;
                Owner.Extra(ui,instance);liveHosts[ui.Pointer]=ui;
            }
            foreach(var host in skillViews)if(host&&host.isActiveAndEnabled)
                Add(host._coinUI,host._currentModel?.InstanceID??0);
            foreach(var host in effects)if(host&&host.isActiveAndEnabled){
                Add(host._coinUI_L,host._curInstanceID);
                Add(host._coinUI_R,host._curInstanceID);
                Add(host._coinUI,host._curInstanceID);
            }
        }
        static void RefreshPanels(){
            if(!rendering)Discover();
            prune.Clear();
            foreach(var kv in liveHosts){
                var ui=kv.Value;
                if(rendering&&!dirty.Contains(kv.Key))continue;
                if(!ui){prune.Add(kv.Key);continue;}
                if(!ui.isActiveAndEnabled||Busy(ui))continue;
                int id=Owner.Shown(ui);
                var icon=ui._skillIconUI;
                bool changedIdentity=Changed(ui,Owner.BannerIdentity(ui));
                if(changedIdentity||liveIds.GetValueOrDefault(kv.Key)!=id||
                   (Rules.Tier(id)>0&&icon&&!Concealed(icon)&&(!painted.TryGetValue(icon.Pointer,out var p)||p.banner!=ui))){
                    Live(ui,id);
                }else{
                    Titles.CommandBanner(ui,id);
                    if(ui._coinUI)Coins.Sync(ui._coinUI,id);
                }
            }
            foreach(var k in prune){liveHosts.Remove(k);liveIds.Remove(k);power.Remove(k);}
            prune.Clear();rebound.Clear();
            foreach(var e in painted){
                if(rendering&&!dirty.Contains(e.Key))continue;
                var panel=e.Value;
                var icon=panel.icon;
                if(!icon||!panel.generation.current||Concealed(icon)){prune.Add(e.Key);continue;}
                if(Busy(icon))continue;
                int id=panel.banner?Owner.Shown(panel.banner):Observed(icon);
                if(id>0&&id!=panel.skill&&!previews.ContainsKey(e.Key)&&!panel.banner)EndGeneration(panel.generation);
                if(panel.banner&&id!=panel.skill)prune.Add(e.Key);
                else if(!Rules.SameSkill(panel.skill,id)){
                    if(Rules.ThirdFamily(panel.skill)&&Rules.ThirdFamily(id))rebound.Add((panel,id));
                    else prune.Add(e.Key);
                }
                else if(icon.isActiveAndEnabled)panel.Refresh();
                else panel.Clear();
            }
            foreach(var k in prune)if(painted.Remove(k,out var p))p.Clear();
            foreach(var (panel,id) in rebound)Bind(panel.icon,id,panel.bonusImage,panel.titleImage,panel.battle);
            prune.Clear();changed.Clear();titleChanges.Clear();
            foreach(var e in strips){
                if(rendering&&!dirty.Contains(e.Key))continue;
                var panel=e.Value;
                if(!panel.owner){prune.Add(e.Key);continue;}
                if(Busy(panel.owner))continue;
                if(panel.sin!=null)panel.sin=panel.hand.Current(panel.sin);
                if(panel.owner is OperationSkillSlot slot&&(!panel.SameCard(slot)||ChainId(slot,panel.sin)!=panel.skill||
                   Changed(slot,ChainStamp(slot,panel.sin))))
                    changed.Add(slot);
                else if(panel.sin!=null&&panel.owner is not OperationSkillSlot&&
                        (Owner.BoundId(0,Owner.Action(null,panel.sin),panel.sin)!=panel.skill||
                         Changed(panel.owner,Owner.Identity(panel.owner,null,panel.sin,Owner.Action(null,panel.sin)))))
                    titleChanges.Add(panel);
                else if(panel.owner.isActiveAndEnabled)panel.Refresh();
                else panel.Clear();
            }
            foreach(var k in prune){
                if(strips.Remove(k,out var item))item.Clear();
                detailIds.Remove(k);
            }
            foreach(var slot in changed)Chain(slot);
            foreach(var panel in titleChanges){
                if(panel.owner is SkillInfo_CoinDetail coin)CoinTitle(coin,panel.sin);
                if(panel.owner is SkillInfo_KeywordDetail keyword)KeywordTitle(keyword,panel.sin);
            }
        }
        static void Sync(){
            if(syncing||!running)return;
            syncing=true;
            try{
                try{Owner.Sample();RefreshPreviews();}catch(Exception e){Error(e);}
                try{RefreshPanels();}catch(Exception e){Error(e);}
                try{StarSmoke.Refresh();}catch(Exception e){Error(e);}
                try{Overhead.Refresh();Titles.Refresh();}catch(Exception e){Error(e);}
                try{if(!rendering)SkillTabs.Refresh();Coins.Refresh();}catch(Exception e){Error(e);}
                try{Art.Refresh();}catch(Exception e){Error(e);}
            }finally{syncing=false;}
        }
        static void BeforeCanvas(){
            if(!running||syncing||rendering)return;
            rendering=true;
            try{
                SyncBands();
                if(dirty.Count==0)return;
                Sync();
            }finally{dirty.Clear();rendering=false;}
        }
        internal static void Poll(){
            if(!running)return;
            try{if(beforeCanvas==null)SyncBands();FieldPoll();}catch(Exception e){Error(e);}
            try{PollStatuses();}catch(Exception e){SuspendStatuses();Error(e);}
            Sync();
        }
    }
}
