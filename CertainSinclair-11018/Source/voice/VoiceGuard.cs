using System;
using System.Collections.Generic;
#if !SIM
using FMODUnity;
using FMOD.Studio;
#endif

namespace CertainSinclair.Voice221
{
    internal static class VoiceGuard
    {
        // Independent of user configuration, preload success and mixer state.
        static readonly HashSet<string> Original = new(StringComparer.OrdinalIgnoreCase)
        {
            "battle_break_11018_1",
            "battle_clear_11018_1",
            "battle_clear_ex_11018_1",
            "battle_dead_11018_1",
            "battle_defeat_11018_1",
            "battle_endcommand_11018_1",
            "battle_enemy_break_11018_1",
            "battle_kill_11018_1",
            "battle_s1_11018_1_1",
            "battle_s1_11018_1_1-01",
            "battle_s1_11018_1_1-02",
            "battle_s1_11018_1_2",
            "battle_s1_11018_1_2-01",
            "battle_s1_11018_1_2-02",
            "battle_s1_11018_1_3",
            "battle_s1_11018_1_3-01",
            "battle_s1_11018_1_3-02",
            "battle_s2_11018_1_1",
            "battle_s2_11018_1_1-01",
            "battle_s2_11018_1_2",
            "battle_s2_11018_1_2-01",
            "battle_s2_11018_1_3",
            "battle_s2_11018_1_3-01",
            "battle_s2_11018_1_4",
            "battle_s2_11018_1_4-01",
            "battle_s2_11018_1_5",
            "battle_s3_11018_1_1_1",
            "battle_s3_11018_1_1_2",
            "battle_s3_11018_1_1_3",
            "battle_s3_11018_1_1_4",
            "battle_s3_11018_1_1_5",
            "battle_s3_11018_1_1_6",
            "battle_s3_11018_1_2_1",
            "battle_s3_11018_1_2_2",
            "battle_s3_11018_1_2_3",
            "battle_s3_11018_1_2_4",
            "battle_s3_11018_1_2_5",
            "battle_s3_11018_1_2_6",
            "battle_select_11018_1",
            "battle_special_11018_1_1_1",
            "battle_special_11018_1_1_2",
            "battle_special_11018_1_1_3",
            "battle_special_11018_1_1_4",
            "battle_special_11018_1_2_1",
            "battle_special_11018_1_2_2",
            "battle_special_11018_1_2_3",
            "battle_special_11018_1_2_4",
            "battle_special_11018_2_1",
            "battle_special_11018_2_2",
            "battle_special_11018_2_3",
            "battle_special_11018_2_4",
            "battle_special_11018_4",
            "battleentry_11018_1",
            "choice_fail_n_11018_1",
            "choice_success_p_11018_2",
            "formation_11018_1",
            "gacksung_11018_1",
            "get_11018_1",
            "lobby_morning_11018_1",
            "lobby_night_11018_1",
            "lobby_noon_11018_1",
            "neglect_11018_1",
            "smalltalk_11018_1",
            "smalltalk_11018_2",
            "smalltalk_11018_3",
            "smalltalk_11018_4",
            "smalltalk_11018_5",
        };

        internal static bool Deny(string value) => Original.Contains(Rules.Leaf(value));

        // Harmony initializes a skipped value-returning original to default(EventInstance).
        // No by-ref struct or string result crosses the IL2CPP patch boundary.
        internal static bool Create(string __0)
        {
            if (!Deny(__0)) return true;
            var slot = VoiceLobby.Slot(__0);
#if !SIM
            try{if(slot==null && VoiceRouter.View()?.unitModel?.IsSkinUnit()==true)return false;}
            catch(Exception e){Plugin.Warn(e);return false;}
#endif
            if (slot == null || (!VoiceLobby.Outside(slot) && !VoiceLobby.Previewing))
                return true; // Combat uses the existing validation and event guards.
            Plugin.Safe(() => VoiceLobby.Created(slot));
            return false;
        }
#if !SIM
        internal static string Resolve(FMOD.GUID guid)
        {
            // Identical four native little-endian words in Master.strings and EventReference.
            var key = (guid.Data1, guid.Data2, guid.Data3, guid.Data4);
            return Catalog.Events.TryGetValue(key, out var id) ? id : "";
        }

