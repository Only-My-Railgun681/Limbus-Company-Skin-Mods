using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using FMODUnity;
using FMOD.Studio;
using UnityEngine;
using static FMOD.RESULT;

namespace CertainSinclair.Voice221
{
    // All calls, including teardown, run on the game thread. No bank ownership.
    internal static class VoicePlayback
    {
        static readonly Dictionary<string, FMOD.Sound> samples = new();
        static FMOD.ChannelGroup group;
        static Bus bus;
        static bool locked, mounted, ready;
        static bool stereo;
        static double retry;
        static FMOD.Channel channel;
        static EventInstance studio;
        static PlayableDirectorRef clock;
        static Clip active;
        internal static string Slot { get; private set; }

        // A detached director may stop at EndCheaker while its last voice continues.
        sealed class PlayableDirectorRef
        {
            readonly UnityEngine.Playables.PlayableDirector director;
            readonly IntPtr asset;
            internal PlayableDirectorRef(UnityEngine.Playables.PlayableDirector value)
            {
                director = value;
                asset = value && value.playableAsset ? value.playableAsset.Pointer : IntPtr.Zero;
            }
            internal bool Paused => director && director.playableAsset && director.playableAsset.Pointer == asset &&
                director.state == UnityEngine.Playables.PlayState.Paused && director.time > 0 &&
                director.time < director.duration - .015;
        }

        internal static bool Paused => Rules.Paused(VoiceRouter.StagePaused, clock?.Paused == true);
        internal static void Detach() => clock = null;

        internal static void Prepare(string root)
        {
            if (ready || Time.realtimeSinceStartupAsDouble < retry) return;
            retry = Time.realtimeSinceStartupAsDouble + 1;
            var sm = SoundManager.Instance;
            if (!sm || !sm._haveMasterBanksLoaded) return;
            var core = RuntimeManager.CoreSystem;
            if (core.createChannelGroup("CertainSinclairVoice", out group) != OK) return;
            try
            {
                var mode = FMOD.SPEAKERMODE.DEFAULT;
                stereo = core.getSoftwareFormat(out _, out mode, out _) == OK && mode == FMOD.SPEAKERMODE.STEREO;
                var sys = RuntimeManager.StudioSystem;
                if (sys.getBus("bus:/Master/Voice", out bus) == OK && bus.lockChannelGroup() == OK)
                {
                    locked = true;
                    sys.flushCommands();
                    mounted = bus.getChannelGroup(out var parent) == OK && parent.addGroup(group, true) == OK;
                }
                if (!mounted)
                {
                    Unlock();
                    if (core.getMasterChannelGroup(out var master) != OK || master.addGroup(group, true) != OK)
                        throw new InvalidOperationException("FMOD voice group unavailable");
                }
                foreach (var clip in VoiceConfig.Clips.Values)
                {
                    Plugin.Safe(() =>
                    {
                        string file = Path.Combine(root, "wav", clip.Id + ".wav");
                        using (var hash = SHA256.Create())
                        using (var stream = File.OpenRead(file))
                            if (Convert.ToHexString(hash.ComputeHash(stream)) != clip.Sha)
                                throw new InvalidDataException(clip.Id);
                        if (core.createSound(file, FMOD.MODE._2D | FMOD.MODE.LOOP_OFF | FMOD.MODE.CREATESAMPLE, out var sound) != OK)
                            throw new IOException("FMOD preload " + clip.Id);
                        samples.Add(clip.Id, sound);
                    });
                }
                ready = true;
                Plugin.Note($"Voice PCM {samples.Count}/{VoiceConfig.Clips.Count}, Voice bus={mounted}, base={sm._volume_Voice:0.###}, speaker={mode}");
            }
            finally { if (!ready) Release(); }
        }

        // Borrow game-owned instances without releasing, seeking or restarting them.
        internal static bool Native(EventInstance ev, Clip clip)
        {
            if (!ev.isValid() || ev.getPlaybackState(out var state) != OK || state == PLAYBACK_STATE.STOPPED)
                return false;
            if (ev.getVolume(out float volume) == OK)
                ev.setVolume(volume * Rules.Trim(clip.GainDb));
            return true;
        }

