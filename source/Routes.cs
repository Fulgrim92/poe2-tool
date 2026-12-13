using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Xml;
using System.Xml.Linq;
using System.IO.Compression;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Text;
using System.Text.RegularExpressions;
namespace Ember {
public class Route {
    public static List<KeyValuePair<string,string>> Reference;
    public static List<KeyValuePair<string,string>> ReadReference(XDocument doc){
        var records=new List<KeyValuePair<string,string>>();
        Action<string,string> add=(a,b)=>{if(!string.IsNullOrWhiteSpace(b)&&records.Count<250)records.Add(new KeyValuePair<string,string>(a,b.Length>6000?b.Substring(0,6000)+"…":b));};
        var build=doc.Descendants("Build").FirstOrDefault();
        if(build!=null){
            var stats=build.Elements("PlayerStat").Where(e=>Regex.IsMatch((string)e.Attribute("stat")??"","^(Life|Mana|EnergyShield|FireResist|ColdResist|LightningResist|ChaosResist|TotalEHP|FullDPS|CombinedDPS|TotalDPS|Spirit|Str|Int|Dex|Speed)$"));
            add("Level "+(string)build.Attribute("level")+"   •   "+(string)build.Attribute("ascendClassName"),string.Join("\n",stats.Select(e=>(string)e.Attribute("stat")+"   "+(string)e.Attribute("value"))));
        }
        foreach(var note in doc.Descendants("Notes"))add("Build notes",Regex.Replace(note.Value.Trim(),@"\^(?:x[0-9A-Fa-f]{6}|\d)",""));
        foreach(var group in doc.Descendants("Skill").Where(x=>x.Elements("Gem").Any())){
            string title=(string)group.Parent.Attribute("title")??"Skill group";
            var gems=group.Elements("Gem").Select(g=>((string)g.Attribute("nameSpec")??(string)g.Attribute("gemId")??"Gem")+((string)g.Attribute("level")!=null?"   Lv "+(string)g.Attribute("level"):"")+((string)g.Attribute("enabled")=="false"?"   [off]":""));
            add(title+"  /  "+((string)group.Attribute("label")??"Links"),string.Join("\n",gems));
        }
        var items=doc.Descendants("Item").Where(x=>x.Attribute("id")!=null).GroupBy(x=>(string)x.Attribute("id")).ToDictionary(x=>x.Key,x=>x.First().Value.Trim());
        foreach(var set in doc.Descendants("ItemSet")){
            foreach(var slot in set.Elements("Slot")){
                string item;
                if(items.TryGetValue((string)slot.Attribute("itemId")??"",out item))add(((string)set.Attribute("title")??"Gear")+"  /  "+(string)slot.Attribute("name"),item);
            }
        }
        if(!doc.Descendants("ItemSet").Any())foreach(var i in items)add("Item "+i.Key,i.Value);
        return records.Count==0?null:records;
    }
    public string Name;
    public string[] Ids;
    public int Unknown;
    public static Node[][] Saved;
    public static void Set(int i,Progress p,Route route){
        if(Saved==null)Saved=Plan.All.Select(t=>t.passives).ToArray();
        if(route==null){
            p.Imports.Remove(i.ToString());Plan.All[i].passives=Saved[i];return;
        }
        if(route.Ids==null||route.Ids.Length<2||!route.Ids.All(Vision.ById.ContainsKey))throw new InvalidDataException("This tree has no usable Stormweaver route.");
        p.Imports[i.ToString()]=route;
        Plan.All[i].passives=route.Ids.Select(x=>new Node{id=x}).ToArray();
    }
    public static void Restore(Progress p){
        if(p.Imports==null)p.Imports=new Dictionary<string,Route>();
        foreach(var v in p.Imports.ToArray()){
            int i;
            try{if(int.TryParse(v.Key,out i)&&i>=0&&i<10)Set(i,p,v.Value);}catch{p.Imports.Remove(v.Key);}
        }
    }
    const int Max=8000000;
    static string Limited(Stream s){
        using(var reader=new StreamReader(s,Encoding.UTF8)){
            var b=new StringBuilder();var chars=new char[8192];
            while(true){int n=reader.Read(chars,0,chars.Length);if(n==0)break;if(b.Length+n>Max)throw new InvalidDataException("Build too large");b.Append(chars,0,n);}
            return b.ToString();
        }
    }
    public static string Download(){
        var req=(HttpWebRequest)WebRequest.Create("https://pobb.in/X3HMlmA71pA5/raw");
        req.AllowAutoRedirect=false;req.Timeout=8500;req.ReadWriteTimeout=8500;
        using(var response=req.GetResponse())return Limited(response.GetResponseStream());
    }
    public static List<Route> Decode(string source){
        string s=source.Trim();
        if(s.Length>Max||s.Length<5)throw new InvalidDataException("Empty build");
        if(s.StartsWith("{")){
            var pl=new JavaScriptSerializer().Deserialize<Plan>(s);
            if(pl==null||pl.passives==null)throw new InvalidDataException();
            var ids=pl.Ids.Where(Vision.ById.ContainsKey).ToArray();
            return new List<Route>{new Route{Name="MultiTool • "+(pl.name??"Custom"),Ids=ids,Unknown=pl.Ids.Count()-ids.Length}};
        }
        if(!s.StartsWith("<")){
            s=Regex.Replace(s,@"\s","").Replace('-','+').Replace('_','/');
            var bytes=Convert.FromBase64String(s.PadRight((s.Length+3)/4*4,'='));
            if(bytes.Length<7||bytes[0]!=120)throw new InvalidDataException("Invalid PoB");
            using(var zip=new DeflateStream(new MemoryStream(bytes,2,bytes.Length-6),CompressionMode.Decompress))s=Limited(zip);
        }
        var result=new List<Route>();
        using(var reader=XmlReader.Create(new StringReader(s),new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=Max})){
            var doc=XDocument.Load(reader);
            Reference=ReadReference(doc);
            var specs=doc.Descendants("Spec").Where(a=>a.Attribute("nodes")!=null).Take(100).ToArray();
            foreach(var spec in specs){
                var keys=new List<string>();int misses=0;
                foreach(var field in spec.DescendantsAndSelf().Attributes("nodes"))
                    foreach(string part in field.Value.Split(',')){
                        int id;Site n;if(!int.TryParse(part,out id))continue;
                        if(Vision.BySkill.TryGetValue(id,out n))keys.Add(n.Id);else if(id!=54447&&id!=40721)misses++;
                    }
                string title=(string)spec.Attribute("title");
                result.Add(new Route{Name="PoB • "+(string.IsNullOrWhiteSpace(title)?"Tree "+(result.Count+1):title),Ids=keys.Distinct().ToArray(),Unknown=misses});
            }
        }
        return result;
    }
}
}
