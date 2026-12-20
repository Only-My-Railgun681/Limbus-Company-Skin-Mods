using System;
using System.Collections.Generic;

namespace CertainSinclair.Voice221
{
    // GameAssembly.dll: bus:/Master/Voice stays at 1.0 for routing and snapshots.
    // SoundManager.get_Volume_Voice (0x1B42D10) returns voiceSlider * _volume_Voice
    // * Volume_Master, or zero on voice mute, story mute or Mute_Master.
    // VoiceGenerator.StartVoice (0x1B4C1F0) and RefreshVoiceVolume (0x1B4B650)
    // pass Volume_Voice directly to EventInstance.setVolume without a 1.0 cap.
    internal static class VoiceMix
    {
        static float Volume()
        {
            var sm = SoundManager.Instance;
            float value=sm && !sm.Mute_Master ? sm.Volume_Voice : 0f;
#if SIM
            return value;
#else
            return VoiceRouter.LimtoVolume(value);
#endif
        }
        internal static float Studio(Clip clip) => Rules.Gain(clip.GainDb, Volume());
        internal static float Pcm(Clip clip) => Rules.Gain(clip.GainDb, Volume());
    }

    internal sealed class FieldGate {
        double until;
        double? frozen;
        internal void Pause(double now,bool pause){
            if(pause)frozen??=now;
            else if(frozen.HasValue){until+=Math.Max(0,now-frozen.Value);frozen=null;}
        }
        internal bool Busy(double now)=>frozen.HasValue||now<until;
        internal void Played(double now,double seconds)=>until=now+Math.Max(.18,seconds);
        internal void Reset(){until=0;frozen=null;}
    }

    internal static class Rules
    {
        internal const int Owner = 11018;
        internal const string Mother = "9SV-BAT12-BR3-7";
        internal const string Zhen = "9SV-BAT12-04-3", Drunk = "9SV-BAT12-05-3";
        internal const string Shared = "Sinclair_Future_S4_Timeline_1";
        internal const string Dash = "Sinclair_Future_S5_Timeline_1";
        internal const string Special = "Sinclair_NightDrifter_Special_Timeline 1";
        internal const string Story = "ProduceObject_a1c9p3_r1";

        internal static string Leaf(string path)
        {
            if (string.IsNullOrEmpty(path)) return "";
            int slash = path.LastIndexOf('/');
            return slash < 0 ? path : path.Substring(slash + 1);
        }

        internal static bool StereoUnity(string slot) => !string.IsNullOrEmpty(slot);
        internal static bool Result(string slot) => slot is "clear" or "clear_ex" or "defeat";
        internal static bool Choice(string slot) => slot is "choice_success" or "choice_fail";
        internal static bool Bubble(string slot)
        {
            bool blockSpeechBubble = slot is "formation" or "battle_entry";
            return !blockSpeechBubble && !Result(slot) && !Choice(slot) && !slot.StartsWith("cutscene_", StringComparison.Ordinal);
        }
        internal static bool Suppressed(bool story, string slot) =>
            story && slot is "kill" or "enemy_break" or "ally_dead";

        internal static float Trim(float db) => MathF.Pow(10, db / 20);
        internal static float Gain(float db, float voice) =>
            float.IsFinite(voice) && voice > 0f ? Trim(db) * Math.Min(voice, 10f) : 0f;
        internal static bool Paused(bool stage, bool director) => stage || director;
        internal static double LocalFrame(double time, bool star) => time * 60 - (star ? 968 : 0);
        internal static bool Cross(double last, double now, double frame) => last < frame && now >= frame;

        internal const string FieldIntro="Sinclair_Future_S7_943A_Field";
        internal static bool QuietStar(bool field,string motion,string name)=>
            name==FieldIntro||field&&(motion=="S8"||name.StartsWith("Sinclair_Future_Produce_943_Coin_",StringComparison.Ordinal));
        internal static bool StoryAllowed(bool field,bool skin,bool ghost,bool owner)=>
            !field&&!skin&&!ghost&&owner;
        internal static string Motion(string name, string motion, int skill)
        {
            if (name == FieldIntro) return null;
            if (name == Special) return "skill_special";
            if (name == Shared)
            {
                if (skill == 1101805 || motion == "S7") return "skill_s7_zhen";
                return motion == "S6" ? "skill_s6" : null;
            }
            if (name == Dash && (motion == "S7" || skill == 1101805)) return "skill_s7_drunk";
            return motion switch {
                "S1" => "skill_s1", "S2" => "skill_s2", "S3" => "skill_s3",
                "S4" => "skill_s4", "S5" => "skill_s5",
                "Evade" => "skill_evade", "Duel_Win" => "skill_duel_win", _ => null
            };
        }
        internal static bool ReplaceTrack(string slot, string id, string selected) =>
            slot == "skill_s6" && id == Zhen ||
            !string.IsNullOrEmpty(selected) && (slot switch {
                "skill_s3" => (id == Mother || id == Mother + "-01") && selected != Mother,
                "skill_s7_zhen" => id == Zhen && selected != id,
                "skill_s7_drunk" => id == Drunk && selected != id,
                _ => false
            });

