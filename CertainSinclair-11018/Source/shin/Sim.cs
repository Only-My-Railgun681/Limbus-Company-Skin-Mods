using System;
using SD;
using CertainSinclair.Native;
using CertainSinclair;

namespace Il2CppInterop.Runtime { }
namespace SD {
    enum MOTION_DETAIL { S7, S8 }
    sealed class CharacterAppearance {
        public bool isActiveAndEnabled=true;
        public MOTION_DETAIL CurrentMotionDetail=MOTION_DETAIL.S8;
        public Director _playableDirector=new();
    }
}
sealed class Director { public Asset playableAsset=new(); }
sealed class Asset { public string name=""; }
sealed class BattleUnitModel {
    public int status;
    public bool IsDead()=>status==1;
    public bool IsFakeDead()=>status==2;
    public bool IsRetreated()=>status==3;
    public bool IsDisappeared()=>status==4;
}
sealed class BattleUnitView {
    public int SkillPresentationVersion=1;
    public Viewer SkillPresentationViewer;
    public Viewer GetCurrentSkillViewer()=>null;
    public Viewer GetTimelineSkillViewer()=>null;
}
sealed class Viewer {
    public bool IsCancel=false, IsEnd=false;
    public int GetSkillID()=>1101806;
    public BattleUnitView owner;
    public BattleUnitView GetSkillActor()=>owner;
}
sealed class BattleProduceManager {
    public static BattleProduceManager Instance;
    public T TryCast<T>() where T:class => this as T;
    public bool producing,ours;
    public bool GetIsProducing()=>producing;
    public bool IsCurrentProduce(string scene)=>ours&&scene=="a1c9p3_r1";
}
static class Sim {
    static void Check(bool ok){if(!ok)throw new Exception("Flame ownership");}
    static void Main(){
        for(int n=0;n<=4;++n)Check(FlameRules.Departed(new BattleUnitModel{status=n})==(n!=0));
        Check(FlameRules.Departed(null));
        Check(FlameRules.Inactive(null)&&FlameRules.Inactive(new CharacterAppearance{isActiveAndEnabled=false}));
        Check(!FlameRules.Inactive(new CharacterAppearance()));
        Console.WriteLine("PASS T01");
        var r=new FlameRules();
        var a=new CharacterAppearance();
        var v=new BattleUnitView();
        var player=new Viewer{owner=v};
        v.SkillPresentationViewer=player;
        for(int n=1;n<=3;n++){
            a._playableDirector.playableAsset=new Asset{name="Sinclair_11018_943_B_"+n+"(Clone)"};
            BattleProduceManager.Instance=null;
            Check(!r.Hide(a,v,1));
            var m=BattleProduceManager.Instance=new BattleProduceManager{ours=true,producing=true};
            Check(r.Hide(a,v,1));
            m.ours=false;Check(!r.Hide(a,v,1));
            m.ours=true;m.producing=false;Check(!r.Hide(a,v,1));
            a._playableDirector.playableAsset=null;Check(!r.Hide(a,v,1.01));
        }
        Console.WriteLine("PASS T02");
        a._playableDirector.playableAsset=new Asset{name="Sinclair_Future_Produce_943_Coin_2"};
        Check(r.Hide(a,v,2));
        v.SkillPresentationViewer=null;
        Check(r.Hide(a,v,2.17)&&!r.Hide(a,v,2.19));
        v.SkillPresentationViewer=player;player.IsEnd=true;
        Check(!r.Hide(a,v,3));
        player.IsEnd=false;player.IsCancel=true;Check(!r.Hide(a,v,4));
        player.IsCancel=false;a.CurrentMotionDetail=MOTION_DETAIL.S7;Check(!r.Hide(a,v,5));
        Console.WriteLine("PASS T03");
        foreach(var field in new[]{true,false})
        foreach(var skin in new[]{true,false})
        foreach(var ghost in new[]{true,false})
        foreach(var legacy in new[]{true,false}){
            bool body=Battle225.Body(11018,11018,skin,ghost);
            Check(body==(!skin&&!ghost));
            Check(Battle225.CanMask(field,body,legacy,1101806)==(body&&!field&&legacy));
            Check(!Battle225.CanMask(field,body,legacy,1101805));
            r.Reset();a.CurrentMotionDetail=MOTION_DETAIL.S8;
            v.SkillPresentationVersion++;v.SkillPresentationViewer=null;
            Check(!r.Hide(a,v,0));
        }
        Console.WriteLine("PASS T04");
        Check(FieldRules.Curtain<FieldRules.Subjects&&FieldRules.Subjects<FieldRules.Wind&&
            FieldRules.Wind<FieldRules.Slash&&FieldRules.Slash+310<FieldRules.Flash);
        foreach(bool limto in new[]{true,false})
        foreach(bool original in new[]{true,false}){
            Check(FieldRules.Match(FieldRules.Name+"(Clone)",13,1101805,limto,original)==(limto&&original));
            Check(!FieldRules.Match(FieldRules.Name,14,1101806,limto,original));
            Check(!FieldRules.Match("Sinclair_Future_Produce_943_Coin_1",13,1101805,limto,original));
        }
        foreach(int speed in new[]{1,2}){
            var rules=new FieldRules();
            Check(rules.Step(true,false,false,0)==FieldRules.State.Waiting);
            bool flash=false;
            for(int frame=0;frame<744;frame+=speed){
                Check(rules.Step(true,true,false,frame)==FieldRules.State.Drawing);
                if(frame==490){
                    Check(rules.Step(true,false,true,frame)==FieldRules.State.Paused);
                    Check(rules.Step(true,true,false,frame)==FieldRules.State.Drawing);
                }
                Check(FieldRules.Dark(frame)*FieldRules.White(frame)==0);
                if(frame>=487&&frame<=510)Check(FieldRules.Dark(frame)==1);
                if(FieldRules.White(frame)>0)flash=true;
            }
            Check(flash&&rules.Step(true,true,false,744)==FieldRules.State.End);
            Check(rules.Step(false,true,true,497)==FieldRules.State.End);
            Check(rules.Step(true,false,false,497)==FieldRules.State.End);
            Check(rules.Step(false,true,false,522)==FieldRules.State.End);
        }
        var leases=new FieldRules.Leases();
        int errors=0,order=0;
        leases.Add(()=>order=order*10+1);
        leases.Add(()=>throw new InvalidOperationException("pooled target released"));
        leases.Add(()=>order=order*10+2);
        leases.Clear(_=>errors++);
        leases.Clear(_=>errors++);
        Check(errors==1&&order==21);
        Console.WriteLine("PASS T05");
    }
}