        static string Resolve(EventInstance instance)
        {
            if (instance.handle == IntPtr.Zero || !instance.isValid()) return "";
            if (instance.getDescription(out var desc) != FMOD.RESULT.OK) return "";
            if (desc.getID(out var guid) == FMOD.RESULT.OK)
            {
                var key = Resolve(guid);
                if (key.Length > 0) return key;
            }
            return desc.getPath(out var path) == FMOD.RESULT.OK ? Rules.Leaf(path) : "";
        }

        internal static bool Validate(string __0, ref bool __result)
        {
            if (!Deny(__0)) return true;
            __result = false;
            return false;
        }

        internal static bool Enter(FMODEventPlayableBehavior __instance)
        {
            try
            {
                string key = Resolve(__instance.EventReference.Guid);
                if (Deny(key)) return false;
                if (!key.StartsWith("9SV-BAT12-", StringComparison.Ordinal)) return true;
                var target = __instance.TrackTargetObject;
                if (VoiceTimeline.Replace(key, target, null)) return false;
                if (key == Rules.Drunk && VoiceTimeline.Owns(target, null))
                    __instance.StopType = FMODUnity.STOP_MODE.None;
                return true;
            }
            catch (Exception e) { Plugin.Warn(e); return false; }
        }

        internal static void Played(FMODEventPlayableBehavior __instance, bool __runOriginal)
        {
            if (!__runOriginal) return;
            try
            {
                string key = Resolve(__instance.EventReference.Guid);
                if (key.StartsWith("9SV-BAT12-", StringComparison.Ordinal))
                    VoiceTimeline.Native(key, __instance.TrackTargetObject, null, __instance.EventInstance);
            }
            catch (Exception e) { Plugin.Warn(e); }
        }

        internal static bool Voice(VoiceEventClass __0)
        {
            if (__0 == null) return true;
            try
            {
                string id = __0.voiceId;
                var ev = __0.instance_Voice;
                if (!Deny(id) && !Deny(Resolve(ev))) return true;
                if (ev.handle != IntPtr.Zero && ev.isValid())
                {
                    ev.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
                    ev.release();
                    __0.instance_Voice = default;
                }
                return false;
            }
            catch (Exception e) { Plugin.Warn(e); return false; }
        }

        internal static bool Segment(FMODVoiceSegmentBehaviour __instance)
        {
            try
            {
                var clip = __instance._asset;
                string key = clip ? Resolve(clip.EventReference.Guid) : "";
                if (key.Length == 0) key = Resolve(__instance.EventInstance);
                if (!Deny(key) && !Deny(Resolve(__instance.EventInstance)) &&
                    !VoiceTimeline.Replace(key, __instance.TrackTargetObject, __instance._director))
                {
                    if (key == Rules.Drunk && VoiceTimeline.Owns(__instance.TrackTargetObject, __instance._director))
                        __instance._playToEventEnd = true;
                    return true;
                }
                __instance._finished = true;
                __instance.StopVoice();
                return false;
            }
            catch (Exception e) { Plugin.Warn(e); return false; }
        }

        internal static void Registered(FMODVoiceSegmentBehaviour __instance, bool __runOriginal)
        {
            if (!__runOriginal) return;
            try
            {
                var clip = __instance._asset;
                if (clip) VoiceTimeline.Native(Resolve(clip.EventReference.Guid), __instance.TrackTargetObject,
                    __instance._director, __instance.EventInstance);
            }
            catch (Exception e) { Plugin.Warn(e); }
        }
#endif
    }
}
