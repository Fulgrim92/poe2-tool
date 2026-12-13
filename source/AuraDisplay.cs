using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Linq;
namespace EmberAura {
 public sealed class Dial:FrameworkElement {
    static SolidColorBrush ColorOf(string hex){var b=new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));b.Freeze();return b;}
    public const int Diameter=82;
    static readonly Brush Gold=ColorOf("#FFE299"),Light=ColorOf("#FFFAF1"),Muted=ColorOf("#E6C7A0"),EmberGlow=ColorOf("#FF8E36"),ReadColor=ColorOf("#88F7DD");
    static readonly Brush FaceGlass=new RadialGradientBrush(ColorOf("#FF40231C").Color,ColorOf("#F0100C0D").Color);
    static readonly Brush HotGlass=new RadialGradientBrush(ColorOf("#FF95401D").Color,ColorOf("#FF230F0A").Color);
    static readonly Typeface Face=new Typeface("Segoe UI Semibold");
    static Pen Stroke(Brush brush,double width=1){var p=new Pen(brush,width);p.Freeze();return p;}
    static readonly Pen Rim=Stroke(ColorOf("#B6976B"),1.1),Empty=Stroke(ColorOf("#52382B"),5),Lit=Stroke(EmberGlow,5),Bright=Stroke(Gold,5),Trail=Stroke(Gold,2.1),Inner=Stroke(ColorOf("#986339"));
    static readonly Point Centre=new Point(41,41);
    static readonly EllipseGeometry Disc=new EllipseGeometry(Centre,30,30);
    static Dial(){FaceGlass.Freeze();HotGlass.Freeze();Disc.Freeze();}
    static Point Polar(double r,double turns){return new Point(41+r*Math.Sin(turns*2*Math.PI),41-r*Math.Cos(turns*2*Math.PI));}
    static Geometry Arc(double r,double start,double end){
        var path=new StreamGeometry();
        using(var c=path.Open()){
            c.BeginFigure(Polar(r,start),false,false);
            c.ArcTo(Polar(r,end),new Size(r,r),0,end-start>.5,SweepDirection.Clockwise,true,false);
        }
        path.Freeze();return path;
    }
    Geometry[] segments;
    static readonly Geometry[] fractions=Enumerable.Range(1,99).Select(i=>Arc(30,0,i*.01)).ToArray();
    int count,cap=7,revision=-1;
    double left,ratio;
    bool casting,releasing,observed,charging;
    public static string Cue(int n,int max,bool holding,bool pending,bool volley){
        if(volley)return "FIRING";
        if(holding)return n>=max?"LET GO":"HOLD";
        if(pending&&n==0)return "CASTING";
        return n==0?"READY":"WAIT";
    }
    public void Display(Meter m,double now){
        bool hold=m.Charging;
        Set(m.Count,m.Cap,hold?m.UntilFull(now):m.Remaining(now),m.Hover,m.Casting,m.Releasing,m.Observed,hold);
    }
    public Dial(){Width=Height=Diameter;IsHitTestVisible=false;}
    public void Set(int n,int max,double remaining,double hover,bool pending=false,bool volley=false,bool synced=false,bool hold=false){
        remaining=Math.Max(0,Math.Round(remaining,2));
        if(charging==hold&&observed==synced&&releasing==volley&&casting==pending&&n==count&&max==cap&&remaining==left&&revision==Ember.IconLibrary.Revision)return;
        revision=Ember.IconLibrary.Revision;
        charging=hold;observed=synced;releasing=volley;casting=pending;count=n;cap=max;left=remaining;ratio=hold?(double)n/max:Math.Max(0,Math.Min(1,remaining/hover));InvalidateVisual();
    }
    void Text(DrawingContext dc,string label,double x,double y,double size,Brush ink,bool center=false){
        var t=new FormattedText(label,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,Face,size,ink,VisualTreeHelper.GetDpi(this).PixelsPerDip);
        dc.DrawText(t,new Point(x-(center?t.Width/2:0),y));
    }
    protected override void OnRender(DrawingContext dc){
        bool full=count==cap;
        dc.DrawEllipse(full?HotGlass:FaceGlass,Rim,Centre,39,39);
        dc.DrawEllipse(null,Inner,Centre,31,31);
        var art=Ember.IconLibrary.Source("SkillGemEmberFusillade");
        if(art!=null){
            dc.PushClip(Disc);dc.PushOpacity(.17);dc.DrawImage(art,new Rect(11,11,60,60));dc.Pop();dc.Pop();
        }else Ember.IconLibrary.Request("SkillGemEmberFusillade",InvalidateVisual);
        if(segments==null||segments.Length!=cap){
            segments=new Geometry[cap];
            for(int i=0;i<cap;i++)segments[i]=Arc(35,(double)i/cap+.006,(i+1.0)/cap-.006);
        }
        for(int i=0;i<cap;i++)dc.DrawGeometry(null,i>=count?Empty:full?Bright:Lit,segments[i]);
        if(!charging&&ratio>0){
            int step=(int)Math.Round(100*ratio);
            if(step>=100)dc.DrawEllipse(null,Trail,Centre,30,30);
            else if(step>0)dc.DrawGeometry(null,Trail,fractions[step-1]);
        }
        string cue=Cue(count,cap,charging,casting,releasing);
        Text(dc,cue,41,15,cue.Length>7?8:9.5,full?Gold:Muted,true);
        Text(dc,count.ToString(),41,22,26,observed?ReadColor:full?Gold:Light,true);
        if(!observed&&count>0)Text(dc,"~",count>=10?20:26,33,12,Muted,true);
        string timer=charging&&full?"FULL":left>0?left.ToString("0.00",CultureInfo.InvariantCulture)+"s":casting?"•••":"";
        Text(dc,timer,41,51,10.5,full?Gold:Light,true);
    }
 }
 public sealed class Hud:Window {
    public readonly Dial Dial=new Dial();
    [DllImport("user32.dll")]static extern int GetWindowLong(IntPtr h,int idx);
    [DllImport("user32.dll")]static extern int SetWindowLong(IntPtr h,int idx,int value);
    [DllImport("user32.dll")]public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetWindowText(IntPtr h,StringBuilder text,int n);
    [DllImport("user32.dll")]static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")]static extern bool GetClientRect(IntPtr h,out RECT r);
    [DllImport("user32.dll")]static extern bool ClientToScreen(IntPtr h,ref POINT p);
    [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr h,IntPtr order,int x,int y,int w,int ht,uint flags);
    [StructLayout(LayoutKind.Sequential)]struct RECT{public int L,T,R,B;}
    [StructLayout(LayoutKind.Sequential)]struct POINT{public int X,Y;}
    IntPtr hwnd;
    public bool Passthrough {get{return (GetWindowLong(hwnd,-20)&0x08000020)==0x08000020;}}
    readonly Image buff=new Image{Stretch=Stretch.Uniform};
    readonly Canvas row=new Canvas();
    readonly Border match=new Border{BorderBrush=Brushes.Gold,Visibility=Visibility.Hidden};
    TextBlock stripLabel;
    public void MarkBuff(System.Windows.Media.Imaging.BitmapSource image,Int32Rect bounds,int n){
        if(stripLabel==null||!IsVisible||buff.Source!=image||n<1||bounds.IsEmpty)return;
        Canvas.SetLeft(match,bounds.X);Canvas.SetTop(match,bounds.Y);
        match.Width=bounds.Width;match.Height=bounds.Height;match.BorderThickness=new Thickness(Math.Max(2,bounds.Width*.045));
        match.Visibility=Visibility.Visible;
        stripLabel.Text="EMBER FUSILLADE    /    "+n+" AT CAPTURE";
    }
    public Hud(bool strip=false){
        AllowsTransparency=true;WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;
        Focusable=false;ShowInTaskbar=false;ShowActivated=false;Topmost=true;Background=Brushes.Transparent;IsHitTestVisible=false;
        Width=Height=EmberAura.Dial.Diameter;Content=new Viewbox{Child=Dial};
        if(strip){
            var panel=new DockPanel{Background=new SolidColorBrush(Color.FromArgb(238,9,16,28))};
            var label=stripLabel=new TextBlock{Text="TOP LEFT    /    SNAPSHOT",FontSize=12,Foreground=Brushes.Wheat,HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(2)};
            DockPanel.SetDock(label,Dock.Top);panel.Children.Add(label);row.Children.Add(buff);row.Children.Add(match);panel.Children.Add(new Viewbox{Child=row});
            RenderOptions.SetBitmapScalingMode(buff,BitmapScalingMode.HighQuality);
            Content=new Viewbox{Child=new Border{Child=panel,Width=764,Height=154,BorderThickness=new Thickness(1),BorderBrush=Brushes.DarkGoldenrod}};
        }
        SourceInitialized+=delegate{hwnd=new WindowInteropHelper(this).Handle;SetWindowLong(hwnd,-20,GetWindowLong(hwnd,-20)|0x080800A0);};
    }
    public static bool IsPoE(IntPtr h){
        if(h==IntPtr.Zero)return false;
        int pid;GetWindowThreadProcessId(h,out pid);
        try{
            using(var game=Process.GetProcessById(pid)){
                if(!game.ProcessName.StartsWith("PathOfExile",StringComparison.OrdinalIgnoreCase))return false;
                var title=new StringBuilder(240);GetWindowText(h,title,240);
                return title.ToString().IndexOf("Path of Exile 2",StringComparison.OrdinalIgnoreCase)>=0 ||
                    game.MainModule.FileName.IndexOf(@"\Path of Exile 2\",StringComparison.OrdinalIgnoreCase)>=0;
            }
        }catch{return false;}
    }
    public static bool BoundDown(IntPtr game,int key){
        return game!=IntPtr.Zero&&game==GetForegroundWindow()&&(GetAsyncKeyState(key)&0x8000)!=0;
    }
    public void ClearStrip(){if(IsVisible)Hide();buff.Source=null;}
    public bool PlaceStrip(IntPtr game,System.Windows.Media.Imaging.BitmapSource image,double meterY,double scale){
        RECT r;POINT origin=new POINT();
        if(!GetClientRect(game,out r)||!ClientToScreen(game,ref origin)||r.R<640||r.B<400)return false;
        double size=Math.Max(.85,Math.Min(1.85,r.B/1080.0));
        int width=(int)Math.Min(r.R*.89,764*size),height=(int)(width*154.0/764);
        int above=(int)(r.B*meterY-41*scale*size)-height-10;
        match.Visibility=Visibility.Hidden;
        stripLabel.Text="TOP LEFT    /    SNAPSHOT";
        row.Width=buff.Width=image.PixelWidth;row.Height=buff.Height=image.PixelHeight;
        buff.Source=image;
        if(!IsVisible)Show();
        if(!Passthrough){ClearStrip();return false;}
        return SetWindowPos(hwnd,new IntPtr(-1),origin.X+(r.R-width)/2,origin.Y+Math.Max(4,above),width,height,0x10);
    }
    public bool Place(IntPtr game,double yRatio,double scale){
        RECT r;POINT origin=new POINT();
        if(!GetClientRect(game,out r)||!ClientToScreen(game,ref origin)||r.R<640||r.B<400)return false;
        int w=(int)Math.Min(r.R*.8,EmberAura.Dial.Diameter*scale*Math.Max(.85,Math.Min(1.85,r.B/1080.0)));
        int h=w;
        if(!IsVisible)Show();
        if(!Passthrough){Hide();return false;}
        return SetWindowPos(hwnd,new IntPtr(-1),origin.X+(r.R-w)/2,origin.Y+Math.Min(r.B-h-6,(int)(r.B*yRatio)-h/2),w,h,0x10);
    }
 }
}
