using System;
using System.Collections.Generic;
#if !SIM
using Il2CppInterop.Runtime;
#endif
using Limtochess;
using UnityEngine;
using UnityEngine.UI;

namespace CertainSinclair.UI220.Frames {
    // The evade path has no frame, material, badge or tint handles.
    internal static class EvadeArt {
        internal const int Id=1101804;
        internal static string Key(Sprite original,SkillModel skill=null,int sync=0){
            if(original&&Rules.GuardArt(original.name))
                return original.name=="1101804_4"?"FutureEvade_4":"FutureEvade";
            if(skill!=null&&skill.GetID()==Id&&
               (skill.GetSkillIconID()=="1101804_4"||skill.GetGaksungLevel()>=4))return "FutureEvade_4";
            return sync>=4?"FutureEvade_4":"FutureEvade";
        }
        internal static void Draw(Swap swap,Image image,SkillModel skill=null,int sync=0){
            if(!image){swap.Undo();return;}
            var original=swap.Owns?swap.prior:image.m_OverrideSprite;
            if(!original||!Rules.GuardArt(original.name))original=image.sprite;
            var next=Images.Resolve(Key(original,skill,sync));
            if(!next||!swap.Apply(image,next,true))swap.Undo();
        }
        // Defense can have a non-Normal sin option. Never relax attack eligibility.
#if !SIM
        internal static bool Matches(UnitSinModel sin,BattleActionModel action,SkillModel model=null){
            if(sin==null||sin._skillId!=Id||sin._egomodel!=null||sin._model?.GetOriginUnitID()!=Rules.Identity)return false;
            if(model!=null&&model.GetID()!=Id)return false;
            return action==null||action._sin?.Pointer==sin.Pointer&&action._model?.Pointer==sin._model.Pointer&&
                   (action._skill==null||action._skill.GetID()==Id);
        }
#endif
    }
    public sealed partial class Frames {
        static Color WithRgb(Color current,Color rgb)=>new Color(rgb.r,rgb.g,rgb.b,current.a);
        static bool SameRgb(Color x,Color y)=>x.r==y.r&&x.g==y.g&&x.b==y.b;
        struct Tint {
            Color before,applied;
            bool owns;
            internal Color Sync(Color current,Color? wanted){
                if(owns&&!SameRgb(current,applied))owns=false;
                if(!wanted.HasValue){
                    var result=owns?WithRgb(current,before):current;
                    owns=false;
                    return result;
                }
                if(!owns)before=current;
                applied=wanted.Value;
                owns=!SameRgb(applied,before);
                return WithRgb(current,applied);
            }
        }
        sealed class ImageTint {
            Image view;
            Tint tint;
            internal void Set(Image image,Color? rgb,Material gray=null){
                if(view!=image){Clear();view=image;}
                if(!image)return;
                var now=image.color;
                var next=tint.Sync(now,gray&&image.material==gray?null:rgb);
                if(!SameRgb(now,next))image.color=next;
            }
            internal void Clear(){
                if(view){
                    var now=view.color;
                    var next=tint.Sync(now,null);
                    if(!SameRgb(now,next))view.color=next;
                }
                view=null;tint=default;
            }
        }
        // The native counter owns pop timing, text, group fade and per-child alpha.
        sealed class CountTint {
            LimtoUIResonanceCount count;
            Tint tint;
            internal void Set(LimtoUIResonanceCount target,Color? rgb,Material gray=null){
                if(count?.Pointer!=target?.Pointer){Clear();count=target;}
                if(target==null)return;
                var img=target._image;
                if(gray&&img&&img.material==gray)rgb=null;
                var now=target._color;
                var next=tint.Sync(now,rgb);
                if(SameRgb(now,next))return;
                var text=target._text;
                var a=img?img.color:default;
                var b=text?text.color:default;
                target.SetColor(next);
                if(img)img.color=!rgb.HasValue&&!SameRgb(a,now)?a:WithRgb(a,img.color);
                if(text)text.color=!rgb.HasValue&&!SameRgb(b,now)?b:WithRgb(b,text.color);
            }
            internal void Clear(){
                if(count!=null)Set(count,null);
                count=null;tint=default;
            }
        }
        sealed class CellPaint {
            internal Image view;
            internal readonly Swap swap=new();
            internal readonly ImageTint tint=new();
            internal void Clear(){tint.Clear();swap.Undo();}
            internal void Paint(Image image,Sprite sprite,Color? rgb){
                if(sprite&&swap.Apply(image,sprite))tint.Set(image,rgb);
                else Clear();
            }
        }
        static readonly Dictionary<IntPtr,CellPaint> cells225=new();
        static readonly Dictionary<IntPtr,int> queue225=new();
        static readonly List<IntPtr> stale225=new();
        static void FreeCell(Image image){
            if(image!=null&&cells225.Remove(image.Pointer,out var old))old.Clear();
        }
        static CellPaint Cell(Image image){
            if(!cells225.TryGetValue(image.Pointer,out var p)||p.view!=image){
                p?.Clear();
                cells225[image.Pointer]=p=new CellPaint{view=image};
            }
            return p;
        }
        static string ArtKey(int id){
#if SIM
            return Rules.FieldArt(id);
#else
            return Rules.FieldArt(id,global::CertainSinclair.UI220.Live.FieldForm(id));
#endif
        }
        static void Field225(int id,Image icon,Swap swap,SkillModel skill=null,int sync=0){
            if(id==EvadeArt.Id){EvadeArt.Draw(swap,icon,skill,sync);return;}
            if(!swap.Apply(icon,Images.Resolve(ArtKey(id))))swap.Undo();
        }
        static Sprite FrameSprite(Image frame,ATTRIBUTE_TYPE kind,int tier){
            var m=UISpriteDataManager._instance;
            return !m||!frame?null:Lookup(m,frame.sprite,kind,tier)??m.GetAttributeFrameSprite(kind,tier);
        }
        static void RowReset(LimtoSkillArtRow.Cell __0){
            try{if(__0!=null){FreeCell(__0.Art);FreeCell(__0.Frame);}}catch(Exception e){Error(e);}
        }
        static void RowBound(LimtoSkillArtRow.Cell __0, SkillStaticData __1,int __2){
            try{
                if(!running||__0==null||__1==null||!Rules.Skill(__1.ID))return;
                int id=__1.ID;
                if(__0.Art)Field225(id,__0.Art,Cell(__0.Art).swap,sync:__2);
                int tier=Plan.Tier(id,out var kind);
                var frame=__0.Frame;
                var palette=UIColorManager._instance;
                if(tier==0||!frame||!palette||SameRgb(frame.color,LimtoSkillArtRow.UnusableFrameColor))return;
                Cell(frame).Paint(frame,FrameSprite(frame,kind,tier),palette.GetAttributeTypeColor(kind));
            }catch(Exception e){Error(e);}
        }

