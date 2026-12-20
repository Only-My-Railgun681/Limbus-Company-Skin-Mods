// Offline hosts for exercising the production VoiceLobby and VoiceGuard.Create callbacks.
// Never included in the plugin compilation.
using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using CertainSinclair.Voice221;
using MainUI;
using MainUI.Gacha;
using UnityEngine;

namespace UnityEngine
{
    internal class Component
    {
        public static implicit operator bool(Component value) => value != null;
        public bool isActiveAndEnabled = true;
    }
    internal sealed class Node : Component
    {
        public bool activeSelf = true;
        public bool activeInHierarchy => activeSelf;
        public int writes;
        public void SetActive(bool value) { activeSelf = value; writes++; }
        public float alpha = 1;
    }
    internal sealed class Label : Component
    {
        public Node gameObject = new();
        public string text = "";
        public Label tmp_punchLine => this;
    }
    internal static class Time
    {
        public static int frameCount;
        public static double realtimeSinceStartupAsDouble;
        public static void Advance(double dt = .02) { frameCount++; realtimeSinceStartupAsDouble += dt; }
    }
}
internal sealed class PersonalityStaticData { internal int id = 11018; }
internal sealed class TextData_PersonalityVoice
{
    static int serial;
    internal readonly IntPtr Pointer = new(++serial);
    internal string id, dlg;
    internal string GetDialog() => dlg;
}
internal sealed class Root
{
    internal List<TextData_PersonalityVoice> dataList = new();
}
internal sealed class PersonalityVoiceJsonDataList
{
    internal Dictionary<string, Root> _voiceDictionary = new();
    internal Root GetDataList(string key)
    {
        if (key != "11018") throw new Exception("Foreign key");
        return _voiceDictionary.GetValueOrDefault(key);
    }
}
internal sealed class TextDataManager
{
    internal static TextDataManager _instance = new();
    internal PersonalityVoiceJsonDataList _personalityVoiceText = new();
}
namespace MainUI
{
    internal sealed class MainLobbyPersonalityCard : Component
    {
        public sealed class Pair { public int Item1 = 11018; }
        public Pair _currentSelectedPersonality = new();
        public Node _mainCg = new();
        readonly Node _dialogPanel = new() { activeSelf = false };
        readonly Node cg_dialog = new(), cg_dialogStatic = new(), cg_dialogAutoScroll = new();
        public string Shown { get; private set; }
        public bool Visible => _dialogPanel.activeSelf;
        public (int, float, float, float, string) Layout =>
            (_dialogPanel.writes, cg_dialog.alpha, cg_dialogStatic.alpha, cg_dialogAutoScroll.alpha, Shown);

        // Model the synchronous lookup. The host owns all layout decisions. The
        // two sentinel layouts test non-interference, not real TMP measurements.
        public void StartDialog(int owner, string leaf, bool scroll)
        {
            var root = TextDataManager._instance._personalityVoiceText.GetDataList(owner.ToString());
            Shown = root.dataList.Single(e => e.id == leaf).GetDialog();
            _dialogPanel.SetActive(true);
            cg_dialog.alpha = .73f;
            cg_dialogStatic.alpha = scroll ? 0 : 1;
            cg_dialogAutoScroll.alpha = scroll ? 1 : 0;
        }
        public void NativeHide() { _dialogPanel.SetActive(false); cg_dialog.alpha = 0; }
    }
    internal sealed class PersonalityStoryPersonalityUI : Component
    {
        public int _currentPersonalityID = 11018;
        public Node _voiceParentObj = new();
        public Label _voiceText = new();
        public object _voiceTextShowingCoroutine = new();
        public void StopCoroutine(object value) { _voiceTextShowingCoroutine = null; }
    }
    internal sealed class TierUpEffectUIPanel : Component { public Label _subtitle = new(); }
}
namespace MainUI.Gacha
{
    internal sealed class GetNewCardTimelineScriptBase : Component
    {
        public int _currnetId = 11018, exits;
        public bool _isWaitVoice = true;
        public Label _punchline = new();
        public void EndTimelineEvent(bool immediate)
        {
            if (!immediate || !VoiceLobby.Ending(this, true)) throw new Exception("Completion recursion");
            exits++;
        }
    }
}
namespace CertainSinclair.Voice221
{
    internal static class Plugin
    {
        internal static VoiceConfig Mapping;
        internal static void Safe(Action action) => action();
        internal static void Note(string message) { }
        internal static void Warn(Exception e) => throw e;
    }
    internal static class VoiceCaptions
    {
        internal static void Write(Label node, string value) { if (node) node.text = value; }
    }
    internal static class VoicePlayback
    {
        public static int count;
        public static bool missing;
        public static string Slot;
        public static bool PlayOutside(string slot, Clip clip)
        {
            if (clip != Plugin.Mapping.Get(slot)[0].Audio) throw new Exception("Wrong PCM clip");
            if (missing) return false;
            count++;
            Slot = slot;
            return true;
        }
        public static void Stop() => Slot = null;
    }
}
internal static class LobbySim
{
    const int Id = 11018;
    static void Check(bool ok, string message) { if (!ok) throw new Exception(message); }
    static string Text(string slot) => Plugin.Mapping.Get(slot)[0].Dialogue;
    static void Create(string leaf) => Check(!VoiceGuard.Create("event:/Voice/" + leaf), "leak " + leaf);
    static Root FreshTable()
    {
        var root = new Root { dataList = VoiceText.Slots.Keys.Reverse().Select(k =>
            new TextData_PersonalityVoice { id = k, dlg = "original " + k }).ToList() };
        TextDataManager._instance._personalityVoiceText._voiceDictionary["11018"] = root;
        return root;
    }
    static string Row(string leaf) => TextDataManager._instance._personalityVoiceText.GetDataList("11018")
        .dataList.Single(e => e.id == leaf).GetDialog();

