using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace Ember {
public partial class Overlay {
    readonly List<Quote> offers=new List<Quote>();
    string tradeNote="";
    string League {get{return Market.ValidLeague(p.MarketLeague)?p.MarketLeague.Trim():"Standard";}}
    int Limit {get{return Math.Max(0,Math.Min(999999,p.MarketBudget));}}
    readonly List<string> reviewItems=new List<string>();
    void RememberItem(string raw){
        reviewItems.Remove(raw);reviewItems.Insert(0,raw);
        if(reviewItems.Count>12)reviewItems.RemoveAt(12);
    }
    void ClearOffers(){DismissPrice();offers.Clear();reviewItems.Clear();tradeNote="";}
    void ReviewItems(StackPanel dest){
        if(reviewItems.Count==0)return;
        Label(dest,"SELL REVIEW    /    LAST "+reviewItems.Count+" COPIED");
        foreach(var raw in reviewItems){
            var v=Verdict.Check(raw,stage,p.Level);
            if(!v.Valid)continue;
            string held;Verdict pin=pins.TryGetValue(v.Slot,out held)?Verdict.Check(held,stage,p.Level):null;
            string note=held==raw?"Equipped pin   /   Keep":Market.Review(raw,v,pin);
            var row=new DockPanel();
            var price=Market.Compare(v,raw);
            Docked(row,Btn("Price   ↗",()=>OpenTrade(price),72),Dock.Right);
            var content=new StackPanel();
            Add(content,Txt(v.Item,14,White,true));
            Add(content,Txt(note,12,note.StartsWith("Sell")?Gold:Mint,true,3));
            Add(row,content);Add(dest,Tile(row,null,9,4));
        }
        ActionRow(dest,"Clear copied item review",()=>{reviewItems.Clear();RefreshBook();});
    }
    internal void ExampleOffers(string path,string boots,Action<bool,string> expect){
        if(!testing||!Silent)return;
        p.Stage=1;p.Level=18;SyncLive();p.MarketBudget=4;
        pins["Boots"]=boots;
        var candidates=new[]{
            boots.Replace("Swift","Skylark").Replace("10%","15%")+"\nNote: ~price 3 exalted",
            boots.Replace("Swift","Gale").Replace("10%","20%")+"\nNote: ~price 6 exalted",
            boots.Replace("Swift","Stone").Replace("10%","5%")+"\nNote: ~price 1 exalted"};
        foreach(string offer in candidates){RememberItem(offer);offers.Add(Quote.Read(offer,1,18));}
        var pin=Verdict.Check(boots,1,18);
        expect(offers.Count(q=>q.Qualifies(pin,Limit))==1&&offers.First().Qualifies(pin,Limit),"best affordable boots only");
        expect(Quote.Summary(offers).Contains("median 3 ex"),"comparable asks example");
        Screenshot(path,29,1,18,boots);
        expect(offers.Count==3&&reviewItems.Count==3,"session state across trade layout");
        p.MarketBudget=0;pins.Clear();ClearOffers();sample="";
        expect(offers.Count==0&&reviewItems.Count==0,"session reset");
    }
    void ImportOffers(){
        try{
            var input=Quote.Parse(Clipboard.GetText(),stage,p.Level);
            int added=0;
            foreach(var q in input){
                if(offers.Any(o=>o.Raw==q.Raw))continue;
                offers.Add(q);added++;
            }
            if(offers.Count>40)offers.RemoveRange(0,offers.Count-40);
            tradeNote=input.Count==0?"No English equipment found. Copy the complete item text.":added==0?"Already added.":added+" added to this session.";
        }catch{tradeNote="Clipboard unavailable. Try again.";}
        RefreshBook();
    }
    void OpenTrade(TradePlan plan){
        string link=plan.Link(League);
        if(link!=null&&!testing)Visit(link);
    }
    void TradeBook(StackPanel col,StackPanel right){
        int l=guideLevel;
        var active=followPreview?pins:new Dictionary<string,string>();
        var plans=Market.Targets(preview,l,Limit,active);
        Banner(col,"Trade & upgrades","Instant Buyout   ·   "+League+"   ·   "+(Limit==0?"Any price":Limit+" ex maximum")+"   ·   Required level ≤ "+l,IconLibrary.Button(7));
        var results=new StackPanel();Add(col,results);
        Label(col,followPreview?"NEXT UPGRADE     /     "+pins.Count+" PINNED SLOTS":"PREVIEW    /    GUIDE TARGETS ONLY");
        if(plans.Count==0)Add(col,Txt("No further targets among the supported modifiers for this stage.",14,White,true,8));
        for(int i=0;i<plans.Count;i++){
            var plan=plans[i];
            var r=new DockPanel();var item=new StackPanel();
            var title=plan.Slot+(plan.Name==null?"":"   ·   "+plan.Name);
            Add(item,Txt((i==0?"◆   ":"")+title,16,i==0?Gold:White,true));
            if(plan.Name==null)Add(item,Txt(plan.Criteria,13,Mint,true,3));
            Add(item,Txt(plan.Why,12,Dim,false,3));
            var btn=Btn("Search  ↗",()=>OpenTrade(plan),88,i==0?Gold:Soft,i==0?Ink:White,"Open this search on the official trade site");
            btn.VerticalAlignment=VerticalAlignment.Center;btn.Margin=new Thickness(10,0,0,0);Docked(r,btn,Dock.Right);
            Add(r,item);Add(col,Tile(r,i==0?Gold:null,11,6));
        }
        Add(col,Txt("The first search favours a gap in pinned gear, movement speed or spell levels. Minimum rolls can be below the final guide target. Confirm the filters in your browser.",12,Dim,false,8));
        Label(right,"SEARCH SETTINGS",0);
        var league=new TextBox{Text=League,MaxLength=63,Height=29,Padding=new Thickness(5,3,5,3),Background=B(Card),Foreground=B(White),BorderBrush=B(Line),CaretBrush=B(Gold)};
        var cap=new TextBox{Text=Limit.ToString(),MaxLength=6,Height=29,Padding=league.Padding,Background=B(Card),Foreground=B(White),BorderBrush=B(Line),CaretBrush=B(Gold)};
        var msg=Txt(tradeNote,12,Gold,true,6);
        Add(right,Txt("League name",12,Dim,false,6));Add(right,league);
        Add(right,Txt("Upgrade budget in Exalted Orbs   ·   0 for any",12,Dim,false,5));Add(right,cap);
        ActionRow(right,"Apply league & budget",()=>{
            int max;
            if(!Market.ValidLeague(league.Text)||!int.TryParse(cap.Text,out max)||max<0||max>999999){msg.Text="Check league and whole-number budget.";return;}
            if(League!=league.Text.Trim())ClearOffers();
            p.MarketLeague=league.Text.Trim();p.MarketBudget=max;Save();tradeNote="Using "+League+".";RefreshBook();
        });
        Add(right,msg);
        if(!followPreview){ActionRow(right,"Return to live gear",()=>PreviewStage(stage),Gold,Ink);return;}
        Label(right,"PRICE CHECK    /    CTRL + ALT + D");
        Add(right,Txt("Ctrl + C then Ctrl + Alt + D shows an in-game estimate. Currency and uniques use poe.ninja, cached for an hour. Rare gear uses similar priced offers added below.",12,Dim,false,5));
        var v=Verdict.Check(sample,stage,p.Level);
        var currency=Market.Currency(sample);
        if(currency!=null)ActionRow(right,currency.BaseType+"   ↗",()=>OpenTrade(currency),Gold,Ink);
        if(v.Valid){
            var compare=Market.Compare(v,sample);
            Add(right,Txt(v.Item,16,Gold,true,5));
            Add(right,Txt(compare.Criteria,12,Mint,false,5));
            ActionRow(right,"Find comparable listings  ↗",()=>OpenTrade(compare),Gold,Ink);
            Add(right,Txt("Same category and up to three similar rolls, or the unique name. No level or price limit.",12,Dim,false,5));
        }
        ActionRow(right,"Read copied item   /   Ctrl + Alt + V",()=>{returnToBar=false;TogglePlanner();Check();});
        Label(right,"COMPARE OFFERS");
        Add(right,Txt("Copy complete English item text. Include a price line such as ~price 3 exalted. Add up to 40 offers, individually or together.",12,Dim,false,5));
        ActionRow(right,"Add copied offers",ImportOffers,Mint,Ink);
        if(offers.Count>0)ActionRow(right,"Clear offers",()=>{ClearOffers();RefreshBook();});
        var targets=col;
        if(offers.Count>0)col=results;
        Label(col,"OFFERS    /    "+offers.Count);
        if(offers.Count==0)Add(col,Txt("Pin an equipped item in Shop, then add a priced listing to compare it here. No background searches.",13,Dim,false,6));
        foreach(var group in offers.GroupBy(x=>x.Group)){
            string raw;var pin=pins.TryGetValue(group.First().Item.Slot,out raw)?Verdict.Check(raw,stage,p.Level):null;
            var summary=Quote.Summary(group);
            Add(col,Txt(group.Key+"   ·   "+(summary==""?"No readable prices":summary),13,Gold,true,9));
            bool top=true;
            foreach(var q in group.OrderByDescending(x=>x.Qualifies(pin,Limit)).ThenByDescending(x=>x.Item.Score).ThenBy(x=>x.Price)){
                bool eligible=q.Qualifies(pin,Limit);
                var loss=Market.Loss(pin,q.Item);
                string caution=q.Item.Block??(q.Unique?"Check unique effects":pin==null?"Pin equipped gear":pin.Block!=null?"Check pinned item":loss!=""?"Check loss of "+loss:!q.Priced?"Check price":
                    Limit>0&&q.Unit!="ex"?"Convert price manually":Limit>0&&q.Price>Limit?"Over budget":eligible?"Potential upgrade":"Keep pinned item");
                var title=(eligible&&top?"★   ":"")+q.Item.Item+"    ·    "+q.Ask;
                var card=new StackPanel();
                Add(card,Txt(title,14,eligible&&top?Gold:White,true));
                Add(card,Txt((pin==null?q.Item.Score+" pts":(q.Item.Score-pin.Score).ToString("+0;-0;0")+" vs "+pin.Item)+"    ·    "+caution,12,eligible?Mint:Dim,true,4));
                Add(card,Txt(string.Join("   ·   ",q.Item.Hits.Take(4)),12,Dim,false,3));
                Add(col,Tile(card,eligible&&top?Gold:null,10,5));top=false;
            }
        }
        Add(col,Txt("Asking prices by slot and currency only. Median requires three prices. Compare similar bases and rolls. Verify attributes, resistances, both rings and the off-hand before buying.",12,Dim,false,8));
        ReviewItems(targets);
        ActionRow(right,"Official trade home  ↗",()=>Visit("https://www.pathofexile.com/trade2"));
        Add(right,Txt("Search opens the public trade site with your chosen criteria. Review and purchase there. This product isn't affiliated with or endorsed by Grinding Gear Games in any way.",12,Dim,false,8));
    }
}
}
