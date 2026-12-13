using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Threading.Tasks;

namespace Ember {
public partial class Overlay {
    readonly Economy economy=new Economy();
    Window pricePanel;
    DispatcherTimer priceClock;
    IntPtr priceWindow;
    DateTime priceEnd;
    int priceRevision;
    void DismissPrice(){
        priceRevision++;
        if(priceClock!=null)priceClock.Stop();
        if(pricePanel!=null){pricePanel.Hide();pricePanel.Content=null;}
    }
    void ClosePrices(){
        DismissPrice();
        if(pricePanel!=null){pricePanel.Close();pricePanel=null;}
    }
    static IntPtr KeepPriceFocus(IntPtr h,int msg,IntPtr wp,IntPtr lp,ref bool handled){
        if(msg==0x21){handled=true;return new IntPtr(3);}return IntPtr.Zero;
    }
    internal static FrameworkElement PriceView(string league,string name,Estimate price,string criteria,Action open,Action close){
        var box=new StackPanel{Width=304};
        var top=new DockPanel();
        Docked(top,Btn("×",close,24,Card,Dim,"Dismiss price",22),Dock.Right);
        Add(top,Txt("PRICE CHECK    /    "+league,11,Mint,true,3));Add(box,top);
        Add(box,Txt(name,16,White,true,4));
        Add(box,Txt(price.Value,price.Value.Length>25?18:24,Gold,true,3));
        Add(box,Txt(price.Reason,12,White,false,2));
        if(!string.IsNullOrEmpty(criteria))Add(box,Txt(criteria,12,Mint,false,6));
        Add(box,Txt(price.Source,11.5,Dim,false,7));
        var buttons=new DockPanel{Margin=new Thickness(0,9,0,0)};
        Docked(buttons,Btn("Trade listings  ↗",open,132,Gold,Ink,"Open the official trade site"),Dock.Right);
        Add(buttons,Txt("Esc   ·   Close",12,Dim,false,6));Add(box,buttons);
        return Tile(box,"#B38B4D",13,0);
    }
    bool StillPricing(int token,IntPtr game,string league){
        return token==priceRevision&&game==Scanner.GetForegroundWindow()&&
            !PlannerOpen&&league==League&&DateTime.UtcNow<priceEnd;
    }
    async void ShowPrice(IntPtr game,TradePlan plan,string raw){
        DismissPrice();
        if(testing||Silent||PlannerOpen||game!=Scanner.GetForegroundWindow())return;
        var frame=Scanner.Client(game);if(frame==null)return;
        int token=priceRevision;string league=League;
        var category=Estimate.Category(plan,raw);
        var gear=Verdict.Check(raw,stage,p.Level);
        string name=plan.Name??plan.BaseType??gear.Item;
        string criteria=plan.Name==null&&plan.BaseType==null?plan.Criteria:"";
        var local=Estimate.Local(plan,raw,offers,stage,p.Level);
        if(pricePanel==null){
            pricePanel=new Window{WindowStyle=WindowStyle.None,AllowsTransparency=true,Background=System.Windows.Media.Brushes.Transparent,
                ShowActivated=false,ShowInTaskbar=false,Focusable=false,Topmost=true,ResizeMode=ResizeMode.NoResize,
                Title="Ember Guide • Prices",SizeToContent=SizeToContent.WidthAndHeight};
            var h=new WindowInteropHelper(pricePanel).EnsureHandle();
            SetLong(h,-20,GetLong(h,-20)|0x08000080);Scanner.SetWindowDisplayAffinity(h,0x11);
            HwndSource.FromHwnd(h).AddHook(KeepPriceFocus);
            priceClock=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(100)};
            priceClock.Tick+=delegate{
                if(Down(27)||PlannerOpen||DateTime.UtcNow>=priceEnd||Scanner.GetForegroundWindow()!=priceWindow)DismissPrice();
            };
        }
        double dpi=HwndSource.FromHwnd(new WindowInteropHelper(pricePanel).Handle).CompositionTarget.TransformToDevice.M11;
        pricePanel.Left=frame.X/dpi+Math.Max(5,Math.Min(frame.Width*.12/dpi,frame.Width/dpi-345));
        pricePanel.Top=frame.Y/dpi+Math.Max(5,Math.Min(frame.Height*.21/dpi,frame.Height/dpi-320));
        priceWindow=game;priceEnd=DateTime.UtcNow.AddSeconds(15);
        Action showTrade=()=>{if(!StillPricing(token,game,league))return;DismissPrice();OpenTrade(plan);};
        Action<Estimate> paint=result=>pricePanel.Content=PriceView(league,name,result,criteria,showTrade,DismissPrice);
        paint(category==null?local:new Estimate("Checking prices…","Looking up "+league+" prices.","poe.ninja · Category overview"));
        pricePanel.Show();priceClock.Start();
        if(category==null)return;
        Estimate quote=null;
        try{
            quote=await Task.Run(()=>economy.Lookup(league,category,plan,raw));
            if(quote==null)local.Source+=" · No indexed match";
        }catch{local.Source+=" · Feed unavailable";}
        if(!StillPricing(token,game,league))return;
        paint(quote??local);
    }
}
}
