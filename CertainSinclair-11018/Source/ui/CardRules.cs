using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CertainSinclair.UI220.Cards {
    internal static class CardRules {
        internal static string SkinPreview(string sprite,int selected,bool dedicated)=>
            dedicated && selected==Battle225.Id && sprite=="11018" ? "Default" : null;
        internal static bool Eligible(bool initialized,bool player,int id)=>
            initialized && player && id==Battle225.Id;
        internal static bool NativeCut(string name)=>name is "11018_normal" or "11018_gacksung";
    }

    // No texture setter. Returning a pooled material must not restore an old portrait.
    internal interface ICutMaterial<V> {
        bool Ready {get;}
        V Offset {get;set;}
        float CloseUp {get;set;}
    }
    internal sealed class CutSwap<V> {
        ICutMaterial<V> material;
        V before,applied;
        float zoom,scale;
        internal void Restore(){
            var m=material;
            material=null;
            if(m==null||!m.Ready)return;
            // Native Init can replace the texture without resetting the framing.
            // Restore each field independently, preserving other viewers' edits.
            try{
                if(EqualityComparer<V>.Default.Equals(m.Offset,applied))m.Offset=before;
            }finally{
                if(m.CloseUp==scale)m.CloseUp=zoom;
            }
        }
        internal bool Apply(ICutMaterial<V> target,V offset,float closeUp){
            Restore();
            if(target==null||!target.Ready)return false;
            before=target.Offset;
            zoom=target.CloseUp;
            applied=offset;
            scale=closeUp;
            material=target;
            try{
                target.Offset=offset;
                target.CloseUp=closeUp;
                return true;
            }catch{Restore();throw;}
        }
    }

    // One lease per dedicated SD preview. A recycled widget may already have a
    // new source or a foreign override when its old owner is released.
    internal sealed class SkinSwap {
        readonly Image image;
        Sprite source,prior,ours;
        Material material;
        internal SkinSwap(Image view){image=view;}
        internal void Undo(){
            if(image&&ours&&image.m_OverrideSprite==ours)
                image.overrideSprite=image.sprite==source&&image.material==material&&prior?prior:null;
            source=prior=ours=null;
            material=null;
        }
        internal bool Apply(Sprite chosen){
            if(!image||!chosen)return false;
            if(image.sprite!=source||image.material!=material)Undo();
            var current=image.m_OverrideSprite;
            if(ours&&current==ours)return true;
            if(current&&current!=image.sprite)return false;
            source=image.sprite;
            material=image.material;
            prior=current;
            ours=chosen;
            image.overrideSprite=chosen;
            return true;
        }
    }
}