    static void Dialog(MainLobbyPersonalityCard host, string leaf, string expected, bool scroll = false)
    {
        int count = VoicePlayback.count;
        VoiceLobby.DialogBefore(Id, leaf);
        host.StartDialog(Id, leaf, scroll);
        var native = host.Layout;
        Check(host.Shown == Text(expected) && host.Visible, "native read " + expected);
        VoiceLobby.DialogReady(host, Id, leaf);
        Check(Row(leaf) == Text(VoiceLobby.Slot(leaf)), "postfix restore " + leaf);
        Check(host.Layout == native && VoicePlayback.count == count, "postfix changed layout or started PCM");
    }
    static void Page(PersonalityStoryPersonalityUI host, string leaf, string slot)
    {
        int start = VoicePlayback.count;
        VoiceLobby.Click(host, leaf);
        Check(VoiceLobby.Basic(VoiceLobby.Slot(leaf)), "missed preview " + leaf);
        Create(leaf); // Re-entrant Create must neither double-play nor consume login.
        VoiceLobby.Clicked(host, leaf);
        Check(VoicePlayback.count == start + 1 && VoicePlayback.Slot == slot &&
              host._voiceText.text == Text(slot) && host._voiceTextShowingCoroutine == null, "preview " + slot);
        Time.Advance(Plugin.Mapping.Get(slot)[0].Audio.Duration - .01);
        host._voiceText.text = "";
        host._voiceText.gameObject.SetActive(false);
        VoiceLobby.Tick();
        Check(host._voiceText.text == Text(slot) && host._voiceText.gameObject.activeSelf &&
            VoicePlayback.Slot == slot, "preview duration " + slot);
        VoiceLobby.PageStop(host);
        Check(VoicePlayback.Slot == null && !host._voiceParentObj.activeSelf, "page stop");
    }
    static void Greet(string time, string target, bool createFirst = false)
    {
        var host = new MainLobbyPersonalityCard();
        var leaf = "lobby_" + time + "_11018_1";
        int count = VoicePlayback.count;
        if (!createFirst)
        {
            VoiceLobby.Greeting(Id);
            Time.Advance(.3);
            Dialog(host, leaf, target ?? "lobby_login");
            Check(VoicePlayback.count == count, "StartDialog started audio");
            Time.Advance(.5);
            VoiceLobby.Tick();
        }
        Create(leaf);
        if (target == null)
        {
            Check(VoicePlayback.count == count && VoicePlayback.Slot == null, "missing login");
            return;
        }
        Check(VoicePlayback.count == count + 1 && VoicePlayback.Slot == target, "redirect " + target);
        if (createFirst || target == "lobby_login")
        {
            Time.Advance(.25);
            VoiceLobby.Tick();
            Check(VoicePlayback.Slot == target, "greeting survived late dialog");
            if (createFirst) Dialog(host, leaf, target);
            Check(host.Shown == Text(target), "greeting after Create");
        }
        Time.Advance(Plugin.Mapping.Get(target)[0].Audio.Duration - (createFirst || target == "lobby_login" ? .26 : .01));
        var layout = host.Layout;
        VoiceLobby.Tick();
        Check(host.Shown == Text(target) && host.Visible && host.Layout == layout, "full greeting");
        host._currentSelectedPersonality.Item1 = 11001;
        VoiceLobby.Tick();
        Check(VoicePlayback.Slot == null && host.Visible && host.Layout == layout, "switch");
        VoiceLobby.Reset();
    }

