using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using EmberAura;
using D=System.Drawing;
using DI=System.Drawing.Imaging;

namespace Ember {
public sealed class BuffLens {
    readonly DispatcherTimer expiry=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(90)};
    readonly Func<double> seconds;
    Hud strip;
    IntPtr focus;
    double until;
    readonly Progress settings;
    public Action<BitmapSource,int> Received;
    BitmapSource savedRow;double keepUntil;
    public int RecentHeight {get;private set;}
    public BitmapSource Recent {get{return seconds()<keepUntil?savedRow:null;}}
    readonly DispatcherTimer forget=new DispatcherTimer{Interval=TimeSpan.FromSeconds(60)};
    public BuffLens(Func<double> time,Progress p){
        settings=p;
        seconds=time;
        forget.Tick+=delegate{savedRow=null;forget.Stop();};
        expiry.Tick+=delegate{if(seconds()>=until||focus!=Hud.GetForegroundWindow())Clear();};
    }
    public static D.Rectangle Region(Frame f,int offset=0,int depth=9){
        // Keep the upper-left HUD in proportion to game height on ultrawide monitors.
        int h=(int)Math.Round(f.Height*Math.Max(5,Math.Min(15,depth))/100.0);
        int width=Math.Min(f.Width/2,(int)Math.Round(h*5.7));
        int left=Math.Min(f.Width-width,(int)Math.Round(f.Width*Math.Max(0,Math.Min(75,offset))/100.0));
        return new D.Rectangle(f.X+left,f.Y,width,h);
    }
    static BitmapSource Read(D.Rectangle r){
        using(var frame=new D.Bitmap(r.Width,r.Height,DI.PixelFormat.Format32bppRgb)){
            using(var g=D.Graphics.FromImage(frame))
                g.CopyFromScreen(r.X,r.Y,0,0,r.Size,D.CopyPixelOperation.SourceCopy);
            var bits=frame.LockBits(new D.Rectangle(0,0,r.Width,r.Height),DI.ImageLockMode.ReadOnly,DI.PixelFormat.Format32bppRgb);
            try{
                var result=BitmapSource.Create(r.Width,r.Height,96,96,PixelFormats.Bgr32,null,bits.Scan0,bits.Stride*r.Height,bits.Stride);
                result.Freeze();return result;
            }finally{frame.UnlockBits(bits);}
        }
    }
    // Called only for a manual shortcut or the first down edge of an opted-in cast press.
    public bool Once(IntPtr game,Calibration c,bool explicitSample=true){
        Clear();
        try{
            if(game==IntPtr.Zero||game!=Hud.GetForegroundWindow()||!Scanner.IsGame(game))return false;
            var frame=Scanner.Client(game);if(frame==null||game!=Hud.GetForegroundWindow())return false;
            var image=Read(Region(frame,settings.BuffOffset,settings.BuffDepth));
            if(game!=Hud.GetForegroundWindow())return false;
            if(explicitSample){RecentHeight=frame.Height;savedRow=image;keepUntil=seconds()+60;forget.Stop();forget.Start();}
            if(Received!=null&&settings.SyncEmbers&&settings.AuraEnabled)Received(image,frame.Height);
            if(!explicitSample&&!settings.BuffOnPress)return true;
            if(strip==null)strip=new Hud(true);
            if(!strip.PlaceStrip(game,image,c.Height/100,c.Scale/100)){Clear();return false;}
            focus=game;until=seconds()+1.6;expiry.Start();return true;
        }catch{Clear();return false;}
    }
    public void MarkBuff(BitmapSource row,Int32Rect bounds,int count){
        if(strip!=null)strip.MarkBuff(row,bounds,count);
    }
    public void Clear(){expiry.Stop();focus=IntPtr.Zero;if(strip!=null)strip.ClearStrip();}
    public void Close(){forget.Stop();savedRow=null;Clear();if(strip!=null)strip.Close();}
}
}
