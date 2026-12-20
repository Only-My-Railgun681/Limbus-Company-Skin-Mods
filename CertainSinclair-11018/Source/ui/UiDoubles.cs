#if SIM
// Minimal native-facing data. Tests run the actual Band, Tint, Queue, EvadeArt and Swap code.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Limtochess;
namespace UnityEngine {
    public class Object {
        static int serial;
        public IntPtr Pointer {get;} = new IntPtr(++serial);
        public static implicit operator bool(Object value)=>value!=null;
    }
    public sealed class Sprite:Object {
        public string name;
        public Sprite(string key){name=key;}
    }
    public sealed class Material:Object {}
    public record struct Color(float r,float g,float b,float a=1);
}
namespace UnityEngine.UI {
    public class Image:UnityEngine.Object {
        public Sprite sprite=new("native"),m_OverrideSprite=null;
        public Sprite overrideSprite {set=>m_OverrideSprite=value;}
        public Material material=null;
        public Color color=new(.2f,.1f,.3f,.7f);
    }
}
enum ATTRIBUTE_TYPE { NONE,INDIGO,CRIMSON,VIOLET,SHAMROCK }
sealed class SkillModel {
    public int id,sync;
    public string icon;
    public int GetID()=>id;
    public string GetSkillIconID()=>icon;
    public int GetGaksungLevel()=>sync;
}
sealed class SkillStaticData {public int ID;}
sealed class UISpriteDataManager:UnityEngine.Object {
    public static UISpriteDataManager _instance=new();
    public Sprite GetAttributeFrameSprite(ATTRIBUTE_TYPE kind,int tier)=>new($"frame/{kind}/{tier}");
}
sealed class UIColorManager:UnityEngine.Object {
    public static UIColorManager _instance=new();
    public Color GetAttributeTypeColor(ATTRIBUTE_TYPE kind)=>new(.4f,.5f,(int)kind/10f);
    public Color GetAttributeTypeGlowColor(ATTRIBUTE_TYPE kind)=>new(.7f,.6f,(int)kind/10f);
    public Color GetAttributeTypeFrameColor(ATTRIBUTE_TYPE kind)=>new(.5f,.8f,(int)kind/10f);
}
sealed class LimtoFeature_QueueHud {
    public struct Card { public Sprite Icon; public Color Frame; }
    public sealed class Fade { public Sprite Icon; public Color Back,Fallback; }
    public List<Card> _cards=new();
    public List<Fade> _fades=new();
}
namespace Limtochess {
    sealed class LimtoSkillArtRow {
        public sealed class Cell {public Image Art=new(), Frame=new();}
        public static Color UnusableFrameColor=new(.3f,.3f,.3f);
    }
    sealed class LimtoUIResonanceCount:UnityEngine.Object {
        public Image _image=new(),_text=new();
        public Color _color=new(.2f,.1f,.3f,.7f);
        public void SetColor(Color c){_image.color=_text.color=_color=c;}
    }
    sealed class LimtoUIIdentityBandSkill:UnityEngine.Object {
        public bool isActiveAndEnabled=true,ShownLocked;
        public int ShownSkillId,_ringGrade;
        public Material _grayMaterial=new();
        public Image _icon=new(),_frame=new(),_atkTypeBg=new(),_charge=new(),_readyFlash=new(),
                     _glow=new(),_ringInner=new(),_ringOuter=new();
        public LimtoUIResonanceCount _resonanceCount=new();
        public static Color RingColor(ATTRIBUTE_TYPE kind,int grade)=>new(.8f,grade/10f,(int)kind/10f);
    }
}
namespace CertainSinclair.UI220.Frames {
    static class Images {
        static readonly Dictionary<string,Sprite> map=new();
        internal static Sprite Resolve(string key){
            if(key==null)return null;
            if(!map.TryGetValue(key,out var sprite))map[key]=sprite=new(key);
            return sprite;
        }
        internal static void Publish(string key){}
    }
    static class Plan {
        internal static int Tier(int id,out ATTRIBUTE_TYPE kind){
            kind=(ATTRIBUTE_TYPE)Rules.Tier(id);
            return Rules.Tier(id);
        }
    }
    public sealed partial class Frames {
        static bool running=true;
        static void Error(Exception e)=>throw new InvalidOperationException("frame simulation",e);
        static Sprite Lookup(UISpriteDataManager m,Sprite src,ATTRIBUTE_TYPE kind,int tier)=>null;
        internal static void Transition(int n){
            var slot=new LimtoUIIdentityBandSkill();
            var skill=new SkillModel{sync=4,icon="1101804_4"};
            var palette=UIColorManager._instance;
            var native=slot._frame.color;
            var gray=new Color(.31f,.31f,.31f,.13f);
            void Check(bool ok,string message){if(!ok)throw new Exception(message);}
            void Bind(int id){
                BandReset(slot);
                skill.id=slot.ShownSkillId=id;
                BandBound(slot,skill);
            }
            try{
                switch(n){
                    case 16:{
                        Bind(1101801);
                        Check(slot._frame.m_OverrideSprite&&slot._icon.m_OverrideSprite.name=="40001301"&&slot._glow.color!=native,"attack");
                        slot._icon.sprite=new("1101804");
                        Bind(1101804);
                        Check(!slot._frame.m_OverrideSprite&&slot._glow.color==native&&slot._frame.color==native&&
                              slot._atkTypeBg.color==native&&slot._ringInner.color==native&&slot._charge.color==native,"defense release");
                        Check(slot._icon.m_OverrideSprite.name=="FutureEvade","base wins over skill and sync");
                        slot._icon.sprite=new("1101804_4");skill.sync=1;skill.icon="1101804";SyncBands();
                        Check(slot._icon.m_OverrideSprite.name=="FutureEvade_4","sprite tier four");
                        slot._icon.sprite=new("other");skill.icon="1101804_4";SyncBands();
                        Check(slot._icon.m_OverrideSprite.name=="FutureEvade_4","model ID");
                        skill.icon=null;skill.sync=4;SyncBands();
                        Check(slot._icon.m_OverrideSprite.name=="FutureEvade_4","model sync");
                        Bind(1101802);
                        Check(slot._frame.m_OverrideSprite&&slot._icon.m_OverrideSprite.name=="40001302"&&slot._glow.color!=native,"attack rebind");
                        slot.ShownSkillId=0;SyncBands();
                        Check(!slot._icon.m_OverrideSprite&&!slot._frame.m_OverrideSprite&&bands225.Count==0,"empty");
                        var row=new LimtoSkillArtRow.Cell();
                        RowBound(row,new SkillStaticData{ID=1101804},4);
                        Check(row.Art.m_OverrideSprite.name=="FutureEvade_4"&&!row.Frame.m_OverrideSprite,"UI sync");
                        RowReset(row);RowBound(row,new SkillStaticData{ID=1101801},4);
                        Check(SameRgb(row.Frame.color,palette.GetAttributeTypeColor(ATTRIBUTE_TYPE.INDIGO)),"row base");
                        RowReset(row);row.Frame.color=LimtoSkillArtRow.UnusableFrameColor;
                        RowBound(row,new SkillStaticData{ID=1101802},2);
                        Check(row.Frame.color==LimtoSkillArtRow.UnusableFrameColor&&!row.Frame.m_OverrideSprite,"row gray");
                        break;
                    }
                    case 17:{
                        slot.ShownLocked=true;slot._icon.material=slot._grayMaterial;
                        Bind(1101801);
                        Check(slot._icon.m_OverrideSprite.name=="40001301"&&slot._icon.material==slot._grayMaterial&&
                              slot._glow.color==native&&slot._frame.color==native,"locked");
                        slot.ShownLocked=false;slot._charge.material=slot._grayMaterial;SyncBands();
                        Check(slot._frame.color!=native&&slot._charge.color==native,"unlocked, gray charge");
                        slot._charge.material=null;slot._glow.color=gray;slot._frame.color=gray;
                        slot._atkTypeBg.color.a=.09f;slot.ShownLocked=true;SyncBands();
                        Check(slot._glow.color==gray&&slot._frame.color==gray&&slot._atkTypeBg.color==WithRgb(new Color(0,0,0,.09f),native)&&
                              slot._icon.m_OverrideSprite&&slot._icon.material==slot._grayMaterial,"lock preserves gray and live alpha");
                        slot.ShownLocked=false;SyncBands();
                        slot._frame.material=slot._grayMaterial;slot._glow.material=slot._grayMaterial;
                        SyncBands();Check(slot._frame.color==gray&&slot._glow.color==gray,"gray material");
                        break;
                    }
                    case 18:{
                        var count=slot._resonanceCount;
                        count._image.color.a=.06f;count._text.color.a=.89f;
                        var bg=slot._atkTypeBg.sprite;
                        Bind(1101801);
                        var kind=ATTRIBUTE_TYPE.INDIGO;
                        var basic=palette.GetAttributeTypeColor(kind);
                        for(int grade=0;grade<4;grade++){
                            slot._ringGrade=grade;
                            float alpha=new[]{0f,.5f,1f,.275f}[grade];
                            foreach(var img in new[]{slot._frame,slot._glow,slot._atkTypeBg,slot._ringInner,slot._ringOuter,slot._charge,slot._readyFlash})
                                img.color=new(.2f,.3f,.4f,alpha);
                            count._color=native;
                            SyncBands();
                            var ring=LimtoUIIdentityBandSkill.RingColor(kind,grade);
                            Check(slot._glow.color==WithRgb(new Color(0,0,0,alpha),palette.GetAttributeTypeGlowColor(kind))&&
                                  !slot._glow.m_OverrideSprite&&slot._frame.color.a==alpha,"dynamic glow");
                            Check(slot._atkTypeBg.sprite==bg&&!slot._atkTypeBg.m_OverrideSprite&&slot._atkTypeBg.color==slot._frame.color,"background");
                            Check(slot._ringOuter.color.a==alpha&&SameRgb(slot._ringOuter.color,ring)&&slot._ringInner.color==slot._ringOuter.color,"rings");
                            Check(slot._charge.color.a==alpha&&slot._readyFlash.color==slot._charge.color&&SameRgb(slot._readyFlash.color,basic),"charge/ready");
                            Check(SameRgb(count._color,basic)&&count._image.color.a==.06f&&count._text.color.a==.89f,"count");
                        }
                        BandReset(slot);Check(slot._glow.color.a==.275f&&slot._charge.color.a==.275f,"alpha on release");
                        break;
                    }
                    case 19:{
                        var queue=new LimtoFeature_QueueHud();
                        skill.id=1101801;Sprite prev=null;QueueIcon(skill,ref prev);
                        queue._cards.Add(new(){Icon=prev,Frame=native});QueueFrames(queue);
                        Check(queue._cards[0].Frame.a==native.a&&queue._cards[0].Frame!=native,"first card");
                        var fade=new LimtoFeature_QueueHud.Fade{Icon=prev,Back=native,Fallback=gray};
                        queue._fades.Add(fade);
                        skill.id=1101802;Sprite next=null;QueueIcon(skill,ref next);
                        queue._cards[0]=new(){Icon=next,Frame=native};QueueFrames(queue);
                        var c=palette.GetAttributeTypeFrameColor(ATTRIBUTE_TYPE.INDIGO);
                        Check(fade.Back==WithRgb(native,c)&&fade.Fallback==WithRgb(gray,c)&&queue._cards[0].Frame!=fade.Back,"fade retains old RGB, live alpha");
                        skill.id=1101804;Sprite def=new("1101804_4");QueueIcon(skill,ref def);
                        queue._cards=null;
                        foreach(var icon in new[]{def,new Sprite("foreign")}){
                            fade.Icon=icon;fade.Back=native;fade.Fallback=gray;QueueFrames(queue);
                            Check(fade.Back==native&&fade.Fallback==gray,"defense or foreign");
                        }
                        Check(def.name=="FutureEvade_4","queue image");
                        break;
                    }
                    default:throw new ArgumentOutOfRangeException(nameof(n));
                }
            }finally{FieldPoll();FieldStop();}
        }
    }
}
#endif
