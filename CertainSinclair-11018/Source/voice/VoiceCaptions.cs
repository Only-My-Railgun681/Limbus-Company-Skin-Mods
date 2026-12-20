using System;
using System.Collections.Generic;
using BattleUI.BattleUnit;
using BattleUI.Dialog;
using BattleUI.Abnormality;
using ChoiceEvent;
using MainUI;
using TMPro;
using Il2CppInterop.Runtime;
using UnityEngine;
using Obj = UnityEngine.Object;

namespace CertainSinclair.Voice221
{
    internal static class VoiceCaptions
    {
        internal static void Write(TextMeshProUGUI target, string text)
        {
            if (target && target.text != text) target.text = text;
        }

        static GameObject node;
        static readonly TextMeshProUGUI[] labels = new TextMeshProUGUI[3];
        static readonly RectTransform[] positions = new RectTransform[3];
        static bool stamping;
        static readonly Vector2 Center = new Vector2(.5f, .5f);
        static Color Paper(float opacity) => new Color(242 / 255f, 231 / 255f, 201 / 255f, opacity); // #F2E7C9
        static double length, age;
        static BattleUnitUIManager bubble;
        static string shown;
        static bool writing;
        static BattleResultUIPanel panel;
        static string resultText;
        static int resultFrame;
        static AbnormalityChoiceDialogController choice;
        static string decision;
        static Line choiceLine;
        static bool choicePlayed;

        internal static void Caption(string slot, Line line, double duration)
        {
            if (string.IsNullOrWhiteSpace(line.Text)) return;
            if (slot == "cutscene_943b") return; // Seals follow the story frame independently of audio.
            if (slot == "cutscene_943a")
            {
                ShowStory(line.Text, duration);
                return;
            }
            if (!Rules.Bubble(slot) || !VoiceGenerator.CheckSpeechBubbleSystemEnabled()) return;
            var v = VoiceRouter.View();
            if (!v || !v.UIManager || !VoiceRouter.Ours(v.UIManager.Model)) return;
            bubble = v.UIManager;
            shown = line.Text;
            writing = true;
            try { bubble.ShowDialog(new BattleDialogLine(shown, ""), (float)duration, true); }
            finally { writing = false; }
        }

        internal static bool Dialog(BattleUnitUIManager __instance, BattleDialogLine __0)
        {
            if (writing || __0 == null) return true;
            try
            {
                if (!VoiceRouter.Ours(__instance.Model)) return true;
                if (VoiceGuard.Deny(__0.text)) return false;
                if (bubble == __instance)
                {
                    if (shown == __0.text) return false;
                    bubble = null;
                    shown = null;
                }
            }
            catch (Exception e) { Plugin.Warn(e); }
            return true;
        }

        internal static void HideBubble()
        {
            if (bubble && bubble.DialogUI && bubble.DialogUI.tmp_dialog && bubble.DialogUI.tmp_dialog.text == shown)
                bubble.HideDialog();
            bubble = null;
            shown = null;
        }