        static bool TryStudio(Clip clip)
        {
            if (clip.PcmOnly || string.IsNullOrEmpty(clip.Event)) return false;
            var sys = RuntimeManager.StudioSystem;
            if (sys.getEvent(clip.Event, out var desc) != OK || !desc.isValid() ||
                desc.getSampleLoadingState(out var state) != OK || state != LOADING_STATE.LOADED ||
                desc.createInstance(out var ev) != OK) return false;
            bool started = false;
            try
            {
                if (ev.setVolume(VoiceMix.Studio(clip)) != OK ||
                    ev.setPaused(Paused) != OK || ev.start() != OK) return false;
                studio = ev;
                return started = true;
            }
            finally { if (!started) ev.release(); }
        }

        static bool TryPcm(Clip clip, bool stereoUnity)
        {
            if (!ready || !samples.TryGetValue(clip.Id, out var sound)) return false;
            var core = RuntimeManager.CoreSystem;
            if (group.setVolume(VoiceMix.Pcm(clip)) != OK ||
                core.playSound(sound, group, true, out var ch) != OK) return false;
            if (stereo && stereoUnity)
            {
                if (ch.setMixLevelsOutput(1f, 1f, 0f, 0f, 0f, 0f, 0f, 0f) != OK) Plugin.Note("Voice stereo mix fallback");
            }
            if (ch.setPaused(Paused) != OK) { ch.stop(); return false; }
            channel = ch;
            return true;
        }

        internal static bool Play(string slot, Clip clip, UnityEngine.Playables.PlayableDirector director = null)
        {
            if (!Plugin.Mapping.Enabled) return false;
            Stop();
            clock = director ? new PlayableDirectorRef(director) : null;
            bool ok = false;
            if (!clip.PcmOnly) Plugin.Safe(() => ok = TryStudio(clip));
            if (!ok) Plugin.Safe(() => ok = TryPcm(clip, Rules.StereoUnity(slot)));
            if (!ok)
            {
                clock = null;
                Plugin.Note("Voice silent " + clip.Id);
                return false;
            }
            active = clip;
            Slot = slot;
            Plugin.Note("Voice " + slot + " " + clip.Id + (studio.handle != IntPtr.Zero ? " Studio" : " PCM"));
            return true;
        }

        internal static bool PlayOutside(string slot, Clip clip)
        {
            // Never use the Studio path for lobby playback, even after a mapping edit.
            if (!Plugin.Mapping.Enabled) return false;
            Stop();
            if (!TryPcm(clip, Rules.StereoUnity(slot))) { Plugin.Note("Voice silent " + clip.Id); return false; }
            active = clip;
            Slot = slot;
            Plugin.Note("Voice " + slot + " " + clip.Id + " PCM");
            return true;
        }

        internal static void Tick()
        {
            if (active == null) return;
            bool pause = Paused;
            if (studio.handle != IntPtr.Zero)
            {
                if (!studio.isValid() || studio.getPlaybackState(out var state) != OK || state == PLAYBACK_STATE.STOPPED ||
                    studio.setPaused(pause) != OK || studio.setVolume(VoiceMix.Studio(active)) != OK)
                    Stop();
            }
            else if (channel.isPlaying(out bool playing) != OK || !playing || channel.setPaused(pause) != OK ||
                     group.setVolume(VoiceMix.Pcm(active)) != OK) Stop();
        }

        internal static void Stop()
        {
            if (studio.handle != IntPtr.Zero)
            {
                Plugin.Safe(() => studio.stop(FMOD.Studio.STOP_MODE.IMMEDIATE));
                Plugin.Safe(() => studio.release());
                studio = default;
            }
            if (channel.handle != IntPtr.Zero) Plugin.Safe(() => channel.stop());
            channel = default;
            active = null;
            Slot = null;
            clock = null;
        }
        static void Unlock()
        {
            if (locked) Plugin.Safe(() => bus.unlockChannelGroup());
            locked = false;
            bus = default;
        }
        internal static void Release()
        {
            Stop();
            foreach (var sound in samples.Values) Plugin.Safe(() => sound.release());
            samples.Clear();
            if (group.handle != IntPtr.Zero) Plugin.Safe(() => group.release());
            group = default;
            Unlock();
            mounted = ready = false;
            stereo = false;
            retry = 0;
        }
    }
}
