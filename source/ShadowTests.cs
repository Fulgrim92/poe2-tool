using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Collections.Generic;
using System.Linq;
using System.Web.Script.Serialization;

namespace Ember {
internal static class ShadowTests {
    static string Decode(string link){
        var data=Convert.FromBase64String(link.Split('/').Last().Replace('-','+').Replace('_','/'));
        using(var stream=new MemoryStream(data))
        using(var zip=new GZipStream(stream,CompressionMode.Decompress))
        using(var reader=new StreamReader(zip))return reader.ReadToEnd();
    }
    public static void Run(Action<bool,string> expect,string staff,string boots){
        var keys=new MenuKeys();
        expect(keys.Next(1,false,false)==null,"suppress keys held at startup");
        keys.Next(0,false,false);
        expect(keys.Next(1,false,false)=="Tree","P edge");
        for(int i=0;i<100;i++)if(keys.Next(1,false,false)!=null)throw new Exception("Repeated open");
        keys.Next(0,false,false);expect(keys.Next(2,false,false)=="Skills","G edge");
        keys.Next(0,false,false);expect(keys.Next(4,false,false)=="Inventory","I edge");
        keys.Next(0,false,false);expect(keys.Next(4,true,true)==null,"no inspection conflict");
        keys.Next(0,false,false);expect(keys.Next(8,false,false)==null,"F alone");
        keys.Next(0,false,false);expect(keys.Next(8,true,false)=="Vendor","shop shortcut");
        expect(keys.Next(16,false,false)=="Cancel","esc");
        var lines=new List<ReadLine>{new ReadLine{X=.1,Y=.1,Text="Buy or Sell"}};
        Func<Menu> classify=()=>Menu.Classify(lines,1,18,true,true);
        expect(!classify().ShopSearch,"header by itself");
        lines.Add(new ReadLine{X=.7,Y=.1,Text="Inventory"});
        var f=new Frame{Panel=classify()};expect(MenuKeys.Matches("Vendor",f),"purchase menu");
        expect(!MenuKeys.Matches("Tree",f)&&!MenuKeys.Matches("Skills",f),"wrong menu");
        lines.Add(new ReadLine{X=.15,Y=.07,Text="Stash"});
        expect(!classify().ShopSearch,"stash rejection");
        lines.RemoveAt(2);
        foreach(var text in new[]{"Disenchant Items","Gamble","Buyback"}){
            lines[0].Text=text;expect(!classify().ShopSearch,"exclude "+text);
        }
        lines.RemoveAt(0);expect(classify()==null,"inventory cannot enable vendor search");
        var pins=new Dictionary<string,string>();
        for(int s=0;s<10;s++){
            var items=Market.Targets(s,100,15,pins);expect(items.Count>0,"targets "+s);
            foreach(var item in items){
                string url=item.Link("A League");
                expect(url.StartsWith("https://www.pathofexile.com/trade2/search/poe2/A%20League/"),"trade origin");
                string json=Decode(url);
                var obj=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(json);
                expect(obj.ContainsKey("status")&&obj.ContainsKey("filters")&&json.Contains("securable")&&json.Contains("exalted")&&json.Contains("\"max\":100"),"trade criteria");
                expect(item.Name!=null||item.Mods.Count>0&&item.Mods.All(m=>m.Value>0&&json.Contains(m.Id)),"no empty upgrades");
            }
            foreach(string regex in Overlay.VendorPatterns(s,25))expect(regex.Length<=58&&regex[0]=='"'&&regex.Last()=='"'&&new System.Text.RegularExpressions.Regex(regex.Trim('"')).IsMatch("spell skills movement speed maximum mana"),"short pattern");
        }
        expect(!Market.ValidLeague("../a")&&!Market.ValidLeague("x?y")&&!Market.ValidLeague("")&&Market.ValidLeague("Standard"),"league validation");
        var v=Verdict.Check(staff,1,18);
        var currency=Market.Currency("Item Class: Stackable Currency\r\nRarity: Currency\r\nExalted Orb\r\n--------\r\nStack Size: 1/20");
        expect(currency!=null&&Decode(currency.Link("Standard")).Contains("\"type\":\"Exalted Orb\""),"currency query");
        expect(Market.Currency("Rarity: Currency\nhttp://unsafe\n--------")==null,"reject malformed currency");
        var price=Market.Compare(v,staff);string decoded=Decode(price.Link("Standard"));
        expect(!decoded.Contains("Flame Call")&&!decoded.Contains("req_filters")&&decoded.Contains("591105508")&&decoded.Contains("weapon.staff"),"comparable rare");
        string unique="Item Class: Rings\nRarity: Unique\nDream Fragments\nSapphire Ring\n--------\n+20 to maximum Mana";
        expect(Decode(Market.Compare(Verdict.Check(unique,9,97),unique).Link("Standard")).Contains("Dream Fragments"),"exact unique name");
        pins["Boots"]=boots.Replace("10%","5%");
        var needs=Market.Targets(1,18,3,pins);
        expect(needs.First().Slot=="Boots"&&needs.First().Mods.Any(a=>a.Value>5&&a.Id=="2250533757"),"pin changes priority");
        var pin=Verdict.Check(pins["Boots"],1,18);
        var offers=Quote.Parse(string.Join("\r\n\r\n",new[]{boots+"\nNote: ~price 2 exalted",boots+"\n~b/o 5 ex",boots+"\nPrice: 3 Exalted Orbs",boots+"\n~price 1 divine"}),1,18);
        expect(offers.Count==4&&Quote.Summary(offers).Contains("median 3 ex")&&Quote.Summary(offers).Contains("1 div"),"currency isolation");
        expect(offers[0].Qualifies(pin,3)&&!offers[1].Qualifies(pin,3)&&!offers[3].Qualifies(pin,3),"budget checks");
        expect(!Quote.Read(boots,1,18).Qualifies(pin,3)&&!offers[0].Qualifies(null,3),"unpriced and unpinned");
        expect(!Quote.Read(boots.Replace("17%","16%")+"\n~price 1 ex",1,18).Qualifies(pin,3),"protect resists");
        expect(Quote.Parse("unrelated",1,18).Count==0,"ignore unrelated clipboard");
        expect(Quote.Read(unique,9,97).Group!="Ring","unique group separated");
        expect(!Quote.Read(boots.Replace("Rarity: Magic","Rarity: Unique")+"\n~price 1 ex",1,18).Qualifies(pin,2),"unique effects need review");
        expect(!Quote.Read(boots+"\nRequires Level 65\n~price 2 ex",1,18).Qualifies(pin,3),"required level gate");
        string low="Item Class: Boots\nRarity: Normal\nSandals\n--------\nItem Level: 8";
        foreach(string raw in new[]{staff,unique,low+"\nSockets: S",low+"\nQuality: +2%",low+"\nUnidentified",low+"\nCorrupted"}){
            expect(!Market.Review(raw,Verdict.Check(raw,1,18),pin).StartsWith("Sell candidate"),"protect item");
        }
        expect(Market.Review(low,Verdict.Check(low,1,18),pin).StartsWith("Sell candidate"),"plain candidate");
        expect(!Market.Review(low,Verdict.Check(low,1,18),null).StartsWith("Sell"),"no pin");
        f=new Frame();
        foreach(var id in Plan.All[2].Ids)f.Nodes[id]=new Spot();
        f.Nodes["spells18"].Gold=true;
        f.Choice=Priority.Passive(f,2);
        var path=ShadowRoute.Steps(f,2);
        expect(path.Count>=2&&path.Count<=3&&path[0]==f.Choice.Id&&path.All(x=>!f.Nodes[x].Gold),"planned path");
        for(int i=1;i<path.Count;i++)expect(Vision.ById[path[i-1]].Links.Contains(path[i]),"route connectivity");
        f.Nodes.Remove(path[1]);expect(!ShadowRoute.Steps(f,2).Contains(path[1]),"no missing bridge");
    }
}
}
