using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;

namespace Ember {
public partial class Overlay {
    const int PriceKey=16;
    [DllImport("user32.dll")] static extern uint GetClipboardSequenceNumber();
    [DllImport("user32.dll")] static extern IntPtr GetClipboardOwner();
    [DllImport("user32.dll")] static extern bool AddClipboardFormatListener(IntPtr window);
    [DllImport("user32.dll")] static extern bool RemoveClipboardFormatListener(IntPtr window);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out int pid);
    bool pricePending;
    IntPtr priceGame;
    uint priceBefore;
    DateTime priceDeadline;
    DispatcherTimer priceTimeout;

    void EndPriceRequest(){
        if(priceTimeout!=null)priceTimeout.Stop();
        if(pricePending)RemoveClipboardFormatListener(hwnd);
        pricePending=false;
    }
    void PriceFailure(string message){
        EndPriceRequest();
        if(follow!=null)follow.NotifyPrice(priceGame,message);
    }
    void PriceHovered(){
        if(testing||Silent||pricePending||hwnd==IntPtr.Zero)return;
        var game=Scanner.GetForegroundWindow();
        if(!Scanner.IsGame(game))return;
        priceGame=game;
        if(priceTimeout==null){
            priceTimeout=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
            priceTimeout.Tick+=delegate{PriceFailure("No item copied. Hover an item and retry Ctrl + Alt + D.");};
        }
        // Subscribe only for this key press. The timer only cancels, never copies.
        if(!AddClipboardFormatListener(hwnd)){
            PriceFailure("Clipboard unavailable. Use Ctrl + C, then Ctrl + Alt + V.");return;
        }
        pricePending=true;
        priceBefore=GetClipboardSequenceNumber();
        priceDeadline=DateTime.UtcNow.AddSeconds(1);
        priceTimeout.Start();
        if(!SearchStrip.CopyHoveredOnce(game))PriceFailure("Copy failed. Use Ctrl + C, then Ctrl + Alt + V.");
    }
    static bool FreshPrice(uint before,uint current,bool inGame,bool sameOwner,bool onTime){
        return inGame&&sameOwner&&onTime&&current!=0&&current!=before;
    }
    void PriceCopied(){
        uint sequence=GetClipboardSequenceNumber();
        if(!pricePending||sequence==priceBefore)return;
        EndPriceRequest();
        var owner=GetClipboardOwner();
        int a,b;
        bool origin=owner==IntPtr.Zero||(GetWindowThreadProcessId(owner,out a)!=0&&
            GetWindowThreadProcessId(priceGame,out b)!=0&&a==b);
        if(!FreshPrice(priceBefore,sequence,Scanner.GetForegroundWindow()==priceGame,
            origin,DateTime.UtcNow<=priceDeadline)){
            PriceFailure("Copy changed. Hover your item and try again.");return;
        }
        string raw;
        try{raw=Clipboard.GetText();}
        catch{PriceFailure("Clipboard busy. Try Ctrl + Alt + D again.");return;}
        if(sequence!=GetClipboardSequenceNumber()||Scanner.GetForegroundWindow()!=priceGame)return;
        var plan=PricePlan(raw,stage,p.Level);
        if(plan==null){
            PriceFailure("No match. Hover identified English gear or currency.");return;
        }
        OpenTrade(plan);
    }
    internal static TradePlan PricePlan(string raw,int stage,int level){
        if(string.IsNullOrWhiteSpace(raw)||raw.Length>24000)return null;
        string text=raw.Replace("\r","").Trim();
        if(!Regex.IsMatch(text,@"\A(?:Item Class: [^\n]{1,90}\n)?Rarity: (Normal|Magic|Rare|Unique|Currency)\n")||
           Regex.IsMatch(text,@"(?im)^Unidentified\s*$")||Regex.Matches(text,@"(?m)^Rarity: ").Count!=1)return null;
        var currency=Market.Currency(text);
        if(currency!=null)return currency;
        // Advanced copies can put roll ranges directly between the value and %.
        text=Regex.Replace(text,@"(?<=\d)\s*\([+\-]?\d+(?:\.\d+)?\s*[-–]\s*[+\-]?\d+(?:\.\d+)?\)","");
        var gear=Verdict.Check(text,stage,level);
        if(gear.Valid)return Market.Compare(gear,text);
        // Named uniques can be priced even outside the build's equipment slots.
        var unique=Regex.Match(text,@"(?m)^Rarity: Unique\n([^\n]{1,100})\n[^\n]{1,100}\n--------");
        return unique.Success?new TradePlan{Name=Regex.Replace(unique.Groups[1].Value,@"^<<[^>]+>>","").Trim()}:null;
    }
    internal static void TestPriceShortcut(Action<bool,string> expect,string boots){
        expect(hot[PriceKey]==Key.D&&hot[13]==Key.K&&hot.Distinct().Count()==hot.Length,"unique price and fold shortcuts");
        expect(FreshPrice(12,13,true,true,true)&&!FreshPrice(12,12,true,true,true)&&
            !FreshPrice(12,13,false,true,true)&&!FreshPrice(12,13,true,false,true)&&
            !FreshPrice(12,13,true,true,false)&&!FreshPrice(12,0,true,true,true),"price requires a fresh foreground copy");
        var gear=PricePlan(boots.Replace("10%","10(10-15)%").Replace("\n","\r\n"),1,18);
        expect(gear!=null&&gear.Slot=="Boots"&&gear.Mods.Count==2&&gear.Link("Hardcore Test").Contains("/Hardcore%20Test/"),"price advanced copy in configured league");
        expect(PricePlan("Item Class: Stackable Currency\nRarity: Currency\nDivine Orb\n--------\nStack Size: 1/10",1,18).BaseType=="Divine Orb","price currency");
        expect(PricePlan("Item Class: Bows\nRarity: Unique\nWidowhail\nCrude Bow\n--------\nBow",1,18).Name=="Widowhail","price unique outside build");
        expect(PricePlan(boots+"\nUnidentified",1,18)==null&&PricePlan("message\n"+boots,1,18)==null&&
            PricePlan(boots+"\n"+boots,1,18)==null&&PricePlan("",1,18)==null,"reject unrelated, multiple and unidentified items");
    }
}
}