    static void Language(VoiceConfig cfg, string raw)
    {
        Root Make(string lang) => new Root { dataList = VoiceText.Slots.Keys.Reverse().Select(k =>
            new TextData_PersonalityVoice { id = k, dlg = lang + k }).ToList() };
        var table = TextDataManager._instance._personalityVoiceText;
        var foreign = Make("foreign");
        var original = Make("original");
        table._voiceDictionary["11001"] = foreign;
        table._voiceDictionary["11018"] = original;
        void Poll() { Time.Advance(.6); VoiceText.Tick(); }
        bool Clean(Root list, string prefix) => list.dataList.All(e => e.dlg == prefix + e.id);
        bool Mapped(Root list) => list.dataList.All(e => e.dlg == Text(VoiceText.Slots[e.id]));
        Poll();
        Check(Mapped(original) && Clean(foreign, "foreign"), "initial 24/24");
        var edit = JsonNode.Parse(raw);
        edit["slots"]["formation"]["entries"][0]["text"] = "热更新";
        Plugin.Mapping = VoiceConfig.Parse(edit.ToJsonString());
        VoiceText.Tick();
        Check(Mapped(original) && original.dataList.Single(e => e.id == "formation_11018_1").dlg == "热更新",
            "mapping refresh without enabling combat captions");
        var changed = Make("new");
        table._voiceDictionary["11018"] = changed;
        Poll();
        Check(Clean(original, "original") && Mapped(changed), "root replacement");
        var replaced = changed.dataList[0];
        changed.dataList[0] = new TextData_PersonalityVoice { id = replaced.id, dlg = "new" + replaced.id };
        Poll();
        Check(replaced.dlg == "new" + replaced.id && Mapped(changed), "row replacement");
        foreach (var e in changed.dataList) e.dlg = "rebuilt" + e.id;
        Poll();
        Check(Mapped(changed), "in-place language change");
        Plugin.Mapping = VoiceConfig.Off;
        VoiceText.Tick();
        Check(Clean(changed, "rebuilt"), "restore on disable");
        Plugin.Mapping = cfg;
        changed.dataList[0].id = "get_11001_1";
        Poll();
        Check(changed.dataList.All(e => e.dlg.StartsWith("rebuilt")), "mixed owner refused");
        changed.dataList[0].id = changed.dataList[1].id;
        Poll();
        Check(changed.dataList.All(e => e.dlg.StartsWith("rebuilt")), "duplicate refused");
        changed.dataList[0].id = replaced.id;
        Poll();
        Check(Mapped(changed), "recovered");
        VoiceText.Restore();
        Check(Clean(changed, "rebuilt") && Clean(foreign, "foreign"), "unload restore");
    }

