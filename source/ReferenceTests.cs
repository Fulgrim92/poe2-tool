using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Ember {
public static partial class IconLibrary {
    internal static void Simulate(Action<bool,string> expect,BitmapSource sample){
        int count=0,loads=0;
        var link=Find("SkillGemEmberFusillade");
        read=url=>{Interlocked.Increment(ref loads);if(url!=link.WebUrl)throw new IOException();return sample;};
        try{
            SetOnline(true);
            var frame=new DispatcherFrame();
            Action done=()=>{if(++count==3)frame.Continue=false;};
            var widget=Overlay.Icon(link.Title,32);
            Request(link.Key,done);Request(Button(8),()=>done());Request("Spark",()=>done());
            var limit=new DispatcherTimer{Interval=TimeSpan.FromSeconds(4)};
            limit.Tick+=delegate{frame.Continue=false;};
            limit.Start();Dispatcher.PushFrame(frame);limit.Stop();
            expect(count==3&&loads==2,"shared requests and dispatcher");
            expect(State(Find("Spark"))=="Unavailable"&&Source("Spark")==null,"unavailable fallback");
            expect(State(link)=="Online"&&Source(Button(8))==sample,"online shared artwork");
            expect(widget.Child is Image&&((Image)widget.Child).Source==sample,"replace placeholder on arrival");
            expect(!File.Exists(Path.Combine(Folder,link.FileName)),"online viewer memory only");
            var crop=Crop(sample,new Int32Rect(1,1,16,16));Assign(link,crop);
            expect(Direct(link)&&Source(Button(8))==crop&&State(link)=="Assigned","personal image wins");
            Remove(link);expect(Source(link.Key)==sample,"restore online reference");
            Reload();expect(State(Find("Spark"))=="Linked","retry available");
            SetOnline(false);
            expect(File.Exists(OfflinePath)&&Source(link.Key)==null,"offline preference");
        }finally{Online=false;read=Fetch;}
    }
}
public partial class Overlay {
    static void ReferenceChecks(string dir,Action<bool,string> expect){
        IconLibrary.Folder=Path.Combine(dir,"TestIcons");
        var rows=IconLibrary.Rows;
        expect(!IconLibrary.Online,"tests are offline");
        expect(rows.Count(r=>r.WebUrl!=null)==306,"reference coverage");
        foreach(var c in new[]{"Skills","Supports","Equipment","Passives","Slots"})
            expect(rows.Where(r=>r.Category==c).All(r=>r.WebUrl!=null&&r.Page!=null),"source for "+c);
        expect(rows.Count(r=>r.Category=="Quick bar"&&r.WebUrl!=null)==12,"shortcut coverage");
        expect(rows.Count(r=>r.Category=="Skills")==20&&rows.Count(r=>r.Category=="Supports")==36,"gem counts");
        expect(rows.Count(r=>r.Category=="Passives")==195&&rows.Count(r=>r.Category=="Equipment")==32,"build counts");
        foreach(var row in rows.Where(r=>r.WebUrl!=null)){
            expect(new Uri(row.WebUrl).Host=="cdn.poe2db.tw"&&IconLibrary.Find(row.Key)==row,"lookup "+row.Key);
        }
        expect(IconLibrary.Find("Passive-spells33").WebUrl.EndsWith("/damagespells.webp"),"Potent Incantation");
        expect(IconLibrary.Find("Ember Fusillade").WebUrl.EndsWith("/sorceressblazingcluster.webp"),"Ember match");
        expect(IconLibrary.Find("Prolonged Duration II").Page.EndsWith("_II"),"support tier");
        expect(IconLibrary.Find("SorceressBlazingCluster")==IconLibrary.Find("SkillGemEmberFusillade"),"PoB art alias");
        expect(IconLibrary.Find("Fire Damage")==null,"ambiguous passive label");
        var png=Path.Combine(dir,"Quick-Flame.png");var example=IconLibrary.ReadFile(png,true);
        var image=IconLibrary.Crop(example,new Int32Rect(1,1,48,48));
        var entry=IconLibrary.Find("Ember Fusillade");
        IconLibrary.Assign(entry,image);IconLibrary.Reload();
        expect(IconLibrary.Source(entry.Key).PixelWidth==48&&IconLibrary.Source(IconLibrary.Button(8))==IconLibrary.Source(entry.Key),"local aura");
        expect(Icon(entry.Title,36).Child is Image,"card artwork");
        var zip=Path.Combine(dir,"synthetic.zip");
        using(var file=File.Create(zip))using(var pack=new ZipArchive(file,ZipArchiveMode.Create)){
            foreach(var name in new[]{"skills/Ember Fusillade.png","Firestorm.png","a/Spark.png","b/SkillGemSpark.png","../Frost Bomb.png","Other.png"}){
                using(var output=pack.CreateEntry(name).Open())using(var stream=File.OpenRead(png))stream.CopyTo(output);
            }
        }
        IconLibrary.Import(zip);
        expect(IconLibrary.Source(entry.Key).PixelWidth==48&&IconLibrary.Source("Firestorm")!=null,"import respects existing");
        expect(IconLibrary.Source("Spark")==null&&IconLibrary.Source("Frost Bomb")==null,"duplicate and traversal skipped");
        IconLibrary.Remove(entry);IconLibrary.Remove(IconLibrary.Find("Firestorm"));
        var fileName=Path.Combine(dir,"Reference-checklist.tsv");IconLibrary.Export(fileName);
        expect(File.ReadAllLines(fileName).Length==rows.Count+1,"checklist");
        IconLibrary.Simulate(expect,image);
        var ed=new IconEditor();var v=(FrameworkElement)ed.Content;v.Width=853;v.Height=665;
        Picture(v,Path.Combine(dir,"Icons.png"),1);ed.Close();
        try{
            using(var stream=new MemoryStream(Convert.FromBase64String("UklGRiIAAABXRUJQVlA4IBYAAAAwAQCdASoBAAEADsD+JaQAA3AAAAAA"))){
                var dot=IconLibrary.DecodeWeb(stream);
                Console.WriteLine("WebP decoder test "+dot.PixelWidth+" x "+dot.PixelHeight);
            }
        }catch(Exception e){Console.WriteLine("WebP decoder unavailable. "+e.Message);}
    }
}
}
