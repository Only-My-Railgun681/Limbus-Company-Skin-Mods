using System;
using UnityEngine;
using UnityEngine.Playables;

namespace CertainSinclair.Voice221
{
    internal static partial class VoiceRouter
    {
        static RoundRules rules = new();
        static bool stage;
        static int specialFrame = -1;
        static PlayableDirector specialDirector;
        internal static double Now => Time.realtimeSinceStartupAsDouble;
        static readonly FieldGate fieldGate=new();
        static VoiceEventClass localMix;
        static IntPtr lastModule;
        internal static bool Field=>stage&&Battle225.Limto;
        internal static bool StagePaused => stage && (StageController._instance?.GetIsPause()==true ||
            Battle225.Module is {} m && (m.IsHeld || Time.timeScale<=0));
        internal static bool Busy=>Field&&fieldGate.Busy(Now);
        internal static void Played(Clip clip){
            if(Field&&clip!=null)fieldGate.Played(Now,clip.Duration);
        }
        // RefreshLimtoVoice re-evaluates the mute filter for announcers. Our own
        // PCM/Studio mix has no registered game instance, so use an unregistered
        // skill descriptor with the same filter and the game's already-scaled volume.
        internal static float LimtoVolume(float value){
            if(!Field||value<=0)return value;
            localMix??=new VoiceEventClass{personalityID=Rules.Owner,voiceType=global::Voice.VoiceType.SKILL};
            localMix.LimtoMuted=false;
            return VoiceGenerator.LimtoVoiceVolume(localMix,value);
        }
        internal static void RefreshField(bool __2){
            if(stage && __2 && localMix!=null)Plugin.Safe(VoicePlayback.Tick);
        }

        internal static bool Ours(BattleUnitModel model) =>
            model != null && Battle225.Speak(model.GetUnitOrSkinVoiceID(),model.Faction==UNIT_FACTION.PLAYER,false);

        internal static BattleUnitView View()
        {
            if (!stage) return null;
            var manager = BattleObjectManager.Instance;
            if (!manager) return null;
            var model = manager.GetModelByUnitOrSkinID(Rules.Owner);
            if(!Ours(model)){
                var all=manager.GetModelList(UNIT_FACTION.PLAYER,true);
                if(all==null)return null;
                model=null;
                for(int i=0;i<all.Count;i++)if(Ours(all[i])){model=all[i];break;}
            }
            if(model==null)return null;
            var view=manager.GetView(model);
            return view&&(!view.Appearance||!Battle225.Ghost(view.Appearance))?view:null;
        }

        internal static Line Lookup(string slot)
        {
            var list = Plugin.Mapping.Get(slot);
            return list.Count == 0 ? null : list[rules.Pick(slot, list.Count)];
        }

        internal static bool Play(string slot, Line line, PlayableDirector director = null, Clip part = null)
        {
            if (line == null || !Plugin.Mapping.Enabled) return false;
            if (VoiceTimeline.InStory && !slot.StartsWith("cutscene_", StringComparison.Ordinal) &&
                !Rules.Result(slot) && slot != "dead") return false;
            if(Field&&!Rules.Result(slot)&&slot!="dead"&&(Busy||VoiceTimeline.Quiet))return false;
            bool played=VoicePlayback.Play(slot, part ?? line.Audio, director);
            if (!played) return false;
            Played(part??line.Audio);
            Plugin.Safe(() => VoiceCaptions.Caption(slot, line, part?.Duration ?? line.Audio.Duration));
            return true;
        }

        internal static Line Route(string slot, bool realAlly = false, PlayableDirector director = null, Line selected = null)
        {
            if (slot == null || !Plugin.Mapping.Enabled) return null;
            Line line = null;
            bool Start()
            {
                if (slot == "stance_switch")
                {
                    CancelSpecial();
                    if (VoicePlayback.Slot == "skill_special") { VoicePlayback.Stop(); VoiceCaptions.HideBubble(); }
                }
                if (slot == "dead")
                {
                    CancelSpecial();
                    if (VoicePlayback.Slot == "ally_dead") { VoicePlayback.Stop(); VoiceCaptions.HideBubble(); }
                }
                line = selected ?? Lookup(slot);
                return Play(slot, line, director);
            }
            return TryRoute(rules, slot, Now, VoiceTimeline.InStory, realAlly, Busy,
                            Field && VoiceTimeline.Quiet, Start) ? line : null;
        }

        static bool Intercept(ref int id, string slot)
        {
            // Some entry points supply an origin id, others already supply the
            // resolved voice id. Never redirect another player's ordinary unit.
            if(stage){
                try{
                    var manager=BattleObjectManager._instance;
                    var model=manager?manager.GetModelByUnitID(id):null;
                    if(model!=null&&model.IsSkinUnit())
                        id=Battle225.VoiceId(id,model.GetOriginUnitID(),model.GetUnitOrSkinVoiceID(),true);
                }catch(Exception e){Plugin.Warn(e);}
            }
            if (id != Rules.Owner) return true;
            Plugin.Safe(() => Route(slot));
            return false;
        }

