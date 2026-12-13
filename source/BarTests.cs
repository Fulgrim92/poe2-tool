using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Interop;

namespace Ember {
public partial class Overlay {
    bool testBar;
    internal void RightMousePreview(){if(testing)Combat.StartDefaults(p);}
    static int RunBarTest(Application app){
        var main=new Overlay(true){testBar=true,WindowState=WindowState.Minimized};
        app.MainWindow=main;
        int code=1;
        var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(650)};
        timer.Tick+=delegate{
            timer.Stop();
            try{
                if(main.PanelShown||main.bar==null||!main.bar.IsVisible||main.bar.Height<100)throw new Exception("Bar-only startup failed");
                var w=main.bar;
                Rect area=SystemParameters.WorkArea;
                if(Math.Abs(w.Top+w.Height/2-area.Top-area.Height/2)>1||Math.Abs(w.Left-area.Left-8)>1)throw new Exception("Left centre");
                main.SetBarLayout(true,100,8);
                if(Math.Abs(w.Left+w.Width/2-area.Left-area.Width/2)>1||Math.Abs(w.Top-area.Top-8)>1)throw new Exception("Top centre");
                main.SetBarLayout(false,100,8);
                main.OpenFromBar(90);
                if(w.Width!=44||w.Height!=44)throw new Exception("Fold");
                main.OpenFromBar(90);
                foreach(int i in new[]{0,1,2,3,4,5,6,7,8}){
                    main.OpenFromBar(i);
                    if(main.Left<w.Left+w.Width)throw new Exception("Overlapping bar");
                    if(!main.PanelShown||!main.PlannerOpen||main.page!=i)throw new Exception("Guide "+i);
                    main.OpenFromBar(i);
                    if(main.PanelShown||main.PlannerOpen)throw new Exception("Panel remained open "+i);
                }
                foreach(int i in new[]{10,11,12,13,14,16}){
                    main.OpenFromBar(i);
                    if(!main.PanelShown||main.PlannerOpen||main.tab!=i-10)throw new Exception("Panel "+i);
                    main.OpenFromBar(i);if(main.PanelShown)throw new Exception("Did not minimize "+i);
                }
                main.RightMouseAura();
                if(!main.p.AuraEnabled||Combat.Setting(main.p,Combat.Key(main.stage,main.p.Level)).Bind!="Right mouse")throw new Exception("Mouse start");
                main.ToggleAura();if(main.p.AuraEnabled)throw new Exception("Pause control");
                main.AllVisibility();if(w.IsVisible)throw new Exception("Hide");
                main.AllVisibility();if(!w.IsVisible)throw new Exception("Restore");
                Console.WriteLine("Bar startup, centring, fold, 9 pages, 6 panels, hide and restore passed.");
                code=0;
            }catch(Exception e){Console.Error.WriteLine(e);}
            finally{main.Close();}
        };
        timer.Start();app.Run(main);return code;
    }
    static void Picture(FrameworkElement element,string path,double scale){
        element.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
        var size=element.DesiredSize;
        element.Arrange(new Rect(size));element.UpdateLayout();
        var bitmap=new RenderTargetBitmap((int)Math.Ceiling(size.Width*scale),(int)Math.Ceiling(size.Height*scale),96*scale,96*scale,PixelFormats.Pbgra32);
        bitmap.Render(element);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));
        using(var file=File.Create(path))png.Save(file);
    }
    public void BarChecks(string dir,Action<bool,string> expect){
        var test=new QuickBar(this);
        p.Stage=1;p.Level=17;
        p.FoldBar=false;
        expect(!p.BarAtTop,"default left dock");
        foreach(bool top in new[]{true,false}){
        p.BarAtTop=top;
        var body=test.Body(3,false);
        Picture(body,Path.Combine(dir,top?"Quick-Top.png":"Quick-Bar.png"),2);
        expect(top?body.ActualWidth<600&&body.ActualHeight==44:body.ActualHeight<600&&body.ActualWidth==44,"compact size");
        expect(((StackPanel)((Border)body).Child).Children.Count==18,"action count");
        foreach(var area in new[]{new Rect(0,0,1920,1080),new Rect(-2560,0,2560,1440),new Rect(440,150,1280,720),new Rect(50,300,640,480),new Rect(128,0,3440,1440),new Rect(-200,0,480,350)}){
            foreach(int scale in new[]{80,90,100,115,130}){
                var r=QuickBar.Position(area,top?body.ActualWidth:body.ActualHeight,scale/100.0,8,top);
                expect(Math.Abs(top?r.X+r.Width/2-(area.X+area.Width/2):r.Y+r.Height/2-(area.Y+area.Height/2))<=.51,"centered at "+area.Width);
                expect(area.Contains(r)&&(top?r.Top==area.Top+8:r.Left==area.Left+8),"fits client area");
            }
        }
        }
        p.FoldBar=true;
        var small=test.Body(-1,true);
        Picture(small,Path.Combine(dir,"Quick-Flame.png"),2);
        expect(small.ActualWidth==44&&small.ActualHeight==44,"folded size");
        p.FoldBar=false;
        if(!Silent){
        var helper=new WindowInteropHelper(test);helper.EnsureHandle();
        expect((GetLong(helper.Handle,-20)&0x08000000)!=0,"no activation");
        }
        ReferenceChecks(dir,expect);
        if(!Silent)test.Stop();
    }
}
}
