using System;
using System.Collections.Generic;
using System.Reflection;
using SD;
using FMODUnity;
using FMOD.Studio;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace CertainSinclair.Voice221
{
    internal static class VoiceTimeline
    {
        sealed class Cue
        {
            internal double Frame;
            internal Clip Clip;
            internal string Key;
            internal bool Done;
            internal FMODEventPlayable Track;
        }
        sealed class Cast
        {
            internal CharacterAppearance Actor;
            internal PlayableDirector Director;
            internal TimelineAsset Asset;
            internal int Version;
            internal string Slot;
            internal Line Line;
            internal bool Captioned,Quiet,Projected;
            internal int NativeFrame=-1;
            internal string NativeKey;
            internal bool Current(){
                if(!Actor||!Director||Director.playableAsset!=Asset)return false;
                var view=Actor.GetView();
                return view&&view.Appearance==Actor&&view.SkillPresentationVersion==Version&&VoiceRouter.Ours(view.unitModel);
            }
            internal double Last = -1;
            internal readonly List<Cue> Cues = new();
        }
        static Cast cast;
        static FieldInfo current;
        static object run;
        static PlayableDirector story;
        static StoryClock clock;
        internal static bool InStory => run != null;
        internal static bool Quiet=>cast!=null&&cast.Quiet&&cast.Current();
        // TrySkinVoicePlay owns start, release and the per-owner/GUID cooldown.
        // Observe its Boolean only. A rejected native cue cannot fall through
        // to a duplicate PCM line two frames later.
        internal static void SkinPlayed(int __1,bool __result)=>Plugin.Safe(()=>{
            var c=cast;
            if(c==null||!c.Projected||c.Quiet||!c.Current()||c.NativeFrame!=Time.frameCount||c.NativeKey==null)return;
            var model=c.Actor.GetView().unitModel;
            if(__1!=model.GetUnitOrSkinVoiceID()&&__1!=model.GetOriginUnitID())return;
            foreach(var cue in c.Cues){
                if(cue.Done||cue.Key!=c.NativeKey)continue;
                cue.Done=true;
                if(__result){VoiceRouter.Played(cue.Clip);Caption(c);}
                break;
            }
            c.NativeKey=null;
        });

        internal static bool Owns(GameObject target, PlayableDirector director)
        {
            var c = cast;
            if (c == null || !c.Actor || !c.Director || c.Director.playableAsset != c.Asset) return false;
            if (director) return director == c.Director;
            if (!target) return c.Actor.IsRunningTimeline;
            var root = c.Actor.transform;
            return target.transform.IsChildOf(root) || root.IsChildOf(target.transform);
        }

        internal static bool Replace(string key, GameObject target, PlayableDirector director)
        {
            var c=cast;
            if(c==null||!key.StartsWith("9SV-BAT12-",StringComparison.Ordinal)||!Owns(target,director))return false;
            if(c.Quiet||!c.Current())return true;
            if(!Plugin.Mapping.Enabled)return false;
            if(Rules.ReplaceTrack(c.Slot,key,c.Line?.Audio.Id))return true;
            if(c.Projected){c.NativeFrame=Time.frameCount;c.NativeKey=key;}
            return false;
        }

        static void Caption(Cast c)
        {
            if (c.Captioned || c.Line == null) return;
            c.Captioned = true;
            VoiceCaptions.Caption(c.Slot, c.Line, c.Line.Audio.Duration);
        }

        static bool Accept(Cast c, Cue cue, EventInstance ev)
        {
            if (cue.Done || !VoicePlayback.Native(ev, cue.Clip)) return false;
            cue.Done = true;
            VoiceRouter.Played(cue.Clip);
            if (VoicePlayback.Slot != null) VoicePlayback.Stop();
            Caption(c);
            Plugin.Note("Native voice " + c.Slot + " " + cue.Key);
            return true;
        }

        internal static void Native(string key, GameObject target, PlayableDirector director, EventInstance instance)
        {
            if (cast == null || cast.Quiet || !Owns(target, director)) return;
            foreach (var cue in cast.Cues)
                if (cue.Key == key && !cue.Done) { Accept(cast, cue, instance); break; }
        }

        static void Tracks(Cast c)
        {
            var id = c.Line.Audio.Id;
            var clips = VoiceConfig.Clips;
            if (c.Slot == "skill_s6" && id == Rules.Mother)
            {
                c.Cues.Add(new Cue { Frame = 40, Clip = clips[id + "-01"] });
                return;
            }
            bool segmented = c.Slot == "skill_s3" && id == Rules.Mother;
            bool native = segmented || (c.Slot == "skill_s7_zhen" && id == Rules.Zhen) ||
                (c.Slot == "skill_s7_drunk" && id == Rules.Drunk);
            if (native)
            {
                // Follow authored clip times, including separate S3 coin timelines.
                for (int i = 0; i < c.Asset.outputTrackCount; ++i)
                {
                    var track = c.Asset.GetOutputTrack(i);
                    if (!track || track.mutedInHierarchy) continue;
                    foreach (var item in track.clips)
                    {
                        if (!item.asset) continue;
                        var ev = item.asset.TryCast<FMODEventPlayable>();
                        if (!ev) continue;
                        string key = VoiceGuard.Resolve(ev.EventReference.Guid);
                        if (key != id && !(segmented && key == id + "-01")) continue;
                        var clip = segmented && key == id ? clips[id + "-part1"] : clips[key];
                        c.Cues.Add(new Cue { Frame = item.start * 60, Clip = clip, Key = key, Track = ev });
                    }
                }
                if (segmented || c.Cues.Count > 0) return;
            }
            c.Cues.Add(new Cue { Frame = 0, Clip = c.Line.Audio, Key = native ? id : null });
        }

        internal static void Bind(CharacterAppearance __instance, TimelineAsset __0, MOTION_DETAIL __2) => Plugin.Safe(() =>
        {
            if (!__instance || !__0) return;
            var v = __instance.GetView();
            if (!v || v.Appearance!=__instance || !VoiceRouter.Ours(v.unitModel) || Battle225.Ghost(__instance)){
                if(cast?.Actor==__instance)cast=null;
                return;
            }
            var d = __instance._playableDirector;
            if (!d) return;
            var viewer = v.SkillPresentationViewer ?? v.GetCurrentSkillViewer() ?? v.GetTimelineSkillViewer();
            int skill = viewer != null && viewer.GetSkillActor() == v ? viewer.GetSkillID() : 0;
            string name = __0.name.Replace("(Clone)", "").Trim();
            string motion=__2.ToString();
            bool quiet=Rules.QuietStar(VoiceRouter.Field,motion,name);
            string slot = Rules.Motion(name,motion,skill);
            if(!Plugin.Mapping.Enabled&&!quiet)return;
            if (cast != null && cast.Actor == __instance && cast.Asset == __0 &&
                cast.Version == v.SkillPresentationVersion && cast.Slot == slot && d.time * 60 >= cast.Last - 1) return;
            cast = null;
            if(quiet||VoiceRouter.Busy&&slot!=null){
                cast=new Cast{Actor=__instance,Asset=__0,Director=d,Version=v.SkillPresentationVersion,Slot=slot,Quiet=true};
                if(quiet){VoicePlayback.Stop();VoiceCaptions.HideBubble();Finish();}
                return;
            }
            if (slot == null) return;
            if (slot == "skill_special") { VoiceRouter.Special(d); return; }
            var line = VoiceRouter.Lookup(slot);
            if (line == null) return;
            cast = new Cast { Actor = __instance, Asset = __0, Director = d, Version = v.SkillPresentationVersion,
                              Slot = slot, Line = line, Projected=v.unitModel.IsSkinUnit() };
            Tracks(cast);
        });

        internal static void End(CharacterAppearance __instance) => Plugin.Safe(() =>
        {
            if (cast == null || cast.Actor != __instance) return;
            cast = null;
            // No stop on skill end: the 05-3 tail outlives EndCheaker.
            if (!InStory) VoicePlayback.Detach();
        });

        internal static void Tick()
        {
            var c = cast;
            if (c == null || InStory || VoiceRouter.StagePaused) return;
            var dir = c.Director;
            if(!c.Current()){
                cast=null;
                if(c.Projected){VoicePlayback.Stop();VoiceCaptions.HideBubble();}
                return;
            }
            if(c.Quiet)return;
            if (dir.state != PlayState.Playing) return;
            double frame = dir.time * 60;
            foreach (var cue in c.Cues)
            {
                if (cue.Done || frame < cue.Frame) continue;
                if (cue.Track)
                {
                    var segment = cue.Track.TryCast<FMODVoiceSegmentClip>();
                    if (segment)
                    {
                        var active = segment.SegmentBehaviour;
                        if (active != null && Accept(c, cue, active.EventInstance)) continue;
                    }
                    else
                    {
                        var behavior = cue.Track.Behavior;
                        if (behavior != null && Accept(c, cue, behavior.EventInstance)) continue;
                    }
                }
                // Give native registration two frames before Studio/PCM fallback.
                if (cue.Key != null && frame < cue.Frame + 2) continue;
                cue.Done = true;
                if (frame > cue.Frame + 30) continue;
                if(VoiceRouter.Busy)continue;
                if(VoicePlayback.Play(c.Slot, cue.Clip, dir))VoiceRouter.Played(cue.Clip);
                Caption(c);
            }
            c.Last = frame;
        }

        const BindingFlags Fields = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
        static object Read(object obj, string field) => obj.GetType().GetField(field, Fields)?.GetValue(obj);
        static void Observe(BattleProduceManager manager)
        {
            if (!Plugin.Mapping.Enabled || VoiceRouter.Field || !manager || !manager.GetIsProducing() || !manager.IsCurrentProduce("a1c9p3_r1"))
            { Finish(); return; }
            // Never substitute the actor's carrier time or an unrelated campaign scene.
            if (current == null)
            {
                foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
                {
                    if (assembly.GetName().Name != "CoinShowcase") continue;
                    current = assembly.GetType("CertainSinclair.First", false)?.GetField("current",
                        BindingFlags.NonPublic | BindingFlags.Static);
                    break;
                }
            }
            var value = current?.GetValue(null);
            if (value == null || (Read(value, "mgr") as BattleProduceManager) != manager) { Finish(); return; }
            if (!ReferenceEquals(run, value))
            {
                Finish();
                var dir = Read(value, "dir") as PlayableDirector;
                var actor = Read(value, "actor") as CharacterAppearance;
                if (!dir || !dir.playableAsset || !dir.playableAsset.name.StartsWith(Rules.Story, StringComparison.Ordinal)
                    || !actor) return;
                var model=actor.GetView()?.unitModel;
                if(model==null||!Rules.StoryAllowed(Battle225.Limto,model.IsSkinUnit(),Battle225.Ghost(actor),VoiceRouter.Ours(model)))return;
                bool star = Read(value, "star") != null;
                run = value;
                story = dir;
                clock = new StoryClock(star, Plugin.Mapping.Get(star ? "cutscene_943b" : "cutscene_943a"));
                cast = null;
                VoicePlayback.Stop();
                VoiceCaptions.HideBubble();
            }
            if (!story || !story.playableAsset) { Finish(); return; }
            if (!clock.Advance(story.time, story.state != PlayState.Playing || VoiceRouter.StagePaused, out var line))
                return;
            // CoinShowcase briefly holds the director between coins. Keep the PCM channel
            // detached from that director. Only a real stage pause freezes its audio.
            if (line != null) VoiceRouter.Play(clock.Star ? "cutscene_943b" : "cutscene_943a", line, null);
            if (clock.Star && clock.Lines.Count == 3)
                VoiceCaptions.Stamp(clock.Lines, clock.Frame + 968);
        }

        internal static void Watch(BattleProduceManager __instance) => Plugin.Safe(() => Observe(__instance));
        internal static void EndProduce(BattleProduceManager __instance) => Plugin.Safe(() =>
        {
            if (run != null && (Read(run, "mgr") as BattleProduceManager) == __instance) Finish();
        });
        static void Finish()
        {
            if (run == null) return;
            run = null;
            clock = null;
            story = null;
            if (VoicePlayback.Slot is "cutscene_943a" or "cutscene_943b") VoicePlayback.Stop();
            VoiceCaptions.HideStory();
        }
        internal static void Reset() { cast = null; current = null; Finish(); }
    }
}
