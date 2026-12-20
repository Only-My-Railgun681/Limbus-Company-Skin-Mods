using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using BattleUI.Abnormality;
using BattleUI.BattleUnit;
using FMODUnity;
using MainUI;
using MainUI.Gacha;
using SD;
using UnityEngine;

[assembly: System.Reflection.AssemblyVersion("2.28.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("2.28.0.0")]

namespace CertainSinclair.Voice221
{
    public sealed class VoicePulse : MonoBehaviour
    {
        public VoicePulse(IntPtr p) : base(p) { }
        public void LateUpdate() => Plugin.Tick();
    }

    [BepInPlugin(Id, "Certain Sinclair Voice", "2.28")]
    public sealed class Plugin : BasePlugin
    {
        internal const string Id = "local.certainsinclair.voice.11018";
        const string Showcase = "local.certainsinclair.showcase.11018";
        static readonly HashSet<string> reported = new();
        static Plugin instance;
        static ConfigPoll poll;
        static string root;
        static bool running;
        Harmony harmony;
        VoicePulse pulse;
        int installed;
        bool deferredDone;
        internal static VoiceConfig Mapping => poll?.Current ?? VoiceConfig.Off;
        internal static void Note(string text)
        {
            if (reported.Add(text)) instance?.Log.LogInfo(text);
        }
        internal static void Warn(Exception error)
        {
            string text = error.GetBaseException().Message;
            if (reported.Add(text)) instance?.Log.LogWarning(text);
        }
        internal static void Safe(Action action)
        {
            try { action(); }
            catch (Exception ex) { Warn(ex); }
        }

        void Hook(Type type, string name, string signature, int rva, Type owner, string before, string after = null)
        {
            var target = AccessTools.GetDeclaredMethods(type).Single(m =>
                !m.IsGenericMethod && m.Name == name &&
                string.Join(",", m.GetParameters().Select(p => p.ParameterType.Name)) == signature);
            HarmonyMethod Patch(string callback) => callback == null ? null :
                new HarmonyMethod(owner, callback) { priority = Priority.Normal, after = new[] { Showcase } };
            harmony.Patch(target, prefix: Patch(before), postfix: Patch(after));
            installed++;
            Log.LogDebug($"{type.Name}.{name} 0x{rva:X}");
        }

        void InstallEarly()
        {
            Hook(typeof(SoundManager), "ValidateEvent", "String", 0x1B42850, typeof(VoiceGuard), "Validate");
            Hook(typeof(FMODEventPlayableBehavior), "OnEnter", "", 0x3E17590, typeof(VoiceGuard), "Enter");
            Hook(typeof(FMODEventPlayableBehavior), "PlayEvent", "", 0x3E16EF0, typeof(VoiceGuard), "Enter", "Played");
        }

        void InstallDeferred()
        {
            // Deferred until SoundManager master banks and FMOD RuntimeManager are ready;
            // patching VoiceGenerator during Load() triggers native VoiceGenerator..cctor()
            // (RVA 0x1B5BEC0), which calls SoundManager.CreateInstance while Instance is null.
            Hook(typeof(VoiceGenerator), "TrySkinVoicePlay", "EventInstance,Int32", 0x1B545C0, typeof(VoiceTimeline), null, "SkinPlayed");
            Hook(typeof(VoiceGenerator), "RefreshLimtoVoice", "VoiceEventClass,Single,Boolean", 0x1B4A610, typeof(VoiceRouter), null, "RefreshField");
            Hook(typeof(VoiceGenerator), "PlayVoiceEvent", "VoiceEventClass", 0x1B4C1F0, typeof(VoiceGuard), "Voice");
            Hook(typeof(FMODVoiceSegmentBehaviour), "CompleteVoiceRegistration", "Boolean", 0x1C7FE20, typeof(VoiceGuard), "Segment", "Registered");

            Hook(typeof(VoiceGenerator), "PlayBattleSelectVoice", "Int32,Boolean,Int32,String", 0x1B53790, typeof(VoiceRouter), "Select");
            Hook(typeof(VoiceGenerator), "PlayBattleEndCommandVoice", "Int32,Boolean,Int32,Boolean,Single", 0x1B540E0, typeof(VoiceRouter), "Command");
            Hook(typeof(VoiceGenerator), "PlayBattleBreakVoice", "Int32,Boolean,Int32,Boolean,Single", 0x1B53910, typeof(VoiceRouter), "Break");
            Hook(typeof(VoiceGenerator), "PlayBattleEnemyBreakVoice", "Int32,Boolean,Int32,Boolean,Single", 0x1B53DC0, typeof(VoiceRouter), "Enemy");
            Hook(typeof(VoiceGenerator), "PlayBattleKillVoice", "Int32,Boolean,Int32,Boolean,Single", 0x1B53F50, typeof(VoiceRouter), "Kill");
            Hook(typeof(VoiceGenerator), "PlayBattleDeadVoice", "Int32,Boolean,Int32,Boolean,Single", 0x1B53C30, typeof(VoiceRouter), "Dead");
            Hook(typeof(VoiceGenerator), "PlayBattleAllyDeadVoice", "Int32,Boolean,Int32,Boolean,Single", 0x1B53AA0, typeof(VoiceRouter), "Ally");
            Hook(typeof(VoiceGenerator), "PlayBattleClearVoice", "Int32,Int32,String", 0x1B55160, typeof(VoiceRouter), "Clear");
            Hook(typeof(VoiceGenerator), "PlayBattleClearEXVoice", "Int32,Int32,String", 0x1B54FF0, typeof(VoiceRouter), "ClearEx");
            Hook(typeof(VoiceGenerator), "PlayBattleDefeatVoice", "Int32,Int32,String", 0x1B552D0, typeof(VoiceRouter), "Defeat");
            Hook(typeof(VoiceGenerator), "PlayFormationVoice", "Int32,Int32,String", 0x1B53080, typeof(VoiceRouter), "Formation");
            Hook(typeof(VoiceGenerator), "PlayBattleEntryVoice", "Int32,Int32,String", 0x1B534D0, typeof(VoiceRouter), "Entry");
            Hook(typeof(VoiceGenerator), "PlayBasicVoice", "Int32,String", 0x1B51480, typeof(VoiceRouter), "Basic");
            Hook(typeof(UnitScriptBase), "PlayUnitVoice", "String,Single,Action,Boolean,Boolean,Single", 0x13BF6C0, typeof(VoiceRouter), "Unit");
            Hook(typeof(UnitScript_11018), "OnRoundStart_View", "BattleUnitModel,BattleUnitView", 0x1442810, typeof(VoiceRouter), null, "RoundView");
            Hook(typeof(BattleUnitModel), "OnDieView", "BattleUnitView,Boolean,BattleSkillViewer", 0x18EB260, typeof(VoiceRouter), null, "DieView");
            Hook(typeof(BattleResultUIPanel), "PlayClearVoice", "Int32,Boolean,Boolean", 0x209A250, typeof(VoiceCaptions), "Result");

            Hook(typeof(StageController), "StartStage", "", 0x3B11290, typeof(VoiceRouter), "StartStage");
            Hook(typeof(StageController), "AfterStartRound", "", 0x3B13DF0, typeof(VoiceRouter), null, "Round");
            Hook(typeof(StageController), "EndStage", "", 0x3B17130, typeof(VoiceRouter), "EndStage");
            Hook(typeof(CharacterAppearance), "BindTimelineTracks", "TimelineAsset,Boolean,MOTION_DETAIL,Int32", 0x3295BF0, typeof(VoiceTimeline), null, "Bind");
            Hook(typeof(CharacterAppearance), "OnSkillViewEnd", "", 0x329ECE0, typeof(VoiceTimeline), "End");
            Hook(typeof(CharacterAppearance), "OnDestroy", "", 0x3292990, typeof(VoiceTimeline), "End");
            Hook(typeof(BattleProduceManager), "LateUpdate", "", 0xC3F130, typeof(VoiceTimeline), null, "Watch");
            Hook(typeof(BattleProduceManager), "EndProduce", "Boolean,Boolean", 0xC42FB0, typeof(VoiceTimeline), null, "EndProduce");

            Hook(typeof(BattleUnitUIManager), "ShowDialog", "BattleDialogLine,Single,Boolean", 0x2DC1490, typeof(VoiceCaptions), "Dialog");
            Hook(typeof(AbnormalityChoiceDialogController), "SetDialogAfterJudgementData", "ChoiceEventProgressData", 0x2D93BA0, typeof(VoiceCaptions), "ChoiceBefore", "ChoiceAfter");
            Hook(typeof(AbnormalityChoiceDialogController), "ShowDialogAfterJudgement", "", 0x2D94190, typeof(VoiceCaptions), null, "ChoiceShow");
            Hook(typeof(BattleResultUIPanel), "SetDataAndPlay", "IBattleResultHintStatus,BattleResultDataForServerRespon,BattleResultDataBase,DelegateEvent", 0x20934F0, typeof(VoiceCaptions), "ResetResult");
            Hook(typeof(BattleResultUIPanel), "SetDataAndPlay", "RailwayLogDataFormat,Boolean,DelegateEvent", 0x2095DA0, typeof(VoiceCaptions), "ResetResult");
            Hook(typeof(BattleResultUIPanel), "OpenExpDungeonSkipResult", "List`1,Int32,Int32,Int32,Int32,Int32,List`1", 0x2096DD0, typeof(VoiceCaptions), "ResetResult");

            Hook(typeof(VoiceGenerator), "CreateVoiceInstance", "String,Boolean", 0x1B58D70, typeof(VoiceGuard), "Create");
            Hook(typeof(VoiceGenerator), "GetLobbyVoice", "Int32,Int32,String", 0x1B529D0, typeof(VoiceLobby), "Greeting");
            Hook(typeof(VoiceGenerator), "PlaySmallTalkVoice", "Int32,Int32,String", 0x1B52CD0, typeof(VoiceLobby), "Request");
            Hook(typeof(VoiceGenerator), "PlayNeglectVoice", "Int32,Int32,String", 0x1B52F10, typeof(VoiceLobby), "Request");
            Hook(typeof(VoiceGenerator), "PlayGetVoice", "Int32,Int32,String", 0x1B531F0, typeof(VoiceLobby), "Request");
            Hook(typeof(VoiceGenerator), "PlayGacksungVoice", "Int32,Int32,String", 0x1B53360, typeof(VoiceLobby), "Request");
            Hook(typeof(MainLobbyPersonalityCard), "StartDialog", "Int32,String", 0x23390E0, typeof(VoiceLobby), "DialogBefore", "DialogReady");
            Hook(typeof(GetNewCardTimelineScriptBase), "SetData", "PersonalityStaticData", 0x2452910, typeof(VoiceLobby), null, "Acquired");
            Hook(typeof(GetNewCardTimelineScriptBase), "EndTimelineEvent", "Boolean", 0x2454630, typeof(VoiceLobby), "Ending");
            Hook(typeof(TierUpEffectUIPanel), "SetupAndOpen", "AWAKEN_TYPE,Int32,Int32,Action,Int32", 0x21F9620, typeof(VoiceLobby), null, "TierReady");
            Hook(typeof(TierUpEffectUIPanel), "PlayGacksungVoice", "", 0x21FAC10, typeof(VoiceLobby), "TierRequest");
            Hook(typeof(PersonalityStoryPersonalityUI), "OnClickVoicePlayBtn", "String", 0x2393910, typeof(VoiceLobby), "Click", "Clicked");
            Hook(typeof(PersonalityStoryPersonalityUI), "StopVoice", "", 0x2393E70, typeof(VoiceLobby), "PageStop");
        }

        static void TryInstallDeferred()
        {
            var sm = SoundManager.Instance;
            if (!sm || !sm._haveMasterBanksLoaded || !RuntimeManager.IsInitialized) return;
            instance.deferredDone = true;
            try
            {
                instance.InstallDeferred();
                instance.Log.LogInfo($"Voice {instance.installed}/51, guard 67, configuration {Mapping.Enabled}");
            }
            catch (Exception ex)
            {
                instance.Log.LogError($"Voice hook installation incomplete ({instance.installed}/51). {ex}");
            }
        }

        static void Reload()
        {
            if (!poll.Poll(Time.realtimeSinceStartupAsDouble, Path.Combine(root, "mapping.json"))) return;
            if (!Mapping.Enabled) VoiceRouter.Silence();
            instance.Log.LogInfo("Voice mapping refreshed, enabled=" + Mapping.Enabled);
        }
        internal static void Tick()
        {
            if (!running) return;
            Safe(Reload);
            if (!instance.deferredDone)
            {
                Safe(TryInstallDeferred);
                if (!instance.deferredDone) return;
            }
            Safe(() => VoicePlayback.Prepare(root));
            Safe(VoiceText.Tick);
            Safe(VoiceTimeline.Tick);
            Safe(VoiceRouter.Tick);
            Safe(VoicePlayback.Tick);
            Safe(VoiceLobby.Tick);
            Safe(VoiceCaptions.Tick);
        }

        public override void Load()
        {
            instance = this;
            root = Path.Combine(Paths.PluginPath, "CertainSinclair", "Voice");
            poll = new ConfigPoll();
            harmony = new Harmony(Id);
            deferredDone = false;
            try
            {
                InstallEarly();
                Safe(Reload);
                pulse = AddComponent<VoicePulse>();
                running = true;
                Log.LogInfo($"Voice early guard {installed}/51 armed; waiting for SoundManager before remaining 48 hooks");
            }
            catch (Exception ex)
            {
                Log.LogError($"Voice hook installation incomplete ({installed}/51). {ex}");
                // Leave installed guard prefixes in force if an optional observer fails.
                if (installed < 3) throw;
            }
        }

        public override bool Unload()
        {
            running = false;
            deferredDone = false;
            Safe(VoiceRouter.EndStage);
            Safe(VoiceText.Restore);
            Safe(VoicePlayback.Release);
            Safe(() => { if (pulse) UnityEngine.Object.Destroy(pulse); });
            harmony?.UnpatchSelf();
            pulse = null;
            poll = null;
            installed = 0;
            reported.Clear();
            instance = null;
            return true;
        }
    }
}
