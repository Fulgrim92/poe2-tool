using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Globalization;
using System.Text;
namespace EmberAura {
 public sealed class Dial:FrameworkElement {
    static SolidColorBrush ColorOf(string hex){var b=new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));b.Freeze();return b;}
    static readonly Brush Panel=ColorOf("#EB15120F"),Gold=ColorOf("#FFCF7B"),Light=ColorOf("#FFFAF1"),Line=ColorOf("#765835"),Muted=ColorOf("#CFBDA1"),Orange=ColorOf("#FF8744"),Dim=ColorOf("#39291D");
    static readonly Brush Fire=new LinearGradientBrush(ColorOf("#FFF3A1").Color,ColorOf("#FF532B").Color,90);
    static readonly Brush Flare=new RadialGradientBrush(ColorOf("#89FF7725").Color,ColorOf("#00FF7725").Color);
    static readonly Typeface Face=new Typeface("Segoe UI Semibold");
    static readonly Geometry Jewel=Geometry.Parse("M0,-9 L6,-2 L4,5 0,9 -4,5 -6,-2 Z");
    static readonly Geometry Core=Geometry.Parse("M0,-6 L2,-1 0,4 -2,-1 Z");
    static Pen Stroke(Brush brush,double width=1){var p=new Pen(brush,width);p.Freeze();return p;}
    static readonly Pen BorderLine=Stroke(Line),Bright=Stroke(Gold),FullEdge=Stroke(Gold,1.8),Shine=Stroke(ColorOf("#52FFA546"));
    static Dial(){Fire.Freeze();Flare.Freeze();Jewel.Freeze();Core.Freeze();}
    MatrixTransform[] points;
    int count,cap=7,revision=-1;
    double left,ratio;
    bool casting,releasing,observed;
    public Dial(){Width=328;Height=82;IsHitTestVisible=false;}
    public void Set(int n,int max,double remaining,double hover,bool pending=false,bool volley=false,bool synced=false){
        if(observed==synced&&releasing==volley&&casting==pending&&n==count&&max==cap&&remaining==0&&left==0&&revision==Ember.IconLibrary.Revision)return;
        revision=Ember.IconLibrary.Revision;
        observed=synced;releasing=volley;casting=pending;count=n;cap=max;left=remaining;ratio=Math.Max(0,Math.Min(1,remaining/hover));InvalidateVisual();
    }
    void Text(DrawingContext dc,string label,double x,double y,double size,Brush ink,bool center=false){
        var t=new FormattedText(label,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,Face,size,ink,VisualTreeHelper.GetDpi(this).PixelsPerDip);
        dc.DrawText(t,new Point(x-(center?t.Width/2:0),y));
    }
    protected override void OnRender(DrawingContext dc){
        bool full=count==cap;
        dc.DrawRoundedRectangle(Panel,full?FullEdge:BorderLine,new Rect(3,3,322,76),14,14);
        if(full)dc.DrawRoundedRectangle(null,Shine,new Rect(6,6,316,70),12,12);
        Text(dc,count.ToString(),36,5,36,count==0?Muted:full?Gold:Light,true);
        Text(dc,observed?"READ":"EST.",36,52,10,observed?Gold:Muted,true);
        dc.DrawLine(BorderLine,new Point(67,16),new Point(67,64));
        var art=Ember.IconLibrary.Source("SkillGemEmberFusillade");
        if(art!=null)dc.DrawImage(art,new Rect(81,8,20,20));
        else Ember.IconLibrary.Request("SkillGemEmberFusillade",InvalidateVisual);
        Text(dc,releasing?"FIRING":casting&&count==0?"CASTING":full?"FULL   /   "+cap:"EMBERS   /   "+cap,art==null?81:107,11,11,full?Gold:Muted);
        Text(dc,left>0?left.ToString("0.00",CultureInfo.InvariantCulture)+"s":casting?"•••":"READY",280,9,13,full?Gold:Light,true);
        const double width=225;
        if(points==null||points.Length!=cap){
            points=new MatrixTransform[cap];
            double sep=width/cap,scale=Math.Min(1.13,sep/16);
            for(int i=0;i<cap;i++){
                var point=new MatrixTransform(scale,0,0,scale,81+(i+.5)*sep,43);
                point.Freeze();points[i]=point;
            }
        }
        for(int k=0;k<cap;k++){
            bool on=k<count;
            dc.PushTransform(points[k]);
            if(on)dc.DrawEllipse(Flare,null,new Point(0,0),17,17);
            dc.DrawGeometry(on?Fire:Dim,on?Bright:BorderLine,Jewel);
            if(on)dc.DrawGeometry(Light,null,Core);
            dc.Pop();
        }
        dc.DrawRoundedRectangle(Dim,null,new Rect(81,62,width,4),2,2);
        if(ratio>0)dc.DrawRoundedRectangle(full?Gold:Orange,null,new Rect(81,62,ratio*width,4),2,2);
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
    public Hud(bool strip=false){
        AllowsTransparency=true;WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;
        Focusable=false;ShowInTaskbar=false;ShowActivated=false;Topmost=true;Background=Brushes.Transparent;IsHitTestVisible=false;
        Width=328;Height=82;Content=new Viewbox{Child=Dial};
        if(strip){
            var panel=new DockPanel{Background=new SolidColorBrush(Color.FromArgb(238,9,16,28))};
            var label=new TextBlock{Text="TOP LEFT    /    AT PRESS    •    SNAPSHOT",FontSize=12,Foreground=Brushes.Wheat,HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(2)};
            DockPanel.SetDock(label,Dock.Top);panel.Children.Add(label);panel.Children.Add(buff);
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
        buff.Source=image;
        if(!IsVisible)Show();
        if(!Passthrough){ClearStrip();return false;}
        return SetWindowPos(hwnd,new IntPtr(-1),origin.X+(r.R-width)/2,origin.Y+Math.Max(4,above),width,height,0x10);
    }
    public bool Place(IntPtr game,double yRatio,double scale){
        RECT r;POINT origin=new POINT();
        if(!GetClientRect(game,out r)||!ClientToScreen(game,ref origin)||r.R<640||r.B<400)return false;
        int w=(int)Math.Min(r.R*.8,328*scale*Math.Max(.85,Math.Min(1.85,r.B/1080.0)));
        int h=w/4;
        if(!IsVisible)Show();
        if(!Passthrough){Hide();return false;}
        return SetWindowPos(hwnd,new IntPtr(-1),origin.X+(r.R-w)/2,origin.Y+Math.Min(r.B-h-6,(int)(r.B*yRatio)-h/2),w,h,0x10);
    }
 }
}
