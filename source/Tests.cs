using System;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
namespace Ember {
public class Tests {
    static int n;
    static void Expect(bool ok,string msg){if(!ok)throw new Exception(msg);n++;}
    public static void Run(Overlay win){
        string dir=Path.Combine(Environment.CurrentDirectory,"Run-"+Guid.NewGuid().ToString("N").Substring(0,8));
        Directory.CreateDirectory(dir);
        Plan.Folder=Path.Combine(dir,"BuildPlanner");
        Expect(Plan.Install()==10,"installation");
        Expect(Plan.Install()==10,"idempotence");
        var js=new JavaScriptSerializer();
        for(int i=0;i<10;i++){
            var orig=Plan.All[i];
            var dest=js.Deserialize<Plan>(File.ReadAllText(Plan.FileAt(i)));
            Expect(dest.name==Plan.Title(i),"name");
            using(var sr=new StreamReader(typeof(Plan).Assembly.GetManifestResourceStream("p"+(i+1)))){
                string restored=File.ReadAllText(Plan.FileAt(i)).Replace(js.Serialize(dest.name),js.Serialize(orig.name));
                Expect(sr.ReadToEnd()==restored,"data "+i);
            }
            Expect(orig.Ids.Count()==new[]{17,36,55,71,77,80,116,124,139,139}[i],"ids");
            Expect(orig.skills.All(g=>!string.IsNullOrEmpty(g.Label)),"skills");
        }
        var backup=Plan.FileAt(0);
        File.WriteAllText(backup,"test file");Expect(Plan.Install()==9&&File.ReadAllText(backup)=="test file","keep existing");
        File.WriteAllText(backup,Plan.Data[0]);
        Expect(Plan.All[2].skills.First(g=>g.Label=="Firestorm").Min==41,"level");
        var p=new Progress{Log=Path.Combine(dir,"Client.txt")};
        var r=new LogReader();File.WriteAllText(p.Log,"[DEBUG Client 123] Generating level 1 area \"G1_1\" with seed 1\n[INFO Client 123] Player (Sorceress) is now level 2\n");
        Expect(r.Read(p,true)&&p.Level==2,"log seed");
        File.AppendAllText(p.Log,"[DEBUG Client 123] Generating level 17 area \"G2_town\" with seed 1\n[INFO Client 123] Player (Stormweaver) is now level 2");
        Expect(r.Read(p,false)&&p.Stage==1&&p.Level==2,"partial line");
        File.AppendAllText(p.Log,"5\n[DEBUG Client 123] Generating level 2 area \"G1_2\" with seed 1\n[INFO Client 123] Player (Warrior) is now level 31\n");
        Expect(r.Read(p,false)&&p.Level==25&&p.Stage==1,"backtrack");
        p.Auto=false;File.AppendAllText(p.Log,"[INFO Client 123] Player (Stormweaver) is now level 26\n");Expect(!r.Read(p,false)&&p.Level==25,"manual");
        string staff="Item Class: Staves\nRarity: Rare\nFlame Call\nVoltaic Staff\n--------\nRequirements:\nLevel: 14\n--------\nItem Level: 35\n--------\n+2 to Level of all Fire Spell Skills\n50% increased Spell Damage\n12% increased Cast Speed";
        var v=Verdict.Check(staff,1,22);
        Expect(v.Text=="Consider buying"&&v.Score==103,"staff check "+v.Score);
        Expect(Verdict.Check(staff,0,2).Text=="Wait for level 14","req");
        Expect(Verdict.Check(staff,0,16).Score==59,"fire gate");
        string boots="Item Class: Boots\nRarity: Magic\nSwift Sandals\n--------\n10% increased Movement Speed\n+17% to Cold Resistance";
        Overlay.TestPriceShortcut(Expect,boots);
        MarketEstimateTests.Run(dir,boots,Expect);
        Expect(Verdict.Check(boots,0,6).Score==57,"boots");
        Expect(!Verdict.Check("Unrelated clipboard contents",0,10).Valid,"non item");
        Expect(!Verdict.Check(staff.Replace("Staves","Bows"),0,10).Valid,"bow");
        Expect(Verdict.Check(boots.Replace("10% increased Movement Speed","20% increased Attack Speed"),0,6).Score==17,"attack speed");
        Expect(Verdict.Check(staff.Replace("Fire Spell","Lightning Spell"),0,16).Score==95,"lightning starter");
        Expect(Verdict.Check(staff+"\nGain 22% of Damage as Extra Fire Damage",9,97).Score==120,"extra damage");
        ShadowTests.Run(Expect,staff,boots);
        LevelTests.Run(dir,Expect);
        TreeOverlayTests.Run(Expect);
        TimingTests.Run(Expect);
        TimingTests.Preview(dir);
        IntegratedTests.Run(dir,Expect);
        for(int i=0;i<10;i++)for(int t=0;t<3;t++)win.Screenshot(Path.Combine(dir,"stage"+i+"-"+t+".png"),t,i,new[]{2,16,41,46,54,60,67,77,90,97}[i],staff);
        for(int i=3;i<6;i++)win.Screenshot(Path.Combine(dir,"aux"+i+".png"),i,1,22,"");
        win.Screenshot(Path.Combine(dir,"blank.png"),2,0,2,"");
        win.Screenshot(Path.Combine(dir,"sources.png"),6,0,6,"");
        win.Screenshot(Path.Combine(dir,"build.png"),10,1,18,"");
        win.Screenshot(Path.Combine(dir,"start.png"),10,0,8,"");
        win.Screenshot(Path.Combine(dir,"mid.png"),15,2,41,"");
        win.Screenshot(Path.Combine(dir,"maps.png"),12,9,97,"");
        win.Screenshot(Path.Combine(dir,"reference.png"),13,9,97,"");
        win.Screenshot(Path.Combine(dir,"passives.png"),23,1,22,"");
        win.Screenshot(Path.Combine(dir,"level6.png"),23,0,6,"");
        win.Screenshot(Path.Combine(dir,"campaign.png"),25,0,10,"");
        win.RightMousePreview();
        win.Screenshot(Path.Combine(dir,"aura.png"),28,1,17,"");
        win.Screenshot(Path.Combine(dir,"auraLate.png"),28,7,77,"");
        win.Screenshot(Path.Combine(dir,"trade.png"),29,1,18,staff);
        win.ExampleOffers(Path.Combine(dir,"offers.png"),boots,Expect);
        win.Screenshot(Path.Combine(dir,"tools.png"),26,1,18,"");
        win.Screenshot(Path.Combine(dir,"filters.png"),27,0,10,"");
        win.Screenshot(Path.Combine(dir,"gems.png"),21,1,18,"");
        win.Screenshot(Path.Combine(dir,"supports.png"),31,1,18,"");
        win.Data.Sync(1,18);
        win.Data.Record(new Menu{Kind="Vendor",Item=v},null);
        win.Screenshot(Path.Combine(dir,"gear.png"),22,1,18,"");
        Extras.Run(dir,Expect);
        ScreenTests.Run(dir,Expect);
        var choices=Route.Decode("eJyzCUgsyfBPcyrNzEnJzEs3srMJKUpNtbMJLkhNVijJLMlJtVVyTC5RMFRSyMtPSS22VTIxN7bUMbSwMDHVMTUxMTHXMTQwtDRS0kfV45tYUIxNiyUYgFTrQyzSR3cAAJ1cKwA");
        Expect(choices.Count==2&&choices[0].Ids.Length==3&&choices[1].Unknown==1,"PoB decode");
        Expect(choices[0].Ids[0]=="spells18","PoB skill mapping");
        for(int i=0;i<10;i++){
            var imported=Route.Decode(Plan.Data[i]).Single();
            Expect(imported.Unknown==0&&imported.Ids.SequenceEqual(Plan.All[i].Ids),"MultiTool import");
        }
        Route.Set(0,p,choices[0]);
        Expect(Plan.All[0].Ids.Count()==3,"target change");
        Route.Set(0,p,null);
        Expect(Plan.All[0].Ids.Count()==17,"target restore");
        VisionTests.Run(dir);
        win.BarChecks(dir,Expect);
        if(!Overlay.Silent)win.SmokeTest();
        File.WriteAllText(Path.Combine(dir,"PASS.txt"),n+" assertions passed, planner, detection and route previews rendered.");
        Console.WriteLine(dir+"   "+n+" checks passed.");
    }
}
}
