using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
namespace Ember {
public partial class Overlay {
    public bool PlannerOpen {get;private set;}
    bool followPreview=true,ascView,restoreLock;
    int preview,detail;
    double smallX,smallY;
    RouteMap map;
    TextBlock inspect;
    DispatcherTimer promptTimer;
    string prompt="";
    public void Mapping(int i){
        int prior=stage;
        p.Stage=i;Save();Render(false);Transition(prior,p.Level);
    }
    void Transition(int from,int level){
        if(!mini||PlannerOpen||!IsVisible)return;
        var added=Coach.Available(stage,p.Level).Where(g=>g.Min>level||from!=stage&&Coach.Diff(stage,g)!="Keep").ToList();
        if(from==stage&&added.Count==0)return;
        prompt=from!=stage?Coach.Goals[stage]:string.Join("    /    ",added.Select(g=>g.Label+(g.Links(p.Level)==""?"":"  +  "+g.Links(p.Level))));
        if(Combat.Key(stage,p.Level)!=""&&Combat.Key(stage,p.Level)!=Combat.Key(from,level))prompt+="   /   Check Ember Aura · Ctrl + Alt + A";
        if(promptTimer==null){promptTimer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(16)};promptTimer.Tick+=delegate{promptTimer.Stop();prompt="";if(mini&&!PlannerOpen)Render(false);};}
        promptTimer.Stop();promptTimer.Start();Render(false);
    }
    void PlacePlanner(){
        var src=HwndSource.FromHwnd(hwnd);double dpi=src==null?1:src.CompositionTarget.TransformToDevice.M11;
        var area=System.Windows.Forms.Screen.FromHandle(bar!=null&&bar.GameWindow!=IntPtr.Zero?bar.GameWindow:hwnd).WorkingArea;
        if(bar!=null&&bar.GameWindow!=IntPtr.Zero){var f=Scanner.Client(bar.GameWindow);if(f!=null&&f.Width/dpi>=890&&f.Height/dpi>=580)area=new System.Drawing.Rectangle(f.X,f.Y,f.Width,f.Height);}
        double reserve=bar==null?0:Math.Min(84,Math.Max(0,p.BarInset))+Math.Max(44,Math.Min(58,p.BarScale*.44))+6;
        double x=p.BarAtTop?0:reserve,y=p.BarAtTop?reserve:0;
        double availableW=area.Width/dpi-x,availableH=area.Height/dpi-y;
        Width=Math.Min(1350,availableW-32);Height=Math.Min(870,availableH-18);
        Left=area.Left/dpi+x+(availableW-Width)/2;Top=area.Top/dpi+y+(availableH-Height)/2;
    }
    void TogglePlanner(){TogglePlanner(0);}
    void TogglePlanner(int initialPage){
        StopDemo();if(combat!=null)combat.Pause();
        if(!PlannerOpen){
            if(follow!=null)follow.Reset(true);
            restoreLock=locked;if(locked)Lock();
            smallX=Left;smallY=Top;
            PlannerOpen=true;preview=stage;followPreview=true;ascView=false;detail=0;page=initialPage;slotIndex=-1;
            PlacePlanner();
            RenderPlanner();if(IsVisible)Activate();
        }else{
            PlannerOpen=false;Width=390;Left=smallX;Top=smallY;Render(false);ClearLeftBar();
            if(restoreLock&&!locked)Lock();
            if(returnToBar){returnToBar=false;WindowState=WindowState.Minimized;}
        }
    }
    void PreviewStage(int i){preview=i;followPreview=i==stage;ascView=false;slotIndex=-1;filterStatus="";report="";RenderPlanner();}
    static ScrollViewer Scroll(UIElement child){
        var v=new ScrollViewer{Content=child,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        v.Resources.Add(typeof(System.Windows.Controls.Primitives.ScrollBar),ScrollStyle);
        v.Resources.Add(SystemParameters.VerticalScrollBarWidthKey,8.0);return v;
    }
    static void Docked(DockPanel parent,UIElement child,Dock where){DockPanel.SetDock(child,where);Add(parent,child);}
    void RenderPlanner(){
        StopDemo();SyncLive();
        Data.Sync(stage,p.Level);
        var dock=new DockPanel();var box=Box(dock,Ink,17,0);FramePage(box);
        Content=box;
        var top=new DockPanel{Margin=new Thickness(0,0,0,14),Background=Brushes.Transparent};
        top.MouseLeftButtonDown+=(o,e)=>{if(e.ButtonState==MouseButtonState.Pressed)DragMove();};
        Docked(top,Btn("Close   ×",TogglePlanner,76,Soft,White,"Ctrl+Alt+B"),Dock.Right);
        Docked(top,Btn("Current act",()=>PreviewStage(stage),99,Card,Mint),Dock.Right);
        Docked(top,Btn("PoB import",()=>{restoreLock=false;returnToBar=false;TogglePlanner();Go(6);},96,Card,Dim),Dock.Right);
        var branding=new StackPanel();
        Add(branding,Txt("EMBER GUIDE    ◆    CALIATH    /    STORMWEAVER",11,Mint,true));
        Add(branding,Txt("Ember Fusillade + Firestorm",23,White,true,2));Add(top,branding);
        Docked(dock,top,Dock.Top);
        var foot=new DockPanel{Margin=new Thickness(0,12,0,0)};
        Docked(foot,Txt("Ctrl + Alt + B    /    Toggle guide",12,Dim),Dock.Right);
        Add(foot,Txt("LIVE    "+Plan.Stages[stage]+"   •   Level "+p.Level+"      /      "+(followPreview?"Next    "+Coach.Next(stage,p.Level):"Preview only. Your live stage is unchanged."),12,Mint,true));
        Docked(dock,foot,Dock.Bottom);
        var list=new StackPanel{Margin=new Thickness(0,0,8,0)};
        bool narrow=Width<1070;double rail=narrow?145:186;
        for(int i=0;i<10;i++){
            int j=i;
            if(i==0||i==6)Add(list,Txt(i==0?"CAMPAIGN":"MAPPING",10,Dim,true,i==0?0:14));
            bool active=i==preview;
            var cell=new StackPanel();Add(cell,Txt((i<6?"ACT "+(i+1):"SET "+(i-5))+(i==stage?"    •    LIVE":""),10,active?Ink:i==stage?Mint:Dim,true));
            Add(cell,Txt(Coach.Names[i],13.5,active?Ink:White,true,2));
            var item=Box(cell,active?Gold:Card,9,5);if(active)item.Background=Antique;item.Cursor=Cursors.Hand;
            item.MouseLeftButtonUp+=delegate{PreviewStage(j);};item.MouseEnter+=delegate{if(!active)item.Background=B(Soft);};item.MouseLeave+=delegate{if(!active)item.Background=B(Card);};Add(list,item);
        }
        var side=Scroll(list);side.Width=rail;Docked(dock,side,Dock.Left);
        var tabs=new System.Windows.Controls.Primitives.UniformGrid{Rows=Width<1070?2:1,Columns=Width<1070?5:10,Margin=new Thickness(3,0,0,9)};
        for(int i=0;i<10;i++){
            int j=i;
            var tabButton=Btn(new[]{"Overview","Skill gems","Equipment","Passives","PoB","Campaign","Tools","Loot filter","Ember Aura","Trade"}[j],()=>OpenPage(j),0,page==j?Mint:Card,page==j?Ink:White,"",33);
            tabButton.Margin=new Thickness(2,0,2,0);Add(tabs,tabButton);
        }
        Docked(dock,tabs,Dock.Top);
        if(page<=2||page>=5){RenderBook(dock);return;}
        detail=page==3?0:3;
        var guide=new DockPanel{Width=Math.Min(405,Math.Max(287,Width*.318)),Margin=new Thickness(12,0,0,0)};
        var right=new StackPanel{Margin=new Thickness(0,0,4,0)};
        Add(guide,Scroll(right));Docked(dock,guide,Dock.Right);
        var tree=new DockPanel{Margin=new Thickness(5,0,0,0)};
        var toolbar=new DockPanel{Margin=new Thickness(0,0,0,8)};
        Docked(toolbar,Btn("Fit",()=>{map.Fit();inspect.Text=InspectHint;},46),Dock.Right);
        Docked(toolbar,Btn(ascView?"Main tree":"Ascendancy",()=>{ascView=!ascView;RenderPlanner();},91,Card,Mint),Dock.Right);
        Add(toolbar,Txt(Plan.Stages[preview]+"   /   "+(followPreview?"Live":"Preview"),16,Gold,true));Docked(tree,toolbar,Dock.Top);
        var desc=new StackPanel();
        bool levelView=page==3&&followPreview&&!ascView&&!p.Imports.ContainsKey(preview.ToString());
        var route=levelView?LevelRoute.For(p,preview,p.Level,true):null;
        Add(desc,Txt(levelView?"★  level target    /    Teal  route    /    Faint  later    /    Coral  removed":"★ Priority    /    Teal  new    /    Blue  kept    /    Coral  removed",11,Dim,true,8));
        inspect=Txt(InspectHint,13,White,true);inspect.MaxHeight=36;inspect.TextTrimming=TextTrimming.CharacterEllipsis;
        var statsBox=Box(inspect,Card,9,7);statsBox.Height=54;Add(desc,statsBox);Docked(tree,desc,Dock.Bottom);
        var plan=Plan.All[preview];var old=preview==0?new string[0]:Plan.All[preview-1].Ids.ToArray();
        map=new RouteMap(levelView?route.Order.AsEnumerable():plan.Ids,old,ascView);
        if(levelView){
            map.LevelTargets=route.Due;
            inspect.Text="Level "+route.Level+"   ·   "+route.Due.Count+" targets   /   "+InspectHint;
        }else map.Goal=Priority.Goal(preview,ascView);
        if(map.Goal!=null){
            var target=map.Goal;
            inspect.Text="★  "+target.Name+"    /    "+target.Stats;
            inspect.ToolTip=inspect.Text;inspect.Foreground=B(Gold);
        }
        map.Inspect=s=>{inspect.Text=s.Name+(s.Stats==""?"":"    /    "+s.Stats);inspect.ToolTip=inspect.Text;};
        Add(tree,map);Add(dock,tree);
        GuideDetails(right,plan,old,route);
    }
    const string InspectHint="Scroll to zoom. Drag to pan. Hover a node to inspect its stats.";
    void GuideDetails(StackPanel right,Plan plan,string[] old,LevelRoute route){
        Action<string,string,string> card=(title,body,color)=>{
            var s=new StackPanel();Add(s,Txt(title,14,color,true));if(body!="")Add(s,Txt(body,13,Dim,false,5));Add(right,Box(s));
        };
        Action<string> label=t=>Add(right,Txt(t,11,Gold,true,12));
        if(detail==0){
            if(route!=null)LevelChecklist(right,route);else RouteChecklist(right);
            card(Coach.Names[preview],Coach.Goals[preview],Mint);
            var changes=plan.skills.Where(g=>Coach.Diff(preview,g)!="Keep").ToArray();
            label("SKILL CHANGES");
            if(changes.Length==0)Add(right,Txt("Keep the previous links.",13,White,false,6));
            foreach(var g in changes){
                string prefix=g.Asc?"Ascendancy":Coach.Diff(preview,g)=="Relink"?"Relink":g.Min>1?"Lv "+g.Min:Coach.Diff(preview,g);
                Add(right,Txt(prefix+"   /   "+g.Label,13,White,true,6));
                if(g.Links(100)!="")Add(right,Txt(g.Links(100),12.5,Dim,false,1));
            }
            if(preview>0){
                string exits=string.Join(", ",Plan.All[preview-1].skills.Select(g=>g.Label).Except(plan.skills.Select(g=>g.Label)));
                if(exits!="")Add(right,Txt("Retire   /   "+exits,12.5,Gold,false,9));
            }
            var fresh=Coach.NewNodes(preview).ToList();
            label("PASSIVES    /    +"+fresh.Count+" ADDED    ·    "+old.Except(plan.Ids).Count()+" REMOVED");
            foreach(var n in fresh.Where(n=>n.Rank>1&&(route==null||route.Order.Contains(n.Id)||n.Id.StartsWith("Ascendancy"))).OrderByDescending(t=>t==map.Goal)){
                var button=Btn((n==map.Goal?"★  ":"")+n.Name+"   ↗",()=>{bool a=n.Id.StartsWith("Ascendancy");if(a!=ascView){ascView=a;RenderPlanner();UpdateLayout();}map.FocusOn(n);},0,Soft,n==map.Goal?Gold:Mint,n.Stats);
                button.Margin=new Thickness(0,5,0,0);Add(right,button);
            }
            Add(right,Txt("Counts include travel and class IDs. Select a notable to locate it.",12,Dim,false,8));
            card("Vendor priorities",Verdict.Advice(preview,preview==0?1:100),Gold);
            if(preview<9)Add(right,Box(Btn("Preview  →  "+Coach.Names[preview+1],()=>PreviewStage(preview+1),0,Gold,Ink),Ink,0,10));
        }else if(detail==1){
            label("ACTIVE AND SUPPORT GEMS");
            var first=Priority.NextGem(preview,preview==stage?p.Level:100,preview==stage?p:new Progress());
            foreach(var g in plan.skills.OrderByDescending(g=>g==first)){
                string status=Coach.Diff(preview,g)+(g.Asc?"   /   Ascendancy":g.Min>1?"   /   Lv "+g.Min:"");
                card((g==first?"★  ":"")+g.Label+"   •   "+status,g.Links(preview==stage?p.Level:100),g==first?Gold:Coach.Diff(preview,g)=="Keep"?White:Mint);
            }
            Add(right,Txt("Confirm available sockets, Spirit and support tier in game.",12,Dim,false,8));
        }else if(detail==2){
            card("Shopping priorities",Verdict.Advice(preview,preview==0?1:100),Gold);
            label("EXAMPLE GEAR AND MODIFIERS");
            var recommended=plan.inventory_slots.FirstOrDefault(s=>s.inventory_id=="Weapon1"&&(s.level_interval==null||preview!=stage||s.level_interval[0]<=p.Level));
            foreach(var s in plan.inventory_slots)card((s==recommended?"★  ":"")+s.Title,s.Detail,s==recommended?Gold:s.unique_name!=null?Mint:White);
        }else{
            Route r;
            if(p.Imports.TryGetValue(preview.ToString(),out r))card(r.Name,r.Ids.Length+" mapped • "+r.Unknown+" outside this region",Mint);
            else card(Plan.Title(preview),plan.Ids.Count()+" unique passive IDs from Caliath’s stage export.",Mint);
            if(Route.Reference!=null){
                label("IMPORTED POB   /   SAVED VALUES");
                foreach(var e in Route.Reference)card(e.Key,e.Value,White);
            }else{
                label("LINKED ENDGAME REFERENCE");
                card("Level 97   /   Stormweaver","1,675 life   •   4,524 mana   •   12,738 eHP\nFire 75%   /   Cold 75%   /   Lightning 72%   /   Chaos 22%\nSaved PoB snapshot. Your current stats may differ.",White);
                card("Import a PoB export","Open PoB import to load saved stats, skill groups, item sets, notes and tree choices. Imported reference sets stay separate from the act guide.",White);
            }
            Add(right,Box(Btn("Open original PoB",()=>Visit("https://pobb.in/X3HMlmA71pA5"),0,Gold,Ink),Ink,0,8));
        }
    }
}
}
