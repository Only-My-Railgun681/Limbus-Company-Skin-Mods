using System;
using SD;
using Il2CppInterop.Runtime;

namespace CertainSinclair.Native
{
    internal sealed class FlameRules
    {
        bool modern;
        int version=-1;
        double gap;
        internal static bool Inactive(CharacterAppearance actor)=>actor==null||!actor.isActiveAndEnabled;
        internal static bool Departed(BattleUnitModel model) => model==null || model.IsDead() ||
            model.IsFakeDead() || model.IsRetreated() || model.IsDisappeared();

        internal void Reset(){modern=false;version=-1;gap=0;}
        internal bool Hide(CharacterAppearance who,BattleUnitView view,double now)
        {
            if(who.CurrentMotionDetail!=MOTION_DETAIL.S8){Reset();return false;}
            if(version!=view.SkillPresentationVersion){Reset();version=view.SkillPresentationVersion;}
            var director=who._playableDirector;
            var asset=director!=null?director.playableAsset:null;
            // Keep the route across transient director gaps between the three coins.
            if(asset!=null){
                string name=asset.name;
                if(name.StartsWith("Sinclair_11018_943_B_",StringComparison.Ordinal))modern=true;
                else if(name.StartsWith("Sinclair_Future_Produce_943_Coin_",StringComparison.Ordinal))modern=false;
            }
            if(modern){
                gap=0;
                var producer=BattleProduceManager.Instance?.TryCast<BattleProduceManager>();
                return producer!=null && producer.GetIsProducing() && producer.IsCurrentProduce("a1c9p3_r1");
            }
            var player=view.SkillPresentationViewer??view.GetCurrentSkillViewer()??view.GetTimelineSkillViewer();
            if(player==null)return now<gap;
            bool active=!player.IsCancel&&!player.IsEnd&&player.GetSkillID()==1101806&&player.GetSkillActor()==view;
            gap=active?now+.18:0;
            return active;
        }
    }
}

namespace CertainSinclair.Native
{
    // All intervals use the character director's frame, never wall time.
    internal sealed class FieldRules
    {
        // A stage boundary, a failed partial mount and a late End callback
        // can arrive in the same frame. Release each lease only once.
        internal sealed class Leases
        {
            readonly System.Collections.Generic.Stack<Action> undo=new();
            internal void Add(Action action)=>undo.Push(action);
            internal void Clear(Action<Exception> report){
                while(undo.TryPop(out var next)){
                    try{next();}catch(Exception e){report(e);}
                }
            }
        }
        internal const string Name="Sinclair_Future_S7_943A_Field";
        internal const int Curtain=12000, Subjects=12500, Wind=13100, Slash=13400, Flash=14000;
        internal const double Tornado=502.47704428061843;
        internal enum State { Waiting, Paused, Drawing, End }
        internal bool Running {get;private set;}
        internal static bool Match(string asset,int motion,int skill,bool limto,bool original)=>
            limto&&original&&motion==13&&skill==1101805&&(asset==Name||asset==Name+"(Clone)");
        internal static float Dark(double f)=>
            f<443||f>=511?0:(float)Math.Clamp((f-443)/7,0,1);
        internal static float White(double f)=>f<511||f>=519?0:(float)((519-f)/8);
        internal State Step(bool valid,bool playing,bool paused,double frame)
        {
            if(!valid||!double.IsFinite(frame)||frame>=744||frame<0)return State.End;
            if(paused)return State.Paused;
            if(!playing)return Running?State.End:State.Waiting;
            Running=true;
            return State.Drawing;
        }
    }
}
