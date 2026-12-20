using System;
using System.Collections.Generic;

namespace CertainSinclair.UI220.Frames {
    // Shared by the Frames adapter and the offline simulation. Identity is the
    // IL2CPP object pointer, independent of wrapper or collection identity.
    internal interface IStatusRow<T> where T:class {
        IntPtr Address {get;}
        string Key {get;}
        string Icon {get;set;}
        T Sprite {get;set;}
    }
    internal sealed class StatusRows<T> where T:class {
        sealed class Entry {
            internal IStatusRow<T> row;
            internal IntPtr address;
            internal string icon,original;
            internal T sprite,before;
            internal bool Matches(IStatusRow<T> other,string key)=>
                row.Address==address&&row.Key==key&&other?.Address==address&&other.Key==key;
        }
        static readonly string[] keys={"DrunkAwakeningAlly","SipOfAlcoholAlly","Hoegwangbanjo"};
        readonly Dictionary<string,Entry> live=new();
        readonly Func<T,T,bool> same;
        readonly Action releaseUI,flush;
        readonly Action<Exception> error;
        IntPtr table,list;
        internal StatusRows(Func<T,T,bool> same,Action releaseUI,Action flush,Action<Exception> error){
            this.same=same;this.releaseUI=releaseUI;this.flush=flush;this.error=error;
        }
        internal int Count=>live.Count;
        bool changed;
        void Restore(string key,Entry e){
            if(e.Matches(e.row,key)){
                if(e.row.Icon==e.icon&&e.icon!=e.original){e.row.Icon=e.original;changed=true;}
                if(same(e.row.Sprite,e.sprite)&&!same(e.sprite,e.before)){e.row.Sprite=e.before;changed=true;}
            }
            live.Remove(key);
        }
        void Update(string key,IStatusRow<T> row,T sprite,bool reload){
            live.TryGetValue(key,out var old);
            if(old!=null&&(!old.Matches(row,key)||sprite==null)){
                Restore(key,old);
                old=null;
            }
            if(sprite==null||row==null||row.Address==IntPtr.Zero||row.Key!=key)return;
            string icon=Rules.StatusIcon(Rules.Identity,key);
            var current=row.Sprite;
            var name=row.Icon;
            if(old!=null){
                if(name==old.icon&&same(current,old.sprite)&&same(sprite,old.sprite))return;
                // A different writer owns the changed field until the next Init.
                if(!reload)return;
            }
            var entry=new Entry{row=row,address=row.Address,icon=icon,sprite=sprite,
                original=old!=null&&name==old.icon?old.original:name,
                before=old!=null&&same(current,old.sprite)?old.before:current};
            live[key]=entry;
            try{
                if(name!=icon){row.Icon=icon;changed=true;}
                if(!same(current,sprite)){row.Sprite=sprite;changed=true;}
            }catch{
                // Never leave a half-written pair after an interop failure.
                Restore(key,entry);
                throw;
            }
        }
        internal void Sync(IntPtr host,IntPtr items,bool init,Func<string,IStatusRow<T>> find,Func<string,T> load){
            bool ready=host!=IntPtr.Zero&&items!=IntPtr.Zero;
            bool replaced=host!=table||items!=list;
            if(replaced||!ready)releaseUI();
            table=host;list=items;
            changed=false;
            try{
                foreach(var key in keys){
                    try{
                        var row=ready?find(key):null;
                        T sprite=row!=null&&row.Key==key?load(Rules.StatusIcon(Rules.Identity,key)):null;
                        Update(key,row,sprite,init||replaced);
                    }catch(Exception e){error(e);}
                }
            }finally{if(changed)flush();}
        }
        internal void Stop()=>Sync(IntPtr.Zero,IntPtr.Zero,false,null,null);
    }
}