        internal static float Fade(double age, double length)
        {
            // Ease.OutQuart (12), Ease.InQuart (11), each 0.5 seconds.
            double x = Math.Clamp(age / .5, 0, 1), y = Math.Clamp((age - length + .5) / .5, 0, 1);
            return (float)Math.Min(1 - Math.Pow(1 - x, 4), 1 - Math.Pow(y, 4));
        }
    }

    // One cursor per produce instance. Never rewind a cue on a coin transition.
    internal sealed class StoryClock
    {
        internal readonly bool Star;
        internal readonly IReadOnlyList<Line> Lines;
        internal double Frame { get; private set; } = -1;
        int next;

        internal StoryClock(bool star, IReadOnlyList<Line> lines) { Star = star; Lines = lines; }

        internal bool Advance(double time, bool paused, out Line cue)
        {
            cue = null;
            double now = Rules.LocalFrame(time, Star);
            if (paused || !double.IsFinite(now) || now < 0 || now <= Frame) return false;
            while (next < Lines.Count)
            {
                var line = Lines[next];
                // startSec has five decimal places. Restore authored centiframes for 943-B.
                double at = Star ? Math.Round(line.Start * 60, 2) : line.Start * 60;
                if (now + 1e-8 < at) break;
                next++;
                // A long jump must not replay expired lines on top of the current one.
                if (Rules.Cross(Frame, now + 1e-8, at) && now - at < line.Audio.Duration * 60) cue = line;
            }
            Frame = now;
            return true;
        }
    }

    internal static class Seals
    {
        internal const int First = 1095, Second = 1133, Third = 1184;
        internal const int Press = 6, Recede = 8, Hold = 18, Fade = 27;
        // The previous seal settles at 45% before the two impressions brighten together.
        internal const int Clear = Third + Recede + 4, FadeAt = Clear + Hold, End = FadeAt + Fade;
        static double Ramp(double span, double frames) => Math.Clamp(span / frames, 0, 1);
        internal static float Opacity(double frame) =>
            frame < First ? 0 : (float)(1 - Ramp(frame - FadeAt, Fade));
        internal static (float scale, float alpha) At(int index, double frame)
        {
            int at = index == 0 ? First : index == 1 ? Second : Third;
            if (frame < at || frame >= End) return (1f, 0f);
            double scale = 1.045 - .045 * Ramp(frame - at, Press);
            double alpha = 1;
            if (index < 2)
            {
                double dim = Ramp(frame - (index == 0 ? Second : Third), Recede);
                alpha -= .55 * dim * (1 - Ramp(frame - (Third + Recede), Clear - Third - Recede));
            }
            return ((float)scale, (float)alpha * Opacity(frame));
        }
    }

    internal sealed class RoundRules
    {
        readonly Random rng = new Random();
        readonly Dictionary<string, double> recent = new();
        int round = -1, lastReroll = -1, lastSwitch = -1;
        double lastAlly = double.NegativeInfinity;
        bool ally, stance, special, dead;
        internal bool RoundViewComplete { get; private set; }
        internal void AfterView() => RoundViewComplete = true;
        internal void Begin(int number)
        {
            if (number == round) return;
            round = number;
            RoundViewComplete = false;
            ally = stance = special = false;
            recent.Clear();
        }
        internal int Pick(string key, int count)
        {
            if (count <= 1) return 0;
            if (key == "s2_reroll")
                return lastReroll = lastReroll < 0 ? rng.Next(2) : (lastReroll + 1) % count;
            if (key == "stance_switch")
                return lastSwitch = lastSwitch < 0 ? rng.Next(count) : (lastSwitch + 1) % count;
            return rng.Next(count);
        }
        internal bool CanAdmit(string slot, double now, bool story, bool realAlly = false)
        {
            if (Rules.Suppressed(story, slot)) return false;
            if (slot != "s2_reroll" && recent.TryGetValue(slot, out double prev) && now - prev < .15) return false;
            return slot switch
            {
                "dead" => !dead,
                "ally_dead" => !dead && realAlly && !ally && now - lastAlly >= 8,
                "stance_switch" => !stance,
                "skill_special" => RoundViewComplete && !stance && !special,
                _ => true
            };
        }

        internal void Commit(string slot, double now)
        {
            switch (slot)
            {
                case "dead": dead = true; break;
                case "ally_dead": ally = true; lastAlly = now; break;
                case "stance_switch": stance = true; break;
                case "skill_special": special = true; break;
            }
            recent[slot] = now;
        }
    }

    // The simulation drives the same admission and playback transaction as Route.
    internal static partial class VoiceRouter
    {
        internal static bool TryRoute(RoundRules state, string slot, double now, bool story,
                                      bool realAlly, bool busy, bool quiet, Func<bool> play)
        {
            if (!state.CanAdmit(slot, now, story, realAlly)) return false;
            if ((busy || quiet) && !Rules.Result(slot) && slot != "dead") return false;
            if (!play()) return false;
            state.Commit(slot, now);
            return true;
        }
    }
}
