using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Interop;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Windows.Shapes;
using D=System.Drawing;
using G=System.Drawing.Drawing2D;

namespace Ember {
public class Frame {
    public IntPtr Game;
    public int X,Y,Width,Height;
    public double Ratio;
    public Alignment Fit;
    public Dictionary<string,Spot> Nodes=new Dictionary<string,Spot>();
    public string Error;
    public Menu Panel;
    public bool TextRead,InventoryHeader;
    public int Level,HeaderLevel;
    public bool TreeTitle;
    public int? FreePoints;
    public LevelRoute Route;
    public Pick Choice;
    public int CursorX,CursorY;
    public byte[] CursorPatch;
    public bool TrackSeen;
    public string ZoneHint;
}
public class Scanner {
    [StructLayout(LayoutKind.Sequential)]struct RECT {public int L,T,R,B;}
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool GetCursorPos(out D.Point p);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h,out RECT r);
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h,ref D.Point p);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr h,System.Text.StringBuilder text,int n);
    [DllImport("user32.dll")] public static extern bool SetWindowDisplayAffinity(IntPtr h,uint flags);
    public static bool IsGame(IntPtr window){
        if(window==IntPtr.Zero)return false;
        int pid;GetWindowThreadProcessId(window,out pid);
        try{
            using(var game=Process.GetProcessById(pid)){
                string name=game.ProcessName;
                if(!name.StartsWith("PathOfExile",StringComparison.OrdinalIgnoreCase))return false;
                var title=new System.Text.StringBuilder(255);GetWindowText(window,title,255);
                if(title.ToString().IndexOf("Path of Exile 2",StringComparison.OrdinalIgnoreCase)>=0)return true;
                return game.MainModule.FileName.IndexOf(@"\Path of Exile 2\",StringComparison.OrdinalIgnoreCase)>=0;
            }
        }catch{return false;}
    }
    public static Frame Client(IntPtr game){
        RECT r;D.Point origin=new D.Point(0,0);
        if(!GetClientRect(game,out r)||!ClientToScreen(game,ref origin)||r.R<640||r.B<400)return null;
        return new Frame{Game=game,X=origin.X,Y=origin.Y,Width=r.R,Height=r.B,Ratio=Math.Min(1,Math.Min(1240.0/r.R,725.0/r.B))};
    }
    Vision vision;
    LocalReader ocr=new LocalReader();

    public bool NoText;
    Node[] active;
    int last=-1;
    internal void Reproject(Frame f){
        f.Nodes.Clear();
        foreach(var id in f.Route.Order){
            var spot=vision.Hit(f.Fit,Vision.ById[id]);
            if(spot!=null)f.Nodes[id]=spot;
        }
    }
    public void Scan(Frame f,int stage){
        try{
            if(f.Game!=GetForegroundWindow())return;
            using(var src=new D.Bitmap(f.Width,f.Height,D.Imaging.PixelFormat.Format32bppRgb))
            using(var small=new D.Bitmap((int)(f.Width*f.Ratio),(int)(f.Height*f.Ratio),D.Imaging.PixelFormat.Format32bppRgb)){
                D.Point pointer=new D.Point();
                bool hasPointer=GetCursorPos(out pointer);
                using(var g=D.Graphics.FromImage(src))g.CopyFromScreen(f.X,f.Y,0,0,src.Size,D.CopyPixelOperation.SourceCopy);
                if(f.Game!=GetForegroundWindow())return;
                {
                using(var g=D.Graphics.FromImage(small)){
                    g.InterpolationMode=G.InterpolationMode.Bilinear;
                    g.PixelOffsetMode=G.PixelOffsetMode.Half;
                    g.DrawImage(src,new D.Rectangle(0,0,small.Width,small.Height));
                }
                if(vision==null||last!=stage||active!=Plan.All[stage].passives){active=Plan.All[stage].passives;vision=new Vision(stage);last=stage;}
                var dots=vision.Find(small);
                f.Fit=vision.Match(dots,null);
                if(f.Fit!=null)foreach(string id in (f.Route==null?Plan.All[stage].Ids:f.Route.Order.AsEnumerable())){
                    Spot spot=vision.Hit(f.Fit,Vision.ById[id]);
                    if(spot!=null)f.Nodes[id]=spot;
                }
                if(f.Nodes.Count>=2&&f.Fit!=null&&f.Fit.Votes>=10){
                    // OCR uses the same manual screenshot as node detection.
                    try{
                        int height=Math.Max(1,src.Height/4);
                        using(var top=src.Clone(new D.Rectangle(0,0,src.Width,height),src.PixelFormat)){
                            var rows=ocr.Read(top);
                            foreach(var row in rows)row.Y*=.25;
                            LevelRoute.ReadHeader(f,rows);
                        }
                    }catch{}
                    return;
                }
                }
                {
                    try{
                        var lines=ocr.Read(src);
                        LevelRoute.ReadHeader(f,lines);
                        f.InventoryHeader=lines.Any(l=>l.Y<.28&&l.Mid>.55&&l.Clean=="inventory")&&!lines.Any(l=>l.Y<.28&&l.Clean=="stash");
                        f.ZoneHint=Ember.Stop.Match(stage,lines);
                        f.Panel=Menu.Classify(lines,stage,f.Level,true,true);NoText=false;
                        if(f.Panel!=null&&(f.Panel.Kind=="Vendor"||f.Panel.Inventory)){
                            if(hasPointer){
                                f.CursorX=pointer.X-f.X;f.CursorY=pointer.Y-f.Y;
                                if(f.CursorX<=0||f.CursorX>=f.Width||(f.Panel.Inventory?f.CursorX<f.Width*.53:f.CursorX>f.Width*.53)||f.CursorY<0||f.CursorY>=f.Height){
                                    f.Panel.Item=null;f.Panel.Rows.Clear();
                                }else f.CursorPatch=Offer.Sample(src,f.CursorX,f.CursorY);
                            }else {f.Panel.Item=null;f.Panel.Rows.Clear();}
                        }
                    }catch{NoText=true;}
                    f.TextRead=true;
                }
            }
        }catch{f.Error="Screen capture unavailable. Use windowed fullscreen.";}
    }
}
public partial class GuideLayer:Window {
    public Canvas Surface=new Canvas{IsHitTestVisible=false,ClipToBounds=true};
    [DllImport("user32.dll",EntryPoint="GetWindowLongW")] static extern int GetLong(IntPtr h,int index);
    [DllImport("user32.dll",EntryPoint="SetWindowLongW")] static extern int SetLong(IntPtr h,int index,int val);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h,IntPtr order,int x,int y,int w,int hgt,uint flags);
    IntPtr handle;
    public GuideLayer(){
        WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;AllowsTransparency=true;
        Background=Brushes.Transparent;Topmost=true;ShowActivated=false;Focusable=false;
        ShowInTaskbar=false;IsHitTestVisible=false;Content=Surface;
        SourceInitialized+=delegate{
            handle=new WindowInteropHelper(this).Handle;
            SetLong(handle,-20,GetLong(handle,-20)|0x20|0x08000000|0x80);
            if((GetLong(handle,-20)&0x20)==0)throw new InvalidOperationException("Click-through unavailable");
            Scanner.SetWindowDisplayAffinity(handle,0x11);
        };
    }
    static Brush ColorOf(string hex){var b=new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));b.Freeze();return b;}
    static readonly Brush Cyan=ColorOf("#7EDCC9"),Amber=ColorOf("#FFD08D"),Muted=ColorOf("#9BB9CF"),Shadow=ColorOf("#EB161310");
    public void Place(Frame f,int stage){
        if(handle==IntPtr.Zero)new WindowInteropHelper(this).EnsureHandle();
        var src=HwndSource.FromHwnd(handle);
        double dpi=src.CompositionTarget.TransformToDevice.M11;
        Left=f.X/dpi;Top=f.Y/dpi;Width=f.Width/dpi;Height=f.Height/dpi;
        Draw(f,stage,dpi);
        if(!IsVisible)Show();
        SetWindowPos(handle,new IntPtr(-1),f.X,f.Y,f.Width,f.Height,0x10);
    }
    void Put(UIElement o,double x,double y){
        Surface.Children.Add(o);Canvas.SetLeft(o,x);Canvas.SetTop(o,y);
    }
    void Ring(double x,double y,double r,Brush b,double t){
        Put(new Ellipse{Width=r*2,Height=r*2,Stroke=b,StrokeThickness=t},x-r,y-r);
    }
    public void Draw(Frame f,int stage,double dpi){
        Surface.Children.Clear();
        if(f.Panel!=null){DrawMenu(f,stage,dpi);return;}
        double unit=1/(f.Ratio*dpi);
        var route=f.Route;
        var ids=route==null?Plan.All[stage].Ids.ToArray():route.Order.ToArray();
        var old=new HashSet<string>(stage==0?new string[0]:Plan.All[stage-1].Ids);
        var labels=new List<Rect>();
        var candidates=ids.Where(id=>f.Nodes.ContainsKey(id)).ToList();
        var best=f.Choice;
        string next=best==null?null:best.Id;
        var dim=ColorOf("#85796650");
        foreach(string id in candidates){
            var n=Vision.ById[id];var s=f.Nodes[id];
            foreach(string k in n.Links){
                if(!f.Nodes.ContainsKey(k)||string.CompareOrdinal(k,id)<=0||route!=null&&(!route.Due.Contains(id)||!route.Due.Contains(k)))continue;
                var t=f.Nodes[k];
                if(Math.Sqrt((s.X-t.X)*(s.X-t.X)+(s.Y-t.Y)*(s.Y-t.Y))>9*(s.R+t.R))continue;
                Surface.Children.Add(new Line{X1=s.X*unit,Y1=s.Y*unit,X2=t.X*unit,Y2=t.Y*unit,Stroke=route!=null?(s.Gold&&t.Gold?Muted:Cyan):old.Contains(k)&&old.Contains(id)?Muted:Cyan,StrokeThickness=2,Opacity=.48,StrokeDashArray=new DoubleCollection{3,3}});
            }
        }
        foreach(string id in candidates){
            var s=f.Nodes[id];double x=s.X*unit,y=s.Y*unit,r=s.R*unit+4;
            if(route!=null&&!route.Due.Contains(id)){if(id==route.Later)Ring(x,y,r,dim,1.4);continue;}
            Ring(x,y,r,Shadow,4.5);Ring(x,y,r,id==next?Amber:(route!=null?s.Gold:old.Contains(id))?Muted:Cyan,2.4);
            if(id==next)Ring(x,y,r+5,Amber,1.7);
        }
        foreach(string id in candidates.OrderByDescending(t=>t==next?5:Vision.ById[t].Rank)){
            var n=Vision.ById[id];var s=f.Nodes[id];
            if(route!=null&&!route.Due.Contains(id)||id!=next&&n.Rank<2)continue;
            string name=(id==next?"★   ":"")+n.Name;
            var text=new Border{Background=Shadow,CornerRadius=new CornerRadius(5),Padding=new Thickness(7,3,7,3),
                Child=new TextBlock{Text=name,FontSize=13,FontWeight=FontWeights.SemiBold,Foreground=id==next?Amber:Cyan}};
            text.Measure(new Size(450,45));
            if(labels.Count>=9)break;
            double span=s.R*unit+13,tw=text.DesiredSize.Width,th=text.DesiredSize.Height;
            foreach(double dx in new[]{span,-span-tw}){
                double x=s.X*unit+dx,y=s.Y*unit-th/2;
                var rect=new Rect(x,y,tw,th);
                if(labels.Any(r=>r.IntersectsWith(rect))||x<0||y<0||rect.Right>f.Width/dpi||rect.Bottom>f.Height/dpi)continue;
                if(candidates.Any(k=>{
                    if(k==id)return false;
                    var target=f.Nodes[k];double rr=target.R*unit+6;
                    return rect.IntersectsWith(new Rect(target.X*unit-rr,target.Y*unit-rr,2*rr,2*rr));
                }))continue;
                labels.Add(rect);Put(text,x,y);break;
            }
        }
        var steps=route!=null?route.Steps:ShadowRoute.Steps(f,stage);
        for(int i=0;i<steps.Count;i++){
            var s=f.Nodes[steps[i]];double x=s.X*unit,y=s.Y*unit;
            if(i>0){
                var last=f.Nodes[steps[i-1]];
                Put(new Line{X1=last.X*unit,Y1=last.Y*unit,X2=x,Y2=y,Stroke=Amber,StrokeThickness=2,Opacity=.85,StrokeDashArray=new DoubleCollection{3,3}},0,0);
                Ring(x,y,s.R*unit+7,Amber,1.3);
            }
            double d=s.R*unit*.76+6;
            Put(new Border{Background=i==0?Amber:Shadow,BorderBrush=Amber,BorderThickness=new Thickness(1.5),Width=23,Height=23,CornerRadius=new CornerRadius(12),
                Child=new TextBlock{Text=(i+1).ToString(),Foreground=i==0?Shadow:Amber,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,FontSize=14,FontWeight=FontWeights.Bold}},x-d-11,y-d-11);
        }
        if(route!=null){DrawLevelCard(f,route,dpi);return;}
        var badge=new StackPanel();
        badge.Children.Add(new TextBlock{Text="EMBER    /    "+Plan.Stages[stage].ToUpperInvariant()+"    •    "+candidates.Count+" VISIBLE  ·  5s SNAPSHOT",Foreground=Cyan,FontSize=13,FontWeight=FontWeights.Bold});
        var nextRow=new DockPanel();if(best!=null){var symbol=Overlay.Icon("Passive-"+best.Id,28);symbol.Margin=new Thickness(0,3,8,0);DockPanel.SetDock(symbol,Dock.Left);nextRow.Children.Add(symbol);}
        badge.Children.Add(nextRow);nextRow.Children.Add(new TextBlock{Text=best==null?"Pan to the last allocated node":"★  NEXT    /    "+best.Name,Foreground=Amber,FontSize=16,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,4,0,0)});
        badge.Children.Add(new TextBlock{Text=best==null?"No clear next connection in view.":best.Why,Foreground=Brushes.White,FontSize=12,TextWrapping=TextWrapping.Wrap,MaxWidth=340,Margin=new Thickness(0,4,0,0)});
        if(steps.Count>1)badge.Children.Add(new TextBlock{Text=string.Join("    ›    ",steps.Skip(1).Select((id,n)=>(n+2)+"   "+Vision.ById[id].Name)),Foreground=Amber,FontSize=13,TextWrapping=TextWrapping.Wrap,MaxWidth=340,Margin=new Thickness(0,5,0,0)});
        Put(new Border{Background=Shadow,Padding=new Thickness(14,9,14,9),CornerRadius=new CornerRadius(2),BorderThickness=new Thickness(1),BorderBrush=Amber,Child=badge},Math.Max(12,Math.Min(77,f.Width/dpi-390)),f.Height/dpi-156);
    }
}
public class Follow {
    public string State="Ctrl + Alt + I   /   Inspect once";
    public Action Changed;
    public bool NoText {get{return scanner.NoText;}}
    public bool Active {get{return busy||layer!=null&&layer.IsVisible;}}
    readonly Overlay panel;
    readonly Progress p;
    readonly DispatcherTimer expiry=new DispatcherTimer();
    readonly Scanner scanner=new Scanner();
    GuideLayer layer;
    Overlay.SearchStrip strip;
    ShopVisit visit=new ShopVisit();
    bool busy,closed;
    int revision;
    DateTime deadline,visitEnd;
    Frame snapshot;
    public Follow(Overlay owner,Progress progress){
        panel=owner;p=progress;
        expiry.Interval=TimeSpan.FromMilliseconds(125);
        expiry.Tick+=delegate{
            if(snapshot==null||DateTime.UtcNow>=deadline||!SameWindow(snapshot)){
                Dismiss();Set("Ctrl + Alt + I   /   Inspect once");
            }
        };
    }
    static bool SameWindow(Frame f){
        if(f.Game!=Scanner.GetForegroundWindow())return false;
        var now=Scanner.Client(f.Game);
        return now!=null&&now.X==f.X&&now.Y==f.Y&&now.Width==f.Width&&now.Height==f.Height;
    }
    void Dismiss(){if(strip!=null&&strip.IsVisible)strip.Hide();expiry.Stop();snapshot=null;if(layer!=null&&layer.IsVisible)layer.Hide();}
    public void Reset(bool keepReference=false){revision++;Dismiss();visit.Best=null;if(!keepReference)panel.Data.Best=null;State="Ctrl + Alt + I   /   Inspect once";}
    public void Stop(){closed=true;Reset();if(layer!=null)layer.Close();if(strip!=null)strip.Close();}
    void Set(string state){if(State!=state){State=state;if(Changed!=null)Changed();}}
    public async void Inspect(string requested=null){
        if(closed||busy)return;
        Dismiss();
        var game=Scanner.GetForegroundWindow();
        if(panel.PlannerOpen||!Scanner.IsGame(game)){Set("Focus PoE 2 and press Ctrl + Alt + I");return;}
        var f=Scanner.Client(game);if(f==null){Set("Use windowed fullscreen");return;}
        f.Level=p.Level;
        panel.OnGame(f);
        int stage=p.Stage,token=++revision;
        string area=p.Zone;
        panel.Data.Sync(stage,p.Level);
        busy=true;
        try{
            Set("Checking one snapshot…");
            f.Route=LevelRoute.For(p,stage,f.Level,true);
            int scanStage=f.Route.Stage;
            await Task.Run(()=>scanner.Scan(f,scanStage));
            if(closed||token!=revision)return;
            if(!SameWindow(f)||panel.PlannerOpen||stage!=p.Stage||f.Level!=p.Level||p.Zone!=area){
                Reset();Set("View changed. Inspect again.");return;
            }
            if(f.Panel==null&&requested=="Inventory"&&f.InventoryHeader){
                var target=Market.Targets(stage,p.Level,p.MarketBudget,panel.Pins).FirstOrDefault();
                f.Panel=new Menu{Kind="Inventory",Hint=(target==null?"Check equipped gear":target.Slot+"    ·    "+target.Criteria)+"\nHover and press Ctrl + Alt + I to compare. Ctrl + C then Ctrl + Alt + V to pin."};
            }
            if(!MenuKeys.Matches(requested,f)){Set("Menu unclear. Ctrl + Alt + I to inspect.");return;}
            if(f.Panel!=null){
                if(f.Panel.Kind=="Vendor"||f.Panel.Inventory){
                    if(DateTime.UtcNow>visitEnd)visit.Best=null;
                    visitEnd=DateTime.UtcNow.AddSeconds(35);
                    visit.Reserve=p.Reserve;
                    visit.Observe(f,panel.Pins,stage);
                    string baseline;
                    if(f.Panel.Item!=null&&panel.Pins.TryGetValue(f.Panel.Item.Slot,out baseline)){
                        var loss=Market.Loss(Verdict.Check(baseline,stage,p.Level),f.Panel.Item);
                        if(loss!="")f.Panel.Compare=(f.Panel.Compare??"")+"   ·   Check loss of "+loss;
                    }
                    panel.Data.Record(f.Panel,null);
                }else{
                    visit.Best=null;
                    panel.Data.Record(f.Panel,null);
                    f.Panel.Choice=Priority.Skill(f.Panel,stage,p.Level,p,panel.Data.Actives());
                    if(f.Panel.MatchStage>stage)f.Panel.Hint="Possible "+Plan.Stages[f.Panel.MatchStage]+" setup. Confirm the stage in the guide.";
                }
            }else{
                visit.Best=null;
                if(f.Fit==null||f.Fit.Votes<10||f.Nodes.Count<2){
                    if(f.TreeTitle&&requested=="Tree")f.Nodes.Clear();
                    else{
                        Set(f.Error??(NoText?"English OCR unavailable. Use guide tabs.":"Unclear view. Reposition and inspect again."));return;
                    }
                }
                if(f.HeaderLevel>0&&f.HeaderLevel!=p.Level){
                    f.Level=f.HeaderLevel;f.Route=LevelRoute.For(p,stage,f.Level,true);
                    if(f.Fit!=null&&f.Fit.Votes>=10)scanner.Reproject(f);
                }
                f.Route.Source=f.HeaderLevel>0?"screen":p.Auto&&File.Exists(p.Log)?"log":"saved";
                f.Choice=f.Route.PickVisible(f);
            }
            if(layer==null)layer=new GuideLayer();
            layer.Place(f,stage);
            snapshot=new Frame{Game=f.Game,X=f.X,Y=f.Y,Width=f.Width,Height=f.Height};
            deadline=DateTime.UtcNow.AddSeconds(f.Panel==null?10:5);expiry.Start();
            if(f.Panel!=null&&f.Panel.ShopSearch){
                if(strip==null)strip=new Overlay.SearchStrip();
                strip.Present(f,stage,requested=="Vendor",()=>!closed&&token==revision&&snapshot!=null&&DateTime.UtcNow<deadline&&SameWindow(f)&&!panel.PlannerOpen,()=>{Dismiss();Set("Ctrl + Alt + I   /   Inspect once");});
            }
            Set(f.Panel==null?"Tree   /   Level "+f.Route.Level+"   ·   10s":f.Panel.Kind+"   /   Snapshot · 5s");
        }catch{Reset();Set("Inspection failed. Try the native planner.");}
        finally{busy=false;}
    }
}
}