        sealed class Band {
            internal LimtoUIIdentityBandSkill slot;
            internal SkillModel skill;
            internal int id;
            readonly Swap icon=new(),frame=new();
            readonly ImageTint rim=new(),background=new(),glow=new(),inner=new(),outer=new(),charge=new(),flash=new();
            readonly CountTint counter=new();
            Sprite source,next;
            internal void Clear(){
                icon.Undo();frame.Undo();rim.Clear();background.Clear();glow.Clear();
                inner.Clear();outer.Clear();charge.Clear();flash.Clear();counter.Clear();
            }
            internal bool Valid=>slot&&slot.ShownSkillId!=0&&skill!=null&&Rules.FieldBound(id,slot.ShownSkillId,skill.GetID());
            internal void Sync(){
                Field225(id,slot._icon,icon,skill);
                int tier=Plan.Tier(id,out var kind);
                if(tier==0)return;
                var palette=UIColorManager._instance;
                bool blocked=slot.ShownLocked||!palette;
                var gray=slot._grayMaterial;
                var image=slot._frame;
                if(!blocked&&image&&(!gray||image.material!=gray)){
                    if(!next||source!=image.sprite){source=image.sprite;next=FrameSprite(image,kind,tier);}
                    if(!frame.Apply(image,next))frame.Undo();
                }else frame.Undo();
                Color? border=blocked?null:palette.GetAttributeTypeFrameColor(kind);
                Color? basic=blocked?null:palette.GetAttributeTypeColor(kind);
                Color? light=blocked?null:palette.GetAttributeTypeGlowColor(kind);
                Color? ring=blocked?null:LimtoUIIdentityBandSkill.RingColor(kind,slot._ringGrade);
                rim.Set(image,border,gray);
                background.Set(slot._atkTypeBg,border,gray);
                glow.Set(slot._glow,light,gray);
                inner.Set(slot._ringInner,ring,gray);
                outer.Set(slot._ringOuter,ring,gray);
                charge.Set(slot._charge,basic,gray);
                flash.Set(slot._readyFlash,basic,gray);
                counter.Set(slot._resonanceCount,basic,gray);
            }
        }
        static readonly Dictionary<IntPtr,Band> bands225=new();
        static void BandReset(LimtoUIIdentityBandSkill __instance){
            try{
                if(__instance!=null&&bands225.Remove(__instance.Pointer,out var band))band.Clear();
            }catch(Exception e){Error(e);}
        }
        static void BandBound(LimtoUIIdentityBandSkill __instance,SkillModel __1){
            try{
                if(!running||!__instance||__1==null||__instance.ShownSkillId==0)return;
                int id=__1.GetID();
                if(!Rules.FieldBound(id,__instance.ShownSkillId,id))return;
                var band=new Band{slot=__instance,skill=__1,id=id};
                bands225[__instance.Pointer]=band;
                band.Sync();
            }catch(Exception e){Error(e);}
        }
#if !SIM
        // Grid carries attack/attribute pairs only. Its owning identity supplies
        // the ID. Leave grids for other identities and EGO completely alone.
        static void GridReset(LimtoSkillIconGrid __instance){
            try{
                var cells=__instance?._cells;
                if(cells==null)return;
                for(int i=0;i<cells.Count;i++)FreeCell(cells[i]);
            }catch(Exception e){Error(e);}
        }
        static void Grid225(LimtoSkillIconGrid grid,int personality){
            if(grid==null||personality!=Rules.Identity)return;
            var manager=UISpriteDataManager._instance;
            var palette=UIColorManager._instance;
            if(!manager||!palette)return;
            for(int column=0;column<Math.Min(grid._columnCount,3);column++){
                int id=1101801+column;
                var art=grid.Cell(column,LimtoSkillIconGrid.AtkTypeRow);
                var attr=grid.Cell(column,LimtoSkillIconGrid.AttributeRow);
                Plan.Tier(id,out var kind);
                if(art&&art.sprite)Cell(art).swap.Apply(art,Images.Resolve(ArtKey(id)));
                if(attr&&attr.sprite)Cell(attr).Paint(attr,manager.GetAttributeSprite(kind),palette.GetAttributeTypeColor(kind));
            }
        }
        static void GridBound(LimtoSkillIconGrid __instance){
            try{
                var list=__instance?._cells;
                if(!running||list==null||list.Count==0||!list[0])return;
                var card=list[0].GetComponentInParent(Il2CppType.Of<LimtoUIPersonalityCard>())?.TryCast<LimtoUIPersonalityCard>();
                if(card&&card._skills?.Pointer==__instance.Pointer){Grid225(__instance,card.Data.personalityId);return;}
                var unit=list[0].GetComponentInParent(Il2CppType.Of<LimtoUIIdentityCard>())?.TryCast<LimtoUIIdentityCard>();
                if(unit&&unit._skills?.Pointer==__instance.Pointer)Grid225(__instance,unit.Unit?.Slot?.personalityId??0);
            }catch(Exception e){Error(e);}
        }
        static void IdentityGrid(LimtoUIIdentityCard __instance,int __1){
            try{if(running&&__instance)Grid225(__instance._skills,__1);}catch(Exception e){Error(e);}
        }
        static void SyncGrid(LimtoUIIdentityCard __instance,LimtoScenarioSinner __0){
            try{if(running&&__instance)Grid225(__instance._skills,__0?.personalityId??0);}catch(Exception e){Error(e);}
        }
#endif
        // Publish only private sprites. A fading record can outlive the current card.
        static void QueueIcon(SkillModel __0,ref Sprite __result){
            try{
                if(!running||__0==null)return;
                int id=__0.GetID();
                string key=id==EvadeArt.Id?EvadeArt.Key(__result,__0):ArtKey(id);
                var icon=Images.Resolve(key);
                if(!icon)return;
                queue225[icon.Pointer]=id;
                Images.Publish(key);
                __result=icon;
            }catch(Exception e){Error(e);}
        }
        static bool QueueKind(Sprite icon,out ATTRIBUTE_TYPE kind){
            kind=ATTRIBUTE_TYPE.NONE;
            return icon&&queue225.TryGetValue(icon.Pointer,out int id)&&Plan.Tier(id,out kind)>0;
        }
        static void QueueFrames(LimtoFeature_QueueHud __instance){
            try{
                if(!running||queue225.Count==0||__instance==null)return;
                var palette=UIColorManager._instance;
                if(!palette)return;
                var list=__instance._cards;
                if(list!=null)for(int i=0;i<list.Count;i++){
                    var item=list[i];
                    if(!QueueKind(item.Icon,out var kind))continue;
                    item.Frame=WithRgb(item.Frame,palette.GetAttributeTypeFrameColor(kind));
                    list[i]=item;
                }
                var fades=__instance._fades;
                if(fades!=null)for(int i=0;i<fades.Count;i++){
                    var fade=fades[i];
                    if(fade==null||!QueueKind(fade.Icon,out var kind))continue;
                    var color=palette.GetAttributeTypeFrameColor(kind);
                    fade.Back=WithRgb(fade.Back,color);
                    fade.Fallback=WithRgb(fade.Fallback,color);
                }
            }catch(Exception e){Error(e);}
        }
        static void SyncBands(){
            stale225.Clear();
            foreach(var pair in bands225){
                var band=pair.Value;
                try{
                    if(!band.Valid){stale225.Add(pair.Key);continue;}
                    if(band.slot.isActiveAndEnabled)band.Sync();
                }catch(Exception e){Error(e);stale225.Add(pair.Key);}
            }
            foreach(var key in stale225)
                if(bands225.Remove(key,out var band))try{band.Clear();}catch(Exception e){Error(e);}
        }
        static void FieldPoll(){
            stale225.Clear();
            foreach(var pair in cells225)if(!pair.Value.view)stale225.Add(pair.Key);
            foreach(var key in stale225)cells225.Remove(key);
        }
        static void FieldStop(){
            foreach(var band in bands225.Values)try{band.Clear();}catch(Exception e){Error(e);}
            foreach(var paint in cells225.Values)try{paint.Clear();}catch(Exception e){Error(e);}
            bands225.Clear();cells225.Clear();queue225.Clear();stale225.Clear();
        }
    }
}
