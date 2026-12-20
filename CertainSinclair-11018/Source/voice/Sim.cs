using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using CertainSinclair;
using CertainSinclair.Voice221;

internal sealed class SoundManager
{
    internal static SoundManager Instance = new();
    public static implicit operator bool(SoundManager value) => value != null;
    internal int Reads;
    internal bool Mute_Master;
    internal float Slider;
    internal float Volume_Voice { get { Reads++; return Slider; } }
}

internal static class Sim
{
    static void Check(bool ok, string label)
    {
        if (!ok) throw new InvalidOperationException(label);
    }
    static void Near(double a, double b) => Check(Math.Abs(a - b) < 1e-5, $"{a} != {b}");

    static void Story(VoiceConfig cfg)
    {
        var a = new StoryClock(false, cfg.Get("cutscene_943a"));
        Check(a.Advance(5.999 / 60, false, out var cue) && cue == null, "A early");
        Check(a.Advance(7d / 60, false, out cue) && cue == a.Lines.Single(), "A cue");
        Check(!a.Advance(7d / 60, false, out cue) && cue == null, "A repeat");
        var s7 = cfg.Get("skill_s7_drunk").Single();
        Check(s7.Audio.Id == Rules.Drunk && !s7.Audio.PcmOnly && s7.Audio.Event.EndsWith(Rules.Drunk), "S7 intact");
        Near(s7.Audio.Duration, 183552d / 28000);
        var lines = cfg.Get("cutscene_943b");
        Check(lines.Select(line => line.Text).SequenceEqual(new[] { "无音", "无形", "无念" }), "943-B seal order");
        var at = new[] { 1092.09, 1129.99, 1180.28 };
        var lengths = new[] { 15248, 16552, 15947 };
        var b = new StoryClock(true, lines);
        Check(lines.Count == 3 && !b.Advance(960d / 60, false, out cue), "B pre-roll");
        for (int i = 0; i < lines.Count; ++i)
        {
            var line = lines[i];
            var clip = line.Audio;
            Check(clip.PcmOnly && clip.Event == "" && clip.Id == Rules.Drunk + "-943B-" + (i + 1), "No Studio");
            Near(clip.Duration, lengths[i] / 28000d);
            Near(Rules.Gain(clip.GainDb, .35f), .35);
            Near(Rules.Gain(clip.GainDb, 0), 0);
            double t = at[i] / 60;
            Check(b.Advance(t - .00001, false, out cue) && cue == null, "Before onset");
            double held = b.Frame;
            Check(!b.Advance(t, true, out cue) && cue == null && held == b.Frame, "Frozen");
            Check(b.Advance(t, false, out cue) && cue == line, "Centiframe onset");
            Check(!b.Advance(t, false, out cue) && cue == null, "No duplicate");
            Check(!b.Advance(t - .01, false, out cue) && cue == null, "No rewind");
            Check(b.Advance(t + .01, false, out cue) && cue == null, "No replay");
        }
        foreach (int fps in new[] { 15, 30, 60, 120 })
        {
            var play = new StoryClock(true, lines);
            int count = 0;
            for (double f = 968; f <= 1300; f += 60d / fps)
            {
                if (!play.Advance(f / 60, false, out cue) || cue == null) continue;
                Check(cue == lines[count] && f >= at[count] && f - at[count] < 60d / fps, "First eligible frame");
                count++;
            }
            Check(count == 3, "Three onsets");
        }
        var jumped = new StoryClock(true, lines);
        Check(jumped.Advance(1186d / 60, false, out cue) && cue == lines[2], "Skip expired");
        Check(jumped.Advance(1300d / 60, false, out cue) && cue == null, "Late");
        var fresh = new StoryClock(true, lines);
        Check(fresh.Advance(1095d / 60, false, out cue) && cue == lines[0], "Fresh cast after cancellation");
    }