        internal static bool Select(ref int __0) => Intercept(ref __0, "select");
        internal static bool Command(ref int __0) => Intercept(ref __0, "endcommand");
        internal static bool Break(ref int __0) => Intercept(ref __0, "break");
        internal static bool Enemy(ref int __0) => Intercept(ref __0, "enemy_break");
        internal static bool Kill(ref int __0) => Intercept(ref __0, "kill");
        internal static bool Dead(ref int __0) => Intercept(ref __0, "dead");
        // Only OnDieView supplies the actual victim and real/fake-death flag.
        internal static bool Ally(ref int __0) {
            if(stage){
                try{
                    var manager=BattleObjectManager._instance;
                    var m=manager?manager.GetModelByUnitID(__0):null;
                    if(m!=null&&m.IsSkinUnit())
                        __0=Battle225.VoiceId(__0,m.GetOriginUnitID(),m.GetUnitOrSkinVoiceID(),true);
                }catch(Exception e){Plugin.Warn(e);}
            }
            return __0!=Rules.Owner;
        }
        internal static bool Clear(ref int __0) => Intercept(ref __0, "clear");
        internal static bool ClearEx(ref int __0) => Intercept(ref __0, "clear_ex");
        internal static bool Defeat(ref int __0) => Intercept(ref __0, "defeat");
        internal static bool Formation(ref int __0) => Intercept(ref __0, "formation");
        internal static bool Entry(ref int __0) => Intercept(ref __0, "battle_entry");

        internal static bool Basic(int __0, string __1)
        {
            string id = Rules.Leaf(__1);
            if (!VoiceGuard.Deny(id)) return true;
            if (__0 == Rules.Owner)
            {
                string slot = VoiceLobby.Slot(id);
                if (slot != null) Plugin.Safe(() =>
                {
                    if (!VoiceLobby.Basic(slot)) Route(slot);
                });
            }
            return false;
        }

        static void SyncRound()
        {
            if (stage) rules.Begin(StageController.Instance.GetCurrentRound());
        }

        internal static bool Unit(UnitScriptBase __instance, string __0, Il2CppSystem.Action __2)
        {
            if (__0 != "battle_s2_11018_1_5" && __0 != "battle_special_11018_4") return true;
            Plugin.Safe(() =>
            {
                var v = __instance.GetView();
                if (!v || !Ours(v.unitModel)||v.unitModel.IsSkinUnit()) return;
                SyncRound();
                Route(__0 == "battle_special_11018_4" ? "stance_switch" : "s2_reroll");
            });
            if (__2 != null) Plugin.Safe(() => __2.Invoke());
            return false;
        }

        internal static void RoundView(BattleUnitModel __0, BattleUnitView __1) => Plugin.Safe(() =>
        {
            if (!__1 || !Ours(__0)||__0.IsSkinUnit()) return;
            SyncRound();
            // PlayUnitVoice is nested inside the original. Let its exact switch key win.
            rules.AfterView();
            if (specialFrame >= 0) FlushSpecial();
        });

        internal static void DieView(BattleUnitModel __instance, BattleUnitView __0, bool __1) => Plugin.Safe(() =>
        {
            if (!stage || !__1 || !__0 || __instance.IsFakeDead() || __0.unitModel != __instance) return;
            if (Ours(__instance)) { Route("dead"); return; }
            if (__instance.GetInformationType() != UNIT_INFORMATION_TYPE.PERSONALITY ||
                !__instance.IsFactionAlsoNotAssistance(UNIT_FACTION.PLAYER)) return;
            var v = View();
            if (!v || v.unitModel.IsDead() || v.unitModel.IsFakeDead() ||
                !v.unitModel.IsAllyButNotAssistance(__instance) || v.IsMuteBattleVoice_Produce) return;
            Route("ally_dead", true);
        });

        internal static void Special(PlayableDirector director)
        {
            SyncRound();
            specialFrame = Time.frameCount;
            specialDirector = director;
        }
        static void CancelSpecial() { specialFrame = -1; specialDirector = null; }
        static void FlushSpecial()
        {
            var director = specialDirector;
            CancelSpecial();
            Route("skill_special", false, director);
        }
        internal static void Tick()
        {
            if(stage){
                var module=Battle225.Module;
                var ptr=module?.Pointer??IntPtr.Zero;
                if(lastModule!=IntPtr.Zero&&lastModule!=ptr){
                    Silence();rules=new RoundRules();
                }
                lastModule=ptr;
                if(module!=null)fieldGate.Pause(Now,StagePaused);
            }
            if (specialFrame < 0 || StagePaused || Time.frameCount <= specialFrame) return;
            if (!specialDirector || Time.frameCount - specialFrame > 120) { CancelSpecial(); return; }
            if (rules.RoundViewComplete) FlushSpecial();
        }

        internal static void Round() => Plugin.Safe(SyncRound);
        internal static void Silence()
        {
            CancelSpecial();
            fieldGate.Reset();localMix=null;lastModule=IntPtr.Zero;
            Plugin.Safe(VoiceLobby.Reset);
            Plugin.Safe(VoiceTimeline.Reset);
            Plugin.Safe(VoicePlayback.Stop);
            Plugin.Safe(VoiceCaptions.Reset);
        }
        internal static void StartStage()
        {
            EndStage();
            stage = true;
        }
        internal static void EndStage()
        {
            stage = false;
            Silence();
            rules = new RoundRules();
        }
    }
}
