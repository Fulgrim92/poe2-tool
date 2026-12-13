using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.IO;
using System.IO.Compression;
using System.Globalization;
using System.Web.Script.Serialization;

namespace Ember {
internal class TradeStat {
    public string Id,Label;
    public bool Percent;
    public int Value;
    public TradeStat(string id,string label,int n){Id=id;Label=label;Value=n;}
    public string Display {get{return Label+" ≥ "+Value+(Percent?"%":"");}}
}
internal class TradePlan {
    public string Slot,Name,Why,BaseType;
    public int Level,Budget,Priority;
    public List<TradeStat> Mods=new List<TradeStat>();
    public string Criteria {get{return BaseType??Name??(Mods.Count==0?"Category only":string.Join("    ·    ",Mods.Select(m=>m.Display)));}}
    public string Link(string league){
        if(!Market.ValidLeague(league))return null;
        var filters=new Dictionary<string,object>();
        var query=new Dictionary<string,object>{{"status",new {option="securable"}},{"filters",filters}};
        if(BaseType!=null)query["type"]=BaseType;
        else if(Name!=null)query["name"]=Name;
        else {
            filters["type_filters"]=new {filters=new {category=new {option=Market.Types[Slot]},rarity=new {option="nonunique"}}};
            query["stats"]=new[]{new {type="and",filters=Mods.Select(m=>new {id="explicit.stat_"+m.Id,value=new {min=m.Value}}).ToArray()}};
        }
        if(Level>0)filters["req_filters"]=new {filters=new {lvl=new {max=Level}}};
        if(Budget>0)filters["trade_filters"]=new {filters=new {price=new {option="exalted",max=Budget}}};
        byte[] raw=Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(query));
        using(var stream=new MemoryStream()){
            using(var zip=new GZipStream(stream,CompressionMode.Compress,true))zip.Write(raw,0,raw.Length);
            return "https://www.pathofexile.com/trade2/search/poe2/"+Uri.EscapeDataString(league.Trim())+"/"+Convert.ToBase64String(stream.ToArray()).Replace('+','-').Replace('/','_');
        }
    }
}
internal class Quote {
    public string Raw,Unit;
    public decimal Price;
    public Verdict Item;
    public bool Unique {get{return Regex.IsMatch(Raw,@"(?im)^Rarity: Unique\s*$");}}
    public string Group {get{return Item.Slot+(Unique?"  ·  "+Item.Item:"");}}
    public bool Priced {get{return Price>0&&!string.IsNullOrEmpty(Unit);}}
    public string Ask {get{return Priced?Price.ToString("0.##",CultureInfo.InvariantCulture)+" "+Unit:"Price unknown";}}
    public static Quote Read(string raw,int stage,int level){
        var v=Verdict.Check(raw,stage,level);
        if(!v.Valid)return null;
        var q=new Quote{Raw=raw,Item=v};
        var price=Regex.Match(raw,@"(?im)^\s*(?:(?:note|price|asking price):\s*)?(?:~(?:price|b/o)\s+)?(\d{1,7}(?:\.\d{1,3})?)\s+(ex|exa|exalted|div|divine|chaos|c|regal)(?: orbs?)?\s*$");
        if(price.Success){
            q.Price=decimal.Parse(price.Groups[1].Value,CultureInfo.InvariantCulture);
            var u=price.Groups[2].Value.ToLowerInvariant();
            q.Unit=u.StartsWith("ex")?"ex":u.StartsWith("div")?"div":u=="c"?"chaos":u;
        }
        return q;
    }
    public static List<Quote> Parse(string raw,int stage,int level){
        if(string.IsNullOrWhiteSpace(raw)||raw.Length>240000)return new List<Quote>();
        var text=raw.Replace("\r","").Trim();
        var rows=Regex.Split(text,text.StartsWith("Item Class:",StringComparison.OrdinalIgnoreCase)?@"(?im)(?=^Item Class: )":@"(?im)(?=^Rarity: )");
        return rows.Where(x=>!string.IsNullOrWhiteSpace(x)).Take(40).Select(x=>Read(x.Trim(),stage,level)).Where(x=>x!=null).ToList();
    }
    public static string Summary(IEnumerable<Quote> items){
        var result=new List<string>();
        foreach(var group in items.Where(q=>q.Priced).GroupBy(q=>q.Unit)){
            var sorted=group.Select(q=>q.Price).OrderBy(amount=>amount).ToList();
            int n=sorted.Count;
            decimal central=(sorted[n/2]+sorted[(n-1)/2])/2;
            result.Add(n+" asks  ·  low "+sorted.First().ToString("0.##",CultureInfo.InvariantCulture)+(n>=3?"  ·  median "+central.ToString("0.###",CultureInfo.InvariantCulture):"")+" "+group.Key);
        }
        return string.Join("   /   ",result);
    }
    public bool Qualifies(Verdict pin,int budget){
        return !Unique&&pin!=null&&pin.Valid&&pin.Slot==Item.Slot&&pin.Block==null&&Item.Block==null&&Item.Score>pin.Score&&
            Priced&&(budget==0||(Unit=="ex"&&Price<=budget))&&Market.Loss(pin,Item)=="";
    }
}
internal static class Market {
    public static readonly Dictionary<string,string> Types=new Dictionary<string,string>{
        {"Staff","weapon.staff"},{"Wand","weapon.wand"},{"Sceptre","weapon.sceptre"},{"Focus","armour.focus"},
        {"Boots","armour.boots"},{"Body","armour.chest"},{"Gloves","armour.gloves"},{"Helm","armour.helmet"},
        {"Ring","accessory.ring"},{"Belt","accessory.belt"},{"Amulet","accessory.amulet"}};
    // Explicit trade identifiers from the PoB2 TradeSiteStats table. Ignore conditional and compound lines.
    static readonly Dictionary<string,string> ids=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase){
        {"to Level of all Spell Skills","124131830"},{"to Level of all Fire Spell Skills","591105508"},
        {"to Level of all Lightning Spell Skills","1545858329"},{"to Level of all Fire Skills","599749213"},
        {"increased Movement Speed","2250533757"},{"increased Cast Speed","2891184298"},{"increased Spell Damage","2974417149"},
        {"to maximum Life","3299347043"},{"to maximum Mana","1050105434"},{"to maximum Energy Shield","3489782002"},
        {"increased Energy Shield","4015621042"},{"increased Mana Regeneration Rate","789117908"},
        {"to Fire Resistance","3372524247"},{"to Cold Resistance","4220027924"},{"to Lightning Resistance","1671376347"},
        {"to Chaos Resistance","2923486259"},{"to all Elemental Resistances","2901986750"},
        {"increased Fire Damage","3962278098"},{"increased Lightning Damage","2231156303"},{"increased maximum Mana","2748665614"},
        {"of Damage as Extra Fire Damage","3015669065"},{"to Intelligence","328541901"}
    };
    public static bool ValidLeague(string value){
        return value!=null&&Regex.IsMatch(value.Trim(),@"\A[\p{L}0-9][\p{L}0-9 '\-]{0,62}\z");
    }
    public static List<TradeStat> Stats(IEnumerable<string> lines){
        var list=new List<TradeStat>();
        foreach(string raw in lines){
            string t=Regex.Replace(raw.Trim(),@"(?i)\s*\((?:crafted|fractured)\)$","");
            var hit=Regex.Match(t,@"(?i)^(?:gain )?\+?(\d{1,5})%? (.+)$");string id;
            if(!hit.Success||!ids.TryGetValue(hit.Groups[2].Value,out id)||list.Any(a=>a.Id==id))continue;
            string label=Regex.Replace(hit.Groups[2].Value,@"(?i)^(?:to level of all |increased |to |of damage as )","");
            int value=int.Parse(hit.Groups[1].Value);
            if(value>0)list.Add(new TradeStat(id,label,value){Percent=t.Contains("%")});
        }
        return list;
    }
    public static string Loss(Verdict pin,Verdict v){
        if(pin==null)return "";
        var mods=Stats(v.Mods);
        var lost=Stats(pin.Mods).Where(a=>Regex.IsMatch(a.Label,@"(?i)resistance|movement|spell skills|fire skills")&&
            !mods.Any(b=>a.Id==b.Id&&b.Value>=a.Value)).Select(a=>a.Label).ToList();
        if(pin.Mods.Any(t=>t.ToLowerInvariant().Contains("spirit"))&&!pin.Mods.Where(t=>t.ToLowerInvariant().Contains("spirit")).All(v.Mods.Contains))lost.Add("Spirit");
        return string.Join(", ",lost);
    }
    public static string Review(string raw,Verdict v,Verdict pin){
        if(v==null||!v.Valid||string.IsNullOrWhiteSpace(raw))return "Inspect a copied item first";
        if(v.Block!=null)return "Hold   /   "+v.Block;
        if(pin!=null&&pin.Slot!=v.Slot)return "Review   /   Pin matching gear";
        if(Regex.IsMatch(raw,@"(?im)^(?:Rarity: (?:Rare|Unique)|Unidentified|Corrupted|Mirrored|Sanctified|Quality:|Sockets:|Rune Sockets:|Fractured|Desecrated|Note:)|\(fractured\)|\(desecrated\)"))return "Protect   /   Price or salvage check";
        if(v.Score>=14||v.Hits.Count>0||pin!=null&&v.Score>=pin.Score)return "Hold   /   Check useful stats or trade value";
        if(pin==null||pin.Block!=null)return "Review   /   Pin this slot before selling";
        if(!Regex.IsMatch(raw,@"(?im)^Rarity: (?:Normal|Magic)\s*$")||Regex.IsMatch(raw,@"(?i)spirit|rarity of|resistance|to level|movement speed|maximum |increased |attribute|energy shield|adds |gain "))return "Review   /   Unpriced modifiers";
        return "Sell candidate   /   Confirm base and value";
    }
    public static TradePlan Currency(string raw){
        if(string.IsNullOrEmpty(raw)||raw.Length>24000)return null;
        var hit=Regex.Match(raw.Replace("\r",""),@"(?i)\A(?:Item Class: (?:Stackable )?Currency\n)?Rarity: Currency\n([a-z][a-z '\-]{1,65})\n--------");
        return hit.Success?new TradePlan{BaseType=hit.Groups[1].Value,Why="Currency listings"}:null;
    }
    public static TradePlan Compare(Verdict v,string raw){
        if(v==null||!v.Valid)return null;
        var plan=new TradePlan{Slot=v.Slot,Why="Comparable listings"};
        if(Regex.IsMatch(raw??"", @"(?im)^Rarity: Unique\s*$")){
            plan.Name=Regex.Replace(v.Item,@"^<<[^>]+>>","").Trim();
        }else{
            foreach(var mod in Stats(v.Mods).OrderByDescending(a=>a.Label.IndexOf("Skills",StringComparison.OrdinalIgnoreCase)>=0?3:a.Label=="Movement Speed"?2:1).Take(3)){
                mod.Value=Math.Max(1,(int)Math.Floor(mod.Value*(mod.Value<6?1:.85)));plan.Mods.Add(mod);
            }
        }
        return plan;
    }
    public static List<TradePlan> Targets(int stage,int level,int budget,Dictionary<string,string> pins){
        var all=new List<TradePlan>();
        foreach(var slot in Plan.All[stage].inventory_slots){
            string part=Evidence.Part(slot);
            if(part=="Weapon")part=stage>=8?"Wand":"Staff";
            if(part=="Offhand")part=stage==8?"Focus":"Sceptre";
            if(!Types.ContainsKey(part)||slot.level_interval!=null&&slot.level_interval.Length>=2&&(level<slot.level_interval[0]||level>slot.level_interval[1]))continue;
            string raw;Verdict pin=pins.TryGetValue(part,out raw)?Verdict.Check(raw,stage,level):null;
            var target=new TradePlan{Slot=part,Level=level,Budget=budget,Name=slot.unique_name};
            if(!string.IsNullOrWhiteSpace(target.Name)){
                if(pin!=null&&pin.Item==target.Name)continue;
                target.Why="Named build target   ·   Check the swap";target.Priority=42;all.Add(target);continue;
            }
            var desired=Stats(Evidence.Targets(slot));
            var have=pin==null?new List<TradeStat>():Stats(pin.Mods);
            var current=new Func<TradeStat,int>(a=>have.Where(b=>a.Id==b.Id).Select(b=>b.Value).FirstOrDefault());
            Func<TradeStat,int> rank=a=>a.Label=="Movement Speed"?100:a.Label.Contains("Skills")?94:a.Label=="Cast Speed"?79:
                a.Label.Contains("Mana")&&stage>=8?76:a.Label.Contains("Energy Shield")&&stage>=6?74:a.Label=="Spell Damage"?72:a.Label.Contains("Resistance")?65:50;
            var missing=desired.Where(a=>current(a)<a.Value).OrderByDescending(rank).ToList();
            if(missing.Count==0)continue;
            var main=missing[0];
            target.Priority=rank(main)+(pin==null?0:30)+(int)(18.0*(main.Value-current(main))/main.Value);
            string unit=main.Percent?"%":"";
            target.Why=(pin==null?"Guide target   ·   "+main.Label+" "+main.Value+unit:pin.Item+"   ·   "+main.Label+" "+current(main)+unit+"   →   "+main.Value+unit);
            foreach(var mod in new[]{main}.Concat(desired.Where(d=>d!=main).OrderByDescending(rank)).Take(2)){
                int n=current(mod);
                int threshold=mod.Value<=5||mod.Id=="2250533757"?mod.Value:Math.Max(1,(int)Math.Ceiling(mod.Value*.70));
                mod.Value=Math.Max(n+(mod==main?1:0),threshold);
                target.Mods.Add(mod);
            }
            all.Add(target);
        }
        return all.OrderByDescending(x=>x.Priority).ToList();
    }
}
}