    static void TimingEdits(string raw)
    {
        void Reject(Action<JsonNode> mutate)
        {
            var edit = JsonNode.Parse(raw);
            mutate(edit["cutscenes"]["cutscene_943b"]);
            try { VoiceConfig.Parse(edit.ToJsonString()); }
            catch (InvalidDataException) { return; }
            throw new InvalidOperationException("Bad cue accepted");
        }
        Reject(b => b["cues"][0]["startSec"] = -.01);
        Reject(b => b["cues"][1]["startSec"] = 2.6127); // Less than a millisecond of overlap.
        Reject(b => b["cues"][2]["startSec"] = 16.5);
        Reject(b => b["budgetSec"] = 3.8);
        Reject(b => b["budgetSec"] = 16.834);
        Reject(b => b["cues"][2]["durationSec"] = .3);
        Reject(b => b["cues"][1]["id"] = Rules.Drunk);
        Reject(b => b["cues"].AsArray().RemoveAt(1));
    }

    static void Stamps()
    {
        int[] frame = { 1095, 1133, 1184 };
        for (int i = 0; i < frame.Length; ++i)
        {
            Near(Seals.At(i, frame[i] - .01).alpha, 0);
            Near(Seals.At(i, frame[i]).alpha, 1);
            Near(Seals.At(i, frame[i]).scale, 1.045);
            Near(Seals.At(i, frame[i] + 3).scale, 1.0225);
            Near(Seals.At(i, frame[i] + 6).scale, 1);
            if (i > 0)
            {
                Near(Seals.At(i - 1, frame[i]).alpha, 1);
                Near(Seals.At(i - 1, frame[i] + 4).alpha, .725);
                Near(Seals.At(i - 1, frame[i] + 8).alpha, .45);
            }
            for (int f = 0; f <= 4; ++f)
                Near(Seals.At(i, 1192 + f).alpha, i < 2 ? .45 + .55 * f / 4 : 1);
            for (int f = 1196; f < 1196 + 18; ++f) Near(Seals.At(i, f).alpha, 1);
            for (int f = 0; f <= 27; ++f) Near(Seals.At(i, 1214 + f).alpha, 1 - f / 27d);
            Near(Seals.At(i, 1214 + 13.5).alpha, .5);
            Near(Seals.At(i, 1241).alpha, 0);
            Near(Seals.At(i, 1241).scale, 1);
            Near(Seals.At(i, 1094).alpha, 0);
        }
        // Arriving directly inside the third press must reconstruct both earlier stamps.
        Near(Seals.At(0, 1187).alpha, .45);
        Near(Seals.At(1, 1187).alpha, 1 - .55 * 3 / 8);
        Near(Seals.At(2, 1187).scale, 1.0225);
    }

