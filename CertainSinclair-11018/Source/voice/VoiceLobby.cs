using System;
#if !SIM
using System.Runtime.InteropServices;
using Il2CppInterop.Runtime;
#endif
using MainUI;
using MainUI.Gacha;
using UnityEngine;

namespace CertainSinclair.Voice221
{
    // Main thread only. The original selectors still pick the actual leaf and return their
    // original strings. Only Create (or Basic for previews) starts a replacement.
    internal static class VoiceLobby
    {
        internal static string Slot(string path) =>
            VoiceText.Slots.TryGetValue(Rules.Leaf(path).ToLowerInvariant(), out var slot) ? slot : null;
        internal static bool Outside(string slot) => slot is "get" or "gacksung" or "neglect" or
            "smalltalk_1" or "smalltalk_2" or "smalltalk_3" or "smalltalk_4" or "smalltalk_5" || TimeSlot(slot);
        internal static bool Previewing => clicking && clicking._currentPersonalityID == Rules.Owner;

        enum Surface { Other, Lobby, Page, Acquisition, Tier }
        static Surface surface;
        static bool loginPlayed;
        static MainLobbyPersonalityCard card;
        static string playing, source;
        static GetNewCardTimelineScriptBase acquisition, waiting;
        static TierUpEffectUIPanel tier;
        static PersonalityStoryPersonalityUI page, clicking;
        static Line line;
        static double started, deadline;
        static double Now => Time.realtimeSinceStartupAsDouble;

        static bool TimeSlot(string slot) => slot is "lobby_morning" or "lobby_noon" or "lobby_night";
        static Line Find(string slot)
        {
            var lines = Plugin.Mapping.Get(slot);
            return lines.Count == 0 ? null : lines[0];
        }
        static int SelectedId(MainLobbyPersonalityCard host)
        {
            var pair = host._currentSelectedPersonality;
            if (pair == null) return 0;
#if SIM
            return pair.Item1;
#else
            // Il2CppInterop ValueTuple<int,int>.get_Item1() double-boxes value-type
            // generic fields in PointerToValueGeneric<int>(ptr, true, false).
            // Unbox the boxed ValueTuple directly; Item1 is Int32 at offset +0.
            var ptr = pair.Pointer;
            if (ptr == IntPtr.Zero) return 0;
            var data = IL2CPP.il2cpp_object_unbox(ptr);
            int id = data != IntPtr.Zero ? Marshal.ReadInt32(data) : 0;
            GC.KeepAlive(pair);
            return id;
#endif
        }
        static bool Selected(MainLobbyPersonalityCard host) =>
            host && host.isActiveAndEnabled && SelectedId(host) == Rules.Owner;

        // GetLobbyVoice is only a selector. No coroutine or timing dependency.
        internal static void Greeting(int __0) => Request(__0);
        internal static void Request(int __0) => Plugin.Safe(() =>
        {
            if (__0 != Rules.Owner) Finish();
        });

        static string GreetingSlot(string slot) =>
            !loginPlayed && Find("lobby_login") != null ? "lobby_login" : slot;

        // StartDialog reads GetDataList("11018") synchronously. Let it choose
        // the label, layout, scroll and lifetime, including for the first login.
        internal static void DialogBefore(int __0, string __1) => Plugin.Safe(() =>
        {
            VoiceText.RestoreDialog(); // a previous native call may have skipped its postfix
            if (Previewing || __0 != Rules.Owner) return;
            var slot = Slot(__1);
            if (!Outside(slot)) return;
            var login = TimeSlot(slot) && !loginPlayed ? Find("lobby_login") : null;
            VoiceText.SyncDialog(Rules.Leaf(__1).ToLowerInvariant(), login?.Dialogue);
        });

