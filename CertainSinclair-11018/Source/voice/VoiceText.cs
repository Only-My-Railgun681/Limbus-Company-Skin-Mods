using System;
using System.Collections.Generic;
using UnityEngine;

namespace CertainSinclair.Voice221
{
    internal static class VoiceText
    {
        // SetData splits the file stem at '_' and indexes its last component.
        const string Key = "11018";
        internal static readonly Dictionary<string, string> Slots = new(StringComparer.Ordinal)
        {
            ["get_11018_1"] = "get",
            ["lobby_morning_11018_1"] = "lobby_morning",
            ["lobby_noon_11018_1"] = "lobby_noon",
            ["lobby_night_11018_1"] = "lobby_night",
            ["smalltalk_11018_1"] = "smalltalk_1",
            ["smalltalk_11018_2"] = "smalltalk_2",
            ["smalltalk_11018_3"] = "smalltalk_3",
            ["smalltalk_11018_4"] = "smalltalk_4",
            ["smalltalk_11018_5"] = "smalltalk_5",
            ["neglect_11018_1"] = "neglect",
            ["gacksung_11018_1"] = "gacksung",
            ["formation_11018_1"] = "formation",
            ["battleentry_11018_1"] = "battle_entry",
            ["battle_select_11018_1"] = "select",
            ["battle_endcommand_11018_1"] = "endcommand",
            ["battle_enemy_break_11018_1"] = "enemy_break",
            ["battle_break_11018_1"] = "break",
            ["battle_kill_11018_1"] = "kill",
            ["battle_dead_11018_1"] = "dead",
            ["choice_success_p_11018_2"] = "choice_success",
            ["choice_fail_n_11018_1"] = "choice_fail",
            ["battle_clear_11018_1"] = "clear",
            ["battle_clear_ex_11018_1"] = "clear_ex",
            ["battle_defeat_11018_1"] = "defeat"
        };

        sealed class Saved
        {
            internal TextData_PersonalityVoice Entry;
            internal string Id, Original, Applied;
            internal void Undo()
            {
                if (Entry.id == Id && Entry.dlg == Applied) Entry.dlg = Original;
            }
        }
        static readonly Dictionary<string, Saved> saved = new(StringComparer.Ordinal);
        static readonly Dictionary<string, TextData_PersonalityVoice> rows = new(StringComparer.Ordinal);
        // Independent of the permanent language backup. Never save a login line as
        // the original during a poll, or overwrite a row rebuilt by the game.
        static Saved dialog;
        static VoiceConfig previous;
        static double next;

        internal static void RestoreDialog()
        {
            if (dialog == null) return;
            dialog.Undo();
            dialog = null; // retain the backup for retry if the native setter threw
        }

        internal static void Restore()
        {
            RestoreDialog();
            foreach (var row in saved.Values) Plugin.Safe(row.Undo);
            saved.Clear();
            rows.Clear();
            previous = null;
            next = 0;
        }

        internal static void Tick()
        {
            RestoreDialog(); // before the poll throttle and before any language updates
            SyncDialog(null, null);
        }

        // A native dialog can arrive between table creation and the next 500 ms poll.
        internal static void SyncDialog(string leaf, string login)
        {
            var cfg = Plugin.Mapping;
            double now = Time.realtimeSinceStartupAsDouble;
            if (leaf == null && ReferenceEquals(cfg, previous) && now < next) return;
            previous = cfg;
            next = now + .5;
            if (!cfg.Enabled)
            {
                if (saved.Count != 0) Restore();
                return;
            }
            // Never create a singleton or access the localization tables from Load.
            var table = TextDataManager._instance?._personalityVoiceText;
            var list = table?._voiceDictionary == null ? null : table.GetDataList(Key)?.dataList;
            rows.Clear();
            if (list != null && list.Count == Slots.Count)
            {
                for (int i = 0; i < Slots.Count; i++)
                {
                    var row = list[i];
                    var id = row?.id;
                    if (id == null || !Slots.ContainsKey(id) || !rows.TryAdd(id, row)) break;
                }
            }
            // Never partially update a missing, duplicate, foreign or rebuilding list.
            if (rows.Count != Slots.Count)
            {
                if (saved.Count != 0) Restore();
                rows.Clear();
                return;
            }
            foreach (var pair in rows)
            {
                string id = pair.Key;
                var row = pair.Value;
                var lines = cfg.Get(Slots[id]);
                var text = lines.Count > 0 ? lines[0].Dialogue : null;
                if (saved.TryGetValue(id, out var old) && (old.Entry.Pointer != row.Pointer || text == null))
                {
                    old.Undo();
                    saved.Remove(id);
                    old = null;
                }
                if (text == null) continue;
                var current = row.dlg;
                if (old == null)
                    saved[id] = old = new Saved { Entry = row, Id = id, Original = current };
                else if (current != old.Applied)
                    old.Original = current; // language rebuilt in place
                old.Applied = text;
                if (current != text) row.dlg = text;
            }
            if (saved.Count == 24) Plugin.Note("Voice dialogue 11018 24/24");
            if (login != null && rows.TryGetValue(leaf, out var greeting))
            {
                dialog = new Saved { Entry = greeting, Id = leaf, Original = greeting.dlg, Applied = login };
                try { greeting.dlg = login; }
                catch { RestoreDialog(); throw; }
            }
            rows.Clear();
        }
    }
}
