using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Interop;
using EmberAura;
namespace Ember {
public class IntegratedTests {
    public static void Run(string dir,Action<bool,string> expect){
        bool ready=false;
        expect(!Overlay.Edge(ref ready,true,true),"ignore held chord on focus");
        Overlay.Edge(ref ready,false,false);
        expect(Overlay.Edge(ref ready,true,true),"manual key press");
        for(int t=0;t<100;t++)if(Overlay.Edge(ref ready,true,true))throw new Exception("repeated snapshot");
        Overlay.Edge(ref ready,false,false);
        expect(!Overlay.Edge(ref ready,true,false)&&!Overlay.Edge(ref ready,true,true),"no activation by changing modifier");
        var serializer=new System.Web.Script.Serialization.JavaScriptSerializer();
        var legacy=serializer.Deserialize<Progress>("{\"Stage\":1,\"Level\":17,\"Auto\":true,\"Detect\":true,\"ShopAuto\":true,\"SkillsAuto\":true}");
        expect(!legacy.LogConsent&&!legacy.AuraEnabled&&legacy.Stage==1,"migration is opt-in");
        string path=Path.Combine(dir,"progress.json");
        Overlay.WriteProgress(path,legacy);
        legacy.Calibrations[Combat.Key(1,17)]=new Calibration{Bind="Q",Cap=8};
        legacy.SupportsChecked.Add("ember|support");
        Overlay.WriteProgress(path,legacy);
        var saved=serializer.Deserialize<Progress>(File.ReadAllText(path));
        expect(saved.Calibrations[Combat.Key(1,17)].Bind=="Q"&&saved.SupportsChecked.Count==1&&File.Exists(path+".before-5.1"),"settings and backup");
        expect(!File.ReadAllText(path).Contains("SkillsAuto"),"no recurring OCR preference");
        var m=new Meter();
        m.Tick(0,true);m.Tick(.05,false);m.Tick(.4,false);expect(m.Count==1,"tap");
        m.Tick(.41,true);m.Tick(.46,false);m.Tick(.83,false);expect(m.Count==2,"recast");
        m.Tick(1.2,false);m.Tick(1.6,false);m.Tick(1.85,false);expect(m.Count==2,"refresh");
        m.Tick(2.12,false);expect(m.Count==1&&m.Releasing,"one projectile released");m.Tick(2.23,false);expect(m.Count==0,"expiry");
        m.Reset();for(int k=0;k<=200;k++)m.Tick(k/50.0,true);expect(m.Full,"held cap");
        m.Tick(5,true);expect(m.Count==0,"suspension reset");
        new Calibration{Gain=3,Cap=9}.Apply(m);
        for(int k=0;k<=65;k++)m.Tick(k/50.0,true);expect(m.Full,"projectile gain");
        expect(Combat.Key(0,20)==""&&Combat.Key(1,13)=="","spark");
        expect(Combat.Key(1,14)!=""&&Combat.Key(1,14)!=Combat.Key(2,41),"changed timing");
        expect(Combat.Key(2,41)==Combat.Key(6,70)&&Combat.Key(7,80)!=Combat.Key(6,70),"carry links");
        var p=new Progress{Level=17,Stage=1,AuraEnabled=true};
        p.Calibrations.Add(Combat.Key(1,17),new Calibration{Bind="Q",Cap=9});
        p.Calibrations.Add("corrupt",new Calibration{Bind="unknown"});
        Combat.Restore(p,true);
        expect(p.Calibrations.Count==1&&Combat.Status(p)=="On","valid preset");
        p.Stage=2;expect(Combat.Status(p)=="On • base"&&Combat.Setting(p,Combat.Key(2,17)).Bind=="Q","carry binding when links change");
        if(!Overlay.Silent){
        var hud=new Hud();var fixture=new Window{Width=960,Height=600,ShowInTaskbar=false,ShowActivated=false,WindowStyle=WindowStyle.None,Left=-8000,Top=-8000};
        fixture.Show();var handle=new WindowInteropHelper(fixture).Handle;
        expect(!Scanner.IsGame(handle),"ignore non-game");
        expect(hud.Place(handle,.77,1)&&hud.IsVisible&&hud.Passthrough,"meter placement");
        hud.Hide();
        expect(hud.Place(handle,.65,1.4)&&hud.IsVisible&&hud.Passthrough,"rescale");
        hud.Close();
        var fresh=new Progress{Stage=0,Level=1};Combat.StartDefaults(fresh);
        expect(fresh.AuraEnabled&&Combat.Setting(fresh,"").Bind=="Right mouse","fresh right mouse enabled without stage gating");
        var playback=new Combat(null,fresh);
        playback.ProcessCast(handle,0,true);
        expect(playback.Visible&&playback.Estimated==0,"first press after focus shows pending cast");
        playback.ProcessCast(handle,.03,false);playback.ProcessCast(handle,.42,false);
        expect(playback.Visible&&playback.Estimated==1,"one tap counted");
        for(int i=1;i<=5;i++)playback.ProcessCast(handle,.42+i*.3,false);
        expect(!playback.Visible&&playback.Estimated==0,"empty meter hides");
        fresh.Stage=2;fresh.Level=41;playback.Refresh();
        for(int i=0;i<140;i++)playback.ProcessCast(handle,2+.025*i,true);
        expect(playback.Visible&&playback.Estimated==8,"held cast after act change");
        playback.Pause();expect(!playback.Visible,"focus loss clears");playback.Close();
        fresh.AuraEnabled=false;Combat.StartDefaults(fresh);expect(!fresh.AuraEnabled,"honor pause");
        bool armed=false,down=false;
        expect(!Combat.Press(ref armed,ref down,true),"no snapshot from held button on focus");
        Combat.Press(ref armed,ref down,false);
        expect(Combat.Press(ref armed,ref down,true),"one capture for intentional press");
        for(int i=0;i<200;i++)if(Combat.Press(ref armed,ref down,true))throw new Exception("Repeated buff capture");
        var region=BuffLens.Region(new Frame{X=-1920,Y=100,Width=1920,Height=1080});
        expect(region.X==-1920&&region.Y==100&&region.Width==553&&region.Height==97,"top-left crop anchored to game");
        var shifted=BuffLens.Region(new Frame{X=400,Y=100,Width=1280,Height=720},75,15);
        expect(shifted.Right==1680&&shifted.Top==100&&shifted.Height==108,"shifted crop stays inside client");
        var strip=new Hud(true);
        var sample=System.Windows.Media.Imaging.BitmapSource.Create(518,91,96,96,System.Windows.Media.PixelFormats.Bgr32,null,new byte[518*91*4],518*4);
        expect(strip.PlaceStrip(handle,sample,.77,1)&&strip.IsVisible&&strip.Passthrough,"buff strip placement");
        strip.ClearStrip();expect(!strip.IsVisible,"strip hidden");strip.Close();fixture.Close();
        }
        string folder=Loot.Folder;Loot.Folder=Path.Combine(dir,"Filters");
        foreach(int i in new[]{0,1,2,3})foreach(bool sound in new[]{true,false}){
            string data=Loot.Make(i,sound,true);
            int start=data.IndexOf("# Focus /",StringComparison.Ordinal),end=data.IndexOf(Loot.End,StringComparison.Ordinal);
            int custom=data.IndexOf(Loot.Start,StringComparison.Ordinal);
            expect(data.Remove(custom,end+Loot.End.Length-custom)==Loot.Original(i),"focus preserves source");
            string block=data.Substring(start,end-start);
            expect(block.Contains("Rarity Normal Magic")&&block.Contains("Sockets 0")&&block.Contains("Quality 0"),"narrow hide");
            expect(!block.Contains("Divine Orb")&&!block.Contains("Gem")&&!block.Contains("Unique")&&block.Contains("StackSize 1")== (i!=0),"currency and gem protection");
            expect(Loot.Install(i,sound,true).StartsWith("Installed")&&Loot.Install(i,sound,true).StartsWith("Already"),"focus preset");
        }
        expect(Loot.Style(new Progress())=="Tight","stricter default installer selection");
        foreach(int i in new[]{0,1,2,3})foreach(bool sound in new[]{true,false}){
            string data=Loot.Make(i,sound,false,true);
            int start=data.IndexOf(Loot.Start,StringComparison.Ordinal),end=data.IndexOf(Loot.End,StringComparison.Ordinal);
            string block=data.Substring(start,end-start);
            string[] hides=block.Split(new[]{"\nHide\n"},StringSplitOptions.None).Skip(1).ToArray();
            expect(data.Remove(start,end+Loot.End.Length-start)==Loot.Original(i,true),"exact NeverSink source");
            expect(data.Contains(i==0?"# TYPE:     3-STRICT":"# TYPE:     4-VERY-STRICT"),"one step stricter");
            expect(block.Contains("MIT License")&&block.Contains("PlayAlertSound")==sound,"Tight licence and alert");
            expect(block.IndexOf(i<2?"Voltaic Staff":i==2?"Tasalian Focus":"Stoic Sceptre",StringComparison.Ordinal)<block.IndexOf("\nHide\n",StringComparison.Ordinal)&&block.Contains(i<2?"Voltaic Staff":"Siphoning Wand"),"build weapons before hides");
            expect(hides.Length==5&&hides.All(h=>h.Contains(i==0?"AreaLevel <= 64":"AreaLevel >= 65")),"five scoped hides");
            expect(hides.Take(4).All(h=>h.Contains("Sockets 0")&&h.Contains("Quality 0")&&h.Contains("Rarity ")&&!h.Contains("Unique")&&!h.Contains("Currency")),"only plain gear");
            expect(hides.Last().Contains("StackSize 1")&&hides.Last().Contains(i==0?"BaseType == \"Scroll of Wisdom\"\n":"BaseType == \"Scroll of Wisdom\" \"Orb of Transmutation\" \"Orb of Augmentation\"\n"),"exact supply list");
            expect(i==0?block.Contains("AreaLevel <= 20")&&block.Contains("AreaLevel <= 35"):!block.Contains("Class == \"Rings\"")&&!block.Contains("Caster candidates"),"narrowed levelling highlights");
            expect(Loot.Install(i,sound,false,true).StartsWith("Installed")&&Loot.Install(i,sound,false,true).StartsWith("Already"),"Tight install and repeat");
        }
        Loot.Folder=folder;
        var pins=new Dictionary<string,string>();
        var visit=new ShopVisit{Reserve=100};
        Func<int?,string,Menu> check=(wallet,price)=>{
            var item=Verdict.Check("Rarity: Magic\nSwift Boots\n--------\n15% increased Movement Speed",1,17);
            var menu=new Menu{Kind="Vendor",Buying=true,Wallet=wallet,Price=price,Item=item};
            visit.Observe(new Frame{Panel=menu,Level=17},pins,1);return menu;
        };
        expect(!check(null,"Cost: 170 Gold").IsTop,"unknown wallet");
        expect(!check(500,null).IsTop,"unknown price");
        expect(!check(240,"Cost: 170 Gold").IsTop,"reserve");
        expect(check(270,"Cost: 170 Gold").IsTop,"exact reserve");
        var history=new List<string>();
        expect(Steps.Next(0,history).Id=="spells18","campaign start");
        expect(Steps.Next(1,history).Id=="spells3","Act 2 first connection");
        history.Add("spells3");expect(Steps.Next(1,history).Id=="spells12","Act 2 second connection");
        for(int stage=0;stage<6;stage++){
            history.Clear();Pick pick;
            while((pick=Steps.Next(stage,history))!=null){
                expect(!history.Contains(pick.Id)&&pick.Id!="jewel_slot1972","valid step");
                if(stage>0||history.Count>0)expect(Vision.ById[pick.Id].Links.Any(id=>history.Contains(id)||stage>0&&Steps.MainRoute(stage-1).Contains(id)),"connected step");
                history.Add(pick.Id);
            }
        }
        expect(Steps.Next(9,history)==null,"no invented Archmage spend");
        var ember=Plan.All[1].skills.First(x=>x.Label=="Ember Fusillade");
        expect(Priority.SupportHint(1,ember,ember.support_skills[0]).Contains("Spark"),"reuse support");
    }
}
}
