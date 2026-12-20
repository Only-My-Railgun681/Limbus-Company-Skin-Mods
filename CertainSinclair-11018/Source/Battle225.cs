using System;
#if !SIM
using SD;
using Il2CppInterop.Runtime;
using Limtochess;
#endif

namespace CertainSinclair {
    // Shared source, no dependency on load order between BepInEx plugins.
    internal static class Battle225 {
        internal enum Mode { Unknown, Normal, Limto }
        internal static Mode Classify(bool ready, bool scenario, bool realtime, bool jit, bool turns)
        {
            if (!ready) return Mode.Unknown;
            if (Scenario(scenario,realtime,jit,turns)) return Mode.Limto;
            return scenario || realtime ? Mode.Unknown : Mode.Normal;
        }
        internal const int Id = 11018;
        internal static bool Scenario(bool scenario, bool realtime, bool jit, bool turns) =>
            scenario && realtime && (jit || turns);
        internal static bool Body(int origin, int appearance, bool skin, bool ghost) =>
            !ghost && !skin && origin == Id && appearance == Id;
        internal static bool Speak(int voice, bool player, bool ghost) => player && !ghost && voice == Id;
        internal static bool CanMask(bool limto,bool original,bool legacy,int skill)=>
            !limto&&original&&legacy&&skill==1101806;
        internal static int VoiceId(int request,int origin,int voice,bool skin)=>
            skin&&request==origin&&(request==Id||voice==Id)?voice:request;
        internal static int Wrapped(int detail) => detail switch {
            10 => 7, 11 => 8, 12 or 13 or 14 => 9, 20 or 33 or 34 => 0, _ => detail
        };
        internal static int Coin(int detail,int index) => detail switch {
            10 => Math.Clamp(index,0,1), 11 => Math.Clamp(index,0,3),
            12 or 13 or 14 => Math.Clamp(index,0,2), 20 or 33 or 34 => 0, _ => index
        };
#if !SIM
        static Mode ReadMode(out RealtimeStageControlModule module)
        {
            module = null;
            try {
                var stage = StageController._instance;
                if (stage == null || !stage._isInitialized || stage._stageModel == null || stage._isEndStageCalled)
                    return Mode.Unknown;
                var realtime = stage.ModularModule?.TryCast<RealtimeStageControlModule>();
                var mode = Classify(true, LimtoScenarioBattleBridge.IsScenarioBattle, realtime != null,
                                    realtime != null && realtime.UseJit, realtime != null && realtime.UseUnitTurns);
                if (mode == Mode.Limto) module = realtime;
                return mode;
            } catch { return Mode.Unknown; }
        }
        internal static RealtimeStageControlModule Module {
            get { ReadMode(out var module); return module; }
        }
        internal static Mode Current => ReadMode(out _);
        internal static bool Normal => Current == Mode.Normal;
        internal static bool Limto => Current == Mode.Limto;
        internal static bool Ghost(CharacterAppearance actor) =>
            actor == null || actor.GetComponentInParent(Il2CppType.Of<LimtoAppearanceGhost>()) != null;
        internal static bool Original(CharacterAppearance actor, BattleUnitView view) {
            var m = view?.unitModel;
            return m != null && view.Appearance == actor && m.GetOriginUnitID()==Id &&
                Body(Id,m.GetUnitOrSkinID(),m.IsSkinUnit(),Ghost(actor));
        }
        internal static bool Projected(CharacterAppearance actor) {
            var view=actor?.GetView();
            var m=view?.unitModel;
            return m!=null && view.Appearance==actor && m.IsSkinUnit() && m.GetUnitOrSkinID()==Id && !Ghost(actor);
        }
#elif COINSIM
        internal static Mode Current { get; set; } = Mode.Normal;
        internal static bool Normal => Current == Mode.Normal;
        internal static bool Limto {
            get => Current == Mode.Limto;
            set => Current = value ? Mode.Limto : Mode.Normal;
        }
        internal static bool Original(SD.CharacterAppearance actor, SD.BattleUnitView view) {
            var m=view?.unitModel;
            return m!=null && view.Appearance==actor && Body(m.origin,m.appearance,m.skin,m.ghost);
        }
#endif
    }
}
