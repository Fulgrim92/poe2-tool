using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Media.Imaging;
using System.Windows.Interop;
using System.Threading.Tasks;
namespace Ember {
public class ScreenTests {
    public static void Run(string dir,Action<bool,string> expect){
        expect(Coach.Next(0,8).Contains("Raging Spirits"),"Spirit milestone");
        var progress=new Progress{Level=9};
        for(int i=1;i<=6;i++){
            progress.Consume("[DEBUG Client 42] Generating level 12 area \"G"+i+"_1\"");
            expect(progress.Stage==i-1,"act "+i);
        }
        progress.Consume("[DEBUG Client 42] Generating level 65 area \"HideoutFelled\"");
        expect(progress.Stage==5,"hideout is not a map");
        progress.Consume("[DEBUG Client 42] Generating level 70 area \"MapVaalVault\"");
        expect(progress.Stage==6,"enter maps");
        progress.Consume("[DEBUG Client 42] Generating level 1 area \"G1_1\"");
        progress.Consume("[INFO Client 42] NewCharacter (Sorceress) is now level 2");
        expect(progress.Stage==0&&progress.Level==2,"restart");
        expect(Menu.MappingStage(new[]{"blink","archmage"})==-1,"unrelated skills");
        foreach(int i in new[]{7,8,9})expect(Menu.MappingStage(Plan.All[i].skills.Select(g=>g.Label.ToLowerInvariant()))==i,"map loadout "+i);
        expect(Coach.Next(1,15).Contains("Mana Tempest"),"Mana Tempest milestone");
        expect(Coach.Now(2,41).Contains("Firestorm"),"Firestorm milestone");
        expect(Coach.Primary(1,12).Label=="Spark"&&Coach.Primary(1,14).Label=="Ember Fusillade","transition");
        expect(Coach.Diff(3,Plan.All[3].skills[0])=="Keep","carry over skills");
        expect(Coach.Diff(4,Plan.All[4].skills.First(g=>g.Label=="Orb of Storms"))=="Relink","orb switch");
        expect(Vision.ById["witch_sorceress_notable1"].Stats.Contains("20%"),"node stats");
        var doc=System.Xml.Linq.XDocument.Parse("<PathOfBuilding2><Build level='87'><PlayerStat stat='Life' value='2543'/></Build><Notes>Try Spark</Notes><Skills><SkillSet title='Act 1'><Skill><Gem nameSpec='Spark' level='5'/></Skill></SkillSet></Skills><Items><Item id='1'>Voltaic Staff</Item><ItemSet title='Starter'><Slot name='Weapon 1' itemId='1'/></ItemSet></Items></PathOfBuilding2>");
        expect(Route.ReadReference(doc).Count==4,"PoB references");
        var reader=new LocalReader();
        using(var b=new Bitmap(1500,900))
        using(var g=Graphics.FromImage(b))
        using(var font=new Font("Georgia",17,FontStyle.Regular))
        using(var heading=new Font("Georgia",21,FontStyle.Bold)){
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            for(int i=0;i<4;i++){
                g.Clear(Color.FromArgb(12,18,26));
                g.DrawString("SIMULATED SCREEN   /   DETECTION TEST",font,Brushes.LightGray,750,820);
                if(i==0){
                    g.DrawString("Gold: 240",font,Brushes.White,1190,785);
                    g.DrawString("BUY OR SELL",heading,Brushes.Wheat,135,42);
                    g.DrawString("INVENTORY",heading,Brushes.Wheat,1160,42);
                    string[] lines={"Voltaic Staff","Requires Level 14","+2 to Level of all Fire Spell Skills","50% increased Spell Damage","12% increased Cast Speed","Cost: 170 Gold"};
                    for(int j=0;j<lines.Length;j++)g.DrawString(lines[j],font,j==0?Brushes.Gold:j==5?Brushes.Wheat:Brushes.LightSteelBlue,390-g.MeasureString(lines[j],font).Width/2,189+j*48);
                }else if(i==1){
                    g.DrawString("SKILLS",heading,Brushes.Wheat,165,42);
                    string[] names={"Ember Fusillade","Orb of Storms","Living Bomb","Frost Bomb"};
                    for(int j=0;j<names.Length;j++)g.DrawString(names[j],font,Brushes.Wheat,160,156+j*100);
                }else if(i==2){
                    g.DrawString("GEMCUTTING",heading,Brushes.Wheat,130,42);
                    g.DrawString("Controlled Destruction",font,Brushes.White,150,264);
                    g.DrawString("Rising Tempest",font,Brushes.White,150,335);
                }else{
                    g.DrawString("INVENTORY",heading,Brushes.Wheat,1160,42);
                    g.DrawString("Voltaic Staff",font,Brushes.Gold,920,150);
                    g.DrawString("50% increased Spell Damage",font,Brushes.LightBlue,880,240);
                }
                var sw=Stopwatch.StartNew();
                var text=Task.Run(()=>reader.Read(b)).GetAwaiter().GetResult();
                Console.WriteLine("OCR "+sw.ElapsedMilliseconds+"ms | "+string.Join(" / ",text.Select(l=>l.Text)));
                Menu m=Menu.Classify(text,1,18,true,true);
                expect(Menu.Classify(text,1,18,false,false)==null,"pause");
                if(i==3){expect(m==null,"inventory false positive");continue;}
                expect(m!=null,"missing panel "+i);
                if(i==0){
                    expect(m.Kind=="Vendor"&&m.Item!=null,"vendor tooltip");
                    expect(m.Item.Score==103,"shop OCR "+m.Item.Score);
                }else if(i==1)expect(m.Kind=="Skills"&&m.Gems.Count==4,"skill OCR");
                else expect(m.Kind=="Gemcutting"&&m.Supports.Count==2,"gemcutting OCR");
                var f=new Frame{Width=b.Width,Height=b.Height,Panel=m,Level=18};
                if(i==0){
                    new ShopVisit().Observe(f,new Dictionary<string,string>(),1);
                    expect(m.IsTop&&m.Top!=null,"recommended vendor item");
                    expect(m.ShopSearch&&m.StatRows.Count>=2,"purchase screen and key stat highlights");
                }else{
                    m.Choice=Priority.Skill(m,1,18,new Progress());
                    expect(m.Choice!=null&&m.Choice.Name==(i==1?"Ember Fusillade":"Controlled Destruction"),"correct UI priority");
                }
                var layer=new GuideLayer();layer.Draw(f,1,1);
                var c=layer.Surface;
                if(i==0){
                    var strip=Overlay.VendorBody(1,18,true,x=>{},()=>{});strip.Width=355;
                    System.Windows.Controls.Canvas.SetLeft(strip,572);System.Windows.Controls.Canvas.SetTop(strip,113);
                    c.Children.Add(strip);
                }
                var render=new RenderTargetBitmap(b.Width,b.Height,96,96,System.Windows.Media.PixelFormats.Pbgra32);
                var bg=new System.Windows.Controls.Image();
                var bmp=b.GetHbitmap();
                try{bg.Source=Imaging.CreateBitmapSourceFromHBitmap(bmp,IntPtr.Zero,System.Windows.Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());}finally{DeleteObject(bmp);}
                foreach(var element in new System.Windows.FrameworkElement[]{bg,c}){
                    element.Measure(new System.Windows.Size(b.Width,b.Height));element.Arrange(new System.Windows.Rect(0,0,b.Width,b.Height));element.UpdateLayout();render.Render(element);
                }
                var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(render));
                using(var fs=File.Create(Path.Combine(dir,m.Kind+"-auto.png")))png.Save(fs);
                layer.Close();
            }
        }
        var rows=new List<ReadLine>{new ReadLine{Text="BUY OR SELL",X=.15,Y=.06},new ReadLine{Text="Swift Sandals",X=.23,Y=.15},new ReadLine{Text="10% increased Movement Speed",X=.23,Y=.20},new ReadLine{Text="20% increased Movement Speed",X=.75,Y=.25}};
        expect(Menu.Classify(rows,0,9,true,true).Item.Score==40,"separate comparison");
        rows.Add(new ReadLine{Text="Currently Equipped",X=.23,Y=.17});
        expect(Menu.Classify(rows,0,9,true,true).Item==null,"protect equipped");
        PriorityTests.Run(expect);
    }
    [System.Runtime.InteropServices.DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr h);
}
}
