using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Web.Script.Serialization;
namespace Ember {
public class LevelTests {
    public static void Run(string dir,Action<bool,string> expect){
        var p=new Progress();
        expect(p.TreeOnP&&!p.ShadowMenus,"P works independently on first start");
        var old=new JavaScriptSerializer().Deserialize<Progress>("{\"Level\":19,\"Stage\":1,\"ShadowMenus\":false}");
        expect(old.TreeOnP&&old.BonusOverride==-1&&old.Level==19,"legacy migration");
        var f=new Frame();
        var atOne=LevelRoute.For(p,0,1,true);
        expect(atOne.Due.Count==0&&atOne.PickVisible(f)==null,"no point before level 2");
        List<string> previous=new List<string>();
        for(int i=0;i<10;i++){
            var r=LevelRoute.For(p,i,100,false);
            var prior=new HashSet<string>();
            foreach(string id in r.Order){
                expect(id=="spells18"||Vision.ById[id].Links.Any(prior.Contains),"connected "+id);
                expect(prior.Add(id)&&!id.StartsWith("Ascendancy")&&Vision.ById[id].Rank!=3&&
                    !id.StartsWith("jewel_slot19")&&(r.Bridges.Contains(id)||Plan.All[i].passives.Any(a=>a.id==id&&a.weapon_set==0)),"safe route "+id);
            }
            Console.WriteLine("Route "+i+"  "+r.Order.Count+" connected, "+r.Bridges.Count+" inferred");
            if(i<=5){
                expect(r.Order.Take(previous.Count).SequenceEqual(previous),"preserve act route "+i);
                expect(r.Order.Count==new[]{17,34,51,67,73,76}[i],"campaign connected "+i+" count "+r.Order.Count);
            }
            previous=r.Order;
        }
        for(int i=1;i<=82;i++){
            var r=LevelRoute.For(p,0,i,true);
            expect(r.Due.Count==Math.Min(76,i-1)&&!r.Due.Contains(r.Later),"level cap "+i);
        }
        var active=LevelRoute.For(p,0,6,true);
        foreach(var id in active.Order)f.Nodes[id]=new Spot{Gold=active.Order.IndexOf(id)<4};
        expect(active.PickVisible(f).Id=="witch_sorceress_notable1"&&active.Steps.Count==1,"level six reaches Raw Power");
        f.Nodes["witch_sorceress_notable1"].Gold=true;
        expect(active.PickVisible(f)==null&&active.Steps.Count==0,"do not overspend");
        p.Cleared.Add("G1_11");p.Cleared.Add("G1_11");p.Cleared.Add("G1_2");
        active=LevelRoute.For(p,0,6,true);
        expect(active.Budget==7&&active.PickVisible(f)!=null&&active.Steps.Count<=2&&active.Steps.All(active.Due.Contains),"reward counted once");
        f.FreePoints=0;expect(active.PickVisible(f)==null,"zero free points");
        f.FreePoints=1;expect(active.PickVisible(f)!=null&&active.Steps.Count==1,"one free point");
        p.BonusOverride=5;expect(LevelRoute.For(p,0,6,true).Budget==10,"bonus replaces checkpoints");
        p.BonusOverride=-1;
        var header=new Frame();
        LevelRoute.ReadHeader(header,new[]{"Passive Skills","Area Level 62","Character Level: 34","2 Passive Skill Points Available","18 Weapon Set Skill Points"}.Select(t=>new ReadLine{Text=t}));
        expect(header.HeaderLevel==34&&header.FreePoints==2&&header.TreeTitle,"explicit character and points only");
        header=new Frame();
        LevelRoute.ReadHeader(header,new[]{"Level 27 Sorceress","Character Level 80","Weapon Set Points 12","Level 36"}.Select(t=>new ReadLine{Text=t}));
        expect(header.HeaderLevel==0&&!header.FreePoints.HasValue,"ambiguous header");
        var fromLog=new Progress{Auto=true,Log=Path.Combine(dir,"Level.txt")};
        File.WriteAllText(fromLog.Log,"[DEBUG Client 42] Generating level 12 area \"G1_11\" with seed 3\n[INFO Client 42] X (Sorceress) is now level 11\n[INFO Client 42] : You have received 2 Passive Skill Points.\n");
        new LogReader().Read(fromLog,true);
        expect(LevelRoute.For(fromLog,0,fromLog.Level,true).Due.Count==12,"client log level plus earned points");
        byte[] exe=File.ReadAllBytes(typeof(ReleaseInfo).Assembly.Location);
        var record=new ReleaseInfo{version=ReleaseInfo.Label,bytes=exe.Length,sha256=ReleaseInfo.Digest(exe)};
        var info=ReleaseInfo.Parse(new JavaScriptSerializer().Serialize(record));
        expect(!info.Newer(),"identical version");
        string dest=Path.Combine(dir,"Verified.exe");info.Store(dest,exe);
        expect(ReleaseInfo.Digest(File.ReadAllBytes(dest))==info.sha256,"verified standalone");
        bool failed=false;
        try{info.Store(dest,exe);}catch(IOException){failed=true;}
        expect(failed,"never overwrite");
        info.version="7.0.0";expect(info.Newer(),"later release");
        string invalid=Path.Combine(dir,"Rejected.exe");failed=false;
        try{info.Store(invalid,exe);}catch(InvalidDataException){failed=true;}
        expect(failed&&!File.Exists(invalid),"version mismatch");
        info.sha256=new string('0',64);failed=false;
        try{info.Store(invalid,exe);}catch(InvalidDataException){failed=true;}
        expect(failed&&!File.Exists(invalid),"tampered update");
        info.version="../7.0.0";failed=false;
        try{ReleaseInfo.Parse(new JavaScriptSerializer().Serialize(info));}catch(InvalidDataException){failed=true;}
        expect(failed,"reject manifest traversal");
    }
}
}
