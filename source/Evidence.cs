using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Collections.Generic;
namespace Ember {
public class Evidence {
    // Short-lived observations. No screen content is persisted.
    int stage=-1,level;
    readonly Dictionary<string,DateTime> gems=new Dictionary<string,DateTime>();
    public Verdict Last,Best;
    public DateTime ItemTime;
    public string Origin;
    public void Clear(){stage=-1;gems.Clear();Last=Best=null;Origin=null;}
    public void Sync(int s,int l){
        if(stage==s&&level==l)return;
        stage=s;level=l;gems.Clear();Last=Best=null;
    }
    public void Record(Menu m,Menu prev){
        if(m.Kind=="Skills"){
            for(int i=0;i<m.Gems.Count;i++)if(i<m.Rows.Count&&!m.Gates.ContainsKey(m.Rows[i]))gems[m.Gems[i].Label]=DateTime.UtcNow;
        }
        if(m.Item!=null){
            Last=m.Item;Origin=m.Kind;ItemTime=DateTime.UtcNow;
            Best=m.Top==null?null:m.Top.V;
        }
    }
    public bool Seen(string name){
        DateTime time;
        return gems.TryGetValue(name,out time)&&(DateTime.UtcNow-time).TotalMinutes<2;
    }
    public HashSet<string> Actives(){return new HashSet<string>(gems.Keys.Where(Seen));}
    public bool Recent {get{return Last!=null&&(DateTime.UtcNow-ItemTime).TotalMinutes<2;}}
    public static string Part(Slot slot){
        string id=slot.inventory_id.TrimEnd('1','2');
        return id=="BodyArmour"?"Body":id;
    }
    public static bool Fits(Slot slot,Verdict v){
        if(v==null)return false;
        string part=Part(slot);
        if(part=="Weapon")return v.Slot=="Staff"||v.Slot=="Wand";
        if(part=="Offhand")return v.Slot=="Focus"||v.Slot=="Sceptre";
        return part==v.Slot;
    }
    public static string[] Targets(Slot s){
        return (s.additional_text??"").Split('\n').Skip(1).Select(a=>Regex.Replace(a.Trim(),@"^\d+\.\s*","")).Where(x=>x!="").ToArray();
    }
    static string Stat(string text){
        return Regex.Replace(Regex.Replace(text.ToLowerInvariant(),@"(?:\s*\(.*?\)|\+?[\d.]+)",""),@"\s+"," ").Trim();
    }
    public static string Match(string target,Verdict v){
        return v==null?null:v.Mods.FirstOrDefault(x=>Stat(x)==Stat(target));
    }
    public static double Amount(string s){
        var m=Regex.Match(s??"",@"\d+(?:\.\d+)?");
        double n;
        return m.Success&&double.TryParse(m.Value,System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out n)?n:0;
    }
    public static string Compare(int stage,Verdict v){
        var slot=Plan.All[stage].inventory_slots.Where(s=>Fits(s,v)).OrderByDescending(s=>Targets(s).Count(x=>Match(x,v)!=null)).FirstOrDefault();
        if(slot==null)return "No slot example in this stage";
        var goals=Targets(slot);
        return (v.Item.IndexOf(slot.Title,StringComparison.OrdinalIgnoreCase)>=0?"Base match":"Guide")+"   /   "+slot.Title+
            (goals.Length==0?"":"   •   "+goals.Count(x=>Match(x,v)!=null)+"/"+goals.Length+" mods seen");
    }
}
public partial class Menu {
    public int? Wallet;
    public bool Inventory {get{return Kind=="Inventory";}}
    public Dictionary<ReadLine,string> Gates=new Dictionary<ReadLine,string>();
    public static int? Balance(IEnumerable<ReadLine> lines){
        foreach(var l in lines){
            var m=Regex.Match(l.Text,@"(?i)^\s*(?:(?:your |available |total )?gold(?: available)?\s*:?\s*([\d ,.]+)|([\d ,.]+)\s+gold)\s*$");
            int n;
            if(m.Success&&(l.Mid>.55||l.Y>.65)&&int.TryParse(Regex.Replace(m.Groups[1].Value+m.Groups[2].Value,@"\D",""),out n))return n;
        }
        return null;
    }
    public static bool Requirement(ReadLine l){
        return Regex.IsMatch(l.Clean,@"^(requires? |level \d+|insufficient |cannot (?:use|equip|afford)|not enough |requirements? not met|unavailable|already (?:learned|engraved)|locked\b|(?:int|dex|str) \d+)");
    }
    public static string Reason(ReadLine l,int level){
        var m=Regex.Match(l.Clean,@"\brequires? (?:character )?level (\d{1,3})\b");
        if(m.Success&&int.Parse(m.Groups[1].Value)>level)return "Needs level "+m.Groups[1].Value;
        if(Regex.IsMatch(l.Clean,@"\b(insufficient|cannot use|cannot equip|cannot afford|not enough|requirements? not met|unavailable|already learned|already engraved|locked)\b"))return "Unavailable on screen";
        if(l.Red&&Regex.IsMatch(l.Clean,@"\b(requires?|level|int|dex|str|strength|dexterity|intelligence)\b"))return "Check red requirement";
        return null;
    }
    public void CheckRows(List<ReadLine> lines,int level){
        foreach(var r in Rows){
            string reason=Reason(r,level);
            var next=lines.Where(l=>l!=r&&l.Y>r.Y&&l.Y-r.Y<=Math.Max(.024,r.H*1.65)&&
                (Math.Abs(l.X-r.X)<.022||Math.Abs(l.Mid-r.Mid)<.025)&&Requirement(l))
                .OrderBy(l=>l.Y).FirstOrDefault();
            if(reason==null&&next!=null&&!Rows.Any(o=>o.Y>r.Y&&o.Y<=next.Y&&Math.Abs(o.Mid-r.Mid)<.08))
                reason=Reason(next,level);
            if(reason!=null)Gates[r]=reason;
        }
    }
}
}
