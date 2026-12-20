using System;
using System.Collections.Generic;
using System.Linq;
using CertainSinclair;
using CertainSinclair.UI220;
using CertainSinclair.UI220.Frames;
using CertainSinclair.UI220.Cards;

// No Unity or live assemblies. Runs the production managed rules, with deterministic card picks.
internal static class Sim {
    const int Id=11018, A=1101801, Seven=1101805, Eight=1101806;
    static void Check(bool pass,string step){
        if(!pass)throw new InvalidOperationException(step);
    }
    static void SkinPreviews(){
        var native=new UnityEngine.Sprite("11018");
        var local=new UnityEngine.Sprite("FS222/Default");
        var foreign=new UnityEngine.Sprite("11001");
        var image=new UnityEngine.UI.Image{sprite=native};
        var swap=new SkinSwap(image);
        Check(!swap.Apply(null)&&image.m_OverrideSprite==null,"missing PNG");
        for(int i=0;i<100;i++){
            image.m_OverrideSprite=i%2==0?native:null;
            var prior=image.m_OverrideSprite;
            Check(swap.Apply(local)&&swap.Apply(local)&&image.sprite==native&&image.m_OverrideSprite==local,
                  "SD override only");
            swap.Undo();swap.Undo();
            Check(image.m_OverrideSprite==prior&&image.sprite==native,"restore preview");
        }
        image.m_OverrideSprite=native;
        Check(swap.Apply(local),"reuse start");
        image.sprite=foreign;
        swap.Undo();
        Check(image.sprite==foreign&&image.m_OverrideSprite==null,"new sprite wins");
        image.sprite=native;
        image.m_OverrideSprite=native;
        Check(swap.Apply(local),"material change start");
        image.material=new UnityEngine.Material();
        swap.Undo();
        Check(image.m_OverrideSprite==null,"foreign material");
        Check(swap.Apply(local),"foreign override start");
        image.m_OverrideSprite=foreign;
        Check(!swap.Apply(local),"respect foreign override");
        swap.Undo();
        Check(image.m_OverrideSprite==foreign,"foreign ownership");
    }
    sealed class MaterialSample:ICutMaterial<int> {
        public bool Ready {get;set;}=true;
        public string Texture {get;set;}="11018_normal";
        public int Offset {get;set;}=7;
        float zoom=.82f;
        public bool fail {get;set;}
        public float CloseUp {
            get=>zoom;
            set{if(fail)throw new InvalidOperationException("write");zoom=value;}
        }
    }
    static void CutIns(){
        var swap=new CutSwap<int>();
        var m=new MaterialSample();
        bool Init(int id=Id,bool ok=true,bool player=true){
            swap.Restore();
            if(!CardRules.Eligible(ok,player,id))return false;
            return CardRules.NativeCut(m.Texture)&&swap.Apply(m,12,.96f);
        }
        foreach(string native in new[]{"11018_normal","11018_gacksung"}){
            m.Texture=native;
            Check(Init()&&m.Texture==native&&m.Offset==12&&m.CloseUp==.96f,"native CG unchanged");
            Check(Init()&&!Init(10414)&&m.Texture==native&&m.Offset==7&&m.CloseUp==.82f,"repeat then foreign");
            Check(!Init(ok:false)&&!Init(player:false)&&!Init(0),"failed, enemy, unknown");
            Check(Init()&&!Init(ok:false)&&m.Texture==native,"failed next init");
            Check(Init(),"unload start");
            swap.Restore();swap.Restore();
            Check(m.Texture==native&&m.Offset==7&&m.CloseUp==.82f,"unload twice");
        }
        foreach(var bad in new[]{null,"11018_normal_info","11018_gacksung(Clone)","11019_normal","FS222/Default"}){
            m.Texture=bad;
            Check(!Init()&&m.Texture==bad,"foreign skin");
        }
        m.Texture="11018_normal";
        m.Ready=false;
        Check(!Init(),"missing property");
        m.Ready=true;
        Check(!swap.Apply(null,12,.96f),"missing material");
        Check(Init(),"texture change");
        m.Texture="11001_normal";
        Check(!Init(11001)&&m.Texture=="11001_normal"&&m.Offset==7&&m.CloseUp==.82f,"restore after native texture change");
        m.Texture="11018_normal";
        Check(Init(),"apply for external modify");
        m.Offset=26;
        swap.Restore();
        Check(m.Texture=="11018_normal"&&m.Offset==26&&m.CloseUp==.82f,"external offset");
        Check(Init(),"native next");
        m.Texture="10414_normal";m.Offset=32;m.CloseUp=.65f;
        Check(!Init(10414)&&m.Texture=="10414_normal"&&m.Offset==32&&m.CloseUp==.65f,"native replacement wins");
        m.Texture="11018_gacksung";m.fail=true;
        try{Init();throw new Exception("missing write exception");}
        catch(InvalidOperationException e) when(e.Message=="write"){}
        Check(m.Texture=="11018_gacksung"&&m.Offset==32&&m.CloseUp==.65f,"partial rollback");
    }
    static void ThirdChain(){
        const int third=Rules.Third;
        const string normal="堑壕战特化交战枪术",upgraded="真-真镇终斩";
        var order=new List<Rules.CommandSlot>();
        var result=new Dictionary<IntPtr,int>();
        void Verify(int id,bool enhanced,string stage){
            // Both Plan.Tier and Coins.Palette use Green for tier 3.
            Check(id==(enhanced?Seven:third)&&Rules.Tier(id)==3,stage+" id and tier");
            Check(Rules.Green(id)==enhanced,stage+" SHAMROCK/green or VIOLET/native yellow");
            Check(Rules.Icon(id,Form.Intro)==(enhanced?40001304:40001303),stage+" icon");
            string title=Rules.Label(id,Form.Intro);
            Check(title==(enhanced?upgraded:normal)&&
                Rules.TitleText("<b>"+(enhanced?normal:upgraded)+"</b>",title)=="<b>"+title+"</b>",stage+" name");
        }
        void Link(int key,int speed,int target,bool duel,bool linked=true,bool marked=true,bool star=false){
            if(Rules.Candidate(third,linked,marked||star))
                order.Add(new Rules.CommandSlot((IntPtr)key,Rules.DuelSpeed(speed,target,duel,false,false,false),marked,star));
        }
        int Preview(int key,int limit=1,int used=0,bool dealt=false){
            Rules.Project(order,result,Rules.Remaining(limit,used),dealt,1,1);
            int selected=result.GetValueOrDefault((IntPtr)key);
            return Rules.BoundSkill(third,third,third,true,selected);
        }
        Link(2,7,12,true);
        Link(1,9,18,false);
        Link(3,25,25,true,false);
        Link(4,20,20,true,true,false);
        Verify(Preview(2),true,"clash takes faster opponent speed");
        Verify(Preview(1),false,"one-sided target speed ignored");
        Verify(Preview(3),false,"unlinked flash");
        Verify(Preview(4),false,"other glow");
        Check(Rules.Remaining(2,0)==2&&Rules.Remaining(2,1)==1,"allowance separate from awakening");
        Verify(Preview(1,2),false,"second allowance cannot replenish awakening");
        Verify(Preview(1,2,1),false,"one allowance left");
        Verify(Preview(2,1,1),false,"spent allowance");
        Verify(Preview(2,-1),true,"unknown limit defaults to first");
        Verify(Preview(1,-1),false,"unknown limit excludes second");
        Check(Rules.Candidate(Eight,true,false)&&!Rules.Candidate(Eight,false,true)&&
            !Rules.Candidate(1041403,true,true),"dealt S8 needs a link but no extra marker");
        order.Clear();
        Link(2,9,9,true);Link(1,9,12,false);
        Verify(Preview(2),true,"same speed keeps earlier queue entry on a short list");
        Verify(Preview(1),false,"same speed later queue entry");
        order.Clear();
        Link(1,9,12,true,false);Link(2,9,9,true);
        Verify(Preview(2),true,"cancel promotes next");
        Verify(Preview(1),false,"cancel removes former first");
        order.Clear();
        Link(1,9,15,true);Link(2,9,11,true);
        Verify(Preview(1),true,"relink changes priority");
        Verify(Preview(2),false,"relink demotes old first");
        order.Clear();
        Link(1,10,16,false,star:true);
        Link(2,5,13,true,star:true);
        Link(3,11,11,false);
        Link(4,22,22,false,linked:false,star:true);
        int star=Preview(2);
        Check(star==Eight&&Rules.Green(star)&&Rules.Tier(star)==3&&Rules.Icon(star)==40001305&&
            Rules.Label(star)=="醉睡浪浪·星"&&Rules.SlotSkill(Id,true,star,third)==Eight,"7 before 4, independent star");
        Verify(Preview(3),false,"star removes awakening despite common quota");
        Verify(Preview(1),false,"slower double mark excluded");
        Verify(Preview(4),false,"unlinked 7 does not take a linked slot");
        Check(Preview(2,1,1)==Eight&&Preview(3,1,1)==third,"spent common quota preserves star");
        Check(Preview(2,dealt:true)==Seven&&Preview(3,dealt:true)==third,"dealt star already owns one card");
        order.Clear();
        Link(1,12,12,false,marked:false,star:true);
        Link(2,7,12,true,marked:false,star:true);
        Check(Preview(1)==Eight&&Preview(2)==third&&Preview(1,dealt:true)==third,"7 only, queue tie and dealt guard");
        // A real dealt S8 has a different action and sin ID from a flashing
        // third. Reuse the result table while links and effective speeds change.
        void Round(bool linkStar,int clashSpeed,int awake,int mark,int used,int expectedStar,int expectedThird,string why){
            order.Clear();
            Link(11,10,19,false);
            if(Rules.Candidate(Eight,linkStar,false))
                order.Add(new Rules.CommandSlot((IntPtr)10,Rules.DuelSpeed(7,clashSpeed,true,false,false,false),dealt:true));
            bool free=Rules.Project(order,result,Rules.Remaining(1,used),true,awake,mark);
            int s=Rules.BoundSkill(third,Eight,Eight,true,result.GetValueOrDefault((IntPtr)10),free);
            int t=Rules.BoundSkill(Seven,third,third,true,result[(IntPtr)11]);
            Check(s==expectedStar&&t==expectedThird,why);
            Check(!Rules.Green(s)||!Rules.Green(t),why+" shared awakening");
            Verify(t,expectedThird==Seven,why);
            Check(Rules.Icon(s)==(expectedStar==Eight?40001305:40001303)&&
                Rules.Label(s)==(expectedStar==Eight?"醉睡浪浪·星":normal)&&
                Rules.PreviewCoin(s,2)==(expectedStar==Eight),why+" star icon, title and third coin");
            Check(Rules.BoundSkill(s,Eight,Eight,false,third,false)==Eight&&
                  Rules.BoundSkill(t,third,third,false,Seven)==third,why+" combat ignores forecast");
            int calls=0;
            var plan=Rules.Planned(t,17,_=>{calls++;return "Sinclair_Future_S4_Timeline_1";});
            Check(calls==(t==Seven?1:0)&&Rules.Icon(t,plan)==(t==Seven?40001304:40001303),why+" branch isolation");
        }
        Round(true,14,1,1,0,Eight,third,"faster star blocks marked third");
        Round(false,14,1,1,0,third,Seven,"unlinked star demotes when a linked third wins");
        Round(false,14,1,1,1,Eight,third,"unlinked star recovers when no eligible linked consumer");
        Round(true,8,1,1,0,third,Seven,"S7 first makes dealt S8 revert");
        Round(true,10,1,1,0,third,Seven,"same speed earlier manager entry wins");
        Round(true,8,1,1,1,Eight,third,"spent S7 does not consume awakening");
        Round(true,8,0,1,0,third,third,"mark alone cannot activate either");
        Round(true,14,1,0,0,third,Seven,"missing mark releases S7");
        Round(true,14,12,12,0,Eight,third,"all stacks spent even with raised caps");
        Round(true,8,12,12,0,third,Seven,"S7 also spends all stacks above cap");
        Round(false,14,0,0,0,third,third,"no implicit refill from sip stacks");
        Round(false,14,1,0,0,third,Seven,"fresh snapshot after real awakening replenishment");
        order.Clear();
        Check(Rules.Project(order,result,1,true,1,1)&&result.Count==0,"unlink releases reservation");
        Check(Rules.DuelSpeed(6,13,false,true,true,true)==13&&
              Rules.DuelSpeed(6,13,false,false,true,true)==6&&
              Rules.DuelSpeed(6,13,false,true,false,true)==6&&
              Rules.DuelSpeed(6,13,false,true,true,false)==6&&
              Rules.DuelSpeed(-1,13,true,true,true,true)==-1,"defense needs eligible reciprocal target, invalid stays invalid");
        // A faster enemy's entry can begin the duel before our own equal-speed action.
        order.Add(new((IntPtr)10,9001,dealt:true));
        order.Add(new(IntPtr.Zero,10000));
        order.Add(new((IntPtr)11,9001,common:true));
        order.Add(new((IntPtr)10,9001,dealt:true));
        Check(!Rules.Project(order,result,1,true,1,1)&&result.Count==2&&
              result[(IntPtr)10]==Eight&&result[(IntPtr)11]==third,"deduplicate duel and preserve first entry");
        order.Clear();
        for(int i=0;i<25;i++)order.Add(new(i==7?(IntPtr)10:i==19?(IntPtr)11:IntPtr.Zero,
            i==7?8511:i==19?8512:8300,common:i==19,dealt:i==7));
        Check(!Rules.Project(order,result,1,true,1,1)&&result[(IntPtr)10]==third&&result[(IntPtr)11]==Seven,
            "large queue uses full internal speeds, not displayed integers");
        Continuity();
        Check(Rules.Actual(Eight,false,false,false)==third&&Rules.Actual(Eight,false,true,false)==Eight&&
              Rules.Actual(Eight,false,false,true)==Eight&&Rules.Actual(third,false,true,true)==third&&
              Rules.Actual(Eight,true,false,false)==Eight,"waiting, own consumption, viewer, actual downgrade, refreshed");
        Check(Rules.BoundSkill(third,0,Eight,true,0)==Eight&&Rules.BoundSkill(Seven,Eight,Eight,true,Seven)==Eight,
            "S8 dealt before link, unaffected by 4");
        Check(Rules.BoundSkill(Seven,Eight,Eight,true,Seven,false)==third&&
              Rules.BoundSkill(Seven,Eight,Eight,true,Eight,false)==Eight,"only a winning star keeps reserved stack");
        Check(Rules.BoundSkill(Eight,Eight,Eight,true,0,false)==third&&
            Rules.BoundSkill(Eight,third,third,true,Seven)==Seven&&
            Rules.BoundSkill(Eight,third,Eight,false,Eight)==third&&Rules.BoundSkill(Seven,Eight,third,false,Seven)==Eight,
            "loss of buffs, re-deal, real rollback and actual star");
        Check(Rules.Presented(third,third,Eight,Eight)==Eight&&Rules.Presented(Eight,Eight,third,Eight)==third,
            "live star and rollback over reused banner");
        Check(Rules.TitleText("<b>醉睡浪浪·星</b>",normal,true)=="<b>"+normal+"</b>"&&
            Rules.TitleText(normal,Rules.Label(Eight),true)=="醉睡浪浪·星","bound star title rollback");
        int first=Rules.BoundSkill(third,Seven,third,false,0);
        Verify(first,true,"real S7 with normal dashboard cache");
        Verify(Rules.Presented(third,third,first,Seven),true,"live S7 with stale parent row");
        for(int frame=0;frame<120;frame++){
            // Same turn, no UI callback. The second action alone has been restored.
            int second=Rules.BoundSkill(Seven,third,Seven,false,Seven);
            Verify(second,false,"ReturnPreviousSkill with stale cache and flash");
            Verify(Rules.SlotSkill(Id,true,second,Seven),false,"overhead rollback");
            Verify(Rules.Presented(Seven,Seven,second,Seven),false,"previous viewer and cached green row");
            Verify(Rules.Presented(Seven,Seven,Seven,third),false,"viewer reports normal first");
            Verify(Rules.Decide(Seven,third,third,third,third,third),true,"explicit Before overrides stale normal row");
            Verify(Rules.Presented(Seven,third,0,0),false,"recycled icon reverted");
            Verify(Rules.Presented(third,Seven,0,0),false,"stale green icon");
            Verify(first,true,"first action stays green");
        }
        Verify(Rules.BoundSkill(Seven,0,third,false,0),false,"sin fallback");
        Verify(Rules.Presented(third,third,Seven,Seven),true,"next genuine cast after reuse");
    }
    static void Continuity(){
        var round=new RoundKey((IntPtr)10,(IntPtr)11,(IntPtr)12,101,2,3);
        var key=new ActionKey((IntPtr)7,71,(IntPtr)8,(IntPtr)9,91);
        foreach(int id in new[]{Seven,Eight}){
            var v=new Visual(round,key,(IntPtr)13,id);
            Check(v.Matches(round,key)&&v.Allows(11,0,false)&&v.Choose(0,0,Rules.Third)==id,"selected");
            Check(!v.Allows(0,12,false)&&!v.Allows(14,0,false),"no carry without a commit");
            v.Commit();
            Check(v.Allows(11,0,true)&&v.state==VisualState.Committed,"freeze before native phase write");
            foreach(var (phase,prev) in new[]{(12,11),(0,12),(13,12),(0,13),(14,13)}){
                Check(v.Allows(phase,prev,false)&&v.Choose(0,0,Rules.Third)==id,"handover through WAIT and queued "+phase);
                Check(!v.Matches(round with {battle=(IntPtr)22},key)&&!v.Matches(round with {wave=3},key)&&
                    !v.Matches(round with {round=4},key)&&!v.Matches(round with {owner=(IntPtr)13},key)&&
                    !v.Matches(round,key with {actionId=72})&&!v.Matches(round,key with {slotId=92})&&
                    !v.Matches(round,key with {sin=(IntPtr)77}),"full snapshot identity");
            }
            Check(!v.Allows(0,11,false)&&!v.Allows(15,13,false),"unrelated wait and turn end");
            v.Resolve(id);
            Check(v.state==VisualState.Resolved&&v.Choose(0,0,Rules.Third)==id,"resolved survives consumed stacks and done flags");
            v.Resolve(id,true);
            Check(v.state==VisualState.Presenting,"presenting");
            v.End();Check(v.state==VisualState.VisualEnded,"visual end");
            foreach(bool rollback in new[]{true,false}){
                var invalid=new Visual(round,key,(IntPtr)10,id);
                invalid.Commit();invalid.Cancel(rollback);invalid.Commit();invalid.Resolve(id,true);
                Check(!invalid.Matches(round,key)&&!invalid.Allows(14,0,false)&&invalid.Choose(id,id,Rules.Third)==Rules.Third,
                    rollback?"real rollback cannot re-arm":"inline cancellation cannot re-arm");
            }
        }
        Check(!Rules.Reverted(IntPtr.Zero,(IntPtr)3,IntPtr.Zero,(IntPtr)3)&&
               Rules.Reverted((IntPtr)3,(IntPtr)5,IntPtr.Zero,(IntPtr)3)&&
               Rules.Reverted(IntPtr.Zero,(IntPtr)5,IntPtr.Zero,(IntPtr)3),"no-op versus real skill return");
        int spentRow=Rules.Actual(Eight,false,false,false);
        var star=new Visual(round,key,(IntPtr)6,Eight);star.Commit();star.Resolve(Rules.Third);
        Check(spentRow==Rules.Third&&star.Choose(Eight,Rules.Third,spentRow)==Eight,"Before S8 outranks stale normal viewer without awakening");
        Check(star.Choose(Rules.Third,Eight,Eight)==Rules.Third,"Before S3 forces immediate demotion");
        Check(Rules.Decide(0,Eight,Seven,Rules.Third,Rules.Third,Rules.Third)==Eight&&
            Rules.Decide(0,0,Seven,Eight,Rules.Third,Rules.Third)==Seven,"viewer and log priority");
        foreach(var (form,name) in new[]{(Form.Intro,"真-真镇终斩"),(Form.Combo,"真镇终斩"),(Form.Dash,"醉睡浪浪")}){
            int calls=0;
            Form Query(int actor){calls++;return form;}
            var action=new Visual(round,key,(IntPtr)3,Seven);
            action.Reserve(17,true,Query);action.Reserve(17,true,Query);action.Commit();
            Check(calls==1,"one reservation per actor round and action");
            calls=0;
            for(int frame=0;frame<20;frame++){
                action.Reserve(17,false,Query);
                action.Remember(17,Form.Unknown);
                Check(Rules.Label(action.Choose(Seven,0,Rules.Third),action.form)==name,"clash title before Started");
            }
            var missing=new Visual(round,key,(IntPtr)3,Seven);missing.Commit();missing.Reserve(17,false,Query);
            Check(calls==0&&missing.form==Form.Unknown,"zero PlannedBranch calls during clash");
            action.Remember(17,Form.Dash);Check(action.form==Form.Dash,"started cast takes priority");
        }
    }
    static void InlineText(){
        const string mark="<sprite name=Hoegwangbanjo><link=Hoegwangbanjo>印记</link>";
        const string exact="<sprite name=StudySignSinclair><link=Hoegwangbanjo>印记</link>";
        Check(Rules.Inline(mark,Id,out _)==exact&&Rules.Inline(exact,Id,out _)==exact,"mark preserves link");
        foreach(var id in new[]{-1,0,11009,400013})
            Check(Rules.Inline(mark,id,out _)==mark,"unknown or another identity");
        foreach(var tag in new[]{"<sprite name=Hoegwangbanjo><link=SipOfAlcoholAlly>错误</link>",
            "<sprite name=SamjaeGeombeop><link=SamjaeGeombeop>共享</link>",
            "<sprite name=DrunkAwakening><link=DrunkAwakening>敌人</link>",
            "<noparse>"+mark+"</noparse>","<link=other>"+mark+"</link>",
            "<sprite name=Hoegwangbanjo name=SipOfAlcoholAlly>","<sprite name=SipOfAlcoholJin><link=Hoegwangbanjo>"})
            Check(Rules.Inline(tag,Id,out _)==tag,"isolated "+tag);
        const string foe="<sprite name='SipOfAlcoholJin'><link=SipOfAlcoholJin>小酌（真）</link>";
        const string friend="<sprite  name = 'SipOfAlcoholJin' tint=1> <color=#f8c200><u> <link = \u0022SipOfAlcoholAlly\u0022>本影</link></u></color>";
        const string heart="<sprite name=DrunkAwakeningAlly><link = 'DrunkAwakeningAlly'>心</link>";
        const string enemyHeart="<sprite name=DrunkAwakeningAlly><link=DrunkAwakening>心</link>";
        string raw=foe+friend+enemyHeart+heart+foe+friend;
        string replaced=friend.Replace("SipOfAlcoholJin","LimitedAwakenSinclair");
        string expected=foe+replaced+enemyHeart+heart.Replace("name=DrunkAwakeningAlly","name=WillAwakenSinclair")+foe+replaced;
        string rewritten=Rules.Inline(raw,Id,out bool missing);
        Check(!missing&&rewritten==expected&&Rules.Inline(rewritten,Id,out _)==rewritten,"per-tag pairing, untouched markup and idempotence");
        Check(Rules.Inline(raw,400013,out _)==raw&&Rules.Inline(raw,0,out _)==raw,"known enemy and unknown owner");
        const string jin="<sprite name=\u0022SipOfAlcoholJin\u0022>";
        const string wine="<sprite name=DrunkAwakeningAlly>";
        Check(Rules.Inline(jin,Id,out missing)==jin&&missing&&Rules.Inline(wine,0,out _)==wine&&
            Rules.Inline(wine,Id,out _)=="<sprite name=WillAwakenSinclair>","no-link fallback levels");
        foreach(string ally in new[]{"本影 禁制解除","小酌（真）","[SipOfAlcoholAlly]"})
            Check(Rules.Inline(jin+ally,Id,out _)==jin.Replace("SipOfAlcoholJin","LimitedAwakenSinclair")+ally,"local semantics "+ally);
        foreach(string gap in new[]{"正文","<b>","<sprite=1>","<link=X>","<noparse>","<color=#fff>文字"})
            Check(Rules.Inline(jin+gap+"<link=SipOfAlcoholAlly>",Id,out _)==jin+gap+"<link=SipOfAlcoholAlly>","do not cross "+gap);
        Check(Rules.Inline("<noparse>"+raw+"</noparse>"+raw,Id,out _)=="<noparse>"+raw+"</noparse>"+expected,"noparse region");
        Check(Lease.Restore(1,1,expected,expected)&&!Lease.Restore(1,2,expected,expected)&&
            !Lease.Restore(1,1,"other language",expected),"language change and unload restore only current applied text");
    }
    sealed class FakeStatus:IStatusRow<string>{
        public IntPtr Address{get;set;}
        public string Key{get;set;}
        public string Icon{get;set;}
        public string Sprite{get;set;}
    }
    static void StaticIcons(){
        const string heart="DrunkAwakeningAlly",sip="SipOfAlcoholAlly",mark="Hoegwangbanjo";
        var ids=new[]{heart,sip,mark,"SipOfAlcoholJin","DrunkAwakening","SamjaeGeombeop","unknown"};
        int serial=0;
        FakeStatus New(string k)=>new(){Key=k,Address=(IntPtr)(++serial),Icon="base/"+k,Sprite=k==mark?null:"old/"+k};
        var table=ids.ToDictionary(k=>k,New);
        bool Original(FakeStatus r)=>r.Icon=="base/"+r.Key&&r.Sprite==(r.Key==mark?null:"old/"+r.Key);
        bool Applied(FakeStatus r){
            string expected=Rules.StatusIcon(Id,r.Key);
            return expected!=null&&r.Icon==expected&&r.Sprite=="png/"+expected;
        }
        int clears=0,loads=0;
        string log="";
        var rows=new StatusRows<string>((a,b)=>a==b,()=>log+="U",()=>{clears++;log+="C";},e=>throw e);
        bool missing=true;
        string Load(string key){
            loads++;
            return missing&&key=="StudySignSinclair"?null:"png/"+key;
        }
        void Sync(int host,int list,bool init=false)=>rows.Sync((IntPtr)host,(IntPtr)list,init,k=>table[k],Load);
        Sync(0,0);Sync(1,0,true);
        Check(loads==0&&clears==0,"not ready");
        Sync(1,2);
        Check(loads==3&&clears==1&&rows.Count==2&&Original(table[mark])&&Applied(table[heart])&&Applied(table[sip]),"missing PNG preserves both originals");
        missing=false;Sync(1,2);Sync(1,2,true);Sync(1,2,true);
        Check(clears==2&&rows.Count==3&&Applied(table[mark]),"idempotent Init, later ready");
        var previous=table[heart];
        table[heart]=New(heart);
        log="";Sync(1,3);
        Check(log=="UC"&&clears==3&&Original(previous)&&ids.Take(3).All(k=>Applied(table[k])),"same host new list, surviving rows unchanged");
        var prior=table[sip];
        table[sip]=New(sip);Sync(2,4,true);
        Check(Original(prior)&&Applied(table[sip])&&clears==4,"new table");
        log="";rows.Stop();
        Check(log=="UC"&&rows.Count==0&&clears==5&&table.Values.All(Original),"language switch restores including null");
        rows.Stop();Check(clears==5,"no empty flush");
        Sync(2,4);table[heart].Icon="external";table[sip].Sprite="different";
        Sync(2,4);Check(clears==6,"external values not overwritten");
        rows.Stop();
        Check(clears==7&&table[heart].Icon=="external"&&table[heart].Sprite=="old/"+heart&&
            table[sip].Sprite=="different"&&table[sip].Icon=="base/"+sip&&Original(table[mark]),"unload returns only owned fields");
        Check(ids.Skip(3).All(k=>Original(table[k])),"enemy, shared and unknown untouched");
        table[heart]=table["DrunkAwakening"];Sync(3,5);
        Check(rows.Count==2&&Original(table[heart]),"wrong GetData identity");
        table[mark].Address=(IntPtr)991;
        rows.Stop();
        Check(Applied(table[mark]),"never restore into another object at teardown");
    }
    static void AttackCleanup(){
        foreach(int skill in new[]{A,A+1,Rules.Third,Seven,Eight}){
            Check(Rules.Tier(skill)>0&&Rules.Icon(skill)>0,"attack painted");
            var old=new Generation(default);
            var next=new Generation(default);
            foreach(string layer in new[]{"frame","glow","badge","tint","art"}){
                Check(old.ReleaseOverride(old,true,true,true)==OverrideChange.Restore,"native baseline "+layer);
                Check(old.ReleaseOverride(old,false,true,true)==OverrideChange.Detach&&
                    old.ReleaseOverride(old,true,false,true)==OverrideChange.Detach,"no stale attack prior "+layer);
                Check(old.ReleaseOverride(old,true,true,false)==OverrideChange.Keep&&
                    old.ReleaseOverride(next,true,true,true)==OverrideChange.Keep,"external override or rebind "+layer);
            }
            old.Retire();
            Check(old.ReleaseOverride(old,true,true,true)==OverrideChange.Keep&&!old.Owns(next,true,true),"retired generation cannot write");
            Check(Rules.Tier(1101804)==0&&Rules.Icon(1101804)==0&&Rules.GuardArt("1101804_4")&&
                !Rules.Drawable(1101804,false,true,false,false)&&!Rules.Drawable(skill,false,false,false,false),"native defense and 4th evade");
        }
    }
    static void Reuse(){
        var stamp=new Fingerprint((IntPtr)1,(IntPtr)2,100,(IntPtr)3,0,IntPtr.Zero,(IntPtr)4,11,21,(IntPtr)5,A+1,false);
        var old=new Generation(stamp);
        string color="red";
        Check(old.Owns(old,true,color=="red")&&!old.Owns(old,false,true),"restore only same generation and resource");
        foreach(var (ego,normal,model,skill) in new[]{(true,true,false,A+1),(false,false,true,A+1),
                (false,true,true,A+1),(false,false,false,A+3),(false,true,false,A+1)}){
            old.Retire();
            var now=new Generation(stamp with {isEgo=ego,skill=skill,option=normal?0:1,ego=model?(IntPtr)10:IntPtr.Zero});
            if(old.Owns(now,true,color=="red"))color="green";
            Check(color=="red"&&now.id>old.id,"S2 to wrath EGO, corrosion, overclock, defense and S2");
            Check(Rules.Drawable(skill,ego,normal,model,false)==(!ego&&normal&&!model&&skill==A+1),"reject alternate forms");
            old=now;
        }
        var next=new Generation(stamp with {actionId=12});
        Check(!old.Owns(next,true,true)&&!old.Owns(new Generation(stamp),true,true)&&
            !Rules.Drawable(A+1,false,true,false,true)&&!Rules.Drawable(40001303,false,true,false,false),
            "same skill, same sprite and color, different action or outer bind");
        Check(Rules.Gold(248f/255,194f/255,0)&&!Rules.Gold(1,1,1)&&
            Rules.Tone(.5f,.5f,.5f,true,true,false,true)==FrameTone.Native,"STARTACTION gold and ENDACTION half grey");
    }
    static void Smoke(){
        bool Match(int owner=Id,int id=Eight,int effect=9,bool active=true,bool bound=true,bool marked=true)=>
            Rules.SmokeScope(owner,id,effect,active,bound,marked);
        Check(Match()&&!Match(id:Seven,effect:6)&&!Match(effect:6)&&!Match(id:Seven)&&!Match(id:Rules.Third),
            "only S8 night drifter, never S7 white flash or demoted third");
        Check(!Match(owner:10414)&&!Match(owner:400013)&&!Match(active:false)&&!Match(bound:false)&&!Match(marked:false),
            "hidden, foreign, unbound or missing 7");
        var blue=(r:.41195f,g:.82704f,b:1f,a:.62f);
        Check(Rules.SmokeBlue(blue.r,blue.g,blue.b)&&!Rules.SmokeBlue(1,1,1)&&!Rules.SmokeBlue(.1f,.9f,.3f),
            "only authored blue source");
        var green=Rules.SmokeTint(blue.b,blue.a,.2f,.8f,.4f);
        Check(green.g==1&&green.r==.25f&&green.b==.5f&&green.a==blue.a*.55f,"frame hue, original peak and 45% alpha reduction");
        var bright=Rules.SmokeTint(2f,0,.2f,.8f,.4f);
        Check(bright.g==2&&bright.a==0,"no HDR clipping or fade override");
        Check(Rules.SmokeParticle(105,211,255,105,210,255)&&!Rules.SmokeParticle(255,255,255,105,211,255),
            "live particle conversion tolerates byte rounding without claiming white");
        Check(Rules.ParticleAlpha(255,255,140)==140&&Rules.ParticleAlpha(140,140,255)==255&&
              Rules.ParticleAlpha(42,140,255)==42,"particle apply, exact restoration, foreign alpha");
        var current=green;
        void Restore(){
            if(Rules.SmokeOwns(current.r,current.g,current.b,green.r,green.g,green.b))
                current=(blue.r,blue.g,blue.b,Rules.RestoreAlpha(current.a,green.a,blue.a));
        }
        foreach(bool restore in new[]{false,true}){
            var owner=new Generation(default(Fingerprint) with {host=(IntPtr)71});
            int released=0;
            byte particleAlpha=140;
            current=green;
            void Release(IntPtr key){
                Check(owner.current&&key==(IntPtr)71,"ReleaseBinding must release live owner");
                ++released;
                Restore();
                particleAlpha=Rules.ParticleAlpha(particleAlpha,140,255);
            }
            // Non-restoring Retire drains early. Both paths end in the finally drain.
            if(!restore)owner.Retire(Release);
            owner.Retire(Release);
            Check(!owner.current&&released==1&&current==blue&&particleAlpha==255,
                "ReleaseBinding / Retire returned emitter and live particles exactly once");
        }
        current=green;
        current.a=.18f;
        if(!Match(owner:10414))Restore();
        Check(current==(blue.r,blue.g,blue.b,.18f),"pool reuse restores RGB without undoing native fade");
        current=green;Restore();Restore();
        Check(current==blue,"unload restores original and is idempotent");
        current=(1f,1f,1f,.7f);Restore();
        Check(current==(1f,1f,1f,.7f),"external white override survives unload");
    }
    static void Test(string n){
        switch(n){
            case "T01":{
                Check(Rules.Chinese("LLC_zh-CN")&&!Rules.Chinese("en")&&!Rules.Chinese(null),"language");
                Check(Rules.Title+" "+Rules.Name==Rules.Full&&Rules.Full=="阿布拉克萨斯战车 辛克莱","name assembly");
                var old=new[]{"前旋斩","取","真镇终斩","醉影步","真-真镇终斩","醉睡浪浪"};
                var next=new[]{"纵斩","连斩","堑壕战特化交战枪术","醉影步","真-真镇终斩","醉睡浪浪·星"};
                for(int j=0;j<6;j++){
                    Check(Rules.Rename(A+j,old[j])==next[j]&&Rules.Rename(A+j,next[j])==next[j],"exact rename");
                    Check(Rules.Rename(A+j," "+old[j])==" "+old[j],"do not coerce");
                    Check(Rules.Rename(1041401+j,old[j])==old[j],"other identity");
                }
                break;
            }
            case "T02":{
                foreach(var p in Rules.Passives)
                    Check(Rules.PassiveId(p.id)&&Rules.PassiveTitle(p.id,"<b>"+p.next+"</b>")&&
                          Rules.PassiveTitle(p.id,p.oldName)&&!Rules.PassiveTitle(p.id,"其他被动"),"passive context");
                Check(!Rules.PassiveId(0)&&!Rules.PassiveId(1101803)&&!Rules.PassiveId(1041411),"reject unknown passive");
                Check(Rules.Passives.Select(p=>p.id).SequenceEqual(new[]{1101801,1101811,1101802,1101821}),"passive ids");
                Check(Rules.Passives.Select(p=>p.next).SequenceEqual(new[]{"长柄斧与手半剑","长柄斧与手半剑",
                    "若倾听自己的内在，并抓住那声音的表象的话…","空降特战部队-阿布拉克萨斯战车"}),"passive text");
                const string orig="[SamjaeGeombeop] 2×5% “取” 取得[真镇终斩] “醉睡浪浪” {0} <link=\"真镇终斩\">真镇终斩</link>";
                const string want="[SamjaeGeombeop] 2×5% “连斩” 取得[真镇终斩] “醉睡浪浪·星” {0} <link=\"真镇终斩\">堑壕战特化交战枪术</link>";
                Check(Rules.Passive(1101811,orig)==want&&Rules.Passive(1041411,orig)==orig,"preserve tokens");
                Check(Rules.Description(Seven,want)==want&&Rules.Description(Eight,orig)==want,"repeat load");
                Check(Rules.Description(A,"真-真镇终斩")=="真-真镇终斩","longest match");
                break;
            }
            case "T03":{
                int host=Rules.DetailBinding(Id,Seven,true,false);
                Check(host==Id&&Rules.DetailBinding(400013,Seven,true,false)<0&&
                    Rules.DetailBinding(Id,40001303,true,false)<0&&Rules.DetailBinding(Id,Seven,false,false)<0&&
                    Rules.DetailBinding(Id,Seven,true,true)<0,"bound visible host only");
                InlineText();StaticIcons();
                foreach(var (key,oldName,next,icon) in new[]{
                    ("DrunkAwakeningAlly","精神觉醒[醉意]","心-某个辛克莱","WillAwakenSinclair"),
                    ("SipOfAlcoholAlly","小酌（真）","本影 禁制解除","LimitedAwakenSinclair"),
                    ("SamjaeGeombeop","浪浪剑法","长柄斧与手半剑",null),
                    ("Hoegwangbanjo","浪浪","印记-未来显现","StudySignSinclair"),
                    ("Paju","把酒","把酒",null)}){
                    Check(Rules.StatusText(Id,key,oldName)==next&&Rules.StatusIcon(Id,key)==icon,key);
                    if(key!="Paju")Check(Rules.StatusKey(key)==key&&Rules.StatusKey(oldName)==key&&Rules.StatusKey(next)==key,"tooltip alias");
                    if(icon!=null){
                        var row=(IntPtr)91;
                        Check(Rules.BarOwns(Id,key,Rules.StatusKey(key),row,row)&&Rules.StatusIcon(Id,key)==icon,
                            "hover exact data before isPointing, independent of importance level");
                        Check(!Rules.BarOwns(400013,key,key,row,row)&&!Rules.BarOwns(10414,key,key,row,row)&&
                              !Rules.BarOwns(Id,key,key,row,(IntPtr)92)&&!Rules.BarOwns(Id,key,key,IntPtr.Zero,IntPtr.Zero)&&
                              !Rules.BarOwns(Id,key,Rules.StatusKey("SipOfAlcoholJin",next),row,row)&&
                              !Rules.BarOwns(Id,key,Rules.StatusKey("DrunkAwakening",next),row,row),
                            "reject enemy, recycled popup, foreign bar and missing data");
                        foreach(var title in new[]{key,oldName,next,"<color=white>"+next+"</color>"}){
                            string resolved=Rules.StatusKey(null,title);
                            Check(resolved==key&&Rules.StatusIcon(Id,resolved)==icon,"battle title and icon");
                            Check(Rules.StatusIcon(400013,resolved)==null&&Rules.StatusIcon(10414,resolved)==null,"other title owner");
                        }
                    }
                    Check(Rules.StatusText(Id,key,"第三方")=="第三方","foreign text");
                    foreach(int other in new[]{0,10414,11009,400013})
                        Check(Rules.StatusText(other,key,oldName)==oldName&&Rules.StatusIcon(other,key)==null,"shared keyword");
                }
                Check(Rules.StatusText(Id,"Hoegwangbanjo","醉睡浪浪 [醉睡浪浪]",true)=="醉睡浪浪·星 [醉睡浪浪]","star");
                Check(Rules.StatusText(Id,"SipOfAlcoholAlly","醉睡浪浪",true)=="醉睡浪浪","star description only on Hoegwangbanjo");
                Check(Rules.Description(Seven,"小酌（真） 「浪浪」 [SipOfAlcoholAlly]")=="本影 禁制解除 「印记-未来显现」 [SipOfAlcoholAlly]","status references");
                Check(Rules.StatusKey("SipOfAlcoholAlly","印记-未来显现")=="SipOfAlcoholAlly"&&
                      Rules.StatusKey("Hoegwangbanjo","本影 禁制解除")=="Hoegwangbanjo"&&
                      Rules.StatusKey("SipOfAlcoholJin","本影 禁制解除")==null&&
                      Rules.StatusKey("<link=\"SipOfAlcoholJin\">小酌（真）</link>","本影 禁制解除")==null&&
                      Rules.StatusKey("DrunkAwakening","心-某个辛克莱")==null,"keyword beats recycled title");
                break;
            }
            case "T04":{
                foreach(var (clip,name,icon) in new[]{
                    ("Sinclair_11018_First_943_A","真-真镇终斩",40001304),
                    ("Sinclair_Future_S4_Timeline_1","真镇终斩",40001304),
                    ("Sinclair_Future_S5_Timeline_1","醉睡浪浪",40001305)}){
                    foreach(string suffix in new[]{"","(Clone)"}){
                        Form f=Rules.Branch(clip+suffix,true,true,true);
                        int reads=0;
                        string Query(int actor){reads++;return actor==-12?clip+suffix:null;}
                        var ordered=new List<Rules.CommandSlot>{
                            new((IntPtr)2,9,true),
                            new((IntPtr)3,8,true)};
                        var projected=new Dictionary<IntPtr,int>();
                        bool free=Rules.Project(ordered,projected,1,true,1,1);
                        foreach(int slot in new[]{1,2,3}){
                            int card=slot==1?Eight:Rules.Third;
                            int id=Rules.BoundSkill(card,card,card,true,projected.GetValueOrDefault((IntPtr)slot),free);
                            var plan=Rules.Planned(id,-12,Query);
                            Check(plan==(id==Seven?f:Form.Unknown)&&
                                Rules.Label(id,plan)==(slot==2?name:"堑壕战特化交战枪术")&&
                                Rules.Icon(id,plan)==(slot==2?icon:40001303),"preview label and icon isolation");
                        }
                        Check(reads==1&&Rules.Planned(Seven,0,Query)==Form.Unknown&&reads==1&&
                            Rules.Planned(Seven,-12,null)==Form.Unknown&&Rules.Planned(Seven,-12,_=>null)==Form.Unknown&&
                            Rules.Planned(Seven,-12,_=>throw new InvalidOperationException())==Form.Unknown,
                            "only selected S7 queries, missing or throwing old plugin falls back");
                        Check(f!=Form.Unknown&&Rules.Label(Seven,f)==name&&Rules.Icon(Seven,f)==icon,"linked choice");
                        Check(Rules.Presented(A+2,A+2,Seven,Seven)==Seven&&
                              Rules.Presented(A+2,Seven,Seven,Seven)==Seven,"verified transformed parent");
                        Check(Rules.TitleText("<color=red>堑壕战特化交战枪术</color>",name)=="<color=red>"+name+"</color>"&&
                            Rules.TitleText("真-真镇终斩",name)==name&&Rules.TitleText(name,name)==name,"pooled name or rich text");
                        Check(Rules.HasTitle("<color=red>"+name+"</color>",name)&&!Rules.HasTitle("???",name),"confirmed banner text");
                        Check(Rules.Label(Eight,f)=="醉睡浪浪·星"&&Rules.Icon(Eight,f)==40001305,"separate star");
                    }
                }
                break;
            }
            case "T05":{
                const string dash="Sinclair_Future_S5_Timeline_1";
                ThirdChain();
                Check(Rules.Presented(A+2,A+2,Seven,0)==A+2&&
                    Rules.Presented(A+2,A+2,0,Seven)==A+2&&
                    Rules.Presented(Eight,Seven,Seven,Seven)==Seven&&
                    Rules.Presented(1041403,Seven,0,Seven)==1041403,"stale caches and foreign skill");
                Check(Rules.TitleText("醉睡浪浪·星","真镇终斩")=="醉睡浪浪·星"&&
                    Rules.TitleText("???","真-真镇终斩")=="???"&&Rules.TitleText("说明 真镇终斩","醉睡浪浪")=="说明 真镇终斩","preserve unrelated text");
                foreach(var f in new[]{Rules.Branch(dash,false,true,true),Rules.Branch(dash,true,false,true),
                    Rules.Branch(dash,true,true,false),Rules.Branch(null,true,true,true),Rules.Branch(dash+"0",true,true,true)})
                    Check(f==Form.Unknown&&Rules.Label(Seven,f)=="真-真镇终斩"&&Rules.Icon(Seven,f)==40001304,"stale selection");
                break;
            }
            case "T06":{
                Smoke();
                Check(!Rules.SplitBadge(false,true)&&!Rules.SplitBadge(true,true)&&
                      Rules.SplitBadge(true,false)&&!Rules.SplitBadge(false,false),"composite or split badge");
                Check(Rules.BrightTitle(true,false)&&!Rules.BrightTitle(true,true)&&!Rules.BrightTitle(false,false),
                    "unit name uses attribute color, battle and frames use frame color");
                Check(Enumerable.Range(A,6).Select(Rules.Tier).SequenceEqual(new[]{1,2,3,0,3,3}),"native tiers");
                Check(Enumerable.Range(-1,6).Select(Rules.TabSkill).SequenceEqual(new[]{0,A,A+1,A+2,0,0}),"three offensive tabs");
                Check(Rules.SlotSkill(Id,true,Seven,A+2)==Seven&&Rules.SlotSkill(Id,true,0,A+1)==A+1,"live slot and pending choice");
                Check(Rules.SlotSkill(Id,false,A,0)==0&&Rules.SlotSkill(10414,true,A,0)==0&&
                    Rules.SlotSkill(Id,true,1041401,A)==0&&Rules.SlotSkill(Id,true,A+3,A)==0,"hidden, other, evade");
                Check(!Rules.SameSkill(Seven,A+2)&&!Rules.SameSkill(A+2,Seven)&&
                      !Rules.SameSkill(Seven,1041403)&&Rules.SameSkill(Seven,Seven),"pooled icon");
                Check(Rules.Tone(1,1,1,true,false,false)==FrameTone.Active&&
                      Rules.Tone(.9f,.1f,.1f,true,false,false)==FrameTone.Active,"active slash and frame");
                for(int tick=0;tick<120;tick++){
                    foreach(var (r,g,b) in new[]{(.04f,.34f,.98f),(.18f,.78f,.11f),(1.1f,.32f,.08f),
                        (.075f,.09f,.3f),(.05f,.12f,.85f+tick*.001f),(.01f,.01f,.07f)}){
                        Check(Rules.Tone(r,g,b,false,false,false,true)==FrameTone.Active&&
                              Rules.Tone(r,g,b,false,false,true,true)==FrameTone.Active&&
                              Rules.Tone(r,g,b,false,true,false,true)==FrameTone.Dim,
                            "linked highlighted dashboard protects target hue, end still dims");
                    }
                    Check(Rules.Tone(.5f,.5f,.5f,false,false,false,true)==FrameTone.Native&&
                          Rules.Tone(.36f,.38f,.35f,false,true,true,true)==FrameTone.Native&&
                          Rules.Tone(1,1,1,true,false,true,true)==FrameTone.Native&&
                          Rules.Tone(.09f,.085f,.08f,false,false,false,true)==FrameTone.Native,
                        "native grey and low-saturation dark state preserved");
                    Check(Rules.Tone(.5f,.5f,.5f,true,true,false)==FrameTone.Native&&
                          Rules.Tone(.36f,.38f,.35f,true,false,false)==FrameTone.Native,
                          "never repaint native end-action grey or low saturation");
                    Check(Rules.Tone(.18f,.04f,.1f,false,false,false)==FrameTone.Native&&
                          Rules.Tone(1,1,1,true,false,true)==FrameTone.Native,"state tint and HSV take priority");
                    Check(Rules.Tone(1,1,1,true,true,false)==FrameTone.Dim&&
                          Rules.Tone(.9f,.1f,.1f,true,true,false)==FrameTone.Dim,"unlisted badge and rim follow used icon");
                }
                Check(Rules.Tone(.1f,.2f,.9f,true,false,false)==FrameTone.Active&&
                      Rules.Tone(1,1,1,true,false,false)==FrameTone.Active,"new action restores palette and white slash");
                foreach(int id in new[]{A-1,Eight+1,1041401,40001301})Check(!Rules.Skill(id)&&Rules.Tier(id)==0,"id scope");
                break;
            }
            case "T07":{
                Check(Enumerable.Range(A,6).Select(i=>Rules.Icon(i)).SequenceEqual(
                    new[]{40001301,40001302,40001303,0,40001304,40001305}),"mapped assets");
                Check(Rules.GuardArt("1101804")&&Rules.GuardArt("1101804_4")&&!Rules.GuardArt("1101804_40"),"evade");
                Check(Rules.Icon(1041401)==0&&Rules.Icon(1101804,Form.Dash)==0,"no override");
                break;
            }
            case "T08":{
                Check(Enumerable.Range(0,6).Count(i=>Rules.PreviewCoin(Eight,i))==3&&
                    !Rules.PreviewCoin(Rules.Third,0)&&Rules.PreviewCoin(Seven,0),"three native green S8 faces only");
                for(int i=0;i<6;i++)Check(Rules.Green(A+i)==(i>=4),"green gate");
                foreach(int i in Enumerable.Range(-1,8))Check(Rules.CoinFace(i)==(i>=0&&i<6?i:-1),"preserve coin face");
                Check(!Rules.Green(1041405)&&!Rules.Green(1101807),"coin bleed");
                break;
            }
            case "T09":{
                Reuse();AttackCleanup();
                Check(Lease.Own("ours","ours")&&!Lease.Own("changed","ours"),"pooled ownership");
                break;
            }
            case "T10":{
                SkinPreviews();
                break;
            }
            case "T11":{
                CutIns();
                foreach(var root in new[]{"11018_normal","11018_gacksung"}){
                    Check(CardRules.NativeCut(root),"native full portrait");
                    foreach(var suffix in new[]{"_info","_profile","_profile_support_personality","_support","(Clone)"})
                        Check(!CardRules.NativeCut(root+suffix),"only full portrait");
                }
                break;
            }
            case "T12":{
                for(int id=1041400;id<=1041421;id++)
                    Check(Rules.Icon(id)==0&&Rules.Label(id)==null&&Rules.Tier(id)==0&&!Rules.Green(id),"Bari");
                Check(Rules.Status.Count==4&&!Rules.Status.ContainsKey("Paju"),"protected keyword");
                break;
            }
            case "T13":{
                foreach(bool scope in new[]{true,false})
                foreach(int skin in new[]{Id,11001,0})
                foreach(string source in new[]{"11018","11018_normal","11018_","11018(Clone)",null})
                    Check((CardRules.SkinPreview(source,skin,scope)=="Default")==
                        (scope&&skin==Id&&source=="11018"),"dedicated SD only");
                foreach(bool player in new[]{true,false})
                foreach(int origin in new[]{Id,11001})
                foreach(int appearance in new[]{Id,11001})
                foreach(int voice in new[]{Id,11001}){
                    Check(CardRules.Eligible(true,player,appearance)==(player&&appearance==Id),"appearance cut");
                    Check(Battle225.Speak(voice,player,false)==(player&&voice==Id),"voice decision");
                    Check(Battle225.Body(origin,appearance,origin!=appearance,false)==(origin==Id&&appearance==Id),"body");
                }
                break;
            }
            case "T14":{
                string[] keys={"40001301","40001302","40001303","FutureEvade","40001304","40001305"};
                for(int i=0;i<keys.Length;i++){
                    var id=A+i;
                    Check(Rules.FieldArt(id)==keys[i],"field art");
                    foreach(int next in new[]{A,Seven,Eight,A+2,0,1100101})
                        Check(Rules.FieldBound(id,next,id)==(id==next)&&Rules.FieldBound(id,id,next)==(id==next),"stale binding");
                }
                Check(Rules.FieldArt(1100101)==null&&Rules.Tier(A+3)==0,"foreign and native defense");
                Check(Rules.Display225(Id,"醉手夜客 辛克莱")==Rules.Full&&Rules.Display225(11001,"醉手夜客")=="醉手夜客","bound name");
                break;
            }
            case "T15":{
                for(int flags=0;flags<16;flags++){
                    bool set(int bit)=>(flags&bit)!=0;
                    Check(Battle225.Scenario(set(1),set(2),set(4),set(8))==((flags&3)==3&&(flags&12)!=0),"mode flags");
                }
                var swap=new CutSwap<int>();var m=new MaterialSample();
                Check(swap.Apply(m,12,.96f),"before capture");
                var prepared=(m.Texture,m.Offset,m.CloseUp);
                m.Texture="foreign";m.Offset=8;m.CloseUp=.51f;
                swap.Restore();Check(m.Texture=="foreign"&&m.Offset==8&&m.CloseUp==.51f,"other viewer");
                (m.Texture,m.Offset,m.CloseUp)=prepared;
                Check(m.Texture=="11018_normal"&&m.Offset==12&&m.CloseUp==.96f,"native snapshot");
                break;
            }
            case "T20":{
                foreach(var (branch,form,label,icon) in new[]{
                    ("Sinclair_Future_S7_943A_Field",Form.Intro,"真-真镇终斩","40001304"),
                    ("Sinclair_Future_S4_Timeline_1",Form.Combo,"真镇终斩","40001304"),
                    ("Sinclair_Future_S5_Timeline_1",Form.Dash,"醉睡浪浪","40001305")}){
                    var result=Rules.Planned(Rules.S7,7,_=>branch+"(Clone)");
                    Check(result==form&&Rules.Label(Rules.S7,result)==label&&Rules.FieldArt(Rules.S7,result)==icon,"field preview");
                    Check(Rules.Branch(branch,true,true,true)==result&&Rules.FieldArt(Rules.S8,result)=="40001305","field cast");
                }
                break;
            }
            case "T16":case "T17":case "T18":case "T19":
                Frames.Transition(int.Parse(n.Substring(1)));break;
            default:throw new ArgumentOutOfRangeException(nameof(n));
        }
    }
    public static int Main(string[] args){
        if(args.Length==0)return 2;
        foreach(var n in args){Test(n);Console.WriteLine("PASS "+n);}
        return 0;
    }
}