    static void Run(string test, string raw, VoiceConfig cfg, JsonElement events)
    {
        switch (test)
        {
            case "T01":
                Check(VoiceConfig.Clips.Count == 40 && cfg.Enabled, "catalog");
                using (var data = JsonDocument.Parse(Catalog.Files))
                {
                    foreach (var clip in VoiceConfig.Clips.Values)
                    {
                        var peak = data.RootElement.GetProperty(clip.Id).GetProperty("peakDbFS").GetDouble();
                        Check(peak + clip.GainDb <= -1 && clip.GainDb <= 0, clip.Id + " effective peak");
                    }
                }
                foreach (string k in new[] { "endcommand", "break", "enemy_break", "battle_entry" })
                    Check(cfg.Get(k).Count == 1, k);
                foreach (string k in new[] { "skill_s1", "skill_s2", "skill_evade", "skill_duel_win", "skill_s4", "skill_s5" })
                    Check(cfg.Get(k).Count == 0, k);
                Check(ReferenceEquals(cfg.Get("skill_s6"), cfg.Get("skill_s3")), "inherit");
                break;
            case "T02":
                int denied = 0;
                foreach (var e in events.EnumerateObject())
                {
                    if (e.Value.GetProperty("bank").GetString() != "Voice_Default_S8_4") continue;
                    Check(VoiceGuard.Deny(e.Name) && VoiceGuard.Deny(e.Value.GetProperty("path").GetString()), e.Name);
                    denied++;
                }
                Check(denied == 67 && !VoiceGuard.Deny("battle_kill_11018_1_extra"), "exact");
                break;
            case "T03":
                int future = 0;
                foreach (var e in events.EnumerateObject())
                {
                    if (!e.Name.StartsWith("9SV-BAT12-", StringComparison.Ordinal)) continue;
                    Check(!VoiceGuard.Deny(e.Value.GetProperty("path").GetString()), e.Name);
                    future++;
                }
                Check(future == 59 && !VoiceGuard.Deny("event:/SFX/Gatcha/GetSound/11018"), "pass");
                break;
            case "T04":
            case "T05":
                // Python and Mono.Cecil inspect the actual hook registry and game modules.
                break;
            case "T06":
                using (var mapping = JsonDocument.Parse(raw))
                    foreach (var s in mapping.RootElement.GetProperty("slots").EnumerateObject())
                        Check(Rules.StereoUnity(s.Name), s.Name);
                foreach (var s in new[] { "lobby_login", "lobby_noon", "select", "skill_s3", "skill_s6", "skill_s7_drunk", "cutscene_943a", "cutscene_943b", "cutscene_other" })
                    Check(Rules.StereoUnity(s), s);
                foreach (var s in new[] { null, "" })
                    Check(!Rules.StereoUnity(s), "no matrix for " + s);
                var sm = SoundManager.Instance;
                foreach (var clip in VoiceConfig.Clips.Values)
                foreach (var slider in new[] { 0f, .25f, .5f, 1f, 1.5f, 2f })
                foreach (var mute in new[] { false, true })
                {
                    sm.Mute_Master = mute;
                    sm.Slider = slider;
                    sm.Reads = 0;
                    double expected = mute ? 0 : slider * Math.Pow(10, clip.GainDb / 20.0);
                    Near(VoiceMix.Studio(clip), expected);
                    Check(sm.Reads == (mute ? 0 : 1), "Studio volume reads");
                    Near(VoiceMix.Pcm(clip), expected);
                    Check(sm.Reads == (mute ? 0 : 2), "Studio and PCM volume reads");
                }
                Near(Rules.Gain(0, .25f), .25);
                Near(Rules.Gain(0, 0), 0);
                Near(Rules.Gain(0, 1.5f), 1.5);
                Near(Rules.Gain(0, float.NaN), 0);
                Near(Rules.Gain(0, float.PositiveInfinity), 0);
                Near(Rules.Gain(0, 99f), 10);
                Near(Rules.Gain(0, -1f), 0);
                Near(Rules.Gain(-1.5f, .5f), .5 * Math.Pow(10, -1.5 / 20));
                Near(Rules.Trim(-.6f), Math.Pow(10, -.6 / 20));
                Check(Rules.Paused(true, false) && Rules.Paused(false, true) && !Rules.Paused(false, false), "pause");
                break;
            case "T07":{
                string id = cfg.Get("skill_s6").Single().Audio.Id;
                Check(id == Rules.Mother && !Rules.ReplaceTrack("skill_s3", id, id) &&
                    !Rules.ReplaceTrack("skill_s3", id + "-01", id), "S3 native");
                Check(Rules.Motion(Rules.Shared, "S6", 1101803) == "skill_s6" &&
                      Rules.ReplaceTrack("skill_s6", Rules.Zhen, id) && Rules.Cross(39, 41, 40), "S6");
                Check(Rules.Motion(Rules.Shared, "S7", 1101805) == "skill_s7_zhen" &&
                      !Rules.ReplaceTrack("skill_s7_zhen", Rules.Zhen, Rules.Zhen) &&
                      !Rules.ReplaceTrack("skill_s7_drunk", Rules.Drunk, Rules.Drunk), "S7");
                Check(Rules.Motion("Sinclair_NightDrifter_Special_Timeline 1", "", 0) == "skill_special", "space");
                break;
            }
            case "T08":
                Story(cfg);
                TimingEdits(raw);
                Stamps();
                foreach (var slot in new[] { "kill", "enemy_break", "ally_dead" })
                    Check(Rules.Suppressed(true, slot) && !Rules.Suppressed(false, slot), slot);
                Near(Rules.Fade(.25, 3), .9375);
                Near(Rules.Fade(2.75, 3), .9375);
                Near(Rules.Fade(3, 3), 0);
                break;
            case "T09":
                var r = new RoundRules();
                var reroll = cfg.Get("s2_reroll");
                Check(reroll.Count == 2 && reroll[0].Audio.Id.EndsWith("07-2") && reroll[1].Audio.Id.EndsWith("07-3"), "pair");
                int last = -1;
                for (int i = 0; i < 100; i++)
                {
                    int pick = r.Pick("s2_reroll", 2);
                    Check(pick != last && pick is 0 or 1, "alternate");
                    last = pick;
                }
                var sw = cfg.Get("stance_switch");
                Check(sw.Count == 2 && sw[0].Audio.Id == "9SV-BAT12-05-2" && sw[1].Audio.Id == "9SV-BAT12-05-2-01", "switch pair");
                int lastSw = -1;
                for (int i = 0; i < 20; i++)
                {
                    int pick = r.Pick("stance_switch", 2);
                    Check(pick != lastSw && pick is 0 or 1, "switch alternate");
                    lastSw = pick;
                }
                bool TryPlay(string slot, double now, bool story, bool realAlly=false) =>
                    VoiceRouter.TryRoute(r,slot,now,story,realAlly,false,false,()=>true);
                r.Begin(1);
                Check(!TryPlay("skill_special", 0, false) && TryPlay("stance_switch", 0, false), "defer to switch");
                r.AfterView();
                Check(!TryPlay("skill_special", 1, false), "priority");
                Check(!TryPlay("ally_dead", 0, false) && TryPlay("ally_dead", 1, false, true) &&
                    !TryPlay("ally_dead", 10, false, true), "victim/round");
                r.Begin(2);
                r.AfterView();
                Check(TryPlay("skill_special", 3, false) && !TryPlay("skill_special", 4, false), "special once");
                Check(!TryPlay("ally_dead", 8.99, false, true) && TryPlay("ally_dead", 9, false, true), "cooldown");
                Check(TryPlay("dead", 10, false), "death");
                r.Begin(3);
                Check(!TryPlay("ally_dead", 20, false, true), "self");
                break;
            case "T10":
                foreach (var k in new[] { "choice_success", "choice_fail", "clear", "clear_ex", "defeat", "formation", "battle_entry" })
                    Check(!Rules.Bubble(k), k);
                Check(Rules.Bubble("select") && cfg.Get("formation").Single().Text == null, "caption preference");
                break;
            case "T11":
                var edit = JsonNode.Parse(raw);
                edit["slots"]["skill_s1"]["mode"] = "custom";
                edit["slots"]["skill_s1"]["entries"] = JsonNode.Parse(edit["slots"]["kill"]["entries"].ToJsonString());
                var update = VoiceConfig.Parse(edit.ToJsonString());
                Check(cfg.Get("skill_s4").Count == 0 && update.Get("skill_s4").Count == 1, "immutable");
                edit["enabled"] = false;
                Check(!VoiceConfig.Parse(edit.ToJsonString()).Enabled && VoiceGuard.Deny("get_11018_1"), "off");
                try { VoiceConfig.Parse("{"); throw new InvalidOperationException("bad mapping accepted"); }
                catch (JsonException) { Check(update.Enabled, "last good"); }
                break;
            case "T12":
                Check(Catalog.Events.Count == events.EnumerateObject().Count(), "compiled GUID table");
                break;
            case "T13": case "T14": case "T15": case "T16": case "T17": case "T18":
                LobbySim.Run(test, cfg, raw);
                break;
            case "T19":
                using (var data = JsonDocument.Parse(Catalog.Files))
                {
                    var masters = data.RootElement.EnumerateObject()
                        .Where(p => p.Value.TryGetProperty("mastering", out _)).ToArray();
                    Check(masters.Length == 21, "master count");
                    foreach (var row in masters)
                    {
                        var clip = VoiceConfig.Clips[row.Name];
                        Check(clip.PcmOnly && clip.Event == "" && clip.GainDb == 0f, row.Name);
                    }
                }
                foreach (var (slot, number) in new[] { ("break", 1002), ("ally_dead", 1013),
                                                        ("clear", 1058), ("skill_special", 1028),
                                                        ("clear_ex", 1015), ("defeat", 1074), ("formation", 1048),
                                                        ("dead", 1072), ("choice_success", 1069) })
                {
                    var clip = cfg.Get(slot).Single().Audio;
                    Check(clip.Id == "S903V-" + number && clip.PcmOnly && clip.Event == "" &&
                          clip.GainDb == 0f && Rules.StereoUnity(slot), slot);
                }
                break;
            case "T20":
                // Python renders through FMOD. Check the routing decisions on the same mapping here.
                foreach (var scene in new[] { "cutscene_943a", "cutscene_943b" })
                    Check(Rules.StereoUnity(scene) && cfg.Get(scene).Count > 0, scene);
                Check(Rules.StereoUnity("skill_s7_drunk") && cfg.Get("skill_s7_drunk").Single().Audio.Id == Rules.Drunk,
                      "shared source is not a cutscene slot");
                break;
            case "T21":{
                foreach(bool skin in new[]{false,true})
                foreach(int id in new[]{11018,11001,11005})
                foreach(int target in new[]{11018,11001}){
                    Check(Battle225.VoiceId(id,id,target,skin)==(skin&&(id==11018||target==11018)?target:id),"voice ownership");
                    Check(Battle225.VoiceId(id,11009,target,skin)==id,"other actor");
                }
                Check(Rules.Motion("Sinclair_Future_S3_Timeline_3","S3",1100103)=="skill_s3","projected battle cry");
                Check(!Battle225.Speak(11018,true,true)&&!Battle225.Speak(11001,true,false),"ghost and projection out");
                break;
            }
            case "T22":{
                foreach(bool skin in new[]{false,true})
                foreach(bool field in new[]{false,true})
                foreach(bool ghost in new[]{false,true}){
                    Check(Rules.StoryAllowed(field,skin,ghost,true)==(!field&&!skin&&!ghost),"943 isolation");
                    for(int i=1;i<=3;i++){
                        var asset="Sinclair_Future_Produce_943_Coin_"+i;
                        Check(Rules.QuietStar(field,"S8",asset)==field&&Rules.Motion(asset,"S8",1101806)==null,"legacy S8 silent");
                    }
                }
                Check(VoiceGuard.Deny("battle_special_11018_4")&&!VoiceGuard.Deny("event:/SFX/Gatcha/GetSound/11018"),"voice wall and SFX");
                Story(cfg);
                break;
            }
            case "T23":{
                var gate=new FieldGate();
                for(int retry=0;retry<4;retry++){
                    Check(!gate.Busy(0),"fresh battle");
                    gate.Played(0,1.25);
                    for(int speed=1;speed<=8;speed*=2)Check(gate.Busy(1d/speed),"accelerated");
                    gate.Pause(.5,true);gate.Pause(1,true);Check(gate.Busy(9),"pause");
                    gate.Pause(10,false);Check(gate.Busy(10.74)&&!gate.Busy(10.76),"resume");
                    gate.Played(11,5);gate.Reset();
                }
                break;
            }
            case "T24":{
                foreach(string slot in new[]{"stance_switch","ally_dead","skill_special"}){
                    var state=new RoundRules();
                    state.Begin(1);state.AfterView();
                    var gate=new FieldGate();gate.Played(0,1);
                    int attempts=0, starts=0;
                    bool Attempt(double now,bool quiet=false,bool success=true)=>
                        VoiceRouter.TryRoute(state,slot,now,false,true,gate.Busy(now),quiet,()=>{
                            attempts++; if(success)starts++; return success;
                        });
                    Check(!Attempt(.25)&&!Attempt(1,true)&&attempts==0,"busy/quiet");
                    Check(!Attempt(1.01,false,false)&&starts==0,"playback failed");
                    Check(Attempt(1.02)&&starts==1&&attempts==2,"retry starts");
                    Check(!Attempt(11)&&attempts==2,"once after success");
                    state.Begin(2);state.AfterView();
                    Check(Attempt(12)&&starts==2,"next round");
                }
                break;
            }
            case "T25":{
                const string field="Sinclair_Future_S7_943A_Field";
                Check(Rules.QuietStar(true,"S7",field)&&Rules.Motion(field,"S7",1101805)==null,"no S7 voice");
                Check(!Rules.StoryAllowed(true,false,false,true)&&!Rules.QuietStar(true,"S7",Rules.Shared)
                    &&!Rules.QuietStar(true,"S7",Rules.Dash),"field captions and later S7");
                break;
            }
            default: throw new ArgumentException(test);
        }
    }

    static int Main(string[] args)
    {
        if (Environment.GetEnvironmentVariable("FS_V228_TEST_GATE") != "approved") return 2;
        string raw = File.ReadAllText(args[0]);
        var cfg = VoiceConfig.Parse(raw);
        using var doc = JsonDocument.Parse(File.ReadAllText("manifest.json"));
        foreach (var id in args.Skip(1))
        {
            Run(id, raw, cfg, doc.RootElement.GetProperty("events"));
            Console.WriteLine("PASS " + id);
        }
        return 0;
    }
}