        internal static void DialogReady(MainLobbyPersonalityCard __instance, int __0, string __1) => Plugin.Safe(() =>
        {
            VoiceText.RestoreDialog();
            if (Previewing) return;
            var slot = Slot(__1);
            if (__0 != Rules.Owner || !Outside(slot))
            {
                if (surface == Surface.Lobby) Finish();
                return;
            }
            if (TimeSlot(slot))
            {
                // Native PlayVoice normally shows the dialog *before* its async Create.
                bool active = surface == Surface.Lobby && playing != null &&
                              (playing == "lobby_login" || source == slot) && VoicePlayback.Slot == playing;
                if (!active) Finish();
                card = __instance;
                surface = Surface.Lobby;
                return;
            }
            // Small talk and idle normally create audio before opening the dialog.
            if (playing == null || source != slot || surface == Surface.Page) return;
            card = __instance;
            surface = Surface.Lobby;
        });

        internal static void Created(string slot)
        {
            if (Previewing) { Preview(slot); return; }
            if (TimeSlot(slot))
            {
                var host = card;
                string target = GreetingSlot(slot);
                if (Start(slot, target, Surface.Lobby))
                {
                    if (target == "lobby_login") loginPlayed = true;
                    if (Selected(host)) card = host;
                }
                return;
            }
            if (slot == "get" && acquisition && acquisition.isActiveAndEnabled && acquisition._currnetId == Rules.Owner)
                Start(slot, slot, Surface.Acquisition);
            else if (slot == "gacksung" && tier && tier.isActiveAndEnabled)
                Start(slot, slot, Surface.Tier);
            else Start(slot, slot, Surface.Other);
        }

        static void Preview(string slot)
        {
            if (page == clicking && source == slot && playing != null) return;
            if (Start(slot, slot, Surface.Page)) page = clicking;
        }

        // In the library even a battle result is a preview. Outside it, let the
        // battle router keep its own admission, choice and caption behavior.
        internal static bool Basic(string slot)
        {
            if (Previewing) Preview(slot);
            else if (Outside(slot)) Start(slot, slot, Surface.Other);
            else return false;
            return true;
        }

        static bool Start(string raw, string target, Surface host)
        {
            if (host != Surface.Lobby && source == raw && playing != null && Now - started < .12 &&
                (surface == host || host == Surface.Other)) return false;
            Finish();
            var next = Find(target);
            if (next == null || !VoicePlayback.PlayOutside(target, next.Audio)) return false;
            source = raw;
            playing = target;
            surface = host;
            line = next;
            started = Now;
            deadline = started + next.Audio.Duration + .25; // bounded fallback if FMOD stops reporting
            return true;
        }

        internal static void Acquired(GetNewCardTimelineScriptBase __instance, PersonalityStaticData __0) => Plugin.Safe(() =>
        {
            if (surface == Surface.Acquisition) Finish();
            acquisition = __0 != null && __0.id == Rules.Owner ? __instance : null;
            if (acquisition && acquisition._punchline && Find("get") is Line cue)
                VoiceCaptions.Write(acquisition._punchline.tmp_punchLine, cue.Text);
        });

        // The native async wait exits immediately on a zero handle. Hold only the
        // non-immediate, wait-for-voice completion and always honor skip/teardown.
        internal static bool Ending(GetNewCardTimelineScriptBase __instance, bool __0)
        {
            try
            {
                if (surface != Surface.Acquisition || __instance != acquisition) return true;
                if (!__0 && __instance._isWaitVoice && __instance._currnetId == Rules.Owner &&
                    playing == VoicePlayback.Slot && Now < deadline)
                {
                    waiting = __instance;
                    return false;
                }
                waiting = null;
                Finish();
            }
            catch (Exception e) { Plugin.Warn(e); }
            return true;
        }

        internal static void TierReady(TierUpEffectUIPanel __instance, int __1) => Plugin.Safe(() =>
        {
            if (surface == Surface.Tier) Finish();
            tier = __1 == Rules.Owner ? __instance : null;
            if (tier && tier._subtitle && Find("gacksung") is Line cue)
                VoiceCaptions.Write(tier._subtitle.tmp_punchLine, cue.Text);
        });
        internal static void TierRequest(TierUpEffectUIPanel __instance) => Plugin.Safe(() =>
        {
            // The panel may return without a voice. Never start PCM until we see its leaf.
            if (tier != __instance) { tier = null; if (surface == Surface.Tier) Finish(); }
        });

