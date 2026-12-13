using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
namespace Ember {
public partial class Overlay {
    public readonly Evidence Data=new Evidence();
    int page,slotIndex=-1;
    int guideLevel { get{return followPreview?p.Level:100;} }
    Plan guidePlan { get{return Plan.All[preview];} }
    ScrollViewer book;
    void OpenPage(int n){page=n;slotIndex=-1;RenderPlanner();}
    void RefreshBook(){double y=book.VerticalOffset;RenderPlanner();book.ScrollToVerticalOffset(y);}
    static void Label(Panel stack,string value,int gap=15){Add(stack,Txt(value,11,Mint,true,gap));}
    static void CardLink(Panel panel,string title,string text,string icon,string shade,Action action){
        var b=Tile(Leader(Icon(icon,37,shade),title,text,shade,14),null,11);Press(b,action);Add(panel,b);
    }
    void RenderBook(DockPanel dock){
        var left=new StackPanel{Margin=new Thickness(5,0,10,8)};
        var right=new StackPanel{Margin=new Thickness(4,0,6,8)};
        var grid=new Grid();
        bool thin=Width<900;
        if(!thin){
            grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
            grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(Math.Min(366,Width*.295))});
            Grid.SetColumn(right,1);Add(grid,right);
        }
        Add(grid,left);
        if(page==0)Overview(left,right);
        if(page==1)GemBook(left,right);
        if(page==2)GearBook(left,right);
        if(page==5)Campaign(left,right);
        if(page==6)Tools(left,right);
        if(page==7)Filters(left,right);
        if(page==8)AuraBook(left,right);
        if(page==9)TradeBook(left,right);
        if(thin)Add(left,right);
        book=Scroll(grid);Add(dock,book);
    }
    void Banner(StackPanel col,string title,string line,string icon){
        var a=new StackPanel();
        Add(a,Txt(Plan.Stages[preview].ToUpperInvariant()+"     /     "+(followPreview?"LEVEL "+p.Level+"    •    CURRENT BUILD":"STAGE PREVIEW"),10.5,Gold,true));
        Add(a,Txt(title,22,White,true,3));Add(a,Txt(line,13,White,false,5));
        var row=new DockPanel();var sym=Icon(icon,59);sym.Margin=new Thickness(0,0,16,0);Docked(row,sym,Dock.Left);Add(row,a);
        var b=Tile(row,"#705142",16,0);
        FramePage(b);b.Background=Hearth;Add(col,b);
    }
    void Overview(StackPanel col,StackPanel right){
        int l=guideLevel,s=preview;
        var main=Coach.Primary(s,l);
        Banner(col,Coach.Names[s],s==1&&l<14?"Keep Spark with Flame Wall until level 14. Prepare Ember Fusillade and Orb of Storms.":Coach.Goals[s],main.Label);
        Label(col,"CAST SEQUENCE    /    SUGGESTED OPENER");
        var sequence=new UniformGrid{Rows=1,Columns=3};
        bool start=main.Label=="Spark";
        string[] names=start?new[]{"Flame Wall","Spark",l>=6?"Living Bomb":"Frost Bomb"}:
            new[]{"Frost Bomb",s>=8?"Living Bomb":"Orb of Storms","Ember Fusillade"};
        for(int i=0;i<names.Length;i++){
            string name=names[i];
            var slot=new StackPanel();var icon=Icon(name,40);
            var head=new DockPanel();Docked(head,Txt("0"+(i+1),12,Dim,true),Dock.Left);Docked(head,Txt(i==2?"":"→",18,Mint,true),Dock.Right);Add(head,icon);Add(slot,head);
            var label=Txt(name,13,White,true,6);label.HorizontalAlignment=HorizontalAlignment.Center;Add(slot,label);
            var tile=Tile(slot,null,10);tile.Margin=new Thickness(0,7,i==2?0:6,0);Press(tile,()=>OpenPage(1));Add(sequence,tile);
        }
        Add(col,sequence);
        Add(col,Txt(start?"Fire Spark through the wall. Use the third skill for tougher packs.":s>=2&&l>=41?"Add Firestorm against stationary packs and bosses. Check your mana before using another burst.":"Mix cold, lightning and fire for Rising Tempest. Keep moving between casts.",13,Dim,false,7));
        Label(col,"MAIN LINK    /    SELECT TO REVIEW");
        var setup=Tile(GemLine(main,false),null,11);Press(setup,()=>OpenPage(1));Add(col,setup);
        if(!start)CardLink(col,"Ember Aura    /    "+(followPreview?Combat.Status(p):"Preview"),"Stack estimate and release timer    ·    Ctrl + Alt + A","Ember Fusillade",Mint,()=>OpenPage(8));
        Label(col,"NEXT MILESTONE");
        var next=Tile(Txt(Coach.Next(s,l),14,Gold,true));Press(next,()=>{if(s<9&&!guidePlan.skills.Any(g=>g.Min>l))PreviewStage(s+1);else OpenPage(1);});Add(col,next);
        if(s>0){
            string gone=string.Join(", ",Plan.All[s-1].skills.Select(g=>g.Label).Except(guidePlan.skills.Select(g=>g.Label)));
            if(gone!="")Add(col,Txt("After the switch, retire   /   "+gone,13,Dim,false,7));
        }
        Label(right,followPreview?"WHAT TO DO NOW":"STAGE PRIORITIES",0);
        var pick=Priority.NextGem(s,l,followPreview?p:new Progress());
        if(pick!=null)CardLink(right,"★  "+pick.Label,followPreview&&Data.Seen(pick.Label)?"Seen in Skills. Check the linked supports.":pick.Links(l)==""?"Check this active gem.":pick.Links(l),pick.Label,Gold,()=>OpenPage(1));
        else CardLink(right,"Review links","Check the remaining sockets and Spirit.",main.Label,Mint,()=>OpenPage(1));
        var goal=Priority.Goal(s,false);
        if(goal!=null){
            Label(right,"PASSIVE TARGET");
            var list=new StackPanel();
            var route=new RouteMap(guidePlan.Ids,s==0?new string[0]:Plan.All[s-1].Ids,false){Height=138,Goal=goal,IsHitTestVisible=false};
            Add(list,route);Add(list,Txt(goal.Name+"    ↗",14,Mint,true,6));Add(list,Txt(goal.Stats,12,Dim,false,2));
            var card=Tile(list,null,8);Press(card,()=>{ascView=false;OpenPage(3);});Add(right,card);
        }
        CardLink(right,followPreview&&Data.Recent?Data.Last.Item:"Check equipment",followPreview&&Data.Recent?Evidence.Compare(s,Data.Last):Verdict.Advice(s,l),IconLibrary.Button(2),Sky,()=>OpenPage(2));
        CardLink(right,"Trade & upgrades","Find a better roll for a pinned slot.   ·   Ctrl + Alt + U",IconLibrary.Button(7),Gold,()=>OpenPage(9));
        if(s<6)CardLink(right,"Campaign   ↗",followPreview?p.Tip():Plan.Stages[s]+" rewards and checkpoints",IconLibrary.Button(5),Mint,()=>OpenPage(5));
    }
    StackPanel GemLine(Gem g,bool observed){
        var stack=new StackPanel();
        string tag=Coach.Diff(preview,g);
        if(g.Asc)tag+="   /   Ascendancy";
        else if(g.Min>1)tag+="   /   Lv "+g.Min;
        if(observed&&Data.Seen(g.Label))tag+="   •   Seen in Skills";
        Add(stack,Leader(Icon(g.Label,38,null,g.id.Split('/').Last()),g.Label,tag,g.Min>guideLevel?Dim:White));
        if(g.support_skills!=null&&g.support_skills.Length>0){
            var links=new WrapPanel{Margin=new Thickness(10,4,0,0)};
            foreach(var a in g.support_skills){
                var r=Row();Add(r,Txt("└",13,Dim,true));Add(r,Icon(a.Label,21,Hue(a.Label),a.id.Split('/').Last()),4);
                string text=a.Label+(a.Min>guideLevel?"   Lv "+a.Min:"");
                bool seen=observed&&Data.Seen(a.Label);
                Add(r,Txt(text+(seen?"   • seen":""),12,seen?Mint:a.Min>guideLevel?Dim:White,true),6);
                var b=Box(r,Ink,5,0);b.Margin=new Thickness(0,4,5,0);Add(links,b);
            }
            Add(stack,links);
        }
        return stack;
    }
    void GemBook(StackPanel col,StackPanel right){
        var all=guidePlan.skills;
        int l=guideLevel;
        var pick=Priority.NextGem(preview,l,followPreview?p:new Progress());
        Banner(col,"Skill gems",followPreview?all.Count(g=>p.Done.Contains(p.Key(g)))+" of "+all.Length+" links checked. Tick a row after checking its sockets in game.":"Inspect the complete end-of-stage links here.",Coach.Primary(preview,l).Label);
        Cutting(col);
        foreach(var g in all.OrderByDescending(g=>g==pick).ThenBy(g=>g.Min>l?2:g.Asc?1:0)){
            var line=new DockPanel();bool done=followPreview&&p.Done.Contains(p.Key(g));
            if(followPreview&&g.Min<=l){
                var mark=Btn(done?"✓ Done":g==pick?"★  Check":"Check",()=>{
                    if(done)p.Done.Remove(p.Key(g));else p.Done.Add(p.Key(g));Save();RefreshBook();
                },74,done?Mint:g==pick?Gold:Soft,done||g==pick?Ink:White);
                mark.VerticalAlignment=VerticalAlignment.Top;Docked(line,mark,Dock.Right);
            }else if(g.Min>l)Docked(line,Chip("Lv "+g.Min,Rose),Dock.Right);
            Add(line,GemLine(g,followPreview));
            var card=Tile(line,g==pick?Gold:done?"#43746E":null,11);
            if(g.Min>l)card.Opacity=.7;Add(col,card);
        }
        Label(right,"SKILLS SCAN",0);
        var seen=all.Where(g=>followPreview&&Data.Seen(g.Label)).ToList();
        Add(right,Tile(Txt(!followPreview?"Return to Current act to compare your character.":seen.Count==0?"Close the planner and open Skills in PoE 2. Press Ctrl + Alt + I once, then return here. Names do not confirm equipped links.":string.Join("   •   ",seen.Select(g=>g.Label)),13,seen.Count==0?Dim:Mint,true)));
        Add(right,Txt("Seen means the name was visible recently. Verify the support tier, links and Spirit yourself.",12,Dim,false,7));
        Label(right,"CHANGES THIS STAGE");
        foreach(var g in all.Where(g=>Coach.Diff(preview,g)!="Keep")){
            string change=Coach.Diff(preview,g);
            if(change=="Relink"){
                var prev=Plan.All[preview-1].skills.First(a=>a.id==g.id);
                var old=(prev.support_skills??new Gem[0]).Select(x=>x.Label);
                var now=(g.support_skills??new Gem[0]).Select(x=>x.Label);
                change=string.Join("\n",now.Except(old).Select(x=>"+  "+x).Concat(old.Except(now).Select(x=>"−  "+x)));
            }else if(g.Min>1)change+=" from level "+g.Min;
            Add(right,Tile(Leader(Icon(g.Label,29,null,g.id.Split('/').Last()),g.Label,change,White,13),null,9));
        }
        Add(right,Txt(Plan.Notes[preview],13,Dim,false,12));
    }
    void GearBook(StackPanel col,StackPanel right){
        var slots=guidePlan.inventory_slots;
        var observed=followPreview&&Data.Recent?Data.Last:null;
        if(slotIndex<0||slotIndex>=slots.Length)slotIndex=Math.Max(0,Array.FindIndex(slots,s=>Evidence.Fits(s,observed)));
        var focus=slots[slotIndex];
        Banner(col,"Equipment",Verdict.Advice(preview,guideLevel),IconLibrary.Button(2));
        Label(col,"BUILD TARGETS    /    SELECT A SLOT TO COMPARE");
        int cols=Width>=1080?3:2;
        var tiles=new UniformGrid{Columns=cols};
        for(int i=0;i<slots.Length;i++){
            int index=i;
            var slot=slots[i];string part=Evidence.Part(slot);
            int min=slot.level_interval==null?1:slot.level_interval[0];
            bool match=Evidence.Fits(slot,observed);
            string hue=min>guideLevel?Dim:slot.unique_name!=null?Gold:match?Mint:Sky;
            var contents=new StackPanel();
            var row=new DockPanel();Docked(row,Icon(part,33,hue,"Item-"+slot.Title),Dock.Left);
            var t=Txt(part+(min>1?"  •  "+min:""),11,hue,true);t.Margin=new Thickness(8,0,0,0);Add(row,t);Add(contents,row);
            Add(contents,Txt(slot.Title,13.5,White,true,8));Add(contents,Txt(min>guideLevel?"Later in the guide":match?"Recent tooltip":slot.unique_name!=null?"Unique target":"Example base",11.5,hue,false,3));
            var button=Tile(contents,focus==slot?Gold:match?Mint:null,11);
            button.Margin=new Thickness(0,7,6,0);Press(button,()=>{slotIndex=index;RefreshBook();});Add(tiles,button);
        }
        Add(col,tiles);
        Add(col,Txt("Numbers show guide levels. Rare bases are examples. Match useful modifiers first. Multiple charms and flasks are listed separately.",12,Dim,false,10));
        Label(right,"TARGET ROLLS",0);
        var recent=Evidence.Fits(focus,observed)?observed:null;
        var info=new StackPanel();Add(info,Leader(Icon(Evidence.Part(focus),37,Gold,"Item-"+focus.Title),focus.Title,Evidence.Part(focus),Gold,16));
        foreach(string roll in Evidence.Targets(focus)){
            var have=Evidence.Match(roll,recent);
            double goal=Evidence.Amount(roll);
            Add(info,Txt(roll,13,White,true,11));
            if(recent==null)continue;
            double fraction=goal==0?0:Math.Min(1,Evidence.Amount(have)/goal);
            var bar=new Grid{Height=4,Background=B(Soft),Margin=new Thickness(0,5,0,0)};
            bar.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(fraction,GridUnitType.Star)});
            bar.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1-fraction,GridUnitType.Star)});
            Add(bar,new Border{Background=B(fraction>=1?Mint:Gold)});Add(info,bar);
            Add(info,Txt(have??"No matching line read",11.5,have==null?Dim:Mint,false,2));
        }
        if(focus.unique_name!=null)Add(info,Txt("Named unique. Confirm the item name in game.",12,Dim,false,8));
        Add(right,Tile(info));
        Label(right,"RECENT TOOLTIP");
        if(observed!=null){
            var read=new StackPanel();Add(read,Txt(observed.Item,15,White,true));Add(read,Txt(Data.Origin+"   /   "+observed.Score+" pts   •   "+observed.Text,12.5,observed.Block==null?Mint:Rose,true,4));
            Add(read,Txt(observed.Requirements,12,Dim,false,4));Add(read,Txt(string.Join("   /   ",observed.Hits),12,Dim,false,5));Add(right,Tile(read));
            if(Data.Best!=null&&Data.Best!=observed&&(DateTime.UtcNow-Data.ItemTime).TotalSeconds<35)Add(right,Txt("Best checked   /   "+Data.Best.Item+"   •   "+Data.Best.Score+" pts",13,Gold,true,8));
        }else Add(right,Tile(Txt("Hover a vendor or inventory item and press Ctrl + Alt + I, then reopen Equipment within two minutes.",13,Dim)));
        Add(right,Txt("Verify requirements, price and the effect on your other gear.",12,Dim,false,8));
        ActionRow(right,"Craft of Exile   /   check target rolls ↗",()=>Visit("https://www.craftofexile.com/?game=poe2"));
        Add(right,Box(Btn("Build a vendor search   →",()=>OpenPage(6),0,Soft,Mint),Ink,0,10));
    }
}
}