        static RectTransform Child(string name, float x, float width, float height)
        {
            var child = new GameObject(name, new[] { Il2CppType.Of<RectTransform>() });
            var rect = child.transform.TryCast<RectTransform>();
            rect.SetParent(node.transform, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Center;
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(x, 0);
            return rect;
        }

        static bool Mount()
        {
            var canvas = GameObject.Find("[Canvas]BattleFrontUI");
            if (!canvas) return false;
            if (node && node.transform.parent == canvas.transform && labels[0] && labels[1] && labels[2])
            {
                node.transform.SetAsLastSibling();
                return true;
            }
            ReleaseStory();
            var ui = VoiceRouter.View()?.UIManager;
            var source = ui && ui.DialogUI ? ui.DialogUI.tmp_dialog : null;
            if (!source) source = canvas.GetComponentInChildren(Il2CppType.Of<TextMeshProUGUI>(), true)?.TryCast<TextMeshProUGUI>();
            if (!source || !source.font || !source.fontSharedMaterial) return false;
            try
            {
                node = new GameObject("[Rect]CertainSinclair943", new[] { Il2CppType.Of<RectTransform>() });
                node.SetActive(false);
                var rect = node.transform.TryCast<RectTransform>();
                rect.SetParent(canvas.transform, false);
                rect.SetAsLastSibling();
                rect.anchorMin = new Vector2(.10f, .075f);
                rect.anchorMax = new Vector2(.90f, .21f);
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                for (int i = 0; i < labels.Length; i++)
                {
                    var pos = positions[i] = Child("Seal" + (i + 1), (i - 1) * 132, 128, 80);
                    var label = labels[i] = pos.gameObject.AddComponent(Il2CppType.Of<TextMeshProUGUI>()).TryCast<TextMeshProUGUI>();
                    label.font = source.font;
                    label.fontSharedMaterial = source.fontSharedMaterial;
                    label.raycastTarget = false;
                    label.richText = false;
                    label.alignment = TextAlignmentOptions.Center;
                    label.enableAutoSizing = false;
                    label.fontSize = 46;
                    label.color = Paper(0);
                }
                Plugin.Note("943 caption mounted");
                return true;
            }
            catch { ReleaseStory(); throw; }
        }

        static void ShowStory(string text, double duration)
        {
            HideStory();
            if (!Mount()) return;
            // Reuse the middle label for the longer 943-A line and its original quartic fade.
            var pos = positions[1];
            pos.anchorMin = Vector2.zero;
            pos.anchorMax = Vector2.one;
            pos.offsetMin = pos.offsetMax = Vector2.zero;
            labels[1].fontSize = 39;
            labels[1].text = text;
            age = 0;
            length = duration;
            node.SetActive(true);
        }

        internal static void Stamp(IReadOnlyList<Line> lines, double frame)
        {
            if (frame < Seals.First) return;
            if (frame >= Seals.End)
            {
                if (stamping) HideStory();
                return;
            }
            if (!stamping || !node)
            {
                if (!Mount()) return;
                var mid = positions[1];
                mid.anchorMin = mid.anchorMax = Center;
                mid.sizeDelta = new Vector2(128, 80);
                mid.anchoredPosition = Vector2.zero;
                labels[1].fontSize = 46;
                for (int i = 0; i < labels.Length; i++) labels[i].text = lines[i].Text ?? "";
                stamping = true;
            }
            bool visible = false;
            for (int i = 0; i < labels.Length; i++)
            {
                var (scale, alpha) = Seals.At(i, frame);
                positions[i].localScale = new Vector3(scale, scale, 1);
                labels[i].color = Paper(alpha);
                visible |= alpha > 0 && !string.IsNullOrWhiteSpace(lines[i].Text);
            }
            if (node.activeSelf != visible) node.SetActive(visible);
        }

        internal static void HideStory()
        {
            stamping = false;
            age = length = 0;
            if (!node) return;
            node.SetActive(false);
            for (int i = 0; i < labels.Length; i++)
            {
                if (positions[i]) positions[i].localScale = Vector3.one;
                if (!labels[i]) continue;
                labels[i].color = Paper(0);
                labels[i].text = "";
            }
        }

        static void ReleaseStory()
        {
            stamping = false;
            age = length = 0;
            if (node) { node.SetActive(false); Obj.Destroy(node); }
            node = null;
            Array.Clear(labels, 0, labels.Length);
            Array.Clear(positions, 0, positions.Length);
        }

        internal static void ChoiceBefore(AbnormalityChoiceDialogController __instance, ChoiceEventProgressData __0)
        {
            choice = null;
            choiceLine = null;
            decision = null;
            choicePlayed = false;
            Plugin.Safe(() =>
            {
                if (!Plugin.Mapping.Enabled || !__instance || __0 == null) return;
                var result = __0.ResultData?.TryCast<PersonalityChoiceResultData>();
                var model = result?.SelectedModel;
                if (model != null)
                {
                    if (model.GetUnitOrSkinVoiceID() != Rules.Owner) return;
                }
                else if (__instance._characterID != Rules.Owner && __instance._apperanceID != Rules.Owner)
                {
                    var view = VoiceRouter.View();
                    if (!view || view.unitModel.InstanceID != __instance._uniqueCharID) return;
                }
                if (result != null && result.PersonalityChoiceResultType != CHOICE_EVENT_RESULT.NONE)
                    decision = result.PersonalityChoiceResultType == CHOICE_EVENT_RESULT.SUCCESS ? "choice_success" : "choice_fail";
                else if (__0.PersonalityEventStatusData != null)
                    decision = __0.PersonalityEventStatusData.IsSucceed ? "choice_success" : "choice_fail";
                else return;
                choice = __instance;
                choiceLine = VoiceRouter.Lookup(decision);
            });
        }

        internal static void ChoiceAfter(AbnormalityChoiceDialogController __instance) => Plugin.Safe(() =>
        {
            if (choice && choice == __instance && choiceLine != null)
                choice._dialogAfterJudgementText = choiceLine.Text ?? "";
        });

        internal static void ChoiceShow(AbnormalityChoiceDialogController __instance) => Plugin.Safe(() =>
        {
            if (!choice || choice != __instance || choiceLine == null || !Plugin.Mapping.Enabled) return;
            if (choice.tmp_dialog)
            {
                choice.tmp_dialog.text = choiceLine.Text ?? "";
                choice.UpdateTextBoxSize();
            }
            if (!choicePlayed)
            {
                choicePlayed = true;
                VoiceRouter.Route(decision, selected: choiceLine);
            }
        });

        internal static void ResetResult()
        {
            panel = null;
            resultText = null;
            resultFrame = 0;
        }

        // PlayClearVoice returns a managed string. Leave its return path untouched.
        internal static void Result(BattleResultUIPanel __instance, int __0, bool __1, bool __2)
        {
            ResetResult();
            if (__0 != Rules.Owner || !__instance || !Plugin.Mapping.Enabled) return;
            Plugin.Safe(() =>
            {
                string slot = !__2 ? "defeat" : __1 ? "clear_ex" : "clear";
                var line = VoiceRouter.Lookup(slot);
                if (line == null) return;
                VoiceRouter.Route(slot, selected: line);
                if (!__instance.tmp_dialog) return;
                panel = __instance;
                resultText = line.Text ?? "";
                resultFrame = Time.frameCount + 3;
            });
        }

        internal static void Tick()
        {
            if (panel && panel.tmp_dialog && resultText != null)
            {
                if (Time.frameCount > resultFrame) ResetResult();
                else if (panel.tmp_dialog.text != resultText) panel.tmp_dialog.text = resultText;
            }
            if (stamping || length <= 0 || !labels[1] || VoicePlayback.Paused) return;
            age += Time.unscaledDeltaTime;
            if (age >= length) { HideStory(); return; }
            labels[1].color = Paper(Rules.Fade(age, length));
        }

        internal static void Reset()
        {
            ResetResult();
            choice = null;
            decision = null;
            choiceLine = null;
            Plugin.Safe(HideBubble);
            ReleaseStory();
        }
    }
}
