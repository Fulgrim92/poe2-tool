using System;
using System.IO;
using System.Net;
using System.Globalization;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace Ember {
internal sealed class Estimate {
    public string Value,Reason,Source;
    public Estimate(string value,string reason,string source){Value=value;Reason=reason;Source=source;}
    public static string Num(decimal n){return n<.0001m?"<0.0001":n.ToString(n>=100?"0.##":"0.####",CultureInfo.InvariantCulture);}
    public static string Category(TradePlan plan,string raw){
        if(plan.BaseType!=null)return "Currency";
        if(plan.Name==null)return null;
        switch(plan.Slot){
            case "Ring":case "Belt":case "Amulet":return "UniqueAccessories";
            case "Body":case "Focus":case "Helm":case "Gloves":case "Boots":return "UniqueArmours";
            case "Staff":case "Wand":case "Sceptre":return "UniqueWeapons";
        }
        var cls=Regex.Match(raw,@"(?im)^Item Class: (.+)").Groups[1].Value.Trim().ToLowerInvariant();
        if(cls.Contains("jewel"))return "UniqueJewels";
        if(cls.Contains("flask"))return "UniqueFlasks";
        if(cls.Contains("charm"))return "UniqueCharms";
        if(cls.Contains("tablet"))return "UniqueTablets";
        if(cls.Contains("relic"))return "UniqueSanctumRelics";
        if(cls.Contains("shield")||cls.Contains("buckler")||cls.Contains("targe"))return "UniqueArmours";
        return "UniqueWeapons";
    }
    public static bool Corrupted(string text){return Regex.IsMatch(text,@"(?im)^Corrupted\s*$");}
    public static Estimate Local(TradePlan plan,string raw,List<Quote> offers,int stage,int level){
        var item=Quote.Read(raw,stage,level);
        bool hasAsk=item!=null&&item.Priced;
        var eligible=offers.Where(q=>q.Priced&&q.Raw.Trim()!=raw.Trim()&&Corrupted(q.Raw)==Corrupted(raw));
        if(plan.Name!=null)eligible=eligible.Where(q=>q.Unique&&q.Item.Item==plan.Name);
        else if(plan.Slot!=null&&plan.Mods.Count>0){
            int need=Math.Min(2,plan.Mods.Count);
            eligible=eligible.Where(q=>{
                if(q.Unique||q.Item.Slot!=plan.Slot)return false;
                var mods=Market.Stats(q.Item.Mods);
                return plan.Mods.Count(m=>mods.Any(a=>a.Id==m.Id&&a.Value>=m.Value&&a.Value<=Math.Max(m.Value+1,m.Value*1.65)))>=need;
            });
        }else eligible=Enumerable.Empty<Quote>();
        var group=eligible.GroupBy(q=>q.Unit).OrderByDescending(g=>g.Count()).FirstOrDefault();
        if(group!=null){
            var asks=group.Select(q=>q.Price).OrderBy(amount=>amount).ToList();
            int n=asks.Count;
            string range=Num(asks.First())+(n==1?"":" – "+Num(asks.Last()))+" "+group.Key;
            string value=n<3?range:"≈ "+Num((asks[n/2]+asks[(n-1)/2])/2)+" "+group.Key;
            return new Estimate(value,n<3?"Only "+n+" similar ask"+(n==1?"":"s")+" · Low confidence":n+" similar asks · "+range,
                "Imported offers · "+(n>=3?"Median asking price":"Asking prices"));
        }
        if(hasAsk)return new Estimate(item.Ask,"Asking price on this item only.","Copied item · No market estimate");
        return new Estimate("No comparable prices","Add priced offers under Ctrl + Alt + U or open trade.","No estimate");
    }
}
internal sealed class Economy {
    // One on-demand, bounded public category request. Match the user's item locally.
    internal class Data {
        public Core core {get;set;}
        public List<Item> items {get;set;}
        public List<Item> lines {get;set;}
        public DateTime Fetched;
        public string ETag;
        public DateTime Expiry;
    }
    internal class Core {public object primary {get;set;} public List<Item> items {get;set;}}
    internal class Item {
        public string id {get;set;} public string name {get;set;}
        public decimal? primaryValue {get;set;} public decimal? volumePrimaryValue {get;set;}
        public bool? corrupted {get;set;} public int? listingCount {get;set;}
        public string variant {get;set;}
    }
    static string Key(string value){return Regex.Replace((value??"").ToLowerInvariant(),"[^a-z0-9]","");}
    static string CurrencyName(string id){
        switch(Key(id)){
            case "exalted":case "exaltedorb":case "ex":return "ex";
            case "divine":case "divineorb":case "div":return "div";
            case "chaos":case "chaosorb":return "chaos";
            case "regal":case "regalorb":return "regal";
            default:return "";
        }
    }
    static IEnumerable<Item> Metadata(Data d){
        return (d.items??new List<Item>()).Concat(d.core==null||d.core.items==null?new List<Item>():d.core.items);
    }
    internal static string Unit(Data data){
        if(data.core==null||data.core.primary==null)return "";
        object primary=data.core.primary;
        var map=primary as Dictionary<string,object>;object value;
        if(map!=null&&(map.TryGetValue("name",out value)||map.TryGetValue("id",out value)))primary=value;
        string id=Convert.ToString(primary,CultureInfo.InvariantCulture);
        var item=Metadata(data).FirstOrDefault(x=>x.id==id);
        return CurrencyName(item==null?id:item.name??id);
    }
    internal static Data Parse(string json,DateTime now){
        var d=new JavaScriptSerializer{MaxJsonLength=8000000,RecursionLimit=48}.Deserialize<Data>(json);
        if(d==null||d.lines==null||d.lines.Count==0||d.lines.Count>30000)throw new InvalidDataException();
        d.Fetched=now;return d;
    }
    internal static Estimate Match(Data d,string unit,TradePlan plan,string raw,DateTime now){
        if(string.IsNullOrEmpty(unit))return null;
        string source="poe.ninja · Fetched "+Math.Max(0,(int)(now-d.Fetched).TotalMinutes)+" min ago";
        if(plan.BaseType!=null){
            string key=Key(plan.BaseType);
            var ids=new HashSet<string>(Metadata(d).Where(x=>Key(x.name)==key).Select(x=>x.id));
            var hit=d.lines.FirstOrDefault(x=>ids.Contains(x.id)||Key(x.name)==key||Key(x.id)==key||
                (CurrencyName(plan.BaseType)!=""&&CurrencyName(x.id)==CurrencyName(plan.BaseType)));
            decimal? price=hit==null?null:hit.primaryValue;
            if(CurrencyName(plan.BaseType)==unit){
                var other=d.lines.Where(x=>x.primaryValue>0&&x.primaryValue<1000000000m)
                  .Select(x=>new {Line=x,Unit=CurrencyName(x.name??Metadata(d).Where(y=>y.id==x.id).Select(y=>y.name).FirstOrDefault()??x.id)})
                  .Where(x=>x.Unit!=unit&&(x.Unit=="ex"||x.Unit=="div")).OrderByDescending(x=>x.Unit=="ex").FirstOrDefault();
                if(other==null)return null;
                unit=other.Unit;price=1m/other.Line.primaryValue.Value;
            }
            if(!price.HasValue||price<=0||price>1000000000m)return null;
            var count=Regex.Match(raw,@"(?im)^Stack Size:\s*([\d,]+)\s*/");
            int stack;
            if(!int.TryParse(count.Groups[1].Value.Replace(",",""),out stack)||stack<1||stack>1000000)stack=1;
            return new Estimate("≈ "+Estimate.Num(price.Value*stack)+" "+unit,
                stack==1?"Per unit · Exchange reference":stack+" × "+Estimate.Num(price.Value)+" "+unit+" each",source);
        }
        var rows=d.lines.Where(x=>string.Equals(x.name,plan.Name,StringComparison.OrdinalIgnoreCase)&&
            (x.corrupted??false)==Estimate.Corrupted(raw)&&x.primaryValue>0&&x.primaryValue<1000000000m&&x.listingCount!=0).ToArray();
        if(rows.Length==0)return null;
        var prices=rows.Select(x=>x.primaryValue.Value).OrderBy(x=>x).ToArray();
        string values=Estimate.Num(prices.First())+(prices.Last()!=prices.First()?" – "+Estimate.Num(prices.Last()):"");
        int listings=rows.Sum(x=>x.listingCount??0);
        return new Estimate("≈ "+values+" "+unit,(rows.Length>1?"Variants · ":"")+
           (listings==0?"Check rolls":listings+" listings"+(listings<5?" · Thin market":" · Check rolls")),source);
    }
    readonly Dictionary<string,Data> cache=new Dictionary<string,Data>();
    readonly Dictionary<string,DateTime> retries=new Dictionary<string,DateTime>();
    DateTime backoff;
    internal static string Url(string league,string category){
        if(!Market.ValidLeague(league)||!Regex.IsMatch(category??"",@"\A(?:Currency|Unique(?:Weapons|Armours|Accessories|Flasks|Charms|Jewels|SanctumRelics|Tablets))\z"))
            throw new InvalidDataException();
        return "https://poe.ninja/poe2/api/economy/"+(category=="Currency"?"exchange/current/overview":"stash/current/item/overview")+
            "?league="+Uri.EscapeDataString(league.Trim())+"&type="+category;
    }
    Data Load(string league,string category){
        string url=Url(league,category);Data prior;DateTime next;
        var now=DateTime.UtcNow;
        if(cache.TryGetValue(url,out prior)&&now<prior.Expiry)return prior;
        if(now<backoff||retries.TryGetValue(url,out next)&&now<next)throw new IOException();
        if(retries.Count>48)retries.Clear();
        retries[url]=now.AddMinutes(5);
        var req=(HttpWebRequest)WebRequest.Create(url);
        req.UserAgent="EmberGuide/"+ReleaseInfo.Label+" (+https://github.com/Fulgrim92/poe2-tool)";
        req.AllowAutoRedirect=false;req.Timeout=5500;req.ReadWriteTimeout=4500;
        req.AutomaticDecompression=DecompressionMethods.GZip|DecompressionMethods.Deflate;
        if(prior!=null&&!string.IsNullOrEmpty(prior.ETag))req.Headers[HttpRequestHeader.IfNoneMatch]=prior.ETag;
        try{
            using(var response=(HttpWebResponse)req.GetResponse()){
                if(response.StatusCode!=HttpStatusCode.OK)throw new IOException();
                var max=Regex.Match(response.Headers["Cache-Control"]??"",@"max-age=(\d{1,7})");
                using(var stream=response.GetResponseStream())using(var bytes=new MemoryStream()){
                    byte[] buf=new byte[16384];int n;
                    while((n=stream.Read(buf,0,buf.Length))>0){
                        if(bytes.Length+n>8000000)throw new InvalidDataException();
                        bytes.Write(buf,0,n);
                    }
                    var data=Parse(Encoding.UTF8.GetString(bytes.ToArray()),now);
                    data.ETag=response.Headers["ETag"];
                    data.Expiry=now.AddSeconds(Math.Max(3600,max.Success?int.Parse(max.Groups[1].Value):0));
                    if(cache.Count>=12)cache.Remove(cache.OrderBy(x=>x.Value.Fetched).First().Key);
                    if(!(response.Headers["Cache-Control"]??"").Contains("no-store"))cache[url]=data;
                    return data;
                }
            }
        }catch(WebException e){
            using(var response=e.Response as HttpWebResponse){
                if(response!=null&&response.StatusCode==HttpStatusCode.NotModified&&prior!=null){
                    prior.Fetched=now;prior.Expiry=now.AddHours(1);return prior;
                }
                if(response!=null&&(int)response.StatusCode==429){
                    int wait;int.TryParse(response.Headers["Retry-After"],out wait);
                    backoff=now.AddSeconds(Math.Min(86400,Math.Max(900,wait)));
                }
            }
            throw;
        }
    }
    public Estimate Lookup(string league,string category,TradePlan plan,string raw){
        lock(cache){
            var data=Load(league,category);var unit=Unit(data);
            if(unit==""&&category!="Currency")unit=Unit(Load(league,"Currency"));
            return Match(data,unit,plan,raw,DateTime.UtcNow);
        }
    }
}
}
