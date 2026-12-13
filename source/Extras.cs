using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
namespace Ember {
public class Extras {
    public static void Run(string dir,Action<bool,string> expect){
        var p=new Progress{Level=10};
        p.Consume("2026/12/12 03:52:40 [DEBUG Client 42] Generating level 10 area \"G1_11\"");
        expect(p.AreaName()=="Hunting Grounds"&&p.AreaLevel==10&&p.Tip().Contains("Crowbell"),"zone match");
        p.Consume("[INFO Client 42] : You have received 2 Passive Skill Points.");
        p.Consume("[INFO Client 42] : You have received 2 Weapon Set Passive Skill Points.");
        expect(p.Cleared.Count==1&&!p.Tip().Contains("Crowbell"),"reward");
        p.Consume("2026/12/12 04:52:41 [DEBUG Client 42] Generating level 14 area \"G2_town\"");
        expect(p.Town&&p.Stage==1&&p.Split(0)=="01:00:01","town and split");
        p.Consume("[DEBUG Client 42] Generating level 10 area \"G1_11\"");
        expect(p.Stage==1&&p.AreaName()=="Hunting Grounds","backtracking");
        Func<string,double,double,ReadLine> r=(s,x,y)=>new ReadLine{Text=s,X=x,Y=y,H=.018};
        expect(Stop.Match(4,new[]{r("Blighted Crypt",.75,.12)})=="A5c","area label");
        expect(Stop.Match(4,new[]{r("Blighted Crypt",.12,.12)})==null,"ignore chat");
        var rows=new List<ReadLine>{r("Gemcutting",.1,.1),r("Ember Fusillade",.1,.2),r("Requires Level 24",.1,.22),r("Orb of Storms",.1,.31)};
        var menu=Menu.Classify(rows,1,18,true,true);
        expect(menu.Gates.Count==1&&Priority.Skill(menu,1,18,p).Name=="Orb of Storms","blocked gem fallback");
        rows[2].Text="Requires 67 Int";rows[2].Red=true;
        menu=Menu.Classify(rows,1,18,true,true);
        expect(menu.Gates.Count==1,"attribute warning");
        expect(!Menu.MatchName("efficiency ii","Efficiency I"),"support tier");
        rows[0].Text="Skills";menu=Menu.Classify(rows,1,18,true,true);
        var data=new Evidence();data.Sync(1,18);data.Record(menu,null);
        expect(data.Seen("Orb of Storms")&&!data.Seen("Ember Fusillade"),"one snapshot skips blocked skills");
        data.Sync(1,19);expect(!data.Seen("Orb of Storms"),"expiry");
        rows=new List<ReadLine>{r("Inventory",.8,.1),r("Voltaic Staff",.68,.22),r("Requires Level 14",.68,.26),r("50% increased Spell Damage",.68,.29)};
        menu=Menu.Classify(rows,1,18,true,true);
        expect(menu.Inventory&&menu.Item.Score==35&&Evidence.Compare(1,menu.Item).Contains("1/2"),"inventory comparison");
        expect(Menu.Classify(rows,1,18,true,false)==null,"inventory toggle");
        rows.Add(r("Buy or Sell",.1,.1));rows.Add(r("Cost: 200 Gold",.68,.38));rows.Add(r("Gold: 50",.9,.87));
        menu=Menu.Classify(rows,1,18,true,true);
        var f=new Frame{Panel=menu,Level=18};var visit=new ShopVisit();
        visit.Observe(f,new Dictionary<string,string>(),1);
        expect(menu.Item.Block.Contains("150 gold")&&menu.Top==null,"insufficient gold");
        rows.Last().Text="Gold: 1,200";
        f.Panel=Menu.Classify(rows,1,18,true,true);
        visit.Observe(f,new Dictionary<string,string>(),1);
        expect(f.Panel.IsTop,"affordable");
        rows[2].Red=true;
        f.Panel=Menu.Classify(rows,1,18,true,true);
        visit.Observe(f,new Dictionary<string,string>(),1);
        expect(!f.Panel.IsTop&&f.Panel.Item.Block!=null&&f.Panel.Top==null,"red item");
        string folder=Loot.Folder;Loot.Folder=Path.Combine(dir,"Filters");
        for(int i=0;i<4;i++)foreach(bool sound in new[]{true,false}){
            string output=Loot.Make(i,sound);
            int begin=output.IndexOf(Loot.Start,StringComparison.Ordinal),end=output.IndexOf(Loot.End,StringComparison.Ordinal)+Loot.End.Length;
            string patch=output.Substring(begin,end-begin);
            expect(output.Contains(i==0?"# TYPE:     2-SEMI-STRICT":"# TYPE:     3-STRICT"),"one step tighter");
            expect(Loot.Name(i,sound).Contains(Loot.Base(i)),"distinct filter filename");
            expect(output.Remove(begin,end-begin)==Loot.Original(i),"preserve every NeverSink rule");
            expect(patch.Contains("MIT License")&&patch.Contains("Copyright (c) 2026 NeverSink"),"licence");
            expect(!patch.Contains("Hide")&&patch.Contains("PlayAlertSound")==sound,"filter safety");
            expect(patch.Contains(i<2?"Voltaic Staff":i==2?"Tasalian Focus":"Stoic Sceptre"),"filter preset");
            expect(patch.Split(new[]{"\nShow\n"},StringSplitOptions.None).Skip(1).All(rule=>rule.StartsWith("\tRarity ")&&!rule.Contains("Unique")&&rule.Contains("AreaLevel")&&(rule.Contains("Class ==")||rule.Contains("BaseType =="))),"scoped to normal through rare gear");
            expect(output.Contains("Uncut Spirit Gem")&&output.Contains("Divine Orb")&&output.Contains("VERSION:  1.0.0"),"official base");
            expect(Loot.Install(i,sound).StartsWith("Installed")&&Loot.Install(i,sound).StartsWith("Already"),"filter install");
        }
        Loot.Folder=Path.Combine(dir,"Collision");Directory.CreateDirectory(Loot.Folder);
        string file=Path.Combine(Loot.Folder,Loot.Name(0,true));File.WriteAllText(file,"mine");Loot.Install(0,true);
        expect(File.ReadAllText(file)=="mine","preserve filter");
        Loot.Folder=folder;
    }
}
}
