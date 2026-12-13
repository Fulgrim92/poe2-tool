using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Diagnostics;
namespace Ember {
public partial class Overlay {
    public void LinkArea(string area,string checkpoint){
        p.KnownAreas[area]=checkpoint;
        if(!p.Visited.Contains(checkpoint))p.Visited.Add(checkpoint);
        Save();Render(true);
    }
    string report="";
    bool sound=true;
    HashSet<string> searchParts=new HashSet<string>();
    static void ActionRow(Panel panel,string title,Action action,string color=Soft,string text=White){
        var b=Btn(title,action,0,color,text,"",32);b.Margin=new Thickness(0,7,0,0);Add(panel,b);
    }
    void Campaign(StackPanel col,StackPanel right){
        int s=preview;
        var entries=s<6?Stop.Route[s]:new Stop[0];
        string summary=entries.Count(x=>p.Cleared.Contains(x.Code))+" / "+entries.Length+" checked";
        Banner(col,s<6?Plan.Stages[s]+" rewards":"Mapping checklist",s<6?summary+"     •     Select a row to confirm or undo.":Coach.Goals[s],IconLibrary.Button(5));
        if(s==4)Add(col,Txt("Act 5 rewards are provisional. Confirm them in the game.",13,Gold,true,8));
        if(s>=4&&s<6)Add(col,Txt("Use Link here to associate a checkpoint with your current zone.",12,Dim,false,7));
        foreach(var x in entries.OrderByDescending(x=>x.Code==p.ZoneId)){
            bool done=p.Cleared.Contains(x.Code),now=p.ZoneId==x.Code;
            var row=new DockPanel();
            if(s>=4&&followPreview&&!p.Town&&p.Zone.StartsWith("G"+(s+1)+"_")){
                Docked(row,Btn(now?"Unlink":"Link here",()=>{
                    if(now)p.KnownAreas.Remove(p.Zone);else p.KnownAreas[p.Zone]=x.Code;Save();RefreshBook();
                },70),Dock.Right);
            }
            var marker=Chip(done?"✓":now?"HERE":p.Visited.Contains(x.Code)?"Seen":"○",done?Mint:now?Gold:Dim);
            Add(row,Leader(marker,x.Area,x.Task,done?Mint:now?Gold:White));
            var card=Tile(row,now?Gold:null,11);
            if(followPreview)Press(card,()=>{if(done)p.Cleared.Remove(x.Code);else p.Cleared.Add(x.Code);Save();RefreshBook();});Add(col,card);
        }
        if(s>=6){
            CardLink(col,"Review skill changes",Plan.Notes[s],"Spark",Sky,()=>OpenPage(1));
            CardLink(col,"Check defences",Verdict.Advice(s,100),IconLibrary.Button(2),Mint,()=>OpenPage(2));
            CardLink(col,"Review the respec","Check both weapon sets before refunding points.",IconLibrary.Button(3),Gold,()=>OpenPage(3));
        }
        Label(right,"CURRENT AREA",0);
        Add(right,Tile(Leader(Icon(IconLibrary.Button(5),37,Mint),p.AreaName(),p.Town||p.AreaLevel==0?"Level "+p.Level:"Area "+p.AreaLevel+"   /   Character "+p.Level+"   •   "+(p.Level-p.AreaLevel).ToString("+0;-0;0")+" levels")));
        Add(right,Txt(p.Tip(),13,Gold,true,9));
        Add(right,Txt("Visits follow Client.txt. A two-point reward in a matching zone marks the corresponding book. Confirm other rewards manually.",12,Dim,false,9));
        Label(right,"ACT SPLITS    /    ELAPSED TIME");
        for(int i=0;i<6;i++){
            var r=new DockPanel();Docked(r,Txt(p.Split(i),13,Gold,true),Dock.Right);Add(r,Txt(Plan.Stages[i],13,White,true));Add(right,Tile(r,null,7,4));
        }
        Add(right,Txt("First entry to the next act, including breaks. Missing timestamps stay blank.",12,Dim,false,6));
        ActionRow(right,"Review campaign sources   ↗",()=>Visit("https://poe2dex.com/acts"));
    }
    void Tools(StackPanel col,StackPanel right){
        Banner(col,"Vendor search","Choose the affixes you want. Copy the pattern and paste it into the vendor or stash search.",IconLibrary.Button(12));
        var options=new[]{"spell skills","spell damage","cast speed","movem.*speed","maximum life","resist","maximum mana","energy shield","spirit","fire skills","lightning skills","mana regen"};
        var group=new UniformGrid{Columns=3};
        foreach(var part in options){
            bool on=searchParts.Contains(part);
            var button=Btn((on?"✓  ":"")+part.Replace("movem.*speed","move speed"),()=>{
                if(on)searchParts.Remove(part);else searchParts.Add(part);report="";RefreshBook();
            },0,on?Mint:Soft,on?Ink:White);
            button.Margin=new Thickness(0,6,5,0);Add(group,button);
        }
        Label(col,"MATCH ANY SELECTED MOD");Add(col,group);
        string pattern=searchParts.Count==0?Verdict.Search(preview,guideLevel,0):QuoteSearch(string.Join("|",options.Where(searchParts.Contains)));
        Add(col,Tile(Txt(pattern,14,Gold,true)));
        Add(col,Txt(pattern.Length+" characters    /    "+(searchParts.Count==0?"Stage default":pattern.Length>250?"Reduce the selection.":"Custom search"),12,Dim,false,6));
        ActionRow(col,"Copy search",()=>{try{Clipboard.SetText(pattern);report="Search copied.";}catch{report="Clipboard busy. Try again.";}RefreshBook();},Gold,Ink);
        ActionRow(col,"Reset to build default",()=>{searchParts.Clear();report="";RefreshBook();});
        if(report!="")Add(col,Txt(report,12,Mint,true,6));
        Label(col,"SHOP   /   GOLD TO KEEP");
        var amounts=Row();amounts.Margin=new Thickness(0,6,0,0);
        foreach(int n in new[]{0,100,250,500,1000})Add(amounts,Btn(n.ToString(),()=>{p.Reserve=n;if(follow!=null)follow.Reset();Save();RefreshBook();},55,p.Reserve==n?Mint:Soft,p.Reserve==n?Ink:White),4);
        Add(col,amounts);Add(col,Txt("Only items with a readable price and sufficient visible gold can win a vendor check. Pin equipped gear with Ctrl + Alt + V.",12,Dim,false,7));
        Label(col,"STAGE NOTES    /    SAVED LOCALLY");
        int selected=preview;
        var field=new TextBox{Text=p.Notes[selected]??"",AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,Height=118,MaxLength=1500,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Background=B(Card),Foreground=B(White),CaretBrush=B(Mint),BorderBrush=B(Soft),Padding=new Thickness(10),Margin=new Thickness(0,8,0,0),FontSize=14};
        field.TextChanged+=delegate{p.Notes[selected]=field.Text;};field.LostFocus+=delegate{Save();};Add(col,field);
        Helpers(col);
        Label(right,"SHADOW GUIDE",0);
        ActionRow(right,p.ShadowMenus?"Disable menu snapshots":"Enable menu snapshots",ToggleShadow,Gold,Ink);
        Add(right,Txt("P for passives, G for skills and I for inventory. Each key requests one screen read. Enter pauses or resumes reading for chat. Esc resets it. Ctrl + F shows vendor searches. Click to copy, then paste with Ctrl + V. Esc dismisses.",12,Dim,false,7));
        ActionRow(right,"Trade & upgrades   /   Ctrl + Alt + U",()=>OpenPage(9));
        Label(right,"QUICK ACCESS");
        ActionRow(right,"Check copied item   /   Ctrl + Alt + V",()=>{returnToBar=false;TogglePlanner();Check();});
        ActionRow(right,"Inspect recent gear",()=>OpenPage(2));
        ActionRow(right,"Loot filter   /   "+Loot.Names[Loot.Mode(preview)],()=>OpenPage(7));
        ActionRow(right,"Ember Aura   /   Ctrl + Alt + A",()=>OpenPage(8));
        Label(right,"MARKET AND REFERENCES");
        ActionRow(right,"Craft of Exile   ↗",()=>Visit("https://www.craftofexile.com/?game=poe2"));
        ActionRow(right,"Solved Exile   ↗",()=>Visit("https://app.solvedexile.com/"));
        ActionRow(right,"Exiled Exchange 2   ↗",()=>Visit("https://github.com/Kvan7/Exiled-Exchange-2"));
        ActionRow(right,"Path of Building 2   ↗",()=>Visit("https://github.com/PathOfBuildingCommunity/PathOfBuilding-PoE2"));
        ActionRow(right,"FilterBlade   ↗",()=>Visit("https://www.filterblade.xyz/"));
        ActionRow(right,"X-Mouse Button Control   ↗",()=>Visit("https://www.highrez.co.uk/downloads/XMouseButtonControl.htm"));
        Add(right,Txt("Map a spare button to Ctrl + Alt + B for the guide. Keep Ember Aura on its own cast button. Use Exiled Exchange separately for pricing.",12,Dim,false,7));
        ActionRow(right,"Official PoE 2 trade   ↗",()=>Visit("https://www.pathofexile.com/trade2"));
        ActionRow(right,"poe.ninja   /   PoE 2   ↗",()=>Visit("https://poe.ninja/poe2"));
        ActionRow(right,"Caliath on Mobalytics   ↗",()=>Visit(guidePlan.link));
        ActionRow(right,"PoB reference   ↗",()=>Visit("https://pobb.in/X3HMlmA71pA5"));
        ActionRow(right,"PoE2DB   ↗",()=>Visit("https://poe2db.tw/us/"));
        Add(right,Txt("Trade opens in your browser. Searches include the league and selected item criteria. Comparisons stay local.",12,Dim,false,9));
    }
    string filterStatus="";
    void Filters(StackPanel col,StackPanel right){
        int mode=Loot.Mode(preview);
        Banner(col,Loot.Names[mode]+" filter","NeverSink 1.0.0   /   "+Loot.Base(mode,p.TightLoot)+"   •   "+Loot.Style(p)+"   /   Select a stage to change preset.",IconLibrary.Button(7));
        Label(col,"GROUND LABEL PREVIEW    /    ILLUSTRATIVE");
        var board=new StackPanel();
        foreach(var pair in new[]{new[]{"Divine Orb","#FFDE75"},new[]{"Uncut Skill Gem","#57F5E7"},new[]{guidePlan.inventory_slots[0].Title,"#FF9A46"},new[]{guidePlan.inventory_slots.First(s=>s.inventory_id=="Boots1").Title,"#FF9A46"},new[]{p.TightLoot&&mode>0?"Ruby Ring":"Rare Ring",p.TightLoot&&mode>0?"#FF9A46":"#78C1FF"}}){
            var b=Tile(Txt(pair[0],15,White,true),pair[1],6,7);b.Background=B("#0F1620");b.HorizontalAlignment=HorizontalAlignment.Center;Add(board,b);
        }
        Add(col,Box(board,"#09131B",13,8));
        Label(col,"ACTIVE RULES");
        Add(col,Txt(p.TightLoot?(mode==0?"Voltaic Staff and campaign bases. Early boots through area 20, magic caster weapons through 35.":"Exact guide bases stay highlighted. Very Strict handles other rare armour, jewellery and caster gear."):mode==0?"Staff and wand bases, early boots and crafting currency. Early rules taper after area level 35.":mode==1?"Staff bases, energy shield armour and jewellery.":"Wands, "+(mode==2?"focus bases":"sceptres")+", energy shield and jewellery.",13,White,true,5));
        Add(col,Txt("Orange marks build bases and blue marks other candidates. NeverSink handles gems, uniques, currency and waystones. Check item rolls before equipping.",13,Dim,false,6));
        Add(col,Txt(mode==0?"Build highlights apply through area level 64. Use the Energy Shield preset from area level 65.":"Extra build highlights apply from area level 65.",12,Gold,true,8));
        ActionRow(col,"NeverSink release and licence   ↗",()=>Visit("https://github.com/NeverSinkDev/NeverSink-Filter-for-PoE2/releases/tag/1.0.0"));
        Label(right,"LOCAL ITEM FILTER",0);
        Add(right,Tile(Txt(Loot.Name(mode,sound,p.FocusLoot,p.TightLoot),16,Gold,true)));
        if(followPreview){
            var choices=Row();
            foreach(string choice in new[]{"Standard","Focus","Tight"}){
                string option=choice;
                bool selected=Loot.Style(p)==choice;
                Add(choices,Btn(option,()=>{
                    p.FocusLoot=option=="Focus";p.TightLoot=option=="Tight";
                    filterStatus="";Save();RefreshBook();
                },85,selected?Gold:Card,selected?Ink:White),choice=="Standard"?0:6);
            }
            Add(right,choices,8);
        }
        Add(right,Txt(p.TightLoot?(mode==0?"Strict hides plain off-build weapons from area 15, plain armour from 21 and low-value singles and off-build rare weapons from 36.":"Very Strict with exact build highlights. Hides ordinary off-build weapons, plain gear and single Wisdom, Transmutation and Augmentation drops.")+" Earlier NeverSink priorities still win.":p.FocusLoot?"Hides plain normal and magic off-build weapons and some single supplies in maps.":"Original build highlights with more levelling and crafting options.",12,Dim,false,7));
        if(!followPreview){ActionRow(right,"Return to live preset",()=>PreviewStage(stage));return;}
        ActionRow(right,sound?"Extra weapon alert    /    On":"Extra weapon alert    /    Off",()=>{sound=!sound;filterStatus="";RefreshBook();});
        Add(right,Txt("NeverSink's own alerts stay active.",12,Dim,false,6));
        ActionRow(right,"Install this preset",()=>{try{filterStatus=Loot.Install(mode,sound,p.FocusLoot,p.TightLoot);}catch(Exception e){filterStatus=e.Message;}RefreshBook();},Gold,Ink);
        ActionRow(right,"Install preset + 10 native plans",()=>{try{int count=Plan.Install();filterStatus=count+" of 10 plans ready. Filter: "+Loot.Install(mode,sound,p.FocusLoot,p.TightLoot);}catch(Exception e){filterStatus=e.Message;}RefreshBook();});
        ActionRow(right,"Open item filter folder",()=>{try{if(Directory.Exists(Loot.Folder))Process.Start("explorer.exe","\""+Loot.Folder+"\"");else filterStatus="Install a preset first.";}catch{filterStatus=Loot.Folder;}RefreshBook();});
        if(filterStatus!="")Add(right,Txt(filterStatus,13,Mint,true,9));
        Label(right,"ENABLE IN POE 2");
        Add(right,Txt("1    Install the preset above.\n\n2    In Options → Game → Item Filter, refresh the list and choose the matching name.\n\n3    Save. Switch presets here and in the game when you change setups.",13,White,false,8));
        Add(right,Txt("Existing files stay intact. Selecting a preset replaces the active filter in game. It does not merge filters.",12,Dim,false,12));
    }
}
}