    static void LoginRows(VoiceConfig cfg, string raw)
    {
        const string morning = "lobby_morning_11018_1", noon = "lobby_noon_11018_1";
        var host = new MainLobbyPersonalityCard();
        var table = FreshTable();
        string login = Text("lobby_login");
        Check(cfg.Get("lobby_login")[0].Audio.Id == "S903V-1031" && !string.IsNullOrEmpty(login), "login id");
        void Rows(string active = null) => Check(table.dataList.All(e =>
            e.dlg == (e.id == active ? login : Text(VoiceText.Slots[e.id]))), "unexpected row change " + active);
        int before = VoicePlayback.count;
        foreach (string leaf in new[] { morning, noon, "lobby_night_11018_1" })
        {
            VoiceLobby.DialogBefore(Id, leaf);
            Rows(leaf);
            host.StartDialog(Id, leaf, true);
            Check(host.Shown == login, "StartDialog did not see S903V-1031");
            VoiceLobby.DialogReady(host, Id, leaf);
            Rows();
            Check(host.Shown == login, "postfix rewrote rendered login");
            Dialog(host, leaf, "lobby_login");
        }
        Check(before == VoicePlayback.count, "dialog alone committed playback");
        VoiceLobby.DialogBefore(11001, morning);
        Rows();
        VoiceLobby.DialogReady(host, 11001, morning);
        Dialog(host, "smalltalk_11018_1", "smalltalk_1");

        // Skip the postfix as on an interrupted native call. Exercise both the
        // pre-poll cleanup (inside the throttle window) and the lobby fallback.
        foreach (Action recover in new Action[] { VoiceText.Tick, VoiceLobby.Tick, VoiceLobby.Reset })
        {
            try
            {
                VoiceLobby.DialogBefore(Id, noon);
                Rows(noon);
                throw new OperationCanceledException();
            }
            catch (OperationCanceledException) { recover(); }
            Rows();
        }
        VoiceLobby.DialogBefore(Id, morning);
        VoiceLobby.DialogBefore(Id, morning);
        Rows(morning);
        VoiceLobby.DialogBefore(Id, noon);
        Rows(noon);
        VoiceLobby.DialogReady(host, Id, noon);
        VoiceLobby.DialogReady(host, Id, noon);
        Rows();
        VoiceLobby.DialogBefore(Id, morning);
        var preview = new PersonalityStoryPersonalityUI();
        VoiceLobby.Click(preview, morning);
        Rows(); // before the original preview can read even in the same frame
        Dialog(host, morning, "lobby_morning");
        VoiceLobby.Clicked(preview, morning);
        Check(preview._voiceText.text == Text("lobby_morning") && VoicePlayback.Slot == "lobby_morning", "preview isolation");
        VoiceLobby.PageStop(preview);

        // A language rebuild can replace a single row or the entire list.
        VoiceLobby.DialogBefore(Id, morning);
        var row = table.dataList.Single(e => e.id == morning);
        row.dlg = "external";
        VoiceLobby.DialogReady(host, Id, morning);
        Check(row.dlg == "external", "postfix overwrote a foreign update");
        Dialog(host, noon, "lobby_login");
        VoiceLobby.DialogBefore(Id, morning);
        table = FreshTable();
        Dialog(host, noon, "lobby_login");
        Rows();
        Check(row.dlg == "external", "old localization backup polluted");
        VoiceLobby.DialogBefore(Id, morning);
        VoiceText.Restore();
        Check(table.dataList.All(e => e.dlg == "original " + e.id), "unload during login");

        // A disabled caption still has a non-null Dialogue for the native table.
        var edit = JsonNode.Parse(raw);
        edit["slots"]["lobby_login"]["entries"][0]["captionEnabled"] = false;
        Plugin.Mapping = VoiceConfig.Parse(edit.ToJsonString());
        Dialog(host, morning, "lobby_login");
        Create(morning);
        Check(VoicePlayback.Slot == "lobby_login" && host.Shown == login, "login start");
        Rows();
        VoiceLobby.Reset();
        Plugin.Mapping = cfg;
        Dialog(host, morning, "lobby_morning");
        Rows();
    }

    static void PanelLifetime()
    {
        var host = new MainLobbyPersonalityCard();
        const string morning = "lobby_morning_11018_1";
        Dialog(host, morning, "lobby_login");
        Create(morning);
        VoicePlayback.Stop();
        VoiceLobby.Tick();
        Check(host.Visible && host.Shown == Text("lobby_login"), "login end hid panel");
        int tested = 0;
        foreach (var pair in VoiceText.Slots)
        {
            string leaf = pair.Key, slot = pair.Value;
            bool time = slot.StartsWith("lobby_");
            if (!time && !slot.StartsWith("smalltalk_") && slot != "neglect") continue;
            foreach (bool scroll in new[] { false, true })
            {
                if (!time) Create(leaf);
                Dialog(host, leaf, slot, scroll);
                var layout = host.Layout;
                if (time) Create(leaf);
                VoiceLobby.Tick();
                Check(VoicePlayback.Slot == slot && host.Layout == layout, "during " + slot);
                if (scroll) Time.Advance(Plugin.Mapping.Get(slot)[0].Audio.Duration + .3);
                else VoicePlayback.Stop();
                VoiceLobby.Tick();
                VoiceLobby.Reset();
                Check(VoicePlayback.Slot == null && host.Visible && host.Layout == layout &&
                      host.Shown == Text(slot), "end or reset " + slot);
                tested++;
            }
        }
        Check(tested == 18, "three greetings, five smalltalk and neglect in both layouts");
        foreach (Action stop in new Action[] { VoiceLobby.Reset, () => VoiceLobby.Request(11001),
            () => { host._mainCg.alpha = 0; VoiceLobby.Tick(); } })
        {
            host._mainCg.alpha = 1;
            Create("neglect_11018_1");
            Dialog(host, "neglect_11018_1", "neglect");
            var layout = host.Layout;
            stop();
            Check(VoicePlayback.Slot == null && host.Visible && host.Layout == layout, "stage/switch/inactive");
        }
        host._mainCg.alpha = 1;
        Dialog(host, morning, "lobby_morning");
        Create(morning);
        host.NativeHide();
        var hidden = host.Layout;
        VoiceLobby.Tick();
        VoiceLobby.Reset();
        Check(!host.Visible && host.Layout == hidden, "native hide reversed");
    }