        internal static void Click(PersonalityStoryPersonalityUI __instance, string __0) => Plugin.Safe(() =>
        {
            VoiceText.RestoreDialog();
            clicking = null;
            Finish();
            if (__instance._currentPersonalityID == Rules.Owner && Slot(__0) != null) clicking = __instance;
        });
        internal static void Clicked(PersonalityStoryPersonalityUI __instance, string __0)
        {
            var requested = clicking;
            clicking = null;
            Plugin.Safe(() =>
            {
                if (!requested || requested != __instance || requested._currentPersonalityID != Rules.Owner) return;
                // A missing native localized row can bypass Basic.
                var slot = Slot(__0);
                if (slot == null) return;
                if (page != requested && Start(slot, slot, Surface.Page)) page = requested;
                if (page != requested || source != slot) return;
                if (page._voiceTextShowingCoroutine != null)
                {
                    page.StopCoroutine(page._voiceTextShowingCoroutine);
                    page._voiceTextShowingCoroutine = null;
                }
                if (page._voiceParentObj) page._voiceParentObj.SetActive(true);
                if (page._voiceText) page._voiceText.gameObject.SetActive(true);
                VoiceCaptions.Write(page._voiceText, line.Dialogue);
            });
        }
        internal static void PageStop(PersonalityStoryPersonalityUI __instance) => Plugin.Safe(() =>
        {
            if (surface == Surface.Page && page == __instance) Finish();
        });

        static void Finish(bool hidePage = true)
        {
            var end = waiting;
            waiting = null;
            var oldPage = surface == Surface.Page && hidePage ? page : null;
            card = null;
            page = null;
            surface = Surface.Other;
            if (playing != null && VoicePlayback.Slot == playing) Plugin.Safe(VoicePlayback.Stop);
            source = playing = null;
            line = null;
            if (oldPage) Plugin.Safe(() =>
            {
                if (oldPage._voiceParentObj) oldPage._voiceParentObj.SetActive(false);
            });
            Plugin.Safe(() => { if (end && end._currnetId == Rules.Owner) end.EndTimelineEvent(true); });
        }

        internal static void Tick()
        {
            VoiceText.RestoreDialog();
            if (playing == null)
            {
                if (surface == Surface.Lobby && (!Selected(card) || (card._mainCg && card._mainCg.alpha <= 0)))
                    Finish();
                return;
            }
            if (VoicePlayback.Slot != playing || Now >= deadline) { Finish(); return; }
            switch (surface)
            {
                case Surface.Lobby:
                    // Create can also precede StartDialog or arrive without any card.
                    if (ReferenceEquals(card, null)) break;
                    if (!Selected(card) || (card._mainCg && card._mainCg.alpha <= 0)) { Finish(); return; }
                    break;
                case Surface.Page:
                    if (page && page._currentPersonalityID != Rules.Owner) { Finish(false); return; }
                    if (!page || !page.isActiveAndEnabled ||
                        !page._voiceParentObj || !page._voiceParentObj.activeInHierarchy)
                    { Finish(); return; }
                    if (page._voiceText && !page._voiceText.gameObject.activeSelf) page._voiceText.gameObject.SetActive(true);
                    VoiceCaptions.Write(page._voiceText, line.Dialogue);
                    break;
                case Surface.Acquisition:
                    if (!acquisition || !acquisition.isActiveAndEnabled || acquisition._currnetId != Rules.Owner)
                    { Finish(); return; }
                    if (acquisition._punchline) VoiceCaptions.Write(acquisition._punchline.tmp_punchLine, line.Text);
                    break;
                case Surface.Tier:
                    if (!tier || !tier.isActiveAndEnabled) { Finish(); return; }
                    if (tier._subtitle) VoiceCaptions.Write(tier._subtitle.tmp_punchLine, line.Text);
                    break;
            }
        }

        internal static void Reset()
        {
            Plugin.Safe(VoiceText.RestoreDialog);
            clicking = null;
            Finish();
            acquisition = null;
            tier = null;
            // Session login is deliberately independent of stage transitions and mapping reloads.
        }
    }
}
