using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace CertainSinclair.UI220 {
    // Compiled privately into each plugin. No shared mutable state between modules.
    internal enum Form { Unknown, Intro, Combo, Dash }
    internal enum FrameTone { Native, Active, Dim }
    internal static class Rules {
        internal const int Identity=11018, Third=1101803, S7=1101805, S8=1101806;
        internal const string Title="阿布拉克萨斯战车", Name="辛克莱", Full="阿布拉克萨斯战车 辛克莱";
        internal static readonly string[] Before={"前旋斩","取","真镇终斩","醉影步","真-真镇终斩","醉睡浪浪"};
        internal static readonly string[] After={"纵斩","连斩","堑壕战特化交战枪术","醉影步","真-真镇终斩","醉睡浪浪·星"};
        internal static readonly (int id,string oldName,string next)[] Passives={
            (1101801,"醉手的教导","长柄斧与手半剑"),(1101811,"醉手的教导","长柄斧与手半剑"),
            (1101802,"于这浓烈的陈年浊酒之中…会有澄明的真髓浮现吧。","若倾听自己的内在，并抓住那声音的表象的话…"),
            (1101821,"烂醉修行","空降特战部队-阿布拉克萨斯战车")
        };
        internal static readonly Dictionary<string,(string oldName,string next,string icon)> Status=new(StringComparer.Ordinal){
            ["DrunkAwakeningAlly"]=("精神觉醒[醉意]","心-某个辛克莱","WillAwakenSinclair"),
            ["SipOfAlcoholAlly"]=("小酌（真）","本影 禁制解除","LimitedAwakenSinclair"),
            ["SamjaeGeombeop"]=("浪浪剑法","长柄斧与手半剑",null),
            ["Hoegwangbanjo"]=("浪浪","印记-未来显现","StudySignSinclair")
        };
        internal static bool Chinese(string lang)=>string.Equals(lang,"LLC_zh-CN",StringComparison.OrdinalIgnoreCase);
        internal static bool Skill(int id)=>id>=1101801 && id<=S8;
        // SetPersonalitySkillData maps indices 0..2 to tiers 1..3. Index 3 is defense.
        internal static int TabSkill(int index)=>index is >=0 and <3?1101801+index:0;
        internal static bool Green(int id)=>id==S7 || id==S8;
        internal static bool ThirdFamily(int id)=>id==Third||Green(id);
        internal static int Remaining(int limit,int used)=>limit<0?1:Math.Max(0,limit-Math.Max(0,used));
        internal readonly struct CommandSlot {
            internal readonly IntPtr action;
            internal readonly int speed;
            internal readonly bool common,star,dealt;
            internal CommandSlot(IntPtr action,int speed,bool common=false,bool star=false,bool dealt=false){
                this.action=action;this.speed=speed;
                this.common=common;this.star=star||dealt;this.dealt=dealt;
            }
            // ActionListSorting.Compare returns 0 on ties. Sort the full input,
            // including non-candidates, for the same introsort partitions.
            internal static int Compare(CommandSlot a,CommandSlot b)=>b.speed.CompareTo(a.speed);
        }
        internal static int DuelSpeed(int current,int opponent,bool paired,bool reverse,bool defense,bool allowed)=>
            current<0?current:paired||reverse&&defense&&allowed?Math.Max(current,opponent):current;
        internal static bool Candidate(int id,bool linked,bool marked)=>linked&&(Green(id)||id==Third&&marked);
        // CheckTransform reserves the physical S8, including an unlinked card.
        // Only linked actions participate in the subsequent BeforeUse/EndSkill
        // sequence. Return the remaining availability for *all* unlinked stars.
        internal static bool Project(List<CommandSlot> ordered,Dictionary<IntPtr,int> result,
                                     int remaining,bool dealtStar,int awakening,int mark){
            result.Clear();
            if(ordered.Count>1)ordered.Sort(CommandSlot.Compare);
            foreach(var slot in ordered){
                if(slot.action==IntPtr.Zero||result.ContainsKey(slot.action))continue;
                int id=Third;
                if(awakening>=1){
                    if(slot.star&&mark>=1&&(slot.dealt||!dealtStar)){
                        id=S8;
                        dealtStar=true;
                        mark=0;
                    }else if(slot.common&&!slot.dealt&&remaining>0){
                        id=S7;
                        remaining--;
                    }
                    // Both use UseBuffAllStackOnEndAttack. S7 can give a mark
                    // once per battle, but cannot restore awakening. The sip
                    // conversion is a round-start passive, never a slot refill.
                    if(Green(id))awakening=0;
                }
                result[slot.action]=id;
            }
            return awakening>=1&&mark>=1;
        }
        internal static bool Selecting(int phase)=>phase is 10 or 11;
        internal static bool Transition(int phase,int prev)=>phase is 12 or 13||phase==0&&prev is 12 or 13;
        internal static bool Queued(int phase,bool committed)=>phase==14&&committed;
        internal static bool Reverted(IntPtr previous,IntPtr skill,IntPtr afterPrevious,IntPtr afterSkill)=>
            skill!=afterSkill||previous!=IntPtr.Zero&&previous!=afterPrevious;
        internal static bool Drawable(int id,bool isEgo,bool normal,bool egoModel,bool conflict)=>
            Tier(id)>0&&!isEgo&&normal&&!egoModel&&!conflict;
        internal static bool Gold(float r,float g,float b)=>
            Math.Abs(r-248f/255)<.006f&&Math.Abs(g-194f/255)<.006f&&Math.Abs(b)<.006f;
        internal static int Decide(int before,int viewer,int resolved,int committed,int selected,int row)=>
            before!=0?before:viewer!=0?viewer:resolved!=0?resolved:committed!=0?committed:selected!=0?selected:row;
        internal static int Actual(int id,bool awake,bool usedHere,bool presenting)=>
            id==S8&&!awake&&!usedHere&&!presenting?Third:id;
        // A slot owns its action. Its base sin and the UI cache can both lag a
        // ChangeSkill / ReturnPreviousSkill, in either direction.
        internal static int BoundSkill(int cached,int action,int sin,bool command,int selected,bool starReady=true){
            if(cached>0&&!ThirdFamily(cached))return cached;
            int id=action>0?action:sin>0?sin:cached;
            if(!command)return id;
            // A stale common marker cannot convert a physical star to S7.
            // Its own winning projection has already reserved the last stack.
            if(id==S8)return selected==S8||selected!=Third&&starReady?S8:Third;
            if(id!=Third)return id;
            if(selected==S8)return S8;
            return selected==S7?S7:Third;
        }
        // Fallback when a row has no matching projection, log or bound viewer.
        internal static int Presented(int data,int icon,int action,int viewer){
            int row=data>0?data:icon;
            if(!ThirdFamily(row))return row;
            if(icon>0&&!ThirdFamily(icon))return icon;
            if(action==Third||viewer==Third)return Third;
            if(action==S7&&viewer==S7)return S7;
            if(row==S8||action==S8&&viewer==S8)return S8;
            return data==Third||icon==Third?Third:row;
        }
        internal static int SlotSkill(int owner,bool visible,int action,int selected){
            if(owner!=Identity||!visible)return 0;
            int id=action>0?action:selected;
            return Skill(id)&&id!=1101804?id:0;
        }
        internal static bool SameSkill(int displayed,int cached)=>cached<=0||cached==displayed;
        internal static bool SmokeScope(int owner,int displayed,int effect,bool active,bool bound,bool marked)=>
            owner==Identity&&displayed==S8&&effect==9&&active&&bound&&marked;
        internal static bool SmokeBlue(float r,float g,float b)=>b>g&&g>r&&b-r>.15f;
        // Universal Forward uses SrcAlpha / OneMinusSrcAlpha. Multiply just
        // the constant start alpha, leaving ColorOverLifetime untouched.
        internal static (float r,float g,float b,float a) SmokeTint(float peak,float alpha,float r,float g,float b){
            float max=Math.Max(r,Math.Max(g,b));
            float gain=max>0?peak/max:0;
            return (r*gain,g*gain,b*gain,alpha*.55f);
        }
        internal static float RestoreAlpha(float current,float paint,float before)=>
            Math.Abs(current-paint)<.0001f?before:current;
        internal static byte ParticleAlpha(byte current,byte from,byte to)=>current==from?to:current;
        internal static bool SplitBadge(bool split,bool composite)=>split&&!composite;
        internal static bool BrightTitle(bool name,bool battle)=>name&&!battle;
        internal static bool SmokeOwns(float r,float g,float b,float pr,float pg,float pb)=>
            Math.Abs(r-pr)<.001f&&Math.Abs(g-pg)<.001f&&Math.Abs(b-pb)<.001f;
        internal static bool SmokeParticle(byte r,byte g,byte b,byte fromR,byte fromG,byte fromB)=>
            Math.Abs(r-fromR)<=1&&Math.Abs(g-fromG)<=1&&Math.Abs(b-fromB)<=1;
        internal static bool Shaded(float r,float g,float b){
            float high=Math.Max(r,Math.Max(g,b));
            return high<.98f&&high-Math.Min(r,Math.Min(g,b))<=high*.15f;
        }
        // Dashboard colours animate outside the palette. Keep the shader and
        // alpha intact, and only defer to an actual grey or dimmed state.
        internal static FrameTone Tone(float r,float g,float b,bool normal,bool ended,bool shaderMuted,bool dashboard=false){
            if(Shaded(r,g,b)||!dashboard&&!normal)return FrameTone.Native;
            if(ended)return FrameTone.Dim;
            if(shaderMuted&&r==g&&g==b)return FrameTone.Native;
            if(dashboard)return FrameTone.Active;
            return shaderMuted?FrameTone.Native:FrameTone.Active;
        }
        internal static int Tier(int id)=>id switch {1101801=>1,1101802=>2,1101803 or S7 or S8=>3,_=>0};
        internal static string Display225(int id,string text)=>
            id==Identity&&text!=null?text.Replace("醉手夜客",Title,StringComparison.Ordinal):text;
        internal static string FieldArt(int id,Form form=Form.Unknown)=>id==1101804?"FutureEvade":Skill(id)?Icon(id,form).ToString():null;
        internal static bool FieldBound(int bound,int shown,int actual)=>Skill(bound)&&bound==shown&&bound==actual;
        internal static int Icon(int id,Form form=Form.Unknown)=>id switch {
            1101801=>40001301,1101802=>40001302,1101803=>40001303,
            S7 when form!=Form.Dash=>40001304,S7 or S8=>40001305,_=>0};
        internal static Form Branch(string clip,bool started,bool owner,bool current){
            if(!started||!owner||!current||clip==null)return Form.Unknown;
            return Clip(clip);
        }
        internal static Form Planned(int selected,int actor,Func<int,string> query){
            if(selected!=S7||actor==0||query==null)return Form.Unknown;
            try{return Clip(query(actor));}catch{return Form.Unknown;}
        }
        static Form Clip(string clip){
            if(clip==null)return Form.Unknown;
            if(clip.EndsWith("(Clone)",StringComparison.Ordinal))clip=clip[..^7];
            return clip switch {
                "Sinclair_11018_First_943_A" or "Sinclair_Future_S7_943A_Field"=>Form.Intro,
                "Sinclair_Future_S4_Timeline_1"=>Form.Combo,
                "Sinclair_Future_S5_Timeline_1"=>Form.Dash,
                _=>Form.Unknown};
        }
        internal static string Label(int id,Form form=Form.Unknown){
            if(!Skill(id))return null;
            if(id==S7 && form==Form.Combo)return "真镇终斩";
            if(id==S7 && form==Form.Dash)return "醉睡浪浪";
            return After[id-1101801];
        }
        // Restrict title changes to a whole known name, preserving outer TMP tags.
        static readonly Regex title=new(@"^(?<prefix>(?:\s|<[^>]*>)*)(?<name>真-真镇终斩|真-真终斩|真镇终斩|堑壕战特化交战枪术|醉睡浪浪(?:·星)?)(?<suffix>(?:\s|<[^>]*>)*)$");
        internal static string TitleText(string value,string wanted,bool bound=false){
            if(string.IsNullOrEmpty(value)||wanted==null)return value;
            var match=title.Match(value);
            if(!match.Success||match.Groups["name"].Value==wanted)return value;
            if(!bound&&match.Groups["name"].Value==After[5])return value;
            return match.Groups["prefix"].Value+wanted+match.Groups["suffix"].Value;
        }
        internal static bool HasTitle(string value,string expected)=>
            !string.IsNullOrEmpty(value)&&title.Match(value).Groups["name"].Value==expected;
        internal static string Rename(int id,string value)=>
            Skill(id) && value==Before[id-1101801]?Label(id):value;
        // Preserve localization identifiers, TMP markup, format placeholders and numeric conditions.
        static readonly Regex refs=new(@"\[[^\]]*\]|<[^>]*>|\{[^}]*\}|精神觉醒\[醉意\]|小酌（真）|浪浪剑法|真-真镇终斩|(?<!真-)真镇终斩|醉睡浪浪(?!·星)|前旋斩|(?<=[“「])(?:取|浪浪)(?=[”」])");
        static string References(string value,bool onlyStar=false){
            if(string.IsNullOrEmpty(value))return value;
            return refs.Replace(value,m=>{
                if(m.Value=="醉睡浪浪")return After[5];
                if(onlyStar)return m.Value;
                foreach(var s in Status.Values)if(s.oldName==m.Value)return s.next;
                for(int i=0;i<Before.Length;i++)if(m.Value==Before[i])return After[i];
                return m.Value;
            });
        }
        internal static string Description(int id,string value)=>Skill(id)?References(value):value;
        internal static bool PassiveId(int id){
            foreach(var p in Passives)if(p.id==id)return true;
            return false;
        }
        internal static bool PassiveTitle(int id,string title){
            if(string.IsNullOrEmpty(title))return false;
            var name=statusTitle.Match(title.Trim()).Groups["name"].Value.Trim();
            foreach(var p in Passives)if(p.id==id)return name==p.oldName||name==p.next;
            return false;
        }
        internal static string Passive(int id,string value){
            foreach(var p in Passives)if(p.id==id)return References(value);
            return value;
        }
        internal static string StatusText(int owner,string key,string original,bool description=false){
            if(owner!=Identity||key==null||original==null||!Status.TryGetValue(key,out var r))return original;
            if(description)return key=="Hoegwangbanjo"?References(original,true):original;
            return original==r.oldName?r.next:original;
        }
        internal static string StatusIcon(int owner,string key)=>
            owner==Identity && key!=null && Status.TryGetValue(key,out var s)?s.icon:null;
        static readonly Regex statusTitle=new(@"^(?:\s|<[^>]*>)*(?<name>[^<>]+?)(?:\s|<[^>]*>)*$");
        internal static string StatusKey(string value){
            if(string.IsNullOrEmpty(value))return null;
            value=value.Trim();
            if(value.StartsWith("<",StringComparison.Ordinal)||value.EndsWith(">",StringComparison.Ordinal)){
                if(enemyLink.IsMatch(value))return null;
                value=statusTitle.Match(value).Groups["name"].Value.Trim();
            }
            if(Status.ContainsKey(value))return value;
            foreach(var item in Status)
                if(value==item.Value.oldName||value==item.Value.next)return item.Key;
            return null;
        }
        // The Jin sprite is shared. An explicit enemy keyword must never fall
        // through to an ally title left on a recycled control.
        internal static string StatusKey(string keyword,string title){
            keyword=keyword?.Trim();
            if(keyword=="SipOfAlcoholJin"||keyword=="DrunkAwakening"||
               (keyword!=null&&enemyLink.IsMatch(keyword)))return null;
            return StatusKey(keyword)??StatusKey(title);
        }
        internal static bool BarOwns(int owner,string key,string rowKey,IntPtr row,IntPtr popup)=>
            owner==Identity&&key!=null&&rowKey==key&&row!=IntPtr.Zero&&row==popup;
        static readonly Regex enemyLink=new(@"<link\s*=\s*[""']?(?:SipOfAlcoholJin|DrunkAwakening)[""']?\s*>",
            RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
        // Parse one sprite at a time. Anchor the bridge to the end of this exact tag.
        const RegexOptions Tags=RegexOptions.IgnoreCase|RegexOptions.CultureInvariant;
        static readonly Regex tokens=new(@"<(?<slash>/?)\s*(?<tag>noparse|link|sprite)\b[^<>]*>",Tags);
        static readonly Regex spriteName=new(@"\sname\s*=\s*(?:(?<q>[""'])(?<value>[^""'<>]+)\k<q>|(?<value>[^\s""'<>]+))(?=\s|>)",Tags);
        static readonly Regex gap=new(@"\G\s*(?:(?:<color\s*=\s*(?:#(?:[a-f0-9]{3,8})?|[a-z]+|""[a-z0-9#]+""|'[a-z0-9#]+')\s*>|<u\s*>)\s*){0,2}",Tags);
        static readonly Regex linkTag=new(@"\G<link\s*=\s*(?:(?<q>[""'])(?<id>[\w]+)\k<q>|(?<id>[\w]+))\s*>",Tags);
        internal static string Inline(string text,int owner,out bool ambiguous){
            ambiguous=false;
            if(string.IsNullOrEmpty(text)||owner!=Identity)return text;
            bool missing=false;
            int literal=0,links=0;
            string result=tokens.Replace(text,m=>{
                string tag=m.Groups["tag"].Value.ToLowerInvariant();
                bool closing=m.Groups["slash"].Length!=0;
                if(tag=="noparse"){literal=Math.Max(0,literal+(closing?-1:1));return m.Value;}
                if(literal!=0)return m.Value;
                if(tag=="link"){links=Math.Max(0,links+(closing?-1:1));return m.Value;}
                if(links!=0||closing)return m.Value;
                var attr=spriteName.Match(m.Value);
                if(!attr.Success||attr.NextMatch().Success)return m.Value;
                var name=attr.Groups["value"];
                bool shared=name.Value=="SipOfAlcoholJin";
                string key=shared?"SipOfAlcoholAlly":name.Value;
                if(StatusIcon(owner,key)==null)return m.Value;
                int start=m.Index+m.Length;
                int pos=start+gap.Match(text,start).Length;
                var link=linkTag.Match(text,pos);
                if(link.Success){
                    if(link.Groups["id"].Value!=key)return m.Value;
                }else{
                    var tail=text.AsSpan(pos);
                    var word=Status[key];
                    bool semantic=tail.StartsWith(word.next,StringComparison.Ordinal)||
                        tail.StartsWith(word.oldName,StringComparison.Ordinal)||tail.StartsWith("["+key+"]",StringComparison.Ordinal)||
                        (tail.StartsWith(key,StringComparison.Ordinal)&&(tail.Length==key.Length||!char.IsLetterOrDigit(tail[key.Length])));
                    if(!semantic&&(shared||tail.StartsWith("<",StringComparison.Ordinal))){
                        if(shared)missing=true;
                        return m.Value;
                    }
                }
                return m.Value[..name.Index]+Status[key].icon+m.Value[(name.Index+name.Length)..];
            });
            ambiguous=missing;
            return result;
        }
        internal static int DetailBinding(int owner,int skill,bool active,bool concealed)=>
            active&&!concealed&&owner==Identity&&Skill(skill)?Identity:-1;
        internal static int CoinFace(int face)=>face>=0&&face<=5?face:-1;
        // Third and S8 both supply three native coins at tiers 3 and 4.
        internal static bool PreviewCoin(int id,int visibleIndex)=>Green(id)&&(id!=S8||visibleIndex<3);
        internal static bool GuardArt(string name)=>name=="1101804"||name=="1101804_4";
    }
    internal readonly record struct RoundKey(IntPtr battle,IntPtr manager,IntPtr owner,int instance,int wave,int round);
    internal readonly record struct ActionKey(IntPtr action,int actionId,IntPtr sin,IntPtr slot,int slotId);
    internal enum VisualState { Projected, Committed, Resolved, Presenting, VisualEnded, Cancelled, RolledBack }
    internal sealed class Visual {
        internal readonly RoundKey round;
        internal readonly ActionKey key;
        internal readonly IntPtr original;
        internal int predicted,resolved;
        internal Form form;
        internal int actor;
        internal VisualState state;
        internal Visual(RoundKey context,ActionKey identity,IntPtr model,int id){
            round=context;key=identity;original=model;predicted=id;
        }
        internal bool Invalid=>state is VisualState.Cancelled or VisualState.RolledBack;
        internal bool Committed=>!Invalid&&state!=VisualState.Projected;
        internal bool Matches(RoundKey current,ActionKey candidate)=>!Invalid&&round==current&&key==candidate;
        internal bool Allows(int phase,int prev,bool transaction)=>!Invalid&&
            (Committed?(transaction||Rules.Transition(phase,prev)||Rules.Queued(phase,Committed)):Rules.Selecting(phase));
        internal void Commit(){if(state==VisualState.Projected)state=VisualState.Committed;}
        internal void Resolve(int id,bool presenting=false){
            if(!Committed||!Rules.ThirdFamily(id))return;
            resolved=id;
            if(state!=VisualState.VisualEnded)state=presenting||state==VisualState.Presenting?VisualState.Presenting:VisualState.Resolved;
        }
        internal void End(){if(Committed)state=VisualState.VisualEnded;}
        internal void Cancel(bool rollback){state=rollback?VisualState.RolledBack:VisualState.Cancelled;}
        internal void Remember(int who,Form value){
            if(!Invalid&&who!=0&&value!=Form.Unknown){actor=who;form=value;}
        }
        internal void Reserve(int who,bool allow,Func<int,Form> query){
            if(allow&&state==VisualState.Projected&&predicted==Rules.S7&&who!=0&&(actor!=who||form==Form.Unknown))Remember(who,query(who));
        }
        internal int Choose(int before,int viewer,int row)=>Invalid?row:
            Rules.Decide(before,viewer,resolved,Committed?predicted:0,!Committed?predicted:0,row);
    }
    internal readonly record struct Fingerprint(IntPtr host,IntPtr image,int owner,IntPtr sin,int option,IntPtr ego,
        IntPtr action,int actionId,int slotId,IntPtr model,int skill,bool isEgo);
    internal enum OverrideChange { Keep, Detach, Restore }
    internal sealed class Generation {
        static long serial;
        internal readonly long id=++serial;
        internal readonly Fingerprint identity;
        internal bool current=true;
        internal Generation(Fingerprint fingerprint){identity=fingerprint;}
        // Release particles while their owner can still prove it owns them.
        internal void Retire(Action<IntPtr> releaseSmoke=null){
            if(!current)return;
            try{releaseSmoke?.Invoke(identity.host);}
            finally{current=false;}
        }
        internal OverrideChange ReleaseOverride(Generation claim,bool sameSprite,bool sameMaterial,bool owned)=>
            !current||claim!=this||!owned?OverrideChange.Keep:
            sameSprite&&sameMaterial?OverrideChange.Restore:OverrideChange.Detach;
        internal bool Owns(Generation binding,bool sameResource,bool applied)=>
            current&&binding==this&&sameResource&&applied;
    }
    internal static class Lease {
        internal static bool Restore(long generation,long current,string value,string applied)=>
            generation==current&&applied!=null&&value==applied;
        internal static bool Own<T>(T current,T applied)=>EqualityComparer<T>.Default.Equals(current,applied);
    }
}
