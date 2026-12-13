using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Input;

namespace Ember {
public partial class Overlay {
    const int PriceKey=16;
    [DllImport("user32.dll")] static extern uint GetClipboardSequenceNumber();
    [DllImport("user32.dll")] static extern IntPtr GetClipboardOwner();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out int pid);
    uint lastPriceCopy;
    static bool FreshPrice(uint before,uint current,bool inGame,bool sameOwner){
        return inGame&&sameOwner&&current!=0&&current!=before;
    }
    void PriceCopied(){
        if(testing||Silent||hwnd==IntPtr.Zero)return;
        var game=Scanner.GetForegroundWindow();
        if(!Scanner.IsGame(game))return;
        DismissPrice();
        uint sequence=GetClipboardSequenceNumber();
        var owner=GetClipboardOwner();
        int a,b;
        bool origin=owner==IntPtr.Zero||(GetWindowThreadProcessId(owner,out a)!=0&&
            GetWindowThreadProcessId(game,out b)!=0&&a==b);
        if(!FreshPrice(lastPriceCopy,sequence,Scanner.GetForegroundWindow()==game,origin)){
            if(follow!=null)follow.NotifyPrice(game,"Copy an item with Ctrl + C, then press Ctrl + Alt + D.");
            return;
        }
        // One explicit clipboard read. No listeners, generated input or background polling.
        string raw;
        try{raw=Clipboard.GetText();}
        catch{if(follow!=null)follow.NotifyPrice(game,"Clipboard busy. Try Ctrl + Alt + D again.");return;}
        if(sequence!=GetClipboardSequenceNumber()||Scanner.GetForegroundWindow()!=game)return;
        var plan=PricePlan(raw,stage,p.Level);
        if(plan==null){
            if(follow!=null)follow.NotifyPrice(game,"Copy identified English gear or currency with Ctrl + C.");
            return;
        }
        lastPriceCopy=sequence;
        ShowPrice(game,plan,raw);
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
        expect(FreshPrice(12,13,true,true)&&!FreshPrice(12,12,true,true)&&
            !FreshPrice(12,13,false,true)&&!FreshPrice(12,13,true,false)&&
            !FreshPrice(12,0,true,true),"price requires a new foreground copy");
        var gear=PricePlan(boots.Replace("10%","10(10-15)%").Replace("\n","\r\n"),1,18);
        expect(gear!=null&&gear.Slot=="Boots"&&gear.Mods.Count==2&&gear.Link("Hardcore Test").Contains("/Hardcore%20Test/"),"price advanced copy in configured league");
        expect(PricePlan("Item Class: Stackable Currency\nRarity: Currency\nDivine Orb\n--------\nStack Size: 1/10",1,18).BaseType=="Divine Orb","price currency");
        expect(PricePlan("Item Class: Bows\nRarity: Unique\nWidowhail\nCrude Bow\n--------\nBow",1,18).Name=="Widowhail","price unique outside build");
        expect(PricePlan(boots+"\nUnidentified",1,18)==null&&PricePlan("message\n"+boots,1,18)==null&&
            PricePlan(boots+"\n"+boots,1,18)==null&&PricePlan("",1,18)==null,"reject unrelated, multiple and unidentified items");
    }
}
}
