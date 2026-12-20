#if !SIM
using System;
using System.Buffers.Binary;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Il2CppInterop.Runtime;
using UnityEngine;
using UnityEngine.Bindings;
using UnityEngine.UI;
using Obj=UnityEngine.Object;

namespace CertainSinclair.UI220 {
    internal static class Images {
        static readonly Dictionary<string,(Sprite sprite,Texture2D texture)> png=new(StringComparer.Ordinal);
        static readonly HashSet<string> failed=new();
        internal static Action<string> Warn=_=>{};
#if !CARDS
        // Use the concrete System.Type overload for additional IL2CPP component types.
        internal static IEnumerable<T> Visible<T>() where T:Obj {
            foreach(var value in Obj.FindObjectsByType(Il2CppType.Of<T>(),FindObjectsInactive.Exclude,FindObjectsSortMode.None)){
                if(!value)continue;
                var item=value.TryCast<T>();
                if(item)yield return item;
            }
        }
#endif
        static bool LoadPng(Texture2D tex,byte[] data,bool markNonReadable){
            if(!tex || data==null || data.Length==0)return false;
            var native=Obj.MarshalledUnityObject.MarshalNotNull(tex);
            if(native==IntPtr.Zero)return false;
            var pin=GCHandle.Alloc(data,GCHandleType.Pinned);
            try{
                // Both interop assemblies expose init-only fields and a void* constructor.
                // Read the x64 value as a whole, then check the actual fields before entering Unity.
                if(IntPtr.Size!=8)return false;
                var address=pin.AddrOfPinnedObject();
                Span<byte> bytes=stackalloc byte[16];
                bytes.Clear();
                BinaryPrimitives.WriteInt64LittleEndian(bytes,address.ToInt64());
                BinaryPrimitives.WriteInt32LittleEndian(bytes.Slice(8),data.Length);
                var span=MemoryMarshal.Read<ManagedSpanWrapper>(bytes);
                if(span.begin!=address||span.length!=data.Length)return false;
                return ImageConversion.LoadImage_Injected(native,ref span,markNonReadable);
            }finally{pin.Free();}
        }
        static (int width,int height) Size(string key)=>key switch {
            "Default"=>(422,554),
#if !CARDS
            "FutureEvade" or "FutureEvade_4"=>(256,256),
            "40001301" or "40001302" or "40001303" or "40001304" or "40001305"=>(256,256),
            "WillAwakenSinclair" or "LimitedAwakenSinclair" or "StudySignSinclair"=>(128,128),
#endif
            _=>throw new InvalidDataException("Unknown art key")
        };
        static void Release(Sprite icon,Texture2D tex){
            if(icon)Obj.Destroy(icon);
            if(tex)Obj.Destroy(tex);
        }
        internal static Sprite FileArt(string key){
            if(png.TryGetValue(key,out var cached)){
                if(cached.sprite&&cached.texture)return cached.sprite;
                png.Remove(key);
                Release(cached.sprite,cached.texture);
            }
            if(failed.Contains(key))return null;
            Texture2D tex=null;
            Sprite icon=null;
            try{
                var (w,h)=Size(key);
                var path=Path.Combine(BepInEx.Paths.PluginPath,"CertainSinclair","Art",key+".png");
                var data=File.ReadAllBytes(path);
                if(data.Length<33 || BinaryPrimitives.ReadUInt64BigEndian(data)!=0x89504E470D0A1A0AUL ||
                   BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(12))!=0x49484452 ||
                   BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(16))!=w ||
                   BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(20))!=h)
                    throw new InvalidDataException($"Expected {w}x{h} PNG");
                tex=new Texture2D(2,2,TextureFormat.RGBA32,false,false);
                if(!LoadPng(tex,data,true)||tex.width!=w||tex.height!=h||tex.mipmapCount!=1)
                    throw new InvalidDataException("PNG decode or texture layout");
                tex.hideFlags=HideFlags.HideAndDontSave;tex.name="FS222/"+key;
                tex.wrapMode=TextureWrapMode.Clamp;tex.filterMode=FilterMode.Bilinear;
                var pivot=key=="Default"?new Vector2(.52191943f,.10018051f):new Vector2(.5f,.5f);
                icon=Sprite.Create(tex,new Rect(0,0,w,h),pivot,100f,0,SpriteMeshType.FullRect);
                if(!icon)throw new InvalidDataException("Sprite "+key);
                icon.name=tex.name;icon.hideFlags=HideFlags.HideAndDontSave;
                png[key]=(icon,tex);
                return icon;
            }catch(Exception e){
                Release(icon,tex);
                failed.Add(key);Warn("Keep native image: "+key+" "+e.Message);
                return null;
            }
        }
#if !CARDS
        internal static Sprite Resolve(string key){
            return string.IsNullOrEmpty(key)?null:FileArt(key);
        }
        // Once given to native data, a sprite can outlive any tracked override
        // in a pooled Image or an unobserved log entry. Keep just those exports.
        static readonly HashSet<string> published=new();
        internal static void Publish(string key)=>published.Add(key);
#endif
        internal static void Shutdown(){
            foreach(var key in new List<string>(png.Keys)){
#if !CARDS
                if(published.Contains(key))continue;
#endif
                var pair=png[key];
                Release(pair.sprite,pair.texture);
                png.Remove(key);
            }
            failed.Clear();
        }
    }
#else
using UnityEngine;
using UnityEngine.UI;
namespace CertainSinclair.UI220 {
#endif
#if !CARDS
    internal sealed class Swap {
        internal Image view;
        internal Sprite source,prior,ours;
        Material material;
        // Frames attaches a binding generation.
        internal Generation generation { get; set; }
        internal bool Owns=>view&&ours&&view.m_OverrideSprite==ours;
        internal void Retire(){
            // Local art is private. Detach it without ever reviving a pooled override.
            if(generation?.current!=false&&Owns)view.overrideSprite=null;
            ours=prior=source=null;view=null;material=null;
        }
        internal void Undo(){
            if(generation?.current==false||view&&(view.sprite!=source||view.material!=material)){Retire();return;}
            if(Owns)view.overrideSprite=prior?prior:null;
            ours=null;
        }
        internal bool Apply(Image image,Sprite chosen,bool evade=false){
            if(!image||!chosen||generation?.current==false)return false;
            if(view!=image||source!=image.sprite||material!=image.material){Undo();view=image;source=image.sprite;material=image.material;}
            if(!Owns){
                prior=image.m_OverrideSprite;
                if(prior && prior!=source && !(evade&&Rules.GuardArt(prior.name)))return false;
            }
            if(image.m_OverrideSprite!=chosen)image.overrideSprite=chosen;
            ours=chosen;return true;
        }
    }
#endif
}