    internal static void Run(string id, VoiceConfig cfg, string raw)
    {
        VoiceLobby.Reset();
        VoiceText.Restore();
        // Each test represents a fresh session. Production Reset never clears this flag.
        typeof(VoiceLobby).GetField("loginPlayed", System.Reflection.BindingFlags.Static |
            System.Reflection.BindingFlags.NonPublic).SetValue(null, false);
        Plugin.Mapping = cfg;
        FreshTable();
        if (id == "T13")
        {
            var slots = new[] { "get", "lobby_morning", "lobby_noon", "lobby_night", "smalltalk_1",
                "smalltalk_2", "smalltalk_3", "smalltalk_4", "smalltalk_5", "neglect", "gacksung" };
            var numbers = new[] { 1033, 1014, 1006, 1070, 1042, 1043, 1053, 1051, 1068, 1064, 1067 };
            for (int i = 0; i < slots.Length; i++)
            {
                var slot = slots[i];
                string leaf = slot.StartsWith("smalltalk_") ? "smalltalk_11018_" + slot[^1] : slot + "_11018_1";
                Check(VoiceLobby.Slot(leaf) == slot && cfg.Get(slot)[0].Audio.Id == "S903V-" + numbers[i], leaf);
                Page(new PersonalityStoryPersonalityUI(), leaf, slot);
                if (slot.StartsWith("lobby_")) continue;
                VoiceLobby.Request(Id);
                int before = VoicePlayback.count;
                Create(leaf);
                Create(leaf);
                Check(VoicePlayback.count == before + 1 && VoicePlayback.Slot == slot, "exactly once " + leaf);
                VoiceLobby.Reset();
            }
            var combat = VoiceText.Slots.Where(kv => !VoiceLobby.Outside(kv.Value)).ToList();
            Check(combat.Count == 13 && VoiceText.Slots.Count == 24, "page slots");
            foreach (var pair in combat)
            {
                Page(new PersonalityStoryPersonalityUI(), pair.Key, pair.Value);
                Check(!VoiceLobby.Basic(pair.Value), "combat route " + pair.Value);
            }
            Check(VoiceGuard.Create("login_11001_1") && VoiceGuard.Create("get_11001_1") &&
                VoiceGuard.Create("smalltalk_11018_6") && VoiceGuard.Create("event:/SFX/Gatcha/GetSound/11018"), "foreign");
            Plugin.Mapping = VoiceConfig.Off;
            Create("neglect_11018_1");
            Check(VoicePlayback.Slot == null, "disabled guard");
        }
        if (id == "T14")
        {
            Check(cfg.Get("lobby_login")[0].Audio.Id == "S903V-1031", "login enabled");
            Page(new PersonalityStoryPersonalityUI(), "lobby_night_11018_1", "lobby_night");
            var pending = new MainLobbyPersonalityCard();
            Dialog(pending, "lobby_morning_11018_1", "lobby_login");
            pending.isActiveAndEnabled = false;
            VoiceLobby.Tick();
            Check(VoicePlayback.Slot == null && pending.Visible, "cancel before Create");
            VoicePlayback.missing = true;
            Greet("night", null);
            VoicePlayback.missing = false;
            var edit = JsonNode.Parse(raw);
            edit["slots"]["lobby_login"]["enabled"] = false;
            Plugin.Mapping = VoiceConfig.Parse(edit.ToJsonString());
            Greet("morning", "lobby_morning");
            Plugin.Mapping = cfg;
            Greet("noon", "lobby_login");
            Greet("night", "lobby_night", true);
            foreach (var time in new[] { "morning", "noon", "night" }) Greet(time, "lobby_" + time);
        }
        if (id == "T15")
        {
            Language(cfg, raw);
            var preview = new PersonalityStoryPersonalityUI();
            VoiceLobby.Click(preview, "battle_dead_11018_1");
            VoiceLobby.Clicked(preview, "battle_dead_11018_1");
            Check(VoicePlayback.Slot == "dead", "page fallback");
            VoiceLobby.Click(preview, "battle_enemy_break_11018_1");
            Check(VoicePlayback.Slot == null, "switch stops old");
            Create("battle_enemy_break_11018_1");
            VoiceLobby.Clicked(preview, "battle_enemy_break_11018_1");
            Check(VoicePlayback.Slot == "enemy_break", "switch creates");
            preview.isActiveAndEnabled = false;
            VoiceLobby.Tick();
            Check(VoicePlayback.Slot == null, "exit stops playback");
            foreach (var leaf in new[] { "smalltalk_11018_5", "neglect_11018_1" })
            {
                var host = new MainLobbyPersonalityCard();
                Create(leaf);
                Dialog(host, leaf, VoiceLobby.Slot(leaf));
                host.isActiveAndEnabled = false;
                VoiceLobby.Tick();
                Check(VoicePlayback.Slot == null && host.Visible, "deactivated");
            }
            var page = new PersonalityStoryPersonalityUI();
            VoiceLobby.Click(page, "get_11018_1");
            VoiceLobby.Clicked(page, "get_11018_1");
            Time.Advance(15.2);
            VoiceLobby.Tick();
            Check(VoicePlayback.Slot == "get" && page._voiceText.text == Text("get"), "long preview");
            page._voiceParentObj.SetActive(false);
            VoiceLobby.Tick();
            Check(VoicePlayback.Slot == null, "tab switch");
            page._currentPersonalityID = 11001;
            VoiceLobby.Click(page, "get_11018_1");
            VoiceLobby.Clicked(page, "get_11018_1");
            Check(VoicePlayback.Slot == null, "other personality");
            Create("neglect_11018_1");
            VoiceLobby.Reset();
            Check(VoicePlayback.Slot == null, "stage");
        }
        if (id == "T16")
        {
            var tier = new TierUpEffectUIPanel();
            VoiceLobby.TierReady(tier, 11001);
            Check(tier._subtitle.text == "", "foreign tier");
            VoiceLobby.TierReady(tier, Id);
            VoiceLobby.TierRequest(tier);
            int before = VoicePlayback.count;
            VoiceLobby.Request(Id);
            Create("gacksung_11018_1");
            Create("gacksung_11018_1");
            tier._subtitle.text = "";
            Time.Advance(6.5);
            VoiceLobby.Tick();
            Check(tier._subtitle.text == Text("gacksung") && VoicePlayback.count == before + 1, "tier");
            VoicePlayback.Stop();
            VoiceLobby.Tick();
            var card = new GetNewCardTimelineScriptBase();
            VoiceLobby.Acquired(card, new PersonalityStaticData());
            VoiceLobby.Request(Id);
            Create("get_11018_1");
            Check(!VoiceLobby.Ending(card, false) && card._punchline.text == Text("get"), "wait for get");
            Time.Advance(15.23);
            VoiceLobby.Tick();
            Check(card.exits == 0, "premature completion");
            VoicePlayback.Stop();
            VoiceLobby.Tick();
            VoiceLobby.Tick();
            Check(card.exits == 1, "single completion");
            Create("get_11018_1");
            Check(!VoiceLobby.Ending(card, false) && VoiceLobby.Ending(card, true), "honor skip");
            VoiceLobby.Tick();
            Check(card.exits == 1 && VoicePlayback.Slot == null, "skip once");
            Create("get_11018_1");
            Check(!VoiceLobby.Ending(card, false), "bound");
            Time.Advance(16);
            VoiceLobby.Tick();
            Check(card.exits == 2 && VoicePlayback.Slot == null, "watchdog");
        }
        if (id == "T17") LoginRows(cfg, raw);
        if (id == "T18") PanelLifetime();
        VoiceLobby.Reset();
        VoiceText.Restore();
    }
}
